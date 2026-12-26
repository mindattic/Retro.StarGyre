using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 46, Caldera (RSG-T272). The Burning Shore, a sea of black plates afloat on the melt under three volcanoes that do the
    /// throwing; the Throat, in at the flank of one and down a pipe where the rock froze into columns that all point at you, the glow
    /// between their ends; and out over the broken lip on to the Dead Rim, where the fire went out long ago: ash, walls of old
    /// dykes standing up out of the slopes, and the far side of the crater. Pyroclast wakes there, the only thing alight in it.
    /// </summary>
    public sealed class CalderaStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<CalderaStretches>(46);

        static readonly Color Melt = new Color(1f, 0.3f, 0.05f);

        // The bombs are thrown from these three mouths (Levels.VentL, VentR, VentTop), seen as far off as the landmark stands.
        static readonly Vector3[] Vents = { new Vector3(-50f, 42f, 0f), new Vector3(50f, 42f, 4f), new Vector3(0f, 52f, 26f) };

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Burning Shore", Build = Shore, Mark = Volcanoes,
                Look = t => { t.Rock = new Color(0.17f, 0.12f, 0.115f); t.FogStart = 30f; t.FogEnd = 165f; },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.32f, Size = 32f, Tint = 0.2f, From = 200f, To = 340f }
            },
            new District
            {
                Name = "The Throat", From = 0.4f, Gate = Flank, Build = Throat, Mark = Mouth, Closed = true,
                Look = t => { t.Rock = new Color(0.2f, 0.16f, 0.17f); t.Accent = new Color(1f, 0.5f, 0.16f); t.Fog = new Color(0.2f, 0.045f, 0.018f); t.Background = new Color(0.05f, 0.01f, 0.006f); t.FogStart = 22f; t.FogEnd = 128f; },
                Air = new Surrounds.Place { Banks = 8, Thick = 0.12f, Size = 14f }
            },
            new District
            {
                Name = "The Dead Rim", From = 0.6f, Gate = Lip, Build = Rim, Mark = FarWall,
                Look = t => { t.Rock = new Color(0.27f, 0.25f, 0.27f); t.Accent = new Color(0.8f, 0.62f, 0.52f); t.Fog = new Color(0.125f, 0.105f, 0.125f); t.Background = new Color(0.045f, 0.036f, 0.05f); t.FogStart = 28f; t.FogEnd = 160f; },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.34f, Size = 34f, Pale = 0.1f, From = 195f, To = 345f }
            }
        };

        // ---------------------------------------------------------------- the Burning Shore

        async void Shore()
        {
            Material[] crust = Run(4, 0.5f, 1.15f, Surface.Rock, 12f, t => t.Rock, 0.1f);
            Material melt = Shine(t => Melt * 0.62f), hot = Shine(t => Color.Lerp(Melt, t.Accent, 0.4f) * 0.95f);

            // The melt, and the plates it has skinned over with, breaking up toward the middle.
            Sweep("Melt", Half, 4, z => new[] { new Vector2(-130f, -21f), new Vector2(-40f, -21f), new Vector2(40f, -21f), new Vector2(130f, -21f) }, new[] { melt }, (r, e) => 0, 1f, false);
            const int bays = 10, kinds = 5;
            const float bay = Span / bays;
            var plates = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(4);
                for (int i = -11; i <= 11; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        float open = Mathf.Abs(i) < 3 ? 0.45f : 0.12f;
                        if (Hash(i * 7 + j, k + 20) < open) continue;
                        Vector3 at = new Vector3((i + (j % 2) * 0.5f) * 7.6f, -20.6f + 0.5f * Hash(i, j + k), ((j + 0.5f) / 3f - 0.5f) * bay);
                        Slab(s[(int)(Hash(i * 3 + j, k + 24) * 3.99f)], at, 4.5f, 0.5f + 1.7f * Hash(i + j * 13, k + 28) * Mathf.Clamp01(Mathf.Abs(i) / 4f), i * 31 + j * 7 + k * 101);
                    }
                plates[k] = Cast("crust", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < bays; i++) Set("Crust", plates[i * 3 % kinds], crust, (i + 0.5f) * bay, 0f, i % 2 == 0);

            // Stacks of old basalt that the melt has eaten in under, and an arch between two of them now and then.
            var stack = new Mesh[4][];
            for (int k = 0; k < 4; k++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(5);
                var rock = new[] { s[0], s[1], s[2], s[3] };
                int seed = k * 17 + 3;
                float x = 27f + 3f * k, high = 4f + 7f * (k % 3);
                Pipes(rock, new Vector3(x, 0f, 0f), 1.75f, 4, -23f, (px, pz) => high - 0.09f * (px * px + pz * pz) - 7f * Hash((int)(px * 3f), (int)(pz * 5f) + seed), seed, new Vector3(-0.06f, 0f, 0.05f));
                Pipes(rock, new Vector3(x + 15f, 0f, 8f), 2.3f, 3, -23f, (px, pz) => high + 6f - 0.12f * (px * px + pz * pz) - 8f * Hash((int)(px * 3f) + 9, (int)(pz * 5f) + seed), seed + 5, new Vector3(0.05f, 0f, -0.04f));
                for (int i = 0; i < 11; i++) { float a = i * Tunnel.TwoPi / 11f; s[4].Lump(new Vector3(x + Mathf.Cos(a) * 12f, -20.8f, Mathf.Sin(a) * 12f), new Vector3(2.6f, 0.5f, 2.6f), Quaternion.identity, 0.2f, 7, 3); }
                stack[k] = Cast("stack", false, s);
            }
            Material[] stone = { crust[0], crust[1], crust[2], crust[3], hot };
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Set("Stack", stack[i * 3 % 4], stone, (i + 0.5f) * Span / 9f, 0f, i % 2 == 1);

            // Falls of melt off a shelf of rock at the sides, far enough out to be only a light on the smoke.
            await Slices.Breath;
            for (int i = 0; i < 10; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * (22f + 20f * Hash(i, 50)), -15f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(34f, 15f), 0.3f, t => Melt, 0.7f); }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) { float side = i % 2 * 2f - 1f; Card(false, i, new Vector3(side * (36f + 20f * Hash(i, 52)), -2f + 14f * Hash(i, 53), (i + 0.5f) * Span / 8f), new Vector3(0f, 0f, 360f * Hash(i, 54)), new Vector2(34f, 26f), 0.4f, t => Color.Lerp(t.Background, t.Fog, 0.45f), 0.2f); }
            Flecks(hot, 10, 9, 0.13f, 15f, 34f, 3f, 1.6f);
        }

        static float Cone(float x, float z, Vector3 vent, float wide)
        {
            float dx = x - vent.x, dz = z - vent.z, r = Mathf.Sqrt(dx * dx + dz * dz), a = Mathf.Atan2(dz, dx);
            float gully = 1f + 0.17f * Mathf.Sin(a * 9f + r * 0.05f) + 0.06f * Mathf.Sin(a * 17f + 2f);
            float h = vent.y + 5f - (r - 8f) * 1.35f * gully + 0.006f * r * r * wide;
            return r < 9f ? vent.y - 3f + 0.08f * r * r + 2f * Mathf.Sin(a * 3f) * r / 9f : h;
        }

        Transform Volcanoes()
        {
            Transform n = Node("Volcanoes", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, new Color(0.62f, 0.2f, 0.08f), 0.5f), 0.9f, 0.5f);
            Material fire = Distant(t => Melt * 1.15f), dull = Distant(t => Color.Lerp(t.Fog, Melt, 0.62f));
            float High(float x, float z) => Mathf.Max(-34f, Mathf.Max(Cone(x, z, Vents[2], 0.55f), Mathf.Max(Cone(x, z, Vents[0], 0.6f), Cone(x, z, Vents[1], 0.6f))));
            Relief(n, Land(96, 26, -150f, 150f, -46f, 46f, High), tone, new Vector3(0.25f, 0.5f, -0.6f).normalized);
            var bright = new Sculpt();
            var dim = new Sculpt();
            for (int v = 0; v < 3; v++)
                for (int k = 0; k < 3; k++)
                {
                    // Runs of melt down the gullies on the side toward you.
                    float a = Mathf.PI * (1.28f + 0.22f * k) + 0.1f * v;
                    var p = new Vector3[9];
                    var r = new float[9];
                    for (int i = 0; i < 9; i++)
                    {
                        float d = 8.5f + i * (3f + 1.6f * Hash(v, k)), turn = a + 0.12f * Mathf.Sin(i * 1.1f + k * 2f + v);
                        float x = Vents[v].x + Mathf.Cos(turn) * d, z = Mathf.Max(-45f, Vents[v].z + Mathf.Sin(turn) * d);
                        p[i] = new Vector3(x, High(x, z) + 0.5f, z - 0.6f);
                        r[i] = i == 8 ? 0f : 0.85f * (1f - 0.08f * i);
                    }
                    (k == 1 ? bright : dim).Tube(p, r, 5);
                }
            Part(n, "Melt", bright.Done("melt runs"), fire, Vector3.zero, Vector3.zero, Vector3.one);
            Part(n, "Melt", dim.Done("melt runs"), dull, Vector3.zero, Vector3.zero, Vector3.one);
            Veil veil = Before(n);
            for (int v = 0; v < 3; v++)
            {
                veil.Glow(Vents[v] + new Vector3(0f, 5f, -14f), new Vector3(34f, 26f, 1f), t => Melt * 0.75f);
                for (int k = 0; k < 3; k++) veil.Cloud(Look.CloudCard(v * 3 + k), false, Vents[v] + new Vector3(5f + 7f * k * (v == 0 ? -1f : 1f), 16f + 13f * k, 3f + 2f * k), new Vector3(24f + 9f * k, 20f + 6f * k, 1f), t => { Color c = Color.Lerp(t.Background, t.Fog, 0.75f); c.a = 0.7f; return c; });
            }
            return n;
        }

        // ---------------------------------------------------------------- the Throat

        async void Flank()
        {
            Material[] rock = Run(4, 0.45f, 1.1f, Surface.Rock, 14f, t => t.Rock, 0.12f);
            Material melt = Shine(t => Melt * 0.95f);
            Transform g = Hole("Flank", rock, (a, u) => 15.4f + 1.6f * Uneven(a, u * 2f + 3f) + 3f * Mathf.Abs(u - 0.4f), a => 95f, -9f, 12f, 5f, (a, r, f) => f == 0 ? 0 : (int)(1.5f + 1.4f * Uneven(a * 2f, r * 0.12f)));
            // Lips where it burst, and melt coming down past them.
            var lip = new Sculpt();
            var run = new Sculpt();
            for (int i = 0; i < 19; i++)
            {
                await Slices.Breath;
                float a = (i + 0.4f * Hash(i, 61)) * Tunnel.TwoPi / 19f, r = 17.4f + 1.5f * Hash(i, 62);
                Vector3 way = new Vector3(Mathf.Cos(a) * 0.55f, Mathf.Sin(a) * 0.55f, -1f).normalized;
                float big = 1.6f + 1.8f * Hash(i, 63);
                lip.Tube(new[] { Around(a, r + 2f, -5f), Around(a, r + 1.3f, -11f), Around(a, r + 2.4f, -13f) + way * big * 2f }, new[] { big * 1.5f, big, 0f }, 5, 0.6f);
            }
            for (int i = 0; i < 5; i++)
            {
                await Slices.Breath;
                float x = -34f + 17f * i + 4f * Hash(i, 64), foot = Mathf.Abs(x) < 19f ? Mathf.Sqrt(Mathf.Max(0f, 19f * 19f - x * x)) + 1f : -30f;
                var p = new Vector3[7];
                for (int k = 0; k < 7; k++) p[k] = new Vector3(x + 2.5f * Mathf.Sin(k * 1.3f + i), Mathf.Lerp(66f, foot, k / 6f), -15.5f);
                run.Tube(p, new[] { 0.7f, 0.9f, 1.1f, 1f, 1.2f, 1.3f, 0f }, 7, 0.5f);
            }
            On(g, rock[1], lip);
            On(g, melt, run);
            await Slices.Breath;
            Portal(g, 2f);
        }

        async void Throat()
        {
            Material[] rock = Run(4, 0.55f, 1.3f, Surface.Rock, 7f, t => t.Rock, 0.1f);
            Material glow = Shine(t => Melt * 0.5f), hot = Shine(t => Color.Lerp(Melt, t.Accent, 0.5f) * 0.9f);
            const int about = 34, rows = 7, sections = 10, kinds = 4;
            const float along = Span / sections, wide = 1.93f;

            // The melt behind it all, and the ends of the columns, every one grown in from the wall square to the pipe.
            Sweep("Glow", Half, 24, z =>
            {
                var p = new Vector2[25];
                for (int i = 0; i < 25; i++) p[i] = Around(i % 24 * Tunnel.TwoPi / 24f, 22.5f, 0f);
                return p;
            }, new[] { glow }, (r, e) => 0, 1f, false);
            var ends = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(4);
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < about; i++)
                    {
                        float a = (i + (j % 2) * 0.5f) * Tunnel.TwoPi / about, z = (j + 0.5f) * along / rows - along * 0.5f;
                        // Slow swells down the pipe, a rib standing in at each section, and here and there one fallen out.
                        float r = 17.6f + 1.4f * Mathf.Sin(a * 3f + k * 1.7f) * Mathf.Sin((j + 0.5f) / rows * Mathf.PI) - 1.5f * Mathf.Cos((j + 0.5f) / rows * Tunnel.TwoPi) + 1.3f * Hash(i * 3 + j, k + 70);
                        if (Hash(i + j * 41, k + 71) < 0.05f) continue;
                        Vector3 from = Around(a, 23.2f, z), to = Around(a + 0.02f * (Hash(i, j + 72) - 0.5f), Mathf.Max(14.9f, r), z + 0.3f * (Hash(j, i + 73) - 0.5f));
                        s[(int)(Hash(i * 5 + k, j * 7) * 3.99f)].Tube(new[] { from, Vector3.Lerp(from, to, 0.9f), to }, new[] { wide, wide * 0.93f, wide * 0.72f }, 6);
                    }
                ends[k] = Cast("columns", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < sections; i++) Set("Columns", ends[i * 3 % kinds], rock, (i + 0.5f) * along);

            // Where a flow broke through late: bundles hanging down out of the roof and up from the floor.
            var late = new Mesh[2][];
            for (int k = 0; k < 2; k++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(2);
                for (int i = 0; i < 9; i++)
                {
                    float a = Mathf.PI * (0.5f + 0.045f * (i - 4)) + k * 0.4f, r = 14.8f + 0.5f * Mathf.Abs(i - 4) + Hash(i, k + 80), z = 3f * (Hash(i, k + 81) - 0.5f);
                    s[i % 2].Tube(new[] { Around(a, 23f, z), Around(a, r + 1f, z) }, new[] { 1.5f, 1.25f }, 6);
                }
                late[k] = Cast("late flow", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 7; i++) Set("Late Flow", late[i % 2], new[] { rock[1], rock[2] }, (i + 0.3f) * Span / 7f, i * 137f);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Card(true, i, new Vector3(0f, -17f * (i % 2 * 2 - 1), (i + 0.5f) * Span / 9f), Vector3.zero, new Vector2(42f, 13f), 0.2f, t => Melt, 0.9f);
            Flecks(hot, 9, 8, 0.1f, 14.4f, 16f, 8f, 1.8f);
        }

        /// <summary>The next volcano's mouth ahead, ragged, with a sky the colour of ash in it.</summary>
        Transform Mouth()
        {
            Transform n = Node("Mouth", Vector3.zero);
            Material sky = Distant(t => new Color(0.42f, 0.3f, 0.29f)), pale = Distant(t => new Color(0.56f, 0.43f, 0.39f));
            Material[] rock = { Distant(t => t.Background * 0.7f), Distant(t => Color.Lerp(t.Background, t.Fog, 0.8f)), Distant(t => Color.Lerp(t.Fog, new Color(0.5f, 0.24f, 0.14f), 0.4f)) };
            var kit = new MeshKit[] { new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit() };
            const int n1 = 60;
            float In(int i, int ring) { i %= n1; float a = i * Tunnel.TwoPi / n1; return (ring == 0 ? 17f : ring == 1 ? 26f : 40f) * (1f + 0.13f * Uneven(a, 4f + ring) + 0.09f * Hash(i / 2, ring + 90)); }
            for (int i = 0; i < n1; i++)
            {
                float a = i * Tunnel.TwoPi / n1, b = (i + 1) * Tunnel.TwoPi / n1;
                kit[4].Tri(new Vector3(0f, 0f, 3f), Around(a, 24f, 3f), Around(b, 24f, 3f), Vector3.back);
                kit[3].Quad(Around(a, In(i, 1) * 0.56f, 1.5f), Around(b, In(i + 1, 1) * 0.56f, 1.5f), Around(b, 26f, 1.5f), Around(a, 26f, 1.5f), Vector3.back);
                for (int r = 0; r < 3; r++)
                {
                    float o0 = r == 2 ? 170f : In(i, r + 1) + 1f, o1 = r == 2 ? 170f : In(i + 1, r + 1) + 1f;
                    kit[r == 0 ? 2 : r == 1 ? 1 : 0].Quad(Around(a, In(i, r), -r * 2f), Around(b, In(i + 1, r), -r * 2f), Around(b, o1, -r * 2f), Around(a, o0, -r * 2f), Vector3.back);
                }
            }
            Material[] of = { rock[0], rock[1], rock[2], sky, pale };
            for (int i = 0; i < 5; i++) Part(n, "Mouth", kit[i].Build("mouth"), of[i], Vector3.zero, Vector3.zero, Vector3.one);
            Before(n).Glow(new Vector3(0f, 3f, -8f), new Vector3(58f, 50f, 1f), t => new Color(0.3f, 0.19f, 0.15f));
            return n;
        }

        // ---------------------------------------------------------------- the Dead Rim

        /// <summary>The lip of the crater: its columns sprung apart like a broken crown.</summary>
        async void Lip()
        {
            Material[] rock = Run(4, 0.42f, 1f, Surface.Rock, 14f, t => t.Rock, 0.1f);
            Transform g = Hole("Lip", rock, (a, u) => 15f + 1.2f * Uneven(a, u + 7f) + 2.5f * u, a => 80f - 34f * Mathf.Max(0f, Mathf.Sin(a)), -9f, 9f, 5f, (a, r, f) => f == 0 ? 0 : (int)(1.5f + 1.4f * Uneven(a * 2f, r * 0.1f + 5f)));
            Sculpt[] s = Sculpts(2);
            for (int i = 0; i < 40; i++)
            {
                await Slices.Breath;
                float a = (i + 0.5f * Hash(i, 101)) * Tunnel.TwoPi / 40f, r = 17.5f + 3f * (i % 2), open = 0.35f + 0.4f * Hash(i, 102), size = 1.3f + 0.6f * Hash(i, 103);
                Vector3 foot = Around(a, r + 1f, 4f), way = new Vector3(Mathf.Cos(a) * open, Mathf.Sin(a) * open, -1f).normalized;
                s[i % 3 == 0 ? 1 : 0].Tube(new[] { foot, foot + way * (13f + 7f * Hash(i, 104)) }, new[] { size, size * 0.95f }, 6);
            }
            On(g, rock[1], s[0]);
            On(g, rock[3], s[1]);
            await Slices.Breath;
            Portal(g);
        }

        async void Rim()
        {
            Material[] ash = Run(4, 0.5f, 0.8f, Surface.Sand, 16f, t => Color.Lerp(t.Rock, t.Fog, 0.25f), 0.08f), rock = Run(5, 0.4f, 1.05f, Surface.Rock, 13f, t => t.Rock, 0.08f);

            // A saddle of ash: it falls away on the right, and on the left goes up in steps, each where the floor of the crater dropped.
            Sweep("Ash", Half, 26, z =>
            {
                float u = Round(z), w = 2.4f * Mathf.Sin(u) + 1.2f * Mathf.Sin(u * 3f + 1f);
                return new[]
                {
                    new Vector2(-86f, 34f), new Vector2(-66f, 30f + w), new Vector2(-61f + w, 12f), new Vector2(-46f, 8f + w), new Vector2(-41f + w * 0.8f, -5f), new Vector2(-31f, -8.5f), new Vector2(-26f + w * 0.6f, -15.5f),
                    new Vector2(-15f, -18f), new Vector2(-6f, -19.2f + 0.3f * w), new Vector2(5f, -19.8f - 0.3f * w), new Vector2(15f, -20.5f), new Vector2(25f, -23f + 0.5f * w), new Vector2(38f, -30f), new Vector2(60f, -42f), new Vector2(110f, -60f)
                };
            }, new[] { ash[0], ash[1], ash[2], ash[3], rock[0], rock[1] }, (r, e) => e == 1 || e == 3 ? 4 : e == 5 ? 5 : 2, 1f);

            // Dykes: the melt that filled the old cracks, left standing as walls when the ash washed out from round it.
            var dyke = new Mesh[4][];
            await Slices.Breath;
            for (int k = 0; k < 4; k++) dyke[k] = Dyke(k);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Set("Dyke", dyke[i * 3 % 4], new[] { rock[0], rock[2], rock[4] }, (i + 0.5f) * Span / 10f, 0f, i % 2 == 0);

            // What was thrown out in its day and lies half in the ash.
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = side * (4f + 24f * Hash(i, 110)), size = 1.2f + 2.4f * Hash(i, 111) * Mathf.Clamp01(Mathf.Abs(x) / 16f);
                Transform t = Node("Bomb", Vector3.zero);
                Part(t, "Bomb", Crag(200 + i % 5, 2), rock[1 + i % 3], Vector3.zero, new Vector3(360f * Hash(i, 112), 360f * Hash(i, 113), 0f), new Vector3(size, size * 0.8f, size));
                Stand(t, x, x < -15f ? -17.6f : -19.6f - 0.12f * Mathf.Max(0f, x) - 0.2f * size, Back + (i + Hash(i, 114)) * Span / 18f);
            }
            Material fall = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.4f), 0.4f);
            Flecks(fall, 12, 14, 0.14f, 14.6f, 40f, 2.2f, 1.2f);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) { float side = i % 2 * 2f - 1f; Card(false, i, new Vector3(side * (26f + 26f * Hash(i, 116)), -14f + 6f * Hash(i, 117), (i + 0.5f) * Span / 10f), new Vector3(0f, 0f, 20f * Hash(i, 118)), new Vector2(52f, 15f), 0.42f, t => Color.Lerp(t.Fog, t.Rock, 0.2f), 0.3f); }
        }

        /// <summary>One dyke, to the right of the rail: a thin wall of rock running out and away, its top eaten into teeth.</summary>
        static Mesh[] Dyke(int kind)
        {
            Sculpt[] s = Sculpts(3);
            float turn = (24f + 13f * kind) * Mathf.Deg2Rad, high = 13f + 6f * (kind % 3);
            Vector3 along = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
            Fin(s, u => new Vector3(17.6f, -28f - 9f * u, -9f) + along * (42f * u) + new Vector3(0f, 0f, 2f * Mathf.Sin(u * 6f + kind)),
                u => -11f + high * Mathf.Sin(0.35f + 2.5f * u) + 6f * (Mathf.PerlinNoise(u * 7f + kind * 5f, 2f) - 0.5f) - (Hash((int)(u * 11f), kind + 121) < 0.17f ? 7f : 0f), u => 4.4f - 1.4f * u, 24, 11, kind * 7 + 2, 0.8f);
            // What has come off it, at its foot.
            for (int i = 0; i < 12; i++) s[1].Lump(new Vector3(17f, -19f, -11f) + along * (34f * Hash(i, kind + 122)) + new Vector3(3f - 6f * Hash(i, kind + 123), -8f * Hash(i, kind + 122), 5f * (Hash(i, kind + 124) - 0.5f)), new Vector3(1.6f, 1.1f, 1.3f) * (0.5f + Hash(i, kind + 125)), Quaternion.Euler(0f, 90f * i, 20f), 0.25f, 6, 4);
            return Cast("dyke", false, s);
        }

        /// <summary>The far side of the crater, broken down in the middle, with a neck of hard rock standing in the gap.</summary>
        Transform FarWall()
        {
            Transform n = Node("Far Wall", Vector3.zero);
            Material tone = Ramp(t => Color.Lerp(t.Background, t.Fog, 0.45f), t => Color.Lerp(t.Fog, t.Rock, 0.25f), t => Color.Lerp(t.Fog, Color.Lerp(t.Rock, t.Accent, 0.12f), 0.62f), t => Color.Lerp(t.Fog, Color.Lerp(t.Rock, t.Accent, 0.3f) * 1.15f, 0.72f));
            Vector3 sun = new Vector3(-0.62f, 0.55f, -0.5f).normalized;

            // The wall goes back in beds, a cliff and then a shelf of what fell from the cliff over it. Gullies cut through all of
            // it, each starting under a notch in the top, and the shelves are broken where they cross.
            const int across = 190, beds = 7, each = 5;
            float Gully(float x, int seed, float wide) { float g = Mathf.Abs(Mathf.PerlinNoise(x / wide + seed * 3.7f, seed) * 2f - 1f); return 1f - Mathf.Clamp01(g * 2.6f); }
            Vector3 At(int i, int j)
            {
                float x = Mathf.Lerp(-165f, 165f, i / (float)across), far = Mathf.Abs(x) / 100f, bed = j / (float)each;
                int b = Mathf.Min(beds - 1, (int)bed);
                float into = bed - b, turn = x + 5f * Mathf.Sin(bed * 1.3f + x * 0.05f), deep = Mathf.Max(Gully(turn, 1, 19f), 0.6f * Gully(turn, 2, 8f));
                float top = -16f + 62f * Mathf.Pow(Mathf.Clamp01(far * 1.5f), 0.75f) + 9f * (Mathf.PerlinNoise(x * 0.09f + 7f, 3f) - 0.4f) + 5f * (Hash(i / 2, 140) - 0.5f) - 9f * deep;
                float shelf = into < 0.61f ? into / 0.61f * 0.86f : 0.86f + 0.14f * (into - 0.61f) / 0.39f, up = (b + shelf + 0.16f * (Mathf.PerlinNoise(x * 0.06f, b * 5f) - 0.5f) * (j > 0 && j < beds * each ? 1f : 0f)) / beds;
                float back = b * 5.5f + (into < 0.61f ? 1.2f * into : 0.7f + 4.8f * (into - 0.61f) / 0.39f) * (0.7f + 0.6f * Mathf.PerlinNoise(x * 0.11f + 20f, b * 3f));
                float rough = 2.4f * (Hash(i, j + 141) - 0.5f) + 5f * (Mathf.PerlinNoise(x * 0.17f + b * 9f, j * 0.4f) - 0.5f);
                return new Vector3(x + 1.1f * (Hash(i, j + 170) - 0.5f), Mathf.Lerp(-66f, top, up), -30f + back + rough + 11f * deep * (0.5f + 0.5f * up) - 0.0014f * x * x);
            }
            var wall = new MeshKit();
            for (int i = 0; i < across; i++) for (int j = 0; j < beds * each; j++) wall.Quad(At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1), new Vector3(0f, 0.4f, -1f));
            // Lit low from the left, stained down the faces, and going into the haze at the foot.
            float Lit(Vector3 v, Vector3 way) => 0.06f + 0.86f * Mathf.Pow(Mathf.Clamp01(0.12f + 0.9f * Vector3.Dot(way, sun)), 0.9f) + 0.3f * Modelling.Noise(new Vector3(v.x * 0.16f, v.y * 0.05f, v.z * 0.1f), 12f) + 0.14f * Modelling.Noise(v * 0.4f, 40f) - 0.22f * Mathf.InverseLerp(-8f, -40f, v.y);
            Modelling.Shade(n, wall.Build("far wall"), tone, Lit);

            float Neck(float x, float z)
            {
                float d = Mathf.Sqrt((x - 6f) * (x - 6f) + (z + 20f) * (z + 20f) * 1.6f) * (1f + 0.35f * (Mathf.PerlinNoise(x * 0.22f + 40f, 5f) - 0.5f)) + 5f * Gully(x + 0.4f * z, 5, 7f);
                float h = Mathf.Min(24f + 9f * Mathf.PerlinNoise(x * 0.35f, 8f) - 0.35f * Mathf.Abs(x - 1f), 50f - 2.3f * d) - (x > 13f ? 7f : 0f);
                float ledge = Mathf.Repeat(h, 9f);
                return Mathf.Max(-66f, h - ledge + 9f * Mathf.Pow(ledge / 9f, 2.2f)) + 1.6f * (Hash((int)(x * 3f), (int)(z * 3f) + 150) - 0.5f);
            }
            Modelling.Shade(n, Land(44, 34, -34f, 46f, -56f, 14f, Neck), tone, Lit);
            Veil veil = Before(n);
            for (int v = 0; v < 3; v++)
                for (int k = 0; k < 2; k++)
                {
                    float w = 26f + 14f * k;
                    veil.Cloud(Look.CloudCard(v * 2 + k), false, new Vector3(Vents[v].x + 5f * k, Vents[v].y + 2f + 13f * k, -6f + 3f * k), new Vector3(w, w * 0.7f, 1f), t => { Color c = Color.Lerp(t.Background, t.Fog, 0.4f); c.a = 0.75f; return c; });
                }
            return n;
        }
    }
}
