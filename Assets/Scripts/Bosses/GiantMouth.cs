using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Tidefall's boss (RSG-T58): the mouth of the great sea eel, rising out of the deep. A lumpy rim of lips and
    /// inward fangs turns slowly around a pair of toothed jaws. Four glowing gill sacs on the rim are its weak
    /// spots; when the jaws gape, its glowing gullet (the core) is open to fire. It inhales (a sweeping undertow
    /// of debris shots), spits ring volleys with one gap, and lunges with a snapping bite. Beaten, it doesn't
    /// explode: it surges forward and its jaws close over the view - you are swallowed (sector 6 starts inside).
    /// </summary>
    public sealed class GiantMouth : Boss
    {
        public override string Title => "THE GREAT MOUTH";
        public override string Subtitle => "Burst its gills, then fire down its throat";
        protected override float Toughness => 2.2f;
        public override float Z => 20f;

        Transform rim, gullet, throat, jawTop, jawBottom;
        Transform[] gillSacs;
        float open, lunge, lungeTarget, dieT;
        bool swallowStarted;

        readonly Color flesh = new Color(0.3f, 0.22f, 0.3f);
        readonly Color gum = new Color(0.55f, 0.28f, 0.36f);
        readonly Color bone = new Color(0.93f, 0.9f, 0.8f);
        readonly Color gill = new Color(0.35f, 1f, 0.85f);
        readonly Color craw = new Color(1f, 0.38f, 0.55f);

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);

            // The gullet behind it all, dark and deep, with the glowing throat (the core) inside.
            gullet = NewNode("Gullet");
            MeshKit.Child(gullet, "Tube", MeshKit.Prism(10, R * 0.82f, 4f), Look.Lit(new Color(0.14f, 0.08f, 0.12f), 0.05f), new Vector3(0f, 0f, 2.6f), Vector3.zero);
            throat = NewNode("Throat");
            throat.localPosition = new Vector3(0f, 0f, 1.2f);
            MeshKit.Child(throat, "Craw", MeshKit.Ico(R * 0.27f, 1, 0.12f, 5), Look.Glow(craw, 2.4f), Vector3.zero, Vector3.zero);
            MeshKit.Child(throat, "Uvula", MeshKit.Octa(R * 0.08f, R * 0.18f, R * 0.08f), Look.Glow(new Color(1f, 0.7f, 0.75f), 2.8f), new Vector3(0f, R * 0.24f, -0.8f), Vector3.zero);
            Core = new Part { Name = "Throat", T = throat, Hp = 130, Max = 130, Color = craw, Size = 2.2f };

            // The rim: fleshy lumps and big inward fangs, spaced to leave room for the gill sacs (the Parts).
            rim = NewNode("Rim");
            Material lip = Look.Lit(flesh, 0.04f);
            Material fang = Look.Lit(bone, 0.05f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Tunnel.TwoPi / 16f + Mathf.PI / 16f;
                Vector3 at = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.98f;
                GameObject lump = MeshKit.Child(rim, "Lip" + i, MeshKit.Ico(R * 0.16f, 1, 0.28f, i % 6), lip, at, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                lump.transform.localScale = new Vector3(1.4f, 0.9f, 1.1f);
                if (i % 4 == 1 || i % 4 == 2)
                {
                    // Apex +Y turned to point at the centre, like everything that faces in.
                    GameObject f = MeshKit.Child(rim, "Fang" + i, MeshKit.Pyramid(4, 0.42f, 1.7f), fang, at * 0.9f + new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f));
                    f.transform.localScale = new Vector3(1f, i % 4 == 1 ? 1.15f : 0.85f, 1f);
                }
            }

            // Two jaws meeting across the middle, their teeth interlocking when shut.
            jawTop = NewNode("Jaw Top");
            jawBottom = NewNode("Jaw Bottom");
            Material plate = Look.Lit(gum, 0.04f);
            MeshKit.Child(jawTop, "Plate", MeshKit.Arc(0f, R * 0.74f, 0f, Mathf.PI, 10, 1.1f), plate, Vector3.zero, Vector3.zero);
            MeshKit.Child(jawBottom, "Plate", MeshKit.Arc(0f, R * 0.74f, Mathf.PI, Mathf.PI, 10, 1.1f), plate, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 7; i++)
            {
                float x = (i - 3f) / 3f * R * 0.6f;
                MeshKit.Child(jawTop, "Tooth" + i, MeshKit.Pyramid(4, 0.3f, 1.0f), fang, new Vector3(x, 0.15f, -0.7f), new Vector3(0f, 0f, 180f));
                if (i < 6)
                    MeshKit.Child(jawBottom, "Tooth" + i, MeshKit.Pyramid(4, 0.28f, 0.9f), fang, new Vector3(x + R * 0.1f, -0.15f, -0.7f), Vector3.zero);
            }

            // The weak spots: four gill sacs on the rim, pulsing.
            gillSacs = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Transform g = NewNode("Gill" + i);
                MeshKit.Child(g, "Sac", MeshKit.Ico(0.75f, 1, 0.1f, i), Look.Glow(gill, 1.9f), Vector3.zero, Vector3.zero);
                for (int k = 0; k < 3; k++)
                    MeshKit.Child(g, "Slit" + k, MeshKit.Box(new Vector3(1.1f, 0.09f, 0.2f)), Look.Lit(new Color(0.08f, 0.2f, 0.18f)), new Vector3(0f, -0.3f + k * 0.3f, -0.65f), Vector3.zero);
                gillSacs[i] = g;
                AddPart("Gill" + i, g, i * Mathf.PI * 0.5f + Mathf.PI * 0.25f, 0.32f, 18, gill, 1.3f, 1.0f).ZOffset = -0.8f;
            }
            SpinSpeed = 0.12f;
        }

        protected override void Animate(float dt)
        {
            float R = Tunnel.ConeRadius(Z);
            if (State == St.Dying) { Swallow(dt, R); return; }

            lunge = Mathf.MoveTowards(lunge, lungeTarget, dt * 22f);
            open = Mathf.MoveTowards(open, CoreOpen ? 1f : 0f, dt * 3f);
            Pose(-lunge, Tunnel.EaseInOut(open), R);

            // The gills breathe.
            for (int i = 0; i < gillSacs.Length; i++)
            {
                float s = 1f + Mathf.Sin(FightTime * 3.4f + i * 1.7f) * 0.12f;
                gillSacs[i].localScale = new Vector3(s, s, s);
            }
            throat.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(FightTime * 2f) * 12f);
        }

        /// <summary>Place the moving pieces: z is how far it has come toward the camera (negative), o how wide the jaws gape.</summary>
        void Pose(float z, float o, float R)
        {
            rim.localPosition = new Vector3(0f, 0f, z);
            rim.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            gullet.localPosition = new Vector3(0f, 0f, z);
            throat.localPosition = new Vector3(0f, 0f, z + 1.2f);
            jawTop.localPosition = new Vector3(0f, R * 0.62f * o, z - 1.0f);
            jawBottom.localPosition = new Vector3(0f, -R * 0.62f * o, z - 1.0f);
            jawTop.localRotation = Quaternion.Euler(-38f * o, 0f, 0f);
            jawBottom.localRotation = Quaternion.Euler(38f * o, 0f, 0f);
        }

        /// <summary>
        /// The end (RSG-T58): instead of blowing apart, it gapes, surges at the camera and shuts its jaws over the
        /// view, holding the screen dark - the ride goes on inside it. Runs from Animate while the base class plays
        /// its own death sequence, which ends the fight once the jaws are shut.
        /// </summary>
        void Swallow(float dt, float R)
        {
            if (!swallowStarted)
            {
                swallowStarted = true;
                foreach (Part p in Parts) if (p.T != null) p.T.gameObject.SetActive(false);
                AudioHub.I.Play(Sfx.Roll, 1f, 0.35f);
            }
            dieT += dt;
            // Gape wide first, then shut fast as it reaches the camera.
            float gape = dieT < 0.6f ? Tunnel.EaseOut(dieT / 0.6f) * 1.3f
                       : dieT < 1.6f ? 1.3f
                       : 1.3f * (1f - Tunnel.EaseInOut((dieT - 1.6f) / 0.45f));
            // Surge: slow, then lunging through the camera plane (the camera is 36 units in front of it).
            float u = Mathf.Clamp01((dieT - 0.25f) / 1.7f);
            float surge = u * u * u * 40f;
            Pose(-surge, gape, R);
            if (dieT > 0.3f && dieT < 2f) Juice.I.Shake(0.05f);
            if (dieT >= 1.95f)
            {
                if (dieT - dt < 1.95f)
                {
                    AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.45f);
                    Juice.I.Shake(0.8f);
                }
                Juice.I.Flash(Color.black, 1f);   // swallowed: dark until the next sector begins
            }
        }

        /// <summary>No explosion: the swallow plays out in Animate, then it's done (RSG-T58).</summary>
        protected override IEnumerator DeathSequence()
        {
            MarkDying();
            G.Shots.ClearEnemyShots();
            yield return new WaitForSeconds(2.35f);
            Finish();
        }

        protected override void OnPartDestroyed(Part p)
        {
            Juice.I.Shake(0.3f);
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.6f);
            if (!AnyPartAlive) SpinSpeed = 0.28f;
        }

        /// <summary>The undertow: it breathes in, and a current of debris sweeps around the ring from one side.</summary>
        IEnumerator Inhale()
        {
            AudioHub.I.Play(Sfx.Warning, 0.4f, 0.5f);
            CoreOpen = true;          // the jaws part to breathe in
            float pull = (Random.value < 0.5f ? -1f : 1f) * 1.1f;   // the undertow drags you round one way
            float t = 0f, nextDebris = 0f;
            while (t < 1.1f)
            {
                t += Time.deltaTime;
                if (PlayerReady) G.Player.Drift(pull * Mathf.Sin(Mathf.Clamp01(t / 1.1f) * Mathf.PI), Time.deltaTime);
                nextDebris -= Time.deltaTime;
                if (nextDebris <= 0f)
                {
                    // Debris drawn in toward the throat.
                    nextDebris = 0.06f;
                    float a = Random.value * Tunnel.TwoPi;
                    Effects.I.Sparks(Tunnel.Point(a, CurrentZ - 6f, 1.1f), new Color(0.6f, 0.85f, 1f), 2);
                }
                yield return null;
            }
            CoreOpen = false;
            yield return SpiralStream(AnyPartAlive ? 14 : 20, 0.36f, 0.07f, 13f, () => CentrePos + new Vector3(0f, 0f, -lunge - 1f));
        }

        IEnumerator Bite()
        {
            lungeTarget = 9f;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.45f);
            yield return Wait(0.45f);
            // Snap: a fast close-range volley from the teeth.
            Juice.I.Shake(0.3f);
            yield return RingVolley(AnyPartAlive ? 10 : 14, 60f, 16f, PlayerReady ? G.Player.Angle + Random.Range(-0.6f, 0.6f) : (float?)null);
            yield return Wait(0.35f);
            lungeTarget = 0f;
            yield return Wait(0.6f);
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.6f);
            while (true)
            {
                yield return Inhale();
                yield return Wait(0.5f);
                yield return RingVolley(AnyPartAlive ? 11 : 14, 70f, 12f);
                yield return Wait(0.8f);
                // Gaping: the throat is open to fire.
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.35f, 0.8f);
                yield return Wait(AnyPartAlive ? 2.6f : 4f);
                if (!AnyPartAlive) yield return RingVolley(12, 70f, 13f);
                CoreOpen = false;
                yield return Wait(0.5f);
                yield return Bite();
                Part sac = RandomLivePart();
                if (sac != null) yield return AimedBurst(() => PartPos(sac), 3, 0.22f, 16f, () => !sac.Alive);
                yield return Wait(0.8f);
            }
        }
    }
}
