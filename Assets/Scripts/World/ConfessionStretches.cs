using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 59, Confession: where the Called keep their sound. The Listeners, a hall of iron with horns hung down it on chains and the
    /// people on their terraces, a lamp to each. In at the mouth of a horn to the Valve Rooms, where it is made loud: racks of glass
    /// valves glowing, and the reels going round that have played it all these years. And between baffles to the Deaf Hall, lined with
    /// wedges that give nothing back, great horns let into it that everything is said to; slate and dim, for the Shepherd to stand out against. A pulse goes down them all.
    /// </summary>
    public sealed class ConfessionStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<ConfessionStretches>(59);

        static readonly Color Candle = new Color(1f, 0.74f, 0.4f), Heater = new Color(1f, 0.42f, 0.14f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Listeners", Build = Listeners, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.4f, 0.3f, 0.36f); t.Accent = Candle;
                    t.Fog = new Color(0.095f, 0.058f, 0.09f); t.Background = new Color(0.03f, 0.018f, 0.032f);
                    t.FogStart = 28f; t.FogEnd = 154f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Valve Rooms", From = 0.3f, Gate = Mouth, Build = Valves, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.3f, 0.36f, 0.33f); t.Accent = new Color(1f, 0.58f, 0.26f);
                    t.Fog = new Color(0.05f, 0.062f, 0.052f); t.Background = new Color(0.014f, 0.02f, 0.017f);
                    t.FogStart = 26f; t.FogEnd = 148f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Deaf Hall", From = 0.62f, Gate = Baffles, Build = Deaf, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.32f, 0.36f, 0.45f); t.Accent = new Color(1f, 0.86f, 0.64f);
                    t.Fog = new Color(0.062f, 0.078f, 0.115f); t.Background = new Color(0.02f, 0.027f, 0.043f);
                    t.FogStart = 28f; t.FogEnd = 156f;
                },
                Air = new Surrounds.Place()
            }
        };

        // ---------------------------------------------------------------- the pulse

        sealed class Glim { public Item It; public MeshRenderer R; public Color C; public float Gain; }
        readonly List<Glim> glims = new List<Glim>();
        readonly List<(Item It, Transform T, float Late)> chained = new List<(Item, Transform, float)>();
        readonly List<(Transform T, float Rate)> reels = new List<(Transform, float)>();
        static Material wick;

        /// <summary>How hard the sound is at z just now: it comes from ahead every few seconds, sharp at its front.</summary>
        float Pulse(float z) { float at = 210f - Mathf.Repeat(Clock / 4.6f, 1f) * 300f, u = z - at; return u < 0f ? Mathf.Exp(u * 0.35f) : Mathf.Exp(-u * 0.055f); }

        protected override void Stir(float dt)
        {
            foreach (Glim g in glims) if (g.It.T.gameObject.activeSelf) Look.Fade(g.R, g.C * (1f + g.Gain * Pulse(g.It.Pos.z)), Color.black, 0.999f);
            foreach (var c in chained)
            {
                if (!c.It.T.gameObject.activeSelf) continue;
                float p = Pulse(c.It.Pos.z);
                c.T.localRotation = Quaternion.Euler(1.4f * Mathf.Sin(Clock * 0.6f + c.Late) + 1.1f * p * Mathf.Sin(Clock * 31f + c.Late), 0f, 1.2f * Mathf.Sin(Clock * 0.43f + c.Late * 2f) + 0.9f * p * Mathf.Sin(Clock * 27f));
            }
            foreach (var r in reels) r.T.localRotation = Quaternion.Euler(Clock * r.Rate, 0f, 0f);
        }

        void Glimmer(Item it, Mesh m, Color c, float gain)
        {
            if (wick == null) wick = Look.Glow(Color.white, 1f);
            glims.Add(new Glim { It = it, R = Part(it.T, "Lamps", m, wick, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>(), C = c, Gain = gain });
        }

        Material Iron(float how, float tile = 6f, float glow = 0.06f) => Solid(t => t.Rock * how, glow, Surface.Plate, tile);
        Material Metal(Color of, float how) { Material m = Solid(t => Color.Lerp(t.Rock, of, 0.75f) * how, 0.09f); m.SetFloat("_Smoothness", 0.7f); return m; }
        Material Brass(float how) => Metal(new Color(0.72f, 0.46f, 0.2f), how);

        /// <summary>A flaring horn, its throat at c and its mouth len along way, with a rolled lip: outside, and the inside of it.</summary>
        static void Horn(Sculpt brass, Sculpt inside, Vector3 c, Vector3 way, float len, float mouth, int round = 20)
        {
            way = way.normalized;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, way);
            var line = new Vector2[9];
            var deep = new Vector2[7];
            for (int k = 0; k < 9; k++) { float u = k / 8f; line[k] = new Vector2(mouth * (0.13f + 0.87f * Mathf.Pow(u, 2.6f)), len * u); }
            for (int k = 0; k < 7; k++) deep[k] = new Vector2(line[8 - k].x * 0.96f, line[8 - k].y - len * 0.012f);
            brass.Lathe(line, round, c, q).Lathe(new[] { new Vector2(mouth, len), new Vector2(mouth * 1.05f, len * 1.01f), new Vector2(mouth * 1.05f, len * 1.04f), new Vector2(mouth * 0.97f, len * 1.03f) }, round, c, q);
            brass.Tube(new[] { c - way * len * 0.34f, c + way * len * 0.04f }, new[] { mouth * 0.3f, mouth * 0.24f }, 12);
            inside.Lathe(deep, round, c, q);
        }

        // ---------------------------------------------------------------- the Listeners

        async void Listeners()
        {
            Material iron = Iron(0.4f), dark = Iron(0.24f, 9f), black = Solid(t => t.Background * 0.5f, 0.02f), brass = Brass(0.52f), robe = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.17f, 0.22f), 0.6f) * 0.3f, 0.05f), cloth = Solid(t => Color.Lerp(t.Rock, new Color(0.4f, 0.12f, 0.14f), 0.7f) * 0.5f, 0.08f, Surface.Hide, 7f);
            const float bay = Span / 10f;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // A trough of a floor, terraces going up from it in steps, the wall and a lattice roof beyond.
                Sweep("Terraces", Half, 10, z =>
                {
                    var p = new List<Vector2> { new Vector2(0f, -20f), new Vector2(side * 12f, -20f) };
                    for (int k = 0; k < 7; k++) { p.Add(new Vector2(side * (13f + 3.2f * k), -18.4f + 2.6f * k)); p.Add(new Vector2(side * (16.2f + 3.2f * k), -18.4f + 2.6f * k)); }
                    p.Add(new Vector2(side * 36f, 16f)); p.Add(new Vector2(side * 24f, 30f)); p.Add(new Vector2(0f, 37f));
                    return p.ToArray();
                }, new[] { dark, iron }, (r, e) => e > 0 && e < 15 && e % 2 == 0 ? 1 : 0, side, false);
            }
            // The people on them, kneeling, facing the way the sound comes: rows of small bowed shapes and a lamp by each.
            for (int v = 0; v < 3; v++)
            {
                await Slices.Breath;
                Sculpt folk = new Sculpt(), flame = new Sculpt();
                for (int k = 0; k < 7; k++)
                    for (int i = 0; i < 11; i++)
                    {
                        if (Hash(i + k * 11, v + 1500) < 0.26f) continue;
                        var at = new Vector3(14.8f + 3.2f * k + 0.8f * (Hash(i + k * 11, v + 1501) - 0.5f), -18.4f + 2.6f * k, -10f + 2f * i + 0.7f * Hash(i + k * 11, v + 1502));
                        folk.Tube(new[] { at, at + new Vector3(0f, 0.7f, 0.1f), at + new Vector3(-0.1f, 1.25f, 0.4f) }, new[] { 0.52f, 0.42f, 0.2f }, 6).Lump(at + new Vector3(-0.12f, 1.5f, 0.56f), new Vector3(0.2f, 0.24f, 0.22f), Quaternion.identity, 0f, 6, 4);
                        flame.Lump(at + new Vector3(-0.75f, 0.3f, 0.5f), new Vector3(0.09f, 0.17f, 0.09f), Quaternion.identity, 0f, 5, 3);
                    }
                Mesh[] made = Cast("Listeners", false, folk, flame);
                for (int i = v; i < 20; i += 3) { Item it = Set("Listeners", new[] { made[0] }, new[] { robe }, (i / 2 + 0.5f) * bay, 0f, i % 2 == 0); Glimmer(it, made[1], Candle * 1.1f, -0.6f); }
            }
            // Iron piers, and trusses over from one to the other.
            Sculpt[] p2 = Sculpts(2);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                Lattice(p2[0], new Vector3(e * 31f, -22f, 0f), new Vector3(e * 31f, 21f, 0f), 2.6f, 2.6f, 0.44f, 9);
                Lattice(p2[0], new Vector3(e * 31f, 20f, 0f), new Vector3(e * 15f, 28f, 0f), 2.2f, 2.2f, 0.36f, 5);
                Lattice(p2[0], new Vector3(e * 15f, 28f, 0f), new Vector3(0f, 31f, 0f), 2.2f, 2.2f, 0.36f, 4);
                p2[1].Tube(new[] { new Vector3(e * 26f, 23.6f, -bay * 0.5f), new Vector3(e * 26f, 22.6f, 0f), new Vector3(e * 26f, 23.6f, bay * 0.5f) }, new[] { 0.3f, 0.3f, 0.3f }, 6);
            }
            Mesh[] piers = Cast("Iron Piers", false, p2);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Set("Iron Piers", piers, new[] { iron, black }, i * bay);
            // Horns in clusters, on chains, turned down at the people and at you.
            for (int v = 0; v < 2; v++)
            {
                await Slices.Breath;
                Sculpt h = new Sculpt(), n = new Sculpt(), c = new Sculpt();
                for (int k = 0; k < 4 + v; k++)
                {
                    float a = k * Tunnel.TwoPi / (4 + v) + 0.3f;
                    Horn(h, n, new Vector3(Mathf.Cos(a) * 1.2f, -8f, Mathf.Sin(a) * 1.2f), new Vector3(Mathf.Cos(a), -0.7f, Mathf.Sin(a) - 0.3f), 4.4f, 2f - 0.2f * v);
                }
                c.Lathe(new[] { new Vector2(0f, -9.4f), new Vector2(1.5f, -8.8f), new Vector2(1.7f, -7.2f), new Vector2(0.9f, -6.2f), new Vector2(0f, -6f) }, 12, Vector3.zero, Quaternion.identity);
                Chain(c, new Vector3(0f, 6f, 0f), new Vector3(0f, -6f, 0f), 0f, 0.42f);
                c.Tube(new[] { new Vector3(0f, 6f, 0.3f), new Vector3(0.7f, 0f, 0.3f), new Vector3(0.3f, -6.4f, 0.2f) }, new[] { 0.13f, 0.13f, 0.13f }, 5);
                Mesh hm = h.Done("hung horns"), nm = n.Done("horn throats"), cm = c.Done("horn chain");
                Smooth(0.4f, hm, nm);
                for (int i = 0; i < 8; i++)
                {
                    int id = i * 2 + v;
                    float side = (i + v) % 2 * 2f - 1f;
                    Transform t = Node("Hung Horns", Vector3.zero), j = Joint(t, new Vector3(side * (22f + 4f * Hash(id, 1510)), 20f + 2f * Hash(id, 1511), 0f));
                    Part(j, "Horns", hm, brass, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(j, "Throats", nm, black, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(j, "Chain", cm, iron, Vector3.zero, Vector3.zero, Vector3.one);
                    chained.Add((Stand(t, 0f, 0f, Back + (id + 0.5f) * Span / 16f), j, id));
                }
            }
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Long Banner", Vector3.zero);
                Mesh hang = Modelling.Sheet("banner", 6, 12, (a, b) => new Vector3(side * 32.6f - side * 0.5f * Mathf.Sin(b * 0.6f), 18f - 1.35f * b - (b == 12 ? 1.6f * (1f - Mathf.Abs(a / 3f - 1f)) : 0f), (a / 3f - 1f) * 2.4f + 0.2f * Mathf.Sin(b * 0.8f)), Vector3.left * side);
                Part(t, "Banner", hang, cloth, Vector3.zero, Vector3.zero, Vector3.one);
                Stand(t, 0f, 0f, Back + (i / 2 + (i % 2 == 0 ? 0.25f : 0.75f)) * Span / 5f);
            }
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 26f, -8f, (i + 0.5f) * Span / 14f), new Vector3(0f, 0f, (i % 2 * 2f - 1f) * 38f), new Vector2(24f, 12f), 0.1f, t => t.Accent, 0.25f);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (4f + 18f * Hash(i, 1514)), 22f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(24f, 7f), 0.26f, t => Color.Lerp(t.Fog, t.Rock, 0.3f), 0.3f);
        }

        // ---------------------------------------------------------------- in at a horn's mouth

        Material framing, drab, brassy, hollow;

        async void Mouth()
        {
            Transform g = Hole("Horn Mouth", new[] { brassy, framing }, (a, u) => 14.6f + 9f * Mathf.Pow(Mathf.Clamp01(1f - u), 2.4f), a => 72f, -16f, 12f, 0.05f, (a, r, face) => face == 0 ? 0 : 1);
            Sculpt[] s = Sculpts(3);
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            s[0].Lathe(new[] { new Vector2(23.4f, -17.2f), new Vector2(24.4f, -18.2f), new Vector2(26f, -17.8f), new Vector2(26.4f, -16.2f), new Vector2(25f, -15.4f) }, 52, Vector3.zero, q);
            await Slices.Breath;
            foreach (float z in new[] { 0f, 6f, 12.6f }) s[0].Lathe(new[] { new Vector2(17f, z - 0.7f), new Vector2(14.5f, z - 0.4f), new Vector2(14.5f, z + 0.4f), new Vector2(17f, z + 0.7f) }, 52, Vector3.zero, q);
            await Slices.Breath;
            for (int k = 0; k < 16; k++) { float a = k * Tunnel.TwoPi / 16f; s[1].Beam(Around(a, 26f, -16.4f), Around(a, 60f, -14f), 1.2f); s[2].Lump(Around(a + 0.2f, 30f, -16.8f), new Vector3(1f, 1f, 0.6f), Quaternion.identity, 0f, 10, 5); s[1].Beam(Around(a, 18f, 12.6f), Around(a, 60f, 12.6f), 0.9f); }
            await Slices.Breath;
            foreach (float r in new[] { 32f, 44f }) for (int k = 0; k < 32; k++) { float a = k * Tunnel.TwoPi / 32f; s[1].Beam(Around(a, r, -15.8f), Around(a + Tunnel.TwoPi / 32f, r, -15.8f), 0.9f); }
            On(g, brassy, s[0], true);
            On(g, drab, s[1]);
            On(g, brassy, s[2], true);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Valve Rooms

        /// <summary>A valve of glass standing at c: base, plates and grids up inside it, and the envelope drawn by the light on its ribs.</summary>
        static void Valve(Sculpt metal, Sculpt glass, Sculpt hot, Vector3 c, float size)
        {
            metal.Lathe(new[] { new Vector2(0f, 0f), new Vector2(size * 0.62f, 0f), new Vector2(size * 0.66f, size * 0.2f), new Vector2(size * 0.6f, size * 0.8f), new Vector2(size * 0.5f, size * 0.86f), new Vector2(0f, size * 0.86f) }, 14, c, Quaternion.identity);
            foreach (float y in new[] { 1.2f, 2.9f }) metal.Lathe(new[] { new Vector2(0f, size * y), new Vector2(size * 0.42f, size * y), new Vector2(size * 0.42f, size * (y + 0.08f)), new Vector2(0f, size * (y + 0.08f)) }, 12, c, Quaternion.identity);
            for (int e = -1; e <= 1; e += 2) metal.Box(c + new Vector3(e * size * 0.27f, size * 2.05f, 0f), new Vector3(size * 0.05f, size * 1.6f, size * 0.42f));
            for (int k = 0; k < 9; k++) hot.Beam(c + new Vector3((k % 2 - 0.5f) * size * 0.24f, size * (1.35f + 0.16f * k), 0f), c + new Vector3((k % 2 - 0.5f) * -size * 0.24f, size * (1.35f + 0.16f * (k + 1)), 0f), size * 0.05f);
            float W(float y) => size * 0.56f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Max(0f, (y - 2.5f) / 1.35f), 2f))) * Mathf.Lerp(0.86f, 1f, Mathf.Clamp01((y - 0.86f) * 2f));
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3f + 0.35f;
                for (int i = 0; i < 9; i++) { float y0 = 0.86f + 0.332f * i, y1 = y0 + 0.332f; glass.Beam(c + new Vector3(Mathf.Cos(a) * W(y0), size * y0, Mathf.Sin(a) * W(y0)), c + new Vector3(Mathf.Cos(a) * W(y1), size * y1, Mathf.Sin(a) * W(y1)), size * 0.028f); }
            }
            foreach (float y in new[] { 0.9f, 2.5f, 3.4f }) for (int k = 0; k < 14; k++) { float a = k * Tunnel.TwoPi / 14f, b = a + Tunnel.TwoPi / 14f; glass.Beam(c + new Vector3(Mathf.Cos(a) * W(y), size * y, Mathf.Sin(a) * W(y)), c + new Vector3(Mathf.Cos(b) * W(y), size * y, Mathf.Sin(b) * W(y)), size * 0.024f); }
            glass.Lump(c + new Vector3(0f, size * 3.88f, 0f), Vector3.one * size * 0.07f, Quaternion.identity, 0f, 6, 4);
        }

        async void Valves()
        {
            framing = Iron(0.26f, 9f); drab = Iron(0.46f); brassy = Brass(0.5f);
            hollow = Solid(t => t.Background * 0.55f, 0.02f);
            Material edge = Shine(t => Color.Lerp(t.Fog, new Color(0.62f, 0.82f, 0.78f), 0.5f)), tape = Solid(t => new Color(0.17f, 0.085f, 0.05f), 0.1f), wiring = Solid(t => new Color(0.1f, 0.09f, 0.085f), 0.03f);
            tape.SetFloat("_Smoothness", 0.85f);
            const float bay = Span / 10f;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Sweep("Machine Hall", Half, 10, z => new[] { new Vector2(0f, -23f), new Vector2(side * 9f, -23f), new Vector2(side * 9.6f, -21f), new Vector2(side * 28f, -21f), new Vector2(side * 31f, -19f), new Vector2(side * 31f, 20f), new Vector2(side * 25f, 27f), new Vector2(side * 10f, 28f), new Vector2(0f, 28f) }, new[] { framing, drab }, (r, e) => e == 1 ? 1 : 0, side, false);
            }
            // Racks: three shelves of valves, the wiring at their backs, knobs under each.
            for (int v = 0; v < 3; v++)
            {
                await Slices.Breath;
                Sculpt metal = new Sculpt(), glass = new Sculpt(), hot = new Sculpt(), black = new Sculpt(), rack = new Sculpt(), wire = new Sculpt();
                for (int e = -1; e <= 1; e += 2) rack.Box(new Vector3(26.4f, -1f, e * 9.6f), new Vector3(7f, 42f, 0.8f));
                black.Box(new Vector3(29.6f, -1f, 0f), new Vector3(0.4f, 41f, 18.6f));
                float[] shelf = { -19f, -7.4f, 5f };
                for (int k = 0; k < 3; k++)
                {
                    float size = k == 0 ? 2.3f : k == 1 ? 1.9f : 1.6f;
                    rack.Box(new Vector3(26.4f, shelf[k] - 0.9f, 0f), new Vector3(7.2f, 1.8f, 18.4f)).Box(new Vector3(22.7f, shelf[k] - 1.6f, 0f), new Vector3(0.4f, 2.6f, 18.6f));
                    int many = k == 0 ? 4 : k == 1 ? 5 : 6;
                    for (int i = 0; i < many; i++)
                    {
                        float z = ((i + 0.5f) / many - 0.5f) * 17.6f;
                        if (Hash(i + k * 7, v + 1530) > 0.12f) Valve(metal, glass, hot, new Vector3(25.2f + 1.4f * (i % 2), shelf[k], z), size);
                        metal.Lathe(new[] { new Vector2(0f, 0.5f), new Vector2(0.4f, 0.5f), new Vector2(0.46f, 0f) }, 10, new Vector3(22.5f, shelf[k] - 1.6f, z), Quaternion.Euler(0f, 0f, 90f));
                    }
                    wire.Tube(new[] { new Vector3(28.6f, shelf[k] + 6.5f, -9.4f), new Vector3(28f, shelf[k] + 5.2f, -3f), new Vector3(28.6f, shelf[k] + 6.2f, 3f), new Vector3(28f, shelf[k] + 5.6f, 9.4f) }, new[] { 0.34f, 0.34f, 0.34f, 0.34f }, 7);
                }
                Mesh[] made = Cast("Valve Rack", false, rack, metal, glass, black, wire, hot);
                Mesh[] still = { made[0], made[1], made[2], made[3], made[4] };
                for (int i = v; i < 20; i += 3)
                {
                    if (i % 4 == 3) continue;
                    Item it = Set("Valve Rack", still, new[] { drab, brassy, edge, hollow, wiring }, (i / 2 + 0.5f) * bay, 0f, i % 2 == 0);
                    Glimmer(it, made[5], Heater * 1.1f, 0.9f);
                    Card(true, i, new Vector3((i % 2 == 0 ? -1f : 1f) * 24f, -4f, (i / 2 + 0.5f) * bay), Vector3.zero, new Vector2(14f, 32f), 0.08f, t => Heater, 0.4f);
                }
            }
            // In the bays between, the reels, taller than a man, and the tape running from one to the other.
            Quaternion aside = Quaternion.Euler(0f, 0f, 90f);
            Sculpt spool = new Sculpt(), wound = new Sculpt(), deck = new Sculpt(), run = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                for (int k = 0; k < 3; k++) for (int i = -3; i <= 3; i++) { float a = k * 2.0944f + i * 0.12f; spool.Beam(new Vector3(e * 0.7f, 0f, 0f), new Vector3(e * 0.7f, Mathf.Sin(a) * 5.4f, Mathf.Cos(a) * 5.4f), 0.5f); }
                spool.Lathe(new[] { new Vector2(5.2f, -0.12f), new Vector2(5.8f, -0.12f), new Vector2(5.8f, 0.12f), new Vector2(5.2f, 0.12f) }, 36, new Vector3(e * 0.7f, 0f, 0f), aside);
                deck.Lathe(new[] { new Vector2(0f, 1.4f), new Vector2(0.9f, 1.4f), new Vector2(0.9f, 0f) }, 14, new Vector3(28.4f, -14f, e * 3.4f), aside);
            }
            spool.Lathe(new[] { new Vector2(0f, -1.1f), new Vector2(1.1f, -1.1f), new Vector2(1.1f, 1.1f), new Vector2(0f, 1.1f) }, 16, Vector3.zero, aside);
            wound.Lathe(new[] { new Vector2(1f, -0.5f), new Vector2(4.4f, -0.5f), new Vector2(4.4f, 0.5f), new Vector2(1f, 0.5f) }, 32, Vector3.zero, aside);
            deck.Box(new Vector3(29.6f, -1f, 0f), new Vector3(1f, 42f, 19f)).Box(new Vector3(28f, -14f, 0f), new Vector3(2.4f, 2f, 3.2f));
            Vector3[] path = { new Vector3(27f, 9f, -5f), new Vector3(27f, -13f, -9f), new Vector3(27f, -15f, -3.4f), new Vector3(27f, -15f, 3.4f), new Vector3(27f, -13f, 9f), new Vector3(27f, -4f, 5f) };
            await Slices.Breath;
            for (int k = 0; k + 1 < path.Length; k++) run.Sheet(path[k] + Vector3.right * 0.45f, path[k] + Vector3.left * 0.45f, path[k + 1] + Vector3.left * 0.45f, path[k + 1] + Vector3.right * 0.45f);
            await Slices.Breath;
            Mesh sm = spool.Done("spool"), wm = wound.Done("wound tape");
            Mesh[] decks = Cast("Reels", false, deck, run);
            for (int i = 3; i < 20; i += 4)
            {
                await Slices.Breath;
                // Every fourth is on the same hand, so they change over half way down.
                bool about = i % 8 == 3;
                Item it = Set("Reels", decks, new[] { drab, tape }, (i / 2 + 0.5f) * bay, 0f, about);
                for (int k = 0; k < 2; k++)
                {
                    Transform j = Joint(it.T, new Vector3((about ? -1f : 1f) * 27f, k == 0 ? 9f : -4f, (k == 0 ? -1.4f : 1.4f) * (about ? -1f : 1f)));
                    Part(j, "Spool", sm, brassy, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(j, "Tape", wm, tape, Vector3.zero, Vector3.zero, new Vector3(1f, 1f - 0.25f * k, 1f - 0.25f * k));
                    reels.Add((j, 34f + 14f * k));
                }
            }
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                Transform t = Node("Cable Loom", Vector3.zero);
                int id = i;
                Put(t, "Loom", wiring, s => { for (int k = 0; k < 5; k++) Cable(s, new Vector3(-30f, 23f - 0.6f * k, 0.8f * k), new Vector3(30f, 22f - 0.6f * k + 2f * Hash(id, 1540), 0.8f * k - 3f * Hash(k, id + 1541)), 1.2f + 0.8f * k * Hash(k, id + 1542), 0.3f); });
                Put(t, "Bridge", drab, s => Lattice(s, new Vector3(-31f, 25.4f, 0f), new Vector3(31f, 25.4f, 0f), 1.6f, 1.6f, 0.26f, 14));
                Stand(t, 0f, 0f, Back + i * bay);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (3f + 16f * Hash(i, 1544)), -19.6f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(17f, 3.4f), 0.3f, t => Color.Lerp(t.Fog, t.Accent, 0.12f), 0.3f);
        }

        // ---------------------------------------------------------------- between the baffles

        Material felt, feltPale, feltDark, railing;

        async void Baffles()
        {
            Transform g = Hole("Baffles", new[] { feltDark }, (a, u) => 17f, a => 72f, -14f, 14f, 0.1f, (a, r, face) => 0, false);
            Sculpt[] s = Sculpts(3);
            for (int k = 0; k < 5; k++)
            {
                await Slices.Breath;
                // Quilted leaves standing one past another, each ring turned a little on the last.
                float z = -14f + 7f * k;
                for (int i = 0; i < 9; i++)
                {
                    float a = (i + 0.35f * k) * Tunnel.TwoPi / 9f;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    s[k % 2].Lump(Around(a, 20.4f, z), new Vector3(5f, 6.9f, 1.3f), q * Quaternion.Euler(0f, 16f, 0f), 0f, 16, 9);
                    s[2].Box(Around(a, 27.5f, z), new Vector3(6f, 0.6f, 0.6f), q);
                }
            }
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 44; i++) Wedge(s[i % 2], Around(i * 2.399f, 28f + 24f * Mathf.Sqrt(Hash(i, e + 1550)), e * 14f), Quaternion.LookRotation(new Vector3(0f, 0f, e)) * Quaternion.Euler(0f, 0f, i % 2 * 90f), 5f, 4f);
            On(g, felt, s[0]);
            On(g, feltPale, s[1]);
            On(g, railing, s[2]);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>Three soft wedges side by side, their edges out along +z of q: what stops a room from answering.</summary>
        static void Wedge(Sculpt s, Vector3 c, Quaternion q, float size, float deep)
        {
            float h = size * 0.5f;
            Vector3 P(float x, float y, float z) => c + q * new Vector3(x, y, z);
            for (int k = -1; k <= 1; k++)
            {
                float x0 = (k - 0.5f) * size / 3f, x1 = (k + 0.5f) * size / 3f, xm = (x0 + x1) * 0.5f;
                s.Face(P(x0, -h, 0f), P(x0, h, 0f), P(xm, h, deep), P(xm, -h, deep), q * new Vector3(-1f, 0f, 0.3f)).Face(P(x1, -h, 0f), P(x1, h, 0f), P(xm, h, deep), P(xm, -h, deep), q * new Vector3(1f, 0f, 0.3f));
                s.Face(P(x0, h, 0f), P(x1, h, 0f), P(xm, h, deep), P(xm, h, deep), q * Vector3.up).Face(P(x0, -h, 0f), P(x1, -h, 0f), P(xm, -h, deep), P(xm, -h, deep), q * Vector3.down);
            }
        }

        // ---------------------------------------------------------------- the Deaf Hall

        async void Deaf()
        {
            felt = Solid(t => t.Rock * 0.4f, 0.07f, Surface.Hide, 6f); feltPale = Solid(t => t.Rock * 0.5f, 0.07f, Surface.Hide, 6f); feltDark = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Hide, 9f);
            railing = Iron(0.3f, 5f);
            const float bay = Span / 10f;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Sweep("Deaf Hall", Half, 10, z => new[] { new Vector2(0f, -30f), new Vector2(side * 22f, -28f), new Vector2(side * 34f, -14f), new Vector2(side * 36f, 6f), new Vector2(side * 28f, 24f), new Vector2(side * 12f, 32f), new Vector2(0f, 33f) }, new[] { feltDark }, (r, e) => 0, side, false);
            }
            // The lining: wedges by the hundred, a block upright and the next lying down.
            Vector2[] wall = { new Vector2(8f, -29.2f), new Vector2(17f, -28.4f), new Vector2(25.4f, -24f), new Vector2(31f, -17.4f), new Vector2(34.4f, -9f), new Vector2(35.4f, 0.4f), new Vector2(33.4f, 10.4f), new Vector2(29.6f, 19.4f), new Vector2(21.6f, 27f), new Vector2(12f, 31f), new Vector2(3f, 32.4f) };
            Sculpt[] w = Sculpts(2);
            await Slices.Breath;
            for (int k = 0; k < wall.Length; k++)
                for (int i = 0; i < 3; i++)
                {
                    Vector2 c = wall[k], inward = (new Vector2(0f, 1f) - c).normalized;
                    Wedge(w[(k * 2 + i) % 5 == 0 ? 1 : 0], new Vector3(c.x, c.y, (i - 1) * bay / 3f), Quaternion.LookRotation(new Vector3(inward.x, inward.y, 0f), Vector3.forward) * Quaternion.Euler(0f, 0f, (k + i) % 2 * 90f), 7f, 4.6f);
                }
            Mesh[] lining = Cast("Wedges", false, w);
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Set("Wedges", lining, new[] { felt, feltPale }, (i / 2 + 0.5f) * bay, 0f, i % 2 == 0);
            // The great horns, let into the lining on one hand and the other: bell inside bell, going back into the dark.
            Material bell = Metal(new Color(0.42f, 0.44f, 0.5f), 0.5f), hollows = Solid(t => t.Rock * 0.13f, 0.04f);
            Sculpt great = new Sculpt(), throat = new Sculpt();
            var toward = new Vector3(-1f, -0.05f, -0.62f);
            Horn(great, throat, new Vector3(36f, 4f, 5f), toward, 14f, 9.4f, 40);
            Horn(great, throat, new Vector3(37.4f, 4f, 6f), toward, 9f, 4.6f, 32);
            Mesh[] horn = Cast("Great Horn", false, great, throat);
            await Slices.Breath;
            Smooth(0.35f, horn);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Set("Great Horn", horn, new[] { bell, hollows }, (i + 0.5f) * Span / 5f, 0f, false);
            Sculpt great2 = new Sculpt(), throat2 = new Sculpt();
            var across = new Vector3(1f, -0.05f, -0.62f);
            Horn(great2, throat2, new Vector3(-36f, 6f, 5f), across, 14f, 9.4f, 40);
            Horn(great2, throat2, new Vector3(-37.4f, 6f, 6f), across, 9f, 4.6f, 32);
            Mesh[] other = Cast("Great Horn", false, great2, throat2);
            await Slices.Breath;
            Smooth(0.35f, other);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Set("Great Horn", other, new[] { bell, hollows }, i * Span / 5f, 0f, false);
            // A walk of wire hung through it either side, and lamps left along it, very few now.
            for (int v = 0; v < 2; v++)
            {
                await Slices.Breath;
                Sculpt walk = new Sculpt(), lamp = new Sculpt();
                float y = v == 0 ? -17f : -15f;
                for (int e = 0; e < 2; e++) walk.Beam(new Vector3(20f + 3f * e, y, -bay * 0.5f), new Vector3(20f + 3f * e, y, bay * 0.5f), 0.2f).Beam(new Vector3(20f + 3f * e, y + 2.6f, -bay * 0.5f), new Vector3(20f + 3f * e, y + 2.6f, bay * 0.5f), 0.12f).Beam(new Vector3(20f + 3f * e, y + 2.6f, 0f), new Vector3(24f + 3f * e, 27f, 0f), 0.12f);
                for (int k = 0; k < 11; k++) { float z = (k / 11f - 0.5f) * bay; walk.Beam(new Vector3(20f, y, z), new Vector3(23f, y, z), 0.16f); if (k % 2 == 0) for (int e = 0; e < 2; e++) walk.Beam(new Vector3(20f + 3f * e, y, z), new Vector3(20f + 3f * e, y + 2.6f, z), 0.12f); }
                for (int k = 0; k < 3; k++) lamp.Lump(new Vector3(20.5f, y + 0.5f, -8f + 7f * k + 2f * Hash(k, v + 1556)), new Vector3(0.15f, 0.3f, 0.15f), Quaternion.identity, 0f, 6, 4);
                Mesh[] made = Cast("Hung Walk", false, walk, lamp);
                for (int i = 0; i < 10; i++) { Item it = Set("Hung Walk", new[] { made[0] }, new[] { railing }, (i + 0.5f) * bay, 0f, v == 0); if (i % 2 == v) Glimmer(it, made[1], Candle, -0.5f); }
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 23f, -15f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(14f, 12f), 0.09f, t => Candle, 0.2f);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (3f + 20f * Hash(i, 1558)), -24f, (i + 0.5f) * Span / 14f), Vector3.zero, new Vector2(20f, 5f), 0.34f, t => Color.Lerp(t.Fog, t.Rock, 0.3f), 0.3f);
        }
    }
}
