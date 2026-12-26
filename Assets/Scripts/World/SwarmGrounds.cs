using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 34, The Swarm (RSG-T284). The Drifts is open dust with the flakes loose in it, flock on flock of them wheeling together, and
    /// tall flights turning about a waist. The Mill is where they are cut, foil running from roll to roll down both sides with their outlines already gone out of it,
    /// and nobody minding the presses. The Roost is where they come to rest: dead hulls shingled over with them from end to end, and
    /// hollow nests of them, dark inside, which are the Shoal's.
    /// </summary>
    public sealed class SwarmGrounds : DreamPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<SwarmGrounds>(34);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Drifts", Rows = Drifts, Air = DriftsAir, Moves = Works,
                Look = t => { t.Rock = new Color(0.4f, 0.48f, 0.68f); t.Accent = new Color(1f, 0.94f, 0.78f); t.Fog = new Color(0.075f, 0.105f, 0.215f); t.Background = new Color(0.024f, 0.034f, 0.088f); t.FogStart = 34f; t.FogEnd = 176f; }
            },
            new Variant
            {
                Name = "The Mill", Rows = Mill, Air = MillAir, Moves = Works, Closed = true, Gate = Blanking,
                Look = t => { t.Rock = new Color(0.44f, 0.46f, 0.48f); t.Accent = new Color(1f, 0.88f, 0.66f); t.Fog = new Color(0.098f, 0.1f, 0.112f); t.Background = t.Fog * 0.92f; t.FogStart = 30f; t.FogEnd = 160f; }
            },
            new Variant
            {
                Name = "The Roost", Rows = Roost, Air = RoostAir, Moves = Works, Gate = Shutter,
                Look = t => { t.Rock = new Color(0.24f, 0.32f, 0.42f); t.Accent = new Color(0.74f, 0.9f, 0.96f); t.Fog = new Color(0.03f, 0.058f, 0.09f); t.Background = new Color(0.01f, 0.02f, 0.036f); t.FogStart = 28f; t.FogEnd = 164f; }
            }
        };

        Material shade, body, crown, bright, dull, dark, seam, iron, paint, roll, lamp;

        protected override void Mix()
        {
            shade = Vapour(t => Color.Lerp(t.Rock * 0.32f, t.Fog, 0.5f), 0.2f);
            body = Vapour(t => Color.Lerp(t.Rock * 0.5f, t.Fog, 0.34f), 0.17f);
            crown = Vapour(t => Color.Lerp(t.Rock * 0.72f, t.Accent, 0.08f) * 0.82f, 0.15f);
            Material Metal(System.Func<Theme, Color> mix, float glow, float shine) { Material m = Solid(mix, glow); m.SetFloat("_Smoothness", shine); return m; }
            bright = Metal(t => Color.Lerp(t.Rock, new Color(0.7f, 0.74f, 0.82f), 0.55f) * 0.56f, 0.09f, 0.82f);
            dull = Metal(t => t.Rock * 0.5f, 0.08f, 0.7f);
            dark = Metal(t => t.Rock * 0.24f, 0.06f, 0.6f);
            seam = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.93f, 0.72f), 0.5f) * 0.9f);
            iron = Solid(t => Color.Lerp(t.Rock, new Color(0.2f, 0.21f, 0.23f), 0.6f) * 0.5f, 0.06f, Surface.Plate, 12f);
            iron.SetFloat("_Relief", 0.4f);
            paint = Solid(t => Color.Lerp(t.Rock, new Color(0.24f, 0.36f, 0.33f), 0.7f) * 0.52f, 0.07f);
            roll = Metal(t => Color.Lerp(t.Rock, new Color(0.6f, 0.6f, 0.62f), 0.5f) * 0.46f, 0.06f, 0.85f);
            lamp = Shine(t => t.Accent * 1.1f);
        }

        // ---------------------------------------------------------------- the flake

        // Its outline, one unit wide: what the mill cuts, and what every one of them is.
        static readonly Vector2[] Cut = { new Vector2(-0.5f, -0.1f), new Vector2(-0.3f, -0.32f), new Vector2(0.42f, -0.32f), new Vector2(0.5f, -0.22f), new Vector2(0.5f, 0.1f), new Vector2(0.3f, 0.32f), new Vector2(-0.42f, 0.32f), new Vector2(-0.5f, 0.22f) };

        /// <summary>A flake lying at p, q's x along it and q's z out of its face.</summary>
        static void Leaf(Sculpt s, Vector3 p, Quaternion q, float size)
        {
            Vector3 P(int i) => p + q * new Vector3(Cut[i].x * size, Cut[i].y * size, 0f);
            s.Sheet(P(7), P(0), P(1), P(6)).Sheet(P(6), P(1), P(2), P(5)).Sheet(P(5), P(2), P(3), P(4));
        }
        static void Edge(Sculpt s, Vector3 p, Quaternion q, float size) =>
            s.Box(p + q * new Vector3(0.06f * size, -0.31f * size, 0f), new Vector3(0.7f, 0.04f, 0.07f) * size, q).Box(p + q * new Vector3(-0.06f * size, 0.31f * size, 0f), new Vector3(0.7f, 0.04f, 0.07f) * size, q);

        // ---------------------------------------------------------------- what moves

        sealed class Turning { public Transform T; public Vector3 About; public float Rate; public Quaternion Lie; }
        sealed class Ram { public Transform T; public Vector3 At; public float Late, Far, Every = 2.6f; }
        readonly List<Turning> turning = new List<Turning>();
        readonly List<Ram> rams = new List<Ram>();

        void Works(float dt, float speed)
        {
            foreach (Turning t in turning) if (t.T.gameObject.activeInHierarchy) t.T.localRotation = t.Lie * Quaternion.AngleAxis(Clock * t.Rate, t.About);
            foreach (Ram r in rams)
            {
                if (!r.T.gameObject.activeInHierarchy) continue;
                // Down all at once, held a moment, and up again slowly.
                float u = Mathf.Repeat(Clock / r.Every + r.Late, 1f), k = u < 0.07f ? u / 0.07f : u < 0.2f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.2f) / 0.6f);
                r.T.localPosition = r.At + Vector3.down * (r.Far * k);
            }
        }

        Transform Turned(Transform on, Vector3 at, Quaternion lie, Vector3 about, float rate)
        {
            Transform t = Joint(on, at);
            t.localRotation = lie;
            turning.Add(new Turning { T = t, About = about, Rate = rate, Lie = lie });
            return t;
        }

        // ---------------------------------------------------------------- the drifts

        /// <summary>A flock about 26 long, wheeling: a sheet of them folded over and drawn to a point at each end, all lying the way they fly.</summary>
        Made Flock(int kind)
        {
            var c = new Cast();
            const int n = 210;
            for (int i = 0; i < n; i++)
            {
                float u = Hash(i, kind + 1), v = Hash(i, kind + 2) * 2f - 1f;
                Vector3 At(float x)
                {
                    float wide = 6.4f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(x, 0.02f, 0.98f)), 0.8f) * (0.6f + 0.4f * Mathf.Sin(x * 7f + kind)), fold = x * 3.6f + kind;
                    return new Vector3(-13f + 26f * x, 3.4f * Mathf.Sin(x * 5f + kind) + Mathf.Sin(fold) * v * wide, Mathf.Cos(fold) * v * wide + 1.6f * v * v);
                }
                Vector3 p = At(u) + new Vector3(0f, Hash(i, kind + 3) - 0.5f, Hash(i, kind + 4) - 0.5f) * 1.3f, way = (At(Mathf.Min(1f, u + 0.02f)) - At(Mathf.Max(0f, u - 0.02f))).normalized;
                Quaternion q = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up) + Vector3.up * 0.5f * Mathf.Sin(u * 9f), Vector3.Cross(way, Vector3.forward)) * Quaternion.Euler(24f * (Hash(i, kind + 5) - 0.5f), 24f * (Hash(i, kind + 6) - 0.5f), 0f);
                float size = 0.8f + 0.7f * Hash(i, kind + 7);
                Leaf(c[i % 5 < 2 ? bright : i % 5 < 4 ? dull : dark], p, q, size);
                if (i % 6 == 0) Edge(c[seam], p, q, size);
            }
            return c.Done("flock of flakes");
        }

        async void Drifts()
        {
            Billows("Ink Dust", Span * 0.5f, 28, 56, 13, 6, 5.4f, 10, (u, v) => Trough(u, 120f, -31f, 34f, 3f), new[] { shade, body, crown }, 0.62f, 1.02f);
            Made[] kinds = { Flock(0), Flock(13), Flock(26), Flock(39) };
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float a = i * 2.39996f + 0.5f, size = 0.7f + 0.9f * Hash(i, 60), r = 19f + 9f * size + 12f * Hash(i, 61);
                Item it = Stand(new Made { Name = "Flock" }, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.86f, (i + 0.5f) * Span / 26f));
                it.Mul = 0.92f + 0.14f * Hash(i, 62);
                // Lying across its own radius, and rolling about its length as it goes.
                Transform t = Turned(it.T, Vector3.zero, Quaternion.Euler(0f, 50f * (Hash(i, 63) - 0.5f), a * Mathf.Rad2Deg + 90f), Vector3.right, 16f + 20f * Hash(i, 64));
                t.localScale = Vector3.one * size;
                Raised(kinds[i % 4], t);
            }
            // Whole flights of them stand beside the lane, thousands together, wound in at a waist and thrown out wide again, turning.
            Made[] flight = { Flight(0), Flight(1) };
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Item it = Stand(new Made { Name = "Flight" }, new Vector3(s * (32f + 5f * Hash(i, 80)), 2f, (i + 0.4f) * Span / 4f));
                Transform lean = Joint(it.T, Vector3.zero);
                lean.localRotation = Quaternion.Euler(24f * (Hash(i, 81) - 0.5f), 90f * i, s * -11f);
                Raised(flight[0], Turned(lean, Vector3.zero, Quaternion.identity, Vector3.up, 13f));
                Raised(flight[1], Turned(lean, Vector3.zero, Quaternion.identity, Vector3.up, 20f));
            }
            // Where they have come down they lie in windrows on the dust.
            Made[] rows = { Windrow(0), Windrow(1) };
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Stand(rows[i % 2], new Vector3((i % 2 * 2 - 1) * (17f + 24f * Hash(i, 65)), -25.5f, (i + 0.5f) * Span / 12f), 40f * (Hash(i, 66) - 0.5f) + 90f);
        }

        Made Windrow(int kind)
        {
            var c = new Cast();
            for (int i = 0; i < 9; i++) c[i % 2 == 0 ? body : shade].Lump(new Vector3(-14f + 3.5f * i, -0.8f, 0.8f * Mathf.Sin(i * 1.3f)), new Vector3(4f, 1.4f + 0.8f * Hash(i, kind + 67), 2.6f), Quaternion.identity, 0.06f, 14, 7);
            for (int i = 0; i < 150; i++)
            {
                float x = -15f + 30f * Hash(i, kind + 68), z = 2.6f * (Hash(i, kind + 69) + Hash(i, kind + 70) - 1f);
                Leaf(c[i % 3 == 0 ? bright : i % 3 == 1 ? dull : dark], new Vector3(x, 0.9f - 0.24f * z * z + 0.4f * Hash(i, kind + 71), z), Quaternion.Euler(-90f + 50f * (Hash(i, kind + 72) - 0.5f), 360f * Hash(i, kind + 73), 0f), 0.9f + 0.7f * Hash(i, kind + 74));
            }
            return c.Done("windrow", body, shade);
        }

        /// <summary>A flight about y, 56 tall: three arms of them wound round a waist, each flake lying the way it is going. The second goes inside the first.</summary>
        Made Flight(int layer)
        {
            var c = new Cast();
            const int n = 620;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, y = -28f + 56f * u, a = Mathf.Floor(Hash(i, layer + 82) * 3f) * Tunnel.TwoPi / 3f + y * 0.1f + 1.2f * (Hash(i, layer + 84) - 0.5f);
                float r = (3f + 0.0125f * y * y) * (layer == 0 ? 1f : 0.68f) * (0.84f + 0.32f * Hash(i, layer + 86));
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), way = new Vector3(-o.z, 0.5f, o.x).normalized;
                Leaf(c[i % 5 == 0 ? bright : i % 5 < 3 ? dull : dark], o * r + Vector3.up * y, Quaternion.LookRotation(o + Vector3.up * 0.5f * Mathf.Sin(a * 3f), Vector3.Cross(o, way)), 1f + 0.8f * Hash(i, layer + 88));
            }
            return c.Done("flight");
        }

        async void DriftsAir()
        {
            for (int i = 0; i < 18; i++)
                Wisp(false, i, Around(i * 2.4f, 36f, i * Span / 18f), new Vector3(0f, 0f, i * 63f), new Vector2(50f, 24f), 0.26f, t => Color.Lerp(t.Fog, t.Rock, 0.3f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(true, i, Around(0.5f + 2.2f * Hash(i, 75), 34f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 20f), new Vector2(60f, 16f), 0.08f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the mill

        const int Bays = 8;
        const float Bay = Span / Bays;

        /// <summary>One cell of a strip that has been through the die: foil with a flake's outline gone out of it, the corners at a, b, c, d in order.</summary>
        static void Blanked(Sculpt s, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 P(float x, float y) => Vector3.Lerp(Vector3.Lerp(a, b, x), Vector3.Lerp(d, c, x), y);
            Vector3 H(int i) => P(0.5f + Cut[i].x * 0.82f, 0.5f + Cut[i].y * 1.16f);
            s.Sheet(P(0f, 0f), P(1f, 0f), H(2), H(1)).Sheet(P(1f, 0f), P(1f, 1f), H(4), H(3)).Sheet(P(1f, 1f), P(0f, 1f), H(6), H(5)).Sheet(P(0f, 1f), P(0f, 0f), H(0), H(7));
            s.Sheet(P(0f, 0f), H(1), H(0), P(0f, 0f)).Sheet(P(1f, 0f), H(3), H(2), P(1f, 0f)).Sheet(P(1f, 1f), H(5), H(4), P(1f, 1f)).Sheet(P(0f, 1f), H(7), H(6), P(0f, 1f));
        }

        async void Mill()
        {
            const float half = Bay * 0.5f, wide = 9f;
            // Right-hand side of a bay: stand, rolls, and the strip that comes over the upper one, down through the die and on under the next.
            var c = new Cast();
            const float x = 21.5f;
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                float side = x + (e > 0 ? wide + 1.4f : -1.4f);
                c[paint].Box(new Vector3(side, 0f, -half + 3f), new Vector3(1.6f, 60f, 5f)).Box(new Vector3(side, 0f, -half + 3f), new Vector3(2.2f, 60f, 1.6f));
                c[iron].Box(new Vector3(side, -9f, 0f), new Vector3(1.4f, 1.8f, Bay)).Box(new Vector3(side, 12.4f, 0f), new Vector3(1.4f, 1.8f, Bay));
                foreach (float y in new[] { 9f, -5.6f }) c[iron].Lathe(new[] { new Vector2(0f, 1.1f), new Vector2(1.7f, 1.1f), new Vector2(2f, 0.7f), new Vector2(2f, -0.7f), new Vector2(1.7f, -1.1f), new Vector2(0f, -1.1f) }, 16, new Vector3(side, y, -half + 3f), Quaternion.Euler(0f, 0f, 90f));
                c[lamp].Box(new Vector3(side - e * 0.9f, 11f, 2f), new Vector3(0.2f, 0.3f, 7f));
            }
            // The strip: three cells across, from the upper roll sloping to the lower roll of the bay ahead.
            const int run = 9;
            Vector3 On(float u, float v) => new Vector3(x + wide * v, Mathf.Lerp(11.2f, -3.4f, u) - 3.2f * Mathf.Sin(u * Mathf.PI), -half + 3f + (Bay - 0.4f) * u);
            await Slices.Breath;
            for (int j = 0; j < run; j++)
                for (int k = 0; k < 3; k++)
                {
                    float u0 = j / (float)run, u1 = (j + 1f) / run;
                    if (j < 5) c[bright].Sheet(On(u0, k / 3f), On(u0, (k + 1f) / 3f), On(u1, (k + 1f) / 3f), On(u1, k / 3f));
                    else Blanked(c[(j + k) % 4 == 0 ? dull : bright], On(u0, k / 3f), On(u0, (k + 1f) / 3f), On(u1, (k + 1f) / 3f), On(u1, k / 3f));
                }
            // What has been cut out of it, stacked in magazines under the die, waiting for whatever wakes them.
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                float mx = x + wide * (k + 0.5f) / 3f;
                for (int e = -1; e <= 1; e += 2) c[iron].Beam(new Vector3(mx + e * 1.45f, -26f, -1.2f), new Vector3(mx + e * 1.45f, -13f, -1.2f), 0.24f).Beam(new Vector3(mx + e * 1.45f, -26f, 1.2f), new Vector3(mx + e * 1.45f, -13f, 1.2f), 0.24f);
                int tall = 9 + (int)(13f * Hash(k, 90));
                for (int i = 0; i < tall; i++) Leaf(c[i % 3 == 0 ? dull : bright], new Vector3(mx, -25.4f + 0.55f * i, 0f), Quaternion.Euler(90f, 5f * (Hash(i, k + 91) - 0.5f), 0f), 2.6f);
            }
            // Its frame: the die bed, pipes, a duct, and the guard rail along the lane's side.
            c[iron].Box(new Vector3(x + wide * 0.5f, -1.4f, 3f), new Vector3(wide + 2f, 2f, 5f)).Box(new Vector3(x + wide * 0.5f, -28f, 0f), new Vector3(wide + 10f, 3f, Bay));
            await Slices.Breath;
            for (int i = 0; i < 3; i++) c[i == 1 ? paint : dark].Tube(new[] { new Vector3(x + 13f, 15f + 2f * i, -half), new Vector3(x + 13f, 15f + 2f * i, half) }, new[] { 0.6f, 0.6f }, 9);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) c[dark].Beam(new Vector3(18.6f, -14f, -half + (i + 0.5f) * Bay / 9f), new Vector3(18.6f, -11.8f, -half + (i + 0.5f) * Bay / 9f), 0.14f);
            c[dark].Box(new Vector3(18.6f, -11.8f, 0f), new Vector3(0.18f, 0.18f, Bay)).Box(new Vector3(20f, -14f, 0f), new Vector3(3.2f, 0.4f, Bay));
            await Slices.Breath;
            Made bay = c.Done("mill bay");
            // Rolls, turning; and the die's head, which comes down.
            var r = new Cast();
            r[roll].Tube(new[] { new Vector3(0f, 0f, 0f), new Vector3(wide, 0f, 0f) }, new[] { 2f, 2f }, 22);
            r[dark].Box(new Vector3(-0.05f, 0f, 0f), new Vector3(0.12f, 3.2f, 0.5f)).Box(new Vector3(wide * 0.5f, 0f, 2.02f), new Vector3(wide, 0.3f, 0.08f)).Box(new Vector3(wide * 0.5f, 0f, -2.02f), new Vector3(wide, 0.3f, 0.08f));
            await Slices.Breath;
            Made rolls = r.Done("mill roll");
            var h = new Cast();
            h[paint].Box(new Vector3(wide * 0.5f, 3f, 0f), new Vector3(wide + 0.8f, 3.4f, 5.4f));
            h[iron].Box(new Vector3(wide * 0.5f, 1f, 0f), new Vector3(wide, 0.8f, 4.6f));
            await Slices.Breath;
            for (int k = 0; k < 3; k++) { h[roll].Tube(new[] { new Vector3(wide * (k + 0.5f) / 3f, 4.6f, 0f), new Vector3(wide * (k + 0.5f) / 3f, 13f, 0f) }, new[] { 0.7f, 0.7f }, 10); Leaf(h[bright], new Vector3(wide * (k + 0.5f) / 3f, 0.55f, 0f), Quaternion.Euler(90f, 0f, 0f), 2.6f); }
            await Slices.Breath;
            Made head = h.Done("die head");
            await Slices.Breath;
            for (int i = 0; i < Bays; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Item it = Stand(bay, new Vector3(0f, 0f, (i + (s > 0 ? 0.5f : 0.05f)) * Bay), s > 0 ? 0f : 180f);
                    Raised(rolls, Turned(it.T, new Vector3(x, 9f, -half + 3f), Quaternion.identity, Vector3.right, 70f));
                    Raised(rolls, Turned(it.T, new Vector3(x, -5.6f, -half + 3f), Quaternion.identity, Vector3.right, -70f));
                    Transform ram = Joint(it.T, new Vector3(x, 5.4f, 3f));
                    Raised(head, ram);
                    rams.Add(new Ram { T = ram, At = ram.localPosition, Late = Hash(i, s + 92), Far = 3.6f });
                }
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                Loft("Mill Wall", Bay, 4, k => { float d = k == 0 ? 2f : 0f; return new[] { new Vector2(s * (39f - d), -34f), new Vector2(s * (39f - d), 24f), new Vector2(s * (30f - d), 36f), new Vector2(0f, 40f - d) }; }, new[] { iron, dark }, (k, e) => k == 0 ? 1 : 0, s);
            await Slices.Breath;
            Loft("Sump", Bay, 3, k => new[] { new Vector2(-40f, -31f), new Vector2(-14f, -32f), new Vector2(14f, -32f), new Vector2(40f, -31f) }, new[] { dark, iron }, (k, e) => e == 1 ? 0 : 1, 1f);
            // An overhead way with finished flakes riding on it, racked close.
            var o = new Cast();
            o[iron].Box(new Vector3(0f, 24f, 0f), new Vector3(1f, 1.4f, Bay));
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float z = -half + (i + 0.5f) * Bay / 12f; o[dark].Beam(new Vector3(0f, 23.4f, z), new Vector3(0f, 21.6f, z), 0.12f); for (int e = -1; e <= 1; e += 2) Leaf(o[i % 3 == 0 ? dull : bright], new Vector3(e * 1.6f, 21.2f, z), Quaternion.Euler(0f, 0f, e * 14f), 2.8f); }
            await Slices.Breath;
            Made rail = o.Done("flake rail");
            await Slices.Breath;
            for (int i = 0; i < Bays; i++) Stand(rail, new Vector3(0f, 0f, (i + 0.5f) * Bay));
        }

        async void MillAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 25f, 8f, (i / 2 + 0.5f) * Bay), default, new Vector2(22f, 18f), 0.2f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-20f + 40f * Hash(i, 93), -26f, i * Span / 12f), default, new Vector2(38f, 8f), 0.28f, t => t.Fog * 1.4f);
        }

        // ---------------------------------------------------------------- the roost

        /// <summary>
        /// A dead ship shingled over with them: a long body along z, r thick across the half, every flake lapped on the ones behind it, some standing off,
        /// bare ribs and dark where a patch has flown.
        /// </summary>
        Made Hulk(int kind, float r, float length)
        {
            var c = new Cast();
            float Girth(float u) => r * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(0.06f + 0.88f * u, 0f, 1f)), 0.5f) * (1f + 0.09f * Mathf.Sin(u * 13f + kind));
            Vector3 On(float u, float a, float k) => new Vector3(Mathf.Cos(a) * Girth(u) * k, 0.62f * Mathf.Sin(a) * Girth(u) * k, (u - 0.5f) * length);
            const int cuts = 14, sides = 18;
            for (int i = 0; i < cuts; i++) for (int k = 0; k < sides; k++) { float a = k * Tunnel.TwoPi / sides, b = (k + 1) * Tunnel.TwoPi / sides, u = i / (float)cuts, w = (i + 1f) / cuts; c[dark].Face(On(u, a, 0.93f), On(u, b, 0.93f), On(w, b, 0.93f), On(w, a, 0.93f), new Vector3(Mathf.Cos((a + b) * 0.5f), Mathf.Sin((a + b) * 0.5f), 0f)); }
            float size = 2.5f;
            int rows = Mathf.RoundToInt(length / (size * 0.52f));
            for (int i = 0; i < rows; i++)
            {
                float u = (i + 0.5f) / rows;
                int around = Mathf.Max(5, Mathf.RoundToInt(Tunnel.TwoPi * Girth(u) * 0.8f / (size * 0.62f)));
                for (int k = 0; k < around; k++)
                {
                    float a = (k + 0.5f * (i % 2)) * Tunnel.TwoPi / around, bare = Modelling.Noise(new Vector3(Mathf.Cos(a) * 1.4f, Mathf.Sin(a) * 1.4f, u * 4f), 17f + kind);
                    if (bare > 0.24f) continue;
                    Vector3 o = new Vector3(Mathf.Cos(a) * 0.62f, Mathf.Sin(a), 0f).normalized;
                    bool up = Hash(i * 50 + k, kind + 100) > 0.9f;
                    Quaternion q = Quaternion.LookRotation(o + Vector3.back * (up ? 1f : 0.24f), Vector3.Cross(Vector3.forward, o)) * Quaternion.Euler(0f, 0f, 9f * (Hash(i * 50 + k, kind + 101) - 0.5f));
                    Vector3 p = On(u, a, 1f) + o * (up ? 0.7f : 0.12f);
                    Leaf(c[bare < -0.16f ? bright : bare < 0.12f ? dull : dark], p, q, size);
                    if (Hash(i * 50 + k, kind + 102) > 0.94f) Edge(c[seam], p + o * 0.04f, q, size);
                }
            }
            for (int k = 0; k < 6; k++) { float u = 0.2f + 0.12f * k, a = 0.6f + 0.5f * kind; c[iron].Beam(On(u, a - 0.5f, 0.98f), On(u, a + 0.5f, 0.98f), 0.4f); }
            c[iron].Beam(On(0.72f, 1.57f, 0.8f), On(0.72f, 1.57f, 0.8f) + new Vector3(0f, r * 0.9f, 2f), 0.5f).Beam(On(0.72f, 1.57f, 0.8f) + new Vector3(-2f, r * 0.6f, 1.3f), On(0.72f, 1.57f, 0.8f) + new Vector3(2f, r * 0.6f, 1.3f), 0.26f);
            return c.Done("roosted hulk");
        }

        /// <summary>A string of them hanging head to tail from y 0 down.</summary>
        Made Strings(int kind)
        {
            var c = new Cast();
            for (int k = 0; k < 7; k++)
            {
                int n = 9 + (int)(13f * Hash(k, kind + 110));
                float x = -5.4f + 1.8f * k, z = 3f * (Hash(k, kind + 111) - 0.5f);
                for (int i = 0; i < n; i++) Leaf(c[(i + k) % 4 == 0 ? bright : (i + k) % 4 == 3 ? dark : dull], new Vector3(x + 0.3f * Mathf.Sin(i * 0.7f + k), -1f - 1.36f * i, z + 0.3f * Mathf.Cos(i * 0.6f)), Quaternion.Euler(0f, 24f * i + 70f * k, 0f) * Quaternion.Euler(0f, 0f, 90f), 1.6f);
            }
            return c.Done("hanging flakes");
        }

        async void Roost()
        {
            Billows("Roost Dust", Span * 0.5f, 28, 56, 13, 6, 5.4f, 120, (u, v) => Trough(u, 110f, -34f, 40f, 3f), new[] { shade, body, crown }, 0.62f, 1.05f);
            var nests = new Vector3[3];
            await Slices.Breath;
            for (int i = 0; i < 3; i++) nests[i] = new Vector3((i % 2 * 2 - 1) * 36f, i == 1 ? 9f : -5f, (i + 0.5f) * Span / 3f);
            Made nest = Nest(), within = Hollow();
            for (int i = 0; i < 3; i++)
            {
                await Slices.Breath;
                Item it = Stand(new Made { Name = "Nest" }, nests[i]);
                Transform t = Joint(it.T, Vector3.zero);
                // Its opening is turned to the lane and to where you come from.
                t.localRotation = Quaternion.LookRotation(new Vector3(nests[i].x, nests[i].y, 30f));
                Raised(within, t);
                Raised(nest, Turned(t, Vector3.zero, Quaternion.identity, Vector3.forward, i % 2 == 0 ? 3f : -4f));
            }
            Made[] hulks = { Hulk(0, 8f, 46f), Hulk(1, 6f, 34f), Hulk(2, 10f, 40f) };
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                int k = (i + i / 3) % 3;
                float a = i * 2.39996f + 0.3f, r = (k == 0 ? 30f : k == 1 ? 27f : 34f) + 13f * Hash(i, 121);
                var at = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.92f, (i + 0.5f) * Span / 14f);
                if (System.Array.Exists(nests, n => Mathf.Abs(Mathf.Repeat(n.z - at.z + Span * 0.5f, Span) - Span * 0.5f) < 22f && Vector2.Distance(n, at) < 34f)) continue;
                Item it = Stand(new Made { Name = "Hulk" }, at);
                Transform t = Joint(it.T, Vector3.zero);
                t.localRotation = Quaternion.Euler(16f * (Hash(i, 122) - 0.5f), 20f * (Hash(i, 123) - 0.5f), 360f * Hash(i, 124));
                Raised(hulks[k], t);
            }
            Made[] strings = { Strings(0), Strings(1) };
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Stand(strings[i % 2], new Vector3((i % 2 * 2 - 1) * (21f + 14f * Hash(i, 125)), 34f + 5f * Hash(i, 126), (i + 0.3f) * Span / 12f), 90f * Hash(i, 127));
        }

        /// <summary>A nest: a hollow ball of them as big as a ship, edge on edge, open down -z.</summary>
        Made Nest()
        {
            var c = new Cast();
            const float big = 14f;
            for (int j = 0; j < 15; j++)
            {
                // Rows of them from the lip of the opening round to behind.
                float b = Mathf.Lerp(0.66f, 3f, j / 14f), ring = Mathf.Sin(b) * big;
                int n = Mathf.Max(3, Mathf.RoundToInt(Tunnel.TwoPi * ring / 2.1f));
                for (int k = 0; k < n; k++)
                {
                    float a = (k + 0.5f * (j % 2)) * Tunnel.TwoPi / n;
                    int at = k + j * 90;
                    if (Hash(at, 130) < 0.06f) continue;
                    Vector3 o = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Sin(a) * Mathf.Sin(b), -Mathf.Cos(b)), way = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                    Quaternion q = Quaternion.LookRotation(o + (j < 2 ? Vector3.back * 0.7f : Vector3.zero), Vector3.Cross(o, way)) * Quaternion.Euler(18f * (Hash(at, 131) - 0.5f), 18f * (Hash(at, 132) - 0.5f), 0f);
                    Leaf(c[Hash(at, 134) < 0.2f ? bright : Hash(at, 134) < 0.7f ? dull : dark], o * (big * (1f + 0.05f * (Hash(at, 133) - 0.5f))), q, 2.8f);
                }
            }
            return c.Done("nest of flakes");
        }

        /// <summary>What a nest is built on: the ribs of something, and the dark in it.</summary>
        Made Hollow()
        {
            var c = new Cast();
            for (int k = 0; k < 7; k++)
            {
                float a = k * Tunnel.TwoPi / 7f + 0.2f;
                var p = new Vector3[9];
                var w = new float[9];
                for (int i = 0; i < 9; i++) { float b = Mathf.Lerp(0.5f, 3f, i / 8f); p[i] = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Sin(a) * Mathf.Sin(b), -Mathf.Cos(b)) * 13f; w[i] = 0.42f; }
                c[dark].Tube(p, w, 6);
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), side = new Vector3(-o.y, o.x, 0f);
                c[dark].Beam(o * 12f + side * 2f, o * (17f + 5f * Hash(k, 135)) - side * 3f + Vector3.forward * 3f, 0.6f);
            }
            return c.Done("nest ribs");
        }

        async void RoostAir()
        {
            for (int i = 0; i < 18; i++)
                Wisp(false, i, Around(i * 2.4f, 34f, i * Span / 18f), new Vector3(0f, 0f, i * 63f), new Vector2(46f, 22f), 0.28f, t => Color.Lerp(t.Fog, t.Rock, 0.25f));
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                Wisp(true, i, Around(i * 2.4f + 1f, 40f, (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, i * 41f), new Vector2(50f, 40f), 0.08f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the ways between

        /// <summary>A plate a hand thick standing right across, stamped all over with their outline, one round hole through it for whatever ran on a rail there.</summary>
        async void Blanking()
        {
            Transform g = Node("Blanking Plate", Vector3.zero);
            var mats = new[] { iron, dull };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.8f, a => 95f, -2.2f, 2.2f, 72, 0f, 2, (a, r, face) => face == 0 || r < 18f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Plate", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                for (int i = -7; i <= 7; i++)
                    for (int j = -6; j <= 6; j++)
                    {
                        var p = new Vector3(i * 8.6f + (j % 2 == 0 ? 0f : 4.3f), j * 6f, 0f);
                        if (p.magnitude < 24f) continue;
                        // Each has a raised burr round it and is dark through; a few were never knocked out.
                        bool full = Hash(i + 20, j + 140) < 0.12f;
                        Leaf(c[dark], p + Vector3.forward * s * 2.5f, Quaternion.identity, 7f);
                        Leaf(c[full ? bright : dark], p + Vector3.forward * s * 2.7f, Quaternion.identity, full ? 6.4f : 6f);
                        Edge(c[bright], p + Vector3.forward * s * 2.5f, Quaternion.identity, 7.4f);
                    }
                for (int k = 0; k < 16; k++) { float a = k * Tunnel.TwoPi / 16f; Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); c[paint].Box(q * new Vector3(19.4f, 0f, s * 2.8f), new Vector3(3f, 2.2f, 1.4f), q); c[k % 2 == 0 ? lamp : dark].Box(q * new Vector3(17.2f, 0f, s * 2.5f), new Vector3(0.4f, 2.6f, 0.4f), q); }
            }
            await Slices.Breath;
            Raised(c.Done("blanking plate"), g);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>A shutter of them: great blades lapped round the hole like the leaves of an iris, ring behind ring, held just open.</summary>
        async void Shutter()
        {
            Transform g = Node("Shutter", Vector3.zero);
            var c = new Cast();
            Mouthed(g, 19.4f, 145, shade, body, crown);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int ring = 0; ring < 3; ring++)
                {
                    int n = 18 + 5 * ring;
                    float r = 18.6f + 4.6f * ring;
                    for (int k = 0; k < n; k++)
                    {
                        float a = (k + 0.5f * (ring % 2)) * Tunnel.TwoPi / n;
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 62f) * Quaternion.Euler(0f, s * 13f, 0f);
                        var p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, s * (3f + 3.6f * ring) + 0.1f * (k % 3));
                        Leaf(c[(k + ring) % 3 == 0 ? bright : (k + ring) % 3 == 1 ? dull : dark], p, q, 8.4f);
                        if (k % 3 == 0) Edge(c[seam], p, q, 8.4f);
                    }
                }
            await Slices.Breath;
            Raised(c.Done("flake shutter", body, crown), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
