using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 55, The Long Ascent (RSG-T272). The Watchers, a canyon of pale stone cut into hooded giants that all look down the lane;
    /// the Thousand Steps, where flights of stairs climb both walls and cross overhead with the pilgrims' lamps on every one of them;
    /// and the Unfinished, the quarry at the head of it all, where the last of the giants are still half in the rock with the
    /// staging round them, and one of them is not stone.
    /// </summary>
    public sealed class AscentStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<AscentStretches>(55);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Watchers", Build = Watchers, Mark = Regents,
                Look = t => { t.Rock = new Color(0.62f, 0.53f, 0.37f); t.FogStart = 32f; t.FogEnd = 165f; },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.26f, Size = 30f, From = 200f, To = 340f }
            },
            new District
            {
                Name = "The Thousand Steps", From = 0.34f, Gate = Cleft, Build = Steps, Mark = Head,
                Look = t => { t.Rock = new Color(0.36f, 0.33f, 0.36f); t.Accent = new Color(1f, 0.76f, 0.4f); t.Fog = new Color(0.115f, 0.1f, 0.135f); t.Background = new Color(0.04f, 0.036f, 0.06f); t.FogStart = 28f; t.FogEnd = 160f; },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.3f, Size = 28f, From = 205f, To = 335f }
            },
            new District
            {
                Name = "The Unfinished", From = 0.66f, Gate = Sill, Build = Quarry, Mark = Block,
                Look = t => { t.Rock = new Color(0.5f, 0.47f, 0.41f); t.Accent = new Color(1f, 0.93f, 0.8f); t.Fog = new Color(0.27f, 0.255f, 0.225f); t.Background = new Color(0.14f, 0.13f, 0.12f); t.FogStart = 26f; t.FogEnd = 150f; },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.4f, Size = 34f, Pale = 0.15f }
            }
        };

        Material[] Blocks(float bright)
        {
            var m = new Material[4];
            for (int i = 0; i < 4; i++) { float k = Mathf.Lerp(0.6f, 1.05f, i / 3f) * bright; m[i] = Grained(Grain.Kind.Stone, t => t.Rock * k, 0.1f, 15f, 0.05f); }
            return m;
        }
        Material Dark() => Solid(t => Color.Lerp(t.Rock, t.Background, 0.5f) * 0.12f, 0.02f);

        // ---------------------------------------------------------------- the Watchers

        async void Watchers()
        {
            Material[] stone = Blocks(1f);
            Material dark = Dark();
            const int bays = 6;
            const float bay = Span / bays;

            // The canyon: beds of rock, each a ledge, with a bay cut back into them for every giant. No floor but the haze.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                int side = s;
                Sweep("Canyon", Span / 2f, 36, z =>
                {
                    float cell = Mathf.Repeat(z / bay + (side > 0 ? 0f : 0.5f), 1f), cut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.4f - Mathf.Abs(cell - 0.5f)) * 9f));
                    float w = 1.6f * Mathf.Sin(Round(z) * 2f + side) + 1.1f * Mathf.Sin(Round(z) * 5f);
                    var p = new List<Vector2>();
                    for (int i = 0; i <= 9; i++)
                    {
                        float y = -42f + i * 9.4f, x = 26f + w + 1.7f * Mathf.Sin(i * 2.1f) + 0.18f * Mathf.Max(0f, y) + 12f * cut * (i < 8 ? 1f : 0f);
                        p.Add(new Vector2((x + 1.3f) * side, y));
                        p.Add(new Vector2(x * side, y + 1.6f));
                        p.Add(new Vector2((x + 0.5f) * side, y + 8.4f));
                    }
                    p.Add(new Vector2(74f * side, 56f));
                    return p.ToArray();
                }, stone, (r, e) => e % 3 == 0 ? 3 : 1, side);
            }

            // The giants. Every hood is bent the same way, up the lane, to where you are going... and to you as you come.
            const int kinds = 3;
            var giant = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                var s = Sculpts(3);
                Vector3 foot = new Vector3(32.5f, -44f, 0f);
                Quaternion face = Quaternion.Euler(0f, 34f + 6f * k, 0f);
                Robed(s[0], s[1], foot, face, 60f + 5f * k, 44, 11 + k, k * 5 + 1, 0.8f);
                // A drum of worn stone under each, and what the weather has taken off it.
                s[2].Tube(new[] { foot + Vector3.down * 8f, foot + Vector3.up * 1.5f, foot + Vector3.up * 2.4f }, new[] { 15.5f, 14.5f, 13f }, 16);
                giant[k] = Cast("giant", true, s);
            }
            await Slices.Breath;
            for (int i = 0; i < bays; i++)
                for (int s = 0; s < 2; s++)
                {
                    // The left side is a mirror: a giant is turned to face the ship on either hand.
                    Mesh[] one = giant[(i * 2 + s) % kinds];
                    if (s == 1) one = Mirrored(one);
                    Set("Giant", one, new[] { stone[3], dark, stone[1] }, (i + (s == 0 ? 0.5f : 1f)) * bay);
                }

            // Between them the smaller dead: a frieze of hoods, row on row, on the piers.
            var row = Sculpts(2);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Robed(row[0], row[1], new Vector3(23f + 0.5f * (i % 2), -13f, (i - 2f) * 2.6f), Quaternion.Euler(0f, 62f, 0f), 8.5f, 14, 5, i, 0.6f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Ashlar(row[0], new Vector3(25.5f, -14.4f, (i - 2.5f) * 2.5f), new Vector3(8f, 2.6f, 2.4f), Quaternion.identity, i);
            Mesh[] frieze = Cast("frieze", false, row), other = Mirrored(frieze);
            await Slices.Breath;
            for (int i = 0; i < bays; i++) for (int s = 0; s < 2; s++) Set("Frieze", s == 0 ? frieze : other, new[] { stone[2], dark }, (i + (s == 0 ? 1f : 0.5f)) * bay);

            await Slices.Breath;
            for (int i = 0; i < 7; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * 17f, 16f, (i + 0.5f) * Span / 7f), new Vector3(0f, 0f, side * -24f), new Vector2(9f, 74f), 0.16f, t => Color.Lerp(t.Rock, t.Accent, 0.6f), 0.25f); }
            Flecks(Solid(t => t.Accent * 0.7f, 0.5f), 9, 8, 0.08f, 14.6f, 22f, 1.2f);
        }

        static Mesh[] Mirrored(Mesh[] from)
        {
            var made = new Mesh[from.Length];
            for (int i = 0; i < made.Length; i++)
            {
                Vector3[] v = from[i].vertices, n = from[i].normals;
                int[] t = from[i].triangles;
                for (int k = 0; k < v.Length; k++) { v[k].x = -v[k].x; n[k].x = -n[k].x; }
                for (int k = 0; k < t.Length; k += 3) { int a = t[k]; t[k] = t[k + 1]; t[k + 1] = a; }
                made[i] = new Mesh { name = from[i].name, vertices = v, triangles = t, normals = n };
                made[i].RecalculateBounds();
            }
            return made;
        }

        /// <summary>Two of them at the canyon's end, as high as the sky, the light between them.</summary>
        Transform Regents()
        {
            Transform n = Node("Regents", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.45f), 0.75f, 0.2f);
            Sculpt cloth = new Sculpt(), dark = new Sculpt();
            for (int k = -1; k <= 1; k += 2) Robed(cloth, dark, new Vector3(33f * k, -62f, 6f), Quaternion.Euler(0f, 12f * k, 0f), 122f, 48, 13, k + 4, 0.7f);
            Mesh m = cloth.Done("regents");
            Smooth(0.5f, m);
            Relief(n, m, tone, new Vector3(0.15f, 0.55f, -0.5f).normalized);
            Part(n, "Hood", dark.Done("hood"), tone[0], Vector3.zero, Vector3.zero, Vector3.one);
            Relief(n, Land(60, 8, -160f, 160f, 10f, 40f, (x, z) => -40f + Mathf.Clamp(Mathf.Abs(x) - 22f, 0f, 46f) * 2.1f + 7f * Mathf.PerlinNoise(x * 0.1f, z * 0.1f)), tone, new Vector3(0.2f, 0.4f, -0.8f).normalized);
            Veil veil = Before(n);
            veil.Glow(new Vector3(0f, 14f, 30f), new Vector3(70f, 130f, 1f), t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.55f);
            return n;
        }

        // ---------------------------------------------------------------- the Thousand Steps

        /// <summary>A cleft in the head of the canyon, cut out by hand to let the barges through.</summary>
        async void Cleft()
        {
            Material[] stone = Blocks(0.9f);
            Transform g = Hole("Cleft", new[] { stone[0], stone[1], stone[2] }, (a, u) => 15.6f + 0.9f * Mathf.Abs(Mathf.Sin(a * 6f)) + 1.2f * Uneven(a, 3f), a => 90f, -9f, 9f, 3.5f, (a, r, f) => f == 0 ? 0 : 1);
            var s = Sculpts(3);
            await Slices.Breath;
            for (int i = 0; i < 7; i++) for (int k = -1; k <= 1; k += 2) Robed(s[0], s[1], new Vector3((21f + 6.5f * i) * k, -22f + 3.2f * i, -14.5f), Quaternion.Euler(0f, 14f * k, 0f), 17f + 2f * (i % 2), 18, 7, i * 3 + k, 0.6f);
            await Slices.Breath;
            for (int i = 0; i < 26; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 26f; Ashlar(s[2], Around(a, 17.2f, -10.6f), new Vector3(3.6f, 3.9f, 3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), i); }
            await Slices.Breath;
            for (int i = 0; i < 7; i++) for (int k = -1; k <= 1; k += 2) Ashlar(s[2], new Vector3((21f + 6.5f * i) * k, -26f + 3.2f * i, -13f), new Vector3(6f, 8f, 8f), Quaternion.identity, i + 30);
            On(g, stone[3], s[0]);
            On(g, Dark(), s[1]);
            On(g, stone[2], s[2]);
            await Slices.Breath;
            Portal(g);
        }

        async void Steps()
        {
            Material[] stone = Blocks(1f);
            Material dark = Dark(), lamp = Shine(t => t.Accent * 1.15f), robe = Solid(t => t.Rock * 0.5f, 0.1f);

            // Both walls are stairs: broad flights that go up away from you, a parapet, a wall, and the next flight above it.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                int side = s;
                Sweep("Terraces", Half, 22, z =>
                {
                    float w = 1.2f * Mathf.Sin(Round(z) + side);
                    var p = new List<Vector2> { new Vector2(12f * side, -58f), new Vector2(16.5f * side, -30f) };
                    float x = 16.5f, y = -30f;
                    for (int f = 0; f < 4; f++)
                    {
                        for (int k = 0; k < 6; k++) { y += 1.15f; p.Add(new Vector2((x + w * f * 0.3f) * side, y)); x += 1.15f; p.Add(new Vector2((x + w * f * 0.3f) * side, y)); }
                        x += 2.4f; p.Add(new Vector2((x + w * f * 0.3f) * side, y));
                        y += 11f; p.Add(new Vector2((x + 1.2f + w * f * 0.3f) * side, y));
                    }
                    p.Add(new Vector2(90f * side, y + 6f));
                    return p.ToArray();
                }, stone, (r, e) => e < 2 ? 0 : e >= 58 ? 1 : (e - 2) % 14 == 13 ? 1 : (e - 2) % 14 == 12 ? 2 : (e - 2) % 2 == 0 ? 1 : 3, side, false);
            }

            // Buttresses between the flights, with a shrine lamp in each, so the walls have ribs.
            var rib = new Mesh[2][];
            for (int k = 0; k < 2; k++)
            {
                await Slices.Breath;
                var s = Sculpts(4);
                Vector3[] at = { new Vector3(25.5f, -16f, 0f), new Vector3(36f, 2f, 0f), new Vector3(46f, 20f, 0f) };
                for (int i = 0; i < 3; i++)
                {
                    Ashlar(s[i % 2], at[i] + new Vector3(0f, -4f, 0f), new Vector3(5.6f, 17f, 6f), Quaternion.identity, i + k * 5);
                    Ashlar(s[1], at[i] + new Vector3(0f, 5.6f, 0f), new Vector3(7.4f, 2f, 7.8f), Quaternion.identity, i + k * 7);
                    s[2].Box(at[i] + new Vector3(-2.6f, -0.4f, 0f), new Vector3(0.7f, 6.5f, 2.6f));
                    s[3].Lump(at[i] + new Vector3(-3.2f, -1.2f, 0f), new Vector3(0.45f, 0.75f, 0.45f), Quaternion.identity, 0f, 6, 4);
                    if (k == 0) Robed(s[0], s[2], at[i] + new Vector3(0f, 6.5f, 0f), Quaternion.Euler(0f, 50f, 0f), 11f, 16, 6, i, 0.6f);
                    else s[1].Tube(new[] { at[i] + new Vector3(0f, 6f, 0f), at[i] + new Vector3(0f, 9f, 0f), at[i] + new Vector3(0f, 16f, 0f) }, new[] { 2.6f, 1.7f, 0f }, 4);
                }
                rib[k] = Cast("buttress", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) for (int s = 0; s < 2; s++) Set("Buttress", s == 0 ? rib[i % 2] : Mirrored(rib[i % 2]), new[] { stone[2], stone[3], dark, lamp }, (i + 0.5f * s) * Span / 9f);

            // The pilgrims: bent backs, a lamp to each, in files up every flight.
            var crowd = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var s = Sculpts(2);
                for (int f = 0; f < 3; f++)
                    for (int i = 0; i < 9; i++)
                    {
                        if (Hash(i + f * 10, k + 300) < 0.2f) continue;
                        int step = 1 + (i + f + k) % 5;
                        // The flights stand 9.3 out and 17.9 up from one to the next.
                        Vector3 foot = new Vector3(16.5f + f * 9.3f + step * 1.15f + 0.55f, -30f + f * 17.9f + (step + 1) * 1.15f, (i - 4f) * 1.9f + 0.8f * Hash(i, k + 301));
                        float tall = 1.9f + 0.4f * Hash(i, f + 302);
                        s[0].Tube(new[] { foot, foot + new Vector3(0.05f, tall * 0.6f, 0f), foot + new Vector3(-0.05f, tall * 0.85f, 0.12f), foot + new Vector3(-0.1f, tall, 0.25f) }, new[] { 0.55f, 0.4f, 0.27f, 0f }, 6);
                        s[1].Lump(foot + new Vector3(-0.55f, tall * 0.62f, 0.2f), new Vector3(0.17f, 0.24f, 0.17f), Quaternion.identity, 0f, 5, 3);
                    }
                crowd[k] = Cast("pilgrims", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) for (int s = 0; s < 2; s++) Set("Pilgrims", s == 0 ? crowd[i % 3] : Mirrored(crowd[(i + 1) % 3]), new[] { robe, lamp }, (i + 0.5f * s) * Span / 10f);

            // Stairs that cross from wall to wall over the lane and under it, on arches.
            for (int kind = 0; kind < 2; kind++)
            {
                await Slices.Breath;
                var s = Sculpts(4);
                float high = kind == 0 ? 20.5f : -24f, rise = kind == 0 ? 0.32f : -0.28f;
                for (int i = 0; i < 30; i++)
                {
                    float x = (i - 14.5f) * 2f, y = high + rise * x, arch = Mathf.Max(0.8f, 0.0085f * x * x * (kind == 0 ? 0.6f : 1.4f));
                    s[i % 2].Box(new Vector3(x, y + (kind == 0 ? 0.9f : -arch * 0.5f), 0f), new Vector3(2.04f, 1.6f + (kind == 0 ? 0f : arch), 6f));
                    for (int k = -1; k <= 1; k += 2)
                    {
                        s[1].Box(new Vector3(x, y + (kind == 0 ? 2.4f : 1.5f), 2.7f * k), new Vector3(2.04f, 1.5f, 0.5f));
                        if (i % 5 == 2) { s[0].Box(new Vector3(x, y + (kind == 0 ? 3.6f : 2.8f), 2.7f * k), new Vector3(0.7f, 1.6f, 0.7f)); s[3].Lump(new Vector3(x, y + (kind == 0 ? 4.8f : 4f), 2.7f * k), new Vector3(0.3f, 0.45f, 0.3f), Quaternion.identity, 0f, 6, 4); }
                    }
                }
                Mesh[] made = Cast("crossing", false, s);
                for (int i = 0; i < 3; i++) Set("Crossing", i % 2 == 0 ? made : Mirrored(made), new[] { stone[2], stone[1], dark, lamp }, (i + 0.25f + 0.45f * kind) * Span / 3f);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * (21f + 8f * (i % 3)), -20f + 17f * (i % 3), (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(24f, 9f), 0.13f, t => t.Accent, 0.8f); }
        }

        /// <summary>The head of the stair: one straight flight up a mountain of steps to a notch with the light coming through it.</summary>
        Transform Head()
        {
            Transform n = Node("Stairhead", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.9f, 0.55f, 0.5f);
            var s = new Sculpt();
            for (int i = 0; i < 16; i++)
            {
                float y = -36f + 4.6f * i, half = 104f - 5.6f * i;
                for (int k = -1; k <= 1; k += 2) s.Box(new Vector3((half * 0.5f + 7f) * k, y, 6f + i * 2.4f), new Vector3(half - 6f + 5f * Hash(i, k + 310), 4.8f, 40f));
                for (int j = 0; j < 4; j++) s.Box(new Vector3(0f, y - 1.7f + 1.15f * j, 4f + (i + j * 0.25f) * 2.4f), new Vector3(16f - 0.4f * i, 1.2f, 40f));
            }
            for (int k = -1; k <= 1; k += 2) Robed(s, s, new Vector3(18f * k, 36f, 36f), Quaternion.Euler(0f, 10f * k, 0f), 34f, 20, 7, k + 2, 0.6f);
            Relief(n, s.Done("stairhead"), tone, new Vector3(-0.35f, 0.75f, -0.45f).normalized);
            var lamps = new Sculpt();
            for (int i = 0; i < 90; i++) { int f = i % 16; float x = i % 5 == 0 ? (Hash(i, 311) - 0.5f) * 12f : (i % 2 * 2 - 1) * (10f + (84f - 5f * f) * Hash(i, 312)); lamps.Lump(new Vector3(x, -33f + 4.6f * f, -15.5f + f * 2.4f), Vector3.one * (0.3f + 0.25f * Hash(i, 313)), Quaternion.identity, 0f, 5, 3); }
            Part(n, "Lamps", lamps.Done("lamps"), Distant(t => t.Accent * 1.05f), Vector3.zero, Vector3.zero, Vector3.one);
            Veil veil = Before(n);
            veil.Glow(new Vector3(0f, 48f, 60f), new Vector3(62f, 78f, 1f), t => Color.Lerp(t.Accent, Color.white, 0.3f) * 0.75f);
            return n;
        }

        // ---------------------------------------------------------------- the Unfinished

        /// <summary>The sill of the quarry: a doorway sawn through a bench of stone, its lintel split.</summary>
        async void Sill()
        {
            Material[] stone = Blocks(1f);
            Transform g = Hole("Sill", new[] { stone[0], stone[2] }, (a, u) => { float c = Mathf.Abs(Mathf.Cos(a)), d = Mathf.Abs(Mathf.Sin(a)); return Mathf.Min(18.6f, 15f / Mathf.Max(0.72f, Mathf.Max(c, d))); }, a => 84f, -9f, 9f, 0.6f, (a, r, f) => f == 0 ? 0 : 1, false);
            var s = Sculpts(3);
            for (int i = 0; i < 44; i++)
            {
                await Slices.Breath;
                // Blocks half drawn out of the face, as the saws left them.
                float x = -48f + 96f * Hash(i, 320), y = -36f + 78f * Hash(i, 321);
                if (Mathf.Sqrt(x * x + y * y) < 27f) continue;
                Ashlar(s[i % 2], new Vector3(x, y, -10.5f - 1.6f * Hash(i, 322)), new Vector3(7f, 5f, 6f) * (0.7f + 0.6f * Hash(i, 323)), Quaternion.identity, i);
            }
            Staging(s[2], new Vector3(-26f, -30f, -17f), new Vector3(-26f, -30f, -17f) + new Vector3(-21f, 0f, 0f), 56f, 4f, 6);
            On(g, stone[1], s[0]);
            On(g, stone[3], s[1]);
            On(g, Solid(t => t.Rock * 0.3f, 0.05f, Surface.Plate, 5f), s[2]);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>Staging before a face from a to b: standards, ledgers, boards on some of the lifts, and a brace or two.</summary>
        static void Staging(Sculpt s, Vector3 a, Vector3 b, float high, float deep, int lifts)
        {
            Vector3 along = b - a, over = Vector3.Cross(along.normalized, Vector3.up) * deep;
            const int bays = 4;
            for (int d = 0; d < 2; d++)
            {
                for (int i = 0; i <= bays; i++) { Vector3 p = a + along * (i / (float)bays) + over * d; s.Beam(p, p + Vector3.up * (high * (0.86f + 0.2f * Hash(i, d + 330))), 0.38f); }
                for (int l = 1; l <= lifts; l++) { Vector3 up = Vector3.up * (high * 0.84f * l / lifts); s.Beam(a + over * d + up - along * 0.03f, b + over * d + up + along * 0.03f, 0.3f); }
            }
            for (int l = 1; l <= lifts; l++)
            {
                Vector3 up = Vector3.up * (high * 0.84f * l / lifts), down = Vector3.up * (high * 0.84f * (l - 1) / lifts);
                for (int i = 0; i <= bays; i++) { Vector3 p = a + along * (i / (float)bays) + up; s.Beam(p, p + over, 0.24f); }
                int at = (l * 3) % bays;
                s.Beam(a + along * (at / (float)bays) + down, a + along * ((at + 1f) / bays) + up, 0.24f);
                if (l % 2 == 1) s.Box((a + b) * 0.5f + over * 0.5f + up + Vector3.up * 0.3f, new Vector3(along.magnitude * 0.96f, 0.22f, deep * 0.8f), Quaternion.LookRotation(over.normalized, Vector3.up));
            }
        }

        async void Quarry()
        {
            Material[] stone = Blocks(1f);
            Material dark = Dark(), iron = Solid(t => t.Rock * 0.3f, 0.05f, Surface.Plate, 5f), sawn = Grained(Grain.Kind.Stone, t => t.Rock * 1.12f, 0.14f, 21f, 0.08f, 0.5f);

            // Benches cut square down into the hill, dust lying on every one, and the floor of the pit a long way below.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                int side = s;
                Sweep("Benches", Half, 20, z =>
                {
                    int cell = (int)Mathf.Repeat(z / (Half / 5f) + (side > 0 ? 0f : 2f), 5f);
                    float a = new[] { 0f, 6f, 2f, 9f, 4f }[cell], b = new[] { 5f, 0f, 8f, 3f, 7f }[cell];
                    float[] x = { 18f + a * 0.5f, 25f + b, 38f + a, 52f + b, 60f + b };
                    var p = new List<Vector2> { new Vector2(0f, -36f), new Vector2(x[0] * side, -36f) };
                    for (int i = 0; i < 4; i++) { float y = -36f + 17f * (i + 1); p.Add(new Vector2((x[i] + 0.5f) * side, y - 1.1f)); p.Add(new Vector2((x[i] + 1.4f) * side, y)); p.Add(new Vector2(x[i + 1] * side, y + 0.3f)); }
                    p.Add(new Vector2(105f * side, 40f));
                    return p.ToArray();
                }, new[] { stone[0], stone[1], stone[2], sawn }, (r, e) => e == 0 ? 0 : (e - 1) % 3 == 0 ? (e / 3 + r / 4) % 2 == 0 ? 3 : 2 : 1, side, false);
            }

            // Giants at three stages of being made: a block with a hood begun, one free to the waist, one all but done and cracked across.
            var made = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var s = Sculpts(4);
                Vector3 foot = new Vector3(38f, -52f + 4f * k, 0f);
                Quaternion face = Quaternion.Euler(0f, 36f, 0f);
                float high = 62f, block = new[] { 0.64f, 0.44f, 0.1f }[k] * high;
                Robed(s[0], s[1], foot, face, high, 40, 11, k + 9, 0.7f);
                // What is still block: courses of it, stepping up toward the back.
                for (int i = 0; i < 5; i++)
                {
                    float y = block * (i + 0.5f) / 5f;
                    Ashlar(s[2], foot + face * new Vector3(0.7f * Mathf.Sin(i * 2f + k), y, 1.5f + i * 0.4f), new Vector3(24f - i, block / 5f + 0.05f, 25f - 1.6f * i), face, i + k * 6);
                }
                if (k < 2) Ashlar(s[2], foot + face * new Vector3(0f, high * 0.42f, 10.5f), new Vector3(25f, high * 0.86f, 11f), face, k + 40);
                Vector3 left = foot + face * new Vector3(-12f, 0f, -14.5f), right = foot + face * new Vector3(12f, 0f, -14.5f);
                if (k > 0) Staging(s[3], right, left, high * 0.8f, 3.5f, 8);
                // A derrick on the bench above, its chain down to a block that never got where it was going.
                Vector3 mast = new Vector3(39f, 6f, 12f), jib = new Vector3(21f, 25f, 6f);
                Lattice(s[3], mast, mast + Vector3.up * 24f, 2f, 2f, 0.32f, 8);
                Lattice(s[3], mast + Vector3.up * 2f, jib, 1.6f, 1.6f, 0.28f, 9);
                Cable(s[3], mast + Vector3.up * 24f, jib, 0.6f, 0.2f, 5);
                s[3].Beam(mast + Vector3.up * 24f, mast + new Vector3(15f, 2f, 5f), 0.22f);
                float hang = 8f - 9f * k;
                if (k != 1) { Chain(s[3], jib, new Vector3(jib.x, hang + 3f, jib.z), 0f, 0.8f); Ashlar(s[2], new Vector3(jib.x + 0.5f, hang, jib.z), new Vector3(5f, 3.4f, 3.8f), Quaternion.Euler(3f, 24f, 5f), k + 60); }
                made[k] = Cast("unfinished", false, s);
            }
            Material[] of = { stone[2], dark, sawn, iron };
            await Slices.Breath;
            for (int i = 0; i < 4; i++) for (int s = 0; s < 2; s++) Set("Unfinished", s == 0 ? made[i % 3] : Mirrored(made[(i + 2) % 3]), of, (i + 0.2f + 0.5f * s) * Span / 4f);

            // Spoil and cut stone in the bottom.
            var yard = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var s = Sculpts(2);
                for (int i = 0; i < 14; i++) Ashlar(s[i % 2], new Vector3((Hash(i, k + 340) - 0.5f) * 40f, -34.6f + (i % 4 == 0 ? 2.9f : 0f), (Hash(i, k + 341) - 0.5f) * 24f), new Vector3(6f, 3f, 4f) * (0.7f + 0.5f * Hash(i, k + 342)), Quaternion.Euler(0f, i % 3 * 90f + 14f * Hash(i, 343), 0f), i + k * 20);
                yard[k] = Cast("yard", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Set("Yard", yard[i % 3], new[] { stone[1], sawn }, (i + 0.5f) * Span / 8f);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float side = i % 2 * 2f - 1f; Card(false, i, new Vector3(side * (14f + 24f * Hash(i, 350)), -27f + 9f * Hash(i, 351), (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 20f * Hash(i, 352)), new Vector2(46f, 16f), 0.4f, t => Color.Lerp(t.Fog, t.Rock, 0.35f), 0.3f); }
            Flecks(Solid(t => t.Accent * 0.6f, 0.4f), 10, 10, 0.07f, 14.6f, 30f, -1.4f);
        }

        /// <summary>The block the Colossus was cut from: a mountain sawn off flat, one hood just begun in the face of it.</summary>
        Transform Block()
        {
            Transform n = Node("Block", Vector3.zero);
            var s = new Sculpt();
            for (int i = 0; i < 7; i++)
                for (int j = 0; j < 11; j++)
                {
                    float x = (j - 5f) * 19f, y = -40f + 15f * i, top = 34f - 0.0042f * x * x * (1f + 0.4f * Hash(j, 360)) + 14f * Hash(j, 361);
                    if (y > top || (Mathf.Abs(j - 5) < 2 && i > 1)) continue;
                    s.Box(new Vector3(x + (i % 2) * 5f, y, 22f + 10f * Hash(i * 3, j + 362) + Mathf.Abs(x) * -0.08f), new Vector3(19.4f, 15.2f, 44f));
                }
            s.Box(new Vector3(0f, 8f, 40f), new Vector3(66f, 92f, 30f));
            Material[] tone = Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.3f), 0.6f, 0.4f);
            Relief(n, s.Done("block"), tone, new Vector3(-0.5f, 0.6f, -0.5f).normalized);
            Sculpt cloth = new Sculpt(), dark = new Sculpt();
            Robed(cloth, dark, new Vector3(0f, -62f, 20f), Quaternion.identity, 118f, 40, 11, 3, 0.7f);
            Mesh m = cloth.Done("begun");
            Smooth(0.5f, m);
            Relief(n, m, tone, new Vector3(-0.5f, 0.6f, -0.5f).normalized);
            Part(n, "Hood", dark.Done("hood"), tone[0], Vector3.zero, Vector3.zero, Vector3.one);
            Before(n).Glow(new Vector3(0f, 40f, 60f), new Vector3(200f, 90f, 1f), t => t.Fog * 0.45f);
            return n;
        }
    }
}
