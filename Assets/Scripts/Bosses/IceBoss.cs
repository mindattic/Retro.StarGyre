using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ice planet's boss (RSG-T70): the RIME BLOOM, a vast flower of ice that grows out of the frozen sea.
    /// Six crystal petals ring a frozen heart; each petal is a part. While the petals live they rain icicles
    /// (aimed bursts) and the bloom breathes out rings of frost with one gap to find. Now and then it glazes
    /// over: a pale sheen runs round the flower and for a moment every petal shrugs off shots (it tells you by
    /// turning white). Breaking all six cracks the heart open; from then the heart freezes over again every few
    /// seconds - shoot it while it's bare - and it sweeps a blizzard beam round the ring.
    /// </summary>
    public sealed class IceBoss : Boss
    {
        public override string Title => "RIME BLOOM";
        public override string Subtitle => "Break the six petals - shoot the heart while it's bare";
        protected override float Toughness => 1.4f;

        const int PetalCount = 6;
        static readonly Color PetalColor = new Color(0.7f, 0.9f, 1f);
        static readonly Color HeartColor = new Color(0.35f, 0.95f, 1f);
        static readonly Color GlazeColor = new Color(0.95f, 0.98f, 1f);

        Transform flower, heartT, shell;
        Transform[] petals;
        Part[] petalParts;
        MeshRenderer[] glazeR;
        float glaze, glazeTarget, shellK = 1f, breathe;
        bool shellClosed = true;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            flower = NewNode("Flower");

            // The stem of ice it grew from and a frozen crown behind the petals.
            MeshKit.Child(flower, "Crown", MeshKit.Star(12, R * 0.62f, R * 0.4f, 1.2f), Look.Lit(new Color(0.42f, 0.6f, 0.82f), 0.1f), new Vector3(0, 0, 1.2f), Vector3.zero);
            MeshKit.Child(flower, "Ring", MeshKit.Arc(R * 0.36f, R * 0.42f, 0f, Tunnel.TwoPi, 36, 1.6f), Look.Glow(HeartColor, 1.2f), new Vector3(0, 0, 0.2f), Vector3.zero);

            heartT = NewNode("Heart");
            heartT.localPosition = new Vector3(0, 0, -0.4f);
            MeshKit.Child(heartT, "Orb", MeshKit.Ico(R * 0.28f, 1, 0.08f, 3), Look.Glow(HeartColor, 2.4f), Vector3.zero, Vector3.zero);
            MeshKit.Child(heartT, "Halo", MeshKit.Circle(R * 0.34f, 40), Look.Glow(Color.white, 1.4f), new Vector3(0, 0, 0.4f), Vector3.zero);
            Core = new Part { Name = "Heart", T = heartT, Hp = 120, Max = 120, Color = HeartColor, Size = 2f };

            // The frost shell that closes over the heart: a jagged ice ball a little larger than it.
            shell = NewNode("Shell");
            shell.localPosition = new Vector3(0, 0, -0.6f);
            MeshKit.Child(shell, "Ice", MeshKit.Ico(R * 0.36f, 1, 0.12f, 11), Look.Lit(new Color(0.78f, 0.9f, 1f), 0.25f), Vector3.zero, Vector3.zero);

            petals = new Transform[PetalCount];
            petalParts = new Part[PetalCount];
            glazeR = new MeshRenderer[PetalCount];
            for (int i = 0; i < PetalCount; i++)
            {
                Transform p = NewNode("Petal" + i);
                // A long faceted blade with a glowing vein, pointing out from the heart.
                MeshKit.Child(p, "Blade", MeshKit.Octa(0.75f, 1.9f, 0.45f), Look.Lit(PetalColor, 0.3f), new Vector3(0, 0.4f, 0), Vector3.zero);
                MeshKit.Child(p, "Vein", MeshKit.Box(new Vector3(0.12f, 2.4f, 0.12f)), Look.Glow(HeartColor, 2f), new Vector3(0, 0.4f, -0.45f), Vector3.zero);
                MeshKit.Child(p, "Tip", MeshKit.Octa(0.25f, 0.25f, 0.2f), Look.Glow(Color.white, 2.6f), new Vector3(0, -1.2f, -0.35f), Vector3.zero);
                GameObject g = MeshKit.Child(p, "Glaze", MeshKit.Octa(0.85f, 2.05f, 0.55f), Look.Glow(GlazeColor, 1.6f), new Vector3(0, 0.4f, -0.05f), Vector3.zero);
                glazeR[i] = g.GetComponent<MeshRenderer>();
                glazeR[i].enabled = false;
                petals[i] = p;
                Part part = AddPart("Petal" + i, p, i * Tunnel.TwoPi / PetalCount, 0.3f, 24, PetalColor, 1.2f, 0.95f);
                part.ZOffset = -0.8f;
                petalParts[i] = part;
            }
            SpinSpeed = 0.3f;
        }

        protected override void Animate(float dt)
        {
            flower.localRotation = Quaternion.Euler(0, 0, Spin * Mathf.Rad2Deg);
            breathe += dt;
            float pulse = 1f + 0.04f * Mathf.Sin(breathe * 2.2f);
            flower.localScale = Vector3.one * pulse;
            heartT.localRotation = Quaternion.Euler(breathe * 30f, breathe * 47f, 0);

            // The glaze: petals shrug off shots while it's on, and show it by turning white.
            glaze = Mathf.MoveTowards(glaze, glazeTarget, dt * 3f);
            bool glazed = glaze > 0.5f;
            for (int i = 0; i < PetalCount; i++)
            {
                Part p = petalParts[i];
                if (!p.Alive) continue;
                p.Targetable = !glazed;
                glazeR[i].enabled = glazed;
            }

            // The shell over the heart: shut while petals live, then it opens and closes on its own rhythm.
            shellK = Mathf.MoveTowards(shellK, shellClosed ? 1f : 0f, dt * 2.5f);
            shell.localScale = Vector3.one * Mathf.Max(0.001f, shellK);
            shell.gameObject.SetActive(shellK > 0.01f);
            shell.localRotation = Quaternion.Euler(0, 0, -breathe * 20f);
            CoreOpen = !AnyPartAliveIgnoringGlaze() && shellK < 0.2f;

            for (int i = 0; i < PetalCount; i++)
            {
                if (petals[i] == null || !petalParts[i].Alive) continue;
                // Petals curl in slightly as the bloom breathes.
                petals[i].localScale = new Vector3(1f, 1f + 0.06f * Mathf.Sin(breathe * 2.2f + i), 1f);
            }
        }

        bool AnyPartAliveIgnoringGlaze()
        {
            foreach (Part p in Parts) if (p.Alive) return true;
            return false;
        }

        protected override void OnPartDestroyed(Part p)
        {
            Effects.I.Burst(PartPos(p), GlazeColor, 2.2f, 26);
            SpinSpeed = Mathf.Sign(SpinSpeed) * (Mathf.Abs(SpinSpeed) + 0.06f);
            if (!AnyPartAliveIgnoringGlaze())
            {
                glazeTarget = 0f;
                shellClosed = false;
                AudioHub.I.Play(Sfx.Warning, 0.6f, 1.4f);
                Juice.I.Shake(0.5f);
            }
        }

        IEnumerator Glaze(float seconds)
        {
            glazeTarget = 1f;
            AudioHub.I.Play(Sfx.Ping, 0.6f, 0.6f);
            yield return Wait(seconds);
            glazeTarget = 0f;
        }

        Vector3 PetalTip(Part p) => PartPos(p) + new Vector3(0, 0, -0.5f);

        protected override IEnumerator Fight()
        {
            yield return Wait(0.6f);
            while (AnyPartAliveIgnoringGlaze())
            {
                Part shooter = RandomLivePart() ?? FirstLivePetal();
                if (shooter != null) yield return AimedBurst(() => PetalTip(shooter), 4, 0.18f, 17f, () => !shooter.Alive);
                yield return Wait(0.8f);
                yield return RingVolley(12, 70f, 11f);
                yield return Wait(0.9f);
                if (!AnyPartAliveIgnoringGlaze()) break;
                // Glaze over and spit icicles from every petal at once while it's safe to.
                StartCoroutine(Glaze(1.6f));
                for (int k = 0; k < 3; k++)
                {
                    foreach (Part p in petalParts)
                        if (p.Alive && PlayerReady) G.Shots.FireEnemy(PetalTip(p), p.WorldAngle(Spin), 13f, 1f);
                    yield return Wait(0.35f);
                }
                yield return Wait(0.9f);
                if (Random.value < 0.4f) SpinSpeed = -SpinSpeed;
            }

            // The heart is cracked open: it freezes over again and again, and sweeps a blizzard round the ring.
            while (true)
            {
                shellClosed = false;
                yield return SpiralStream(16, 0.38f, 0.08f, 14f);
                yield return AimedBurst(() => CentrePos, 4, 0.15f, 20f);
                yield return Wait(0.6f);
                shellClosed = true;
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.5f);
                float start = PlayerReady ? G.Player.Angle + Mathf.PI : Random.value * Tunnel.TwoPi;
                yield return SweepBeam(start, (Random.value < 0.5f ? 1f : -1f) * 0.9f, 1.0f, 2.4f, 0.16f);
                yield return RingVolley(14, 60f, 13f);
                yield return Wait(0.5f);
                SpinSpeed = -SpinSpeed;
            }
        }

        Part FirstLivePetal()
        {
            foreach (Part p in petalParts) if (p.Alive) return p;
            return null;
        }
    }
}
