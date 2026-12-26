using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Thornmother's second form (RSG-T313): she was the bud of something. The heart pushes out of the hollow on a stalk and takes the face off
    /// her as it comes; the breastplates stand round it as petals, and from between them six blades unroll, each as long as the way to the ring. Her
    /// young climb to the ends of the limbs you cut and open there. Three at a time they hang over the ring and sow it: what
    /// is cut before it has sown sows nothing. Then the flower opens, comes down and turns, blades through the ring, with its heart bare in the middle:
    /// ride round between two of them.
    /// </summary>
    public sealed partial class Thornmother
    {
        const int Blades = 6;
        const float Long = 8.6f;
        static readonly Vector3 BloomAt = new Vector3(0f, 0.1f, -4.3f);
        readonly Part[] pods = new Part[Young];
        readonly float[] gapes = new float[Young];
        readonly Transform[] blades = new Transform[Blades], tips = new Transform[Blades];
        readonly Quaternion[] held = new Quaternion[Blades];
        readonly float[] grown = new float[Blades];
        readonly float[] over = new float[Limbs];           // where each limb holds its pod, and how far it is out there
        readonly float[] sent = new float[Limbs];
        readonly bool[] sowing = new bool[Limbs], seated = new bool[Limbs];
        Transform stalk;
        Flower flower;
        float spread, spreadTo, swell, spun;
        bool blooming, bloomed;

        public override bool HasSecond => true;
        protected override int SecondCore => 74;
        protected override float SecondUptime => 0.42f;

        void BuildSecond()
        {
            stalk = Joint(trunk, "Stalk", HeartAt);
            // It grows along its own z: a rope of muscle in four strands, with collars of thorn.
            for (int k = 0; k < 4; k++)
            {
                var path = new Vector3[7];
                for (int n = 0; n < path.Length; n++) path[n] = Forge.Polar(k * Mathf.PI * 0.5f + n * 0.5f, Mathf.Lerp(0.75f, 0.42f, n / 6f), 1f - n * 0.6f);
                Bit(stalk, "Strand", Foundry.Rod("thorn stalk strand" + k, 7, 0.36f, 0.24f, path), k % 2 == 0 ? flesh : dark);
            }
            for (int k = 0; k < 9; k++) Bit(stalk, "Thorn", Foundry.Rod("thorn stalk thorn", 5, 0.13f, 0f, Vector3.zero, P(0f, 0.4f, 0.1f), P(0f, 0.75f, 0.5f)), thorn, Forge.Polar(k * 2.4f, 0.62f, 0.3f - k * 0.3f), P(0f, 0f, k * 137.5f - 90f));
            Kitbash.Join(stalk);

            for (int i = 0; i < Blades; i++)
            {
                Transform t = blades[i] = Joint(organ, "Blade", Forge.Polar(Seat(i), 0.95f, 0.55f)), e = tips[i] = Joint(t, "Blade end", P(0f, 0f, Long * 0.5f));
                float h = Long * 0.5f, w = 0.95f + 0.12f * Mathf.Sin(i * 2.3f);
                Bit(t, "Blade", Foundry.Hull("thorn blade" + i, Rib(-0.3f, 0.3f, 0.34f, 0.1f), Rib(0.5f, 0.55f, 0.3f, 0.09f), Rib(h * 0.6f, w, 0.24f, 0.07f, 0.04f), Rib(h + 0.1f, w * 0.94f, 0.2f, 0.06f)), shell);
                Bit(e, "Blade", Foundry.Hull("thorn blade end" + i, Rib(-0.1f, w * 0.9f, 0.19f, 0.06f), Rib(h * 0.45f, w * 0.8f, 0.16f, 0.05f, -0.03f), Rib(h * 0.85f, w * 0.4f, 0.1f, 0.03f, -0.12f), Rib(h, 0.05f, 0.04f, 0.01f, -0.22f)), shell);
                Bit(t, "Keel", Foundry.Rod("thorn blade keel", 6, 0.2f, 0.13f, P(0f, 0.12f, -0.2f), P(0f, 0.2f, h * 0.5f), P(0f, 0.14f, h)), thorn);
                Bit(e, "Keel", Foundry.Rod("thorn blade end keel", 6, 0.13f, 0f, P(0f, 0.14f, 0f), P(0f, 0.12f, h * 0.5f), P(0f, -0.16f, h * 1.04f)), thorn);
                Bit(t, "Lining", Foundry.Hull("thorn blade lining", Rib(0.3f, 0.3f, 0.1f, 0.03f), Rib(h * 0.6f, 0.52f, 0.1f, 0.03f), Rib(h + 0.1f, 0.46f, 0.08f, 0.02f)), flesh, P(0f, -0.12f, 0f));
                Bit(e, "Lining", Foundry.Hull("thorn blade end lining", Rib(0f, 0.46f, 0.08f, 0.02f), Rib(h * 0.7f, 0.2f, 0.06f, 0.02f, -0.05f)), flesh, P(0f, -0.1f, 0f));
                // Teeth down both edges, raked to the tip.
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 7; k++)
                    {
                        bool far = k > 2;
                        Bit(far ? e : t, "Tooth", Foundry.Rod("thorn blade tooth" + s, 5, 0.11f, 0f, Vector3.zero, P(s * 0.22f, 0f, 0.12f), P(s * 0.38f, -0.03f, 0.48f)), thorn, P(s * w * (far ? 0.42f - 0.035f * (k - 3) : 0.3f + 0.07f * k), 0f, far ? (k - 3) * h * 0.21f : 1.2f + k * h * 0.27f)).localScale = Vector3.one * (0.8f + 0.35f * Mathf.Abs(Mathf.Sin(k * 2.1f + i)));
                    }
                Kitbash.Join(e);
                Kitbash.Join(t, e);
            }
            for (int i = 0; i < Young; i++)
            {
                Part p = pods[i] = WeakPoint("Pod " + (i + 1), LimbAt[i] * Mathf.Deg2Rad, 0.4f, 9, Ember, 0.8f, -4f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Lamp(p.T, Foundry.Lathe("thorn pod grub", 9, new Vector2(-0.55f, 0.02f), new Vector2(-0.4f, 0.24f), new Vector2(0f, 0.4f), new Vector2(0.45f, 0.26f), new Vector2(0.6f, 0.03f)), Vector3.zero);
                for (int k = 0; k < 5; k++) Bit(p.T, "Fold", Foundry.Rod("thorn pod fold", 5, 0.09f, 0.02f, P(0f, 0.42f, 0.5f), P(0f, 0.55f, 0f), P(0f, 0.34f, -0.55f)), flesh, Vector3.zero, P(0f, 0f, k * 72f));
                Ride(p, Joint(young[i].T, "Pod Heart", P(0f, -0.72f, 0.75f)));
                int n = i;
                Guard(new When(_ => gapes[n] > 0.6f), p);
                over[i] = LimbAt[i] * Mathf.Deg2Rad;
            }
        }

        static float Seat(int i) => (i + 0.5f) * Tunnel.TwoPi / Blades;

        protected override void PoseSecond(float dt)
        {
            if (!bloomed)
            {
                Show(stalk, false);
                foreach (Transform t in blades) Show(t, false);
                foreach (Part p in pods) Show(p.T, false);
                return;
            }
            spread = Mathf.MoveTowards(spread, spreadTo, dt * 1.5f);
            float open = Tunnel.EaseInOut(spread);
            bool dying = State == St.Dying;
            if (dying) { spreadTo = 0.25f; foreach (Part p in pods) Show(p.T, false); }
            stalk.localScale = new Vector3(0.6f + 0.4f * swell, 0.6f + 0.4f * swell, Mathf.Max(0.02f, swell));
            stalk.localRotation = Quaternion.LookRotation(HeartAt - organ.localPosition + P(0f, 0f, 0.05f), Vector3.up);
            PoseBlades(open, dt);
            for (int i = 0; i < Young; i++)
            {
                Shell y = young[i];
                if (y.T == null || y.Lost || dying) continue;
                gapes[i] = Mathf.MoveTowards(gapes[i], sowing[i] ? 1f : 0f, dt * 3f);
                y.Lid.Aim = 46f * gapes[i] + (seated[i] ? 3f * Mathf.Sin(clock * 5f + i) : 0f);
                y.Sway.Aim = 4f * Mathf.Sin(clock * 1.3f + i * 1.3f);
                for (int s = 0; s < 2; s++) y.Legs[s].Aim = Mathf.Lerp(seated[i] ? 60f : 118f, 6f, gapes[i]) + 9f * Mathf.Sin(clock * 6f + i + s * 2f) * gapes[i];
            }
            if (dying) return;
            for (int i = 0; i < Plates; i++)
            {
                if (plates[i].T == null) continue;
                plates[i].Aim = Mathf.Lerp(76f, 6f, open) + 5f * Mathf.Sin(clock * 1.9f - i * 1.05f);
            }
            float sway = Mathf.Sin(clock * 0.55f);
            keel.Shift = P(0.3f * sway, 0.25f * Mathf.Sin(clock * 1.1f), 0f);
            keel.Lean = P(3f * Mathf.Sin(clock * 0.8f), 5f * sway, 0f);
            brood.Bend = P(-34f + 10f * Mathf.Sin(clock * 0.6f), 14f * Mathf.Sin(clock * 0.37f), 0f);
            for (int i = 0; i < Limbs; i++) PosePodLimb(i, dt);
        }

        /// <summary>Folded back along her in the bud; a star when it opens; and laid down through the ring while it turns.</summary>
        void PoseBlades(float open, float dt)
        {
            float down = flower != null && !flower.Dead ? flower.Lowered : 0f;
            spun = down > 0f ? flower.Turned : Mathf.Lerp(spun, 0f, 1f - Mathf.Exp(-dt));
            for (int i = 0; i < Blades; i++)
            {
                Transform t = blades[i];
                if (t == null) continue;
                float rest = Seat(i) + spun + 0.06f * Mathf.Sin(clock * 0.9f + i), a = down > 0f ? flower.Angle(i) : rest;
                t.localPosition = Forge.Polar(rest, 0.95f, 0.55f);
                Vector3 way = Forge.Polar(rest, 1f, Mathf.Lerp(1.7f, 0.12f, open) + 0.08f * Mathf.Sin(clock * 1.7f - i)).normalized;
                if (down > 0f)
                {
                    // Raised toward you while the marks blink, and then flat through the ring.
                    Vector3 through = (Forge.Polar(a, 9.8f, -0.3f) - t.position).normalized, lifted = (Forge.Polar(a, 9f, t.position.z + 1.5f) - t.position).normalized;
                    way = Vector3.Slerp(way, Vector3.Slerp(lifted, through, flower.Down), down).normalized;
                }
                Quaternion to = Quaternion.LookRotation(way, Vector3.forward);
                held[i] = held[i] == default ? to : Quaternion.Slerp(held[i], to, 1f - Mathf.Exp(-dt * Mathf.Lerp(5f, 60f, down)));
                t.rotation = held[i];
                // The end is always a little late.
                tips[i].localRotation = Quaternion.Euler(Mathf.Lerp(-26f, 0f, Mathf.Max(open, down)) * (1f - down) + 5f * Mathf.Sin(clock * 1.7f - i - 0.7f) * (1f - down), 0f, 0f);
                t.localScale = new Vector3(Mathf.Sqrt(Mathf.Max(0.01f, grown[i])), Mathf.Sqrt(Mathf.Max(0.01f, grown[i])), Mathf.Max(0.02f, grown[i]));
            }
        }

        /// <summary>The limb carries its pod out over the lane it is going to sow; the rest of the time it is folded beside her.</summary>
        void PosePodLimb(int i, float dt)
        {
            Limb l = limbs[i];
            sent[i] = Mathf.MoveTowards(sent[i], sowing[i] ? 1f : 0f, dt * (sowing[i] ? 1.7f : 1.1f));
            float wave = clock * 0.95f - l.Seed, u = Tunnel.EaseInOut(sent[i]), back = blooming ? 1f : 0f;
            Vector3 home = trunk.TransformPoint(l.Out * (5.4f + 0.3f * Mathf.Sin(wave) + 1.5f * back) + P(0f, 0f, -2.5f + 6f * back + 0.4f * Mathf.Sin(wave * 1.3f)));
            Vector3 out_ = Forge.Polar(over[i] + 0.02f * Mathf.Sin(wave * 3f), 7.9f, 8.2f);
            Vector3 to = trunk.InverseTransformPoint(Vector3.Lerp(home, out_, u) + Forge.Polar(over[i], 1.4f * Mathf.Sin(Mathf.PI * u)));
            l.Arm.Reach = Vector3.Lerp(l.Arm.Reach, to, 1f - Mathf.Exp(-dt * 9f));
            l.Arm.Elbow = l.Out + P(0f, 0f, 0.8f);
            if (!seated[i] || l.Stump == null) return;
            // It hangs with its open side to you.
            Vector3 up_ = Forge.Polar(over[i], 1f);
            l.Stump.rotation = Quaternion.Slerp(l.Stump.parent.rotation, Quaternion.LookRotation(Vector3.back + up_ * 0.15f, up_), Mathf.Lerp(0.5f, 1f, u));
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(_ => CoreOpen), Core);
            breathing = false;
            foreach (Limb l in limbs)
            {
                l.Hunting = l.Busy = false;
                l.Bite?.Cut();
                if (l.Head != null && l.Head.IsChildOf(trunk)) Bones.Shed(l.Head, l.Out * 4f + Vector3.forward * 7f, 2f);
                l.Arm.Hz = 1.7f; l.Arm.Damp = 0.75f;
            }
            foreach (Skeleton.Hinge h in plates) h.Aim = 0f;
            rattle = 1.6f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.4f);
            var go = new Rehang();
            // She is dead for a moment; then something in the hollow pushes, twice, and the third time comes out.
            for (int k = 0; k < 3; k++)
            {
                int n = k;
                go.At(0.3f + 0.36f * k, () =>
                {
                    foreach (Skeleton.Hinge h in plates) h.Kick(240f + 160f * n);
                    keel.Kick(P(0f, -1f, 1.6f + n), P(14f + 8f * n, 0f, (n % 2 * 2 - 1) * 12f));
                    nod.Kick(-200f);
                    Effects.I.Burst(organ.position, Deep, 1.4f + 0.5f * n, 10, false);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, 0.5f + 0.1f * n);
                    Juice.I.Shake(0.15f + 0.1f * n);
                });
            }
            go.At(1.1f, () =>
            {
                bloomed = true;
                stalk.gameObject.SetActive(true);
                if (neck.T != null) Bones.Shed(neck.T, P(1.6f, 5f, -1.5f), 2.4f);
                Effects.I.Burst(organ.position, Ember, 2.6f, 22, false);
                Vfx.I.Warp(organ.position, Ember, 2.6f);
                AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.7f);
                Juice.I.Shake(0.55f);
            });
            go.Take(organ, trunk, BloomAt, Quaternion.identity, 1.1f, 0.95f, P(0f, 0.5f, 0f));
            for (int i = 0; i < Plates; i++)
            {
                // Each keeps its own side, and turns on its root until it points outward.
                float s = i < 3 ? -1f : 1f, a = (s > 0f ? 60f - (i % 3) * 60f : 120f + (i % 3) * 60f) * Mathf.Deg2Rad;
                Quaternion turn = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + (s > 0f ? 180f : 0f));
                // A plate runs from its root across the heart: seated at the near side, it reaches outward.
                go.Take(plates[i], organ, Forge.Polar(a, 0.85f, 0.3f), turn, 1.15f + 0.07f * i, 1.1f, Forge.Polar(a, 1.6f, -0.8f));
            }
            for (int i = 0; i < Blades; i++)
            {
                int n = i;
                go.At(1.9f + 0.09f * i, () => { blades[n].gameObject.SetActive(true); AudioHub.I.Play(Sfx.Hit, 0.45f, 0.7f + 0.08f * n); });
            }
            for (int i = 0; i < Young; i++)
            {
                // They let go of her belly and are carried off round her side.
                int n = i;
                Shell y = young[i];
                float size = 1.55f;
                go.Take(y.Sway, limbs[i].Stump, P(0f, 0.95f * size, 0.6f), Quaternion.identity, 1.5f + 0.11f * i, 1.25f, P(0f, 1.2f, 1.5f), () =>
                {
                    seated[n] = true;
                    pods[n].T.gameObject.SetActive(true);
                    Effects.I.Burst(y.T.position, Dust, 1.3f, 8, false);
                    limbs[n].Arm.Kick(limbs[n].Out * 4f);
                    y.Lid.Kick(300f);
                    AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
                });
            }
            go.At(3.1f, () =>
            {
                spreadTo = 1f;          // it opens
                AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.45f);
            });
            go.At(3.65f, () =>
            {
                Vfx.I.Warp(organ.position, Ember, 3.4f);
                Effects.I.Shock(organ.position, Ember, 5f);
                AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
                Juice.I.Shake(0.6f); Juice.I.Flash(Ember, 0.2f);
            });
            go.At(4.3f, () => { });
            var first = new float[Young];
            for (int i = 0; i < Young; i++) first[i] = young[i].T.localScale.x;
            yield return go.Run(t =>
            {
                swell = Tunnel.EaseInOut((t - 1.1f) / 0.95f);
                for (int i = 0; i < Blades; i++) grown[i] = Tunnel.EaseInOut((t - 1.9f - 0.09f * i) / 1.1f);
                // They swell as they go; the carrying itself brings them to size one.
                for (int i = 0; i < Young; i++) if (!young[i].Lost) young[i].T.localScale = Vector3.one * Mathf.Lerp(first[i], 1.55f / (Size * 0.95f), Tunnel.EaseInOut((t - 1.5f - 0.11f * i) / 1.25f));
            });
            swell = 1f;
            for (int i = 0; i < Blades; i++) grown[i] = 1f;
            foreach (Part p in pods) p.Targetable = true;
            spreadTo = 0f;
            yield return Wait(0.3f);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            int turns = Halved ? 2 : 1;
            for (int i = 0; i < turns && PodsLeft > 0; i++)
            {
                yield return Sow(i);
                yield return Wait(0.35f);
            }
            yield return Bloom(Halved ? 6.4f : 5.6f);
            yield return Wait(0.5f);
        }

        int PodsLeft { get { int n = 0; foreach (Part p in pods) if (p.Alive) n++; return n; } }
        int turn_;

        /// <summary>Up to three limbs take their pods out over the ring, open them, and sow. Under every one that is still there, a stretch of the ring goes to briar.</summary>
        IEnumerator Sow(int which)
        {
            Warn();
            var with = new List<int>();
            for (int n = 0; n < Limbs && with.Count < 3; n++) { int i = (turn_ + n * 2 + n / 3) % Limbs; if (pods[i].Alive && !with.Contains(i)) with.Add(i); }
            for (int n = 0; n < Limbs && with.Count < Mathf.Min(3, PodsLeft); n++) if (pods[n].Alive && !with.Contains(n)) with.Add(n);
            turn_++;
            float at = G.Player.Angle + (Random.value < 0.5f ? 0.35f : -0.35f), warn = Halved ? 2f : 2.3f, hold = 1.5f;
            var beds = new List<Briar>();
            // The nearest to you is yours to cut; the others go where their limbs can reach, a third of the ring apart.
            with.Sort((x, y) => Mathf.Abs(Tunnel.Delta(limbs[x].Rest, at)).CompareTo(Mathf.Abs(Tunnel.Delta(limbs[y].Rest, at))));
            if (with.Count == 3 && Tunnel.Delta(at, limbs[with[1]].Rest) < Tunnel.Delta(at, limbs[with[2]].Rest)) (with[1], with[2]) = (with[2], with[1]);
            for (int n = 0; n < with.Count; n++)
            {
                int i = with[n];
                over[i] = at + n * Tunnel.TwoPi / 3f;
                sowing[i] = true;
                Briar b = Briar.Create(G.HazardRoot, over[i], 0.62f, warn, hold, shell, thorn, Thorn);
                G.AddHazard(b);
                beds.Add(b);
            }
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                for (int n = 0; n < with.Count; n++) if (!pods[with[n]].Alive) beds[n].Wither();
                yield return null;
            }
            foreach (int i in with) if (pods[i].Alive) { limbs[i].Arm.Kick(Vector3.back * 6f); Effects.I.Burst(PartPos(pods[i]), Dust, 1.6f, 10, false); }
            // Emptied, they hang there open for a while.
            yield return AimedBurst(() => organ.position, Halved ? 4 : 3, 0.3f, 14f);
            yield return Wait(0.8f);
            foreach (int i in with) sowing[i] = false;
            yield return Wait(0.5f);
        }

        /// <summary>The flower opens and comes down on the ring, turning.</summary>
        IEnumerator Bloom(float seconds)
        {
            blooming = true;
            spreadTo = 1f;
            rattle = 1f;
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.4f);
            StartCoroutine(Glide(1.3f, BodyAngle, 0f, 9.6f));
            yield return Wait(0.5f);
            Warn();
            // You are always between two of them.
            flower = Flower.Create(G.HazardRoot, (PlayerReady ? G.Player.Angle : 0f) + Tunnel.TwoPi / Blades, Halved ? 1.25f : 0.95f, Halved ? 0.2f : 0.12f, 1.4f, seconds, Thorn);
            G.AddHazard(flower);
            yield return Wait(0.9f);
            CoreOpen = true;
            yield return Wait(1.2f);
            float left = seconds - 1.4f;
            yield return SpiralStream(Halved ? 16 : 12, 2.4f, 0.16f, 11f, () => organ.position);
            yield return Wait(Mathf.Max(0.2f, left - (Halved ? 16 : 12) * 0.16f));
            CoreOpen = false;
            spreadTo = 0f;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f);
            while (flower != null && !flower.Dead) yield return null;
            yield return Home(1.1f);
            blooming = false;
        }

        void LosePod(int i)
        {
            Shell y = young[i];
            y.Lost = true;
            sowing[i] = false;
            Effects.I.Burst(y.T.position, Deep, 2.2f, 18, false);
            Vfx.I.Fireball(y.T.position, 1.3f, Ember);
            Bones.Shed(y.T, limbs[i].Out * 5f + Vector3.forward * 6f + Vector3.up * 2f, 2.4f);
            limbs[i].Arm.Kick(limbs[i].Out * 8f + Vector3.forward * 8f);
            limbs[i].Arm.Hz = 1.2f; limbs[i].Arm.Damp = 0.4f;
            keel.Kick(-limbs[i].Out * 1.5f, P(0f, limbs[i].Out.x * -30f, limbs[i].Out.x * 30f));
        }

        /// <summary>The bud can't shut on one side any more: two petals are torn off.</summary>
        protected override void OnSecondHalved()
        {
            foreach (int i in new[] { 1, 4 }) if (plates[i].T != null) { Effects.I.Burst(plates[i].T.position, Deep, 1.8f, 12, false); Bones.Shed(plates[i].T, P(i < 3 ? -6f : 6f, 4f, -2f), 2.2f); }
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.7f);
            Bones.Jolt(1.3f);
        }
    }

    /// <summary>
    /// The Thornmother's blades going round through the ring (RSG-T313). Six, evenly set, marked first where they will come down; then they turn, pick up speed,
    /// slow and turn back; and they pinch together two by two and part again, so that no gap keeps its width. What is drawn there is the blades themselves.
    /// </summary>
    public sealed class Flower : Standing
    {
        const int Count = 6;
        const float Fall = 0.22f, Side = 0.5f;
        float at, pace, pinch, way;
        readonly MeshRenderer[] marks = new MeshRenderer[Count];

        public static Flower Create(Transform parent, float at, float pace, float pinch, float warn, float hold, Color color)
        {
            Flower f = New<Flower>(parent, "Flower", warn, hold, true);
            f.at = at - Mathf.PI / Count; f.pace = pace; f.pinch = pinch; f.way = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < Count; i++) f.marks[i] = Mark(f.transform, f.Angle(i), 0.07f);
            return f;
        }

        /// <summary>How far round it has gone: a slow start, one way, and halfway through the other.</summary>
        float Round(float t)
        {
            float run = Mathf.Clamp(t - WarnTime, 0f, Hold), turn = Hold * 0.5f;
            return way * pace * (turn / Mathf.PI) * (1f - Mathf.Cos(run / turn * Mathf.PI)) * 1.35f;
        }
        float AngleAt(int i, float t) => at + i * Tunnel.TwoPi / Count + Round(t) + (i % 2 == 0 ? 1f : -1f) * pinch * Mathf.Sin(Mathf.Clamp(t - WarnTime, 0f, Hold) * 1.7f);
        public float Angle(int i) => AngleAt(i, Age);
        public float Turned => Round(Age);
        /// <summary>How far the flower has turned from its own pose to this, and how far down through the ring the blades are.</summary>
        public float Lowered => Mathf.Min(Tunnel.EaseInOut(Age / Mathf.Max(0.1f, WarnTime - Fall)), 1f - Tunnel.EaseInOut((Age - LiveTo) / 0.4f));
        public float Down => Mathf.Min(Mathf.Pow(Mathf.Clamp01((Age - WarnTime + Fall) / Fall), 2f), 1f - Tunnel.EaseInOut((Age - LiveTo + 0.05f) / 0.35f));

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            p *= Tunnel.RingRadius; hull *= Tunnel.RingRadius;
            if (p.magnitude < 5.6f - hull) return false;
            for (int i = 0; i < Count; i++)
            {
                float a = AngleAt(i, t), c = Mathf.Cos(a), s = Mathf.Sin(a);
                if (p.x * c + p.y * s > 0f && Mathf.Abs(p.y * c - p.x * s) < Side + hull) return true;
            }
            return false;
        }

        protected override void Draw(float dt) { foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink; }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f); Juice.I.Shake(0.35f); }
    }

    /// <summary>
    /// A bed of briar sown on the ring (RSG-T313): shoots creep out both ways from under the pod while it is open, then all of it stands up at once in
    /// hooked canes. Solid. If the pod is cut before that, what has come up withers, and the place stays free.
    /// </summary>
    public sealed class Briar : Standing
    {
        const int Canes = 14;
        const float Up = 0.35f;
        float at, half, dead = -1f;
        readonly Transform[] canes = new Transform[Canes];
        MeshRenderer mark;

        public static Briar Create(Transform parent, float at, float half, float warn, float hold, Material bark, Material thorn, Color color)
        {
            Briar b = New<Briar>(parent, "Briar", warn, hold, true);
            b.at = at; b.half = half;
            b.mark = Mark(b.transform, at, half);
            for (int i = 0; i < Canes; i++)
            {
                float u = (i + 0.5f) / Canes * 2f - 1f, s = i % 2 * 2 - 1;
                Transform t = b.canes[i] = Smith.Node(b.transform, "Cane", Forge.Polar(at + u * (half - 0.06f), 10f, 0.4f * s));
                // Each comes in over the ring in a hook, across its neighbour.
                t.localRotation = Quaternion.LookRotation(Forge.Polar(at + u * half, -1f, 0.1f * s), Vector3.back);
                Smith.Bit(t, "Cane", Foundry.Rod("briar cane" + s, 6, 0.2f, 0.03f, new Vector3(0f, 0f, -0.4f), new Vector3(s * 0.35f, 0.3f, 0.9f), new Vector3(s * 0.2f, 0.25f, 2.2f), new Vector3(s * -0.6f, -0.25f, 3.2f)), bark);
                for (int k = 0; k < 4; k++)
                    Smith.Bit(t, "Thorn", Foundry.Rod("briar thorn", 5, 0.1f, 0f, Vector3.zero, new Vector3(0f, 0.3f, 0.05f), new Vector3(0f, 0.55f, 0.3f)), thorn, new Vector3(s * (0.3f - 0.1f * k), 0.25f - 0.05f * k, 0.6f + 0.7f * k), new Vector3(0f, 0f, k * 110f + i * 40f));
                t.localScale = new Vector3(1f, 1f, 0.02f);
            }
            return b;
        }

        public void Wither() { if (dead < 0f && Age < WarnTime) { dead = Age; AudioHub.I.Play(Sfx.Ping, 0.5f, 0.6f); } }

        public override bool Threatens(float angle, float within) => dead < 0f && base.Threatens(angle, within);

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float r = p.magnitude;
            return dead < 0f && r > 0.8f - hull && r < 1.35f && Mathf.Abs(Tunnel.Delta(at, Mathf.Atan2(p.y, p.x))) < half + hull * 0.6f;
        }

        protected override void Draw(float dt)
        {
            float creep = Mathf.Clamp01(Age / Mathf.Max(0.1f, WarnTime - Up)), up = Mathf.Clamp01((Age - WarnTime + Up) / Up), gone = dead >= 0f ? Mathf.Clamp01((Age - dead) / 0.5f) : Left01;
            mark.enabled = dead < 0f && Age < WarnTime && Blink;
            for (int i = 0; i < Canes; i++)
            {
                float u = Mathf.Abs((i + 0.5f) / Canes * 2f - 1f), here = Tunnel.EaseInOut((creep * 1.25f - u) / 0.25f);
                float s = Mathf.Max(0.02f, (0.32f * here + 0.68f * up * up) * (1f - gone));
                canes[i].localScale = new Vector3(0.4f + 0.6f * s, 0.4f + 0.6f * s, s);
                if (canes[i].gameObject.activeSelf != s > 0.03f) canes[i].gameObject.SetActive(s > 0.03f);
            }
            if (dead >= 0f && gone >= 1f) Remove();
        }

        protected override void OnStrike() { if (dead >= 0f) return; AudioHub.I.Play(Sfx.Boom, 0.5f, 1.2f); Juice.I.Shake(0.2f); }
    }
}
