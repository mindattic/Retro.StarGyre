using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 41, Frostfall (RSG-T280): two million people under the ice. The Locked Harbour, ships and cranes held fast in a
    /// frozen sea with whole streets alight below it. Down a shaft
    /// in the ice to the Streets Under, a drowned city roofed with ice, its windows lit. And up again under an arch to the
    /// Aurora Flats, black ice with the lights coming down on to it either side; dark and green, for Rimeclaw is white.
    /// </summary>
    public sealed class Frostfall : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<Frostfall>(41);

        static readonly Color Kindled = new Color(1f, 0.72f, 0.36f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Locked Harbour", Build = Harbour, Up = 1f,
                Look = t =>
                {
                    t.Rock = new Color(0.52f, 0.6f, 0.68f); t.Accent = new Color(0.72f, 0.88f, 1f);
                    t.Fog = new Color(0.19f, 0.25f, 0.32f); t.Background = new Color(0.085f, 0.12f, 0.18f);
                    t.FogStart = 30f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 38f, Pale = 0.25f, From = 185f, To = 350f }
            },
            new District
            {
                Name = "The Streets Under", From = 0.3f, Gate = Shaft, Build = Streets, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.3f, 0.43f, 0.47f); t.Accent = new Color(0.3f, 0.72f, 0.78f);
                    t.Fog = new Color(0.028f, 0.085f, 0.105f); t.Background = new Color(0.008f, 0.027f, 0.038f);
                    t.FogStart = 24f; t.FogEnd = 146f;
                },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.2f, Size = 22f }
            },
            new District
            {
                Name = "The Aurora Flats", From = 0.62f, Gate = IceArch, Build = Flats, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.25f, 0.33f, 0.37f); t.Accent = new Color(0.3f, 1f, 0.66f);
                    t.Fog = new Color(0.026f, 0.062f, 0.07f); t.Background = new Color(0.007f, 0.016f, 0.03f);
                    t.FogStart = 42f; t.FogEnd = 186f;
                },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.22f, Size = 40f, From = 195f, To = 350f }
            }
        };

        Material iceDeep, iceMid, icePale, snow, hull, iron, lit;

        void Paints(float bright)
        {
            iceDeep = Solid(t => Color.Lerp(t.Rock * 0.3f, new Color(0.03f, 0.1f, 0.15f), 0.5f) * bright, 0.08f, Surface.Ice, 14f);
            iceMid = Solid(t => Color.Lerp(t.Rock, new Color(0.2f, 0.4f, 0.5f), 0.4f) * 0.4f * bright, 0.09f, Surface.Ice, 13f);
            icePale = Solid(t => t.Rock * 0.5f * bright, 0.09f, Surface.Ice, 16f);
            snow = Solid(t => Color.Lerp(t.Rock, Color.white, 0.15f) * 0.62f * bright, 0.1f);
            snow.SetFloat("_Smoothness", 0.1f);
            iron = Solid(t => Color.Lerp(t.Rock, new Color(0.2f, 0.17f, 0.16f), 0.7f) * 0.5f, 0.05f, Surface.Plate, 5f);
            hull = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.12f, 0.09f), 0.72f) * 0.55f, 0.06f, Surface.Plate, 8f);
            lit = Shine(t => Kindled * 1.25f);
        }

        /// <summary>Broken plates of ice shoved up over one another.</summary>
        static void Ridge(Sculpt ice, Sculpt white, Vector3 at, float size, int plates, int seed)
        {
            for (int i = 0; i < plates; i++)
            {
                float a = 360f * Hash(i, seed), tip = 24f + 46f * Hash(i, seed + 1), big = size * (0.5f + 0.7f * Hash(i, seed + 2));
                Quaternion q = Quaternion.Euler(-tip, a, 14f * (Hash(i, seed + 3) - 0.5f));
                Vector3 c = at + new Vector3((Hash(i, seed + 4) - 0.5f) * size * 1.7f, size * 0.22f * i / plates, (Hash(i, seed + 5) - 0.5f) * size * 2f);
                Ashlar(ice, c, new Vector3(big * 1.3f, big * 0.32f, big * 1.5f), q, seed + i * 5);
                if (i % 2 == 0) white.Lump(c + q * new Vector3(0f, big * 0.18f, -big * 0.2f), new Vector3(big * 0.55f, big * 0.12f, big * 0.6f), q, 0.12f, 9, 4);
            }
        }

        // ---------------------------------------------------------------- the Locked Harbour

        async void Harbour()
        {
            Paints(1f);
            Material under = Shine(t => Color.Lerp(Kindled, new Color(0.3f, 0.5f, 0.6f), 0.35f) * 0.6f);
            // Black ice blown clear along the middle, drifts of snow lying either side of it.
            Sweep("Frozen Sea", Half, 44, z =>
            {
                float a = 3f * Mathf.Sin(Round(z) * 2f) + 1.3f * Mathf.Sin(Round(z) * 5f), b = 4f * Mathf.Sin(Round(z) * 3f + 1f);
                return new[] { new Vector2(-150f, -14f), new Vector2(-70f + b, -17.5f), new Vector2(-34f - b, -19.6f), new Vector2(-19f + a, -21f), new Vector2(-14.5f + a, -22f) };
            }, new[] { snow }, (r, e) => 0, 1f);
            Sweep("Frozen Sea", Half, 44, z =>
            {
                float a = 3f * Mathf.Sin(Round(z) * 2f + 2f) + 1.3f * Mathf.Sin(Round(z) * 6f), b = 4f * Mathf.Sin(Round(z) * 3f + 4f);
                return new[] { new Vector2(14.5f + a, -22f), new Vector2(19f + a, -20.8f), new Vector2(36f + b, -19.4f), new Vector2(74f - b, -17.5f), new Vector2(150f, -14f) };
            }, new[] { snow }, (r, e) => 0, 1f);
            Sweep("Black Ice", Half, 8, z => new[] { new Vector2(-19f, -22.1f), new Vector2(0f, -22.15f), new Vector2(19f, -22.1f) }, new[] { iceDeep }, (r, e) => 0, 1f);
            // The streets beneath: rows of small lights with gaps in them, and the glow of whole quarters.
            for (int v = 0; v < 2; v++)
            {
                await Slices.Breath;
                int seed = 200 + v * 9;
                var s = new Sculpt();
                for (int street = 0; street < 4; street++)
                {
                    float x = -11f + 7f * street + 1.5f * Hash(street, seed), slant = 0.12f * (Hash(street, seed + 1) - 0.5f);
                    for (int i = 0; i < 16; i++) if (Hash(street * 20 + i, seed + 2) > 0.35f) for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(x + slant * (i - 8) * 1.4f + k * 0.75f, -22.02f, (i - 7.5f) * 1.45f), new Vector3(0.2f, 0.06f, 0.42f));
                }
                for (int i = 0; i < 11; i++) if (Hash(i, seed + 3) > 0.3f) s.Box(new Vector3(-12f + 2.4f * i, -22.02f, 1.2f * v), new Vector3(0.42f, 0.06f, 0.2f));
                Mesh streets = s.Done("streets");
                for (int i = 0; i < 4; i++) { Transform t = Node("Streets Under The Ice", Vector3.zero); Part(t, "Lights", streets, under, Vector3.zero, Vector3.zero, Vector3.one); Stand(t, 0f, 0f, Back + (i * 2 + v + 0.5f) * Span / 8f); }
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3(16f * (Hash(i, 210) - 0.5f), -21.2f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(26f, 5.5f), 0.2f, t => Kindled, 0.4f);

            var ridges = new Mesh[3][];
            await Slices.Breath;
            for (int v = 0; v < 3; v++) { Sculpt[] s = Sculpts(2); Ridge(s[0], s[1], new Vector3(21f + 2f * v, -20.5f, 0f), 4.2f, 9, v * 11 + 220); Ridge(s[0], s[1], new Vector3(31f, -19f, 4f), 5.5f, 7, v * 11 + 225); ridges[v] = Cast("Pressure Ridge", false, s); }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Set("Pressure Ridge", ridges[i % 3], new[] { icePale, snow }, (i + 0.5f) * Span / 12f, 0f, i % 2 == 1);

            var boats = new[] { Trawler(0), Trawler(1) };
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Locked Ship", Vector3.zero);
                Transform j = Joint(t, new Vector3(side * (31f + 9f * Hash(i, 230)), -19.4f, 0f));
                j.localRotation = Quaternion.Euler(-4f + 7f * Hash(i, 231), side * (14f + 26f * Hash(i, 232)), side * -(5f + 11f * Hash(i, 233)));
                Material[] m = { hull, iron, snow, lit };
                for (int k = 0; k < 4; k++) if (k < 3 || i % 3 == 0) Part(j, "Ship", boats[i / 2 % 2][k], m[k], Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + (i + 0.3f) * Span / 6f);
            }
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Harbour Crane", Vector3.zero);
                Put(t, "Crane", iron, s =>
                {
                    float x = side * 40f;
                    for (int k = 0; k < 4; k++) s.Beam(new Vector3(x + (k % 2 - 0.5f) * 9f, -22f, (k / 2 - 0.5f) * 9f), new Vector3(x + (k % 2 - 0.5f) * 3.6f, 4f, (k / 2 - 0.5f) * 3.6f), 0.7f);
                    Lattice(s, new Vector3(x, 3f, 0f), new Vector3(x, 15f, 0f), 3.4f, 3.4f, 0.45f, 4);
                    Lattice(s, new Vector3(x + side * 11f, 13f, 0f), new Vector3(x - side * 15f, 21f + 4f * Hash(i, 236), 0f), 2.2f, 2.2f, 0.38f, 9);
                    s.Box(new Vector3(x + side * 11f, 12f, 0f), new Vector3(4f, 4f, 3f)).Beam(new Vector3(x, 21f, 0f), new Vector3(x - side * 14f, 22f, 0f), 0.2f).Beam(new Vector3(x, 15f, 0f), new Vector3(x, 21f, 0f), 0.5f).Beam(new Vector3(x, 21f, 0f), new Vector3(x + side * 11f, 13f, 0f), 0.2f);
                });
                Put(t, "Snow", snow, s => { s.Lump(new Vector3(side * 51f, 14.2f, 0f), new Vector3(2.2f, 0.5f, 1.7f), Quaternion.identity, 0.1f, 9, 4); for (int k = 0; k < 6; k++) { float x = side * (27f + 4f * k); s.Tube(new[] { new Vector3(x, 14f, 1f), new Vector3(x, 11f - 3f * Hash(k, i + 237), 1f) }, new[] { 0.35f, 0f }, 5); } });
                Light(t, new Vector3(side * 40f, 21.6f, 0f), 0.7f, new Color(1f, 0.24f, 0.14f), i * 0.3f, 0.4f);
                Stand(t, 0f, 0f, Back + (i + 0.75f) * Span / 4f);
            }
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (12f + 34f * Hash(i, 240)), -17f + 5f * Hash(i, 241), (i + 0.5f) * Span / 20f), new Vector3(0f, 0f, 14f * (Hash(i, 242) - 0.5f)), new Vector2(20f, 4.5f), 0.34f, t => Color.Lerp(t.Fog, t.Rock, 0.45f) * 1.2f, 0.6f);
            Flecks(Shine(t => t.Accent * 0.7f), 14, 34, 0.09f, 14.5f, 38f, 9f, 6f);
        }

        /// <summary>A ship of the ice ports, 26 long, bow at +z: hull, upper works, the snow lying on it, a lit bridge.</summary>
        static Mesh[] Trawler(int kind)
        {
            Sculpt[] s = Sculpts(4);
            float[] z = { -13f, -11f, -4f, 4f, 9f, 13f }, w = { 3.2f, 4f, 4.4f, 4.1f, 2.7f, 0.3f }, deck = { 3.6f, 3.2f, 2.7f, 3f, 4.1f, 5.6f };
            Hull(s[0], 6, 8, (l, k) =>
            {
                float side = k < 4 ? 1f : -1f;
                int e = k < 4 ? k : 7 - k;
                return new Vector3(side * w[l] * (e == 0 ? 1f : e == 1 ? 0.96f : e == 2 ? 0.7f : 0.2f), e == 0 ? deck[l] + 0.9f : e == 1 ? 0.6f : e == 2 ? -2f : -3.4f, z[l] - (e > 1 && l == 5 ? 1.8f : 0f));
            });
            float at = kind == 0 ? -7f : 3f;
            s[1].Box(new Vector3(0f, 5.6f, at), new Vector3(5.4f, 4.4f, 5f)).Box(new Vector3(0f, 8.9f, at + 0.4f), new Vector3(4.4f, 2.4f, 3.6f)).Box(new Vector3(0f, 10.3f, at + 0.4f), new Vector3(5f, 0.3f, 4.2f));
            s[1].Tube(new[] { new Vector3(0f, 7f, at - 3.4f), new Vector3(0f, 11.5f, at - 4f) }, new[] { 1.1f, 1f }, 10).Tube(new[] { new Vector3(0f, 10f, at), new Vector3(0f, 17f, at) }, new[] { 0.28f, 0.16f }, 6);
            float mast = kind == 0 ? 5f : -7f;
            s[1].Tube(new[] { new Vector3(0f, 3f, mast), new Vector3(0f, 14f, mast) }, new[] { 0.4f, 0.24f }, 6).Beam(new Vector3(0f, 5f, mast), new Vector3(3.4f, 11.5f, mast + 4.4f), 0.26f).Beam(new Vector3(0f, 14f, mast), new Vector3(3.4f, 11.5f, mast + 4.4f), 0.1f).Beam(new Vector3(0f, 14f, mast), new Vector3(0f, 16f, at), 0.1f);
            s[2].Lump(new Vector3(0f, 10.5f, at + 0.4f), new Vector3(2.4f, 0.5f, 2f), Quaternion.identity, 0.1f, 9, 4).Lump(new Vector3(0f, 3.6f, mast + 1f), new Vector3(3.2f, 1f, 4f), Quaternion.identity, 0.15f, 10, 5).Lump(new Vector3(2.4f, -0.6f, 1f), new Vector3(4f, 1.7f, 9f), Quaternion.Euler(0f, 8f, 0f), 0.2f, 12, 5);
            for (int k = 0; k < 5; k++) s[3].Box(new Vector3(-1.6f + 0.8f * k, 9f, at + 2.25f), new Vector3(0.55f, 0.6f, 0.1f)).Box(new Vector3((k % 2 * 2 - 1) * 2.25f, 9f, at - 1f + 0.6f * k), new Vector3(0.1f, 0.6f, 0.45f));
            var m = new Mesh[4];
            for (int i = 0; i < 4; i++) m[i] = s[i].Done("trawler");
            return m;
        }

        // ---------------------------------------------------------------- the way down

        async void Shaft()
        {
            Transform g = Hole("Ice Shaft", new[] { iceDeep, iceMid, icePale }, (a, u) => 15f + 1.7f * Uneven(a, u * 2f + 7f) + 1.5f * Mathf.Abs(u - 0.5f), a => 86f, -14f, 14f, 3f, (a, r, face) => face == 0 ? 0 : r < 27f ? 1 : 2);
            Sculpt[] s = Sculpts(2);
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0; i < 24; i++)
                {
                    float a = i * 2.399f + e * 0.7f, r = 26f + 28f * Hash(i, e + 270), big = 5f + 5f * Hash(i, e + 272);
                    Ashlar(s[i % 2], Around(a, r, e * 14.5f), new Vector3(big * 1.5f, big, 5f), Quaternion.Euler(12f * (Hash(i, e + 274) - 0.5f), 12f * (Hash(i, e + 276) - 0.5f), 180f * Hash(i, e + 278)), i * 3);
                }
            On(g, iceMid, s[0]);
            On(g, icePale, s[1]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Streets Under

        async void Streets()
        {
            Paints(0.85f);
            Material wall = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.32f, 0.33f), 0.5f) * 0.42f, 0.05f, Surface.Plate, 9f), trim = Solid(t => t.Rock * 0.55f, 0.06f, Surface.Plate, 7f), dark = Solid(t => t.Background * 0.6f, 0.02f);
            Material warm = Shine(t => Kindled * 0.95f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // The roof of ice comes down behind the rows of houses.
                Sweep("Ice Roof", Half, 34, z =>
                {
                    float a = 3f * Mathf.Sin(Round(z) * 3f + side) + 1.6f * Mathf.Sin(Round(z) * 8f + side * 2f), b = 2.2f * Mathf.Sin(Round(z) * 5f + 2f);
                    return new[] { new Vector2(side * (72f + a), -40f), new Vector2(side * (68f + a), -8f), new Vector2(side * (58f + b), 10f), new Vector2(side * (41f + a), 23f + b), new Vector2(side * (22f + b), 30f + a), new Vector2(side * 9f, 30f + b), new Vector2(0f, 32f + a) };
                }, new[] { iceDeep, iceMid }, (r, e) => e < 3 ? 0 : 1, side);
            }
            Sweep("Frozen Street", Half, 26, z => new[] { new Vector2(-72f, -31f), new Vector2(-24f, -26f), new Vector2(-11f, -24f), new Vector2(2f * Mathf.Sin(Round(z) * 3f), -24.6f), new Vector2(11f, -24f), new Vector2(24f, -26f), new Vector2(72f, -31f) }, new[] { iceDeep }, (r, e) => 0, 1f);
            var towers = new Mesh[4][];
            for (int v = 0; v < 4; v++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(5);
                int storeys = 5 + (v * 3 + 1) % 4, bays = 3 + v % 2;
                float w = 11f + 3f * Hash(v, 280), d = 12f, high = 4.6f;
                var foot = new Vector3(21.5f + w * 0.5f, -31f, 0f);
                Tower(new[] { s[0], s[1], s[2] }, foot, Quaternion.identity, w, d, storeys, high, bays, v * 17 + 281);
                // Windows still lit, on the faces you can see.
                for (int f = 1; f < storeys; f++)
                {
                    float k = Mathf.Pow(0.955f, f);
                    for (int b = 0; b < bays; b++)
                        for (int face = 0; face < 2; face++)
                        {
                            if (Hash(f * 11 + b * 3 + face, v + 284) > 0.44f) continue;
                            float run = ((b + 0.5f) / bays - 0.5f) * ((face == 0 ? d : w) * k - 0.9f), y = foot.y + (f + 0.55f) * high;
                            if (face == 0) s[3].Box(new Vector3(foot.x - w * k * 0.5f + 0.7f, y, run), new Vector3(0.12f, 1.9f, 1.4f));
                            else s[3].Box(new Vector3(foot.x + run, y, -d * k * 0.5f + 0.7f), new Vector3(1.4f, 1.9f, 0.12f));
                        }
                }
                float top = foot.y + storeys * high;
                s[4].Lump(new Vector3(foot.x, top + 0.4f, 0f), new Vector3(w * 0.52f, 1.6f, d * 0.52f), Quaternion.identity, 0.14f, 14, 5);
                // Ice down the corner of it, where it ran and set.
                for (int i = 0; i < 7; i++) { float y = top - 1f - 3.6f * i * Hash(i, v + 286); s[4].Tube(new[] { new Vector3(foot.x - w * 0.42f + 1.9f * i * w / 13f, y + 1f, -d * 0.44f), new Vector3(foot.x - w * 0.42f + 1.9f * i * w / 13f, y - 3f - 4f * Hash(i, v + 287), -d * 0.47f) }, new[] { 0.6f, 0f }, 6); }
                towers[v] = Cast("Drowned House", false, s);
            }
            Material[] of = { wall, trim, dark, warm, snow };
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Set("Drowned House", towers[(i * 3 + i / 4) % 4], of, (i + 0.5f) * Span / 14f, 0f, i % 2 == 1);
            // A second row behind, seen between.
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Far House", Vector3.zero);
                Transform j = Joint(t, new Vector3(side * 17f, 3f + 5f * Hash(i, 290), 0f));
                if (side < 0f) j.localRotation = Quaternion.Euler(0f, 180f, 0f);
                for (int k = 0; k < 4; k++) Part(j, "House", towers[(i + 2) % 4][k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + i * Span / 10f);
            }
            // Great icicles let down from the roof, and lamps on wires across the street that somebody still tends.
            var fangs = new Mesh[2][];
            for (int v = 0; v < 2; v++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(1);
                for (int i = 0; i < 9; i++)
                {
                    float x = -21f + 5f * i + 2f * Hash(i, v + 292), len = 3f + 9f * Hash(i, v + 293) * (Mathf.Abs(x) > 13f ? 1.5f : 0.7f), z = 7f * (Hash(i, v + 294) - 0.5f), big = 0.8f + 1.1f * Hash(i, v + 295);
                    s[0].Tube(new[] { new Vector3(x, 33f, z), new Vector3(x, 28f, z), new Vector3(x + 0.3f, 28f - len * 0.55f, z), new Vector3(x + 0.2f, 28f - len, z) }, new[] { big * 1.9f, big, big * 0.55f, 0f }, 8);
                }
                fangs[v] = Cast("Great Icicles", true, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Set("Great Icicles", fangs[i % 2], new[] { icePale }, (i + 0.2f) * Span / 9f, 0f, i % 4 > 1);
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform t = Node("Street Wire", Vector3.zero);
                Put(t, "Wire", iron, s => Cable(s, new Vector3(-24f, 18.5f, 0f), new Vector3(24f, 19.5f, 0f), 2.4f, 0.14f));
                for (int k = -1; k <= 1; k++) Light(t, new Vector3(9f * k + 2f, 16f + 0.02f * k * k * 81f, 0f), 0.55f, Kindled * 0.8f, i * 0.17f + k, 0.02f);
                Stand(t, 0f, 0f, Back + (i + 0.6f) * Span / 6f);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 22f, -10f + 8f * Hash(i, 298), (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(20f, 24f), 0.11f, t => Kindled, 0.3f);
            await Slices.Breath;
            for (int i = 0; i < 18; i++) Card(false, i, new Vector3(50f * (Hash(i, 299) - 0.5f), -21f + 2f * Hash(i, 300), (i + 0.5f) * Span / 18f), Vector3.zero, new Vector2(16f, 3.4f), 0.32f, t => Color.Lerp(t.Fog, t.Rock, 0.3f), 0.4f);
        }

        // ---------------------------------------------------------------- the way up

        async void IceArch()
        {
            Transform g = Hole("Ice Arch", new[] { iceDeep, iceMid }, (a, u) => 15.4f + 2f * Uneven(a, u * 1.5f + 3f), a => 78f + 6f * Mathf.Sin(a * 3f), -12f, 12f, 3.6f, (a, r, face) => face == 0 ? 0 : 1);
            Sculpt[] s = Sculpts(2);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                for (int i = 0; i < 9; i++) Ridge(s[0], s[1], new Vector3(-48f + 12f * i, -24f, e * 14f), 5f, 5, i * 7 + e + 330);
                for (int i = 0; i < 26; i++)
                {
                    float x = -38f + 3f * i + Hash(i, e + 334), y = 23f + 8f * Hash(i, e + 335) + 0.006f * x * x, len = 2f + 5.5f * Hash(i, e + 336) * Hash(i, e + 337) * 2f, big = 0.5f + 0.7f * Hash(i, e + 338);
                    if (Hash(i, e + 339) < 0.35f) continue;
                    s[1].Tube(new[] { new Vector3(x, y + 3f, e * 14f), new Vector3(x, y, e * 14.4f), new Vector3(x, y - len, e * 14.4f) }, new[] { big * 1.6f, big, 0f }, 7);
                }
            }
            On(g, iceMid, s[0]);
            On(g, snow, s[1]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Aurora Flats

        async void Flats()
        {
            Paints(0.62f);
            Material black = Solid(t => Color.Lerp(t.Background, t.Rock, 0.16f), 0.12f, Surface.Ice, 30f);
            black.SetFloat("_Smoothness", 0.9f);
            Sweep("Black Flats", Half, 10, z => new[] { new Vector2(-60f, -22.4f), new Vector2(0f, -22.5f), new Vector2(60f, -22.4f) }, new[] { black }, (r, e) => 0, 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // Snow the wind has laid in long tails, and the ground coming up to the mountains.
                Sweep("Snowfield", Half, 44, z =>
                {
                    float a = 5f * Mathf.Sin(Round(z) * 2f + side) + 2f * Mathf.Sin(Round(z) * 5f + side), b = 6f * Mathf.Sin(Round(z) * 3f + 1f);
                    return new[] { new Vector2(side * (24f + a), -22.6f), new Vector2(side * (27f + a), -21.8f), new Vector2(side * (35f + a), -20.6f + 0.12f * b), new Vector2(side * (52f + b), -20f), new Vector2(side * (80f + b), -14f + 0.4f * b), new Vector2(side * 120f, -3f + 0.8f * b), new Vector2(side * 160f, 6f) };
                }, new[] { snow }, (r, e) => 0, side);
            }
            var ridges = new Mesh[3][];
            await Slices.Breath;
            for (int v = 0; v < 3; v++) { Sculpt[] s = Sculpts(2); Ridge(s[0], s[1], new Vector3(24f + 3f * v, -21.6f, 0f), 4.6f, 9, v * 13 + 340); ridges[v] = Cast("Rafted Ice", false, s); }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Set("Rafted Ice", ridges[i % 3], new[] { iceMid, snow }, (i + 0.5f) * Span / 9f, 0f, i % 2 == 1);
            // Marker poles along the ice road, bent by the wind, a green lamp on some.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = side * 17f, lean = 1.2f + 1.5f * Hash(i, 350);
                Transform t = Node("Ice Road Marker", Vector3.zero);
                Put(t, "Pole", iron, s => s.Tube(new[] { new Vector3(x, -23f, 0f), new Vector3(x + side * lean * 0.3f, -17f, 0f), new Vector3(x + side * lean, -11.5f, 0f) }, new[] { 0.22f, 0.18f, 0.12f }, 6).Box(new Vector3(x + side * lean * 0.9f, -12.4f, 0f), new Vector3(0.1f, 1.4f, 2f)));
                if (i % 3 == 0) Light(t, new Vector3(x + side * lean, -11.2f, 0f), 0.4f, new Color(0.3f, 1f, 0.66f), i * 0.13f, 0.3f);
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 12f);
            }
            // The light of the sky, standing far to the sides and lying on the ice.
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * (44f + 16f * Hash(i, 352)), 30f + 10f * Hash(i, 353), (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, 24f * (Hash(i, 354) - 0.5f)), new Vector2(17f, 76f), 0.16f, t => i % 3 == 0 ? Color.Lerp(t.Accent, new Color(0.7f, 0.3f, 1f), 0.6f) : t.Accent, 0.5f + 0.1f * i);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Card(true, i, new Vector3(30f * (Hash(i, 356) - 0.5f), -21.6f, (i + 0.5f) * Span / 8f), Vector3.zero, new Vector2(34f, 5f), 0.12f, t => t.Accent, 0.6f);
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (10f + 34f * Hash(i, 358)), -20f + 1.5f * Hash(i, 359), (i + 0.5f) * Span / 16f), Vector3.zero, new Vector2(24f, 2.6f), 0.32f, t => Color.Lerp(t.Fog, t.Rock, 0.3f), 0.5f);
            Flecks(Shine(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.8f), 10, 22, 0.07f, 14.5f, 36f, 6f, 7f);
            // The aurora, let down on to the ice along either side: you fly down between its folds.
            if (veil == null) { veil = Look.Cloud(Color.white, true); veil.SetTexture("_BaseMap", Texture2D.whiteTexture); }
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                Transform t = Node("Aurora", Vector3.zero);
                float side = i % 2 * 2f - 1f;
                MeshRenderer r = Part(t, "Curtain", Curtain(i * 13 + 5, 76f, 56f), veil, new Vector3(side * (40f + 8f * Hash(i, 360)), -14f, -14f), new Vector3(0f, 90f + 14f * side, 0f), Vector3.one).GetComponent<MeshRenderer>();
                curtains.Add((Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 5f), r));
            }
        }

        /// <summary>A curtain of light: a strip let down in folds, bright along its hem and thinning upward.</summary>
        static Mesh Curtain(int seed, float wide, float tall)
        {
            const int along = 70, up = 7;
            var v = new Vector3[(along + 1) * (up + 1)];
            var c = new Color[v.Length];
            var uv = new Vector2[v.Length];
            var t = new int[along * up * 6];
            for (int i = 0; i <= along; i++)
                for (int j = 0; j <= up; j++)
                {
                    float u = i / (float)along, h = j / (float)up, fold = Mathf.PerlinNoise(u * 15f + seed, 3.7f), hem = 9f * Mathf.Sin(u * 5f + seed) + 5f * Mathf.PerlinNoise(u * 9f + seed, 8f);
                    int n = i * (up + 1) + j;
                    v[n] = new Vector3((u - 0.5f) * wide + 6f * Mathf.Sin(u * 11f + seed) + 5f * h, hem + tall * h * (0.7f + 0.5f * fold), 7f * Mathf.Sin(u * 8f + seed));
                    float body = (j == 0 ? 0f : Mathf.Pow(1f - h, 1.7f)) * (0.2f + 0.95f * fold * fold) * Ease(0f, 0.14f, u) * Ease(1f, 0.86f, u);
                    c[n] = Color.Lerp(new Color(0.75f, 1f, 0.8f), new Color(0.7f, 0.35f, 1f), h * 1.1f);
                    c[n].a = body;
                    uv[n] = new Vector2(0.25f + 0.02f * i, 0.5f);
                    if (i == along || j == up) continue;
                    int k = (i * up + j) * 6, a = n, b = n + 1, d = n + up + 1, e = d + 1;
                    t[k] = a; t[k + 1] = b; t[k + 2] = e; t[k + 3] = a; t[k + 4] = e; t[k + 5] = d;
                }
            var m = new Mesh { name = "aurora", vertices = v, colors = c, uv = uv, triangles = t };
            m.RecalculateNormals();
            return m;
        }

        readonly List<(Item It, MeshRenderer R)> curtains = new List<(Item, MeshRenderer)>();
        static Material veil;

        protected override void Stir(float dt)
        {
            for (int i = 0; i < curtains.Count; i++)
            {
                (Item it, MeshRenderer r) = curtains[i];
                if (!it.T.gameObject.activeSelf) continue;
                // They come up out of the dark ahead, and are gone again overhead.
                float z = it.Pos.z;
                Color c = Color.Lerp(it.Home.Seen.Accent, new Color(0.45f, 0.5f, 1f), i % 3 == 1 ? 0.6f : 0f) * ((0.4f + 0.1f * Mathf.Sin(Clock * (0.31f + 0.05f * i) + i * 2f)) * Ease(176f, 110f, z) * Ease(-24f, 40f, z));
                c.a = 1f;
                Look.Fade(r, c, Color.black, 0.999f);
                it.T.localPosition += new Vector3(4f * Mathf.Sin(Clock * 0.13f + i * 2f), 0f, 0f);
            }
        }
    }
}
