using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 12 (RSG-T253): the war over the crystal field, in three districts. The Shoals are living crystal grown over rock, a split
    /// moon of it on the horizon. A cruiser's torn hull lets into the Wreck Line, where both fleets lie, with one more ship breaking in
    /// half ahead and both halves still firing. Through a lens of fused glass is the Mirror Field, pale and bright: glass melted to
    /// sheets and shattered. The fight between the fleets goes on over all of it.
    /// </summary>
    public sealed class GlassFront : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<GlassFront>(Scenery.GlassFront, new Biome
        {
            Stars = true, FogStart = 50f, FogEnd = 170f, Natural = Kin.Hull, Beams = Kin.Hull, Open = true, Room = 34f,
            Round = new Surrounds.Place { Banks = 30, Thick = 0.26f, Size = 46f, Tint = 0.3f }
        });

        static readonly Color Hask = new Color(1f, 0.28f, 0.22f), Concord = new Color(0.3f, 0.8f, 1f), Flame = new Color(1f, 0.5f, 0.18f);
        Battle war;
        District wrecks, mirrors;
        readonly List<MeshRenderer> salvo = new List<MeshRenderer>();
        MeshRenderer burst, star, glare, lens;
        MaterialPropertyBlock shown;
        static readonly int ShowId = Shader.PropertyToID("_Show");

        protected override District[] Course() => new[]
        {
            new District { Name = "The Crystal Shoals", Build = Shoals, Mark = SplitMoon, Up = 4f },
            wrecks = new District
            {
                Name = "The Wreck Line", From = 0.31f,
                Look = t =>
                {
                    t.Rock = new Color(0.42f, 0.45f, 0.52f); t.Accent = new Color(1f, 0.55f, 0.25f);
                    t.Fog = new Color(0.045f, 0.075f, 0.12f); t.Background = new Color(0.012f, 0.022f, 0.045f); t.FogStart = 44f; t.FogEnd = 168f;
                },
                Air = new Surrounds.Place { Banks = 38, Thick = 0.32f, Size = 38f, Tint = 0.22f },
                Build = WreckLine, Mark = Halved, Gate = TornHull, Up = 6f
            },
            mirrors = new District
            {
                Name = "The Mirror Field", From = 0.57f,
                Look = t =>
                {
                    t.Rock = new Color(0.5f, 0.64f, 0.68f); t.Accent = new Color(0.78f, 1f, 0.94f);
                    t.Fog = new Color(0.15f, 0.24f, 0.28f); t.Background = new Color(0.045f, 0.085f, 0.11f); t.FogStart = 46f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.2f, Size = 50f, Tint = 0.1f, Pale = 0.4f },
                Build = MirrorField, Mark = Lens, Gate = FusedRing, Up = 8f
            }
        };

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            if (war == null) war = Rail.GetComponentInChildren<Battle>(true);
            war.Show(true);
        }

        protected override void Live(float dt, float speed)
        {
            war.Tick(dt, speed);
            float s = Sight(wrecks);
            if (Marked == wrecks)
            {
                for (int i = 0; i < salvo.Count; i++)
                {
                    float beat = Mathf.Repeat(Clock * 0.55f + i * 0.37f, 1f), k = Mathf.Exp(-beat * 9f) * s;
                    salvo[i].enabled = k > 0.02f;
                    Look.Fade(salvo[i], (i % 2 == 0 ? Hask : Flame) * (1.1f * Thinned * k), Color.black, 0.999f);
                }
                Look.Fade(burst, Flame * (Thinned * (0.4f + 0.14f * Mathf.PerlinNoise(Clock * 5f, 1f)) * s), Color.black, 0.999f);
            }
            if (Marked == mirrors)
            {
                s = Sight(mirrors);
                if (lens != null)
                {
                    (shown ??= new MaterialPropertyBlock()).SetFloat(ShowId, s);
                    lens.SetPropertyBlock(shown);
                }
                Look.Fade(star, new Color(0.9f, 1f, 1f) * (1.1f * Thinned * s), Color.black, 0.999f);
                Look.Fade(glare, new Color(0.6f, 0.95f, 1f) * ((0.3f + 0.03f * Mathf.Sin(Clock * 0.7f)) * Thinned * s), Color.black, 0.999f);
            }
        }

        /// <summary>One six-sided crystal, from its root to its point.</summary>
        static void Crystal(Sculpt s, Vector3 root, Vector3 tip, float r)
            => s.Tube(new[] { root, Vector3.Lerp(root, tip, 0.8f), tip }, new[] { r * 0.72f, r, 0f }, 6);

        // ---------------------------------------------------------------- the Crystal Shoals

        async void Shoals()
        {
            Material[] glass =
            {
                Solid(t => t.Rock * 0.34f, 0.35f, Surface.Ice, 4f), Solid(t => t.Rock * 0.62f, 0.4f, Surface.Ice, 4f), Solid(t => Color.Lerp(t.Rock, t.Accent, 0.7f) * 0.62f, 0.5f, Surface.Ice, 4f)
            };
            Material stone = Solid(t => Color.Lerp(t.Rock, Color.gray, 0.4f) * 0.24f, 0.05f, Surface.Rock, 9f);
            var reefs = new Transform[4];
            for (int n = 0; n < reefs.Length; n++)
            {
                await Slices.Breath;
                int salt = 800 + n * 20;
                reefs[n] = Model("Crystal Reef", of =>
                {
                    // A back of rock with the crystal grown out of it toward the light, long ones in the middle.
                    for (int i = 0; i < 7; i++)
                        of(stone).Lump(new Vector3(15f + 2f * Hash(i, salt), 5f * (Hash(i, salt + 1) - 0.5f), (i - 3) * 5.4f), new Vector3(6.5f - 0.7f * Mathf.Abs(i - 3), 7.5f - Mathf.Abs(i - 3), 5.4f), Quaternion.Euler(0f, 0f, 40f * Hash(i, salt + 2)), 0.22f, 10, 7);
                    for (int i = 0; i < 34; i++)
                    {
                        float along = (Hash(i, salt + 3) - 0.5f) * 2f, up = (Hash(i, salt + 4) - 0.5f) * 2f, tall = Mathf.Lerp(3f, 12.5f, Mathf.Pow(Hash(i, salt + 5), 1.6f)) * (1f - 0.5f * Mathf.Abs(along));
                        var root = new Vector3(11.5f + 2f * Mathf.Abs(up), 5.5f * up, 15f * along);
                        var way = new Vector3(-1f, 1.1f * up + 0.35f * (Hash(i, salt + 6) - 0.5f), 0.9f * along + 0.5f * (Hash(i, salt + 7) - 0.5f)).normalized;
                        Crystal(of(glass[i % 5 == 0 ? 2 : i % 3 == 0 ? 1 : 0]), root, root + way * tall, 0.3f + 0.1f * tall);
                    }
                }, stone);
            }
            await Slices.Breath;
            for (int i = 0; i < 13; i++) Flank(Pick(reefs, i), i * 2.4f + 0.3f, i % 4 == 0 ? 13.6f : 17f + 12f * Hash(i, 890), (i + 0.5f) * Span / 13f, 0.85f + 0.6f * Hash(i, 891));

            // Broken off and drifting: single points and stars of them.
            var loose = new Transform[4];
            for (int n = 0; n < loose.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                loose[n] = Model("Loose Crystal", of =>
                {
                    if (kind < 2) { of(glass[kind]).Tube(new[] { new Vector3(0f, -3f, 0f), new Vector3(0f, -2f, 0f), new Vector3(0f, 2.2f, 0f), new Vector3(0.2f, 3.6f, 0f) }, new[] { 0f, 0.9f, 1f, 0f }, 6); return; }
                    for (int i = 0; i < 9; i++) Crystal(of(glass[i % 3 == 0 ? 2 : kind - 2]), Vector3.zero, new Vector3(Hash(i, 893 + kind) - 0.5f, Hash(i, 895 + kind) - 0.5f, Hash(i, 897 + kind) - 0.5f).normalized * (2.2f + 2f * Hash(i, 899)), 0.6f);
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 26; i++)
                Adrift(Pick(loose, i), i * 2.4f + 1.2f, 13.6f + 20f * Hash(i, 901), (i + Hash(i, 902)) * Span / 26f, 0.5f + 0.9f * Hash(i, 903), new Vector3(Hash(i, 904), Hash(i, 905), Hash(i, 906)) * 360f, (new Vector3(Hash(i, 907), Hash(i, 908), Hash(i, 909)) - Vector3.one * 0.5f) * 34f);
            Specks(70, Shine(t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.9f), new Vector3(0.05f, 0.05f, 0.16f), new Vector3(60f, 40f, 0f), 30f, 1f, 910);
        }

        /// <summary>The landmark of the Shoals: a moon split by what grew inside it.</summary>
        Transform SplitMoon()
        {
            Transform end = Node("Split Moon", Vector3.zero);
            Material[] crust = Tones(6, t => t.Background * 0.7f, t => Color.Lerp(t.Rock, Color.gray, 0.4f) * 0.62f), gem = Tones(6, t => t.Rock * 0.22f, t => Color.Lerp(t.Rock, t.Accent, 0.75f) * 1.05f);
            var sun = new Vector3(-0.6f, 0.6f, -0.5f);
            const float r = 27f;
            var shell = new Sculpt();
            var points = new Sculpt();
            // Two unequal shells, drawn apart along a slanting crack.
            Quaternion slant = Quaternion.Euler(0f, 0f, -28f);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 12; i++)
                    for (int k = 0; k < 7; k++)
                    {
                        Vector3 P(int a, int b)
                        {
                            float turn = a * Tunnel.TwoPi / 12f, up = b / 7f * Mathf.PI * 0.5f, rough = b == 0 ? 0.88f + 0.12f * Hash(a % 12, side > 0f ? 920 : 921) : 0.97f + 0.05f * Hash(a % 12 * 9 + b, 922);
                            return slant * new Vector3(side * (4.2f + r * rough * Mathf.Sin(up) * (side > 0f ? 0.96f : 0.8f)), r * rough * Mathf.Cos(up) * Mathf.Sin(turn), r * rough * Mathf.Cos(up) * Mathf.Cos(turn) * 0.8f);
                        }
                        Vector3 a0 = P(i, k), b0 = P(i + 1, k), b1 = P(i + 1, k + 1), a1 = P(i, k + 1);
                        shell.Face(a0, b0, b1, a1, (a0 + b1) * 0.5f);
                    }
            for (int i = 0; i < 46; i++)
            {
                float a = Hash(i, 923) * Tunnel.TwoPi, far = Hash(i, 924), tall = Mathf.Lerp(10f, 37f, Mathf.Pow(far, 1.3f));
                Vector3 way = slant * new Vector3(0.5f * (Hash(i, 925) - 0.5f), Mathf.Sin(a), 0.75f * Mathf.Cos(a)).normalized;
                Crystal(points, way * 4f, way * tall, 1.2f + 0.055f * tall);
            }
            Relief(end, shell.Done("moon shell"), crust, sun, 0.06f);
            Relief(end, points.Done("moon heart"), gem, sun, -0.05f);
            return end;
        }

        // ---------------------------------------------------------------- the torn hull and the Wreck Line

        /// <summary>The way in: straight through the middle of a cruiser that has lost both her ends. Three lengths of her, so that she bends with the rail.</summary>
        async void TornHull()
        {
            Material skin = Solid(t => t.Rock * 0.42f, 0.06f, Surface.Plate, 7f), belt = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 5f), lining = Solid(t => t.Rock * 0.15f, 0.05f, Surface.Plate, 4f), rib = Solid(t => t.Rock * 0.3f, 0.05f), hot = Shine(t => t.Accent * 1.25f);
            for (int n = -1; n <= 1; n++)
            {
                await Slices.Breath;
                int part = n;
                Portal(Model("Torn Hull", of =>
                {
                    const int around = 28;
                    const float half = 7.7f;
                    Vector3 Out(float a, float z) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.7f) * 25f, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.7f) * 22f, z); }
                    Vector3 In(float a, float z, float r = 17.4f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
                    for (int i = 0; i < around; i++)
                    {
                        float a = i * Tunnel.TwoPi / around, b = (i + 1) * Tunnel.TwoPi / around, mid = (a + b) * 0.5f;
                        // Her ends are gone at a different place on every strake.
                        float z0 = part == -1 ? -half + 9f * Hash(i / 2, 930) : -half, z1 = part == 1 ? half - 9f * Hash(i / 2, 931) : half;
                        var way = new Vector3(Mathf.Cos(mid), Mathf.Sin(mid), 0f);
                        of(i % 7 == 2 ? belt : skin).Face(Out(a, z0), Out(b, z0), Out(b, z1), Out(a, z1), way);
                        of(lining).Face(In(a, z0), In(b, z0), In(b, z1), In(a, z1), -way);
                        of(lining).Face(In(a, z0), In(b, z0), Out(b, z0), Out(a, z0), Vector3.back).Face(In(a, z1), In(b, z1), Out(b, z1), Out(a, z1), Vector3.forward);
                        if (part == -1) of(hot).Beam(Out(a, z0 - 0.1f), Out(b, z0 - 0.1f), 0.34f).Beam(In(a, z0 - 0.1f), In(b, z0 - 0.1f), 0.24f);
                        // Frames standing in off the lining, with pipes run through them.
                        foreach (float z in new[] { -5f, 0f, 5f }) of(rib).Beam(In(a, z, 16.7f), In(b, z, 16.7f), 0.8f);
                        if (i % 5 == 1) of(rib).Tube(new[] { In(a, -half, 15.9f), In(a, half, 15.9f) }, new[] { 0.42f, 0.42f }, 6);
                    }
                    if (part == 0)
                    {
                        // Her bridge and a turret, still on her back.
                        of(skin).Box(new Vector3(0f, 25f, 1f), new Vector3(15f, 7f, 11f)).Box(new Vector3(0f, 30.5f, 2f), new Vector3(9f, 5f, 7f)).Beam(new Vector3(1f, 32f, 2f), new Vector3(2f, 43f, 3f), 0.7f);
                        of(belt).Box(new Vector3(0f, 34f, 2f), new Vector3(13f, 1.4f, 5f)).Box(new Vector3(-26f, 0f, 0f), new Vector3(4f, 9f, 13f)).Box(new Vector3(26f, 0f, 0f), new Vector3(4f, 9f, 13f));
                    }
                    if (part == -1)
                        for (int i = 0; i < 16; i++) { float a = i * Tunnel.TwoPi / 16f + 0.2f * Hash(i, 932), r = 18f + 5f * Hash(i, 933); of(rib).Beam(In(a, -4f, r), In(a + 0.12f * (Hash(i, 934) - 0.5f), -9f - 5f * Hash(i, 935), r + 1f), 0.36f); }
                }), n * 15f);
            }
        }

        async void WreckLine()
        {
            Material ember = Shine(t => t.Accent * 1.2f), bones = Solid(t => t.Rock * 0.2f, 0.05f);
            Material[] red = { Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.2f, 0.17f), 0.6f) * 0.5f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 4f) };
            Material[] blue = { Solid(t => Color.Lerp(t.Rock, new Color(0.24f, 0.4f, 0.62f), 0.6f) * 0.56f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.26f, 0.05f, Surface.Plate, 4f) };
            var hulls = new Transform[4];
            for (int n = 0; n < hulls.Length; n++)
            {
                await Slices.Breath;
                Material[] own = n % 2 == 0 ? red : blue;
                int seed = 940 + n * 6;
                float wide = n < 2 ? 5.4f : 4f, high = n < 2 ? 4.6f : 5.4f, length = n < 2 ? 34f : 24f;
                hulls[n] = Model(n % 2 == 0 ? "Hask Wreck" : "Concord Wreck", of =>
                {
                    Wreck(of(own[0]), of(own[1]), of(bones), of(ember), Vector3.back * length * 0.5f, Quaternion.identity, wide, high, length, 0.75f, seed);
                    Topside(of(own[0]), of(own[1]), Vector3.back * length * 0.5f, Quaternion.identity, wide, high, length);
                });
                Lit(hulls[n], new Vector3(0f, 0f, length * -0.36f), 17f, 13f, Flame, 0.55f);
            }
            // Some lie as they were in line, along the lane; the rest have swung.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float a = i * 2.4f + 0.7f, z = (i + 0.5f) * Span / 12f, size = 0.62f + 0.4f * Hash(i, 966);
                if (i % 2 == 0) Flank(Pick(hulls, i), a, 15f + 6f * Hash(i, 965), z, size);
                else Adrift(Pick(hulls, i), a, 14f, z, size, new Vector3(50f * (Hash(i, 967) - 0.5f), 360f * Hash(i, 968), 360f * Hash(i, 969)), new Vector3(1.2f, 2f, 1.6f) * (Hash(i, 970) - 0.5f) * 4f);
            }

            // Keels stripped to the frames, standing along the way like a rib cage.
            var ribs = new Transform[2];
            for (int n = 0; n < ribs.Length; n++)
            {
                await Slices.Breath;
                int salt = 972 + n * 4;
                Material[] own = n == 0 ? red : blue;
                ribs[n] = Model("Stripped Keel", of =>
                {
                    of(bones).Tube(new[] { new Vector3(12f, 0f, -17f), new Vector3(13f, 0.6f, 0f), new Vector3(12f, 0f, 17f) }, new[] { 1f, 1.3f, 0.5f }, 8);
                    for (int i = 0; i < 9; i++)
                        for (int e = -1; e <= 1; e += 2)
                        {
                            float z = -16f + 4f * i, whole = Hash(i * 2 + e, salt) > 0.3f ? 1f : 0.55f, big = 1f - 0.05f * Mathf.Abs(i - 4);
                            var p = new Vector3[7]; var r = new float[7];
                            for (int k = 0; k < 7; k++) { float a = k / 6f * 2.2f * whole; p[k] = new Vector3(13f - 12f * (1f - Mathf.Cos(a)) * 0.62f * big, e * 9f * Mathf.Sin(a) * big, z + 0.8f * a); r[k] = 0.5f - 0.05f * k; }
                            of(bones).Tube(p, r, 6, 0.6f);
                            if (i < 8 && Hash(i + 9 * e, salt + 1) > 0.45f) of(own[i % 3 == 0 ? 1 : 0]).Sheet(p[1] + Vector3.right * 0.5f, p[1] + new Vector3(0.5f, 0f, 4f), p[3] + new Vector3(0.5f, 0f, 4f), p[3] + Vector3.right * 0.5f);
                        }
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Flank(Pick(ribs, i), 0.8f + i * 1.9f, 14f + 5f * Hash(i, 980), (i + 0.2f) * Span / 5f, 1f + 0.3f * Hash(i, 981));

            // Plate, frames and barrels, thick along the lane.
            var scrap = new Transform[5];
            for (int n = 0; n < scrap.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                Material[] own = n % 2 == 0 ? red : blue;
                scrap[n] = Model("Scrap", of =>
                {
                    if (kind == 4) { of(own[1]).Tube(new[] { new Vector3(0f, 0f, -3f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0.1f, 0.1f), new Vector3(0.3f, 0f, 3.4f) }, new[] { 0.7f, 0.6f, 0.42f, 0.34f }, 8); return; }
                    for (int k = 0; k < 3; k++) of(own[k == 1 ? 1 : 0]).Box(new Vector3(0.5f * k - 0.5f, 0.9f * (k - 1), 0.5f * (Hash(k, 985 + kind) - 0.5f)), new Vector3(2.4f, 1f, 0.16f), Quaternion.Euler(24f * (Hash(k, 986 + kind) - 0.5f), 30f * (Hash(k, 987 + kind) - 0.5f), 6f * k));
                    for (int k = 0; k < 3; k++) of(bones).Beam(new Vector3(k - 1f, -1.5f, 0.24f), new Vector3(k - 0.8f, 1.6f, 0.2f), 0.14f);
                    if (kind == 0) of(ember).Beam(new Vector3(-1.6f, 1.3f, 0f), new Vector3(1.5f, 1.5f, 0f), 0.1f);
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 40; i++)
                Adrift(Pick(scrap, i), i * 2.4f, 13.5f + 16f * Hash(i, 990) * Hash(i, 991), (i + Hash(i, 992)) * Span / 40f, 0.5f + 1.2f * Hash(i, 993) * Hash(i, 994), new Vector3(Hash(i, 995), Hash(i, 996), Hash(i, 997)) * 360f, (new Vector3(Hash(i, 998), Hash(i, 999), Hash(i, 1000)) - Vector3.one * 0.5f) * 50f);
            Specks(60, Shine(t => t.Accent * 1.1f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 28f, 0.95f, 1002);
        }

        /// <summary>The landmark of the Wreck Line: a cruiser breaking in half, and both halves still firing.</summary>
        Transform Halved()
        {
            Transform end = Node("Halved Cruiser", Vector3.zero);
            Material[] steel = Tones(6, t => t.Background * 0.5f, t => Color.Lerp(t.Rock, new Color(0.75f, 0.32f, 0.26f), 0.45f) * 0.72f);
            Material fire = Distant(t => t.Accent * 1.35f);
            Sculpt light = new Sculpt(), dark = new Sculpt(), bones = new Sculpt(), hot = new Sculpt();
            void Half(Vector3 at, float yaw, float pitch, float length, float taper, int seed)
            {
                Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
                Wreck(light, dark, bones, hot, at, q, 6f, 7f, length, taper, seed);
                Topside(light, dark, at, q, 6f, 7f, length);
                for (int k = 0; k < 2; k++) salvo.Add(Lit(end, at + q * new Vector3(0f, 10f, length * (k == 0 ? 0.45f : 0.85f)) + Vector3.back * 7f, 17f, 10f, Color.white, 1f));
            }
            Half(new Vector3(-7f, 1f, 0f), -76f, -13f, 52f, 0.85f, 1010); Half(new Vector3(8f, 3f, 2f), 70f, -9f, 44f, 0.3f, 1016);
            var sun = new Vector3(0.3f, 0.8f, -0.5f);
            Relief(end, light.Done("cruiser"), steel, sun, 0.04f);
            Relief(end, dark.Done("cruiser works"), steel, sun, 0.2f);
            Relief(end, bones.Done("cruiser frames"), steel, sun, 0.34f);
            MeshKit.Child(end, "Edge", hot.Done("cruiser edge"), fire, Vector3.zero, Vector3.zero);
            burst = Lit(end, new Vector3(0f, 2f, 11f), 62f, 46f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the fused ring and the Mirror Field

        /// <summary>Glass one sees through, in the Mirror Field's colours; null where the shader cannot run. It counts as no obstacle, so
        /// whatever is made of it has edges that do. body: how much it hides, faced square on.</summary>
        static Material SeeThrough(float body, float cracks, float size, bool far = false)
        {
            Shader s = Resources.Load<Shader>("Shaders/Glass");
            if (s == null || !s.isSupported) return null;
            var m = new Material(s) { name = "glass" };
            m.SetColor("_Tint", new Color(0.075f, 0.19f, 0.185f));
            m.SetColor("_High", new Color(0.1f, 0.2f, 0.24f));
            m.SetColor("_Line", new Color(0.42f, 0.8f, 0.8f));
            m.SetColor("_Sun", new Color(3.2f, 3.6f, 3.4f));
            m.SetFloat("_Body", body);
            m.SetFloat("_Cracks", cracks);
            m.SetFloat("_Size", size);
            m.SetFloat("_Far", far ? 1f : 0f);
            return m;
        }

        async void FusedRing()
        {
            Material[] glass = { Solid(t => new Color(0.035f, 0.075f, 0.08f), 0.1f, Surface.Ice, 9f), Solid(t => new Color(0.05f, 0.12f, 0.12f), 0.15f, Surface.Ice, 6f), Solid(t => new Color(0.02f, 0.045f, 0.05f), 0.1f) };
            Material skin = SeeThrough(0.05f, 0.25f, 5f), vein = Shine(t => t.Accent * 0.95f), bright = Solid(t => t.Accent * 0.42f, 0.35f);
            Transform g = Node("Fused Ring", Vector3.zero);
            // Bottle glass that ran and set round the hole a reactor burnt: black in its depth, folded where it flowed, drawn out in long points.
            float Hole(float a, float u) => 14.9f + 3.6f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f) + 0.3f * Mathf.Sin(a * 9f + u * 5f) + 0.2f * Mathf.Sin(a * 17f - u * 7f);
            float Edge(float a) => 23f + 21f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 6.5f + 0.7f * Mathf.Sin(a * 2f))), 7f) * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(a * 2.3f + 1f))) + 2f * Mathf.Sin(a * 3f);
            await Slices.Breath;
            Mesh[] made = Bore(Hole, Edge, -5f, 5f, 128, 0.5f, glass.Length, (a, r, face) => face == 0 ? 2 : r < 22f ? 1 : 0);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) { Smooth(made[i]); MeshKit.Child(g, "Glass", made[i], glass[i], Vector3.zero, Vector3.zero); }
            await Slices.Breath;
            if (skin != null)
            {
                // The gloss of it lies over that as a skin of its own, a hand's breadth off.
                Mesh gloss = Bore((a, u) => Hole(a, u) - 0.22f, a => Edge(a) + 0.2f, -5.8f, 5.8f, 128, 0f, 1, (a, r, face) => 0)[0];
                Smooth(-2f, gloss);
                MeshKit.Child(g, "Gloss", gloss, skin, Vector3.zero, Vector3.zero);
            }
            // Threads of light still caught in the folds, broken here and there, and the lip it cooled along.
            Sculpt threads = new Sculpt(), lip = new Sculpt();
            const int round = 128;
            for (int i = 0; i < round; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / round, b = (i + 1) * Tunnel.TwoPi / round;
                for (int k = 0; k < 3; k++)
                {
                    if (Mathf.Sin(a * (2f + k) + k * 2.1f) + 0.5f * Mathf.Sin(a * 7f + k) < 0.15f) continue;
                    float ua = 0.3f + 0.2f * k + 0.05f * Mathf.Sin(a * 3f + k), ub = 0.3f + 0.2f * k + 0.05f * Mathf.Sin(b * 3f + k);
                    threads.Beam(Around(a, Hole(a, ua) - 0.04f, -5f + 10f * ua), Around(b, Hole(b, ub) - 0.04f, -5f + 10f * ub), 0.07f);
                }
                lip.Beam(Around(a, Hole(a, 0f) + 0.1f, -5.2f), Around(b, Hole(b, 0f) + 0.1f, -5.2f), 0.2f);
            }
            await Slices.Breath;
            MeshKit.Child(g, "Threads", threads.Done("glass threads"), vein, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Lip", lip.Done("glass lip"), bright, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>A splinter of a broken sheet: a few long sides and sharp corners, ground thinner along its edges.</summary>
        static void Shard(Sculpt sheet, Sculpt rim, Sculpt back, Vector3 at, Quaternion q, float size, int seed)
        {
            int n = 5 + (int)(3f * Hash(seed, 1028));
            var p = new Vector3[n];
            float slim = 0.45f + 0.5f * Hash(seed, 1029), thick = 0.035f * size + 0.07f;
            for (int k = 0; k < n; k++)
            {
                float a = (k + 0.75f * (Hash(k, seed) - 0.5f)) * Tunnel.TwoPi / n, r = size * (k % 2 == 0 ? 0.95f + 0.75f * Hash(k, seed + 1) : 0.5f + 0.4f * Hash(k, seed + 1));
                p[k] = new Vector3(Mathf.Cos(a) * r * slim, Mathf.Sin(a) * r, 0f);
            }
            Vector3 P(int k, float inset, float z) => at + q * new Vector3(p[k % n].x * inset, p[k % n].y * inset, z);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 way = q * new Vector3(0f, 0f, side), mid = at + way * thick;
                for (int k = 0; k < n; k++)
                {
                    sheet.Face(mid, P(k, 0.9f, side * thick), P(k + 1, 0.9f, side * thick), mid, way);
                    sheet.Face(P(k, 0.9f, side * thick), P(k + 1, 0.9f, side * thick), P(k + 1, 1f, 0f), P(k, 1f, 0f), way * 0.3f + P(k, 1f, 0f) - at);
                }
            }
            for (int k = 0; k < n; k++)
            {
                rim.Beam(P(k, 1f, 0f), P(k + 1, 1f, 0f), 0.05f + 0.008f * size);
                if (back != null) back.Sheet(at, P(k, 0.88f, 0f), P(k + 1, 0.88f, 0f), at);
            }
        }

        async void MirrorField()
        {
            // Clear sheets, and some silvered behind: those show only what is round them. The edges catch the sun.
            Material sheet = SeeThrough(0.13f, 0.6f, 2.6f) ?? Solid(t => t.Rock * 0.3f, 0.12f, Surface.Ice, 11f), silver = Solid(t => t.Background * 0.45f, 0.03f), edge = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.7f) * 0.7f, 0.45f);
            // Long scarps of sheet upon sheet, leaning over one another like slates.
            var scarps = new Transform[3];
            for (int n = 0; n < scarps.Length; n++)
            {
                await Slices.Breath;
                int salt = 1030 + n * 12;
                scarps[n] = Model("Mirror Scarp", of =>
                {
                    for (int i = 0; i < 24; i++)
                    {
                        float z = -18f + 1.6f * i, y = 11f * (Hash(i, salt) - 0.5f) + 5f * Mathf.Sin(i * 0.5f + salt), big = 2.2f + 5.4f * Mathf.Pow(Hash(i, salt + 5), 1.4f);
                        Shard(of(sheet), of(edge), i % 3 == 1 ? of(silver) : null, new Vector3(9f + 3.4f * Hash(i, salt + 1), y, z), Quaternion.Euler(34f * (Hash(i, salt + 2) - 0.5f), 48f + 34f * Hash(i, salt + 3), 180f * Hash(i, salt + 4)), big, salt * 7 + i);
                    }
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Flank(Pick(scarps, i), i * 2.4f + 0.2f, i % 3 == 0 ? 13.8f : 17f + 9f * Hash(i, 1070), (i + 0.5f) * Span / 9f, 0.95f + 0.45f * Hash(i, 1071));
            var loose = new Transform[6];
            await Slices.Breath;
            for (int n = 0; n < loose.Length; n++) { int seed = 1074 + n * 3; bool backed = n % 3 == 2; loose[n] = Model("Loose Mirror", of => Shard(of(sheet), of(edge), backed ? of(silver) : null, Vector3.zero, Quaternion.identity, 3f, seed)); }
            await Slices.Breath;
            for (int i = 0; i < 34; i++)
                Adrift(Pick(loose, i), i * 2.4f + 0.9f, 13.6f + 17f * Hash(i, 1090) * Hash(i, 1091), (i + Hash(i, 1092)) * Span / 34f, 0.35f + 0.9f * Hash(i, 1093) * Hash(i, 1094), new Vector3(Hash(i, 1095), Hash(i, 1096), Hash(i, 1097)) * 360f, (new Vector3(Hash(i, 1098), Hash(i, 1099), Hash(i, 1100)) - Vector3.one * 0.5f) * 44f);
            Specks(80, Shine(t => t.Accent * 0.95f), new Vector3(0.09f, 0.05f, 0.01f), new Vector3(150f, 90f, 0f), 30f, 1f, 1102);
        }

        /// <summary>The landmark of the Mirror Field: the sun standing in the hole of a shattered lens.</summary>
        Transform Lens()
        {
            Transform end = Node("Shattered Lens", Vector3.zero);
            Material[] tones = Tones(4, t => Color.Lerp(t.Fog, t.Accent, 0.12f), t => Color.Lerp(t.Rock, t.Accent, 0.7f) * 0.95f, 1.2f);
            Material clear = SeeThrough(0.1f, 0.35f, 6f, true);
            Sculpt sheet = new Sculpt(), lines = new Sculpt();
            for (int ring = 0; ring < 4; ring++)
            {
                int many = 15 + 7 * ring;
                for (int i = 0; i < many; i++)
                {
                    // The outer courses have lost more of it, and what is left has slipped and tipped.
                    if (Hash(i, 1110 + ring) < 0.08f + 0.15f * ring) continue;
                    float half = Mathf.PI / many * (0.9f + 0.08f * Hash(i, 1112)), mid = (i + 0.5f * (ring % 2)) * Tunnel.TwoPi / many, r0 = 13f + 7.6f * ring, r1 = r0 + 7f, slip = 1.3f * ring * Hash(i, 1116 + ring);
                    Vector3 centre = Around(mid, (r0 + r1) * 0.5f + slip, 4f + 4f * (Hash(i, 1119 + ring) - 0.5f));
                    Quaternion tip = Quaternion.Euler((14f + 10f * ring) * (Hash(i, 1122 + ring) - 0.5f), (14f + 10f * ring) * (Hash(i, 1126 + ring) - 0.5f), 5f * ring * (Hash(i, 1130 + ring) - 0.5f));
                    Vector3 flat = Around(mid, (r0 + r1) * 0.5f, 0f);
                    Vector3 P(float a, float r) => centre + tip * (Around(mid + a * half, r, 0f) - flat);
                    // Whole ones are curved wedges; the rest broke across.
                    bool whole = Hash(i, 1134 + ring) > 0.18f + 0.2f * ring;
                    float cutA = whole ? r1 : Mathf.Lerp(r0, r1, 0.3f + 0.6f * Hash(i, 1138)), cutB = whole ? r1 : Mathf.Lerp(r0, r1, 0.3f + 0.6f * Hash(i, 1139));
                    Vector3[] p = { P(-1f, r0), P(0f, r0), P(1f, r0), P(1f, cutB), P(0f, whole ? r1 : (cutA + cutB) * 0.5f + 1.4f), P(-1f, cutA) };
                    sheet.Face(p[0], p[1], p[4], p[5], Vector3.back).Face(p[1], p[2], p[3], p[4], Vector3.back);
                    for (int k = 0; k < 6; k++) lines.Beam(p[k], p[(k + 1) % 6], 0.2f);
                }
            }
            Relief(end, lines.Done("lens edges"), tones, new Vector3(0.25f, 0.45f, -0.5f), 0.08f);
            if (clear != null) lens = MeshKit.Child(end, "Glass", sheet.Done("lens"), clear, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            glare = Lit(end, new Vector3(0f, 0f, 11f), 128f, 116f, Color.white, 1f);
            star = Lit(end, new Vector3(0f, 0f, 10f), 30f, 30f, Color.white, 1f);
            return end;
        }
    }
}
