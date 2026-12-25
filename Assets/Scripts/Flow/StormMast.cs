using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 50, STORM MAST (RSG-T133): where the four falling worlds meet. Pieces of all of them hang in the way, each still under its own
    /// weather, and for one moment the worlds themselves stand in a ring with something bright a long way down between them.
    /// </summary>
    static class StormMast
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(50);
            // A letter to a piece: I ice, E embers, V vines, S sand, and D two at once, ice under fire.
            HazardStep Pieces(float delay, float every, string rows) => new HazardStep().Add(delay, g => FourWeathers.Create(g, every, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "FMOTFMOTF", Streams = 3, SpinTurns = 1.6f, EnterTime = 2.6f, FormationSpin = 0.32f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 16.5f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Pieces of four worlds - each has its own weather", 2.4f));
            l.Add(Pieces(0.1f, 2.6f, "IVES"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "IFFIFFIFFIFF", Also = "Jammer Lancer", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.36f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Ice slides - fire falls", 1.8f));
            l.Add(new TogetherStep(
                Pieces(0.4f, 2.4f, "IDSVED"),
                new WaveStep(new WaveSpec { Pattern = "MTMMTM", Also = "Strafer", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.8f, FormationSpin = 0.3f, DiveEvery = 2.7f, FireEvery = 2.9f, ShotSpeed = 16f, TimeLimit = 15f })));
            // The moment: the four worlds stand in line, and there is a light between them.
            l.Add(new SceneStep(g => WorldsInLine.Create(g), 10f));
            StageKit.Breather(l, "The storm holds its breath - free points", -1.7f);
            l.Add(new BannerStep("", "Here it all comes", 1.6f));
            l.Add(Pieces(0.1f, 2.15f, "EISDVSID"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "FMOTFMOTFMOTFMOT", Also = "Lancer Flanker RepairTender", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.42f, DiveEvery = 1.6f, FireEvery = 2f, ShotSpeed = 17.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 50, "The mast is answering. Something moored to it is taking aim");
            return l;
        }
    }

    /// <summary>
    /// Broken pieces of the four worlds, adrift across the lane. The rock itself fills one side of the ring; what falls or hangs from it fills
    /// a strip right down the rest: clinkers off the burning one, lianas from the green one, a sandfall from the desert. The ice has none, but
    /// it is slick with melt and slides in and out as it goes.
    /// </summary>
    public sealed class FourWeathers : Works9
    {
        sealed class Piece
        {
            public char Kind;
            public float Toward, Cut, Slide, Beat;            // which side it comes in from, how far from the middle its face stands
            public Vector2[] Strips = new Vector2[0];        // x and half width of what comes down from it
            public Transform T;
            public readonly List<Transform> Falling = new List<Transform>();
            public readonly List<Vector3> At = new List<Vector3>();       // each one's x, phase, z
        }

        const float Fall = 34f, Period = 8f;
        protected override float Deep => 2.6f;
        protected override float Early => 1.15f;
        protected override float Long => 9f;

        public static FourWeathers Create(Game g, float every, string rows)
        {
            var w = Begin<FourWeathers>(g, "Four Weathers");
            const float up = Mathf.PI * 0.5f;
            w.Lay(every, rows.Length, i =>
            {
                float s = i % 2 == 0 ? 1f : -1f, side = s > 0f ? 0f : Mathf.PI;
                switch (rows[i])
                {
                    case 'I': return new[] { new Piece { Kind = 'I', Toward = side, Cut = 3f, Slide = 1.7f, Beat = i * 1.9f } };
                    case 'E': return new[] { new Piece { Kind = 'E', Toward = up, Cut = 5.2f, Strips = new[] { new Vector2(s * 3.2f, 1.1f) } } };
                    case 'V': return new[] { new Piece { Kind = 'V', Toward = up, Cut = 5.6f, Strips = new[] { new Vector2(s * -5.6f, 0.5f), new Vector2(s * 0.2f, 0.5f), new Vector2(s * 5.4f, 0.5f) } } };
                    case 'S': return new[] { new Piece { Kind = 'S', Toward = up, Cut = 4.8f, Strips = new[] { new Vector2(s * 2.4f, 2.7f) } } };
                    default: return new[]
                    {
                        new Piece { Kind = 'E', Toward = up, Cut = 5.6f, Strips = new[] { new Vector2(s * 1.4f, 1.1f) } },
                        new Piece { Kind = 'I', Toward = -up, Cut = 5f, Slide = 0.8f, Beat = i * 1.9f }
                    };
                }
            });
            foreach (char k in "IEVS") Destroy(w.Rock(k, w.transform).gameObject);
            return w;
        }

        static float Hash(int a, int b) { float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return s - Mathf.Floor(s); }

        /// <summary>A piece of one world, its broken face at y 0 and everything it was going away along +y.</summary>
        Transform Rock(char kind, Transform on) => Copy("piece" + kind, on, t =>
        {
            Material body, vein, top;
            switch (kind)
            {
                case 'I': body = Skins.Of(Surface.Ice, new Color(0.5f, 0.68f, 0.8f), 7f, 0.14f); vein = Skins.Of(Surface.Ice, new Color(0.26f, 0.5f, 0.72f), 4f, 0.3f); top = Look.Lit(new Color(0.8f, 0.88f, 0.95f), 0.16f); break;
                case 'E': body = Skins.Of(Surface.Rock, new Color(0.13f, 0.11f, 0.115f), 6f, 0.05f); vein = Skins.Of(Surface.Molten, new Color(0.32f, 0.12f, 0.06f), 3f, 0.25f, new Color(1f, 0.4f, 0.08f) * 1.5f); top = Skins.Of(Surface.Rock, new Color(0.2f, 0.17f, 0.17f), 4f, 0.06f); break;
                case 'V': body = Skins.Of(Surface.Rock, new Color(0.3f, 0.25f, 0.18f), 6f, 0.08f); vein = Skins.Of(Surface.Hide, new Color(0.2f, 0.36f, 0.12f), 3f, 0.16f); top = Look.Lit(new Color(0.3f, 0.5f, 0.13f), 0.22f); break;
                default: body = Skins.Of(Surface.Sand, new Color(0.62f, 0.44f, 0.27f), 7f, 0.1f); vein = Skins.Of(Surface.Rock, new Color(0.45f, 0.29f, 0.18f), 4f, 0.08f); top = Skins.Of(Surface.Sand, new Color(0.8f, 0.6f, 0.36f), 5f, 0.14f); break;
            }
            // Broken strata: courses of blocks, each course wider than the one below it, no two faces quite in line.
            Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
            for (int row = 0; row < 4; row++)
                for (int i = -4; i <= 4; i++)
                    for (int d = 0; d < 2; d++)
                    {
                        int n = row * 40 + i * 3 + d + 60;
                        float wide = 8.5f + 2.4f * row, x = i * wide / 4.4f + 0.7f * (Hash(n, 1) - 0.5f), high = 3.4f + 1.2f * Hash(n, 2);
                        if (Mathf.Abs(i) == 4 && Hash(n, 3) < 0.45f) continue;
                        var size = new Vector3(wide / 4.4f * 1.25f, high, 4.2f + 1.8f * Hash(n, 4));
                        var at = new Vector3(x, 0.25f + high * 0.5f + row * 3f + (row == 0 ? 0.35f * Hash(n, 5) : 0f), 0.4f + d * 4.4f);
                        Quaternion q = Quaternion.Euler(6f * (Hash(n, 6) - 0.5f), 30f * (Hash(n, 7) - 0.5f), row == 0 ? 3f * (Hash(n, 8) - 0.5f) : 14f * (Hash(n, 8) - 0.5f));
                        if (kind == 'E') a.Tube(new[] { at - q * Vector3.up * high * 0.5f, at + q * Vector3.up * high * 0.6f }, new[] { size.x * 0.56f, size.x * 0.52f }, 6);
                        else (n % 4 == 1 ? b : a).Box(at, size, q);
                        if (kind == 'E') a.Box(at + Vector3.forward * 0.2f, new Vector3(size.x * 0.95f, high, size.z * 0.6f), q);
                    }
            // What runs in the cracks, and what was on top of it.
            for (int i = 0; i < 12; i++)
            {
                float x = (i - 5.5f) * 1.5f, y0 = 0.8f + 1.2f * Hash(i, 21);
                b.Tube(new[] { new Vector3(x, y0, -1.9f), new Vector3(x + 0.8f * (Hash(i, 22) - 0.5f), y0 + 3f, -2f), new Vector3(x + 1.8f * (Hash(i, 23) - 0.5f), y0 + 7.5f, -2.3f) }, new[] { 0.12f, 0.42f, 0.2f }, 6);
            }
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3((i - 4f) * 2.7f, 12.6f + 1.2f * Hash(i, 31), 1f + 3f * Hash(i, 32));
                if (kind == 'I') c.Tube(new[] { at, at + new Vector3(0.6f * (Hash(i, 33) - 0.5f), 3.5f + 2f * Hash(i, 34), 0f) }, new[] { 1.3f, 0.05f }, 6);
                else if (kind == 'E') c.Tube(new[] { at, at + Vector3.up * (1.5f + 3f * Hash(i, 34)) }, new[] { 1.4f, 1.3f }, 6);
                else c.Lump(at, kind == 'V' ? new Vector3(2.2f, 1.7f, 2.2f) : new Vector3(3.2f, 0.9f, 3f), Quaternion.identity, kind == 'V' ? 0.2f : 0.06f, 8, 5);
            }
            // The broken face: icicles, roots or loose stone, too short to reach into the way.
            for (int i = 0; i < 15; i++)
            {
                var at = new Vector3((i - 7f) * 1.15f, 0.5f, -1.2f + 4.5f * Hash(i, 41));
                (kind == 'V' ? b : c).Tube(new[] { at, at + new Vector3(0.3f * (Hash(i, 42) - 0.5f), -0.35f, 0f), at + new Vector3(0.7f * (Hash(i, 42) - 0.5f), -0.5f - 0.35f * Hash(i, 43), 0f) }, new[] { 0.32f, 0.18f, 0.02f }, 5);
            }
            MeshKit.Child(t, "Stone", a.Done("world piece"), body, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Vein", b.Done("world vein"), vein, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Crown", c.Done("world crown"), top, Vector3.zero, Vector3.zero);
            if (kind == 'S')        // a corner of something built there
                for (int i = 0; i < 4; i++) Smith.Of("SpaceExcalibur_Armor_01", vein).Fill(1f, 3f, 2.4f).Put(t, new Vector3(-6f + 4f * i, 14f, 0.5f), new Vector3(0f, 90f, 6f * (i - 1.5f)));
        });

        static Mesh SandRope(int kind) => MeshKit.Keep("sandfall rope" + kind, () =>
        {
            const int n = 40;
            var path = new Vector3[n + 1]; var thick = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float y = -i * (Fall + Period) / n, u = y / Period * Tunnel.TwoPi;
                path[i] = new Vector3(0.1f * Mathf.Sin(u + kind), y, 0.2f * Mathf.Sin(u * 2f + kind));
                thick[i] = 0.62f * (0.84f + 0.1f * Mathf.Sin(u * 3f + kind * 2f) + 0.06f * Mathf.Sin(u * 5f + kind));
            }
            return new Sculpt().Tube(path, thick, 6).Done("sandfall");
        });

        static Mesh Clinker(int kind) => MeshKit.Keep("clinker" + kind, () => new Sculpt()
            .Lump(Vector3.zero, new Vector3(0.62f, 0.95f, 0.6f), Quaternion.Euler(0f, 0f, 12f * kind), 0.34f, 7, 5)
            .Lump(new Vector3(0.25f, 0.6f, 0.1f), new Vector3(0.36f, 0.55f, 0.34f), Quaternion.Euler(20f, 0f, 30f), 0.34f, 6, 4).Done("clinker"));

        static Mesh Liana(int kind) => MeshKit.Keep("liana" + kind, () =>
        {
            const int n = 22;
            var s = new Sculpt();
            for (int k = 0; k < 2; k++)
            {
                var path = new Vector3[n + 1]; var thick = new float[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float y = 3f - i * 1.25f, a = y * 0.8f + k * Mathf.PI + kind;
                    path[i] = new Vector3(0.16f * Mathf.Cos(a), y, 0.16f * Mathf.Sin(a));
                    thick[i] = 0.24f * (1f - 0.7f * i / n);
                }
                s.Tube(path, thick, 6);
            }
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.4f;
                Vector3 at = new Vector3(0f, 1f - i * 0.95f, 0f), d = new Vector3(Mathf.Cos(a), -0.6f, Mathf.Sin(a)).normalized * 0.62f, w = Vector3.Cross(d, Vector3.up).normalized * 0.16f;
                s.Sheet(at, at + d * 0.5f + w, at + d, at + d * 0.5f - w).Sheet(at, at + d * 0.5f - w, at + d, at + d * 0.5f + w);
            }
            return s.Done("liana");
        });

        protected override void Build(Row r)
        {
            foreach (Piece p in (Piece[])r.Own)
            {
                p.T = Rock(p.Kind, r.T);
                p.T.localRotation = Quaternion.Euler(0f, 0f, p.Toward * Mathf.Rad2Deg - 90f);
                foreach (Vector2 strip in p.Strips)
                {
                    int n = p.Kind == 'E' ? 7 : p.Kind == 'S' ? 5 : 1;
                    for (int i = 0; i < n; i++)
                    {
                        Transform f;
                        if (p.Kind == 'E')
                        {
                            f = MeshKit.Child(r.T, "Clinker", Clinker(i % 3), Skins.Of(Surface.Molten, new Color(0.4f, 0.14f, 0.05f), 1.4f, 0.4f, new Color(1f, 0.45f, 0.1f) * 1.7f), Vector3.zero, Vector3.zero).transform;
                            Transform tail = MeshKit.Child(f, "Tail", Signals.Tail, Look.Halo(new Color(1f, 0.42f, 0.1f), 1.3f), Vector3.zero, new Vector3(-90f, 0f, 0f)).transform;
                            tail.localScale = new Vector3(1.3f, 1f, 5.5f);
                        }
                        else if (p.Kind == 'S') f = MeshKit.Child(r.T, "Sandfall", SandRope(i % 3), Skins.Of(Surface.Sand, i % 2 == 0 ? new Color(0.78f, 0.56f, 0.32f) : new Color(0.66f, 0.45f, 0.25f), 3f, 0.18f), Vector3.zero, Vector3.zero).transform;
                        else f = MeshKit.Child(r.T, "Liana", Liana(r.N % 3), Skins.Of(Surface.Hide, new Color(0.26f, 0.42f, 0.13f), 2f, 0.2f), Vector3.zero, Vector3.zero).transform;
                        p.Falling.Add(f);
                        float x = p.Kind == 'S' ? strip.x + (i - 2f) * (strip.y - 0.65f) * 0.5f : p.Kind == 'E' ? strip.x + (strip.y - 0.65f) * (i % 3 - 1f) : strip.x;
                        p.At.Add(new Vector3(x, p.Kind == 'E' ? i * Fall / 7f : i * 2.9f, (i % 3 - 1) * 0.7f));
                    }
                }
                // Its own weather, soft, all round it.
                Color c = p.Kind == 'I' ? new Color(0.7f, 0.9f, 1f) : p.Kind == 'E' ? new Color(1f, 0.4f, 0.12f) : p.Kind == 'V' ? new Color(0.6f, 0.9f, 0.4f) : new Color(1f, 0.75f, 0.42f);
                Lastlight.Glow(p.T, new Vector3(0f, 4f, 5f), c, 30f, p.Kind == 'E' ? 0.4f : 0.2f);
                Mesh grain = MeshKit.Keep("weather grain", () => MeshKit.Box(new Vector3(0.05f, 0.8f, 0.05f)));
                Transform sky = Smith.Node(r.T, "Weather");
                for (int i = 0; i < 26; i++) Smith.Bit(sky, "Grain", grain, Look.Glow(c, 0.9f), new Vector3((i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(12.6f, 21f, Hash(i, r.N + 51)), Mathf.Lerp(-13f, 15f, Hash(i, 52)), Mathf.Lerp(-4f, 9f, Hash(i, 53))), new Vector3(0f, 0f, p.Kind == 'S' ? 74f : 14f));
                Kitbash.Join(sky);
            }
            Pose(r, First, 5f, 0f);
        }

        static float Face(Piece p, float clock) => p.Cut + p.Slide * Mathf.Sin(clock * 1.5f + p.Beat);

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (Piece p in (Piece[])r.Own)
            {
                p.T.localPosition = Brine.At(p.Toward, Face(p, Clock));
                for (int i = 0; i < p.Falling.Count; i++)
                {
                    Vector3 at = p.At[i];
                    if (p.Kind == 'E')
                    {
                        float y = p.Cut + 1f - Mathf.Repeat(Clock * 15f + at.y, Fall);
                        p.Falling[i].localPosition = new Vector3(at.x, y, at.z);
                        p.Falling[i].localScale = Vector3.one * Mathf.Clamp01((p.Cut + 1f - y) * 0.7f + 0.2f);
                    }
                    else if (p.Kind == 'S') p.Falling[i].localPosition = new Vector3(at.x, p.Cut + 1.5f + Period - Mathf.Repeat(Clock * 13f + at.y, Period), at.z);
                    else { p.Falling[i].localPosition = new Vector3(at.x, p.Cut, 0f); p.Falling[i].localRotation = Quaternion.Euler(1.5f * Mathf.Sin(Clock * 1.1f + i), 0f, 1.2f * Mathf.Sin(Clock * 0.9f + i * 2f)); }
                }
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            foreach (Piece q in (Piece[])r.Own)
            {
                if (p.x * Mathf.Cos(q.Toward) + p.y * Mathf.Sin(q.Toward) > Face(q, Clock + later) - 0.5f - hull) return true;
                foreach (Vector2 s in q.Strips) if (Mathf.Abs(p.x - s.x) < s.y + hull && p.y < q.Cut) return true;
            }
            return false;
        }

        protected override float Lane(Row r, float t, float from)
        {
            for (int i = 0; i <= 36; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = from + s * i * Mathf.PI / 36f;
                    if (!Hits(r, Brine.At(a, Tunnel.RingRadius), HullHalf + 0.1f, t)) return Tunnel.Wrap(a);
                }
            return float.NaN;
        }
    }

    /// <summary>
    /// The moment of stage 50: ahead, through a break in the storm, the four worlds swing in round one place in the sky until their edges all
    /// but touch, and in the gap that is left there is one small point of light, much further down than any of them. Then they swing on.
    /// </summary>
    public sealed class WorldsInLine : StageScene
    {
        const float Far = 165f, Size = 19f, Meet = 5f, All = 10f;
        static readonly Color[] Hue = { new Color(0.62f, 0.86f, 1f), new Color(1f, 0.42f, 0.16f), new Color(0.5f, 0.9f, 0.36f), new Color(1f, 0.74f, 0.4f) };
        readonly MeshRenderer[] worlds = new MeshRenderer[4], rims = new MeshRenderer[4];
        MeshRenderer dark, point, shine;
        SoftLine ray;
        readonly Vector3[] line = new Vector3[2];

        public static void Create(Game g) { WorldsInLine s = Begin<WorldsInLine>(g, "Worlds In Line"); s.Build(); }

        /// <summary>The near half of a world, lit from upper right, its ground in its own pattern: broken ice, melt in seams, forest and water, dunes.</summary>
        static Mesh World(int kind) => MeshKit.Keep("world in line" + kind, () =>
        {
            const int around = 72, rows = 34;
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            Vector3 sun = new Vector3(0.45f, 0.62f, -0.64f).normalized;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= around; i++)
                {
                    float a = i * Tunnel.TwoPi / around, off = j / (float)rows * Mathf.PI * 0.5f;
                    var n = new Vector3(Mathf.Cos(a) * Mathf.Sin(off), Mathf.Sin(a) * Mathf.Sin(off), -Mathf.Cos(off));
                    float x = n.x * 5f + kind * 3f, y = n.y * 5f - kind, rough = Mathf.PerlinNoise(x + 20f, y + 20f) * 0.6f + Mathf.PerlinNoise(x * 2.7f + 40f, y * 2.7f + 40f) * 0.3f + Mathf.PerlinNoise(x * 6f + 60f, y * 6f + 60f) * 0.1f;
                    float day = Mathf.Clamp01(Vector3.Dot(n, sun) * 1.1f + 0.12f), lit;
                    Color hue = Hue[kind];
                    if (kind == 0) lit = 0.5f + 0.5f * Mathf.SmoothStep(0f, 1f, Mathf.Abs(rough - 0.5f) * 9f);
                    else if (kind == 1) { lit = 0.22f; float seam = Mathf.Exp(-(rough - 0.5f) * (rough - 0.5f) * 900f); day = Mathf.Max(day, seam); lit += seam; }
                    else if (kind == 2) { float land = Mathf.SmoothStep(0f, 1f, (rough - 0.47f) * 14f); hue = Color.Lerp(new Color(0.12f, 0.42f, 0.6f), hue, land); lit = 0.55f + 0.25f * rough; }
                    else lit = 0.6f + 0.25f * Mathf.Sin(n.y * 26f + 5f * rough);
                    float edge = Mathf.Clamp01((rows - j) * 0.6f);
                    v.Add(n); u.Add(new Vector2(0.5f, 0.5f));
                    c.Add(hue * (lit * day * edge));
                }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < around; i++) { int p = j * (around + 1) + i, q = p + around + 1; t.AddRange(new[] { p, p + 1, q, q, p + 1, q + 1 }); }
            var m = new Mesh { name = "world-in-line" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        });

        void Build()
        {
            // The clouds draw back first and leave a dark place to see them against.
            Material smoke = Look.Smoke();
            smoke.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.06f, 1f));
            dark = MeshKit.Child(transform, "Clearing", Look.HaloCard, smoke, Vector3.zero, Vector3.zero, 1f).GetComponent<MeshRenderer>();
            for (int i = 0; i < 4; i++)
            {
                rims[i] = MeshKit.Child(transform, "Air", Look.HaloCard, Look.Halo(Hue[i], 1f), Vector3.zero, Vector3.zero, 1f).GetComponent<MeshRenderer>();
                worlds[i] = MeshKit.Child(transform, "World", World(i), Look.Halo(Color.white, 1f), Vector3.zero, Vector3.zero, Size).GetComponent<MeshRenderer>();
            }
            ray = new SoftLine(transform, "Ray", new Color(1f, 0.95f, 0.8f), 2, true);
            shine = MeshKit.Child(transform, "Shine", Look.HaloCard, Look.Halo(new Color(1f, 0.93f, 0.75f), 1f), Vector3.zero, Vector3.zero, 1f).GetComponent<MeshRenderer>();
            point = MeshKit.Child(transform, "Point", Look.HaloCard, Look.Halo(Color.white, 1f), Vector3.zero, Vector3.zero, 1f).GetComponent<MeshRenderer>();
            Step(0f);
        }

        protected override void Step(float dt)
        {
            if (Age >= All) { Destroy(gameObject); return; }
            float show = Mathf.SmoothStep(0f, 1f, Age / 2f) * Mathf.SmoothStep(0f, 1f, (All - Age) / 1.8f);
            if (Railscape.I != null && !Ending) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.6f, show);
            Vector3 mid = Bend(Far) * 0.5f + new Vector3(0f, 1f, Far);
            // Each swings past the place at its own pace; only for a moment are they all round it.
            float off = (Age - Meet) / (All - Meet), near = Mathf.Exp(-(Age - Meet) * (Age - Meet) * 1.1f);
            dark.transform.localPosition = mid + Vector3.forward * 25f;
            dark.transform.localScale = Vector3.one * 210f;
            Look.Fade(dark, new Color(0.02f, 0.03f, 0.06f, 0.92f * show), Color.black, 0.999f);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + 90f * i) * Mathf.Deg2Rad, way = a + (62f + 9f * i) * Mathf.Deg2Rad * off * (0.4f + 0.6f * off * off), far = Size * 1.45f + (26f + 8f * (i % 3)) * off * off;
                Vector3 at = mid + new Vector3(Mathf.Cos(way) * far, Mathf.Sin(way) * far, i * 2f);
                worlds[i].transform.localPosition = at;
                worlds[i].transform.localRotation = Quaternion.Euler(0f, 0f, 14f * off + 20f * i);
                worlds[i].transform.localScale = Vector3.one * Size;
                Look.Fade(worlds[i], Color.white * (1.25f * show), Color.black, 0.999f);
                rims[i].transform.localPosition = at + Vector3.forward * 21f;
                rims[i].transform.localScale = Vector3.one * Size * 3.1f;
                Look.Fade(rims[i], Hue[i] * (0.3f * show), Color.black, 0.999f);
            }
            float flick = 1f + 0.06f * Mathf.Sin(Age * 9f) + 0.04f * Mathf.Sin(Age * 23f);
            Vector3 deep = mid + Vector3.forward * 22f;
            point.transform.localPosition = deep; shine.transform.localPosition = deep;
            point.transform.localScale = Vector3.one * (2.2f + 1.6f * near) * flick;
            shine.transform.localScale = Vector3.one * (7f + 20f * near) * flick;
            Look.Fade(point, Color.white * (2.4f * near), Color.black, 0.999f);
            Look.Fade(shine, new Color(1f, 0.93f, 0.75f) * (0.8f * near), Color.black, 0.999f);
            // One thin ray of it comes all the way up to you.
            line[0] = transform.TransformPoint(deep); line[1] = new Vector3(0f, 0f, 24f);
            ray.Lay(line, 2, 1.5f, 0.12f, false, 0.7f * near);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; ray?.Drop(); base.OnDestroy(); }
    }
}
