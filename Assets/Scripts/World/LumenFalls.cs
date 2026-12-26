using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 37, Lumen Falls (RSG-T270): the way down to what hung the lights. The Curtains, a cleft between walls of pleated
    /// flowstone with lit threads let down from a roof too high to see; the Terraces, low and very wide, basin over basin of shining
    /// water behind rims of stone; and the Larder, a round shaft lined with old silk where the catch of years is hung.
    /// </summary>
    public sealed class LumenFalls : Hollow
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<LumenFalls>(37);

        static readonly Color Silk = new Color(0.62f, 0.66f, 0.72f);
        static Color Lit(Theme t) => t.Accent;
        static Color Haze(Theme t) => Color.Lerp(t.Fog * 1.8f, t.Accent, 0.08f);

        protected override District[] Stretch() => new[]
        {
            new District { Name = "The Curtains", Build = Curtains, Mark = Falls, Up = 6f, Air = new Surrounds.Place { Banks = 22, Thick = 0.24f, Size = 26f, From = 200f, To = 340f, Tint = 0.2f } },
            new District
            {
                Name = "The Terraces", From = 0.31f, Gate = Teeth, Build = Terraces, Mark = Stair, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.47f, 0.45f, 0.4f); t.Accent = new Color(0.42f, 1f, 0.86f);
                    t.Fog = new Color(0.07f, 0.17f, 0.165f); t.Background = new Color(0.025f, 0.065f, 0.07f);
                    t.FogStart = 30f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 36, Thick = 0.28f, Size = 24f, From = 190f, To = 350f, Tint = 0.25f, Pale = 0.15f }
            },
            new District
            {
                Name = "The Larder", From = 0.65f, Gate = Funnel, Build = Larder, Mark = Hub, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.25f, 0.26f, 0.33f); t.Accent = new Color(0.45f, 0.72f, 1f);
                    t.Fog = new Color(0.085f, 0.1f, 0.155f); t.Background = new Color(0.03f, 0.036f, 0.065f);
                    t.FogStart = 26f; t.FogEnd = 140f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.2f, Size = 30f, Pale = 0.12f }
            }
        };

        // ---------------------------------------------------------------- the Curtains

        async void Curtains()
        {
            Material[] stone = Tones(t => t.Rock, 0.5f, 1.25f, Surface.Rock, 17f), pale = Tones(t => Color.Lerp(t.Rock, Color.white, 0.25f), 0.6f, 1.1f, Surface.Sand, 12f, 3);
            Material water = Solid(t => Color.Lerp(t.Background, t.Accent, 0.12f), 0.5f), thread = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.7f, 0.5f), bead = Shine(t => Color.Lerp(t.Accent, Color.white, 0.2f) * 1.7f);
            const int rows = 64;
            float[] high = { -30f, -23f, -17f, -9f, 0f, 9f, 19f, 30f, 42f, 56f, 72f, 90f };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Long("Pleats", rows, r =>
                {
                    float u = r * Tunnel.TwoPi / rows, fold = Mathf.Abs(Mathf.Sin(u * 7f + side)) * 3.6f + Mathf.Abs(Mathf.Sin(u * 12f + 1f + side * 2f)) * 1.3f, bay = 4.5f * Mathf.Sin(u * 2f + side * 1.2f);
                    var p = new Vector2[high.Length];
                    for (int k = 0; k < p.Length; k++)
                    {
                        // The stone hangs in folds; it stands out most at the lips where the water ran over.
                        float lip = k == 3 || k == 6 || k == 9 ? 3.4f : k == 4 || k == 7 ? 0.6f : 0f;
                        p[k] = new Vector2(side * (25f + bay - fold * (0.55f + 0.05f * k) - lip + (k == 0 ? -6f : 0f)), high[k] + (k > 0 ? 1.4f * Mathf.Sin(u * 3f + k * 1.9f) : 0f));
                        if (Mathf.Abs(p[k].x) < 14.6f) p[k].x = side * 14.6f;
                    }
                    return p;
                }, new[] { stone[0], stone[1], stone[2], pale[1] }, e => e == 2 || e == 5 || e == 8 ? 3 : e > 8 ? 0 : 1 + e % 2, side);
            }
            await Slices.Breath;
            Loft("Black Water", Period, 18, r => new[] { new Vector2(-30f, -22f), new Vector2(0f, -22f), new Vector2(30f, -22f) }, new[] { water }, (r, e) => 0, 1f);

            // The threads, in slow curtains, thickest close to the walls.
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Lit Threads", Vector3.zero);
                Sculpt line = new Sculpt(), beads = new Sculpt();
                var lights = new List<Vector3>();
                for (int k = 0; k < 9; k++)
                {
                    float x = side * (15f + 0.75f * k + 1.2f * Hash(i * 9 + k, 1)), z = 1.1f * k - 5f + 1.4f * Mathf.Sin(k * 1.3f + i), foot = Mathf.Lerp(-17f, 24f, Mathf.Pow(Hash(i * 9 + k, 2), 1.4f));
                    line.Beam(new Vector3(x, 78f, z), new Vector3(x, foot, z), 0.09f);
                    for (int j = 0; j < 5; j++) beads.Lump(new Vector3(x, foot + j * (1.2f + 0.6f * j), z), new Vector3(0.13f, 0.24f, 0.13f) * (1.5f - 0.16f * j), Quaternion.identity, 0f, 6, 4);
                    lights.Add(new Vector3(x, foot + 1.6f, z - 0.4f));
                }
                Part(t, "Threads", line.Done("lit threads"), thread, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Beads", beads.Done("thread beads"), bead, Vector3.zero, Vector3.zero, Vector3.one);
                Item it = Set(t, i, 20);
                Glows(it, lights, 6f, Lit, 0.27f);
                Glow(it, new Vector3(side * 17f, -21.6f, 0f), new Vector2(9f, 16f), Lit, 0.16f, new Vector3(90f, 0f, 0f));
            }
            // Needles of the same stone standing up out of the water.
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Needles", Vector3.zero);
                Put(t, "Needles", pale[i % 3], s => { for (int k = 0; k < 4; k++) { float x = side * (15.5f + 5f * Hash(i * 4 + k, 3)), h = 5f + 17f * Hash(i * 4 + k, 4) * Hash(i * 4 + k, 5); Limb(s, new Vector3(x, -24f, 3f * k - 4f), new Vector3(x + side * 0.6f, -24f + h, 3f * k - 4f), 1.1f + 0.05f * h, 0.12f, i * 4 + k, 0.12f, 8, 9); } });
                Set(t, i, 10, 0.2f);
            }
            Motes(7, 30, 0.2f, -9f, 5f, 0.5f, Lit, 10);
            Lying(16, -20.5f, -17f, 24f, new Vector2(13f, 3f), 0.28f, Haze);
        }

        /// <summary>The falls: thread on thread let down over three lips of the far wall, thousands of lights, and the lake under them.</summary>
        Transform Falls()
        {
            Transform end = Node("Lumen Falls", Vector3.zero);
            Material[] rock = FarTones(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.8f);
            Material[] light = { Distant(t => Color.Lerp(t.Fog, t.Accent, 0.35f)), Distant(t => t.Accent * 0.75f), Distant(t => Color.Lerp(t.Accent, Color.white, 0.4f) * 1.25f) };
            Relief(end, new Sculpt().Box(new Vector3(0f, 20f, 12f), new Vector3(260f, 190f, 1f)).Done("back"), new[] { rock[0] }, Vector3.back);
            Sculpt[] fall = { new Sculpt(), new Sculpt(), new Sculpt() };
            var lips = new Sculpt();
            for (int tier = 0; tier < 3; tier++)
            {
                float top = 62f - tier * 29f, half = 19f + 9f * tier, foot = top - 30f, z = 6f - 5f * tier;
                for (int k = -9; k <= 9; k++)
                {
                    float x = k * half / 8f, big = 5.5f + 2.5f * Hash(k + 20, tier + 10);
                    lips.Lump(new Vector3(x, top + 1.5f + 0.02f * x * x, z + 2f), new Vector3(big, 3.4f, 4f), Quaternion.identity, 0.12f, 10, 6);
                    lips.Tube(new[] { new Vector3(x, top + 1f, z + 3f), new Vector3(x * 0.98f, top - 12f, z + 4.5f), new Vector3(x, top - 24f, z + 5f) }, new[] { 3.4f, 2.4f, 1f }, 7);
                }
                int strands = 60 + tier * 24;
                for (int k = 0; k < strands; k++)
                {
                    float u = (k + 0.7f * Hash(k, tier + 13)) / strands * 2f - 1f, x = u * half, y = top - 1f + 0.02f * x * x, bottom = foot + 13f * Hash(k, tier + 16) + 9f * u * u;
                    int bright = Hash(k, tier + 19) > 0.72f ? 2 : 1;
                    fall[0].Beam(new Vector3(x, y, z - 3f), new Vector3(x, bottom, z - 3f), 0.16f);
                    for (int j = 0; j < 5; j++) { float d = Mathf.Pow(Hash(k * 5 + j, tier + 22), 0.7f); fall[bright].Box(new Vector3(x, Mathf.Lerp(y, bottom, d), z - 3.6f), new Vector3(0.34f, 0.8f + 0.9f * Hash(j, k), 0.2f)); }
                }
            }
            Relief(end, lips.Done("lips"), rock, new Vector3(0f, -0.6f, -0.7f), 0.08f);
            for (int i = 0; i < 3; i++) MeshKit.Child(end, "Lights", fall[i].Done("falls"), light[i], Vector3.zero, Vector3.zero);
            var lake = new Sculpt();
            for (int k = 0; k < 26; k++) { float y = -31f - 0.75f * k; lake.Box(new Vector3(9f * (Hash(k, 30) - 0.5f), y, -14f - k * 0.6f), new Vector3((50f + 2f * k) * (0.35f + 0.65f * Hash(k, 31)), 0.28f, 0.2f)); }
            MeshKit.Child(end, "Lake", lake.Done("lake"), light[0], Vector3.zero, Vector3.zero);
            Veil v = Before(end);
            v.Glow(new Vector3(0f, 6f, -14f), new Vector3(96f, 120f, 1f), t => t.Accent * 0.24f);
            v.Glow(new Vector3(0f, -29f, -18f), new Vector3(120f, 20f, 1f), t => t.Accent * 0.4f);
            for (int k = 0; k < 4; k++) v.Cloud(Look.CloudCard(k), true, new Vector3((k - 1.5f) * 24f, -25f, -20f), new Vector3(22f, 7f, 1f), t => t.Accent * 0.16f);
            return end;
        }

        // ---------------------------------------------------------------- the Terraces

        /// <summary>Where the cleft closes: teeth of stone from roof and floor, grown together at the sides, a mouth left between.</summary>
        async void Teeth()
        {
            Transform g = Node("Teeth", Vector3.zero);
            Material[] stone = Tones(t => t.Rock, 0.45f, 0.95f, Surface.Rock, 14f);
            await Slices.Breath;
            Bored(g, "Rock", Bore((a, u) => 16f + 2.4f * Mathf.Abs(Mathf.Sin(a * 3.5f + 1.5f * u)) + 1.2f * Mathf.Sin(a * 9f) * u + 2f * u, a => 95f, -11f, 14f, 52, 4.5f, 4, (a, r, face) => face == 0 ? 2 : r < 26f ? 2 : (int)(1.5f + 1.4f * Mathf.Sin(a * 5f))), stone);
            await Slices.Breath;
            for (int tone = 0; tone < 2; tone++)
                Put(g, "Teeth", stone[2 + tone], s =>
                {
                    for (int k = tone; k < 34; k += 2)
                    {
                        float x = -32f + 64f * (k + 0.5f * Hash(k, 40)) / 34f, z = -15f - 5f * Hash(k, 41), thick = 1.2f + 1.6f * Hash(k, 42), edge = Mathf.Sqrt(Mathf.Max(0f, 14.6f * 14.6f - x * x));
                        if (Mathf.Abs(x) > 17f + 8f * Hash(k, 43)) { Limb(s, new Vector3(x, -42f, z), new Vector3(x + 1f, 46f, z), thick * 1.5f, thick * 1.7f, k, 0.8f, 10, 10); continue; }
                        s.Tube(new[] { new Vector3(x, 46f, z), new Vector3(x, 30f, z), new Vector3(x, edge + 4f, z), new Vector3(x, edge + 0.6f, z) }, new[] { thick * 2.2f, thick * 1.4f, thick * 0.6f, 0f }, 10);
                        s.Tube(new[] { new Vector3(x + 1f, -46f, z - 2f), new Vector3(x + 1f, -29f, z - 2f), new Vector3(x + 1f, -edge - 6f, z - 2f), new Vector3(x + 1f, -edge - 2f - 2f * Hash(k, 44), z - 2f) }, new[] { thick * 2.5f, thick * 1.7f, thick * 0.9f, 0f }, 10);
                    }
                });
            await Slices.Breath;
            Portal(g);
        }

        const int Basins = 5;
        static float Rim(int k, float side, float u) => 13f + 10.5f * k + 2.6f * Mathf.Sin(u * (3f + k % 2) + k * 2f + side) + 1.5f * Mathf.Abs(Mathf.Sin(u * 8f + k * 1.4f + side));
        static float Level(int k) => -21f + 3.9f * k + 0.45f * k * k;

        async void Terraces()
        {
            Material[] stone = Tones(t => t.Rock, 0.45f, 1.05f, Surface.Rock, 13f), lime = Tones(t => Color.Lerp(t.Rock, new Color(0.85f, 0.84f, 0.76f), 0.6f), 0.6f, 1.05f, Surface.Sand, 9f, 3);
            Material pool = Solid(t => Color.Lerp(t.Background, t.Accent, 0.3f), 0.95f), deep = Solid(t => Color.Lerp(t.Background, t.Accent, 0.15f), 0.7f);
            const int rows = 60;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // Each basin: the face the water comes down, its rim, and the bed behind the rim, under water.
                Long("Rims", rows, r =>
                {
                    float u = r * Tunnel.TwoPi / rows;
                    var p = new Vector2[Basins * 4 + 1];
                    for (int k = 0; k < Basins; k++)
                    {
                        float x = Rim(k, side, u), y = Level(k);
                        p[k * 4] = new Vector2(side * (x - 1.5f), k == 0 ? -25f : Level(k - 1) - 1.6f);
                        p[k * 4 + 1] = new Vector2(side * (x - 0.5f), y - 0.4f);
                        p[k * 4 + 2] = new Vector2(side * x, y + 0.5f);
                        p[k * 4 + 3] = new Vector2(side * (x + 1.1f), y - 1.6f);
                    }
                    p[Basins * 4] = new Vector2(side * 74f, 12f);
                    return p;
                }, new[] { lime[0], lime[1], lime[2], stone[1] }, e => e % 4 == 0 ? (e / 4) % 2 : e % 4 == 1 || e % 4 == 2 ? 2 : 0, side);
                for (int k = 0; k < Basins; k++)
                {
                    int at = k;
                    Loft("Pool", Period, rows, r => { float u = r * Tunnel.TwoPi / rows; return new[] { new Vector2(side * (Rim(at, side, u) + 0.35f), Level(at)), new Vector2(side * (at == Basins - 1 ? 70f : Rim(at + 1, side, u) - 1.2f), Level(at)) }; }, new[] { at % 2 == 0 ? pool : deep }, (r, e) => 0, side);
                }
            }
            await Slices.Breath;
            Loft("Channel", Period, 18, r => new[] { new Vector2(-16f, -22.6f), new Vector2(0f, -22.6f), new Vector2(16f, -22.6f) }, new[] { deep }, (r, e) => 0, 1f);
            Shell("Low Vault", 27, 30, 178f, 2f, (a, u) => new Vector2(Mathf.Cos(a) * 73f, 6f + Mathf.Sin(a) * (22f + 2.6f * Mathf.Sin(a * 11f + u * 2f) + 1.8f * Mathf.Sin(u * 5f - a * 6f))), stone, (e, a) => Bed(a));

            // Straws and spears off the roof, and where one met the floor, a pillar.
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                Transform t = Node("Spears", Vector3.zero);
                Put(t, "Spears", lime[i % 2], s =>
                {
                    for (int k = 0; k < 11; k++)
                    {
                        float x = (Hash(i * 11 + k, 50) * 2f - 1f) * 48f, z = 11f * (Hash(i * 11 + k, 51) - 0.5f), foot = Mathf.Max(Mathf.Sqrt(Mathf.Max(0f, 15f * 15f - x * x)), 4f) + 7f * Hash(i * 11 + k, 52), thick = 0.4f + 1.1f * Hash(i * 11 + k, 53) * Hash(i * 11 + k, 54);
                        s.Tube(new[] { new Vector3(x, 33f, z), new Vector3(x, Mathf.Lerp(31f, foot, 0.45f), z), new Vector3(x, foot, z) }, new[] { thick * 2f, thick, 0f }, 8);
                    }
                });
                if (i % 2 == 0)
                {
                    float side = i % 4 - 1f, x = side * (24f + 21f * Hash(i, 55));
                    Put(t, "Pillar", lime[1 + i / 2 % 2], s => { for (int k = 0; k < 3; k++) { float big = 1.5f - 0.35f * k, z = 2.4f * k - 2f; s.Tube(new[] { new Vector3(x + 1.8f * k, -24f, z), new Vector3(x + 1.8f * k, -13f, z), new Vector3(x + 1.8f * k, 2f, z), new Vector3(x + 1.8f * k, 17f, z), new Vector3(x + 1.8f * k, 33f, z) }, new[] { big * 2.6f, big * 1.4f, big, big * 1.3f, big * 3f }, 11); } });
                }
                Set(t, i, 18);
            }
            // The water's own light lying on the rims and on the roof.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                int k = i / 2 % 4;
                Item it = Set(Node("Shine", Vector3.zero), i, 12);
                Glow(it, new Vector3(side * (19f + 10.5f * k), Level(k) + 0.6f, 0f), new Vector2(15f, 24f), Lit, 0.3f, new Vector3(90f, 0f, 0f));
                Glow(it, new Vector3(side * (22f + 10f * k), Level(k) + 5f, 0f), new Vector2(26f, 14f), Lit, 0.1f);
            }
            Motes(6, 26, 0.17f, -12f, 7f, 0.4f, Lit, 60);
            Lying(16, -20f, -15f, 34f, new Vector2(15f, 3.2f), 0.24f, Haze);
        }

        /// <summary>The Stair: basin over basin up the whole of the far wall, water standing bright in each and falling from lip to lip.</summary>
        Transform Stair()
        {
            Transform end = Node("The Stair", Vector3.zero);
            Material[] stone = FarTones(t => Color.Lerp(new Color(0.75f, 0.74f, 0.66f), t.Accent, 0.35f) * 0.85f);
            Material still = Distant(t => t.Accent * 0.85f), run = Distant(t => Color.Lerp(t.Fog, Color.Lerp(t.Accent, Color.white, 0.5f), 0.6f));
            Relief(end, new Sculpt().Box(new Vector3(0f, 20f, 26f), new Vector3(260f, 190f, 1f)).Done("back"), new[] { stone[0] }, Vector3.back);
            Sculpt rim = new Sculpt(), water = new Sculpt(), falls = new Sculpt();
            for (int tier = 0; tier < 9; tier++)
            {
                // One basin after another along each step, every front a lobe swelling out over the step below and drawn in under itself.
                float y = -36f + 6.1f * tier + 0.2f * tier * tier, half = 78f - 7.4f * tier, middle = 4f * Mathf.Sin(tier * 1.9f) + 3f;
                const int bits = 84;
                Vector3 P(int j, int row)
                {
                    float q = j / (float)bits * 2f - 1f, x = middle + q * half, lobe = Mathf.Abs(Mathf.Sin(x * 0.12f + tier * 2.1f + 0.7f * Mathf.Sin(x * 0.05f + tier))), small = Mathf.Abs(Mathf.Sin(x * 0.41f + tier));
                    float swell = row == 0 ? 0.3f : row == 1 ? 0.72f : row == 2 ? 0.96f : 1f, down = row == 0 ? -9.5f : row == 1 ? -5f : row == 2 ? -1.6f : 0f;
                    return new Vector3(x, y + down + 0.5f * Mathf.Sin(x * 0.09f + tier) - 9f * q * q, 2.9f * tier - 4f + 13f * q * q - swell * (6.5f * lobe + 1.4f * small));
                }
                for (int j = 0; j < bits; j++)
                {
                    for (int row = 0; row < 3; row++) rim.Face(P(j, row), P(j + 1, row), P(j + 1, row + 1), P(j, row + 1), new Vector3(0f, -0.2f, -1f));
                    Vector3 a = P(j, 3) + new Vector3(0f, -0.25f, 0.8f), b = P(j + 1, 3) + new Vector3(0f, -0.25f, 0.8f), far = new Vector3(0f, 1.3f, 9f);
                    water.Face(a, b, b + far, a + far, Vector3.up);
                    if (Hash(j, tier + 73) > 0.7f) { Vector3 o = new Vector3(0f, 0f, -0.35f), l = P(j, 3), m = Vector3.Lerp(l, P(j + 1, 3), 0.3f + 0.4f * Hash(j, tier + 74)); falls.Face(l + o, m + o, new Vector3(m.x, m.y - 6.5f, m.z - 0.5f), new Vector3(l.x, l.y - 6.5f, l.z - 0.5f), Vector3.back); }
                }
            }
            Relief(end, rim.Done("stair rims"), stone, new Vector3(-0.45f, 0.35f, -0.8f));
            MeshKit.Child(end, "Pools", water.Done("stair pools"), still, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Falling Water", falls.Done("stair water"), run, Vector3.zero, Vector3.zero);
            var fangs = new Sculpt();
            for (int k = 0; k < 26; k++) { float x = (k - 12.5f) * 7f, l = 10f + 26f * Hash(k, 74) * Hash(k, 75); fangs.Tube(new[] { new Vector3(x, 62f, -14f), new Vector3(x, 44f, -14f), new Vector3(x, 44f - l, -14f) }, new[] { 6f, 2.4f, 0f }, 8); }
            Relief(end, fangs.Done("stair fangs"), new[] { stone[0], stone[1], stone[2] }, new Vector3(0f, -0.8f, -0.5f));
            Veil v = Before(end);
            v.Glow(new Vector3(3f, -4f, -20f), new Vector3(130f, 78f, 1f), t => t.Accent * 0.2f);
            for (int k = 0; k < 4; k++) v.Cloud(Look.CloudCard(k), true, new Vector3((k - 1.5f) * 28f, -31f, -22f), new Vector3(25f, 6f, 1f), t => t.Accent * 0.18f);
            return end;
        }

        // ---------------------------------------------------------------- the Larder

        /// <summary>The mouth of the trap: silk laid over the rock in one great pleated funnel, narrowing to the way in.</summary>
        async void Funnel()
        {
            Transform g = Node("Silk Funnel", Vector3.zero);
            Material[] silk = Tones(t => Color.Lerp(Silk, t.Rock, 0.3f), 0.42f, 0.8f, Surface.Hide, 12f, 3);
            await Slices.Breath;
            foreach (Material m in silk) { m.SetFloat("_Gloss", 0.12f); m.SetFloat("_Relief", 0.5f); m.SetFloat("_Calm", 2f); }
            await Slices.Breath;
            Bored(g, "Rock", Bore((a, u) => 15.6f + 0.8f * Mathf.Sin(a * 6f) + 1.8f * u, a => 95f, -8f, 14f, 60, 3f, 3, (a, r, face) => face == 0 ? 1 : 0), silk);
            var folds = new[] { new Sculpt(), new Sculpt() };
            const int around = 60, rings = 7;
            Vector3 On(int i, int j)
            {
                i %= around;
                float a = i * Tunnel.TwoPi / around, u = j / (float)rings, r = 15.4f + 66f * Mathf.Pow(u, 1.25f);
                return Around(a + 0.05f * Mathf.Sin(j * 1.7f + i), r, -10.5f - 26f * Mathf.Pow(u, 0.8f) + (i % 2 == 0 ? 1.6f : -1.6f) * (0.35f + u));
            }
            await Slices.Breath;
            for (int i = 0; i < around; i++) for (int j = 0; j < rings; j++) if (j < 3 || Hash(i / 2 * 7 + j, 80) > 0.2f) folds[i % 2].Sheet(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1));
            await Slices.Breath;
            for (int i = 0; i < 2; i++) Part(g, "Silk", folds[i].Done("silk funnel"), silk[1 + i], Vector3.zero, Vector3.zero, Vector3.one);
            Put(g, "Guys", silk[2], s => { for (int k = 0; k < 15; k++) { float a = k * Tunnel.TwoPi / 15f + 0.2f; Cable(s, Around(a, 15.8f, -12.5f), Around(a + 0.2f * (Hash(k, 81) - 0.5f), 80f, -44f), 2f, 0.4f, 8); } });
            await Slices.Breath;
            Portal(g);
        }

        async void Larder()
        {
            Material[] rock = Tones(t => t.Rock, 0.45f, 1f, Surface.Rock, 15f), silk = Tones(t => Color.Lerp(Silk, t.Rock, 0.35f), 0.4f, 0.85f, Surface.Hide, 7f, 3);
            Material bead = Shine(t => Color.Lerp(t.Accent, Color.white, 0.15f) * 1.5f), iron = Solid(t => t.Rock * 0.6f, 0.08f, Surface.Plate, 5f);
            // A shaft worn round, ring after ring of it, with no floor: the same stone above and below.
            Shell("Shaft", 41, 44, 270f, -90f, (a, u) => { float r = 33f + 3.5f * Mathf.Sin(u * 5f) + 2.6f * Mathf.Abs(Mathf.Sin(a * 4f + u)) + 1.6f * Mathf.Sin(a * 9f - u * 3f); return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }, rock, (e, a) => Bed(a));
            // Hammocks of old silk slung in the bends of it, holed and heavy with dust.
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                Transform t = Node("Hammock", Vector3.zero);
                float at = i * 2.399f, wide = 0.62f + 0.4f * Hash(i, 90), belly = 7f + 3f * Hash(i, 91);
                Put(t, "Silk", silk[i % 3], s =>
                {
                    const int n = 9, m = 6;
                    Vector3 On(int k, int j) { float u = k / (float)n * 2f - 1f, w = j / (float)m * 2f - 1f, a = at + u * wide, r = 33f - belly * (1f - u * u) * (1f - 0.7f * w * w) + 0.7f * Mathf.Sin(k * 2.1f + j); return Around(a, Mathf.Max(16f, r), w * 9f + 2f * Mathf.Sin(u * 3f + i)); }
                    for (int k = 0; k < n; k++) for (int j = 0; j < m; j++) if (Hash(k * 6 + j, i + 92) > 0.13f) s.Sheet(On(k, j), On(k + 1, j), On(k + 1, j + 1), On(k, j + 1));
                    for (int k = 0; k <= n; k += 3) { Cable(s, On(k, 0), Around(at + (k / (float)n * 2f - 1f) * wide * 1.4f, 36f, -16f), 0.6f, 0.16f, 4); Cable(s, On(k, m), Around(at + (k / (float)n * 2f - 1f) * wide * 1.4f, 36f, 16f), 0.6f, 0.16f, 4); }
                });
                Set(t, i, 16);
            }
            // The catch: beasts, lifeboats and ships' stores, each wound in thread and hung on its own line.
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                Transform t = Node("Catch", Vector3.zero);
                float x = (i % 2 * 2f - 1f) * (18.5f + 6f * Hash(i, 100)), y = -13f + 24f * Hash(i, 101), big = 1.5f + 1.5f * Hash(i, 102), tall = big * (1.7f + 0.8f * Hash(i, 103));
                Vector3 c = Out(new Vector3(x, y, 0f), tall * 1.05f);
                Quaternion q = Quaternion.Euler(24f * (Hash(i, 104) - 0.5f), 0f, 34f * (Hash(i, 105) - 0.5f));
                Put(t, "Bundle", silk[1 + i % 2], s =>
                {
                    s.Lump(c, new Vector3(big, tall, big), q, 0.07f, 14, 10);
                    // Turns of thread round it, no two level.
                    for (int k = 0; k < 9; k++) { float h = -0.8f + 0.2f * k, r = big * Mathf.Sqrt(1f - h * h) * 1.09f; Quaternion w = q * Quaternion.Euler(16f * (Hash(k, i + 106) - 0.5f), 0f, 22f * (Hash(k, i + 107) - 0.5f)); s.Hoop(c + q * new Vector3(0f, h * tall, 0f), w * Vector3.right, w * Vector3.forward, r, 0.1f, 14, 4); }
                    Vector3 head = c + q * new Vector3(0f, tall, 0f);
                    Vector3 way = ((Vector2)head).normalized;
                    s.Beam(head, new Vector3(head.x + way.x * 2f, 36f, 0f), 0.2f).Beam(c - q * new Vector3(0f, tall, 0f), Around(Mathf.Atan2(c.y, c.x) - 0.35f * Mathf.Sign(x), 36f, 5f), 0.14f);
                });
                // Something of what is in it shows through.
                if (i % 3 == 0) Kitbash.Of(i % 2 == 0 ? "StriderOx_Fin" : "NightAye_WingTip").Fit(big * 2.1f).Coat(iron).Put(t, c + new Vector3(Mathf.Sign(x) * big * 0.7f, -big * 0.2f, -0.4f), new Vector3(20f, 60f * i, 30f));
                Set(t, i, 18, 0.7f * Hash(i, 108));
            }
            // Lures, set in ones and twos where the rock is bare.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                Transform t = Node("Lures", Vector3.zero);
                Sculpt line = new Sculpt(), beads = new Sculpt();
                var lights = new List<Vector3>();
                for (int k = 0; k < 4; k++)
                {
                    float x = (Hash(i * 4 + k, 110) * 2f - 1f) * 25f, z = 9f * (Hash(i * 4 + k, 111) - 0.5f), foot = Mathf.Sqrt(Mathf.Max(0f, 15.4f * 15.4f - x * x)) + 5f * Hash(i * 4 + k, 112);
                    line.Beam(new Vector3(x, 37f, z), new Vector3(x, foot, z), 0.08f);
                    beads.Lump(new Vector3(x, foot, z), new Vector3(0.24f, 0.42f, 0.24f), Quaternion.identity, 0f, 7, 5);
                    lights.Add(new Vector3(x, foot, z - 0.5f));
                }
                Part(t, "Threads", line.Done("lures"), silk[2], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Lures", beads.Done("lure beads"), bead, Vector3.zero, Vector3.zero, Vector3.one);
                Glows(Set(t, i, 12), lights, 7f, Lit, 0.3f);
            }
            Motes(6, 24, 0.24f, -0.7f, 1f, 0.4f, t => Color.Lerp(t.Accent, Color.white, 0.4f), 120);
        }

        /// <summary>The web itself, spun right over the shaft's far end, its hub still wet with light.</summary>
        Transform Hub()
        {
            Transform end = Node("The Hub", Vector3.zero);
            Material[] rock = FarTones(t => Color.Lerp(t.Rock, t.Accent, 0.35f) * 0.9f);
            Material dim = Distant(t => Color.Lerp(t.Fog, Silk, 0.3f)), line = Distant(t => Color.Lerp(Silk, t.Accent, 0.4f) * 0.8f), wet = Distant(t => Color.Lerp(t.Accent, Color.white, 0.4f) * 1.3f);
            var mid = new Vector2(0f, 8f);
            FarWall(end, mid, a => 43f + 3f * Mathf.Sin(a * 5f) + 2f * Mathf.Sin(a * 3f + 1f), rock, p => 0.75f * Mathf.Exp(-Mathf.Abs(Vector2.Distance(p, mid) - 43f) / 14f), Distant(t => Color.Lerp(t.Background, t.Fog, 0.8f)), 130, 56);
            const int spokes = 27;
            float[] way = new float[spokes + 1];
            for (int k = 0; k <= spokes; k++) way[k] = (k + 0.5f * (Hash(k % spokes, 131) - 0.5f)) * Tunnel.TwoPi / spokes;
            Vector3 On(int k, float r) => new Vector3(mid.x + Mathf.Cos(way[k]) * r, mid.y + Mathf.Sin(way[k]) * r, -2f);
            Sculpt far = new Sculpt(), near = new Sculpt(), light = new Sculpt();
            for (int k = 0; k < spokes; k++)
            {
                near.Beam(On(k, 2.5f), On(k, 47f), k % 4 == 0 ? 0.55f : 0.3f);
                for (int j = 0; j < 17; j++)
                {
                    float r = 5f + 2.3f * j + 0.09f * k;
                    if (j > 6 && Hash(k / 4 * 17 + j / 3, 132) < 0.2f) continue;       // torn, and not mended yet
                    // Each turn hangs a little in toward the hub between two spokes.
                    Vector3 a = On(k, r), b = On(k + 1 > spokes ? 1 : k + 1, r + (k == spokes - 1 ? 2.3f : 0.09f)), m = Vector3.Lerp(a, b, 0.5f) + (new Vector3(mid.x, mid.y, -2f) - a).normalized * r * 0.018f;
                    Sculpt s = j % 3 == 0 ? near : far;
                    s.Beam(a, m, 0.2f).Beam(m, b, 0.2f);
                    if (Hash(k * 17 + j, 133) > 0.86f) light.Lump(m + Vector3.back, Vector3.one * (0.3f + 0.4f * Hash(j, k)), Quaternion.identity, 0f, 6, 4);
                }
            }
            for (int k = 0; k < 3; k++) light.Hoop(new Vector3(mid.x, mid.y, -3f), Vector3.right, Vector3.up, 1.4f + 1.3f * k, 0.22f, 22, 4);
            MeshKit.Child(end, "Web", far.Done("web"), dim, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Spokes", near.Done("web spokes"), line, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Dew", light.Done("web dew"), wet, Vector3.zero, Vector3.zero);
            var hung = new Sculpt();
            for (int k = 0; k < 9; k++) { float a = 2.3f * k + 0.4f, r = 24f + 14f * Hash(k, 134), big = 1.6f + 1.8f * Hash(k, 135); hung.Lump(new Vector3(mid.x + Mathf.Cos(a) * r, mid.y + Mathf.Sin(a) * r, -5f), new Vector3(big, big * 2f, big), Quaternion.Euler(0f, 0f, 30f * (Hash(k, 136) - 0.5f)), 0.08f, 10, 8); }
            Relief(end, hung.Done("web catch"), new[] { rock[0], rock[2], rock[4] }, new Vector3(0f, 0.2f, -1f), 0.15f);
            Veil v = Before(end);
            v.Glow(new Vector3(mid.x, mid.y, -7f), new Vector3(40f, 40f, 1f), t => t.Accent * 0.42f);
            v.Glow(new Vector3(mid.x, mid.y, -7.5f), new Vector3(120f, 104f, 1f), t => t.Accent * 0.12f);
            return end;
        }
    }
}
