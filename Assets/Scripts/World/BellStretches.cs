using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 56, The Bell Shaft (RSG-T272). The Belfries, towers that lean on one another across a drop with no floor, bridged at every
    /// height and hung with bells as big as ships; the Casting Pit under them, where the bells are made and the cracked ones are left,
    /// hot metal still in the runners; and the Ringing Loft, the frame that works them all: wheels, ropes and beams, going up out of
    /// sight. It is wide and plain in the middle, because Firebrand swings the whole width of it.
    /// </summary>
    public sealed class BellStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<BellStretches>(56);

        readonly List<(Transform T, float Late, float Way)> wheels = new List<(Transform, float, float)>();

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Belfries", Build = Belfries, Mark = GreatBell,
                Look = t => { t.Rock = new Color(0.5f, 0.39f, 0.36f); t.FogStart = 30f; t.FogEnd = 160f; },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.3f, Size = 28f, From = 200f, To = 340f }
            },
            new District
            {
                Name = "The Casting Pit", From = 0.32f, Gate = Culvert, Build = Pit, Mark = Furnace,
                Look = t => { t.Rock = new Color(0.31f, 0.25f, 0.23f); t.Accent = new Color(1f, 0.56f, 0.22f); t.Fog = new Color(0.16f, 0.085f, 0.05f); t.Background = new Color(0.055f, 0.028f, 0.02f); t.FogStart = 24f; t.FogEnd = 140f; },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.34f, Size = 26f, Tint = 0.12f }
            },
            new District
            {
                Name = "The Ringing Loft", From = 0.66f, Gate = Headframe, Build = Loft, Mark = Louvres,
                Look = t => { t.Rock = new Color(0.27f, 0.28f, 0.31f); t.Accent = new Color(0.74f, 0.82f, 0.95f); t.Fog = new Color(0.1f, 0.12f, 0.16f); t.Background = new Color(0.035f, 0.042f, 0.062f); t.FogStart = 30f; t.FogEnd = 165f; },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.22f, Size = 26f, Pale = 0.1f }
            }
        };

        protected override void Stir(float dt)
        {
            // Bell wheels turn a part of the way and come back: long, slow, each with its own weight.
            foreach (var w in wheels) if (w.T.parent.gameObject.activeSelf) w.T.localRotation = Quaternion.Euler(70f * Mathf.Sin(Clock * 0.55f * w.Way + w.Late), 0f, 0f);
        }

        Material[] Courses() => new[] { Solid(t => t.Rock * 0.68f, 0.09f, Surface.Stone, 9f), Solid(t => t.Rock * 0.98f, 0.1f, Surface.Stone, 11f), Solid(t => Color.Lerp(t.Rock, t.Background, 0.4f) * 0.16f, 0.03f) };
        Material Bronze(float bright) => Solid(t => Color.Lerp(new Color(0.36f, 0.27f, 0.15f), t.Accent, 0.12f) * bright, 0.12f, Surface.Plate, 11f);
        Material Iron() => Solid(t => t.Rock * 0.42f, 0.06f, Surface.Plate, 6f);

        // ---------------------------------------------------------------- the Belfries

        async void Belfries()
        {
            Material[] stone = Courses();
            Material bronze = Bronze(1f), iron = Iron(), lamp = Shine(t => t.Accent * 1.1f);
            Material[] of = { stone[0], stone[1], stone[2], bronze, iron, lamp };

            // Towers of four kinds, every one leaning in over the lane at the top, their feet out of sight.
            const int kinds = 4, rows = 8;
            var tower = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                var s = Sculpts(6);
                float lean = new[] { 7f, 3f, 10f, -2f }[k], w = 13f + 2f * (k % 2), x = 33f + 2f * (k % 3), foot = -49f;
                Quaternion q = Quaternion.Euler(0f, 5f * (k - 1.5f), lean);
                Vector3 P(float a, float y, float z) => new Vector3(x, foot, 0f) + q * new Vector3(a, y, z);
                Tower(s, new Vector3(x, foot, 0f), q, w * 1.15f, w * 1.15f, 7, 8.6f, 4, k * 13);
                float at = 7 * 8.6f, half = w * 0.42f;
                // The bell stage: four piers, an arch on every side, a bell in it, a steep roof over.
                for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) Ashlar(s[0], P(a * half, at + 6f, b * half), new Vector3(2.6f, 12.4f, 2.6f), q, a + b * 3 + k);
                Ashlar(s[1], P(0f, at + 13f, 0f), new Vector3(half * 2f + 4.5f, 2.2f, half * 2f + 4.5f), q, k + 9);
                Bell(s[3], s[4], P(0f, at + 11.6f, 0f), 8f, q);
                s[2].Tube(new[] { P(0f, at + 14f, 0f), P(0f, at + 19f, 0f), P(0f, at + 34f, 0f) }, new[] { half + 3f, half * 0.72f, 0f }, 4 + 4 * (k % 2));
                // Balconies with a lamp at each corner.
                for (int f = 3; f < 7; f += 2)
                {
                    s[1].Box(P(0f, f * 8.6f, 0f), new Vector3(w * 1.02f + 3f, 0.7f, w * 1.02f + 3f), q);
                    for (int c = -1; c <= 1; c++) { s[4].Beam(P(-w * 0.51f - 1.2f, f * 8.6f, c * w * 0.5f), P(-w * 0.51f - 1.2f, f * 8.6f + 2f, c * w * 0.5f), 0.25f); s[5].Lump(P(-w * 0.51f - 1.2f, f * 8.6f + 2.3f, c * w * 0.5f), new Vector3(0.28f, 0.4f, 0.28f), Quaternion.identity, 0f, 6, 4); }
                    s[4].Beam(P(-w * 0.51f - 1.2f, f * 8.6f + 1.4f, -w * 0.5f), P(-w * 0.51f - 1.2f, f * 8.6f + 1.4f, w * 0.5f), 0.16f);
                }
                tower[k] = Cast("belfry", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < rows; i++)
                for (int s = 0; s < 2; s++)
                    Set("Belfry", tower[(i * 3 + s * 2) % kinds], of, (i + 0.25f + 0.5f * s) * Span / rows, 0f, s == 1);

            // Bridges from one to another above the lane and below it, a bell under every high one, hung to the side.
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var s = Sculpts(6);
                float high = new[] { 24f, -21f, 34f }[k], tilt = new[] { 4f, -6f, -8f }[k];
                Quaternion q = Quaternion.Euler(0f, 0f, tilt);
                const int n = 22;
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) * 0.5f) * 2.5f, pier = Mathf.Abs(Mathf.Repeat(x / 13.75f, 1f) - 0.5f) * 2f, drop = 1f + 3.2f * pier * pier * pier;
                    Vector3 P(float y, float z) => q * new Vector3(x, high + y, z);
                    s[i % 5 == 0 ? 0 : 1].Box(P(-drop * 0.5f, 0f), new Vector3(2.52f, drop, 5f), q);
                    for (int e = -1; e <= 1; e += 2) { s[1].Box(P(1.1f, 2.4f * e), new Vector3(2.52f, 0.4f, 0.5f), q); s[0].Box(P(0.5f, 2.4f * e), new Vector3(0.6f, 1.1f, 0.4f), q); }
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    float x = (k == 1 ? 9f : 17f) * e, size = k == 0 ? 11f : 8f;
                    Vector3 hung = q * new Vector3(x, high - 2.2f, 0f) + Vector3.down * (k == 1 ? 3f : 2f);
                    if (k == 2 && e > 0) continue;
                    s[4].Beam(q * new Vector3(x, high - 1f, 0f), hung, 0.6f);
                    Bell(s[3], s[4], hung, size, Quaternion.Euler(4f * e, 0f, 3f));
                }
                Mesh[] made = Cast("bridge", false, s);
                for (int i = 0; i < (k == 2 ? 3 : 4); i++) Set("Bridge", made, of, (i + 0.12f + 0.3f * k) * Span / (k == 2 ? 3f : 4f), 0f, i % 2 == 1);
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) { float side = i % 2 * 2f - 1f; Card(false, i, new Vector3(side * (10f + 16f * Hash(i, 400)), -36f + 7f * Hash(i, 401), (i + 0.5f) * Span / 9f), new Vector3(0f, 0f, 30f * Hash(i, 402)), new Vector2(54f, 22f), 0.55f, t => Color.Lerp(t.Fog, t.Background, 0.2f), 0.3f); }
            await Slices.Breath;
            for (int i = 0; i < 6; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * 16f, 18f, (i + 0.5f) * Span / 6f), new Vector3(0f, 0f, side * -20f), new Vector2(8f, 70f), 0.14f, t => t.Accent, 0.3f); }
        }

        /// <summary>The one they all follow: a bell between two towers at the end of the shaft, the low sun behind it.</summary>
        Transform GreatBell()
        {
            Transform n = Node("Great Bell", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.35f), 0.7f, 0.15f), gold = Hazes(t => Color.Lerp(new Color(0.5f, 0.36f, 0.18f), t.Accent, 0.3f), 0.85f, 0.1f);
            var s = Sculpts(3);
            for (int k = -1; k <= 1; k += 2)
            {
                Tower(s, new Vector3(50f * k, -70f, 12f), Quaternion.Euler(0f, 0f, 3f * k), 34f, 30f, 7, 17f, 4, k + 6);
                s[2].Tube(new[] { new Vector3(44f * k, 48f, 12f), new Vector3(42.5f * k, 78f, 12f) }, new[] { 21f, 0f }, 4);
                Tower(s, new Vector3(102f * k, -70f, 34f), Quaternion.Euler(0f, 0f, 5f * k), 30f, 26f, 6, 15f, 4, k + 16);
            }
            for (int i = 0; i < 16; i++) s[i % 2].Box(new Vector3((i - 7.5f) * 5f, 43f + 0.05f * Mathf.Pow(Mathf.Abs(i - 7.5f), 2f), 12f), new Vector3(5.1f, 6f, 13f));
            Relief(n, s[0].Done("towers"), tone, new Vector3(0.1f, 0.6f, -0.5f).normalized);
            Relief(n, s[1].Done("courses"), tone, new Vector3(0.1f, 0.8f, -0.5f).normalized);
            Part(n, "Dark", s[2].Done("dark"), tone[0], Vector3.zero, Vector3.zero, Vector3.one);
            Sculpt bell = new Sculpt(), clapper = new Sculpt();
            Bell(bell, clapper, new Vector3(0f, 39f, 6f), 44f, Quaternion.identity);
            Relief(n, bell.Done("great bell"), gold, new Vector3(-0.55f, 0.4f, -0.6f).normalized);
            Part(n, "Clapper", clapper.Done("clapper"), tone[1], Vector3.zero, Vector3.zero, Vector3.one);
            Before(n).Glow(new Vector3(0f, 8f, 50f), new Vector3(120f, 110f, 1f), t => Color.Lerp(t.Fog, t.Accent, 0.4f) * 0.7f);
            return n;
        }

        // ---------------------------------------------------------------- the Casting Pit

        /// <summary>The foot of the shaft: a culvert of old brick with a cracked bell driven into the face of it.</summary>
        async void Culvert()
        {
            Material[] stone = Courses();
            Transform g = Hole("Culvert", new[] { stone[0], stone[2] }, (a, u) => 15.6f, a => 88f, -8f, 8f, 1.4f, (a, r, f) => f == 0 ? 1 : 0, false);
            var s = Sculpts(4);
            await Slices.Breath;
            for (int c = 0; c < 3; c++) for (int i = 0; i < 34; i++) { float a = (i + 0.5f * (c % 2)) * Tunnel.TwoPi / 34f; Ashlar(s[c % 2], Around(a, 16.6f + 2.5f * c, -9.6f + 0.9f * c), new Vector3(2.4f, 2.9f + 0.45f * c, 3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), i + c * 40); }
            Bell(s[2], s[3], new Vector3(-31f, 30f, -9f), 26f, Quaternion.Euler(-24f, 0f, 38f));
            Bell(s[2], s[3], new Vector3(33f, -14f, -13f), 15f, Quaternion.Euler(-60f, 0f, -30f));
            On(g, stone[0], s[0]);
            On(g, stone[1], s[1]);
            On(g, Bronze(0.9f), s[2]);
            On(g, Iron(), s[3]);
            await Slices.Breath;
            Portal(g);
        }

        async void Pit()
        {
            Material[] stone = Courses();
            Material bronze = Bronze(0.85f), green = Solid(t => Color.Lerp(new Color(0.2f, 0.26f, 0.22f), t.Rock, 0.4f), 0.08f, Surface.Plate, 9f), clay = Grained(Grain.Kind.Stone, t => Color.Lerp(t.Rock, new Color(0.45f, 0.3f, 0.2f), 0.4f) * 0.85f, 0.1f, 12f, 0.03f), iron = Iron(), hot = Shine(t => t.Accent * 0.95f), floor = Solid(t => t.Rock * 0.5f, 0.06f, Surface.Sand, 14f);

            // The pit: a sand floor, brick walls in tall blind arches, soot above.
            Sweep("Floor", Half, 20, z =>
            {
                float u = Round(z), a = Mathf.Sin(u * 2f), b = Mathf.Sin(u * 3f + 1f);
                return new[] { new Vector2(-52f, -13f), new Vector2(-38f, -15f + a), new Vector2(-26f, -19.5f), new Vector2(-14f, -21.4f), new Vector2(0f, -22f + 0.3f * b), new Vector2(14f, -21.4f), new Vector2(26f, -19.5f), new Vector2(38f, -15f - b), new Vector2(52f, -13f) };
            }, new[] { floor }, (r, e) => 0, 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                int side = s;
                Sweep("Arcade", Half, 100, z =>
                {
                    float cell = Mathf.Abs(Mathf.Repeat(z / (Half / 5f), 1f) - 0.5f) * 2f;      // 0 in the middle of an arch, 1 at the pier
                    float deep = cell > 0.72f ? 0f : 6f, crown = cell > 0.72f ? 12f : 4f + 15f * Mathf.Sqrt(1f - cell * cell / 0.52f);
                    return new[] { new Vector2((37f + deep) * side, -26f), new Vector2((37f + deep) * side, crown), new Vector2(36.6f * side, crown + 0.1f), new Vector2(36.6f * side, 23f), new Vector2(34f * side, 24.5f), new Vector2(34f * side, 27f), new Vector2(39f * side, 28f), new Vector2(40f * side, 62f) };
                }, stone, (r, e) => e == 0 ? 2 : e == 3 || e == 4 ? 1 : 0, side, false);
            }

            // Along both sides what the pit is for: moulds under their strickles, bells just broken out, and the ones that cracked.
            var yard = new Mesh[4][];
            for (int k = 0; k < 4; k++)
            {
                await Slices.Breath;
                var s = Sculpts(6);         // clay, iron, bronze, green, hot, brick
                float x = 25f + 1.5f * (k % 2);
                if (k == 0)
                {
                    // A mould, banded with iron, its channel full.
                    s[0].Lathe(new[] { new Vector2(9.2f, -22f), new Vector2(8.8f, -14f), new Vector2(6.9f, -6f), new Vector2(5.2f, -1f), new Vector2(2.2f, 0.4f), new Vector2(1.7f, 2f), new Vector2(0f, 2f) }, 20, new Vector3(x, 0f, 0f), Quaternion.identity);
                    for (int i = 0; i < 4; i++) { float y = -18f + 4.6f * i, r = 9.3f - 0.5f * i - 0.12f * i * i; s[1].Lathe(new[] { new Vector2(r, y - 0.4f), new Vector2(r + 0.35f, y - 0.4f), new Vector2(r + 0.35f, y + 0.4f), new Vector2(r, y + 0.4f) }, 20, new Vector3(x, 0f, 0f), Quaternion.identity); }
                    s[4].Tube(new[] { new Vector3(x, 2.2f, 0f), new Vector3(x + 5f, 3f, 1f), new Vector3(x + 12.5f, 4.4f, 2f) }, new[] { 0.42f, 0.42f, 0.42f }, 6, 0.4f);
                    s[5].Box(new Vector3(x + 7.5f, 2.6f, 1.2f), new Vector3(13f, 1f, 2.4f), Quaternion.Euler(0f, -9f, 7f));
                    for (int i = 0; i < 3; i++) s[1].Beam(new Vector3(x + 4f + 3.6f * i, 2f, 1.2f), new Vector3(x + 4f + 3.6f * i, -20f, 1.2f), 0.6f);
                }
                else if (k == 1)
                {
                    // A finished one on timbers, under a gantry.
                    Bell(s[2], s[1], new Vector3(x + 1f, -2.2f, 0f), 17f, Quaternion.identity);
                    for (int i = -1; i <= 1; i++) s[5].Box(new Vector3(x + 1f, -20.6f, 5f * i), new Vector3(22f, 1.7f, 1.7f));
                    for (int i = -1; i <= 1; i += 2) { Lattice(s[1], new Vector3(x + 1f, -21f, 11f * i), new Vector3(x + 1f, 9f, 11f * i), 2f, 1.4f, 0.35f, 9); }
                    Lattice(s[1], new Vector3(x + 1f, 10f, -12f), new Vector3(x + 1f, 10f, 12f), 2f, 2.2f, 0.4f, 8);
                    Chain(s[1], new Vector3(x + 1f, 9f, 0f), new Vector3(x + 1f, -2.2f, 0f), 0f, 1.1f);
                }
                else if (k == 2)
                {
                    // The cracked: thrown one on another and gone green.
                    Bell(s[3], s[1], new Vector3(x + 9f, -9f, -3f), 17f, Quaternion.Euler(20f, 0f, -72f));
                    Bell(s[3], s[1], new Vector3(x - 1f, -10f, 9f), 11f, Quaternion.Euler(-68f, 20f, 10f));
                    Bell(s[2], s[1], new Vector3(x + 6f, -2f, 6f), 13f, Quaternion.Euler(40f, 0f, 50f));
                    Bell(s[3], s[1], new Vector3(x - 2f, -21.5f, -10f), 8f, Quaternion.Euler(180f, 0f, 14f));
                }
                else
                {
                    // Brick stacks, and a crucible tipped on its trunnions with the heat still in it.
                    Vector2[] pot = { new Vector2(0f, -5f), new Vector2(3.6f, -4.6f), new Vector2(5f, -1f), new Vector2(5.4f, 4f), new Vector2(4.7f, 4f), new Vector2(4.2f, 2.6f) };
                    Quaternion tip = Quaternion.Euler(0f, 0f, 24f);
                    Vector3 at = new Vector3(x + 2f, -7f, 0f);
                    s[1].Lathe(pot, 18, at, tip);
                    s[4].Tube(new[] { at + tip * new Vector3(0f, 2.3f, 0f), at + tip * new Vector3(0f, 2.7f, 0f) }, new[] { 4.35f, 4.35f }, 18);
                    for (int i = -1; i <= 1; i += 2) { s[1].Tube(new[] { at + new Vector3(0f, 0f, 4.6f * i), at + new Vector3(0f, 0f, 8f * i) }, new[] { 1f, 1f }, 8); Ashlar(s[5], at + new Vector3(0f, -7.5f, 7.6f * i), new Vector3(5f, 14.5f, 2.6f), Quaternion.identity, i + 4); }
                    for (int i = 0; i < 8; i++) Ashlar(s[5], new Vector3(x + 7f - 3f * (i % 3), -19.8f + 1.9f * (i / 3), 13f + 1.4f * (i % 2)), new Vector3(2.9f, 1.8f, 4f), Quaternion.Euler(0f, 5f * Hash(i, 410), 0f), i);
                }
                yard[k] = Cast("casting", false, s);
                Smooth(0.6f, yard[k][0]);
                Smooth(0.6f, yard[k][2]);
                Smooth(0.6f, yard[k][3]);
            }
            Material[] of = { clay, iron, bronze, green, hot, stone[1] };
            await Slices.Breath;
            for (int i = 0; i < 8; i++) for (int s = 0; s < 2; s++) Set("Casting", yard[(i + s * 2 + i / 4) % 4], of, (i + 0.25f + 0.5f * s) * Span / 8f, 0f, s == 1);

            // Runners of hot metal in the sand of the floor, and cranes that go across overhead.
            var runner = Sculpts(3);
            const float bay = Span / 5f;
            for (int k = -1; k <= 1; k += 2)
            {
                await Slices.Breath;
                var p = new Vector3[9];
                var r = new float[9];
                for (int i = 0; i < 9; i++) { float u = i / 8f; p[i] = new Vector3((10.5f + 2.2f * Mathf.Sin(u * Tunnel.TwoPi) * k) * k, -21.1f, (u - 0.5f) * bay); r[i] = 0.55f; }
                runner[0].Tube(p, r, 6, 0.5f);
                for (int i = 0; i < 14; i++) for (int e = -1; e <= 1; e += 2) { float u = (i + 0.5f) / 14f; Ashlar(runner[1], new Vector3((10.5f + 2.2f * Mathf.Sin(u * Tunnel.TwoPi) * k) * k + 1.35f * e, -21.2f, (u - 0.5f) * bay), new Vector3(1.3f, 1.3f, bay / 14.6f), Quaternion.identity, i + e); }
            }
            Mesh[] run = Cast("runner", false, runner);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Set("Runner", run, new[] { hot, stone[0], iron }, (i + 0.5f) * bay);
            var crane = Sculpts(2);
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) Lattice(crane[0], new Vector3(-36f, 25.5f, 2.6f * e), new Vector3(36f, 25.5f, 2.6f * e), 1.6f, 3.2f, 0.4f, 20);
            crane[0].Box(new Vector3(19f, 27.5f, 0f), new Vector3(7f, 2.4f, 6.6f));
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) Chain(crane[0], new Vector3(19f + 1.6f * e, 26f, 0f), new Vector3(19f, 14.5f, 0f), 0f, 0.9f);
            Bell(crane[1], crane[0], new Vector3(20f, 14.5f, 0f), 9f, Quaternion.Euler(5f, 0f, 0f));
            Mesh[] cranes = Cast("crane", false, crane);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Set("Crane", cranes, new[] { iron, bronze }, (i + 0.3f) * Span / 3f, 0f, i % 2 == 1);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * (11f + 14f * (i % 3 == 0 ? 1f : 0f)), -20f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(20f, 10f), 0.3f, t => t.Accent, 1.1f); }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Card(false, i, new Vector3((i % 2 * 2 - 1) * 14f, 34f, (i + 0.5f) * Span / 8f), new Vector3(0f, 0f, 30f * i), new Vector2(48f, 24f), 0.55f, t => t.Background * 0.8f, 0.2f);
            Flecks(hot, 8, 8, 0.08f, 14.6f, 26f, 5f, 1.8f);
        }

        /// <summary>The furnace at the head of the pit: a stack as wide as the pit, three doors, the middle one open.</summary>
        Transform Furnace()
        {
            Transform n = Node("Furnace", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.9f, 0.6f, 0.2f);
            var s = new Sculpt();
            const int rows = 26;
            for (int i = 0; i < rows; i++)
            {
                // Courses of brick, drawing in like a bottle.
                float y = -40f + 5f * i, half = i < 11 ? 62f - 0.8f * i : 53f * Mathf.Pow(0.86f, i - 10) + 9f;
                int count = Mathf.CeilToInt(half / 5f);
                for (int j = 0; j < count; j++)
                {
                    float x = -half + (j + 0.5f) * 2f * half / count;
                    s.Box(new Vector3(x, y, 10f - 14f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (half * half + 1f))) + (j + i) % 2 * 0.6f), new Vector3(2f * half / count - 0.3f, 4.7f, 8f));
                }
            }
            Relief(n, s.Done("furnace"), tone, new Vector3(0.4f, 0.5f, -0.5f).normalized);
            var frame = new Sculpt();
            for (int d = -1; d <= 1; d++)
            {
                // A door is an arch of light set in a ring of blocks; the outer two are banked down.
                var fire = new MeshKit();
                float x = 34f * d, wide = d == 0 ? 12f : 7.5f, spring = d == 0 ? -10f : -20f;
                Vector3 At(int i, float r) { float a = Mathf.PI * i / 14f; return new Vector3(x + Mathf.Cos(a) * r, spring + Mathf.Sin(a) * r, -11f); }
                fire.Quad(new Vector3(x - wide, -46f, -11f), new Vector3(x + wide, -46f, -11f), At(0, wide), At(14, wide), Vector3.back);
                for (int i = 0; i < 14; i++)
                {
                    fire.Tri(new Vector3(x, spring, -11f), At(i, wide), At(i + 1, wide), Vector3.back);
                    frame.Box((At(i, wide + 1.6f) + At(i + 1, wide + 1.6f)) * 0.5f, new Vector3(4.2f, (wide + 2f) * 0.215f, 5f), Quaternion.Euler(0f, 0f, 180f * (i + 0.5f) / 14f));
                }
                for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 8; i++) frame.Box(new Vector3(x + (wide + 1.6f) * e, spring - 2f - 4f * i, -11f), new Vector3(4.2f + 0.8f * (i % 2), 3.7f, 5f));
                float k = d == 0 ? 0.95f : 0.4f;
                Part(n, "Fire", fire.Build("fire"), Distant(t => Color.Lerp(t.Background, t.Accent, k)), Vector3.zero, Vector3.zero, Vector3.one);
            }
            Relief(n, frame.Done("doors"), tone, new Vector3(0.4f, 0.5f, -0.5f).normalized);
            Veil veil = Before(n);
            veil.Glow(new Vector3(0f, -10f, -20f), new Vector3(74f, 64f, 1f), t => t.Accent * 0.6f);
            for (int k = -1; k <= 1; k += 2) veil.Glow(new Vector3(34f * k, -18f, -18f), new Vector3(30f, 30f, 1f), t => t.Accent * 0.22f);
            return n;
        }

        // ---------------------------------------------------------------- the Ringing Loft

        Material Timber(Grain.Kind way, float bright) => Grained(way, t => Color.Lerp(t.Rock, new Color(0.34f, 0.29f, 0.24f), 0.35f) * bright, 0.08f, 7f, 0.04f, 0.8f);

        /// <summary>One bell wheel standing in the plane of the rail: a rim with its groove, crossed spokes, the headstock through it.</summary>
        static void Wheel(Sculpt wood, Sculpt iron, float radius)
        {
            const int n = 28;
            Vector3 At(float a, float r, float x) => new Vector3(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            for (int i = 0; i < n; i++)
            {
                float a = i * Tunnel.TwoPi / n, b = (i + 1.02f) * Tunnel.TwoPi / n;
                for (int e = -1; e <= 1; e += 2) wood.Beam(At(a, radius, 0.55f * e), At(b, radius, 0.55f * e), 0.75f);
                iron.Beam(At(a, radius - 0.1f, 0f), At(b, radius - 0.1f, 0f), 0.4f);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tunnel.TwoPi / 8f, b = a + Tunnel.TwoPi * 3f / 8f;
                wood.Beam(At(a, radius * 0.96f, 0.3f), At(b, radius * 0.96f, 0.3f), 0.6f);
                iron.Lump(At(a, radius, 0.9f), new Vector3(0.25f, 0.5f, 0.5f), Quaternion.identity, 0f, 6, 3);
            }
            iron.Tube(new[] { new Vector3(-2.4f, 0f, 0f), new Vector3(2.4f, 0f, 0f) }, new[] { 1.3f, 1.3f }, 10);
        }

        /// <summary>The way up into the loft: the great frame seen end on, beams crossed round a square trap.</summary>
        async void Headframe()
        {
            Material[] stone = Courses();
            Transform g = Hole("Headframe", new[] { stone[0], stone[2] }, (a, u) => 17f, a => 90f, -4f, 8f, 1.2f, (a, r, f) => f == 0 ? 1 : 0, false);
            Sculpt wood = new Sculpt(), iron = new Sculpt();
            await Slices.Breath;
            for (int l = 0; l < 3; l++)
                for (int k = 0; k < 4; k++)
                {
                    float r = 16.4f + 2.3f * l;
                    Quaternion q = Quaternion.Euler(0f, 0f, 90f * k + 45f * (l % 2));
                    wood.Box(q * new Vector3(0f, r, 0f) + Vector3.back * (6f + 2.4f * l), new Vector3(40f + 6f * l, 2.4f, 2.4f), q);
                    for (int e = -1; e <= 1; e++) iron.Box(q * new Vector3(13f * e, r, 0f) + Vector3.back * (7.3f + 2.4f * l), new Vector3(1.2f, 3f, 0.4f), q);
                }
            On(g, Timber(Grain.Kind.Along, 0.62f), wood);
            On(g, Iron(), iron);
            await Slices.Breath;
            Portal(g, 3f);
        }

        async void Loft()
        {
            Material post = Timber(Grain.Kind.Upright, 0.5f), rail = Timber(Grain.Kind.Along, 0.56f), wheel = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.5f, 0.36f), 0.55f) * 1.1f, 0.16f), iron = Iron(), bronze = Solid(t => Color.Lerp(new Color(0.3f, 0.27f, 0.22f), t.Accent, 0.12f) * 0.8f, 0.1f, Surface.Plate, 11f), rope = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.15f) * 0.6f, 0.08f);
            Material[] stone = Courses();

            // Walls of stone a long way out, and the frame standing free inside them.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                int side = s;
                Sweep("Loft Wall", Half, 24, z =>
                {
                    float p = Mathf.Repeat(z / (Half / 6f), 1f) < 0.5f ? 0f : 3f;
                    return new[] { new Vector2((52f + p) * side, -80f), new Vector2((52f + p) * side, -12f), new Vector2(50f * side, -10.5f), new Vector2(50f * side, -8f), new Vector2((53f + p) * side, -7f), new Vector2((53f + p) * side, 34f), new Vector2(51f * side, 35.5f), new Vector2(51f * side, 38f), new Vector2((54f + p) * side, 39f), new Vector2((54f + p) * side, 90f) };
                }, stone, (r, e) => e == 2 || e == 6 || e == 1 || e == 5 ? 1 : 0, side, false);
            }
            const int Frames = 7;
            var frame = new Mesh[2][];
            for (int k = 0; k < 2; k++)
            {
                await Slices.Breath;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
                for (int row = 0; row < 2; row++)
                {
                    float x = 19.5f + 15f * row;
                    a.Beam(new Vector3(x, -70f, 0f), new Vector3(x, 70f, 0f), 2.3f);
                    for (int l = -2; l <= 2; l++)
                    {
                        float y = 21f * l + 4f * k;
                        b.Beam(new Vector3(x, y, -Span / (2f * Frames)), new Vector3(x, y, Span / (2f * Frames)), 1.7f);
                        if (row == 0) a.Beam(new Vector3(x, y - 7f, 0f), new Vector3(x, y - 0.6f, 6.6f), 1f).Beam(new Vector3(x, y - 7f, 0f), new Vector3(x, y - 0.6f, -6.6f), 1f);
                        c.Box(new Vector3(x - 1.25f, y, 0f), new Vector3(0.3f, 3.4f, 1.3f)).Box(new Vector3(x - 1.25f, y, 0f), new Vector3(0.3f, 1.1f, 4.4f));
                        if (row == 0) b.Beam(new Vector3(x - 0.5f, y + 1.9f, 0f), new Vector3(x + 17f, y + 1.9f, 0f), 1.7f);
                    }
                }
                // High across, well over the lane, and as far below it.
                for (int e = -1; e <= 1; e += 2) { b.Beam(new Vector3(-20f, 27f * e, 1.7f), new Vector3(20f, 27f * e, 1.7f), 2.1f); a.Beam(new Vector3(-19f, 19f * e, 1.7f), new Vector3(-10f, 26.4f * e, 1.7f), 1.1f).Beam(new Vector3(19f, 19f * e, 1.7f), new Vector3(10f, 26.4f * e, 1.7f), 1.1f); }
                frame[k] = Cast("frame", false, a, b, c);
            }
            await Slices.Breath;
            for (int i = 0; i < Frames; i++) for (int s = 0; s < 2; s++) Set("Frame", frame[i % 2], new[] { post, rail, iron }, (i + 0.5f) * Span / Frames, 0f, s == 1);

            // The wheels, between the two rows of posts, each with the bell it swings and the rope that goes down from it.
            Mesh[] parts = new Mesh[4];
            await Slices.Breath;
            {
                Sculpt wood = new Sculpt(), metal = new Sculpt(), bell = new Sculpt(), tongue = new Sculpt();
                Wheel(wood, metal, 9f);
                wood.Box(new Vector3(4.4f, 0.4f, 0f), new Vector3(6f, 2.4f, 3f));
                Bell(bell, tongue, new Vector3(5.2f, -0.6f, 0f), 7f, Quaternion.identity);
                parts[0] = wood.Done("bell wheel"); parts[1] = metal.Done("bell wheel"); parts[2] = bell.Done("bell"); parts[3] = tongue.Done("clapper");
                Smooth(0.6f, parts[2]);
            }
            Material[] of = { wheel, iron, bronze, iron };
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, y = new[] { -9f, 13f, 1f, -20f, 17f, -3f }[i / 2 % 6];
                Transform t = Node("Bell Wheel", Vector3.zero), hub = Node("Hub", Vector3.zero);
                hub.SetParent(t, false);
                for (int k = 0; k < 4; k++) Part(hub, "Bell Wheel", parts[k], of[k], Vector3.zero, Vector3.zero, Vector3.one);
                t.localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);
                Stand(t, side * 23.5f, y, Back + (i + 0.5f) * Span / 12f);
                wheels.Add((hub, i * 1.7f, 0.8f + 0.35f * Hash(i, 420)));
            }

            // Ropes: dropped straight down from beam to beam in fours, tied off at the posts, and one slack across now and then.
            var ropes = new Mesh[2][];
            for (int k = 0; k < 2; k++)
            {
                await Slices.Breath;
                var s = new Sculpt();
                for (int i = 0; i < 4; i++) { float x = 17.8f + 0.9f * (i % 2), z = (i - 1.5f) * 1.7f + 2f * k; s.Tube(new[] { new Vector3(x, 60f, z), new Vector3(x, 5f, z + 0.3f), new Vector3(x, -60f, z) }, new[] { 0.2f, 0.2f, 0.2f }, 5); s.Lump(new Vector3(x, -6f + 5f * Hash(i, k + 430), z + 0.3f), new Vector3(0.45f, 1.9f, 0.45f), Quaternion.identity, 0f, 6, 4); }
                Cable(s, new Vector3(-19f, 26f, 4f), new Vector3(19f, 26f, 5f + 2f * k), 3.5f, 0.28f, 12);
                ropes[k] = Cast("ropes", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Set("Ropes", ropes[i % 2], new[] { rope }, (i + 0.15f) * Span / 6f, 0f, i % 2 == 0);

            await Slices.Breath;
            for (int i = 0; i < 8; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * 27f, 12f, (i + 0.5f) * Span / 8f), new Vector3(0f, 0f, side * -38f), new Vector2(9f, 90f), 0.17f, t => t.Accent, 0.25f); }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Card(false, i, new Vector3((i % 2 * 2 - 1) * (8f + 18f * Hash(i, 434)), -40f, (i + 0.5f) * Span / 8f), new Vector3(0f, 0f, 20f * i), new Vector2(60f, 24f), 0.5f, t => Color.Lerp(t.Fog, t.Background, 0.4f), 0.2f);
            Flecks(Solid(t => t.Accent * 0.5f, 0.4f), 9, 8, 0.06f, 14.6f, 24f, 0.9f);
        }

        /// <summary>The end of the loft: louvres three storeys high, slats aslant, the cold light coming in between them.</summary>
        Transform Louvres()
        {
            Transform n = Node("Louvres", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.35f), 0.6f, 0.15f);
            var s = new Sculpt();
            for (int w = -1; w <= 1; w++)
            {
                float x = 37f * w, tall = w == 0 ? 58f : 42f, half = 13f;
                for (int i = 0; i * 5.2f < tall * 1.5f; i++)
                {
                    float y = -34f + 5.2f * i, over = (y - (tall - 34f)) / 17f;
                    float wide = over <= 0f ? half : half * Mathf.Sqrt(Mathf.Max(0f, 1f - over * over));
                    if (wide > 1f) s.Box(new Vector3(x, y, 0f), new Vector3(wide * 2f, 0.8f, 5.4f), Quaternion.Euler(-34f, 0f, 0f));
                }
                s.Box(new Vector3(x, tall * 0.5f - 34f, -1f), new Vector3(1.6f, tall + 26f, 3f));
            }
            for (int k = 0; k < 4; k++) s.Box(new Vector3((k - 1.5f) * 37f, 12f, 0f), new Vector3(k == 0 || k == 3 ? 12f : 11f, 150f, 12f));
            for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(112f * k, 12f, 4f), new Vector3(104f, 150f, 12f));
            for (int w = -1; w <= 1; w++)
                for (int i = 0; i < 12; i++)
                {
                    // Masonry over each arch, following it round.
                    float x = (i - 5.5f) * 2.2f, foot = (w == 0 ? 24f : 8f) + 17f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 170f));
                    s.Box(new Vector3(37f * w + x, (foot + 92f) * 0.5f, 0f), new Vector3(2.3f, 92f - foot, 11f));
                }
            Relief(n, s.Done("louvres"), tone, new Vector3(0.3f, 0.7f, -0.4f).normalized);
            Part(n, "Day", MeshKit.Box(new Vector3(104f, 110f, 1f)), Distant(t => Color.Lerp(t.Fog, t.Accent, 0.62f)), new Vector3(0f, 6f, 12f), Vector3.zero, Vector3.one);
            Before(n).Glow(new Vector3(0f, 6f, -10f), new Vector3(130f, 110f, 1f), t => t.Accent * 0.2f);
            return n;
        }
    }
}
