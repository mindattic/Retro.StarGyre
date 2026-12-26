using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 99, THE RECALL (RSG-T210). The masts that send the order fold down across the ring, a row of five at a time, like a hand closing: from
    /// the outside in, each with its red lamp lit before it falls, and one of them stays up. At the end the order goes out from all of them at
    /// once, and a white ship that is not the MERIDIAN turns to answer it.
    /// </summary>
    static class TheRecall
    {
        static float Me(Game g) => g.Player.Angle;

        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(99);
            float way = 0f;         // where the last way through was; the next is measured from it
            // stays: which of the five masts stays up, 0 to 4. An outer one leaves one wide way, an inner one leaves two.
            Hazard Row(Game g, float at, int stays, float spin = 0f) => FoldingMasts.Create(g.HazardRoot, at, stays, 36f, spin);

            l.Add(new WaveStep(new WaveSpec { Pattern = "SKSSKSSKS", Also = "Strafer", Streams = 3, SpinTurns = -1.2f, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Red lamp: that mast is next. One stays up.", 2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Row(g, way = Me(g) + 0.5f, 2))
                .Add(2.6f, g => Row(g, way += 0.9f, 0))
                .Add(2.4f, g => Row(g, way += 0.9f, 3))
                .Add(2.3f, g => Row(g, way -= 1f, 4)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1f, g => Row(g, way = Me(g) - 0.8f, 1, 0.1f))
                    .Add(3.4f, g => Row(g, way -= 0.9f, 4, 0.1f))
                    .Add(3.4f, g => Row(g, way += 1f, 2, -0.1f)),
                new WaveStep(new WaveSpec { Pattern = "4S44S44S4", Also = "Lancer Flanker", Streams = 2, SpinTurns = 1.5f, FormationSpin = -0.4f, DiveEvery = 1.8f, FireEvery = 2.3f, ShotSpeed = 18f, TimeLimit = 18f })));
            l.Add(new WaveStep(new WaveSpec { Pattern = "K4SK4SK4SK4S", Also = "Swarm Homer", Streams = 4, SpinTurns = -1.7f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.6f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 21f }));
            StageKit.Breather(l, "Between the masts", 1.8f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "S4KS4KS4KS4K4", Also = "Lancer Mortar", Streams = 3, SpinTurns = 2f, FormationSpin = 0.5f, DiveEvery = 1.5f, FireEvery = 1.9f, ShotSpeed = 19f, FireWhileEntering = true, TimeLimit = 22f }));
            // The hand closes, row after row.
            l.Add(new HazardStep()
                .Add(0.2f, g => Row(g, way = Me(g) + 0.5f, 2, 0.12f))
                .Add(1.9f, g => Row(g, way += 0.8f, 1, 0.12f))
                .Add(1.8f, g => Row(g, way += 0.85f, 0, 0.12f))
                .Add(1.75f, g => Row(g, way += 0.85f, 3, 0.12f))
                .Add(1.75f, g => Row(g, way -= 0.9f, 4, -0.12f))
                .Add(1.7f, g => Row(g, way -= 0.9f, 1, -0.12f))
                .Add(1.7f, g => Row(g, way -= 0.9f, 2, -0.12f)));
            // The moment.
            l.Add(new SceneStep(Answer.Begin, 6.2f));
            StageKit.BossFight(l, 99, "That is not the MERIDIAN");
            return l;
        }
    }

    /// <summary>
    /// A row of five transmitter masts (RSG-T210), hinged along one beam of a gate that stands well outside the lane. They come standing up, and fold
    /// down across the ring one by one into the latch beam on the other side, the outer ones first, each with the lamp at its foot blinking red
    /// before it goes. One stays up, and that is the way through. A mast that is down is solid. Sizes are in ring radii.
    /// </summary>
    public sealed class FoldingMasts : Fixture
    {
        const int Masts = 5;
        const float Apart = 0.62f, Wide = 0.19f, Long = 3.95f, Foot = 2.35f, Latch = -1.62f, Post = 2.4f;
        const float Up = 162f;                                              // degrees back from lying across the ring
        const float First = 3.1f, Every = 0.42f, Fall = 0.52f;              // seconds before it is level with you
        static readonly List<FoldingMasts> flying = new List<FoldingMasts>();

        float at, spin;
        int stays;
        Transform model;
        readonly Transform[] masts = new Transform[Masts];
        readonly MeshRenderer[] lamps = new MeshRenderer[Masts];
        readonly float[] falls = new float[Masts];          // when each begins to fall, in seconds before it is here; 0 for the one that stays
        readonly bool[] landed = new bool[Masts];
        readonly List<float> ways = new List<float>();      // where one can get through, in the gate's own turning
        Material off, next, down;

        /// <summary>way: the angle of the way through as it gets here (one of the two, when there are two); stays: which mast stays up.</summary>
        public static FoldingMasts Create(Transform parent, float way, int stays, float speed, float spin)
        {
            var go = new GameObject("Folding Masts");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<FoldingMasts>();
            o.stays = stays; o.spin = spin;
            // Outside in.
            int[] order = { 0, 4, 1, 3, 2 };
            float when = First;
            foreach (int i in order) if (i != stays) { o.falls[i] = when; when -= Every; }
            o.FindWays();
            o.at = Tunnel.Wrap(way - o.ways[0]);

            Color rock = Place.Tint(Kin.Truss), alarm = new Color(1f, 0.16f, 0.08f);
            Material frame = Skins.Of(Surface.Plate, rock * 0.5f, 0.6f, 0.05f), mast = Skins.Of(Surface.Plate, rock * 0.85f, 0.5f, 0.07f);
            o.off = Look.Lit(new Color(0.09f, 0.03f, 0.03f), 0.05f);
            o.next = Look.Glow(alarm, 2.6f);
            o.down = Look.Glow(alarm * 0.8f, 1.1f);
            o.model = Joint(go.transform, "Gate", Vector3.zero);
            Bit(o.model, "Frame", MeshKit.Keep("recall gate", GateMesh), frame);
            for (int i = 0; i < Masts; i++)
            {
                o.masts[i] = Joint(o.model, "Mast", new Vector3(X(i), Foot, 0f));
                Bit(o.masts[i], "Lattice", MeshKit.Keep("recall mast", MastMesh), mast);
                o.lamps[i] = Bit(o.model, "Lamp", MeshKit.Keep("recall lamp", LampMesh), o.off, new Vector3(X(i), Foot + 0.02f, -0.24f)).GetComponent<MeshRenderer>();
            }
            o.Join(speed);
            o.Turn();
            flying.Add(o);
            return o;
        }

        void OnDestroy() => flying.Remove(this);

        static float X(int i) => (i - (Masts - 1) * 0.5f) * Apart;

        // ---------------------------------------------------------------- the shapes

        /// <summary>The gate: the hinge beam, the latch beam with a fork for every mast, and two posts that run on out into the cage.</summary>
        static Mesh GateMesh()
        {
            var s = new Sculpt();
            void Girder(Vector3 a, Vector3 b, float wide, int bays)
            {
                Vector3 d = (b - a).normalized, n = Vector3.Cross(d, Vector3.forward) * wide, z = Vector3.forward * wide;
                Vector3 C(int k, float u) => Vector3.Lerp(a, b, u) + ((k & 1) == 0 ? -n : n) + ((k & 2) == 0 ? -z : z);
                for (int k = 0; k < 4; k++) s.Beam(C(k, 0f), C(k, 1f), 0.045f);
                for (int i = 0; i < bays; i++)
                {
                    float u = i / (float)bays, v = (i + 1f) / bays;
                    int o = i % 2;
                    s.Beam(C(o, u), C(1 - o, v), 0.026f).Beam(C(2 + o, u), C(3 - o, v), 0.026f).Beam(C(o * 2, u), C(2 - o * 2, v), 0.026f).Beam(C(1 + o * 2, u), C(3 - o * 2, v), 0.026f);
                }
            }
            float top = Foot + 0.16f, low = Latch - 0.16f;
            Girder(new Vector3(-3.6f, top, 0f), new Vector3(3.6f, top, 0f), 0.13f, 24);
            Girder(new Vector3(-3.1f, low, 0f), new Vector3(3.1f, low, 0f), 0.1f, 22);
            for (int e = -1; e <= 1; e += 2)
            {
                Girder(new Vector3(e * Post, low - 1f, 0f), new Vector3(e * Post, top + 1.3f, 0f), 0.12f, 22);
                foreach (float y in new[] { low, top }) s.Box(new Vector3(e * Post, y, 0f), new Vector3(0.42f, 0.42f, 0.4f)).Beam(new Vector3(e * (Post - 0.7f), y, 0f), new Vector3(e * Post, y + (y > 0f ? -0.7f : 0.7f), 0f), 0.08f);
            }
            for (int i = 0; i < Masts; i++)
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(X(i) + e * 0.25f, Foot, 0f), new Vector3(0.07f, 0.24f, 0.34f));
                    s.Box(new Vector3(X(i) + e * 0.23f, Latch, 0.04f), new Vector3(0.06f, 0.2f, 0.26f), Quaternion.Euler(0f, 0f, e * -10f));
                }
                s.Box(new Vector3(X(i), Foot + 0.02f, -0.2f), new Vector3(0.34f, 0.2f, 0.06f));
            }
            return s.Done("recall gate");
        }

        /// <summary>A mast lying along +z: a flat box lattice as wide as what it shuts, with rows of short rods on its face and a horn at the head.</summary>
        static Mesh MastMesh()
        {
            var s = new Sculpt();
            const int bays = 13;
            Vector3 C(int k, float z) => new Vector3((k & 1) == 0 ? -Wide + 0.02f : Wide - 0.02f, (k & 2) == 0 ? -0.07f : 0.07f, z);
            for (int k = 0; k < 4; k++) s.Beam(C(k, 0.1f), C(k, Long - 0.12f), 0.042f);
            for (int b = 0; b < bays; b++)
            {
                float z0 = 0.1f + (Long - 0.22f) * b / bays, z1 = 0.1f + (Long - 0.22f) * (b + 1f) / bays;
                int o = b % 2;
                s.Beam(C(o, z0), C(1 - o, z1), 0.026f).Beam(C(2 + o, z0), C(3 - o, z1), 0.026f).Beam(C(0, z1), C(1, z1), 0.03f).Beam(C(2, z1), C(3, z1), 0.03f).Beam(C(0, z1), C(2, z1), 0.026f).Beam(C(1, z1), C(3, z1), 0.026f);
                if (b % 3 == 1) s.Box(new Vector3(0f, 0f, (z0 + z1) * 0.5f), new Vector3(0.2f, 0.18f, 0.16f));
                if (b % 3 == 2) for (int r = -1; r <= 1; r++) s.Beam(new Vector3(r * 0.11f, 0.07f, z0), new Vector3(r * 0.11f, 0.2f, z0), 0.02f).Beam(new Vector3(r * 0.11f, -0.07f, z0), new Vector3(r * 0.11f, -0.2f, z0), 0.02f);
            }
            s.Box(new Vector3(0f, 0f, 0.03f), new Vector3(0.36f, 0.24f, 0.2f)).Box(new Vector3(0f, 0f, Long - 0.08f), new Vector3(0.34f, 0.2f, 0.1f));
            s.Beam(new Vector3(-0.24f, 0f, 0f), new Vector3(0.24f, 0f, 0f), 0.12f);
            return s.Done("recall mast");
        }

        static Mesh LampMesh()
        {
            var s = new Sculpt();
            s.Box(Vector3.zero, new Vector3(0.24f, 0.1f, 0.03f)).Box(new Vector3(0f, 0f, 0.005f), new Vector3(0.3f, 0.03f, 0.03f));
            return s.Done("recall lamp");
        }

        // ---------------------------------------------------------------- how it moves, and what it hits

        float Off => Depth / Mathf.Max(6f, Rush);

        void Turn()
        {
            float off = Off;
            model.localRotation = Quaternion.Euler(0f, 0f, (at - spin * off) * Mathf.Rad2Deg);
            for (int i = 0; i < Masts; i++)
            {
                bool goes = i != stays;
                float u = goes ? Mathf.Clamp01((falls[i] - off) / Fall) : 0f, k = u * u * (1.6f - 0.6f * u);
                // Down with its own weight, and one short bounce in the fork.
                float since = falls[i] - Fall - off, ring = goes && since > 0f ? 2.2f * Mathf.Exp(-since * 9f) * Mathf.Abs(Mathf.Sin(since * 16f)) : 0f;
                float f = (Up * (1f - k) + ring) * Mathf.Deg2Rad;
                masts[i].localRotation = Quaternion.LookRotation(new Vector3(0f, -Mathf.Cos(f), Mathf.Sin(f)), new Vector3(0f, -Mathf.Sin(f), -Mathf.Cos(f)));
                bool warned = goes && off < falls[i] + 0.75f;
                Material m = !warned ? this.off : u >= 1f ? down : Mathf.Repeat(Time.time * 7f, 1f) < 0.6f ? next : this.off;
                if (lamps[i].sharedMaterial != m) lamps[i].sharedMaterial = m;
                if (u < 1f || landed[i]) continue;
                landed[i] = true;
                AudioHub.I.Play(Sfx.Boom, 0.35f, 0.7f + 0.05f * i);
                Effects.I.Sparks(model.TransformPoint(new Vector3(X(i), Latch, -0.1f)), new Color(1f, 0.6f, 0.35f), 4);
                if (Depth < 60f) Juice.I.Shake(0.08f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            Turn();
            if (Cross(game, Depth, 1.7f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.9f);
                game.AddScore(350, game.Player.Position);
                Juice.I.Shake(0.12f);
            }
            if (Past) Remove();
        }

        /// <summary>In the gate's own turning, with every mast that is going to fall down.</summary>
        bool Shut(Vector2 q, float hull)
        {
            if (q.y > Foot - 0.05f - hull || q.y < Latch + 0.1f - hull || Mathf.Abs(q.x) > Post - 0.2f - hull) return true;
            for (int i = 0; i < Masts; i++) if (i != stays && Mathf.Abs(q.x - X(i)) < Wide + hull) return true;
            return false;
        }

        bool Meet(Vector2 p, float hull, float turn)
        {
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            return Shut(new Vector2(p.x * c + p.y * s, p.y * c - p.x * s), hull);
        }

        /// <summary>The middle of every stretch of the ring a whole ship fits through.</summary>
        void FindWays()
        {
            const int n = 360;
            bool Open(int i) { float a = i * Tunnel.TwoPi / n; return !Shut(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 0.14f); }
            int start = 0;
            while (start < n && Open(start)) start++;
            for (int i = start; i < start + n; i++)
            {
                if (!Open(i)) continue;
                int from = i;
                while (Open(i + 1)) i++;
                if (i - from > 8) ways.Add((from + i) * 0.5f * Tunnel.TwoPi / n);
            }
        }

        protected override bool Touches(Vector2 p, float hull) => Meet(p, hull, at - spin * Off);

        public override bool Threatens(float angle, float within) => Depth > -2.2f && Depth < Rush * within && Meet(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.14f, at);

        /// <summary>Only the next one to arrive says where to be: the nearer way through.</summary>
        public override float LaneAt(float angle)
        {
            foreach (FoldingMasts f in flying) if (f != this && f.Depth > -2.2f && f.Depth < Depth) return float.NaN;
            if (Depth < -2.2f || Off > 2.4f) return float.NaN;
            float best = float.MaxValue;
            foreach (float w in ways) { float d = Tunnel.Delta(angle, at + w); if (Mathf.Abs(d) < Mathf.Abs(best)) best = d; }
            return Tunnel.Wrap(angle + Mathf.Clamp(best, -1.3f, 1.3f));
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            // Those that have not fallen yet are not in the way.
            if (Off > First - Every * 4f - Fall && Off < First || !Meets(Depth - 0.8f, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, new Color(1f, 0.7f, 0.5f), 2);
            return true;
        }
    }

    /// <summary>
    /// The order goes out (RSG-T210): three times, from every mast at once, and far down the way a white ship the size of a station, going by, stops
    /// and turns her bow to you. Then her lights go out and she drops from sight; she is the next thing you meet.
    /// </summary>
    public sealed class Answer : StageScene
    {
        const float Turns = 2.2f, Drops = 5f;
        Transform ship, burn;
        int sent;

        public static void Begin(Game g)
        {
            Answer s = Begin<Answer>(g, "Answer");
            s.ship = WhiteShip.Make(s.transform, 46f, 1.5f);
            Rim.Light(s.ship, new Color(1f, 0.72f, 0.42f), new Vector3(8f, -26f, 18f), 1f);
            s.burn = Exhaust.Make(s.ship, 1.6f, 13f, new Color(1f, 0.42f, 0.3f), new Vector3(0f, -1f, -9f), Quaternion.identity);
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            if (sent < 3 && Age > 0.3f + sent * 1.1f)
            {
                sent++;
                AudioHub.I.Play(Sfx.Warning, 0.9f, 0.45f);
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.35f);
                Juice.I.Flash(new Color(1f, 0.2f, 0.1f), 0.16f);
                Juice.I.Shake(0.25f);
            }
            float turn = Tunnel.EaseInOut(Mathf.Clamp01((Age - Turns) / 2f)), on = Mathf.Min(Age, Turns) + 1.1f * Mathf.Clamp01((Age - Turns) / 2.2f) * (2f - Mathf.Clamp01((Age - Turns) / 2.2f)), drop = Mathf.Max(0f, Age - Drops);
            // Across from the left, out of the haze; then, once she has seen you, away below.
            Vector3 at = new Vector3(-112f + 33f * on, 27f - 30f * drop * drop, 205f + 150f * (1f - Tunnel.EaseOut(Mathf.Clamp01(Age / 2f))) + 14f * drop * drop) + Bend(200f) * 0.6f;
            ship.localPosition = at;
            float bank = -24f * Mathf.Sin(turn * Mathf.PI);
            ship.localRotation = Quaternion.Euler(12f * turn, Mathf.Lerp(90f, 180f, turn), bank);
            burn.localScale = Vector3.one * Mathf.Lerp(1f, 0.25f, turn);
            if (Age > Drops + 3.2f) Destroy(gameObject);
        }
    }
}
