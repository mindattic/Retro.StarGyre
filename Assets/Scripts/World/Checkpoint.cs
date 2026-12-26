using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 61, Checkpoint (RSG-T271): the first line of the Cordon, up to it, through it and out behind it. The Queue is what has
    /// been stopped here, ship after ship at its moorings under the floodlights, with the forty gates across the sky ahead. The Forty
    /// Gates are the line from inside: a hall of armoured piers with a barrier between every two, lanes away on both hands. Behind it
    /// lies the Glacis, bare ground sloped up on either side so that nothing can hide on it, in a white searchlit mist.
    /// </summary>
    public sealed class Checkpoint : CordonWorks
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<Checkpoint>(61);

        static readonly Color Red = new Color(1f, 0.2f, 0.12f), Flood = new Color(0.86f, 0.92f, 1f), Amber = new Color(1f, 0.6f, 0.2f);

        sealed class Arm { public Item On; public Transform T; public float Late; }
        readonly List<Arm> arms = new List<Arm>();
        sealed class Beacon { public Transform T; public float Seed; }
        readonly List<Beacon> lights = new List<Beacon>();
        Transform cutter;

        protected override District[] Course() => new[]
        {
            new District
            {
                Name = "The Queue",
                Look = t =>
                {
                    t.Rock = new Color(0.54f, 0.54f, 0.57f); t.Accent = Red;
                    t.Fog = new Color(0.17f, 0.185f, 0.225f); t.Background = new Color(0.062f, 0.07f, 0.098f); t.FogStart = 44f; t.FogEnd = 182f;
                },
                Air = new Surrounds.Place { Banks = 28, Thick = 0.24f, Size = 42f, Pale = 0.2f },
                Build = Queue, Mark = TheLine, Up = 3f
            },
            new District
            {
                Name = "The Forty Gates", From = 0.3f,
                Look = t =>
                {
                    t.Rock = new Color(0.62f, 0.56f, 0.5f); t.Accent = Amber;
                    t.Fog = new Color(0.25f, 0.175f, 0.125f); t.Background = new Color(0.1f, 0.07f, 0.055f); t.FogStart = 34f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 12, Thick = 0.18f, Size = 24f, Tint = 0.1f, From = 225f, To = 315f },
                Gate = Facade, Build = Hall, Mark = WayOut, Closed = true
            },
            new District
            {
                Name = "The Glacis", From = 0.62f,
                Look = t =>
                {
                    t.Rock = new Color(0.63f, 0.66f, 0.7f); t.Accent = new Color(1f, 0.3f, 0.2f);
                    t.Fog = new Color(0.33f, 0.37f, 0.42f); t.Background = new Color(0.155f, 0.18f, 0.22f); t.FogStart = 30f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.32f, Size = 34f, Pale = 0.45f, From = 185f, To = 355f },
                Gate = Sluice, Build = Glacis, Mark = Hold, Up = 2f
            }
        };

        protected override void Live(float dt, float speed)
        {
            // Every barrier goes up as you come to it, one lane after another.
            foreach (Arm a in arms) a.T.localRotation = Quaternion.Euler(0f, 0f, 74f * Ease(112f - a.Late, 74f - a.Late, a.On.Pos.z));
            foreach (Beacon b in lights) b.T.localRotation = Quaternion.Euler(0f, 0f, 26f * Mathf.Sin(Clock * (0.35f + 0.1f * b.Seed) + b.Seed * 2.4f));
            if (cutter != null) cutter.localPosition = new Vector3(3.5f * Mathf.Sin(Clock * 0.4f), -2f + 1.2f * Mathf.Sin(Clock * 0.63f), -6f);
        }

        // ---------------------------------------------------------------- the Queue

        async void Queue()
        {
            Material iron = Solid(t => t.Rock * 0.34f, 0.07f, Surface.Plate, 6f), pale = Solid(t => t.Rock * 0.8f, 0.09f, Surface.Plate, 9f), deck = Solid(t => t.Rock * 0.55f, 0.08f, Surface.Plate, 12f);
            Material stop = Shine(t => Red * 1.5f), white = Shine(t => Flood * 1.25f), hazard = Solid(t => new Color(0.5f, 0.42f, 0.16f), 0.1f, Surface.Hazard, 2.4f);
            Material[] hulls = { Solid(t => new Color(0.42f, 0.25f, 0.2f), 0.09f, Surface.Plate, 8f), Solid(t => new Color(0.55f, 0.55f, 0.5f), 0.09f, Surface.Plate, 8f), Solid(t => new Color(0.24f, 0.34f, 0.4f), 0.09f, Surface.Plate, 8f), Solid(t => new Color(0.45f, 0.4f, 0.24f), 0.09f, Surface.Plate, 8f) };

            // Nose to tail, all the way up both sides, at three heights.
            var ships = new Transform[4];
            await Slices.Breath;
            for (int k = 0; k < 4; k++) ships[k] = Taken(k, hulls[k], iron, deck, k == 1 ? white : stop);
            int n = 0;
            await Slices.Breath;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 8; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f;
                    // Twice as large farther out, so the yard has depth.
                    Beside(Pick(ships, n++), side, row == 0 ? -9f : row == 1 ? 11f : -24f, row == 0 ? 17f : row == 1 ? 24f : 40f, (i / 2 + 0.31f * row + (side > 0f ? 0f : 0.4f)) * Span / 4f, row == 2 ? 1.6f : 0.95f);
                }

            // The mooring boom each rank lies along: a girder with fenders, clamps and a light for every berth.
            Transform[] boom =
            {
                Model("Mooring Boom", of =>
                {
                    Lattice(of(iron), new Vector3(2f, 0f, -13.6f), new Vector3(2f, 0f, 13.6f), 2.2f, 0.42f, 7);
                    Slab(of(deck), new Vector3(2f, 1.6f, 0f), new Vector3(3f, 0.5f, 27f), 0.16f);
                    for (int i = 0; i < 3; i++)
                    {
                        float z = (i - 1) * 9f;
                        Slab(of(hazard), new Vector3(1.4f, -1.9f, z), new Vector3(1.7f, 1.2f, 2.6f), 0.3f); of(iron).Beam(new Vector3(2f, -1.4f, z), new Vector3(6.4f, -5.4f, z + 0.6f), 0.6f).Beam(new Vector3(2f, -1.4f, z + 1.6f), new Vector3(6.4f, -5.4f, z + 0.6f), 0.4f);
                        of(stop).Box(new Vector3(0.62f, 0.9f, z), new Vector3(0.14f, 0.34f, 1.5f));
                    }
                })
            };
            Ranks(boom, 8, 15.4f, 1f, 0.5f);

            // Masts of floodlights, and the signal bridges over the lane, all at stop.
            Transform[] mast =
            {
                Model("Flood Mast", of =>
                {
                    Lattice(of(iron), new Vector3(3f, -34f, 0f), new Vector3(3f, 27f, 0f), 1.8f, 0.34f, 14);
                    for (int i = 0; i < 3; i++) { float y = 27f - 3.4f * i; Slab(of(pale), new Vector3(2.4f, y, -0.6f), new Vector3(4.4f, 2f, 1.8f), 0.4f); for (int k = -1; k <= 1; k++) of(white).Box(new Vector3(2.4f + k * 1.3f, y, -1.56f), new Vector3(0.8f, 1.2f, 0.16f)); }
                })
            };
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Item it = Beside(Pick(mast, i), i % 2 == 0 ? 1f : -1f, 0f, 29f, (i + 0.35f) * Span / 6f);
                Lit(it.T, new Vector3(2.4f, 23.6f, -3f), 17f, 17f, Flood, 0.55f);
            }
            Transform[] bridge =
            {
                Model("Signal Bridge", of =>
                {
                    for (int s = -1; s <= 1; s += 2) { Lattice(of(iron), new Vector3(s * 38f, -36f, 0f), new Vector3(s * 38f, 20f, 0f), 3f, 0.5f, 9); Slab(of(pale), new Vector3(s * 38f, 19f, 0f), new Vector3(5.4f, 5f, 5.4f), 0.8f); }
                    Lattice(of(iron), new Vector3(-36f, 19.4f, 0f), new Vector3(36f, 19.4f, 0f), 3f, 0.46f, 15);
                    Slab(of(deck), new Vector3(0f, 21.4f, 0f), new Vector3(72f, 0.7f, 4.4f), 0.2f);
                    for (int i = 0; i < 7; i++)
                    {
                        float x = (i - 3) * 9.4f;
                        Slab(of(pale), new Vector3(x, 17.6f, -2.4f), new Vector3(5.4f, 3f, 1.3f), 0.4f);
                        for (int k = -1; k <= 1; k += 2) { of(iron).Tube(new[] { new Vector3(x + k * 1.35f, 17.6f, -3.05f), new Vector3(x + k * 1.35f, 17.6f, -4f) }, new[] { 1.15f, 1.25f }, 12); if (k < 0) of(stop).Tube(new[] { new Vector3(x + k * 1.35f, 17.6f, -4.04f), new Vector3(x + k * 1.35f, 17.6f, -4.16f) }, new[] { 0.84f, 0.84f }, 12); }
                    }
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 2; i++) Astride(Pick(bridge, i), (i + 0.12f) * Span / 2f);
            Specks(40, Shine(t => Color.Lerp(t.Fog, Color.white, 0.5f)), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 34f, 1f, 6100);
        }

        /// <summary>The landmark of the Queue: the line itself, gate beside gate from one side of the sky to the other.</summary>
        Transform TheLine()
        {
            Transform end = Node("The Line", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.9f, t => Color.Lerp(t.Fog, t.Rock, 0.7f) * 1.15f);
            Material stop = Distant(t => Red * 1.35f), lit = Distant(t => Color.Lerp(t.Fog, Flood, 0.55f)), hollow = Distant(t => t.Background * 0.45f);
            // It is bent round toward you at the ends, and climbs there.
            Vector3 At(float n) => new Vector3(n * 8.6f, -6f + 0.12f * n * n, 6f - 0.1f * n * n);
            Shape(end, "gate line", tones, s =>
            {
                for (int i = -10; i <= 10; i++)
                {
                    Vector3 p = At(i);
                    Slab(s, p + new Vector3(0f, 2f, 0f), new Vector3(2.6f, 30f, 5f), 0.7f);
                    Slab(s, p + new Vector3(0f, 18.6f, -0.6f), new Vector3(3.6f, 5f, 6f), 1.1f);
                    s.Beam(p + new Vector3(0f, 21f, 0f), p + new Vector3(0f, 26f + 3f * Hash(i + 20, 6110), 0f), 0.36f);
                    if (i == 10) continue;
                    Vector3 m = At(i + 0.5f);
                    Quaternion q = Quaternion.Euler(0f, 0f, Mathf.Atan2(At(i + 1).y - p.y, 8.6f) * Mathf.Rad2Deg);
                    Slab(s, m + new Vector3(0f, 13f, -0.4f), new Vector3(8.2f, 4.4f, 5f), 0.7f, q);
                    Slab(s, m + new Vector3(0f, -11f, 0f), new Vector3(8.2f, 5f, 6f), 0.5f, q);
                    s.Beam(p + new Vector3(1.2f, 0.4f, -2.4f), At(i + 1) + new Vector3(-1.2f, 0.4f, -2.4f), 0.8f);
                }
                for (int i = -2; i <= 2; i++) { Vector3 m = At(i * 4.6f); Slab(s, m + new Vector3(0f, 25f, 1f), new Vector3(9f, 9f, 6f), 1.8f); Slab(s, m + new Vector3(0f, 32f, 1f), new Vector3(5f, 6f, 4f), 1.2f); }
            });
            Dressed(end, "Line Lights", of =>
            {
                for (int i = -10; i < 10; i++)
                {
                    Vector3 m = At(i + 0.5f);
                    of(hollow).Box(m + new Vector3(0f, 1f, 3.4f), new Vector3(7f, 21f, 0.4f));
                    of(stop).Box(m + new Vector3(0f, 11.6f, -3.2f), new Vector3(3.4f, 0.8f, 0.3f)).Box(m + new Vector3(0f, 0.4f, -2.9f), new Vector3(5.4f, 0.3f, 0.2f));
                    of(lit).Box(m + new Vector3(0f, 13.8f, -3.1f), new Vector3(5.6f, 0.4f, 0.2f));
                }
            });
            return end;
        }

        // ---------------------------------------------------------------- the Forty Gates

        async void Facade()
        {
            Material[] mats = { Solid(t => t.Rock * 0.3f, 0.07f, Surface.Plate, 5f), Solid(t => t.Rock * 0.5f, 0.09f, Surface.Plate, 10f), Solid(t => t.Rock * 0.78f, 0.09f, Surface.Plate, 14f), Solid(t => new Color(0.52f, 0.38f, 0.12f), 0.12f, Surface.Hazard, 3.4f) };
            Material stop = Shine(t => Red * 1.6f), lamp = Shine(t => Flood * 1.2f);
            Transform g = Node("Gate Front", Vector3.zero);
            Mass(g, mats, (a, u) => Square(a, 16.9f, 15.6f, 7f), -5f, 8f, 84f, 62f, 58f, 0f, (a, r, face) => face == 0 ? 0 : r < 19f ? 3 : r < 30f ? 2 : 1, 72);
            Dressed(g, "Gate Works", of =>
            {
                // The barrier, drawn up into its housing: only its teeth hang out of the lintel.
                for (int i = 0; i < 9; i++) of(mats[0]).Tube(new[] { new Vector3((i - 4) * 3.4f, 23f, -6.4f), new Vector3((i - 4) * 3.4f, 18.4f, -6.4f), new Vector3((i - 4) * 3.4f, 16.2f, -6.4f) }, new[] { 0.8f, 0.8f, 0f }, 4);
                Slab(of(mats[1]), new Vector3(0f, 24f, -7f), new Vector3(36f, 5f, 4f), 1.1f);
                of(stop).Box(new Vector3(0f, 24f, -9.1f), new Vector3(26f, 0.8f, 0.3f));
                for (int s = -1; s <= 1; s += 2)
                {
                    // A pier on each hand, stepped, with a gun gallery and the lane's light on it.
                    for (int k = 0; k < 4; k++) Slab(of(mats[k % 2 + 1]), new Vector3(s * (24.5f + 1.1f * k), -21f + 13f * k, -8f + 0.8f * k), new Vector3(10.5f, 12.6f, 6.4f), 1.2f);
                    of(mats[0]).Box(new Vector3(s * 24.6f, 3f, -11.2f), new Vector3(7f, 2f, 1.4f));
                    for (int k = -1; k <= 1; k += 2) of(mats[0]).Tube(new[] { new Vector3(s * 24.6f + k * 1.7f, 3f, -11f), new Vector3(s * 24.6f + k * 1.7f, 2.4f, -15.6f) }, new[] { 0.55f, 0.4f }, 8);
                    of(stop).Tube(new[] { new Vector3(s * 24.6f, 10f, -10.6f), new Vector3(s * 24.6f, 10f, -11f) }, new[] { 2f, 2f }, 16);
                    for (int k = 0; k < 6; k++) of(lamp).Box(new Vector3(s * 19.4f, -11f + 4.4f * k, -5.4f), new Vector3(0.5f, 1.7f, 0.3f));
                }
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Hall()
        {
            Material dark = Solid(t => t.Rock * 0.28f, 0.08f, Surface.Plate, 6f), mid = Solid(t => t.Rock * 0.52f, 0.1f, Surface.Plate, 10f), pale = Solid(t => t.Rock * 0.82f, 0.11f, Surface.Plate, 8f), hazard = Solid(t => new Color(0.55f, 0.4f, 0.12f), 0.13f, Surface.Hazard, 2.6f);
            Material stop = Shine(t => Red * 1.5f), lamp = Shine(t => new Color(1f, 0.8f, 0.55f) * 1.25f), glass = Shine(t => t.Accent * 0.9f);
            const float Period = Span / 5f;
            // A coffered roof and the paved lanes, as wide as the hall goes.
            await Slices.Breath;
            Loft("Hall Roof", Period, 8, r =>
            {
                float y = r % 4 == 0 ? 18.2f : 21.6f;
                return new[] { new Vector2(82f, y + 1f), new Vector2(43f, y + 0.4f), new Vector2(40f, y - 1.2f), new Vector2(33f, y - 1.2f), new Vector2(30f, y), new Vector2(8f, y), new Vector2(5f, y - 1f), new Vector2(-5f, y - 1f), new Vector2(-8f, y), new Vector2(-30f, y), new Vector2(-33f, y - 1.2f), new Vector2(-40f, y - 1.2f), new Vector2(-43f, y + 0.4f), new Vector2(-82f, y + 1f) };
            }, new[] { dark, mid }, (r, e) => r % 4 == 0 || r % 4 == 3 ? 1 : e == 6 || e == 2 || e == 10 ? 1 : 0, 1f);
            await Slices.Breath;
            Loft("Hall Floor", Period, 4, r => new[] { new Vector2(-82f, -20f), new Vector2(-40f, -20f), new Vector2(-39f, -18.6f), new Vector2(-35f, -18.6f), new Vector2(-34f, -20f), new Vector2(-17f, -20f), new Vector2(-15.6f, -21.4f), new Vector2(15.6f, -21.4f), new Vector2(17f, -20f), new Vector2(34f, -20f), new Vector2(35f, -18.6f), new Vector2(39f, -18.6f), new Vector2(40f, -20f), new Vector2(82f, -20f) },
                new[] { dark, mid, pale }, (r, e) => e == 2 || e == 10 ? 2 : e == 6 ? 0 : 1, 1f);

            // A pier: battered at the foot, a gun slit, the toll cabin on its shoulder, its lamps; a second and third beyond it.
            var piers = new Transform[2];
            for (int n = 0; n < 2; n++)
            {
                await Slices.Breath;
                int kind = n;
                piers[n] = Model("Gate Pier", of =>
                {
                    for (int lane = 0; lane < 3; lane++)
                    {
                        float x = 3.2f + lane * 20.5f;
                        Slab(of(mid), new Vector3(x, 0f, 0f), new Vector3(4.4f, 41f, 9f), 0.9f);
                        Slab(of(pale), new Vector3(x, -15.4f, 0f), new Vector3(6.4f, 8f, 12f), 1.6f);
                        Slab(of(pale), new Vector3(x, 14.6f, 0f), new Vector3(6.2f, 5f, 11f), 1.8f);
                        Slab(of(dark), new Vector3(x, 2f, -4.8f), new Vector3(3.2f, 14f, 1.4f), 0.4f);
                        of(hazard).Box(new Vector3(x, -8.6f, -4.7f), new Vector3(3.8f, 3.2f, 0.5f));
                        of(stop).Tube(new[] { new Vector3(x, 7f, -5.4f), new Vector3(x, 7f, -5.8f) }, new[] { 1.2f, 1.2f }, 14); of(dark).Tube(new[] { new Vector3(x, 3.6f, -5.4f), new Vector3(x, 3.6f, -5.75f) }, new[] { 1.2f, 1.2f }, 14);
                        for (int k = 0; k < 2; k++) of(lamp).Box(new Vector3(x - 2.26f, 9.4f, -2f + 4f * k), new Vector3(0.14f, 2.6f, 0.5f));
                    }
                    if (kind == 0)
                    {
                        // The cabin where the lane's papers were read.
                        Slab(of(pale), new Vector3(3.2f, -3.4f, -7.4f), new Vector3(5f, 5f, 4.4f), 0.9f); of(glass).Box(new Vector3(3.2f, -2.8f, -9.62f), new Vector3(3.6f, 1.6f, 0.14f)).Box(new Vector3(0.68f, -2.8f, -7.4f), new Vector3(0.14f, 1.6f, 3f));
                        Slab(of(dark), new Vector3(3.2f, -0.6f, -7.6f), new Vector3(5.8f, 0.6f, 5.4f), 0.2f); Slab(of(dark), new Vector3(3.2f, -6.4f, -7.4f), new Vector3(3f, 1.2f, 3f), 0.4f);
                    }
                    else
                    {
                        // Or the guns that made sure of it.
                        Slab(of(dark), new Vector3(3.2f, -2.6f, -6.8f), new Vector3(4.6f, 3.6f, 4f), 1f);
                        for (int e = -1; e <= 1; e += 2) of(dark).Tube(new[] { new Vector3(3.2f + e, -2.4f, -8f), new Vector3(3.2f + e, -2.9f, -13f), new Vector3(3.2f + e, -2.95f, -13.8f) }, new[] { 0.5f, 0.34f, 0.44f }, 8);
                    }
                    // Beams from pier to pier overhead, and conduits.
                    for (int lane = 0; lane < 2; lane++) { float x = 13.4f + lane * 20.5f; Slab(of(dark), new Vector3(x, 15.4f, 0f), new Vector3(16f, 2.6f, 4f), 0.6f); of(stop).Box(new Vector3(x, 14f, -2.1f), new Vector3(8f, 0.4f, 0.2f)); }
                });
            }
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? 1f : -1f;
                Item it = Beside(Pick(piers, i), side, 0f, 16.4f, (i / 2 + 0.5f) * Period);
                for (int lane = 0; lane < 2; lane++)
                {
                    // A barrier across each of the other lanes.
                    Transform arm = Joint(it.T, new Vector3(6f + lane * 20.5f, -11f, 0f));
                    var s = new Sculpt(); var h = new Sculpt();
                    Slab(s, new Vector3(-0.8f, 0f, 0f), new Vector3(3f, 2.4f, 2.4f), 0.6f);
                    for (int k = 0; k < 5; k++) Slab(k % 2 == 0 ? h : s, new Vector3(2.4f + k * 2.7f, 0f, 0f), new Vector3(2.66f, 1.2f - 0.1f * k, 1f), 0.2f);
                    MeshKit.Child(arm, "Barrier", s.Done("barrier"), pale, Vector3.zero, Vector3.zero);
                    MeshKit.Child(arm, "Barrier Bands", h.Done("barrier bands"), hazard, Vector3.zero, Vector3.zero);
                    arms.Add(new Arm { On = it, T = arm, Late = 9f * lane + 5f * (i % 2) });
                }
            }
            // Strip lights down the ribs, and what is painted on the lane.
            Transform strips = Node("Lane Lights", Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                await Slices.Breath;
                float z = (k + 0.5f) * Period / 4f;
                for (int s = -1; s <= 1; s += 2) Block(strips, lamp, new Vector3(s * 7f, -21.3f, z), new Vector3(0.4f, 0.12f, 5f));
                Block(strips, k % 2 == 0 ? lamp : stop, new Vector3(0f, k == 0 || k == 3 ? 19.6f : 20.4f, z), new Vector3(6f, 0.24f, 0.7f));
            }
            await Slices.Breath;
            Strew(strips, Period);
        }

        /// <summary>The landmark of the Forty Gates: the far side of the hall, daylight in it, and the command cutter going out ahead of you.</summary>
        Transform WayOut()
        {
            Transform end = Node("The Way Out", Vector3.zero);
            Material[] tones = Tones(5, t => t.Background * 0.6f, t => Color.Lerp(t.Fog, t.Rock, 0.4f));
            Material[] light = { Distant(t => new Color(0.36f, 0.28f, 0.22f)), Distant(t => new Color(0.5f, 0.43f, 0.37f)), Distant(t => new Color(0.66f, 0.62f, 0.58f)) };
            Material black = Distant(t => t.Background * 0.25f), stop = Distant(t => Red * 1.3f), jet = Distant(t => new Color(0.75f, 0.95f, 1f) * 1.4f);
            Dressed(end, "Daylight", of =>
            {
                for (int k = 0; k < 3; k++) of(light[k]).Face(new Vector3(-92f + 26f * k, -19f + 2f * k, 9f - k), new Vector3(92f - 26f * k, -19f + 2f * k, 9f - k), new Vector3(92f - 26f * k, 19f - 5f * k, 9f - k), new Vector3(-92f + 26f * k, 19f - 5f * k, 9f - k), Vector3.back);
            });
            Shape(end, "hall end", tones, s =>
            {
                for (int i = -5; i <= 5; i++)
                {
                    if (i == 0) continue;
                    float x = (i - Mathf.Sign(i) * 0.5f) * 17f;
                    Slab(s, new Vector3(x, 0f, 2f), new Vector3(4.4f, 42f, 6f), 0.8f); Slab(s, new Vector3(x, -15f, 1f), new Vector3(7f, 9f, 8f), 1.6f); Slab(s, new Vector3(x, 15f, 1f), new Vector3(7f, 6f, 8f), 1.8f);
                }
                Slab(s, new Vector3(0f, 42f, 2f), new Vector3(210f, 48f, 7f), 1f);
                Slab(s, new Vector3(0f, -44f, 2f), new Vector3(210f, 48f, 7f), 1f);
                for (int i = 0; i < 9; i++) Slab(s, new Vector3((i - 4) * 23f, 21f, -2f), new Vector3(3f, 8f, 4f), 0.6f);
            }, 0.2f);
            cutter = Node("Command Cutter", Vector3.zero);
            cutter.SetParent(end, false);
            Dressed(cutter, "Cutter", of =>
            {
                of(black).Tube(new[] { new Vector3(0f, 0f, -3f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 4f) }, new[] { 1.5f, 2f, 0f }, 6, 0.6f);
                for (int s = -1; s <= 1; s += 2) { of(black).Face(new Vector3(s * 1f, 0.3f, 0f), new Vector3(s * 7.4f, -1.7f, 0f), new Vector3(s * 7f, -2.3f, 0f), new Vector3(s * 1f, -0.9f, 0f), Vector3.back).Face(new Vector3(s * 0.3f, 0.6f, 0f), new Vector3(s * 1.7f, 3.4f, 0f), new Vector3(s * 2.1f, 3.3f, 0f), new Vector3(s * 1.4f, 0.3f, 0f), Vector3.back); of(jet).Box(new Vector3(s * 0.8f, 0f, -3.2f), new Vector3(0.8f, 0.6f, 0.2f)); of(stop).Box(new Vector3(s * 7f, -1.9f, -0.4f), new Vector3(0.5f, 0.4f, 0.2f)); }
            });
            return end;
        }

        // ---------------------------------------------------------------- the Glacis

        async void Sluice()
        {
            Material[] mats = { Solid(t => t.Rock * 0.24f, 0.06f, Surface.Plate, 5f), Solid(t => t.Rock * 0.44f, 0.08f, Surface.Plate, 12f), Solid(t => t.Rock * 0.66f, 0.08f, Surface.Plate, 16f), Solid(t => new Color(0.5f, 0.2f, 0.14f), 0.1f, Surface.Plate, 5f) };
            Material lamp = Shine(t => Red * 1.5f);
            Transform g = Node("Sluice", Vector3.zero);
            Mass(g, mats, (a, u) => Mathf.Sin(a) > 0f ? Mathf.Lerp(15f, 16.6f, u) : Square(a, 15.2f, 15.4f, 9f), -6f, 9f, 84f, 66f, 58f, 0f, (a, r, face) => face == 0 ? 0 : r < 18f ? 0 : r < 34f ? 1 : 2, 72);
            Dressed(g, "Sluice Works", of =>
            {
                // The door: a stack of leaves run up their guides, each as thick as a house.
                for (int k = 0; k < 4; k++) { Slab(of(k % 2 == 0 ? mats[3] : mats[1]), new Vector3(0f, 21.6f + 6.6f * k, -8f - 0.9f * k), new Vector3(37f, 6.4f, 3f), 0.9f); for (int i = 0; i < 6; i++) Slab(of(mats[0]), new Vector3((i - 2.5f) * 6f, 21.6f + 6.6f * k, -9.9f - 0.9f * k), new Vector3(1.1f, 5f, 1f), 0.3f); }
                for (int s = -1; s <= 1; s += 2)
                {
                    Slab(of(mats[2]), new Vector3(s * 22.4f, 8f, -8.6f), new Vector3(6f, 84f, 6.6f), 1.2f); of(mats[0]).Box(new Vector3(s * 19.1f, 8f, -9.6f), new Vector3(0.7f, 80f, 2.4f));
                    of(mats[0]).Tube(new[] { new Vector3(s * 30f, -30f, -8.6f), new Vector3(s * 30f, 14f, -8.6f) }, new[] { 2.1f, 2.1f }, 14).Tube(new[] { new Vector3(s * 30f, 14f, -8.6f), new Vector3(s * 30f, 44f, -8.6f) }, new[] { 1.2f, 1.2f }, 12);
                    for (int k = 0; k < 5; k++) { Slab(of(mats[1]), new Vector3(s * 30f, -26f + 9f * k, -8.6f), new Vector3(6f, 1.8f, 6f), 0.6f); of(lamp).Box(new Vector3(s * 22.4f, -22f + 10f * k, -12f), new Vector3(2.4f, 0.5f, 0.3f)); }
                }
            });
            await Slices.Breath;
            Portal(g);
        }

        async void Glacis()
        {
            Material cast = Solid(t => t.Rock * 0.62f, 0.09f, Surface.Plate, 18f), shade = Solid(t => t.Rock * 0.42f, 0.08f, Surface.Plate, 12f), bright = Solid(t => t.Rock * 0.88f, 0.1f, Surface.Plate, 9f), iron = Solid(t => t.Rock * 0.24f, 0.06f, Surface.Plate, 5f);
            Material white = Shine(t => Flood * 1.35f), stop = Shine(t => t.Accent * 1.5f), beam = Shine(t => Color.Lerp(t.Fog, Color.white, 0.32f));
            const float Period = Span / 4f;
            // The slope: a gutter at its foot, long bare falls of cast armour with a step at every course, a drain cut down it now and then.
            Sides("Glacis", Period, 20, r =>
            {
                float cut = r % 10 == 4 || r % 10 == 5 ? 1.7f : 0f;
                Vector2 On(float u, float step) => new Vector2(17.6f + 42f * u + cut * 0.75f, -21.6f + 43f * Mathf.Pow(u, 1.12f) + step - cut);
                return new[] { new Vector2(0f, -23f), new Vector2(15f, -23f), new Vector2(17.6f, -21.6f), On(0.28f, 0f), On(0.285f, 0.9f), On(0.55f, 0.9f), On(0.555f, 1.8f), On(0.8f, 1.8f), On(0.805f, 2.7f), On(1f, 2.7f), new Vector2(60.5f, 27.5f), new Vector2(64f, 27.5f), new Vector2(64.5f, 23f), new Vector2(90f, 20f) };
            }, new[] { cast, shade, bright, iron }, (r, e) => e == 0 ? 3 : e == 1 || e == 3 || e == 5 || e == 7 ? 1 : e == 9 || e == 10 ? 2 : r % 10 == 4 ? 1 : 0);

            // Teeth along the foot of it, cast in rows and chipped: whatever came this far was meant to stop here.
            var teeth = new Transform[2];
            for (int n = 0; n < 2; n++)
            {
                await Slices.Breath;
                int salt = 6130 + 5 * n;
                teeth[n] = Model("Teeth", of =>
                {
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < 6; i++)
                        {
                            float z = (i - 2.5f + 0.5f * row) * 4.4f, x = 2f + row * 4.6f, y = row * 4.5f, tall = 4.4f - 1.5f * (Hash(i + row * 6, salt) > 0.8f ? 1f : 0f);
                            Quaternion q = Quaternion.Euler(0f, 0f, -38f);
                            Vector3 P(float a, float b, float up, float s) => new Vector3(x, y, z) + q * new Vector3(a * s, up, b * s);
                            for (int e = 0; e < 4; e++)
                            {
                                float a0 = e == 0 || e == 3 ? 1f : -1f, b0 = e < 2 ? 1f : -1f, a1 = e == 0 ? -1f : e == 1 ? -1f : 1f, b1 = e == 0 ? 1f : e == 1 ? -1f : e == 2 ? -1f : 1f;
                                of(bright).Face(P(a0, b0, -1f, 1.6f), P(a1, b1, -1f, 1.6f), P(a1, b1, tall, 0.6f), P(a0, b0, tall, 0.6f), q * new Vector3(a0 + a1, 0.4f, b0 + b1));
                            }
                            of(shade).Face(P(1, 1, tall, 0.6f), P(-1, 1, tall, 0.6f), P(-1, -1, tall, 0.6f), P(1, -1, tall, 0.6f), q * Vector3.up);
                        }
                });
            }
            Ranks(teeth, 7, 19f, -17.6f, 0.4f);

            // Watchtowers on the crest, a searchlight in each, always moving.
            Transform[] tower =
            {
                Model("Watchtower", of =>
                {
                    for (int k = 0; k < 4; k++) { float a = k % 2 * 2 - 1, b = k / 2 * 2 - 1; of(iron).Beam(new Vector3(6f + a * 4f, -12f, b * 4f), new Vector3(5f + a * 2.2f, 15f, b * 2.2f), 0.8f); }
                    for (int k = 0; k < 4; k++) { float w = 3.8f - 0.42f * k, y = -8f + 5.6f * k; of(iron).Beam(new Vector3(6f - w, y, -w), new Vector3(6f + w, y + 5f, -w), 0.36f).Beam(new Vector3(6f - w, y, w), new Vector3(6f + w, y + 5f, w), 0.36f).Beam(new Vector3(6f - w, y, -w), new Vector3(6f - w, y + 5f, w), 0.36f); }
                    Slab(of(shade), new Vector3(5f, 16f, 0f), new Vector3(9f, 2f, 9f), 0.7f); Slab(of(bright), new Vector3(5f, 19.4f, 0f), new Vector3(7f, 5f, 7f), 1.4f); Slab(of(shade), new Vector3(5f, 22.8f, 0f), new Vector3(8.6f, 1.4f, 8.6f), 0.6f);
                    of(iron).Box(new Vector3(5f, 20f, -3.6f), new Vector3(5f, 1.2f, 0.3f)); of(stop).Box(new Vector3(5f, 24.4f, 0f), new Vector3(0.7f, 1.8f, 0.7f));
                    of(iron).Tube(new[] { new Vector3(1.4f, 17.6f, -2f), new Vector3(0.2f, 17f, -3.8f) }, new[] { 1.5f, 1.8f }, 14); of(white).Tube(new[] { new Vector3(0.16f, 16.98f, -3.84f), new Vector3(0.1f, 16.95f, -3.94f) }, new[] { 1.5f, 1.5f }, 14);
                })
            };
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Item it = Beside(Pick(tower, i), i % 2 == 0 ? 1f : -1f, 13f, 42f, (i + 0.4f) * Span / 6f);
                Lit(it.T, new Vector3(0f, 17f, -5f), 22f, 22f, Flood, 0.8f);
            }
            // Drag chains hung down the slope from crest to gutter.
            Transform[] chain =
            {
                Model("Drag Chain", of =>
                {
                    for (int i = 0; i < 17; i++)
                    {
                        float u = i / 16f;
                        Vector3 c = new Vector3(0.8f + 37f * u, 38f * Mathf.Pow(u, 1.12f), 0.7f * Mathf.Sin(i * 1.7f));
                        Quaternion q = Quaternion.Euler(0f, 0f, 45f) * Quaternion.Euler(i % 2 * 90f, 0f, 0f);
                        var p = new Vector3[9]; var w = new float[9];
                        for (int k = 0; k < 9; k++) { float a = k * Tunnel.TwoPi / 8f; p[k] = c + q * new Vector3(Mathf.Sin(a) * 1.9f, Mathf.Cos(a) * 0.95f, 0f); w[k] = 0.34f; }
                        of(iron).Tube(p, w, 5);
                    }
                })
            };
            Ranks(chain, 5, 20f, -17.4f, 0.86f);
            Specks(90, Shine(t => Color.Lerp(t.Fog, Color.white, 0.6f)), new Vector3(0.09f, 0.03f, 0.09f), new Vector3(70f, 40f, 0f), 30f, 1.05f, 6150);
        }

        /// <summary>The landmark of the Glacis: the Hold, tier over tier of armour with one door in it, and blockade ships lying over it.</summary>
        Transform Hold()
        {
            Transform end = Node("The Hold", Vector3.zero);
            Material[] tones = Tones(7, t => t.Background * 0.75f, t => Color.Lerp(t.Fog, t.Rock, 0.8f) * 1.12f);
            Material hollow = Distant(t => t.Background * 0.4f), stop = Distant(t => t.Accent * 1.25f), ray = Distant(t => Color.Lerp(t.Fog, Color.white, 0.1f)), port = Distant(t => new Color(1f, 0.9f, 0.72f));
            Material[] ships = Tones(4, t => t.Background * 0.9f, t => t.Fog * 1.25f);
            Shape(end, "hold", tones, s =>
            {
                // Three great steps, each battered back, with fins the height of it; a keep like a ship's bow stands out of the last.
                for (int k = 0; k < 3; k++)
                {
                    float w = 92f - 25f * k, h = 27f - 3f * k, y = -26f + 23f * k, front = -2f + 4f * k;
                    s.Face(new Vector3(-w * 0.5f, y, front), new Vector3(w * 0.5f, y, front), new Vector3(w * 0.44f, y + h, front + 5f), new Vector3(-w * 0.44f, y + h, front + 5f), new Vector3(0f, 0.2f, -1f));
                    for (int e = -1; e <= 1; e += 2) s.Face(new Vector3(e * w * 0.5f, y, front), new Vector3(e * w * 0.44f, y + h, front + 5f), new Vector3(e * w * 0.52f, y + h, front + 22f), new Vector3(e * w * 0.6f, y, front + 22f), new Vector3(e, 0.2f, -0.6f));
                    Slab(s, new Vector3(0f, y + h, front + 9f), new Vector3(w * 0.92f, 2.6f, 12f), 0.8f);
                    for (int i = -5; i <= 5; i++) if (Mathf.Abs(i) > (k == 0 ? 0 : -1)) s.Beam(new Vector3(i * w * 0.088f, y - 1f, front - 0.8f), new Vector3(i * w * 0.079f, y + h - 1f, front + 4f), 2f - 0.3f * k);
                }
                for (int e = -1; e <= 1; e += 2) s.Face(new Vector3(0f, 34f, 4f), new Vector3(e * 11f, 34f, 14f), new Vector3(e * 7f, 62f, 14f), new Vector3(0f, 58f, 8f), new Vector3(e, 0.2f, -1f));
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) { float x = e * (46f + 15f * k), h = 40f - 9f * k; Slab(s, new Vector3(x, -30f + h * 0.5f, 6f), new Vector3(11f, h, 14f), 2.4f); Slab(s, new Vector3(x, -30f + h, 5f), new Vector3(13.4f, 3f, 16f), 1f); s.Beam(new Vector3(x, -30f + h, 5f), new Vector3(x, -16f + h, 5f), 0.6f); }
                s.Beam(new Vector3(0f, 56f, 12f), new Vector3(0f, 74f, 12f), 0.9f);
            });
            Dressed(end, "Hold Lights", of =>
            {
                of(hollow).Box(new Vector3(0f, -15f, -3f), new Vector3(11f, 18f, 3f)); of(stop).Box(new Vector3(0f, -4.6f, -4.8f), new Vector3(12f, 0.7f, 0.3f)).Box(new Vector3(0f, 73f, 12f), new Vector3(1.4f, 1.4f, 1.4f));
                for (int k = 0; k < 3; k++) for (int n = 0; n < 2; n++) for (int i = 0; i < 20; i++) if (Hash(i + 20 * n, k + 6160) > 0.55f) { float w = 92f - 25f * k; of(port).Box(new Vector3((i - 9.5f) * w * 0.044f, -14f + 23f * k + 6f * n, -1.4f + 4f * k + n), new Vector3(0.7f, 0.5f, 0.3f)); }
            });
            Shape(end, "blockade", ships, s =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * 39f + 6f, y = 49f + 7f * Hash(i, 6170), dir = i % 2 == 0 ? 1f : -1f;
                    s.Tube(new[] { new Vector3(x - dir * 13f, y, 16f), new Vector3(x - dir * 9f, y, 16f), new Vector3(x + dir * 5f, y, 16f), new Vector3(x + dir * 15f, y + 1f, 16f) }, new[] { 1.8f, 2.8f, 2.6f, 0f }, 8, 0.8f); Slab(s, new Vector3(x - dir * 3f, y + 3f, 16f), new Vector3(6f, 3.4f, 2.4f), 0.8f);
                }
            });
            for (int i = 0; i < 4; i++) lights.Add(new Beacon { Seed = i, T = Part(end, "Searchlight", new Sculpt().Face(new Vector3(-0.4f, 0f, 0f), new Vector3(0.4f, 0f, 0f), new Vector3(3f, 96f, 0f), new Vector3(-3f, 96f, 0f), Vector3.back).Done("hold searchlight"), ray, new Vector3((i - 1.5f) * 31f, -8f, 24f + i * 0.6f), Vector3.zero, Vector3.one) });
            return end;
        }
    }
}
