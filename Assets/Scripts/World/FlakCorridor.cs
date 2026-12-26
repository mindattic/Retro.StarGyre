using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 14 (RSG-T253): the belt no fleet has crossed, in three districts. The Barrier is rock chained to rock, with iron hedgehogs
    /// hung between, in rust-brown smoke. Through a shot-out crater rim the way runs low over the Long Rock, ground pitted by twenty
    /// years of shells and heaped with their cases; the gun the size of a city comes up over it. A blast door lets into the Magazine,
    /// furnace-lit racks of rounds, with the open breech of a great gun at the end. The flak towers are the stage's own and stand in all of it.
    /// </summary>
    public sealed class FlakCorridor : Theatre
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<FlakCorridor>(Scenery.FlakCorridor, new Biome
        {
            Stars = true, FogStart = 45f, FogEnd = 180f, Natural = Kin.Hull, Beams = Kin.Hull, Open = true, Room = 34f,
            Round = new Surrounds.Place { Banks = 30, Thick = 0.26f, Size = 46f, Tint = 0.3f }
        });

        const float Period = Span * 0.5f;       // so that what lies on the ground stays where it was laid
        District barrier, rock, magazine;
        readonly List<MeshRenderer> guns = new List<MeshRenderer>(), beams = new List<MeshRenderer>();
        MeshRenderer hearth;
        Transform breech;
        CityGun city;
        float look, clear;

        protected override District[] Course() => new[]
        {
            barrier = new District
            {
                Name = "The Barrier",
                Look = t =>
                {
                    t.Rock = new Color(0.46f, 0.36f, 0.29f); t.Accent = new Color(1f, 0.66f, 0.3f);
                    t.Fog = new Color(0.2f, 0.125f, 0.08f); t.Background = new Color(0.075f, 0.045f, 0.035f); t.FogStart = 38f; t.FogEnd = 168f;
                },
                Air = new Surrounds.Place { Banks = 46, Thick = 0.42f, Size = 40f, Tint = 0.16f },
                Build = Barrier, Mark = FortLine
            },
            // The stage's own plum: the city gun fades in out of the stage's colours, so this is where it has to be them.
            rock = new District { Name = "The Long Rock", From = 0.27f, Build = LongRock, Mark = Derricks, Gate = CraterRim, Air = new Surrounds.Place { Banks = 26, Thick = 0.24f, Size = 40f, Tint = 0.35f, From = -10f, To = 190f } },
            magazine = new District
            {
                Name = "The Magazine", From = 0.61f,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.33f, 0.36f); t.Accent = new Color(1f, 0.38f, 0.14f);
                    t.Fog = new Color(0.125f, 0.036f, 0.034f); t.Background = new Color(0.04f, 0.014f, 0.02f); t.FogStart = 40f; t.FogEnd = 165f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.26f, Size = 28f, Tint = 0.3f, From = 200f, To = 340f },
                Build = Magazine, Mark = OpenBreech, Gate = BlastDoor
            }
        };

        protected override void Live(float dt, float speed)
        {
            if ((look -= dt) <= 0f) { look = 0.25f; if (city == null) city = FindAnyObjectByType<CityGun>(); }
            if (city != null || clear > 0f) Draw(dt);
            for (int i = 0; i < guns.Count; i++)
            {
                if (Marked != barrier) break;
                float beat = Mathf.Repeat(Clock * (0.5f + 0.13f * (i % 4)) + i * 0.41f, 1f), k = Mathf.Exp(-beat * 11f) * Sight(barrier);
                guns[i].enabled = k > 0.02f;
                Look.Fade(guns[i], new Color(1f, 0.62f, 0.32f) * (1.4f * k), Color.black, 0.999f);
            }
            if (Marked == rock)
                for (int i = 0; i < beams.Count; i++)
                {
                    // Three to a light: the wide cone of lit haze, the core of it, and the lamp. The haze drifts through them.
                    int n = i / 3, part = i % 3;
                    if (part < 2) beams[i].transform.localRotation = Quaternion.Euler(0f, 0f, (n - 1) * 24f + 17f * Mathf.Sin(Clock * (0.23f + 0.06f * n) + n * 2f));
                    float thick = 0.75f + 0.35f * Mathf.PerlinNoise(Clock * 0.35f + n * 5f, part * 3f);
                    Look.Fade(beams[i], new Color(1f, 0.84f, 0.82f) * ((part == 0 ? 0.13f : part == 1 ? 0.2f : 0.7f) * thick * Thinned * Sight(rock) * (1f - clear)), Color.black, 0.999f);
                }
            if (Marked == magazine)
            {
                Look.Fade(hearth, new Color(1f, 0.36f, 0.12f) * ((0.62f + 0.07f * Mathf.Sin(Clock * 1.7f)) * Sight(magazine)), Color.black, 0.999f);
                breech.localRotation = Quaternion.Euler(0f, 0f, 30f * Mathf.Floor(Clock / 2.6f) + 30f * Ease(0.72f, 1f, Mathf.Repeat(Clock / 2.6f, 1f)));
            }
        }

        /// <summary>While the city gun stands up ahead, the smoke draws back for it and what stood on the horizon is gone from before it.</summary>
        void Draw(float dt)
        {
            clear = Mathf.MoveTowards(clear, city != null ? 1f : 0f, dt / (city != null ? 2.6f : 1.8f));
            float k = Mathf.SmoothStep(0f, 1f, clear);
            RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, 130f, k);
            RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, 420f, k);
            // It sinks behind the ridge, before the gun is up.
            float down = Mathf.SmoothStep(0f, 1f, clear * 2.2f);
            foreach (District d in new[] { barrier, rock, magazine })
            {
                if (!d.Far.gameObject.activeSelf) continue;
                d.Far.localPosition += Vector3.down * 90f * down;
                d.Far.localScale = Vector3.one * (down > 0.99f ? 0f : 1f);
            }
        }

        // ---------------------------------------------------------------- the Barrier

        async void Barrier()
        {
            Material stone = Solid(t => t.Rock * 0.42f, 0.06f, Surface.Rock, 9f), ledge = Solid(t => t.Rock * 0.62f, 0.07f, Surface.Rock, 9f), cast = Solid(t => Color.Lerp(t.Rock, Color.gray, 0.5f) * 0.5f, 0.06f, Surface.Stone, 6f);
            Material iron = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 3f), rust = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.24f, 0.12f), 0.6f) * 0.5f, 0.05f, Surface.Plate, 4f), slit = Shine(t => t.Accent * 1.2f);

            // Rocks quarried flat on the side that faces the lane, a blockhouse dug in, and the chain made fast to them.
            var isles = new Transform[3];
            for (int n = 0; n < isles.Length; n++)
            {
                await Slices.Breath;
                int salt = 1200 + n * 12;
                isles[n] = Model("Chained Rock", of =>
                {
                    for (int i = 0; i < 6; i++) of(stone).Lump(new Vector3(10f + 3f * Hash(i, salt), 7f * (Hash(i, salt + 1) - 0.5f), (i - 2.5f) * 4.2f), new Vector3(8f, 7.5f - Mathf.Abs(i - 2.5f), 6f), Quaternion.Euler(30f * Hash(i, salt + 2), 0f, 50f * Hash(i, salt + 3)), 0.2f, 11, 8);
                    for (int i = 0; i < 4; i++) of(ledge).Box(new Vector3(4.6f + 0.9f * i, (Hash(i, salt + 4) - 0.5f) * 3f, (i - 1.5f) * 4.4f), new Vector3(2.4f, 10f - 1.4f * i, 5f + 2f * Hash(i, salt + 5)), Quaternion.Euler(9f * (Hash(i, salt + 6) - 0.5f), 7f * (Hash(i, salt + 7) - 0.5f), 0f));
                    of(cast).Box(new Vector3(3f, 0f, 0f), new Vector3(3f, 6.6f, 9f)).Box(new Vector3(1.8f, 0f, 0f), new Vector3(1.6f, 4.6f, 6.4f)).Box(new Vector3(2.2f, 4f, 0f), new Vector3(3.4f, 1.1f, 10.4f)).Box(new Vector3(2.2f, -4f, 0f), new Vector3(3.4f, 1.1f, 10.4f));
                    of(slit).Box(new Vector3(0.95f, 0.5f, 0f), new Vector3(0.16f, 0.4f, 4.6f));
                    for (int e = -1; e <= 1; e += 2) of(iron).Tube(new[] { new Vector3(1.6f, 0.4f, e * 1.8f), new Vector3(0f, 0.7f, e * 2.4f - 4f) }, new[] { 0.42f, 0.34f }, 7).Beam(new Vector3(2.2f, -4f, e * 4f), new Vector3(2.4f, 4f, e * 4f), 0.5f);
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Flank(Pick(isles, i), i * 2.4f + 0.5f, 14f + 9f * Hash(i, 1240), (i + 0.5f) * Span / 8f, 0.9f + 0.45f * Hash(i, 1241));

            // Lengths of the chain, every link as long as the ship.
            Transform[] chain =
            {
                Model("Chain", of =>
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float z = (i - 4) * 4.1f, x = 1.6f + 0.06f * z * z * 0.35f;
                        Quaternion q = Quaternion.Euler(0f, 0.8f * z, i % 2 * 90f);
                        var p = new Vector3[13]; var r = new float[13];
                        for (int k = 0; k < 13; k++) { float a = k * Tunnel.TwoPi / 12f; p[k] = new Vector3(x, 0f, z) + q * new Vector3(0f, Mathf.Cos(a) * 1.35f, Mathf.Sin(a) * 2.7f); r[k] = 0.42f; }
                        of(i % 4 == 1 ? iron : rust).Tube(p, r, 6);
                    }
                })
            };
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Flank(Pick(chain, i), i * 2.4f + 1.7f, 14f + 7f * Hash(i, 1242), (i + 0.2f) * Span / 10f, 1f + 0.35f * Hash(i, 1243));

            // Hedgehogs: girders bolted through one another, hung out to break a ship's back on.
            var traps = new Transform[2];
            for (int n = 0; n < traps.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                traps[n] = Model("Hedgehog", of =>
                {
                    foreach (Vector3 w in new[] { new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, 1f), new Vector3(1f, -1f, 1f), new Vector3(1f, 1f, -1f) })
                    {
                        Vector3 way = w.normalized, side = Vector3.Cross(way, Vector3.up).normalized * 0.36f;
                        float tall = kind == 1 && w.x < 0f ? 2.6f : 5.4f;
                        // An H of rolled steel, sharpened at both ends.
                        of(rust).Beam(-way * 5.4f + side, way * tall + side, 0.3f).Beam(-way * 5.4f - side, way * tall - side, 0.3f);
                        of(iron).Beam(-way * 5.2f, way * (tall - 0.2f), 0.44f).Tube(new[] { way * tall, way * (tall + 1.4f) }, new[] { 0.5f, 0f }, 4).Tube(new[] { way * -5.4f, way * -6.8f }, new[] { 0.5f, 0f }, 4);
                    }
                    of(iron).Box(Vector3.zero, Vector3.one * 2f, Quaternion.Euler(45f, 35f, 0f));
                });
            }
            await Slices.Breath;
            for (int i = 0; i < 22; i++)
                Adrift(Pick(traps, i), i * 2.4f + 1.1f, 13.5f + 12f * Hash(i, 1244) * Hash(i, 1245), (i + Hash(i, 1246)) * Span / 22f, 0.45f + 0.5f * Hash(i, 1247), new Vector3(Hash(i, 1248), Hash(i, 1249), Hash(i, 1250)) * 360f, (new Vector3(Hash(i, 1251), Hash(i, 1252), Hash(i, 1253)) - Vector3.one * 0.5f) * 16f);
            Specks(70, Solid(t => t.Rock * 0.4f, 0.1f), new Vector3(0.12f, 0.08f, 0.14f), new Vector3(50f, 30f, 0f), 30f, 1f, 1254);
        }

        /// <summary>The landmark of the Barrier: a line of forts in the smoke, every gun of them firing.</summary>
        Transform FortLine()
        {
            Transform end = Node("Fort Line", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Fog, t.Rock, 0.55f) * 1.05f);
            Material window = Distant(t => t.Accent * 1.05f);
            Sculpt mass = new Sculpt(), works = new Sculpt(), lamp = new Sculpt();
            for (int i = 0; i < 7; i++)
            {
                float x = (i - 3) * 19f + 6f * (Hash(i, 1260) - 0.5f), y = -11f + 17f * Mathf.Pow(Mathf.Abs(i - 3) / 3f, 1.4f) + 6f * (Hash(i, 1261) - 0.5f), size = 0.8f + 0.5f * Hash(i, 1262);
                mass.Lump(new Vector3(x, y - 8f * size, 6f), new Vector3(10f, 9f, 6f) * size, Quaternion.Euler(0f, 0f, 20f * (Hash(i, 1263) - 0.5f)), 0.16f, 12, 8);
                // A tower with a broad gun deck on it, stepped in twice.
                works.Tube(new[] { new Vector3(x, y - 4f, 0f), new Vector3(x, y + 6f * size, 0f) }, new[] { 5f * size, 3.6f * size }, 10).Tube(new[] { new Vector3(x, y + 6f * size, 0f), new Vector3(x, y + 9f * size, 0f) }, new[] { 6.4f * size, 6f * size }, 10)
                     .Tube(new[] { new Vector3(x, y + 9f * size, 0f), new Vector3(x, y + 12.5f * size, 0f) }, new[] { 3.4f * size, 2.8f * size }, 8);
                for (int k = 0; k < 3; k++)
                {
                    float a = (50f + 34f * k + 16f * (Hash(i * 3 + k, 1264) - 0.5f)) * Mathf.Deg2Rad;
                    Vector3 from = new Vector3(x + (k - 1) * 3f * size, y + 9.4f * size, -4f), to = from + new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.15f) * 9f * size;
                    works.Tube(new[] { from, to }, new[] { 0.62f * size, 0.4f * size }, 6);
                    if (k == 1) guns.Add(Lit(end, to + Vector3.back * 2f, 12f, 12f, Color.white, 1f));
                }
                for (int k = -2; k <= 2; k++) lamp.Box(new Vector3(x + k * 2f * size, y + 7.5f * size, -6.6f * size), new Vector3(0.7f, 0.5f, 0.2f));
            }
            var sun = new Vector3(0.5f, 0.7f, -0.45f);
            Relief(end, mass.Done("fort rocks"), tones, sun, 0.2f);
            Relief(end, works.Done("forts"), tones, sun, 0.05f);
            MeshKit.Child(end, "Slits", lamp.Done("fort slits"), window, Vector3.zero, Vector3.zero);
            return end;
        }

        // ---------------------------------------------------------------- the crater rim and the Long Rock

        async void CraterRim()
        {
            Material[] stone = { Solid(t => Earth(t, 0f) * 0.32f, 0.04f, Surface.Rock, 11f), Solid(t => Earth(t, 0.3f) * 0.52f, 0.05f, Surface.Rock, 11f), Solid(t => Earth(t, 0.6f) * 0.72f, 0.05f, Surface.Rock, 11f) };
            Material iron = Solid(t => t.Rock * 0.17f, 0.05f);
            Transform g = Node("Crater Rim", Vector3.zero);
            // Shot through and through: the hole flares toward you, and the rock breaks off in a ragged arch well short of the sky.
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => Torn(a, 14.4f + 5f * (1f - u) * (1f - u), 2.6f, 1270), a => Mathf.Sin(a) > -0.35f ? Torn(a + 0.4f, 27f, 17f, 1271) : 70f, -9f, 8f, 66, 1.1f, stone.Length, (a, r, face) => face == 0 ? 0 : r < 21f ? 0 : r < 30f ? 1 : 2);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Rim", made[i], stone[i], Vector3.zero, Vector3.zero);
            // What is left of the net that was hung across it.
            var net = new Sculpt();
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 26f + 0.15f * Hash(i, 1272), r = 14.2f + 1.5f * Hash(i, 1273);
                net.Beam(Around(a, 23f, -7f), Around(a + 0.1f * (Hash(i, 1274) - 0.5f), r, -5f - 3f * Hash(i, 1275)), 0.24f);
            }
            await Slices.Breath;
            MeshKit.Child(g, "Bars", net.Done("net bars"), iron, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>The ground's own colour, brown to ash grey, with no more of the stage's plum in it than the light gives.</summary>
        static Color Earth(Theme t, float ash) => Color.Lerp(t.Rock, Color.Lerp(new Color(0.44f, 0.33f, 0.21f), new Color(0.45f, 0.42f, 0.36f), ash), 0.88f);

        async void LongRock()
        {
            // Churned earth in the middle, clay on the slopes, and ash along the tops.
            Material[] beds = { Solid(t => Earth(t, 0f) * 0.4f, 0.03f, Surface.Rock, 13f), Solid(t => Earth(t, 0.35f) * 0.62f, 0.04f, Surface.Rock, 13f), Solid(t => Earth(t, 0.8f) * 0.74f, 0.04f, Surface.Rock, 13f) };
            Material brass = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.42f, 0.18f), 0.75f) * 0.58f, 0.08f, Surface.Plate, 5f), dull = Solid(t => Color.Lerp(t.Rock, new Color(0.4f, 0.28f, 0.16f), 0.6f) * 0.36f, 0.05f, Surface.Plate, 5f), mouth = Solid(t => t.Background * 0.5f, 0.03f), steel = Solid(t => t.Rock * 0.22f, 0.05f, Surface.Plate, 5f);
            const int rows = 48, across = 27;
            float Height(float x, float z)
            {
                float u = z / Period * Tunnel.TwoPi, side = Mathf.Abs(x);
                float h = -20.5f + 9f * Ease(20f, 48f, side) + 5f * Ease(26f, 60f, side) * Mathf.Sin(u * 2f + (x > 0f ? 0f : 2.2f)) + 1.1f * Mathf.Sin(u * 3f + x * 0.21f) + 0.7f * Mathf.Sin(u * 5f - x * 0.33f);
                // Shell holes, old and new, one over another.
                for (int i = 0; i < 16; i++)
                {
                    float at = (Hash(i, 1280) - 0.5f) * 92f, dz = Mathf.Repeat(z - Hash(i, 1281) * Period + Period * 0.5f, Period) - Period * 0.5f, big = 6f + 8f * Hash(i, 1282), d = new Vector2(x - at, dz).magnitude / big;
                    h += d < 1f ? -0.34f * big * (1f - d * d) + 0.12f * big * d : 0.12f * big * Mathf.Max(0f, 1f - (d - 1f) * 2.4f);
                }
                return side < 17f ? Mathf.Min(h, -17.4f) : h;
            }
            await Slices.Breath;
            Length[] ground = Loft("Ground", Period, rows, r =>
            {
                var p = new Vector2[across];
                for (int i = 0; i < across; i++) { float u = i / (across - 1f) * 2f - 1f, x = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 1.3f) * 78f; p[i] = new Vector2(x, Height(x, r * Period / rows)); }
                return p;
            }, beds, (r, e) =>
            {
                // One tone to a bed: the trodden middle, the slopes, and the tops that catch the light.
                float wind = 1.6f * Mathf.Sin(r * Tunnel.TwoPi * 2f / rows + (e > 13 ? 1.4f : 0f)), far = Mathf.Abs(e - 12.5f) + wind;
                return far < 4.4f ? 0 : far < 8.6f ? 1 : 2;
            }, 1f);
            await Slices.Breath;
            Smooth(Array.ConvertAll(ground, l => l.Mesh));

            // Shell cases where they were thrown: each longer than the ship, some still smoking.
            void Case(Func<Material, Sculpt> of, Vector3 at, Quaternion q, float r, float tall, bool bright)
            {
                Material m = bright ? brass : dull;
                of(m).Lathe(new[] { new Vector2(0f, 0f), new Vector2(r * 1.12f, 0f), new Vector2(r * 1.12f, 0.24f * r), new Vector2(r * 0.94f, 0.34f * r), new Vector2(r, 0.5f * r), new Vector2(r * 0.96f, tall * 0.8f), new Vector2(r * 0.78f, tall * 0.9f), new Vector2(r * 0.78f, tall), new Vector2(r * 0.7f, tall) }, 14, at, q);
                of(mouth).Lathe(new[] { new Vector2(r * 0.7f, tall), new Vector2(0f, tall * 0.9f) }, 10, at, q);
            }
            var heaps = new Transform[3];
            for (int n = 0; n < heaps.Length; n++)
            {
                await Slices.Breath;
                int salt = 1290 + n * 10;
                heaps[n] = Model("Shell Cases", of =>
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float r = 1.1f + 0.7f * Hash(i, salt), tall = r * (3.6f + 1.4f * Hash(i, salt + 1));
                        // Lying across one another, the last of them on end.
                        Quaternion q = i > 6 ? Quaternion.Euler(14f * (Hash(i, salt + 2) - 0.5f), 0f, 18f * (Hash(i, salt + 3) - 0.5f)) : Quaternion.Euler(90f + 24f * (Hash(i, salt + 2) - 0.5f), 360f * Hash(i, salt + 3), 0f);
                        Case(of, new Vector3(13f * (Hash(i, salt + 4) - 0.5f), i > 6 ? -1.4f : 0.6f + 1.5f * (i / 4), 17f * (Hash(i, salt + 5) - 0.5f)), q, r, tall, i % 3 != 1);
                    }
                }, brass, dull);
            }
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? 1f : -1f, x = side * (24f + 15f * Hash(i, 1320)), z = (i + 0.5f) * Period * 2f / 12f;
                Transform t = Pick(heaps, i);
                t.localRotation = Quaternion.Euler(0f, 360f * Hash(i, 1321), side * 12f);
                Lie(t, x, Height(x, z % Period) + 0.3f, z);
            }
            // Pylons for the shell line, half of them down.
            Transform[] pylon =
            {
                Model("Shell Line", of =>
                {
                    for (int k = 0; k < 4; k++) { float x = k % 2 * 2 - 1, d = k / 2 * 2 - 1; of(steel).Beam(new Vector3(x * 2.4f, -3f, d * 2.4f), new Vector3(x * 0.8f, 17f, d * 0.8f), 0.44f); }
                    for (int k = 0; k < 6; k++) { float w = Mathf.Lerp(2.2f, 0.9f, k / 5f), y = 3f * k; of(steel).Beam(new Vector3(-w, y, -w), new Vector3(w, y + 2.6f, -w), 0.22f).Beam(new Vector3(-w, y, w), new Vector3(w, y + 2.6f, w), 0.22f).Beam(new Vector3(-w, y, -w), new Vector3(-w, y + 2.6f, w), 0.22f); }
                    of(steel).Box(new Vector3(0f, 17.4f, 0f), new Vector3(9f, 0.9f, 1.4f)).Beam(new Vector3(-4f, 17f, 0f), new Vector3(-0.8f, 13f, 0f), 0.3f).Beam(new Vector3(4f, 17f, 0f), new Vector3(0.8f, 13f, 0f), 0.3f);
                    for (int e = -1; e <= 1; e += 2) { of(steel).Beam(new Vector3(e * 3.8f, 17f, 0f), new Vector3(e * 3.8f, 13.4f, 0f), 0.16f); of(brass).Tube(new[] { new Vector3(e * 3.8f, 13.4f, -2.4f), new Vector3(e * 3.8f, 13.4f, 1.2f), new Vector3(e * 3.8f, 13.4f, 2.8f) }, new[] { 0.8f, 0.8f, 0f }, 10); }
                })
            };
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                float side = i % 2 == 0 ? 1f : -1f, x = side * 33f, z = (i + 0.2f) * Period * 2f / 8f;
                Transform t = Pick(pylon, i);
                if (i % 4 == 3) t.localRotation = Quaternion.Euler(18f, 20f, -side * 38f);      // shot over, away from the lane
                Lie(t, x, Height(x, z % Period), z);
            }
            Specks(50, Shine(t => Color.Lerp(t.Fog, t.Accent, 0.5f) * 1.1f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 30f, 0.97f, 1330);
        }

        /// <summary>Lay a thing on the ground of the Long Rock, sunk a little into it.</summary>
        void Lie(Transform t, float x, float y, float z) => Aim(Stream(t, new Vector3(x, y - 1.2f, Back + Mathf.Repeat(z, Span))));

        /// <summary>The landmark of the Long Rock: the derricks of a loading yard along its skyline, searchlights turning among them.</summary>
        Transform Derricks()
        {
            Transform end = Node("Loading Yard", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.7f, t => Color.Lerp(t.Fog, t.Rock, 0.5f) * 1.1f);
            Material lamp = Distant(t => t.Accent * 1.1f);
            Sculpt ridge = new Sculpt(), iron = new Sculpt(), lit = new Sculpt();
            for (int i = 0; i < 17; i++) { float x = (i - 8) * 11f; ridge.Lump(new Vector3(x, -27f + 0.0022f * x * x + 4f * Hash(i, 1340), 5f), new Vector3(12f, 13f + 4f * Hash(i, 1341), 7f), Quaternion.Euler(0f, 0f, 30f * (Hash(i, 1342) - 0.5f)), 0.14f, 12, 8); }
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 25f + 7f * (Hash(i, 1343) - 0.5f), foot = -15f + 0.0022f * x * x, tall = 27f + 13f * Hash(i, 1344), dir = i % 2 == 0 ? 1f : -1f;
                Vector3 head = new Vector3(x, foot + tall, 0f), jib = head + new Vector3(dir * 21f, 6f + 6f * Hash(i, 1345), 0f);
                for (int e = -1; e <= 1; e += 2) iron.Beam(new Vector3(x + e * 4.4f, foot - 4f, 0f), head + new Vector3(e * 1.1f, 0f, 0f), 0.8f).Beam(head + new Vector3(0f, e * 1.1f, 0f), jib, 0.5f);
                for (int k = 0; k < 7; k++) { float u = k / 7f, v = (k + 1f) / 7f, w0 = Mathf.Lerp(4.4f, 1.1f, u), w1 = Mathf.Lerp(4.4f, 1.1f, v), s = k % 2 * 2 - 1; iron.Beam(new Vector3(x - s * w0, foot - 4f + (tall + 4f) * u, 0f), new Vector3(x + s * w1, foot - 4f + (tall + 4f) * v, 0f), 0.4f); }
                iron.Beam(jib, head + new Vector3(-dir * 7f, 7f, 0f), 0.24f).Beam(head, head + new Vector3(-dir * 7f, 7f, 0f), 0.6f).Beam(jib, jib + Vector3.down * 17f, 0.2f);
                // A round on the hook, as big as a ship.
                iron.Tube(new[] { jib + Vector3.down * 30f, jib + Vector3.down * 21f, jib + Vector3.down * 18.4f, jib + Vector3.down * 16.6f }, new[] { 2.4f, 2.4f, 1.7f, 0f }, 10);
                lit.Box(head + new Vector3(0f, 1.6f, -1f), Vector3.one * 1f).Box(jib + new Vector3(0f, 0f, -1f), Vector3.one * 0.7f);
            }
            var sun = new Vector3(-0.45f, 0.75f, -0.5f);
            Relief(end, ridge.Done("yard ridge"), tones, sun, 0.24f);
            Relief(end, iron.Done("derricks"), tones, sun, 0.02f);
            MeshKit.Child(end, "Lamps", lit.Done("derrick lamps"), lamp, Vector3.zero, Vector3.zero);
            // A cone is a card of the halo picture from its middle up: bright at the lamp, soft at the sides, gone at the top.
            Mesh Cone(float foot, float head, float high)
            {
                const int n = 14, half = 5;
                var v = new Vector3[(n + 1) * (half * 2 + 1)]; var uv = new Vector2[v.Length]; var white = new Color[v.Length]; var idx = new int[n * half * 2 * 6];
                for (int k = 0, i = 0; k <= n; k++)
                    for (int e = -half; e <= half; e++, i++) { float u = k / (float)n, x = e / (float)half; v[i] = new Vector3(x * Mathf.Lerp(foot, head, u), u * high, 0f); uv[i] = new Vector2(0.5f + 0.5f * x, 0.5f + 0.5f * u); white[i] = Color.white; }
                for (int k = 0, q = 0; k < n; k++)
                    for (int e = 0; e < half * 2; e++) { int a = k * (half * 2 + 1) + e, b = a + half * 2 + 1; idx[q++] = a; idx[q++] = b; idx[q++] = a + 1; idx[q++] = a + 1; idx[q++] = b; idx[q++] = b + 1; }
                return new Mesh { name = "light cone", vertices = v, uv = uv, colors = white, triangles = idx };
            }
            Mesh wideCone = Cone(1.1f, 15f, 104f), core = Cone(0.5f, 6f, 96f);
            Material ray = Look.Halo(Color.white, 1f);
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3((i - 1) * 37f, -13f, 13f);
                beams.Add(Part(end, "Searchlight", wideCone, ray, at, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>());
                beams.Add(Part(end, "Searchlight", core, ray, at, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>());
                beams.Add(Lit(end, at, 15f, 12f, Color.white, 1f));
            }
            return end;
        }

        // ---------------------------------------------------------------- the blast door and the Magazine

        async void BlastDoor()
        {
            Material[] mats = { Solid(t => t.Rock * 0.16f, 0.05f, Surface.Plate, 5f), Solid(t => t.Rock * 0.34f, 0.06f, Surface.Plate, 10f), Solid(t => t.Rock * 0.52f, 0.07f, Surface.Plate, 14f), Solid(t => new Color(0.42f, 0.3f, 0.1f), 0.08f, Surface.Hazard, 3f) };
            Material lamp = Shine(t => t.Accent * 1.5f);
            Transform g = Node("Blast Door", Vector3.zero);
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 15.4f, a => Mathf.Min(48f / Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(a))), 32f / Mathf.Max(0.02f, Mathf.Abs(Mathf.Sin(a)))), -4f, 7f, 64, 0f, mats.Length, (a, r, face) => face == 0 ? 0 : r < 17.5f ? 3 : r < 27f ? 1 : 2);
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Wall", made[i], mats[i], Vector3.zero, Vector3.zero);
            Sculpt leaf = new Sculpt(), dark = new Sculpt(), lit = new Sculpt();
            // The leaves, thrown open flat against the wall, and the bolts that held them.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                for (int k = 0; k < 5; k++) leaf.Box(new Vector3(s * 33f, -20f + 10f * k, -6.4f), new Vector3(21f, 8.6f, 3f)).Box(new Vector3(s * 33f, -20f + 10f * k, -8.2f), new Vector3(16f, 5.2f, 1f));
                dark.Box(new Vector3(s * 44f, 0f, -6f), new Vector3(3f, 58f, 5f)).Box(new Vector3(s * 22.4f, 0f, -6.6f), new Vector3(1.6f, 52f, 4f));
                for (int k = 0; k < 4; k++) dark.Tube(new[] { new Vector3(s * 23f, -15f + 10f * k, -6.4f), new Vector3(s * 19.6f, -15f + 10f * k, -6.4f) }, new[] { 1.3f, 1.3f }, 10);
            }
            dark.Box(new Vector3(0f, 27f, -6f), new Vector3(96f, 3f, 5f)).Box(new Vector3(0f, -26f, -6f), new Vector3(96f, 3f, 5f));
            await Slices.Breath;
            for (int i = 0; i < 16; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 16f; dark.Box(Around(a, 18.8f, -5f), new Vector3(1.5f, 3f, 2.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); if (i % 2 == 0) lit.Box(Around(a, 18.8f, -6.4f), new Vector3(0.5f, 1.2f, 0.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            await Slices.Breath;
            MeshKit.Child(g, "Leaves", leaf.Done("door leaves"), mats[2], Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Bolts", dark.Done("door bolts"), mats[0], Vector3.zero, Vector3.zero);
            await Slices.Breath;
            MeshKit.Child(g, "Lamps", lit.Done("door lamps"), lamp, Vector3.zero, Vector3.zero);
            await Slices.Breath;
            Portal(g);
        }

        async void Magazine()
        {
            Material frame = Solid(t => t.Rock * 0.3f, 0.06f, Surface.Plate, 6f), wall = Solid(t => t.Rock * 0.2f, 0.05f, Surface.Plate, 12f), trim = Solid(t => t.Rock * 0.5f, 0.07f, Surface.Plate, 5f);
            Material body = Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.35f, 0.3f), 0.6f) * 0.62f, 0.07f, Surface.Plate, 8f), band = Solid(t => new Color(0.52f, 0.2f, 0.08f), 0.12f), copper = Solid(t => new Color(0.44f, 0.24f, 0.12f), 0.08f, Surface.Plate, 4f), glow = Shine(t => t.Accent * 1.35f);

            void Round(Func<Material, Sculpt> of, Vector3 at, Quaternion q, float r, float tall)
            {
                of(copper).Lathe(new[] { new Vector2(0f, 0f), new Vector2(r * 0.92f, 0f), new Vector2(r * 0.92f, tall * 0.05f), new Vector2(r * 1.04f, tall * 0.07f), new Vector2(r * 1.04f, tall * 0.12f) }, 14, at, q);
                of(body).Lathe(new[] { new Vector2(r, tall * 0.12f), new Vector2(r, tall * 0.56f) }, 14, at, q).Lathe(new[] { new Vector2(r, tall * 0.62f), new Vector2(r * 0.86f, tall * 0.76f), new Vector2(r * 0.55f, tall * 0.9f), new Vector2(r * 0.16f, tall) }, 14, at, q);
                of(band).Lathe(new[] { new Vector2(r * 1.01f, tall * 0.56f), new Vector2(r * 1.01f, tall * 0.62f) }, 14, at, q);
            }
            // A bay of the racks: rounds stood in rows behind their rails, a gallery along them, and the furnace light coming up between.
            var racks = new Transform[2];
            for (int n = 0; n < racks.Length; n++)
            {
                await Slices.Breath;
                int kind = n;
                racks[n] = Model("Shell Rack", of =>
                {
                    for (int e = -1; e <= 1; e += 2) of(frame).Box(new Vector3(3.6f, 0f, e * 10.4f), new Vector3(7f, 44f, 1.3f)).Box(new Vector3(0.7f, 0f, e * 10.4f), new Vector3(1.4f, 44f, 2.2f));
                    of(wall).Box(new Vector3(9f, 0f, 0f), new Vector3(1f, 46f, 22f));
                    for (int tier = 0; tier < 3; tier++)
                    {
                        float y = -21f + 14.6f * tier;
                        of(frame).Box(new Vector3(4.4f, y, 0f), new Vector3(8.6f, 1f, 20f));
                        of(trim).Box(new Vector3(0.5f, y + 4f, 0f), new Vector3(0.4f, 0.5f, 20f)).Box(new Vector3(0.5f, y + 8.4f, 0f), new Vector3(0.4f, 0.5f, 20f));
                        of(glow).Box(new Vector3(8.4f, y + 1f, 0f), new Vector3(0.2f, 0.5f, 19f));
                        for (int k = 0; k < 4; k++)
                        {
                            if (kind == 1 && tier == 1 && k > 1) continue;     // these have gone to the guns
                            Round(of, new Vector3(4.2f, y + 0.5f, -7.2f + 4.8f * k), Quaternion.identity, 2f, 12.4f);
                        }
                    }
                    if (kind == 1) of(trim).Box(new Vector3(3.6f, -3f, 4.6f), new Vector3(5f, 1.2f, 7f)).Beam(new Vector3(2f, -3f, 2f), new Vector3(2f, 7f, 2f), 0.5f).Beam(new Vector3(2f, -3f, 7f), new Vector3(2f, 7f, 7f), 0.5f);
                }, body, copper);
            }
            int bays = 2 * Mathf.RoundToInt(Span / 34f);
            await Slices.Breath;
            for (int i = 0; i < bays; i++) Beside(Pick(racks, i), i % 2 == 0 ? 1f : -1f, 0f, 16.5f, (i / 2 + 0.5f) * Span * 2f / bays);

            // Between the bays, the hoists: a round going up on its chains; and the crane rails overhead.
            Transform[] hoist =
            {
                Model("Shell Hoist", of =>
                {
                    for (int e = -1; e <= 1; e += 2) of(frame).Beam(new Vector3(3f, -24f, e * 2.8f), new Vector3(3f, 25f, e * 2.8f), 0.9f).Beam(new Vector3(1.6f, 9f, e * 1.4f), new Vector3(1.6f, 25f, e * 1.4f), 0.2f);
                    for (int k = 0; k < 8; k++) of(frame).Beam(new Vector3(3f, -22f + 6f * k, -2.8f), new Vector3(3f, -17f + 6f * k, 2.8f), 0.3f);
                    of(trim).Box(new Vector3(1.8f, -5f, 0f), new Vector3(3.4f, 0.8f, 5f)).Box(new Vector3(1.8f, 9f, 0f), new Vector3(1.8f, 0.8f, 4f));
                    Round(of, new Vector3(1.8f, -4.6f, 0f), Quaternion.identity, 1.7f, 11f);
                }, body, copper)
            };
            await Slices.Breath;
            for (int i = 0; i < bays; i++) Beside(Pick(hoist, i), i % 2 == 0 ? 1f : -1f, 0f, 16f, (i / 2 + 1f) * Span * 2f / bays);
            Transform[] crane =
            {
                Model("Shell Crane", of =>
                {
                    // Cut like everything else, with +x away from the rail: here that is up.
                    for (int e = -1; e <= 1; e += 2) of(frame).Box(new Vector3(1.4f, 0f, e * 2.2f), new Vector3(1.8f, 50f, 0.8f));
                    for (int k = 0; k < 9; k++) of(frame).Beam(new Vector3(1.4f, -22f + 5.5f * k, -2.2f), new Vector3(1.4f, -17f + 5.5f * k, 2.2f), 0.34f);
                    of(trim).Box(new Vector3(3.2f, 6f, 0f), new Vector3(2.4f, 7f, 5.6f)); of(glow).Box(new Vector3(0.44f, 0f, -2.4f), new Vector3(0.16f, 30f, 0.3f));
                    Round(of, new Vector3(2.6f, -13f, -3f), Quaternion.Euler(90f, 0f, 0f), 1.5f, 8f);
                }, body, copper)
            };
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Flank(Pick(crane, i), Mathf.PI * 0.5f, 16.5f + 2f * (i % 2), (i + 0.25f) * Span / 4f);
            // The pit under it all, with the furnaces at the bottom.
            await Slices.Breath;
            Loft("Pit", 34f, 2, r => new[] { new Vector2(-27f, -19f), new Vector2(-13f, -21f), new Vector2(-12f, -31f), new Vector2(12f, -31f), new Vector2(13f, -21f), new Vector2(27f, -19f) }, new[] { wall, frame, Shine(t => t.Accent * 0.55f) }, (r, e) => e == 2 ? 2 : e == 0 || e == 4 ? 1 : 0, 1f);
            await Slices.Breath;
            Loft("Pit Beams", 17f, 4, r => new[] { new Vector2(-13f, -21.4f), new Vector2(13f, -21.4f) }, new[] { frame }, (r, e) => r == 0 ? 0 : -1, 1f);
            Specks(70, Shine(t => t.Accent * 1.2f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 26f, 0.92f, 1360);
        }

        /// <summary>The landmark of the Magazine: the breech of a gun standing open, its screw turning a notch at a time.</summary>
        Transform OpenBreech()
        {
            Transform end = Node("Open Breech", Vector3.zero);
            Material[] tones = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(t.Rock, t.Accent, 0.25f) * 0.72f), hot = Tones(4, t => t.Accent * 0.2f, t => Color.Lerp(t.Accent, new Color(1f, 0.85f, 0.5f), 0.5f) * 1.2f);
            Sculpt ring = new Sculpt(), thread = new Sculpt(), works = new Sculpt();
            void Turned(Sculpt s, float r0, float r1, float z0, float z1, float a0, float a1, int parts)
            {
                for (int i = 0; i < parts; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)parts), b = Mathf.Lerp(a0, a1, (i + 1f) / parts), m = (a + b) * 0.5f;
                    s.Face(Around(a, r0, z0), Around(b, r0, z0), Around(b, r1, z0), Around(a, r1, z0), Vector3.back).Face(Around(a, r0, z0), Around(b, r0, z0), Around(b, r0, z1), Around(a, r0, z1), -Around(m, 1f, 0f)).Face(Around(a, r1, z0), Around(b, r1, z0), Around(b, r1, z1), Around(a, r1, z1), Around(m, 1f, 0f));
                }
            }
            Turned(ring, 23f, 33f, 0f, 14f, 0f, Tunnel.TwoPi, 48); Turned(ring, 21.6f, 25f, -3f, 0f, 0f, Tunnel.TwoPi, 48);
            // An interrupted screw: six lands of thread in steps, and six gaps for the block to slide in by.
            for (int k = 0; k < 6; k++) for (int n = 0; n < 4; n++) Turned(thread, 17.4f + 0.9f * n, 23f, 1f + 2.6f * n, 2.6f + 2.6f * n, k * Tunnel.TwoPi / 6f, (k + 0.52f) * Tunnel.TwoPi / 6f, 6);
            for (int i = 0; i < 12; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 12f; works.Tube(new[] { Around(a, 29f, -1.6f), Around(a, 29f, 1f) }, new[] { 1.5f, 1.7f }, 8); }
            // The block on its hinge, swung clear to the right, and the cradle the whole gun lies in.
            Quaternion swung = Quaternion.Euler(0f, 62f, 0f);
            var hinge = new Vector3(39f, 0f, -4f);
            for (int n = 0; n < 4; n++) works.Tube(new[] { hinge + swung * new Vector3(0f, 0f, 3f * n), hinge + swung * new Vector3(0f, 0f, 3f * n + 2.8f) }, new[] { 17f - 0.9f * n, 17f - 0.9f * n }, 24);
            works.Box(new Vector3(35f, 9f, 1f), new Vector3(9f, 5f, 6f)).Box(new Vector3(35f, -9f, 1f), new Vector3(9f, 5f, 6f));
            for (int s = -1; s <= 1; s += 2) { works.Beam(new Vector3(s * 52f, -46f, 8f), new Vector3(s * 27f, -17f, 8f), 7f).Box(new Vector3(s * 34f, -31f, 7f), new Vector3(18f, 13f, 9f), Quaternion.Euler(0f, 0f, s * 24f)); }
            works.Box(new Vector3(0f, -39f, 6f), new Vector3(80f, 9f, 9f));
            var sun = new Vector3(0.3f, 0.65f, -0.6f);
            Relief(end, ring.Done("breech ring"), tones, sun, 0.08f);
            Relief(end, works.Done("breech works"), tones, sun, 0.2f);
            breech = Node("Screw", Vector3.zero);
            breech.SetParent(end, false);
            Relief(breech, thread.Done("breech screw"), tones, new Vector3(0f, 0f, -1f), 0.22f);
            // Down the bore, hotter the deeper.
            for (int i = 0; i < 4; i++) Relief(end, MeshKit.Arc(17.6f - 4.4f * (i + 1) + 0f, 17.6f - 4.4f * i, 0f, Tunnel.TwoPi, 40, 0.1f), new[] { hot[i] }, Vector3.back);
            hearth = Lit(end, new Vector3(0f, 0f, -5f), 74f, 66f, Color.white, 1f);
            return end;
        }
    }
}
