using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The machine's memory (RSG-T254, stage 76): orders kept as holes cut in metal. In the Stacks the plates hang in ranks down both
    /// sides, three deep, and shift against each other a hole at a time, so that the light behind them comes and goes; the Great Disc
    /// turns at the end. In the Readers the same patterns are pins on drums as long as a ship, ticking round under combs of steel, before
    /// a reading head that spans the hall. The Field is where the plates are laid when they are done with, sheet on sheet to the
    /// dark, light standing up out of the holes, and one plate at the end has been cut by hand.
    /// </summary>
    public sealed class PatternHall : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<PatternHall>(Scenery.PatternHall, new Biome
        {
            FogStart = 32f, FogEnd = 160f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 12, Thick = 0.14f, Size = 24f, Tint = 0.1f, From = 210f, To = 330f }
        });

        const float Floor = -19f, Period = Span * 0.5f;

        protected override int PartOf(int stage) => 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant { Name = "The Stacks", Rows = Stacks, Air = StacksAir, Landmark = GreatDisc, Moves = Shift, Closed = true },
            new Variant { Name = "The Readers", Rows = Readers, Air = ReadersAir, Landmark = ReadingHead, Moves = Advance, Closed = true, Gate = PunchedDoor },
            new Variant { Name = "The Field", Rows = Field, Air = FieldAir, Landmark = CutPlate, Moves = Burn, Closed = true, Gate = PunchedDoor }
        };

        Material bronze, worn, dark, steel, inside, lamp, behind, cool, tread, under;
        Material[] tones, core;

        protected override void Mix()
        {
            bronze = Solid(t => t.Rock * 0.46f, 0.08f);
            bronze.SetFloat("_Smoothness", 0.62f);
            worn = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.32f, 0.16f), 0.4f) * 0.38f, 0.07f, Surface.Plate, 19f);
            dark = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.65f) * 0.3f, 0.06f, Surface.Plate, 9f);
            steel = Solid(t => Color.Lerp(t.Rock, new Color(0.45f, 0.5f, 0.52f), 0.6f) * 0.46f, 0.08f);
            steel.SetFloat("_Smoothness", 0.72f);
            // The cut edge of a hole, with the light behind it on it.
            inside = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.25f) * 0.6f, 0.34f);
            // Floor plate, trodden by nothing, still bright: it takes the lamps and gives them back.
            tread = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.5f, 0.46f), 0.35f) * 0.44f, 0.07f, Surface.Plate, 24f);
            tread.SetFloat("_Gloss", 1f);
            tread.SetFloat("_Relief", 0.45f);
            tread.SetFloat("_Calm", 2f);
            under = Shine(t => t.Accent * 0.3f);
            lamp = Shine(t => Color.Lerp(t.Accent, Color.white, 0.25f) * 1.3f);
            behind = Shine(t => Color.Lerp(Color.Lerp(t.Rock, new Color(1f, 0.7f, 0.35f), 0.4f), Color.white, 0.1f) * 0.85f);
            cool = Shine(t => t.Accent * 0.75f);
            tones = Tones(8, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.4f), Color.Lerp(t.Rock, Color.white, 0.12f), u * (0.3f + 0.55f * u)));
            core = Tones(4, (t, u) => Color.Lerp(Color.Lerp(t.Fog, t.Accent, 0.6f), Color.Lerp(t.Accent, Color.white, 0.5f) * 1.3f, u));
        }

        // ---------------------------------------------------------------- a punched plate

        /// <summary>
        /// A plate of square cells from a corner, u and v along its edges and n out of its face. kind says what each cell is: 0
        /// whole, 1 a round hole, 2 a slot. Holes are cut right through, and their edges are seen.
        /// </summary>
        static void Punch(Sculpt face, Sculpt edge, Vector3 o, Vector3 u, Vector3 v, Vector3 n, int cols, int rows, float cell, float thick, System.Func<int, int, int> kind)
        {
            const int round = 12;
            Vector3 deep = -n * thick;
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                {
                    Vector3 c = o + u * ((i + 0.5f) * cell) + v * ((j + 0.5f) * cell);
                    int k = kind(i, j);
                    float h = cell * 0.5f;
                    if (k == 0)
                    {
                        face.Face(c - u * h - v * h, c + u * h - v * h, c + u * h + v * h, c - u * h + v * h, n);
                        continue;
                    }
                    float a = k == 1 ? 0.33f * cell : 0.42f * cell, b = k == 1 ? 0.33f * cell : 0.17f * cell;
                    for (int s = 0; s < round; s++)
                    {
                        Vector3 In(int m) { float t = (m + 0.5f) * Tunnel.TwoPi / round; return c + u * (Mathf.Cos(t) * a) + v * (Mathf.Sin(t) * b); }
                        Vector3 Out(int m) { float t = (m + 0.5f) * Tunnel.TwoPi / round, x = Mathf.Cos(t), y = Mathf.Sin(t), f = h / Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); return c + u * (x * f) + v * (y * f); }
                        Vector3 p = In(s), q = In(s + 1), r = Out(s + 1), w = Out(s);
                        // Where the outline of the cell turns a corner between two rays, fill the corner in.
                        float mid = (s + 1f) * Tunnel.TwoPi / round;
                        face.Face(p, q, r, w, n);
                        if (Mathf.Abs(Mathf.Abs(Vector3.Dot(r - w, u)) * Mathf.Abs(Vector3.Dot(r - w, v))) > 0.01f)
                        {
                            Vector3 corner = c + u * (h * Mathf.Sign(Mathf.Cos(mid))) + v * (h * Mathf.Sign(Mathf.Sin(mid)));
                            face.Face(w, r, corner, corner, n);
                        }
                        edge.Face(p, q, q + deep, p + deep, c - (p + q) * 0.5f);
                    }
                }
        }

        /// <summary>A pattern that means something to somebody: runs, repeats and gaps, never a scatter.</summary>
        static int Code(int i, int j, int seed)
        {
            if (j % 6 == 5) return 0;                               // the gap between words
            int word = j / 6, bit = j % 6, order = (int)(63f * Hash(word * 5 + i / 2, seed));
            return (order >> bit & 1) == 0 ? 0 : (word + seed) % 3 == 0 ? 2 : 1;
        }

        sealed class Leaf { public Transform T; public float Seed; public int Way; }
        readonly List<Leaf> leaves = new List<Leaf>();
        const float Cell = 2.3f, Beat = 3.2f;

        /// <summary>A plate of the right-hand ranks, face to the lane, hung from two rollers and steadied in a slot below.</summary>
        Made Plate(int seed, float tall)
        {
            var c = new Cast();
            int rows = Mathf.RoundToInt(tall / Cell);
            const int cols = 7;
            const float half = cols * Cell * 0.5f;
            Punch(c[seed % 3 == 1 ? worn : bronze], c[inside], new Vector3(0f, Floor + 2f, -half), Vector3.forward, Vector3.up, Vector3.left, cols, rows, Cell, 0.5f, (i, j) => j == 0 || j == rows - 1 ? 0 : Code(i, j, seed));
            float top = Floor + 2f + rows * Cell;
            c[steel].Box(new Vector3(0.25f, top + 0.3f, 0f), new Vector3(0.9f, 0.7f, half * 2f)).Box(new Vector3(0.25f, Floor + 1.8f, 0f), new Vector3(0.9f, 0.6f, half * 2f));
            for (int e = -1; e <= 1; e += 2)
            {
                c[steel].Box(new Vector3(0.25f, (top + Floor + 2f) * 0.5f, e * half), new Vector3(0.8f, top - Floor - 2f, 0.36f));
                c[dark].Beam(new Vector3(0.25f, top + 0.4f, e * half * 0.6f), new Vector3(0.25f, top + 2.2f, e * half * 0.6f), 0.5f).Tube(new[] { new Vector3(-0.2f, top + 2.6f, e * half * 0.6f), new Vector3(0.7f, top + 2.6f, e * half * 0.6f) }, new[] { 0.8f, 0.8f }, 10);
            }
            return c.Done("order plate");
        }

        async void Stacks()
        {
            Made[] near = { Plate(1, 32f), Plate(2, 32f), Plate(3, 32f), Plate(4, 32f) }, back = { Plate(5, 40f), Plate(6, 40f), Plate(7, 40f) };
            const int bays = 12;
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < bays; i++)
                {
                    float yaw = s > 0 ? 0f : 180f, z = (i + 0.5f) * Span / bays;
                    Hung(near[(i + (s > 0 ? 0 : 2)) % 4], s * 17.8f, z, yaw, 0.1f * i, 1);
                    Hung(back[(i + (s > 0 ? 1 : 0)) % 3], s * 24.5f, z + 5f, yaw, 0.1f * i + 0.35f, -1);
                    Hung(back[(i + 2) % 3], s * 32f, z + 2f, yaw, 0.1f * i + 0.7f, 1);
                }
            // What the light comes from: long lamps behind the last rank, some of them out.
            var bank = new Cast();
            await Slices.Breath;
            for (int k = 0; k < 6; k++) if (k != 4) bank[k % 3 == 0 ? cool : behind].Box(new Vector3(41f, 2f, -7.6f + k * 3f), new Vector3(0.3f, 44f, 1.3f));
            bank[dark].Box(new Vector3(42f, 2f, 0f), new Vector3(0.8f, 48f, 18.4f));
            await Slices.Breath;
            Made lamps = bank.Done("lamp bank");
            await Slices.Breath;
            for (int i = 0; i < bays; i++) for (int s = -1; s <= 1; s += 2) Stand(lamps, new Vector3(0f, 0f, (i + 0.5f) * Span / bays), s > 0 ? 0f : 180f);
            Hall(true);
        }

        void Hung(Made m, float x, float z, float yaw, float seed, int way)
        {
            Item it = Stand(new Made { Name = m.Name }, new Vector3(x, 0f, z), yaw);
            Transform t = Joint(it.T, Vector3.zero);
            Raised(m, t);
            leaves.Add(new Leaf { T = t, Seed = seed, Way = way });
        }

        void Shift(float dt, float speed)
        {
            // Each rank moves on by one hole, holds, and moves on: along for four beats, and back.
            foreach (Leaf l in leaves)
            {
                float at = Clock / Beat + l.Seed;
                int k = (int)at;
                float u = Ease(0f, 0.2f, at - k);
                float Where(int n) { n = (n % 4 + 4) % 4; return n == 3 ? 1f : n; }
                l.T.localPosition = new Vector3(0f, 0f, l.Way * Cell * 0.5f * (Mathf.Lerp(Where(k), Where(k + 1), u) - 1f));
            }
            Turn(disc, 5.2f);
            Lit(shine, Shown.Accent, 0.3f);
        }

        /// <summary>The hall the plates hang in: a floor with their slots in it, crane rails overhead, and a roof of deep coffers.</summary>
        void Hall(bool slots)
        {
            Loft("Hall Floor", Span / 4f, 4, r => slots
                ? new[] { new Vector2(-44f, Floor), new Vector2(-16.4f, Floor), new Vector2(-16.2f, Floor + 0.5f), new Vector2(-9f, Floor + 0.5f), new Vector2(-8.7f, Floor - 1.8f), new Vector2(8.7f, Floor - 1.8f), new Vector2(9f, Floor + 0.5f), new Vector2(16.2f, Floor + 0.5f), new Vector2(16.4f, Floor), new Vector2(44f, Floor) }
                : new[] { new Vector2(-46f, Floor), new Vector2(-15f, Floor), new Vector2(-14.5f, Floor - 2.6f), new Vector2(14.5f, Floor - 2.6f), new Vector2(15f, Floor), new Vector2(46f, Floor) },
                new[] { dark, worn, under }, (r, e) => slots ? (e == 4 ? 2 : e % 2 == 0 ? 0 : 1) : e == 2 ? 2 : 0, 1f);
            Deck(slots ? 8.7f : 14.5f, slots ? Floor : Floor - 0.8f);
            Loft("Hall Roof", Span / 16f, 4, r =>
            {
                float d = r < 1 ? 2.6f : 0f;
                return new[] { new Vector2(44f, Floor), new Vector2(44f, 27f - d), new Vector2(16f, 30f - d), new Vector2(-16f, 30f - d), new Vector2(-44f, 27f - d), new Vector2(-44f, Floor) };
            }, new[] { dark, worn }, (r, e) => e == 0 || e == 4 ? 0 : r == 0 ? 1 : 0, 1f);
            Transform rails = Node("Crane Rails", Vector3.zero);
            const float period = Span / 20f;
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (float x in new[] { 18f, 24.7f, 32.2f }) Block(rails, steel, new Vector3(s * x, 24.4f, period * 0.5f), new Vector3(1.6f, 0.5f, period));
                Block(rails, dark, new Vector3(s * 25f, 25.6f, period * 0.5f), new Vector3(18f, 1.6f, 0.8f));
                Block(rails, lamp, new Vector3(s * 14.7f, Floor + 0.66f, period * 0.5f), new Vector3(0.16f, 0.08f, period * 0.7f));
            }
            Strew(rails, period);
        }

        /// <summary>
        /// The floor down the middle: plates laid over a lit undercroft, pierced along both sides, with the rails of the plate
        /// carriage let into them, a slotted rack between, and ribs where one plate is bolted to the next.
        /// </summary>
        void Deck(float half, float y)
        {
            const float period = Span / 20f, cell = period / 5f;
            var made = new Made[3];
            for (int kind = 0; kind < made.Length; kind++)
            {
                var c = new Cast();
                int cols = Mathf.FloorToInt((half - 4.6f) / cell);
                float outer = half - 0.5f, inner = outer - cols * cell;
                for (int s = -1; s <= 1; s += 2)
                {
                    int seed = 110 + kind * 2 + s;
                    Punch(c[tread], c[inside], new Vector3(s > 0 ? inner : -outer, y, -period * 0.5f), Vector3.right, Vector3.forward, Vector3.up, cols, 5, cell, 0.5f, (i, j) => j == 4 ? 0 : Code(j, i, seed));
                    c[steel].Box(new Vector3(s * (half - 0.25f), y + 0.02f, 0f), new Vector3(0.5f, 0.3f, period));
                    // A rail in its groove, worn bright on top.
                    c[tread].Box(new Vector3(s * (inner - 0.45f), y - 0.25f, 0f), new Vector3(0.9f, 0.5f, period)).Box(new Vector3(s * (inner + 0.9f) * 0.5f - s * 0.6f, y - 0.3f, 0f), new Vector3(Mathf.Max(0.4f, inner - 2.6f), 0.5f, period));
                    c[steel].Box(new Vector3(s * (inner - 1.15f), y - 0.1f, 0f), new Vector3(0.34f, 0.56f, period));
                }
                for (int i = 0; i < 6; i++) c[bronze].Box(new Vector3(0f, y - 0.3f, period * ((i + 0.5f) / 6f - 0.5f)), new Vector3(1.6f, 0.5f, period / 9f));
                c[steel].Box(new Vector3(0f, y + 0.04f, period * 0.5f), new Vector3(half * 2f - 1f, 0.16f, 0.5f));
                for (int i = 0; i < 9; i++) c[dark].Box(new Vector3((i - 4f) * half * 0.22f, y + 0.16f, period * 0.5f), new Vector3(0.3f, 0.12f, 0.3f));
                made[kind] = c.Done("deck plate");
            }
            for (int i = 0; i < 20; i++) Stand(made[Mathf.Min(2, (int)(3f * Hash(i, 116)))], new Vector3(0f, 0f, (i + 0.5f) * period));
            for (int i = 0; i < 20; i++)
                // The lamps along the edge, long in the polish.
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * half * 0.62f, y + 0.3f, i / 2 * Span / 10f), new Vector3(90f, 0f, 0f), new Vector2(half * 0.55f, 17f), 0.13f, t => t.Accent);
        }

        void StacksAir()
        {
            // Bars of light standing out through the holes.
            for (int i = 0; i < 20; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 14.5f, -10f + 22f * Hash(i, 10), i * Span / 20f), new Vector3(0f, 0f, (i % 2 * 2 - 1) * (8f + 14f * Hash(i, 11))), new Vector2(17f, 2.6f), 0.13f, t => Color.Lerp(t.Rock, t.Accent, 0.4f));
        }

        // ---- the disc

        Transform disc;
        MeshRenderer shine;

        /// <summary>On by a tooth, and hold.</summary>
        void Turn(Transform t, float degrees)
        {
            if (t == null) return;
            float at = Clock / Beat;
            t.localRotation = Quaternion.Euler(0f, 0f, -degrees * ((int)at + Ease(0f, 0.24f, at - (int)at)));
        }

        /// <summary>The Great Disc: ring on ring of slots with the light behind, turning a tooth at a time past its reading arm.</summary>
        Transform GreatDisc()
        {
            Transform end = Node("The Great Disc", Vector3.zero);
            const float r = 25f;
            const int around = 72, rings = 13;
            var sun = new Vector3(-0.4f, 0.6f, -0.7f);
            for (int i = 0; i < 3; i++) Relief(end, MeshKit.Arc(r * i / 3f, r * (i + 1) / 3f, 0f, Tunnel.TwoPi, 48, 0.1f), new[] { core[3 - i] }, Vector3.back);
            foreach (Transform t in end) t.localPosition = new Vector3(0f, 0f, 4f);
            disc = Joint(end, Vector3.zero);
            var kits = new MeshKit[tones.Length];
            var lips = new Sculpt();
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < around; k++)
                {
                    // Runs of slots, as long as whatever was being said.
                    bool open = i > 2 && i < rings - 1 && i % 5 != 4 && Hash(k / 3, i + 20) > 0.5f && k % 3 != 2;
                    if (open) continue;
                    float r0 = r * (i + 0.5f) / rings, r1 = r * (i + 1.5f) / rings, a = k * Tunnel.TwoPi / around, b = (k + 1) * Tunnel.TwoPi / around;
                    float lit = 0.3f + 0.24f * Mathf.Cos((a + b) - 2f) + 0.08f * (i % 2);     // the sheen that lies across a spun surface
                    int m = Mathf.Clamp((int)(lit * tones.Length), 0, tones.Length - 1);
                    Vector3 P(float t, float f) => new Vector3(Mathf.Cos(t) * f, Mathf.Sin(t) * f, 0f);
                    (kits[m] ??= new MeshKit()).Quad(P(a, r0), P(b, r0), P(b, r1), P(a, r1), Vector3.back);
                }
            for (int i = 0; i < kits.Length; i++) if (kits[i] != null) MeshKit.Child(disc, "Disc", kits[i].Build("disc"), tones[i], Vector3.zero, Vector3.zero);
            for (int k = 0; k < around; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / around; lips.Box(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (r * 1.06f), new Vector3(1.7f, 1f, 1.6f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            lips.Lathe(new[] { new Vector2(r * 0.985f, -0.8f), new Vector2(r * 1.04f, -0.8f), new Vector2(r * 1.04f, 0.8f), new Vector2(r * 0.985f, 0.8f) }, 60, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            Relief(disc, lips.Done("disc teeth"), tones, sun, 0.12f);
            var frame = new Sculpt();
            // The arm that reads it, its needles down one radius; the bearing; the piers it hangs between.
            frame.Box(new Vector3(0f, 16f, -3.4f), new Vector3(3.4f, 34f, 2.2f)).Box(new Vector3(0f, 0f, -3f), new Vector3(8f, 8f, 3f), Quaternion.Euler(0f, 0f, 45f));
            frame.Lathe(new[] { new Vector2(0f, 2.6f), new Vector2(2.4f, 2.2f), new Vector2(3.4f, 0.8f), new Vector2(3.4f, -1f) }, 20, new Vector3(0f, 0f, -4f), Quaternion.Euler(-90f, 0f, 0f));
            for (int i = 0; i < 11; i++) for (int s = -1; s <= 1; s += 2) frame.Beam(new Vector3(s * 1.4f, 5f + i * 1.9f, -4f), new Vector3(s * 3.4f, 4.6f + i * 1.9f, -0.6f), 0.36f);
            for (int s = -1; s <= 1; s += 2)
            {
                frame.Box(new Vector3(s * 33f, 3f, 1f), new Vector3(9f, 60f, 7f)).Box(new Vector3(s * 28.6f, 3f, -1.6f), new Vector3(1.2f, 60f, 2f)).Box(new Vector3(s * 58f, 3f, 6f), new Vector3(42f, 60f, 3f));
                for (int i = 0; i < 8; i++) frame.Box(new Vector3(s * 33f, -18f + i * 6f, -3f), new Vector3(9.8f, 0.9f, 1.6f));
            }
            frame.Box(new Vector3(0f, 31f, 0f), new Vector3(74f, 5f, 6f)).Box(new Vector3(0f, -27f, 0f), new Vector3(74f, 8f, 6f));
            Relief(end, frame.Done("disc frame"), tones, sun, 0.24f);
            shine = Flare(end, new Vector3(0f, 0f, -8f), new Vector3(66f, 66f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the readers

        readonly List<KeyValuePair<Transform, float>> drums = new List<KeyValuePair<Transform, float>>();

        /// <summary>A drum on its axle, along the lane: courses of pins, bands between them, dished ends with spokes.</summary>
        Made Drum(float r, float half, int seed)
        {
            var c = new Cast();
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            c[bronze].Lathe(new[] { new Vector2(r, -half), new Vector2(r, half) }, 36, Vector3.zero, q);
            for (int e = -1; e <= 1; e += 2)
            {
                c[steel].Lathe(new[] { new Vector2(r * 0.9f, e * (half - 0.2f)), new Vector2(r + 0.4f, e * (half - 0.2f)), new Vector2(r + 0.4f, e * (half + 0.5f)), new Vector2(r * 0.9f, e * (half + 0.5f)) }, 36, Vector3.zero, q);
                for (int k = 0; k < 6; k++) { float a = k * Tunnel.TwoPi / 6f; c[dark].Beam(new Vector3(0f, 0f, e * half), new Vector3(Mathf.Cos(a) * r * 0.92f, Mathf.Sin(a) * r * 0.92f, e * half), 0.7f); }
                c[steel].Tube(new[] { new Vector3(0f, 0f, e * (half - 0.5f)), new Vector3(0f, 0f, e * (half + 1.6f)) }, new[] { 1.1f, 0.8f }, 12);
            }
            const int around = 30;
            int courses = (int)(half * 2f / 0.9f);
            for (int i = 1; i < courses; i++)
            {
                float z = -half + i * 0.9f;
                if (i % 6 == 0) { c[steel].Lathe(new[] { new Vector2(r, -0.12f), new Vector2(r + 0.12f, 0f), new Vector2(r, 0.12f) }, 30, new Vector3(0f, 0f, z), q); continue; }
                for (int k = 0; k < around; k++)
                {
                    if (Hash(k / 2 + i / 6 * 40, i + seed * 17) < 0.72f) continue;
                    float a = k * Tunnel.TwoPi / around;
                    c[inside].Box(new Vector3(Mathf.Cos(a) * (r + 0.2f), Mathf.Sin(a) * (r + 0.2f), z), new Vector3(0.8f, 0.28f, 0.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
            }
            return c.Done("pin drum", bronze);
        }

        /// <summary>What a pair of the right-hand drums runs in: pedestals, the comb with its hundred tongues, and the bar that damps them.</summary>
        Made Bed(float half)
        {
            var c = new Cast();
            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * (half + 0.9f);
                c[dark].Box(new Vector3(22.6f, Floor + 3.6f, z), new Vector3(5f, 7.4f, 1.2f)).Box(new Vector3(22.6f, Floor + 0.6f, z), new Vector3(7.4f, 1.2f, 2f)).Box(new Vector3(29.6f, -2f, z), new Vector3(1.6f, 36f, 1.2f));
                c[steel].Lathe(new[] { new Vector2(0.8f, -0.8f), new Vector2(1.7f, -0.8f), new Vector2(1.7f, 0.8f), new Vector2(0.8f, 0.8f) }, 14, new Vector3(22.6f, -7f, z), Quaternion.Euler(90f, 0f, 0f)).Beam(new Vector3(29.6f, 11.5f, z), new Vector3(25.4f, 11.5f, z), 1.3f).Beam(new Vector3(29.6f, 5f, z), new Vector3(25.4f, 11.5f, z), 0.7f);
            }
            c[dark].Box(new Vector3(29.4f, 2.4f, 0f), new Vector3(1.4f, 1.6f, half * 2f)).Box(new Vector3(29.4f, 3.4f, 0f), new Vector3(2.2f, 0.4f, half * 2f));
            int n = (int)(half * 2f / 0.72f);
            for (int i = 0; i < n; i++)
            {
                // The longer the tongue, the lower the word it stands for.
                float z = -half + (i + 0.5f) * 0.72f, reach = 0.16f * (i % 12);
                c[steel].Beam(new Vector3(29f, 2.6f, z), new Vector3(24.6f - reach * 0.3f, -0.4f, z), 0.3f);
                if (i % 4 == 0) c[lamp].Box(new Vector3(28.6f, 3.7f, z), new Vector3(0.3f, 0.2f, 0.3f));
            }
            return c.Done("comb");
        }

        async void Readers()
        {
            const int bays = 9;
            const float half = Span / bays * 0.5f - 1.8f;
            Made[] low = { Drum(5.4f, half, 1), Drum(5.4f, half, 2), Drum(5.4f, half, 3) }, high = { Drum(4.2f, half, 4), Drum(4.2f, half, 5) };
            Made bed = Bed(half);
            await Slices.Breath;
            for (int i = 0; i < bays; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = (i + 0.5f) * Span / bays, yaw = s > 0 ? 0f : 180f;
                    Stand(bed, new Vector3(0f, 0f, z), yaw);
                    Rolled(low[(i + (s > 0 ? 0 : 1)) % 3], new Vector3(s * 22.6f, -7f, z), s);
                    Rolled(high[(i + (s > 0 ? 1 : 0)) % 2], new Vector3(s * 25.4f, 11.5f, z), -s * 1.5f);
                }
            // Finished sheets going over on their chains.
            var sheet = new Cast();
            Punch(sheet[bronze], sheet[inside], new Vector3(-8f, 21.6f, -7f), Vector3.right, Vector3.forward, Vector3.down, 8, 7, 2f, 0.3f, (i, j) => Code(i, j + (j > 2 ? 1 : 0), 31));
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) { sheet[steel].Box(new Vector3(s * 8.2f, 21.8f, 0f), new Vector3(0.5f, 0.7f, 14.4f)); for (int e = -1; e <= 1; e += 2) sheet[dark].Beam(new Vector3(s * 8.2f, 21.8f, e * 5f), new Vector3(s * 8.2f, 27.4f, e * 5f), 0.24f); }
            await Slices.Breath;
            Made over = sheet.Done("sheet on its chains");
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Aim(Stream(Raised(over), new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 7f), default, 0.86f));
            Hall(false);
        }

        void Rolled(Made m, Vector3 at, float way)
        {
            Item it = Stand(new Made { Name = m.Name }, at);
            Transform t = Joint(it.T, Vector3.zero);
            Raised(m, t);
            drums.Add(new KeyValuePair<Transform, float>(t, way));
        }

        void Advance(float dt, float speed)
        {
            // One pin on every beat, all of them together.
            float at = Clock / (Beat * 0.4f), on = (int)at + Ease(0f, 0.35f, at - (int)at);
            foreach (var kv in drums) kv.Key.localRotation = Quaternion.Euler(0f, 0f, 12f * on * kv.Value);
            float beat = 1f - Ease(0f, 0.7f, at - (int)at);
            Lit(line, Shown.Accent, 0.26f + 0.3f * beat);
        }
        MeshRenderer line;

        async void ReadersAir()
        {
            for (int i = 0; i < 18; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 26f, 3.6f, i * Span / 18f), default, new Vector2(17f, 7f), 0.2f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 10; i++)
                Wisp(true, i, new Vector3((i % 2 * 2 - 1) * 9f, 15.5f, i * Span / 10f), new Vector3(0f, 0f, i % 2 == 0 ? 14f : -14f), new Vector2(4f, 26f), 0.08f, t => Color.Lerp(t.Rock, Color.white, 0.2f));
        }

        /// <summary>The Reading Head: two jaws of needles as wide as the hall, a hand's breadth apart, and one sheet between them with the light coming through it.</summary>
        Transform ReadingHead()
        {
            Transform end = Node("The Reading Head", Vector3.zero);
            var sun = new Vector3(-0.3f, 0.7f, -0.6f);
            var glow = new MeshKit[core.Length];
            for (int i = 0; i < 60; i++)
                for (int j = 0; j < 5; j++)
                {
                    float x = -30f + i, y = -5f + j * 2f;
                    if (Code(i, j, 41) == 0) continue;
                    int m = Mathf.Clamp((int)(4f * Mathf.Exp(-x * x / 260f) + 0.6f), 0, 3);
                    (glow[m] ??= new MeshKit()).Quad(new Vector3(x + 0.16f, y + 0.4f, -1f), new Vector3(x + 0.84f, y + 0.4f, -1f), new Vector3(x + 0.84f, y + 1.6f, -1f), new Vector3(x + 0.16f, y + 1.6f, -1f), Vector3.back);
                }
            for (int i = 0; i < glow.Length; i++) if (glow[i] != null) MeshKit.Child(end, "Order", glow[i].Build("order"), core[i], Vector3.zero, Vector3.zero);
            var iron = new Sculpt();
            iron.Box(new Vector3(0f, 0f, 0f), new Vector3(62f, 11.4f, 0.6f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 30; i++)
                {
                    float x = -29f + i * 2f, up = 1.4f * (Hash(i, s + 42) > 0.5f ? 1f : 0f);
                    iron.Tube(new[] { new Vector3(x, s * (15f + up), -2.4f), new Vector3(x, s * (8f + up), -2.4f), new Vector3(x, s * (5.8f + up), -2.4f) }, new[] { 0.62f, 0.5f, 0.1f }, 8);
                }
                // The jaw they are set in, stepped back course on course.
                for (int k = 0; k < 4; k++) iron.Box(new Vector3(0f, s * (16.6f + k * 4f), -1f + k * 0.8f), new Vector3(64f + 6f * k, 3.8f, 7f - k));
                for (int i = 0; i < 9; i++) iron.Box(new Vector3(-28f + i * 7f, s * 19f, -4.6f), new Vector3(1.8f, 9f, 1.6f));
                iron.Box(new Vector3(s * 39f, 0f, 1f), new Vector3(12f, 62f, 8f)).Tube(new[] { new Vector3(s * 34.6f, -30f, -4f), new Vector3(s * 34.6f, 30f, -4f) }, new[] { 1.7f, 1.7f }, 12);
                iron.Box(new Vector3(s * 64f, 0f, 5f), new Vector3(40f, 62f, 3f));
            }
            Relief(end, iron.Done("reading head"), tones, sun, 0.2f);
            line = Flare(end, new Vector3(0f, 0f, -6f), new Vector3(96f, 30f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the field

        /// <summary>One great sheet lying flat, its holes lit from beneath, on the sheets that were there before it.</summary>
        Made Sheet(int seed)
        {
            var c = new Cast();
            const float cell = 3.6f;
            const int cols = 24, rows = 5;
            Punch(c[seed % 2 == 0 ? tread : worn], c[inside], new Vector3(-cols * cell * 0.5f, Floor, -rows * cell * 0.5f), Vector3.right, Vector3.forward, Vector3.up, cols, rows, cell, 0.9f, (i, j) => j == rows - 1 ? 0 : Code(i, j + seed, seed + 50));
            c[steel].Box(new Vector3(0f, Floor - 0.5f, -rows * cell * 0.5f - 0.06f), new Vector3(cols * cell, 0.9f, 0.12f));
            // Straps over it, bolted down, and the two rails it was run in on.
            for (int s = -1; s <= 1; s += 2)
            {
                c[steel].Box(new Vector3(s * 7.2f, Floor + 0.14f, 0f), new Vector3(0.5f, 0.3f, rows * cell)).Box(new Vector3(s * 25.2f, Floor + 0.1f, 0f), new Vector3(1.1f, 0.2f, rows * cell));
                for (int i = 0; i < 6; i++) c[dark].Box(new Vector3(s * 25.2f, Floor + 0.26f, (i - 2.5f) * 2.9f), new Vector3(0.5f, 0.16f, 0.5f));
            }
            for (int i = 0; i < 7; i++) c[dark].Box(new Vector3((i - 3f) * 10.8f, Floor + 0.12f, rows * cell * 0.5f - 1.8f), new Vector3(6f, 0.24f, 1.2f));
            c[under].Box(new Vector3(0f, Floor - 4f, 0f), new Vector3(cols * cell, 0.1f, rows * cell - 0.6f));
            return c.Done("laid sheet");
        }

        /// <summary>A stack of done-with plates on the right: slabs with their corners not quite over each other, and one leaning up against it.</summary>
        Made Pile(int seed)
        {
            var c = new Cast();
            float y = Floor + 0.6f;
            int n = 7 + seed * 3;
            for (int i = 0; i < n; i++)
            {
                float thick = 0.7f + 0.5f * Hash(i, seed + 60);
                c[i % 3 == 0 ? worn : i % 3 == 1 ? bronze : dark].Box(new Vector3(1.4f * (Hash(i, seed + 61) - 0.5f), y + thick * 0.5f, 1.4f * (Hash(i, seed + 62) - 0.5f)), new Vector3(15f, thick - 0.12f, 15f), Quaternion.Euler(0f, 5f * (Hash(i, seed + 63) - 0.5f), 0f));
                if (i % 2 == 0) for (int k = 0; k < 5; k++) c[dark].Box(new Vector3(-7.7f, y + thick * 0.5f, -5.6f + 2.8f * k), new Vector3(0.3f, thick * 0.5f, 1f));
                y += thick;
            }
            Quaternion lean = Quaternion.Euler(0f, 0f, 14f);
            Vector3 up = lean * Vector3.up, foot = new Vector3(-10f, Floor, -6.9f);
            Punch(c[bronze], c[inside], foot, Vector3.forward, up, lean * Vector3.left, 6, 7 + seed, Cell, 0.5f, (i, j) => Code(i, j, seed + 64));
            return c.Done("plate pile");
        }

        async void Field()
        {
            const int bays = 12;
            Made[] sheets = { Sheet(0), Sheet(1), Sheet(2), Sheet(3) }, piles = { Pile(0), Pile(1), Pile(2) };
            await Slices.Breath;
            for (int i = 0; i < bays; i++) Stand(sheets[i % 4], new Vector3(0f, i % 2 * 0.12f, (i + 0.5f) * Span / bays));
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) Loft("Field Floor", Span / 4f, 2, r => new[] { new Vector2(s * 42f, Floor - 0.2f), new Vector2(s * 125f, Floor - 0.2f) }, new[] { dark }, (r, e) => 0, 1f);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 7; i++)
                    {
                        if (row == 0 && Hash(i, s + 70) < 0.3f) continue;
                        Stand(piles[Mathf.Min(2, row + (Hash(i, row + 71) > 0.6f ? 1 : 0))], new Vector3(s * (31f + row * 22f), 0f, (i + 0.5f * (row % 2) + 0.4f * Hash(i, row + 72)) * Span / 7f), s > 0 ? 0f : 180f);
                    }
            // The dark over it: a roof you only know by its girders and the plates still hanging.
            var over = new Cast();
            Lattice(over[dark], over[dark], new Vector3(-70f, 31f, 0f), new Vector3(70f, 31f, 0f), 4.4f, 4.4f, 4, 18, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float x = s * 27f;
                Punch(over[worn], over[inside], new Vector3(x - 6.9f, 11f, 0f), Vector3.right, Vector3.up, Vector3.back, 6, 7, Cell, 0.4f, (i, j) => Code(i, j, 80 + s));
                for (int e = -1; e <= 1; e += 2) over[steel].Beam(new Vector3(x + e * 5f, 27f, 0f), new Vector3(x + e * 5f, 30f, 0f), 0.3f);
            }
            await Slices.Breath;
            Made girder = over.Done("roof girder");
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Stand(girder, new Vector3(0f, 0f, (i + 0.2f) * Span / 6f));
        }

        async void FieldAir()
        {
            for (int i = 0; i < 12; i++)
                Wisp(true, i, new Vector3(-9f + 18f * Hash(i, 93), Floor + 0.4f, i * Span / 12f), new Vector3(90f, 0f, 0f), new Vector2(12f, 20f), 0.11f, t => Color.Lerp(t.Rock, t.Accent, 0.6f));
            // Light standing up out of the floor.
            await Slices.Breath;
            for (int i = 0; i < 26; i++)
                Wisp(true, i, new Vector3(-34f + 68f * Hash(i, 90), Floor + 9f, i * Span / 26f), default, new Vector2(3f + 2.4f * Hash(i, 91), 27f), 0.15f, t => t.Accent);
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-26f + 52f * Hash(i, 92), Floor + 1.6f, i * Span / 12f), default, new Vector2(18f, 2.4f), 0.2f, t => Color.Lerp(t.Fog, t.Accent, 0.12f));
        }

        MeshRenderer torch;
        readonly MeshRenderer[] shafts = new MeshRenderer[7];
        void Burn(float dt, float speed)
        {
            Lit(torch, Shown.Accent, 0.13f);
            for (int i = 0; i < shafts.Length; i++) Lit(shafts[i], Color.Lerp(Shown.Accent, Color.white, 0.15f), 0.16f + 0.03f * Mathf.Sin(Clock * 0.7f + i * 1.9f));
        }

        /// <summary>The Cut Plate: a sheet as tall as the hall stood on its edge, its orders filled in, and one ragged opening burnt through it by hand.</summary>
        Transform CutPlate()
        {
            Transform end = Node("The Cut Plate", Vector3.zero);
            var sun = new Vector3(0.5f, 0.6f, -0.6f);
            const int around = 40;
            // Nobody's hand is steady with a ship's torch: long pulls, stops, and a notch where it was begun again.
            float Cut(int k) { float a = k % around * Tunnel.TwoPi / around; return 9.5f + 2.4f * Mathf.Sin(a * 2f + 0.8f) + 1.1f * Mathf.Sin(a * 3f + 2f) + 1.1f * Hash(k % around / 2, 95) + (k % around == 7 ? 2.6f : 0f); }
            Vector3 P(int k, float f, float z) { float a = k * Tunnel.TwoPi / around; return new Vector3(Mathf.Cos(a) * f * 0.86f, 3f + Mathf.Sin(a) * f * 1.25f, z); }
            Vector3 Square(int k) { float a = k * Tunnel.TwoPi / around, x = Mathf.Cos(a), y = Mathf.Sin(a), f = Mathf.Min(23f / Mathf.Max(0.02f, Mathf.Abs(x)), 31f / Mathf.Max(0.02f, Mathf.Abs(y))); return new Vector3(x * f, 3f + y * f, 0f); }
            var face = new MeshKit[tones.Length];
            var lip = new MeshKit();
            var hot = new MeshKit();
            for (int k = 0; k < around; k++)
            {
                // The face of the plate in panels, the light of the opening spilling out over it and dying away.
                for (int j = 0; j < 7; j++)
                {
                    float a = Mathf.Pow(j / 7f, 1.3f), b = Mathf.Pow((j + 1f) / 7f, 1.3f);
                    int m = Mathf.Clamp((int)(tones.Length * (0.3f + 0.42f * Mathf.Exp(-3.2f * a) + 0.07f * (Hash(k / 4, j / 2 + 98) - 0.5f))), 0, tones.Length - 1);
                    Vector3 In(int n, float u) => Vector3.Lerp(P(n, Cut(n) + 0.5f, 0f), Square(n), u);
                    (face[m] ??= new MeshKit()).Quad(In(k, a), In(k + 1, a), In(k + 1, b), In(k, b), Vector3.back);
                }
                lip.Quad(P(k, Cut(k), -0.5f), P(k + 1, Cut(k + 1), -0.5f), P(k + 1, Cut(k + 1) + 0.7f, 0f), P(k, Cut(k) + 0.7f, 0f), Vector3.back);
                hot.Quad(P(k, Cut(k), -0.5f), P(k + 1, Cut(k + 1), -0.5f), P(k + 1, Cut(k + 1), 3f), P(k, Cut(k), 3f), P(k, 0f, 0f) - P(k, 5f, 0f));
            }
            for (int i = 0; i < face.Length; i++) if (face[i] != null) MeshKit.Child(end, "Face", face[i].Build("cut plate"), tones[i], Vector3.zero, Vector3.zero);
            Relief(end, lip.Build("cut lip"), new[] { core[1] }, Vector3.back);
            Relief(end, hot.Build("cut edge"), new[] { core[1] }, Vector3.back);
            // Through it, the next plate and the next, every one of them cut too, and a lamp a long way behind the last.
            for (int j = 0; j < 5; j++)
            {
                float a = 1.3f * Mathf.Pow(0.7f, j), b = 1.12f * Mathf.Pow(0.7f, j + 1), z = 4f + 1.5f * j;
                var plate = new MeshKit();
                var rim = new MeshKit();
                for (int k = 0; k < around; k++)
                {
                    // Not one of them by the same hand twice.
                    float C(int n, int l, float f) => l == 0 ? Cut(n) * f : Cut(n) * f * (0.9f + 0.2f * Hash(n % around / 3, 120 + l));
                    plate.Quad(P(k, C(k, j, a), z), P(k + 1, C(k + 1, j, a), z), P(k + 1, C(k + 1, j + 1, b), z), P(k, C(k, j + 1, b), z), Vector3.back);
                    rim.Quad(P(k, C(k, j + 1, b) * 1.05f, z - 0.1f), P(k + 1, C(k + 1, j + 1, b) * 1.05f, z - 0.1f), P(k + 1, C(k + 1, j + 1, b), z - 0.1f), P(k, C(k, j + 1, b), z - 0.1f), Vector3.back);
                }
                MeshKit.Child(end, "Next Plate", plate.Build("next plate"), tones[Mathf.Min(tones.Length - 1, 1 + j)], Vector3.zero, Vector3.zero);
                MeshKit.Child(end, "Next Edge", rim.Build("next edge"), core[Mathf.Min(2, j / 2)], Vector3.zero, Vector3.zero);
            }
            for (int i = 0; i < 2; i++) Part(end, "Light", MeshKit.Prism(30, 1f, 0.02f), core[1 + i], new Vector3(0f, 3f, 13f - i * 0.5f), Vector3.zero, new Vector3(3.6f - 1.8f * i, 5f - 2.6f * i, 1f));
            // What gets out, in long bars down across the hall.
            for (int i = 0; i < shafts.Length; i++)
            {
                float turn = -60f + 20f * i + 7f * Hash(i, 125), a = (turn - 90f) * Mathf.Deg2Rad;
                shafts[i] = Flare(end, new Vector3(Mathf.Cos(a) * 15f, 3f + Mathf.Sin(a) * 15f, -5f - 0.2f * i), new Vector3(3.4f + 2.4f * Hash(i, 126), 44f, 1f), turn);
            }
            var iron = new Sculpt();
            // The old holes, each with a slug driven in; the frame that holds it up; the piles round its foot.
            for (int i = 0; i < 18; i++)
                for (int j = 0; j < 25; j++)
                {
                    var at = new Vector3(-21f + i * 2.45f, -25f + j * 2.4f, -0.1f);
                    if (new Vector2(at.x / 0.86f, (at.y - 3f) / 1.25f).magnitude < 15.5f || Code(i, j, 96) == 0) continue;
                    iron.Lathe(new[] { new Vector2(0f, 0.3f), new Vector2(0.7f, 0.24f), new Vector2(0.8f, 0f) }, 8, at, Quaternion.Euler(-90f, 0f, 0f));
                }
            for (int s = -1; s <= 1; s += 2)
            {
                iron.Box(new Vector3(s * 24f, 3f, 0f), new Vector3(2.4f, 64f, 3f)).Beam(new Vector3(s * 24f, 14f, 0f), new Vector3(s * 40f, -24f, -4f), 1.8f).Beam(new Vector3(s * 24f, -4f, 0f), new Vector3(s * 32f, -24f, -3f), 1.2f);
                for (int i = 0; i < 9; i++) for (int k = 0; k < 3; k++) iron.Box(new Vector3(s * (46f + k * 17f + 2f * Hash(i, k)), -22f + i * 1.7f, 3f + 4f * k), new Vector3(15f, 1.4f, 8f), Quaternion.Euler(0f, 6f * Hash(i, k + 97), 0f));
            }
            Relief(end, iron.Done("cut plate frame"), tones, sun, 0.2f);
            torch = Flare(end, new Vector3(0f, 3f, -7f), new Vector3(52f, 66f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the way between

        /// <summary>A plate stood right across the hall, with one hole in it big enough for a ship, and its own order round that.</summary>
        async void PunchedDoor()
        {
            Transform g = Node("Punched Door", Vector3.zero);
            var mats = new[] { bronze, worn, dark, steel };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.8f, a => 95f, -1.6f, 1.6f, 60, 0f, mats.Length, (a, r, face) => face == 0 ? 3 : r < 17f ? 3 : r < 40f ? 0 : 1);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Plate", made[i], mats[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            for (int end = -1; end <= 1; end += 2)
            {
                await Slices.Breath;
                Quaternion q = Quaternion.Euler(end * 90f, 0f, 0f);
                c[steel].Lathe(new[] { new Vector2(15.3f, 0f), new Vector2(15.3f, 1.1f), new Vector2(17f, 1.1f), new Vector2(17.4f, 0f) }, 48, new Vector3(0f, 0f, end * 1.6f), q);
                for (int ring = 0; ring < 3; ring++)
                    for (int k = 0; k < 40; k++)
                    {
                        if (Hash(k / 2, ring + 100) < 0.4f) continue;
                        float a = k * Tunnel.TwoPi / 40f, r = 19.6f + ring * 3.2f;
                        Quaternion z = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        c[lamp].Box(z * Vector3.right * r + Vector3.forward * end * 1.64f, new Vector3(1.5f, 0.9f + 0.12f * ring, 0.06f), z);
                        c[inside].Box(z * Vector3.right * r + Vector3.forward * end * 1.6f, new Vector3(2f, 1.4f + 0.12f * ring, 0.06f), z);
                    }
                for (int s = -1; s <= 1; s += 2) c[dark].Box(new Vector3(s * 32f, 4f, end * 2.6f), new Vector3(3f, 56f, 2.4f)).Box(new Vector3(s * 32f, 4f, end * 4f), new Vector3(1.2f, 56f, 0.8f));
                c[dark].Box(new Vector3(0f, 30f, end * 2.6f), new Vector3(90f, 2.4f, 2.4f));
            }
            await Slices.Breath;
            Raised(c.Done("punched door"), g);
            await Slices.Breath;
            Portal(g);
        }
    }
}
