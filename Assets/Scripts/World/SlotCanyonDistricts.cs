using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 8's three districts (RSG-T252). The Flutes are the slot itself. Its far end has fallen in, and past the fall the river
    /// went under: the Undercut, a cavern on worn columns, with still black water and cold light standing under holes in the roof.
    /// Out of its mouth lie the Sinks, a wide basin of terraces and rock towers with sand blowing across it.
    /// </summary>
    public sealed partial class SlotCanyon
    {
        District[] Course() => Settle(
            new District
            {
                Name = "The Flutes", From = 0f,
                Build = Carve, Mark = Keyhole
            },
            new District
            {
                Name = "The Undercut", From = 0.3f,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.3f, 0.3f, 0.36f), 0.62f); t.Accent = new Color(0.62f, 0.86f, 1f);
                    t.Fog = new Color(0.045f, 0.066f, 0.088f); t.Background = new Color(0.016f, 0.024f, 0.036f);
                    t.FogStart = 22f; t.FogEnd = 138f;
                },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.16f, Size = 18f, From = 215f, To = 325f, Tint = 0.3f },
                Gate = RoofFall, Build = Undercut, Mark = Oculus
            },
            new District
            {
                Name = "The Sinks", From = 0.62f,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.72f, 0.46f, 0.3f), 0.45f); t.Accent = new Color(1f, 0.8f, 0.5f);
                    t.Fog = new Color(0.27f, 0.155f, 0.1f); t.Background = new Color(0.15f, 0.1f, 0.115f);
                    t.FogStart = 40f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.3f, Size = 40f, Tint = 0.35f, Pale = 0.14f, From = 180f, To = 360f },
                Gate = CaveMouth, Build = Sinks, Mark = TwinArch
            });

        MeshRenderer oculus, glare;

        static Color Dusty(Theme t) => Color.Lerp(t.Rock, t.Accent, 0.25f) * 0.8f;
        static Color Wet(Theme t) => Color.Lerp(t.Fog, t.Accent, 0.55f);
        Color Sun(District d) => d == null ? sun : Color.Lerp(d.Seen.Accent, Color.white, 0.2f);

        void Beyond()
        {
            float first = Sight(now.Run[0]);
            Look.Fade(now.Sun, Sun(now.Run[0]) * (0.3f * first), Color.black, 0.999f);
            Look.Fade(now.Beam, Sun(now.Run[0]) * (0.42f * first), Color.black, 0.999f);
            Look.Fade(oculus, Sun(now.Run[1]) * ((0.4f + 0.03f * Mathf.Sin(Clock * 0.7f)) * Sight(now.Run[1])), Color.black, 0.999f);
            Look.Fade(glare, Sun(now.Run[2]) * (0.34f * Sight(now.Run[2])), Color.black, 0.999f);
        }

        /// <summary>Rock of several tones made in one piece, its edges worn round.</summary>
        void Face(Transform on, Mesh[] tones)
        {
            var some = new List<Mesh>();
            foreach (Mesh m in tones) if (m != null) some.Add(m);
            Smooth(some.ToArray());
            for (int i = 0; i < tones.Length; i++) if (tones[i] != null) MeshKit.Child(on, "Rock", tones[i], now.Rock[i], Vector3.zero, Vector3.zero);
        }

        // ---------------------------------------------------------------- the way under: a fall of roof

        async void RoofFall()
        {
            Transform g = Node("Roof Fall", Vector3.zero);
            // The cliff the river went in under, darker toward the hole.
            await Slices.Breath;
            Face(g, Bore((a, u) => 14.6f + 3.4f * Mathf.Abs(Mathf.Sin(a * 2.5f + 0.7f)) + 4f * Mathf.Abs(u - 0.5f), a => 95f, -15f, 13f, 48, 5f, Tones,
                (a, r, face) => face == 0 ? 1 : r < 19f ? 1 : r < 34f ? 2 : 3));
            // What came down: boulders as big as houses, heaped round the hole and leaning on one another.
            var s = new[] { new Sculpt(), new Sculpt(), new Sculpt() };
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float a = i * 2.399f, big = Mathf.Lerp(2.6f, 7.5f, Hash(i, 420)) * (Mathf.Sin(a) < 0f ? 1.15f : 0.85f), r = 14.2f + big * 1.12f + 7f * Hash(i, 421) * Hash(i, 422);
                s[i % 3].Lump(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -17f + 5f * Hash(i, 423) - (Mathf.Sin(a) < 0f ? 5f * Hash(i, 424) : 0f)), new Vector3(big, big * 0.68f, big * 0.85f),
                    Quaternion.Euler(50f * (Hash(i, 425) - 0.5f), 360f * Hash(i, 426), 70f * (Hash(i, 427) - 0.5f)), 0.1f, 11, 7);
            }
            Rock(g, s[0], 1); Rock(g, s[1], 2); Rock(g, s[2], 3);
            // Slabs of the old roof that came down in one piece and stand on edge against the walls.
            var slab = new Sculpt();
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                slab.Lump(new Vector3(side * (24f + 3f * Hash(i, 430)), -12f + 11f * (i / 2), -22f + 3f * i), new Vector3(1.9f, 9f, 6f), Quaternion.Euler(8f * i - 20f, 0f, side * (-14f - 5f * Hash(i, 431))), 0.08f, 12, 7);
            }
            Rock(g, slab, 3);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Undercut

        const int VaultRows = 36;
        static readonly float[] Holes = { 26f, 82f };
        static float Hole(float z) => Mathf.Max(Hump(z, Holes[0], 7f), Hump(z, Holes[1], 6f));

        async void Undercut()
        {
            Palette(13f);
            float step = Period / VaultRows;
            const int n = 27;
            Vector2 P(int i, float z)
            {
                float u = z / Period * Tunnel.TwoPi, a = (Mathf.Lerp(218f, -38f, i / (n - 1f)) + (i == 0 || i == n - 1 ? 0f : 3.4f * Mathf.Sin(u * 2f + i * 0.7f) + 1.8f * Mathf.Sin(u * 5f - i))) * Mathf.Deg2Rad;
                // Broad, and low in the roof: scoop over scoop where the water turned.
                float x = Mathf.Cos(a) * (25.5f + 3f * Mathf.Sin(u + 0.6f) + 2f * Mathf.Sin(u * 3f)), y = Mathf.Sin(a) * (a > 0f && a < Mathf.PI ? 20.5f + 2f * Mathf.Sin(u * 2f + 1f) + 5f * Hole(z) : 27f);
                float scoop = 2.4f * Mathf.Abs(Mathf.Sin(a * 3.5f + 1.2f * Mathf.Sin(u * 2f) + u)) + 0.9f * Mathf.Sin(u * 7f + a * 5f);
                var p = new Vector2(x, y);
                float r = p.magnitude;
                return p * (Mathf.Max(14.4f, r - scoop) / r);
            }
            await Slices.Breath;
            Smooth(Loft("Vault", Period, VaultRows, r =>
            {
                var p = new Vector2[n];
                for (int i = 0; i < n; i++) p[i] = P(i, r * step);
                p[0].y = p[n - 1].y = -24f;
                return p;
            }, now.Rock, (r, e) =>
            {
                float a = Mathf.Lerp(218f, -38f, (e + 0.5f) / (n - 1f)), up = Mathf.Sin(a * Mathf.Deg2Rad), light = Hole((r + 0.5f) * step);
                if (light > 0.62f && Mathf.Abs(a - 90f) < 17f) return -1;       // open to the sky
                // One tone to a bed, all along it: the water throws its light on the feet of the walls, and the roof has least.
                return Mathf.Clamp(Mathf.RoundToInt(1.6f - 1.5f * up + 1.3f * (Hash(e, 440) - 0.5f)), 0, Tones - 2);
            }, -1f));
            await Slices.Breath;
            Loft("Daylight", Period, VaultRows, r => new[] { new Vector2(-13f, 36f), new Vector2(13f, 36f) }, new[] { now.Thread }, (r, e) => Hole((r + 0.5f) * step) > 0.4f ? 0 : -1, -1f);

            // The river, still, between low banks, with what light there is lying on it.
            Material water = Solid(t => Color.Lerp(t.Background, t.Accent, 0.17f), 0.55f);
            int[] shore = { 2, 3, 2, 1, 2, 3, 3, 2, 1, 2, 3 };
            await Slices.Breath;
            Smooth(Loft("Bank", Period, VaultRows, r =>
            {
                float u = r * step / Period * Tunnel.TwoPi;
                var p = new Vector2[12];
                for (int i = 0; i < 12; i++)
                {
                    float x = (i - 5.5f) * 4.7f, from = Mathf.Abs(x - 3f * Mathf.Sin(u * 2f));
                    p[i] = new Vector2(x + 1.2f * Mathf.Sin(u * 3f + i), -21.6f + 3.2f * Ease(7f, 17f, from) + 0.35f * Mathf.Sin(u * 7f + i * 2f));
                }
                return p;
            }, now.Rock, (r, e) => shore[e], 1f));
            await Slices.Breath;
            Loft("Water", Period, 18, r => new[] { new Vector2(-16f, -20.3f), new Vector2(0f, -20.25f), new Vector2(16f, -20.3f) }, new[] { water }, (r, e) => 0, 1f);

            await Slices.Breath;
            for (int i = 0; i < 16; i++) Column(i);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Rubble(i);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Seep(i);
            await Slices.Breath;
            for (int c = 0; c < 2; c++)
                foreach (float at in Holes) Skylight(at + c * Period);
        }

        /// <summary>Rock the water went round on both sides: a column drawn in at the waist, sometimes grown together with its neighbour.</summary>
        void Column(int i)
        {
            float side = i % 2 * 2f - 1f, z = (i + 0.6f * Hash(i, 450)) * Span / 16f, x = 16.2f + 5f * Hash(i, 451), waist = 1.1f + 0.8f * Hash(i, 452);
            Transform t = Node("Column", Vector3.zero);
            for (int twin = 0; twin < (i % 3 == 0 ? 2 : 1); twin++)
            {
                const int n = 13;
                var p = new Vector3[n];
                var r = new float[n];
                for (int k = 0; k < n; k++)
                {
                    float y = Mathf.Lerp(-23f, 25f, k / (n - 1f)), up = Mathf.Abs(y) / 22f;
                    r[k] = (waist + 3.4f * up * up * up + 0.18f * Mathf.Sin(k * 2.3f + i)) * (twin == 0 ? 1f : 0.7f);
                    p[k] = new Vector3(side * (x + twin * 3.4f + 0.7f * Mathf.Sin(y * 0.12f + i)), y, twin * 2.6f);
                    float near = Mathf.Sqrt(Mathf.Max(0f, 14.2f * 14.2f - y * y)) + r[k];
                    if (Mathf.Abs(p[k].x) < near) p[k].x = side * near;
                }
                Rock(t, new Sculpt().Tube(p, r, 12), 2 + (i + twin) % 2);
                // Lips of flowstone where the river once stood higher.
                var lip = new Sculpt();
                foreach (float y in new[] { -13f, -10.6f }) lip.Lump(new Vector3(p[3].x, y, twin * 2.6f), new Vector3(waist + 1f, 0.42f, waist + 1.1f), Quaternion.identity, 0.06f, 12, 5);
                Rock(t, lip, 4);
            }
            Aim(Stream(t, new Vector3(0f, 0f, Back + z)));
        }

        void Rubble(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Rubble", Vector3.zero);
            var s = new Sculpt();
            for (int k = 0; k < 5; k++)
            {
                float r = 0.8f + 1.9f * Hash(i, k + 460);
                s.Lump(new Vector3(side * (6f + 3f * k), -20.4f + 0.5f * k, 9f * (Hash(i, k + 465) - 0.5f)), new Vector3(r, r * 0.62f, r * 1.1f), Quaternion.Euler(20f * Hash(k, i), 360f * Hash(i, k + 470), 12f), 0.13f, 10, 6);
            }
            Rock(t, s, 2);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 9f)));
        }

        /// <summary>Water running in through the roof, close by the wall.</summary>
        void Seep(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Seep", Vector3.zero);
            var pour = new Pour { Wet = true, Sheets = new Transform[4], R = new MeshRenderer[4], Drop = 33f, Seed = Hash(i, 480) };
            for (int k = 0; k < 4; k++)
            {
                pour.Sheets[k] = Part(t, "Falling Water", Look.CloudCard(k), cloud, new Vector3(side * (15.8f + 3f * Hash(i, 481)), 0f, 0.4f * k), Vector3.zero, Vector3.one);
                pour.R[k] = pour.Sheets[k].GetComponent<MeshRenderer>();
            }
            pour.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.3f) * Span / 6f)));
            now.Pours.Add(pour);
        }

        void Skylight(float z)
        {
            Transform t = Node("Skylight", Vector3.zero);
            Transform beam = Part(t, "Beam", Look.HaloCard, ray, new Vector3(-1f, 4f, 0f), new Vector3(0f, 0f, -5f), new Vector3(17f, 62f, 1f));
            Transform pool = Part(t, "Pool", Look.HaloCard, ray, new Vector3(1.6f, -19.4f, 0f), new Vector3(90f, 0f, 0f), new Vector3(24f, 30f, 1f));
            Transform sheen = Part(t, "Sheen", Look.HaloCard, ray, new Vector3(0f, -19.9f, 0f), new Vector3(90f, 0f, 0f), new Vector3(9f, 78f, 1f));
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + z)));
            now.Shafts.Add(new Soft { It = it, R = beam.GetComponent<MeshRenderer>(), Strength = 0.13f });
            now.Shafts.Add(new Soft { It = it, R = pool.GetComponent<MeshRenderer>(), Strength = 0.42f });
            now.Shafts.Add(new Soft { It = it, R = sheen.GetComponent<MeshRenderer>(), Strength = 0.26f });
        }

        /// <summary>The landmark of the Undercut: the roof broken through, and daylight standing on a hill of what fell.</summary>
        Transform Oculus()
        {
            Transform end = Node("Oculus", Vector3.zero);
            var tone = new Material[Tones];
            for (int i = 0; i < Tones; i++)
            {
                float u = i / (Tones - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f), Color.Lerp(t.Rock, t.Accent, 0.25f + 0.3f * u), u * (0.3f + 0.6f * u)));
            }
            Material day = Distant(t => Color.Lerp(t.Accent, Color.white, 0.4f) * 1.15f), rim = Distant(t => Color.Lerp(t.Rock, t.Accent, 0.75f) * 0.9f);
            var rock = new MeshKit[Tones];
            for (int i = 0; i < Tones; i++) rock[i] = new MeshKit();
            var sky = new MeshKit();
            var edge = new MeshKit();
            // The far wall in broken courses, light falling off from the shaft; it goes all round the hole.
            const int around = 44, rings = 9;
            Vector3 On(int i, int j)
            {
                float a = i % around * Tunnel.TwoPi / around, r = 1f + 0.14f * Mathf.Sin(a * 3f + 1f) + 0.1f * (Hash(i % around, 500) - 0.5f);
                float x = 14f * r, y = 7.5f * r, k = Mathf.Pow(j / (float)rings, 1.7f) * 82f;
                return new Vector3(Mathf.Cos(a) * (x + k) + 1.4f * j * (Hash(i % around * 3 + j, 501) - 0.5f), 25f + Mathf.Sin(a) * (y + k) + 1.4f * j * (Hash(i % around * 3 + j, 502) - 0.5f), -0.2f * j);
            }
            for (int i = 0; i < around; i++)
            {
                sky.Quad(new Vector3(0f, 25f, 2f), On(i, 0) + Vector3.forward * 2f, On(i + 1, 0) + Vector3.forward * 2f, new Vector3(0f, 25f, 2f), Vector3.back);
                for (int j = 0; j < rings; j++)
                {
                    Vector3 mid = (On(i, j) + On(i + 1, j + 1)) * 0.5f;
                    // Strongest at the lip, and in a cone below it.
                    float under = mid.y < 25f ? Mathf.Exp(-Mathf.Abs(mid.x) / (9f + 0.35f * (25f - mid.y))) : 0f, lit = 0.85f * Mathf.Exp(-(j + 0.3f) * 0.9f) + 0.5f * under + 0.04f * Mathf.Sin(i * 1.3f + j);
                    if (j == 0 && Mathf.Sin((i + 0.5f) * Tunnel.TwoPi / around) < 0.3f) edge.Quad(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1), Vector3.back);
                    else rock[Mathf.Clamp((int)(lit * Tones), 0, Tones - 1)].Quad(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1), Vector3.back);
                }
            }
            // The hill, block on block, its crown in the light.
            var hill = new[] { new Sculpt(), new Sculpt(), new Sculpt() };
            for (int i = 0; i < 46; i++)
            {
                float x = 27f * (Hash(i, 510) + Hash(i, 511) - 1f), top = -7f - 0.55f * Mathf.Abs(x), y = Mathf.Lerp(-24f, top, Hash(i, 512)), size = 1.6f + 2.6f * Hash(i, 513);
                int lit = top - y < 4f && Mathf.Abs(x) < 13f ? 2 : top - y < 8f ? 1 : 0;
                hill[lit].Lump(new Vector3(x, y, -4f - 0.1f * (top - y)), new Vector3(size * 1.3f, size * 0.8f, size), Quaternion.Euler(0f, 0f, 50f * (Hash(i, 514) - 0.5f)), 0.16f, 8, 5);
            }
            // Columns still standing before it, dark.
            var dark = new Sculpt();
            foreach (float x in new[] { -31f, -22f, 24f, 35f })
            {
                float h = Hash((int)x, 515);
                dark.Tube(new[] { new Vector3(x, -30f, -7f), new Vector3(x + h, -12f, -7f), new Vector3(x - h, 8f, -7f), new Vector3(x, 26f, -7f), new Vector3(x, 60f, -7f) }, new[] { 5f, 2.4f + h, 2f + h, 4.6f, 11f }, 9);
            }
            for (int i = 0; i < Tones; i++) MeshKit.Child(end, "Rock", rock[i].Build("oculus rock"), tone[i], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Sky", sky.Build("oculus sky"), day, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Lip", edge.Build("oculus lip"), rim, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++) MeshKit.Child(end, "Hill", hill[i].Done("hill"), tone[i == 0 ? 0 : i + 1], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Columns", dark.Done("columns"), tone[0], Vector3.zero, Vector3.zero);
            oculus = Part(end, "Standing Light", Look.HaloCard, ray, new Vector3(0f, 6f, -5f), Vector3.zero, new Vector3(34f, 74f, 1f)).GetComponent<MeshRenderer>();
            return end;
        }

        // ---------------------------------------------------------------- the way out: the cave's mouth

        async void CaveMouth()
        {
            Transform g = Node("Cave Mouth", Vector3.zero);
            // Flaring toward the day, with a heavy brow, in beds that show on the hole's sides and on the cliff.
            await Slices.Breath;
            Face(g, Bore((a, u) => 14.8f + 2.2f * Mathf.Abs(Mathf.Sin(a * 1.5f + 0.4f + u)) + 1.5f * Mathf.Abs(Mathf.Sin(a * 4f + 2.6f * u)) + 1.1f * Hash(Mathf.RoundToInt(a * 7.6f), 519) + 7f * u * u * (1.2f + Mathf.Cos(a) * Mathf.Cos(a)), a => 92f, -13f, 17f, 48, 4f, Tones,
                (a, r, face) => face < 0 ? (r < 20f ? 2 : 1) : face == 0 ? 2 : r < 24f ? 3 : r < 40f ? 4 : 3));
            // Blocks off the brow, lying under it.
            var s = new Sculpt();
            for (int i = 0; i < 11; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, big = 1.6f + 2.6f * Hash(i, 522);
                s.Lump(new Vector3(side * (8f + 11f * Hash(i, 523)), -20.5f - 0.3f * big + 5f * Ease(12f, 20f, 8f + 11f * Hash(i, 523)), 16f + 9f * Hash(i, 524)), new Vector3(big * 1.2f, big * 0.8f, big), Quaternion.Euler(30f * Hash(i, 525), 360f * Hash(i, 526), 20f), 0.12f, 10, 7);
            }
            Rock(g, s, 3);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Sinks

        // The terraces, foot to rim: how far out, how high, for every tread and riser.
        static readonly Vector2[] Steps =
        {
            new Vector2(29f, -22f), new Vector2(30.5f, -14.5f), new Vector2(37f, -13f), new Vector2(38.5f, -4f), new Vector2(39f, 0f), new Vector2(47f, 1f), new Vector2(49f, 9f), new Vector2(49.6f, 14f),
            new Vector2(60f, 15f), new Vector2(62.5f, 25f), new Vector2(63f, 31f), new Vector2(82f, 32f), new Vector2(120f, 24f)
        };

        async void Sinks()
        {
            Palette(17f);
            const int rows = 40;
            float step = Period / rows;
            float In(int s, int k, float z)
            {
                float u = z / Period * Tunnel.TwoPi, deep = Steps[k].x;
                // Bays and headlands, each terrace a little out of step with the one below.
                return deep + (3.4f * Mathf.Sin(u * 2f + s + k * 0.22f) + 2.3f * Mathf.Sin(u * 3f - s * 2f - k * 0.3f) + 1.1f * Mathf.Sin(u * 7f + k)) * Mathf.Min(1f, 0.6f + k * 0.08f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Smooth(Loft("Terrace", Period, rows, r =>
                {
                    var p = new Vector2[Steps.Length];
                    for (int k = 0; k < p.Length; k++) p[k] = new Vector2(side * In((int)side, k, r * step), Steps[k].y + 0.9f * Mathf.Sin(r * step / Period * Tunnel.TwoPi * 3f + k * 0.8f + side));
                    return p;
                }, now.Rock, (r, e) =>
                {
                    bool tread = e == 1 || e == 4 || e == 7 || e >= 10;
                    return tread ? (side > 0f ? 5 : 4) : Mathf.Clamp((side > 0f ? 1 : 2) + (int)(2.6f * Hash(e, (int)side + 530)), 0, 4);
                }, side));
            }
            // The floor: hard pan in worn beds winding down it, with sand in long low waves across.
            int[] pan = { 3, 4, 4, 3, 4, 5, 4, 3, 4, 4, 5, 4, 3, 4, 3, 4, 4, 3 };
            await Slices.Breath;
            Smooth(Loft("Pan", Period, rows, r =>
            {
                float u = r * step / Period * Tunnel.TwoPi;
                var p = new Vector2[19];
                for (int i = 0; i < 19; i++)
                {
                    float x = (i - 9f) * 3.9f;
                    float wind = (1.7f * Mathf.Sin(u * 2f + i * 0.8f) + 1.2f * Mathf.Sin(u * 5f - i * 0.6f)) * (i == 0 || i == 18 ? 0f : 1f);
                    p[i] = new Vector2(x + wind, -21.4f + 0.9f * Mathf.Sin(u * 9f + x * 0.16f) + 0.7f * Mathf.Sin(u * 4f - x * 0.1f) + 0.0022f * x * x);
                }
                return p;
            }, now.Rock, (r, e) => pan[e], 1f));

            await Slices.Breath;
            for (int i = 0; i < 18; i++) Towers(i);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Drums(i);
            // Sand going by low and fast, in sheets.
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                float x = 64f * (Hash(i, 560) - 0.5f), low = Mathf.Abs(x) < 15f ? -18.4f : Mathf.Lerp(-18f, 4f, Hash(i, 561));
                Transform t = Part(transform, "Blown Sand", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 10f * (Hash(i, 562) - 0.5f)), new Vector3(11f + 8f * Hash(i, 563), 1.8f + 2f * Hash(i, 564), 1f));
                now.Dust.Add(new Soft { It = Stream(t, new Vector3(x, low, Back + (i + 0.5f) * Span / 30f), default, 1.25f + 0.35f * Hash(i, 565)), R = t.GetComponent<MeshRenderer>(), Strength = 0.2f + 0.16f * Hash(i, 566) });
            }
        }

        /// <summary>Rock towers left standing when the rest was worn away: soft beds drawn in, hard ones standing out, a cap on each.</summary>
        void Towers(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Towers", Vector3.zero);
            Sculpt soft = new Sculpt(), hard = new Sculpt(), cap = new Sculpt();
            for (int one = 0; one < 3; one++)
            {
                float h = Hash(i, one + 570), wide = (one == 0 ? 2.6f : 1.5f) + 1.1f * h, top = one == 0 ? Mathf.Lerp(-2f, 17f, h) : Mathf.Lerp(-15f, 3f, h);
                float x = side * (14.3f + wide * 1.45f + (one == 0 ? 7f * Hash(i, 574) : 3f + 9f * h)), z = one * 4.5f - 4f, lean = 0.05f * (Hash(i, one + 576) - 0.2f) * side;
                int beds = Mathf.Max(4, Mathf.RoundToInt((top + 23f) / 2.7f));
                var p = new Vector3[beds * 2 + 1];
                var r = new float[beds * 2 + 1];
                for (int k = 0; k < p.Length; k++)
                {
                    float u = k / (float)(p.Length - 1), y = Mathf.Lerp(-23f, top, u);
                    r[k] = wide * Mathf.Lerp(1.25f, 0.62f, u) * (k % 2 == 0 ? 0.82f : 1.04f + 0.14f * Hash(k + i, one + 578));
                    p[k] = new Vector3(x + lean * (y + 23f), y, z);
                }
                // The lower beds are the paler.
                int half = beds + beds % 2;
                hard.Tube(new System.ArraySegment<Vector3>(p, 0, half + 1), new System.ArraySegment<float>(r, 0, half + 1), 11);
                soft.Tube(new System.ArraySegment<Vector3>(p, half, p.Length - half), new System.ArraySegment<float>(r, half, r.Length - half), 11);
                Vector3 at = p[p.Length - 1];
                cap.Lump(at + new Vector3(0f, 0.5f, 0f), new Vector3(wide * 1.02f, 1.15f, wide * 0.98f), Quaternion.Euler(4f * h, 120f * h, 7f * (h - 0.5f)), 0.1f, 11, 6);
            }
            Rock(t, hard, 4); Rock(t, soft, 3); Rock(t, cap, 1);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f * Hash(i, 579)) * Span / 18f)));
        }

        /// <summary>One that fell: its beds lying in a row like the drums of a column.</summary>
        void Drums(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Fallen Tower", Vector3.zero);
            var s = new Sculpt();
            Quaternion way = Quaternion.Euler(0f, 30f + 90f * Hash(i, 580), 0f);
            for (int k = 0; k < 5; k++)
            {
                float r = 2f - 0.22f * k;
                s.Lump(new Vector3(side * 13f, -20.6f + r * 0.6f, 0f) + way * new Vector3(0f, 0f, (k - 2f) * 2.6f), new Vector3(r, r * 0.9f, 1.25f), way * Quaternion.Euler(8f * (Hash(i, k + 581) - 0.5f), 16f * (Hash(i, k + 586) - 0.5f), 0f), 0.08f, 11, 7);
            }
            Rock(t, s, 2);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.4f) * Span / 6f)));
        }

        /// <summary>The landmark of the Sinks: two spans of one great arch, with the low sun through the taller.</summary>
        Transform TwinArch()
        {
            Transform end = Node("Twin Arch", Vector3.zero);
            var tone = new Material[5];
            for (int i = 0; i < 5; i++)
            {
                float u = i / 4f;
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Rock, 0.3f), t.Rock, u) * (0.5f + 0.18f * u));
            }
            Material far = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.22f)), farther = Distant(t => t.Fog * 1.18f);
            var part = new MeshKit[5];
            for (int i = 0; i < 5; i++) part[i] = new MeshKit();
            Span2(-9f, 17f, 42f, 9f, 0); Span2(25f, 11f, 27f, 7f, 1);
            void Span2(float cx, float half, float high, float thick, int seed)
            {
                const int n = 26;
                Vector3 On(int k, float across)
                {
                    float a = Mathf.PI * (1f - k / (float)n), foot = Mathf.Pow(1f - Mathf.Sin(a), 2f), wide = thick * (0.8f + 1.1f * foot) + 1.8f * (Hash(k, seed + 590) - 0.5f) * across + 1.3f * Mathf.Sin(a * 3f + seed) * across;
                    float worn = 0.8f * Mathf.Sin(a * 5f + seed * 2f) + 0.9f * (Hash(k, seed + 592) - 0.5f), rx = half + worn + across * wide, ry = high + worn + across * wide * 0.9f;
                    return new Vector3(cx + Mathf.Cos(a) * rx * (1f + 0.12f * foot), -24f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.7f) * ry, 0.6f * across + seed);
                }
                for (int k = 0; k < n; k++)
                    for (int c = 0; c < 4; c++)
                    {
                        float a0 = c / 4f, a1 = (c + 1) / 4f;
                        // In its own shade, bed over bed; the under side takes a little light from the ground, the right leg from the sky.
                        int bed = Mathf.FloorToInt((On(k, 0.5f).y + 24f) / 4.2f), t = Mathf.Clamp(1 + (c == 0 ? 1 : 0) + (k > n / 2 ? 1 : 0) + (Hash(bed, seed + 594) > 0.55f ? 1 : 0) - (c == 3 ? 1 : 0), 0, 4);
                        part[t].Quad(On(k, a0), On(k + 1, a0), On(k + 1, a1), On(k, a1), Vector3.back);
                    }
            }
            var near = new Sculpt();
            var back = new Sculpt();
            // Mesas behind in stepped courses, one line of them paler than the next.
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4f) * 19f + 7f * Hash(i, 600), w = 7f + 6f * Hash(i, 601), h = 11f + 13f * Hash(i, 602);
                Sculpt s = i % 2 == 0 ? near : back;
                for (int k = 0; k < 4; k++) s.Lump(new Vector3(x + 0.8f * k, -24f + h * (0.25f + 0.28f * k), 9f + 5f * (i % 2)), new Vector3(w * (1.35f - 0.17f * k), h * 0.24f, 2f), Quaternion.identity, 0.05f, 12, 6);
            }
            near.Box(new Vector3(0f, -29f, 7f), new Vector3(240f, 12f, 1f));
            for (int i = 0; i < 5; i++) MeshKit.Child(end, "Arch", part[i].Build("twin arch"), tone[i], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Mesas", near.Done("mesas"), far, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Mesas", back.Done("mesas"), farther, Vector3.zero, Vector3.zero);
            glare = Part(end, "Low Sun", Look.HaloCard, ray, new Vector3(-6f, 2f, 5f), Vector3.zero, new Vector3(78f, 62f, 1f)).GetComponent<MeshRenderer>();
            return end;
        }
    }
}
