using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 11 (RSG-T253): the war over the crystal field, in three districts. The Shoals are living crystal grown over rock, a split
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
        MeshRenderer burst, star, glare;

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
                    Look.Fade(salvo[i], (i % 2 == 0 ? Hask : Flame) * (1.5f * k), Color.black, 0.999f);
                }
                Look.Fade(burst, Flame * ((0.55f + 0.18f * Mathf.PerlinNoise(Clock * 5f, 1f)) * s), Color.black, 0.999f);
            }
            if (Marked == mirrors)
            {
                s = Sight(mirrors);
                Look.Fade(star, new Color(0.9f, 1f, 1f) * (0.95f * s), Color.black, 0.999f);
                Look.Fade(glare, new Color(0.6f, 0.95f, 1f) * ((0.4f + 0.04f * Mathf.Sin(Clock * 0.7f)) * s), Color.black, 0.999f);
            }
        }

        /// <summary>One six-sided crystal, from its root to its point.</summary>
        static void Crystal(Sculpt s, Vector3 root, Vector3 tip, float r)
            => s.Tube(new[] { root, Vector3.Lerp(root, tip, 0.8f), tip }, new[] { r * 0.72f, r, 0f }, 6);

        // ---------------------------------------------------------------- the Crystal Shoals

        void Shoals()
        {
            Material[] glass =
            {
                Solid(t => t.Rock * 0.34f, 0.35f, Surface.Ice, 4f), Solid(t => t.Rock * 0.62f, 0.4f, Surface.Ice, 4f), Solid(t => Color.Lerp(t.Rock, t.Accent, 0.7f) * 0.62f, 0.5f, Surface.Ice, 4f)
            };
            Material stone = Solid(t => Color.Lerp(t.Rock, Color.gray, 0.4f) * 0.24f, 0.05f, Surface.Rock, 9f);
            var reefs = new Transform[4];
            for (int n = 0; n < reefs.Length; n++)
            {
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
            for (int i = 0; i < 13; i++) Flank(Pick(reefs, i), i * 2.4f + 0.3f, i % 4 == 0 ? 13.6f : 17f + 12f * Hash(i, 890), (i + 0.5f) * Span / 13f, 0.85f + 0.6f * Hash(i, 891));

            // Broken off and drifting: single points and stars of them.
            var loose = new Transform[4];
            for (int n = 0; n < loose.Length; n++)
            {
                int kind = n;
                loose[n] = Model("Loose Crystal", of =>
                {
                    if (kind < 2) { of(glass[kind]).Tube(new[] { new Vector3(0f, -3f, 0f), new Vector3(0f, -2f, 0f), new Vector3(0f, 2.2f, 0f), new Vector3(0.2f, 3.6f, 0f) }, new[] { 0f, 0.9f, 1f, 0f }, 6); return; }
                    for (int i = 0; i < 9; i++) Crystal(of(glass[i % 3 == 0 ? 2 : kind - 2]), Vector3.zero, new Vector3(Hash(i, 893 + kind) - 0.5f, Hash(i, 895 + kind) - 0.5f, Hash(i, 897 + kind) - 0.5f).normalized * (2.2f + 2f * Hash(i, 899)), 0.6f);
                });
            }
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
        void TornHull()
        {
            Material skin = Solid(t => t.Rock * 0.42f, 0.06f, Surface.Plate, 7f), belt = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 5f), lining = Solid(t => t.Rock * 0.15f, 0.05f, Surface.Plate, 4f), rib = Solid(t => t.Rock * 0.3f, 0.05f), hot = Shine(t => t.Accent * 1.25f);
            for (int n = -1; n <= 1; n++)
            {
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

        void WreckLine()
        {
            Material ember = Shine(t => t.Accent * 1.2f), bones = Solid(t => t.Rock * 0.2f, 0.05f);
            Material[] red = { Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.2f, 0.17f), 0.6f) * 0.5f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 4f) };
            Material[] blue = { Solid(t => Color.Lerp(t.Rock, new Color(0.24f, 0.4f, 0.62f), 0.6f) * 0.56f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.26f, 0.05f, Surface.Plate, 4f) };
            var hulls = new Transform[4];
            for (int n = 0; n < hulls.Length; n++)
            {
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
                float a = i * 2.4f + 0.7f, z = (i + 0.5f) * Span / 12f, size = 0.62f + 0.4f * Hash(i, 966);
                if (i % 2 == 0) Flank(Pick(hulls, i), a, 15f + 6f * Hash(i, 965), z, size);
                else Adrift(Pick(hulls, i), a, 14f, z, size, new Vector3(50f * (Hash(i, 967) - 0.5f), 360f * Hash(i, 968), 360f * Hash(i, 969)), new Vector3(1.2f, 2f, 1.6f) * (Hash(i, 970) - 0.5f) * 4f);
            }

            // Keels stripped to the frames, standing along the way like a rib cage.
            var ribs = new Transform[2];
            for (int n = 0; n < ribs.Length; n++)
            {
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
            for (int i = 0; i < 5; i++) Flank(Pick(ribs, i), 0.8f + i * 1.9f, 14f + 5f * Hash(i, 980), (i + 0.2f) * Span / 5f, 1f + 0.3f * Hash(i, 981));

            // Plate, frames and barrels, thick along the lane.
            var scrap = new Transform[5];
            for (int n = 0; n < scrap.Length; n++)
            {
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

        void FusedRing()
        {
            Material[] glass = { Solid(t => t.Rock * 0.22f, 0.2f, Surface.Ice, 7f), Solid(t => t.Rock * 0.42f, 0.25f, Surface.Ice, 7f), Solid(t => t.Rock * 0.75f, 0.3f, Surface.Ice, 7f), Solid(t => t.Accent * 0.75f, 0.55f) };
            Transform g = Node("Fused Ring", Vector3.zero);
            // Glass that ran and set round the hole a reactor burnt: smooth within, its outer edge drawn out in long points.
            Mesh[] made = Bore((a, u) => 14.6f + 3.4f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f), a => 23f + 20f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 6.5f + 0.7f * Mathf.Sin(a * 2f))), 7f) + 2f * Mathf.Sin(a * 3f),
                -5f, 5f, 104, 0f, glass.Length, (a, r, face) => face == 0 ? 3 : r < 19f ? 2 : r < 23f ? 1 : 0);
            for (int i = 0; i < made.Length; i++) if (made[i] != null) { Smooth(made[i]); MeshKit.Child(g, "Glass", made[i], glass[i], Vector3.zero, Vector3.zero); }
            Portal(g);
        }

        void MirrorField()
        {
            // Bright faces, dark backs: the field flashes as it goes by.
            Material face = Solid(t => Color.Lerp(t.Rock, Color.white, 0.35f) * 0.85f, 0.32f, Surface.Ice, 11f), shade = Solid(t => t.Rock * 0.45f, 0.16f, Surface.Ice, 11f), back = Solid(t => t.Background * 1.5f, 0.05f, Surface.Plate, 9f), edge = Shine(t => t.Accent * 1.15f);
            void Shard(Func<Material, Sculpt> of, Material front, Vector3 at, Quaternion q, float size, int seed)
            {
                const int n = 6;
                var p = new Vector3[n];
                for (int k = 0; k < n; k++) { float a = (k + 0.7f * (Hash(k, seed) - 0.5f)) * Tunnel.TwoPi / n, r = size * (0.5f + 0.75f * Hash(k, seed + 1)); p[k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 1.35f, 0f); }
                Vector3 thick = q * new Vector3(0f, 0f, 0.05f * size + 0.1f);
                for (int k = 0; k < n; k++) p[k] = at + q * p[k];
                for (int k = 1; k + 2 < n; k += 2)
                {
                    of(front).Face(p[0], p[k], p[k + 1], p[k + 2], q * Vector3.back);
                    of(back).Face(p[0] + thick, p[k] + thick, p[k + 1] + thick, p[k + 2] + thick, q * Vector3.forward);
                }
                for (int k = 0; k < n; k++) { int m = (k + 1) % n; of(k == 1 ? edge : shade).Face(p[k], p[m], p[m] + thick, p[k] + thick, (p[k] + p[m]) * 0.5f - at); }
            }
            // Long scarps of sheet upon sheet, leaning over one another like slates.
            var scarps = new Transform[3];
            for (int n = 0; n < scarps.Length; n++)
            {
                int salt = 1030 + n * 12;
                scarps[n] = Model("Mirror Scarp", of =>
                {
                    for (int i = 0; i < 20; i++)
                    {
                        float z = -18f + 1.9f * i, y = 9f * (Hash(i, salt) - 0.5f) + 5f * Mathf.Sin(i * 0.5f + salt);
                        Shard(of, i % 3 == 1 ? shade : face, new Vector3(9f + 2.4f * Hash(i, salt + 1), y, z), Quaternion.Euler(16f * (Hash(i, salt + 2) - 0.5f), 62f + 14f * Hash(i, salt + 3), 90f * Hash(i, salt + 4)), 5f + 3.4f * Hash(i, salt + 5), salt + 6 + i % 4);
                    }
                });
            }
            for (int i = 0; i < 9; i++) Flank(Pick(scarps, i), i * 2.4f + 0.2f, i % 3 == 0 ? 13.8f : 17f + 9f * Hash(i, 1070), (i + 0.5f) * Span / 9f, 0.95f + 0.45f * Hash(i, 1071));
            var loose = new Transform[4];
            for (int n = 0; n < loose.Length; n++) { int seed = 1074 + n * 3; loose[n] = Model("Loose Mirror", of => Shard(of, face, Vector3.zero, Quaternion.identity, 3f, seed)); }
            for (int i = 0; i < 34; i++)
                Adrift(Pick(loose, i), i * 2.4f + 0.9f, 13.6f + 17f * Hash(i, 1090) * Hash(i, 1091), (i + Hash(i, 1092)) * Span / 34f, 0.35f + 0.9f * Hash(i, 1093) * Hash(i, 1094), new Vector3(Hash(i, 1095), Hash(i, 1096), Hash(i, 1097)) * 360f, (new Vector3(Hash(i, 1098), Hash(i, 1099), Hash(i, 1100)) - Vector3.one * 0.5f) * 44f);
            Specks(80, Shine(t => t.Accent * 0.95f), new Vector3(0.09f, 0.05f, 0.01f), new Vector3(150f, 90f, 0f), 30f, 1f, 1102);
        }

        /// <summary>The landmark of the Mirror Field: the sun standing in the hole of a shattered lens.</summary>
        Transform Lens()
        {
            Transform end = Node("Shattered Lens", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 1.1f, t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 1.05f, 1.2f);
            var s = new Sculpt();
            for (int ring = 0; ring < 3; ring++)
            {
                int many = 11 + 5 * ring;
                for (int i = 0; i < many; i++)
                {
                    // The outer courses have lost more of it, and what is left has slipped.
                    if (Hash(i, 1110 + ring) < 0.12f + 0.2f * ring) continue;
                    float a0 = (i + 0.05f) * Tunnel.TwoPi / many, a1 = (i + 0.93f) * Tunnel.TwoPi / many, r0 = 15f + 10.5f * ring, r1 = r0 + 9f + 4f * Hash(i, 1113 + ring), slip = 1.6f * ring * Hash(i, 1116 + ring), z = 3f + 5f * (Hash(i, 1119 + ring) - 0.5f);
                    float tilt = 5f * (Hash(i, 1122 + ring) - 0.5f);
                    Vector3 P(float a, float r, float d) => new Vector3(Mathf.Cos(a) * (r + slip), Mathf.Sin(a) * (r + slip) * 0.94f, z + d);
                    s.Face(P(a0, r0, tilt), P(a1, r0, -tilt), P(a1, r1 - 2f * Hash(i, 1125), -tilt * 0.4f), P((a0 + a1) * 0.5f, r1 + 2f, tilt), Vector3.back);
                    s.Face(P(a0, r0, tilt), P((a0 + a1) * 0.5f, r1 + 2f, tilt), P(a0, r1 - 1.5f, tilt * 1.4f), P(a0, (r0 + r1) * 0.5f, tilt), Vector3.back);
                }
            }
            Relief(end, s.Done("lens"), tones, new Vector3(0.25f, 0.45f, -0.5f), 0.12f);
            glare = Lit(end, new Vector3(0f, 0f, 9f), 128f, 116f, Color.white, 1f);
            star = Lit(end, new Vector3(0f, 0f, 8f), 30f, 30f, Color.white, 1f);
            return end;
        }
    }
}
