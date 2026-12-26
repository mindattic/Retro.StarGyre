using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 92, Yesterday's Canyon (RSG-T278): Breach Canyon by its own old light, and further back the further in you go. The
    /// Canyon Again, as it was flown the first day, its survey lamps still burning; then the
    /// Moments, where the light has come apart into one instant after another and the walls stand in leaves; and past the edge of
    /// that, Before the Break, over the moonlet's own face, whole, under a rose dusk, with the crack only starting.
    /// Shelves that swap places come down the lane itself (Act10A.Remembered): these walls stay at 14.5 and out.
    /// </summary>
    public sealed class YesterdaysCanyon : StagePlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<YesterdaysCanyon>(92);

        const float Half = Span * 0.5f;
        static readonly Color Gold = new Color(1f, 0.78f, 0.5f), Rose = new Color(1f, 0.5f, 0.4f), Violet = new Color(0.56f, 0.44f, 0.9f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Canyon Again", Build = Canyon, Up = 4f,
                Look = t => { t.Fog = new Color(0.1f, 0.078f, 0.155f); t.Background = new Color(0.026f, 0.02f, 0.044f); t.FogStart = 38f; t.FogEnd = 180f; },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.24f, Size = 30f, From = 200f, To = 340f, Tint = 0.06f }
            },
            new District
            {
                Name = "The Moments", From = 0.32f, Gate = Parting, Build = Moments, Up = 3f,
                Look = t => { t.Rock = new Color(0.23f, 0.275f, 0.28f); t.Accent = Gold; t.Fog = new Color(0.03f, 0.07f, 0.078f); t.Background = new Color(0.008f, 0.02f, 0.026f); t.FogStart = 34f; t.FogEnd = 165f; },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.18f, Size = 24f, From = 210f, To = 330f }
            },
            new District
            {
                Name = "Before the Break", From = 0.64f, Gate = OldSkin, Build = Unbroken, Up = 2f,
                Look = t => { t.Rock = new Color(0.52f, 0.36f, 0.31f); t.Accent = Gold; t.Fog = new Color(0.17f, 0.083f, 0.085f); t.Background = new Color(0.06f, 0.026f, 0.036f); t.FogStart = 42f; t.FogEnd = 190f; },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.26f, Size = 38f, Pale = 0.08f }
            }
        };

        /// <summary>The canyon's stone: broad soft beds, close to each other in tone, so that what shows is how the walls are built.</summary>
        Material Ground(float how, float tile) => Grained(Grain.Kind.Bedded, t => t.Rock * how, 0.09f, tile, 0.03f);
        /// <summary>Grains of the light the place is made of, coming off it: a handful in a cloud this wide.</summary>
        static Mesh Grains(int seed) => MeshKit.Keep("memory grains" + seed, () =>
        {
            var s = new Sculpt();
            for (int i = 0; i < 40; i++)
            {
                float size = 0.05f + 0.16f * Mathf.Pow(Hash(i, seed + 1), 3f);
                s.Box(new Vector3(Hash(i, seed + 2) - 0.5f, Hash(i, seed + 3) - 0.5f, Hash(i, seed + 4) - 0.5f) * 13f, Vector3.one * size, Quaternion.Euler(45f, 360f * Hash(i, seed + 5), 45f));
            }
            return s.Done("memory grains");
        });
        void Drift(int count, float near, float far, Func<Theme, Color> mix)
        {
            Material m = Shine(mix);
            for (int i = 0; i < count; i++) Stream("Grains", Grains(i % 3), m, Around(i * 2.399f, Mathf.Lerp(near, far, Hash(i, 10)), Back + (i + 0.5f) * Span / count), new Vector3(0f, 0f, 50f * i), Vector3.one, new Vector3(0f, 0f, 4f * (i % 2 * 2 - 1)));
        }

        // ---------------------------------------------------------------- the Canyon Again

        const int Beds = 17;

        /// <summary>One wall at a cut along it, foot to head: beds of rock with ledges, buttresses coming forward and bays going back.</summary>
        static Vector2[] Wall(int r, int rows, int side)
        {
            var o = new Vector2[Beds * 3];
            float a = r % rows * Tunnel.TwoPi / rows, dip = 3.4f * Mathf.Sin(a + 0.6f);
            float bay = 3.6f * (0.5f + 0.5f * Mathf.Sin(a * 3f + side)) + 2f * (0.5f + 0.5f * Mathf.Sin(a * 7f + side * 2f));
            for (int b = 0; b < Beds; b++)
            {
                float y = -44f + b * 6f + dip + 1.4f * (Hash(b, 20) - 0.5f), high = 6f + 1.4f * (Hash(b + 1, 20) - Hash(b, 20)), hard = Hash(b, 21), mid = Mathf.Max(0f, y);
                float x = 15f + bay * (0.5f + 0.7f * hard) + 2.6f * (1f - hard) + 1.3f * Hash(r / 2 % (rows / 2), b + 22) + 0.09f * mid + 0.0032f * mid * mid + 0.004f * Mathf.Min(0f, y + 14f) * Mathf.Min(0f, y + 14f) * -1f;
                x = Mathf.Max(x, y < -16f ? 6f : 15f);
                o[b * 3] = new Vector2(side * x, y);
                o[b * 3 + 1] = new Vector2(side * (x + 0.3f), y + high * 0.7f);
                o[b * 3 + 2] = new Vector2(side * (x + 1.5f), y + high * 0.96f);
            }
            return o;
        }

        async void Canyon()
        {
            Material[] rock = { Ground(0.47f, 38f), Ground(0.58f, 32f), Ground(0.74f, 34f), Grained(Grain.Kind.Bedded, t => Color.Lerp(t.Rock, Violet, 0.4f) * 0.44f, 0.1f, 30f, 0.03f) };
            const int rows = 56;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                int side = s;
                Length[] made = Loft("Canyon Wall", Half, rows, r => Wall(r, rows, side), rock, (r, e) => e % 3 == 2 ? 2 : Hash(e / 3, 24) < 0.22f ? 3 : Hash(r / 3, e / 3 + 26) < 0.4f ? 0 : 1, side);
                Modelling.Smooth(Array.ConvertAll(made, l => l.Mesh));
            }
            // The bed of it, fallen rock lying where it fell.
            await Slices.Breath;
            Length[] bed = Loft("Canyon Bed", Half, 40, r =>
            {
                float a = r % 40 * Tunnel.TwoPi / 40f;
                var o = new Vector2[13];
                for (int i = 0; i < 13; i++) { float x = (i - 6f) * 4f; o[i] = new Vector2(x, -29f + 0.03f * x * x + 1.3f * Mathf.Sin(a * 3f + x * 0.3f) + 1.6f * Hash(r % 40, i + 30)); }
                return o;
            }, new[] { rock[0] }, (r, e) => 0, 1f);
            await Slices.Breath;
            Modelling.Smooth(Array.ConvertAll(bed, l => l.Mesh));
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float size = 1.4f + 3.6f * Mathf.Pow(Hash(i, 32), 2f);
                Stream("Fallen Rock", Crag(i % 5 + 140, 2, 9, 2), rock[i % 3], new Vector3(24f * (Hash(i, 33) - 0.5f), -28.4f + size * 0.2f, Back + (i + 0.5f) * Span / 26f), new Vector3(40f * i, 70f * i, 0f), new Vector3(size, size * 0.7f, size));
            }
            // The lost survey's lamps, bolted along the wall, a wire from each to the next.
            Material iron = Solid(t => Color.Lerp(t.Rock, new Color(0.4f, 0.42f, 0.48f), 0.6f) * 0.5f, 0.08f, Surface.Plate, 3f), glass = Shine(t => t.Accent * 1.35f);
            const int lamps = 10;
            const float bay = Span / lamps;
            await Slices.Breath;
            Mesh frame = new Sculpt().With(q =>
            {
                q.Beam(new Vector3(6f, 1.4f, 0f), new Vector3(-0.4f, 0f, 0f), 0.24f).Beam(new Vector3(6f, -2.4f, 0f), new Vector3(0f, -0.2f, 0f), 0.2f).Box(new Vector3(0f, 0.9f, 0f), new Vector3(1.5f, 0.2f, 1.5f)).Box(new Vector3(0f, -0.9f, 0f), new Vector3(1.2f, 0.2f, 1.2f));
                for (int k = 0; k < 4; k++) q.Beam(new Vector3(k % 2 * 1.1f - 0.55f, -0.9f, k / 2 * 1.1f - 0.55f), new Vector3(k % 2 * 1.1f - 0.55f, 0.9f, k / 2 * 1.1f - 0.55f), 0.12f);
                Cable(q, new Vector3(1.6f, 0.6f, 0f), new Vector3(1.6f, 0.6f, bay * 2f), 3.4f, 0.12f, 10);
            }).Done("survey lamp"), bulb = new Sculpt().Rod(new Vector3(0f, -0.7f, 0f), new Vector3(0f, 0.7f, 0f), 0.42f, 9).Done("survey bulb");
            for (int i = 0; i < lamps; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f;
                Transform t = Node("Survey Lamp", Vector3.zero), h = Joint(t, new Vector3(s * 15.6f, 4.6f, 0f));
                h.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
                h.localScale = new Vector3(1f, 1f, s);
                Part(h, "Frame", frame, iron, Vector3.zero, Vector3.zero, Vector3.one);
                Part(h, "Bulb", bulb, glass, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * bay);
            }
            // Bridges of rock far up, where the two sides never quite parted.
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                float turn = 24f * (i % 2 * 2 - 1);
                Transform t = Node("Rock Bridge", Vector3.zero);
                for (int k = 0; k < 7; k++) Part(t, "Block", Crag(k % 5 + 140, 3, 9, 2), rock[k % 3], new Vector3((k - 3f) * 8f, 35f - 0.5f * (k - 3f) * (k - 3f) * -0.5f + 2f * Hash(k, i + 36), 0f), new Vector3(30f * k, 50f * k + i * 20f, 0f), new Vector3(6.6f, 4.6f, 5.4f));
                Weld(t);
                t.localRotation = Quaternion.Euler(0f, turn, 0f);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 4f);
            }
            Drift(16, 16f, 24f, t => Color.Lerp(t.Accent, Violet, 0.4f) * 0.7f);
        }

        // ---------------------------------------------------------------- where it comes apart

        /// <summary>A leaf of the canyon's wall on the right: one cut through it, this deep, with its beds and its broken inner edge.</summary>
        static Mesh Leaf(int kind, float room, float deep) => MeshKit.Keep($"canyon leaf{kind}/{room}/{deep}", () =>
        {
            var s = new Sculpt();
            const int rows = 30, cols = 3;
            float Y(int j) => -58f + 118f * j / rows + 1.2f * (Hash(j, 50) - 0.5f);
            float In(int j)
            {
                float y = Y(j), up = Mathf.Max(0f, Mathf.Abs(y) - 8f);
                return room + 3.4f * Hash(j / 2, kind + 52) + 1.6f * Hash(j, kind + 56) + 2f * (0.5f + 0.5f * Mathf.Sin(y * 0.09f + kind * 2f)) + 0.0042f * up * up;
            }
            Vector3 P(int i, int j, float z) { float a = In(j), b = 40f + 8f * Hash(j / 3, kind + 60); return new Vector3(Mathf.Lerp(a, Mathf.Max(b, a + 6f), i / (float)cols), Y(j), z + (i == 0 ? 0f : 0.5f * (Hash(i, j + kind * 40) - 0.5f))); }
            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < cols; i++) s.Face(P(i, j, 0f), P(i + 1, j, 0f), P(i + 1, j + 1, 0f), P(i, j + 1, 0f), Vector3.back).Face(P(i, j, deep), P(i + 1, j, deep), P(i + 1, j + 1, deep), P(i, j + 1, deep), Vector3.forward);
                s.Face(P(0, j, 0f), P(0, j + 1, 0f), P(0, j + 1, deep), P(0, j, deep), Vector3.left).Face(P(cols, j, 0f), P(cols, j + 1, 0f), P(cols, j + 1, deep), P(cols, j, deep), Vector3.right);
            }
            return s.Done("canyon leaf");
        });

        /// <summary>The first of the instants: three leaves of the whole canyon close behind each other, each turned a little on from the last.</summary>
        async void Parting()
        {
            Transform g = Node("The Parting", Vector3.zero);
            Material[] rock = { Ground(0.68f, 34f), Ground(0.55f, 30f), Ground(0.44f, 36f) };
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                int n = k;
                float In(float a, float u) => 14.8f + 1.5f * n + 2.6f * Hash(Mathf.RoundToInt(a * 6f + 60f), n + 64) + 3f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a + n * 0.5f)), 2f);
                float Out(float a) => 62f + 9f * n + 9f * Hash(Mathf.RoundToInt(a * 5f + 60f), n + 68);
                Mesh[] m = Bore(In, Out, k * 8f, k * 8f + 2.6f, 60, 2.4f, 2, (a, r, face) => (int)(r / 6f + 2f * Hash(Mathf.RoundToInt(a * 3f + 40f), 72)) % 3 == 0 ? 1 : 0);
                for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Leaf", m[i], rock[Mathf.Min(2, i + k)], Vector3.zero, Vector3.zero, Vector3.one);
                Part(g, "Edge", Builder.Rim(Out, k * 8f, k * 8f + 2.6f, 60), rock[Mathf.Min(2, k + 1)], Vector3.zero, Vector3.zero, Vector3.one);
            }
            Material light = Shine(t => t.Accent * 0.8f);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Part(g, "Grains", Grains(i % 3), light, Around(i * Tunnel.TwoPi / 12f, 25f + 7f * Hash(i, 74), 4f + 7f * (i % 3)), new Vector3(0f, 0f, 70f * i), Vector3.one * 0.8f);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Moments

        async void Moments()
        {
            // One wall, cut into instants: leaves that keep their own place in it, close together in runs, with the dark between the runs.
            Material[] rock = { Ground(0.76f, 32f), Ground(0.58f, 32f), Ground(0.43f, 32f) };
            const int runs = 6, leaves = 6;
            await Slices.Breath;
            for (int i = 0; i < runs * leaves; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int run = i / leaves, at = i % leaves;
                    float z = (run + (at + 0.5f) / leaves * 0.78f + (s > 0 ? 0.1f : 0f)) * Span / runs, away = 0.55f * at + 2.6f * Hash(run, s + 80);
                    Transform t = Node("Moment", Vector3.zero), h = Joint(t, Vector3.zero);
                    h.localRotation = Quaternion.Euler(0f, 0f, s > 0 ? 0f : 180f);
                    // Each instant a little on from the one before it: the same edge, slipped down and outward.
                    Part(h, "Leaf", Leaf((run + (s > 0 ? 0 : 2)) % 4, 15.2f, 1.7f), rock[Mathf.Min(2, at / 2)], new Vector3(away, -1.3f * at, 0f), Vector3.zero, Vector3.one);
                    Stand(t, 0f, 0f, Back + z);
                }
            // Rocks in the act of falling: each of them four times over, further round and further down every time.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 2.2f + 2.4f * Hash(i, 84), x = s * (20f + 7f * Hash(i, 85)), y = i % 3 == 0 ? -27f : 27f + 5f * Hash(i, 86);
                Transform t = Node("Falling Rock", Vector3.zero);
                for (int k = 0; k < 4; k++) Part(t, "Rock", Crag(i % 5 + 140, 3, 10, 2), rock[Mathf.Min(2, k)], new Vector3(s * 1.6f * k, -0.7f * k * k + 2f, 5.4f * k), new Vector3(34f * k, 40f * i, 24f * k), new Vector3(size, size * 0.8f, size) * (1f - 0.1f * k));
                Stand(t, x, y, Back + (i + 0.5f) * Span / 12f);
            }
            Drift(26, 16f, 30f, t => t.Accent * 0.8f);
        }

        // ---------------------------------------------------------------- back past it

        /// <summary>The moonlet's old skin, not yet broken but holed: thick plates still fitted to each other round the way through.</summary>
        async void OldSkin()
        {
            Transform g = Node("The Old Skin", Vector3.zero);
            Material[] rock = { Ground(0.46f, 38f), Ground(0.6f, 32f), Ground(0.72f, 28f) };
            float In(float a, float u) => 14.9f + 2.4f * Hash(Mathf.RoundToInt(a * 8f + 60f), 96) + 5f * u * u;
            float Out(float a) => 68f + 8f * Mathf.Sin(a * 3f + 1f) + 5f * Hash(Mathf.RoundToInt(a * 6f + 60f), 97);
            await Slices.Breath;
            Mesh[] m = Bore(In, Out, 4f, 22f, 56, 5f, 2, (a, r, face) => face == 0 ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Skin", m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Edge", Builder.Rim(Out, 0f, 26f, 56), rock[0], Vector3.zero, Vector3.zero, Vector3.one);
            // Plates in three rings, each with a gap of shadow round it.
            Transform plates = Joint(g, Vector3.zero);
            for (int ring = 0; ring < 3; ring++)
            {
                await Slices.Breath;
                int of = 9 + ring * 4;
                float near = 26f + ring * 14f;
                for (int i = 0; i < of; i++)
                {
                    float a = (i + 0.4f * Hash(i, ring + 98) + ring * 0.5f) * Tunnel.TwoPi / of, wide = near * Tunnel.TwoPi / of * 0.5f;
                    Part(plates, "Plate", Crag((i + ring) % 5 + 140, 3, 10, 2), rock[(i * 2 + ring) % 3], Around(a, near + 2f * Hash(i, ring + 101), 1f - 2f * Hash(i, ring + 104)), new Vector3(0f, 0f, a * Mathf.Rad2Deg), new Vector3(7.6f, wide * 0.98f, 4.4f));
                }
            }
            await Slices.Breath;
            Weld(plates);
            await Slices.Breath;
            Portal(g);
        }

        async void Unbroken()
        {
            Material[] rock = { Ground(0.46f, 40f), Ground(0.56f, 34f), Ground(0.7f, 30f) };
            Material crack = Solid(t => t.Background * 0.6f, 0.1f);
            // The face of the moonlet below, whole: low swells, old pits with soft rims, and hairline cracks that run with you.
            const int rows = 48, cols = 40;
            float High(float x, float a)
            {
                float y = -30f + 0.0014f * x * x + 3f * Mathf.Sin(x * 0.05f + Mathf.Sin(a)) + 1.6f * Mathf.Sin(a * 2f + x * 0.09f);
                for (int i = 0; i < 9; i++)
                {
                    float px = 150f * (Hash(i, 110) - 0.5f), pa = Tunnel.TwoPi * Hash(i, 111), size = 7f + 12f * Hash(i, 112), dz = Mathf.DeltaAngle(a * Mathf.Rad2Deg, pa * Mathf.Rad2Deg) / 360f * Half, d = Mathf.Sqrt((x - px) * (x - px) + dz * dz) / size;
                    y += size * 0.22f * (Mathf.Exp(-(d - 1f) * (d - 1f) * 9f) * 0.6f - Mathf.Exp(-d * d * 2.2f));
                }
                return Mathf.Min(y, -17f + 0.004f * x * x);
            }
            await Slices.Breath;
            Length[] ground = Loft("Whole Ground", Half, rows, r =>
            {
                float a = r % rows * Tunnel.TwoPi / rows;
                var o = new Vector2[cols];
                for (int i = 0; i < cols; i++) { float x = (i - (cols - 1) * 0.5f) * 5.4f; o[i] = new Vector2(x, High(x, a) - (Splits(r % rows, i) ? 2.6f : 0f)); }
                return o;
            }, new[] { rock[1], rock[0], crack }, (r, e) => Splits(r % rows, e) || Splits(r % rows, e + 1) ? 2 : Hash(r / 5, e / 4 + 114) < 0.3f ? 1 : 0, 1f);
            await Slices.Breath;
            Modelling.Smooth(Array.ConvertAll(ground, l => l.Mesh));
            // Stacks of it standing on both sides, every block still fitted to the one below.
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 0.8f + 0.5f * Hash(i, 116), x = s * (28f + 26f * Hash(i, 117));
                Transform t = Node("Stack", Vector3.zero);
                int blocks = 3 + i % 4;
                float y = -31f;
                for (int k = 0; k < blocks; k++)
                {
                    float wide = (8f - 1.1f * k) * size * (0.85f + 0.3f * Hash(i, k + 118)), high = (4.4f + 2.4f * Hash(i, k + 122)) * size;
                    Part(t, "Block", Crag((i + k) % 5 + 140, 3, 10, 2), rock[(i + k) % 3], new Vector3(1.6f * (Hash(i, k + 126) - 0.5f), y + high * 0.8f, 0f), new Vector3(0f, 70f * (i + k), 6f * (Hash(i, k + 130) - 0.5f)), new Vector3(wide, high, wide));
                    y += high * 1.5f;
                }
                Weld(t);
                Stand(t, x, 0f, Back + (i + 0.5f) * Span / 16f);
            }
            // Dust that has not come down yet, and a few stones that have only just gone up.
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float size = 0.5f + 1.6f * Mathf.Pow(Hash(i, 134), 2f);
                Tumble("Stone", Crag(i % 5 + 140, 2, 9, 2), rock[i % 3], Around(0.3f + 2.5f * Hash(i, 135), 19f + 22f * Hash(i, 136), Back + (i + 0.5f) * Span / 22f), new Vector3(size, size * 0.8f, size), i, 9f);
            }
            Drift(14, 18f, 32f, t => Color.Lerp(Gold, Rose, 0.5f) * 0.7f);
        }

        /// <summary>Does a crack go through the ground here?</summary>
        static bool Splits(int r, int i)
        {
            float a = r * Tunnel.TwoPi / 48f;
            return i == Mathf.RoundToInt(15f + 3.2f * Mathf.Sin(a + 0.5f) + 1.2f * Mathf.Sin(a * 4f)) || (r > 14 && r < 34 && i == Mathf.RoundToInt(26f + 2.6f * Mathf.Sin(a * 2f)));
        }
    }
}
