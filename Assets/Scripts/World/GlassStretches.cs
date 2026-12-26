using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 44, The Glass Desert (RSG-T272). The Breakers, dunes that lightning melted as they moved, so that they stand as waves of
    /// glass and curl right over the lane; in at the gate of the city the sand had covered, and up the Buried Avenue, its towers
    /// leaning and the sand banked to their windows; and out over the last ridge on to the Strike, a pan of black glass under the storm that
    /// made it all, with the trees the lightning grew in the ground standing where the wind has dug them out. The Burrower lives there.
    /// </summary>
    public sealed class GlassStretches : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<GlassStretches>(44);

        readonly List<Transform> bolts = new List<Transform>();

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Breakers", Build = Breakers, Mark = Sundown,
                Look = t => { t.FogStart = 38f; t.FogEnd = 178f; },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.22f, Size = 32f, From = 200f, To = 340f }
            },
            new District
            {
                Name = "The Buried Avenue", From = 0.32f, Gate = CityGate, Build = Avenue, Mark = Temple,
                Look = t => { t.Rock = new Color(0.5f, 0.41f, 0.32f); t.Accent = new Color(1f, 0.85f, 0.58f); t.Fog = new Color(0.4f, 0.31f, 0.21f); t.Background = new Color(0.27f, 0.2f, 0.135f); t.FogStart = 20f; t.FogEnd = 135f; },
                Air = new Surrounds.Place { Banks = 48, Thick = 0.4f, Size = 30f, Pale = 0.1f }
            },
            new District
            {
                Name = "The Strike", From = 0.66f, Gate = Ridge, Build = Strike, Mark = Storm,
                Look = t => { t.Rock = new Color(0.26f, 0.24f, 0.27f); t.Accent = new Color(0.52f, 0.8f, 1f); t.Fog = new Color(0.075f, 0.085f, 0.125f); t.Background = new Color(0.022f, 0.026f, 0.045f); t.FogStart = 34f; t.FogEnd = 175f; },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.3f, Size = 34f, From = 195f, To = 345f }
            }
        };

        protected override void Stir(float dt)
        {
            // Two or three strokes close together, a long way off, then none for a while.
            for (int i = 0; i < bolts.Count; i++)
            {
                float at = Mathf.Repeat(Clock * 0.21f + i * 0.37f, 1f);
                bool on = at < 0.012f || (at > 0.022f && at < 0.05f);
                if (bolts[i].gameObject.activeSelf != on) bolts[i].gameObject.SetActive(on);
            }
        }

        Material Glass(System.Func<Theme, Color> mix, float glow)
        {
            // Waves, pan and splinters are all the one melt, with its layers in it.
            return Grained(Grain.Kind.Glass, mix, glow, 24f, 0.62f, 0.6f);
        }

        Material[] Sand(float dark, float pale) => Run(3, dark, pale, Surface.Sand, 14f, t => t.Rock, 0.12f);

        // ---------------------------------------------------------------- the Breakers

        async void Breakers()
        {
            Material[] sand = Sand(0.62f, 0.95f);
            Material[] glass =
            {
                Glass(t => Color.Lerp(t.Rock * 0.35f, t.Accent * 0.32f, 0.75f), 0.35f), Glass(t => Color.Lerp(t.Rock * 0.45f, t.Accent * 0.48f, 0.8f), 0.45f),
                Glass(t => Color.Lerp(t.Rock * 0.6f, t.Accent * 0.68f, 0.85f), 0.6f), Glass(t => Color.Lerp(t.Rock, t.Accent, 0.8f) * 0.9f, 0.75f)
            };

            // The dunes that were still sand: long slip faces, their crests winding.
            Sweep("Dunes", Half, 28, z =>
            {
                float u = Round(z), a = 5f * Mathf.Sin(u), b = 6f * Mathf.Sin(u + 2.2f), h = 3f * Mathf.Sin(u * 2f + 0.8f);
                return new[]
                {
                    new Vector2(-120f, -8f), new Vector2(-92f + a, 7f + h), new Vector2(-84f + a, -4f), new Vector2(-64f, -14f), new Vector2(-46f + b, -4f - h), new Vector2(-38f + b, -14f), new Vector2(-22f, -20f), new Vector2(-10f, -20.5f),
                    new Vector2(1f, -19.8f + 0.4f * h), new Vector2(11f, -20.6f), new Vector2(24f, -19f), new Vector2(40f + a, -5f + h), new Vector2(47f + a, -14f), new Vector2(66f, -15f), new Vector2(88f + b, 4f - h), new Vector2(96f + b, -7f), new Vector2(125f, -10f)
                };
            }, sand, (r, e) => 1, 1f);

            // Two waves in turn, one down each side, each standing up out of the sand, curling over and going down again.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                int side = s;
                const int face = 18;
                Sweep("Breaker", Half, 64, z =>
                {
                    float u = Mathf.Repeat(z / Half + (side > 0 ? 0f : 0.5f), 1f), up = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 1.25f - 0.18f), 0.7f);
                    // Here and there a piece of the lip has cracked off.
                    int bit = Mathf.FloorToInt(u * 26f);
                    float bite = Hash(bit, side + 205) < 0.2f ? up * (6f + 12f * Hash(bit, side + 206)) : 1.2f * Hash(bit, side + 207), end = Mathf.Lerp(-58f, 104f, up), wide = 15.6f + 7f * (1f - up);
                    var p = new Vector2[face * 2 + 1];
                    for (int i = 0; i <= face; i++)
                    {
                        float v = i / (float)face, a = Mathf.Lerp(-66f, end, v) - bite * Mathf.Pow(v, 9f), r = wide + 0.55f * (1f + Mathf.Sin(a * 0.16f + u * 6f * Mathf.PI)) * (1f - v) + 2.5f * (1f - v) * (1f - v);
                        p[i] = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad) * r * side, Mathf.Sin(a * Mathf.Deg2Rad) * r);
                    }
                    // Down its back: thick where it stands, a blade at the lip.
                    for (int i = 1; i <= face; i++)
                    {
                        float v = i / (float)face, a = Mathf.Lerp(end - 1f, -52f, v) - bite * Mathf.Pow(1f - v, 9f), r = wide + 0.5f + 7.5f * v * v + 14f * Mathf.Pow(v, 5f);
                        p[face + i] = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad) * r * side, Mathf.Sin(a * Mathf.Deg2Rad) * r - 5f * v * v);
                    }
                    return p;
                }, glass, (r, e) => e < 5 ? 0 : e < 11 ? 1 : e < 16 ? 2 : e <= face ? 3 : e < face + 4 ? 2 : e < face + 9 ? 1 : 0, side);
            }

            // Glass that froze as it splashed: drops and hooks standing round the feet of the waves.
            var splash = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var s = Sculpts(2);
                for (int i = 0; i < 9; i++)
                {
                    float a = (i / 9f - 0.5f) * 2.2f, high = 4f + 6f * Hash(i, k + 200);
                    Vector3 foot = new Vector3(27f + 5f * Mathf.Sin(a * 2f), -20f, a * 9f), way = new Vector3(2.5f, high, 2f * a);
                    s[i % 2].Tube(new[] { foot, foot + way * 0.5f, foot + way + new Vector3(1.5f, 0f, 0f), foot + way + new Vector3(3.4f, -0.8f, 0.5f) }, new[] { 1.3f, 0.7f, 0.42f, 0f }, 7);
                    s[1].Lump(foot + way + new Vector3(3.8f, -2f - 2f * Hash(i, k + 203), 0.5f), Vector3.one * 0.5f, Quaternion.identity, 0.05f, 7, 5);
                }
                splash[k] = Cast("splash", true, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Set("Splash", splash[i % 3], new[] { glass[1], glass[3] }, (i + 0.5f) * Span / 10f, 0f, i % 2 == 0);
            Flecks(Shine(t => Color.Lerp(t.Rock, Color.white, 0.3f) * 0.7f), 10, 8, 0.07f, 14.6f, 30f, 1.5f, 9f);
        }

        /// <summary>The sun going down behind breakers as big as hills.</summary>
        Transform Sundown()
        {
            Transform n = Node("Sundown", Vector3.zero);
            Part(n, "Sun", new Sculpt().Lathe(new[] { new Vector2(0f, 0f), new Vector2(15f, 0f) }, 48, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Done("sun"), Distant(t => new Color(1f, 0.74f, 0.42f)), new Vector3(16f, 13f, 60f), Vector3.zero, Vector3.one);
            float High(float x, float z)
            {
                // Ranks of crests, steep on the side they were running to.
                float w = Mathf.Repeat((x + 0.8f * z + 9f * Mathf.Sin(z * 0.09f)) / 74f, 1f), crest = w < 0.74f ? Mathf.Pow(w / 0.74f, 1.7f) : Mathf.Pow((1f - w) / 0.26f, 0.6f);
                return -26f + (10f + 16f * Mathf.PerlinNoise(x * 0.012f + 3f, 1f) + 5f * Mathf.InverseLerp(-30f, 40f, z)) * crest;
            }
            Relief(n, Land(130, 22, -170f, 170f, -34f, 44f, High), Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.35f), 0.75f, 0.2f), new Vector3(0.5f, 0.35f, 0.4f).normalized);
            Before(n).Glow(new Vector3(16f, 13f, 40f), new Vector3(92f, 80f, 1f), t => new Color(0.6f, 0.34f, 0.13f));
            return n;
        }

        // ---------------------------------------------------------------- the Buried Avenue

        Material[] Courses(float bright = 1f) => new[]
        {
            Solid(t => t.Rock * (0.72f * bright), 0.1f, Surface.Stone, 9f), Solid(t => Color.Lerp(t.Rock, t.Accent, 0.18f) * (0.85f * bright), 0.12f, Surface.Stone, 11f), Solid(t => Color.Lerp(t.Rock, t.Background, 0.4f) * 0.2f, 0.03f)
        };

        async void CityGate()
        {
            Material[] stone = Courses();
            Transform g = Hole("City Wall", new[] { stone[0], stone[2] }, (a, u) => 16.4f, a => 62f, -7f, 7f, 0.5f, (a, r, f) => f == 0 ? 1 : 0, false);
            var ring = Sculpts(3);
            await Slices.Breath;
            for (int f = -1; f <= 1; f += 2)
                for (int i = 0; i < 30; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 30f;
                    if (Hash(i, f + 210) < 0.1f) continue;
                    Ashlar(ring[1], Around(a, 17f + 0.4f * (i % 2), f * 7.6f), new Vector3(3.6f, 3.3f, 2.2f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), i);
                }
            for (int k = -1; k <= 1; k += 2)
            {
                await Slices.Breath;
                Tower(ring, new Vector3(34f * k, -34f, -7f), Quaternion.Euler(0f, 0f, -2f * k), 15f, 13f, 9, 8f, 4, 5 + k);
                for (int i = 0; i < 9; i++) Ashlar(ring[0], new Vector3((22f + 3f * i) * k, -19f + 2.5f * Hash(i, k + 212), -10f - 4f * Hash(i, k + 213)), new Vector3(3f, 2f, 2.4f), Quaternion.Euler(50f * Hash(i, 1), 90f * Hash(i, 2), 40f * Hash(i, 3)), i + 50);
            }
            await Slices.Breath;
            for (int i = 0; i < 3; i++) On(g, stone[i], ring[i]);
            await Slices.Breath;
            Portal(g);
        }

        async void Avenue()
        {
            Material[] sand = Sand(0.72f, 1f), stone = Courses();
            Material pour = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.12f), 0.14f, Surface.Sand, 9f);
            Sweep("Street", Half, 26, z =>
            {
                float u = Round(z), a = 1.5f * Mathf.Sin(u * 2f), b = 1.5f * Mathf.Sin(u * 3f + 1f);
                return new[]
                {
                    new Vector2(-95f, 2f), new Vector2(-60f, -3f + a), new Vector2(-44f, -9f + b), new Vector2(-30f, -13.5f - a), new Vector2(-21f + b, -16.5f), new Vector2(-12f, -19.4f), new Vector2(-4f, -20.2f), new Vector2(5f, -20f),
                    new Vector2(13f, -19.2f), new Vector2(22f + a, -16f), new Vector2(31f, -12.5f + b), new Vector2(45f, -9f - a), new Vector2(60f, -2f), new Vector2(95f, 3f)
                };
            }, sand, (r, e) => 1, 1f);

            // The towers of the avenue: each has gone down and over in its own way, and is still going.
            const int kinds = 5, rows = 9;
            var tower = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                var s = Sculpts(4);
                float lean = new[] { 3f, -9f, 5f, -14f, 0f }[k], w = 12f + 2f * (k % 3), foot = -40f + 5f * (k % 4), x = 24f + w * 0.5f + (lean < 0f ? 9f : 1f);
                Quaternion q = Quaternion.Euler(4f * (k % 3 - 1), 6f * (k % 3 - 1), lean);
                int storeys = k == 1 ? 6 : 9 - k % 3;
                Tower(s, new Vector3(x, foot, 0f), q, w, w * 0.9f, storeys, 7.4f, 3 + k % 2, k * 11, k != 2);
                if (k == 2)
                {
                    // One that kept its head: a stepped crown and a spike of old metal.
                    Vector3 P(float y) => new Vector3(x, foot, 0f) + q * new Vector3(0f, y, 0f);
                    float top = storeys * 7.4f;
                    for (int i = 0; i < 4; i++) Ashlar(s[1], P(top + 1f + 2.2f * i), new Vector3(9f - 2f * i, 2.3f, 9f - 2f * i), q, i);
                    s[2].Tube(new[] { P(top + 8f), P(top + 22f) }, new[] { 0.6f, 0f }, 6);
                }
                // The drift that the wind has banked against its face.
                for (int i = 0; i < 3; i++)
                {
                    Vector3 heap = new Vector3(x - w * (0.5f - 0.05f * i), -21f, (i - 1f) * w * 0.42f);
                    float high = 5f + 6f * Hash(i, k + 220);
                    s[3].Tube(new[] { heap, heap + new Vector3(0.6f, high * 0.55f, 0f), heap + new Vector3(1.4f, high * 0.9f, 0f), heap + new Vector3(2f, high, 0f) }, new[] { 7.5f, 3.6f, 1.2f, 0f }, 11);
                }
                tower[k] = Cast("tower", false, s);
                Smooth(tower[k][3]);
            }
            Material[] of = { stone[0], stone[1], stone[2], pour };
            await Slices.Breath;
            for (int i = 0; i < rows; i++)
                for (int s = 0; s < 2; s++)
                    Set("Tower", tower[(i * 2 + s * 3) % kinds], of, (i + 0.25f + 0.5f * s) * Span / rows, 0f, s == 1);

            // A bridge that joined two of them, and the lintels and drums lying in the street.
            var fallen = new Mesh[3][];
            for (int k = 0; k < 3; k++)
            {
                await Slices.Breath;
                var s = Sculpts(2);
                for (int i = 0; i < 6; i++)
                    if ((i + k) % 3 == 0)
                    {
                        Vector3 at = new Vector3((Hash(i, k + 230) - 0.5f) * 30f, -19.6f, (i - 2.5f) * 4f), way = Quaternion.Euler(6f, 360f * Hash(i, k + 231), 0f) * Vector3.forward * 2.6f;
                        s[1].Tube(new[] { at - way, at + way }, new[] { 1.5f, 1.4f }, 12);
                        s[1].Tube(new[] { at + way * 1.02f, at + way * 1.2f }, new[] { 1.8f, 1.8f }, 12);
                    }
                    else Ashlar(s[0], new Vector3((Hash(i, k + 232) - 0.5f) * 34f, -19.4f, (i - 2.5f) * 4f), new Vector3(3.4f, 1.8f, 2.2f), Quaternion.Euler(16f * Hash(i, 4), 180f * Hash(i, k + 5), 14f * Hash(i, 6)), i + k * 9);
                fallen[k] = Cast("fallen", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Set("Fallen", fallen[i % 3], stone, (i + 0.4f) * Span / 8f);
            var span = Sculpts(3);
            for (int i = 0; i <= 14; i++)
            {
                await Slices.Breath;
                float x = (i / 14f - 0.5f) * 44f;
                if (i == 6 || i == 7) continue;                     // its middle fell out
                Ashlar(span[i % 2], new Vector3(x, 20.5f - 0.012f * x * x + 0.3f * Hash(i, 235), 0f), new Vector3(3.3f, 2.6f, 5f), Quaternion.Euler(0f, 0f, -1.4f * x), i);
                if (i % 2 == 0) for (int k = -1; k <= 1; k += 2) span[1].Box(new Vector3(x, 22.8f - 0.012f * x * x, 2.1f * k), new Vector3(0.5f, 2.4f, 0.5f));
            }
            Mesh[] bridge = Cast("bridge", false, span);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Set("Bridge", bridge, stone, (i + 0.52f) * Span / 3f);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float side = i % 2 * 2f - 1f; Card(false, i, new Vector3(side * (19f + 10f * Hash(i, 240)), -13f + 5f * Hash(i, 241), (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, 12f * side), new Vector2(34f, 11f), 0.5f, t => Color.Lerp(t.Fog, t.Rock, 0.5f), 0.4f); }
            Flecks(pour, 12, 12, 0.06f, 14.4f, 26f, 5f, 12f);
        }

        /// <summary>At the head of the avenue, what is left of a stepped temple: its great gate and two broken pylons, dark against the dust.</summary>
        Transform Temple()
        {
            Transform n = Node("Temple", Vector3.zero);
            var s = new Sculpt();
            var back = new Sculpt();

            // A piece of wall laid block by block. Its top is eaten away by bite, blocks are gone from it, and it has windows in rows.
            void Wall(Vector3 foot, float wide, float high, float deep, Quaternion q, float bite, int bays, int seed, bool open)
            {
                int across = Mathf.Max(2, Mathf.RoundToInt(wide / 2.6f)), up = Mathf.RoundToInt(high / 2.6f);
                float w = wide / across, h = high / up;
                for (int c = 0; c < across; c++)
                {
                    float left = high - bite * (0.65f * Mathf.PerlinNoise(c * 0.45f + seed * 3.1f, seed) + 0.5f * Hash(c, seed + 500));
                    for (int r = 0; r < up; r++)
                    {
                        float y = (r + 0.5f) * h;
                        if (y > left) break;
                        bool edge = c == 0 || c == across - 1, window = open && r % 5 > 1 && r % 5 < 4 && !edge && (c + 1) % Mathf.Max(2, across / bays) == 0;
                        if (window || Hash(c * 7 + r, seed + 501) < (edge ? 0.1f : 0.025f)) continue;
                        // A course stands proud over every row of windows.
                        float proud = r % 5 == 4 ? 1.3f : 0.7f * Hash(c + r * 5, seed + 502);
                        s.Box(foot + q * new Vector3((c + 0.5f - across * 0.5f) * w, y, -0.5f * proud), new Vector3(w * 1.01f, h * 1.01f, deep + proud), q);
                    }
                }
                float whole = high - bite;
                for (int r = 0; r * 6f < whole; r++) back.Box(foot + q * new Vector3(0f, r * 6f + 3f, deep * 0.3f), new Vector3(wide * 0.8f, 6.02f, deep * 0.5f), q);
            }
            // The steps go up on either hand of the way through, with the sky at the far end of it.
            for (int i = 0; i < 7; i++)
                for (int k = -1; k <= 1; k += 2)
                {
                    float w = 39f - 4.75f * i;
                    Wall(new Vector3((8.8f + w * 0.5f) * k, -30f + 7.6f * i, -17f + 5.5f * i), w, 7.8f, 6f, Quaternion.identity, i < 3 ? 1f : 5.5f, 9, i + 3 + k * 40, false);
                }
            for (int k = -1; k <= 1; k += 2)
            {
                Quaternion lean = Quaternion.Euler(0f, 0f, 2.5f * k), over = Quaternion.Euler(0f, 0f, 2f * k);
                Wall(new Vector3(10.6f * k, -27f, -24f), 8f, 64f, 9f, lean, k < 0 ? 3f : 9f, 2, k + 20, true);
                Wall(new Vector3(45f * k, -36f, -12f), 13f, k < 0 ? 78f : 62f, 11f, over, 17f, 3, k + 24, true);
            }
            // The lintel, cracked through and dropped a little on the right.
            Wall(new Vector3(-6.2f, 31.5f, -24.5f), 17f, 7.5f, 10f, Quaternion.Euler(0f, 0f, -1.5f), 4f, 9, 31, false);
            Wall(new Vector3(9.4f, 29.4f, -24.5f), 11f, 7f, 10f, Quaternion.Euler(0f, 0f, -7f), 5f, 9, 33, false);

            // Darker than the sky all over, a little light down the left of things, and lost in the dust from the ground up.
            Material stone = Ramp(t => t.Background * 0.16f, t => t.Background * 0.38f, t => t.Background * 0.64f, t => Color.Lerp(t.Background, t.Fog, 0.3f) * 0.8f);
            Vector3 sun = new Vector3(-0.75f, 0.5f, -0.35f).normalized;
            float Dust(Vector3 v) => Mathf.Pow(Mathf.InverseLerp(20f, -26f, v.y), 1.5f);
            Modelling.Shade(n, s.Done("temple"), stone, (v, way) => Mathf.Lerp(0.14f + 0.44f * Mathf.Clamp01(Vector3.Dot(way, sun)) + 0.12f * Modelling.Noise(v * 0.23f, 9f) + 0.0022f * (v.z + 24f), 0.98f, Dust(v)));
            Modelling.Shade(n, back.Done("temple dark"), stone, (v, way) => Mathf.Lerp(0.02f, 0.9f, Dust(v)));
            Before(n).Glow(new Vector3(0f, 46f, 40f), new Vector3(150f, 90f, 1f), t => t.Fog * 0.5f);
            return n;
        }

        // ---------------------------------------------------------------- the Strike

        /// <summary>The last ridge, fused right through: a hole blown in it, its glass standing out in splinters all round.</summary>
        async void Ridge()
        {
            Material[] m = { Solid(t => t.Rock * 0.45f, 0.06f, Surface.Rock, 14f), Solid(t => t.Rock * 0.75f, 0.08f, Surface.Sand, 14f), Glass(t => t.Accent * 0.2f, 0.3f), Glass(t => t.Accent * 0.5f, 0.5f) };
            Transform g = Hole("Ridge", m, (a, u) => 15f + 1.5f * Uneven(a, u * 1.5f + 2f), a => 78f - 40f * Mathf.Max(0f, Mathf.Sin(a)), -10f, 10f, 4f, (a, r, f) => f == 0 ? 2 : r < 21f ? 2 : r < 32f ? 0 : 1);
            var s = Sculpts(2);
            for (int i = 0; i < 46; i++)
            {
                await Slices.Breath;
                float a = (i + 0.6f * Hash(i, 250)) * Tunnel.TwoPi / 46f, r = 17f + 5f * Hash(i, 251), size = 0.7f + 1.1f * Hash(i, 252);
                Vector3 foot = Around(a, r, -8f), way = new Vector3(Mathf.Cos(a) * 0.7f, Mathf.Sin(a) * 0.7f, -1f).normalized * (6f + 9f * Hash(i, 253));
                s[i % 2].Tube(new[] { foot, foot + way * 0.6f, foot + way }, new[] { size, size * 0.7f, 0f }, 5, 0.6f);
            }
            On(g, m[2], s[0]);
            On(g, m[3], s[1]);
            await Slices.Breath;
            Portal(g, 2f);
        }

        async void Strike()
        {
            Material[] pan = { Glass(t => Color.Lerp(t.Rock, t.Accent, 0.2f) * 0.2f, 0.08f), Glass(t => Color.Lerp(t.Rock, t.Accent, 0.25f) * 0.27f, 0.08f), Glass(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.36f, 0.1f) }, sand = Sand(0.45f, 0.7f);
            Material tree = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.16f) * 0.75f, 0.12f, Surface.Rock, 6f), clear = Glass(t => Color.Lerp(t.Rock, t.Accent, 0.7f) * 0.62f, 0.4f);

            // Sand below, seen in the cracks, and drifts lying over the edge of the pan at the sides.
            Sweep("Sand", Half, 24, z =>
            {
                float u = Round(z), a = 4f * Mathf.Sin(u), b = 3f * Mathf.Sin(u * 2f + 1f);
                return new[] { new Vector2(-125f, -14f), new Vector2(-88f + a, -11f), new Vector2(-70f + a, -20f), new Vector2(-56f + b, -16f), new Vector2(-44f, -21.8f), new Vector2(0f, -21.8f), new Vector2(46f, -21.8f), new Vector2(60f - a, -15f), new Vector2(74f + b, -20f), new Vector2(92f, -12f), new Vector2(125f, -15f) };
            }, sand, (r, e) => e == 4 || e == 5 ? 0 : 1, 1f);
            const int bays = 9, kinds = 4;
            const float bay = Span / bays;
            var sheet = new Mesh[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                await Slices.Breath;
                Sculpt[] s = Sculpts(3);
                for (int i = -5; i <= 5; i++)
                    for (int j = 0; j < 2; j++)
                        Slab(s[(int)(Hash(i * 3 + j, k + 260) * 2.99f)], new Vector3((i + (j % 2) * 0.5f) * 10.6f, -21.4f + 0.7f * Hash(i, j + k * 3), (j - 0.5f) * bay * 0.5f), 7.1f, 0.5f + 0.9f * Hash(i + j * 13, k + 262), i * 31 + j * 7 + k * 101);
                sheet[k] = Cast("glass pan", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < bays; i++) Set("Glass Pan", sheet[i * 3 % kinds], pan, (i + 0.5f) * bay, 0f, i % 2 == 0);

            // Fulgurites: a stroke of lightning goes into sand as a tree goes into the air, and the wind has dug these out.
            var trees = new Mesh[5][];
            for (int k = 0; k < 5; k++)
            {
                await Slices.Breath;
                var s = Sculpts(2);
                float x = 23f + 4f * (k % 3);
                Vector3 foot = new Vector3(x, -22f, 0f);
                Branch(s[0], foot, new Vector3(0.24f + 0.1f * (k % 2), 1f, 0.2f * (k - 2)), 15f + 3f * (k % 3), 2.3f, 3, k * 7 + 3);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.05f + k;
                    s[0].Tube(new[] { foot + new Vector3(Mathf.Cos(a) * 6f, 0f, Mathf.Sin(a) * 6f), foot + new Vector3(Mathf.Cos(a) * 2.6f, 1.4f, Mathf.Sin(a) * 2.6f), foot + new Vector3(0f, 5f, 0f) }, new[] { 0f, 0.9f, 1.4f }, 6);
                    Vector3 way = new Vector3(Mathf.Cos(a + 0.5f), 0f, Mathf.Sin(a + 0.5f));
                    s[1].Tube(new[] { foot + way * 4f, foot + way * (6f + Hash(i, k)) + Vector3.up * (2.2f + 1.6f * Hash(i, k + 7)), foot + way * 8f + Vector3.up * (3.4f + 3f * Hash(i, k + 8)) }, new[] { 0.9f, 0.5f, 0f }, 5, 0.5f);
                }
                trees[k] = Cast("fulgurite", false, s);
            }
            await Slices.Breath;
            for (int i = 0; i < 11; i++) Set("Fulgurite", trees[i * 2 % 5], new[] { tree, clear }, (i + 0.5f) * Span / 11f, 0f, i % 2 == 1);
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                // The big ones, farther out.
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Far Fulgurite", Vector3.zero);
                Part(t, "Far Fulgurite", trees[(i + 2) % 5][0], tree, new Vector3(-24f * 2.1f, 24f, 0f), Vector3.zero, Vector3.one * 2.1f);
                t.localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);
                Stand(t, side * (62f + 14f * Hash(i, 265)), 0f, Back + (i + 0.5f) * Span / 6f);
            }
            await Slices.Breath;
            for (int i = 0; i < 10; i++) { float side = i % 2 * 2f - 1f; Card(false, i, new Vector3(side * (22f + 24f * Hash(i, 268)), -17f, (i + 0.5f) * Span / 10f), Vector3.zero, new Vector2(56f, 8f), 0.45f, t => Color.Lerp(t.Fog, t.Rock, 0.3f), 0.3f); }
            Flecks(Solid(t => Color.Lerp(t.Rock, t.Accent, 0.3f), 0.3f), 9, 9, 0.07f, 14.6f, 34f, 3f, 10f);
        }

        /// <summary>The storm: a shelf of cloud over a range of fused hills, with the lightning still at it.</summary>
        Transform Storm()
        {
            Transform n = Node("Storm", Vector3.zero);
            float High(float x, float z) => -30f + (22f * Mathf.PerlinNoise(x * 0.024f + 11f, z * 0.03f) + 9f * Mathf.Abs(Mathf.PerlinNoise(x * 0.09f, z * 0.06f + 4f) * 2f - 1f)) * Mathf.InverseLerp(-40f, 20f, z) * (0.6f + 0.006f * Mathf.Abs(x));
            Relief(n, Land(120, 20, -170f, 170f, -36f, 40f, High), Hazes(t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.8f, 0.6f, 0.7f), new Vector3(-0.3f, 0.5f, 0.5f).normalized);
            Material white = Distant(t => Color.Lerp(t.Accent, Color.white, 0.6f));
            for (int i = 0; i < 3; i++)
            {
                var s = new Sculpt();
                Vector3 at = new Vector3(-58f + 56f * i, 46f, 20f);
                for (int k = 0; k < 9; k++)
                {
                    Vector3 to = at + new Vector3(9f * (Hash(i, k + 270) - 0.5f), -7.5f, 0f);
                    s.Beam(at, to, 0.75f - 0.05f * k);
                    if (k % 3 == 1) { Vector3 off = to + new Vector3(8f * (Hash(i, k + 280) - 0.5f), -8f, 0f); s.Beam(to, off, 0.3f).Beam(off, off + new Vector3(4f * (Hash(i, k + 290) - 0.5f), -6f, 0f), 0.2f); }
                    at = to;
                }
                bolts.Add(Part(n, "Bolt", s.Done("bolt"), white, Vector3.zero, Vector3.zero, Vector3.one));
            }
            Veil veil = Before(n);
            for (int i = 0; i < 9; i++)
            {
                float u = i / 8f - 0.5f;
                veil.Cloud(Look.CloudCard(i), false, new Vector3(u * 230f, 48f + 10f * Mathf.Cos(u * 3f) + 6f * Hash(i, 295), 6f - i % 3 * 4f), new Vector3(80f, 34f + 8f * (i % 2), 1f), t => { Color c = Color.Lerp(t.Background, t.Fog, 0.65f); c.a = 0.8f; return c; });
            }
            veil.Glow(new Vector3(0f, 26f, 12f), new Vector3(190f, 60f, 1f), t => t.Accent * 0.12f);
            return n;
        }
    }
}
