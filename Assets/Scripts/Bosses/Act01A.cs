using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // Bosses of stages 5 and 6, built on the kit (RSG-T124). Those of stages 2, 4 and 8 are in Act01.cs.

    /// <summary>
    /// Stage 5: a drill mast with an iron ball on a chain. The ball swings right round the ring, each lap faster, until the
    /// chain winds itself onto the mast; while it is wound tight the winch housing hangs open. Then it unwinds the other way.
    /// Its two red lamps can be shot at any time, and each one out leaves the housing open longer. From half health the
    /// counterweight is loose as well, and swings opposite the ball.
    /// </summary>
    public sealed class Knocker : KitBoss
    {
        static readonly Color Iron = new Color(0.5f, 0.56f, 0.68f), Rust = new Color(0.82f, 0.44f, 0.24f), Yellow = new Color(1f, 0.76f, 0.2f), Red = new Color(1f, 0.1f, 0.06f), Go = new Color(0.2f, 1f, 0.35f);
        const int Links = 24, Coils = 7;

        Transform lower, upper, sheave, drill, drum, doorL, doorR, ball, weight;
        readonly Transform[] chain = new Transform[Links], strap = new Transform[8], coils = new Transform[Coils];
        Timed housing;
        KnockBall swing;
        float wrapped, slid, lean, way = 1f, clock, snap = -1f;
        Vector3 ballAt, weightAt;
        int lampsOut;

        protected override float Uptime => 0.31f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.4f;
            lower = NewNode("Lower Mast");
            upper = NewNode("Upper Mast");
            float foot = -R * 1.02f, mid = R * 0.3f, top = R * 1.2f;
            // A lattice of two legs that lean together, braced in zigzag.
            for (int s = -1; s <= 1; s += 2)
            {
                Beam(lower, new Vector2(s * 1.75f, foot), new Vector2(s * 1.15f, mid), 0.42f, Iron);
                Beam(upper, new Vector2(s * 1.15f, mid), new Vector2(s * 0.62f, top), 0.38f, Iron);
                Beam(lower, new Vector2(s * 1.6f, foot + 0.4f), new Vector2(s * 4.1f, foot - 0.7f), 0.5f, Rust);        // outriggers
                Slab(lower, new Vector3(1.5f, 0.45f, 1.6f), new Vector3(s * 4.2f, foot - 0.8f, 0.4f), Yellow);
            }
            for (int i = 0; i < 6; i++)
            {
                float y0 = Mathf.Lerp(foot, mid, i / 6f), y1 = Mathf.Lerp(foot, mid, (i + 1) / 6f), s = i % 2 == 0 ? 1f : -1f, w = Mathf.Lerp(1.7f, 1.2f, i / 6f);
                Beam(lower, new Vector2(-s * w, y0), new Vector2(s * w, y1), 0.24f, Rust);
                y0 = Mathf.Lerp(mid, top, i / 6f); y1 = Mathf.Lerp(mid, top, (i + 1) / 6f); w = Mathf.Lerp(1.1f, 0.65f, i / 6f);
                Beam(upper, new Vector2(-s * w, y0), new Vector2(s * w, y1), 0.2f, Rust);
            }
            sheave = new GameObject("Sheave").transform;
            sheave.SetParent(upper, false);
            sheave.localPosition = new Vector3(0f, top + 0.5f, 0f);
            Band(sheave, 0.75f, 1.05f, 0.5f, Yellow);
            Spokes(sheave, 5, 0f, 0.8f, 0.18f, Iron);
            drill = new GameObject("Drill").transform;
            drill.SetParent(lower, false);
            drill.localPosition = new Vector3(0f, foot, 0.4f);
            for (int i = 0; i < 6; i++) MeshKit.Child(drill, "Flute", MeshKit.Prism(5, 1.25f - i * 0.19f, 0.34f), Look.Lit(i % 2 == 0 ? Iron : Yellow, 0.08f), new Vector3(0f, -i * 0.4f, 0f), new Vector3(90f, 0f, i * 24f));

            // The winch: a drum in a housing whose doors swing back.
            Slab(lower, new Vector3(4.5f, 0.45f, 2.6f), new Vector3(0f, 1.75f, -0.4f), Yellow);
            Slab(lower, new Vector3(4.5f, 0.45f, 2.6f), new Vector3(0f, -1.75f, -0.4f), Yellow);
            for (int s = -1; s <= 1; s += 2) Slab(lower, new Vector3(0.4f, 3.5f, 2.6f), new Vector3(s * 2.1f, 0f, -0.4f), Iron);
            for (int i = 0; i < 7; i++) Slab(lower, new Vector3(0.3f, 0.46f, 0.1f), new Vector3(-1.9f + i * 0.63f, 1.75f, -1.75f), new Color(0.12f, 0.1f, 0.12f), 35f);        // hazard stripes
            drum = NewNode("Drum");
            for (int i = 0; i < 5; i++) MeshKit.Child(drum, "Turn", MeshKit.Prism(12, i % 2 == 0 ? 1.15f : 1f, 0.55f), Look.Lit(i % 2 == 0 ? Rust : Iron, 0.1f), new Vector3((i - 2) * 0.6f, 0f, -0.6f), new Vector3(0f, 90f, 0f));
            doorL = Door(-1f); doorR = Door(1f);

            // Each lamp on its bracket; a weak point's own +Y points at the middle.
            for (int s = -1; s <= 1; s += 2)
            {
                Part p = WeakPoint(s < 0 ? "Left Lamp" : "Right Lamp", s < 0 ? Mathf.PI - 0.5f : 0.5f, 0.38f, 19, Red, 0.72f, -1.4f);
                Slab(p.T, new Vector3(0.35f, 2.6f, 0.35f), new Vector3(0f, 1.3f, 0.6f), Iron);
                Slab(p.T, new Vector3(1.7f, 1.7f, 0.7f), new Vector3(0f, 0f, 0.4f), Yellow, 45f);
                Lamp(p.T, MeshKit.Ico(0.72f, 1), new Vector3(0f, 0f, -0.1f));
            }
            Heart("Winch", 66, Go, 0.95f, -1.7f);
            Guard(housing = new Timed(3.6f), Core);

            ball = NewNode("Knocker Ball");
            BuildBall(ball, 2.35f, Iron);
            weight = NewNode("Counterweight");
            BuildBall(weight, 1.7f, Rust);
            for (int i = 0; i < Links; i++) chain[i] = MeshKit.Child(transform, "Link", MeshKit.Box(new Vector3(i % 2 == 0 ? 0.42f : 0.2f, i % 2 == 0 ? 0.2f : 0.42f, 1f)), Look.Lit(new Color(0.78f, 0.82f, 0.92f), 0.12f), Vector3.zero, Vector3.zero).transform;
            for (int i = 0; i < strap.Length; i++) strap[i] = MeshKit.Child(transform, "Strap", MeshKit.Box(new Vector3(0.24f, 0.24f, 1f)), Look.Lit(Rust, 0.1f), Vector3.zero, Vector3.zero).transform;
            for (int i = 0; i < Coils; i++)
            {
                coils[i] = MeshKit.Child(transform, "Coil", MeshKit.Prism(12, 2.5f, 0.3f), Look.Lit(i % 2 == 0 ? new Color(0.78f, 0.82f, 0.92f) : Iron, 0.12f), new Vector3(0f, -3.2f + i * 0.42f - (i > 3 ? 0f : 0.2f), -0.2f), new Vector3(90f, 0f, 0f)).transform;
                coils[i].localScale = new Vector3(1f, 0.8f, 1f);
                coils[i].gameObject.SetActive(false);
            }
            ballAt = Rest; weightAt = WeightRest;
        }

        static void Beam(Transform on, Vector2 a, Vector2 b, float thick, Color c)
            => Slab(on, new Vector3((b - a).magnitude, thick, thick), (a + b) * 0.5f, c, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);

        Transform Door(float s)
        {
            var hinge = new GameObject("Door").transform;
            hinge.SetParent(lower, false);
            hinge.localPosition = new Vector3(s * 2f, 0f, -3f);
            Slab(hinge, new Vector3(1.95f, 3f, 0.3f), new Vector3(-s * 1f, 0f, 0f), Iron);
            Slab(hinge, new Vector3(1.5f, 0.35f, 0.12f), new Vector3(-s * 1f, 0f, -0.2f), Yellow, s * 40f);
            Slab(hinge, new Vector3(1.5f, 0.35f, 0.12f), new Vector3(-s * 1f, 0.8f, -0.2f), Yellow, s * 40f);
            return hinge;
        }

        static void BuildBall(Transform on, float r, Color c)
        {
            MeshKit.Child(on, "Iron", MeshKit.Ico(r, 2, 0.02f, 2), Look.Lit(c, 0.08f), Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Seam", MeshKit.Prism(20, r * 1.03f, r * 0.16f), Look.Lit(Yellow, 0.15f), Vector3.zero, new Vector3(75f, 20f, 0f));
            MeshKit.Child(on, "Rim", MeshKit.Arc(r * 0.98f, r * 1.06f, 0f, Tunnel.TwoPi, 28, 0.2f), Look.Glow(Red, 1.9f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, q = r * (0.3f + 0.06f * i);
                MeshKit.Child(on, "Rivet", MeshKit.Octa(0.2f, 0.2f, 0.2f), Look.Lit(Color.Lerp(c, Color.white, 0.4f), 0.2f), new Vector3(Mathf.Cos(a) * q, Mathf.Sin(a) * q, -Mathf.Sqrt(Mathf.Max(0f, r * r - q * q)) - 0.02f), Vector3.zero);
            }
        }

        // Where the two hang when nothing swings them.
        Vector3 Rest => new Vector3(-R * 0.62f + 0.35f * Mathf.Sin(clock * 1.3f), -R * 0.82f, CurrentZ - 2f);
        Vector3 WeightRest => new Vector3(R * 0.62f + 0.25f * Mathf.Sin(clock * 1.7f), -R * 0.2f, CurrentZ - 0.5f);

        protected override IEnumerator Round()
        {
            Warn();
            // It comes down on the far side of the ring from you and sets off after you.
            float from = G.Player.Angle + Mathf.PI;
            yield return Swing(from, Halved ? new[] { 2.05f, 2.75f } : new[] { 1.75f, 2.5f }, 1.4f, false);
            // The chain winds on.
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.6f);
            float last = way > 0f ? 1f : -1f, a = Tunnel.AngleOf(ballAt);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                wrapped = t / 0.7f;
                a += last * 9f * Time.deltaTime;
                float r = Mathf.Lerp(R * 0.75f, 2.7f, wrapped);
                ballAt = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(Mathf.Sin(a) * r, -R * 0.62f, wrapped * wrapped), CurrentZ - 2.2f);
                yield return null;
            }
            wrapped = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.3f);
            Juice.I.Shake(0.35f);
            Effects.I.Sparks(CentrePos + new Vector3(0f, -2f, -3f), Yellow, 12);
            float open = 3.4f + 0.9f * lampsOut;
            housing.Show(open);
            yield return Wait(0.8f);
            for (float t = 0.8f; t < open - 0.5f; t += 1.25f)
            {
                yield return AimedBurst(() => CentrePos + new Vector3(0f, R * 0.95f, -1f), Halved ? 3 : 2, 0.16f, 14f);
                yield return Wait(1.25f - 0.16f * (Halved ? 3 : 2));
            }
            // And off again, the other way.
            way = -way;
            Warn();
            StartCoroutine(Unwind());
            yield return Swing(G.Player.Angle + Mathf.PI, new[] { Halved ? 2.7f : 2.4f }, 1.4f, true);
            yield return Wait(0.5f);
        }

        IEnumerator Unwind()
        {
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { wrapped = 1f - t / 0.6f; yield return null; }
            wrapped = 0f;
        }

        IEnumerator Swing(float from, float[] laps, float warn, bool release)
        {
            swing = KnockBall.Create(G.HazardRoot, from, way, laps, warn, Halved, !release);
            G.AddHazard(swing);
            yield return Until(swing);
            swing = null;
        }

        protected override void OnPartDestroyed(Part p) { lampsOut++; Effects.I.Sparkle(PartPos(p), Red, 20); }
        protected override void OnLit(Part p, bool open) { if (p == Core) AudioHub.I.Play(open ? Sfx.PowerUp : Sfx.Hit, 0.5f, open ? 0.8f : 0.6f); }

        protected override void OnHalved()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
            Effects.I.Sparks(weight.position, Yellow, 16);
        }

        protected override void Pose(float dt)
        {
            clock += dt;
            sheave.Rotate(0f, 0f, (swing != null ? 260f : 40f) * way * dt);
            drill.Rotate(0f, 150f * dt, 0f);
            if (State == St.Dying) { Chain(); return; }
            CoreOpen = housing.Open(Core);
            slid = Mathf.MoveTowards(slid, CoreOpen ? 1f : 0f, dt * 5f);
            doorL.localRotation = Quaternion.Euler(0f, 125f * slid, 0f);
            doorR.localRotation = Quaternion.Euler(0f, -125f * slid, 0f);
            drum.Rotate(swing != null ? 300f * dt : 0f, 0f, 0f);

            bool loose = false;
            if (swing != null && !swing.Dead)
            {
                float k = swing.Reach;
                Vector3 at = swing.BallAt(0);
                ballAt = Vector3.Lerp(ballAt, at, k >= 1f ? 1f : 1f - Mathf.Exp(-dt * Mathf.Lerp(3f, 40f, k * k)));
                if (swing.Two) { loose = true; weightAt = Vector3.Lerp(weightAt, swing.BallAt(1), k >= 1f ? 1f : 1f - Mathf.Exp(-dt * Mathf.Lerp(3f, 40f, k * k))); }
            }
            else if (wrapped <= 0f) ballAt = Vector3.Lerp(ballAt, Rest, 1f - Mathf.Exp(-dt * 5f));
            if (!loose) weightAt = Vector3.Lerp(weightAt, WeightRest, 1f - Mathf.Exp(-dt * 4f));
            ball.position = ballAt;
            weight.position = weightAt;
            // It leans after the ball it is swinging.
            lean = Mathf.Lerp(lean, swing != null && swing.Reach > 0.9f ? -6f * Mathf.Cos(Tunnel.AngleOf(ballAt)) : 0f, 1f - Mathf.Exp(-dt * 6f));
            lower.localRotation = upper.localRotation = Quaternion.Euler(0f, 0f, lean);
            Chain();
        }

        void Chain()
        {
            Vector3 from = CentrePos + new Vector3(0f, -0.4f, -1.8f);
            if (snap >= 0f) foreach (Transform t in chain) t.gameObject.SetActive(false);
            else
                for (int i = 0; i < Links; i++) Link(chain[i], Hung(from, ballAt, i / (float)Links), Hung(from, ballAt, (i + 1f) / Links), 0.92f);
            Vector3 top = CentrePos + upper.localRotation * new Vector3(0f, R * 1.2f + 0.5f, 0f);
            for (int i = 0; i < strap.Length; i++)
            {
                strap[i].gameObject.SetActive(snap < 0f);
                Link(strap[i], Hung(top, weightAt, i / (float)strap.Length), Hung(top, weightAt, (i + 1f) / strap.Length), 1f);
            }
            for (int i = 0; i < Coils; i++) { bool on = wrapped * Coils > i + 0.5f; if (coils[i].gameObject.activeSelf != on) coils[i].gameObject.SetActive(on); }
        }

        /// <summary>A place along a chain that sags less the harder it is pulled.</summary>
        Vector3 Hung(Vector3 a, Vector3 b, float u)
        {
            float slack = Mathf.Lerp(1.6f, 0.2f, swing != null ? swing.Reach : wrapped);
            return Vector3.Lerp(a, b, u) + Vector3.down * (slack * 4f * u * (1f - u));
        }

        static void Link(Transform t, Vector3 a, Vector3 b, float full)
        {
            Vector3 d = b - a;
            t.position = (a + b) * 0.5f;
            if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d);
            t.localScale = new Vector3(1f, 1f, d.magnitude * full);
        }

        /// <summary>The ball gets the last word: round once more, winding in, into its own mast. The top half goes over, and the ball with it.</summary>
        protected override IEnumerator Die()
        {
            housing.Hide();
            wrapped = 0f;
            float a = Tunnel.AngleOf(ballAt - CentrePos), spin = way * 3f;
            Vector3 start = ballAt;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                float u = t / 1.9f;
                spin = way * Mathf.Lerp(3f, 13f, u);
                a += spin * Time.deltaTime;
                float r = Mathf.Lerp(R * 1.25f, 1.2f, u * u);
                Vector3 at = CentrePos + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r + 2.2f * u, -2f);
                ballAt = Vector3.Lerp(start, at, Mathf.Clamp01(t * 4f));
                ball.position = ballAt;
                wrapped = Mathf.Clamp01(u * 1.2f - 0.3f);
                if (Mathf.Repeat(t, 0.35f) < Time.deltaTime) AudioHub.I.Play(Sfx.Roll, 0.7f, 0.7f + u);
                yield return null;
            }
            snap = 0f;
            wrapped = 0f;
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.9f);
            Juice.I.HitStop(0.1f);
            Juice.I.Flash(Yellow, 0.35f);
            Vector3 hit = CentrePos + new Vector3(0f, R * 0.3f, -1f);
            Effects.I.Burst(hit, Yellow, 3f, 26);
            Effects.I.Debris(hit, Iron, 14);
            // The top of the mast hinges over where it was struck; the ball sails off past you with a length of its chain.
            Vector3 fly = new Vector3(way * 9f, 7f, -13f), pivot = new Vector3(0f, R * 0.3f, 0f), drop = Vector3.zero;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                snap = t;
                float turn = -way * 100f * Tunnel.EaseInOut(t / 1.5f);
                if (t > 1f) drop += Vector3.down * (26f * (t - 1f) * Time.deltaTime);
                upper.localRotation = Quaternion.Euler(0f, 0f, turn);
                upper.localPosition = pivot - upper.localRotation * pivot + drop;
                fly.y -= 12f * Time.deltaTime;
                ball.position += fly * Time.deltaTime;
                ball.Rotate(200f * Time.deltaTime, 90f * Time.deltaTime, 0f, Space.World);
                weight.position += Vector3.down * (3f + 14f * t) * Time.deltaTime;
                lower.localRotation = Quaternion.Euler(0f, 0f, way * 5f * Mathf.Sin(t * 14f) * Mathf.Exp(-t * 2.5f));
                if (Random.value < 0.25f) Effects.I.Sparks(hit + (Vector3)Random.insideUnitCircle * 2f, Yellow, 3);
                yield return null;
            }
            Blast(5f);
        }
    }

    /// <summary>The ball (and, later, the counterweight opposite it) going round the ring, lap after lap. It is wound in at the end.</summary>
    public sealed class KnockBall : Standing
    {
        const float Big = 0.3f, Small = 0.22f, WindIn = 0.8f;
        float first, way, total;
        float[] laps;
        bool two, winds;
        float deep;
        MeshRenderer[] marks;
        int lap;

        public bool Two => two;
        /// <summary>0 at the mast, 1 out on the ring.</summary>
        public float Reach => Tunnel.EaseInOut(Warned01) * (1f - Left01);

        public static KnockBall Create(Transform parent, float first, float way, float[] laps, float warn, bool two, bool winds)
        {
            float total = 0f;
            foreach (float r in laps) total += Tunnel.TwoPi / r;
            KnockBall k = New<KnockBall>(parent, "Knocker", warn, total, true);
            k.first = first; k.way = way; k.laps = laps; k.total = total; k.two = two; k.winds = winds;
            k.deep = 15f;
            k.marks = new MeshRenderer[two ? 2 : 1];
            for (int i = 0; i < k.marks.Length; i++) k.marks[i] = Mark(k.transform, first + i * Mathf.PI, i == 0 ? Big : Small);
            return k;
        }

        /// <summary>It creeps the first moment of its first lap, then each lap runs at its own rate, the change smoothed.</summary>
        float AngleAt(float at)
        {
            float t = at - WarnTime, a = first;
            if (t <= 0f) return a - way * 0.25f * Mathf.Sin(Mathf.Clamp01(at / WarnTime) * Mathf.PI);        // drawn back
            foreach (float r in laps)
            {
                float lasts = Tunnel.TwoPi / r;
                a += way * r * Mathf.Min(t, lasts);
                t -= lasts;
                if (t <= 0f) break;
            }
            return a;
        }

        float OutAt(float at)
        {
            float left = LiveTo - at;
            return winds && left < WindIn ? Mathf.Lerp(0.6f, 1f, Tunnel.EaseOut(Mathf.Clamp01(left / WindIn))) : 1f;
        }

        public Vector3 BallAt(int i)
        {
            float a = AngleAt(Age) + i * Mathf.PI, k = Reach, r = OutAt(Age);
            float z = Mathf.Lerp(deep, 0f, k) + (1f - r) / 0.4f * 12f;
            return Tunnel.Ring(a) * (Mathf.Lerp(0.7f, 1f, k) * r) + new Vector3(0f, 0f, z);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = OutAt(at);
            if (r < 0.8f) return false;
            for (int i = 0; i < (two ? 2 : 1); i++)
            {
                float a = AngleAt(at) + i * Mathf.PI;
                if ((p - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r).magnitude < (i == 0 ? Big : Small) + hull) return true;
            }
            return false;
        }

        // It sweeps the whole ring, so there is no angle to wait at: keep away round the other side of it.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.3f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo - 0.2f || Age < WarnTime * 0.4f) return float.NaN;
            float round = two ? Mathf.PI : Tunnel.TwoPi, past = Mathf.Repeat(angle - AngleAt(Mathf.Max(Age, WarnTime) + 0.12f), round);
            return angle + Mathf.Clamp(round * 0.5f - past, -1.2f, 1.2f);
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
            float t = Age - WarnTime;
            for (int i = 0; i < lap && i < laps.Length; i++) t -= Tunnel.TwoPi / laps[i];
            if (lap >= laps.Length || t < 0f || Age < WarnTime) return;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.45f + 0.2f * lap);        // a rush of air for each lap, higher as it quickens
            lap++;
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f); Juice.I.Shake(0.2f); }
    }

    /// <summary>
    /// Stage 6: a dozen buoys tied in a knot with sagging cable. Two of them glow; a moment later lightning jumps from one to
    /// the other, down onto the ring and straight across it. A glowing buoy can be shot, and burns out for good,
    /// and hurts the one it was talking to. Now and then they all talk at once, all but one: only its place on the ring is quiet. The last one left is the heart.
    /// </summary>
    public sealed class PartyLine : KitBoss
    {
        const int Rim = 11, Sag = 6;
        static readonly Color Steel = new Color(0.58f, 0.66f, 0.8f), Cable = new Color(0.8f, 0.72f, 0.6f), Spark = new Color(1f, 0.55f, 0.22f);

        /// <summary>Open while it glows.</summary>
        sealed class Glowing : Lock
        {
            public readonly Dictionary<Part, float> Left = new Dictionary<Part, float>();
            public override bool Open(Part p) => Left.TryGetValue(p, out float t) && t > 0f;
            public override void Tick(float dt, KitBoss boss) { foreach (Part p in Parts) if (Left.TryGetValue(p, out float t)) Left[p] = t - dt; }
            public void Show(Part p, float seconds) => Left[p] = seconds;
        }

        readonly Part[] buoys = new Part[Rim];
        readonly Transform[] husks = new Transform[Rim];
        readonly MeshRenderer[] husk = new MeshRenderer[Rim];
        readonly float[] outs = new float[Rim];
        readonly List<(int a, int b)> ropes = new List<(int, int)>();
        readonly List<Transform> cable = new List<Transform>();
        Glowing line;
        float clock, slack, turning;
        readonly int[] partner = new int[Rim];
        int round, lastA = -1;
        bool hungUp;

        protected override float Uptime => 0.37f;
        protected override float Grade => 0.45f;

        static Color Hue(int i) => Color.HSVToRGB(Mathf.Repeat(0.02f + i * 0.27f, 1f), 0.9f, 1f);

        protected override void Build()
        {
            Body.Radius = R * 0.3f;
            line = new Glowing();
            for (int i = 0; i < Rim; i++)
            {
                float a = Mathf.PI * 0.5f + i * Tunnel.TwoPi / Rim;
                outs[i] = i % 3 == 0 ? 1.02f : i % 3 == 1 ? 0.66f : 0.88f;
                Part p = buoys[i] = WeakPoint("Buoy " + (i + 1), a, 0.28f, 7, Hue(i), outs[i], -1.2f + 1.2f * (i % 2));
                Buoy(p.T, Steel, i, 1.38f);
                Lamp(p.T, MeshKit.Ico(0.95f, 1), new Vector3(0f, 0f, -1.1f));
                Guard(line, p);
                // What is left when it has burnt out.
                Transform h = husks[i] = NewNode("Husk");
                husk[i] = MeshKit.Child(h, "Shell", MeshKit.Ico(1.3f, 1, 0.16f, i % 6), Look.Lit(new Color(0.2f, 0.19f, 0.22f), 0.03f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                Slab(h, new Vector3(1.9f, 0.14f, 0.14f), new Vector3(0f, 0f, -1.2f), new Color(1f, 0.3f, 0.1f), i * 40f, 0.9f);
                h.gameObject.SetActive(false);
                ropes.Add((i, (i + 1) % Rim));
            }
            foreach (int i in new[] { 0, 2, 4, 6, 8, 9 }) ropes.Add((i, -1));
            ropes.Add((1, 5)); ropes.Add((3, 8)); ropes.Add((7, 10));
            Heart("Heart", 26, new Color(1f, 0.95f, 0.8f), R * 0.17f, -1.6f);
            Buoy(Core.T, Steel, 3, 1.6f);
            Guard(line, Core);
            for (int i = 0; i < ropes.Count * Sag; i++) cable.Add(MeshKit.Child(transform, "Cable", MeshKit.Box(new Vector3(0.27f, 0.27f, 1f)), Look.Lit(Cable, 0.15f), Vector3.zero, Vector3.zero).transform);
        }

        static void Buoy(Transform on, Color c, int i, float size = 1f)
        {
            MeshKit.Child(on, "Shell", MeshKit.Ico(1.08f * size, 1), Look.Lit(c, 0.08f), new Vector3(0f, 0f, 0.35f), Vector3.zero);
            MeshKit.Child(on, "Belt", MeshKit.Prism(14, 1.2f * size, 0.34f), Look.Lit(new Color(0.85f, 0.42f, 0.28f), 0.12f), new Vector3(0f, 0f, 0.35f), new Vector3(90f, 0f, 0f));
            MeshKit.Child(on, "Collar", MeshKit.Arc(0.72f * size, 0.95f * size, 0f, Tunnel.TwoPi, 14, 0.4f), Look.Lit(Color.Lerp(c, Color.white, 0.3f), 0.1f), new Vector3(0f, 0f, -0.6f * size), Vector3.zero);
            MeshKit.Child(on, "Aerial", MeshKit.Pyramid(4, 0.1f, 1.7f), Look.Lit(Color.white, 0.2f), new Vector3(0f, -1f * size, 0.3f), new Vector3(0f, 0f, 180f + (i % 3 - 1) * 18f));
        }

        Vector3 At(int i) => i < 0 ? CentrePos + new Vector3(0f, 0f, -0.8f) : PartPos(buoys[i]);
        float AngleOf(int i) => buoys[i].WorldAngle(Spin);
        List<int> Up() { var l = new List<int>(); for (int i = 0; i < Rim; i++) if (buoys[i].Alive) l.Add(i); return l; }

        protected override IEnumerator Round()
        {
            round++;
            List<int> up = Up();
            if (up.Count == 0) { yield return HeartAlone(); yield break; }
            if (up.Count >= 4 && round % 5 == 4) { yield return Everyone(up); yield break; }
            // One near you, so it can be shot, and one anywhere else; two calls at once when it is halved.
            var wires = new List<int[]>();
            for (int w = 0; w < (Halved && up.Count >= 4 ? 2 : 1); w++)
            {
                int a = Pick(up, w == 0), b = Pick(up, false);
                if (a < 0) break;
                if (b < 0) b = Dead(a);
                wires.Add(new[] { a, b });
            }
            float warn = Halved ? 1.45f : 1.75f;
            foreach (int[] w in wires)
            {
                foreach (int i in w) if (buoys[i].Alive) line.Show(buoys[i], warn + 0.75f);
                partner[w[0]] = w[1]; partner[w[1]] = w[0];
                G.AddHazard(PartyWire.Across(G.HazardRoot, At(w[0]), At(w[1]), AngleOf(w[0]), AngleOf(w[1]), warn, 0.45f, Spark));
                AudioHub.I.Play(Sfx.Ping, 0.7f, 0.7f + 0.09f * w[0]);
                AudioHub.I.Play(Sfx.Ping, 0.7f, 0.7f + 0.09f * w[1]);
                yield return Wait(0.12f);
            }
            yield return Wait(warn + 0.6f);
            // The knot turns over between calls.
            turning = round % 2 == 0 ? 0.55f : -0.75f;
            if (round % 2 == 0) yield return AimedBurst(() => CentrePos, Halved ? 3 : 2, 0.15f, 14f);
            yield return Wait(0.5f);
        }

        int Pick(List<int> up, bool near)
        {
            if (up.Count == 0) return -1;
            int best = up[Random.Range(0, up.Count)];
            if (near)
            {
                float d = 9f;
                foreach (int i in up) { float off = Mathf.Abs(Tunnel.Delta(AngleOf(i), G.Player.Angle)) + (i == lastA ? 0.7f : 0f); if (off < d) { d = off; best = i; } }
                lastA = best;
            }
            up.Remove(best);
            return best;
        }

        /// <summary>A burnt-out one still takes a call, well away round the ring from the first.</summary>
        int Dead(int from) => (from + 4 + Random.Range(0, 4)) % Rim;

        /// <summary>All of them glow but one, and the lightning runs right round the ring; that one's place is quiet.</summary>
        IEnumerator Everyone(List<int> up)
        {
            Warn();
            int quiet = up[0];
            float far = -1f;
            foreach (int i in up) { float d = Mathf.Abs(Tunnel.Delta(AngleOf(i), G.Player.Angle)); if (d < 2.2f && d > far) { far = d; quiet = i; } }
            const float warn = 2.2f;
            foreach (int i in up) { partner[i] = i; if (i != quiet) line.Show(buoys[i], warn + 0.7f); }
            var from = new List<Vector3>();
            for (int i = 0; i < Rim; i++) if (i != quiet) from.Add(At(i));
            for (int k = 0; k < 6; k++) AudioHub.I.Play(Sfx.Ping, 0.35f, 0.6f + 0.17f * k);
            G.AddHazard(PartyWire.Round(G.HazardRoot, from, AngleOf(quiet), 0.42f, warn, 0.5f, Spark));
            yield return Wait(warn + 0.9f);
            turning = 0.9f;
            yield return Wait(0.9f);
        }

        /// <summary>The last one: it calls every dead line in turn, and glows as it does.</summary>
        IEnumerator HeartAlone()
        {
            int a = 0;
            float d = 9f;
            for (int i = 0; i < Rim; i++) { float off = Mathf.Abs(Tunnel.Delta(AngleOf(i), G.Player.Angle)); if (off < d) { d = off; a = i; } }
            const float warn = 1.3f;
            line.Show(Core, warn + 1.2f);
            AudioHub.I.Play(Sfx.Ping, 0.8f, 0.5f);
            G.AddHazard(PartyWire.Across(G.HazardRoot, At(-1), At(Dead(a)), AngleOf(a), AngleOf(Dead(a)), warn, 0.4f, Spark));
            yield return Wait(0.35f);
            int c = Dead(a);
            G.AddHazard(PartyWire.Across(G.HazardRoot, At(-1), At(c), AngleOf(c), AngleOf((c + 3) % Rim), warn, 0.4f, Spark));
            yield return Wait(warn + 0.8f);
            turning = 0.7f;
            yield return Wait(0.3f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = Array.IndexOf(buoys, p);
            if (i < 0) return;
            husks[i].gameObject.SetActive(true);
            // The call it was making has nowhere to go but back: whoever is still on the other end takes most of it.
            Part other = buoys[partner[i]];
            if (other != p && other.Alive && line.Open(other)) { Effects.I.Sparks(PartPos(other), Spark, 14); Strike(other, 0.65f); }
            Effects.I.Sparkle(PartPos(p), p.Color, 16);
            AudioHub.I.Play(Sfx.Flick, 0.9f, 0.5f);
        }

        protected override void OnHalved()
        {
            foreach (Transform t in cable) t.GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(new Color(0.75f, 0.4f, 0.3f), 0.25f);
        }

        protected override void Pose(float dt)
        {
            clock += dt;
            float step = Mathf.Sign(turning) * Mathf.Min(Mathf.Abs(turning), 1.1f * dt);
            turning -= step;
            if (State != St.Dying) { Spin += step; CoreOpen = line.Open(Core); }
            for (int i = 0; i < Rim; i++)
            {
                buoys[i].RadiusScale = outs[i] + 0.035f * Mathf.Sin(clock * 1.5f + i * 1.9f);
                if (!hungUp) { husks[i].position = At(i); husks[i].rotation = Quaternion.Euler(0f, 0f, AngleOf(i) * Mathf.Rad2Deg + 90f + 14f * Mathf.Sin(clock * 0.8f + i)); }
            }
            int n = 0;
            foreach ((int a, int b) in ropes)
            {
                Vector3 p = hungUp ? husks[a].position : At(a), q = b < 0 ? (hungUp ? Core.T.position : At(-1)) : hungUp ? husks[b].position : At(b);
                float sag = 0.7f + 0.09f * (q - p).magnitude + slack + 0.15f * Mathf.Sin(clock * 1.2f + a);
                for (int k = 0; k < Sag; k++)
                {
                    float u = k / (float)Sag, v = (k + 1f) / Sag;
                    Vector3 c = Vector3.Lerp(p, q, u) + Vector3.down * (4f * u * (1f - u) * sag), d = Vector3.Lerp(p, q, v) + Vector3.down * (4f * v * (1f - v) * sag);
                    Transform t = cable[n++];
                    t.position = (c + d) * 0.5f + Vector3.forward * 0.5f;
                    if ((d - c).sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d - c);
                    t.localScale = new Vector3(1f, 1f, (d - c).magnitude * 1.05f);
                }
            }
        }

        /// <summary>Every lamp comes back and flicks through every colour, faster and faster, all together; then it hangs up. The knot goes slack and drops.</summary>
        protected override IEnumerator Die()
        {
            var lamps = new MeshRenderer[Rim + 1];
            for (int i = 0; i <= Rim; i++)
            {
                Transform on = i < Rim ? husks[i] : Core.T;
                on.gameObject.SetActive(true);
                lamps[i] = MeshKit.Child(on, "Last Lamp", MeshKit.Ico(i < Rim ? 1.05f : 1.4f, 1), Look.Glow(Color.white, 2f), new Vector3(0f, 0f, -1.1f), Vector3.zero).GetComponent<MeshRenderer>();
            }
            int step = 0;
            for (float t = 0f, next = 0f; t < 2.6f; t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next = t + Mathf.Lerp(0.3f, 0.06f, t / 2.2f);
                    step++;
                    AudioHub.I.Play(Sfx.Ping, 0.5f, 0.6f + 0.13f * (step * 3 % 8));
                    for (int i = 0; i <= Rim; i++) lamps[i].sharedMaterial = Look.Glow(Color.HSVToRGB(Mathf.Repeat(step * 0.17f + (t < 1.5f ? i * 0.09f : 0f), 1f), 0.9f, 1f), 2.4f);
                }
                yield return null;
            }
            // Click.
            AudioHub.I.Play(Sfx.Hit, 1f, 0.35f);
            AudioHub.I.Play(Sfx.Flick, 1f, 0.4f);
            Juice.I.Shake(0.4f);
            foreach (MeshRenderer m in lamps) m.sharedMaterial = Look.Lit(new Color(0.1f, 0.1f, 0.12f));
            yield return Wait(0.55f);
            hungUp = true;
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                slack = 5f * t;
                for (int i = 0; i < Rim; i++)
                {
                    float late = Mathf.Max(0f, t - 0.07f * i);
                    husks[i].position += new Vector3(0f, -26f * late, 0f) * Time.deltaTime;
                    husks[i].Rotate(0f, 0f, (i % 2 == 0 ? 60f : -80f) * Time.deltaTime);
                }
                if (Random.value < 0.2f) Effects.I.Sparks(husks[Random.Range(0, Rim)].position, Spark, 2);
                Core.T.localPosition += Vector3.down * (22f * Mathf.Max(0f, t - 0.4f) * Time.deltaTime);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.4f, 0.5f);
        }
    }

    /// <summary>
    /// A call going through: lightning from one buoy down to the ring, across it to another place, and up to the buoy there;
    /// or round nearly the whole ring at once. It threads the way first. A roll goes through it.
    /// </summary>
    public sealed class PartyWire : Standing
    {
        const float Thick = 0.07f, Foot = 0.2f;
        sealed class Line { public Vector3[] P; public Transform[] L; public int Full; }

        readonly List<Line> lines = new List<Line>();
        readonly List<Vector2> deadly = new List<Vector2>();        // the path across the ring, in radii
        readonly List<Vector2> feet = new List<Vector2>();
        readonly List<MeshRenderer> marks = new List<MeshRenderer>();
        Color color;
        float gapAt, gap, reroll;

        public static PartyWire Across(Transform parent, Vector3 a, Vector3 b, float at, float to, float warn, float hold, Color color)
        {
            PartyWire w = New<PartyWire>(parent, "Party Wire", warn, hold, false);
            w.color = color;
            Vector3 p = Tunnel.Ring(at), q = Tunnel.Ring(to);
            w.deadly.Add(p / Tunnel.RingRadius); w.deadly.Add(q / Tunnel.RingRadius);
            w.feet.AddRange(w.deadly);
            w.String(a, p); w.String(p, q); w.String(q, b);
            foreach (float f in new[] { at, to }) w.marks.Add(Mark(w.transform, f, Foot));
            w.Draw(0f);
            return w;
        }

        public static PartyWire Round(Transform parent, List<Vector3> from, float gapAt, float gap, float warn, float hold, Color color)
        {
            PartyWire w = New<PartyWire>(parent, "Party Wire", warn, hold, false);
            w.color = color; w.gapAt = gapAt; w.gap = gap;
            const int n = 40;
            for (int i = 0; i < n; i++)
            {
                float a = gapAt + gap + (Tunnel.TwoPi - 2f * gap) * i / n, b = gapAt + gap + (Tunnel.TwoPi - 2f * gap) * (i + 1) / n;
                w.String(Tunnel.Ring(a), Tunnel.Ring(b));
                if (i % 5 == 2) w.marks.Add(Mark(w.transform, a, Foot));
            }
            foreach (Vector3 v in from) { float a = Tunnel.AngleOf(v); if (Mathf.Abs(Tunnel.Delta(a, gapAt)) > gap) w.String(v, Tunnel.Ring(a)); }
            w.Draw(0f);
            return w;
        }

        void String(Vector3 a, Vector3 b)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.7f));
            var l = new Line { P = new Vector3[n + 1], L = new Transform[n] };
            for (int i = 0; i <= n; i++) l.P[i] = Vector3.Lerp(a, b, i / (float)n);
            for (int i = 0; i < n; i++) l.L[i] = MeshKit.Child(transform, "Bolt", MeshKit.Octa(0.5f, 0.5f, 0.5f), Look.Glow(lines.Count % 2 == 0 ? color : Color.Lerp(color, Color.white, 0.6f), 3f), Vector3.zero, Vector3.zero).transform;
            lines.Add(l);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (gap > 0f) return Mathf.Abs(p.magnitude - 1f) < 0.25f && Mathf.Abs(Tunnel.Delta(gapAt, Mathf.Atan2(p.y, p.x))) > gap;
            foreach (Vector2 f in feet) if ((p - f).magnitude < Foot + hull) return true;
            for (int i = 1; i < deadly.Count; i++) if (Tunnel.SegmentDistance(deadly[i - 1], deadly[i], p) < Thick + hull) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
            reroll -= dt;
            if (reroll > 0f) return;
            reroll = 0.045f;
            // A thread that flickers along the way in the second half of the warning, then the bolt.
            float width = Live ? 0.42f : Age < WarnTime && Warned01 > 0.35f && Blink ? 0.06f : 0f, loose = Live ? 0.55f : 0.12f;
            foreach (Line l in lines)
            {
                Vector3 from = l.P[0];
                for (int i = 0; i < l.L.Length; i++)
                {
                    Vector3 to = l.P[i + 1] + (i + 1 < l.L.Length ? Random.insideUnitSphere * loose : Vector3.zero), d = to - from;
                    if (l.L[i].gameObject.activeSelf != width > 0f) l.L[i].gameObject.SetActive(width > 0f);
                    l.L[i].localPosition = (from + to) * 0.5f;
                    if (d.sqrMagnitude > 1e-4f) l.L[i].localRotation = Quaternion.LookRotation(d, Vector3.back);
                    float w = width * Random.Range(0.6f, 1.3f);
                    l.L[i].localScale = new Vector3(w, w, d.magnitude * 1.45f);
                    from = to;
                }
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.45f, 2.1f); Juice.I.Shake(0.22f); Juice.I.Flash(color, 0.12f); }
    }
}
