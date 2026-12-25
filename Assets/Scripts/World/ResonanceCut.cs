using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 36, Resonance Cut (RSG-T280): a canyon that sound has worn. The Sounding Walls, a deep slot whose sides swell and
    /// draw in like a held note, riddled with hollows, stones dropping from them where the echo has been. Through a fall of columns
    /// the Stone Organ, banks of basalt pipes over still water, under more that hang. And out of a cave mouth the Listening
    /// Floor: a wide dusk with the ground in ripples, slabs left standing, and one cliff worn by all of it to a great dish. The
    /// last is dim and warm, for the Resonator is pale and cold.
    /// </summary>
    public sealed class ResonanceCut : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<ResonanceCut>(36);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Sounding Walls", Build = Walls, Mark = Fork, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.32f, 0.47f); t.Accent = new Color(0.62f, 0.86f, 0.98f);
                    t.Fog = new Color(0.1f, 0.075f, 0.15f); t.Background = new Color(0.04f, 0.028f, 0.07f);
                    t.FogStart = 26f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.24f, Size = 26f, Tint = 0.12f }
            },
            new District
            {
                Name = "The Stone Organ", From = 0.3f, Gate = FallenPipes, Build = Organ, Mark = GreatRank, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.31f, 0.37f, 0.4f); t.Accent = new Color(0.45f, 0.92f, 0.86f);
                    t.Fog = new Color(0.045f, 0.085f, 0.095f); t.Background = new Color(0.014f, 0.027f, 0.034f);
                    t.FogStart = 24f; t.FogEnd = 142f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.24f, Size = 24f, Tint = 0.12f }
            },
            new District
            {
                Name = "The Listening Floor", From = 0.62f, Gate = CaveMouth, Build = Ripples, Mark = Dish, Up = 3f,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.33f, 0.33f); t.Accent = new Color(0.95f, 0.66f, 0.46f);
                    t.Fog = new Color(0.115f, 0.075f, 0.085f); t.Background = new Color(0.036f, 0.025f, 0.042f);
                    t.FogStart = 38f; t.FogEnd = 178f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.26f, Size = 38f, Tint = 0.12f, From = 190f, To = 345f }
            }
        };

        readonly List<(Item It, float Late)> falling = new List<(Item, float)>();
        readonly List<(Item It, Quaternion Still, float Late)> reeds = new List<(Item, Quaternion, float)>();

        protected override void Stir(float dt)
        {
            foreach (var f in falling)
            {
                if (!f.It.T.gameObject.activeSelf) continue;
                float t = Mathf.Repeat(Clock * 0.42f + f.Late, 1f);
                f.It.T.localPosition += new Vector3(0f, 24f - 50f * t * t, 0f);
                f.It.T.localRotation = Quaternion.Euler(260f * t, 90f * f.Late, 190f * t);
            }
            foreach (var r in reeds)
            {
                // They take up the note as you pass, a shiver and no more, and lose it again.
                float near = Ease(46f, 16f, r.It.Pos.z) * Ease(-16f, 4f, r.It.Pos.z);
                r.It.T.localRotation = Quaternion.Euler(0f, 0f, 0.35f * near * Mathf.Sin(Clock * 40f + r.Late * 9f)) * r.Still;
            }
        }

        Material Bare(float how, float tile = 13f) => Solid(t => t.Rock * how, 0.06f, Surface.Rock, tile);

        // ---------------------------------------------------------------- the Sounding Walls

        static readonly float[] Out = { 13.5f, 15.4f, 20.5f, 17.8f, 15.6f, 17f, 21.5f, 19.4f, 22f, 28f, 64f };
        static readonly float[] High = { -31f, -21f, -14.5f, -7.5f, 0f, 7f, 13.5f, 20f, 27f, 35f, 42f };

        /// <summary>Where the wall stands at one of its levels, z from the start of a Span: it swells and draws in like a string held at both ends.</summary>
        static Vector2 WallAt(float side, int k, float z)
        {
            float held = Mathf.Sin(Round(z) * 5f + side), over = Mathf.Sin(Round(z) * 14f + k * 0.45f + side * 2f);
            float x = Out[k] + 1.7f * (1f + held * Mathf.Cos(k * 0.75f)) + 0.55f * (1f + over) + (k > 8 ? 3f * Mathf.Sin(Round(z) * 3f + k) : 0f);
            return new Vector2(side * x, High[k] + 1.1f * Mathf.Sin(Round(z) * 2f + k * 1.3f + side));
        }

        void Walls()
        {
            Material low = Bare(0.36f), mid = Bare(0.48f), top = Bare(0.42f), dark = Bare(0.14f, 6f), stone = Bare(0.5f, 5f);
            Material bed = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.4f) * 0.38f, 0.05f, Surface.Rock, 18f);
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Sweep("Sounding Wall", Half, 60, z => { var p = new Vector2[Out.Length]; for (int k = 0; k < p.Length; k++) p[k] = WallAt(side, k, z); return p; }, new[] { low, mid, top }, (r, e) => e < 2 ? 0 : e < 8 ? 1 : 2, side);
            }
            Sweep("Bed", Half, 40, z => new[]
            {
                new Vector2(-22f, -20.5f), new Vector2(-12f, -22.6f + 0.6f * Mathf.Sin(Round(z) * 7f)), new Vector2(-4f + 3f * Mathf.Sin(Round(z) * 2f), -24.2f), new Vector2(5f + 3f * Mathf.Sin(Round(z) * 2f), -24.4f),
                new Vector2(13f, -22.8f + 0.6f * Mathf.Sin(Round(z) * 5f + 2f)), new Vector2(22f, -20.5f)
            }, new[] { bed }, (r, e) => 0, 1f);
            // Hollows the sound has bored, in clusters as they come: no two the same size.
            var pits = new Mesh[3][];
            for (int v = 0; v < 3; v++)
            {
                Sculpt rim = new Sculpt(), inside = new Sculpt();
                Quaternion lie = Quaternion.Euler(0f, 0f, 90f);
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.399f + v, r = 1.75f * Mathf.Sqrt(i), big = (0.55f + 1.35f * Hash(i, v + 20)) * (i == 0 ? 1.3f : 1f);
                    var at = new Vector3(0.12f * r, Mathf.Sin(a) * r * 1.5f, Mathf.Cos(a) * r);
                    rim.Lathe(new[] { new Vector2(big * 1.5f, -1.1f), new Vector2(big * 1.22f, 0.12f), new Vector2(big * 1.02f, 0.3f), new Vector2(big * 0.88f, 0.05f), new Vector2(big * 0.8f, -0.6f) }, 14, at, lie);
                    inside.Lathe(new[] { new Vector2(big * 0.82f, -0.5f), new Vector2(big * 0.5f, -0.9f), new Vector2(0f, -1f) }, 14, at, lie);
                }
                pits[v] = new[] { rim.Done("hollows"), inside.Done("hollow dark") };
                Smooth(0.5f, pits[v][0]);
            }
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 * 2f - 1f, z = (i + 0.6f * Hash(i, 24)) * Span / 16f;
                int k = 3 + (int)(4f * Hash(i, 25));
                Vector2 at = WallAt(side, k, z);
                Transform t = Node("Hollows", Vector3.zero);
                Transform face = Joint(t, new Vector3(at.x + side * 0.3f, at.y, 0f));
                face.localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);
                Part(face, "Rim", pits[i % 3][0], mid, Vector3.zero, Vector3.zero, Vector3.one);
                Part(face, "Inside", pits[i % 3][1], dark, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + z);
            }
            // Thin blades of rock left standing off the wall, that shiver as you go by.
            for (int v = 0; v < 2; v++)
            {
                Sculpt[] s = Sculpts(2);
                for (int n = 0; n < 5; n++) { float at = -6f + 3f * n, tall = 4f + 13f * Hash(n, v + 30), out_ = 16.6f + 1.8f * Hash(n, v + 31); Fin(s, u => new Vector3(out_ + 4.5f * u, -24f, at), u => tall * (1f - 0.35f * u) - 8f, u => 0.75f, 5, 9, n + v * 7 + 60, 0.35f); }
                Mesh[] made = Cast("Reeds", true, s);
                for (int i = 0; i < 5; i++) { Item it = Set("Stone Reeds", made, new[] { low, stone }, (i * 2 + v + 0.35f) * Span / 10f, 0f, (i + v) % 2 == 1); reeds.Add((it, it.T.localRotation, i + v * 0.4f)); }
            }
            // What the echo breaks off, on its way down the wall and at the foot of it.
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 * 2f - 1f;
                Item it = Tumble("Rockfall", Crag(i % 4 + 3, 1), stone, new Vector3(side * (15.2f + 1.4f * Hash(i, 34)), 0f, Back + (i + Hash(i, 35)) * Span / 16f), Vector3.one * (0.35f + 0.55f * Hash(i, 36)), i, 0f);
                falling.Add((it, Hash(i, 37)));
            }
            for (int i = 0; i < 22; i++)
            {
                float side = i % 2 * 2f - 1f, big = 1.2f + 2.6f * Hash(i, 40);
                Tumble("Boulder", Crag(i % 4 + 3, 2), i % 3 == 0 ? low : stone, new Vector3(side * (6f + 12f * Hash(i, 41)), -22f, Back + (i + 0.5f) * Span / 22f), new Vector3(big, big * 0.8f, big), i + 50, 0f);
            }
            for (int i = 0; i < 9; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * (4f + 9f * Hash(i, 44)), 14f, (i + 0.5f) * Span / 9f), new Vector3(0f, 0f, (Hash(i, 45) - 0.5f) * 26f), new Vector2(9f, 70f), 0.13f, t => t.Accent, 0.3f);
            for (int i = 0; i < 16; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (9f + 9f * Hash(i, 46)), -18f + 2f * Hash(i, 47), (i + 0.5f) * Span / 16f), Vector3.zero, new Vector2(11f, 3.6f), 0.3f, t => Color.Lerp(t.Fog, t.Rock, 0.5f), 0.4f);
        }

        Material Lit(Color of) => Ramp(t => Color.Lerp(t.Background, t.Fog, 0.45f) * 0.8f, t => Color.Lerp(t.Fog, of, 0.12f), t => Color.Lerp(t.Fog, of, 0.34f), t => Color.Lerp(t.Fog, of, 0.62f), t => Color.Lerp(of, t.Accent, 0.25f) * 0.95f);

        /// <summary>The landmark of the walls: a stack the sound has split to its waist, two prongs with the light standing between them.</summary>
        Transform Fork()
        {
            Transform place = Node("The Fork", Vector3.zero), on = Joint(place, new Vector3(0f, 0f, 0f));
            on.localScale = Vector3.one * 0.85f;
            Material ramp = Lit(new Color(0.52f, 0.46f, 0.66f));
            var sun = new Vector3(-0.7f, 0.5f, -0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                var prong = new Sculpt();
                Hull(prong, 30, 26, (l, k) =>
                {
                    float u = l / 29f, y = Mathf.Lerp(-48f, side > 0f ? 58f : 50f, u), a = k * Tunnel.TwoPi / 26f;
                    float wide = Mathf.Lerp(17f, 6.6f, Mathf.Pow(u, 0.6f)) + 1.3f * Mathf.Sin(y * 0.24f) + (u > 0.93f ? -28f * (u - 0.93f) : 0f), x = side * (Mathf.Lerp(9f, 11.5f, Ease(0.3f, 0.6f, u)) + 2f * Ease(0.75f, 1f, u));
                    float flute = 1f + 0.07f * Mathf.Sin(a * 5f + y * 0.05f) + 0.12f * Modelling.Noise(new Vector3(Mathf.Cos(a), y * 0.09f, Mathf.Sin(a)) * 1.6f, side + 5f);
                    return new Vector3(x + Mathf.Cos(a) * wide * 0.72f * flute, y, Mathf.Sin(a) * wide * 0.6f * flute);
                });
                Mesh m = prong.Done("prong");
                Smooth(0.4f, m);
                Transform t = Joint(on, Vector3.zero);
                Rocky(t, m, ramp, sun);
            }
            // The far canyon rims running back to it, one behind the other.
            for (int s = -1; s <= 1; s += 2)
                for (int n = 0; n < 2; n++)
                {
                    float side = s, from = n == 0 ? 34f : 23f, z = n == 0 ? 6f : 24f;
                    int seed = n * 3 + s;
                    Mesh rim = Modelling.Sheet("rim", 24, 14, (i, j) =>
                    {
                        float u = i / 24f, v = j / 14f, top = (n == 0 ? 27f : 40f) + 9f * Mathf.PerlinNoise(u * 5f + seed + 9f, 2f);
                        return new Vector3(side * (from + 90f * u + 5f * Mathf.PerlinNoise(v * 4f + seed + 20f, u * 4f) - 7f * Mathf.Sin(v * 9f) * (1f - u)), Mathf.Lerp(-46f, top, v), z + 9f * u + 4f * Mathf.PerlinNoise(u * 9f + 30f, v * 6f + seed + 30f));
                    }, Vector3.back);
                    Rocky(Joint(on, Vector3.zero), rim, ramp, sun, p => -0.12f - 0.08f * n);
                }
            Veil v2 = Before(place);
            v2.Glow(new Vector3(0f, 26f, 20f), new Vector3(34f, 96f, 1f), t => t.Accent * 0.5f);
            v2.Glow(new Vector3(0f, 20f, 26f), new Vector3(150f, 110f, 1f), t => Color.Lerp(t.Accent, t.Rock, 0.5f) * 0.2f);
            for (int i = 0; i < 6; i++) v2.Cloud(Look.CloudCard(i), false, new Vector3(-50f + 20f * i, -34f + 4f * Hash(i, 50), -12f), new Vector3(24f, 11f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Rock, 0.2f); c.a = 0.75f; return c; });
            return place;
        }

        // ---------------------------------------------------------------- the way into the organ

        Material[] basalt;

        void FallenPipes()
        {
            Transform g = Hole("Fallen Pipes", new[] { basalt[0], basalt[1] }, (a, u) => 15.4f + 1.6f * Uneven(a, u * 2f) + 2f * Mathf.Abs(u - 0.5f), a => 86f, -12f, 12f, 2.6f, (a, r, face) => face == 0 ? 0 : 1);
            Sculpt[] s = Sculpts(3);
            // They came down across one another and wedged: long columns lying at all angles round the way that was left.
            for (int i = 0; i < 46; i++)
            {
                float a = i * 2.399f, r = 20.5f + 26f * Hash(i, 60), lean = a + Mathf.PI * 0.5f + (Hash(i, 61) - 0.5f) * 0.7f, half = 6f + 8f * Hash(i, 62), z = (i % 2 == 0 ? -1f : 1f) * (12.4f + 3f * Hash(i, 63)), big = 1.4f + 0.9f * Hash(i, 64);
                Vector3 c = Around(a, r, z), way = new Vector3(Mathf.Cos(lean), Mathf.Sin(lean), 0.25f * (Hash(i, 65) - 0.5f));
                s[i % 3].Tube(new[] { c - way * half, c + way * half }, new[] { big, big * 0.97f }, 6);
            }
            for (int i = 0; i < 3; i++) On(g, basalt[i], s[i]);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Stone Organ

        void Organ()
        {
            basalt = new[] { Bare(0.36f, 7f), Bare(0.44f, 7f), Bare(0.52f, 7f) };
            Material back = Bare(0.24f, 15f), water = Solid(t => Color.Lerp(t.Background, t.Accent, 0.07f), 0.3f);
            water.SetFloat("_Smoothness", 0.9f);
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Sweep("Cavern", Half, 26, z =>
                {
                    float w = 3f * Mathf.Sin(Round(z) * 3f + side) + 1.5f * Mathf.Sin(Round(z) * 7f);
                    return new[] { new Vector2(side * (36f + w), -27f), new Vector2(side * (39f + w), -8f), new Vector2(side * (41f + w), 10f), new Vector2(side * (34f + w), 27f), new Vector2(side * 18f, 38f + w), new Vector2(0f, 42f + w) };
                }, new[] { back }, (r, e) => 0, side);
            }
            Sweep("Still Water", Half, 8, z => new[] { new Vector2(-40f, -22f), new Vector2(0f, -22.05f), new Vector2(40f, -22f) }, new[] { water }, (r, e) => 0, 1f);
            // Ranks of pipes, cut to length like an organ's: low by the water, and stepping up to the wall.
            var ranks = new Mesh[3][];
            for (int v = 0; v < 3; v++)
            {
                int seed = v * 13 + 70;
                Sculpt[] s = Sculpts(3);
                Pipes(s, new Vector3(28f, 0f, 0f), 1.75f, 5, -30f, (x, z) => x < -11.5f ? float.NaN : -17f + (v == 1 ? 1.5f : 1.95f) * (x + 11f) + 5f * Mathf.PerlinNoise(z * 0.24f + v * 5f + 9f, x * 0.2f + 7f) - 0.07f * z * z, seed);
                // Their mouths: a cut lip near the head of the nearer ones.
                ranks[v] = Cast("Pipe Rank", false, s);
            }
            for (int i = 0; i < 10; i++)
            {
                float z = (i + 0.3f) * Span / 10f;
                Set("Pipe Rank", ranks[i % 3], basalt, z, 0f, i % 2 == 1);
                Set("Hanging Rank", ranks[(i + 1) % 3], basalt, z + 9f, 180f, i % 2 == 0);
                if (i % 3 != 2) Set("Pipe Rank", ranks[(i + 2) % 3], basalt, z + 11f, 0f, i % 2 == 0);
            }
            // Drowned lengths of them, with rings going out over the water where drops fall.
            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 * 2f - 1f, x = side * (4f + 11f * Hash(i, 80));
                Transform t = Node("Drowned Pipe", Vector3.zero);
                Put(t, "Pipe", basalt[i % 3], s => s.Tube(new[] { new Vector3(x - 5f, -23.2f, -2f), new Vector3(x + 5f, -21.2f - 1.2f * Hash(i, 81), 3f) }, new[] { 1.5f, 1.45f }, 6));
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 12f);
            }
            for (int i = 0; i < 12; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * (22f + 8f * Hash(i, 82)), -2f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 4f * (Hash(i, 83) - 0.5f)), new Vector2(12f, 52f), 0.12f, t => t.Accent, 0.9f);
            for (int i = 0; i < 18; i++) Card(false, i, new Vector3(28f * (Hash(i, 84) - 0.5f) * 2f, -19.6f, (i + 0.5f) * Span / 18f), Vector3.zero, new Vector2(15f, 3f), 0.32f, t => Color.Lerp(t.Fog, t.Rock, 0.35f), 0.4f);
        }

        /// <summary>The landmark of the organ: the great rank across the end of the cavern, tallest at its shoulders, with a cold light behind its foot.</summary>
        Transform GreatRank()
        {
            Transform place = Node("Great Rank", Vector3.zero), on = Joint(place, new Vector3(0f, -4f, 0f));
            on.localScale = Vector3.one * 0.75f;
            Material ramp = Lit(new Color(0.42f, 0.56f, 0.6f));
            var s = new Sculpt();
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 25; i++)
                {
                    float x = -78f + 6.5f * i + (row % 2) * 3.2f, far = Mathf.Abs(x) / 78f;
                    // Two swelling flanks with a low place between, as a case of pipes is built.
                    float top = -30f + 6f * row + 52f * Mathf.Sin(Mathf.Clamp01(far * 1.25f + 0.1f) * Mathf.PI * 0.62f) + 7f * Hash(i, row + 90), hang = 78f - 12f * row - 34f * Mathf.Sin(far * 2.6f + 0.2f) - 9f * Hash(i, row + 94);
                    float z = 9f * row + 6f * far;
                    s.Tube(new[] { new Vector3(x, -48f, z), new Vector3(x, top, z) }, new[] { 3.6f, 3.5f }, 6);
                    if (row > 0 && hang > top + 9f) s.Tube(new[] { new Vector3(x, hang, z + 2f), new Vector3(x, 92f, z + 2f) }, new[] { 3.4f, 3.6f }, 6);
                }
            Rocky(Joint(on, Vector3.zero), s.Done("great rank"), ramp, new Vector3(0.6f, 0.55f, -0.55f), p => 0.16f * Mathf.InverseLerp(30f, -34f, p.y) * (1f - Mathf.Abs(p.x) / 90f));
            Veil v = Before(place);
            v.Glow(new Vector3(0f, 6f, 30f), new Vector3(90f, 80f, 1f), t => t.Accent * 0.4f);
            v.Glow(new Vector3(0f, -31f, -8f), new Vector3(120f, 20f, 1f), t => t.Accent * 0.2f);
            for (int i = 0; i < 7; i++) v.Cloud(Look.CloudCard(i), false, new Vector3(-66f + 22f * i, -33f + 3f * Hash(i, 98), -10f), new Vector3(26f, 9f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Rock, 0.22f); c.a = 0.7f; return c; });
            return place;
        }

        // ---------------------------------------------------------------- the way out

        Material[] dusk;

        void CaveMouth()
        {
            Transform g = Hole("Cave Mouth", dusk, (a, u) => 15.2f + 2.4f * Uneven(a, u * 1.5f + 4f) + 3.5f * u * Mathf.Max(0f, Mathf.Sin(a)), a => 84f, -13f, 13f, 3.4f, (a, r, face) => face == 0 ? 0 : 1);
            Sculpt[] s = Sculpts(2);
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0; i < 26; i++)
                {
                    float a = i * 2.399f + e, r = 24f + 30f * Hash(i, e + 100), big = 4f + 6f * Hash(i, e + 102);
                    s[i % 2].Lump(Around(a, r, e * 13f), new Vector3(big, big * 0.8f, 3.4f), Quaternion.Euler(0f, 0f, 90f * Hash(i, e + 104)), 0.22f, 12, 7);
                }
            On(g, dusk[0], s[0], true);
            On(g, dusk[1], s[1], true);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Listening Floor

        void Ripples()
        {
            dusk = new[] { Bare(0.3f, 15f), Bare(0.38f, 15f) };
            Material ground = Solid(t => Color.Lerp(t.Rock, t.Background, 0.3f) * 0.44f, 0.05f, Surface.Rock, 24f), slab = Bare(0.34f, 9f), edge = Bare(0.46f, 9f);
            // The ground as the last loud thing left it: long low ripples square across the way, dying out at the sides.
            Sweep("Listening Floor", Half, 132, z =>
            {
                float wave = 0.85f * Mathf.Sin(Round(z) * 11f) * (0.65f + 0.35f * Mathf.Sin(Round(z) * 2f));
                float[] x = { -150f, -88f, -56f, -34f, -20f, -9f, 0f, 9f, 20f, 34f, 56f, 88f, 150f };
                var p = new Vector2[x.Length];
                for (int k = 0; k < p.Length; k++) { float far = Mathf.Abs(x[k]); p[k] = new Vector2(x[k] + (far > 30f ? 4f * Mathf.Sin(Round(z) * 2f + k) : 0f), -22.5f + wave * Mathf.Exp(-far * 0.022f) + 10f * Ease(26f, 110f, far) + (far > 40f ? 2f * Mathf.Sin(Round(z) * 3f + k * 2f) : 0f)); }
                return p;
            }, new[] { ground }, (r, e) => 0, 1f);
            var slabs = new Mesh[4][];
            for (int v = 0; v < 4; v++)
            {
                float tall = 12f + 22f * Hash(v, 110), lean = 3f * (Hash(v, 111) - 0.3f), w = 3.5f + 3f * Hash(v, 112);
                Sculpt[] s = Sculpts(2);
                Fin(s, u => new Vector3(24f + w * 2f * u, -26f, lean * u), u => -24f + tall * (0.86f + 0.2f * Mathf.Sin(u * 2.4f + v)), u => 1.7f, 9, 12, v + 120, 0.55f);
                Fin(s, u => new Vector3(21f + 3f * u, -26f, 7f + 4f * u), u => -20f + 3f * Hash(v, 113), u => 1.4f, 5, 5, v + 130, 0.6f);
                slabs[v] = Cast("Standing Slab", true, s);
            }
            for (int i = 0; i < 9; i++) Set("Standing Slab", slabs[i % 4], new[] { slab, edge }, (i + 0.4f) * Span / 9f, 0f, i % 2 == 1);
            // More of them out in the dusk, so that the plain has depth.
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Far Slab", Vector3.zero);
                Transform j = Joint(t, new Vector3(side * (26f + 34f * Hash(i, 140)), 0f, 0f));
                j.localScale = new Vector3(1f, 0.8f + 0.4f * Hash(i, 141), 1f);
                for (int k = 0; k < 2; k++) Part(j, "Slab", slabs[(i + 1) % 4][k], k == 0 ? slab : edge, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + (i + 0.7f) * Span / 14f);
            }
            for (int i = 0; i < 20; i++)
            {
                float side = i % 2 * 2f - 1f, big = 0.7f + 1.8f * Hash(i, 144);
                Tumble("Stone", Crag(i % 4 + 3, 2), edge, new Vector3(side * (5f + 22f * Hash(i, 145)), -22.3f, Back + (i + 0.5f) * Span / 20f), new Vector3(big, big * 0.7f, big), i + 90, 0f);
            }
            for (int i = 0; i < 18; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (8f + 40f * Hash(i, 146)), -19f + 2f * Hash(i, 147), (i + 0.5f) * Span / 18f), Vector3.zero, new Vector2(20f, 3.6f), 0.3f, t => Color.Lerp(t.Fog, t.Accent, 0.12f), 0.3f);
        }

        /// <summary>The landmark of the floor: a cliff that has been spoken to for so long that it has worn to a dish.</summary>
        Transform Dish()
        {
            Transform on = Node("The Dish", Vector3.zero);
            Material ramp = Ramp(t => t.Background * 0.8f, t => Color.Lerp(t.Background, t.Fog, 0.75f), t => Color.Lerp(t.Fog, new Color(0.4f, 0.27f, 0.25f), 0.35f), t => Color.Lerp(t.Fog, new Color(0.56f, 0.37f, 0.3f), 0.6f), t => Color.Lerp(new Color(0.62f, 0.4f, 0.3f), t.Accent, 0.35f) * 0.85f);
            const float wide = 38f, mid = 12f;
            Mesh cliff = Modelling.Sheet("dish cliff", 112, 60, (i, j) =>
            {
                float x = Mathf.Lerp(-150f, 150f, i / 112f), v = j / 60f;
                float top = 66f - 30f * Ease(50f, 150f, Mathf.Abs(x + 12f)) + 9f * (Mathf.PerlinNoise(x * 0.05f + 40f, 3f) - 0.5f) + 5f * (Mathf.PerlinNoise(x * 0.17f + 40f, 9f) - 0.5f), y = Mathf.Lerp(-34f, top, v);
                float r = Mathf.Sqrt(x * x + (y - mid) * (y - mid)) / wide, bowl = r < 1f ? 21f * (1f - r * r) : 0f, lip = 3f * Mathf.Exp(-(r - 1.04f) * (r - 1.04f) * 160f);
                float rough = (r < 1f ? 0.12f : 1f) * (5f * Modelling.Noise(new Vector3(x * 0.045f, y * 0.03f, 0f), 60f) + 2.4f * Modelling.Noise(new Vector3(x * 0.15f, y * 0.05f, 0f), 80f));
                return new Vector3(x, y, 8f + bowl - lip + rough + 10f * v * v + (Mathf.Abs(x) > 90f ? 0.12f * (Mathf.Abs(x) - 90f) : 0f));
            }, Vector3.back);
            Rocky(Joint(on, Vector3.zero), cliff, ramp, new Vector3(-0.72f, 0.42f, -0.5f), p => { float r = Mathf.Sqrt(p.x * p.x + (p.y - mid) * (p.y - mid)) / wide; return -0.1f - 0.16f * Ease(1f, 0.2f, r); });
            // Rock it threw down when it was cut, at its foot.
            for (int i = 0; i < 9; i++)
            {
                Transform t = Joint(on, new Vector3(-96f + 24f * i + 9f * Hash(i, 150), -30f, 2f - 5f * Hash(i, 151)));
                t.localScale = new Vector3(8f + 7f * Hash(i, 152), 5f + 6f * Hash(i, 153), 4f);
                Rocky(t, Crag(i % 3 + 11, 3), ramp, new Vector3(-0.72f, 0.42f, -0.5f), p => -0.1f);
            }
            Veil v2 = Before(on);
            v2.Glow(new Vector3(-86f, 40f, 40f), new Vector3(190f, 90f, 1f), t => t.Accent * 0.2f);
            for (int i = 0; i < 8; i++) v2.Cloud(Look.CloudCard(i), false, new Vector3(-98f + 28f * i, -31f + 3f * Hash(i, 154), -9f), new Vector3(30f, 9f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Accent, 0.08f); c.a = 0.7f; return c; });
            return on;
        }
    }
}
