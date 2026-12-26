using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 94, Eleven Years of Calls (RSG-T273): where one woman's voice ended up. The Line, every call a ring, hung nose to tail on
    /// stays round the way in, bundles of other years curving off beside it into a dish that never stopped listening; through a ring
    /// that broke to the Dead Air, where the ones that went out have come down, dunes of ash with hoops standing in them like the
    /// ribs of wrecks; and through the last of the lit ones, one inside another, to the First Morning, still pools on steps of clear
    /// amber going down to a sunrise, and the mast she called from.
    /// The stage's own calls are red bands with a break in them, 12 out at the most with their voices on; the rings here are pale,
    /// thin, unbroken and never nearer than 22. The last district is light, for the Backlash's dark shell.
    /// </summary>
    public sealed class YearsOfCalls : CityPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<YearsOfCalls>(94);

        static readonly Color Voice = new Color(0.5f, 1f, 0.93f), Morning = new Color(1f, 0.82f, 0.5f), Ember = new Color(1f, 0.56f, 0.24f);
        const int Year = 40;            // rings to a length of the rail
        readonly List<Transform> calls = new List<Transform>();

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Line", Build = Line, Mark = Listener, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.33f, 0.3f, 0.4f); t.Accent = Voice;
                    t.Fog = new Color(0.07f, 0.075f, 0.15f); t.Background = new Color(0.02f, 0.018f, 0.045f);
                    t.FogStart = 34f; t.FogEnd = 170f;
                },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.2f, Size = 38f, Tint = 0.3f }
            },
            new District
            {
                Name = "The Dead Air", From = 0.32f, Gate = BrokenCall, Build = DeadAir, Mark = Heap, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.32f, 0.31f); t.Accent = Ember;
                    t.Fog = new Color(0.155f, 0.125f, 0.13f); t.Background = new Color(0.06f, 0.047f, 0.058f);
                    t.FogStart = 28f; t.FogEnd = 152f;
                },
                Air = new Surrounds.Place { Banks = 40, Thick = 0.32f, Size = 34f, Pale = 0.1f, From = 180f, To = 360f }
            },
            new District
            {
                Name = "The First Morning", From = 0.62f, Gate = Threshold, Build = Pools, Mark = CallingMast, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.78f, 0.56f, 0.36f); t.Accent = Morning;
                    t.Fog = new Color(0.56f, 0.4f, 0.31f); t.Background = new Color(0.42f, 0.3f, 0.32f);
                    t.FogStart = 38f; t.FogEnd = 190f;
                },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.22f, Size = 38f, Pale = 0.35f, Tint = 0.3f, From = 190f, To = 350f }
            }
        };

        protected override void Moving(float dt)
        {
            // Each call still sounds, as a breath in and out of its ring.
            for (int i = 0; i < calls.Count; i++) { float s = 1f + 0.016f * Mathf.Sin(Clock * 2.1f - i * 0.7f); calls[i].localScale = new Vector3(s, s, 1f); }
        }

        /// <summary>One call as it is kept: a thin ring 1 across the half, her voice standing out all round it.</summary>
        static Mesh Ring(int seed) => MeshKit.Keep("kept call" + seed, () => new Sculpt().With(s =>
        {
            const int n = 60;
            Vector3 P(int i, float r, float z) => Around(i % n * Tunnel.TwoPi / n, r, z);
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / n; var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                s.Face(P(i, 0.992f, -0.012f), P(i + 1, 0.992f, -0.012f), P(i + 1, 1.008f, -0.004f), P(i, 1.008f, -0.004f), new Vector3(0f, 0f, -1f)).Face(P(i, 0.992f, -0.012f), P(i + 1, 0.992f, -0.012f), P(i + 1, 0.992f, 0.012f), P(i, 0.992f, 0.012f), o * -1f).Face(P(i, 1.008f, -0.004f), P(i + 1, 1.008f, -0.004f), P(i + 1, 0.992f, 0.012f), P(i, 0.992f, 0.012f), o + Vector3.forward);
                float loud = Mathf.Abs(Mathf.Sin(i * 0.41f + seed) * Mathf.Sin(i * 0.17f + seed * 1.9f)) * (0.6f + 0.4f * Hash(i, seed + 620));
                if (loud < 0.12f) continue;
                Vector3 t = new Vector3(-o.y, o.x, 0f) * 0.011f;
                s.Face(o * 1.006f - t, o * 1.006f + t, o * (1.02f + 0.15f * loud), o * (1.02f + 0.15f * loud), Vector3.back);
            }
        }).Done("kept call"));

        /// <summary>A ring gone out: a hoop of something like glass and ash, 1 across the half, chipped, part of it missing or none.</summary>
        static Mesh Dead(int seed) => MeshKit.Keep("dead call" + seed, () =>
        {
            const int n = 40, sides = 6;
            int gone = seed % 3 == 0 ? 0 : 5 + seed * 3 % 8;
            var s = new Sculpt();
            Vector3 P(int i, int k) { float a = i * Tunnel.TwoPi / n, b = k % sides * Tunnel.TwoPi / sides + a * (seed % 2), w = 0.045f * (0.8f + 0.5f * Hash(i % n, seed + 630)); return Around(a, 1f + w * Mathf.Cos(b), w * 1.3f * Mathf.Sin(b)); }
            for (int i = gone; i < n; i++)
            {
                for (int k = 0; k < sides; k++) { Vector3 c = Around((i + 0.5f) * Tunnel.TwoPi / n, 1f, 0f); s.Face(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), (P(i, k) + P(i + 1, k + 1)) * 0.5f - c); }
                if (Hash(i, seed + 631) > 0.55f) { float a = i * Tunnel.TwoPi / n, l = 0.05f + 0.13f * Hash(i, seed + 632); s.Tube(new[] { Around(a, 1.02f, 0f), Around(a + 0.02f, 1.03f + l, 0f) }, new[] { 0.016f, 0f }, 4); }
            }
            if (gone > 0) for (int e = 0; e < 2; e++) { int i = e == 0 ? gone : n; s.Face(P(i, 0), P(i, 1), P(i, 2), P(i, 3), Around(i * Tunnel.TwoPi / n + (e == 0 ? -1.57f : 1.57f), 1f, 0f)).Face(P(i, 3), P(i, 4), P(i, 5), P(i, 0), Around(i * Tunnel.TwoPi / n + (e == 0 ? -1.57f : 1.57f), 1f, 0f)); }
            return s.Done("dead call");
        });

        // ---------------------------------------------------------------- the Line

        async void Line()
        {
            Material rib = Felt(t => Color.Lerp(t.Rock, new Color(0.34f, 0.24f, 0.16f), 0.4f), 0.1f, 7f), iron = Iron(0.42f), wire = Solid(t => t.Rock * 0.45f, 0.08f), lamp = Shine(t => Ember * 1.5f), resin = Solid(t => new Color(0.46f, 0.25f, 0.1f), 0.24f);
            // Each its own morning: most of them clear, some warm, a few nearly gone.
            Material[] light = { Shine(t => Voice * 0.6f), Shine(t => Color.Lerp(Voice, Morning, 0.55f) * 0.6f), Shine(t => new Color(0.4f, 0.62f, 1f) * 0.58f), Shine(t => Color.Lerp(t.Fog, Voice, 0.36f)) };
            for (int i = 0; i < Year; i++)
            {
                await Slices.Breath;
                Transform n = Node("Kept Call", Vector3.zero), r = Joint(n, Vector3.zero);
                float size = 24.4f + 1.5f * Mathf.Sin(i * Tunnel.TwoPi / Year * 3f) + 0.8f * Hash(i, 633);
                Part(r, "Ring", Ring(i % 7), light[i % 9 == 4 ? 1 : i % 7 == 5 ? 2 : i % 5 == 3 ? 3 : 0], Vector3.zero, new Vector3(0f, 0f, 43f * i), new Vector3(size, size, 12f));
                calls.Add(r);
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / Year)));
            }
            // What they are hung from: great ribs like a keel's, three to a side, and stays down to every ring between.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform n = Node("Rib", Vector3.zero);
                var bone = new Sculpt(); var pin = new Sculpt(); var eye = new Sculpt();
                for (int e = -1; e <= 1; e += 2)
                {
                    bone.Tube(new[] { new Vector3(0f, 44f, 0f), new Vector3(e * 15f, 41.4f, 0f), new Vector3(e * 30f, 32f, 0f), new Vector3(e * 40f, 16f, 0f), new Vector3(e * 42.6f, -2f, 0f), new Vector3(e * 38f, -20f, 0f), new Vector3(e * 28f, -34f, 0f), new Vector3(e * 22f, -48f, 0f) }, new[] { 2.8f, 2.6f, 2.5f, 2.3f, 2.1f, 1.9f, 1.4f, 0.4f }, 9, 1.6f);
                    for (int k = 0; k < 7; k++) { float a = (-34f + k * 19f) * Mathf.Deg2Rad; Vector3 q = new Vector3(e * Mathf.Cos(a) * 41f, 2f + Mathf.Sin(a) * 40f, 0f); pin.Rod(q, q * 0.9f, 0.5f, 7).Lathe(new[] { new Vector2(0f, -0.4f), new Vector2(0.9f, -0.3f), new Vector2(0.9f, 0.3f), new Vector2(0f, 0.4f) }, 10, q * 0.89f, Quaternion.LookRotation(Vector3.forward, q.normalized)); if (k % 2 == 0) eye.Lump(q * 0.875f, Vector3.one * 0.5f, Quaternion.identity, 0f, 7, 5); }
                }
                Mesh m = bone.Done("line rib"); Smooth(0.2f, m);
                Part(n, "Rib", m, rib, Vector3.zero, Vector3.zero, Vector3.one); Part(n, "Pins", pin.Done("line pins"), iron, Vector3.zero, Vector3.zero, Vector3.one); Part(n, "Eyes", eye.Done("line eyes"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
                Put(n, "Stays", wire, k => { for (int e = -1; e <= 1; e += 2) for (int c = 0; c < 7; c++) { float a = (-34f + c * 19f) * Mathf.Deg2Rad; var q = new Vector3(e * Mathf.Cos(a) * 36.4f, (2f + Mathf.Sin(a) * 40f) * 0.89f, 0f); Vector3 o = ((Vector3)(Vector2)q).normalized; for (int z = 0; z < 5; z++) k.Beam(q, o * 26.6f + new Vector3(0f, 0f, (z - 2f) * 6.6f), 0.09f); Cable(k, q, q + new Vector3(0f, 0f, Span / 6f), 2.4f, 0.16f, 6); } });
                Aim(Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 6f)));
            }
            // Other years: tubes of finer rings, running along beside this one at every height.
            for (int c = 0; c < 6; c++)
            {
                await Slices.Breath;
                float s = c % 2 * 2f - 1f, x = s * (58f + 13f * (c / 2) + 5f * Hash(c, 634)), y = new[] { 26f, 8f, -16f, -30f, 38f, -4f }[c], r = 7f + 4f * Hash(c, 635); int id = c;
                Transform n = Node("Other Year", Vector3.zero);
                const float period = Span * 0.25f;
                Put(n, "Rings", light[c % 3 == 2 ? 1 : c % 2 == 0 ? 3 : 2], k => { for (int j = 0; j < 11; j++) { float u = j / 11f * Tunnel.TwoPi; k.Hoop(new Vector3(x + 2.4f * Mathf.Sin(u + id), y + 2f * Mathf.Cos(u + id), j * period / 11f), Vector3.right, Vector3.up, r * (0.85f + 0.15f * Mathf.Sin(u * 2f)), 0.13f, 20, 3); } });
                Put(n, "Core", resin, k => { for (int j = 0; j < 6; j++) { Vector3 A(int q) { float u = q / 6f * Tunnel.TwoPi; return new Vector3(x + 2.4f * Mathf.Sin(u + id), y + 2f * Mathf.Cos(u + id), q * period / 6f); } k.Beam(A(j), A(j + 1), 0.7f); } });
                Strew(n, period);
            }
        }

        /// <summary>The dish at the end of the Line, the calls going into its horn one after another.</summary>
        Transform Listener()
        {
            Transform end = Node("The Listener", Vector3.zero);
            Material[] tone = Far(t => new Color(0.45f, 0.6f, 0.78f)), frame = Far(t => new Color(0.42f, 0.32f, 0.36f));
            Material core = Distant(t => new Color(0.86f, 1f, 0.97f) * 1.4f), warm = Distant(t => Ember * 1.2f);
            Material[] rings = { Distant(t => Color.Lerp(t.Fog, Voice, 0.45f)), Distant(t => Color.Lerp(t.Fog, Voice, 0.7f)), Distant(t => Voice * 1.05f) };
            var sun = new Vector3(-0.45f, 0.6f, -0.65f);
            var s = new Sculpt(); const int n = 48;
            // Panels between radial girders; a few of them have dropped out.
            Vector3 D(int i, float r) => new Vector3(Mathf.Cos(i * Tunnel.TwoPi / n) * r, Mathf.Sin(i * Tunnel.TwoPi / n) * r, 26f - 22f * (r * r) / (50f * 50f));
            for (int i = 0; i < n; i++) for (int k = 0; k < 6; k++)
                {
                    if (k > 2 && Hash(i * 6 + k, 636) > 0.93f) continue;
                    float a = 9f + k * 6.9f, b = a + 6.7f; Vector3 m = (D(i, a) + D(i + 1, b)) * 0.5f;
                    s.Face(D(i, a), D(i + 1, a), D(i + 1, b), D(i, b), new Vector3(-m.x * 0.02f, -m.y * 0.02f, -1f));
                }
            Relief(end, s.Done("listener"), tone, sun, 0.05f);
            var g = new Sculpt();
            for (int i = 0; i < 16; i++) { for (int k = 0; k < 5; k++) { Vector3 P(float r) { Vector3 p = D(i * 3, r); return p + Vector3.back * 0.9f; } g.Beam(P(9f + k * 8.2f), P(9f + (k + 1f) * 8.2f), 0.9f); } }
            for (int i = 0; i < n; i++) g.Beam(D(i, 50.6f), D(i + 1, 50.6f), 2.2f);
            // Three legs hold the horn over the middle.
            for (int i = 0; i < 3; i++) { float a = Mathf.PI * (0.5f + i * 2f / 3f); g.Beam(new Vector3(Mathf.Cos(a) * 47f, Mathf.Sin(a) * 47f, 6f), new Vector3(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, -16f), 1.8f).Beam(new Vector3(Mathf.Cos(a + 0.12f) * 47f, Mathf.Sin(a + 0.12f) * 47f, 6f), new Vector3(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, -16f), 0.8f); }
            g.Hoop(new Vector3(0f, 0f, -16f), Vector3.right, Vector3.up, 11.6f, 1.5f, 32, 6).Hoop(new Vector3(0f, 0f, -12f), Vector3.right, Vector3.up, 9.6f, 1f, 32, 6);
            // Its mounting, a fork on a drum far below.
            for (int e = -1; e <= 1; e += 2) g.Beam(new Vector3(e * 54f, 0f, 24f), new Vector3(e * 36f, -58f, 24f), 5f);
            Relief(end, g.Done("listener frame"), frame, sun, 0.05f);
            for (int l = 0; l < 7; l++) { float r = 10.4f - l * 1.35f; Put(end, "Calls Going In", rings[Mathf.Min(2, l / 2)], k => k.Hoop(new Vector3(0f, 0f, -14f + l * 3.4f), Vector3.right, Vector3.up, r, 0.42f, 36, 4)); }
            Put(end, "Core", core, k => k.Lump(new Vector3(0f, 0f, 14f), new Vector3(2.4f, 2.4f, 1f), Quaternion.identity, 0f, 16, 9));
            Put(end, "Lamps", warm, k => { for (int i = 0; i < 24; i++) k.Lump(D(i * 2, 50.6f) + Vector3.back * 1.7f, Vector3.one * 0.55f, Quaternion.identity, 0f, 6, 4); });
            Veil air = Before(end);
            air.Glow(new Vector3(0f, 0f, 34f), new Vector3(170f, 170f, 1f), t => new Color(0.3f, 0.5f, 0.85f) * 0.3f);
            air.Glow(new Vector3(0f, 0f, -20f), new Vector3(46f, 46f, 1f), t => Voice * 0.42f);
            return end;
        }

        // ---------------------------------------------------------------- the ring that broke

        /// <summary>One call as big as a gate, gone out and cracked through, others fused into it all round.</summary>
        async void BrokenCall()
        {
            Transform g = Node("The Broken Call", Vector3.zero);
            Material ash = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.28f, 0.33f), 0.5f), 0.1f, Surface.Rock, 9f), glass = Felt(t => new Color(0.4f, 0.3f, 0.27f), 0.13f, 6f), dark = Solid(t => t.Rock * 0.5f, 0.08f, Surface.Rock, 8f), hot = Shine(t => Ember * 1.5f);
            const int n = 72;
            // The hoop: a heavy ring of slabs, cracks between them still hot.
            await Slices.Breath;
            Part(g, "Hoop", new Sculpt().With(s =>
            {
                for (int i = 0; i < 18; i++)
                {
                    float a = i * Tunnel.TwoPi / 18f + 0.02f, w = Tunnel.TwoPi / 18f - 0.05f - 0.04f * Hash(i, 640), lift = 0.8f * Hash(i, 641), z = 1.6f * (Hash(i, 642) - 0.5f);
                    var line = new[] { new Vector2(17.2f, -2f), new Vector2(18.4f, -4.2f), new Vector2(23f, -4.6f), new Vector2(25.4f, -2.4f), new Vector2(25.4f, 5f), new Vector2(22f, 8f), new Vector2(17.6f, 6f) };
                    for (int c = 0; c < 4; c++) for (int k = 0; k < 7; k++)
                        {
                            float b = a + w * c / 4f, d = a + w * (c + 1f) / 4f, m = (b + d) * 0.5f; Vector2 p = line[k], q = line[(k + 1) % 7], mid = new Vector2(21.3f, 1f), o = (p + q) * 0.5f - mid; var off = new Vector3(0f, 0f, z);
                            s.Face(Around(b, p.x + lift, p.y) + off, Around(d, p.x + lift, p.y) + off, Around(d, q.x + lift, q.y) + off, Around(b, q.x + lift, q.y) + off, new Vector3(Mathf.Cos(m) * o.x, Mathf.Sin(m) * o.x, o.y));
                        }
                    for (int e = 0; e < 2; e++) { float b = a + w * e; Vector3 Q(int k) => Around(b, line[k].x + lift, line[k].y + z); var o = new Vector3(-Mathf.Sin(b), Mathf.Cos(b), 0f) * (e * 2f - 1f); s.Face(Q(0), Q(1), Q(2), Q(3), o).Face(Q(3), Q(4), Q(5), Q(0), o).Face(Q(5), Q(6), Q(0), Q(0), o); }
                    // Her voice, turned to stone.
                    if (i % 2 == 0) s.Tube(new[] { Around(a + w * 0.5f, 24.6f + lift, 0f), Around(a + w * 0.5f + 0.02f, 29f + 9f * Hash(i, 643), 0.6f) }, new[] { 1.5f, 0.1f }, 6);
                }
            }).Done("broken call"), glass, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Part(g, "Embers", new Sculpt().With(s => s.Hoop(new Vector3(0f, 0f, 1f), Vector3.right, Vector3.up, 22.4f, 0.7f, 60, 6)).Done("broken embers"), hot, Vector3.zero, Vector3.zero, Vector3.one);
            // The wall it is stuck in, slag drawn in folds toward it.
            Vector3 W(int i, int k) { float a = i % n * Tunnel.TwoPi / n, u = k / 9f, r = Mathf.Lerp(24.4f, 94f, u * u * 0.6f + u * 0.4f); return Around(a, r, 2f + 4f * Mathf.Sin(a * 7f + r * 0.12f) * Mathf.Clamp01(u * 4f) + 3f * Mathf.Sin(a * 17f + k) * Mathf.Clamp01(u * 3f) - 3f * u); }
            await Slices.Breath;
            Part(g, "Slag", new Sculpt().With(s => { for (int i = 0; i < n; i++) for (int k = 0; k < 9; k++) { s.Face(W(i, k), W(i + 1, k), W(i + 1, k + 1), W(i, k + 1), Vector3.back); Vector3 b = Vector3.forward * 9f; s.Face(W(i, k) + b, W(i + 1, k) + b, W(i + 1, k + 1) + b, W(i, k + 1) + b, Vector3.forward); } }).Done("broken slag"), ash, Vector3.zero, Vector3.zero, Vector3.one);
            // Smaller ones caught in it at all angles.
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float a = i * Tunnel.TwoPi / 12f + 0.3f * Hash(i, 644), r = 41f + 20f * Hash(i, 645), size = 6f + 6f * Hash(i, 646); Part(g, "Caught Call", Dead(i % 6), i % 3 == 0 ? glass : dark, Around(a, r, -1.4f), new Vector3(50f * (Hash(i, 647) - 0.5f), 60f * (Hash(i, 648) - 0.5f), 100f * i), Vector3.one * size); }
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the Dead Air

        async void DeadAir()
        {
            Material ash = Solid(t => t.Rock * 1.02f, 0.09f, Surface.Sand, 11f), dust = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.4f), 0.14f), ember = Shine(t => Ember * 1.2f), wire = Solid(t => t.Rock * 0.4f, 0.07f);
            Material[] hoop = { Felt(t => new Color(0.42f, 0.36f, 0.35f), 0.11f, 5f), Felt(t => new Color(0.25f, 0.23f, 0.27f), 0.1f, 5f), Felt(t => new Color(0.46f, 0.33f, 0.22f), 0.13f, 5f) };
            // Dunes, blown up against whatever stands in them.
            const int rows = 22;
            await Slices.Breath;
            Length[] dune = Loft("Ash Dunes", Span * 0.5f, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows; var o = new Vector2[31];
                for (int i = 0; i < 31; i++)
                {
                    float k = i / 15f - 1f, x = Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 1.35f) * 150f, w = x * 0.075f + 1.3f * Mathf.Sin(u) + 0.5f * Mathf.Sin(u * 2f + x * 0.02f), f = w / Tunnel.TwoPi - Mathf.Floor(w / Tunnel.TwoPi);
                    // Long on the weather side, short on the lee.
                    float crest = f < 0.72f ? f / 0.72f : (1f - f) / 0.28f, far = Mathf.InverseLerp(12f, 60f, Mathf.Abs(x));
                    o[i] = new Vector2(x, -25f + crest * crest * (3f + 13f * far) + 14f * far * far + 1.2f * Mathf.Sin(u * 3f + x * 0.11f) * far);
                }
                return o;
            }, new[] { ash }, (r, e) => 0, 1f);
            await Slices.Breath;
            Smooth(0.1f, Array.ConvertAll(dune, l => l.Mesh));
            // The fallen calls, standing, leaning and flat, big ones out from the lane and small ones by it.
            for (int i = 0; i < 44; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 5f + 15f * Hash(i, 650) * Hash(i, 651), x = s * (22f + size * 0.95f + 32f * Hash(i, 652) * Hash(i, 653)), far = Mathf.InverseLerp(12f, 60f, Mathf.Abs(x)), y = -25f + 12f * far + size * (0.1f + 0.55f * Hash(i, 654));
                Transform n = Node("Fallen Call", Vector3.zero);
                Part(n, "Hoop", Dead(i % 9), hoop[i % 3], new Vector3(x, y, 0f), new Vector3(-20f + 44f * Hash(i, 655), s * (24f + 58f * Hash(i, 656)), 360f * Hash(i, 657)), new Vector3(size, size, size * 0.9f));
                if (i % 4 == 0) Part(n, "Hoop", Dead((i + 4) % 9), hoop[(i + 1) % 3], new Vector3(x + s * size * 0.4f, y - size * 0.24f, size * 0.5f), new Vector3(70f, 30f * i, 0f), Vector3.one * size * 0.8f);
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f * Hash(i, 658)) * Span / 44f));
            }
            // Great ones that came down whole, arching high at the edges of sight; the stays they fell with trail from them.
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, size = 27f + 9f * Hash(i, 659), x = s * (48f + 8f * Hash(i, 660)); int id = i;
                Transform n = Node("Great Call", Vector3.zero);
                Part(n, "Hoop", Dead(i % 3 * 3), hoop[(i + 1) % 3], new Vector3(x, -14f + 6f * Hash(i, 661), 0f), new Vector3(8f * (Hash(i, 662) - 0.5f), s * (52f + 22f * Hash(i, 663)), 90f * i), Vector3.one * size);
                Put(n, "Stays", wire, k => { for (int c = 0; c < 4; c++) { float a = (50f + c * 22f) * Mathf.Deg2Rad; var p = new Vector3(x + Mathf.Cos(a) * size * 0.4f, -12f + Mathf.Sin(a) * size, Mathf.Cos(a) * size * 0.7f); Cable(k, p, new Vector3(x + s * (10f + 6f * c), -14f, p.z + 8f), 3f + 4f * Hash(id * 4 + c, 664), 0.14f, 7); } });
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f));
            }
            // Here and there one hasn't quite gone out.
            await Slices.Breath;
            for (int i = 0; i < 9; i++) { float s = i % 2 * 2f - 1f, x = s * (21f + 9f * Hash(i, 665)), size = 2.4f + 2.6f * Hash(i, 666); Stream("Last of One", Ring(i % 7), ember, new Vector3(x, -22.5f + size * 0.5f, Back + (i + 0.5f) * Span / 9f), new Vector3(12f, s * 34f, 50f * i), new Vector3(size, size, size * 2f)); }
            await Slices.Breath;
            Mesh flake = MeshKit.Keep("ash flake", () => new Sculpt().Sheet(new Vector3(-1f, -0.4f, 0f), new Vector3(0.2f, -0.8f, 0.2f), new Vector3(1f, 0.3f, 0f), new Vector3(-0.3f, 0.7f, -0.2f)).Done("ash flake"));
            await Slices.Breath;
            for (int i = 0; i < 60; i++) { float a = Hash(i, 667) * Tunnel.TwoPi, r = 15.5f + 16f * Hash(i, 668); if (Mathf.Sin(a) * r < -19f) continue; Stream("Flake", flake, dust, Around(a, r, Back + (i + 0.5f) * Span / 60f), new Vector3(180f * Hash(i, 669), 180f * Hash(i, 670), 0f), Vector3.one * (0.12f + 0.2f * Hash(i, 671))); }
        }

        /// <summary>Where most of them came down: a hill of hoops, and one at the top of it still sounding.</summary>
        Transform Heap()
        {
            Transform end = Node("The Heap", Vector3.zero);
            Material[] tone = Far(t => new Color(0.62f, 0.5f, 0.45f)), back = Far(t => new Color(0.36f, 0.29f, 0.33f));
            Material last = Distant(t => new Color(1f, 0.78f, 0.45f) * 1.3f), dim = Distant(t => Ember * 0.75f);
            var sun = new Vector3(-0.2f, 0.85f, -0.45f);
            float Hill(float x) => -34f + 50f * Mathf.Exp(-(x - 2f) * (x - 2f) / 1100f) + 5f * Mathf.Sin(x * 0.12f);
            var hill = new Sculpt();
            for (int l = 0; l < 6; l++) for (int i = 0; i < 40; i++) { Vector3 P(int j, int m) { float x = (j - 20f) * 4.6f; return new Vector3(x, Mathf.Lerp(-44f, Hill(x) - 3f, m / 6f), 16f - 12f * (1f - m / 6f) + 2f * Hash(j, 672 + m)); } hill.Face(P(i, l), P(i + 1, l), P(i + 1, l + 1), P(i, l + 1), new Vector3(0f, 0.3f, -1f)); }
            Relief(end, hill.Done("heap"), back, sun, 0.04f);
            var s = new Sculpt();
            for (int i = 0; i < 74; i++)
            {
                float x = (Hash(i, 680) * 2f - 1f) * 78f, top = Hill(x), y = Mathf.Lerp(-32f, top, Mathf.Sqrt(Hash(i, 681))), r = 4f + 8f * Hash(i, 682), z = 12f - 13f * Mathf.InverseLerp(top, -34f, y);
                Quaternion q = Quaternion.Euler(80f * (Hash(i, 683) - 0.5f), 120f * (Hash(i, 684) - 0.5f), 360f * Hash(i, 685));
                int n = 22, from = i % 3 == 0 ? 0 : 4;
                for (int c = from; c < n; c++) { float a = c * Tunnel.TwoPi / n, b = (c + 1f) * Tunnel.TwoPi / n; s.Beam(new Vector3(x, y, z) + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f), new Vector3(x, y, z) + q * new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0f), 0.7f + 0.5f * Hash(i, 686)); }
            }
            Relief(end, s.Done("heaped calls"), tone, sun, 0.05f);
            // The last one, on edge at the top.
            var at = new Vector3(2f, 25f, 0f);
            Put(end, "The Last One", last, k => { k.Hoop(at, Vector3.right, Vector3.up, 9f, 0.55f, 44, 6); for (int i = 0; i < 44; i++) { float a = i * Tunnel.TwoPi / 44f, l = 0.4f + 3.4f * Mathf.Abs(Mathf.Sin(i * 0.9f) * Mathf.Sin(i * 0.37f)); k.Tube(new[] { at + Around(a, 9.5f, 0f), at + Around(a, 9.6f + l, 0f) }, new[] { 0.3f, 0.02f }, 4); } });
            Put(end, "Embers", dim, k => { for (int i = 0; i < 46; i++) { float x = (Hash(i, 687) * 2f - 1f) * 66f; k.Lump(new Vector3(x, Mathf.Lerp(-32f, Hill(x) - 2f, Hash(i, 688)), -4f), Vector3.one * (0.25f + 0.35f * Hash(i, 689)), Quaternion.identity, 0f, 5, 3); } });
            Veil air = Before(end);
            air.Glow(at + Vector3.forward * 30f, new Vector3(150f, 130f, 1f), t => new Color(1f, 0.55f, 0.28f) * 0.32f);
            air.Glow(at + Vector3.back * 8f, new Vector3(48f, 48f, 1f), t => new Color(1f, 0.66f, 0.35f) * 0.4f);
            return end;
        }

        // ---------------------------------------------------------------- the threshold

        /// <summary>The last of the lit calls set one inside another in clear amber, like the rings of a tree cut across.</summary>
        async void Threshold()
        {
            Transform g = Node("Threshold", Vector3.zero);
            Material[] amber = { Felt(t => new Color(0.4f, 0.2f, 0.08f), 0.2f, 12f), Solid(t => new Color(0.62f, 0.35f, 0.13f), 0.26f), Solid(t => new Color(0.86f, 0.56f, 0.24f), 0.34f) };
            Material light = Shine(t => new Color(1f, 0.88f, 0.62f) * 1.25f), cool = Shine(t => Color.Lerp(Voice, Color.white, 0.4f) * 0.9f);
            const int n = 80, rings = 11;
            // Each ring steps back from the one inside it, a little out of true with it.
            float R(int k, float a) => k == 0 ? 17.4f : Mathf.Min(96f, 17.4f + 3.4f * k + 0.46f * k * k + (0.25f + 0.24f * k) * Mathf.Sin(a * 3f + k * 0.8f) + 0.14f * k * Mathf.Sin(a * 7f + k));
            float Z(int k) => -5f + 1.5f * k;
            for (int t = 0; t < 3; t++)
            {
                await Slices.Breath;
                int tone = t;
                Part(g, "Amber", new Sculpt().With(s =>
                {
                    for (int k = 0; k < rings; k++)
                    {
                        if ((k == 0 ? 2 : k % 2 == 0 ? 1 : k % 4 == 1 ? 0 : 2) != tone) continue;
                        for (int i = 0; i < n; i++)
                        {
                            float a = i * Tunnel.TwoPi / n, b = (i + 1f) * Tunnel.TwoPi / n, m = (a + b) * 0.5f, oa = k + 1 == rings ? 98f : R(k + 1, a), ob = k + 1 == rings ? 98f : R(k + 1, b);
                            s.Face(Around(a, R(k, a), Z(k)), Around(b, R(k, b), Z(k)), Around(b, ob, Z(k) + 0.5f), Around(a, oa, Z(k) + 0.5f), Vector3.back);
                            // The step down to the next.
                            if (k + 1 < rings) s.Face(Around(a, oa, Z(k) + 0.5f), Around(b, ob, Z(k) + 0.5f), Around(b, ob, Z(k + 1)), Around(a, oa, Z(k + 1)), new Vector3(Mathf.Cos(m), Mathf.Sin(m), 0f));
                            if (k == 0) s.Face(Around(a, 17.4f, -5f), Around(b, 17.4f, -5f), Around(b, 18.4f, 16f), Around(a, 18.4f, 16f), new Vector3(-Mathf.Cos(m), -Mathf.Sin(m), 0f)).Face(Around(a, 18.4f, 16f), Around(b, 18.4f, 16f), Around(b, 98f, 17f), Around(a, 98f, 17f), Vector3.forward);
                        }
                    }
                }).Done("threshold"), amber[t], Vector3.zero, Vector3.zero, Vector3.one);
            }
            await Slices.Breath;
            for (int h = 0; h < 2; h++)
                Part(g, "Calls", new Sculpt().With(s =>
                {
                    for (int k = 1 + h; k < 8; k += 2) for (int i = 0; i < n; i++)
                        {
                            float a = i * Tunnel.TwoPi / n, b = (i + 1f) * Tunnel.TwoPi / n, r = R(k, a) + 1.3f + 0.2f * k, q = R(k, b) + 1.3f + 0.2f * k, loud = Mathf.Abs(Mathf.Sin(i * 0.5f + k) * Mathf.Sin(i * 0.21f + k * 2f));
                            s.Beam(Around(a, r, Z(k) - 0.05f), Around(b, q, Z(k) - 0.05f), 0.34f);
                            if (loud > 0.2f) s.Beam(Around(a, r, Z(k) - 0.05f), Around(a, r + 1.2f * loud, Z(k) + 0.05f), 0.24f);
                        }
                }).Done("threshold calls"), h == 0 ? light : cool, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g, 0f);
        }

        // ---------------------------------------------------------------- the First Morning

        async void Pools()
        {
            Material clear = Felt(t => new Color(0.72f, 0.48f, 0.28f), 0.17f, 8f), under = Felt(t => new Color(0.58f, 0.34f, 0.2f), 0.18f, 8f), rim = Solid(t => new Color(0.84f, 0.66f, 0.45f), 0.2f), water = Solid(t => new Color(0.6f, 0.47f, 0.42f), 0.22f), stem = Solid(t => new Color(0.7f, 0.46f, 0.27f), 0.22f);
            Material thin = Shine(t => new Color(1f, 0.93f, 0.76f) * 0.95f);
            // Steps of basins down both sides, each with its lip, its still water and what ran over it stopped on the way down.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f; int id = i;
                Transform n = Node("Basins", Vector3.zero);
                Sculpt stone = new Sculpt(), lip = new Sculpt(), pool = new Sculpt(), drip = new Sculpt();
                for (int row = 0; row < 5; row++)
                {
                    float x = s * (23f + row * 10.6f + 3f * Hash(id * 5 + row, 690)), y = -23f + row * 5.2f + row * row * 0.9f + 2f * Hash(id * 5 + row, 691), r = 7f + 2.6f * Hash(id * 5 + row, 692) + row * 0.7f, z = 7f * (Hash(id * 5 + row, 693) - 0.5f);
                    const int m = 20; int seed = id * 5 + row;
                    Vector3 E(int j, float w, float h) { float a = j % m * Tunnel.TwoPi / m, o = r * w * (1f + 0.1f * Mathf.Sin(a * 3f + seed) + 0.05f * Mathf.Sin(a * 5f + seed * 2f)); return new Vector3(x + Mathf.Cos(a) * o, y + h, z + Mathf.Sin(a) * o); }
                    for (int j = 0; j < m; j++)
                    {
                        float a = (j + 0.5f) * Tunnel.TwoPi / m; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); bool seen = Mathf.Cos(a) * s < 0.5f;
                        lip.Face(E(j, 1f, 0f), E(j + 1, 1f, 0f), E(j + 1, 0.97f, 0.5f), E(j, 0.97f, 0.5f), o).Face(E(j, 0.97f, 0.5f), E(j + 1, 0.97f, 0.5f), E(j + 1, 0.9f, 0.46f), E(j, 0.9f, 0.46f), Vector3.up).Face(E(j, 0.9f, 0.46f), E(j + 1, 0.9f, 0.46f), E(j + 1, 0.88f, -0.4f), E(j, 0.88f, -0.4f), o * -1f);
                        pool.Face(E(j, 0.92f, 0.12f), E(j + 1, 0.92f, 0.12f), new Vector3(x, y + 0.12f, z), new Vector3(x, y + 0.12f, z), Vector3.up);
                        if (!seen) continue;
                        // Its side, in flutes, narrowing to its foot.
                        stone.Face(E(j, 1f, 0f), E(j + 1, 1f, 0f), E(j + 1, 0.86f + 0.05f * (j % 2), -2.6f), E(j, 0.86f + 0.05f * ((j + 1) % 2), -2.6f), o + Vector3.down * 0.3f).Face(E(j, 0.86f + 0.05f * ((j + 1) % 2), -2.6f), E(j + 1, 0.86f + 0.05f * (j % 2), -2.6f), E(j + 1, 0.7f, -9f - row * 2f), E(j, 0.7f, -9f - row * 2f), o);
                        if (Hash(seed * 20 + j, 694) > 0.45f) { Vector3 p = E(j, 1f, 0.1f); float l = 1.4f + 2.6f * Hash(seed * 20 + j, 695); drip.Tube(new[] { p, p + new Vector3(0f, -l * 0.6f, 0f), p + new Vector3(0f, -l, 0f) }, new[] { 0.42f, 0.24f, 0.03f }, 5); }
                    }
                }
                Part(n, "Stone", stone.Done("basins"), id % 3 == 0 ? under : clear, Vector3.zero, Vector3.zero, Vector3.one); Part(n, "Lips", lip.Done("basin lips"), rim, Vector3.zero, Vector3.zero, Vector3.one);
                Part(n, "Water", pool.Done("basin water"), water, Vector3.zero, Vector3.zero, Vector3.one); Part(n, "Drips", drip.Done("basin drips"), rim, Vector3.zero, Vector3.zero, Vector3.one);
                Stream(n, new Vector3(0f, 0f, Back + (i / 2 + 0.5f * (i % 2) + 0.25f) * Span / 13f));
            }
            // The sheet all of them run down to, under the lane.
            await Slices.Breath;
            Length[] still = Loft("Still Water", Span * 0.5f, 10, r => { var o = new Vector2[15]; for (int i = 0; i < 15; i++) { float x = (i - 7f) * 11f; o[i] = new Vector2(x, -26.4f + 0.3f * Mathf.Sin(r * Tunnel.TwoPi / 10f * 2f + x * 0.14f)); } return o; }, new[] { water }, (r, e) => 0, 1f);
            await Slices.Breath;
            Smooth(-2f, Array.ConvertAll(still, l => l.Mesh));
            // Reeds of amber, fine as wire, heads bent all one way; and a few calls, newly made, going up.
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                float s = i % 2 * 2f - 1f, x = s * (18.5f + 5f * Hash(i, 696)); int id = i;
                Transform n = Node("Reeds", Vector3.zero);
                Put(n, "Reeds", stem, k => { for (int c = 0; c < 6; c++) { float px = x + 2.4f * (Hash(id * 6 + c, 697) - 0.5f), pz = (c - 2.5f) * 1.1f, h = 5f + 7f * Hash(id * 6 + c, 698); if (new Vector2(px - 1.4f, -26.6f + h).magnitude < 17f) h *= 0.6f; k.Tube(new[] { new Vector3(px, -26.6f, pz), new Vector3(px - 0.2f, -26.6f + h * 0.6f, pz), new Vector3(px - 0.7f, -26.6f + h * 0.92f, pz), new Vector3(px - 1.4f, -26.6f + h, pz) }, new[] { 0.12f, 0.1f, 0.07f, 0.04f }, 4); } });
                Stream(n, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 24f));
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float s = i % 2 * 2f - 1f, size = 2f + 3.4f * Hash(i, 699), a = (12f + 60f * Hash(i, 700)) * Mathf.Deg2Rad, r = 26f + 22f * Hash(i, 701); Stream("New Call", Ring(i % 7), thin, new Vector3(s * Mathf.Cos(a) * r, Mathf.Sin(a) * r, Back + (i + 0.5f) * Span / 12f), new Vector3(16f * (Hash(i, 702) - 0.5f), s * 26f, 40f * i), new Vector3(size, size, size * 2f)); }
        }

        /// <summary>Sunrise over the head of the water, and the mast on its island with the first calls going out from it.</summary>
        Transform CallingMast()
        {
            Transform end = Node("The Calling Mast", Vector3.zero);
            Material[] sun = { Distant(t => new Color(1f, 0.74f, 0.44f)), Distant(t => new Color(1f, 0.84f, 0.58f) * 1.1f), Distant(t => new Color(1f, 0.95f, 0.8f) * 1.25f) };
            Material[] rings = { Distant(t => Color.Lerp(t.Fog, new Color(1f, 0.92f, 0.74f), 0.4f)), Distant(t => Color.Lerp(t.Fog, new Color(1f, 0.92f, 0.74f), 0.62f)), Distant(t => new Color(1f, 0.95f, 0.82f)) };
            Material[] tone = Far(t => new Color(0.44f, 0.26f, 0.22f)), hills = Far(t => new Color(0.74f, 0.48f, 0.4f));
            Material sea = Distant(t => Color.Lerp(t.Fog, new Color(1f, 0.8f, 0.56f), 0.4f)), glint = Distant(t => new Color(1f, 0.9f, 0.68f) * 1.1f), window = Distant(t => new Color(1f, 0.95f, 0.8f) * 1.3f);
            var c0 = new Vector3(0f, -12f, 26f);
            for (int l = 0; l < 3; l++) { float r = 26f - l * 5.4f; Vector3 c = c0 + Vector3.back * l * 1.1f; Put(end, "Sun", sun[l], k => k.Tube(new[] { c, c + Vector3.forward * 0.5f }, new[] { r, r }, 56)); }
            var head = new Vector3(0f, 17f, 12f);
            // The calls, going out from her mast across the whole of the sky.
            for (int l = 0; l < 7; l++) { float r = 7f + l * 7.4f + l * l * 0.5f; Put(end, "Calls Going Out", rings[l < 2 ? 2 : l < 4 ? 1 : 0], k => { k.Hoop(head + Vector3.forward * (l * 0.7f), Vector3.right, Vector3.up, r, 0.42f - 0.03f * l, 64, 4); for (int i = 0; i < 64; i++) { float a = i * Tunnel.TwoPi / 64f, v = Mathf.Abs(Mathf.Sin(i * 0.9f + l) * Mathf.Sin(i * 0.37f + l * 2f)) * (2.4f - 0.2f * l); if (v > 0.5f) k.Beam(head + Around(a, r, l * 0.7f), head + Around(a, r + v, l * 0.7f), 0.24f); } }); }
            var ground = new Sculpt();
            for (int l = 0; l < 3; l++) for (int i = 0; i < 40; i++) { Vector3 P(int j) { float x = (j - 20f) * 5.4f, side = Mathf.InverseLerp(22f - l * 4f, 96f, Mathf.Abs(x)); return new Vector3(x, -27f + side * (30f - l * 6f) + 2.4f * Mathf.Sin(x * 0.16f + l * 2f) * Mathf.Clamp01(side * 6f), 22f - l * 5f); } ground.Face(P(i), P(i + 1), P(i + 1) + new Vector3(0f, -4f, -2f), P(i) + new Vector3(0f, -4f, -2f), new Vector3(0f, 1f, -0.6f)).Face(P(i) + new Vector3(0f, -4f, -2f), P(i + 1) + new Vector3(0f, -4f, -2f), P(i + 1) + new Vector3(0f, -44f, -2.6f), P(i) + new Vector3(0f, -44f, -2.6f), new Vector3(0f, 0.1f, -1f)); }
            Relief(end, ground.Done("headlands"), hills, new Vector3(0f, 0.9f, 0.2f), 0.06f);
            Put(end, "Water", sea, k => k.Face(new Vector3(-112f, -26f, 4f), new Vector3(112f, -26f, 4f), new Vector3(112f, -60f, -8f), new Vector3(-112f, -60f, -8f), new Vector3(0f, 0.6f, -1f)));
            Put(end, "Glints", glint, k => { for (int i = 0; i < 34; i++) { float u = i / 34f, w = (1.4f + 7f * Hash(i, 703)) * (1f + u); k.Box(new Vector3((Hash(i, 704) - 0.5f) * (12f + 34f * u), -27f - 26f * u, 3f - 9.6f * u), new Vector3(w, 0.4f + 0.3f * u, 0.3f)); } });
            // The island, the watch house and the mast.
            var s = new Sculpt();
            s.Lathe(new[] { new Vector2(20f, -31f), new Vector2(17f, -27f), new Vector2(11f, -24.6f), new Vector2(6.4f, -22f), new Vector2(5.6f, -20.4f), new Vector2(0f, -20f) }, 18, new Vector3(0f, 0f, 2f), Quaternion.identity);
            for (int e = -1; e <= 1; e += 2)
            {
                s.Beam(new Vector3(e * 5f, -21f, 0f), new Vector3(e * 0.8f, 17f, 0f), 0.9f);
                for (int k = 0; k < 8; k++) { float a = k / 8f, b = (k + 1f) / 8f; s.Beam(new Vector3(e * Mathf.Lerp(5f, 0.8f, a), Mathf.Lerp(-21f, 17f, a), 0.3f * e), new Vector3(-e * Mathf.Lerp(5f, 0.8f, b), Mathf.Lerp(-21f, 17f, b), 0.3f * e), 0.42f); }
                for (int k = 0; k < 2; k++) s.Beam(new Vector3(0f, 12f - k * 9f, 0f), new Vector3(e * (15f - k * 3f), -26f, 1f), 0.2f);
                s.Beam(new Vector3(0f, 14.6f, 0f), new Vector3(e * 5f, 15.6f, 0f), 0.5f).Beam(new Vector3(0f, 11f, 0f), new Vector3(e * 4f, 11.8f, 0f), 0.44f);
            }
            s.Beam(new Vector3(0f, 16f, 0f), new Vector3(0f, 24f, 0f), 0.4f).Box(new Vector3(8.6f, -21.6f, -1f), new Vector3(6f, 3.6f, 4f)).Face(new Vector3(5.2f, -19.8f, -3.2f), new Vector3(12f, -19.8f, -3.2f), new Vector3(11f, -17.4f, -1f), new Vector3(6.2f, -17.4f, -1f), new Vector3(0f, 0.6f, -1f)).Box(new Vector3(10.4f, -17f, -0.6f), new Vector3(0.8f, 2.6f, 0.8f));
            Relief(end, s.Done("calling mast"), tone, new Vector3(0f, 0.5f, 0.6f), 0.05f);
            Put(end, "Her Window", window, k => k.Box(new Vector3(7.6f, -21.4f, -3.2f), new Vector3(1.2f, 1.3f, 0.3f)).Lump(new Vector3(0f, 24.4f, 0f), Vector3.one * 0.7f, Quaternion.identity, 0f, 8, 5));
            Veil air = Before(end);
            air.Glow(c0 + Vector3.forward * 8f, new Vector3(210f, 170f, 1f), t => Morning * 0.4f);
            air.Glow(c0 + Vector3.back * 34f, new Vector3(100f, 80f, 1f), t => Morning * 0.16f);
            return end;
        }
    }
}
