using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 92, Yesterday's Canyon (RSG-T278): Breach Canyon by its own old light, and further back the further in you go. The
    /// Canyon Again, as it was flown the first day, its survey lamps still burning, the galaxy it lies in seen out of the end; then the
    /// Moments, where the light has come apart into one instant after another and the walls stand in leaves; and past the edge of
    /// that, Before the Break, the moonlet whole, under a rose dusk, with the crack only starting.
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
                Name = "The Canyon Again", Build = Canyon, Mark = Galaxy, Up = 4f,
                Look = t => { t.Fog = new Color(0.1f, 0.078f, 0.155f); t.Background = new Color(0.026f, 0.02f, 0.044f); t.FogStart = 38f; t.FogEnd = 180f; },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.24f, Size = 30f, From = 200f, To = 340f, Tint = 0.06f }
            },
            new District
            {
                Name = "The Moments", From = 0.32f, Gate = Parting, Build = Moments, Mark = Echoes, Up = 3f,
                Look = t => { t.Rock = new Color(0.23f, 0.275f, 0.28f); t.Accent = Gold; t.Fog = new Color(0.03f, 0.07f, 0.078f); t.Background = new Color(0.008f, 0.02f, 0.026f); t.FogStart = 34f; t.FogEnd = 165f; },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.18f, Size = 24f, From = 210f, To = 330f }
            },
            new District
            {
                Name = "Before the Break", From = 0.64f, Gate = OldSkin, Build = Unbroken, Mark = Whole, Up = 2f,
                Look = t => { t.Rock = new Color(0.52f, 0.36f, 0.31f); t.Accent = Gold; t.Fog = new Color(0.17f, 0.083f, 0.085f); t.Background = new Color(0.06f, 0.026f, 0.036f); t.FogStart = 42f; t.FogEnd = 190f; },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.26f, Size = 38f, Pale = 0.08f }
            }
        };

        Material Ground(float how, float tile) => Solid(t => t.Rock * how, 0.09f, Surface.Rock, tile);
        Material Run(Func<Theme, Color> lit) => Ramp(t => t.Background * 0.8f, t => Color.Lerp(t.Background, t.Fog, 0.75f), t => Color.Lerp(t.Fog, lit(t), 0.3f), t => Color.Lerp(t.Fog, lit(t), 0.64f), t => lit(t));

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

        void Canyon()
        {
            Material[] rock = { Ground(0.4f, 13f), Ground(0.58f, 11f), Ground(0.8f, 12f), Solid(t => Color.Lerp(t.Rock, Violet, 0.4f) * 0.4f, 0.1f, Surface.Rock, 9f) };
            const int rows = 56;
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s;
                Length[] made = Loft("Canyon Wall", Half, rows, r => Wall(r, rows, side), rock, (r, e) => e % 3 == 2 ? 2 : Hash(e / 3, 24) < 0.22f ? 3 : Hash(r / 3, e / 3 + 26) < 0.4f ? 0 : 1, side);
                Modelling.Smooth(Array.ConvertAll(made, l => l.Mesh));
            }
            // The bed of it, fallen rock lying where it fell.
            Length[] bed = Loft("Canyon Bed", Half, 40, r =>
            {
                float a = r % 40 * Tunnel.TwoPi / 40f;
                var o = new Vector2[13];
                for (int i = 0; i < 13; i++) { float x = (i - 6f) * 4f; o[i] = new Vector2(x, -29f + 0.03f * x * x + 1.3f * Mathf.Sin(a * 3f + x * 0.3f) + 1.6f * Hash(r % 40, i + 30)); }
                return o;
            }, new[] { rock[0] }, (r, e) => 0, 1f);
            Modelling.Smooth(Array.ConvertAll(bed, l => l.Mesh));
            for (int i = 0; i < 26; i++)
            {
                float size = 1.4f + 3.6f * Mathf.Pow(Hash(i, 32), 2f);
                Stream("Fallen Rock", Crag(i % 5 + 140, 2, 9, 2), rock[i % 3], new Vector3(24f * (Hash(i, 33) - 0.5f), -28.4f + size * 0.2f, Back + (i + 0.5f) * Span / 26f), new Vector3(40f * i, 70f * i, 0f), new Vector3(size, size * 0.7f, size));
            }
            // The lost survey's lamps, bolted along the wall, a wire from each to the next.
            Material iron = Solid(t => Color.Lerp(t.Rock, new Color(0.4f, 0.42f, 0.48f), 0.6f) * 0.5f, 0.08f, Surface.Plate, 3f), glass = Shine(t => t.Accent * 1.35f);
            const int lamps = 10;
            const float bay = Span / lamps;
            Mesh frame = new Sculpt().With(q =>
            {
                q.Beam(new Vector3(6f, 1.4f, 0f), new Vector3(-0.4f, 0f, 0f), 0.24f).Beam(new Vector3(6f, -2.4f, 0f), new Vector3(0f, -0.2f, 0f), 0.2f).Box(new Vector3(0f, 0.9f, 0f), new Vector3(1.5f, 0.2f, 1.5f)).Box(new Vector3(0f, -0.9f, 0f), new Vector3(1.2f, 0.2f, 1.2f));
                for (int k = 0; k < 4; k++) q.Beam(new Vector3(k % 2 * 1.1f - 0.55f, -0.9f, k / 2 * 1.1f - 0.55f), new Vector3(k % 2 * 1.1f - 0.55f, 0.9f, k / 2 * 1.1f - 0.55f), 0.12f);
                Cable(q, new Vector3(1.6f, 0.6f, 0f), new Vector3(1.6f, 0.6f, bay * 2f), 3.4f, 0.12f, 10);
            }).Done("survey lamp"), bulb = new Sculpt().Rod(new Vector3(0f, -0.7f, 0f), new Vector3(0f, 0.7f, 0f), 0.42f, 9).Done("survey bulb");
            for (int i = 0; i < lamps; i++)
            {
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
                float turn = 24f * (i % 2 * 2 - 1);
                Transform t = Node("Rock Bridge", Vector3.zero);
                for (int k = 0; k < 7; k++) Part(t, "Block", Crag(k % 5 + 140, 3, 9, 2), rock[k % 3], new Vector3((k - 3f) * 8f, 35f - 0.5f * (k - 3f) * (k - 3f) * -0.5f + 2f * Hash(k, i + 36), 0f), new Vector3(30f * k, 50f * k + i * 20f, 0f), new Vector3(6.6f, 4.6f, 5.4f));
                Weld(t);
                t.localRotation = Quaternion.Euler(0f, turn, 0f);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 4f);
            }
            Drift(16, 16f, 24f, t => Color.Lerp(t.Accent, Violet, 0.4f) * 0.7f);
        }

        /// <summary>Out of the canyon's end, the galaxy it lies in, nearly edge on, its dust across the middle of it, and the slit it is seen through.</summary>
        Transform Galaxy()
        {
            Transform end = Node("The Galaxy", Vector3.zero);
            Material rock = Run(t => Color.Lerp(t.Rock, new Color(0.62f, 0.54f, 0.8f), 0.5f));
            Quaternion lie = Quaternion.Euler(0f, 0f, 27f);
            const float back = 46f;
            Veil sky = Before(end);
            Vector3 heart = new Vector3(6f, 12f, back);
            Vector3 In(float x, float y, float z) => heart + lie * new Vector3(x, y, 0f) + Vector3.forward * z;
            sky.Glow(In(0f, 0f, 6f), new Vector3(230f, 150f, 1f), t => Violet * 0.17f);
            // The disc, laid down in clouds that thin and turn blue going out; the old stars gold in the middle.
            for (int i = 0; i < 46; i++)
            {
                float u = (i + 0.5f) / 46f, x = Mathf.Sign(Hash(i, 40) - 0.5f) * 92f * Mathf.Pow(u, 0.8f), thin = Mathf.Exp(-Mathf.Abs(x) / 46f), size = 30f - 9f * u;
                Color hue = Color.Lerp(new Color(1f, 0.74f, 0.5f), new Color(0.42f, 0.56f, 1f), Mathf.Clamp01(Mathf.Abs(x) / 56f));
                sky.Cloud(Look.CloudCard(i), true, In(x, (Hash(i, 41) - 0.5f) * (3f + 13f * thin), 2f + 0.05f * i), new Vector3(size * 1.8f, size * (0.24f + 0.3f * thin), 1f), t => hue * (0.09f + 0.2f * thin));
            }
            for (int k = 0; k < 3; k++) sky.Glow(In(0f, 0f, -k), new Vector3(74f - 22f * k, 40f - 13f * k, 1f), t => new Color(1f, 0.76f, 0.5f) * (0.24f + 0.12f * k));
            // The dust lane, broken, a little below the middle line.
            for (int i = 0; i < 26; i++)
            {
                float x = (i - 12.5f) * 7f, thick = 1f - 0.55f * Mathf.Abs(i - 12.5f) / 12.5f;
                sky.Cloud(Look.CloudCard(i + 3), false, In(x, -2.4f + 1.6f * Mathf.Sin(i * 1.7f), -4f), new Vector3(19f, 5f * thick + 2.4f * Hash(i, 42), 1f), t => { Color c = Color.Lerp(t.Background, new Color(0.12f, 0.05f, 0.05f), 0.4f); c.a = 0.72f * thick; return c; });
            }
            Sculpt stars = new Sculpt();
            for (int i = 0; i < 190; i++)
            {
                float a = i * 2.399f, r = 12f + 96f * Mathf.Sqrt(Hash(i, 43)), size = 0.16f + 0.5f * Mathf.Pow(Hash(i, 44), 5f);
                stars.Box(new Vector3(heart.x + Mathf.Cos(a) * r, heart.y + Mathf.Sin(a) * r * 0.8f, back + 8f), Vector3.one * size, Quaternion.Euler(0f, 0f, 45f));
            }
            MeshKit.Child(end, "Stars", stars.Done("remembered stars"), Distant(t => new Color(0.85f, 0.88f, 1f)), Vector3.zero, Vector3.zero);
            // The slit: both lips in beds that match, the light of the galaxy along their edges.
            for (int s = -1; s <= 1; s += 2)
            {
                const int up = 60, deep = 14;
                int side = s;
                float Lip(float y) => side * (44f + 0.1f * Mathf.Abs(y) + 5f * Mathf.Sin(y * 0.05f + 1f)) + 7f * Mathf.Sin(y * 0.033f) + 4.4f * (Hash(Mathf.FloorToInt((y + 200f) / 8f), 45) - 0.5f) * 2f + 1.6f * (Hash(Mathf.FloorToInt((y + 200f) / 3f), 46) - 0.5f);
                Mesh m = Modelling.Sheet("slit side", deep, up, (i, j) =>
                {
                    float y = -92f + 190f * j / up, u = i / (float)deep;
                    float bed = Hash(Mathf.FloorToInt((y + 200f + 4f * u) / 8f), 47 + side), x = Lip(y) + side * 104f * Mathf.Pow(u, 1.4f);
                    return new Vector3(x, y, 26f - 34f * Mathf.Sqrt(u) - 5f * bed * Mathf.Min(1f, u * 6f) + 3f * Modelling.Noise(new Vector3(x * 0.06f, y * 0.09f, 3f), 61f));
                }, Vector3.back);
                Modelling.Shade(end, m, rock, (p, n) =>
                {
                    float edge = Mathf.Abs(p.x - Lip(p.y)), to = Mathf.Max(0f, -side * n.x);
                    return 0.07f + 0.62f * to * Mathf.Exp(-edge / 20f) + 0.26f * Mathf.Exp(-edge / 2.6f) + 0.13f * Mathf.Max(0f, n.y) + 0.07f * Modelling.Noise(p * 0.12f, 67f);
                });
            }
            for (int i = 0; i < 5; i++) sky.Cloud(Look.CloudCard(i), false, new Vector3(-64f + 32f * i, -58f + 5f * Mathf.Sin(i * 2f), -14f), new Vector3(52f, 24f, 1f), t => { Color c = t.Fog; c.a = 0.5f; return c; });
            return end;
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
        void Parting()
        {
            Transform g = Node("The Parting", Vector3.zero);
            Material[] rock = { Ground(0.74f, 11f), Ground(0.54f, 10f), Ground(0.38f, 12f) };
            for (int k = 0; k < 3; k++)
            {
                int n = k;
                float In(float a, float u) => 14.8f + 1.5f * n + 2.6f * Hash(Mathf.RoundToInt(a * 6f + 60f), n + 64) + 3f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a + n * 0.5f)), 2f);
                float Out(float a) => 62f + 9f * n + 9f * Hash(Mathf.RoundToInt(a * 5f + 60f), n + 68);
                Mesh[] m = Bore(In, Out, k * 8f, k * 8f + 2.6f, 60, 2.4f, 2, (a, r, face) => (int)(r / 6f + 2f * Hash(Mathf.RoundToInt(a * 3f + 40f), 72)) % 3 == 0 ? 1 : 0);
                for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Leaf", m[i], rock[Mathf.Min(2, i + k)], Vector3.zero, Vector3.zero, Vector3.one);
                Part(g, "Edge", Builder.Rim(Out, k * 8f, k * 8f + 2.6f, 60), rock[Mathf.Min(2, k + 1)], Vector3.zero, Vector3.zero, Vector3.one);
            }
            Material light = Shine(t => t.Accent * 0.8f);
            for (int i = 0; i < 12; i++) Part(g, "Grains", Grains(i % 3), light, Around(i * Tunnel.TwoPi / 12f, 25f + 7f * Hash(i, 74), 4f + 7f * (i % 3)), new Vector3(0f, 0f, 70f * i), Vector3.one * 0.8f);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Moments

        void Moments()
        {
            // One wall, cut into instants: leaves that keep their own place in it, close together in runs, with the dark between the runs.
            Material[] rock = { Ground(0.86f, 11f), Ground(0.6f, 10f), Ground(0.42f, 12f) };
            const int runs = 6, leaves = 6;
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
                float s = i % 2 * 2f - 1f, size = 2.2f + 2.4f * Hash(i, 84), x = s * (20f + 7f * Hash(i, 85)), y = i % 3 == 0 ? -27f : 27f + 5f * Hash(i, 86);
                Transform t = Node("Falling Rock", Vector3.zero);
                for (int k = 0; k < 4; k++) Part(t, "Rock", Crag(i % 5 + 140, 3, 10, 2), rock[Mathf.Min(2, k)], new Vector3(s * 1.6f * k, -0.7f * k * k + 2f, 5.4f * k), new Vector3(34f * k, 40f * i, 24f * k), new Vector3(size, size * 0.8f, size) * (1f - 0.1f * k));
                Stand(t, x, y, Back + (i + 0.5f) * Span / 12f);
            }
            Drift(26, 16f, 30f, t => t.Accent * 0.8f);
        }

        /// <summary>One rock, falling, at seven moments of its fall: near and lit, then further off, older and dimmer, round to where it broke away.</summary>
        Transform Echoes()
        {
            Transform end = Node("The Echoes", Vector3.zero);
            Material rock = Run(t => Color.Lerp(new Color(0.66f, 0.7f, 0.66f), Gold, 0.35f));
            Veil light = Before(end);
            const int count = 7;
            for (int i = count - 1; i >= 0; i--)
            {
                float u = i / (count - 1f), size = Mathf.Lerp(31f, 5f, Mathf.Pow(u, 0.7f));
                var at = new Vector3(-62f + 132f * Mathf.Pow(u, 0.86f), -26f + 74f * Mathf.Sin(u * 1.75f), 4f + 50f * u);
                Transform r = Joint(end, at);
                r.localRotation = Quaternion.Euler(16f + 46f * i, 24f * i, -12f + 30f * i);
                r.localScale = new Vector3(1.18f, 0.82f, 0.9f) * size;
                float dim = 0.24f * u;
                Rocky(r, Crag(144, i == 0 ? 5 : 3, 11, 4), rock, new Vector3(66f, 80f, -44f), p => -dim);
                if (i > 0) light.Glow(at + Vector3.forward * 6f, new Vector3(size * 5f, size * 5f, 1f), t => Gold * (0.05f + 0.1f * u));
            }
            // The grain of the light between one and the next.
            Sculpt dust = new Sculpt();
            for (int i = 0; i < 240; i++)
            {
                float u = Hash(i, 90), wide = Mathf.Lerp(26f, 5f, u);
                var at = new Vector3(-62f + 132f * Mathf.Pow(u, 0.86f), -26f + 74f * Mathf.Sin(u * 1.75f), 8f + 50f * u);
                float a = i * 2.399f, r = wide * Mathf.Sqrt(Hash(i, 91));
                dust.Box(at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 4f), Vector3.one * (0.14f + 0.44f * Mathf.Pow(Hash(i, 92), 4f)), Quaternion.Euler(0f, 0f, 45f));
            }
            MeshKit.Child(end, "Dust", dust.Done("echo dust"), Distant(t => Gold * 0.7f), Vector3.zero, Vector3.zero);
            light.Glow(new Vector3(78f, 50f, 60f), new Vector3(190f, 150f, 1f), t => Gold * 0.17f);
            light.Glow(new Vector3(78f, 50f, 60f), new Vector3(60f, 60f, 1f), t => Gold * 0.3f);
            for (int i = 0; i < 9; i++) light.Cloud(Look.CloudCard(i), true, new Vector3(-90f + 24f * i, -40f + 11f * i + 8f * Mathf.Sin(i * 2f), 52f), new Vector3(70f, 38f, 1f), t => new Color(0.16f, 0.4f, 0.42f) * 0.2f);
            return end;
        }

        // ---------------------------------------------------------------- back past it

        /// <summary>The moonlet's old skin, not yet broken but holed: thick plates still fitted to each other round the way through.</summary>
        void OldSkin()
        {
            Transform g = Node("The Old Skin", Vector3.zero);
            Material[] rock = { Ground(0.42f, 14f), Ground(0.62f, 11f), Ground(0.8f, 9f) };
            float In(float a, float u) => 14.9f + 2.4f * Hash(Mathf.RoundToInt(a * 8f + 60f), 96) + 5f * u * u;
            float Out(float a) => 68f + 8f * Mathf.Sin(a * 3f + 1f) + 5f * Hash(Mathf.RoundToInt(a * 6f + 60f), 97);
            Mesh[] m = Bore(In, Out, 4f, 22f, 56, 5f, 2, (a, r, face) => face == 0 ? 1 : 0);
            for (int i = 0; i < 2; i++) if (m[i] != null) Part(g, "Skin", m[i], rock[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(g, "Edge", Builder.Rim(Out, 0f, 26f, 56), rock[0], Vector3.zero, Vector3.zero, Vector3.one);
            // Plates in three rings, each with a gap of shadow round it.
            Transform plates = Joint(g, Vector3.zero);
            for (int ring = 0; ring < 3; ring++)
            {
                int of = 9 + ring * 4;
                float near = 26f + ring * 14f;
                for (int i = 0; i < of; i++)
                {
                    float a = (i + 0.4f * Hash(i, ring + 98) + ring * 0.5f) * Tunnel.TwoPi / of, wide = near * Tunnel.TwoPi / of * 0.5f;
                    Part(plates, "Plate", Crag((i + ring) % 5 + 140, 3, 10, 2), rock[(i * 2 + ring) % 3], Around(a, near + 2f * Hash(i, ring + 101), 1f - 2f * Hash(i, ring + 104)), new Vector3(0f, 0f, a * Mathf.Rad2Deg), new Vector3(7.6f, wide * 0.98f, 4.4f));
                }
            }
            Weld(plates);
            Portal(g);
        }

        void Unbroken()
        {
            Material[] rock = { Ground(0.4f, 14f), Ground(0.58f, 12f), Ground(0.76f, 11f) };
            Material crack = Solid(t => t.Background * 0.6f, 0.1f, Surface.Rock, 9f);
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
            Length[] ground = Loft("Whole Ground", Half, rows, r =>
            {
                float a = r % rows * Tunnel.TwoPi / rows;
                var o = new Vector2[cols];
                for (int i = 0; i < cols; i++) { float x = (i - (cols - 1) * 0.5f) * 5.4f; o[i] = new Vector2(x, High(x, a) - (Splits(r % rows, i) ? 2.6f : 0f)); }
                return o;
            }, new[] { rock[1], rock[0], crack }, (r, e) => Splits(r % rows, e) || Splits(r % rows, e + 1) ? 2 : Hash(r / 5, e / 4 + 114) < 0.3f ? 1 : 0, 1f);
            Modelling.Smooth(Array.ConvertAll(ground, l => l.Mesh));
            // Stacks of it standing on both sides, every block still fitted to the one below.
            for (int i = 0; i < 16; i++)
            {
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

        /// <summary>The moonlet in one piece, dark against the dusk with the sun just off its shoulder, and the crack begun at its edge: this is what will be the canyon.</summary>
        Transform Whole()
        {
            Transform end = Node("The Whole Moonlet", Vector3.zero);
            Material rock = Run(t => Color.Lerp(t.Rock, Gold, 0.5f) * 1.2f);
            var sun = new Vector3(0.74f, 0.6f, 0.06f).normalized;
            const float r = 54f;
            const int around = 200, up = 100;
            // Where the crack runs, down from the shoulder, and how wide it is there: gone before it reaches the middle.
            float Crack(Vector3 d, out float wide)
            {
                float v = Mathf.InverseLerp(0.94f, 0.12f, d.y);
                wide = 0.055f * (1f - v) * (d.y > 0.12f && d.z < 0.2f ? 1f : 0f);
                return Mathf.Abs(d.x - (0.42f - 0.12f * v + 0.05f * Mathf.Sin(v * 15f) + 0.022f * Mathf.Sin(v * 41f)));
            }
            Mesh moon = Modelling.Sheet("whole moonlet", around, up, (i, j) =>
            {
                float a = i % around * Tunnel.TwoPi / around, b = Mathf.PI * (j + 0.02f) / (up + 0.04f);
                var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                float high = 1f + 0.1f * Modelling.Noise(d * 1.5f, 81f) + 0.045f * Modelling.Noise(d * 4f, 83f) + 0.018f * Modelling.Noise(d * 11f, 87f);
                for (int k = 0; k < 13; k++)
                {
                    var c = new Vector3(Hash(k, 140) * 2f - 1f, Hash(k, 141) * 2f - 1f, -0.25f - 0.8f * Hash(k, 142)).normalized;
                    float size = 0.09f + 0.2f * Mathf.Pow(Hash(k, 143), 2f), e = (d - c).magnitude / size;
                    if (e < 2f) high += size * (0.14f * Mathf.Exp(-(e - 1f) * (e - 1f) * 14f) - 0.24f * Mathf.Exp(-e * e * 2.4f));
                }
                float off = Crack(d, out float wide);
                if (wide > 0f) high -= 0.07f * Mathf.Clamp01(1f - off / (wide + 0.012f));
                return Vector3.Scale(d, new Vector3(1.12f, 0.9f, 0.7f)) * (r * high);
            }, Vector3.back);
            // A sheet turns every face of itself to the viewer; a ball's go outward, or its rim is lit from both sides at once.
            Vector3[] v0 = moon.vertices;
            int[] faces = moon.triangles;
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 p = v0[faces[i]], q = v0[faces[i + 1]], w = v0[faces[i + 2]];
                if (Vector3.Dot(Vector3.Cross(q - p, w - p), p + q + w) < 0f) (faces[i + 1], faces[i + 2]) = (faces[i + 2], faces[i + 1]);
            }
            moon.triangles = faces;
            moon.RecalculateNormals();
            OuterRelay.Closed(moon, around);
            Transform ball = Joint(end, new Vector3(-10f, 0f, 24f));
            Modelling.Shade(ball, moon, rock, (p, n) =>
            {
                float day = Mathf.Max(0f, Vector3.Dot(n, sun)), dusk = Mathf.Max(0f, Vector3.Dot(n, new Vector3(-0.5f, -0.2f, -0.84f)));
                return 0.1f + 0.95f * Mathf.Pow(day, 0.85f) + 0.12f * dusk + 0.05f * Modelling.Noise(p * 0.12f, 91f);
            });
            Veil light = Before(end);
            light.Glow(new Vector3(64f, 56f, 78f), new Vector3(290f, 220f, 1f), t => Color.Lerp(Rose, Gold, 0.3f) * 0.34f);
            light.Glow(new Vector3(56f, 48f, 78f), new Vector3(96f, 96f, 1f), t => Gold * 0.5f);
            // The dust it lies in, in long bars across the dusk behind it, and thin before its foot.
            for (int i = 0; i < 12; i++) light.Cloud(Look.CloudCard(i), true, new Vector3(-110f + 20f * i, -34f + 6.4f * i + 10f * Mathf.Sin(i * 2.2f), 74f), new Vector3(110f, 17f + 9f * Hash(i, 146), 1f), t => Color.Lerp(Rose, Violet, 0.35f) * 0.13f);
            for (int i = 0; i < 6; i++) light.Cloud(Look.CloudCard(i), false, new Vector3(-86f + 34f * i, -58f + 5f * Mathf.Sin(i * 2f), -12f), new Vector3(62f, 26f, 1f), t => { Color c = Color.Lerp(t.Fog, Rose, 0.08f); c.a = 0.55f; return c; });
            return end;
        }
    }
}
