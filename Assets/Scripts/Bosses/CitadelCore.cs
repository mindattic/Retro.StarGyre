using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Sector 15 boss (RSG-T74): the Citadel Core, the reactor at the heart of the Iron Citadel. It is a white-hot
    /// sphere held in a gunmetal frame by four clamp arms. Eight armoured petals close over it, and four defence
    /// batteries turn on the frame.
    /// Phase 1: the batteries fire aimed bursts and ring volleys, and the core vents spiral streams. The petals
    /// stay shut.
    /// Phase 2 (batteries gone): the station fights alone. Its alarms race, the petals open and close on a cycle,
    /// and the core can only be hurt while they are open. It warns before it opens: the petal seams glow red and a
    /// siren sounds. While open it sweeps its reactor beam and fires tight volleys. The death is a long chain
    /// reaction, ending in a white flash.
    /// </summary>
    public sealed class CitadelCore : Boss
    {
        public override string Title => "CITADEL CORE";
        public override string Subtitle => "Silence the batteries, then strike the reactor while its armour is open";
        protected override float Toughness => 1.3f;
        public override float Z => 19f;

        const int PetalCount = 8;
        static readonly Color Gunmetal = new Color(0.28f, 0.3f, 0.34f);
        static readonly Color DarkMetal = new Color(0.13f, 0.135f, 0.15f);
        static readonly Color ReactorHot = new Color(1f, 0.95f, 0.8f);
        static readonly Color ReactorColor = new Color(0.6f, 0.85f, 1f);
        static readonly Color Alarm = new Color(1f, 0.12f, 0.1f);
        static readonly Color Trim = new Color(0.85f, 0.92f, 1f);

        Transform frame, reactor, petalRoot;
        Transform[] petals;
        MeshRenderer[] seams;
        Material seamIdle, seamWarn;
        float open;          // 0 shut .. 1 wide open
        float openTarget;
        bool warning;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            Mesh box = MeshKit.Box(Vector3.one);

            // The frame: a heavy square housing with corner clamps, turning slowly against the batteries.
            frame = NewNode("Frame");
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 euler = new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f);
                MeshKit.Child(frame, "Arm", box, Look.Lit(Gunmetal, 0.03f), dir * R * 0.5f + new Vector3(0f, 0f, 0.8f), euler)
                    .transform.localScale = new Vector3(R * 0.16f, R * 0.5f, 1.2f);
                MeshKit.Child(frame, "Clamp", box, Look.Lit(DarkMetal), dir * R * 0.27f + new Vector3(0f, 0f, 0.2f), euler)
                    .transform.localScale = new Vector3(R * 0.26f, R * 0.1f, 1.6f);
                MeshKit.Child(frame, "Lamp", box, Look.Glow(Trim, 2f), dir * R * 0.62f + new Vector3(0f, 0f, 0.1f), euler)
                    .transform.localScale = new Vector3(R * 0.04f, R * 0.18f, 0.12f);
            }
            MeshKit.Child(frame, "Backplate", MeshKit.Prism(8, R * 0.42f, 1.2f), Look.Lit(DarkMetal), new Vector3(0f, 0f, 1.6f), new Vector3(0f, 0f, 22.5f));

            // The reactor.
            reactor = NewNode("Reactor");
            reactor.localPosition = new Vector3(0f, 0f, 0.3f);
            MeshKit.Child(reactor, "Heart", MeshKit.Ico(R * 0.17f, 2), Look.Glow(ReactorHot, 3f), Vector3.zero, Vector3.zero);
            MeshKit.Child(reactor, "Halo", MeshKit.Ico(R * 0.21f, 1), Look.Glow(ReactorColor, 1.4f), Vector3.zero, Vector3.zero);
            Core = new Part { Name = "Reactor", T = reactor, Hp = 170, Max = 170, Color = ReactorColor, Size = 2.4f };

            // The armoured petals, closed into a faceted dome over the reactor; each slides outward to open.
            petalRoot = NewNode("Petals");
            petalRoot.localPosition = new Vector3(0f, 0f, -0.4f);
            petals = new Transform[PetalCount];
            seams = new MeshRenderer[PetalCount];
            seamIdle = Look.Glow(Trim, 0.8f);
            seamWarn = Look.Glow(Alarm, 3.4f);
            float petalW = 2f * R * 0.27f * Mathf.Tan(Mathf.PI / PetalCount) * 1.08f;
            for (int i = 0; i < PetalCount; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / PetalCount;
                Transform p = new GameObject("Petal" + i).transform;
                p.SetParent(petalRoot, false);
                p.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                MeshKit.Child(p, "Plate", box, Look.Lit(i % 2 == 0 ? Gunmetal : DarkMetal, 0.03f), new Vector3(0f, R * 0.13f, 0f), new Vector3(-14f, 0f, 0f))
                    .transform.localScale = new Vector3(petalW, R * 0.27f, 0.25f);
                seams[i] = MeshKit.Child(p, "Seam", box, seamIdle, new Vector3(petalW * 0.5f, R * 0.13f, -0.08f), new Vector3(-14f, 0f, 0f)).GetComponent<MeshRenderer>();
                seams[i].transform.localScale = new Vector3(0.06f, R * 0.25f, 0.06f);
                petals[i] = p;
            }

            // Four defence batteries on the rim.
            for (int i = 0; i < 4; i++)
            {
                Transform bat = NewNode("Battery" + i);
                MeshKit.Child(bat, "Base", box, Look.Lit(Gunmetal, 0.03f), Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1.5f, 1f, 1.3f);
                MeshKit.Child(bat, "Armour", box, Look.Lit(DarkMetal), new Vector3(0f, 0.45f, 0f), Vector3.zero).transform.localScale = new Vector3(1.7f, 0.25f, 1.5f);
                for (int s = -1; s <= 1; s += 2)
                    MeshKit.Child(bat, "Barrel", MeshKit.Prism(6, 0.13f, 1.6f), Look.Lit(DarkMetal), new Vector3(s * 0.38f, -0.1f, -1.1f), Vector3.zero);
                MeshKit.Child(bat, "Eye", MeshKit.Octa(0.28f, 0.16f, 0.16f), Look.Glow(Alarm, 3f), new Vector3(0f, 0.05f, -0.7f), Vector3.zero);
                AddPart("Battery" + i, bat, i * Mathf.PI * 0.5f, 0.4f, 38, Alarm, 1.3f, 0.95f).ZOffset = -1.2f;
            }
            SpinSpeed = 0.42f;
        }

        protected override void Animate(float dt)
        {
            frame.localRotation = Quaternion.Euler(0f, 0f, -Spin * Mathf.Rad2Deg * 0.35f);
            open = Mathf.MoveTowards(open, openTarget, dt * (openTarget > open ? 1.8f : 2.6f));
            float eased = Tunnel.EaseInOut(open);
            float R = Tunnel.ConeRadius(Z);
            for (int i = 0; i < petals.Length; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / PetalCount;
                petals[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.33f * eased;
                bool blink = warning && Mathf.Repeat(FightTime * 10f, 1f) < 0.5f;
                seams[i].sharedMaterial = blink || CoreOpen ? seamWarn : seamIdle;
            }
            petalRoot.localRotation = Quaternion.Euler(0f, 0f, FightTime * (CoreOpen ? 40f : 12f));
            float pulse = 1f + Mathf.Sin(FightTime * (open > 0.5f ? 11f : 3f)) * (0.04f + open * 0.06f);
            reactor.localScale = Vector3.one * pulse;
        }

        protected override void OnPartDestroyed(Part p)
        {
            SpinSpeed *= 1.12f;
            if (!AnyPartAlive)
            {
                AudioHub.I.Play(Sfx.Warning, 0.8f, 0.8f);
                Juice.I.Shake(0.6f);
                Juice.I.Flash(Alarm, 0.3f);
            }
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.6f);
            while (AnyPartAlive)
            {
                Part b = RandomLivePart();
                if (b != null) yield return AimedBurst(() => PartPos(b), 4, 0.15f, 19f, () => !b.Alive);
                yield return Wait(0.7f);
                yield return RingVolley(14, 60f, 13f);
                yield return Wait(0.8f);
                yield return SpiralStream(14, 0.45f, 0.08f, 14f);
                yield return Wait(0.6f);
                Part c = RandomLivePart();
                if (c != null) yield return AimedBurst(() => PartPos(c), 3, 0.2f, 21f, () => !c.Alive);
                yield return Wait(0.9f);
            }

            // Phase 2: the armour cycles open and shut.
            yield return Wait(1.2f);
            while (true)
            {
                // Shut: the reactor vents while it is safe.
                yield return SpiralStream(20, 0.31f, 0.07f, 15f);
                yield return Wait(0.4f);
                yield return RingVolley(18, 50f, 14f);
                yield return Wait(0.6f);

                // The warning, then the opening.
                warning = true;
                AudioHub.I.Play(Sfx.Warning, 0.6f, 1.3f);
                yield return Wait(1.0f);
                warning = false;
                openTarget = 1f;
                yield return Wait(0.45f);
                CoreOpen = true;
                Juice.I.Shake(0.3f);

                // Open: the reactor beam sweeps while the core can be hit.
                float start = PlayerReady ? G.Player.Angle + Mathf.PI * 0.8f : 0f;
                float dir = Random.value < 0.5f ? 1f : -1f;
                yield return SweepBeam(start, 0.95f * dir, 0.9f, 2.6f, 0.14f);
                yield return AimedBurst(() => CentrePos, 5, 0.12f, 22f);
                yield return Wait(0.4f);

                // Shut again.
                CoreOpen = false;
                openTarget = 0f;
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
                yield return Wait(0.8f);
            }
        }

        protected override IEnumerator DeathSequence()
        {
            // Stop the fight and its shots before the chain reaction, as every other boss does (RSG-T75).
            MarkDying();
            G.Shots.ClearEnemyShots();
            openTarget = 1f;
            warning = true;
            // A chain reaction through the frame before the base sequence's final flash.
            float t = 0f;
            float R = Tunnel.ConeRadius(Z);
            while (t < 1.4f)
            {
                float a = Random.value * Tunnel.TwoPi;
                Vector3 at = CentrePos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * Random.Range(0.2f, 0.7f);
                Effects.I.Burst(at, Random.value < 0.5f ? Alarm : ReactorColor, Random.Range(1f, 2f), 10);
                AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.8f, 1.2f));
                Juice.I.Shake(0.2f);
                float step = Random.Range(0.07f, 0.14f);
                t += step;
                yield return new WaitForSeconds(step);
            }
            yield return base.DeathSequence();
        }
    }
}
