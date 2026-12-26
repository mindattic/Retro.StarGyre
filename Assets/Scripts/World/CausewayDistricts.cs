using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 23, Sunken Causeway (RSG-T278). The Causeway itself, standing on its piers on one hand and down in the silt on the other,
    /// with everything that was on it still on it, and the towers that carried it, half their cables gone; out of the transit tunnel (Act03B.TransitTunnel) by its flood doors to the
    /// Interchange, road over road over road with the sodium lamps still burning; and between two lock gates folded back into the Lock,
    /// a chamber deep enough to float a warship. Ironjaw is wedged there.
    /// The stage's own spans are lit green and red: nothing here is.
    /// </summary>
    public sealed class CausewayDistricts : SeaPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<CausewayDistricts>(23);

        static readonly Color Sodium = new Color(1f, 0.62f, 0.24f), Day = new Color(0.5f, 0.86f, 0.84f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Causeway", Build = Causeway, Up = 6f,
                Look = t => { t.FogStart = 36f; t.FogEnd = 178f; },
                Air = new Surrounds.Place { Banks = 28, Thick = 0.26f, Size = 32f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Interchange", From = 0.54f, Gate = FloodDoors, Build = Interchange, Up = 3f,
                Look = t => { t.Rock = new Color(0.4f, 0.4f, 0.37f); t.Accent = Sodium; t.Fog = new Color(0.088f, 0.118f, 0.1f); t.Background = new Color(0.03f, 0.045f, 0.042f); t.FogStart = 32f; t.FogEnd = 168f; },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.24f, Size = 28f, Tint = 0.12f, From = 195f, To = 345f }
            },
            new District
            {
                Name = "The Lock", From = 0.69f, Gate = OpenGates, Build = Chamber, Up = 4f, Closed = true,
                Look = t => { t.Rock = new Color(0.32f, 0.39f, 0.36f); t.Accent = new Color(0.7f, 0.94f, 0.76f); t.Fog = new Color(0.036f, 0.092f, 0.078f); t.Background = new Color(0.011f, 0.03f, 0.027f); t.FogStart = 30f; t.FogEnd = 160f; },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.18f, Size = 20f, From = 215f, To = 325f }
            }
        };

        Material Concrete(float how, float tile = 13f) => Solid(t => t.Rock * how, 0.12f, Surface.Stone, tile);
        Material Rusted(float how) => Solid(t => Color.Lerp(t.Rock * 0.7f, new Color(0.36f, 0.17f, 0.1f), 0.6f) * how, 0.1f, Surface.Plate, 5f);
        Material Weeds(float how) => Solid(t => Color.Lerp(t.Rock * 0.5f, new Color(0.16f, 0.24f, 0.1f), 0.7f) * how, 0.16f, Surface.Hide, 5f);
        Material Burning() => Shine(t => Sodium * 1.3f);

        // ---------------------------------------------------------------- what was on the road

        /// <summary>A car nose to +z, its wheels at y 0; body and glass.</summary>
        static void Car(Sculpt body, Sculpt glass, Vector3 at, Quaternion q, float size, bool van)
        {
            void B(Sculpt s, Vector3 p, Vector3 d) => s.Box(at + q * (p * size), d * size, q);
            B(body, new Vector3(0f, 0.75f, 0f), new Vector3(1.9f, 0.8f, 4.6f));
            if (van) { B(body, new Vector3(0f, 1.7f, -0.6f), new Vector3(1.85f, 1.5f, 3.4f)); B(glass, new Vector3(0f, 1.6f, 1.2f), new Vector3(1.6f, 0.8f, 0.3f)); }
            else { B(glass, new Vector3(0f, 1.4f, -0.3f), new Vector3(1.6f, 0.6f, 2.3f)); B(body, new Vector3(0f, 1.76f, -0.35f), new Vector3(1.5f, 0.14f, 1.7f)); }
            for (int k = 0; k < 4; k++) B(glass, new Vector3(k % 2 * 1.8f - 0.9f, 0.4f, k / 2 * 2.9f - 1.45f), new Vector3(0.3f, 0.8f, 0.8f));
        }

        /// <summary>A length of road along z, centred on this point: slab, girders under it, parapets, and what is standing in its lanes.</summary>
        static void Road(Sculpt slab, Sculpt iron, Sculpt cars, Sculpt glass, Vector3 at, Quaternion q, float wide, float length, int seed, int load)
        {
            void B(Sculpt s, Vector3 p, Vector3 d) => s.Box(at + q * p, d, q);
            B(slab, Vector3.zero, new Vector3(wide, 1.2f, length));
            B(slab, new Vector3(0f, -1.6f, 0f), new Vector3(wide * 0.62f, 2.2f, length));
            for (int s = -1; s <= 1; s += 2)
            {
                B(slab, new Vector3(s * (wide * 0.5f - 0.3f), 1.1f, 0f), new Vector3(0.5f, 1.2f, length));
                B(iron, new Vector3(s * (wide * 0.5f - 0.3f), 2.3f, 0f), new Vector3(0.16f, 0.16f, length * (0.4f + 0.6f * Hash(seed, s + 5))));
                for (int k = 0; k < 6; k++) B(iron, new Vector3(s * (wide * 0.5f - 0.3f), 2f, (k - 2.5f) * length / 6f), new Vector3(0.14f, 0.7f, 0.14f));
            }
            for (int k = 0; k < 4; k++) B(slab, new Vector3(0f, -1f, (k - 1.5f) * length / 4f), new Vector3(wide * 0.94f, 1.1f, 0.7f));
            for (int k = 0; k < load; k++)
            {
                float z = ((k / 2 + 0.5f) / Mathf.Ceil(load * 0.5f) - 0.5f) * (length - 3f), x = (k % 2 - 0.5f) * wide * 0.42f + 0.8f * (Hash(k, seed + 3) - 0.5f);
                Car(cars, glass, at + q * new Vector3(x, 0.6f, z), q * Quaternion.Euler(0f, 30f * (Hash(k, seed + 4) - 0.5f) * (Hash(k, seed + 5) < 0.3f ? 2.4f : 0.4f), 0f), 1f, Hash(k, seed + 6) < 0.35f);
            }
        }

        /// <summary>A lamp standard with its arm out over the road; the head goes to the lamps that burn or to those that don't.</summary>
        static void Standard(Sculpt iron, Sculpt head, Vector3 foot, float high, float arm, float lean = 0f)
        {
            Vector3 up = Quaternion.Euler(0f, 0f, lean) * Vector3.up, top = foot + up * high, end = top + new Vector3(arm, 0.8f, 0f);
            iron.Rod(foot, top, 0.24f, 7, 0.15f).Beam(top, end, 0.18f);
            head.Box(end - Vector3.up * 0.2f, new Vector3(1.5f, 0.24f, 0.6f));
        }

        /// <summary>Weed hanging from an edge.</summary>
        static void Hang(Sculpt weed, int seed, Vector3 a, Vector3 b, int count, float length)
        {
            for (int i = 0; i < count; i++) Leaf(weed, Vector3.Lerp(a, b, (i + Hash(i, seed)) / count), new Vector3(0.3f * (Hash(i, seed + 1) - 0.5f), -1f, 0.55f), Vector3.back, length * (0.5f + 0.8f * Hash(i, seed + 2)), length * 0.17f);
        }

        // ---------------------------------------------------------------- the Causeway

        async void Causeway()
        {
            const int spans = 10;
            const float bay = Span / spans, deck = -7f;
            Material[] mats = { Concrete(0.78f), Rusted(0.8f), Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.36f, 0.36f), 0.5f) * 0.72f, 0.1f, Surface.Plate, 3f), Solid(t => t.Fog * 0.4f, 0.1f), Weeds(1f), Burning() };
            Material[] silt = { Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.4f, 0.32f), 0.5f) * 0.5f, 0.12f, Surface.Sand, 15f), Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.4f, 0.32f), 0.5f) * 0.36f, 0.12f, Surface.Rock, 12f) };
            Sweep("Silt", Half, 40, z =>
            {
                var o = new Vector2[36];
                for (int i = 0; i < o.Length; i++) { float x = (i - 17.5f) * 6.6f, a = Round(z); o[i] = new Vector2(x, -31f + 3f * Mathf.Sin(x * 0.07f + Mathf.Sin(a)) + 1.6f * Mathf.Sin(a * 3f + x * 0.11f) + 0.5f * Mathf.Sin(a * 8f + x * 0.4f) + 0.0021f * x * x); }
                return o;
            }, silt, (r, e) => Hash(r / 3, e / 3 + 20) < 0.25f ? 1 : 0, 1f);

            // The side that stands: three kinds of span on their piers.
            const int kinds = 3;
            var up = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                Sculpt[] s = Parts6();
                Road(s[0], s[1], s[2], s[3], new Vector3(-31f, deck, 0f), Quaternion.identity, 17f, bay + 0.1f, k * 11 + 30, 6);
                s[0].Pier(new Vector3(-31f, -40f, 0f), new[] { new Vector3(0f, 9f, 6f), new Vector3(8f, 8.4f, 5.4f), new Vector3(9f, 5f, 3f), new Vector3(24f, 4.6f, 2.8f), new Vector3(30.6f, 8f, 3.4f) }, 1.2f, Quaternion.identity);
                s[1].Tube(new[] { new Vector3(-22.6f, deck - 1.8f, -bay * 0.5f), new Vector3(-22.6f, deck - 1.8f, bay * 0.5f) }, new[] { 0.5f, 0.5f }, 8);
                Standard(s[1], k == 1 ? s[3] : s[5], new Vector3(-39f, deck + 1f, 4f), 11f, 3.4f, k == 1 ? 9f : 0f);
                Hang(s[4], k + 40, new Vector3(-22.4f, deck - 0.6f, -bay * 0.5f), new Vector3(-22.4f, deck - 0.6f, bay * 0.5f), 13, 5f);
                Hang(s[4], k + 50, new Vector3(-27f, -14f, -3f), new Vector3(-35f, -18f, -3f), 9, 6f);
                for (int i = 0; i < 9; i++) s[4].Lump(new Vector3(-31f + 9f * (Hash(i, k + 60) - 0.5f), -33f + 5f * Hash(i, k + 61), -4f + 2f * Hash(i, k + 62)), Vector3.one * (0.8f + 1.4f * Hash(i, k + 63)), Quaternion.identity, 0.3f, 6, 4);
                up[k] = Cast("causeway-" + k, false, s);
            }
            // And the side that has come down: a slab on its pier at one end and in the silt at the other, with what slid off it.
            var down = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                Sculpt[] s = Parts6();
                float roll = 14f + 9f * k, pitch = (k - 1) * 13f;
                Road(s[0], s[1], s[2], s[3], new Vector3(33f + 2f * k, -17f - 2f * k, 0f), Quaternion.Euler(pitch, 4f * k, roll), 17f, bay * (0.98f - 0.14f * k), k * 11 + 70, k * 2);
                s[0].Pier(new Vector3(37f, -40f, 9f), new[] { new Vector3(0f, 9f, 6f), new Vector3(8f, 8.4f, 5.4f), new Vector3(9f, 5f, 3f), new Vector3(20f + 8f * k, 4.6f, 2.8f), new Vector3(21f + 8f * k, 2.6f, 2f) }, 1.2f, Quaternion.Euler(0f, 0f, -5f * k));
                for (int i = 0; i < 9; i++) s[1].Beam(new Vector3(33f + (i - 4f) * 1.7f, -19f + (i - 4f) * 0.4f, -bay * 0.46f), new Vector3(33f + (i - 4f) * 1.8f, -20f + 2f * Hash(i, k + 80), -bay * 0.46f - 1.5f - 2.5f * Hash(i, k + 81)), 0.16f);
                for (int i = 0; i < 5; i++)
                {
                    Car(s[2], s[3], new Vector3(20f + 8f * Hash(i, k + 84) + i, -30f + 2f * Hash(i, k + 85), (i - 2f) * bay / 5f), Quaternion.Euler(50f * (Hash(i, k + 86) - 0.5f), 360f * Hash(i, k + 87), i % 3 == 0 ? 165f : 40f * (Hash(i, k + 88) - 0.5f)), 1.1f, i % 3 == 1);
                    s[0].Lump(new Vector3(19f + 20f * Hash(i, k + 90), -31f, bay * (Hash(i, k + 91) - 0.5f)), new Vector3(2.8f, 1.4f, 2f) * (0.6f + Hash(i, k + 92)), Quaternion.Euler(20f * i, 60f * i, 0f), 0.3f, 6, 4);
                }
                Standard(s[1], s[3], new Vector3(41f, -10f, -4f), 10f, -3f, 24f);
                Hang(s[4], k + 94, new Vector3(26f, -19f, -bay * 0.4f), new Vector3(26f, -19f, bay * 0.4f), 10, 4.5f);
                for (int i = 0; i < 8; i++) s[4].Lump(new Vector3(24f + 18f * Hash(i, k + 96), -31f, bay * (Hash(i, k + 97) - 0.5f)), new Vector3(1.6f, 1.1f, 1.6f) * (0.6f + Hash(i, k + 98)), Quaternion.identity, 0.3f, 6, 4);
                down[k] = Cast("fallen-causeway-" + k, false, s);
            }
            for (int i = 0; i < spans; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * bay;
                Set("Causeway", up[i % kinds], mats, z);
                Set("Fallen Causeway", down[(i * 2 + 1) % kinds], mats, z);
                if (i % kinds != 1) Card(true, i, new Vector3(-35.4f, deck + 11.4f, z + 3.6f), Vector3.zero, new Vector2(9f, 9f), 0.5f, t => Sodium);
            }
            // Where it was hung and not propped: a tower astride the standing road, its legs drawing together overhead, and fans of cable to
            // both edges of the deck, those that hold and those that have let go and lie down along it.
            Sculpt[] h = Parts6();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                h[0].Tube(new[] { new Vector3(-31f + s * 12.6f, -42f, 0f), new Vector3(-31f + s * 11.6f, deck, 0f), new Vector3(-31f + s * 5f, 44f, 0f), new Vector3(-31f + s * 3.4f, 74f, 0f) }, new[] { 2.9f, 2.4f, 1.9f, 1.5f }, 4);
                h[0].Box(new Vector3(-31f + s * 12.6f, -30f, 0f), new Vector3(8f, 10f, 9f));
                for (int i = 0; i < 9; i++)
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Vector3 top = new Vector3(-31f + s * 4f, 71f - i * 2.6f, 0f), foot = new Vector3(-31f + s * 8.8f, deck + 0.6f, e * (54f - i * 5f));
                        if (Hash(i + 9 * e, s + 130) > 0.36f) h[1].Beam(top, foot, 0.3f);
                        else Cable(h[1], top, new Vector3(-31f + s * (9.4f + 2f * Hash(i, 131)), deck - 9f, e * (5f + 2f * i)), 3f, 0.3f);
                    }
            }
            await Slices.Breath;
            foreach (float y in new[] { -11f, 27f, 45f, 58f, 68f }) h[0].Box(new Vector3(-31f, y, 0f), new Vector3(2f * Mathf.Lerp(11.6f, 4f, Mathf.InverseLerp(deck, 60f, y)), 2.8f, 2.8f));
            h[1].Rod(new Vector3(-31f, 69f, 0f), new Vector3(-31f, 82f, 0f), 0.4f, 6, 0.16f);
            Hang(h[4], 134, new Vector3(-37f, 25.6f, -1.5f), new Vector3(-25f, 25.6f, -1.5f), 12, 5f);
            Hang(h[4], 136, new Vector3(-36f, 43.6f, -1.5f), new Vector3(-26f, 43.6f, -1.5f), 9, 4f);
            Mesh[] tower = Cast("cable tower", false, h);
            for (int i = 0; i < 2; i++)
            {
                await Slices.Breath;
                Item it = Set("Cable Tower", tower, mats, (2 + i * 5) * bay);
                Light(it.T, new Vector3(-31f, 82.4f, 0f), 0.9f, Sodium, i * 0.5f, 0.25f);
            }
            // Sign gantries over the lane, dark, with weed on them; and power lines let go between.
            Sculpt[] g = Parts6();
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) Lattice(g[1], new Vector3(s * 25f, -34f, 0f), new Vector3(s * 23.4f, 21f, 0f), 1.8f, 1.8f, 0.34f, 12);
            Lattice(g[1], new Vector3(-25f, 21.6f, 0f), new Vector3(25f, 20f, 0f), 2f, 2f, 0.36f, 12);
            g[2].Box(new Vector3(-11f, 21f, -1.4f), new Vector3(13f, 5f, 0.4f), Quaternion.Euler(0f, 0f, -2f)).Box(new Vector3(11f, 23.4f, -1.4f), new Vector3(9f, 4f, 0.4f), Quaternion.Euler(0f, 0f, 15f));
            g[1].Box(new Vector3(-11f, 21f, -1f), new Vector3(13.8f, 5.8f, 0.3f), Quaternion.Euler(0f, 0f, -2f));
            Hang(g[4], 101, new Vector3(-22f, 20.4f, 0f), new Vector3(22f, 19.4f, 0f), 17, 3.6f);
            Cable(g[1], new Vector3(23f, 20f, 0f), new Vector3(29f, -16f, 24f), 4f, 0.2f);
            Mesh[] gantry = Cast("sign gantry", false, g);
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Set("Sign Gantry", gantry, mats, (i + 0.5f) * Span / 4f, 0f, i % 2 == 1);
            Sculpt fish = new Sculpt();
            School(fish, 7, Vector3.zero, new Vector3(9f, 4f, 7f), 50, 0.9f);
            await Slices.Breath;
            Mesh school = fish.Done("causeway fish");
            Material scale = Solid(t => Color.Lerp(t.Rock, Color.white, 0.2f) * 0.8f, 0.16f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Stream("Fish", school, scale, new Vector3((i % 2 * 2f - 1f) * (26f + 5f * (i % 3)), 6f + 6f * (i % 3), Back + (i + 0.3f) * Span / 6f), new Vector3(0f, i % 2 * 180f, 0f), Vector3.one, default, 1.06f);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Card(true, i, new Vector3(Mathf.Lerp(-46f, 46f, Hash(i, 103)), 26f, (i + 0.5f) * Span / 9f), new Vector3(0f, 0f, -17f), new Vector2(9f + 8f * Hash(i, 104), 86f), 0.13f, t => Color.Lerp(t.Fog, Day, 0.6f), 0.4f);
        }

        static Sculpt[] Parts6() { var s = new Sculpt[6]; for (int i = 0; i < 6; i++) s[i] = new Sculpt(); return s; }

        // ---------------------------------------------------------------- out of the tunnel

        /// <summary>The far mouth of the transit tunnel: a square of concrete with its flood doors swung back and the ventilation house on top.</summary>
        async void FloodDoors()
        {
            Material[] wall = { Concrete(0.5f, 15f), Concrete(0.68f, 11f) };
            Transform g = Hole("Flood Doors", wall, (a, u) => 14.8f + 2.4f * Mathf.Abs(2f * u - 1f) + 1.4f * Mathf.Pow(Mathf.Sin(2f * a), 2f), a => 72f, 0f, 20f, 1.4f, (a, r, face) => face == 0 || Mathf.Sin(a * 9f) > 0.5f ? 1 : 0);
            Sculpt ribs = new Sculpt(), iron = new Sculpt(), weed = new Sculpt(), lamp = new Sculpt();
            await Slices.Breath;
            for (int i = 0; i < 9; i++) ribs.Box(new Vector3((i - 4f) * 12f, 44f, -1.6f), new Vector3(3.4f, 40f, 4f));
            ribs.Box(new Vector3(0f, 24.6f, -2.4f), new Vector3(112f, 4f, 6f)).Box(new Vector3(0f, 65f, -2f), new Vector3(116f, 4.4f, 7f)).Box(new Vector3(0f, -22f, -5f), new Vector3(90f, 5f, 12f));
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                ribs.Box(new Vector3(s * 21.6f, 1f, -2.4f), new Vector3(4.4f, 44f, 6f)).Box(new Vector3(s * 56f, 1f, -2.4f), new Vector3(6f, 44f, 6f));
                // A door, flat back against the wall on its hinges.
                iron.Box(new Vector3(s * 39f, 1f, -4.4f), new Vector3(27f, 38f, 2f));
                for (int k = 0; k < 5; k++) iron.Box(new Vector3(s * 39f, -14f + k * 7.6f, -6f), new Vector3(27.6f, 1.5f, 1.6f));
                for (int k = 0; k < 4; k++) iron.Box(new Vector3(s * (28f + k * 7.4f), 1f, -5.8f), new Vector3(1.2f, 38f, 1.2f));
                for (int k = -1; k <= 1; k++) iron.Rod(new Vector3(s * 25f, 1f + k * 13f - 2f, -5f), new Vector3(s * 25f, 1f + k * 13f + 2f, -5f), 1.7f, 10);
                Hang(weed, s + 120, new Vector3(s * 27f, 19f, -7f), new Vector3(s * 51f, 19f, -7f), 12, 7f);
                lamp.Box(new Vector3(s * 9f, 21.6f, -3.6f), new Vector3(4f, 0.6f, 0.7f));
            }
            Hang(weed, 124, new Vector3(-20f, 22.4f, -5f), new Vector3(20f, 22.4f, -5f), 16, 3.4f);
            On(g, Concrete(0.8f), ribs); On(g, Rusted(0.75f), iron); On(g, Weeds(1f), weed); On(g, Burning(), lamp);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Interchange

        async void Interchange()
        {
            Material[] mats = { Concrete(0.8f), Rusted(0.7f), Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.3f, 0.2f), 0.4f) * 0.75f, 0.1f, Surface.Plate, 3f), Solid(t => t.Fog * 0.4f, 0.1f), Weeds(0.8f), Burning() };
            Material tar = Concrete(0.36f, 14f);
            Sweep("Lower Road", Half, 32, z =>
            {
                float a = Round(z);
                var o = new Vector2[22];
                for (int i = 0; i < 22; i++) { float x = (i - 10.5f) * 9f; o[i] = new Vector2(x, -33f + 1.4f * Mathf.Sin(a * 2f + x * 0.06f) + 0.0016f * x * x); }
                return o;
            }, new[] { tar }, (r, e) => 0, 1f);
            // Roads that go along with you, two on each hand at their own heights, swinging in and out.
            Vector3 On(int road, float z)
            {
                float a = Round(z), s = road % 2 * 2f - 1f;
                return new Vector3(s * (road < 2 ? 27f + 3.4f * Mathf.Sin(a + road * 1.3f) : 45f + 6f * Mathf.Sin(a + 2f + road)), road == 0 ? -13f : road == 1 ? 11f : road == 2 ? 18f : -5f, 0f);
            }
            for (int road = 0; road < 4; road++)
            {
                await Slices.Breath;
                int n = road;
                Sweep("Ramp", Half, 24, z =>
                {
                    Vector3 p = On(n, z);
                    float w = n < 2 ? 5.6f : 7f;
                    Vector2 V(float x, float y) => new Vector2(p.x + x * w, p.y + y);
                    return new[] { V(-1f, 1.9f), V(-0.92f, 1.9f), V(-0.92f, 0.6f), V(0.92f, 0.6f), V(0.92f, 1.9f), V(1f, 1.9f), V(1f, -0.4f), V(0.55f, -1f), V(0.45f, -3.2f), V(-0.45f, -3.2f), V(-0.55f, -1f), V(-1f, -0.4f), V(-1f, 1.9f) };
                }, new[] { mats[0], tar }, (r, e) => e == 2 ? 1 : 0, 1f, 0f, false);
            }
            // What holds them up: a pier for each, its head under the road, with a lamp above.
            const int bays = 10;
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * Span / bays;
                Sculpt[] s = Parts6();
                for (int road = 0; road < 4; road++)
                {
                    if (road > 1 && (i + road) % 2 == 0) continue;
                    Vector3 p = On(road, z);
                    float top = p.y - 3f + 40f;
                    s[0].Pier(new Vector3(p.x, -40f, 0f), new[] { new Vector3(0f, 4.4f, 4.4f), new Vector3(8f, 3.8f, 3.8f), new Vector3(9f, 2f, 1.7f), new Vector3(top - 5f, 1.8f, 1.6f), new Vector3(top, 4.8f, 1.9f) }, 0.6f, Quaternion.identity);
                    float side = Mathf.Sign(p.x), w = road < 2 ? 5.6f : 7f;
                    bool dead = Hash(i, road + 130) < 0.3f;
                    Standard(s[1], dead ? s[3] : s[5], p + new Vector3(side * w * 0.95f, 1.8f, 0f), 7.4f, -side * 3f, dead ? 12f : 0f);
                    if (!dead) Card(true, i, new Vector3(p.x + side * (w * 0.95f - 3f), p.y + 9.6f, z - 0.4f), Vector3.zero, new Vector2(9f, 9f), 0.5f, t => Sodium);
                    for (int k = 0; k < 3; k++) if (Hash(i * 3 + k, road + 134) < 0.62f) Car(s[2], s[3], p + new Vector3((k % 2 - 0.5f) * w * 0.8f, 0.6f, (k - 1f) * 6.4f), Quaternion.Euler(0f, 24f * (Hash(i, k + 140) - 0.5f), 0f), 1f, Hash(i + k, 142) < 0.3f);
                    Hang(s[4], i * 4 + road + 150, p + new Vector3(-side * w, -0.4f, -8f), p + new Vector3(-side * w, -0.4f, 8f), 6, 3f);
                }
                Set("Piers", Cast("ramp piers", false, s), mats, z);
            }
            // Roads that cross: over the lane or under it, each on its own bents, one with a tram hung out of it.
            for (int kind = 0; kind < 3; kind++)
            {
                await Slices.Breath;
                Sculpt[] s = Parts6();
                float y = kind == 0 ? 27f : kind == 1 ? -24f : 35f, turn = 90f + (kind - 1) * 13f;
                Quaternion q = Quaternion.Euler(0f, turn, kind == 0 ? 2f : -1f);
                for (int k = 0; k < 5; k++) Road(s[0], s[1], s[2], s[3], q * new Vector3(0f, 0f, (k - 2f) * 24f) + Vector3.up * y, q, 13f, 24.1f, kind * 20 + k + 160, k % 2 == 0 ? 4 : 2);
                for (int k = -1; k <= 1; k += 2) s[0].Pier(q * new Vector3(0f, 0f, k * 36f) + Vector3.up * -42f, new[] { new Vector3(0f, 4f, 5f), new Vector3(12f, 3f, 3.6f), new Vector3(y + 36f, 2.4f, 3f), new Vector3(y + 39f, 2.8f, 6f) }, 0.6f, Quaternion.identity);
                Vector3 edge = q * new Vector3(-6.4f, 0f, 0f), along = q * Vector3.forward;
                Hang(s[4], kind + 170, edge - along * 30f + Vector3.up * (y - 0.4f), edge + along * 30f + Vector3.up * (y - 0.4f), 18, 3.4f);
                if (kind == 2)
                {
                    // The tram: two cars of it still on the road, the third out over the edge.
                    Quaternion fall = Quaternion.Euler(52f, 0f, 9f);
                    var at = new Vector3(25f, y - 8f, -9f);
                    s[2].Box(at, new Vector3(3.4f, 3.8f, 17f), fall).Box(at + fall * new Vector3(0f, 2.1f, 0f), new Vector3(2.6f, 0.6f, 15f), fall);
                    for (int k = 0; k < 6; k++) for (int e = -1; e <= 1; e += 2) s[k == 2 || k == 3 ? 5 : 3].Box(at + fall * new Vector3(e * 1.72f, 0.5f, (k - 2.5f) * 2.6f), new Vector3(0.1f, 1.3f, 1.9f), fall);
                }
                Mesh[] made = Cast("crossing-" + kind, false, s);
                for (int i = 0; i < 2; i++) Set("Crossing Road", made, mats, (kind + i * 3 + 0.4f) * Span / 6f);
            }
        }

        // ---------------------------------------------------------------- the Lock

        /// <summary>One leaf of a lock gate on the right, its heel at x 0: timber faced, framed in iron, a walkway along the top.</summary>
        static void GateLeaf(Sculpt wood, Sculpt iron, Vector3 heel, Quaternion q, float wide, float low, float high, float thick)
        {
            void B(Sculpt s, Vector3 p, Vector3 d) => s.Box(heel + q * p, d, q);
            float tall = high - low, mid = (high + low) * 0.5f;
            int boards = Mathf.RoundToInt(wide / 2.6f);
            for (int i = 0; i < boards; i++) B(wood, new Vector3(-(i + 0.5f) * wide / boards, mid + 0.4f * (Hash(i, 200) - 0.5f), 0f), new Vector3(wide / boards * 0.94f, tall, thick * (0.8f + 0.2f * Hash(i, 201))));
            for (int i = 0; i < 6; i++) B(iron, new Vector3(-wide * 0.5f, low + (i + 0.5f) * tall / 6f, -thick * 0.8f), new Vector3(wide, thick * 0.7f, thick));
            for (int k = 0; k < 2; k++) B(iron, new Vector3(-k * wide, mid, -thick * 0.3f), new Vector3(thick * 1.3f, tall + 2f, thick * 1.8f));
            B(iron, new Vector3(-wide * 0.5f, high + 1.4f, -thick), new Vector3(wide * 1.04f, 0.5f, thick * 2.4f));
            for (int i = 0; i < 9; i++) B(iron, new Vector3(-(i + 0.5f) * wide / 9f, high + 3f, -thick * 2f), new Vector3(0.24f, 3f, 0.24f));
            B(iron, new Vector3(-wide * 0.5f, high + 4.4f, -thick * 2f), new Vector3(wide, 0.24f, 0.24f));
        }

        /// <summary>The outer gates, swung right back into their recesses as you go in between them.</summary>
        async void OpenGates()
        {
            Transform g = Node("The Outer Gates", Vector3.zero);
            Sculpt stone = new Sculpt(), wood = new Sculpt(), iron = new Sculpt(), weed = new Sculpt(), lamp = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                for (int i = 0; i < 9; i++) stone.Box(new Vector3(s * (51f + 0.7f * (i % 2)), -44f + i * 9f, 10f), new Vector3(56f, 8.7f, 26f));
                stone.Box(new Vector3(s * 47f, 33f, 9f), new Vector3(50f, 3f, 30f));
                // The quoin, rounded, that the heel of the leaf turns in.
                stone.Rod(new Vector3(s * 23.4f, -46f, -2f), new Vector3(s * 23.4f, 31f, -2f), 4f, 14);
                GateLeaf(wood, iron, new Vector3(s * 19.4f, 0f, -3f), Quaternion.Euler(0f, s > 0 ? 82f : 98f, 0f), 24f, -40f, 27f, 1.7f);
                // Its strap, and the arm that swings it.
                iron.Beam(new Vector3(s * 19f, 29f, -3f), new Vector3(s * 34f, 33f, 6f), 1.2f).Beam(new Vector3(s * 18f, 29.6f, 12f), new Vector3(s * 38f, 36f, 8f), 1.1f).Rod(new Vector3(s * 38f, 34f, 8f), new Vector3(s * 38f, 39f, 8f), 4f, 16);
                // The house over it.
                stone.Box(new Vector3(s * 47f, 45f, 10f), new Vector3(20f, 21f, 16f)).Box(new Vector3(s * 47f, 56.6f, 10f), new Vector3(23f, 2.4f, 19f));
                for (int k = 0; k < 4; k++) (k == 1 ? lamp : iron).Box(new Vector3(s * 47f + (k - 1.5f) * 4.4f, 47f, 1.8f), new Vector3(3f, 5f, 0.4f));
                Hang(weed, s + 210, new Vector3(s * 24f, 31f, -4f), new Vector3(s * 70f, 31f, -4f), 20, 7f);
                for (int i = 0; i < 12; i++) iron.Box(new Vector3(s * 31f, -34f + i * 5.4f, -3.6f), new Vector3(3f, 0.4f, 0.5f));
            }
            stone.Box(new Vector3(0f, -36f, 8f), new Vector3(60f, 34f, 24f));
            On(g, Concrete(0.66f), stone); On(g, Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.25f, 0.17f), 0.6f) * 0.7f, 0.1f, Surface.Hide, 8f), wood); On(g, Rusted(0.62f), iron); On(g, Weeds(0.9f), weed); On(g, Burning(), lamp);
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2) Light(g, new Vector3(s * 21f, 33f, -5f), 0.8f, Sodium, s * 0.2f, 0.3f);
            await Slices.Breath;
            Portal(g);
        }

        async void Chamber()
        {
            // The walls: great blocks in courses, hollowed by the water, leaning back as they rise; green to the old tide line, bare over it.
            Material[] wall = { Concrete(0.42f, 13f), Concrete(0.6f, 10f), Weeds(0.62f), Concrete(0.88f, 12f) };
            const int rows = 44, courses = 15;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                int side = s;
                Sweep("Lock Wall", Half, rows, z =>
                {
                    int r = Mathf.RoundToInt(z / Half * rows) % rows;
                    var o = new Vector2[courses * 2 + 2];
                    for (int c = 0; c < courses; c++)
                    {
                        float y = -34f + c * 4.8f, set = 0.5f * Hash((r + c % 2 * 2) / 4 % (rows / 4), c + (side > 0 ? 220 : 240)), x = 20.4f + 0.055f * (y + 34f) + set + (r % 22 < 3 ? 3f : 0f);
                        o[c * 2] = new Vector2(side * x, y);
                        o[c * 2 + 1] = new Vector2(side * (x - 0.12f), y + 4.5f);
                    }
                    o[courses * 2] = new Vector2(side * 21f, 38.4f); o[courses * 2 + 1] = new Vector2(side * 90f, 39.6f);
                    return o;
                }, wall, (r, e) => e % 2 == 1 ? 0 : e / 2 < 8 && Hash(r / 2, e + 250) < 0.72f - 0.07f * (e / 2) ? 2 : e / 2 > 10 ? 3 : 1, -side * -1f, 0f, false);
            }
            Sweep("Lock Floor", Half, 32, z =>
            {
                var o = new Vector2[13];
                for (int i = 0; i < 13; i++) { float x = (i - 6f) * 4.4f; o[i] = new Vector2(x, -31f + 0.02f * x * x * 0.4f + 1.2f * Mathf.Sin(Round(z) * 3f + x * 0.3f)); }
                return o;
            }, new[] { Solid(t => t.Rock * 0.36f, 0.12f, Surface.Sand, 12f) }, (r, e) => 0, 1f);
            // In the recesses ladders; between, timber fenders, rings, chains hanging, and drains with water still coming.
            Material[] mats = { Concrete(0.7f), Rusted(0.68f), Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.25f, 0.17f), 0.6f) * 0.68f, 0.1f, Surface.Hide, 7f), Solid(t => t.Background * 0.7f, 0.1f), Weeds(0.85f), Shine(t => t.Accent * 1.15f) };
            const int bays = 8, kinds = 2;
            const float bay = Span / bays;
            var fit = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                Sculpt[] s = Parts6();
                for (int i = 0; i < 4; i++)
                {
                    float z = (i - 1.5f) * 5.2f + 2f;
                    s[2].Box(new Vector3(19.4f, 3f + 4f * Hash(i, k + 260), z), new Vector3(1.4f, 46f, 1.5f), Quaternion.Euler(0f, 0f, -2.6f));
                    s[1].Box(new Vector3(19.6f, 18f, z), new Vector3(1.8f, 0.8f, 2f)).Box(new Vector3(18.7f, -8f, z), new Vector3(1.8f, 0.8f, 2f));
                }
                for (int e = -1; e <= 1; e += 2) s[1].Beam(new Vector3(19.4f, -30f, -bay * 0.5f + 1.6f + e * 0.8f), new Vector3(22.6f, 38f, -bay * 0.5f + 1.6f + e * 0.8f), 0.24f);
                for (int i = 0; i < 26; i++) s[1].Box(new Vector3(19.5f + i * 0.12f, -29f + i * 2.6f, -bay * 0.5f + 1.6f), new Vector3(0.2f, 0.2f, 1.6f));
                // A drain, its collar, what runs from it.
                s[0].Hoop(new Vector3(20f, 9f - 17f * k, 11f), Vector3.up, Vector3.forward, 2.3f, 0.6f, 16, 5);
                s[3].Rod(new Vector3(20.2f, 9f - 17f * k, 11f), new Vector3(21.6f, 9f - 17f * k, 11f), 2.2f, 16);
                Hang(s[4], k + 264, new Vector3(19.3f, 7f - 17f * k, 9.4f), new Vector3(19.3f, 7f - 17f * k, 12.6f), 6, 8f);
                Hang(s[4], k + 266, new Vector3(20f, 14f, -bay * 0.4f), new Vector3(20f, 12f, bay * 0.4f), 13, 5f);
                Chain(s[1], new Vector3(21f, 32f, -4f), new Vector3(19.6f, 9f, 6f), 9f, 1.4f);
                // The lamps on the coping, hooded, lighting the wall below them.
                s[1].Rod(new Vector3(23.4f, 38f, 0f), new Vector3(23.4f, 44f, 0f), 0.3f, 7).Beam(new Vector3(23.4f, 44f, 0f), new Vector3(19.6f, 44f, 0f), 0.3f);
                s[5].Box(new Vector3(19.4f, 43.6f, 0f), new Vector3(1.8f, 0.4f, 1f));
                fit[k] = Cast("lock fittings-" + k, false, s);
            }
            for (int i = 0; i < bays; i++)
            {
                await Slices.Breath;
                float z = (i + 0.5f) * bay;
                Set("Lock Fittings", fit[i % kinds], mats, z);
                Set("Lock Fittings", fit[(i + 1) % kinds], mats, z + bay * 0.3f, 0f, true);
                for (int s = -1; s <= 1; s += 2) Card(true, i, new Vector3(s * 18.6f, 34f, z), Vector3.zero, new Vector2(15f, 24f), 0.22f, t => t.Accent, 0.3f);
            }
            // A bridge across the top here and there, and hulls the thing in the lock has finished with, down on the floor.
            Sculpt[] b = Parts6();
            Lattice(b[1], new Vector3(-24f, 41f, -2f), new Vector3(24f, 41f, -2f), 2.4f, 4f, 0.5f, 12);
            b[1].Box(new Vector3(0f, 39f, 0f), new Vector3(50f, 0.6f, 5f));
            Hang(b[4], 270, new Vector3(-20f, 38.6f, -2f), new Vector3(20f, 38.6f, -2f), 14, 5f);
            Mesh[] over = Cast("lock bridge", false, b);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Set("Lock Bridge", over, mats, (i + 0.4f) * Span / 3f);
            Sculpt[] ship = Freighter(true);
            await Slices.Breath;
            var wreck = new[] { ship[0].Done("lock wreck"), ship[1].Done("lock wreck") };
            await Slices.Breath;
            for (int i = 0; i < 2; i++) wreck[i] = Moved(wreck[i], new Vector3(i * 0f, -27f, 0f), Quaternion.Euler(4f, 7f, 62f), 0.62f);
            await Slices.Breath;
            for (int i = 0; i < 2; i++) wreck[i] = Press(wreck[i], 15f);
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Set("Broken Hull", new[] { wreck[0], wreck[1] }, new[] { mats[1], mats[2] }, (i + 0.6f) * Span / 4f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Card(true, i, new Vector3(Mathf.Lerp(-12f, 12f, Hash(i, 272)), 24f, (i + 0.5f) * Span / 6f), new Vector3(0f, 0f, 9f), new Vector2(8f, 60f), 0.1f, t => t.Accent, 0.4f);
        }
    }
}
