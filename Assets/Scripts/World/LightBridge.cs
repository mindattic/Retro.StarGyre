using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 95 (RSG-T281): the bridge of light over the great hole, laid for a fleet that never came, in three districts. The Abutment is
    /// its near end, towers of pale plate with the lamps in them that throw the bridge. Past the toll gate is the Span: ribs hung over
    /// nothing, and between them a road of light that is there one beat in two and shows where it will be before it is. Through the
    /// harbour gate is the Empty Harbour in the middle of it: berths for a hundred ships, every lamp still lit, and no ship.
    /// </summary>
    public sealed class LightBridge : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<LightBridge>(Scenery.LightBridge, new Biome
        {
            Stars = true, FogStart = 44f, FogEnd = 180f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 14f,
            Round = new Surrounds.Place { Banks = 24, Thick = 0.22f, Size = 44f, Tint = 0.08f, From = 190f, To = 350f }
        });

        const float Beat = 2.4f;        // there, and not there
        static readonly int ShowId = Shader.PropertyToID("_Show");
        static readonly Color Candle = new Color(1f, 0.9f, 0.62f), Pale = new Color(0.62f, 0.8f, 1f);
        District abutment, span, harbour;
        readonly Material[] road = new Material[2], kerb = new Material[2];
        readonly List<(MeshRenderer R, int Phase, Item It)> throwers = new List<(MeshRenderer, int, Item)>();
        MeshRenderer rise, rim, far;

        protected override District[] Course() => new[]
        {
            abutment = new District
            {
                Name = "The Abutment",
                Look = t =>
                {
                    t.Rock = new Color(0.58f, 0.62f, 0.7f); t.Accent = new Color(1f, 0.93f, 0.7f);
                    t.Fog = new Color(0.12f, 0.165f, 0.26f); t.Background = new Color(0.035f, 0.052f, 0.1f); t.FogStart = 42f; t.FogEnd = 176f;
                },
                Build = Abutment, Mark = RisingRoad, Up = 2f
            },
            span = new District
            {
                Name = "The Span", From = 0.28f,
                Look = t =>
                {
                    t.Rock = new Color(0.52f, 0.58f, 0.7f); t.Accent = new Color(0.86f, 0.94f, 1f);
                    t.Fog = new Color(0.055f, 0.08f, 0.15f); t.Background = new Color(0.013f, 0.02f, 0.045f); t.FogStart = 46f; t.FogEnd = 182f;
                },
                Air = new Surrounds.Place { Banks = 14, Thick = 0.14f, Size = 50f, Tint = 0.06f, From = 200f, To = 340f },
                Build = Road, Mark = GreatHole, Gate = TollGate, Up = -5f
            },
            harbour = new District
            {
                Name = "The Empty Harbour", From = 0.6f,
                Look = t =>
                {
                    t.Rock = new Color(0.45f, 0.5f, 0.6f); t.Accent = new Color(1f, 0.86f, 0.56f);
                    t.Fog = new Color(0.07f, 0.09f, 0.135f); t.Background = new Color(0.02f, 0.027f, 0.046f); t.FogStart = 42f; t.FogEnd = 174f;
                },
                Build = Harbour, Mark = Slips, Gate = HarbourGate, Up = 5f
            }
        };

        protected override void Live(float dt, float speed)
        {
            for (int k = 0; k < 2; k++)
            {
                // Each half of it is there one beat in two. A little before, its edges are.
                float u = Mathf.Repeat(Clock / Beat + k * 0.5f, 1f), there = Ease(0f, 0.04f, u) * Ease(0.54f, 0.47f, u), soon = Ease(0.8f, 0.98f, u);
                if (road[k] != null) road[k].SetFloat(ShowId, Mathf.Max(there, 0.12f * soon));
                if (kerb[k] != null) kerb[k].SetFloat(ShowId, Mathf.Max(0.05f, Mathf.Max(there, 0.75f * soon)));
            }
            foreach (var l in throwers)
            {
                if (!l.It.T.gameObject.activeSelf) continue;
                float u = Mathf.Repeat(Clock / Beat + l.Phase * 0.5f, 1f), on = Mathf.Max(Ease(0.8f, 0.98f, u), Ease(0.54f, 0.47f, u));
                Look.Fade(l.R, Pale * ((0.12f + 0.55f * on) * Ease(135f, 85f, l.It.Pos.z)), Color.black, 0.999f);
            }
            if (Marked == abutment) Look.Fade(rise, Pale * ((0.27f + 0.03f * Mathf.Sin(Clock * 0.8f)) * Thinned * Sight(abutment)), Color.black, 0.999f);
            if (Marked == span) Look.Fade(rim, new Color(0.7f, 0.84f, 1f) * (0.24f * Thinned * Sight(span)), Color.black, 0.999f);
            if (Marked == harbour) Look.Fade(far, new Color(0.45f, 0.6f, 0.9f) * (0.12f * Thinned * Sight(harbour)), Color.black, 0.999f);
        }

        // ---------------------------------------------------------------- the builders' work

        /// <summary>Light that has been made into something: seen through square on, bright where it is seen along. Null where the shader can't run.</summary>
        static Material Woven(Color c, float body, float line)
        {
            Shader s = Resources.Load<Shader>("Shaders/Glass");
            if (s == null || !s.isSupported) return null;
            var m = new Material(s) { name = "woven light" };
            m.SetColor("_Tint", c);
            m.SetColor("_High", c * 0.3f);
            m.SetColor("_Line", c * line);
            m.SetColor("_Sun", Color.black);
            m.SetFloat("_Body", body);
            m.SetFloat("_Cracks", 0f);
            return m;
        }

        /// <summary>
        /// A tower of theirs, its foot at foot and q's y up it: eight-sided, stepped in as it goes, with deep channels up the faces, a
        /// lit seam in some of them, and a collar at every step.
        /// </summary>
        static void Tower(Sculpt pale, Sculpt dark, Sculpt lamp, Vector3 foot, Quaternion q, float wide, float tall, int steps, int seed)
        {
            for (int k = 0; k < steps; k++)
            {
                float y0 = tall * k / steps, y1 = tall * (k + 1f) / steps, r = wide * 0.5f * (1f - 0.62f * k / steps), top = r * 0.9f;
                Vector3 P(float a, float rr, float y) => foot + q * new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr);
                dark.Tube(new[] { foot + q * new Vector3(0f, y0, 0f), foot + q * new Vector3(0f, y1, 0f) }, new[] { r * 0.86f, top * 0.86f }, 8);
                for (int f = 0; f < 8; f++)
                {
                    // Plates over the corners of the core; what is left between them is the channel.
                    float a = f * Mathf.PI / 4f, h = 0.27f;
                    pale.Face(P(a - h, r * 1.02f, y0), P(a + h, r * 1.02f, y0), P(a + h, top * 1.02f, y1), P(a - h, top * 1.02f, y1), q * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                    for (int e = -1; e <= 1; e += 2) pale.Face(P(a + e * h, r * 1.02f, y0), P(a + e * h, r * 0.8f, y0), P(a + e * h, top * 0.8f, y1), P(a + e * h, top * 1.02f, y1), q * new Vector3(-Mathf.Sin(a) * e, 0f, Mathf.Cos(a) * e));
                    if (Hash(f + k * 8, seed) > 0.72f) { float m = a + Mathf.PI / 8f; lamp.Beam(P(m, r * 0.84f, Mathf.Lerp(y0, y1, 0.16f)), P(m, top * 0.84f, Mathf.Lerp(y0, y1, 0.8f)), 0.05f * r + 0.06f); }
                }
                pale.Tube(new[] { foot + q * new Vector3(0f, y1 - 0.05f * tall / steps, 0f), foot + q * new Vector3(0f, y1, 0f), foot + q * new Vector3(0f, y1 + 0.05f * tall / steps, 0f) }, new[] { top * 1.05f, top * 1.13f, top * 0.8f }, 8);
            }
        }

        Material Plate(float how, float tile = 7f) => Solid(t => t.Rock * how, 0.08f, Surface.Plate, tile);
        Material Lamps(float how = 1.2f) => Shine(t => t.Accent * how);

        // ---------------------------------------------------------------- the Abutment

        void Abutment()
        {
            Material pale = Plate(0.6f), dark = Plate(0.22f, 5f), lamp = Lamps();
            var towers = new Transform[3];
            for (int n = 0; n < towers.Length; n++)
            {
                int salt = 2400 + n * 5, kind = n;
                towers[n] = Model("Anchor Tower", of =>
                {
                    Tower(of(pale), of(dark), of(lamp), new Vector3(9f, -48f, 0f), Quaternion.identity, 15f, 66f + 12f * kind, 5, salt);
                    for (int k = 0; k < 3; k++) Tower(of(pale), of(dark), of(lamp), new Vector3(16f + 3f * k, -48f, (k - 1) * 10f), Quaternion.identity, 8f, 38f + 9f * Hash(k, salt), 3, salt + k);
                    // The eye that throws the road, held out over the way on an arm.
                    of(dark).Box(new Vector3(4f, 1f, 0f), new Vector3(9f, 2.4f, 3.4f)).Tube(new[] { new Vector3(0.6f, 1f, 0f), new Vector3(-1.4f, 0.4f, 0f) }, new[] { 2.3f, 1.7f }, 12);
                    of(lamp).Tube(new[] { new Vector3(-1.38f, 0.41f, 0f), new Vector3(-1.5f, 0.37f, 0f) }, new[] { 1.1f, 1f }, 12);
                });
            }
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 * 2f - 1f;
                Item it = Beside(Pick(towers, i), side, 2f + 5f * Hash(i, 2415), 15f + 5f * Hash(i, 2416), (i / 2 + 0.25f * (i % 2)) * Span / 5f);
                throwers.Add((Part(it.T, "Eye", Look.HaloCard, Look.Halo(Color.white, 1f), new Vector3(-1.8f, 0.3f, -1.6f), Vector3.zero, new Vector3(11f, 11f, 1f)).GetComponent<MeshRenderer>(), i % 2, it));
            }

            // Its works: terraces under the way, stepped, with the conduits that feed the towers.
            const float period = Span * 0.25f;
            Transform deck = Node("Terraces", Vector3.zero);
            Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < 5; k++)
                {
                    float x = e * (6f + 8.4f * k), y = -21f - 1.5f * (4 - k) + 3.4f * Mathf.Max(0, k - 2);
                    a.Box(new Vector3(x, y - 6f, period * 0.5f), new Vector3(8f, 12f, period * 0.982f));
                    b.Box(new Vector3(x + e * 4.2f, y - 6.6f, period * 0.5f), new Vector3(0.6f, 11f, period));
                    for (int j = 0; j < 4; j++) b.Box(new Vector3(x, y + 0.12f, period * (0.125f + 0.25f * j)), new Vector3(5.6f, 0.3f, period * 0.19f));
                    if (k % 2 == 1) for (int j = 0; j < 3; j++) c.Box(new Vector3(x - e * 3.7f, y + 0.2f, period * (0.17f + 0.33f * j)), new Vector3(0.2f, 0.16f, 3f));
                }
            for (int j = 0; j < 3; j++) b.Tube(new[] { new Vector3((j - 1) * 1.5f, -25.6f, 0f), new Vector3((j - 1) * 1.5f, -25.6f, period) }, new[] { 0.6f, 0.6f }, 9);
            Part(deck, "Terraces", a.Done("terraces"), pale, Vector3.zero, Vector3.zero, Vector3.one);
            Part(deck, "Joints", b.Done("joints"), dark, Vector3.zero, Vector3.zero, Vector3.one);
            Part(deck, "Lamps", c.Done("lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            Strew(deck, period);

            // Overhead, the stays from tower to tower, and a crossing beam now and then.
            Transform beam = Model("Crossing Beam", of =>
            {
                for (int e = -1; e <= 1; e += 2) of(pale).Box(new Vector3(0f, 0f, e * 2.6f), new Vector3(58f, 2.2f, 1.2f));
                of(dark).Box(new Vector3(0f, 0.2f, 0f), new Vector3(56f, 1.2f, 4.6f));
                for (int k = 0; k < 12; k++) of(k % 3 == 1 ? lamp : dark).Box(new Vector3(-25f + 4.55f * k, -1.2f, 0f), new Vector3(k % 3 == 1 ? 1.4f : 2.8f, 0.24f, k % 3 == 1 ? 0.4f : 3f));
            });
            var one = new[] { beam };
            for (int i = 0; i < 5; i++) Aim(Stream(Pick(one, i), new Vector3(0f, 19f + 5f * Hash(i, 2430), Back + (i + 0.6f) * Span / 5f)));
        }

        /// <summary>The landmark of the Abutment: the last two towers, and the road leaving from between them, up and over and out of sight.</summary>
        Transform RisingRoad()
        {
            Transform end = Node("Rising Road", Vector3.zero);
            Material steel = Ramp(t => Color.Lerp(t.Background, t.Fog, 0.4f), t => t.Fog, t => Color.Lerp(t.Fog, t.Rock, 0.5f), t => t.Rock * 1.05f);
            Material lamp = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.9f)), light = Ramp(t => Color.Lerp(t.Background, t.Fog, 0.9f), t => Color.Lerp(t.Fog, Pale, 0.25f), t => Color.Lerp(t.Fog, Pale, 0.6f), t => Pale * 1.05f);
            Sculpt pale = new Sculpt(), dark = new Sculpt(), lit = new Sculpt(), planks = new Sculpt();
            for (int e = -1; e <= 1; e += 2)
            {
                Tower(pale, dark, lit, new Vector3(e * 38f, -56f, 0f), Quaternion.identity, 25f, 112f, 6, 2440 + e);
                Tower(pale, dark, lit, new Vector3(e * 68f, -56f, 10f), Quaternion.identity, 21f, 78f, 5, 2442 + e);
                pale.Box(new Vector3(e * 30f, -20f, -2f), new Vector3(26f, 5f, 13f));
            }
            var sun = new Vector3(-0.45f, 0.6f, -0.5f);
            Painted(end, pale.Done("towers"), steel, sun);
            Painted(end, dark.Done("tower works"), steel, sun, 0.28f);
            MeshKit.Child(end, "Lamps", lit.Done("tower lamps"), lamp, Vector3.zero, Vector3.zero);
            // The road, bay by bay, each narrower than the last.
            const int bays = 26;
            Vector3 At(float u, float x) => new Vector3(x * Mathf.Lerp(23f, 0.9f, Mathf.Pow(u, 0.55f)) + 7f * u * u, -19f + 46f * Mathf.Sin(Mathf.Pow(u, 0.6f) * 1.9f), 2f + 24f * u);
            for (int i = 0; i < bays; i++)
            {
                float u = i / (float)bays, w = (i + 0.74f) / bays;
                planks.Face(At(u, -1f), At(u, 1f), At(w, 1f), At(w, -1f), Vector3.back + Vector3.up);
            }
            Modelling.Shade(end, planks.Done("far road"), light, (v, n) => 0.34f + 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Sin(v.x * 0.35f)), 6f) + 0.3f * Ease(10f, 27f, v.z));
            for (int e = -1; e <= 1; e += 2)
            {
                var edge = new Sculpt();
                for (int i = 0; i < 60; i++) edge.Beam(At(i / 60f, e), At((i + 1) / 60f, e), Mathf.Lerp(0.8f, 0.16f, Mathf.Pow(i / 60f, 0.6f)));
                MeshKit.Child(end, "Kerb", edge.Done("far kerb"), lamp, Vector3.zero, Vector3.zero);
            }
            rise = Lit(end, new Vector3(5f, 18f, 22f), 100f, 56f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the toll gate and the Span

        /// <summary>The way in: a frame of theirs as tall as a street, set across the road, its leaves folded back into it.</summary>
        void TollGate()
        {
            Material pale = Plate(0.62f), dark = Plate(0.2f, 5f), lamp = Lamps(1.3f);
            Portal(Model("Toll Gate", of =>
            {
                const int sides = 8;
                Vector3 C(int i, float r, float z) => Around((i + 0.5f) * Tunnel.TwoPi / sides, r, z);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 way = Around((i + 1f) * Tunnel.TwoPi / sides, 1f, 0f);
                    // Three frames, one within the other, each standing farther back.
                    for (int k = 0; k < 3; k++)
                    {
                        float r0 = 17f + 6f * k, r1 = r0 + 5f, z0 = -5f + 2.6f * k, z1 = 4f;
                        Sculpt on = of(k == 1 ? dark : pale);
                        on.Face(C(i, r0, z0), C(i + 1, r0, z0), C(i + 1, r1, z0), C(i, r1, z0), Vector3.back).Face(C(i, r0, z0), C(i + 1, r0, z0), C(i + 1, r0, z1), C(i, r0, z1), -way).Face(C(i, r1, z0), C(i + 1, r1, z0), C(i + 1, r1, z1), C(i, r1, z1), way).Face(C(i, r0, z1), C(i + 1, r0, z1), C(i + 1, r1, z1), C(i, r1, z1), Vector3.forward);
                    }
                    Quaternion q = Quaternion.LookRotation(Vector3.forward, way);
                    Vector3 mid = (C(i, 17f, 0f) + C(i + 1, 17f, 0f)) * 0.5f;
                    // The leaf of this side, drawn up into its slot, and a lamp at each corner.
                    of(dark).Box(mid + way * 1.2f + Vector3.back * 5.4f, new Vector3(9.4f, 2.6f, 0.9f), q).Box(mid + way * 0.2f + Vector3.back * 5.4f, new Vector3(6f, 1f, 0.6f), q);
                    of(pale).Box(C(i, 25f, -4.4f), new Vector3(3.2f, 13f, 4.4f), Quaternion.LookRotation(Vector3.forward, C(i, 1f, 0f)));
                    of(lamp).Beam(C(i, 19.4f, -6.75f), C(i, 29.6f, -6.75f), 0.34f);
                }
                for (int e = -1; e <= 1; e += 2) Tower(of(pale), of(dark), of(lamp), new Vector3(e * 41f, -58f, 0f), Quaternion.identity, 17f, 100f, 6, 2460 + e);
            }));
        }

        void Road()
        {
            Material pale = Plate(0.56f), dark = Plate(0.2f, 5f), lamp = Lamps();
            for (int k = 0; k < 2; k++)
            {
                road[k] = Woven(new Color(0.3f, 0.46f, 0.72f), 0.16f, 1.3f);
                kerb[k] = Woven(new Color(0.95f, 1.15f, 1.4f), 0.95f, 1f);
            }
            Material still = road[0] == null ? Solid(t => t.Rock * 0.2f, 0.2f) : null;

            // The road: slabs of it in two sets that take turns, with a kerb of brighter light round every one.
            const float period = Span * 0.25f;
            const int bays = 6;
            Transform way = Node("Road of Light", Vector3.zero);
            Sculpt[] slab = { new Sculpt(), new Sculpt() }, edge = { new Sculpt(), new Sculpt() };
            for (int i = 0; i < bays; i++)
                for (int c = -1; c <= 1; c++)
                {
                    int k = (i + c + 2) % 2;
                    float z0 = (i + 0.06f) * period / bays, z1 = (i + 0.94f) * period / bays, x0 = c * 11f - 5.1f, x1 = c * 11f + 5.1f, y = -17.4f + 0.9f * Mathf.Abs(c);
                    float up = 0.9f * Mathf.Abs(c);
                    Vector3 A = new Vector3(x0, y, z0), B = new Vector3(x1, y, z0), C = new Vector3(x1, y, z1), D = new Vector3(x0, y, z1);
                    slab[k].Box((A + C) * 0.5f, new Vector3(x1 - x0, 0.5f, z1 - z0));
                    edge[k].Beam(A, B, 0.2f).Beam(B, C, 0.2f).Beam(C, D, 0.2f).Beam(D, A, 0.2f);
                    // A weave in the slab, along the way.
                    for (int j = 1; j < 4; j++) edge[k].Beam(Vector3.Lerp(A, B, j / 4f), Vector3.Lerp(D, C, j / 4f), 0.05f);
                }
            for (int k = 0; k < 2; k++)
            {
                Part(way, "Slabs", slab[k].Done("slabs of light"), road[k] != null ? road[k] : still, Vector3.zero, Vector3.zero, Vector3.one);
                Part(way, "Kerbs", edge[k].Done("kerbs"), kerb[k] != null ? kerb[k] : lamp, Vector3.zero, Vector3.zero, Vector3.one);
            }
            Strew(way, period);

            // The ribs it is thrown between. Each comes up from under on both sides like a pair of hands, and there is nothing below it.
            Transform rib = Model("Rib", of =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    var p = new Vector3[9]; var r = new float[9];
                    for (int k = 0; k < 9; k++)
                    {
                        float u = k / 8f, a = Mathf.Lerp(-1.57f, 0.72f, u), far = 23.5f + 6.5f * Mathf.Pow(u, 3f);
                        p[k] = new Vector3(e * Mathf.Cos(a) * far, Mathf.Sin(a) * far, 0f); r[k] = Mathf.Lerp(2.3f, 0.7f, u);
                    }
                    of(pale).Tube(p, r, 8, 0.7f);
                    for (int k = 1; k < 8; k++) of(dark).Beam(p[k] + (p[k + 1] - p[k]) * 0.1f, p[k] + (p[k + 1] - p[k]) * 0.75f, r[k] * 1.5f);
                    of(dark).Tube(new[] { p[8], p[8] * 1.02f + new Vector3(0f, 2.4f, 0f), p[8] * 1.02f + new Vector3(0f, 3.4f, 0f) }, new[] { 1.1f, 1.3f, 0.4f }, 8);
                    // Its throwers, set in the inside of it at the height of the road.
                    of(dark).Box(new Vector3(e * 18.6f, -16f, 0f), new Vector3(2.6f, 2f, 3f)); of(lamp).Box(new Vector3(e * 17.25f, -16f, 0f), new Vector3(0.14f, 0.7f, 2f));
                }
                of(pale).Tube(new[] { new Vector3(0f, -22f, 0f), new Vector3(0f, -28f, 0f), new Vector3(0f, -36f, 0f) }, new[] { 3f, 2f, 0f }, 8);
            });
            var ribs = new[] { rib };
            for (int i = 0; i < 8; i++)
            {
                Item it = Aim(Stream(Pick(ribs, i), new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 8f)));
                for (int e = -1; e <= 1; e += 2) throwers.Add((Part(it.T, "Thrower", Look.HaloCard, Look.Halo(Color.white, 1f), new Vector3(e * 16.9f, -16f, -1.7f), Vector3.zero, new Vector3(8f, 6f, 1f)).GetComponent<MeshRenderer>(), i % 2, it));
            }

            // Hung from nothing over the road: long markers, two and two, and a slow fall of what the light is made of.
            Transform mark = Model("Way Marker", of =>
            {
                Tower(of(pale), of(dark), of(lamp), new Vector3(3f, 9f, 0f), Quaternion.Euler(180f, 0f, 0f), 4f, 20f, 4, 2475);
                of(lamp).Lump(new Vector3(3f, -11.6f, 0f), Vector3.one * 0.5f, Quaternion.identity, 0f, 8, 6);
            });
            var marks = new[] { mark };
            for (int i = 0; i < 12; i++) Beside(Pick(marks, i), i % 2 * 2f - 1f, 12f + 3f * (i / 2 % 2), 24f + 6f * (i / 2 % 3), (i / 2 + 0.25f) * Span / 6f);
            Specks(90, Shine(t => Pale * 0.9f), new Vector3(0.04f, 0.04f, 0.3f), Vector3.zero, 34f, 0.9f, 2480);
        }

        /// <summary>The landmark of the Span: what it crosses. A hole wider than the view, terraced down into the dark, and the road going to the far side of it like a thread.</summary>
        Transform GreatHole()
        {
            Transform end = Node("The Great Hole", Vector3.zero);
            Material wall = Ramp(t => t.Background * 0.8f, t => Color.Lerp(t.Background, t.Fog, 0.7f), t => Color.Lerp(t.Fog, t.Rock, 0.3f), t => Color.Lerp(t.Fog, t.Rock, 0.8f));
            Material lamp = Distant(t => Color.Lerp(t.Fog, Candle, 0.75f)), light = Distant(t => Color.Lerp(t.Fog, Pale, 0.85f));
            Quaternion lean = Quaternion.Euler(-19f, 0f, 3f);
            const int around = 96, across = 22;
            // Terraces: every step goes nearly straight down and then in.
            Mesh pit = Modelling.Sheet("pit", around, across, (i, j) =>
            {
                float a = i % around * Tunnel.TwoPi / around, r = 104f - 7.6f * (j / 2) - 1.5f * (j % 2), y = 14f - 6.6f * ((j + 1) / 2) - (j > 16 ? 5f * (j - 16) : 0f);
                float bay = i % 8 < 2 ? 1.6f : 0f;
                return lean * new Vector3(Mathf.Cos(a) * (r + bay), y, Mathf.Sin(a) * (r + bay) * 0.8f);
            }, lean * Vector3.up);
            Modelling.Shade(end, pit, wall, (v, n) =>
            {
                Vector3 p = Quaternion.Inverse(lean) * v;
                float deep = Ease(14f, -62f, p.y);
                return (0.24f + 0.55f * Ease(0.2f, 1f, Vector3.Dot(n, new Vector3(-0.3f, 0.8f, -0.4f).normalized)) + 0.12f * Modelling.Noise(v * 0.2f, 3f)) * (1f - 0.92f * deep);
            });
            Sculpt lit = new Sculpt(), thread = new Sculpt();
            for (int i = 0; i < 240; i++)
            {
                if (Hash(i, 2490) < 0.3f) continue;
                int j = (int)(Hash(i, 2491) * 6f);
                float a = Mathf.Lerp(0.1f, Mathf.PI - 0.1f, Hash(i, 2492)), r = 103f - 7.6f * j;
                lit.Box(lean * new Vector3(Mathf.Cos(a) * r, 14.4f - 6.6f * j, Mathf.Sin(a) * r * 0.8f - 1f), new Vector3(1f + 1.6f * Hash(i, 2493), 0.26f, 0.3f));
            }
            for (int i = 0; i < 44; i++)
            {
                float u = i / 44f, w = (i + 0.7f) / 44f;
                Vector3 P(float at, float e) => lean * new Vector3(e * Mathf.Lerp(7f, 0.5f, at) + 3f * at, 14f + 9f * Mathf.Sin(at * Mathf.PI), Mathf.Lerp(-40f, 82f, at));
                for (int e = -1; e <= 1; e += 2) thread.Beam(P(u, e), P(w, e), Mathf.Lerp(0.5f, 0.14f, u));
                thread.Beam(P(u, -1f), P(u, 1f), Mathf.Lerp(0.3f, 0.1f, u));
            }
            MeshKit.Child(end, "Lamps", lit.Done("pit lamps"), lamp, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Thread", thread.Done("far span"), light, Vector3.zero, Vector3.zero);
            rim = Lit(end, lean * new Vector3(0f, 22f, 84f), 210f, 34f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the harbour gate and the Empty Harbour

        /// <summary>The way in: five great leaves locked round a ring, standing open by the width of one ship.</summary>
        void HarbourGate()
        {
            Material pale = Plate(0.5f, 8f), dark = Plate(0.18f, 5f), mid = Plate(0.32f, 6f), lamp = Lamps(1.2f);
            Portal(Model("Harbour Gate", of =>
            {
                const int leaves = 5, bits = 9;
                for (int n = 0; n < leaves; n++)
                    for (int i = 0; i < bits; i++)
                    {
                        // Each leaf swings in on a curve, overlapping the next like the blades of a shutter.
                        float a = (n + (i + 0.06f) / bits * 0.97f) * Tunnel.TwoPi / leaves, b = (n + (i + 1f) / bits * 0.97f) * Tunnel.TwoPi / leaves, m = (a + b) * 0.5f;
                        float ra = 15f + 5f * Mathf.Pow(i / (float)bits, 1.6f), rb = 15f + 5f * Mathf.Pow((i + 1f) / bits, 1.6f), z = -2f - 1.6f * i / bits;
                        of(pale).Face(Around(a, ra, z), Around(b, rb, z), Around(b, 34f, z), Around(a, 34f, z), Vector3.back).Face(Around(a, ra, 2.4f), Around(b, rb, 2.4f), Around(b, 34f, 2.4f), Around(a, 34f, 2.4f), Vector3.forward);
                        of(dark).Face(Around(a, ra, z), Around(b, rb, z), Around(b, rb, 2.4f), Around(a, ra, 2.4f), -Around(m, 1f, 0f)).Beam(Around(a, ra + 1.2f, z - 0.2f), Around(b, rb + 1.2f, z - 0.2f), 0.7f);
                        if (i % 2 == 0) of(mid).Beam(Around(m, rb + 3f, z - 0.3f), Around(m + 0.05f, 32f, z - 0.3f), 1f);
                        if (i == bits - 1) of(lamp).Beam(Around(b, rb + 1.6f, z - 0.3f), Around(b, 31f, z - 0.3f), 0.26f);
                    }
                const int round = 40;
                for (int i = 0; i < round; i++)
                {
                    float a = i * Tunnel.TwoPi / round, b = (i + 1) * Tunnel.TwoPi / round, m = (a + b) * 0.5f;
                    of(mid).Face(Around(a, 33f, -6f), Around(b, 33f, -6f), Around(b, 46f, -6f), Around(a, 46f, -6f), Vector3.back).Face(Around(a, 33f, -6f), Around(b, 33f, -6f), Around(b, 33f, 3f), Around(a, 33f, 3f), -Around(m, 1f, 0f)).Face(Around(a, 46f, -6f), Around(b, 46f, -6f), Around(b, 46f, 3f), Around(a, 46f, 3f), Around(m, 1f, 0f));
                    if (i % 4 == 0) of(pale).Box(Around(a, 39.5f, -7f), new Vector3(11f, 3f, 2.6f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                    if (i % 4 == 2) of(lamp).Lump(Around(a, 39.5f, -6.4f), Vector3.one * 0.6f, Quaternion.identity, 0f, 8, 6);
                }
            }));
        }

        void Harbour()
        {
            Material pale = Plate(0.52f), dark = Plate(0.18f, 5f), mid = Plate(0.32f, 6f), lamp = Lamps(1.15f);
            // A berth: a quay standing out from the harbour wall, clamps held open round nothing, and the lamps along its edge.
            Transform berth = Model("Berth", of =>
            {
                of(mid).Box(new Vector3(20f, -7f, 0f), new Vector3(36f, 3.6f, 9f)).Box(new Vector3(24f, 9.6f, 0f), new Vector3(28f, 2.4f, 7f));
                of(pale).Box(new Vector3(19f, -5f, 0f), new Vector3(35f, 0.6f, 7.6f)).Box(new Vector3(37f, 1f, 0f), new Vector3(6f, 26f, 20f));
                for (int k = 0; k < 5; k++)
                {
                    float x = 6f + 6.6f * k;
                    of(dark).Beam(new Vector3(x, -9f, -3.6f), new Vector3(x + 6f, -9f, 3.6f), 0.8f).Beam(new Vector3(x + 6f, -9f, -3.6f), new Vector3(x, -9f, 3.6f), 0.8f);
                    for (int e = -1; e <= 1; e += 2) of(lamp).Box(new Vector3(x - 2f, -4.6f, e * 3.5f), new Vector3(1.8f, 0.22f, 0.22f));
                }
                for (int k = 0; k < 3; k++)
                {
                    // Clamps: an arm from above and one from below, and a jaw on each.
                    float x = 8f + 9f * k;
                    var top = new[] { new Vector3(x, 8.6f, 0f), new Vector3(x - 1.6f, 6f, 0f), new Vector3(x - 0.6f, 3.6f, 0f) };
                    of(pale).Tube(top, new[] { 1.1f, 0.9f, 0.7f }, 8); of(dark).Box(top[2], new Vector3(2.6f, 0.9f, 3.4f), Quaternion.Euler(0f, 0f, 12f));
                    var low = new[] { new Vector3(x, -4.8f, 0f), new Vector3(x + 1.4f, -3f, 0f), new Vector3(x + 0.4f, -1.4f, 0f) };
                    of(pale).Tube(low, new[] { 1.1f, 0.9f, 0.7f }, 8); of(dark).Box(low[2], new Vector3(2.6f, 0.9f, 3.4f), Quaternion.Euler(0f, 0f, 12f));
                }
                Tower(of(pale), of(dark), of(lamp), new Vector3(3f, -5f, 0f), Quaternion.identity, 2.6f, 9f, 2, 2510);
            });
            var one = new[] { berth };
            const int bays = 7;
            for (int i = 0; i < bays * 4; i++)
            {
                float side = i % 2 * 2f - 1f;
                bool high = i / 2 % 2 == 1;
                Beside(Pick(one, i), side, high ? 15f : -9f, high ? 19f : 17f, (i / 4 + 0.5f * (i / 2 % 2) + 0.15f * (i % 2)) * Span / bays);
            }

            // Between the rows, a spine below that carries the lines, and hoists overhead with their hooks down.
            const float period = Span * 0.25f;
            Transform spine = Node("Spine", Vector3.zero);
            Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
            a.Box(new Vector3(0f, -23f, period * 0.5f), new Vector3(9f, 3f, period));
            for (int e = -1; e <= 1; e += 2) { b.Tube(new[] { new Vector3(e * 3f, -20.8f, 0f), new Vector3(e * 3f, -20.8f, period) }, new[] { 0.8f, 0.8f }, 10); a.Box(new Vector3(e * 6.6f, -25f, period * 0.5f), new Vector3(5f, 2f, period)); }
            for (int j = 0; j < 6; j++) { b.Box(new Vector3(0f, -21.2f, period * (j + 0.5f) / 6f), new Vector3(10.4f, 0.8f, 1.2f)); if (j % 2 == 0) c.Box(new Vector3(0f, -20.7f, period * (j + 0.5f) / 6f), new Vector3(1.8f, 0.24f, 0.4f)); }
            Part(spine, "Spine", a.Done("spine"), mid, Vector3.zero, Vector3.zero, Vector3.one);
            Part(spine, "Lines", b.Done("lines"), dark, Vector3.zero, Vector3.zero, Vector3.one);
            Part(spine, "Lamps", c.Done("spine lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            Strew(spine, period);
            Transform hoist = Model("Hoist", of =>
            {
                Girders(of(mid), new Vector3(-26f, 24f, 0f), new Vector3(26f, 24f, 0f), 3f, 0.44f, 14);
                of(dark).Box(new Vector3(7f, 22f, 0f), new Vector3(5f, 2.4f, 4.4f));
                for (int e = -1; e <= 1; e += 2) of(dark).Beam(new Vector3(7f + e, 21f, 0f), new Vector3(7f + 0.3f * e, 16.6f, 0f), 0.16f);
                of(pale).Box(new Vector3(7f, 16.4f, 0f), new Vector3(2.4f, 1f, 1.4f)); of(lamp).Box(new Vector3(7f, 22.2f, -2.3f), new Vector3(1.6f, 0.4f, 0.14f));
            });
            one = new[] { hoist };
            for (int i = 0; i < 5; i++) { Transform t = Pick(one, i); t.localScale = new Vector3(i % 2 == 0 ? 1f : -1f, 1f, 1f); Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.35f) * Span / 5f))); }
            Specks(50, Shine(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.7f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 22f, 1f, 2520);
        }

        /// <summary>The landmark of the harbour: a crescent of slips, tier over tier, with a small light at the head of every one of them.</summary>
        Transform Slips()
        {
            Transform end = Node("Empty Slips", Vector3.zero);
            Material steel = Ramp(t => t.Background * 0.8f, t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, t.Rock, 0.3f), t => Color.Lerp(t.Fog, t.Rock, 0.8f));
            Material lamp = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.8f));
            Sculpt pale = new Sculpt(), lit = new Sculpt();
            for (int tier = 0; tier < 6; tier++)
            {
                const int n = 25;
                float y = -34f + 13f * tier, r = 84f - 2f * tier;
                Vector3 P(float i, float rr, float yy) { float a = Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, i / n); return new Vector3(Mathf.Cos(a) * rr, yy, Mathf.Sin(a) * rr * 0.55f - 22f); }
                for (int i = 0; i < n; i++)
                {
                    Vector3 mid = (P(i, r, y) + P(i + 1, r, y)) * 0.5f, inward = new Vector3(-mid.x, 0f, -mid.z - 22f).normalized;
                    // Floor and roof of the tier, the wall behind it, and a pier between each slip and the next.
                    pale.Face(P(i, r, y), P(i + 1, r, y), P(i + 1, r + 9f, y), P(i, r + 9f, y), Vector3.up).Face(P(i, r, y - 1.8f), P(i + 1, r, y - 1.8f), P(i + 1, r, y), P(i, r, y), inward).Face(P(i, r + 9f, y), P(i + 1, r + 9f, y), P(i + 1, r + 9f, y + 11.2f), P(i, r + 9f, y + 11.2f), inward);
                    Vector3 pier = P(i, r + 3.4f, y + 5.6f);
                    pale.Box(pier, new Vector3(1.6f, 11.2f, 8f), Quaternion.LookRotation(new Vector3(pier.x, 0f, pier.z + 22f)));
                    if (Hash(i + tier * 30, 2530) > 0.12f) lit.Box(P(i + 0.5f, r - 0.2f, y + 0.4f), new Vector3(0.6f, 0.36f, 0.4f));
                }
            }
            Modelling.Shade(end, pale.Done("slips"), steel, (v, n) =>
            {
                // Darker into the back of every slip, and across the middle where it is farthest.
                float open = Ease(6f, 60f, Mathf.Abs(v.x));
                return (0.14f + 0.46f * Ease(-0.1f, 1f, Vector3.Dot(n, new Vector3(-0.35f, 0.75f, -0.55f).normalized)) + 0.1f * Modelling.Noise(v * 0.2f, 7f)) * (0.55f + 0.55f * open);
            });
            MeshKit.Child(end, "Lamps", lit.Done("slip lamps"), lamp, Vector3.zero, Vector3.zero);
            far = Lit(end, new Vector3(0f, 46f, 26f), 170f, 46f, Color.white, 1f);
            return end;
        }
    }
}
