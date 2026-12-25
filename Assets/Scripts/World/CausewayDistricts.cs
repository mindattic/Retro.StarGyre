using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 24, Sunken Causeway (RSG-T278). The Causeway itself, standing on its piers on one hand and down in the silt on the other,
    /// with everything that was on it still on it; out of the transit tunnel (Act03B.TransitTunnel) by its flood doors to the
    /// Interchange, road over road over road with the sodium lamps still burning; and between two lock gates folded back into the Lock,
    /// a chamber deep enough to float a warship, its far gates shut and leaking. Ironjaw is wedged there.
    /// The stage's own spans are lit green and red: nothing here is.
    /// </summary>
    public sealed class CausewayDistricts : SeaPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<CausewayDistricts>(24);

        static readonly Color Sodium = new Color(1f, 0.62f, 0.24f), Day = new Color(0.5f, 0.86f, 0.84f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Causeway", Build = Causeway, Mark = CableTowers, Up = 6f,
                Look = t => { t.FogStart = 36f; t.FogEnd = 178f; },
                Air = new Surrounds.Place { Banks = 28, Thick = 0.26f, Size = 32f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Interchange", From = 0.54f, Gate = FloodDoors, Build = Interchange, Mark = Stack, Up = 3f,
                Look = t => { t.Rock = new Color(0.4f, 0.4f, 0.37f); t.Accent = Sodium; t.Fog = new Color(0.088f, 0.118f, 0.1f); t.Background = new Color(0.03f, 0.045f, 0.042f); t.FogStart = 32f; t.FogEnd = 168f; },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.24f, Size = 28f, Tint = 0.12f, From = 195f, To = 345f }
            },
            new District
            {
                Name = "The Lock", From = 0.69f, Gate = OpenGates, Build = Chamber, Mark = ShutGates, Up = 4f, Closed = true,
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

        void Causeway()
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
                float z = (i + 0.5f) * bay;
                Set("Causeway", up[i % kinds], mats, z);
                Set("Fallen Causeway", down[(i * 2 + 1) % kinds], mats, z);
                if (i % kinds != 1) Card(true, i, new Vector3(-35.4f, deck + 11.4f, z + 3.6f), Vector3.zero, new Vector2(9f, 9f), 0.5f, t => Sodium);
            }
            // Sign gantries over the lane, dark, with weed on them; and power lines let go between.
            Sculpt[] g = Parts6();
            for (int s = -1; s <= 1; s += 2) Lattice(g[1], new Vector3(s * 25f, -34f, 0f), new Vector3(s * 23.4f, 21f, 0f), 1.8f, 1.8f, 0.34f, 12);
            Lattice(g[1], new Vector3(-25f, 21.6f, 0f), new Vector3(25f, 20f, 0f), 2f, 2f, 0.36f, 12);
            g[2].Box(new Vector3(-11f, 21f, -1.4f), new Vector3(13f, 5f, 0.4f), Quaternion.Euler(0f, 0f, -2f)).Box(new Vector3(11f, 23.4f, -1.4f), new Vector3(9f, 4f, 0.4f), Quaternion.Euler(0f, 0f, 15f));
            g[1].Box(new Vector3(-11f, 21f, -1f), new Vector3(13.8f, 5.8f, 0.3f), Quaternion.Euler(0f, 0f, -2f));
            Hang(g[4], 101, new Vector3(-22f, 20.4f, 0f), new Vector3(22f, 19.4f, 0f), 17, 3.6f);
            Cable(g[1], new Vector3(23f, 20f, 0f), new Vector3(29f, -16f, 24f), 4f, 0.2f);
            Mesh[] gantry = Cast("sign gantry", false, g);
            for (int i = 0; i < 4; i++) Set("Sign Gantry", gantry, mats, (i + 0.5f) * Span / 4f, 0f, i % 2 == 1);
            Sculpt fish = new Sculpt();
            School(fish, 7, Vector3.zero, new Vector3(9f, 4f, 7f), 50, 0.9f);
            Mesh school = fish.Done("causeway fish");
            Material scale = Solid(t => Color.Lerp(t.Rock, Color.white, 0.2f) * 0.8f, 0.16f);
            for (int i = 0; i < 6; i++) Stream("Fish", school, scale, new Vector3((i % 2 * 2f - 1f) * (26f + 5f * (i % 3)), 6f + 6f * (i % 3), Back + (i + 0.3f) * Span / 6f), new Vector3(0f, i % 2 * 180f, 0f), Vector3.one, default, 1.06f);
            for (int i = 0; i < 9; i++) Card(true, i, new Vector3(Mathf.Lerp(-46f, 46f, Hash(i, 103)), 26f, (i + 0.5f) * Span / 9f), new Vector3(0f, 0f, -17f), new Vector2(9f + 8f * Hash(i, 104), 86f), 0.13f, t => Color.Lerp(t.Fog, Day, 0.6f), 0.4f);
        }

        static Sculpt[] Parts6() { var s = new Sculpt[6]; for (int i = 0; i < 6; i++) s[i] = new Sculpt(); return s; }

        Material Sunk(Func<Theme, Color> lit) => Ramp(t => Color.Lerp(t.Background, t.Fog, 0.3f), t => Color.Lerp(t.Background, t.Fog, 0.85f), t => Color.Lerp(t.Fog, lit(t), 0.3f), t => Color.Lerp(t.Fog, lit(t), 0.62f), t => lit(t));

        /// <summary>The high bridge the causeway climbs to: two towers standing in the current, their fans of cable half gone, the road between them parted and hanging.</summary>
        Transform CableTowers()
        {
            Transform end = Node("The High Bridge", Vector3.zero);
            Material stone = Sunk(t => Color.Lerp(t.Rock, Day, 0.45f) * 1.05f);
            Sculpt s = new Sculpt(), c = new Sculpt(), far = new Sculpt();
            // It goes away from you across the view, from high on the left.
            void Tower(Vector3 foot, float high, float size, float lean)
            {
                Quaternion q = Quaternion.Euler(0f, 24f, lean);
                Vector3 P(float x, float y) => foot + q * (new Vector3(x, y, 0f) * size);
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Tube(new[] { P(k * 15f, -20f), P(k * 13f, high * 0.34f), P(k * 6f, high * 0.8f), P(k * 4.4f, high) }, new[] { 5f * size, 4f * size, 3f * size, 2.4f * size }, 4);
                    s.Box(P(k * 15f, -14f), new Vector3(15f, 14f, 13f) * size, q);
                }
                foreach (float at in new[] { 0.3f, 0.62f, 0.8f, 0.94f }) s.Box(P(0f, high * at), new Vector3(Mathf.Lerp(28f, 9f, at), at < 0.4f ? 5f : 3.4f, 4.4f) * size, q);
                s.Rod(P(0f, high), P(0f, high + 12f), 0.7f * size, 6, 0.3f * size);
            }
            void Deck(Vector3 a, Vector3 b, float wide)
            {
                Vector3 d = b - a;
                s.Box((a + b) * 0.5f, new Vector3(wide, 2.6f, d.magnitude), Quaternion.LookRotation(d));
                s.Box((a + b) * 0.5f - Vector3.up * 2.4f, new Vector3(wide * 0.5f, 3f, d.magnitude), Quaternion.LookRotation(d));
                for (int k = 0; k < 8; k++) s.Beam(Vector3.Lerp(a, b, (k + 0.5f) / 8f) + Vector3.left * wide * 0.4f, Vector3.Lerp(a, b, (k + 0.5f) / 8f) + new Vector3(-wide * 0.4f, 7f, 0f), 0.5f);
            }
            Vector3 one = new Vector3(-44f, -40f, 8f), two = new Vector3(52f, -34f, 46f);
            Tower(one, 112f, 1f, 0f);
            Tower(two, 104f, 0.72f, -7f);
            Deck(new Vector3(-128f, -13f, -10f), new Vector3(-44f, -8f, 6f), 14f);
            Deck(new Vector3(-44f, -8f, 6f), new Vector3(-12f, -10f, 18f), 13f);
            Deck(new Vector3(-12f, -11f, 18f), new Vector3(3f, -31f, 25f), 12.4f);
            Deck(new Vector3(25f, -22f, 34f), new Vector3(52f, -11f, 46f), 9.4f);
            Deck(new Vector3(52f, -11f, 46f), new Vector3(128f, -6f, 66f), 9f);
            // The cables: those that hold, and those that have let go and lie down along the tower.
            for (int i = 0; i < 11; i++)
            {
                Vector3 top = one + new Vector3(0f, 104f - i * 3.4f, 0f);
                c.Beam(top, new Vector3(-52f - i * 7f, -11f, 5f - i * 1.4f), 0.55f);
                if (i % 4 != 1 && i < 9) c.Beam(top, new Vector3(-38f + i * 3.2f, -8f, 8f + i * 1.2f), 0.55f);
                Vector3 other = two + new Vector3(7f, 73f - i * 2.4f, 0f);
                c.Beam(other, new Vector3(58f + i * 6f, -10f, 48f + i * 1.6f), 0.42f);
                if (i % 3 == 0) Cable(c, other, new Vector3(36f - i * 1.4f, -38f, 38f), -4f, 0.42f);
            }
            // The town it went to: a few roofs, hardly there.
            for (int i = 0; i < 16; i++) { float x = -120f + i * 16f, high = 20f + 44f * Hash(i, 110) * Mathf.Abs(x) / 90f; far.Box(new Vector3(x, -62f + high * 0.5f, 72f), new Vector3(9f + 6f * Hash(i, 111), high, 8f)); }
            for (int i = 0; i < 40; i++) far.Lump(new Vector3((i - 19.5f) * 7f, -64f + 6f * Hash(i, 112), 10f + 40f * Hash(i, 113)), new Vector3(12f, 6f + 6f * Hash(i, 114), 8f), Quaternion.identity, 0.26f, 8, 5);
            var sun = new Vector3(0.42f, 0.86f, -0.3f).normalized;
            float Lit(Vector3 p, Vector3 n) => 0.1f + 0.7f * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, sun)), 1.15f) * Mathf.InverseLerp(-80f, 50f, p.y) - 0.0016f * Mathf.Max(0f, p.z) + 0.08f * Mathf.InverseLerp(-30f, 60f, p.y) + 0.07f * Modelling.Noise(p * 0.1f, 17f);
            Modelling.Shade(end, s.Done("high bridge"), stone, Lit);
            Modelling.Shade(end, c.Done("high bridge cables"), stone, (p, n) => 0.12f + 0.3f * Mathf.InverseLerp(-20f, 70f, p.y));
            Modelling.Shade(end, far.Done("drowned town"), stone, (p, n) => 0.05f + 0.2f * Mathf.Max(0f, n.y));
            Veil light = Before(end);
            light.Glow(new Vector3(14f, 96f, 50f), new Vector3(270f, 170f, 1f), t => Color.Lerp(t.Fog, Day, 0.5f) * 0.42f);
            for (int i = 0; i < 6; i++) light.Cloud(Look.CloudCard(i), false, new Vector3(-90f + 36f * i, -56f + 5f * Mathf.Sin(i * 2f), -12f), new Vector3(56f, 22f, 1f), t => { Color m = Color.Lerp(t.Fog, t.Rock, 0.08f); m.a = 0.5f; return m; });
            for (int i = 0; i < 5; i++) Light(end, new Vector3(-44f, -40f + 125f - i * 24f, 2f), i == 0 ? 2.2f : 1.3f, Sodium, i * 0.2f, 0.25f);
            return end;
        }

        // ---------------------------------------------------------------- out of the tunnel

        /// <summary>The far mouth of the transit tunnel: a square of concrete with its flood doors swung back and the ventilation house on top.</summary>
        void FloodDoors()
        {
            Material[] wall = { Concrete(0.5f, 15f), Concrete(0.68f, 11f) };
            Transform g = Hole("Flood Doors", wall, (a, u) => 14.8f + 2.4f * Mathf.Abs(2f * u - 1f) + 1.4f * Mathf.Pow(Mathf.Sin(2f * a), 2f), a => 72f, 0f, 20f, 1.4f, (a, r, face) => face == 0 || Mathf.Sin(a * 9f) > 0.5f ? 1 : 0);
            Sculpt ribs = new Sculpt(), iron = new Sculpt(), weed = new Sculpt(), lamp = new Sculpt();
            for (int i = 0; i < 9; i++) ribs.Box(new Vector3((i - 4f) * 12f, 44f, -1.6f), new Vector3(3.4f, 40f, 4f));
            ribs.Box(new Vector3(0f, 24.6f, -2.4f), new Vector3(112f, 4f, 6f)).Box(new Vector3(0f, 65f, -2f), new Vector3(116f, 4.4f, 7f)).Box(new Vector3(0f, -22f, -5f), new Vector3(90f, 5f, 12f));
            for (int s = -1; s <= 1; s += 2)
            {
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
            Portal(g);
        }

        // ---------------------------------------------------------------- the Interchange

        void Interchange()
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

        /// <summary>The stack at the middle of it: five roads one over another, curving through each other, with one that ends in the air.</summary>
        Transform Stack()
        {
            Transform end = Node("The Stack", Vector3.zero);
            Material stone = Sunk(t => Color.Lerp(t.Rock, Sodium, 0.3f) * 1.05f);
            Sculpt s = new Sculpt(), lamps = new Sculpt();
            Veil light = Before(end);
            // Each is an arc: where it starts, where it goes through, where it ends, how wide.
            (Vector3 a, Vector3 b, Vector3 c, float wide)[] roads =
            {
                (new Vector3(-140f, 6f, 10f), new Vector3(-6f, 24f, 2f), new Vector3(140f, 1f, 30f), 9f),
                (new Vector3(-140f, 40f, 48f), new Vector3(20f, 30f, 26f), new Vector3(118f, 66f, 0f), 9f),
                (new Vector3(-106f, -52f, -6f), new Vector3(-54f, 10f, 24f), new Vector3(44f, 60f, 50f), 7.4f),
                (new Vector3(140f, -30f, 0f), new Vector3(26f, -18f, 16f), new Vector3(-130f, -28f, 46f), 9f),
                (new Vector3(118f, -58f, -8f), new Vector3(62f, 6f, 10f), new Vector3(22f, 49f, 6f), 7.4f)
            };
            for (int r = 0; r < roads.Length; r++)
            {
                (Vector3 a, Vector3 b, Vector3 c, float wide) = roads[r];
                Vector3 mid = b * 2f - (a + c) * 0.5f;
                Vector3 At(float u) => (1f - u) * (1f - u) * a + 2f * u * (1f - u) * mid + u * u * c;
                const int bits = 26;
                for (int i = 0; i < bits; i++)
                {
                    Vector3 p = At(i / (float)bits), q = At((i + 1f) / bits), d = q - p, m = (p + q) * 0.5f, flat = new Vector3(d.z, 0f, -d.x).normalized;
                    Quaternion turn = Quaternion.LookRotation(d);
                    s.Box(m, new Vector3(wide, 1.6f, d.magnitude * 1.03f), turn).Box(m - Vector3.up * 2.1f, new Vector3(wide * 0.5f, 2.8f, d.magnitude * 1.03f), turn);
                    for (int e = -1; e <= 1; e += 2) s.Box(m + flat * (e * wide * 0.48f) + Vector3.up * 1.6f, new Vector3(0.7f, 1.7f, d.magnitude * 1.03f), turn);
                    if (i % 4 == 2)
                    {
                        float foot = -78f;
                        if (r < 4 && (i / 4 + r) % 2 == 0) s.Rod(new Vector3(m.x, foot, m.z), m - Vector3.up * 3f, 2.2f, 8, 1.8f).Box(m - Vector3.up * 4.4f, new Vector3(wide * 0.8f, 2.4f, 3.4f), turn);
                        s.Beam(m + flat * wide * 0.46f, m + flat * wide * 0.46f + Vector3.up * 9f, 0.4f).Beam(m + flat * wide * 0.46f + Vector3.up * 9f, m + Vector3.up * 9.6f, 0.34f);
                        if (Hash(i, r + 180) > 0.3f) { lamps.Box(m + Vector3.up * 9.2f, new Vector3(1.7f, 0.5f, 0.8f)); light.Glow(m + new Vector3(0f, 7f, -3f), new Vector3(17f, 17f, 1f), t => Sodium * 0.26f); }
                    }
                    if (Hash(i, r + 190) < 0.55f) s.Box(m + Vector3.up * 1.9f + flat * ((i % 2 - 0.5f) * wide * 0.4f), new Vector3(2f, 1.8f, 4.4f), turn);
                }
                if (r == 4) for (int k = 0; k < 7; k++) s.Beam(c + new Vector3(0f, -1f, (k - 3f) * 1.1f), c + new Vector3(-3f - 4f * Hash(k, 194), 0.5f - 4f * Hash(k, 195), (k - 3f) * 1.3f), 0.24f);
            }
            Modelling.Shade(end, s.Done("the stack"), stone, (p, n) =>
            {
                // Lamps shine down on what faces up; the green of the water comes in at the left on the rest.
                float up = Mathf.Max(0f, n.y), side = Mathf.Max(0f, Vector3.Dot(n, new Vector3(-0.6f, 0.35f, -0.72f).normalized));
                return 0.08f + 0.44f * up + 0.34f * side - 0.0022f * Mathf.Max(0f, p.z) - 0.1f * Mathf.InverseLerp(-20f, -74f, p.y) + 0.07f * Modelling.Noise(p * 0.09f, 53f);
            });
            MeshKit.Child(end, "Lamps", lamps.Done("stack lamps"), Distant(t => Sodium * 1.2f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 7; i++) light.Cloud(Look.CloudCard(i), false, new Vector3(-100f + 34f * i, -60f + 6f * Mathf.Sin(i * 2f), -14f), new Vector3(56f, 26f, 1f), t => { Color m = t.Fog * 1.1f; m.a = 0.55f; return m; });
            light.Glow(new Vector3(0f, 4f, 60f), new Vector3(240f, 150f, 1f), t => Color.Lerp(t.Fog, Sodium, 0.3f) * 0.36f);
            return end;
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
        void OpenGates()
        {
            Transform g = Node("The Outer Gates", Vector3.zero);
            Sculpt stone = new Sculpt(), wood = new Sculpt(), iron = new Sculpt(), weed = new Sculpt(), lamp = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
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
            for (int s = -1; s <= 1; s += 2) Light(g, new Vector3(s * 21f, 33f, -5f), 0.8f, Sodium, s * 0.2f, 0.3f);
            Portal(g);
        }

        void Chamber()
        {
            // The walls: great blocks in courses, hollowed by the water, leaning back as they rise; green to the old tide line, bare over it.
            Material[] wall = { Concrete(0.42f, 13f), Concrete(0.6f, 10f), Weeds(0.62f), Concrete(0.88f, 12f) };
            const int rows = 44, courses = 15;
            for (int s = -1; s <= 1; s += 2)
            {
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
            for (int i = 0; i < 3; i++) Set("Lock Bridge", over, mats, (i + 0.4f) * Span / 3f);
            Sculpt[] ship = Freighter(true);
            var wreck = new[] { ship[0].Done("lock wreck"), ship[1].Done("lock wreck") };
            for (int i = 0; i < 2; i++) wreck[i] = Moved(wreck[i], new Vector3(i * 0f, -27f, 0f), Quaternion.Euler(4f, 7f, 62f), 0.62f);
            for (int i = 0; i < 2; i++) wreck[i] = Press(wreck[i], 15f);
            for (int i = 0; i < 4; i++) Set("Broken Hull", new[] { wreck[0], wreck[1] }, new[] { mats[1], mats[2] }, (i + 0.6f) * Span / 4f);
            for (int i = 0; i < 6; i++) Card(true, i, new Vector3(Mathf.Lerp(-12f, 12f, Hash(i, 272)), 24f, (i + 0.5f) * Span / 6f), new Vector3(0f, 0f, 9f), new Vector2(8f, 60f), 0.1f, t => t.Accent, 0.4f);
        }

        /// <summary>The far gates, shut: two leaves leaning together against the sea, water standing out of every joint.</summary>
        Transform ShutGates()
        {
            Transform end = Node("The Inner Gates", Vector3.zero);
            Material wood = Sunk(t => Color.Lerp(t.Rock, new Color(0.42f, 0.4f, 0.28f), 0.5f)), iron = Sunk(t => Color.Lerp(t.Rock, new Color(0.5f, 0.62f, 0.52f), 0.5f)), stone = Sunk(t => Color.Lerp(t.Rock, t.Accent, 0.22f));
            Sculpt w = new Sculpt(), f = new Sculpt(), s = new Sculpt();
            const float half = 56f, top = 40f;
            for (int k = -1; k <= 1; k += 2)
            {
                // Leaning in to meet each other, away from you, as they must with the sea behind them.
                Vector3 heel = new Vector3(k * half, 0f, -2f), toe = new Vector3(k * 0.7f, 0f, 15f), d = toe - heel;
                float wide = d.magnitude;
                Quaternion q = Quaternion.LookRotation(Vector3.Cross(d.normalized, Vector3.up) * (k > 0 ? -1f : 1f), Vector3.up);
                Vector3 P(float u, float y, float z) => heel + d * u + Vector3.up * y + Vector3.back * z;
                for (int i = 0; i < 18; i++) w.Box(P((i + 0.5f) / 18f, -14f, 0.4f * Hash(i, 280)), new Vector3(wide / 18f * 0.93f, 104f + 1.6f * Hash(i, 281), 2f), q);
                foreach (float y in new[] { -52f, -36f, -21f, -7f, 7f, 21f, 34f }) { f.Box(P(0.5f, y, 2.4f), new Vector3(wide, 3f, 3f), q).Box(P(0.5f, y + 1.7f, 3f), new Vector3(wide, 0.6f, 4.6f), q); }
                foreach (float u in new[] { 0.02f, 0.27f, 0.51f, 0.75f, 0.985f }) f.Box(P(u, -14f, 2f), new Vector3(u > 0.9f || u < 0.1f ? 4.4f : 2.2f, 106f, 3.6f), q);
                // Paddles let into the foot, their rods and the racks above that lift them.
                for (int i = 0; i < 2; i++) { float u = 0.39f + 0.24f * i; f.Box(P(u, -44f, 4f), new Vector3(8f, 11f, 2f), q).Beam(P(u, -38f, 4.4f), P(u, 46f, 4.4f), 0.7f).Box(P(u, 45f, 4.4f), new Vector3(3.4f, 7f, 3f), q); }
                f.Box(P(0.5f, top - 1f, 5f), new Vector3(wide * 1.02f, 0.8f, 6f), q);
                for (int i = 0; i < 13; i++) f.Beam(P((i + 0.5f) / 13f, top - 1f, 7.6f), P((i + 0.5f) / 13f, top + 5f, 7.6f), 0.5f);
                f.Beam(P(0f, top + 5f, 7.6f), P(1f, top + 5f, 7.6f), 0.5f);
                // The wall it hangs from, its courses, and the engine house.
                for (int i = 0; i < 12; i++) s.Box(new Vector3(k * (half + 36f + 0.8f * (i % 2)), -66f + i * 9.6f, 4f), new Vector3(70f, 9f, 24f));
                s.Rod(new Vector3(k * (half + 3f), -70f, -4f), new Vector3(k * (half + 3f), top + 5f, -4f), 6f, 16).Box(new Vector3(k * (half + 34f), top + 8f, 2f), new Vector3(74f, 4f, 30f));
                s.Pier(new Vector3(k * (half + 22f), top + 10f, 4f), new[] { new Vector3(0f, 14f, 9f), new Vector3(18f, 13f, 8f), new Vector3(20f, 15f, 10f), new Vector3(23f, 15f, 10f), new Vector3(30f, 6f, 4f) }, 1f, Quaternion.identity);
            }
            float Lit(Vector3 p, Vector3 n) => 0.09f + 0.46f * Mathf.Max(0f, n.y) * Mathf.InverseLerp(-90f, 40f, p.y) + 0.44f * Mathf.Max(0f, Vector3.Dot(n, new Vector3(-0.55f, 0.5f, -0.66f).normalized)) * Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(-50f, 44f, p.y)) + 0.1f * Modelling.Noise(new Vector3(p.x * 0.14f, p.y * 0.03f, 0f), 71f)
                // Dark in the middle, where the fight is.
                - 0.1f * Mathf.Exp(-(p.x * p.x + p.y * p.y) / 1100f);
            Modelling.Shade(end, w.Done("inner gate boards"), wood, Lit);
            Modelling.Shade(end, f.Done("inner gate frame"), iron, Lit);
            Modelling.Shade(end, s.Done("inner gate wall"), stone, Lit);
            Veil light = Before(end);
            // Daylight over the top of them, and the leaks: thin where they start, spreading as they come down.
            light.Glow(new Vector3(0f, 78f, 30f), new Vector3(230f, 110f, 1f), t => t.Accent * 0.3f);
            float[] at = { -47f, -31f, -17f, 0f, 21f, 36f, 50f }, from = { 6f, 33f, -8f, 20f, 33f, -6f, 20f };
            for (int i = 0; i < at.Length; i++)
                for (int k = 0; k < 3; k++)
                    light.Glow(new Vector3(at[i] + 0.8f * k, from[i] - 8f - 17f * k, -3f - 2f * k), new Vector3(3.4f + 3.4f * k, 26f, 1f), t => Color.Lerp(t.Accent, Color.white, 0.3f) * (0.2f - 0.045f * k));
            for (int i = 0; i < 7; i++) light.Cloud(Look.CloudCard(i), false, new Vector3(-72f + 24f * i, -56f + 4f * Mathf.Sin(i * 2f), -14f), new Vector3(42f, 24f, 1f), t => { Color c = Color.Lerp(t.Fog, t.Accent, 0.12f); c.a = 0.5f; return c; });
            for (int k = -1; k <= 1; k += 2) Light(end, new Vector3(k * (half + 22f), top + 22f, -5f), 2f, Sodium, k * 0.2f, 0.3f);
            return end;
        }
    }
}
