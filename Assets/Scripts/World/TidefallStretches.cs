using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Tidefall, stage 27 (RSG-T269): the tide goes out of the last sea of Merrow and does not come back. First the shelf it has left
    /// bare, then a race of water between sea stacks that drops as you fly it, then what is under the last of it: a basin stepped with
    /// every shore it ever had, and the hole it is all running into.
    /// </summary>
    public sealed class TidefallStretches : SeaPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<TidefallStretches>(27);

        static readonly Color Wrack = new Color(0.12f, 0.12f, 0.05f), Shard = new Color(1f, 0.45f, 0.5f), Foam = new Color(0.8f, 0.92f, 0.92f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Bared Shelf", Build = Shelf, Mark = TideRock, Up = 2f,
                Look = t => { t.Rock = new Color(0.34f, 0.3f, 0.26f); t.Accent = new Color(1f, 0.74f, 0.44f); t.Fog = new Color(0.3f, 0.215f, 0.175f); t.Background = new Color(0.06f, 0.062f, 0.1f); t.FogStart = 46f; t.FogEnd = 215f; },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.2f, Size = 46f, Pale = 0.25f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Race", From = 0.19f, Gate = OldShore, Build = Race, Mark = LastArch, Up = 1f,
                Look = t => { t.Rock = new Color(0.27f, 0.31f, 0.34f); t.Accent = new Color(0.72f, 0.95f, 0.95f); t.Fog = new Color(0.165f, 0.25f, 0.28f); t.Background = new Color(0.07f, 0.115f, 0.145f); t.FogStart = 34f; t.FogEnd = 182f; },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.32f, Size = 40f, Pale = 0.35f, From = -10f, To = 190f }
            },
            new District
            {
                Name = "The Last Deep", From = 0.61f, Gate = Lip, Build = Deep, Mark = Sink, Up = 7f,
                Look = t => { t.Rock = new Color(0.2f, 0.3f, 0.36f); t.Accent = new Color(0.35f, 1f, 0.85f); t.Fog = new Color(0.022f, 0.098f, 0.128f); t.Background = new Color(0.008f, 0.034f, 0.052f); t.FogStart = 30f; t.FogEnd = 172f; },
                Air = new Surrounds.Place { Banks = 24, Thick = 0.24f, Size = 36f, Tint = 0.14f, From = 190f, To = 350f }
            }
        };

        // ---------------------------------------------------------------- the tide

        Length race;
        float ebb, dive;

        /// <summary>The race drops all the while you are over it, and when the stage calls the dive the rest goes at once.</summary>
        protected override void Stir(float dt)
        {
            if (race == null || !race.On.activeSelf) { ebb = dive = 0f; return; }
            if (Share(Stretches[1]) > 0.4f) ebb += dt;
            if (Rail.OceanView != null && Rail.OceanView.Phase == OceanPhase.Plunge) dive += dt;
            race.On.transform.localPosition = Vector3.down * (6f * Mathf.SmoothStep(0f, 1f, ebb / 55f) + 7f * Mathf.SmoothStep(0f, 1f, dive / 6f));
        }

        // ---------------------------------------------------------------- rock the sea has worked

        /// <summary>
        /// A stack of bedded rock about an upright line: ledges and undercuts, cut in at the waist where the waves reached. What stood
        /// under water goes to weed, the splash above it to shell, the rest to rock.
        /// </summary>
        static void Stack(Sculpt weed, Sculpt shell, Sculpt rock, int seed, Vector3 foot, float radius, float high, float tide, float bed = 2.6f)
        {
            const int around = 13;
            int beds = Mathf.CeilToInt(high / bed);
            float[] stand = new float[around];
            for (int i = 0; i < around; i++) stand[i] = 0.78f + 0.44f * Hash(i, seed + 1);
            Vector3 On(int i, int j, bool top)
            {
                i %= around;
                float y = foot.y + Mathf.Min(high, bed * (j + (top ? 0.86f : 0f))), u = (y - foot.y) / high, near = (y - tide) / (bed * 1.3f);
                float r = radius * stand[i] * (1.12f - 0.34f * u) * (1f - 0.3f * Mathf.Exp(-near * near)) * (0.86f + 0.28f * Hash(j, seed + 2)) * (0.93f + 0.14f * Hash(i + 31 * j, seed + 3));
                if (j >= beds - 1) r *= top ? 0.42f : 0.8f;
                float a = (i + 0.3f * Hash(i, seed + 4)) * Tunnel.TwoPi / around;
                return new Vector3(foot.x + Mathf.Cos(a) * r + radius * 0.3f * u * (Hash(seed, 5) - 0.5f), y + (top ? 0.5f * bed * (Hash(i, seed + j) - 0.5f) : 0f), foot.z + Mathf.Sin(a) * r);
            }
            for (int j = 0; j < beds; j++)
            {
                float y = foot.y + bed * (j + 0.5f);
                Sculpt s = y < tide - bed * 0.4f ? weed : y < tide + bed * 0.9f ? shell : rock;
                for (int i = 0; i < around; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / around;
                    Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    s.Face(On(i, j, false), On(i + 1, j, false), On(i + 1, j, true), On(i, j, true), o);
                    if (j + 1 < beds) s.Face(On(i, j, true), On(i + 1, j, true), On(i + 1, j + 1, false), On(i, j + 1, false), o + Vector3.up * 0.6f);
                    else s.Face(On(i, j, true), On(i + 1, j, true), new Vector3(foot.x, y + bed * 0.6f, foot.z), new Vector3(foot.x, y + bed * 0.6f, foot.z), Vector3.up);
                }
            }
        }

        /// <summary>Weed hanging off a ledge, limp now that nothing holds it up.</summary>
        static void Limp(Sculpt s, int seed, Vector3 from, float length, float wide)
        {
            Vector3 way = new Vector3(Hash(seed, 1) - 0.5f, 0f, -0.6f - 0.4f * Hash(seed, 2)).normalized, side = Vector3.Cross(way, Vector3.up) * wide;
            Vector3 a = from + way * 0.5f, b = a + way * 0.25f + Vector3.down * length * 0.5f, c = a + way * 0.1f + Vector3.down * length;
            s.Sheet(from - side * 0.6f, a - side, a + side, from + side * 0.6f).Sheet(a - side, b - side * 0.8f, b + side * 0.8f, a + side).Sheet(b - side * 0.8f, c, c, b + side * 0.8f);
        }

        /// <summary>Water coming off a height in a narrow sheet that frays as it goes.</summary>
        static void Fall(Sculpt s, int seed, Vector3 from, Vector3 across, Vector3 off, float drop, float wide)
        {
            const int n = 8, threads = 6;
            for (int k = 0; k < threads; k++)
            {
                float at = wide * ((k + 0.5f) / threads - 0.5f + 0.1f * (Hash(seed, k) - 0.5f)), w = wide / threads * (0.35f + 0.5f * Hash(seed, k + 9)), late = 0.12f * Hash(seed, k + 18), len = drop * (0.55f + 0.45f * Hash(seed, k + 4));
                Vector3 P(int i, float e)
                {
                    float u = i / (float)n, thin = i == 0 ? 0.35f : i == n ? 0f : 1f - 0.45f * u;
                    return from + across * (at * (1f + 0.25f * u) + e * w * thin + 0.05f * wide * Mathf.Sin(u * 5f + seed + k * 2f)) + off * (0.18f * (k % 3) + 1.5f * Mathf.Sqrt(u)) + Vector3.down * (len * (u + late * (1f - u)));
                }
                for (int i = 0; i < n; i++) s.Sheet(P(i, -1f), P(i + 1, -1f), P(i + 1, 1f), P(i, 1f));
            }
        }

        // ---------------------------------------------------------------- the Bared Shelf

        const float Pools = -21.6f;

        /// <summary>The bed: bars and hollows, and the channel the last of the water found, winding down the middle.</summary>
        static float Mud(float x, float z)
        {
            float u = Round(z), mid = x - 7f * Mathf.Sin(u) - 3f * Mathf.Sin(u * 2f + 1f), far = Mathf.Max(0f, Mathf.Abs(x) - 34f) / 60f;
            float bars = 0.9f * Mathf.Sin(x * 0.17f + 1.2f * Mathf.Sin(u * 2f)) + 0.6f * Mathf.Sin(u * 5f - x * 0.23f) + 0.35f * Mathf.Sin(u * 11f + x * 0.41f);
            return -20.7f + bars - 3.2f * Mathf.Exp(-mid * mid / 22f) + 9f * Mathf.Pow(far, 1.4f);
        }

        async void Shelf()
        {
            Material[] mud = Run(4, 0.55f, 0.95f, Surface.Sand, 15f, t => Color.Lerp(t.Rock, t.Fog, 0.15f), 0.08f);
            Sweep("Bared Bed", Half, 34, z => { var p = new Vector2[45]; for (int i = 0; i < 45; i++) { float x = (i - 22) * 4.3f; p[i] = new Vector2(x, Mud(x, z)); } return p; }, mud, (r, e) => Mathf.Clamp((int)(Hash(e / 3, 5) * 3f) + (Mathf.Abs(e - 22) < 4 ? -1 : 0), 0, 3), 1f);
            // What water is left lies in the hollows and has the whole sky in it.
            Glinting("Pools", t => Color.Lerp(t.Fog, t.Accent, 0.42f) * 1.15f, 24, 7.6f, 13, (i, u) => Pools, 1f, 0f, 60f, 2f, new Vector2(0f, 0.012f));

            Material plate = Solid(t => new Color(0.3f, 0.17f, 0.11f), 0.07f, Surface.Plate, 7f), upper = Solid(t => new Color(0.34f, 0.32f, 0.29f), 0.07f, Surface.Plate, 6f), dead = Solid(t => new Color(0.03f, 0.03f, 0.04f), 0f);
            Material wood = Solid(t => new Color(0.19f, 0.15f, 0.12f), 0.07f, Surface.Rock, 5f), wrack = Weed(t => Wrack, 0.08f, 3f), shell = Solid(t => new Color(0.42f, 0.4f, 0.36f), 0.08f, Surface.Rock, 4f), rock = Solid(t => t.Rock * 0.85f, 0.08f, Surface.Rock, 9f);
            Material paint = Solid(t => new Color(0.44f, 0.12f, 0.07f), 0.1f, Surface.Plate, 5f);

            // Ships where the water put them down.
            Sculpt[] whole = Freighter(false), half = Freighter(true);
            var keep = new Mesh[2][];
            for (int k = 0; k < 2; k++)
            {
                await Slices.Breath;
                Sculpt[] s = k == 0 ? whole : half;
                keep[k] = new Mesh[3];
                for (int i = 0; i < 3; i++) keep[k][i] = Press(Moved(s[i].Done("stranded"), new Vector3(k == 0 ? 37f : 33f, k == 0 ? -15.5f : -17f, 0f), k == 0 ? Quaternion.Euler(-3f, 152f, 19f) : Quaternion.Euler(4f, 28f, -34f), k == 0 ? 0.92f : 0.8f));
            }
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Set("Stranded Ship", keep[i % 2], new[] { plate, upper, dead }, (i + 0.35f) * Span / 5f, 0f, i % 2 == 1);

            // The pier, standing up to its deck in air: shell and weed on its legs as high as the sea used to come.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
                float side = i < 3 ? -1f : 1f, x = side * 21f, deck = -2.6f, tide = -8.4f;
                for (int n = 0; n < 6; n++)
                {
                    float z = (n - 2.5f) * 5.2f;
                    bool gone = Hash(i, n + 20) < 0.22f;
                    for (int e = 0; e < 2; e++)
                    {
                        float at = x + side * e * 6f, lean = 0.7f * (Hash(i * 7 + n, e + 26) - 0.5f), foot = Mud(at, 0f) - 2f, top = gone ? deck - 3f - 8f * Hash(n, i + 30) : deck;
                        Vector3 P(float y) => new Vector3(at + lean * (deck - y) * 0.15f, y, z + lean);
                        a.Tube(new[] { P(foot), P(top) }, new[] { 0.52f, 0.44f }, 8);
                        float low = Mathf.Min(top - 0.4f, tide);
                        b.Tube(new[] { P(foot + 1f), P(Mathf.Lerp(foot, low, 0.4f)), P(Mathf.Lerp(foot, low, 0.8f)), P(low) }, new[] { 0.8f, 1.02f, 0.86f, 0.5f }, 9);
                        for (int q = 0; q < 4; q++) Limp(c, i * 40 + n * 8 + e * 4 + q, P(low - 0.5f - 1.7f * q) + new Vector3(0.7f * (Hash(q, n) - 0.5f), 0f, -0.7f), 1.6f + 1.6f * Hash(q, i + n), 0.34f);
                    }
                    if (gone) continue;
                    a.Beam(new Vector3(x - side * 0.8f, deck + 0.3f, z), new Vector3(x + side * 6.8f, deck + 0.3f, z), 0.6f).Beam(new Vector3(x, deck - 0.5f, z), new Vector3(x + side * 6f, -9.5f, z), 0.26f);
                    if (n < 5 && Hash(i, n + 21) >= 0.22f)
                        for (int q = 0; q < 6; q++) if (Hash(q, i * 9 + n) > 0.16f) a.Box(new Vector3(x + side * (0.2f + q * 1.15f), deck + 0.75f, z + 2.6f), new Vector3(0.95f, 0.18f, 5.6f), Quaternion.Euler(1.5f * (Hash(q, n) - 0.5f), 2f * (Hash(q, n + 3) - 0.5f), 0f));
                }
                Set("Pier", Cast("pier", false, a, b, c), new[] { wood, shell, wrack }, ((i % 3) + (side < 0f ? 0.1f : 0.62f)) * Span / 3f);
            }

            // Channel buoys over on their sides at the end of their chains, one or two with the lamp still going; rocks with their weed laid flat.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x = side * (9f + 8f * Hash(i, 40)), y = Mathf.Max(Mud(x, 0f), Pools) + 1.1f;
                Vector3 foot = new Vector3(x, y, 0f), up = new Vector3(side * 0.8f, 0.42f, -0.35f).normalized;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
                a.Rod(foot - up * 0.8f, foot + up * 0.9f, 1.55f, 14).Rod(foot + up * 0.9f, foot + up * 1.3f, 1.1f, 12, 0.7f);
                for (int e = 0; e < 4; e++) { Vector3 o = Quaternion.AngleAxis(e * 90f, up) * Vector3.Cross(up, Vector3.forward).normalized; b.Beam(foot + up * 1.2f + o * 0.9f, foot + up * 3.6f + o * 0.35f, 0.14f); }
                b.Hoop(foot + up * 2.4f, Vector3.Cross(up, Vector3.forward).normalized, Vector3.Cross(up, Vector3.Cross(up, Vector3.forward)).normalized, 0.66f, 0.12f, 12, 4).Rod(foot + up * 3.5f, foot + up * 3.8f, 0.5f, 10);
                Chain(b, foot - up * 1f, new Vector3(x - side * 5f, Mud(x - side * 5f, 6f) + 0.4f, 7f), 0.6f, 0.9f);
                for (int e = 0; e < 7; e++) { float rx = side * (17f + 26f * Hash(e, i + 41)), rz = 14f * (Hash(e, i + 48) - 0.5f), big = 0.9f + 1.7f * Hash(e, i + 55); Vector3 p = new Vector3(rx, Mud(rx, 0f) + 0.2f * big, rz); c.Lump(p, new Vector3(big * 1.2f, big * 0.7f, big), Quaternion.Euler(0f, 90f * e, 8f), 0.16f, 10, 6); }
                Mesh[] m = Cast("buoy", false, a, b);
                Mesh[] stones = Cast("weed rocks", true, c);
                Item it = Set("Buoy", new[] { m[0], m[1], stones[0] }, new[] { paint, plate, i % 3 == 0 ? wrack : rock }, (i + 0.25f) * Span / 9f);
                if (i % 3 == 1) Light(it.T, foot + up * 4.1f, 0.5f, new Color(1f, 0.3f, 0.12f), i * 0.31f, 0.45f);
            }
            await Slices.Breath;
            for (int i = 0; i < 6; i++) { float side = i % 2 * 2f - 1f; Card(false, i, new Vector3(side * (30f + 16f * Hash(i, 60)), -15f, (i + 0.5f) * Span / 6f), Vector3.zero, new Vector2(56f, 11f), 0.2f, t => Color.Lerp(t.Fog, t.Accent, 0.2f)); }
        }

        /// <summary>The landmark: a town and its light on a rock that was an island, high and dry, the sea a bright line gone behind it.</summary>
        Transform TideRock()
        {
            Transform end = Node("Tide Rock", Vector3.zero);
            Material tone = Ramp(t => Color.Lerp(t.Background, t.Fog, 0.3f), t => Color.Lerp(t.Background, t.Fog, 0.75f), t => Color.Lerp(t.Fog, t.Rock, 0.5f) * 1.1f, t => Color.Lerp(t.Fog, t.Accent, 0.42f), t => Color.Lerp(t.Fog, t.Accent, 0.85f));
            Material pane = Distant(t => new Color(1.2f, 0.8f, 0.42f)), sea = Distant(t => Color.Lerp(t.Accent, Color.white, 0.25f) * 0.95f);
            Vector3 sun = new Vector3(0.75f, 0.5f, -0.35f).normalized;
            Sculpt rock = new Sculpt(), town = new Sculpt(), lit = new Sculpt();
            Stack(rock, rock, rock, 3, new Vector3(-6f, -34f, 2f), 27f, 42f, -8f, 3.4f);
            Stack(rock, rock, rock, 8, new Vector3(17f, -34f, 4f), 15f, 27f, -8f, 3f);
            Stack(rock, rock, rock, 11, new Vector3(-37f, -34f, 5f), 11f, 20f, -8f, 2.6f);
            // Houses climbing the shoulder; the tower on the top; a causeway on arches out across the bed.
            for (int i = 0; i < 26; i++)
            {
                float u = i / 25f, a = i * 1.7f, x = -6f + Mathf.Cos(a) * (15f - 9f * u), y = 3f + 9f * u, w = 2.2f + 1.6f * Hash(i, 70), h = 2.6f + 2.4f * Hash(i, 71);
                Vector3 p = new Vector3(x, y - 3f, -9f + 5f * u);
                SpillStretches.Roofed(town, town, p, new Vector3(w, h + 3f, 3f), Quaternion.Euler(0f, 40f * (Hash(i, 72) - 0.5f), 0f), 1.5f);
                if (i % 4 == 0) lit.Box(p + new Vector3(0.2f, h + 1.7f, -1.9f), new Vector3(0.5f, 0.7f, 0.2f));
            }
            Vector3 top = new Vector3(-7f, 9f, 0f);
            town.Rod(top, top + Vector3.up * 19f, 2.7f, 18, 1.75f).Rod(top + Vector3.up * 19f, top + Vector3.up * 19.8f, 2.7f, 18).Rod(top + Vector3.up * 23f, top + Vector3.up * 25.4f, 2f, 16, 0.2f);
            for (int i = 0; i < 6; i++) { float a = i * Tunnel.TwoPi / 6f; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.5f; town.Beam(top + Vector3.up * 19.8f + o, top + Vector3.up * 23f + o, 0.3f); }
            for (int i = 0; i < 9; i++) { float x = 12f + 9f * i; town.Box(new Vector3(x, -16f - 0.4f * i, -6f), new Vector3(9.2f, 1.7f, 3f)).Box(new Vector3(x + 4.5f, -24f, -6f), new Vector3(1.9f, 16f, 2.6f)); }
            Mesh r = rock.Done("tide rock");
            Modelling.Smooth(r);
            float Tone(Vector3 p, Vector3 n) => Mathf.Clamp01(0.1f + 0.7f * Mathf.Max(0f, Vector3.Dot(n, sun)) + 0.1f * Modelling.Noise(p * 0.2f, 7f)) * (p.y < -7f ? 0.5f : p.y < -4f ? 0.8f : 1f) + 0.06f;
            Modelling.Shade(end, r, tone, Tone);
            Modelling.Shade(end, town.Done("tide town"), tone, (p, n) => 0.14f + 0.8f * Mathf.Max(0f, Vector3.Dot(n, sun)));
            MeshKit.Child(end, "Windows", lit.Done("tide windows"), pane, Vector3.zero, Vector3.zero);
            Mesh line = Modelling.Sheet("sea line", 60, 2, (i, j) => new Vector3((i / 30f - 1f) * 230f, -21f + (2.2f + 0.8f * Mathf.Sin(i * 0.7f)) * j * 0.5f, 26f), Vector3.back);
            MeshKit.Child(end, "Sea Line", line, sea, Vector3.zero, Vector3.zero);
            Veil glow = Before(end);
            glow.Glow(new Vector3(30f, -14f, 30f), new Vector3(420f, 66f, 1f), t => t.Accent * 0.4f);
            glow.Glow(new Vector3(54f, -12f, 29f), new Vector3(120f, 90f, 1f), t => t.Accent * 0.42f);
            glow.Glow(top + new Vector3(0f, 21.5f, -3f), new Vector3(17f, 17f, 1f), t => new Color(1f, 0.8f, 0.5f) * 0.55f);
            return end;
        }

        // ---------------------------------------------------------------- where the shore was

        async void OldShore()
        {
            Material[] rock = Run(4, 0.45f, 0.95f, Surface.Rock, 11f, t => Color.Lerp(t.Rock, new Color(0.33f, 0.3f, 0.27f), 0.5f));
            Transform g = Hole("The Old Shore", rock, (a, u) => 15f + 1.7f * Mathf.Abs(Mathf.Sin(a * 5f + u)) + 3f * Mathf.Max(0f, Mathf.Sin(a)) + 4f * Mathf.Abs(u - 0.5f), a => 88f, -13f, 13f, 5f, (a, r, face) => (Mathf.FloorToInt((Mathf.Sin(a) * r + 90f) / 6f) + (face == 0 ? 0 : 1)) % 4);
            Sculpt shell = new Sculpt(), weed = new Sculpt();
            for (int i = 0; i < 34; i++)
            {
                await Slices.Breath;
                // Up to where the water came, and no higher.
                float a = Mathf.Lerp(-Mathf.PI - 0.1f, 0.1f, i / 33f), r = 18.4f + 5f * Hash(i, 80), z = i % 2 == 0 ? -14.6f : 14.6f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
                float big = 1.2f + 1.3f * Hash(i, 81);
                shell.Lump(p, new Vector3(big * 1.3f, big * 0.8f, big), Quaternion.Euler(0f, 0f, 30f * i), 0.24f, 9, 6);
                for (int q = 0; q < 3; q++) Limp(weed, i * 3 + q, p + new Vector3(1.3f * (q - 1), -0.3f, -big - 0.1f), 2.4f + 2f * Hash(q, i), 0.5f);
            }
            On(g, Solid(t => new Color(0.4f, 0.41f, 0.38f), 0.08f, Surface.Rock, 4f), shell);
            On(g, Weed(t => Wrack, 0.08f, 3f), weed);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Race

        async void Race()
        {
            race = Glinting("Race", t => Color.Lerp(new Color(0.16f, 0.44f, 0.48f), t.Fog, 0.3f) * 1.25f, 30, 6.2f, 22, (i, u) => { float x = (i - 15) * 6.2f, far = Mathf.Max(0f, Mathf.Abs(x) - 18f); return -15.2f + 0.4f * Mathf.Sin(u * 5f + x * 0.21f) + 0.32f * Mathf.Sin(u * 9f - x * 0.37f) - 0.02f * far; }, 1f, 9f, 30f, 2f, new Vector2(0.01f, 0.24f));
            // The bed it has covered until today.
            Material[] bed = Run(3, 0.3f, 0.6f, Surface.Rock, 12f, t => Color.Lerp(t.Rock, Wrack, 0.4f));
            Sweep("Race Bed", Half, 22, z => { var p = new Vector2[33]; for (int i = 0; i < 33; i++) { float x = (i - 16) * 5.8f, u = Round(z); p[i] = new Vector2(x, -26f + 2f * Mathf.Sin(u * 4f + x * 0.2f) + 1.6f * Mathf.Sin(u * 7f - x * 0.31f)); } return p; }, bed, (r, e) => (int)(Hash(e / 2, 90 + r / 4) * 2.9f), 1f);

            Material weed = Weed(t => Color.Lerp(Wrack, t.Rock, 0.12f), 0.08f, 5f), shell = Solid(t => new Color(0.44f, 0.46f, 0.43f), 0.1f, Surface.Rock, 4f), foam = Solid(t => Color.Lerp(Foam, t.Fog, 0.55f) * 0.85f, 0.14f), hang = Weed(t => new Color(0.2f, 0.17f, 0.05f), 0.1f, 2f);
            Material[] rock = Run(3, 0.62f, 1f, Surface.Rock, 10f, t => t.Rock);
            var stack = new Mesh[7][];
            for (int k = 0; k < stack.Length; k++)
            {
                await Slices.Breath;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt(), f = new Sculpt(), h = new Sculpt();
                float x = 24f + 8f * Hash(k, 91), big = 5f + 3.4f * Hash(k, 92), high = k % 3 == 1 ? 24f + 5f * Hash(k, 93) : 36f + 20f * Hash(k, 93);
                Stack(a, b, c, 20 + k * 7, new Vector3(x, -31f, 0f), big, high, -14.4f);
                Stack(a, b, c, 23 + k * 7, new Vector3(x + 27f + 14f * Hash(k, 98), -31f, 9f * (Hash(k, 94) - 0.5f)), big * 1.5f, 26f + 26f * Hash(k, 95), -14.4f, 3f);
                // Skerries at its foot, under water until the tide has gone.
                for (int q = 0; q < 3; q++) Stack(a, a, a, 26 + k * 7 + q * 60, new Vector3(x - 12f + 6f * q + 3f * Hash(k, 96 + q), -31f, 11f - 9f * q), 3.6f + 1.4f * Hash(k, 97 + q), 9f + 5f * Hash(q, k + 99), -99f, 1.7f);
                // Water still running off it, and the weed it held up.
                for (int q = 0; q < 3; q++) Fall(f, k * 5 + q, new Vector3(x - big * (0.5f + 0.2f * q), -11f + 2f * q, -big * (0.98f - 0.2f * q)), new Vector3(0.8f, 0f, -0.6f), new Vector3(-0.5f, 0f, -0.8f), 13f + 2f * q, 2.2f + 1.6f * Hash(q, k));
                for (int q = 0; q < 26; q++) { float t = Mathf.Lerp(2.2f, 5f, Hash(q, k + 100)), r = big * 0.98f; Limp(h, k * 30 + q, new Vector3(x + Mathf.Cos(t) * r, -15f - 6f * Hash(q, k + 101), Mathf.Sin(t) * r), 2f + 2.6f * Hash(q, k + 102), 0.42f); }
                stack[k] = new[] { null, null, null, Press(f.Done("run off")), Press(h.Done("limp weed")) };
                Mesh[] m = Cast("sea stack", true, a, b, c);
                for (int i = 0; i < 3; i++) stack[k][i] = m[i];
            }
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Set("Sea Stack", stack[i * 3 % 7], new[] { weed, shell, rock[i % 3], foam, hang }, (i + 0.45f * Hash(i, 103)) * Span / 9f, 0f, i % 2 == 0);

            // Two of the arches are left: a leg either side of the race and the roof high over it.
            for (int i = 0; i < 2; i++)
            {
                await Slices.Breath;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt(), f = new Sculpt();
                float lean = i * 2f - 1f;
                Stack(a, b, c, 80 + i, new Vector3(-28f, -31f, 0f), 8.5f, 48f, -14.4f, 3f);
                Stack(a, b, c, 84 + i, new Vector3(27f, -31f, 0f), 7.4f, 50f, -14.4f, 3f);
                const int n = 11;
                for (int q = 0; q < n; q++)
                {
                    float u = q / (n - 1f), s = 2f * u - 1f, y = 28f - 9f * s * s + 1.5f * lean * s, w = 5.6f + 2.4f * Mathf.Abs(s);
                    c.Lump(new Vector3(s * 28f, y, 2f * (Hash(q, i + 104) - 0.5f)), new Vector3(5f, w * 0.62f, w), Quaternion.Euler(0f, 0f, -14f * s), 0.13f, 12, 8);
                    c.Lump(new Vector3(s * 28f + 1f, y + 3.4f, 1f), new Vector3(4.6f, 2.2f, w * 0.9f), Quaternion.Euler(0f, 50f * q, -14f * s), 0.18f, 11, 6);
                }
                for (int q = 0; q < 4; q++) Fall(f, 90 + q + i * 5, new Vector3((q - 1.5f) * 5.6f + lean, 22f, -6.4f), Vector3.right, Vector3.back, 5f + 2f * Hash(q, i), 1.5f);
                Mesh[] m = Cast("sea arch", true, a, b, c);
                Set("Sea Arch", new[] { m[0], m[1], m[2], Press(f.Done("arch drip"), 15.5f) }, new[] { weed, shell, rock[1 + i], foam }, (i + 0.42f) * Span / 2f);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float side = i % 2 * 2f - 1f; Card(false, i, new Vector3(side * (23f + 9f * Hash(i, 105)), -13.5f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(26f, 10f), 0.3f, t => Color.Lerp(t.Fog, Foam, 0.5f)); }
        }

        /// <summary>The landmark: a headland with two arches through it, the sea going out by both in one long slope of white.</summary>
        Transform LastArch()
        {
            Transform end = Node("The Last Arch", Vector3.zero);
            Material tone = Ramp(t => Color.Lerp(t.Background, t.Fog, 0.35f), t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, t.Rock, 0.45f), t => Color.Lerp(t.Fog, t.Accent, 0.32f), t => Color.Lerp(t.Fog, t.Accent, 0.7f));
            Vector3 sun = new Vector3(-0.4f, 0.85f, -0.35f).normalized;
            const int across = 118, up = 54;
            // Two holes, off the round, with a thick pier between them.
            float Hollow(float x, float y)
            {
                float a = Mathf.Sqrt((x + 15f) * (x + 15f) / 260f + (y + 13f) * (y + 13f) / 620f), b = Mathf.Sqrt((x - 21f) * (x - 21f) / 90f + (y + 17f) * (y + 17f) / 260f);
                return Mathf.Min(a, b) - 1f + 0.16f * Modelling.Noise(new Vector3(x * 0.12f, y * 0.12f, 0f), 4f);
            }
            float Crest(float x) => 27f - 0.007f * (x + 8f) * (x + 8f) + 7f * Modelling.Noise(new Vector3(x * 0.06f, 0f, 0f), 11f) + 2.5f * Modelling.Noise(new Vector3(x * 0.3f, 0f, 0f), 17f) - (x > 42f ? 0.9f * (x - 42f) : 0f);
            Vector3 P(int i, int j)
            {
                float x = (i / (float)across * 2f - 1f) * 88f, v = j / (float)up, y = Mathf.Lerp(-36f, Mathf.Max(-34f, Crest(x)), v);
                float ledge = Mathf.Repeat(y * 0.24f + 0.35f * Modelling.Noise(new Vector3(x * 0.05f, y * 0.05f, 0f), 23f), 1f), open = Hollow(x, y);
                return new Vector3(x, y, 3.2f * v + 0.9f * ledge - 4.2f * Modelling.Noise(new Vector3(x * 0.11f, y * 0.05f, 0f), 29f) + (open < 0.3f ? 5f * (0.3f - open) : 0f));
            }
            Mesh cliff = Modelling.Sheet("last arch", across, up, P, Vector3.back);
            // Open the holes: a face goes when all of it is in one.
            var left = new System.Collections.Generic.List<int>();
            Vector3[] at = cliff.vertices;
            int[] tri = cliff.triangles;
            var moved = new bool[at.Length];
            bool Kept(int i) => Hollow(at[i].x, at[i].y) > 0f;
            for (int i = 0; i < tri.Length; i += 3)
            {
                bool x = Kept(tri[i]), y = Kept(tri[i + 1]), z = Kept(tri[i + 2]);
                if (!x && !y && !z) continue;
                for (int k = 0; k < 3; k++) left.Add(tri[i + k]);
            }
            // A corner that is over the edge comes back to it, so that the edge runs clean.
            foreach (int i in left)
            {
                if (moved[i] || Hollow(at[i].x, at[i].y) > 0f) continue;
                moved[i] = true;
                for (int k = 0; k < 4; k++)
                {
                    float d = Hollow(at[i].x, at[i].y), gx = (Hollow(at[i].x + 0.1f, at[i].y) - d) * 10f, gy = (Hollow(at[i].x, at[i].y + 0.1f) - d) * 10f, g = Mathf.Max(1e-4f, gx * gx + gy * gy);
                    at[i].x -= d * gx / g; at[i].y -= d * gy / g;
                }
            }
            cliff.vertices = at;
            cliff.triangles = left.ToArray();
            cliff.RecalculateNormals();
            Modelling.Shade(end, cliff, tone, (p, n) =>
            {
                float open = Mathf.Clamp01(Hollow(p.x, p.y) * 3f);
                return (0.12f + 0.62f * Mathf.Max(0f, Vector3.Dot(n, sun)) + 0.14f * Modelling.Noise(p * 0.24f, 41f)) * (p.y < -9f ? 0.5f : p.y < -5f ? 1.25f : 1f) * (0.45f + 0.55f * open) + 0.04f;
            });
            // The sea past it, falling away through the arches.
            Material white = Ramp(t => Color.Lerp(t.Fog, new Color(0.2f, 0.5f, 0.54f), 0.6f), t => Color.Lerp(t.Fog, t.Accent, 0.55f), t => Color.Lerp(t.Accent, Color.white, 0.4f) * 1.02f);
            Mesh slope = Modelling.Sheet("race slope", 90, 24, (i, j) => { float x = (i / 45f - 1f) * 60f, v = j / 24f; return new Vector3(x, Mathf.Lerp(-36f, -6f + 0.6f * Mathf.Sin(i * 0.5f), v), 12f + 7f * v); }, Vector3.back);
            Modelling.Shade(end, slope, white, (p, n) => Mathf.Clamp01(0.5f + 0.9f * Modelling.Noise(new Vector3(p.x * 0.5f, p.y * 0.07f, 0f), 13f) + 0.25f * Mathf.Sin(p.y * 0.6f + 3f * Modelling.Noise(new Vector3(p.x * 0.1f, 0f, 0f), 19f))));
            Veil spray = Before(end);
            spray.Glow(new Vector3(-6f, 6f, 26f), new Vector3(210f, 110f, 1f), t => t.Accent * 0.4f);
            spray.Glow(new Vector3(-15f, -26f, -4f), new Vector3(70f, 26f, 1f), t => Foam * 0.3f);
            spray.Glow(new Vector3(22f, -28f, -4f), new Vector3(46f, 20f, 1f), t => Foam * 0.26f);
            return end;
        }

        // ---------------------------------------------------------------- over the edge

        async void Lip()
        {
            Material[] rock = Run(4, 0.4f, 0.85f, Surface.Rock, 11f, t => Color.Lerp(t.Rock, new Color(0.24f, 0.28f, 0.3f), 0.5f));
            Transform g = Hole("The Lip", rock, (a, u) => 14.8f + 2.2f * Mathf.Abs(Mathf.Sin(a * 3f + 0.6f + u)) + 5f * u * u, a => 88f, -13f, 15f, 5f, (a, r, face) => face == 0 ? 0 : r < 22f ? 1 : r < 40f ? 3 : 2);
            // The sea going over it on both sides of the way through.
            Sculpt water = new Sculpt(), shell = new Sculpt();
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float x = (i % 2 * 2f - 1f) * (23f + 3.4f * (i / 2)), low = -46f + 8f * Hash(i, 110), top = 46f + 8f * Hash(i, 111);
                Fall(water, 120 + i, new Vector3(x, top, -18.5f), Vector3.right, Vector3.back, top - low, 9f + 3f * Hash(i, 112));
            }
            await Slices.Breath;
            for (int i = 0; i < 26; i++) { float a = i * Tunnel.TwoPi / 26f, big = 1.8f + 2.4f * Hash(i, 113); shell.Lump(Around(a, 18f + big + 3f * Hash(i, 114), -14f), new Vector3(big, big * 0.7f, big), Quaternion.Euler(30f * i, 50f * i, 0f), 0.16f, 11, 7); }
            On(g, Solid(t => Color.Lerp(Foam * 0.6f, t.Fog, 0.45f), 0.16f), water);
            On(g, rock[2], shell);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Last Deep

        const int Shores = 8;
        const float Brine = -23f;

        /// <summary>The k-th old shore on a side: x where its step begins, y how high it stands.</summary>
        static Vector2 Shore(int k, float side, float z)
        {
            float u = Round(z), late = side * 1.7f + k * 0.55f;
            float x = 9f + 5.3f * k + 0.25f * k * k + (1.3f + 0.35f * k) * Mathf.Sin(u * 2f + late) + 1.1f * Mathf.Sin(u * 5f - late * 2f) + 0.5f * Mathf.Sin(u * 11f + late * 3f), y = Brine - 1.6f + 5.4f * k + 0.5f * Mathf.Sin(u * 3f + late);
            return new Vector2(side * x, y);
        }

        async void Deep()
        {
            Material[] step = Run(4, 0.42f, 0.85f, Surface.Rock, 10f, t => t.Rock);
            Material salt = Solid(t => Color.Lerp(t.Rock, new Color(0.62f, 0.7f, 0.68f), 0.62f) * 0.85f, 0.14f, Surface.Sand, 6f);
            var tones = new[] { step[0], step[1], step[2], step[3], salt };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                // Each shore: a face it cut, a lip of salt where it stood longest, a shelf going back.
                Sweep("Old Shores", Half, 30, z =>
                {
                    var p = new Vector2[Shores * 3 + 1];
                    for (int k = 0; k < Shores; k++)
                    {
                        Vector2 a = Shore(k, side, z), b = Shore(k + 1, side, z);
                        p[k * 3] = a; p[k * 3 + 1] = new Vector2(a.x + side * 0.8f, b.y - 1.1f); p[k * 3 + 2] = new Vector2(a.x + side * 0.1f, b.y - 0.15f);
                    }
                    p[Shores * 3] = Shore(Shores, side, z);
                    return p;
                }, tones, (r, e) => e % 3 == 1 ? 4 : e % 3 == 0 ? (int)(2f * Hash(e, r / 3 + 130)) : 2 + (int)(2f * Hash(e, r / 5 + 131)), side);
            }
            // Brine at the bottom, too heavy to mix, with a shore of its own; and far up the last of the sea's own face.
            Glinting("Brine Lake", t => Color.Lerp(t.Background, t.Accent, 0.2f) * 0.9f, 12, 5f, 13, (i, u) => Brine, 1f, 0f, 34f, 2f, new Vector2(0.004f, 0.018f));
            Glinting("Last Face", t => Color.Lerp(t.Fog, new Color(0.5f, 1f, 0.95f), 0.26f), 22, 9f, 22, (i, u) => 43f + 1.2f * Mathf.Sin(u * 3f + i * 0.9f) + 0.7f * Mathf.Sin(u * 6f - i * 1.6f) - 0.012f * (i - 11) * (i - 11) * 9f, -1f, 5f, 42f, 3f, new Vector2(0.012f, 0f));

            // Coral in blades, grown out of the ledges into what light there is.
            Material coral = Solid(t => Color.Lerp(Shard * 0.36f, t.Rock, 0.3f), 0.16f, Surface.Rock, 3f), pale = Solid(t => Color.Lerp(Shard, new Color(1f, 0.8f, 0.76f), 0.3f) * 0.6f, 0.3f), foot = Solid(t => Color.Lerp(t.Rock, Shard, 0.16f) * 0.6f, 0.1f, Surface.Rock, 5f), brine = Solid(t => Color.Lerp(Color.Lerp(t.Fog, t.Rock, 0.5f), t.Accent, 0.26f), 0.28f);
            for (int i = 0; i < 22; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, z = (i + 0.4f * Hash(i, 140)) * Span / 22f;
                Sculpt a = new Sculpt(), b = new Sculpt(), c = new Sculpt();
                for (int k = 0; k < 3; k++)
                {
                    int on = 1 + (i + k * 2) % 5;
                    float along = 7f * (k - 1);
                    Vector2 e = Shore(on, side, z + along), f = Shore(on + 1, side, z + along);
                    Vector3 root = new Vector3(Mathf.Lerp(e.x, f.x, 0.55f), f.y - 0.6f, along);
                    // The shelf it stands on is the one behind the next shore's foot.
                    // Plates set edge to edge along the ledge, all bent the way the water has always gone.
                    int plates = 6 + (i + k) % 5;
                    for (int q = 0; q < plates; q++)
                    {
                        int id = i * 40 + k * 12 + q;
                        float at = (q - plates * 0.5f) * 0.95f, len = (2.2f + 6.4f * Hash(id, 141) * Hash(id, 142)) * (1f - 0.5f * Mathf.Abs(at) / plates), wide = 0.55f + 0.5f * Hash(id, 143);
                        Vector3 from = root + new Vector3(side * 1.6f * (Hash(id, 144) - 0.5f), -0.2f, at), way = new Vector3(-side * (0.1f + 0.3f * Hash(id, 145)), 1f, 0.25f + 0.3f * Hash(id, 146)).normalized, bend = new Vector3(0f, -0.1f, 0.5f) * len;
                        c.Lump(from, new Vector3(1f, 0.7f, 0.9f), Quaternion.Euler(0f, 60f * q, 0f), 0.25f, 8, 5);
                        Vector3 P(float u) => from + way * (len * u) + bend * (u * u);
                        a.Tube(new[] { P(0f), P(0.3f), P(0.66f), P(0.86f) }, new[] { wide * 0.5f, wide, wide * 0.8f, wide * 0.45f }, 7, 0.24f);
                        b.Tube(new[] { P(0.84f), P(1f) }, new[] { wide * 0.47f, 0f }, 7, 0.24f);
                        if (len > 3.4f)
                        {
                            // A side blade off the bigger ones.
                            float u0 = 0.35f + 0.2f * Hash(id, 147), turn = Hash(id, 148) < 0.5f ? -1f : 1f;
                            Vector3 o = P(u0), t = o + (way + new Vector3(0f, 0f, 0.75f * turn)).normalized * len * 0.42f;
                            a.Tube(new[] { o, Vector3.Lerp(o, t, 0.5f), t }, new[] { wide * 0.4f, wide * 0.55f, 0f }, 7, 0.24f);
                        }
                    }
                }
                Set("Shard Coral", Cast("shard coral", false, a, b, c), new[] { coral, pale, foot }, z);
            }
            // Brine running down from shelf to shelf to the lake.
            for (int i = 0; i < 10; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, z = (i + 0.55f) * Span / 10f, wide = 1.3f + 1.2f * Hash(i, 150);
                int high = 3 + i % 4;
                var s = new Sculpt();
                for (int k = high; k >= 0; k--)
                {
                    float along = 1.6f * Mathf.Sin(k * 2.1f + i);
                    Vector2 e = Shore(k, side, z + along), f = Shore(k + 1, side, z + along);
                    Fall(s, 200 + i * 9 + k, new Vector3(e.x - side * 0.25f, f.y + 0.25f, along), Vector3.forward, new Vector3(-side * 0.3f, 0f, 0f), f.y - e.y + 1.2f, 1.6f + 1.4f * wide - 0.2f * k);
                }
                Set("Brine Fall", Cast("brine fall", false, s), new[] { brine }, z);
                Card(true, i, new Vector3(side * 15f, Brine + 3f, z), Vector3.zero, new Vector2(20f, 9f), 0.14f, t => t.Accent, 0.6f);
            }
            await Slices.Breath;
            for (int i = 0; i < 8; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * (20f + 12f * Hash(i, 155)), 16f, (i + 0.5f) * Span / 8f), new Vector3(0f, 0f, side * -13f), new Vector2(9f + 6f * Hash(i, 156), 60f), 0.13f, t => t.Accent, 0.4f); }
        }

        /// <summary>The landmark: the hole in the bed that all of it is running into, ledge under ledge, broken pinnacles standing about the rim.</summary>
        Transform Sink()
        {
            Transform end = Node("The Sink", Vector3.zero);
            Material tone = Ramp(t => t.Background * 0.35f, t => Color.Lerp(t.Background, t.Fog, 0.6f), t => Color.Lerp(t.Fog, t.Rock, 0.55f), t => Color.Lerp(t.Fog, t.Accent, 0.3f), t => Color.Lerp(t.Fog, t.Accent, 0.62f));
            const int around = 112, rings = 30;
            // Looked down on from a long way off: rings pressed flat, each lower inside the last, the near side of them hidden by the far.
            float Out(float a) => 1f + 0.09f * Mathf.Sin(a * 3f + 0.6f) + 0.05f * Mathf.Sin(a * 7f + 1f);
            Vector3 At(float a, float r, float down) => new Vector3(Mathf.Cos(a) * r * Out(a), -2f + Mathf.Sin(a) * r * Out(a) * 0.62f - down, 6f - 0.02f * r + 0.12f * down);
            Vector3 Pit(int i, int j)
            {
                // A ring of flat, then a ring of drop.
                float a = i * Tunnel.TwoPi / around, r = j >= rings ? 96f : 9f + 2.3f * ((j + 1) / 2) + (j % 2 == 0 ? 0f : 0.25f), deep = Mathf.Max(0f, 15 - (j + 1) / 2) * 0.9f;
                if (j > 22) r += (j - 22) * (j - 22) * 0.9f;
                return At(a, r + 0.8f * Modelling.Noise(new Vector3(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f, j / 2 * 0.7f), 7f), deep);
            }
            Mesh bed = Modelling.Sheet("sink", around, rings, Pit, Vector3.back);
            Modelling.Shade(end, bed, tone, (p, n) =>
            {
                float x = p.x, y = (p.y + 2f) / 0.62f, r = Mathf.Sqrt(x * x + y * y), step = Mathf.Repeat((r - 9f) / 2.3f, 1f);
                float light = r < 42f ? Mathf.Clamp01((r - 9f) / 34f) : Mathf.Clamp01(1f - (r - 42f) / 70f);
                // Over the far rim it comes in a broken curtain, thinning as it drops into the dark.
                float a = Mathf.Atan2(y, x), curtain = Mathf.Clamp01(0.5f + 2.6f * Modelling.Noise(new Vector3(Mathf.Cos(a) * 7f, Mathf.Sin(a) * 7f, 0.4f), 33f)) * Mathf.Clamp01(0.62f + 1.2f * Modelling.Noise(new Vector3(a * 26f, r * 0.12f, 0f), 37f));
                float pour = r < 44f && y > -6f ? curtain * Mathf.Clamp01((r - 14f) / 26f) * Mathf.Clamp01((y + 6f) / 16f) : 0f;
                return 0.62f * pour + light * (0.3f + 0.34f * (step < 0.45f ? 1f : 0.2f) + 0.2f * Mathf.Max(0f, y / Mathf.Max(1f, r)) + 0.2f * Modelling.Noise(p * 0.22f, 61f)) + 0.02f;
            });
            var dark = new Sculpt();
            for (int i = 0; i < 48; i++) { float a = i * Tunnel.TwoPi / 48f, b = (i + 1) * Tunnel.TwoPi / 48f; dark.Face(At(0f, 0f, 14f) + Vector3.forward * 2f, At(a, 11.5f, 14f) + Vector3.forward * 2f, At(b, 11.5f, 14f) + Vector3.forward * 2f, At(0f, 0f, 14f) + Vector3.forward * 2f, Vector3.back); }
            MeshKit.Child(end, "Dark", dark.Done("sink dark"), Distant(t => t.Background * 0.12f), Vector3.zero, Vector3.zero);
            // Pinnacles about it in twos and threes, no two alike, broken and leaning any way.
            Sculpt tooth = new Sculpt();
            for (int i = 0; i < 15; i++)
            {
                float a = (i / 5) * 2.05f + 0.35f + 0.17f * (i % 5) + 0.12f * Hash(i, 170), r = 49f + 17f * Hash(i, 171), len = 6f + 19f * Hash(i, 172) * Hash(i, 174);
                Stack(tooth, tooth, tooth, 300 + i, At(a, r, 3f) + Vector3.back * 3f, 2.2f + 0.16f * len, len + 5f, -99f, 2.1f);
            }
            Vector3 sun = new Vector3(-0.35f, 0.8f, -0.45f).normalized;
            Mesh teeth = tooth.Done("pinnacles");
            Modelling.Shade(end, teeth, tone, (p, n) => 0.06f + 0.62f * Mathf.Max(0f, Vector3.Dot(n, sun)) + 0.12f * Modelling.Noise(p * 0.4f, 81f));
            Veil glow = Before(end);
            glow.Glow(new Vector3(0f, 34f, 4f), new Vector3(150f, 90f, 1f), t => t.Accent * 0.16f);
            glow.Glow(new Vector3(0f, -4f, -6f), new Vector3(80f, 52f, 1f), t => t.Accent * 0.1f);
            return end;
        }
    }
}
