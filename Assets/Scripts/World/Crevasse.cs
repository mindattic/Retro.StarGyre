using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Old land ice, broken (RSG-T254). Stage 42 flies the crack itself: two split faces of blue ice, flat broken facets banded by
    /// the years, going down past where the light stops, with snow curling over the lip above and bridges of packed snow across it;
    /// at its end a waterfall has frozen in the gap with the day behind it. Deeper down is the Blue Dark, a tunnel melted through
    /// clear black ice with light held in its veins, and a shaft of daylight at the end of it. Stage 43 is out on the slope above:
    /// a glacier breaking over a step into towers of ice, falling away to one side, under a mountain with a slide running down it.
    /// </summary>
    public sealed class Crevasse : Parted
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Crevasse>(Scenery.Crevasse, new Biome
        {
            FogStart = 26f, FogEnd = 150f, Natural = Kin.Ice, Beams = Kin.Ice, Room = 12f,
            Round = new Surrounds.Place { Banks = 26, Thick = 0.26f, Size = 22f, Tint = 0.08f, Pale = 0.1f, From = 215f, To = 325f }
        },
        (43, new Biome
        {
            FogStart = 38f, FogEnd = 168f, Natural = Kin.Ice, Beams = Kin.Ice, Room = 26f,
            Round = new Surrounds.Place { Banks = 34, Thick = 0.3f, Size = 32f, Pale = 0.4f, From = 190f, To = 350f }
        }));

        const float Period = Span * 0.5f, Open = 14.2f, Rim = 36f;
        const int Ices = 6, Snows = 3;

        protected override int PartOf(int stage) => stage == 43 ? 2 : 0;
        protected override Variant[] Variants() => new[]
        {
            new Variant { Name = "The Crack", Rows = Crack, Air = CrackAir, Landmark = FrozenFall, Moves = Glint, Closed = true, Gate = IceThroat },
            new Variant { Name = "The Blue Dark", Rows = Deep, Air = DeepAir, Landmark = Moulin, Moves = Drip, Closed = true, Gate = IceThroat },
            new Variant { Name = "The Slope", Rows = Slope, Air = SlopeAir, Landmark = Mountain, Moves = Slide, Gate = IceThroat }
        };

        readonly Material[] ice = new Material[Ices], black = new Material[3], snow = new Material[Snows];
        readonly Material[] clear = new Material[4];
        Material flag, pole, field, drift;
        Material[] tones, daylight, peak, bare;

        protected override void Mix()
        {
            for (int i = 0; i < Ices; i++)
            {
                float u = i / (Ices - 1f);
                ice[i] = Veined(Solid(t => Color.Lerp(Color.Lerp(t.Background, new Color(0.03f, 0.14f, 0.3f), 0.5f) * 0.6f, t.Rock * 0.62f, u * u * 0.85f + 0.05f * u), 0.1f + 0.14f * u, Surface.Ice, 13f), t => Color.Lerp(t.Fog, t.Accent, 0.4f) * (0.1f + 0.22f * u));
            }
            for (int i = 0; i < 3; i++)
            {
                float u = i / 2f;
                black[i] = Veined(Solid(t => Color.Lerp(t.Background, t.Fog, 0.3f + 0.4f * u) * 0.7f, 0.12f, Surface.Ice, 17f - 3f * i), t => Color.Lerp(t.Fog, t.Accent, 0.6f) * (0.7f + 0.5f * u));
            }
            for (int i = 0; i < Snows; i++)
            {
                float u = i / (Snows - 1f);
                snow[i] = Solid(t => Color.Lerp(Color.Lerp(t.Rock, t.Fog, 0.6f), Color.Lerp(t.Rock, Color.white, 0.3f), u) * (0.4f + 0.14f * u), 0.14f, Surface.Sand, 21f);
                snow[i].SetFloat("_Calm", 3f);
            }
            for (int i = 0; i < clear.Length; i++)
            {
                // Ice with nothing in it: near black where it is thick, lit through where it is thin.
                float u = i / (clear.Length - 1f);
                clear[i] = Solid(t => Color.Lerp(Color.Lerp(t.Fog, new Color(0.02f, 0.16f, 0.34f), 0.6f) * 0.6f, Color.Lerp(t.Fog, Color.Lerp(t.Rock, t.Accent, 0.5f), 0.8f) * 0.72f, u), 0.14f + 0.16f * u);
                clear[i].SetFloat("_Smoothness", 0.78f);
            }
            field = Solid(t => Color.Lerp(Color.Lerp(t.Rock, t.Fog, 0.4f), Color.white, 0.12f) * 0.62f, 0.12f);
            drift = Solid(t => Color.Lerp(Color.Lerp(t.Rock, t.Fog, 0.2f), Color.white, 0.25f) * 0.66f, 0.14f);
            peak = Tones(14, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.75f), Color.Lerp(t.Rock, Color.Lerp(t.Accent, Color.white, 0.5f), 0.55f), Mathf.Pow(u, 1.5f)) * (0.72f + 0.28f * u));
            bare = Tones(6, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f) * 0.8f, Color.Lerp(t.Fog, new Color(0.3f, 0.28f, 0.3f), 0.6f), u));
            pole = Solid(t => new Color(0.2f, 0.2f, 0.22f), 0.05f, Surface.Plate, 4f);
            flag = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.42f, 0.12f), 0.75f));
            tones = Tones(8, (t, u) => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.4f), Color.Lerp(t.Rock, t.Accent, 0.5f * u), u * (0.4f + 0.6f * u)));
            daylight = Tones(4, (t, u) => Color.Lerp(Color.Lerp(t.Fog, t.Accent, 0.55f), Color.Lerp(t.Accent, Color.white, 0.6f) * 1.3f, u));
        }

        // ---------------------------------------------------------------- the crack

        // Where the years divide, from the dark up to the lip. The lane is at nought.
        static readonly float[] Years = { -84f, -62f, -46f, -35f, -27f, -21f, -16.5f, -12.5f, -9f, -5.5f, -2f, 1.5f, 5f, 8.5f, 12f, 16f, 20.5f, 26f, 31f, Rim };

        /// <summary>The crack wanders like a break, in straight runs with corners: nothing at the lane's own height, more above and below.</summary>
        static float Break(float z)
        {
            float u = Mathf.Repeat(z / Period * 3f, 1f), k = Mathf.Repeat(z / Period * 5f + 0.3f, 1f);
            return 6.5f * (Mathf.Abs(u * 2f - 1f) * 2f - 1f) + 3f * (Mathf.Abs(k * 2f - 1f) * 2f - 1f);
        }
        static float Apart(float y) => y < 0f ? Mathf.Lerp(17.2f, 5f, Mathf.InverseLerp(-9f, -84f, y)) : Mathf.Lerp(17.2f, 21f, Mathf.InverseLerp(6f, Rim, y));

        static float Face(float side, float y, int row, int rows, int bed)
        {
            float z = row * Period / rows;
            // Broken off in slabs: a few rows and a few years come away together.
            float slab = 2.6f * Hash(row / 3 + (side > 0f ? 40 : 0), bed / 3) + 1.5f * Hash(row / 2, bed / 2 + (side > 0f ? 70 : 90)) + 0.5f * Hash(row, bed + 13);
            float x = Apart(y) + slab - 1.4f + side * Break(z) * Ease(13f, 40f, Mathf.Abs(y));
            if (Mathf.Abs(y) < Open + 2f) x = Mathf.Max(x, Mathf.Sqrt(Mathf.Max(0f, Open * Open - y * y)) + 0.4f);
            return side * x;
        }

        static int Tone(int bed, int row)
        {
            float y = (Years[bed] + Years[bed + 1]) * 0.5f, u = Mathf.InverseLerp(-50f, Rim, y);
            return Mathf.Clamp(Mathf.RoundToInt(u * u * (Ices - 0.4f) + (bed % 3 == 0 ? -0.8f : 0.3f) + 1.1f * (Hash(row / 3, bed + 30) - 0.5f)), 0, Ices - 1);
        }

        async void Crack()
        {
            const int rows = 26;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Loft("Ice Face", Period, rows, r =>
                {
                    var p = new Vector2[Years.Length];
                    for (int i = 0; i < p.Length; i++)
                    {
                        float y = Years[i] + (i > 0 && i < p.Length - 1 ? 1.1f * Mathf.Sin(r * Tunnel.TwoPi / rows * 2f + side) : 0f);
                        p[i] = new Vector2(Face(side, y, r, rows, i), y);
                    }
                    return p;
                }, ice, (r, e) => Tone(e, r + (side > 0f ? 0 : 60)), side);
                // Snow lying back from the lip, and curling over it.
                Smooth(Loft("Cornice", Period, rows, r =>
                {
                    float turn = r * Tunnel.TwoPi / rows, x = side * Face(side, Rim, r, rows, Years.Length - 1), o = 3.2f + 1.8f * Mathf.Sin(turn * 3f + side) + 1.2f * Hash(r, s + 5), up = Rim + 1.5f * Mathf.Sin(turn + side * 2f);
                    var p = new[] { new Vector2(x + 1f, Rim - 1.4f), new Vector2(x - o * 0.6f, up - 1.2f), new Vector2(x - o, up - 1.6f), new Vector2(x - o * 1.15f, up - 0.4f), new Vector2(x - o * 0.8f, up + 1.4f), new Vector2(x + 1f, up + 2.6f), new Vector2(x + 9f, up + 4f), new Vector2(x + 46f, up + 11f) };
                    for (int i = 0; i < p.Length; i++) p[i].x *= side;
                    return p;
                }, snow, (r, e) => e < 2 ? 0 : e == 2 ? 1 : 2, side));
            }

            // Leaves of ice split off the face and leaning on it: what tells you how fast you are going.
            var leaves = new[] { Leaf(0), Leaf(1), Leaf(2) };
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Stand(leaves[i % 3], new Vector3(side * 19.5f, 0f, (i + 0.5f * Hash(i, 20)) * Span / 18f), side > 0f ? 0f : 180f);
            }
            var bridges = new[] { Bridge(0), Bridge(1), Bridge(2) };
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                bool above = i % 2 == 0;
                Stand(bridges[i % 3], new Vector3(0f, above ? 25f + 3f * Hash(i, 21) : -24f - 8f * Hash(i, 22), (i + 0.5f) * Span / 8f), 180f * (i / 2 % 2));
            }
            // Blocks that fell in and stuck where it narrows.
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                var c = new Cast();
                float y = -34f - 10f * Hash(i, 23);
                for (int k = 0; k < 4; k++)
                {
                    float r = 3.4f + 3f * Hash(i, k + 24);
                    var at = new Vector3((k - 1.5f) * 5f, y + 3f * Hash(i, k + 28), 5f * (Hash(i, k + 32) - 0.5f));
                    Quaternion q = Quaternion.Euler(50f * Hash(k, i + 33), 360f * Hash(k, i + 34), 40f * Hash(k, i + 35));
                    c[ice[1 + k % 3]].Lump(at, new Vector3(r, r * 0.8f, r * 1.1f), q, 0.24f, 5, 3);
                    c[snow[1]].Lump(at + Vector3.up * r * 0.62f, new Vector3(r * 0.8f, r * 0.24f, r * 0.8f), Quaternion.identity, 0.12f, 8, 4);
                }
                Stand(c.Done("jammed ice", snow[1]), new Vector3(0f, 0f, (i + 0.2f) * Span / 10f));
            }
        }

        /// <summary>A leaf of the right-hand wall that has come away: a tall split slab, stepped along its edge, with a dark gap behind it.</summary>
        Made Leaf(int kind)
        {
            var c = new Cast();
            for (int k = 0; k < 3; k++)
            {
                float z = (k - 1) * 3.1f, foot = -44f + 9f * Hash(k, kind + 40), top = 6f + 22f * Hash(k, kind + 43) - 4f * k, wide = 1.5f + 0.9f * Hash(k, kind + 46);
                const int cuts = 5;
                for (int i = 0; i < cuts; i++)
                {
                    float a = Mathf.Lerp(foot, top, i / (float)cuts), b = Mathf.Lerp(foot, top, (i + 1f) / cuts), y = (a + b) * 0.5f, thin = 1f - 0.12f * i;
                    float x = -1.2f + 0.05f * Mathf.Abs(y) + 0.7f * Hash(i, k + kind * 5);
                    c[ice[Mathf.Clamp(1 + (int)(Mathf.InverseLerp(-44f, 28f, y) * 4f) + (i + k) % 2, 0, Ices - 1)]].Box(new Vector3(x, y, z), new Vector3(wide * 2f * thin, b - a + 0.1f, 3f * thin), Quaternion.Euler(0f, 16f * (Hash(i, k + 50) - 0.5f) + 9f * (k - 1), -2.5f));
                }
                var cap = new Vector3(-0.8f + 0.05f * Mathf.Abs(top), top, z);
                c[snow[2]].Lump(cap, new Vector3(wide * 1.05f, 0.5f, 1.7f), Quaternion.identity, 0.12f, 8, 4);
                Icicles(c[ice[5]], cap + new Vector3(-wide, -0.2f, -1.2f), cap + new Vector3(-wide, -0.2f, 1.2f), 5, 3.4f, kind * 9 + k);
            }
            return c.Done("split ice", snow[2]);
        }

        static void Icicles(Sculpt s, Vector3 from, Vector3 to, int n, float longest, int seed)
        {
            for (int i = 0; i < n; i++)
            {
                float h = Hash(i * 3 + seed, seed * 5 + 1), size = longest * (0.15f + 0.85f * h * h), thick = 0.07f + size * 0.06f;
                Vector3 p = Vector3.Lerp(from, to, (i + 0.15f + 0.7f * Hash(i, seed + 9)) / n);
                s.Tube(new[] { p + Vector3.up * 0.2f, p + Vector3.down * size * 0.4f, p + Vector3.down * size }, new[] { thick * 1.5f, thick * 0.8f, 0f }, 5);
            }
        }

        /// <summary>A bridge of packed snow over the crack, its under side hollowed and hung with ice.</summary>
        Made Bridge(int kind)
        {
            var c = new Cast();
            const int n = 11;
            var under = new Vector3[n];
            var over = new Vector3[n];
            var thick = new float[n];
            var thin = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), k = Mathf.Abs(u * 2f - 1f);
                under[i] = new Vector3(Mathf.Lerp(-34f, 34f, u), 1.6f * k * k - 0.8f * Hash(i, kind + 60), 1.6f * Mathf.Sin(u * 4f + kind));
                over[i] = under[i] + new Vector3(0f, 1.3f + 0.9f * k, 0.3f);
                thick[i] = 1.4f + 2.2f * k * k + 0.3f * Hash(i, kind + 63);
                thin[i] = thick[i] * 0.92f;
            }
            c[ice[4]].Tube(under, thick, 7, 1.5f);
            c[snow[2]].Tube(over, thin, 10, 1.7f);
            for (int i = 0; i < 4; i++) { float x = -13f + i * 8f; Icicles(c[ice[5]], new Vector3(x, -1.2f, -1f), new Vector3(x + 6f, -1.2f, 1f), 7, kind == 0 ? 2.6f : 3.6f, i + kind * 5); }
            return c.Done("snow bridge", snow[2]);
        }

        async void CrackAir()
        {
            // Spindrift coming off the lip, and the day standing down into the crack in slants.
            for (int i = 0; i < 18; i++)
                Wisp(false, i, new Vector3((i % 2 * 2 - 1) * (15.5f + 2f * Hash(i, 70)), 26f - 16f * Hash(i, 71), i * Span / 18f), new Vector3(0f, 0f, (i % 2 * 2 - 1) * -62f), new Vector2(9f, 2.2f), 0.2f, t => Color.Lerp(t.Rock, Color.white, 0.5f), 1.1f);
            await Slices.Breath;
            for (int i = 0; i < 8; i++)
                Wisp(true, i, new Vector3(i % 2 == 0 ? -7f : 8f, 17f, (i + 0.4f) * Span / 8f), new Vector3(0f, 0f, i % 2 == 0 ? 17f : -14f), new Vector2(6f + 5f * Hash(i, 72), 62f), 0.1f, t => t.Accent);
        }

        MeshRenderer day;
        void Glint(float dt, float speed) => Lit(day, Color.Lerp(Shown.Accent, Color.white, 0.3f), 0.42f);

        /// <summary>A waterfall that froze in the gap: pipes of ice from the lip to the dark, thick and thin, with the day coming through between.</summary>
        Transform FrozenFall()
        {
            Transform end = Node("The Frozen Fall", Vector3.zero);
            Mouth(end, tones, new Vector2(0f, 6f), a => { float c = Mathf.Cos(a), s = Mathf.Sin(a); return 1f / Mathf.Sqrt(c * c / 170f + s * s / 1500f) * (0.86f + 0.22f * Hash(Mathf.RoundToInt(a * 5f), 73)); }, 5f, 0.5f, 34, 74);
            var glow = new MeshKit[daylight.Length];
            for (int i = 0; i < glow.Length; i++) glow[i] = new MeshKit();
            for (int i = 0; i < 24; i++)
            {
                float y = -34f + i * 3.4f, u = Mathf.InverseLerp(-18f, 34f, y);
                glow[Mathf.Clamp((int)(u * glow.Length), 0, glow.Length - 1)].Quad(new Vector3(-17f, y, 9f), new Vector3(17f, y, 9f), new Vector3(17f, y + 3.4f, 9f), new Vector3(-17f, y + 3.4f, 9f), Vector3.back);
            }
            for (int i = 0; i < glow.Length; i++) MeshKit.Child(end, "Day", glow[i].Build("day"), daylight[i], Vector3.zero, Vector3.zero);
            var pipes = new Sculpt();
            for (int i = 0; i < 46; i++)
            {
                bool main = i % 3 == 0;
                float x = -14f + 28f * (i + 0.6f * Hash(i, 80)) / 46f, top = 44f - 0.03f * x * x, length = main ? 74f : 24f + 34f * Hash(i, 81), r = (main ? 1.15f : 0.62f) * (0.8f + 0.7f * Hash(i, 82)), z = 6f * Hash(i, 83) - 1f;
                var p = new Vector3[7];
                var w = new float[7];
                for (int k = 0; k < 7; k++)
                {
                    float u = k / 6f;
                    p[k] = new Vector3(x + 0.5f * Mathf.Sin(u * 6f + i), top - length * u, z - 1.2f * u);
                    w[k] = k == 6 ? 0f : r * (1.25f - 0.55f * u + 0.24f * Hash(i, k + 84));
                }
                pipes.Tube(p, w, 7);
            }
            // Where it struck and spread before it stopped: bulging tiers.
            for (int i = 0; i < 16; i++) pipes.Lump(new Vector3(-13f + 26f * Hash(i, 91), -25f + 13f * Hash(i, 92), -2f - 2f * Hash(i, 93)), new Vector3(3.4f, 2.8f, 2.4f) * (0.7f + 0.6f * Hash(i, 94)), Quaternion.identity, 0.14f, 9, 6);
            Relief(end, pipes.Done("frozen fall"), tones, new Vector3(0.65f, 0.65f, -0.4f), 0.06f);
            day = Flare(end, new Vector3(2f, 14f, -8f), new Vector3(52f, 78f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the blue dark

        static float Bore(float a, float z, int k)
        {
            // Scooped by water: hollows with sharp crests between them, winding on down.
            float u = z / Period * Tunnel.TwoPi, scoop = Mathf.Abs(Mathf.Sin(a * 3f + u * 2f)) + 0.6f * Mathf.Abs(Mathf.Sin(a * 5f - u * 4f + 1f));
            float off = Mathf.Repeat(z - 30f + Period * 0.5f, Period) - Period * 0.5f;
            return 15.6f + 3.6f * scoop + 7f * Mathf.Exp(-off * off / 260f) + 4f * Mathf.Max(0f, Mathf.Sin(a)) + 0.5f * Hash(k, (int)z);
        }

        async void Deep()
        {
            const int rows = 34, around = 32;
            await Slices.Breath;
            Loft("Melted Ice", Period, rows, r =>
            {
                var p = new Vector2[around + 1];
                for (int k = 0; k <= around; k++)
                {
                    float a = k % around * Tunnel.TwoPi / around, f = Bore(a, r * Period / rows, k % around);
                    p[k] = new Vector2(Mathf.Cos(a) * f, Mathf.Sin(a) * f);
                }
                return p;
            }, black, (r, e) => Mathf.Clamp((int)(3f * Hash(r / 3 + e / 4, e / 3 + 100)), 0, 2), 1f);
            // Pillars left between two channels, waisted, and rubble of clear ice on the floor.
            var pillars = new[] { Pillar(0), Pillar(1) };
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Stand(pillars[i / 2 % 2], new Vector3(side * 16.8f, 0f, (i + 0.4f * Hash(i, 101)) * Span / 10f), side > 0f ? 0f : 180f);
            }
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                var c = new Cast();
                for (int k = 0; k < 5; k++)
                {
                    float r = 0.9f + 1.7f * Hash(i, k + 102), x = -9f + 18f * Hash(i, k + 107);
                    c[k % 2 == 0 ? ice[2] : black[2]].Lump(new Vector3(x, -17.4f - 0.4f * r, 7f * (Hash(i, k + 112) - 0.5f)), new Vector3(r * 1.2f, r * 0.8f, r), Quaternion.Euler(60f * Hash(k, i + 113), 300f * Hash(k, i + 114), 50f * Hash(k, i + 115)), 0.26f, 5, 3);
                }
                Icicles(c[ice[4]], new Vector3(-9f, 23.5f, -5f), new Vector3(9f, 23.5f, 5f), 13, 5.5f, i + 3);
                Stand(c.Done("clear rubble"), new Vector3(0f, 0f, i * Span / 14f));
            }
        }

        Made Pillar(int kind)
        {
            var c = new Cast();
            const int n = 11;
            var p = new Vector3[n];
            var r = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), y = Mathf.Lerp(-24f, 30f, u), w = Mathf.Abs(u * 2f - 0.9f);
                r[i] = 1.4f + 2.6f * w * w + 0.3f * Hash(i, kind + 120);
                p[i] = new Vector3(0.6f * Mathf.Sin(u * 5f + kind * 2f) + 1.2f, y, 2f * Mathf.Sin(u * 3f + kind));
            }
            c[ice[2]].Tube(p, r, 9);
            Icicles(c[ice[4]], new Vector3(-1.4f, 20f, -3f), new Vector3(-0.6f, 21f, 3f), 6, 5f, kind + 40);
            return c.Done("ice pillar");
        }

        async void DeepAir()
        {
            for (int i = 0; i < 16; i++)
                Wisp(true, i, Around(i * 2.4f, 15f, i * Span / 16f), new Vector3(0f, 0f, i * 50f), new Vector2(17f, 13f), 0.13f, t => Color.Lerp(t.Fog, t.Accent, 0.55f));
            await Slices.Breath;
            for (int i = 0; i < 12; i++)
                Wisp(false, i, new Vector3(-8f + 16f * Hash(i, 121), -15.5f, i * Span / 12f), default, new Vector2(12f, 2.2f), 0.26f, t => Color.Lerp(t.Fog, t.Accent, 0.12f));
        }

        Transform[] water;
        MeshRenderer pool;
        void Drip(float dt, float speed)
        {
            // Meltwater coming down the shaft, each stretch of it falling faster as it goes.
            for (int i = 0; i < water.Length; i++)
            {
                float u = Mathf.Repeat(Clock * 0.42f + i / (float)water.Length, 1f);
                water[i].localPosition = new Vector3(water[i].localPosition.x, 26f - 44f * u * u, -3f);
                water[i].localScale = new Vector3(0.22f, 2.5f + 6f * u, 0.22f);
            }
            Lit(pool, Shown.Accent, 0.6f);
        }

        /// <summary>A shaft worn straight up through the ice, the day coming down it on to a floor of worn rings.</summary>
        Transform Moulin()
        {
            Transform end = Node("The Shaft", Vector3.zero);
            Mouth(end, tones, new Vector2(1f, -1f), a => 11.5f + 2.2f * Mathf.Abs(Mathf.Sin(a * 2.5f + 0.6f)) + 3f * Mathf.Max(0f, Mathf.Sin(a)), 7f, 0.5f, 36, 130);
            // The far side of the shaft: scooped rings of ice, brightest high up.
            var rings = new MeshKit[daylight.Length];
            for (int i = 0; i < rings.Length; i++) rings[i] = new MeshKit();
            Vector3 P(float at, float h, float r) => new Vector3(1f + Mathf.Cos(at) * r, h, 1f + Mathf.Sin(at) * r * 0.9f);
            for (int i = 0; i < 13; i++)
            {
                float y = -20f + i * 3.4f, wide = i % 2 == 0 ? 15f : 16.3f, next = i % 2 == 0 ? 16.3f : 15f, u = Mathf.InverseLerp(-20f, 22f, y);
                for (int k = 0; k < 14; k++)
                {
                    float a = Mathf.PI * k / 14f, b = Mathf.PI * (k + 1) / 14f, lit = u * 0.75f + 0.35f * Mathf.Sin((a + b) * 0.5f) * Hash(i, k + 131);
                    rings[Mathf.Clamp((int)(lit * rings.Length), 0, rings.Length - 1)].Quad(P(a, y, wide), P(b, y, wide), P(b, y + 3.4f, next), P(a, y + 3.4f, next), Vector3.back);
                }
            }
            for (int i = 0; i < rings.Length; i++) MeshKit.Child(end, "Shaft", rings[i].Build("shaft"), daylight[i], Vector3.zero, Vector3.zero);
            var rubble = new Sculpt();
            for (int i = 0; i < 9; i++) rubble.Lump(new Vector3(-12f + 3f * i, -15f - 1.5f * Hash(i, 132), -1f), new Vector3(3f, 2f + 1.6f * Hash(i, 133), 2f), Quaternion.Euler(0f, i * 40f, 14f), 0.24f, 6, 4);
            Relief(end, rubble.Done("shaft rubble"), tones, new Vector3(0f, 1f, 0.2f), 0.2f);
            water = new Transform[9];
            for (int i = 0; i < water.Length; i++) water[i] = Part(end, "Meltwater", MeshKit.Octa(1f, 1f, 1f), daylight[3], new Vector3(-1.6f + 0.5f * i, 20f, -3f), Vector3.zero, Vector3.one);
            pool = Flare(end, new Vector3(1f, 6f, -5f), new Vector3(24f, 62f, 1f));
            return end;
        }

        // ---------------------------------------------------------------- the slope

        /// <summary>The lie of the glacier across the lane: up to the mountain on the left, away down on the right.</summary>
        static float Lie(float x) => -20.5f + (x < 0f ? 0.0075f * x * x / (1f - 0.006f * x) : -0.004f * x * x);

        async void Slope()
        {
            const int rows = 40, across = 44;
            await Slices.Breath;
            Smooth(Loft("Snowfield", Period, rows, r =>
            {
                var p = new Vector2[across + 1];
                float u = r * Tunnel.TwoPi / rows;
                for (int i = 0; i <= across; i++)
                {
                    float k = i / (across * 0.5f) - 1f, x = 112f * Mathf.Pow(Mathf.Abs(k), 1.5f) * Mathf.Sign(k);
                    p[i] = new Vector2(x, Lie(x) + (0.4f + 0.012f * Mathf.Abs(x)) * (Mathf.Sin(u * 3f + x * 0.21f) + 0.7f * Mathf.Sin(u * 5f - x * 0.13f))
                        + 0.42f * Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(u * 7f + x * 0.33f + 1.4f * Mathf.Sin(u * 2f + x * 0.08f))), 2f));      // wind-cut ridges, sharp on top
                }
                return p;
            }, new[] { field }, (r, e) => 0, 1f));
            var towers = new[] { Serac(0), Serac(1), Serac(2), Serac(3) };
            await Slices.Breath;
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 3; row++)
                {
                    int n = 7 - row;
                    for (int i = 0; i < n; i++)
                    {
                        if (row > 0 && Hash(i, row + side * 4 + 9) < 0.2f) continue;
                        float x = side * (24f + row * 17f + 5f * Hash(i, row + 141));
                        Stand(towers[(i + row + (side > 0 ? 2 : 0)) % 4], new Vector3(x, Lie(x), (i + 0.5f * (row % 2) + 0.4f * Hash(i, row + 145)) * Span / n), 360f * Hash(i, row + 149));
                    }
                }
            // The step the ice breaks over: open cracks across the slope, blue inside, seen as you pass above them.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                var c = new Cast();
                float bow = 3f * (Hash(i, 150) - 0.5f);
                Vector3 P(int k, float off, float y)
                {
                    float x = -34f + k * 6.8f, u = Mathf.Abs(k - 5f) / 5f;
                    return new Vector3(x, Lie(x) + y, bow * Mathf.Sin(k * 0.6f) + off * (1f - u * u) + 0.8f * Hash(k, i + 151));
                }
                for (int k = 0; k < 10; k++)
                {
                    c[clear[3]].Face(P(k, 2.2f, 1.1f), P(k + 1, 2.2f, 1.1f), P(k + 1, 1.4f, -4f), P(k, 1.4f, -4f), Vector3.back);
                    c[clear[0]].Face(P(k, -1.7f, 1.15f), P(k + 1, -1.7f, 1.15f), P(k + 1, 2.2f, 1.1f), P(k, 2.2f, 1.1f), Vector3.up);
                    c[drift].Face(P(k, 2.2f, 1.1f), P(k + 1, 2.2f, 1.1f), P(k + 1, 3.6f, 2.2f), P(k, 3.6f, 2.2f), new Vector3(0f, 0.6f, -1f)).Face(P(k, 3.6f, 2.2f), P(k + 1, 3.6f, 2.2f), P(k + 1, 9f, -0.8f), P(k, 9f, -0.8f), Vector3.up);
                }
                Stand(c.Done("open crack", drift), new Vector3(0f, 0f, (i + 0.5f) * Span / 9f));
            }
            // The road out: poles with lamps on them, leaning a little, snow drifted at their feet.
            var post = new Cast();
            post[pole].Beam(new Vector3(0f, -1f, 0f), new Vector3(0.2f, 5.2f, 0f), 0.24f).Beam(new Vector3(0.2f, 4.6f, 0f), new Vector3(1.4f, 4.6f, 0f), 0.14f);
            post[flag].Box(new Vector3(0.2f, 5.4f, 0f), new Vector3(0.42f, 0.36f, 0.42f)).Box(new Vector3(0.95f, 4f, 0f), new Vector3(0.9f, 0.9f, 0.06f));
            post[drift].Lump(new Vector3(0f, 0.1f, 0f), new Vector3(1.4f, 0.8f, 1.4f), Quaternion.identity, 0.1f, 8, 4);
            await Slices.Breath;
            Made marker = post.Done("route marker", drift);
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Stand(marker, new Vector3(i % 2 == 0 ? -13f : 12f, Lie(i % 2 == 0 ? -13f : 12f) + 0.4f, i / 2 * Span / 8f));
        }

        /// <summary>
        /// Towers of ice where the glacier broke: split blades leaning on one another, flat-sided, stepped where they have shed,
        /// and snapped off slantwise. Blue in the thick of them and pale at the edges, with snow only where it would lie.
        /// </summary>
        Made Serac(int kind)
        {
            var c = new Cast();
            const int sides = 6, cuts = 6;
            for (int b = 0; b < 7; b++)
            {
                float round = b * 2.4f + kind, off = b == 0 ? 0f : 2f + 0.55f * b, tall = (b == 0 ? 22f : 17f - 2f * b) * (0.8f + 0.4f * Hash(b, kind + 160)), wide = (b == 0 ? 3.5f : 2.6f - 0.16f * b) * (0.85f + 0.3f * Hash(b, kind + 163));
                var foot = new Vector3(Mathf.Cos(round) * off, -3f, Mathf.Sin(round) * off);
                // They lean out from the heart of the tower, and all a little down the slope.
                var lean = new Vector3(Mathf.Cos(round) * 0.16f * Hash(b, kind + 166) + 0.05f, 1f, Mathf.Sin(round) * 0.16f * Hash(b, kind + 169));
                float turn = Tunnel.TwoPi * Hash(b, kind + 172), slant = turn + 2f;
                Vector3 P(int j, int k)
                {
                    k %= sides;
                    float u = j / (float)cuts, a = turn + (k + 0.55f * (Hash(k, b + kind * 9 + 175) - 0.5f)) * Tunnel.TwoPi / sides;
                    // Whole flakes are gone from one side or another above some height.
                    float shed = 1f - 0.2f * u - (u > 0.25f + 0.6f * Hash(k, b + kind * 9 + 178) ? 0.22f + 0.16f * Hash(k, b + 181) : 0f), r = wide * shed * (0.86f + 0.28f * Hash(k, b + kind * 9 + 184));
                    float y = tall * u + (j == cuts ? wide * 1.3f * Mathf.Cos(a - slant) - wide * 0.6f * Hash(k, b + 187) : 0f);
                    return foot + lean * y + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                }
                Vector3 Core(int j) => foot + lean * (tall * j / cuts);
                for (int k = 0; k < sides; k++)
                {
                    for (int j = 0; j < cuts; j++)
                        c[clear[Mathf.Clamp((int)(4f * (0.1f + 0.62f * j / cuts + 0.42f * (Hash(k, b + kind * 9 + 190 + j / 3) - 0.3f))), 0, 3)]].Face(P(j, k), P(j, k + 1), P(j + 1, k + 1), P(j + 1, k), (P(j, k) + P(j + 1, k + 1)) * 0.5f - Core(j));
                    c[clear[3]].Face(P(cuts, k), P(cuts, k + 1), Core(cuts), Core(cuts), Vector3.up);
                    // Pale splintered edges.
                    if (k % 2 == 0) for (int j = 1; j < cuts; j++) c[clear[3]].Beam(P(j, k), P(j + 1, k), 0.14f);
                }
                if (b % 2 == 0) c[drift].Lump(Core(cuts) + Vector3.up * 0.2f, new Vector3(wide * 0.5f, 0.45f, wide * 0.5f), Quaternion.FromToRotation(Vector3.up, new Vector3(-Mathf.Cos(slant), 1.2f, -Mathf.Sin(slant))), 0.12f, 9, 5);
                Icicles(c[clear[3]], P(4, b), P(4, b + 1), 5, 2.4f, b + kind * 7);
            }
            // What has come off it lies round it, and the wind has filled in between.
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f + kind, off = 4.6f + 2.4f * Hash(i, kind + 196), r = 0.5f + 1.1f * Hash(i, kind + 199);
                c[clear[1 + i % 3]].Lump(new Vector3(Mathf.Cos(a) * off, 0.3f, Mathf.Sin(a) * off), new Vector3(r * 1.3f, r * 0.8f, r), Quaternion.Euler(50f * Hash(i, 202), 360f * Hash(i, 203), 40f * Hash(i, 204)), 0.25f, 5, 3);
            }
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + kind; c[drift].Lump(new Vector3(Mathf.Cos(a) * 2.8f, -0.4f, Mathf.Sin(a) * 2.8f), new Vector3(4.6f, 1.5f + 0.9f * Hash(i, kind + 205), 4.6f), Quaternion.identity, 0.06f, 14, 7); }
            return c.Done("serac", drift);
        }

        /// <summary>The way from one part of the ice to the next: a throat worn through a dam of it, ribbed by the water, hung with ice at its lip.</summary>
        async void IceThroat()
        {
            Transform g = Node("Ice Throat", Vector3.zero);
            var dam = new[] { clear[0], clear[1], clear[2], clear[3] };
            await Slices.Breath;
            Mesh[] made = Bore((a, u) => 14.9f + 1.5f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f + 0.5f * Mathf.Sin(a * 3f))) + 1.3f * Mathf.Abs(Mathf.Sin(a * 4f + u * 2f)), a => 95f, -12f, 12f, 56, 4f, dam.Length, (a, r, face) =>
                face == 0 ? 1 + (int)(2.9f * Hash((int)(a * 5f), 220)) : Mathf.Clamp((int)(4f * (Mathf.Exp(-(r - 14f) / 9f) * 0.8f + 0.5f * (Hash((int)(a * 8f), (int)(r * 0.3f) + 221) - 0.25f))), 0, 3));
            await Slices.Breath;
            for (int i = 0; i < made.Length; i++) if (made[i] != null) MeshKit.Child(g, "Ice", made[i], dam[i], Vector3.zero, Vector3.zero);
            var c = new Cast();
            for (int end = -1; end <= 1; end += 2)
            {
                await Slices.Breath;
                // Broken blades standing out round both mouths, like teeth of a trap that never shut.
                for (int i = 0; i < 30; i++)
                {
                    float a = i * Tunnel.TwoPi / 30f + 0.1f * Hash(i, 222 + end), r = 19f + 7f * Hash(i, 223 + end), size = 1.2f + 1.8f * Hash(i, 226 + end);
                    var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    c[clear[1 + i % 3]].Tube(new[] { o * (r + 3f) + Vector3.forward * end * 10f, o * r + Vector3.forward * end * (14f + 3f * Hash(i, 230)), o * (r - 1.6f) + Vector3.forward * end * (18f + 5f * Hash(i, 231)) }, new[] { size * 1.3f, size, 0f }, 5);
                }
                for (int i = 0; i < 4; i++) { float x = -10f + 5f * i; Icicles(c[clear[3]], new Vector3(x, 21f - 0.05f * x * x, end * 14f), new Vector3(x + 5f, 21f - 0.05f * (x + 5f) * (x + 5f), end * 14f), 6, 3f, i + 9 * end + 20); }
            }
            await Slices.Breath;
            for (int i = 0; i < 7; i++) c[drift].Lump(new Vector3(-12f + 4f * i, -17.6f, 9f * (Hash(i, 233) - 0.5f)), new Vector3(4f, 1.1f, 9f), Quaternion.identity, 0.08f, 12, 6);
            await Slices.Breath;
            Raised(c.Done("throat ice", drift), g);
            await Slices.Breath;
            Portal(g);
        }

        async void SlopeAir()
        {
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                // Blown snow running down off the mountain, low over the ground.
                float x = -44f + 88f * Hash(i, 190);
                Wisp(false, i, new Vector3(x, Mathf.Min(Lie(x) + 2f, -14.8f + 0.3f * Mathf.Max(0f, Mathf.Abs(x) - 14f)), i * Span / 30f), new Vector3(0f, 0f, x < 0f ? -12f : -5f), new Vector2(17f, 2.6f), 0.36f, t => Color.Lerp(t.Fog, Color.white, 0.45f), 1.2f + 0.3f * Hash(i, 191));
            }
        }

        const int Puffs = 30, Plumes = 12;
        readonly MeshRenderer[] slide = new MeshRenderer[Puffs], plume = new MeshRenderer[Plumes];
        MeshRenderer low, disc;

        static float Noise(float x, float y)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = Mathf.SmoothStep(0f, 1f, x - i), v = Mathf.SmoothStep(0f, 1f, y - j);
            return Mathf.Lerp(Mathf.Lerp(Hash(i, j), Hash(i + 1, j), u), Mathf.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), v);
        }
        static float Crest(float x, float y) { float n = 1f - Mathf.Abs(Noise(x, y) * 2f - 1f); return n * n; }

        /// <summary>The massif's height above the ice at a place: three summits joined by a ridge, cut down into ribs and couloirs.</summary>
        static float High(float x, float z)
        {
            float Top(float at, float deep, float tall, float wide) { float a = x - at, b = (z - deep) * 1.15f; return tall / (1f + Mathf.Sqrt(a * a + b * b) / wide) - tall * 0.22f; }
            float mass = Mathf.Max(Mathf.Max(Top(-15f, 46f, 92f, 36f), Top(31f, 50f, 62f, 32f)), Mathf.Max(Top(-62f, 54f, 66f, 34f), Top(78f, 58f, 50f, 34f)));
            // The ribs hang from the summits: pulled down the slope, so that the gullies between them run downhill.
            float ribs = Crest(x * 0.105f + 40f, z * 0.035f + 9f) * 0.62f + Crest(x * 0.23f + 11f, z * 0.08f + 3f) * 0.27f + Crest(x * 0.5f, z * 0.24f + 20f) * 0.11f;
            return Mathf.Max(0f, mass) * (0.62f + 0.58f * ribs);
        }
        static Vector3 Ground(float x, float z) => new Vector3(x, -25f + High(x, z), z - 34f);

        void Slide(float dt, float speed)
        {
            Color snowy = Color.Lerp(Shown.Fog, Color.white, 0.6f);
            for (int i = 0; i < Puffs; i++)
            {
                // Down the great couloir: thin where it broke away, piling up and rolling at its front.
                float u = Mathf.Repeat(Clock * 0.05f + i / (float)Puffs, 1f), z = Mathf.Lerp(34f, 2f, u), x = Mathf.Lerp(-4f, 12f, u) + 20f * u * (Hash(i, 200) - 0.5f), size = 1.6f + 7.5f * u * (0.7f + 0.5f * Hash(i, 201));
                Transform puff = slide[i].transform;
                puff.localPosition = Ground(x, z) + new Vector3(0f, 1f + 2f * u, -5f);
                puff.localRotation = Quaternion.Euler(0f, 0f, i * 77f + Clock * (i % 2 == 0 ? 9f : -9f));
                puff.localScale = new Vector3(size * 1.2f, size, 1f);
                snowy.a = 0.6f * Ease(0f, 0.08f, u) * (1f - Ease(0.8f, 1f, u));
                Look.Fade(slide[i], snowy, Color.black, 0.999f);
            }
            for (int i = 0; i < Plumes; i++)
            {
                // Spindrift: the wind takes the snow off the two high crests and draws it out against the sky.
                float u = Mathf.Repeat(Clock * 0.09f + i / (float)Plumes, 1f);
                bool main = i % 3 != 0;
                Vector3 from = main ? Ground(-15f, 45f) : Ground(-62f, 53f);
                plume[i].transform.localPosition = from + new Vector3(-4f - 26f * u, 0.6f + 5f * u + Hash(i, 214), -2f);
                plume[i].transform.localScale = new Vector3(6f + 11f * u, 1.1f + 3.4f * u, 1f);
                snowy.a = 0.42f * Ease(0f, 0.1f, u) * (1f - Ease(0.35f, 1f, u));
                Look.Fade(plume[i], snowy, Color.black, 0.999f);
            }
            Color sun = Color.Lerp(Shown.Accent, new Color(1f, 0.72f, 0.45f), 0.6f);
            Lit(low, sun, 0.34f);
            Lit(disc, Color.Lerp(sun, Color.white, 0.5f), 1.1f);
        }

        /// <summary>The shoulder of the world: a massif of ribs and couloirs with the sun low at its flank, snow blowing off its crests and a slide coming down it.</summary>
        Transform Mountain()
        {
            Transform end = Node("The Mountain", Vector3.zero);
            const int across = 122, deep = 34;
            const float wide = 1.9f, run = 1.75f;
            var sun = new Vector3(0.86f, 0.36f, -0.36f).normalized;
            var snows = new MeshKit[peak.Length];
            var rocks = new MeshKit[bare.Length];
            void Tri(Vector3 a, Vector3 b, Vector3 c, int seed)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (n.y < 0f) n = -n;
                float lit = Mathf.Clamp01(0.36f + 0.66f * Vector3.Dot(n, sun)), high = (a.y + 25f) / 70f;
                // Snow lies where it can; the steep of the ribs is bare, less of it the higher you look.
                bool stone = n.y + 0.2f * Noise(a.x * 0.4f, a.y * 0.3f + 50f) < 0.44f + 0.06f * high;
                MeshKit[] kits = stone ? rocks : snows;
                // The foot of it goes away into the blown snow.
                int k = Mathf.Clamp((int)((lit * (0.55f + 0.45f * Mathf.Clamp01(high * 3f)) + 0.03f * Hash(seed, 7)) * kits.Length), 0, kits.Length - 1);
                (kits[k] ??= new MeshKit()).Tri(a, b, c, n);
            }
            for (int i = 0; i < across; i++)
                for (int j = 0; j < deep; j++)
                {
                    float x = (i - across * 0.5f) * wide, z = j * run;
                    Vector3 a = Ground(x, z), b = Ground(x + wide, z), c = Ground(x + wide, z + run), d = Ground(x, z + run);
                    if ((i + j) % 2 == 0) { Tri(a, b, c, i * 3 + j); Tri(a, c, d, i * 5 + j); } else { Tri(a, b, d, i * 3 + j); Tri(b, c, d, i * 5 + j); }
                }
            for (int k = 0; k < snows.Length; k++) if (snows[k] != null) MeshKit.Child(end, "Snow", snows[k].Build("massif snow"), peak[k], Vector3.zero, Vector3.zero);
            for (int k = 0; k < rocks.Length; k++) if (rocks[k] != null) MeshKit.Child(end, "Rock", rocks[k].Build("massif rock"), bare[k], Vector3.zero, Vector3.zero);
            low = Flare(end, new Vector3(56f, 4f, 40f), new Vector3(110f, 74f, 1f));
            disc = Flare(end, new Vector3(56f, 5f, 39f), new Vector3(13f, 13f, 1f));
            Material gas = Look.Cloud(Color.white, false);
            for (int i = 0; i < Puffs; i++) slide[i] = Part(end, "Slide", Look.CloudCard(i), gas, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
            for (int i = 0; i < Plumes; i++) plume[i] = Part(end, "Spindrift", Look.CloudCard(i), gas, Vector3.zero, new Vector3(0f, 0f, 172f), Vector3.one).GetComponent<MeshRenderer>();
            return end;
        }
    }
}
