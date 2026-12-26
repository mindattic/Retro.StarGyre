using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 99, The Recall (RSG-T284): the transmitters round the dying star, where the order is said over and over. The Array is mast after
    /// mast, all leaning the one way, a band of red light climbing each in turn. The Slips are where the machine builds the ship that never answered,
    /// from memory: a keel, a frame, a hull half plated, and whole ones in which something is always wrong. Past a hand of folded masts is the Dead
    /// Side, low over the star's own crust, black slabs on a dull red, with what fire is left in it being drawn off, a long way out, into the dark.
    /// </summary>
    public sealed class RecallArray : DreamPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<RecallArray>(99);

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant
            {
                Name = "The Array", Rows = Array, Air = ArrayAir, Moves = Order,
                Look = t => { t.Rock = new Color(0.36f, 0.31f, 0.44f); t.Accent = new Color(1f, 0.2f, 0.17f); t.Fog = new Color(0.115f, 0.068f, 0.15f); t.Background = new Color(0.03f, 0.018f, 0.045f); t.FogStart = 40f; t.FogEnd = 184f; }
            },
            new Variant
            {
                Name = "The Slips", Rows = Slips, Air = SlipsAir, Moves = Order, Gate = Caisson,
                Look = t => { t.Rock = new Color(0.42f, 0.42f, 0.44f); t.Accent = new Color(1f, 0.36f, 0.2f); t.Fog = new Color(0.108f, 0.112f, 0.124f); t.Background = new Color(0.03f, 0.031f, 0.037f); t.FogStart = 38f; t.FogEnd = 176f; }
            },
            new Variant
            {
                Name = "The Dead Side", Rows = DeadSide, Air = DeadAir, Moves = Order, Gate = FoldedHand,
                Look = t => { t.Rock = new Color(0.3f, 0.24f, 0.25f); t.Accent = new Color(0.95f, 0.26f, 0.12f); t.Fog = new Color(0.08f, 0.027f, 0.027f); t.Background = new Color(0.022f, 0.008f, 0.011f); t.FogStart = 38f; t.FogEnd = 178f; }
            }
        };

        Material steel, black, fin, white, trim, dark, lamp, ember, slab, scorched, rust, heat;

        protected override void Mix()
        {
            steel = Solid(t => t.Rock * 0.5f, 0.07f);
            black = Solid(t => t.Rock * 0.22f, 0.06f, Surface.Plate, 14f);
            black.SetFloat("_Relief", 0.4f);
            fin = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.12f, 0.1f), 0.5f) * 0.46f, 0.08f);
            // The ship's own white, kept well under what the bloom takes hold of.
            white = Solid(t => Color.Lerp(t.Rock, new Color(0.8f, 0.82f, 0.84f), 0.75f) * 0.62f, 0.08f);
            white.SetFloat("_Smoothness", 0.5f);
            trim = Solid(t => t.Rock * 0.34f, 0.06f);
            dark = Solid(t => t.Rock * 0.12f, 0.03f);
            lamp = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.16f, 0.1f), 0.5f) * 1.15f);
            ember = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.34f) * 0.8f);
            slab = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.3f) * 0.42f, 0.05f, Surface.Rock, 14f);
            scorched = Solid(t => t.Rock * 0.2f, 0.04f);
            rust = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.12f, 0.06f), 0.5f) * 0.42f, 0.07f);
            heat = Shine(t => t.Accent * 0.62f);
        }

        // ---------------------------------------------------------------- what moves

        /// <summary>A band of light that goes up a mast from foot to head, narrowing as the mast does, and is gone off the tip.</summary>
        sealed class Climb { public Transform T; public Vector3 Foot, Head; public float Low, High, Late, Every = 3.6f; }
        sealed class Crab { public Transform T; public Vector3 At; public float Far, Late; }
        readonly List<Climb> climbs = new List<Climb>();
        readonly List<Crab> crabs = new List<Crab>();

        void Order(float dt, float speed)
        {
            foreach (Climb c in climbs)
            {
                if (!c.T.parent.gameObject.activeInHierarchy) continue;
                float u = Mathf.Repeat(Clock / c.Every - c.Late, 1f) / 0.72f;
                bool on = u < 1f;
                c.T.localPosition = Vector3.Lerp(c.Foot, c.Head, Mathf.Min(1f, u));
                float wide = on ? Mathf.Lerp(c.Low, c.High, u) : 0f;
                c.T.localScale = new Vector3(wide, on ? 1f : 0f, wide);
            }
            foreach (Crab c in crabs) if (c.T.gameObject.activeInHierarchy) c.T.localPosition = c.At + Vector3.forward * (c.Far * Mathf.Sin(Clock * 0.22f + c.Late));
        }

        /// <summary>Four lamps round a square a unit across, on a collar.</summary>
        Made Collar()
        {
            var c = new Cast();
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 90f * k, 0f);
                c[lamp].Box(q * new Vector3(0f, 0f, 0.55f), new Vector3(0.96f, 0.34f, 0.07f), q).Box(q * new Vector3(0f, -0.9f, 0.55f), new Vector3(0.7f, 0.14f, 0.06f), q);
            }
            return c.Done("order lamps");
        }

        void Climbing(Made collar, Transform on, Vector3 foot, Vector3 head, float low, float high, float late)
        {
            Transform t = Joint(on, foot);
            t.localRotation = Quaternion.FromToRotation(Vector3.up, head - foot);
            Raised(collar, t);
            climbs.Add(new Climb { T = t, Foot = foot, Head = head, Low = low, High = high, Late = late });
        }

        // ---------------------------------------------------------------- the array

        static readonly Vector3 Lean = new Vector3(0f, 1f, 0.3f).normalized;       // they are all aimed at the one place, a long way on

        /// <summary>A mast, foot at the origin: a braced tower on a plinth, a cage of rings round its upper half, and the long needle at its head.</summary>
        Made Mast(int kind, float tall)
        {
            var c = new Cast();
            Vector3 head = Lean * tall;
            Lattice(c[steel], c[trim], Vector3.zero, head, 5.4f, 1.6f, 4, 11, 0.42f);
            c[black].Box(new Vector3(0f, -1.5f, 0f), new Vector3(10f, 4f, 10f)).Box(new Vector3(0f, -5f, 0f), new Vector3(14f, 5f, 14f));
            for (int k = 0; k < 4; k++) { float x = k % 2 * 2 - 1, z = k / 2 * 2 - 1; c[trim].Beam(new Vector3(x * 6f, -2.6f, z * 6f), new Vector3(x * 1.8f, tall * 0.3f, z * 1.8f + tall * 0.09f), 0.5f); }
            Quaternion q = Quaternion.FromToRotation(Vector3.up, Lean);
            int rings = kind == 0 ? 5 : 3;
            for (int i = 0; i < rings; i++)
            {
                float r = kind == 1 ? 6.4f - 1.1f * i : 3f + 0.9f * (i % 2), y = tall * (0.52f + 0.1f * i);
                Vector3 at = Lean * y;
                c[fin].Lathe(new[] { new Vector2(r, -0.35f), new Vector2(r + 0.5f, 0f), new Vector2(r, 0.35f), new Vector2(r - 0.3f, 0f), new Vector2(r, -0.35f) }, 18, at, q);
                for (int k = 0; k < 6; k++) { Vector3 o = q * new Vector3(Mathf.Cos(k * 1.047f), 0f, Mathf.Sin(k * 1.047f)); c[trim].Beam(at + o * 1.4f, at + o * r, 0.2f); }
            }
            if (kind == 2)       // the third sort bears flat panels, set like the leaves of a louvre
                for (int i = 0; i < 6; i++) for (int e = -1; e <= 1; e += 2) c[fin].Box(Lean * (tall * (0.5f + 0.07f * i)) + new Vector3(e * 4.6f, 0f, 0f), new Vector3(6f, 0.3f, 2.6f), Quaternion.Euler(38f, 0f, e * 8f));
            c[steel].Tube(new[] { head, head + Lean * 5f, head + Lean * 13f }, new[] { 0.8f, 0.42f, 0.07f }, 8);
            c[lamp].Box(head + Lean * 0.8f, new Vector3(2f, 0.4f, 2f), q);
            return c.Done("mast " + kind);
        }

        async void Array()
        {
            // Decks stepping down away from the lane, cable runs along them.
            Loft("Array Deck", Span * 0.25f, 8, r =>
            {
                float d = r == 0 ? 0.9f : 0f;
                return new[] { new Vector2(-96f, -46f + d), new Vector2(-62f, -46f + d), new Vector2(-61f, -36f + d), new Vector2(-36f, -36f + d), new Vector2(-35f, -28f + d), new Vector2(-13f, -28f + d), new Vector2(-11f, -33f + d), new Vector2(11f, -33f + d), new Vector2(13f, -28f + d), new Vector2(35f, -28f + d), new Vector2(36f, -36f + d), new Vector2(61f, -36f + d), new Vector2(62f, -46f + d), new Vector2(96f, -46f + d) };
            }, new[] { black, trim, dark }, (r, e) => e % 2 == 1 ? 1 : e == 6 ? 2 : r % 4 == 0 ? 1 : 0, 1f);
            var run = new Cast();
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                for (int k = 0; k < 4; k++) run[k == 1 ? fin : trim].Tube(new[] { new Vector3(e * (15f + 1.5f * k), -27.2f, -12.5f), new Vector3(e * (15f + 1.5f * k), -27.2f, 12.5f) }, new[] { 0.55f, 0.55f }, 8);
                for (int k = 0; k < 5; k++) run[steel].Box(new Vector3(e * 17.2f, -26.9f, -10f + 5f * k), new Vector3(7f, 0.5f, 0.7f));
                // The low elements, rank on rank of them, each a stub with a crossbar.
                for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++)
                    {
                        var p = new Vector3(e * (24f + 3f * j), -28f, -10f + 5f * i);
                        run[steel].Beam(p, p + Lean * 3.4f, 0.24f).Beam(p + Lean * 3f + Vector3.left * 1.1f, p + Lean * 3f + Vector3.right * 1.1f, 0.18f).Beam(p + Lean * 2.1f + Vector3.left * 0.8f, p + Lean * 2.1f + Vector3.right * 0.8f, 0.16f);
                        if ((i + j) % 4 == 0) run[lamp].Box(p + Lean * 3.5f, Vector3.one * 0.3f);
                    }
            }
            await Slices.Breath;
            Made runs = run.Done("cable run");
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Stand(runs, new Vector3(0f, 0f, (i + 0.5f) * Span / 8f));

            Made[] masts = { Mast(0, 50f), Mast(1, 42f), Mast(2, 46f) };
            float[] tall = { 50f, 42f, 46f };
            Made collar = Collar();
            const int many = 26;
            for (int i = 0; i < many; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                int row = i / 2 % 3, k = (i + i / 6) % 3;
                float z = (i + 0.5f) * Span / many;
                Item it = Stand(masts[k], new Vector3(s * (row == 0 ? 26f : row == 1 ? 47f : 72f), row == 0 ? -27f : row == 1 ? -35f : -45f, z));
                it.T.localScale = Vector3.one * (row == 2 ? 1.35f : 1f);
                // The order runs down the array, from the far end to you.
                Climbing(collar, it.T, Lean * 4f, Lean * tall[k], 5.6f, 1.9f, z / Span * 3f);
            }
            // Overhead, the cage they stand in: arcs of black girder from side to side.
            var arc = new Cast();
            Vector3 On(float a, float r) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 20f, 0f);
            for (int k = 0; k < 14; k++)
            {
                await Slices.Breath;
                float a = 0.12f + (Mathf.PI - 0.24f) * k / 14f, b = 0.12f + (Mathf.PI - 0.24f) * (k + 1) / 14f;
                for (int e = -1; e <= 1; e += 2)
                {
                    Vector3 side = Vector3.forward * e * 1.6f;
                    arc[black].Beam(On(a, 68f) + side, On(b, 68f) + side, 1.1f).Beam(On(a, 73f) + side, On(b, 73f) + side, 1.1f);
                    arc[trim].Beam(On(a, 68f) + side, On(b, 73f) + side, 0.5f);
                }
                arc[trim].Beam(On(a, 68f) - Vector3.forward * 1.6f, On(a, 68f) + Vector3.forward * 1.6f, 0.6f);
                if (k > 0) arc[fin].Box(On(a, 75.4f), new Vector3(4.4f, 0.4f, 5f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
            await Slices.Breath;
            Made cage = arc.Done("cage arc");
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Stand(cage, new Vector3(0f, 0f, (i + 0.2f) * Span / 5f));
        }

        async void ArrayAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(false, i, new Vector3(-64f + 128f * Hash(i, 1), -30f + 6f * Hash(i, 2), i * Span / 16f), default, new Vector2(56f, 9f), 0.3f, t => Color.Lerp(t.Fog, t.Rock, 0.25f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, Around(0.4f + 2.4f * Hash(i, 3), 42f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 30f * (Hash(i, 4) - 0.5f)), new Vector2(62f, 18f), 0.2f, t => Color.Lerp(t.Fog, t.Accent, 0.06f));
        }

        // ---------------------------------------------------------------- the slips

        /// <summary>
        /// The ship as the machine remembers her, bow to -z, about 34 long. 0 is a keel and frames; 1 is plated as far as the middle; 2 is whole, and blind,
        /// with no ports in her; 3 has two bridges, one behind the other; and 4 has a bow at both ends.
        /// </summary>
        Made Copy(int kind)
        {
            var c = new Cast();
            var at = new[] { new Vector4(-17f, 0.5f, 0.6f, 2.6f), new Vector4(-13f, 2f, -1.6f, 2.4f), new Vector4(-6f, 3.8f, -2.8f, 2.1f), new Vector4(3f, 4.3f, -3f, 2f), new Vector4(11f, 4f, -2.7f, 2f), new Vector4(16f, 3.2f, -1.6f, 2.2f) };
            if (kind == 4) at = new[] { at[0], at[1], at[2], new Vector4(0f, 4.3f, -3f, 2f), new Vector4(6f, 3.8f, -2.8f, 2.1f), new Vector4(13f, 2f, -1.6f, 2.4f), new Vector4(17f, 0.5f, 0.6f, 2.6f) };
            if (kind >= 2) Hull(c[white], c[trim], at);
            else
            {
                if (kind == 1) Hull(c[white], c[trim], new[] { at[2], at[3], at[4], at[5] });
                c[steel].Box(new Vector3(0f, -2.7f, 1f), new Vector3(0.8f, 0.9f, 30f));
                int frames = 17;
                for (int i = 0; i < frames; i++)
                {
                    float z = -15.5f + 31f * i / (frames - 1f);
                    if (kind == 1 && z > -6f) break;
                    int k = 0;
                    while (k + 2 < at.Length && at[k + 1].x < z) k++;
                    Vector4 s = Vector4.Lerp(at[k], at[k + 1], Mathf.InverseLerp(at[k].x, at[k + 1].x, z));
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Vector3 keel = new Vector3(0f, s.z, z), bilge = new Vector3(e * s.y * 0.78f, Mathf.Lerp(s.z, s.w, 0.22f), z), side = new Vector3(e * s.y, Mathf.Lerp(s.z, s.w, 0.6f), z), top = new Vector3(e * s.y * 0.95f, s.w, z);
                        c[steel].Beam(keel, bilge, 0.34f).Beam(bilge, side, 0.3f).Beam(side, top, 0.28f);
                        if (i % 5 == 1) c[lamp].Box(top + Vector3.up * 0.4f, Vector3.one * 0.36f);
                    }
                    c[trim].Beam(new Vector3(-s.y * 0.95f, s.w, z), new Vector3(s.y * 0.95f, s.w, z), 0.24f);
                }
            }
            if (kind >= 1)
            {
                // Her bridge, her crest of masts and her guns, laid on in the wrong places by the later ones.
                for (int b = 0; b < (kind == 3 ? 2 : 1); b++)
                {
                    float z = kind == 3 ? -4f + 8f * b : 5f;
                    c[white].Box(new Vector3(0f, 3.2f, z), new Vector3(4.4f, 2.6f, 6f)).Box(new Vector3(0f, 5.2f, z + 0.4f), new Vector3(3.6f, 1.8f, 4f));
                    c[dark].Box(new Vector3(0f, 5.3f, z - 1.7f), new Vector3(3.2f, 0.7f, 0.2f));
                    for (int k = 0; k < 3; k++) c[trim].Beam(new Vector3(0f, 6f, z + 1.2f * k), new Vector3(0f, 10f - 1.3f * k, z + 0.8f + 1.4f * k), 0.24f);
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    c[trim].Box(new Vector3(e * 4.7f, 0.2f, 8f), new Vector3(1.4f, 1.5f, 7f)).Tube(new[] { new Vector3(e * 5f, 0.2f, 5f), new Vector3(e * 5f, 0.2f, -1f) }, new[] { 0.34f, 0.24f }, 8);
                    if (kind != 4) c[dark].Tube(new[] { new Vector3(e * 1.7f, -0.3f, 15f), new Vector3(e * 1.7f, -0.3f, 18f) }, new[] { 1.2f, 1.5f }, 14);
                }
            }
            return c.Done("copy " + kind);
        }

        /// <summary>The slip she lies in: bents either side with staging on them, chocks under the keel.</summary>
        Made Slip(int kind)
        {
            var c = new Cast();
            for (int i = 0; i < 5; i++)
            {
                float z = -14f + 7f * i;
                for (int e = -1; e <= 1; e += 2)
                {
                    c[black].Beam(new Vector3(e * 8f, -50f, z), new Vector3(e * 8f, 11f, z), 0.9f);
                    c[trim].Beam(new Vector3(e * 8f, -6f, z), new Vector3(e * 3f, -4f, z), 0.6f);
                    if (i < 4) c[trim].Beam(new Vector3(e * 8f, i % 2 == 0 ? -7f : 4f, z), new Vector3(e * 8f, i % 2 == 0 ? 4f : -7f, z + 7f), 0.34f);
                }
                c[black].Box(new Vector3(0f, -7f, z), new Vector3(17f, 1.4f, 1.4f)).Box(new Vector3(0f, -4.8f, z), new Vector3(2.4f, 3f, 1.6f));
            }
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < 3; k++)
                {
                    if (Hash(k + 3 * kind, e + 10) < 0.2f) continue;
                    float y = -4f + 5f * k;
                    c[steel].Box(new Vector3(e * 7f, y, 0f), new Vector3(2f, 0.26f, 30f));
                    c[trim].Box(new Vector3(e * 6.1f, y + 1.1f, 0f), new Vector3(0.1f, 0.1f, 30f));
                    for (int i = 0; i < 3; i++) c[lamp].Box(new Vector3(e * 8.5f, y + 2f, -10.5f + 10f * i), new Vector3(0.2f, 0.24f, 1.5f));
                }
            return c.Done("slip");
        }

        async void Slips()
        {
            Made[] copies = { Copy(0), Copy(1), Copy(2), Copy(3), Copy(4) }, slips = { Slip(0), Slip(1) };
            int[] order = { 0, 1, 1, 2, 0, 3, 2, 0, 1, 4 };       // further on, side by side
            float[] rise = { -4f, 7f, -11f, 3f, 12f, -7f };
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                var at = new Vector3(s * (28f + (i % 3 == 0 ? 6f : 0f)), rise[(i * 5 + i / 6) % 6], (i / 2 + (s > 0f ? 0.5f : 0.1f)) * Span / 5f);
                Stand(slips[i / 2 % 2], at);
                Stand(copies[order[i]], at);
            }
            // The floor of the works: a trench under the lane with a rail either side, and the back wall.
            await Slices.Breath;
            Loft("Works Floor", Span * 0.25f, 6, r => { float d = r == 0 ? 0.8f : 0f; return new[] { new Vector2(-74f, 26f), new Vector2(-66f + d, 24f), new Vector2(-66f + d, -36f + d), new Vector2(-15f, -36f + d), new Vector2(-13f, -44f), new Vector2(13f, -44f), new Vector2(15f, -36f + d), new Vector2(66f - d, -36f + d), new Vector2(66f - d, 24f), new Vector2(74f, 26f) }; }, new[] { black, trim }, (r, e) => r % 3 == 0 ? 1 : 0, 1f);
            // Gantries over it, each with a crab running along the way, and a plate of her armour hanging from it.
            var g = new Cast();
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                Lattice(g[black], g[trim], new Vector3(e * 48f, -36f, 0f), new Vector3(e * 48f, 29f, 0f), 5f, 4f, 4, 10, 0.6f);
                g[black].Box(new Vector3(0f, 31f, e * 2f), new Vector3(104f, 1.3f, 0.9f)).Box(new Vector3(0f, 27.6f, e * 2f), new Vector3(104f, 0.9f, 0.7f));
            }
            await Slices.Breath;
            for (int i = 0; i < 16; i++) for (int e = -1; e <= 1; e += 2) g[trim].Beam(new Vector3(-48f + 6f * i, i % 2 == 0 ? 27.6f : 31f, e * 2f), new Vector3(-42f + 6f * i, i % 2 == 0 ? 31f : 27.6f, e * 2f), 0.36f);
            await Slices.Breath;
            Made gantry = g.Done("gantry");
            var h = new Cast();
            h[steel].Box(new Vector3(0f, 0f, 0f), new Vector3(5f, 2f, 6f));
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) Links(h[trim], new Vector3(e * 1.6f, -1f, 0f), new Vector3(e * 2.4f, -8f, 0f), 0f, 0.9f);
            // Curved armour: a strake of her side, frames behind it.
            Vector3 On(float u, float v) => new Vector3(-3.6f + 7.2f * u, -8f - 7f * v, 1.8f * Mathf.Sin(v * 1.9f));
            await Slices.Breath;
            for (int i = 0; i < 4; i++) for (int j = 0; j < 6; j++) h[white].Sheet(On(i / 4f + 0.01f, j / 6f), On((i + 1) / 4f - 0.01f, j / 6f), On((i + 1) / 4f - 0.01f, (j + 1) / 6f), On(i / 4f + 0.01f, (j + 1) / 6f));
            await Slices.Breath;
            for (int i = 0; i <= 4; i++) for (int j = 0; j < 6; j++) h[trim].Beam(On(i / 4f, j / 6f) + Vector3.forward * 0.3f, On(i / 4f, (j + 1) / 6f) + Vector3.forward * 0.3f, 0.26f);
            h[lamp].Box(new Vector3(0f, -1.2f, -3f), new Vector3(3f, 0.3f, 0.2f));
            await Slices.Breath;
            Made load = h.Done("hung plate");
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Item it = Stand(gantry, new Vector3(0f, 0f, (i + 0.35f) * Span / 5f));
                Transform t = Joint(it.T, new Vector3((i % 2 * 2 - 1) * (15f + 4f * Hash(i, 11)), 31f, 0f));
                Raised(load, t);
                crabs.Add(new Crab { T = t, At = t.localPosition, Far = 1.6f, Late = i * 1.7f });
            }
        }

        async void SlipsAir()
        {
            for (int i = 0; i < 14; i++)
                Wisp(false, i, new Vector3(-50f + 100f * Hash(i, 12), -34f + 5f * Hash(i, 13), i * Span / 14f), default, new Vector2(54f, 10f), 0.28f, t => Color.Lerp(t.Fog, t.Rock, 0.3f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 30f, -2f + 12f * (Hash(i, 14) - 0.5f), (i + 0.5f) * Span / 12f), default, new Vector2(24f, 16f), 0.1f, t => t.Accent);
        }

        // ---------------------------------------------------------------- the dead side

        const float Tile = 25f;
        static float Crust(float x) => -22f - 0.0052f * x * x;

        /// <summary>
        /// One tile of the crust, Tile long and the whole way across: slabs with a bevel round each and a gap between it and the next. The cells along its two ends
        /// are the same in every kind, so any two of them join.
        /// </summary>
        Made Slabs(int kind)
        {
            var c = new Cast();
            const int across = 16, along = 3;
            Vector2 Corner(int i, int j)
            {
                int salt = j == 0 || j == along ? 0 : kind + 1;
                return new Vector2((i - across * 0.5f) * 9.4f + 5.4f * (Hash(i, 20 + salt * 3 + j % along) - 0.5f), -Tile * 0.5f + Tile * j / along + 4.6f * (Hash(i, 40 + salt * 3 + j % along) - 0.5f));
            }
            for (int j = 0; j < along; j++)
                for (int i = 0; i < across; i++)
                {
                    Vector2 a = Corner(i, j), b = Corner(i + 1, j), d = Corner(i, j + 1), e = Corner(i + 1, j + 1), mid = (a + b + d + e) * 0.25f;
                    // Eight round it: the corners cut short, so that the gaps widen where they meet.
                    var ring = new[] { Vector2.Lerp(a, b, 0.2f), Vector2.Lerp(a, b, 0.8f), Vector2.Lerp(b, e, 0.2f), Vector2.Lerp(b, e, 0.8f), Vector2.Lerp(e, d, 0.2f), Vector2.Lerp(e, d, 0.8f), Vector2.Lerp(d, a, 0.2f), Vector2.Lerp(d, a, 0.8f) };
                    float high = 0.6f + 2.2f * Hash(i + 20 * j, kind + 60), gap = 0.86f + 0.07f * Hash(i + 20 * j, kind + 61);
                    var tip = new Vector2(Hash(i + 20 * j, kind + 62) - 0.5f, Hash(i + 20 * j, kind + 63) - 0.5f) * 0.22f;
                    Vector3 P(Vector2 p, float k, float up) { Vector2 q = Vector2.Lerp(mid, p, k); return new Vector3(q.x, Crust(q.x) + up + Vector2.Dot(q - mid, tip), q.y); }
                    Material top = Hash(i + 20 * j, kind + 64) < 0.25f ? scorched : slab;
                    for (int k = 0; k < 8; k++)
                    {
                        Vector2 p = ring[k], q = ring[(k + 1) % 8];
                        Vector3 o = new Vector3(p.x + q.x - 2f * mid.x, 0f, p.y + q.y - 2f * mid.y).normalized;
                        Vector3 m = P(mid, 1f, high + 0.25f);
                        c[top].Face(m, P(p, gap - 0.16f, high), P(q, gap - 0.16f, high), m, Vector3.up);
                        c[top].Face(P(p, gap - 0.16f, high), P(q, gap - 0.16f, high), P(q, gap, high - 0.7f), P(p, gap, high - 0.7f), o + Vector3.up);
                        c[scorched].Face(P(p, gap, high - 0.7f), P(q, gap, high - 0.7f), P(q, gap + 0.03f, -1.6f), P(p, gap + 0.03f, -1.6f), o);
                    }
                }
            return c.Done("crust slabs");
        }

        /// <summary>A mast that went into the crust when it was soft: heeled over, slumped, its head gone.</summary>
        Made Sunk(int kind)
        {
            var c = new Cast();
            Vector3 lean = new Vector3(0.5f + 0.2f * kind, 1f, 0.3f - 0.4f * kind).normalized;
            float tall = 19f + 7f * kind;
            Lattice(c[rust], c[scorched], lean * -4f, lean * tall, 5.4f, 3f, 4, 5, 0.5f);
            Vector3 bent = (lean + new Vector3(0.8f, -0.5f, 0f)).normalized;
            Lattice(c[scorched], c[scorched], lean * tall, lean * tall + bent * 9f, 2.8f, 1.6f, 4, 3, 0.36f);
            Quaternion q = Quaternion.FromToRotation(Vector3.up, lean);
            for (int i = 0; i < 2; i++) c[rust].Lathe(new[] { new Vector2(4.4f, -0.35f), new Vector2(4.9f, 0f), new Vector2(4.4f, 0.35f), new Vector2(4.1f, 0f), new Vector2(4.4f, -0.35f) }, 16, lean * (tall * (0.5f + 0.25f * i)), q * Quaternion.Euler(9f * i, 0f, 7f));
            for (int i = 0; i < 9; i++) c[scorched].Lump(new Vector3(Mathf.Cos(i * 0.7f) * 5f, -0.4f, Mathf.Sin(i * 0.7f) * 5f), new Vector3(3f, 1.6f + Hash(i, kind + 70), 2.6f), Quaternion.Euler(0f, 60f * i, 0f), 0.14f, 9, 6);
            c[heat].Lathe(new[] { new Vector2(5.4f, 0.15f), new Vector2(6.6f, 0f) }, 22, new Vector3(0f, -0.5f, 0f), Quaternion.identity);
            return c.Done("sunk mast");
        }

        async void DeadSide()
        {
            Loft("Under the Crust", Span * 0.5f, 12, r => { var p = new Vector2[21]; for (int i = 0; i < 21; i++) { float x = (i - 10) * 8.4f; p[i] = new Vector2(x, Crust(x) - 0.9f); } return p; }, new[] { ember }, (r, e) => 0, 1f);
            Made[] kinds = { Slabs(0), Slabs(1), Slabs(2) };
            int[] order = { 0, 1, 2, 1, 0, 2, 0, 1 };
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Stand(kinds[order[i]], new Vector3(0f, 0f, (i + 0.5f) * Tile));
            Made[] sunk = { Sunk(0), Sunk(1) };
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = 27f + 30f * Hash(i, 71);
                Item it = Stand(sunk[i / 2 % 2], new Vector3(s * x, Crust(x) + 1f, (i + 0.4f) * Span / 14f));
                // Always heeled away from the lane.
                it.T.localScale = new Vector3(s, 1f, 1f) * (0.8f + 0.5f * Hash(i, 72));
            }
            // What is left of the cage on this side: arcs broken off short, a long way over.
            var arc = new Cast();
            Vector3 On(float a, float r) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 26f, 0f);
            for (int k = 0; k < 9; k++)
            {
                await Slices.Breath;
                float a = 0.1f + 0.15f * k, b = a + 0.15f;
                for (int e = -1; e <= 1; e += 2) arc[scorched].Beam(On(a, 66f) + Vector3.forward * e * 1.5f, On(b, 66f) + Vector3.forward * e * 1.5f, 1.1f).Beam(On(a, 71f) + Vector3.forward * e * 1.5f, On(k == 8 ? a : b, 71f) + Vector3.forward * e * 1.5f, 1.1f).Beam(On(a, 66f) + Vector3.forward * e * 1.5f, On(b, k == 8 ? 67f : 71f) + Vector3.forward * e * 1.5f, 0.5f);
                if (k % 2 == 1) arc[rust].Box(On(a, 73f), new Vector3(4f, 0.4f, 5f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
            await Slices.Breath;
            Made broken = arc.Done("broken arc");
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Stand(broken, new Vector3(0f, 0f, (i + 0.6f) * Span / 6f), i % 2 == 0 ? 0f : 180f);
        }

        async void DeadAir()
        {
            for (int i = 0; i < 16; i++) { float x = -64f + 128f * Hash(i, 73); Wisp(false, i, new Vector3(x, Crust(x) + 5f, i * Span / 16f), default, new Vector2(46f, 8f), 0.3f, t => Color.Lerp(t.Fog, t.Rock, 0.2f)); }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) { float x = (i % 2 * 2 - 1) * (22f + 36f * Hash(i, 74)); Wisp(true, i, new Vector3(x, Crust(x) + 3f, (i + 0.5f) * Span / 10f), default, new Vector2(34f, 9f), 0.12f, t => t.Accent); }
        }

        // ---------------------------------------------------------------- the ways between

        /// <summary>The Caisson: the wall that shuts the slips off, ribbed like the inside of a ship, with a round lock through it standing open.</summary>
        async void Caisson()
        {
            Transform g = Node("Caisson", Vector3.zero);
            var mats = new[] { black, trim, white };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.8f, a => 95f, -3.4f, 3.4f, 72, 0f, 3, (a, r, face) => face == 0 ? 1 : r < 19f ? 2 : 0);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Caisson", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                for (int k = 0; k < 28; k++)
                {
                    float a = k * Tunnel.TwoPi / 28f;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    c[k % 7 == 0 ? steel : trim].Box(q * new Vector3(48f, 0f, s * 4.4f), new Vector3(56f, k % 7 == 0 ? 2.2f : 0.9f, 2f), q);
                    c[trim].Box(q * new Vector3(18.2f, 0f, s * 3.8f), new Vector3(1.6f, 1.5f, 1.2f), q);
                    if (k % 2 == 0) c[lamp].Box(q * new Vector3(15.9f, 0f, s * 3.6f), new Vector3(0.3f, 1.7f, 0.3f), q);
                }
                foreach (float r in new[] { 20f, 31f, 45f }) c[steel].Lathe(new[] { new Vector2(r, 0f), new Vector2(r, 1.6f), new Vector2(r + 1.2f, 1.6f), new Vector2(r + 1.2f, 0f) }, 56, new Vector3(0f, 0f, s * 3.4f), Quaternion.Euler(s * 90f, 0f, 0f));
                // The lock's two leaves, rolled back to either side.
                for (int e = -1; e <= 1; e += 2)
                {
                    c[white].Box(new Vector3(e * 26.5f, 0f, s * 6.2f), new Vector3(9f, 30f, 1.6f));
                    for (int k = 0; k < 5; k++) c[trim].Box(new Vector3(e * 26.5f, -12f + 6f * k, s * 7.2f), new Vector3(8.4f, 1f, 0.8f));
                    c[steel].Box(new Vector3(e * 27f, 16.4f, s * 6.2f), new Vector3(14f, 1.4f, 2.4f)).Box(new Vector3(e * 27f, -16.4f, s * 6.2f), new Vector3(14f, 1.4f, 2.4f));
                }
            }
            await Slices.Breath;
            Raised(c.Done("caisson works"), g);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>The Folded Hand: masts let down over the way from all round it until their heads all but meet, before a black shield.</summary>
        async void FoldedHand()
        {
            Transform g = Node("Folded Hand", Vector3.zero);
            var mats = new[] { scorched, black };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 17f + 0.8f * Mathf.Cos(a * 11f), a => 95f, -1.6f, 1.6f, 88, 1.2f, 2, (a, r, face) => face == 0 || r < 22f ? 0 : 1);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Shield", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 11; k++)
                {
                    float a = (k + (s > 0 ? 0.5f : 0f)) * Tunnel.TwoPi / 11f + 0.2f;
                    Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), z = Vector3.forward * s;
                    // Each is hinged a long way out and comes in over two knuckles.
                    Vector3 root = o * 62f + z * 4f, knee = o * 40f + z * 9.5f, last = o * 25f + z * 8f, tip = o * 15.4f + z * 4f;
                    Lattice(c[steel], c[trim], root, knee, 5.6f, 4.4f, 4, 5, 0.6f);
                    Lattice(c[steel], c[trim], knee, last, 4f, 2.8f, 4, 4, 0.5f);
                    c[fin].Lump(knee, Vector3.one * 3f, Quaternion.identity, 0f, 14, 9).Lump(last, Vector3.one * 2f, Quaternion.identity, 0f, 12, 8);
                    c[steel].Tube(new[] { last, Vector3.Lerp(last, tip, 0.5f), tip }, new[] { 1.3f, 0.8f, 0.2f }, 8);
                    Quaternion q = Quaternion.LookRotation(tip - last, o);
                    c[lamp].Box(Vector3.Lerp(last, tip, 0.35f), new Vector3(2.8f, 2.8f, 0.4f), q);
                    c[black].Box(root, new Vector3(11f, 11f, 8f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
            await Slices.Breath;
            Raised(c.Done("folded hand", fin), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
