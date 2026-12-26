using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A plain of dead antennas (RSG-T148): rows of lattice masts bow in over the lane, dragged by the current, swaying as if
    /// a wind went through them, wires strung from head to head. Lit cables run over the ground with signals racing along
    /// them, lamps light in waves down the rows, white dishes turn to follow the ship, and one giant dish
    /// stands over the horizon. The whole plain rolls from side to side as it comes, so the lane corkscrews.
    /// </summary>
    public sealed partial class Antennas : Planted
    {
        const int PerRow = 14, Phases = 7, Rows = 44, Cols = 22, Cables = 15, Pulses = 54, Dishes = 20;
        const float Tall = 46f;

        sealed class Mast { public Item It; public Quaternion Roll; public float Tall, Reach, Sway; public int Side; }
        sealed class Dish { public Item It; public Quaternion Roll, Look; public Transform Head; }

        readonly List<Mast[]> rows = new List<Mast[]>();      // near left, near right, middle left, ...
        readonly List<Mast> masts = new List<Mast>();
        readonly List<Dish> dishes = new List<Dish>();
        readonly List<Transform> bars = new List<Transform>();
        readonly Material[] wave = new Material[Phases], rim = new Material[Phases];
        readonly Transform[] pulses = new Transform[Pulses];
        readonly float[] pulseAt = new float[Pulses], pulseSpeed = new float[Pulses];
        readonly Vector3[,] grid = new Vector3[Rows + 1, Cols + 1];
        Strand ground, dim, bright, wires;
        Material core;
        Transform giant, bowl;
        Color accent = Color.white;
        float run;

        // ---------------------------------------------------------------- the lie of the land

        /// <summary>How far the plain is rolled about the rail, by place along it. Joins up after one Span.</summary>
        static float Roll(float s) => 19f * Wave(s, 1) + 6f * Wave(s, 2, 1.1f);

        static float Ground(float x) => -25f + 17f * Mathf.Min(1.4f, x * x / 4900f);

        static Vector3 Rolled(float x, float y, float s)
        {
            float a = Roll(s) * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a);
            return new Vector3(x * c - y * n, x * n + y * c, 0f);
        }

        Item Plant(Transform t, float x, float y, float z, float yaw, out Quaternion roll)
        {
            roll = Quaternion.Euler(0f, 0f, Roll(z));
            Vector3 at = Rolled(x, y, z);
            at.z = z;
            return Lay(t, at, roll * Quaternion.Euler(0f, yaw, 0f));
        }

        // ---------------------------------------------------------------- building

        async void Field()
        {
            for (int i = 0; i < Phases; i++)
            {
                await Slices.Breath;
                wave[i] = Shine(t => t.Accent);
                rim[i] = Far(Shine(t => t.Accent));
            }
            Material steel = Paint(t => Color.Lerp(t.Rock, Color.white, 0.22f) * 0.42f, 0.1f, Surface.Plate, 7f), pale = Paint(t => Color.Lerp(t.Rock, Color.white, 0.5f) * 0.42f, 0.1f);
            Material red = Paint(t => Color.Lerp(t.Rock, t.Accent, 0.3f), 0.12f), earth = Paint(t => Color.Lerp(t.Rock, t.Fog, 0.55f) * 0.8f, 0.1f, Surface.Rock, 16f);
            ground = new Strand(transform, "Plain", earth);
            dim = new Strand(transform, "Cables", Shine(t => Color.Lerp(t.Accent, t.Rock, 0.45f) * 0.75f));
            bright = new Strand(transform, "Live Cables", Shine(t => Shift(t.Accent, 0.06f) * 1.35f));
            wires = new Strand(transform, "Wires", steel);

            Row(26.5f, Tall, 20f, 0f, steel, red);
            Row(45f, 54f, 24f, 0.5f, red, steel);
            Row(70f, 64f, 27f, 0.25f, steel, steel);
            Bowls(pale, steel);
            Yard(steel, pale);

            Mesh spark = MeshKit.Octa(0.32f, 0.32f, 2.6f);
            for (int i = 0; i < Pulses; i++)
            {
                await Slices.Breath;
                pulses[i] = Part(transform, "Signal", spark, wave[i % Phases], Vector3.zero, Vector3.zero, Vector3.one);
                pulseAt[i] = Back + (i * 0.618f % 1f) * Span;
                pulseSpeed[i] = i % 3 == 0 ? -34f : 22f + i % 5 * 9f;
            }
            Giant();
        }

        static Material Far(Material m) { m.renderQueue = SkyDome.Landmark(m).renderQueue; return m; }     // the same material, so it still takes each palette

        /// <summary>A row down each side. Every mast bows toward the lane.</summary>
        void Row(float x, float tall, float reach, float offset, Material a, Material b)
        {
            bool near = rows.Count == 0;
            for (int s = -1; s <= 1; s += 2)
            {
                var kinds = new Mesh[3];
                var lamps = new Mesh[3];
                for (int k = 0; k < 3; k++) kinds[k] = Lattice(s, tall, reach, k, near, out lamps[k]);
                var row = new Mast[PerRow];
                for (int i = 0; i < PerRow; i++)
                {
                    float z = Back + (i + offset + 0.3f + (near ? 0f : Random.Range(-0.15f, 0.15f))) * Span / PerRow, off = x + (near ? 0f : Random.Range(-3f, 3f));
                    int k = (i * 2 + (s > 0 ? 1 : 0)) % 3;
                    Transform t = Node("Mast", Vector3.zero);
                    Part(t, "Steel", kinds[k], i % 4 == 3 ? b : a, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Lamps", lamps[k], wave[(i + (near ? 0 : 2)) % Phases], Vector3.zero, Vector3.zero, Vector3.one);
                    var m = new Mast { Tall = tall, Reach = reach, Side = s, Sway = i * 0.75f + x * 0.05f };
                    m.It = Plant(t, s * off, Ground(off), z, 0f, out m.Roll);
                    row[i] = m;
                    masts.Add(m);
                }
                rows.Add(row);
            }
        }

        /// <summary>A mast's bowed line, from its foot (0) to the tip of its head (1).</summary>
        static Vector3 Bow(int side, float tall, float reach, float u)
        {
            float v = 1f - u, b = 3f * v * v * u, c = 3f * v * u * u, d = u * u * u;
            return new Vector3(-side * reach * (c * 0.4f + d), tall * (b * 0.72f + c * 1.02f + d * 0.93f), 0f);
        }

        static Mesh Lattice(int side, float tall, float reach, int kind, bool fine, out Mesh lamps)
        {
            var s = new Sculpt();
            var l = new Sculpt();
            const float neck = 0.8f;
            int bays = fine ? 13 : 10;
            var last = new Vector3[3];
            for (int i = 0; i <= bays; i++)
            {
                float u = neck * i / bays, w = Mathf.Lerp(2.3f, 0.5f, Mathf.Sqrt(u / neck));
                Vector3 p = Bow(side, tall, reach, u), along = (Bow(side, tall, reach, u + 0.01f) - p).normalized, across = Vector3.Cross(along, Vector3.forward);
                var now = new[] { p + across * w, p - across * w * 0.5f + Vector3.forward * w * 0.87f, p - across * w * 0.5f - Vector3.forward * w * 0.87f };
                float leg = Mathf.Lerp(0.5f, 0.26f, u), brace = leg * 0.5f;
                for (int k = 0; k < 3; k++)
                {
                    int m = (k + 1) % 3;
                    s.Beam(now[k], now[m], brace);
                    if (i == 0) continue;
                    s.Beam(last[k], now[k], leg).Beam(last[i % 2 == 0 ? k : m], now[i % 2 == 0 ? m : k], brace);
                }
                last = now;
            }
            // The footing, a ladder cage platform or two, and what this kind carries.
            s.Box(new Vector3(0f, -0.4f, 0f), new Vector3(7f, 2.4f, 7f)).Box(new Vector3(0f, 1.2f, 0f), new Vector3(5.4f, 1f, 5.4f));
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = Bow(side, tall, reach, 0.3f + i * 0.24f);
                s.Box(p, new Vector3(4.6f - i, 0.25f, 4.6f - i));
                for (int k = -1; k <= 1; k += 2) l.Box(p + new Vector3(k * (2.1f - i * 0.5f), 0.3f, -2.3f + i * 0.5f), new Vector3(0.75f, 0.22f, 0.22f));
            }
            if (kind == 1)
            {
                // Four flat phased arrays, tilted down the lane.
                Vector3 p = Bow(side, tall, reach, 0.5f);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 c = p + new Vector3((k % 2 - 0.5f) * 4.6f, (k / 2 - 0.5f) * 4.6f, -1.6f);
                    Quaternion q = Quaternion.Euler(k / 2 == 0 ? -8f : 8f, side * -14f, 0f);
                    s.Box(c, new Vector3(4f, 4f, 0.5f), q);
                    for (int m = -1; m <= 1; m++) s.Box(c + q * new Vector3(m * 1.25f, 0f, -0.4f), new Vector3(0.85f, 3.6f, 0.35f), q);
                    s.Beam(c + q * new Vector3(0f, 0f, 0.2f), p, 0.35f);
                }
                s.Beam(p + new Vector3(-3f, 0f, -0.6f), p + new Vector3(3f, 0f, -0.6f), 0.4f);
            }
            else if (kind == 2)
            {
                // Relay drums and a crosstree of whips.
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = Bow(side, tall, reach, 0.36f + k * 0.12f);
                    s.Lathe(new[] { new Vector2(0f, 0f), new Vector2(1.5f, 0.1f), new Vector2(1.6f, 1.2f), new Vector2(0f, 1.5f) }, 10, p + new Vector3((k % 2 == 0 ? 1f : -1f) * 1.9f, 0f, -1f), Quaternion.Euler(-90f, k * 24f - 24f, 0f));
                }
                Vector3 q = Bow(side, tall, reach, 0.66f);
                s.Beam(q + new Vector3(0f, 0f, -4.5f), q + new Vector3(0f, 0f, 4.5f), 0.3f);
                for (int k = -2; k <= 2; k++) s.Tube(new[] { q + new Vector3(0f, 0f, k * 2.1f), q + new Vector3(0f, 5f - Mathf.Abs(k), k * 2.1f) }, new[] { 0.12f, 0f }, 3);
            }
            // The head: a spine of paired elements swept forward.
            int pairs = fine ? 11 : 8;
            var spine = new Vector3[7];
            var thick = new float[7];
            for (int i = 0; i < 7; i++) { spine[i] = Bow(side, tall, reach, Mathf.Lerp(neck - 0.02f, 1f, i / 6f)); thick[i] = i == 6 ? 0f : 0.34f - i * 0.03f; }
            s.Tube(spine, thick, 5);
            for (int i = 0; i < pairs; i++)
            {
                float u = Mathf.Lerp(neck, 0.985f, i / (pairs - 1f)), len = Mathf.Lerp(5.2f, 2.2f, i / (pairs - 1f));
                Vector3 p = Bow(side, tall, reach, u), along = (Bow(side, tall, reach, u + 0.01f) - p).normalized, up = Vector3.Cross(Vector3.forward * -side, along);
                for (int k = -1; k <= 1; k += 2)
                    s.Tube(new[] { p, p + (along * 0.55f + Vector3.forward * k * 0.75f + up * 0.25f) * len * 0.55f, p + (along * 1.05f + Vector3.forward * k + up * 0.15f) * len * 0.8f }, new[] { 0.17f, 0.13f, 0f }, 3);
            }
            l.Lump(Bow(side, tall, reach, neck) + Vector3.up * 0.7f, new Vector3(0.3f, 0.42f, 0.3f), Quaternion.identity, 0f, 6, 4);
            l.Box(new Vector3(-side * 2.8f, 1.9f, 0f), new Vector3(0.3f, 0.4f, 4.4f));
            lamps = l.Done("mast-lamps");
            return s.Done("mast");
        }

        /// <summary>Dishes on their stands, each with a head that turns.</summary>
        void Bowls(Material pale, Material steel)
        {
            Mesh shell = Shell(8, 20), frame = Frame(), feed = new Sculpt().Lump(new Vector3(0f, 0f, 0.8f), new Vector3(0.07f, 0.07f, 0.1f), Quaternion.identity, 0f).Done("dish-feed");
            for (int i = 0; i < Dishes; i++)
            {
                int s = i % 2 == 0 ? -1 : 1;
                float r = new[] { 5.5f, 9f, 6.5f, 11f, 5f }[i / 2 % 5], x = i / 2 % 2 == 0 ? 31f + r : 48f + r, lift = i / 2 % 3 == 1 ? 16f : r * 0.9f + 2f;
                float z = Back + (i + 0.5f) * Span / Dishes;
                Transform t = Node("Dish", Vector3.zero);
                var p = new Sculpt();
                p.Box(new Vector3(0f, 0.3f, 0f), new Vector3(r * 0.9f, 1.6f, r * 0.9f));
                for (int k = 0; k < 4; k++)
                {
                    Vector3 c = new Vector3(k % 2 == 0 ? 1f : -1f, 0f, k / 2 == 0 ? 1f : -1f), n = new Vector3(k / 2 == 0 ? c.x : -c.x, 0f, k / 2 == 0 ? -c.z : c.z);
                    p.Beam(c * r * 0.4f, c * r * 0.12f + Vector3.up * lift, r * 0.07f).Beam(c * r * 0.4f, n * r * 0.26f + Vector3.up * lift * 0.5f, r * 0.04f).Beam(c * r * 0.26f + Vector3.up * lift * 0.5f, n * r * 0.12f + Vector3.up * lift, r * 0.04f);
                }
                Part(t, "Stand", p.Done("dish-stand"), steel, Vector3.zero, Vector3.zero, Vector3.one);
                Transform h = new GameObject("Head").transform;
                h.SetParent(t, false);
                h.localPosition = new Vector3(0f, lift, 0f);
                h.localScale = Vector3.one * r;
                Part(h, "Bowl", shell, pale, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Frame", frame, steel, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Feed", feed, wave[i / 2 % Phases], Vector3.zero, Vector3.zero, Vector3.one);
                var d = new Dish { Head = h, Look = Quaternion.LookRotation(Vector3.back) };
                d.It = Plant(t, s * x, Ground(x), z, 0f, out d.Roll);
                dishes.Add(d);
            }
        }

        /// <summary>A bowl of radius 1 opening along z, its rings stepped like panels.</summary>
        static Mesh Shell(int rings, int sides)
        {
            var line = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float r = i / (float)rings;
                line.Add(new Vector2(r, r * r * 0.3f));
                if (i > 0 && i < rings && i % 2 == 0) line.Add(new Vector2(r, r * r * 0.3f + 0.014f));
            }
            line.Add(new Vector2(1.03f, 0.29f));
            return new Sculpt().Lathe(line.ToArray(), sides, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Done("dish");
        }

        static Mesh Frame()
        {
            var s = new Sculpt();
            for (int k = 0; k < 3; k++) s.Beam(Around(k * Tunnel.TwoPi / 3f + 0.5f, 0.86f, 0.24f), new Vector3(0f, 0f, 0.82f), 0.03f);
            for (int k = 0; k < 10; k++)
            {
                float a = k * Tunnel.TwoPi / 10f;
                s.Beam(Around(a, 0.16f, -0.16f), Around(a, 0.92f, 0.22f), 0.035f);
            }
            s.Box(new Vector3(0f, 0f, -0.12f), new Vector3(0.36f, 0.36f, 0.22f));
            return s.Done("dish-frame");
        }

        /// <summary>What stands about on the plain: relay bunkers, coils, spinning radar bars.</summary>
        void Yard(Material steel, Material pale)
        {
            Mesh[] hut = new Mesh[3], lit = new Mesh[3];
            for (int k = 0; k < 3; k++)
            {
                var s = new Sculpt();
                var l = new Sculpt();
                float w = 4f + k * 1.5f;
                s.Box(new Vector3(0f, 1.2f, 0f), new Vector3(w, 3.4f, 5f)).Box(new Vector3(0f, 3.1f, 0f), new Vector3(w + 0.8f, 0.4f, 5.8f));
                l.Box(new Vector3(0f, 1.7f, -2.55f), new Vector3(w * 0.7f, 0.35f, 0.12f));
                for (int i = 0; i <= k; i++)
                {
                    float x = (i - k * 0.5f) * 2.4f;
                    for (int j = 0; j < 4; j++) s.Lathe(new[] { new Vector2(0.3f, 0f), new Vector2(0.75f, 0.25f), new Vector2(0.3f, 0.5f) }, 7, new Vector3(x, 3.3f + j * 0.55f, 1f), Quaternion.identity);
                    l.Lump(new Vector3(x, 5.8f, 1f), Vector3.one * 0.32f, Quaternion.identity, 0f, 5, 4);
                }
                hut[k] = s.Done("hut");
                lit[k] = l.Done("hut-lights");
            }
            for (int i = 0; i < 26; i++)
            {
                float x = i % 3 == 0 ? Random.Range(-14f, 14f) : (i % 2 == 0 ? -1f : 1f) * Random.Range(33f, 64f);
                Transform t = Node("Hut", Vector3.zero);
                Part(t, "Walls", hut[i % 3], steel, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Lights", lit[i % 3], wave[i % Phases], Vector3.zero, Vector3.zero, Vector3.one);
                Plant(t, x, Ground(x), Back + (i + 0.5f) * Span / 26f, i * 37f % 60f - 30f, out _);
            }
            Mesh post = new Sculpt().Beam(Vector3.zero, new Vector3(0f, 5f, 0f), 0.5f).Box(Vector3.zero, new Vector3(3f, 1.6f, 3f)).Done("radar-post");
            var b = new Sculpt();
            b.Box(new Vector3(0f, 0.8f, 0.3f), new Vector3(8f, 0.2f, 0.2f)).Box(new Vector3(0f, -0.8f, 0.3f), new Vector3(8f, 0.2f, 0.2f)).Beam(new Vector3(0f, 0f, -1.2f), new Vector3(0f, 0f, 0.4f), 0.4f);
            for (int i = 0; i <= 12; i++) b.Box(new Vector3(-4f + i * 8f / 12f, 0f, 0.1f), new Vector3(0.14f, 1.9f, 0.3f));
            Mesh bar = b.Done("radar-bar");
            for (int i = 0; i < 10; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (17f + i % 3 * 2.5f);
                Transform t = Node("Radar", Vector3.zero);
                Part(t, "Post", post, steel, Vector3.zero, Vector3.zero, Vector3.one);
                bars.Add(Part(t, "Bar", bar, pale, new Vector3(0f, 5.4f, 0f), Vector3.zero, Vector3.one));
                Plant(t, x, Ground(x), Back + (i + 0.85f) * Span / 10f, 0f, out _);
            }
        }

        /// <summary>The great dish, and the far ranks of masts it stands among.</summary>
        void Giant()
        {
            giant = Node("Great Dish", Vector3.zero);
            Material face = Far(Paint(t => Color.Lerp(Color.Lerp(t.Fog, t.Rock, 0.8f), Color.white, 0.24f), 0.34f)), bones = Far(Paint(t => Color.Lerp(t.Fog, t.Rock, 0.4f), 0.3f)), haze = Far(Paint(t => Color.Lerp(t.Fog, t.Rock, 0.16f), 0.5f));
            core = Far(Shine(t => t.Accent));
            const float r = 36f;
            bowl = new GameObject("Bowl").transform;
            bowl.SetParent(giant, false);
            bowl.localPosition = new Vector3(0f, 25f, 0f);
            Part(bowl, "Shell", Shell(12, 40), face, Vector3.zero, Vector3.zero, Vector3.one * r);
            var s = new Sculpt();
            for (int k = 0; k < 20; k++)
            {
                float a = k * Tunnel.TwoPi / 20f;
                for (int i = 1; i < 5; i++) { float p = i / 5f, q = (i + 1) / 5f; s.Beam(Around(a, p, p * p * 0.3f + 0.01f), Around(a, q, q * q * 0.3f + 0.01f), 0.012f); }
            }
            for (int k = 0; k < 4; k++) s.Beam(Around(k * Mathf.PI * 0.5f + 0.785f, 0.8f, 0.2f), new Vector3(0f, 0f, 0.8f), 0.028f);
            s.Box(new Vector3(0f, 0f, 0.8f), new Vector3(0.16f, 0.16f, 0.1f)).Box(new Vector3(0f, 0f, -0.14f), new Vector3(0.5f, 0.5f, 0.26f));
            Part(bowl, "Ribs", s.Done("great-ribs"), bones, Vector3.zero, Vector3.zero, Vector3.one * r);
            Part(bowl, "Heart", new Sculpt().Lump(new Vector3(0f, 0f, 0.87f), new Vector3(0.026f, 0.026f, 0.026f), Quaternion.identity, 0f).Done("great-heart"), core, Vector3.zero, Vector3.zero, Vector3.one * r);
            for (int k = 0; k < Phases; k++)
            {
                var l = new Sculpt();
                for (int i = k; i < Phases * 6; i += Phases) l.Lump(Around(i * Tunnel.TwoPi / (Phases * 6f), 1.02f, 0.33f), Vector3.one * 0.016f, Quaternion.identity, 0f, 5, 4);
                Part(bowl, "Rim Lamps", l.Done("great-lamps"), rim[k], Vector3.zero, Vector3.zero, Vector3.one * r);
            }
            var g = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                g.Beam(new Vector3(k * 34f, -90f, 8f), new Vector3(k * 7f, 25f, 6f), 2.6f).Beam(new Vector3(k * 12f, -90f, 16f), new Vector3(k * 5f, 22f, 8f), 2f);
                for (int i = 0; i < 6; i++)
                {
                    float y0 = -80f + i * 16f, y1 = y0 + 16f;
                    float Leg(float y) => Mathf.Lerp(34f, 7f, (y + 90f) / 115f);
                    g.Beam(new Vector3(k * Leg(y0), y0, 8f), new Vector3(-k * Leg(y1), y1, 8f), 1f);
                    if (k > 0) g.Beam(new Vector3(-Leg(y1), y1, 8f), new Vector3(Leg(y1), y1, 8f), 1.2f);
                }
            }
            Part(giant, "Legs", g.Done("great-legs"), bones, Vector3.zero, Vector3.zero, Vector3.one);
            // Rank on rank of masts along the horizon, all bowed toward the middle.
            var h = new Sculpt();
            for (int i = 0; i < 46; i++)
            {
                float x = (i - 22.5f) * 7.2f + Random.Range(-2f, 2f), top = Random.Range(-6f, 16f) + Mathf.Abs(x) * 0.1f, lean = -Mathf.Sign(x) * Random.Range(4f, 9f), z = 14f + i % 3 * 3f;
                h.Tube(new[] { new Vector3(x, -90f, z), new Vector3(x, top - 16f, z), new Vector3(x + lean * 0.35f, top - 3f, z), new Vector3(x + lean, top, z), new Vector3(x + lean * 1.7f, top - 3f, z) }, new[] { 1f, 0.7f, 0.5f, 0.8f, 0f }, 4);
                h.Beam(new Vector3(x - 2.5f, top - 18f, z), new Vector3(x + 2.5f, top - 18f, z), 0.4f);
            }
            Part(giant, "Far Masts", h.Done("far-masts"), haze, Vector3.zero, Vector3.zero, Vector3.one);
        }

        protected override void Dress(Theme t)
        {
            Choose(t);
            base.Dress(t);
            accent = t.Accent;
        }

        protected override void Wrapped(Item it)
        {
            foreach (Dish d in dishes) if (d.It == it) d.Look = Quaternion.LookRotation(Vector3.back);
        }

        // ---------------------------------------------------------------- moving

        void Swing(float dt, float speed)
        {
            run = Mathf.Repeat(run + speed * dt, Span);
            for (int i = 0; i < Phases; i++)
            {
                float k = 1f - Mathf.Repeat(Clock * 0.85f - i / (float)Phases, 1f);
                k *= k * k;
                Set(wave[i], accent * (0.5f + 2.6f * k));
                Set(rim[i], accent * (0.4f + 2.4f * k));
            }
            Set(core, accent * (1.6f + 0.9f * Mathf.Sin(Clock * 2.2f)));

            // The wind goes through the rows from front to back.
            foreach (Mast m in masts)
                Rest(m.It, m.Roll * Quaternion.Euler(0.8f * Mathf.Sin(Clock * 0.9f - m.Sway), 0f, m.Side * 1.3f * Mathf.Sin(Clock * 1.15f - m.Sway)));

            PlayerShip ship = Game.I != null ? Game.I.Player : null;
            Vector3 mark = ship != null ? transform.InverseTransformPoint(ship.transform.position) : Vector3.zero;
            foreach (Dish d in dishes)
            {
                Quaternion lie = Lie(d.It.Pos.z) * d.Roll;
                Vector3 to = mark - (d.It.T.localPosition + lie * d.Head.localPosition);
                d.Look = Quaternion.RotateTowards(d.Look, Quaternion.LookRotation(to), 75f * dt);
                d.Head.localRotation = Quaternion.Inverse(lie) * d.Look;
            }
            for (int i = 0; i < bars.Count; i++) bars[i].localRotation = Quaternion.Euler(0f, Clock * (i % 2 == 0 ? 110f : -80f) + i * 50f, 0f);

            Land(dt);
            String();
            if (giant.gameObject.activeSelf != (Marked == field)) giant.gameObject.SetActive(Marked == field);
            Horizon(giant, 118f);
            bowl.localRotation = Quaternion.LookRotation(Vector3.back) * Quaternion.Euler(-6f + 5f * Mathf.Sin(Clock * 0.23f), 26f * Mathf.Sin(Clock * 0.17f + 0.6f), 0f);
        }

        /// <summary>Where cable c lies at depth z.</summary>
        Vector3 Cable(int c, float z)
        {
            float s = z + run, x = (c - (Cables - 1) * 0.5f) * 6.4f + 2.6f * Wave(s, 2 + c % 3, c * 1.9f) + 1.1f * Wave(s, 5, c);
            Vector3 p = Rolled(x, Ground(x) + 0.95f, s);
            p.z = z;
            return p + Rail.Bend(z);
        }

        /// <summary>The plain and its cables follow the rail exactly, so both are drawn afresh each frame.</summary>
        void Land(float dt)
        {
            const float step = Span / Rows;
            Reaches(field, out _, out float ends);
            int first = Mathf.FloorToInt(run / step);
            float slip = run - first * step;
            for (int j = 0; j <= Rows; j++)
            {
                float z = Mathf.Min(Back + j * step - slip, ends), s = z + run;
                Vector3 bend = Rail.Bend(z);
                for (int i = 0; i <= Cols; i++)
                {
                    float e = i * 2f / Cols - 1f, x = e * (60f + 55f * Mathf.Abs(e));
                    int n = (j + first) % Rows * 31 + i * 17;
                    Vector3 p = Rolled(x, Ground(x) + 0.9f * Mathf.Sin(n * 12.9898f) * Mathf.Min(1f, 0.35f + Mathf.Abs(e)) - 0.4f, s);
                    p.z = z;
                    grid[j, i] = p + bend;
                }
            }
            ground.Clear();
            for (int j = 0; j < Rows; j++)
                for (int i = 0; i < Cols; i++) ground.Facet(grid[j, i], grid[j + 1, i], grid[j + 1, i + 1], grid[j, i + 1]);
            ground.Done();

            dim.Clear();
            bright.Clear();
            for (int c = 0; c < Cables; c++)
            {
                Strand t = c % 4 == 1 ? bright : dim;
                Vector3 last = Cable(c, Back);
                for (int j = 1; j <= Rows; j++)
                {
                    Vector3 p = Cable(c, Mathf.Min(Back + j * step, ends));
                    t.Ribbon(last, p, c % 4 == 1 ? 0.2f : 0.13f);
                    last = p;
                }
            }
            dim.Done();
            bright.Done();
            for (int i = 0; i < Pulses; i++)
            {
                pulseAt[i] = Back + Mathf.Repeat(pulseAt[i] + pulseSpeed[i] * dt - Back, Span);
                bool on = pulseAt[i] < ends;
                if (pulses[i].gameObject.activeSelf != on) pulses[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 p = Cable(i % Cables, pulseAt[i]), q = Cable(i % Cables, pulseAt[i] + 1.5f);
                pulses[i].localPosition = p;
                pulses[i].localRotation = Quaternion.LookRotation(q - p);
            }
        }

        static Vector3 Hold(Mast m, float u) => m.It.T.localPosition + m.It.T.localRotation * Bow(m.Side, m.Tall, m.Reach, u);

        /// <summary>Wires from mast to mast down each row, and from head to head across the lane. No lamps on those: over the lane they would look like shots.</summary>
        void String()
        {
            wires.Clear();
            for (int r = 0; r < rows.Count; r++)
                for (int i = 0; i < PerRow; i++)
                {
                    Mast a = rows[r][i], b = rows[r][(i + 1) % PerRow];
                    if (b.It.Pos.z < a.It.Pos.z || !a.It.T.gameObject.activeSelf || !b.It.T.gameObject.activeSelf) continue;     // the next has gone round to the far end, or is past the gate
                    Hang(Hold(a, 0.78f), Hold(b, 0.78f), 2.2f, 0.1f);
                    if (r < 2) Hang(Hold(a, 0.5f), Hold(b, 0.5f), 2.8f, 0.09f);
                }
            for (int i = 0; i < PerRow; i++)
            {
                if (!rows[0][i].It.T.gameObject.activeSelf || !rows[1][i].It.T.gameObject.activeSelf) continue;
                Vector3 a = Hold(rows[0][i], 0.97f), b = Hold(rows[1][i], 0.97f), down = rows[0][i].Roll * Vector3.down * 1.3f;
                Hang(a, b, down, 0.08f);
            }
            wires.Done();
        }

        void Hang(Vector3 a, Vector3 b, float sag, float thick) => Hang(a, b, Vector3.down * sag, thick);
        void Hang(Vector3 a, Vector3 b, Vector3 sag, float thick)
        {
            const int n = 6;
            Vector3 last = a;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n;
                Vector3 p = Vector3.Lerp(a, b, u) + sag * (4f * u * (1f - u));
                wires.Ribbon(last, p, thick);
                last = p;
            }
        }

        /// <summary>A mesh written again every frame: facets of ground, or ribbons that always face the camera.</summary>
        sealed class Strand
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<int> t = new List<int>();
            readonly Mesh mesh;

            public Strand(Transform parent, string name, Material mat)
            {
                mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                On = Part(parent, name, mesh, mat, Vector3.zero, Vector3.zero, Vector3.one).gameObject;
            }
            public readonly GameObject On;

            public void Clear() { v.Clear(); n.Clear(); t.Clear(); }

            /// <summary>a, b, c, d go clockwise seen from above.</summary>
            public void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 up = Vector3.Cross(b - a, c - a).normalized;
                for (int k = 0; k < 3; k++) { t.Add(v.Count + k); n.Add(up); }
                v.Add(a); v.Add(b); v.Add(c);
            }

            public void Ribbon(Vector3 a, Vector3 b, float half)
            {
                Vector3 view = new Vector3(0f, 0f, Tunnel.CameraZ) - a, side = Vector3.Cross(b - a, view).normalized * half, face = view.normalized;
                int i = v.Count;
                v.Add(a - side); v.Add(b - side); v.Add(b + side); v.Add(a + side);
                for (int k = 0; k < 4; k++) n.Add(face);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
                t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
            }

            public void Done()
            {
                mesh.Clear();
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetTriangles(t, 0);
            }
        }
    }
}
