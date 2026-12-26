using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 73, The Governor: what keeps everything else to its speed. The Weights, a tall iron hall of pendulums swinging down both aisles,
    /// a wave of them going by. In by the flange of a steam main to the Throttles, small governors spinning in their galleries. And through a nut as thick as a house to the Round, a screw-cut
    /// barrel in cold steel: two iron masses go about their track, and you go through between them; its middle is dark and empty, for the Governor stands in it.
    /// Everything here keeps time with the way: slow Railscape.SpeedScale and the hall slows, stop it and the hall stops.
    /// </summary>
    public sealed class GovernorStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<GovernorStretches>(73);

        const float Bay = Span / 10f;
        static readonly Color Furnace = new Color(1f, 0.42f, 0.16f), Gaslight = new Color(1f, 0.76f, 0.42f);
        static readonly Color Brassy = new Color(0.74f, 0.5f, 0.2f), Copper = new Color(0.62f, 0.3f, 0.17f), Steel = new Color(0.44f, 0.52f, 0.62f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Weights", Build = Weights, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.38f, 0.27f); t.Accent = Gaslight;
                    t.Fog = new Color(0.125f, 0.09f, 0.052f); t.Background = new Color(0.04f, 0.028f, 0.018f);
                    t.FogStart = 30f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Throttles", From = 0.3f, Gate = Flange, Build = Throttles, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.3f, 0.4f, 0.35f); t.Accent = Furnace;
                    t.Fog = new Color(0.066f, 0.082f, 0.068f); t.Background = new Color(0.02f, 0.027f, 0.023f);
                    t.FogStart = 28f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Round", From = 0.62f, Gate = GreatNut, Build = Barrel, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.31f, 0.37f, 0.46f); t.Accent = new Color(0.62f, 0.78f, 1f);
                    t.Fog = new Color(0.05f, 0.068f, 0.1f); t.Background = new Color(0.015f, 0.021f, 0.034f);
                    t.FogStart = 30f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place()
            }
        };

        // ---------------------------------------------------------------- time

        float beat;
        readonly List<(Transform T, float Late)> bobs = new List<(Transform, float)>();
        readonly List<(Transform T, float Rate)> spins = new List<(Transform, float)>();
        readonly List<(Transform T, float Late)> arms = new List<(Transform, float)>();
        readonly Transform[] mass = new Transform[2], bogie = new Transform[2];

        protected override void Stir(float dt)
        {
            beat += dt * Mathf.Clamp(Rail.SpeedScale, 0f, 2f);
            foreach (var b in bobs) b.T.localRotation = Quaternion.Euler(13f * Mathf.Sin(beat * 1.15f + b.Late), 0f, 0f);
            foreach (var s in spins) s.T.localRotation = Quaternion.Euler(0f, beat * s.Rate, 0f);
            foreach (var a in arms) a.T.localRotation = Quaternion.Euler(0f, 0f, 34f + 21f * Mathf.Sin(beat * 0.8f + a.Late));
            for (int i = 0; i < 2; i++)
            {
                if (mass[i] == null) continue;
                float a = beat * 0.42f + i * Mathf.PI;
                mass[i].localPosition = Around(a, 25f, 0f);
                bogie[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            }
        }

        Material Iron(float how, float tile = 6f) => Solid(t => t.Rock * how, 0.06f, Surface.Plate, tile);
        Material Metal(Color of, float how, float shine) { Material m = Solid(t => Color.Lerp(t.Rock, of, 0.75f) * how, 0.08f); m.SetFloat("_Smoothness", shine); return m; }

        /// <summary>A plain moulded column, foot to head.</summary>
        static void Column(Sculpt s, float x, float z, float foot, float head, float r) => s.Lathe(new[]
        {
            new Vector2(r * 2f, foot), new Vector2(r * 2f, foot + 1.4f), new Vector2(r * 1.45f, foot + 2f), new Vector2(r * 1.45f, foot + 3f), new Vector2(r, foot + 3.8f), new Vector2(r * 0.86f, head - 4f),
            new Vector2(r * 1.2f, head - 3.4f), new Vector2(r * 1.2f, head - 2.8f), new Vector2(r * 0.95f, head - 2.4f), new Vector2(r * 1.9f, head)
        }, 14, new Vector3(x, 0f, z), Quaternion.identity);

        // ---------------------------------------------------------------- the Weights

        async void Weights()
        {
            Material wall = Iron(0.3f, 9f), column = Iron(0.46f, 5f), floor = Iron(0.2f, 12f), brass = Metal(Brassy, 0.5f, 0.72f), dark = Metal(new Color(0.2f, 0.17f, 0.14f), 0.5f, 0.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Sweep("Tall Hall", Half, 10, z => new[] { new Vector2(0f, -25f), new Vector2(side * 21f, -25f), new Vector2(side * 21.6f, -23f), new Vector2(side * 32f, -23f), new Vector2(side * 32f, 26f), new Vector2(side * 24f, 38f), new Vector2(0f, 43f) }, new[] { wall, floor }, (r, e) => e < 3 ? 1 : 0, side, false);
            }
            Sculpt[] f = Sculpts(3);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                Column(f[0], e * 18.6f, 0f, -25f, 27f, 1.2f);
                // Arches from column to column along the aisle, and a rib over.
                Vector3 Arch(float u) => new Vector3(e * 18.6f, 26.4f + 6f * Mathf.Sin(Mathf.PI * u), Bay * (u - 1f));
                for (int k = 0; k < 12; k++) f[0].Beam(Arch(k / 12f), Arch((k + 1) / 12f), 1.1f);
                f[0].Beam(new Vector3(e * 18.6f, 27f, 0f), new Vector3(e * 11f, 37f, 0f), 1.1f).Beam(new Vector3(e * 11f, 37f, 0f), new Vector3(0f, 40.5f, 0f), 1.1f).Beam(new Vector3(e * 18.6f, 27f, 0f), new Vector3(e * 32f, 27f, 0f), 1.3f);
                f[0].Beam(new Vector3(e * 25.4f, 27f, -Bay), new Vector3(e * 25.4f, 27f, 0f), 1.2f).Box(new Vector3(e * 31.4f, 1f, 0f), new Vector3(1.4f, 50f, 2.6f));
                // The scale each one swings past, cut in brass upon the wall, long strokes and short.
                Vector3 Mark(float at, float r) => new Vector3(e * 31.6f, 26f - Mathf.Cos(at * Mathf.Deg2Rad) * r, Mathf.Sin(at * Mathf.Deg2Rad) * r - Bay * 0.5f);
                for (int k = -14; k <= 14; k++)
                {
                    bool major = k % 5 == 0;
                    f[1].Beam(Mark(k * 1.15f, 39.4f), Mark(k * 1.15f, major ? 42f : 40.8f), major ? 0.3f : 0.17f);
                    if (k < 14) f[1].Beam(Mark(k * 1.15f, 39.4f), Mark((k + 1) * 1.15f, 39.4f), 0.16f);
                }
                f[2].Box(new Vector3(e * 25.4f, 26f, -Bay * 0.5f), new Vector3(2.4f, 1.8f, 2.4f));
            }
            Mesh[] bay = Cast("Weights Bay", false, f);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Set("Weights Bay", bay, new[] { column, brass, dark }, i * Bay);
            // The pendulums themselves.
            Sculpt bob = new Sculpt(), rod = new Sculpt();
            bob.Lathe(new[] { new Vector2(0f, -1.7f), new Vector2(1.1f, -1.7f), new Vector2(1.2f, -1.45f), new Vector2(3.1f, -1.05f), new Vector2(4.3f, -0.4f), new Vector2(4.5f, 0f), new Vector2(4.3f, 0.4f), new Vector2(3.1f, 1.05f), new Vector2(1.2f, 1.45f), new Vector2(1.1f, 1.7f), new Vector2(0f, 1.7f) }, 36, new Vector3(0f, -33f, 0f), Quaternion.Euler(0f, 0f, 90f));
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) rod.Beam(new Vector3(0f, 0f, e * 0.55f), new Vector3(0f, -29f, e * 0.55f), 0.3f);
            await Slices.Breath;
            for (int k = 0; k < 6; k++) rod.Box(new Vector3(0f, -4f - 4.6f * k, 0f), new Vector3(0.5f, 0.6f, 1.9f));
            rod.Beam(new Vector3(0f, -37f, 0f), new Vector3(0f, -39f, 0f), 0.4f);
            await Slices.Breath;
            Mesh bm = bob.Done("bob"), rm = rod.Done("pendulum rod");
            await Slices.Breath;
            Smooth(0.3f, bm);
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                Transform t = Node("Pendulum", Vector3.zero), j = Joint(t, new Vector3((i % 2 * 2f - 1f) * 25.4f, 26f, 0f));
                Part(j, "Bob", bm, i % 6 < 2 ? dark : brass, Vector3.zero, Vector3.zero, Vector3.one);
                Part(j, "Rod", rm, dark, Vector3.zero, Vector3.zero, Vector3.one);
                bobs.Add((j, i / 2 * Tunnel.TwoPi / 5f));
                Stand(t, 0f, 0f, Back + (i / 2 + 0.5f) * Bay);
            }
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                Transform t = Node("Gas Lamp", Vector3.zero);
                float side = i % 2 * 2f - 1f, x = side * 18.6f;
                Put(t, "Bracket", dark, s => s.Tube(new[] { new Vector3(x, -9f, -1f), new Vector3(x, -8.2f, -2.2f), new Vector3(x, -7f, -2.4f) }, new[] { 0.16f, 0.16f, 0.16f }, 6));
                Light(t, new Vector3(x, -6.4f, -2.4f), 0.4f, Gaslight, i, 0f);
                Stand(t, 0f, 0f, Back + i * Bay);
                Card(true, i, new Vector3(side * 27f, 10f, (i + 0.5f) * Bay), new Vector3(0f, 0f, side * -14f), new Vector2(11f, 52f), 0.08f, m => m.Accent, 0.1f);
                Card(false, i, new Vector3(side * 9f, -23f, (i + 0.4f) * Bay), Vector3.zero, new Vector2(24f, 4f), 0.3f, m => Color.Lerp(m.Fog, m.Rock, 0.25f), 0.2f);
            }
        }

        // ---------------------------------------------------------------- the flange

        Material casing, green, copper, bolt;

        async void Flange()
        {
            Transform g = Hole("Main Flange", new[] { green, casing }, (a, u) => 15.4f, a => 74f, -13f, 13f, 0.05f, (a, r, face) => face == 0 ? 0 : 1);
            Sculpt[] s = Sculpts(3);
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                float z = e * 13f;
                s[0].Lathe(new[] { new Vector2(15.4f, z), new Vector2(15.6f, z + e * 2.4f), new Vector2(17f, z + e * 3f), new Vector2(23f, z + e * 3f), new Vector2(24f, z + e * 2.2f), new Vector2(24f, z) }, 56, Vector3.zero, q);
                for (int k = 0; k < 20; k++)
                {
                    Vector3 at = Around(k * Tunnel.TwoPi / 20f, 20.4f, z + e * 3f);
                    Quaternion out_ = Quaternion.Euler(e * 90f, 0f, 0f);
                    s[1].Lathe(new[] { new Vector2(1.15f, 0f), new Vector2(1.15f, 1.1f), new Vector2(0f, 1.1f) }, 6, at, out_).Lathe(new[] { new Vector2(0.55f, 1f), new Vector2(0.55f, 2f), new Vector2(0f, 2.1f) }, 8, at, out_);
                }
                for (int k = 0; k < 10; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 10f; s[2].Beam(Around(a, 24f, z + e * 1.4f), Around(a, 60f, z + e), 2.2f); }
                foreach (float r in new[] { 33f, 47f }) for (int k = 0; k < 40; k++) { float a = k * Tunnel.TwoPi / 40f; s[2].Beam(Around(a, r, z + e), Around(a + Tunnel.TwoPi / 40f, r, z + e), 1.3f); }
            }
            await Slices.Breath;
            foreach (float z in new[] { -6f, 0f, 6f }) s[0].Lathe(new[] { new Vector2(15.6f, z - 0.8f), new Vector2(14.6f, z - 0.5f), new Vector2(14.6f, z + 0.5f), new Vector2(15.6f, z + 0.8f) }, 56, Vector3.zero, q);
            On(g, green, s[0], true);
            On(g, bolt, s[1]);
            On(g, casing, s[2]);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Throttles

        async void Throttles()
        {
            casing = Iron(0.27f, 9f); green = Iron(0.46f, 5f); copper = Metal(Copper, 0.52f, 0.7f); bolt = Metal(Brassy, 0.46f, 0.7f);
            Material steel = Metal(Steel, 0.42f, 0.75f);
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Sweep("Governor Hall", Half, 10, z => new[] { new Vector2(0f, -25f), new Vector2(side * 14f, -24f), new Vector2(side * 19f, -20f), new Vector2(side * 32f, -20f), new Vector2(side * 33f, 18f), new Vector2(side * 24f, 27f), new Vector2(0f, 30f) }, new[] { casing, green }, (r, e) => e == 1 || e == 2 ? 1 : 0, side, false);
            }
            // Galleries, three of them, with a rail along; steam mains under the roof, flanged and hung.
            float[] deck = { -20f, -7.4f, 5.2f };
            Sculpt[] f = Sculpts(3);
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                if (k > 0) f[0].Box(new Vector3(26.6f, deck[k] - 0.5f, 0f), new Vector3(12.4f, 0.9f, Bay)).Box(new Vector3(20.6f, deck[k] - 0.9f, 0f), new Vector3(0.6f, 1.9f, Bay));
                f[2].Beam(new Vector3(20.8f, deck[k] + 2.4f, -Bay * 0.5f), new Vector3(20.8f, deck[k] + 2.4f, Bay * 0.5f), 0.16f);
                for (int i = 0; i < 8; i++) f[2].Beam(new Vector3(20.8f, deck[k], (i / 8f - 0.5f) * Bay), new Vector3(20.8f, deck[k] + 2.4f, (i / 8f - 0.5f) * Bay), 0.12f);
            }
            Column(f[0], 21.4f, -Bay * 0.5f, -20f, 19f, 0.8f);
            f[1].Tube(new[] { new Vector3(17f, 21.6f, -Bay * 0.5f), new Vector3(17f, 21.6f, Bay * 0.5f) }, new[] { 2.5f, 2.5f }, 18);
            f[1].Tube(new[] { new Vector3(23f, 21f, -Bay * 0.5f), new Vector3(23f, 21f, Bay * 0.5f) }, new[] { 1.4f, 1.4f }, 14);
            foreach (float z in new[] { -5.5f, 5.5f })
            {
                await Slices.Breath;
                f[1].Lathe(new[] { new Vector2(2.5f, -0.9f), new Vector2(3.2f, -0.9f), new Vector2(3.2f, 0.9f), new Vector2(2.5f, 0.9f) }, 18, new Vector3(17f, 21.6f, z), Quaternion.Euler(90f, 0f, 0f));
                f[0].Beam(new Vector3(17f, 24f, z), new Vector3(17f, 28f, z), 0.4f);
            }
            f[1].Tube(new[] { new Vector3(23f, 21f, 0f), new Vector3(25f, 19f, 0f), new Vector3(29.6f, 16f, 0f), new Vector3(30.6f, 10f, 0f), new Vector3(30.6f, -20f, 0f) }, new[] { 0.8f, 0.8f, 0.8f, 0.8f, 0.8f }, 12);
            Mesh[] bay = Cast("Governor Bay", false, f);
            await Slices.Breath;
            Smooth(0.4f, bay[1]);
            await Slices.Breath;
            for (int i = 0; i < 20; i++) Set("Governor Bay", bay, new[] { green, copper, bolt }, (i / 2 + 0.5f) * Bay, 0f, i % 2 == 0);
            // A small governor: post on a cast foot; two weights flung out on their arms, and the collar they lift, turning over it.
            Sculpt post = new Sculpt(), whirl = new Sculpt(), ball = new Sculpt();
            post.Lathe(new[] { new Vector2(2.1f, 0f), new Vector2(2.1f, 0.7f), new Vector2(1.5f, 1f), new Vector2(0.8f, 2.4f), new Vector2(0.62f, 2.8f), new Vector2(0.34f, 3f), new Vector2(0.34f, 8.4f), new Vector2(0.7f, 8.6f), new Vector2(0.5f, 9.2f), new Vector2(0f, 9.5f) }, 16, Vector3.zero, Quaternion.identity);
            whirl.Lathe(new[] { new Vector2(0.4f, 3.9f), new Vector2(1f, 3.9f), new Vector2(1f, 4.3f), new Vector2(0.62f, 4.5f), new Vector2(0.62f, 5f), new Vector2(1f, 5.2f), new Vector2(1f, 5.5f), new Vector2(0.4f, 5.5f) }, 14, Vector3.zero, Quaternion.identity);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                whirl.Beam(new Vector3(e * 0.4f, 8.2f, 0f), new Vector3(e * 2.7f, 5.8f, 0f), 0.24f).Beam(new Vector3(e * 0.8f, 5f, 0f), new Vector3(e * 1.7f, 6.8f, 0f), 0.18f);
                ball.Lump(new Vector3(e * 2.9f, 5.4f, 0f), Vector3.one * 0.95f, Quaternion.identity, 0f, 16, 10);
            }
            await Slices.Breath;
            Mesh pm = post.Done("governor post"), wm = whirl.Done("governor arms"), bm = ball.Done("governor weights");
            await Slices.Breath;
            Smooth(0.4f, pm);
            await Slices.Breath;
            Smooth(bm);
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                Transform t = Node("Small Governors", Vector3.zero);
                float side = i % 2 * 2f - 1f, mid = (i / 2 + 0.5f) * Bay;
                for (int k = 0; k < 4; k++)
                {
                    // Two on the floor, one on each gallery over.
                    Transform j = Joint(t, new Vector3(side * 25.4f, deck[Mathf.Max(0, k - 1)], k < 2 ? -5.5f + 11f * k : i % 4 < 2 ? 3f : -3f)), up = Joint(j, Vector3.zero);
                    Part(j, "Post", pm, green, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(up, "Arms", wm, steel, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(up, "Weights", bm, (i + k) % 3 == 0 ? bolt : copper, Vector3.zero, Vector3.zero, Vector3.one);
                    spins.Add((up, (i + k) % 2 == 0 ? 150f + 3f * k : -118f - 2f * i));
                }
                Stand(t, 0f, 0f, Back + mid);
                if (i % 4 == 0 || i % 4 == 3) Card(true, i, new Vector3(side * 27f, 0f, mid), Vector3.zero, new Vector2(12f, 34f), 0.08f, m => Gaslight, 0.2f);
            }
            // Steam at the joints, lying under the roof and along the floor.
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Card(false, i, new Vector3((i % 2 * 2f - 1f) * (3f + 15f * Hash(i, 1610)), i % 4 < 2 ? 20f : -22f, (i + 0.5f) * Span / 16f), Vector3.zero, new Vector2(20f, 6f), 0.34f, t => Color.Lerp(t.Fog, new Color(0.5f, 0.55f, 0.52f), 0.22f), 0.5f);
        }

        // ---------------------------------------------------------------- the nut

        Material barrel, bright, shade;

        async void GreatNut()
        {
            Transform g = Hole("Great Nut", new[] { shade }, (a, u) => 17f, a => 74f, -15f, 15f, 0f, (a, r, face) => 0, false);
            Sculpt[] s = Sculpts(2);
            // The thread cut in it, winding away from you.
            const int turns = 6, each = 36;
            var thread = new Vector3[turns * each + 1];
            var thick = new float[thread.Length];
            await Slices.Breath;
            for (int i = 0; i < thread.Length; i++) { thread[i] = Around(i * Tunnel.TwoPi / each, 16.6f, -15f + 30f * i / (turns * each)); thick[i] = 1.6f; }
            s[0].Tube(thread, thick, 6);
            for (int e = -1; e <= 1; e += 2)
            {
                await Slices.Breath;
                float z = e * 15f;
                for (int k = 0; k < 6; k++)
                {
                    // Six flats, their corners turned off, standing out from the wall that holds it.
                    float a = k * Tunnel.TwoPi / 6f, b = a + Tunnel.TwoPi / 6f;
                    Vector3 flat = Around((a + b) * 0.5f, 1f, 0f), front = Vector3.forward * e;
                    Vector3 In(float u, float r, float d) => Around(Mathf.Lerp(a, b, u), r, z + e * d);
                    Vector3 Out(float u, float r, float d) => Vector3.Lerp(Around(a, r, z + e * d), Around(b, r, z + e * d), u);
                    for (int i = 0; i < 6; i++)
                    {
                        float u = i / 6f, w = (i + 1f) / 6f;
                        s[0].Face(In(u, 18.4f, 6f), In(w, 18.4f, 6f), Out(w, 28f, 6f), Out(u, 28f, 6f), front).Face(In(u, 18.4f, 6f), In(w, 18.4f, 6f), In(w, 16.6f, 0.2f), In(u, 16.6f, 0.2f), -flat);
                        s[0].Face(Out(u, 28f, 6f), Out(w, 28f, 6f), Out(w, 30.4f, 4.6f), Out(u, 30.4f, 4.6f), flat + front).Face(Out(u, 30.4f, 4.6f), Out(w, 30.4f, 4.6f), Out(w, 30.4f, 0f), Out(u, 30.4f, 0f), flat);
                    }
                    for (int n = 0; n < 2; n++) s[1].Beam(Around(a + 0.26f + 0.52f * n, 34f, z + e), Around(a + 0.26f + 0.52f * n, 66f, z + e), 2.4f);
                }
                for (int k = 0; k < 40; k++) { float a = k * Tunnel.TwoPi / 40f; s[1].Beam(Around(a, 36f, z + e * 1.4f), Around(a + Tunnel.TwoPi / 40f, 36f, z + e * 1.4f), 2f); }
            }
            On(g, bright, s[0]);
            On(g, barrel, s[1]);
            await Slices.Breath;
            Portal(g);
            Masses();
        }

        /// <summary>The two iron masses, going about their track as they always have. The track stands across the barrel past the nut, and the lane goes through the middle of it.</summary>
        void Masses()
        {
            Transform on = Node("The Masses", Vector3.zero);
            Quaternion q = Quaternion.Euler(90f, 0f, 0f);
            Sculpt track = new Sculpt(), ball = new Sculpt(), truck = new Sculpt();
            foreach (float r in new[] { 17.6f, 32.4f }) track.Lathe(new[] { new Vector2(r - 0.8f, 2f), new Vector2(r - 0.8f, -2f), new Vector2(r + 0.8f, -2f), new Vector2(r + 0.8f, 2f), new Vector2(r - 0.8f, 2f) }, 80, Vector3.zero, q);
            for (int k = 0; k < 8; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 8f; track.Beam(Around(a, 32.4f, 0f), Around(a, 43f, 0f), 2.6f).Beam(Around(a, 17.6f, 7.6f), Around(a, 32.4f, 7.6f), 1.1f).Beam(Around(a, 17.6f, 1f), Around(a, 17.6f, 8f), 1.1f).Beam(Around(a, 32.4f, 1f), Around(a, 32.4f, 8f), 1.1f); }
            ball.Lump(Vector3.zero, Vector3.one * 5.4f, Quaternion.identity, 0f, 36, 22);
            ball.Lathe(new[] { new Vector2(5.2f, -0.8f), new Vector2(5.8f, -0.6f), new Vector2(5.8f, 0.6f), new Vector2(5.2f, 0.8f) }, 48, Vector3.zero, Quaternion.Euler(0f, 0f, 24f));
            for (int e = -1; e <= 1; e += 2) truck.Box(new Vector3(25f + e * 6.4f, 0f, 0f), new Vector3(1.8f, 8f, 5f)).Beam(new Vector3(25f + e * 6.4f, -3.4f, 0f), new Vector3(25f + e * 3f, 0f, 0f), 1.1f).Beam(new Vector3(25f + e * 6.4f, 3.4f, 0f), new Vector3(25f + e * 3f, 0f, 0f), 1.1f);
            On(on, barrel, track);
            Mesh sphere = ball.Done("iron mass"), bogies = truck.Done("mass bogie");
            Smooth(0.4f, sphere);
            Material iron = Metal(Steel, 0.36f, 0.62f);
            for (int i = 0; i < 2; i++)
            {
                mass[i] = Joint(on, Around(i * Mathf.PI, 25f, 0f));
                bogie[i] = Joint(on, Vector3.zero);
                MeshKit.Child(mass[i], "Mass", sphere, iron, Vector3.zero, Vector3.zero);
                MeshKit.Child(bogie[i], "Bogie", bogies, bright, Vector3.zero, Vector3.zero);
            }
            Portal(on, 44f);
        }

        // ---------------------------------------------------------------- the Round

        async void Barrel()
        {
            barrel = Iron(0.3f, 7f); bright = Metal(Steel, 0.42f, 0.68f); shade = Iron(0.19f, 11f);
            Material link = Metal(Steel, 0.24f, 0.6f);
            // Screw-cut from end to end: crest and groove winding round it.
            const int around = 48, rows = 80, pitches = 10;
            Sweep("Screw Barrel", Half, rows, z =>
            {
                var p = new Vector2[around + 1];
                for (int i = 0; i <= around; i++) { float a = i * Tunnel.TwoPi / around, r = 39.5f + 2.4f * Mathf.Clamp(1.7f * Mathf.Sin(Round(z) * pitches - a), -1f, 1f); p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
                return p;
            }, new[] { barrel, shade }, (r, e) => Mathf.Sin((r + 0.5f) / rows * Tunnel.TwoPi * pitches - (e + 0.5f) * Tunnel.TwoPi / around) > 0.35f ? 1 : 0, 1f);
            // Arms jointed to the wall, a weight on each, lifting and falling one after another down the barrel.
            Sculpt arm = new Sculpt(), weight = new Sculpt(), seat = new Sculpt();
            await Slices.Breath;
            for (int e = -1; e <= 1; e += 2) { arm.Beam(new Vector3(0f, 0f, e * 1.3f), new Vector3(-11f, 0f, e * 0.6f), 0.8f); seat.Box(new Vector3(1.4f, 0f, e * 2.7f), new Vector3(5f, 5f, 0.9f)); }
            await Slices.Breath;
            for (int k = 1; k < 5; k++) arm.Beam(new Vector3(-2.2f * k, 0f, -1.1f), new Vector3(-2.2f * k - 1f, 0f, 1.1f), 0.34f);
            arm.Tube(new[] { new Vector3(0f, 0f, -2.2f), new Vector3(0f, 0f, 2.2f) }, new[] { 1.2f, 1.2f }, 14);
            weight.Lathe(new[] { new Vector2(0f, -3f), new Vector2(1.2f, -2.8f), new Vector2(2.3f, -2f), new Vector2(3f, -0.6f), new Vector2(3.2f, -0.5f), new Vector2(3.2f, 0.5f), new Vector2(3f, 0.6f), new Vector2(2.3f, 2f), new Vector2(1.2f, 2.8f), new Vector2(0f, 3f) }, 24, new Vector3(-12.4f, 0f, 0f), Quaternion.identity);
            seat.Box(new Vector3(3.6f, 0f, 0f), new Vector3(2f, 9f, 8f));
            await Slices.Breath;
            Mesh am = arm.Done("wall arm"), wm = weight.Done("arm weight"), sm = seat.Done("arm seat");
            await Slices.Breath;
            Smooth(0.4f, wm);
            for (int i = 0; i < 20; i++)
            {
                await Slices.Breath;
                // Two to a bay, across from each other, turned a little on from the last.
                float a = (i % 2 * 180f + i / 2 * 36f) * Mathf.Deg2Rad;
                Transform t = Node("Wall Arm", Vector3.zero), hub = Joint(t, Around(a, 35f, 0f)), j = Joint(hub, Vector3.zero);
                hub.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                Part(hub, "Seat", sm, shade, Vector3.zero, Vector3.zero, Vector3.one);
                Part(j, "Arm", am, link, Vector3.zero, Vector3.zero, Vector3.one);
                Part(j, "Weight", wm, bright, Vector3.zero, Vector3.zero, Vector3.one);
                arms.Add((j, i / 2 * Tunnel.TwoPi / 5f));
                if (i % 2 == 0) Light(hub, new Vector3(-0.6f, 3.6f, -4.4f), 0.34f, new Color(0.62f, 0.78f, 1f), i, 0f);
                Stand(t, 0f, 0f, Back + (i / 2 + 0.5f) * Bay);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Card(true, i, Around(i * 2.399f, 31f, (i + 0.5f) * Bay), Vector3.zero, new Vector2(18f, 18f), 0.08f, t => t.Accent, 0.15f);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) Card(false, i, Around(-Mathf.PI * 0.5f + 1.6f * (Hash(i, 1620) - 0.5f), 31f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(26f, 6f), 0.34f, t => Color.Lerp(t.Fog, t.Rock, 0.25f), 0.2f);
        }
    }
}
