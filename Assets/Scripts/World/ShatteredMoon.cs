using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 16 (RSG-T253): down the crack through a war moon, in three districts. The stage's own two faces are the roof and the floor
    /// (<see cref="MoonHalves"/>), so all of this stands to the left and right between them. The Fracture is torn crust in level beds with
    /// the sun low in the gap. Through a burst bulkhead is Sixty Thousand, the city that was inside, its rooms cut open, a few lit still.
    /// A slag wall lets into the Core: cooled iron in hanging columns with the melt showing through, and the broken heart of the moon ahead.
    /// </summary>
    public sealed class ShatteredMoon : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<ShatteredMoon>(Scenery.ShatteredMoon, new Biome
        {
            Stars = true, FogStart = 45f, FogEnd = 180f, Natural = Kin.Rock, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 22, Thick = 0.18f, Size = 40f, Tint = 0.2f }
        });

        District fracture, city, core;
        MeshRenderer dawn, heart, halo;
        readonly List<MeshRenderer> lamps = new List<MeshRenderer>();

        protected override District[] Course() => new[]
        {
            fracture = new District { Name = "The Fracture", Build = Fracture, Mark = LowSun },
            city = new District
            {
                Name = "Sixty Thousand", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.45f, 0.5f); t.Accent = new Color(1f, 0.74f, 0.4f);
                    t.Fog = new Color(0.085f, 0.155f, 0.185f); t.Background = new Color(0.024f, 0.052f, 0.07f); t.FogStart = 36f; t.FogEnd = 162f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.32f, Size = 30f, Tint = 0.1f },
                Build = City, Mark = Dome, Gate = Bulkhead
            },
            core = new District
            {
                Name = "The Core", From = 0.6f,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.31f, 0.31f); t.Accent = new Color(1f, 0.45f, 0.13f);
                    t.Fog = new Color(0.15f, 0.06f, 0.035f); t.Background = new Color(0.05f, 0.022f, 0.02f); t.FogStart = 38f; t.FogEnd = 165f;
                },
                Air = new Surrounds.Place { Banks = 30, Thick = 0.32f, Size = 34f, Tint = 0.35f },
                Build = Core, Mark = Heart, Gate = SlagWall
            }
        };

        protected override void Live(float dt, float speed)
        {
            // When the stage puts the light out, these go out too.
            float left = 1f - Mathf.Clamp01(Rail.OverrideWeight);
            if (Marked == fracture) Look.Fade(dawn, new Color(1f, 0.9f, 0.68f) * (0.42f * Thinned * left * Sight(fracture)), Color.black, 0.999f);
            if (Marked == city)
                for (int i = 0; i < lamps.Count; i++)
                {
                    // The power is failing: each goes dark for a moment now and then.
                    float k = Mathf.PerlinNoise(Clock * 2.3f, i * 7.1f) < 0.24f ? 0.12f : 1f;
                    Look.Fade(lamps[i], new Color(1f, 0.72f, 0.38f) * (0.8f * Thinned * k * left * Sight(city)), Color.black, 0.999f);
                }
            if (Marked == core)
            {
                float s = left * Sight(core), beat = 0.9f + 0.1f * Mathf.Sin(Clock * 1.3f);
                Look.Fade(heart, new Color(1f, 0.72f, 0.36f) * (0.4f * Thinned * beat * s), Color.black, 0.999f);
                Look.Fade(halo, new Color(1f, 0.36f, 0.1f) * (0.3f * Thinned * beat * s), Color.black, 0.999f);
            }
        }

        // ---------------------------------------------------------------- the Fracture

        void Fracture()
        {
            Material[] bed =
            {
                Solid(t => t.Rock * 0.3f, 0.05f, Surface.Rock, 11f), Solid(t => t.Rock * 0.46f, 0.06f, Surface.Rock, 11f), Solid(t => t.Rock * 0.66f, 0.07f, Surface.Rock, 11f), Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.44f, 0.34f), 0.6f) * 0.5f, 0.06f, Surface.Rock, 11f)
            };
            Material iron = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 4f);
            // Stacks of crust that stayed standing when the halves tore apart: beds of rock, each broken back to a different line.
            var stacks = new Transform[4];
            for (int n = 0; n < stacks.Length; n++)
            {
                int salt = 1400 + n * 14;
                stacks[n] = Model("Crust Stack", of =>
                {
                    const int beds = 9, round = 12;
                    float y = -20f;
                    for (int b = 0; b < beds; b++)
                    {
                        float high = 3f + 3f * Hash(b, salt), lean = 0.1f * (y + high * 0.5f) * (Hash(1, salt + 1) - 0.5f) * 2f, waist = 0.72f + 0.28f * Mathf.Abs(y) / 20f;
                        Vector3 P(int i, float up)
                        {
                            float a = i * Tunnel.TwoPi / round, r = (6.4f + 2.2f * Hash(i % round * 11 + b, salt + 2) + 0.8f * Hash(i % round, salt + 3)) * waist;
                            return new Vector3(9f + lean + Mathf.Cos(a) * r, y + up * high, Mathf.Sin(a) * r * 1.5f);
                        }
                        Sculpt s = of(bed[b % 4 == 2 ? 3 : b % 3]);
                        for (int i = 0; i < round; i++)
                        {
                            float a = (i + 0.5f) * Tunnel.TwoPi / round;
                            s.Face(P(i, 0f), P(i + 1, 0f), P(i + 1, 1f), P(i, 1f), new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                            var top = new Vector3(9f + lean, y + high, 0f); var foot = new Vector3(9f + lean, y, 0f);
                            if (i % 2 == 0) s.Face(top, P(i, 1f), P(i + 1, 1f), P(i + 2, 1f), Vector3.up).Face(foot, P(i, 0f), P(i + 1, 0f), P(i + 2, 0f), Vector3.down);
                        }
                        y += high;
                    }
                    // Reinforcement and a main or two that ran through it to the fortress.
                    for (int i = 0; i < 6; i++) { float up = -14f + 5.4f * i, z = 7f * (Hash(i, salt + 4) - 0.5f); of(iron).Tube(new[] { new Vector3(7f, up, z), new Vector3(1.6f, up + 0.4f, z), new Vector3(-0.2f - 1.6f * Hash(i, salt + 5), up - 1.6f, z + 1f) }, new[] { 0.3f, 0.3f, 0.2f }, 6); }
                });
            }
            for (int i = 0; i < 14; i++) Beside(Pick(stacks, i), i % 2 == 0 ? 1f : -1f, 5f * (Hash(i, 1460) - 0.5f), 14f + (i % 4 < 2 ? 0f : 9f + 9f * Hash(i, 1461)), (i + 0.5f) * Span / 14f, 0.9f + 0.35f * Hash(i, 1462));

            var slabs = new Transform[4];
            for (int n = 0; n < slabs.Length; n++)
            {
                int salt = 1470 + n * 6;
                slabs[n] = Model("Crust Slab", of =>
                {
                    for (int b = 0; b < 3; b++)
                        of(bed[(b + salt) % 4]).Lump(new Vector3(0.5f * (Hash(b, salt) - 0.5f), 1.1f * (b - 1), 0f), new Vector3(3.4f - 0.5f * b, 0.8f, 2.6f), Quaternion.Euler(0f, 70f * Hash(b, salt + 1), 0f), 0.2f, 8, 4);
                });
            }
            for (int i = 0; i < 34; i++)
                Adrift(Pick(slabs, i), (i % 2 == 0 ? 0f : Mathf.PI) + 1.5f * (Hash(i, 1500) - 0.5f), 13.6f + 15f * Hash(i, 1501) * Hash(i, 1502), (i + Hash(i, 1503)) * Span / 34f, 0.35f + 0.8f * Hash(i, 1504) * Hash(i, 1505), new Vector3(Hash(i, 1506), Hash(i, 1507), Hash(i, 1508)) * 360f, (new Vector3(Hash(i, 1509), Hash(i, 1510), Hash(i, 1511)) - Vector3.one * 0.5f) * 30f);
            Specks(90, Solid(t => t.Rock * 0.7f, 0.25f), new Vector3(0.07f, 0.06f, 0.08f), new Vector3(30f, 20f, 0f), 28f, 1f, 1515);
        }

        /// <summary>The landmark of the Fracture: the sun low in the gap, and the far lips of the two halves black against it.</summary>
        Transform LowSun()
        {
            Transform end = Node("Low Sun", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.6f, t => Color.Lerp(t.Rock, t.Accent, 0.25f) * 0.62f);
            var lips = new Sculpt();
            // Everything set back behind the plane where the stage lights its own flare.
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 26; i++)
                {
                    float x = (i - 12.5f) * 8.4f, gap = 8f + 0.004f * x * x + 7f * Hash(i, s + 1520) * Hash(i, s + 1522);
                    lips.Lump(new Vector3(x, s * (gap + 15f), 13f), new Vector3(6.5f + 3f * Hash(i, s + 1524), 15f, 8f), Quaternion.Euler(0f, 0f, 16f * (Hash(i, s + 1526) - 0.5f)), 0.16f, 9, 9);
                    if (i % 3 == 0) lips.Tube(new[] { new Vector3(x, s * (gap + 6f), 11f), new Vector3(x + 2f, s * (gap - 1f), 11f), new Vector3(x + 5f * (Hash(i, s + 1528) - 0.5f), s * Mathf.Max(3f, gap - 6f), 11f) }, new[] { 2.6f, 1.7f, 0f }, 6);
                }
            Relief(end, lips.Done("moon lips"), tones, new Vector3(0.2f, 0.4f, 0.2f), 0.12f);
            Material disc = Distant(t => Color.Lerp(t.Accent, Color.white, 0.55f) * 1.4f);
            Part(end, "Sun", MeshKit.Prism(40, 6.5f, 0.1f), disc, new Vector3(-9f, 1f, 24f), new Vector3(0f, 0f, 0f), Vector3.one);
            dawn = Lit(end, new Vector3(-9f, 1f, 7f), 150f, 44f, Color.white, 1f);
            return end;
        }

        // ---------------------------------------------------------------- the bulkhead and the city

        void Bulkhead()
        {
            Material[] mats = { Solid(t => t.Rock * 0.18f, 0.05f, Surface.Plate, 5f), Solid(t => t.Rock * 0.36f, 0.06f, Surface.Stone, 12f), Solid(t => t.Rock * 0.5f, 0.07f, Surface.Plate, 12f), Solid(t => t.Rock * 0.62f, 0.07f, Surface.Stone, 12f) };
            Material iron = Solid(t => t.Rock * 0.17f, 0.05f), lamp = Shine(t => t.Accent * 1.4f);
            Transform g = Node("Burst Bulkhead", Vector3.zero);
            // Bands of the wall one over another; the air that went out through it bent everything toward you.
            Mesh[] made = Bore((a, u) => Torn(a, 14.6f + 1.8f * u, 3.4f, 1540), a => Mathf.Min(62f / Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(a))), 40f / Mathf.Max(0.02f, Mathf.Abs(Mathf.Sin(a)))), -2.5f, 5f, 72, 0f, mats.Length,
                (a, r, face) => face == 0 || r < 18.5f ? 0 : Mathf.Abs(r * Mathf.Sin(a)) < 6f ? 2 : Mathf.Abs(r * Mathf.Sin(a)) < 19f ? 1 : 3);
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Wall", made[i], mats[i], Vector3.zero, Vector3.zero);
            Sculpt ribs = new Sculpt(), petals = new Sculpt(), lit = new Sculpt();
            foreach (float x in new[] { -46f, -34f, -23f, 23f, 34f, 46f }) ribs.Box(new Vector3(x, 0f, -3.8f), new Vector3(2.2f, 78f, 2.8f));
            foreach (float y in new[] { -24f, 24f }) ribs.Box(new Vector3(0f, y, -3.6f), new Vector3(120f, 2f, 2.4f));
            for (int i = 0; i < 22; i++)
            {
                float a = i * Tunnel.TwoPi / 22f, b = a + 0.2f, r = Torn(a, 16f, 2f, 1540), far = 3f + 5f * Hash(i, 1541);
                petals.Sheet(Around(a, r, -2.4f), Around(b, r, -2.4f), Around(b - 0.04f, r + 1.5f + 1.5f * Hash(i, 1542), -2.4f - far), Around(a + 0.05f, r + 2f, -2.4f - far * 0.8f));
                ribs.Beam(Around(a, r + 1f, -1f), Around(a + 0.08f, r + 0.6f, -3f - far), 0.26f);
            }
            for (int i = 0; i < 6; i++) lit.Box(new Vector3((i % 2 * 2 - 1) * (28f + 12f * (i / 4)), (i / 2 - 1) * 13f, -5.4f), new Vector3(2.4f, 0.4f, 0.3f));
            MeshKit.Child(g, "Frames", ribs.Done("bulkhead frames"), iron, Vector3.zero, Vector3.zero);
            MeshKit.Child(g, "Torn Plate", petals.Done("bulkhead torn"), mats[2], Vector3.zero, Vector3.zero);
            MeshKit.Child(g, "Lamps", lit.Done("bulkhead lamps"), lamp, Vector3.zero, Vector3.zero);
            Portal(g);
        }

        void City()
        {
            Material slab = Solid(t => t.Rock * 0.5f, 0.06f, Surface.Stone, 9f), inner = Solid(t => t.Rock * 0.32f, 0.07f, Surface.Plate, 12f), outer = Solid(t => t.Rock * 0.38f, 0.06f, Surface.Plate, 7f), iron = Solid(t => t.Rock * 0.17f, 0.05f);
            Material warm = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.8f) * 0.62f, 0.9f), low = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.38f, 0.6f), rim = Solid(t => Color.Lerp(t.Rock, new Color(0.75f, 0.92f, 1f), 0.55f) * 0.72f, 0.3f), lamp = Shine(t => t.Accent * 1.35f), cloth = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.22f, 0.18f), 0.7f) * 0.6f, 0.08f);
            // A block sliced through: floors, party walls and stairs, open to the lane, every floor broken off at its own line.
            var blocks = new Transform[4];
            for (int n = 0; n < blocks.Length; n++)
            {
                int salt = 1550 + n * 20;
                var on3 = new List<Vector3>();
                blocks[n] = Model("Cut Block", of =>
                {
                    const int floors = 9, rooms = 5;
                    const float high = 4.2f, wide = 4.6f, deep = 11f;
                    for (int f = 0; f <= floors; f++)
                    {
                        float y = (f - floors * 0.5f) * high;
                        for (int k = 0; k < rooms; k++)
                        {
                            float z = (k - (rooms - 1) * 0.5f) * wide, cut = 3.6f * Hash(f * 7 + k, salt) * Hash(f, salt + 1), next = 3.6f * Hash((f + 1) * 7 + k, salt) * Hash(f + 1, salt + 1);
                            of(slab).Box(new Vector3((cut + deep) * 0.5f, y, z), new Vector3(deep - cut, 0.5f, wide));
                            // The broken edge of every floor is pale, and catches what light there is.
                            of(rim).Box(new Vector3(cut + 0.03f, y + 0.02f, z), new Vector3(0.14f, 0.56f, wide));
                            for (int e = 0; e < 3; e++) of(iron).Beam(new Vector3(cut + 0.3f, y, z + (e - 1) * 1.4f), new Vector3(cut - 0.1f - 0.6f * Hash(f + e, salt + 2), y - 0.5f * Hash(k + e, salt + 3), z + (e - 1) * 1.5f), 0.1f);
                            if (f == floors) continue;
                            float back = Mathf.Max(cut, next);
                            of(inner).Box(new Vector3((back + deep) * 0.5f + 0.4f, y + high * 0.5f, z - wide * 0.5f), new Vector3(deep - back - 0.8f, high - 0.5f, 0.3f));
                            // One room in four has its light on still, some of them only just. A lit one is lit on its walls and its ceiling.
                            float power = Hash(f * 11 + k, salt + 4);
                            bool on = power > 0.74f;
                            Material lit = power > 0.85f ? warm : low;
                            if (on)
                            {
                                of(lit).Box(new Vector3((back + deep) * 0.5f + 0.4f, y + high * 0.5f, z - wide * 0.5f + 0.18f), new Vector3(deep - back - 0.9f, high - 0.6f, 0.06f)).Box(new Vector3((back + deep) * 0.5f + 0.4f, y + high * 0.5f, z + wide * 0.5f - 0.18f), new Vector3(deep - back - 0.9f, high - 0.6f, 0.06f)).Box(new Vector3((back + deep) * 0.5f + 0.4f, y + high - 0.3f, z), new Vector3(deep - back - 0.9f, 0.08f, wide - 0.5f));
                                if (power > 0.85f) on3.Add(new Vector3(back + 1.4f, y + high * 0.55f, z));
                            }
                            of(on ? lit : inner).Box(new Vector3(deep - 0.2f, y + high * 0.5f, z), new Vector3(0.3f, high - 0.5f, wide - 0.3f));
                            if (on) of(lamp).Box(new Vector3(back + 3.4f, y + high - 0.6f, z), new Vector3(0.9f, 0.16f, 0.9f));
                            // What people had: a table, a bed, a cupboard, a curtain blown out.
                            float at = back + 2.2f + 2f * Hash(f + k * 3, salt + 5);
                            int what = (int)(Hash(f * 5 + k, salt + 6) * 5f);
                            if (what == 0) of(outer).Box(new Vector3(at, y + 1.2f, z), new Vector3(1.5f, 0.16f, 2f)).Box(new Vector3(at, y + 0.7f, z), new Vector3(0.3f, 0.9f, 0.3f));
                            else if (what == 1) of(cloth).Box(new Vector3(at + 1f, y + 0.6f, z), new Vector3(3.2f, 0.7f, 1.7f));
                            else if (what == 2) of(outer).Box(new Vector3(deep - 1f, y + 1.6f, z + 0.8f), new Vector3(1.1f, 2.7f, 1.6f));
                            else if (what == 3 && f + 1 < floors) of(slab).Box(new Vector3(back + 4f, y + high * 0.5f, z), new Vector3(1.6f, 0.4f, 5.4f), Quaternion.Euler(-46f, 0f, 0f));
                            else if (Hash(f + k, salt + 7) > 0.6f) of(cloth).Sheet(new Vector3(next + 0.4f, y + high - 0.3f, z - 0.8f), new Vector3(next + 0.4f, y + high - 0.3f, z + 0.9f), new Vector3(next - 0.4f, y + 1.4f, z + 1.3f), new Vector3(next - 0.3f, y + 1.7f, z - 0.5f));
                        }
                    }
                    of(outer).Box(new Vector3(deep + 0.5f, 0f, 0f), new Vector3(0.8f, floors * high + 1f, rooms * wide + 0.6f)).Box(new Vector3(deep * 0.6f, 0f, rooms * wide * 0.5f + 0.1f), new Vector3(deep * 0.8f, floors * high, 0.5f));
                    for (int k = 0; k < 2; k++) of(iron).Tube(new[] { new Vector3(3.8f, floors * -high * 0.5f - 3f, (k * 2 - 1) * 9.4f), new Vector3(3.8f, floors * high * 0.5f + 3f, (k * 2 - 1) * 9.4f) }, new[] { 0.34f, 0.34f }, 6);
                });
                for (int i = 0; i < Mathf.Min(6, on3.Count); i++) Lit(blocks[n], on3[i * on3.Count / Mathf.Min(6, on3.Count)], 9f, 7f, new Color(1f, 0.7f, 0.36f), 0.3f);
            }
            for (int i = 0; i < 14; i++) Beside(Pick(blocks, i), i % 2 == 0 ? 1f : -1f, 8f * (Hash(i, 1640) - 0.5f), i % 4 < 2 ? 14.4f : 21f + 5f * Hash(i, 1641), (i / 2 + 0.5f + 0.12f * (i % 2)) * Span / 7f, 0.92f + 0.2f * Hash(i, 1642));

            // Streets that hung between the blocks: lengths of roadway, the lamps still on their posts.
            var streets = new Transform[2];
            for (int n = 0; n < streets.Length; n++)
            {
                int kind = n;
                streets[n] = Model("Fallen Street", of =>
                {
                    of(slab).Box(new Vector3(5.5f, 0f, 0f), new Vector3(10f, 0.8f, 7f)).Box(new Vector3(4.4f, 0.1f, 5f), new Vector3(7f, 0.8f, 3.4f), Quaternion.Euler(0f, 14f, 0f));
                    of(outer).Box(new Vector3(5.5f, -1f, 2.4f), new Vector3(9f, 1.2f, 0.7f)).Box(new Vector3(5.5f, -1f, -2.4f), new Vector3(9f, 1.2f, 0.7f));
                    for (int k = 0; k < 3; k++)
                    {
                        float x = 2.4f + 3f * k; bool on = k == kind;
                        of(iron).Beam(new Vector3(x, 0.4f, -2.8f), new Vector3(x + 0.1f, 4.4f, -2.8f), 0.18f).Beam(new Vector3(x + 0.1f, 4.4f, -2.8f), new Vector3(x, 4.7f, -1.4f), 0.14f);
                        of(on ? lamp : iron).Box(new Vector3(x, 4.6f, -1.3f), new Vector3(0.4f, 0.2f, 0.8f));
                    }
                    for (int k = 0; k < 7; k++) of(iron).Beam(new Vector3(1f + 1.4f * k, 0.4f, 3.2f), new Vector3(1f + 1.4f * k, 1.7f, 3.2f), 0.1f);
                    of(iron).Beam(new Vector3(1f, 1.7f, 3.2f), new Vector3(9.4f, 1.7f, 3.2f), 0.12f);
                });
            }
            for (int i = 0; i < 9; i++) Flank(Pick(streets, i), (i % 2 == 0 ? 0f : Mathf.PI) + 1.1f * (Hash(i, 1650) - 0.5f), 13.8f + 4f * Hash(i, 1651), (i + 0.3f) * Span / 9f, 0.9f + 0.4f * Hash(i, 1652));
            // Paper, and all the small things of a town.
            Specks(80, Solid(t => Color.Lerp(t.Rock, Color.white, 0.5f) * 0.7f, 0.2f), new Vector3(0.16f, 0.11f, 0.01f), new Vector3(110f, 60f, 0f), 26f, 1f, 1655);
        }

        /// <summary>The landmark of the city: the dome over its square, broken like an egg, with the tower it was built round.</summary>
        Transform Dome()
        {
            Transform end = Node("City Dome", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Fog, t.Rock, 0.65f) * 1.05f);
            Material lit = Distant(t => t.Accent * 1.05f);
            Sculpt ribs = new Sculpt(), panes = new Sculpt(), town = new Sculpt(), windows = new Sculpt();
            const float r = 34f;
            const int meridians = 18, rounds = 6;
            Vector3 On(int i, int k) { float a = i * Mathf.PI / meridians, e = k / (float)rounds * Mathf.PI * 0.5f; return new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * r, -13f + Mathf.Sin(e) * r * 0.86f, 6f + Mathf.Sin(a) * Mathf.Cos(e) * r * 0.3f); }
            for (int i = 0; i <= meridians; i++)
                for (int k = 0; k < rounds; k++)
                {
                    // Its crown is gone, and one side of it down to the third course.
                    float gone = 4.6f + 1.4f * Hash(i, 1660) - 2.6f * Mathf.Exp(-(i - 12f) * (i - 12f) / 6f);
                    if (k >= gone) continue;
                    ribs.Beam(On(i, k), On(i, Mathf.Min(k + 1, rounds)), 0.8f);
                    if (i == meridians) continue;
                    ribs.Beam(On(i, k), On(i + 1, k), 0.5f);
                    if (Hash(i * 3 + k, 1661) > 0.5f && k + 1 < gone) panes.Sheet(On(i, k), On(i + 1, k), On(i + 1, k + 1), On(i, k + 1));
                }
            for (int i = 0; i < 21; i++)
            {
                float x = (i - 10) * 6.4f, tall = 6f + 11f * Hash(i, 1662) + (i == 10 ? 26f : 0f), wide = 4.4f + 1.6f * Hash(i, 1663);
                town.Box(new Vector3(x, -16f + tall * 0.5f, 5f), new Vector3(wide, tall, 5f));
                if (i == 10) { town.Box(new Vector3(x, 8f, 5f), new Vector3(8f, 2.4f, 6f)).Tube(new[] { new Vector3(x, 14f, 5f), new Vector3(x + 0.6f, 26f, 5f), new Vector3(x + 3f, 30f, 5f) }, new[] { 1f, 0.5f, 0.1f }, 6); }
                for (int k = 0; k < 4; k++) if (Hash(i * 4 + k, 1664) > 0.45f) windows.Box(new Vector3(x + 1.2f * (Hash(k, 1665 + i) - 0.5f), -14f + tall * (0.2f + 0.2f * k), 2.2f), new Vector3(1.1f, 0.6f, 0.2f));
            }
            // The rock it stands on, broken off below.
            for (int i = 0; i < 19; i++) { float x = (i - 9) * 8.4f; town.Lump(new Vector3(x, -24f + 0.0012f * x * x, 5f), new Vector3(7.5f, 9f + 9f * Hash(i, 1666) * (1f - Mathf.Abs(i - 9) / 11f), 6f), Quaternion.Euler(0f, 0f, 30f * (Hash(i, 1667) - 0.5f)), 0.18f, 10, 7); }
            var sun = new Vector3(-0.5f, 0.75f, -0.5f);
            Relief(end, town.Done("dome town"), tones, sun, 0.12f);
            Relief(end, ribs.Done("dome ribs"), tones, sun, -0.06f);
            Relief(end, panes.Done("dome panes"), new[] { tones[1], tones[2], tones[3] }, sun, 0.1f);
            MeshKit.Child(end, "Windows", windows.Done("dome windows"), lit, Vector3.zero, Vector3.zero);
            foreach (Vector2 at in new[] { new Vector2(0f, 9f), new Vector2(-26f, -9f), new Vector2(31f, -8f) }) lamps.Add(Lit(end, new Vector3(at.x, at.y, 1f), 22f, 18f, Color.white, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the slag wall and the Core

        void SlagWall()
        {
            Material[] mats = { Shine(t => t.Accent * 0.95f), Solid(t => t.Rock * 0.12f, 0.05f, Surface.Rock, 9f), Solid(t => t.Rock * 0.24f, 0.05f, Surface.Rock, 9f), Solid(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.5f, 0.35f, Surface.Molten, 9f) };
            Transform g = Node("Slag Wall", Vector3.zero);
            Mesh[] made = Bore((a, u) => Torn(a, 14.8f + 4f * Mathf.Pow(Mathf.Abs(u - 0.55f) * 2f, 2f), 2f, 1700), a => Torn(a + 0.3f, 44f, 14f, 1701), -6f, 8f, 88, 1.4f, mats.Length, (a, r, face) => face == 0 ? 3 : r < 20f ? 3 : r < 28f ? 1 : 2);
            for (int i = 0; i < made.Length; i++) if (made[i] != null) { if (i > 0) Smooth(made[i]); MeshKit.Child(g, "Slag", made[i], mats[i], Vector3.zero, Vector3.zero); }
            Sculpt drips = new Sculpt(), veins = new Sculpt();
            for (int i = 0; i < 24; i++)
            {
                float a = i * Tunnel.TwoPi / 24f + 0.1f * Hash(i, 1702), b = a + 0.3f * (Hash(i, 1703) - 0.5f);
                // Runs of it, set as they crept in toward the hole, and cracks where it is hot yet.
                drips.Tube(new[] { Around(a, 34f, -6f), Around(b, 25f, -8.4f), Around(b, 19.5f + 2f * Hash(i, 1704), -7.6f) }, new[] { 3.4f, 2.6f, 0f }, 7);
                if (i % 2 == 0) veins.Beam(Around(a + 0.12f, 31f, -8.4f), Around(b + 0.14f, 25f, -8.6f), 0.3f).Beam(Around(b + 0.14f, 25f, -8.6f), Around(a + 0.1f, 20f, -7.8f), 0.2f);
            }
            Mesh set = drips.Done("slag runs");
            Smooth(set);
            MeshKit.Child(g, "Runs", set, mats[1], Vector3.zero, Vector3.zero);
            MeshKit.Child(g, "Veins", veins.Done("slag veins"), mats[0], Vector3.zero, Vector3.zero);
            Portal(g);
        }

        void Core()
        {
            Material slag = Solid(t => t.Rock * 0.2f, 0.06f, Surface.Rock, 8f), crust = Solid(t => t.Rock * 0.34f, 0.06f, Surface.Rock, 8f), melt = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.8f, 0.4f), 0.25f) * 1.2f), dull = Shine(t => t.Accent * 0.6f), metal = Solid(t => Color.Lerp(t.Rock, new Color(0.45f, 0.42f, 0.4f), 0.5f) * 0.6f, 0.08f, Surface.Plate, 9f);
            // Iron that ran down the break and froze as it hung: columns fused side by side, the melt still bright down the seams.
            var falls = new Transform[4];
            for (int n = 0; n < falls.Length; n++)
            {
                int salt = 1710 + n * 12;
                falls[n] = Model("Iron Fall", of =>
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float z = (i - 4) * 3.2f + 1.2f * (Hash(i, salt) - 0.5f), x = 5f + 3.5f * Hash(i, salt + 1), top = 21f - 5f * Hash(i, salt + 2), foot = Hash(i, salt + 3) > 0.45f ? -21f : -17f + 19f * Hash(i, salt + 4);
                        var p = new Vector3[8]; var r = new float[8];
                        for (int k = 0; k < 8; k++)
                        {
                            float u = k / 7f;
                            p[k] = new Vector3(x + 0.7f * Mathf.Sin(u * 7f + i), Mathf.Lerp(top, foot, u), z + 0.6f * Mathf.Cos(u * 5f + i * 2f));
                            r[k] = foot > -20f ? Mathf.Lerp(2.7f, 0f, Mathf.Pow(u, 1.7f)) : 1.5f + 1.3f * Mathf.Pow(Mathf.Abs(u * 2f - 1f), 2f) + 0.35f * Mathf.Sin(u * 13f + i);
                        }
                        of(i % 3 == 1 ? crust : slag).Tube(p, r, 9);
                        // A seam down the side of it that faces the lane.
                        if (i % 2 == 0) for (int k = 1; k < 5; k++) of(k < 3 ? melt : dull).Beam(p[k] + new Vector3(-r[k] * 0.86f, 0f, r[k] * 0.5f), p[k + 1] + new Vector3(-r[k + 1] * 0.86f, 0f, r[k + 1] * 0.5f), 0.26f);
                    }
                    for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 5; i++) of(slag).Lump(new Vector3(8f + 2f * Hash(i, salt + 5), e * 21f, (i - 2) * 6f), new Vector3(6.4f, 4.4f, 5f), Quaternion.Euler(0f, 60f * Hash(i, salt + 6), 0f), 0.18f, 9, 6);
                }, slag, crust);
            }
            for (int i = 0; i < 14; i++) Beside(Pick(falls, i), i % 2 == 0 ? 1f : -1f, 4f * (Hash(i, 1770) - 0.5f), 14.2f + (i % 4 < 2 ? 0f : 8f + 8f * Hash(i, 1771)), (i + 0.5f) * Span / 14f, 0.9f + 0.35f * Hash(i, 1772));

            // Plates of the shell round it, tipped on edge, glowing along the break.
            var plates = new Transform[3];
            for (int n = 0; n < plates.Length; n++)
            {
                int salt = 1780 + n * 8;
                plates[n] = Model("Core Plate", of =>
                {
                    const int sides = 7;
                    Vector3 P(int i, float x) { float a = i % sides * Tunnel.TwoPi / sides, r = 4.4f + 2.6f * Hash(i % sides, salt); return new Vector3(x, Mathf.Sin(a) * r, Mathf.Cos(a) * r * 1.3f); }
                    for (int i = 0; i < sides; i++)
                    {
                        Vector3 way = P(i, 0f) + P(i + 1, 0f);
                        of(crust).Face(P(i, 0f), P(i + 1, 0f), P(i + 1, 0.9f), P(i, 0.9f), way);
                        of(i % 3 == 0 ? melt : dull).Face(P(i, 0.9f), P(i + 1, 0.9f), P(i + 1, 1.3f), P(i, 1.3f), way);
                        of(metal).Face(P(i, 1.3f), P(i + 1, 1.3f), P(i + 1, 2.2f), P(i, 2.2f), way).Face(new Vector3(2.4f, 0f, 0f), P(i, 2.2f), P(i + 1, 2.2f), new Vector3(2.4f, 0f, 0f), Vector3.right);
                        of(crust).Face(new Vector3(-0.3f, 0f, 0f), P(i, 0f), P(i + 1, 0f), new Vector3(-0.3f, 0f, 0f), Vector3.left);
                    }
                });
            }
            for (int i = 0; i < 16; i++)
                Adrift(Pick(plates, i), (i % 2 == 0 ? 0f : Mathf.PI) + 1.5f * (Hash(i, 1800) - 0.5f), 13.6f + 7f * Hash(i, 1801), (i + Hash(i, 1802)) * Span / 16f, 0.35f + 0.4f * Hash(i, 1803), new Vector3(Hash(i, 1804), Hash(i, 1805), Hash(i, 1806)) * 360f, (new Vector3(Hash(i, 1807), Hash(i, 1808), Hash(i, 1809)) - Vector3.one * 0.5f) * 24f);
            Specks(90, Shine(t => Color.Lerp(t.Accent, Color.white, 0.2f) * 1.3f), new Vector3(0.05f, 0.05f, 0.06f), Vector3.zero, 26f, 0.92f, 1815);
        }

        /// <summary>The landmark of the Core: the moon's heart, its shell cracked into plates that have drawn a little apart.</summary>
        Transform Heart()
        {
            Transform end = Node("Moon Heart", Vector3.zero);
            Material[] shell = Tones(6, t => t.Background * 0.7f, t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.66f), hot = Tones(5, t => t.Accent * 0.45f, t => Color.Lerp(t.Accent, new Color(1f, 0.9f, 0.6f), 0.7f) * 1.35f);
            const float r = 19f;
            var at = new Vector3(0f, 0f, 24f);
            // Iron that cooled and cracked: plates of every size, each its own height, rough on top, with the melt down in the cracks between.
            // Toward one side it has burst, and there the melt stands open.
            const int cells = 74, across = 150, up = 96;
            var seed = new Vector3[cells];
            for (int i = 0; i < cells; i++) { float y = 1f - 2f * (i + 0.5f) / cells, a = i * 2.39996f; seed[i] = (new Vector3(Mathf.Sqrt(1f - y * y) * Mathf.Cos(a), y, Mathf.Sqrt(1f - y * y) * Mathf.Sin(a)) + 0.34f * (new Vector3(Hash(i, 1820), Hash(i, 1821), Hash(i, 1822)) - Vector3.one * 0.5f)).normalized; }
            Vector3 wound = new Vector3(0.42f, 0.2f, -0.88f).normalized;
            float Rough(Vector3 d) => 0.5f * Mathf.Sin(d.x * 17f + 3f * Mathf.Sin(d.y * 11f)) + 0.35f * Mathf.Sin(d.y * 23f + d.z * 19f) + 0.25f * Mathf.Sin(d.z * 41f - d.x * 37f);
            var point = new Vector3[across + 1, up + 1];
            var deep = new float[across + 1, up + 1];      // 0 at the bottom of a crack, 1 on a plate
            for (int i = 0; i <= across; i++)
                for (int k = 0; k <= up; k++)
                {
                    float a = Mathf.Lerp(-1.75f, 1.75f, i / (float)across), e = Mathf.Lerp(-1.5f, 1.5f, k / (float)up);
                    var d = new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), -Mathf.Cos(e) * Mathf.Cos(a));
                    // The cracks wander.
                    Vector3 look = (d + 0.028f * new Vector3(Mathf.Sin(d.y * 31f + d.x * 13f), Mathf.Sin(d.z * 29f + d.x * 17f), Mathf.Sin(d.x * 33f - d.y * 15f))).normalized;
                    float first = -9f, second = -9f; int own = 0;
                    for (int c = 0; c < cells; c++) { float like = seed[c].x * look.x + seed[c].y * look.y + seed[c].z * look.z; if (like > first) { second = first; first = like; own = c; } else if (like > second) second = like; }
                    first = Mathf.Sqrt(Mathf.Max(0f, 2f - 2f * first)); second = Mathf.Sqrt(Mathf.Max(0f, 2f - 2f * second));
                    float open = Ease(0.62f, 0.2f, (d - wound).magnitude), wide = 0.018f + 0.05f * Hash(own, 1823) * Hash(own, 1824) + 0.1f * open;
                    bool gone = open > 0.55f && Hash(own, 1825) < 0.75f;
                    float top = gone ? 0f : Ease(wide, wide + 0.03f, second - first);
                    deep[i, k] = top;
                    point[i, k] = at + d * (r * 0.95f + top * (1f + 1.5f * Hash(own, 1826) + 0.35f * Rough(d)) + (1f - top) * 0.2f * Rough(d * 1.4f));
                }
            var iron = new MeshKit[shell.Length];
            var melt = new MeshKit[hot.Length];
            Vector3 light = new Vector3(-0.45f, 0.75f, -0.45f).normalized;
            for (int i = 0; i < across; i++)
                for (int k = 0; k < up; k++)
                {
                    Vector3 a = point[i, k], b = point[i + 1, k], c = point[i + 1, k + 1], d = point[i, k + 1], way = (a + c) * 0.5f - at, n = Vector3.Cross(c - a, d - b).normalized;
                    if (Vector3.Dot(n, way) < 0f) n = -n;
                    float top = (deep[i, k] + deep[i + 1, k] + deep[i + 1, k + 1] + deep[i, k + 1]) * 0.25f;
                    if (top < 0.5f)
                    {
                        // Brightest where it is deepest and widest, with a skin forming on it in patches.
                        float heat = 1f - top * 1.7f - 0.3f * Mathf.Max(0f, Rough(way / r * 1.7f));
                        int t = Mathf.Clamp((int)(heat * hot.Length), 0, hot.Length - 1);
                        (melt[t] ??= new MeshKit()).Quad(a, b, c, d, way);
                    }
                    else
                    {
                        int t = Mathf.Clamp((int)((0.42f + 0.5f * Vector3.Dot(n, light)) * shell.Length), 0, shell.Length - 1);
                        (iron[t] ??= new MeshKit()).Quad(a, b, c, d, way);
                    }
                }
            for (int t = 0; t < iron.Length; t++) if (iron[t] != null) MeshKit.Child(end, "Iron", iron[t].Build("heart iron"), shell[t], Vector3.zero, Vector3.zero);
            for (int t = 0; t < melt.Length; t++) if (melt[t] != null) MeshKit.Child(end, "Melt", melt[t].Build("heart melt"), hot[t], Vector3.zero, Vector3.zero);
            // Pieces of it, thrown out round about.
            var plate = new Sculpt();
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.4f, far = 25f + 34f * Hash(i, 1823), size = 0.8f + 2f * Hash(i, 1824);
                plate.Lump(new Vector3(Mathf.Cos(a) * far * 1.3f, Mathf.Sin(a) * far * 0.45f, 16f), new Vector3(size * 1.6f, size, size), Quaternion.Euler(0f, 0f, a * 60f), 0.25f, 7, 5);
            }
            Relief(end, plate.Done("heart plates"), shell, new Vector3(-0.4f, 0.75f, -0.5f), 0.12f);
            halo = Lit(end, new Vector3(0f, 0f, 46f), 120f, 74f, Color.white, 1f);
            heart = Lit(end, new Vector3(8f, 4f, 2f), 34f, 30f, Color.white, 1f);
            return end;
        }
    }
}
