using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 4, The Broken Spans (RSG-T253): the ore road from where it was given up to where somebody is building it again.
    /// The Viaducts, under one arch after another, with a span fallen out of the middle of the sky ahead; through a tunnel mouth
    /// into the Ore Cut, benched into a captured rock, its loading works lit again in their own dust; and out past raw rock
    /// and a new steel frame on to the New Road, which hangs from its towers over the gulf and is still being welded.
    /// </summary>
    public sealed class BrokenSpans : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<BrokenSpans>(4);

        static readonly Color Amber = new Color(1f, 0.66f, 0.3f), Arc = new Color(0.62f, 0.82f, 1f), Red = new Color(1f, 0.2f, 0.1f), Oxide = new Color(0.42f, 0.15f, 0.1f);

        protected override District[] Stretch() => new[]
        {
            new District { Name = "The Viaducts", Build = Viaducts, Mark = PartedSpan, Up = 4f },
            new District
            {
                Name = "The Ore Cut", From = 0.3f, Gate = TunnelMouth, Build = OreCut, Mark = Crusher, Up = 6f,
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.41f, 0.35f);
                    t.Accent = Amber;
                    t.Fog = new Color(0.17f, 0.12f, 0.088f);
                    t.Background = new Color(0.062f, 0.045f, 0.042f);
                    t.FogStart = 24f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 46, Thick = 0.42f, Size = 24f, Tint = 0.2f }
            },
            new District
            {
                Name = "The New Road", From = 0.62f, Gate = NewFrame, Build = NewRoad, Mark = Cantilevers, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.47f, 0.58f);
                    t.Accent = new Color(1f, 0.8f, 0.52f);
                    t.Fog = new Color(0.075f, 0.115f, 0.19f);
                    t.Background = new Color(0.026f, 0.042f, 0.085f);
                    t.FogStart = 48f; t.FogEnd = 195f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.18f, Size = 40f, From = 200f, To = 340f, Tint = 0.1f }
            }
        };

        Material Iron(float how) => Solid(t => Color.Lerp(t.Rock, new Color(0.35f, 0.38f, 0.45f), 0.5f) * how, 0.08f, Surface.Plate, 6f);
        Material Lit(float how = 1.6f) => Shine(t => t.Accent * how);

        // ---------------------------------------------------------------- the Viaducts

        async void Viaducts()
        {
            Material[] stone = { Solid(t => t.Rock * 0.5f, 0.1f, Surface.Stone, 10f), Solid(t => t.Rock * 0.62f, 0.1f, Surface.Stone, 10f) };
            Material rock = Solid(t => t.Rock * 0.42f, 0.1f, Surface.Rock, 16f), iron = Iron(0.5f), rust = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.24f, 0.13f), 0.6f) * 0.5f, 0.08f, Surface.Plate, 6f), lamp = Lit();
            Mesh whole = Bridges.Viaduct(out Mesh trim, out Mesh lamps, false), broken = Bridges.Viaduct(out Mesh brokenTrim, out Mesh brokenLamps, true);
            const int spans = 5;
            for (int i = 0; i < spans; i++)
            {
                await Slices.Breath;
                bool gone = i % 2 == 1;
                Transform v = Node("Viaduct", Vector3.zero);
                Part(v, "Stone", gone ? broken : whole, stone[i % 2], Vector3.zero, Vector3.zero, Vector3.one);
                Part(v, "Trim", gone ? brokenTrim : trim, iron, Vector3.zero, Vector3.zero, Vector3.one);
                Part(v, "Lamps", gone ? brokenLamps : lamps, lamp, Vector3.zero, Vector3.zero, Vector3.one);
                if (gone)
                {
                    // The steel that was laid across the gap, down on one side and still held at the other.
                    float s = i == 1 ? 1f : -1f;
                    Put(v, "Fallen Steel", rust, k => { Lattice(k, new Vector3(s * 10.5f, 24f, -7f), new Vector3(s * 35.5f, -30f, -13f), 4f, 3f, 0.6f, 9); Cable(k, new Vector3(s * 4f, 23f, -4f), new Vector3(s * 19f, 6f, -9f), 5f, 0.24f); });
                    for (int k = 0; k < 2; k++) Light(v, new Vector3(s * (24f + k * 7f), 24.6f, -4.8f), 0.6f, Red, 0.4f * k, 0.5f);
                }
                v.localRotation = Quaternion.Euler(0f, i * 17f % 24f - 12f, i % 2 == 0 ? 2.5f : -3f);
                Stand(v, 0f, i % 2 == 0 ? 0f : -2.5f, Back + (i + 0.5f) * Span / spans);
            }
            Mesh truss = Bridges.Truss(out Mesh dots);
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                Transform d = Node("High Road", Vector3.zero);
                Part(d, "Steel", truss, i % 3 == 0 ? rust : iron, Vector3.zero, Vector3.zero, Vector3.one);
                Part(d, "Lamps", dots, lamp, Vector3.zero, Vector3.zero, Vector3.one);
                float far = 30f + (i / 2 % 4) * 9f;
                d.localRotation = Quaternion.Euler(0f, i * 47f % 80f - 40f, 0f);
                Stream(d, new Vector3(0f, i % 2 == 0 ? far : -far, Back + (i + 0.3f) * Span / 12f));
            }
            // The rocks both ends stand on: caught, and strapped with iron to keep them.
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, r = 20f + 12f * Hash(i, 1);
                Transform k = Node("Abutment", Vector3.zero);
                Part(k, "Rock", Crag(i % 5, 3), rock, Vector3.zero, new Vector3(0f, i * 73f, 0f), new Vector3(r, r * 1.5f, r));
                if (i % 3 == 0) Put(k, "Strap", iron, b => b.Hoop(Vector3.zero, Vector3.right, new Vector3(0f, 0.2f, 1f).normalized, r * 0.95f, 1.4f, 26, 4));
                Stream(k, new Vector3(s * (r + 34f + 14f * Hash(i, 2)), -38f + 36f * Hash(i, 3), Back + (i + 0.5f) * Span / 14f));
            }
        }

        /// <summary>A suspension bridge between two captured rocks, with the middle of it gone.</summary>
        Transform PartedSpan()
        {
            Transform end = Node("The Parted Span", Vector3.zero);
            Material[] rock = { Distant(t => Color.Lerp(t.Fog, t.Rock, 0.1f) * 0.8f), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.2f)), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.36f)), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.52f)) };
            Material[] steel = { Distant(t => Color.Lerp(t.Fog, t.Background, 0.75f)), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.28f)), Distant(t => Color.Lerp(t.Rock, t.Accent, 0.35f) * 0.75f) };
            var sun = new Vector3(-0.6f, 0.75f, -0.5f);
            var s = new Sculpt();
            var l = new Sculpt();
            Veil glow = Before(end);
            for (int k = -1; k <= 1; k += 2)
            {
                Transform r = Joint(end, new Vector3(k * 88f, -16f, 8f));
                r.localScale = new Vector3(42f, 46f, 30f);
                r.localRotation = Quaternion.Euler(0f, k * 40f, k * 14f);
                Relief(r, Crag(k + 12, 4), rock, sun);
                // The inner tower leans out over the gap it no longer spans.
                float inner = 25f, lean = k > 0 ? 5f : 1.5f;
                Lattice(s, new Vector3(k * inner, -46f, 0f), new Vector3(k * (inner - lean), 40f, 0f), 7f, 4f, 1.4f, 11);
                s.Box(new Vector3(k * (inner - lean), 41f, 0f), new Vector3(9f, 2.4f, 5f));
                Lattice(s, new Vector3(k * 96f, -2f, 0f), new Vector3(k * (k > 0 ? 9f : 13f), k > 0 ? -5f : -3f, 0f), 4f, 4f, 0.9f, 22);
                Cable(s, new Vector3(k * (inner - lean), 41f, 0f), new Vector3(k * 78f, 6f, 0f), 7f, 1f, 14);
                for (int i = 1; i < 12; i++)
                {
                    float u = i / 12f, x = Mathf.Lerp(inner - lean, 78f, u);
                    s.Beam(new Vector3(k * x, Mathf.Lerp(41f, 6f, u) - 28f * u * (1f - u), 0f), new Vector3(k * x, 0f, 0f), 0.34f);
                }
                // The main cable let go: it hangs down from the tower's head, its hangers still on it.
                Vector3 last = new Vector3(k * (inner - lean), 41f, -1f);
                for (int i = 1; i <= 9; i++)
                {
                    float u = i / 9f;
                    var p = new Vector3(k * (inner - lean - 11f * Mathf.Sin(u * 1.7f)), 41f - 62f * u * u - 8f * u, -1f);
                    s.Beam(last, p, 1f);
                    if (i < 8) s.Beam(p, p + new Vector3(k * -0.6f, -4f - 3f * Hash(i, k + 5), 0f), 0.34f);
                    last = p;
                }
                for (int i = 0; i < 9; i++) l.Box(new Vector3(k * (18f + i * 8.5f), 2.4f, -3f), new Vector3(1.6f, 0.7f, 0.4f));
                l.Box(new Vector3(k * (inner - lean), 43.4f, -1f), Vector3.one * 1.6f);
                glow.Glow(new Vector3(k * (inner - lean), 43.4f, -4f), new Vector3(15f, 15f, 1f), t => t.Accent * 0.35f);
                glow.Glow(new Vector3(k * 45f, 1f, -5f), new Vector3(90f, 16f, 1f), t => t.Accent * 0.13f);
            }
            Relief(end, s.Done("parted span"), steel, sun);
            MeshKit.Child(end, "Lights", l.Done("span lights"), Distant(t => t.Accent * 1.7f), Vector3.zero, Vector3.zero);
            // What came out of the middle, hanging in the gap where there is nothing to fall to.
            for (int i = 0; i < 5; i++)
            {
                var bit = new Sculpt();
                Lattice(bit, new Vector3(-6f, 0f, 0f), new Vector3(6f - i, 0f, 0f), 3.6f, 3.6f, 0.8f, 4);
                Transform b = Joint(end, new Vector3(-7f + 4.5f * i, -14f - 9f * Hash(i, 7) - 3f * i, 2f));
                b.localRotation = Quaternion.Euler(20f * i, 30f, -50f + 37f * i);
                Relief(b, bit.Done("lost bay"), steel, sun);
            }
            return end;
        }

        // ---------------------------------------------------------------- the Ore Cut

        /// <summary>The face of a captured rock, and the tunnel the ore road went in by: a ring of cut stone with work lamps round it.</summary>
        async void TunnelMouth()
        {
            Material[] rock = { Solid(t => t.Rock * 0.34f, 0.1f, Surface.Rock, 18f), Solid(t => t.Rock * 0.46f, 0.1f, Surface.Rock, 13f) };
            Transform g = Node("Tunnel Mouth", Vector3.zero);
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 16.2f + 0.9f * Uneven(a, u * 2f) + 2.4f * u, a => 96f, 0f, 17f, 44, 6f, 2, (a, r, face) => face != 0 && Hash((int)(a * 7f), (int)(r * 0.4f)) < 0.35f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Rock Face", m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Portal", Solid(t => t.Rock * 0.72f, 0.1f, Surface.Stone, 9f), s =>
            {
                const int stones = 26;
                for (int i = 0; i < stones; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / stones, r = 17.2f + 0.35f * (i % 2);
                    s.Box(Around(a, r, -2.5f - 0.4f * (i % 2)), new Vector3(3.6f, r * Tunnel.TwoPi / stones * 1.02f, 7f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                }
                // Buttresses either side, and a stepped head over it.
                for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 4; i++) s.Box(new Vector3(k * (21.5f + i * 1.3f), -10f - i * 9f, -3f - i), new Vector3(5f + i, 40f - i * 8f, 7f + i));
                for (int i = 0; i < 3; i++) s.Box(new Vector3(0f, 20.5f + i * 2.2f, -4f + i * 0.8f), new Vector3(36f - i * 7f, 2.1f, 7f - i));
            });
            Put(g, "Lamps", Lit(1.8f), s => { for (int i = 0; i < 12; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 12f; s.Box(Around(a, 18.6f, -6.6f), new Vector3(0.8f, 2.2f, 0.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); } });
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Part(g, "Glow", Look.HaloCard, Look.Halo(Amber, 0.35f), new Vector3((i % 2 * 2 - 1) * 14f, i < 2 ? 12.5f : -12.5f, -8f), Vector3.zero, Vector3.one * 12f);
            Put(g, "Pipes", Iron(0.45f), s =>
            {
                for (int k = 0; k < 3; k++) s.Tube(new[] { new Vector3(26f + k * 2f, -50f, -8f), new Vector3(26f + k * 2f, 14f + k * 3f, -8f), new Vector3(40f + k * 3f, 27f + k * 3f, -8f), new Vector3(70f, 31f + k * 3f, -7f) }, new[] { 0.8f, 0.8f, 0.8f, 0.8f }, 7);
                Lattice(s, new Vector3(-27f, -60f, -10f), new Vector3(-27f, 40f, -10f), 5f, 5f, 0.6f, 14);
            });
            await Slices.Breath;
            Portal(g);
        }

        const float Floor = -23f;

        async void OreCut()
        {
            Material[] rock = { Solid(t => t.Rock * 0.36f, 0.1f, Surface.Rock, 15f), Solid(t => t.Rock * 0.46f, 0.1f, Surface.Rock, 11f), Solid(t => t.Rock * 0.58f, 0.1f, Surface.Rock, 17f) };
            const int rows = 27;
            const float half = Span * 0.5f;
            float[] level = { Floor, -14.5f, -6f, 4f, 15f, 27f, 41f };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                float Bay(int r, int b) => 1.8f + 1.8f * Mathf.Sin(r * Tunnel.TwoPi / rows * 2f + side + b * 0.5f) + 1.3f * Hash(r * 3 + b * 17, (int)side + 9);
                Loft("Benches", half, rows, r =>
                {
                    // Each bench a blasted face, then a shelf a truck could stand on.
                    var o = new Vector2[level.Length * 2 - 1];
                    float x = 14.6f;
                    for (int b = 0; b + 1 < level.Length; b++)
                    {
                        float at = x + Bay(r, b);
                        o[b * 2] = new Vector2(side * at, level[b] - 0.5f * Hash(r, b + 20));
                        o[b * 2 + 1] = new Vector2(side * (at + 0.7f + 0.8f * Hash(r, b + 40)), level[b + 1] - 0.9f * Hash(r * 5, b + 60));
                        x += b == 1 || b == 2 ? 2.6f : 5.6f;
                    }
                    o[level.Length * 2 - 2] = new Vector2(side * 78f, 52f + 6f * Hash(r, 77));
                    return o;
                }, rock, (r, e) => e % 2 == 1 ? 2 : Hash(r, e) < 0.4f ? 1 : 0, side);
            }
            await Slices.Breath;
            Loft("Cut Floor", half, rows, r => { var o = new Vector2[13]; for (int i = 0; i < 13; i++) o[i] = new Vector2(-24f + 4f * i, Floor + 0.2f + 1.5f * (Hash(r, i + 90) - 0.5f) - (i == 4 || i == 8 ? 1.2f : 0f)); return o; }, rock, (r, e) => Hash(r * 3, e) < 0.3f ? 1 : 0, 1f);

            // Loading works: a bin on legs on one bank, its chute over the road, and a conveyor away over the lane to the other.
            Material iron = Iron(0.6f), rust = Solid(t => Color.Lerp(t.Rock, new Color(0.52f, 0.25f, 0.13f), 0.65f) * 0.62f, 0.08f, Surface.Plate, 5f), lamp = Lit(1.9f), ore = Solid(t => t.Rock * 0.3f, 0.1f, Surface.Rock, 4f);
            Mesh[][] works = { Works(0), Works(1), Works(2) };
            Material[] mats = { iron, rust, lamp, ore };
            const int stations = 7;
            for (int i = 0; i < stations; i++)
            {
                await Slices.Breath;
                // Turned about to stand on the other bank.
                Transform w = Node("Loading Works", Vector3.zero), t = Joint(w, Vector3.zero);
                Mesh[] m = works[i % 3];
                for (int k = 0; k < 4; k++) Part(t, "Works", m[k], mats[k], Vector3.zero, Vector3.zero, Vector3.one);
                bool other = i % 2 == 0;
                t.localRotation = Quaternion.Euler(0f, other ? 180f : 0f, 0f);
                for (int k = 0; k < 2; k++) Part(w, "Glow", Look.HaloCard, Look.Halo(Amber, 0.3f), new Vector3((other ? -1f : 1f) * (21f - k * 3f), 14f - k * 25f, -5f), Vector3.zero, Vector3.one * (13f + k * 4f));
                Stand(w, 0f, 0f, Back + (i + 0.5f) * Span / stations);
            }
            // Rocks left on the shelves, and down in the road what fell from the trucks.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, r = 1.4f + 2.4f * Hash(i, 100);
                int shelf = i % 3;
                float x = shelf == 0 ? 7f + 5f * Hash(i, 101) : shelf == 1 ? 30f : 35.5f, y = shelf == 0 ? Floor + 0.4f : shelf == 1 ? 15.5f : 27.5f;
                Stream("Boulder", Crag(i % 5, 2), rock[1 + i % 2], new Vector3(s * x, y, Back + (i + 0.5f) * Span / 26f), new Vector3(Hash(i, 102), Hash(i, 103), Hash(i, 104)) * 360f, Vector3.one * r);
            }
            // The road itself, two lines of it, with ore skips stood along them for a hundred years.
            Transform road = Node("Haul Road", Vector3.zero);
            const float period = half / 4f;
            Put(road, "Rails", iron, rails =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    for (int e = -1; e <= 1; e += 2) for (int j = 0; j < 4; j++) rails.Box(new Vector3(k * 8f + e * 1.1f, Floor + 1f, (j + 0.5f) * period / 4f), new Vector3(0.3f, 0.4f, period / 4f));
                    for (int j = 0; j < 12; j++) rails.Box(new Vector3(k * 8f, Floor + 0.75f, (j + 0.5f) * period / 12f), new Vector3(3.6f, 0.3f, 0.7f));
                }
            });
            await Slices.Breath;
            Strew(road, period);
            Sculpt skip = new Sculpt(), heap = new Sculpt();
            for (int j = 0; j < 4; j++)
            {
                await Slices.Breath;
                float z = (j - 1.5f) * 6.4f;
                skip.Box(new Vector3(0f, 1.1f, z), new Vector3(2f, 0.5f, 5.2f)).Box(new Vector3(0f, 1.8f, z), new Vector3(2.2f, 0.9f, 4.6f));
                for (int e = -1; e <= 1; e += 2) skip.Box(new Vector3(e * 1.55f, 2.9f, z), new Vector3(0.2f, 2f, 5.4f), Quaternion.Euler(0f, 0f, e * -20f)).Box(new Vector3(0f, 2.9f, z + e * 2.6f), new Vector3(3f, 1.8f, 0.2f)).Rod(new Vector3(-1.2f, 0.6f, z + e * 1.7f), new Vector3(1.2f, 0.6f, z + e * 1.7f), 0.55f, 9);
                for (int c = 0; c < 6; c++) heap.Lump(new Vector3((Hash(c, j) - 0.5f) * 1.8f, 3.2f + 0.5f * Hash(c, j + 5), z + (c - 2.5f) * 0.8f), Vector3.one * 0.85f, Quaternion.Euler(c * 40f, j * 70f, 0f), 0.2f, 6, 4);
            }
            await Slices.Breath;
            Mesh skips = skip.Done("skips"), heaps = heap.Done("skip ore");
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform t = Node("Skips", Vector3.zero);
                Part(t, "Skips", skips, rust, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Ore", heaps, ore, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, (i % 2 * 2f - 1f) * 8f, Floor + 0.6f, Back + (i + 0.2f) * Span / 6f);
            }
        }

        /// <summary>One loading station on the right-hand shelves: ironwork, rusted plate, lamps, ore. Nothing of it within 15 of the lane.</summary>
        static Mesh[] Works(int kind)
        {
            Sculpt iron = new Sculpt(), plate = new Sculpt(), lamp = new Sculpt(), ore = new Sculpt();
            float x = 25f, high = 21f + kind * 3f;
            // The bin: a hopper narrowing to its gate, ribbed, on four braced legs, the inner two down to the shelf below.
            var bin = new Vector3(x, high, 0f);
            for (int f = 0; f < 4; f++)
            {
                Quaternion q = Quaternion.Euler(0f, f * 90f, 0f);
                Vector3 P(float w, float y, float e) => bin + q * new Vector3(e * w, y, -w);
                plate.Face(P(5f, 6f, -1f), P(5f, 6f, 1f), P(5f, 0f, 1f), P(5f, 0f, -1f), q * Vector3.back);
                plate.Face(P(5f, 0f, -1f), P(5f, 0f, 1f), P(1.6f, -6f, 1f), P(1.6f, -6f, -1f), q * new Vector3(0f, -0.4f, -1f));
                for (int e = -1; e <= 1; e++) iron.Beam(P(5.1f, 6f, e * 0.97f), P(5.1f, 0f, e * 0.97f), 0.5f).Beam(P(5.1f, 0f, e * 0.97f), P(1.7f, -6f, e * 0.97f), 0.4f);
                iron.Beam(P(5.2f, 6f, -1f), P(5.2f, 6f, 1f), 0.6f).Beam(P(5.2f, 0f, -1f), P(5.2f, 0f, 1f), 0.6f);
                Vector3 top = P(4.6f, 0f, 1f), foot = P(5f, 0f, 1f);
                foot.y = foot.x < x ? -6.6f : 3.4f;
                iron.Beam(top, foot, 0.7f);
                iron.Beam(P(4.6f, 0f, -1f), Vector3.Lerp(top, foot, 0.7f), 0.35f);
            }
            for (int i = 0; i < 9; i++) ore.Lump(new Vector3(x + (Hash(i, kind) - 0.5f) * 7f, high + 5.6f + 1.4f * Hash(i, kind + 3), (Hash(i, kind + 6) - 0.5f) * 7f), Vector3.one * (1.6f + Hash(i, 9)), Quaternion.Euler(i * 50f, i * 31f, 0f), 0.2f, 7, 4);
            // Its chute, down the face of the benches to over the road; it ends short of the lane.
            Vector3 gate = new Vector3(x - 1.5f, high - 6f, 0f), lip = new Vector3(18.6f, -9f, 0f);
            Lattice(iron, gate, lip, 2.6f, 1.6f, 0.35f, 7);
            plate.Box((gate + lip) * 0.5f, new Vector3(1.2f, Vector3.Distance(gate, lip), 2.2f), Quaternion.FromToRotation(Vector3.up, gate - lip));
            plate.Box(new Vector3(17.8f, -12f, 0f), new Vector3(3f, 4f, 3.2f), Quaternion.Euler(0f, 0f, -24f));
            // The conveyor: a gallery right across, high over the lane, its cladding holed; one has come down, and only its stump is left.
            if (kind != 2)
            {
                float y = high + 8f;
                Vector3 a = new Vector3(x + 4f, y, 3f), b = new Vector3(-34f, y + 7f, 3f), along = a - b;
                Lattice(iron, a, b, 4.2f, 3.6f, 0.55f, 13);
                Quaternion lie = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
                Vector3 mid = (a + b) * 0.5f;
                float length = along.magnitude;
                plate.Box(mid + lie * new Vector3(0f, 2.1f, 0f), new Vector3(length, 0.4f, 5f), lie);
                for (int i = 0; i < 9; i++) if (i % 4 != 3) plate.Box(mid + lie * new Vector3((i - 4f) * length / 9f, 0.7f, -2.3f), new Vector3(length / 10f, 2f, 0.25f), lie);
                for (int i = 0; i < 7; i++) lamp.Box(mid + lie * new Vector3((i - 3f) * length / 7f, -2.2f, -2.2f), new Vector3(1.5f, 0.4f, 0.4f), lie);
                iron.Beam(b, new Vector3(-36f, 27f, 3f), 0.9f).Beam(b, new Vector3(-33f, 27f, -3f), 0.6f);
            }
            else Lattice(iron, new Vector3(x + 2f, high + 8f, 3f), new Vector3(13f, high + 4f, 3f), 4.2f, 3.6f, 0.55f, 4);
            // The house for whoever works the gate, a stair up to it, and lamps on poles.
            plate.Box(new Vector3(x + 1f, high - 2.6f, -6.6f), new Vector3(5f, 3.4f, 2.8f)).Box(new Vector3(x + 1f, high - 0.7f, -6.7f), new Vector3(5.6f, 0.3f, 3.6f));
            for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++) lamp.Box(new Vector3(x - 0.6f + i * 1.6f, high - 2.3f, -6.6f + e * 1.45f), new Vector3(1.1f, 1.1f, 0.1f));
            for (int i = 0; i < 12; i++) iron.Box(new Vector3(x + 5f - i * 0.1f, 4.5f + i * (high - 8f) / 12f, -9f + i * 0.2f), new Vector3(1.4f, 0.18f, 0.7f));
            for (int i = 0; i < 3; i++)
            {
                var foot = new Vector3(i == 0 ? 25.4f : i == 1 ? 29f : 22f, i == 0 ? 3.4f : i == 1 ? 14.4f : -6.6f, (i - 1) * 9f + 2f);
                iron.Beam(foot, foot + Vector3.up * 7f, 0.3f).Beam(foot + Vector3.up * 7f, foot + new Vector3(-1.4f, 7.3f, 0f), 0.24f);
                lamp.Box(foot + new Vector3(-1.6f, 7.1f, 0f), new Vector3(1.3f, 0.35f, 0.9f));
            }
            return new[] { iron.Done("works-iron"), plate.Done("works-plate"), lamp.Done("works-lamp"), ore.Done("works-ore") };
        }

        /// <summary>The head of the cut: the crusher house against its own lit dust, with a winding tower beside it.</summary>
        Transform Crusher()
        {
            Transform end = Node("The Crusher", Vector3.zero);
            Material[] tone = { Distant(t => Color.Lerp(t.Background, t.Fog, 0.4f) * 0.7f), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.12f) * 0.9f), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.34f)), Distant(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.75f) };
            var s = new Sculpt();
            var l = new Sculpt();
            // The house steps up in blocks, each with a lean-to roof; the gap low in the middle is where the road goes in.
            (float x, float y, float w, float h)[] block = { (-19f, -8f, 15f, 44f), (0f, 9f, 24f, 34f), (17f, -6f, 13f, 48f), (-8f, 30f, 15f, 18f), (7f, 34f, 9f, 24f), (30f, -14f, 14f, 32f) };
            for (int i = 0; i < block.Length; i++)
            {
                var b = block[i];
                float z = i % 3 * 2.5f;
                s.Box(new Vector3(b.x, b.y, z), new Vector3(b.w, b.h, 10f)).Box(new Vector3(b.x, b.y + b.h * 0.5f + 0.8f, z - 1f), new Vector3(b.w + 1.6f, 1.3f, 12f), Quaternion.Euler(0f, 0f, i % 2 == 0 ? 6f : -6f));
                for (int k = 0; k < 4; k++) s.Box(new Vector3(b.x + (k - 1.5f) * b.w * 0.27f, b.y, z - 5.4f), new Vector3(0.8f, b.h, 0.9f));
                for (int r = 0; r < (int)(b.h / 6f); r++) for (int k = 0; k < 3; k++) if (Hash(r * 3 + k, i) < 0.42f) l.Box(new Vector3(b.x + (k - 1f) * b.w * 0.27f, b.y - b.h * 0.42f + r * 6f, z - 5.1f), new Vector3(b.w * 0.17f, 1.7f, 0.3f));
            }
            // The winding tower, its two sheaves, and the ropes down to the house.
            for (int k = -1; k <= 1; k += 2)
            {
                var hub = new Vector3(-38f + k * 3f, 48f, 0f);
                Lattice(s, new Vector3(-38f + k * 8f, -44f, 2f), new Vector3(-38f + k * 2.6f, 44f, 2f), 2.6f, 2.6f, 0.8f, 13);
                s.Hoop(hub, Vector3.right, Vector3.up, 4.6f, 0.9f, 22, 4);
                for (int i = 0; i < 6; i++) s.Beam(hub, hub + Around(i * Tunnel.TwoPi / 6f, 4.6f, 0f), 0.5f);
            }
            s.Beam(new Vector3(-42.6f, 48f, 0f), new Vector3(-20f, 14f, 0f), 0.5f).Beam(new Vector3(-30.4f, 48f, 0f), new Vector3(-16f, 14f, 0f), 0.5f);
            Lattice(s, new Vector3(52f, 34f, 1f), new Vector3(12f, 40f, 1f), 3.4f, 3.4f, 0.7f, 10);
            for (int k = -1; k <= 1; k += 2)
            {
                Transform r = Joint(end, new Vector3(k * 72f, -14f, 12f));
                r.localScale = new Vector3(38f, 62f, 24f);
                Relief(r, Crag(k + 20, 4), tone, new Vector3(-k * 0.8f, 0.4f, -0.5f), 0.12f);
            }
            Relief(end, s.Done("crusher"), tone, new Vector3(0.5f, 0.7f, -0.55f));
            MeshKit.Child(end, "Windows", l.Done("crusher windows"), Distant(t => t.Accent * 1.6f), Vector3.zero, Vector3.zero);
            Veil dust = Before(end);
            dust.Glow(new Vector3(0f, -18f, -9f), new Vector3(120f, 60f, 1f), t => t.Accent * 0.2f);
            for (int i = 0; i < 5; i++) dust.Cloud(Look.CloudCard(i), false, new Vector3(-44f + 22f * i, -22f + 5f * Hash(i, 130), -10f - i), new Vector3(24f, 15f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Accent, 0.16f) * 1.2f; c.a = 0.6f; return c; });
            return end;
        }

        // ---------------------------------------------------------------- the New Road

        Material New(float how) => Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.66f, 0.72f), 0.55f) * how, 0.1f, Surface.Plate, 7f);

        /// <summary>The cut ends in raw rock, and set into it, new and square, is a steel frame the welders are still on.</summary>
        async void NewFrame()
        {
            Transform g = Node("New Frame", Vector3.zero);
            Material[] rock = { Solid(t => new Color(0.21f, 0.175f, 0.155f), 0.1f, Surface.Rock, 16f), Solid(t => new Color(0.3f, 0.26f, 0.24f), 0.1f, Surface.Rock, 11f) };
            // Broken down to a notch over the lane, high on both sides.
            await Slices.Breath;
            float Out(float a) => Mathf.Lerp(88f, 27f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.95f, Mathf.Sin(a)))) + 4f * Uneven(a * 3f, 3f);
            await Slices.Breath;
            Mesh[] m = Bore((a, u) => 19.5f + 1.6f * Uneven(a, u * 2f + 7f) + 2f * u, Out, 2f, 15f, 44, 5f, 2, (a, r, face) => Hash((int)(a * 7f), (int)(r * 0.4f)) < 0.3f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Notch", m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Frame", New(0.85f), s => Frame(s, 34f));
            Put(g, "Primer", Solid(t => Oxide, 0.1f, Surface.Plate, 5f), s =>
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Beam(new Vector3(k * 15.4f, 8f, 0f), new Vector3(k * 7f, 17.6f, 0f), 1.5f).Beam(new Vector3(k * 15.4f, -8f, 0f), new Vector3(k * 7f, -20f, 0f), 1.5f);
                    s.Box(new Vector3(k * 17.6f, 0f, -2.2f), new Vector3(4.2f, 3f, 0.5f));
                }
            });
            Vector3[] at = { new Vector3(-15.4f, 9f, -2.6f), new Vector3(8f, 17.8f, -2.6f), new Vector3(16.6f, -10f, -2.6f), new Vector3(-17f, -18f, -2.6f) };
            await Slices.Breath;
            for (int i = 0; i < at.Length; i++) Light(g, at[i], 0.7f, Arc, i * 0.37f, 0f);
            await Slices.Breath;
            for (int k = -1; k <= 1; k += 2) Light(g, new Vector3(k * 18f, 36f, -2f), 0.9f, Red, 0.5f + 0.5f * k, 0.45f);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>A tall portal of box section, open 15.5 either way: columns with stiffeners, two crossheads and a sill.</summary>
        static void Frame(Sculpt s, float top)
        {
            for (int k = -1; k <= 1; k += 2)
            {
                s.Box(new Vector3(k * 17.4f, (top - 56f) * 0.5f, 0f), new Vector3(3f, top + 56f, 3.6f));
                for (int i = 0; i < 11; i++) s.Box(new Vector3(k * 17.4f, -50f + i * (top + 54f) / 11f, 0f), new Vector3(3.7f, 0.5f, 4.3f));
            }
            Lattice(s, new Vector3(-16f, 20.5f, 0f), new Vector3(16f, 20.5f, 0f), 3.2f, 3.6f, 0.7f, 8);
            Lattice(s, new Vector3(-16f, top - 1.6f, 0f), new Vector3(16f, top - 1.6f, 0f), 3f, 3f, 0.6f, 8);
            s.Box(new Vector3(0f, -23.4f, 0f), new Vector3(36f, 2.6f, 4f));
        }

        async void NewRoad()
        {
            Material bright = New(0.7f), dark = Iron(0.55f), primer = Solid(t => Color.Lerp(Oxide, t.Rock, 0.2f) * 0.8f, 0.1f, Surface.Plate, 5f), lamp = Lit(1.8f);
            const int towers = 4, bays = 8;
            const float apart = Span / towers, bay = Span / bays, deck = -18.4f;
            // The deck: box girders laid end to end under the lane, some bays of it still only ribs.
            Material[] mats = { bright, dark, primer, lamp };
            Mesh[][] deckOf = { Deck(bay, deck, false), Deck(bay, deck, true) };
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                bool open = i % 4 == 2 || i == 7;
                Transform d = Node("Road", Vector3.zero);
                Mesh[] m = deckOf[open ? 1 : 0];
                for (int k = 0; k < 4; k++) Part(d, "Road", m[k], mats[k], Vector3.zero, Vector3.zero, Vector3.one);
                if (open) for (int k = 0; k < 2; k++) Light(d, new Vector3(-6f + 13f * k, deck + 0.6f, (k * 2 - 1) * bay * 0.2f), 0.6f, Arc, i * 0.21f + k * 0.4f, 0f);
                Stand(d, 0f, 0f, Back + (i + 0.5f) * bay);
            }
            // The towers, and the stays that fan from their heads down to the deck's edges, outside the lane all the way.
            const float head = 44f;
            Sculpt frame = new Sculpt(), stay = new Sculpt(), cap = new Sculpt();
            Frame(frame, 30f);
            for (int k = -1; k <= 1; k += 2)
            {
                await Slices.Breath;
                frame.Beam(new Vector3(k * 17.4f, 29f, 0f), new Vector3(k * 20.5f, head, 0f), 2.4f);
                cap.Box(new Vector3(k * 20.6f, head + 0.6f, 0f), new Vector3(3.4f, 3f, 5f)).Box(new Vector3(k * 17.4f, 24f, -2.4f), new Vector3(4f, 2.4f, 1f));
                for (int i = 1; i <= 5; i++) for (int e = -1; e <= 1; e += 2) stay.Beam(new Vector3(k * 20.5f, head - i * 1.6f, e * 0.6f), new Vector3(k * 13.4f, deck + 0.2f, e * i * apart * 0.092f), 0.34f);
            }
            // A crane on the crosshead, its jib out along the road with a length of deck on the hook.
            Sculpt crane = new Sculpt(), load = new Sculpt();
            Vector3 foot = new Vector3(0f, 34f, 1f), tip = new Vector3(9f, 46f, -21f), hook = new Vector3(9f, 31f, -21f), mast = new Vector3(0f, 43f, 5f);
            crane.Box(new Vector3(0f, 32f, 0f), new Vector3(5f, 2.6f, 5f)).Box(new Vector3(2.6f, 34.4f, -1.6f), new Vector3(2.2f, 2.4f, 2.4f));
            Lattice(crane, foot, tip, 1.8f, 1.8f, 0.34f, 10);
            crane.Beam(foot, mast, 0.5f).Beam(mast, tip, 0.2f).Beam(tip, hook, 0.2f);
            load.Box(new Vector3(9f, 28f, -21f), new Vector3(11f, 1.8f, 7f), Quaternion.Euler(0f, 24f, 5f));
            crane.Beam(hook, new Vector3(4.6f, 28.4f, -20f), 0.16f).Beam(hook, new Vector3(13.4f, 29f, -22f), 0.16f);
            await Slices.Breath;
            Mesh fm = frame.Done("tower"), sm = stay.Done("stays"), cm = cap.Done("tower-caps"), rm = crane.Done("crane"), lm = load.Done("crane-load");
            for (int i = 0; i < towers; i++)
            {
                await Slices.Breath;
                Transform t = Node("Tower", Vector3.zero);
                Part(t, "Frame", fm, bright, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Stays", sm, dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Caps", cm, primer, Vector3.zero, Vector3.zero, Vector3.one);
                if (i % 2 == 0)
                {
                    Part(t, "Crane", rm, dark, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Load", lm, primer, Vector3.zero, Vector3.zero, Vector3.one);
                }
                for (int k = -1; k <= 1; k += 2) Light(t, new Vector3(k * 20.6f, head + 3f, 0f), 0.8f, Red, i * 0.25f, 0.45f);
                Light(t, new Vector3(i % 2 == 0 ? 16.6f : -16.6f, 18.4f, -2.4f), 0.8f, Arc, i * 0.43f, 0f);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * apart);
            }
            // Out in the dark either side: lengths of road waiting to be hung, on the backs of their barges.
            Sculpt barge = new Sculpt(), lengths = new Sculpt(), eyes = new Sculpt();
            barge.Tube(new[] { new Vector3(0f, 0f, -15f), new Vector3(0f, 0f, -10f), new Vector3(0f, 0f, 9f), new Vector3(0f, 0f, 14f) }, new[] { 1.6f, 3.4f, 3.4f, 2.2f }, 8, 0.7f);
            for (int k = -1; k <= 1; k += 2)
            {
                await Slices.Breath;
                barge.Rod(new Vector3(k * 3f, 0f, 9f), new Vector3(k * 3f, 0f, 16f), 1.4f, 9, 1.8f);
                for (int i = 0; i < 3; i++) barge.Beam(new Vector3(k * 2f, 1f, -8f + i * 8f), new Vector3(k * 6.5f, 5f, -8f + i * 8f), 0.8f).Beam(new Vector3(k * 6.5f, 5f, -8f + i * 8f), new Vector3(k * 5f, 8f, -8f + i * 8f), 0.6f);
            }
            await Slices.Breath;
            for (int i = 0; i < 3; i++) lengths.Box(new Vector3(0f, 5f + i * 2.4f, 0f), new Vector3(11f - i, 1.9f, 24f - i * 3f));
            await Slices.Breath;
            for (int i = 0; i < 4; i++) eyes.Box(new Vector3(0f, 1.8f, -13.4f + i * 0.9f), new Vector3(2.4f - 0.3f * i, 0.4f, 0.4f));
            await Slices.Breath;
            Mesh bm = barge.Done("barge"), hm = lengths.Done("barge-load"), em = eyes.Done("barge-lights");
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform b = Node("Steel Barge", Vector3.zero);
                Part(b, "Hull", bm, dark, Vector3.zero, Vector3.zero, Vector3.one);
                Part(b, "Load", hm, i % 3 == 0 ? primer : bright, Vector3.zero, Vector3.zero, Vector3.one);
                Part(b, "Lights", em, lamp, Vector3.zero, Vector3.zero, Vector3.one);
                b.localRotation = Quaternion.Euler(4f, s * 14f, s * 6f);
                Stand(b, s * (40f + 9f * (i % 3)), 14f + 11f * (i % 4), Back + (i + 0.5f) * Span / 6f);
            }
        }

        /// <summary>One bay of the road: plate, ribs, what lies about on it, lamps along its edges.</summary>
        static Mesh[] Deck(float bay, float deck, bool open)
        {
            Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt(), l = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                a.Box(new Vector3(k * 12.4f, deck - 1f, 0f), new Vector3(1.8f, 2.6f, bay)).Box(new Vector3(k * 4.2f, deck - 1.4f, 0f), new Vector3(0.9f, 2f, bay));
                a.Box(new Vector3(k * 10.4f, deck - 2.9f, 0f), new Vector3(5f, 0.5f, bay), Quaternion.Euler(0f, 0f, k * 22f));
                for (int i = 0; i < 9; i++) b.Beam(new Vector3(k * 13f, deck + 0.3f, (i - 4f) * bay / 9f), new Vector3(k * 13f, deck + 1.7f, (i - 4f) * bay / 9f), 0.16f);
                b.Box(new Vector3(k * 13f, deck + 1.7f, 0f), new Vector3(0.16f, 0.16f, bay));
                for (int i = 0; i < 3; i++) l.Box(new Vector3(k * 11.6f, deck + 0.5f, (i - 1f) * bay / 3f), new Vector3(0.35f, 0.25f, 2.2f));
            }
            for (int i = 0; i < 9; i++) b.Box(new Vector3(0f, deck - 1f, (i - 4f) * bay / 9f), new Vector3(23f, 1.2f, 0.5f));
            if (open)
            {
                // Plates put down here and there, one hanging, and the reel and stores of whoever is working on it.
                a.Box(new Vector3(-7f, deck, -bay * 0.3f), new Vector3(8f, 0.4f, bay * 0.36f)).Box(new Vector3(7.6f, deck, bay * 0.28f), new Vector3(7f, 0.4f, bay * 0.4f));
                c.Box(new Vector3(-7f, deck + 0.7f, -bay * 0.34f), new Vector3(2.6f, 1f, 3.4f)).Rod(new Vector3(6.4f, deck + 1.3f, bay * 0.3f), new Vector3(9f, deck + 1.3f, bay * 0.3f), 1.1f, 10);
                c.Box(new Vector3(1f, deck - 4.4f, bay * 0.1f), new Vector3(6f, 0.4f, 7f), Quaternion.Euler(16f, 8f, 24f));
            }
            else
            {
                a.Box(new Vector3(0f, deck, 0f), new Vector3(23.4f, 0.5f, bay));
                c.Box(new Vector3(-5f, deck + 0.7f, 3f), new Vector3(4f, 0.9f, 6f)).Box(new Vector3(-5f, deck + 1.4f, 3.4f), new Vector3(3f, 0.6f, 5f));
            }
            return new[] { a.Done("road-plate"), b.Done("road-ribs"), c.Done("road-stores"), l.Done("road-lamps") };
        }

        /// <summary>Two cantilevers reaching for one another over nothing, the last piece between them white with welding.</summary>
        Transform Cantilevers()
        {
            Transform end = Node("The Road's End", Vector3.zero);
            Material[] tone = { Distant(t => Color.Lerp(t.Background, t.Fog, 0.5f) * 0.8f), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.2f)), Distant(t => Color.Lerp(t.Fog, t.Rock, 0.5f)), Distant(t => Color.Lerp(t.Rock, Arc, 0.4f) * 0.95f) };
            Sculpt s = new Sculpt(), l = new Sculpt(), seam = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                // A diamond: the tower, and an arm either side of it, top chord sloping down and bottom chord curving up.
                float x0 = k * 44f;
                for (int e = -1; e <= 1; e += 2)
                {
                    float out01 = x0 + e * 37f;
                    Vector3 top = new Vector3(x0 + e * 2.4f, 38f, 0f), foot = new Vector3(x0 + e * 4f, -36f, 0f), tip = new Vector3(out01, 3f, 0f);
                    Lattice(s, new Vector3(x0 + e * 4f, -44f, 0f), top, 2.4f, 5f, 0.9f, 11);
                    s.Beam(top, tip, 1.5f);
                    const int bits = 6;
                    Vector3 Low(float u) => new Vector3(Mathf.Lerp(foot.x, out01, u), Mathf.Lerp(foot.y, -5f, Mathf.Sin(u * Mathf.PI * 0.5f)), 0f);
                    for (int i = 0; i < bits; i++)
                    {
                        float u = i / (float)bits, v = (i + 1f) / bits;
                        Vector3 a = Low(u), b = Low(v), ta = Vector3.Lerp(top, tip, u), tb = Vector3.Lerp(top, tip, v);
                        s.Beam(a, b, 2.4f).Beam(tb, b, 0.8f).Beam(ta, b, 0.7f).Beam(a, tb, 0.7f);
                    }
                    for (int i = 0; i < 7; i++) l.Box(new Vector3(Mathf.Lerp(x0, out01, (i + 0.5f) / 7f), 0.9f, -4f), new Vector3(1.3f, 0.6f, 0.4f));
                }
                Lattice(s, new Vector3(k * 128f, -1f, 0f), new Vector3(k * 6.6f, -1f, 0f), 4.6f, 3.2f, 0.8f, 24);
                // Its crane, out on the very end.
                Lattice(s, new Vector3(k * 11f, 4f, 0f), new Vector3(k * 1.5f, 20f, 0f), 1.6f, 1.6f, 0.5f, 6);
                s.Beam(new Vector3(k * 1.5f, 20f, 0f), new Vector3(k * 1.5f, 1f, 0f), 0.4f);
                l.Box(new Vector3(x0, 42f, 0f), Vector3.one * 1.8f);
                seam.Box(new Vector3(k * 3.8f, -1f, -3f), new Vector3(0.6f, 3.8f, 0.4f));
            }
            s.Box(new Vector3(0f, -1f, 0f), new Vector3(7f, 3.4f, 4.6f), Quaternion.Euler(0f, 0f, 5f));
            Relief(end, s.Done("cantilevers"), tone, new Vector3(0.1f, 0.6f, -0.7f));
            MeshKit.Child(end, "Lights", l.Done("cantilever lights"), Distant(t => t.Accent * 1.6f), Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Seam", seam.Done("weld seam"), Distant(t => Arc * 2.2f), Vector3.zero, Vector3.zero);
            Veil v0 = Before(end);
            v0.Glow(new Vector3(0f, -1f, -6f), new Vector3(60f, 60f, 1f), t => Arc * 0.36f);
            v0.Glow(new Vector3(0f, -1f, -7f), new Vector3(18f, 18f, 1f), t => Arc * 0.8f);
            for (int k = -1; k <= 1; k += 2) v0.Glow(new Vector3(k * 44f, 42f, -6f), new Vector3(14f, 14f, 1f), t => t.Accent * 0.35f);
            return end;
        }
    }
}
