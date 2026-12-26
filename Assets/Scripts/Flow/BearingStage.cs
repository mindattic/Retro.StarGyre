using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;

namespace StarGyre
{
    /// <summary>Stage 75, THE BEARING RACE (RSG-T139).</summary>
    static class BearingStage
    {
        static float Me(Game g) => g.Player.Alive ? g.Player.Angle : -Mathf.PI * 0.5f;

        /// <summary>Ranks of spheres in their cage, closing on each other and parting. In the middle, two so well polished that you fly between ten thousand of yourself.</summary>
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(75);
            l.Add(new WaveStep(new WaveSpec { Pattern = "3334333433343334", Also = "Spinner", Streams = 2, SpinTurns = 1.6f, EnterTime = 2.4f, FormationSpin = 0.4f, DiveEvery = 2.1f, FireEvery = 2.7f, ShotSpeed = 16f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Bearing ranks ahead. Go in where the gap is opening.", 2f));
            l.Add(new HazardStep().Add(0.2f, g => BearingRanks.Come(g, "PPTP", 1.9f, Me(g))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "8338833883388338", Also = "Charger PackLeader", Streams = 3, SpinTurns = -1.5f, TwoRings = true, FormationSpin = -0.35f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 19f }));
            l.Add(new TogetherStep(
                new HazardStep().Add(0.6f, g => BearingRanks.Come(g, "GTGP", 2.2f, Me(g) + 0.6f)),
                new WaveStep(new WaveSpec { Pattern = "33433433", Also = "Strafer", Streams = 2, SpinTurns = 1.3f, HoldZ = 13f, EnterTime = 2.6f, DiveEvery = 3.2f, FireEvery = 99f, TimeLimit = 13f })));
            // The moment: nothing else in the sky.
            l.Add(new WaitStep(0.6f));
            l.Add(new SceneStep(g => EndlessLine.Pass(g), 8.4f));
            StageKit.Breather(l, "Clear track - free points", 1.8f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "4384338433843384338", Also = "Splitter Spinner Flanker", Streams = 4, SpinTurns = 1.8f, TwoRings = true, FormationSpin = 0.5f, DiveEvery = 1.5f, FireEvery = 1.9f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 21f }));
            l.Add(new BannerStep("", "Ranks closing up. Same gaps, less time.", 1.8f));
            l.Add(new HazardStep().Add(0.2f, g => BearingRanks.Come(g, "TPGPTPG", 1.45f, Me(g))));
            StageKit.BossFight(l, 75, "One of the bearings is armoured, and it is coming across");
            return l;
        }
    }

    /// <summary>What stage 75's spheres are made of (RSG-T139): turned steel balls with a seam, a worn band either side of it and a cap at each pole.</summary>
    static class BearingSteel
    {
        static Material mirror, worn;
        static Material Bright => mirror != null ? mirror : mirror = Mirrorback.Mirror(0.4f, 0.8f);
        static Material Worn => worn != null ? worn : worn = Mirrorback.Mirror(0.9f, 0.5f);
        public static Material Bronze => Skins.Of(Surface.Plate, new Color(0.4f, 0.25f, 0.11f), 2.4f, 0.08f);
        public static Material Iron => Skins.Of(Surface.Plate, new Color(0.12f, 0.125f, 0.145f), 2f, 0.05f);

        static Mesh Zone(string key, float from, float to, float r, int rows) => MeshKit.Keep("bearing zone " + key, () =>
        {
            // Smoothly lit, so that it is a ball and not a gem.
            const int round = 40;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= rows; i++)
                for (int k = 0; k <= round; k++)
                {
                    float lat = Mathf.Lerp(from, to, i / (float)rows), a = k * Tunnel.TwoPi / round;
                    var d = new Vector3(Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(a), Mathf.Cos(lat) * Mathf.Sin(a));
                    v.Add(d * r); n.Add(d);
                    if (i == rows || k == round) continue;
                    int at = i * (round + 1) + k, up = at + round + 1;
                    t.AddRange(new[] { at, up + 1, at + 1, at, up, up + 1 });
                }
            if (Vector3.Dot(Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]), n[t[0]]) < 0f)
                for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            var m = new Mesh { name = "bearing zone" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        });

        /// <summary>A ball of radius 1 on a node of that size, poles on its x.</summary>
        public static Transform Ball(Transform on, Vector3 at, float r)
        {
            Transform t = Node(on, "Sphere", at);
            t.localScale = Vector3.one * r;
            const float seam = 0.022f, band = 0.34f, pole = 1.42f;
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "Skin", Zone("a" + s, s * band, s * pole, 1f, 10), Bright);
                Bit(t, "Band", Zone("b" + s, s * seam, s * band, 0.993f, 4), Worn);
                Bit(t, "Pole cap", Turned("bearing cap", 18, -0.1f, 0.2f, 0f, 0.17f, 0.02f, 0.13f, 0.005f, 0.09f, 0.03f, 0.07f, 0.03f, 0f), Iron, P(s * 0.985f, 0f, 0f), P(0f, s * 90f, 0f));
                for (int k = 0; k < 6; k++) Bit(t, "Stud", Turned("bearing stud", 6, -0.03f, 0.028f, 0.03f, 0.026f, 0.03f, 0f), Iron, Quaternion.Euler(k * 60f, 0f, 0f) * P(s * 0.93f, 0.36f, 0f), P(0f, s * 90f, 0f));
            }
            Bit(t, "Joint", Zone("seam", -seam * 1.2f, seam * 1.2f, 0.972f, 1), Iron);
            return t;
        }
    }

    /// <summary>
    /// Stage 75's ranks (RSG-T139): spheres in a length of their own broken cage, coming past level with the lane. P is four that close on each
    /// other in pairs and part again, opening as they reach you; T is six turning round with one gone; G is one great sphere rolling round
    /// the outside with two small ones across from it. What kills is each ball, as round as you see it.
    /// </summary>
    public sealed class BearingRanks : Reach
    {
        const float Lane = 8f, Swing0 = 0.5f;
        const int Pair = 0, Turning = 1, Great = 2;
        struct Ball { public Transform T; public float Angle, Out, R, Way; }
        readonly Dictionary<Row, Ball[]> balls = new Dictionary<Row, Ball[]>();

        /// <summary>One letter for each rank, so many seconds apart; the first has a gap over that angle.</summary>
        public static BearingRanks Come(Game g, string ranks, float every, float over)
        {
            BearingRanks b = Begin<BearingRanks>(g, "Bearing ranks");
            for (int i = 0; i < ranks.Length; i++)
            {
                Row r = b.Add(i == 0 ? 0.1f : every, ranks[i] == 'P' ? Pair : ranks[i] == 'T' ? Turning : Great, over + i * 2.1f * (i % 2 == 0 ? 1f : -1f));
                r.Swing = i % 2 == 0 ? 1f : -1f;
                r.Phase = 0.9f * (i % 3 - 1);
            }
            return b;
        }

        protected override float Deep => 6.4f;

        /// <summary>Where a ball stands with t seconds to go. Pairs are most of the way apart as they reach you, and still going.</summary>
        static float AngleOf(Row r, in Ball b, float t)
        {
            if (r.Kind == Pair) return b.Angle + b.Way * Swing0 * Mathf.Sin(1.05f - t * 1.9f) + 0.12f * r.Swing * t;
            return b.Angle - r.Swing * (r.Kind == Turning ? 0.72f : 0.95f) * t;
        }

        protected override void Build(Row r)
        {
            Ball New(float angle, float outward, float size, float way = 0f) => new Ball { Angle = angle, Out = outward, R = size, Way = way, T = BearingSteel.Ball(r.T, Vector3.zero, size) };
            Ball[] all;
            if (r.Kind == Pair)
            {
                // Each side of r.At the two draw apart; the next two close.
                all = new Ball[4];
                for (int k = 0; k < 4; k++) all[k] = New(r.At + (k - 0.5f) * Mathf.PI * 0.5f, Lane, 2.7f, k % 2 == 0 ? -1f : 1f);
            }
            else if (r.Kind == Turning)
            {
                all = new Ball[5];
                for (int k = 0; k < 5; k++) all[k] = New(r.At + (k + 1f) * Mathf.PI / 3f, Lane, 2f);
            }
            else all = new[] { New(r.At + Mathf.PI, 10.6f, 5.4f), New(r.At + 0.75f, Lane + 0.2f, 1.9f), New(r.At - 0.75f, Lane + 0.2f, 1.9f) };
            balls[r] = all;
            Cage(r, all);
            Pose(r, (r.S - Flown) / Speed, 0f);
        }

        /// <summary>The cage they rode in: a bronze rail round the outside in lengths, cracked off in one place, with the pocket horns that kept them apart.</summary>
        void Cage(Row r, Ball[] all)
        {
            Transform c = Node(r.T, "Cage");
            float ring = Lane + (r.Kind == Pair ? 4.1f : r.Kind == Turning ? 3.5f : 9.4f);
            const int lengths = 12;
            int gone = r.N * 5 % lengths;
            for (int k = 0; k < lengths; k++)
            {
                if (k == gone) continue;
                float a = r.At + k * Tunnel.TwoPi / lengths;
                bool torn = k == (gone + 1) % lengths || k == (gone + lengths - 1) % lengths;
                Bit(c, "Rail", Rail(ring, torn), BearingSteel.Bronze, Vector3.zero, P(0f, 0f, a * Mathf.Rad2Deg));
                Transform j = Node(c, "Joint", Forge.Polar(a - Mathf.PI / lengths, ring + 0.45f, 0f), P(0f, 0f, a * Mathf.Rad2Deg - 90f - 15f));
                Of("VoidWhale_Parts_Buffer", BearingSteel.Iron).Fill(1.3f, 1.5f, 2.4f).Put(j);
                for (int s = -1; s <= 1; s += 2) Bit(j, "Pin", Turned("bearing pin", 8, -0.1f, 0.2f, 0.12f, 0.18f, 0.12f, 0f), BearingSteel.Iron, P(0f, s * 0.4f, -1.25f), P(0f, 180f, 0f));
            }
            Kitbash.Join(c);
        }

        static Mesh Rail(float ring, bool torn)
        {
            const float half = Mathf.PI / 12f;
            Vector3[] path = System.Array.ConvertAll(new[] { -1f, -0.75f, -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.75f, 1f }, u => Forge.Polar(u * half, ring + 0.45f + (torn ? 0.5f * u * u : 0f), 0f));
            return Foundry.Rod($"bearing rail {ring} {torn}", 8, 0.62f, torn ? 0.4f : 0.62f, path);
        }

        protected override void Pose(Row r, float t, float dt)
        {
            foreach (Ball b in balls[r])
            {
                float a = AngleOf(r, b, t), was = AngleOf(r, b, t + dt);
                b.T.localPosition = Forge.Polar(a, b.Out, 0f);
                // It rolls on the race outside it, and towards you along it.
                float round = -Tunnel.Delta(was, a) * b.Out / b.R * Mathf.Rad2Deg;
                b.T.localRotation = Quaternion.AngleAxis(round, Vector3.forward) * Quaternion.AngleAxis(dt * 95f / b.R * 2f, new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f)) * b.T.localRotation;
            }
        }

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            if (!balls.TryGetValue(r, out Ball[] all)) return false;
            float z = t * Speed;
            foreach (Ball b in all)
            {
                float a = AngleOf(r, b, t), reach = b.R + hull;
                if ((p - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * b.Out).sqrMagnitude + z * z < reach * reach) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Stage 75's moment: two spheres come level ahead and hold there, one each side, so well ground that each shows you in the other, and that
    /// one in the first again, smaller and smaller and out of sight. They bank when you do, each a little after the one before. Harmless.
    /// </summary>
    public sealed class EndlessLine : StageScene
    {
        const int Deep = 26;
        const float Size = 9.5f, In = 2.6f, Out = 7f;
        readonly Transform[] ball = new Transform[2], shown = new Transform[Deep * 2];
        readonly float[] bank = new float[240];
        int head;

        public static void Pass(Game g) => Begin<EndlessLine>(g, "Endless line").Raise();

        void Raise()
        {
            for (int s = 0; s < 2; s++)
            {
                ball[s] = Node(transform, "Side");
                BearingSteel.Ball(ball[s], Vector3.zero, Size);
            }
            for (int i = 0; i < shown.Length; i++)
            {
                int k = i / 2;
                float far = Mathf.Pow(0.86f, k);
                // Five shades of it, going down into the steel.
                float shade = Mathf.Ceil(far * 5f) / 5f;
                Material m = Skins.Of(Surface.Plate, new Color(0.62f, 0.72f, 0.86f) * shade, 0.9f, 0.1f + 0.5f * shade, new Color(0.35f, 0.75f, 1f) * shade);
                shown[i] = Node(ball[i % 2], "Kestrel");
                Bit(shown[i], "Picture", MeshKit.Ship(), m).localScale = new Vector3(1f, 1f, 0.1f);     // flat in the surface
            }
            for (int i = 0; i < bank.Length; i++) bank[i] = Turned();
            Step(0f);
        }

        float Turned() => G.Player.Alive ? G.Player.Angle * Mathf.Rad2Deg + 90f : 0f;

        protected override void Step(float dt)
        {
            float z = Age < In ? Mathf.Lerp(170f, 24f, Tunnel.EaseOut(Age / In)) : Age < Out ? 24f - (Age - In) * 0.7f : 21f - 26f * (Age - Out) * (Age - Out);
            if (z < -40f) { Destroy(gameObject); return; }
            head = (head + 1) % bank.Length;
            bank[head] = Turned();
            for (int s = 0; s < 2; s++) ball[s].localPosition = Bend(z) - Bend(0f) + new Vector3((s * 2 - 1) * 21.5f, 1.5f, z);
            for (int i = 0; i < shown.Length; i++)
            {
                int k = i / 2;
                float side = i % 2 * 2 - 1, u = 1f - Mathf.Pow(0.86f, k + 0.6f), size = 1.35f * Mathf.Pow(0.86f, k), a = Mathf.Lerp(72f, 14f, u) * Mathf.Deg2Rad;
                // From the edge that faces the other ball round toward the middle of the side you see.
                Vector3 n = new Vector3(-side * Mathf.Sin(a), 0.1f * u, -Mathf.Cos(a)).normalized;
                shown[i].localPosition = n * (Size * 1.006f);
                shown[i].localRotation = Quaternion.LookRotation(-n, Vector3.up) * Quaternion.Euler(0f, 0f, bank[(head - k * 3 + bank.Length * 2) % bank.Length]);
                shown[i].localScale = Vector3.one * size;
            }
        }
    }
}
