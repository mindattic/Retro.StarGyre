using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The lava world's boss (RSG-T71): a living volcano risen out of the molten sea. A mountain of black basalt
    /// with a scowling face of glowing eyes, it wears a ring of five magma vents round its rim (the parts, turning
    /// slowly with it, shot by orbiting to them). A vent swells and glows white before it erupts, throwing lava
    /// bombs that arc onto the ring where a blinking mark shows each landing; a bomb can be shot apart in the air,
    /// and where one lands it leaves a burning pool. It also spits fireballs from its vents and pours a stream of
    /// lava round the ring. With the vents gone, the crust plates over its molten heart crack apart and the heart
    /// is open to fire, while it throws everything at once. It dies erupting from every seam and sinks back into
    /// the lava.
    /// </summary>
    public sealed class LavaBoss : Boss
    {
        public override string Title => "THE CALDERA";
        public override string Subtitle => "Living volcano";
        public override float Z => 22f;

        static readonly Color Basalt = new Color(0.14f, 0.1f, 0.1f);
        static readonly Color BasaltLight = new Color(0.25f, 0.17f, 0.15f);
        static readonly Color Molten = new Color(1f, 0.4f, 0.07f);
        static readonly Color WhiteHot = new Color(1f, 0.85f, 0.45f);
        static readonly Color EyeRed = new Color(1f, 0.25f, 0.08f);

        const int VentCount = 5;

        Transform body, face, heart;
        Transform[] plates;
        Vector3[] plateHome, plateOut;
        Transform[] ventMouths;
        float[] ventCharge;
        Part[] vents;
        float open, bob, sink;

        readonly List<LavaBomb> bombs = new List<LavaBomb>(24);

        protected override void Build()
        {
            // The mountain: everything under one node so it can heave and, at the end, sink.
            body = NewNode("Body");
            MeshKit.Child(body, "Mountain", MeshKit.Ico(1f, 1, 0.22f, 3), Look.Lit(Basalt, 0.05f), new Vector3(0f, -6f, 14f), Vector3.zero).transform.localScale = new Vector3(19f, 13f, 12f);
            MeshKit.Child(body, "Shoulder L", MeshKit.Ico(1f, 1, 0.3f, 1), Look.Lit(BasaltLight), new Vector3(-13f, -3f, 12f), Vector3.zero).transform.localScale = new Vector3(7f, 8f, 7f);
            MeshKit.Child(body, "Shoulder R", MeshKit.Ico(1f, 1, 0.3f, 5), Look.Lit(BasaltLight), new Vector3(13f, -3f, 12f), Vector3.zero).transform.localScale = new Vector3(7f, 8f, 7f);
            // The crater on its crown, glowing, smoke and sparks rising from it in Animate.
            MeshKit.Child(body, "Crown", MeshKit.Pyramid(8, 7f, 6f), Look.Lit(BasaltLight), new Vector3(0f, 4f, 16f), Vector3.zero);
            MeshKit.Child(body, "Crater", MeshKit.Prism(8, 1.3f, 0.5f), Look.Glow(WhiteHot, 2.6f), new Vector3(0f, 9.1f, 16f), new Vector3(90f, 0f, 0f));
            // Lava seams running down its face and flanks.
            Material seam = Look.Glow(Molten, 2.2f);
            for (int i = 0; i < 9; i++)
            {
                float x = -12f + i * 3f + Random.Range(-0.8f, 0.8f);
                float y = -4f + Random.Range(-1.5f, 1.5f);
                // On the mountain's front: the ellipsoid's surface at (x, y), a little proud of it.
                float ex = x / 19f, ey = (y + 6f) / 13f;
                float zs = 14f - 12f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - ex * ex - ey * ey)) - 0.15f;
                MeshKit.Child(body, "Seam", MeshKit.Box(new Vector3(0.35f, Random.Range(4f, 8f), 0.2f)), seam, new Vector3(x, y, zs), new Vector3(0f, 0f, Random.Range(-25f, 25f)));
            }

            // The face: a heavy brow and two burning eyes over the heart.
            face = NewNode("Face");
            face.localPosition = new Vector3(0f, 4.4f, 3f);
            MeshKit.Child(face, "Brow", MeshKit.Box(new Vector3(9f, 1.4f, 2f)), Look.Lit(BasaltLight), new Vector3(0f, 0.9f, 0f), new Vector3(0f, 0f, 0f));
            MeshKit.Child(face, "Eye L", MeshKit.Octa(1.1f, 0.5f, 0.3f), Look.Glow(EyeRed, 3.2f), new Vector3(-2.4f, 0f, -0.9f), new Vector3(0f, 0f, -12f));
            MeshKit.Child(face, "Eye R", MeshKit.Octa(1.1f, 0.5f, 0.3f), Look.Glow(EyeRed, 3.2f), new Vector3(2.4f, 0f, -0.9f), new Vector3(0f, 0f, 12f));

            // The heart (the core): a ball of white-hot rock behind four crust plates.
            heart = NewNode("Heart");
            heart.localPosition = new Vector3(0f, 0f, 4f);
            MeshKit.Child(heart, "Glow", MeshKit.Ico(1.9f, 1, 0.12f, 2), Look.Glow(Molten, 2.8f), Vector3.zero, Vector3.zero);
            MeshKit.Child(heart, "Hot", MeshKit.Ico(1.2f, 1, 0f), Look.Glow(WhiteHot, 3.2f), new Vector3(0f, 0f, -0.9f), Vector3.zero);
            Core = new Part { Name = "Heart", T = heart, Hp = 180, Max = 180, Color = Molten, Size = 2.4f };

            plates = new Transform[4];
            plateHome = new Vector3[4];
            plateOut = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                plateHome[i] = new Vector3(0f, 0f, 2.6f) + dir * 1.1f;
                plateOut[i] = new Vector3(0f, 0f, 3.2f) + dir * 4.2f;
                plates[i] = MeshKit.Child(transform, "Plate", MeshKit.Ico(1.6f, 0, 0.28f, i), Look.Lit(i % 2 == 0 ? Basalt : BasaltLight, 0.05f), plateHome[i], new Vector3(0f, 0f, i * 90f)).transform;
                plates[i].localScale = new Vector3(1.2f, 1.2f, 0.55f);
            }

            // The magma vents (the parts) round the rim.
            vents = new Part[VentCount];
            ventMouths = new Transform[VentCount];
            ventCharge = new float[VentCount];
            for (int i = 0; i < VentCount; i++)
            {
                Transform node = NewNode("Vent" + i);
                // Local +Y points at the centre: the vent's mouth gapes inward at the player's ring.
                MeshKit.Child(node, "Cone", MeshKit.Pyramid(6, 1.15f, 1.6f), Look.Lit(BasaltLight, 0.05f), new Vector3(0f, -0.6f, 0f), Vector3.zero);
                MeshKit.Child(node, "Lip", MeshKit.Prism(6, 0.55f, 0.35f), Look.Lit(Basalt), new Vector3(0f, 0.9f, 0f), new Vector3(90f, 0f, 0f));
                ventMouths[i] = MeshKit.Child(node, "Mouth", MeshKit.Prism(6, 0.42f, 0.2f), Look.Glow(Molten, 2.8f), new Vector3(0f, 1.05f, -0.05f), new Vector3(90f, 0f, 0f)).transform;
                MeshKit.Child(node, "Rock", MeshKit.Ico(0.5f, 0, 0.3f, i), Look.Lit(Basalt), new Vector3(0.9f, -0.3f, 0.2f), Vector3.zero);
                vents[i] = AddPart("Vent" + i, node, i * Tunnel.TwoPi / VentCount, 0.24f, 34, Molten, 1.4f, 1f);
                vents[i].ZOffset = -1f;
            }
            SpinSpeed = 0.12f;
        }

        // ---------------------------------------------------------------- per frame

        protected override void Animate(float dt)
        {
            bob += dt;
            body.localPosition = new Vector3(0f, Mathf.Sin(bob * 0.6f) * 0.35f - sink, 0f);
            face.localPosition = new Vector3(0f, 4.4f + body.localPosition.y, 3f);
            heart.localPosition = new Vector3(0f, body.localPosition.y * 0.5f, 4f);

            // The heart throbs; the plates crack apart once the vents are gone.
            float beat = 1f + 0.08f * Mathf.Pow(Mathf.Abs(Mathf.Sin(bob * (CoreOpen ? 3.4f : 2f))), 4f);
            heart.localScale = Vector3.one * beat;
            open = Mathf.MoveTowards(open, CoreOpen ? 1f : 0f, dt * 0.7f);
            for (int i = 0; i < plates.Length; i++)
            {
                plates[i].localPosition = Vector3.Lerp(plateHome[i], plateOut[i], Tunnel.EaseOut(open)) + new Vector3(0f, heart.localPosition.y, 0f);
                plates[i].localRotation = Quaternion.Euler(0f, 0f, i * 90f + open * 25f);
            }

            // Vents: swell and whiten while charging.
            for (int i = 0; i < VentCount; i++)
            {
                ventCharge[i] = Mathf.MoveTowards(ventCharge[i], 0f, dt * 1.4f);
                float c = ventCharge[i];
                ventMouths[i].localScale = new Vector3(1f + c * 0.7f, 1f + c * 0.7f, 1f + c * 2f);
            }

            // Sparks out of the crater.
            if (Random.value < dt * 8f)
                Effects.I.Sparks(transform.position + new Vector3(Random.Range(-2f, 2f), 9f - sink, 16f), Random.value < 0.5f ? Molten : WhiteHot, 1);
        }

        // ---------------------------------------------------------------- attacks

        protected override IEnumerator Fight()
        {
            yield return Wait(0.8f);
            int cycle = 0;
            while (true)
            {
                cycle++;
                bool armed = AnyPartAlive;
                yield return Eruption(armed ? 4 : 6, armed ? 1.5f : 1.25f);
                yield return Wait(armed ? 0.9f : 0.55f);

                if (armed)
                {
                    Part p = RandomLivePart();
                    if (p != null)
                    {
                        Charge(p);
                        yield return Wait(0.45f);
                        if (p.Alive) yield return AimedBurst(() => PartPos(p), 3, 0.22f, 15f, () => !p.Alive);
                    }
                }
                else
                {
                    yield return SpiralStream(18, 0.42f, 0.08f, 13f, () => HeartPos);
                }
                yield return Wait(armed ? 0.8f : 0.5f);

                if (!armed || cycle % 2 == 0)
                {
                    // A stream of lava pouring round the ring.
                    float start = PlayerReady ? G.Player.Angle + Mathf.PI : Random.value * Tunnel.TwoPi;
                    yield return SweepBeam(start, (Random.value < 0.5f ? 1f : -1f) * (armed ? 0.75f : 1f), 1.1f, armed ? 2.3f : 2.9f, 0.14f);
                }
                else
                {
                    yield return RingVolley(14, 64f, 13f);
                }
                if (!armed) yield return RingVolley(18, 58f, 14f);
                yield return Wait(armed ? 0.9f : 0.5f);
            }
        }

        Vector3 HeartPos => heart.position + new Vector3(0f, 0f, -2f);

        void Charge(Part p)
        {
            int i = System.Array.IndexOf(vents, p);
            if (i >= 0) ventCharge[i] = 1f;
        }

        /// <summary>The vents (or, with them gone, the crater) throw lava bombs: the first at the player, the rest
        /// stepped out either side, so a roll gets you clear.</summary>
        IEnumerator Eruption(int count, float flight)
        {
            // Every live vent glows white first.
            foreach (Part p in vents) if (p.Alive) Charge(p);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.6f);
            yield return Wait(0.5f);
            float centre = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
            for (int i = 0; i < count; i++)
            {
                int k = (i + 1) / 2;
                float side = i % 2 == 0 ? 1f : -1f;
                float a = centre + side * k * 0.6f + Random.Range(-0.06f, 0.06f);
                Part p = RandomLivePart();
                Vector3 from = p != null ? PartPos(p) : transform.position + new Vector3(Random.Range(-2f, 2f), 9f - sink, 16f);
                Throw(from, a, flight + Random.Range(-0.1f, 0.15f), i % 3 == 0);
                Effects.I.Burst(from, Molten, 1.2f, 8, false);
                AudioHub.I.Play(Sfx.Boom, 0.45f, 0.65f);
                Juice.I.Shake(0.08f);
                yield return Wait(0.22f);
            }
        }

        void Throw(Vector3 from, float angle, float flight, bool big)
        {
            for (int i = bombs.Count - 1; i >= 0; i--) if (bombs[i] == null || bombs[i].Dead) bombs.RemoveAt(i);
            LavaBomb b = LavaBomb.Lob(G.HazardRoot, from, Tunnel.Wrap(angle), flight, big);
            G.AddHazard(b);
            bombs.Add(b);
        }

        protected override void OnPartDestroyed(Part p)
        {
            Effects.I.Burst(PartPos(p), Molten, 2.4f, 16, false);
            Effects.I.Burst(PartPos(p), new Color(0.12f, 0.09f, 0.08f), 2f, 10, false);
            Juice.I.Shake(0.3f);
            if (!AnyPartAlive)
            {
                CoreOpen = true;
                SpinSpeed = 0.2f;
                AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
                G.ShowBanner("", "Its heart is open", 1.8f);
            }
        }

        // ---------------------------------------------------------------- death

        /// <summary>It erupts from every seam, then a last blast out of the crater, and it sinks into the lava.</summary>
        protected override IEnumerator DeathSequence()
        {
            MarkDying();
            G.Shots.ClearEnemyShots();
            foreach (LavaBomb b in bombs) if (b != null && !b.Dead) b.Remove();
            bombs.Clear();
            float t = 0f;
            while (t < 2.6f)
            {
                Vector3 at = transform.position + new Vector3(Random.Range(-13f, 13f), Random.Range(-8f, 8f), Random.Range(2f, 18f));
                Effects.I.Burst(at, Random.value < 0.6f ? Molten : WhiteHot, Random.Range(2f, 4f), 14, false);
                if (Random.value < 0.4f) Effects.I.Burst(at + Vector3.up * 2f, new Color(0.1f, 0.08f, 0.07f), Random.Range(2f, 3.5f), 8, false);
                AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.45f, 0.75f));
                Juice.I.Shake(0.3f);
                float step = Random.Range(0.1f, 0.2f);
                t += step;
                yield return new WaitForSeconds(step);
            }
            // The last eruption, and it goes down.
            Effects.I.Burst(transform.position + new Vector3(0f, 9f, 16f), WhiteHot, 9f, 48, false);
            Effects.I.Burst(HeartPos, Molten, 7f, 40, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(1f);
            Juice.I.Flash(new Color(1f, 0.55f, 0.2f), 0.8f);
            Juice.I.HitStop(0.12f);
            Vfx.I.Fireball(HeartPos, 4.5f, Molten);
            Breakup.I.Wreck(heart, HeartPos, Vector3.zero, 1.8f, 1.8f, 0.6f, 14);
            foreach (Transform p in plates) Breakup.I.Wreck(p, HeartPos, Vector3.zero, 1.9f, 2f, 0.5f, 7);
            heart.gameObject.SetActive(false);
            foreach (Transform p in plates) p.gameObject.SetActive(false);
            float s = 0f;
            while (s < 1.4f)
            {
                s += Time.deltaTime;
                sink = Tunnel.EaseInOut(s / 1.4f) * 30f;
                body.localPosition = new Vector3(0f, -sink, 0f);
                face.localPosition = new Vector3(0f, 4.4f - sink, 3f);
                if (Random.value < 0.3f) Effects.I.Sparks(transform.position + new Vector3(Random.Range(-12f, 12f), -10f, Random.Range(2f, 16f)), Molten, 2);
                yield return null;
            }
            Finish();
        }
    }
}
