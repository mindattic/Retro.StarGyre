using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 57, STAINED VOID (RSG-T135): a hall walled in coloured glass, with great wheels of it turning across the lane, every one a pane short. Three
    /// screens stand across the hall with an arch in each and a window over it, and the ship in the middle one is the MERIDIAN.
    /// </summary>
    static class StainedVoidStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(58);
            // A wheel is where its gap will be as you go through, in twelfths of the way round from the right by way of the top (a and b are ten and eleven).
            HazardStep Wheels(float delay, float every, string gaps, float rate) => new HazardStep().Add(delay, g => GlassWheels.Create(g, every, gaps, rate));

            l.Add(new WaveStep(new WaveSpec { Pattern = "778778778", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Glass wheels - go through where the pane is missing", 2.3f));
            l.Add(Wheels(0.1f, 2f, "9306", 0.45f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWGWWGWWG", Also = "Lancer Decoy", Streams = 3, SpinTurns = 1.6f, EnterTime = 2.5f, FormationSpin = -0.32f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "They're turning faster - watch the gap, not the wheel", 2f));
            l.Add(new TogetherStep(
                Wheels(0.4f, 1.7f, "82b4917", 0.8f),
                new WaveStep(new WaveSpec { Pattern = "77W77W77", Streams = 2, SpinTurns = -1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.7f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: the story in the windows, and a name in it that you know.
            l.Add(new SceneStep(g => StoriedWindows.Create(g), 12f));
            StageKit.Breather(l, "Coloured light, and nothing in it - free points", 1.5f);
            l.Add(new BannerStep("", "Wheel behind wheel, all the way down", 1.8f));
            l.Add(Wheels(0.1f, 1.35f, "90358ba274", 0.95f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "7W87W87W87W87W8", Also = "Phalanx Sniper", Streams = 4, SpinTurns = -1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 58, "Something black is standing in the light");
            return l;
        }
    }

    /// <summary>
    /// Wheels of leaded glass in iron carriers, hung on chains across the hall and turning. Each has one great pane out, a sixth of the whole,
    /// and is mostly of one colour: rose, blue, gold, green, in that order.
    /// </summary>
    public sealed class GlassWheels : Works9
    {
        sealed class Wheel { public float Gap, Rate; public int Hue; public Transform Glass; public MeshRenderer[] Edges; }

        internal static readonly Color[] Hues = { new Color(0.95f, 0.2f, 0.3f), new Color(0.2f, 0.42f, 1f), new Color(1f, 0.64f, 0.16f), new Color(0.16f, 0.82f, 0.56f) };
        const float Rim = 15.2f, Half = 0.56f, Hub = 1.5f;
        protected override float Deep => 1.1f;
        protected override float Early => 1.1f;

        public static GlassWheels Create(Game g, float every, string gaps, float rate)
        {
            var w = Begin<GlassWheels>(g, "Glass Wheels");
            w.Lay(every, gaps.Length, i => new Wheel { Gap = (gaps[i] <= '9' ? gaps[i] - '0' : gaps[i] - 'a' + 10) * Tunnel.TwoPi / 12f, Rate = i % 2 == 0 ? rate : -rate, Hue = i % 4 });
            for (int i = 0; i < 4; i++) Destroy(w.Part("wheel" + i, w.transform).gameObject);
            Destroy(w.Part("carrier", w.transform).gameObject);
            return w;
        }

        /// <summary>A link of chain, long in y.</summary>
        internal static Mesh Link => MeshKit.Keep("hall chain link", () =>
        {
            var p = new Vector3[17]; var r = new float[17];
            for (int i = 0; i <= 16; i++) { float a = i * Tunnel.TwoPi / 16f; p[i] = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.62f + Mathf.Sign(Mathf.Sin(a)) * 0.5f, 0f); r[i] = 0.17f; }
            return new Sculpt().Tube(p, r, 6).Done("chain link");
        });

        internal static void Chain(Transform on, Vector3 from, float length, Material iron)
        {
            for (int i = 0; i < length / 1.85f; i++) MeshKit.Child(on, "Link", Link, iron, from + new Vector3(0f, i * 1.85f, 0f), new Vector3(0f, i % 2 * 90f, 0f));
        }

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material iron = Skins.Of(Surface.Plate, new Color(0.12f, 0.11f, 0.14f), 2.2f, 0.05f), lead = Look.Lit(new Color(0.035f, 0.03f, 0.045f), 0.02f);
            if (key == "carrier")
            {
                // The rim it runs in, with rollers, on two chains.
                MeshKit.Child(t, "Rim", Foundry.Lathe("glass carrier", 60, new Vector2(-0.8f, Rim + 0.2f), new Vector2(-0.8f, Rim + 1.5f), new Vector2(0.8f, Rim + 1.5f), new Vector2(0.8f, Rim + 0.2f), new Vector2(-0.8f, Rim + 0.2f)), iron, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 10; k++)
                {
                    float a = (k + 0.5f) * Tunnel.TwoPi / 10f;
                    MeshKit.Child(t, "Roller", Foundry.Lathe("glass roller", 12, new Vector2(-1f, 0f), new Vector2(-1f, 0.62f), new Vector2(-0.6f, 0.75f), new Vector2(1f, 0.62f), new Vector2(1f, 0f)), iron, Brine.At(a, Rim + 0.75f, -0.1f), Vector3.zero);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    var at = new Vector3(s * 10f, 14f, 0f);
                    MeshKit.Child(t, "Lug", Foundry.Hull("glass lug", new Foundry.Rib(-0.6f, 1.8f, 2.4f, 0.5f), new Foundry.Rib(0.6f, 1.8f, 2.4f, 0.5f)), iron, at, new Vector3(0f, 0f, -s * 36f));
                    Chain(t, at + new Vector3(0f, 1.7f, 0f), 34f, iron);
                }
                return;
            }
            Color hue = Hues[key[5] - '0'];
            Material[] pots = { Look.Lit(hue * 0.42f, 0.5f), Look.Lit(hue * 0.2f, 0.45f), Look.Lit(Color.Lerp(hue, Color.white, 0.55f) * 0.5f, 0.45f), Look.Lit(new Color(0.24f, 0.12f, 0.4f), 0.4f) };
            var glass = new Sculpt[pots.Length];
            for (int i = 0; i < glass.Length; i++) glass[i] = new Sculpt();
            var leads = new Sculpt(); var bars = new Sculpt();
            float[] ring = { Hub, 4.2f, 7.4f, 10.4f, 12.9f, Rim };
            const int Cells = 20;
            float step = (Tunnel.TwoPi - Half * 2f) / Cells;
            for (int k = 0; k <= Cells; k++)
            {
                float a = Half + k * step;
                if (k % 4 == 0) bars.Beam(Brine.At(a, Hub * 0.6f), Brine.At(a, Rim + 0.3f), k == 0 || k == Cells ? 0.75f : 0.46f);
                else leads.Beam(Brine.At(a, ring[1]), Brine.At(a, Rim), 0.17f);
                if (k == Cells) break;
                for (int r = 0; r + 1 < ring.Length; r++)
                {
                    // Every pane is two glasses with a bowed lead between them, so the wheel reads as petals round its hub.
                    float lo = ring[r], hi = ring[r + 1], mid = Mathf.Lerp(lo, hi, (k + r) % 2 == 0 ? 0.68f : 0.32f);
                    Vector3 p0 = Brine.At(a, lo), p1 = Brine.At(a + step, lo), q0 = Brine.At(a, hi), q1 = Brine.At(a + step, hi), m0 = Brine.At(a, mid), m1 = Brine.At(a + step, mid), m = Brine.At(a + step * 0.5f, Mathf.Lerp(mid, (k + r) % 2 == 0 ? hi : lo, 0.45f));
                    int one = (r + k / 4) % 3 == 2 ? 2 : (k + r) % 2, two = r == 3 ? 3 : (k + r + 1) % 2;
                    glass[one].Face(p0, p1, m1, m, Vector3.back).Face(p0, m, m0, (p0 + m0) * 0.5f, Vector3.back);
                    glass[two].Face(m, m1, q1, q0, Vector3.back).Face(m0, m, q0, (m0 + q0) * 0.5f, Vector3.back);
                    leads.Beam(m0, m, 0.13f).Beam(m, m1, 0.13f).Beam(q0, q1, 0.2f);
                }
            }
            for (int i = 0; i < pots.Length; i++) MeshKit.Child(t, "Glass", glass[i].Done("wheel glass"), pots[i], Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Leads", leads.Done("wheel leads"), lead, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Bars", bars.Done("wheel bars"), iron, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Hub", Foundry.Lathe("glass hub", 20, new Vector2(-1.1f, 0f), new Vector2(-1f, 0.7f), new Vector2(-0.5f, 1.2f), new Vector2(-0.4f, 1.9f), new Vector2(0.4f, 1.9f), new Vector2(0.8f, 0f)), iron, Vector3.zero, Vector3.zero);
        });

        protected override void Build(Row r)
        {
            var w = (Wheel)r.Own;
            Part("carrier", r.T);
            w.Glass = Part("wheel" + w.Hue, r.T);
            // Both edges of the gap are lit in the wheel's own colour, so the way through is seen long before the leads are.
            w.Edges = new MeshRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                float a = i % 2 == 0 ? Half : -Half;
                w.Edges[i] = Signals.Light(w.Glass, "Edge", Signals.Ribbon, Brine.At(a, Hub, -0.6f));
                w.Edges[i].transform.localRotation = Quaternion.LookRotation(Brine.At(a, 1f), Vector3.back);
                w.Edges[i].transform.localScale = new Vector3(i < 2 ? 2.6f : 0.5f, 1f, Rim);
                Signals.Tint(w.Edges[i], i < 2 ? Hues[w.Hue] * 0.8f : Color.Lerp(Hues[w.Hue], Color.white, 0.6f) * 1.5f);
            }
            Pose(r, First, First / Mathf.Max(1f, Brine.Rail), 0f);
        }

        static float GapAt(Wheel w, float t) => w.Gap - w.Rate * t;

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            var w = (Wheel)r.Own;
            w.Glass.localRotation = Quaternion.Euler(0f, 0f, GapAt(w, t) * Mathf.Rad2Deg);
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            float d = p.magnitude;
            if (d > Rim + 1.5f + hull) return false;
            return Mathf.Abs(Tunnel.Delta(GapAt((Wheel)r.Own, r.Rise - later), Mathf.Atan2(p.y, p.x))) > Half - (hull + 0.35f) / Mathf.Max(1f, d);
        }

        protected override float Lane(Row r, float t, float from) => Tunnel.Wrap(((Wheel)r.Own).Gap);
    }

    /// <summary>
    /// The moment of stage 58. Three screens of stone cross the hall, each with an arch to fly through and a window above it. In the first, people
    /// stand on a rim under a light; in the second a Relay cruiser is in flight with her name on her side; in the third there is only the dark ring
    /// and a small light going into it.
    /// </summary>
    public sealed class StoriedWindows : StageScene
    {
        const float Start = 170f, Apart = 74f, Arch = 14.2f, Sill = 17.5f, Wide = 21f, High = 15f;
        readonly Transform[] screens = new Transform[3];
        float gone;

        public static void Create(Game g) { StoriedWindows s = Begin<StoriedWindows>(g, "Storied Windows"); s.Build(); }

        static float Hash(int a, int b) { float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return s - Mathf.Floor(s); }

        // The glass, by number: night, deep blue, violet, gold, pale, rose, hull grey-blue, hull light, black.
        static readonly Color[] Pots =
        {
            new Color(0.03f, 0.04f, 0.13f), new Color(0.05f, 0.11f, 0.34f), new Color(0.17f, 0.07f, 0.29f), new Color(0.72f, 0.42f, 0.1f), new Color(0.8f, 0.74f, 0.6f),
            new Color(0.5f, 0.1f, 0.16f), new Color(0.2f, 0.3f, 0.42f), new Color(0.46f, 0.56f, 0.64f), new Color(0.006f, 0.005f, 0.01f)
        };

        static int Sky(float x, float y) { float h = Hash(Mathf.FloorToInt(x * 1.3f) + 50, Mathf.FloorToInt(y * 1.3f)); return h > 0.955f ? 4 : h > 0.6f ? 1 : h > 0.42f ? 2 : 0; }

        /// <summary>The rim, the people on it, and a beam coming up to them out of the dark.</summary>
        static int First(float x, float y)
        {
            float ground = -4.6f - 0.012f * x * x;
            for (int k = -4; k <= 4; k++)
            {
                float px = k * 2.1f + 0.5f * Mathf.Sin(k * 5f) - 5f, tall = 2.7f + 0.4f * Mathf.Sin(k * 3f), h = y - ground;
                if (h > 0f && h < tall && Mathf.Abs(x - px) < (h > tall - 0.75f ? 0.36f : 0.62f - 0.12f * h)) return h > tall - 0.75f ? 4 : 5;
            }
            if (y < ground) return y < ground - 1.1f ? 8 : 6;
            float beam = Mathf.Abs(x - 11f - (y - 7f) * 0.35f);
            return beam < 0.5f ? 4 : beam < 1.5f ? 3 : Sky(x, y);
        }

        /// <summary>A Relay cruiser: a long hull with a raised bridge, a dish, two drives and the light behind them.</summary>
        static int Second(float x, float y)
        {
            float half = x < -12f ? 0f : x < 9f ? 2.1f : Mathf.Lerp(2.1f, 0.2f, (x - 9f) / 7f);
            if (x > -12f && x < 16f && Mathf.Abs(y) < half) return y > 1.25f ? 7 : 6;
            if (x > -7f && x < 1.5f && y >= 2.1f && y < 3.6f - 0.12f * Mathf.Abs(x + 3f)) return 7;
            if (Mathf.Abs(x + 1.4f) < 0.35f && y > 3f && y < 5.2f) return 6;
            if (Mathf.Abs(y - 5.6f - 0.12f * (x + 1.4f) * (x + 1.4f)) < 0.4f && Mathf.Abs(x + 1.4f) < 2.3f) return 4;
            if (x > -15f && x <= -12f && Mathf.Abs(Mathf.Abs(y) - 1.3f) < 0.8f) return 7;
            if (x <= -15f && Mathf.Abs(Mathf.Abs(y) - 1.3f) < 0.6f + 0.06f * (-15f - x)) return x > -17.5f ? 4 : 3;
            return Sky(x + 40f, y);
        }

        static int Third(float x, float y)
        {
            float d = Mathf.Sqrt(x * x + y * y * 1.25f);
            if (d < 4.6f) return 8;
            if (d < 5.5f) return 4;
            if (d < 6.6f) return 3;
            if (Mathf.Abs(y - 0.11f * (x + 7f)) < 0.35f && x < -7f && x > -17f) return x > -8.6f ? 4 : 5;
            return Mathf.Repeat(Mathf.Atan2(y, x) * 1.6f + d * 0.42f, 1f) < 0.34f ? 2 : Sky(x + 90f, y);
        }

        void Build()
        {
            for (int i = 0; i < 3; i++)
            {
                Transform t = screens[i] = Smith.Node(transform, "Screen");
                Stone(t);
                Window(t, i == 0 ? First : i == 1 ? Second : (Func<float, float, int>)Third, i);
                Kitbash.Join(t);
                if (i == 1)
                {
                    Transform name = MeshKit.Child(t, "Name", Lastlight.Words("MERIDIAN", 0.36f), Look.Glow(new Color(1f, 0.93f, 0.78f), 2.2f), new Vector3(-8.4f, Sill + High * 0.5f - 0.35f, -0.75f), Vector3.zero).transform;
                    name.name = "Name";
                }
                // The colour it throws down on you as you go under.
                Color c = i == 0 ? new Color(1f, 0.6f, 0.25f) : i == 1 ? new Color(0.4f, 0.6f, 1f) : new Color(0.7f, 0.3f, 0.9f);
                for (int k = -2; k <= 2; k++)
                {
                    MeshRenderer ray = Signals.Light(t, "Ray", Signals.Tail, new Vector3(k * 7f, Sill + 3f, -0.5f));
                    ray.transform.localRotation = Quaternion.LookRotation(new Vector3(k * 0.08f, -1f, -0.25f), Vector3.back);
                    ray.transform.localScale = new Vector3(6f, 1f, 30f);
                    Signals.Tint(ray, c * 0.16f);
                }
            }
            Place();
        }

        static void Stone(Transform t)
        {
            Material stone = Skins.Of(Surface.Rock, new Color(0.2f, 0.17f, 0.23f), 9f, 0.05f), trim = Skins.Of(Surface.Rock, new Color(0.31f, 0.27f, 0.33f), 5f, 0.06f);
            MeshKit.Child(t, "Screen", MeshKit.Keep("hall screen", () =>
            {
                // A wall with a round arch through it, run down into the dark on either side.
                var s = new Sculpt();
                const int n = 28;
                Vector3 In(float a) => a < 0f ? new Vector3(Mathf.Cos(a) >= 0f ? Arch : -Arch, -70f, 0f) : Brine.At(a, Arch);
                for (int side = -1; side <= 1; side += 2) s.Box(new Vector3(side * (Arch + 5f), -35f, 2f), new Vector3(10f, 70f, 4f)).Box(new Vector3(side * (Wide + 5.4f), 0f, 1.6f), new Vector3(3f, 140f, 7f));
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.PI * k / n, b = Mathf.PI * (k + 1) / n;
                    Vector3 p = In(a), q = In(b), up = new Vector3(Mathf.Clamp(p.x * 1.72f, -Wide - 4f, Wide + 4f), Sill - 0.6f, 0f), uq = new Vector3(Mathf.Clamp(q.x * 1.72f, -Wide - 4f, Wide + 4f), Sill - 0.6f, 0f);
                    s.Face(p, q, uq, up, Vector3.back);
                    s.Face(p, q, q + Vector3.forward * 4f, p + Vector3.forward * 4f, -(p + q).normalized);
                }
                return s.Done("hall screen");
            }), stone, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Trim", MeshKit.Keep("hall trim", () =>
            {
                var s = new Sculpt();
                for (int ring = 0; ring < 3; ring++)
                    for (int k = 0; k < 28; k++) s.Beam(Brine.At(Mathf.PI * k / 28f, Arch + 0.4f + ring * 1.1f, -0.3f - 0.25f * ring), Brine.At(Mathf.PI * (k + 1) / 28f, Arch + 0.4f + ring * 1.1f, -0.3f - 0.25f * ring), 0.75f);
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int ring = 0; ring < 3; ring++) s.Beam(new Vector3(e * (Arch + 0.4f + ring * 1.1f), 0f, -0.3f - 0.25f * ring), new Vector3(e * (Arch + 0.4f + ring * 1.1f), -70f, -0.3f - 0.25f * ring), 0.75f);
                    s.Beam(new Vector3(e * (Wide + 0.8f), Sill - 0.8f, -0.5f), new Vector3(e * (Wide + 0.8f), Sill + High + 1f, -0.5f), 1.7f);
                }
                s.Beam(new Vector3(-Wide - 1.6f, Sill - 0.7f, -0.6f), new Vector3(Wide + 1.6f, Sill - 0.7f, -0.6f), 1.8f).Beam(new Vector3(-Wide - 1.6f, Sill + High + 0.8f, -0.5f), new Vector3(Wide + 1.6f, Sill + High + 0.8f, -0.5f), 1.9f);
                return s.Done("hall trim");
            }), trim, Vector3.zero, Vector3.zero);
        }

        /// <summary>A picture in small crooked panes, leaded wherever the glass changes and here and there where it doesn't.</summary>
        static void Window(Transform t, Func<float, float, int> picture, int seed)
        {
            const int Across = 76, Up = 28;
            var glass = new Sculpt[Pots.Length];
            for (int i = 0; i < glass.Length; i++) glass[i] = new Sculpt();
            var leads = new Sculpt();
            bool[] used = new bool[Pots.Length];
            Vector3 At(int i, int j)
            {
                bool inside = i > 0 && i < Across && j > 0 && j < Up;
                return new Vector3((i / (float)Across * 2f - 1f) * Wide + (inside ? (Hash(i, j + seed * 40) - 0.5f) * 0.26f : 0f), Sill + (j / (float)Up) * High + (inside ? (Hash(j, i + seed * 40) - 0.5f) * 0.26f : 0f), 0f);
            }
            int Pot(int i, int j) => picture(((i + 0.5f) / Across * 2f - 1f) * Wide, ((j + 0.5f) / Up - 0.5f) * High);
            for (int i = 0; i < Across; i++)
                for (int j = 0; j < Up; j++)
                {
                    Vector3 a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), d = At(i, j + 1);
                    int p = Pot(i, j);
                    glass[p].Face(a, b, c, d, Vector3.back);
                    used[p] = true;
                    if (j > 0 && (Pot(i, j - 1) != p || (j + i / 5) % 6 == 0)) leads.Beam(a, b, 0.13f);
                    if (i > 0 && (Pot(i - 1, j) != p || (i + j / 4 * 2) % 7 == 0)) leads.Beam(a, d, 0.13f);
                }
            for (int i = 0; i < Pots.Length; i++) if (used[i]) MeshKit.Child(t, "Glass", glass[i].Done("story glass"), Look.Lit(Pots[i], i == 8 ? 0f : 0.7f), Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Leads", leads.Done("story leads"), Look.Lit(new Color(0.03f, 0.028f, 0.035f), 0.02f), Vector3.zero, Vector3.zero);
        }

        void Place()
        {
            bool any = false;
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] == null) continue;
                float z = Start + i * Apart - gone;
                if (z < -22f) { Brine.Release(screens[i].gameObject); Destroy(screens[i].gameObject); screens[i] = null; continue; }
                any = true;
                screens[i].gameObject.SetActive(z < 195f);
                Brine.OnRail(screens[i], z, 4f);
            }
            if (!any) Destroy(gameObject);
        }

        protected override void Step(float dt) { gone += Rail * dt; Place(); }
        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
