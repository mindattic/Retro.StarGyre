using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 48, Verdance (RSG-T270): up a gorge where everything grows, feeds and is fed on. The Green Gorge, a fast river between
    /// ledges hung with fern and creeper; past a hedge of living thorn the Feeding Ground, a flat drowned basin where pitchers as
    /// tall as towers stand among the ribs of what they caught; and the White Wood, drained trunks standing dead in pale mist round
    /// the place she broods, so that she shows dark against it.
    /// </summary>
    public sealed class Verdance : Hollow
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<Verdance>(48);

        static readonly Color Moss = new Color(0.17f, 0.27f, 0.1f), Fern = new Color(0.2f, 0.4f, 0.13f), Bark = new Color(0.26f, 0.2f, 0.14f), Bone = new Color(0.62f, 0.58f, 0.46f), Throat = new Color(0.36f, 0.13f, 0.11f);
        static Color Haze(Theme t) => Color.Lerp(t.Fog * 1.6f, Color.white, 0.05f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Green Gorge", Build = Gorge, Mark = Headfall, Up = 4f,
                Look = t =>
                {
                    t.Rock = new Color(0.31f, 0.32f, 0.26f); t.Accent = new Color(0.8f, 1f, 0.66f);
                    t.Fog = new Color(0.085f, 0.19f, 0.125f); t.Background = new Color(0.04f, 0.11f, 0.08f);
                    t.FogStart = 26f; t.FogEnd = 150f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.28f, Size = 24f, From = 190f, To = 350f, Pale = 0.14f }
            },
            new District
            {
                Name = "The Feeding Ground", From = 0.32f, Gate = Hedge, Build = FeedingGround, Mark = Glutton, Up = 0f,
                Look = t =>
                {
                    t.Rock = new Color(0.33f, 0.29f, 0.19f); t.Accent = new Color(1f, 0.74f, 0.34f);
                    t.Fog = new Color(0.215f, 0.175f, 0.075f); t.Background = new Color(0.12f, 0.1f, 0.045f);
                    t.FogStart = 22f; t.FogEnd = 142f;
                },
                Air = new Surrounds.Place { Banks = 46, Thick = 0.36f, Size = 22f, From = 185f, To = 355f, Tint = 0.12f }
            },
            new District
            {
                Name = "The White Wood", From = 0.65f, Gate = Notch, Build = WhiteWood, Mark = Brood, Up = 2f,
                Look = t =>
                {
                    t.Rock = new Color(0.58f, 0.58f, 0.51f); t.Accent = new Color(0.95f, 1f, 0.86f);
                    t.Fog = new Color(0.36f, 0.42f, 0.35f); t.Background = new Color(0.4f, 0.46f, 0.39f);
                    t.FogStart = 18f; t.FogEnd = 128f;
                },
                Air = new Surrounds.Place { Banks = 48, Thick = 0.42f, Size = 34f, Pale = 0.4f, Tint = 0.05f }
            }
        };

        // ---------------------------------------------------------------- the Green Gorge

        static readonly Vector2[] Ledge =
        {
            new Vector2(15f, -27f), new Vector2(18f, -20f), new Vector2(21f, -13f), new Vector2(19f, -9.5f), new Vector2(26f, -7.5f), new Vector2(27.5f, 1f), new Vector2(28f, 8f), new Vector2(24.5f, 11.5f),
            new Vector2(34f, 13.5f), new Vector2(35.5f, 23f), new Vector2(35f, 31f), new Vector2(31f, 35f), new Vector2(46f, 38f), new Vector2(80f, 45f)
        };
        static Vector2 Cliff(int k, float side, float u)
        {
            float x = Ledge[k].x + 2.6f * Mathf.Sin(u * 2f + side * 1.4f + k * 0.2f) + 1.3f * Mathf.Sin(u * 5f + k * 0.9f + side) + 0.5f * Mathf.Sin(u * 11f + k * 2f);
            return new Vector2(side * Mathf.Max(x, Ledge[k].y < -14f ? 0f : 16f), Ledge[k].y + 0.8f * Mathf.Sin(u * 3f + k + side));
        }

        async void Gorge()
        {
            Material[] rock = Tones(t => t.Rock, 0.45f, 0.95f, Surface.Rock, 14f, 3), moss = Felts(t => Moss, 0.7f, 1.35f, 6f, 3), leaf = Felts(t => Fern, 0.45f, 1.15f, 5f, 3);
            Material bark = Felt(t => Bark * 0.85f, 0.08f, 6f), river = Solid(t => Color.Lerp(t.Background, t.Accent, 0.1f), 0.35f), foam = Solid(t => Color.Lerp(t.Fog, Color.white, 0.55f) * 0.8f, 0.4f);
            const int rows = 40;
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Long("Cliff", rows, r => { var p = new Vector2[Ledge.Length]; for (int k = 0; k < p.Length; k++) p[k] = Cliff(k, side, r * Tunnel.TwoPi / rows); return p; },
                    new[] { rock[0], rock[1], rock[2], moss[0], moss[1], moss[2] }, e => e == 3 || e == 7 || e >= 11 ? 5 : e == 2 || e == 6 || e == 10 ? 4 : e % 4 == 1 ? 3 : (e + (side > 0f ? 1 : 0)) % 3, side);
            }
            await Slices.Breath;
            Loft("River", Period, 36, r => { float u = r * Tunnel.TwoPi / 36f; var p = new Vector2[9]; for (int k = 0; k < 9; k++) p[k] = new Vector2(-20f + 5f * k, -20.6f + 0.35f * Mathf.Sin(u * 9f + k * 1.7f) + 0.25f * Mathf.Sin(u * 14f - k)); return p; }, new[] { river }, (r, e) => 0, 1f);
            // Rocks in the river with the water piled white on them.
            for (int i = 0; i < 14; i++)
            {
                await Slices.Breath;
                Transform t = Node("River Rocks", Vector3.zero);
                float x = 24f * (Hash(i, 2) - 0.5f), big = 1.4f + 1.7f * Hash(i, 3);
                Put(t, "Rock", rock[1 + i % 2], s => { Boulder(s, new Vector3(x, -20.8f, 0f), new Vector3(big * 1.2f, big, big * 1.3f), i); Boulder(s, new Vector3(x + 3f, -21.2f, 3f), Vector3.one * big * 0.7f, i + 50); });
                Put(t, "Moss", moss[1], s => s.Lump(new Vector3(x, -20.8f + big * 0.42f, 0f), new Vector3(big * 0.86f, big * 0.7f, big * 0.95f), Quaternion.identity, 0.08f, 10, 6));
                Put(t, "Foam", foam, s => { for (int k = 0; k < 6; k++) s.Lump(new Vector3(x + (k - 2.5f) * 0.55f * big, -20.4f, -big * 1.35f + 0.12f * (k - 2.5f) * (k - 2.5f)), new Vector3(0.6f, 0.3f, 0.7f) * big * 0.7f, Quaternion.identity, 0.2f, 7, 4); });
                Set(t, i, 14);
            }
            // The ledges: fern in banks, creeper let down over the lip, and here and there a tree with its roots on the rock.
            for (int i = 0; i < 24; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, z = (i + 0.4f * Hash(i, 4)) * Span / 24f, u = Turn(Back + z);
                Transform t = Node("Growth", Vector3.zero);
                Sculpt low = new Sculpt(), high = new Sculpt(), hang = new Sculpt();
                for (int shelf = 0; shelf < 3; shelf++)
                {
                    int at = shelf == 0 ? 3 : shelf == 1 ? 7 : 11;
                    Vector2 lip = Cliff(at, side, u), back = Cliff(at + 1, side, u);
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 p = Vector2.Lerp(lip, back, 0.25f + 0.25f * k);
                        Leafage((i + k) % 2 == 0 ? low : high, new Vector3(p.x, p.y + 0.4f, 7f * (Hash(i * 9 + shelf * 3 + k, 5) - 0.5f)), new Vector3(1.5f, 1f, 1.5f), 10, 3.1f + 1.5f * Hash(i * 9 + shelf * 3 + k, 6), i * 9 + shelf * 3 + k);
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        float l = 3f + 8f * Hash(i * 18 + shelf * 6 + k, 7), zz = 8f * (Hash(i * 18 + shelf * 6 + k, 8) - 0.5f);
                        Vector3 a = new Vector3(lip.x - side * 0.3f, lip.y + 0.4f, zz), b = a + new Vector3(-side * 0.5f, -l, 0f);
                        Limb(hang, a, b, 0.16f, 0.05f, k + i, 0.25f, 4, 4);
                        for (int j = 1; j < 4; j++) Leaf(hang, Out(Vector3.Lerp(a, b, j / 4f), 1.2f), new Vector3(-side * 0.4f, -0.5f, (j % 2 * 2f - 1f) * 0.7f).normalized, 1.1f, 0.6f, 0.2f);
                    }
                }
                Part(t, "Fern", low.Done("fern"), leaf[1], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Fern", high.Done("fern"), leaf[2], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Creeper", hang.Done("creeper"), leaf[0], Vector3.zero, Vector3.zero, Vector3.one);
                if (i % 3 == 0)
                {
                    Vector2 foot = Cliff(8, side, u);
                    var trunk = new Sculpt();
                    var crown = new Sculpt();
                    Vector3 head = new Vector3(foot.x - side * 4f, foot.y + 21f, 0f);
                    Limb(trunk, new Vector3(foot.x, foot.y - 2f, 0f), head, 1.7f, 0.9f, i, 1f, 8, 10);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 1.05f + i;
                        Limb(trunk, new Vector3(foot.x, foot.y + 4f, 0f), new Vector3(foot.x + Mathf.Cos(a) * 4.4f, foot.y - 5f, Mathf.Sin(a) * 4.4f), 0.8f, 0.4f, i + k, 0.5f, 4, 6);
                        Vector3 b = head + new Vector3(Mathf.Cos(a) * 7f, 3f + 2f * Hash(k, i), Mathf.Sin(a) * 6f);
                        Limb(trunk, head - Vector3.up * 2f, b, 0.6f, 0.2f, i + k, 0.6f, 4, 6);
                        Leafage(crown, b, new Vector3(3.6f, 2f, 3.4f), 18, 3f, i * 6 + k);
                    }
                    Part(t, "Tree", trunk.Done("gorge tree"), bark, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Crown", crown.Done("gorge crown"), leaf[i / 3 % 3], Vector3.zero, Vector3.zero, Vector3.one);
                }
                Stand(t, 0f, 0f, Back + z);
            }
            // Springs out of the wall, and day coming down between the crowns.
            for (int i = 0; i < 9; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Item it = Set(Node("Spring", Vector3.zero), i, 9);
                if (i % 3 != 2) for (int k = 0; k < 2; k++) Glow(it, new Vector3(side * (20.5f + 1.2f * k), 0f, 0.6f * k), new Vector2(2.6f - k, 42f), t => Color.Lerp(t.Fog, Color.white, 0.6f), 0.28f);
                else Glow(it, new Vector3(-side * 13f, 16f, 0f), new Vector2(13f, 74f), t => t.Accent, 0.09f, new Vector3(0f, 0f, side * 24f));
            }
            Motes(7, 26, 0.18f, 0.5f, 1f, 0.45f, t => t.Accent, 20);
            Lying(18, -19f, -15.5f, 20f, new Vector2(12f, 3f), 0.32f, Haze);
        }

        /// <summary>The head of the gorge: the river coming over in one fall between two crags, and trees leaning out of the spray.</summary>
        Transform Headfall()
        {
            Transform end = Node("The Headfall", Vector3.zero);
            Material[] rock = FarTones(t => Color.Lerp(t.Rock, t.Accent, 0.25f) * 0.95f), green = FarTones(t => Color.Lerp(Fern, t.Accent, 0.3f) * 0.95f, 5);
            Material sky = Distant(t => Color.Lerp(t.Fog * 1.9f, t.Accent, 0.4f)), water = Distant(t => Color.Lerp(t.Fog * 1.6f, Color.white, 0.4f)), bright = Distant(t => Color.Lerp(t.Accent, Color.white, 0.7f) * 0.9f);
            var sun = new Vector3(0.35f, 0.8f, -0.45f);
            Relief(end, new Sculpt().Box(new Vector3(0f, 40f, 30f), new Vector3(260f, 170f, 1f)).Done("sky"), new[] { sky }, Vector3.back);
            Sculpt crag = new Sculpt(), tops = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 24; k++)
                {
                    float step = k / 24f, x = s * (15f + 5f * Hash(k, 30) + 48f * Hash(k, 31) + (s > 0 ? 4f : 0f)), top = (s > 0 ? 34f : 47f) + 14f * Hash(k, 32) - 6f * Mathf.Sin(step * 9f), wide = 7f + 5f * Hash(k, 33);
                    crag.Tube(new[] { new Vector3(x, -46f, 6f), new Vector3(x + s, -10f, 7f), new Vector3(x + 0.5f * s, top - 15f, 9f), new Vector3(x + s, top - 9f, 10f), new Vector3(x + s * 1.5f, top - 2f, 11f), new Vector3(x + s * 2.5f, top + 2f, 12f) }, new[] { wide * 1.3f, wide, wide * 0.93f, wide * 0.7f, wide * 0.42f, 0f }, 9);
                    for (int j = 0; j < 2; j++) Leafage(tops, new Vector3(x + s * (j * 4f - 1f), top - 6f - 9f * j, 3f), new Vector3(wide * 0.55f, 2.4f, 3f), 6, 5.4f, k * 2 + j + 200);
                }
            crag.Box(new Vector3(1f, -2f, 20f), new Vector3(52f, 72f, 5f));
            Relief(end, crag.Done("crags"), rock, sun, 0.1f);
            Relief(end, tops.Done("crag growth"), green, sun);
            Sculpt fall = new Sculpt(), light = new Sculpt();
            for (int k = 0; k < 30; k++)
            {
                float x = 1f + (k - 14.5f) * 0.92f, d = 1.2f * Hash(k, 34), lip = 33f + 1.6f * Mathf.Sin(k * 0.6f), foot = -27f - 3f * Hash(k, 35);
                fall.Face(new Vector3(x - 0.62f, lip, 14f - d), new Vector3(x + 0.62f, lip, 14f - d), new Vector3(x * 1.12f + 0.7f, foot, 2f - d), new Vector3(x * 1.12f - 0.7f, foot, 2f - d), Vector3.back);
                for (int j = 0; j < 3; j++) { float a = Hash(k * 3 + j, 36), b = Mathf.Min(1f, a + 0.12f + 0.2f * Hash(k * 3 + j, 37)), w = 0.16f + 0.24f * Hash(j, k); Vector3 P(float u, float o) => new Vector3(x * Mathf.Lerp(1f, 1.12f, u) + o, Mathf.Lerp(lip, foot, u), Mathf.Lerp(12f, 0f, u) - d); light.Face(P(a, -w), P(a, w), P(b, w * 0.4f), P(b, -w * 0.4f), Vector3.back); }
            }
            MeshKit.Child(end, "Fall", fall.Done("headfall"), water, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Strands", light.Done("headfall strands"), bright, Vector3.zero, Vector3.zero);
            Sculpt trees = new Sculpt(), wood = new Sculpt();
            for (int k = 0; k < 13; k++)
            {
                float s = k % 2 * 2f - 1f, x = s * (19f + 40f * Hash(k, 38)), y = -20f + 62f * Hash(k, 39);
                Vector3 a = new Vector3(x + s * 4f, y - 6f, 0f), b = new Vector3(x - s * 5f, y + 7f, -6f);
                wood.Tube(new[] { a, Vector3.Lerp(a, b, 0.5f) + Vector3.up * 2f, b }, new[] { 1.5f, 1f, 0.6f }, 7);
                for (int j = 0; j < 4; j++) Leafage(trees, b + new Vector3(6f * (Hash(j, k) - 0.5f), 3f * Hash(k, j), -2f), new Vector3(6f, 2.8f, 3f), 18, 5f, k * 4 + j);
            }
            Relief(end, wood.Done("leaning trees"), new[] { rock[0], rock[1], rock[2] }, sun);
            Relief(end, trees.Done("leaning crowns"), green, sun);
            Veil v = Before(end);
            for (int k = 0; k < 5; k++) v.Cloud(Look.CloudCard(k), true, new Vector3((k - 2f) * 15f, -25f + 3f * (k % 2), -14f), new Vector3(21f, 11f, 1f), t => Color.Lerp(t.Fog, Color.white, 0.4f) * 0.32f);
            v.Glow(new Vector3(2f, 48f, 2f), new Vector3(120f, 66f, 1f), t => t.Accent * 0.22f);
            return end;
        }

        // ---------------------------------------------------------------- the Feeding Ground

        /// <summary>Thorn grown into a hedge from wall to wall, wound on itself, round the one way through.</summary>
        async void Hedge()
        {
            Transform g = Node("Thorn Hedge", Vector3.zero);
            Material[] cane = Felts(t => Color.Lerp(Bark, Moss, 0.35f), 0.55f, 1.15f, 6f, 3);
            Material thorn = Solid(t => Bone * 0.62f, 0.08f, Surface.Rock, 4f);
            await Slices.Breath;
            Bored(g, "Hedge", Bore((a, u) => 16.5f + 1.7f * Mathf.Abs(Mathf.Sin(a * 7f + 4f * u)) + 1.5f * u, a => 95f, -9f, 11f, 58, 5f, 3, (a, r, face) => face == 0 ? 0 : 1), cane);
            var spikes = new Sculpt();
            await Slices.Breath;
            for (int tone = 0; tone < 3; tone++)
                Put(g, "Canes", cane[tone], s =>
                {
                    for (int k = tone; k < 27; k += 3)
                    {
                        // Each cane goes part of the way round, in and out among the rest, and away into the mass.
                        float from = k * Tunnel.TwoPi / 27f, sweep = 1.6f + 1.8f * Hash(k, 50), way = k % 2 * 2f - 1f, thick = 0.65f + 1f * Hash(k, 51), r0 = 16.2f + 9f * Hash(k, 52);
                        const int n = 15;
                        var p = new Vector3[n];
                        var r = new float[n];
                        for (int j = 0; j < n; j++)
                        {
                            float u = j / (n - 1f);
                            r[j] = thick * (1.5f - u);
                            p[j] = Out(Around(from + way * sweep * u, r0 + thick + 13f * Mathf.Pow(Mathf.Abs(u * 2f - 1f), 2.4f), -13f - 3f * Mathf.Sin(u * 8f + k) - 5f * Hash(k, 53)), r[j]);
                            if (j % 2 == 1 && j < n - 1) { Vector3 o = new Vector3(Mathf.Sin(j * 2.1f + k), Mathf.Cos(j * 1.7f + k), -1.1f).normalized; if (((Vector2)(p[j] + o * 2.8f)).magnitude > 14.3f) spikes.Thorn(p[j] + o * r[j] * 0.7f, o * (1.6f + r[j]), Vector3.up * 0.3f, 0.32f); }
                        }
                        s.Tube(p, r, 8);
                    }
                });
            await Slices.Breath;
            Part(g, "Thorns", spikes.Done("hedge thorns"), thorn, Vector3.zero, Vector3.zero, Vector3.one);
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>A pitcher's outline from the foot up, one unit tall: narrow, bellied, drawn in under a rolled lip.</summary>
        static readonly Vector2[] Pitcher = { new Vector2(0.05f, 0f), new Vector2(0.09f, 0.1f), new Vector2(0.17f, 0.26f), new Vector2(0.215f, 0.42f), new Vector2(0.21f, 0.58f), new Vector2(0.17f, 0.74f), new Vector2(0.155f, 0.86f), new Vector2(0.18f, 0.96f) };

        /// <summary>One pitcher: its body, the wings down its front, the ribbed lip and the hood that stands over it.</summary>
        static void Plant(Sculpt body, Sculpt lip, Sculpt hood, Vector3 foot, float tall, Quaternion q, int seed)
        {
            var line = new Vector2[Pitcher.Length];
            for (int i = 0; i < line.Length; i++) line[i] = Pitcher[i] * tall;
            body.Lathe(line, 16, foot, q);
            Vector3 At(float r, float y, float a) => foot + q * new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            for (int w = -1; w <= 1; w += 2)
                for (int i = 1; i + 1 < line.Length; i++) { float a = -Mathf.PI * 0.5f + w * 0.42f; body.Sheet(At(line[i].x, line[i].y, a), At(line[i].x + tall * 0.045f, line[i].y, a), At(line[i + 1].x + tall * 0.045f * (i % 2 == 0 ? 0.7f : 1f), line[i + 1].y, a), At(line[i + 1].x, line[i + 1].y, a)); }
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                // The lip, higher at the back, rolled out and down in ribs.
                float a = i * Tunnel.TwoPi / n;
                Vector3 c = At(tall * 0.2f, tall * (0.975f + 0.05f * Mathf.Sin(a)), a), o = q * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float next = (i + 1) * Tunnel.TwoPi / n;
                Vector3 d = At(tall * 0.2f, tall * (0.975f + 0.05f * Mathf.Sin(next)), next), p = q * new Vector3(Mathf.Cos(next), 0f, Mathf.Sin(next)), up = q * Vector3.up;
                Vector3 Roll(Vector3 at, Vector3 way, int j) => at + (way * (j == 0 ? -0.03f : j == 1 ? 0f : j == 2 ? 0.036f : 0.03f) + up * (j == 0 ? -0.05f : j == 1 ? 0.012f : j == 2 ? -0.012f : -0.05f)) * tall;
                for (int j = 0; j < 3; j++) lip.Face(Roll(c, o, j), Roll(d, p, j), Roll(d, p, j + 1), Roll(c, o, j + 1), j == 0 ? up - o : j == 1 ? up : o);
                lip.Tube(new[] { Roll(c, o, 0), Roll(c, o, 1), Roll(c, o, 2), Roll(c, o, 3) }, new[] { tall * 0.005f, tall * 0.009f, tall * 0.008f, tall * 0.004f }, 4);
            }
            const int across = 6, along = 5;
            Vector3 On(int i, int j) { float x = i / (float)across * 2f - 1f, u = j / (float)along; return foot + q * (new Vector3(x * 0.2f * Mathf.Sin(Mathf.Lerp(0.5f, 3f, u)) * 1.15f, 1.03f + 0.21f * Mathf.Sin(u * 1.9f) - 0.05f * x * x + 0.012f * Mathf.Sin(seed + i), 0.21f - 0.47f * u) * tall); }
            for (int i = 0; i < across; i++) for (int j = 0; j < along; j++) hood.Sheet(On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1));
        }

        async void FeedingGround()
        {
            Material[] mud = Tones(t => t.Rock, 0.4f, 0.8f, Surface.Sand, 11f, 3), skin = Felts(t => Color.Lerp(new Color(0.42f, 0.46f, 0.16f), Throat, 0.3f), 0.55f, 0.95f, 6f, 3);
            Material water = Solid(t => Color.Lerp(t.Background, t.Accent, 0.16f), 0.45f), lipSkin = Felt(t => Throat * 0.85f, 0.18f, 3f), hoodSkin = Felt(t => Color.Lerp(Throat, Fern, 0.45f) * 0.7f, 0.1f, 5f), bone = Solid(t => Bone * 0.75f, 0.1f, Surface.Rock, 7f), moss = Felt(t => Moss * 0.95f, 0.1f, 6f), hull = Solid(t => new Color(0.22f, 0.2f, 0.17f), 0.08f, Surface.Plate, 6f), pad = Felt(t => Fern * 0.6f, 0.1f, 6f);
            // Flat to the haze on every side: bars of mud, and water the colour of tea between them.
            Ground("Mud", 96f, 39, 36, (x, u) => -20.2f + 1.5f * Mathf.Sin(x * 0.16f + 1.7f * Mathf.Sin(u) + 0.6f) + 0.8f * Mathf.Sin(x * 0.37f - u * 2f) + 0.0007f * x * x, mud[1]);
            await Slices.Breath;
            Loft("Water", Period, 18, r => new[] { new Vector2(-96f, -19.9f), new Vector2(-32f, -19.9f), new Vector2(32f, -19.9f), new Vector2(96f, -19.9f) }, new[] { water }, (r, e) => 0, 1f);
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                // Pitchers in stands, a tower and its young, every mouth turned to the way.
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Pitchers", Vector3.zero);
                Sculpt body = new Sculpt(), lip = new Sculpt(), hood = new Sculpt(), leaves = new Sculpt();
                var lights = new List<Vector3>();
                for (int k = 0; k < 4; k++)
                {
                    float tall = (k == 0 ? 23f + 15f * Hash(i, 60) : 6f + 8f * Hash(i * 4 + k, 61)), x = side * (15.5f + tall * 0.34f + (k == 0 ? 15f * Hash(i, 62) : 11f * Hash(i * 4 + k, 63))), z = k == 0 ? 0f : 13f * (Hash(i * 4 + k, 64) - 0.5f);
                    // Leaning away from the lane, so none of it comes over.
                    Quaternion q = Quaternion.Euler(4f * (Hash(i * 4 + k, 65) - 0.5f), side * 24f, -side * (2f + 5f * Hash(i * 4 + k, 66)));
                    var foot = new Vector3(x, -21f, z);
                    Plant(body, lip, hood, foot, tall, q, i * 4 + k);
                    lights.Add(foot + q * new Vector3(0f, tall * 1.02f, -tall * 0.1f));
                    for (int j = 0; j < 5; j++) { float a = j * 1.257f + i; Leaf(leaves, foot + Vector3.up * 0.8f, new Vector3(Mathf.Cos(a), 0.8f, Mathf.Sin(a)).normalized, Mathf.Min(6f, tall * 0.36f), 1.5f, 3f); }
                }
                Part(t, "Pitchers", body.Done("pitchers"), skin[i % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Lips", lip.Done("pitcher lips"), lipSkin, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Hoods", hood.Done("pitcher hoods"), hoodSkin, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Leaves", leaves.Done("pitcher leaves"), pad, Vector3.zero, Vector3.zero, Vector3.one);
                Glows(Set(t, i, 18, 0.5f * Hash(i, 67)), lights, 7f, x => x.Accent, 0.15f);
            }
            // Ribs of the great beasts that came to drink, standing over the way with moss on them.
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                Transform t = Node("Ribs", Vector3.zero);
                Sculpt rib = new Sculpt(), grown = new Sculpt();
                for (int k = 0; k < 7; k++)
                {
                    float z = 4.6f * (k - 3), size = 1f - 0.035f * (k - 3) * (k - 3), lean = 2.4f * Hash(i, k + 70);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (Hash(i * 14 + k * 2 + (s > 0 ? 1 : 0), 71) < 0.2f) continue;
                        const int n = 9;
                        var p = new Vector3[n];
                        var r = new float[n];
                        float broken = Hash(i * 14 + k * 2, 72) < 0.35f ? 0.6f : 1f;
                        for (int j = 0; j < n; j++) { float u = j / (n - 1f) * broken, a = Mathf.Lerp(-1.0f, 1.32f, u); r[j] = (1.05f - 0.55f * u) * size * (j == n - 1 && broken < 1f ? 0.5f : 1f); p[j] = Out(new Vector3(s * Mathf.Cos(a) * 25f * size, Mathf.Sin(a) * 25f * size + (u > 0.9f ? 1f : 0f), z + lean * u), r[j]); }
                        rib.Tube(p, r, 9);
                        for (int j = 1; j < 5; j++) grown.Lump(p[j] + new Vector3(0f, r[j] * 0.45f, 0f), new Vector3(r[j] * 0.95f, r[j] * 0.8f, r[j] * 1.1f), Quaternion.identity, 0.12f, 8, 5);
                    }
                    rib.Lump(new Vector3(0f, 27.5f * size, z), new Vector3(1.9f, 1.7f, 2f) * size, Quaternion.identity, 0.12f, 9, 6).Thorn(new Vector3(0f, 28.5f * size, z), new Vector3(0f, 5f * size, 0f), new Vector3(0f, 0f, 1.4f), 0.8f);
                }
                Part(t, "Bone", rib.Done("great ribs"), bone, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Moss", grown.Done("rib moss"), moss, Vector3.zero, Vector3.zero, Vector3.one);
                Set(t, i, 6);
            }
            // Hulls that came down in it, sunk to the shoulder and going green.
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Sunk Hull", Vector3.zero);
                Kitbash.Of(i % 2 == 0 ? "VoidWhale_Main_Side" : "GalacticLeopard_Main_Hold").Fit(17f).Coat(hull).Put(t, new Vector3(side * 34f, -18.5f, 0f), new Vector3(14f, 40f + 70f * i, side * 22f));
                Put(t, "Overgrown", moss, s => { for (int k = 0; k < 9; k++) { float a = k * 0.7f, big = 1.6f + 1.7f * Hash(i * 9 + k, 73); Limb(s, new Vector3(side * (28f + 12f * Hash(i * 9 + k, 74)), -21f, 7f * Mathf.Cos(a)), new Vector3(side * 34f, -12f, 2f * Mathf.Sin(a)), 0.7f, 0.25f, i * 9 + k, 1.6f, 6, 6); s.Lump(new Vector3(side * (27.5f + 13f * Hash(i * 9 + k, 75)), -20f, 8f * Mathf.Sin(a)), new Vector3(big, big * 0.45f, big), Quaternion.identity, 0.15f, 9, 5); } });
                Set(t, i, 4, 0.75f);
            }
            Motes(8, 34, 0.15f, 0.9f, 1f, 0.6f, t => t.Accent, 80);
            Lying(26, -18.6f, -14.5f, 58f, new Vector2(17f, 3.4f), 0.36f, Haze);
        }

        /// <summary>The Glutton: the pitcher the others are children of, a ship hanging by the stern out of its mouth.</summary>
        Transform Glutton()
        {
            Transform end = Node("The Glutton", Vector3.zero);
            Material[] skin = FarTones(t => Color.Lerp(new Color(0.55f, 0.5f, 0.2f), t.Accent, 0.35f) * 0.95f, 7, 0.8f), red = FarTones(t => Color.Lerp(Throat, t.Accent, 0.4f) * 1.05f, 5, 0.7f), steel = FarTones(t => Color.Lerp(new Color(0.5f, 0.55f, 0.58f), t.Accent, 0.3f) * 1.05f, 6, 0.5f);
            var sun = new Vector3(-0.65f, 0.6f, -0.45f);
            Sculpt body = new Sculpt(), lip = new Sculpt(), hood = new Sculpt();
            var root = new Vector3(2f, -37f, 6f);
            const float great = 60f;
            Quaternion stand = Quaternion.Euler(-7f, 9f, 3f);
            Plant(body, lip, hood, root, great, stand, 90);
            Relief(end, body.Done("glutton"), skin, sun);
            Relief(end, hood.Done("glutton hood"), red, sun, 0.12f);
            Relief(end, lip.Done("glutton lip"), red, sun, -0.12f);
            // Its veins, forking up the belly.
            var veins = new Sculpt();
            for (int k = 0; k < 7; k++)
            {
                var p = new Vector3[Pitcher.Length - 1];
                var r = new float[p.Length];
                for (int j = 0; j < p.Length; j++) { float a = -Mathf.PI * (0.1f + 0.133f * k) + 0.09f * Mathf.Sin(j * 1.3f + k * 2f); Vector2 o = Pitcher[j + 1] * great; p[j] = root + stand * new Vector3(Mathf.Cos(a) * o.x, o.y, Mathf.Sin(a) * o.x); r[j] = 0.62f - 0.06f * j; }
                veins.Tube(p, r, 5);
            }
            Relief(end, veins.Done("glutton veins"), new[] { red[1], red[2], red[3] }, sun);
            var ship = new Sculpt();
            var at = new Vector3(-6f, 27f, -9f);
            Quaternion q = Quaternion.Euler(0f, 24f, 52f);
            Vector3 S(float x, float y, float z) => at + q * new Vector3(x, y, z);
            ship.Tube(new[] { S(0f, -9f, 0f), S(0f, -2f, 0f), S(0f, 9f, 0f), S(0f, 13f, 0f) }, new[] { 2.4f, 3.6f, 3.3f, 2.2f }, 9);
            for (int k = -1; k <= 1; k += 2) ship.Box(S(k * 5f, 7f, 0f), new Vector3(7f, 5f, 0.8f), q).Lathe(new[] { new Vector2(0.9f, 0f), new Vector2(1.7f, 3.4f) }, 10, S(k * 1.8f, 12.6f, 0f), q);
            for (int k = 0; k < 4; k++) ship.Hoop(S(0f, -1f + 3f * k, 0f), q * Vector3.right, q * Vector3.forward, 3.75f, 0.28f, 16, 4);
            Relief(end, ship.Done("caught ship"), steel, sun);
            var low = new Sculpt();
            for (int k = 0; k < 17; k++) { float x = (k - 8) * 9f + 5f * (Hash(k, 91) - 0.5f), h = 12f + 20f * Hash(k, 92); if (Mathf.Abs(x) < 15f) h *= 0.45f; var b = new Sculpt(); Plant(low, low, low, new Vector3(x, -40f, -6f - 5f * Hash(k, 93)), h, Quaternion.Euler(0f, 60f * Hash(k, 94), 8f * (Hash(k, 95) - 0.5f)), k); }
            Relief(end, low.Done("glutton young"), new[] { skin[0], skin[1], skin[2] }, sun);
            Veil v = Before(end);
            v.Glow(new Vector3(0f, 30f, -14f), new Vector3(66f, 40f, 1f), t => t.Accent * 0.26f);
            v.Glow(new Vector3(-54f, 22f, 14f), new Vector3(150f, 110f, 1f), t => t.Accent * 0.2f);
            for (int k = 0; k < 6; k++) v.Cloud(Look.CloudCard(k), true, new Vector3((k - 2.5f) * 24f, -30f + 3f * (k % 2), -18f), new Vector3(26f, 8f, 1f), t => Color.Lerp(t.Fog, t.Accent, 0.3f) * 0.3f);
            return end;
        }

        // ---------------------------------------------------------------- the White Wood

        /// <summary>A bar of pale rock across the basin with the way worn through it, dead roots pouring down over its face.</summary>
        async void Notch()
        {
            Transform g = Node("Pale Notch", Vector3.zero);
            Material[] rock = Tones(t => t.Rock, 0.5f, 0.95f, Surface.Rock, 14f);
            Material dead = Felt(t => t.Rock * 0.66f, 0.1f, 5f), shade = Felt(t => t.Rock * 0.45f, 0.1f, 5f);
            await Slices.Breath;
            Bored(g, "Rock", Bore((a, u) => 15f + (Mathf.Sin(a) > 0f ? 7f * Mathf.Sin(a) * Mathf.Sin(a) : 0f) + 1.6f * Mathf.Abs(Mathf.Sin(a * 3f + 2f * u)) + 2.5f * u, a => 95f, -12f, 13f, 52, 4.5f, 4, (a, r, face) => face == 0 ? 2 : 1), rock);
            await Slices.Breath;
            for (int tone = 0; tone < 2; tone++)
                Put(g, "Dead Roots", tone == 0 ? dead : shade, s =>
                {
                    for (int k = tone; k < 30; k += 2)
                    {
                        float x = -40f + 80f * (k + 0.6f * Hash(k, 100)) / 30f, foot = Mathf.Abs(x) < 21f ? Mathf.Sqrt(Mathf.Max(0f, 23.5f * 23.5f - x * x)) + 1f : -26f, thick = 0.5f + 1.1f * Hash(k, 101);
                        Limb(s, new Vector3(x * 1.1f, 62f, -13f), new Vector3(x + 4f * (Hash(k, 102) - 0.5f), foot, -17.5f - 1.5f * Hash(k, 103)), thick * 1.8f, 0.05f, k, 1.8f, 12, 7);
                    }
                });
            await Slices.Breath;
            Portal(g);
        }

        async void WhiteWood()
        {
            Material[] dead = Felts(t => t.Rock, 0.42f, 0.74f, 6f), ash = Tones(t => Color.Lerp(t.Rock, Moss, 0.2f), 0.55f, 0.85f, Surface.Sand, 12f, 3);
            Material cord = Felt(t => Color.Lerp(Bark, t.Rock, 0.3f) * 0.75f, 0.08f, 5f), shell = Felt(t => Color.Lerp(Bone, Throat, 0.12f) * 0.7f, 0.12f, 3f);
            Ground("Ash", 90f, 33, 36, (x, u) => -20.5f + 1.7f * Mathf.Sin(x * 0.13f + u) + 0.9f * Mathf.Sin(x * 0.31f - u * 3f) - 0.0009f * x * x, ash[1]);
            // Trunks drained white, bare to the top, snapped or leaning together; no two rows alike.
            for (int i = 0; i < 26; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, deep = i % 4 < 2 ? 0f : 1f, big = 1.5f + 1.6f * Hash(i, 110), x = side * (17f + big * 2f + deep * 15f + 11f * Hash(i, 111)), high = i % 5 == 3 ? 3f + 10f * Hash(i, 112) : 52f, lean = side * (1f + 9f * Hash(i, 113)) - (i % 7 == 5 ? side * 8f : 0f);
                Transform t = Node("Dead Trunk", Vector3.zero);
                var s = new Sculpt();
                Vector3 foot = new Vector3(x, -23f, 0f), head = new Vector3(x + lean, high, 5f * (Hash(i, 114) - 0.5f));
                Limb(s, foot, head, big * 1.25f, big * (high > 40f ? 0.6f : 0.85f), i, 1.3f, 12, 12);
                for (int k = 0; k < 6; k++) { float a = k * 1.047f + i; Limb(s, foot + Vector3.up * 7f, new Vector3(x + Mathf.Cos(a) * big * 3.6f, -22.5f, Mathf.Sin(a) * big * 3.6f), big * 0.6f, big * 0.24f, i * 6 + k, 0.5f, 5, 7); }
                if (high < 40f)
                {
                    // Broken off: splinters standing, and the rest of it lying behind.
                    for (int k = 0; k < 7; k++) { float a = k * 0.9f; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * big * 0.62f; s.Tube(new[] { head + o - Vector3.up, head + o * 1.05f + Vector3.up * (1.5f + 3f * Hash(k, i)) }, new[] { big * 0.3f, 0f }, 5); }
                    Limb(s, new Vector3(x + side * 3f, -19f, 4f), new Vector3(x + side * 24f, -19.5f, 12f), big * 0.9f, big * 0.5f, i + 3, 0.8f, 7, 10);
                }
                else for (int k = 0; k < 7; k++)
                    {
                        // Limbs, mostly outward, forked and bare.
                        float u = 0.32f + 0.09f * k, a = (side > 0f ? 0f : Mathf.PI) + 2.6f * (Hash(i * 7 + k, 115) - 0.5f), l = 7f + 8f * Hash(i * 7 + k, 116);
                        Vector3 from = Vector3.Lerp(foot, head, u), to = from + new Vector3(Mathf.Cos(a) * l, l * 0.45f, Mathf.Sin(a) * l);
                        Limb(s, from, to, big * 0.34f, 0.12f, i * 7 + k, 0.9f, 5, 6);
                        Vector3 fork = Vector3.Lerp(from, to, 0.55f);
                        Limb(s, fork, fork + new Vector3(Mathf.Cos(a + 0.9f), 0.7f, Mathf.Sin(a + 0.9f)) * l * 0.5f, big * 0.15f, 0.05f, i * 7 + k + 1, 0.4f, 4, 5);
                    }
                Part(t, "Dead Wood", s.Done("dead trunk"), dead[1 + i % 3], Vector3.zero, Vector3.zero, Vector3.one);
                Set(t, i, 26, 0.6f * Hash(i, 117));
            }
            // What drained them: cords as thick as a man, slung from trunk to trunk and all going the one way.
            for (int i = 0; i < 11; i++)
            {
                await Slices.Breath;
                Transform t = Node("Cords", Vector3.zero);
                Put(t, "Cords", cord, s =>
                {
                    for (int e = -1; e <= 1; e += 2)
                        for (int k = 0; k < 3; k++)
                        {
                            // The same place at either end of every length, so that they run on into one another.
                            var tie = new Vector3(e * (20f + 4f * Hash(k, 121 + e)), -9f + 12f * k + 5f * Hash(k, 120 + e), 0f);
                            Limb(s, tie - Vector3.forward * 10.2f, tie + Vector3.forward * 10.2f, 0.5f, 0.5f, i * 4 + k, 0.5f, 10, 7, Vector3.down * (1.5f + 3f * Hash(i * 6 + k, 124 + e)));
                        }
                    if (i % 2 == 0) Limb(s, new Vector3(-42f, 27f, 0f), new Vector3(42f, 30f, 5f), 0.9f, 0.7f, i, 1.2f, 14, 8, Vector3.down * 6f);
                });
                Set(t, i, 11, 0.3f);
            }
            // Shed shells, split down the back, in heaps at the foot of the trees: her earlier broods.
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Shed Shells", Vector3.zero);
                Put(t, "Shells", shell, s =>
                {
                    for (int k = 0; k < 5; k++)
                    {
                        float big = 1.1f + 1.6f * Hash(i * 5 + k, 130);
                        Vector3 c = Out(new Vector3(side * (12f + 13f * Hash(i * 5 + k, 131)), -19.4f + big * 0.4f, 10f * (Hash(i * 5 + k, 132) - 0.5f)), big * 1.6f);
                        Quaternion q = Quaternion.Euler(30f * (Hash(k, i) - 0.5f), 360f * Hash(i * 5 + k, 133), 60f * (Hash(i * 5 + k, 134) - 0.5f));
                        const int around = 11, down = 6;
                        // Open down one side, in overlapping bands.
                        Vector3 On(int a, int d) { float w = Mathf.Lerp(0.5f, 5.8f, a / (float)around), v = d / (float)down, r = Mathf.Sin(Mathf.Lerp(0.35f, 2.9f, v)) * (d % 2 == 0 ? 1f : 0.93f); return c + q * (new Vector3(Mathf.Sin(w) * r, Mathf.Cos(w) * r * 0.8f, (v - 0.5f) * 2.9f) * big); }
                        for (int a = 0; a < around; a++) for (int d = 0; d < down; d++) s.Sheet(On(a, d), On(a + 1, d), On(a + 1, d + 1), On(a, d + 1));
                    }
                });
                Set(t, i, 12, 0.8f);
            }
            Motes(8, 30, 0.24f, -0.8f, 1f, 0.3f, t => t.Accent, 140);
            Lying(30, -18.5f, -13f, 60f, new Vector2(20f, 5f), 0.42f, t => Color.Lerp(t.Fog, Color.white, 0.22f));
        }

        /// <summary>The brood ground: a ring of the greatest trees, dead, bowed in over it, with a white sun behind the mist.</summary>
        Transform Brood()
        {
            Transform end = Node("The Brood Ground", Vector3.zero);
            // Paler the farther off: everything here goes to white, and nothing in it is darker than she is.
            Material Row(float k) => Distant(t => Color.Lerp(t.Fog * 1.12f, t.Rock * 0.52f, k));
            Material[] near = { Row(0.72f), Row(0.52f), Row(0.36f) }, mid = { Row(0.4f), Row(0.28f), Row(0.18f) };
            Material far = Row(0.12f), sky = Distant(t => t.Fog * 1.16f), day = Distant(t => Color.Lerp(t.Fog * 1.4f, Color.white, 0.32f));
            var sun = new Vector3(0.2f, 0.8f, -0.5f);
            Relief(end, new Sculpt().Box(new Vector3(0f, 30f, 34f), new Vector3(270f, 190f, 1f)).Done("mist"), new[] { sky }, Vector3.back);
            var disc = new MeshKit();
            Modelled.Ring(disc, new Vector3(6f, 25f, 31f), 0f, 15f, 0, 40, 40);
            MeshKit.Child(end, "Sun", disc.Build("white sun"), day, Vector3.zero, Vector3.zero);
            Sculpt[] row = { new Sculpt(), new Sculpt(), new Sculpt() };
            for (int k = 0; k < 34; k++)
            {
                int r = k % 3;
                float s = k / 3 % 2 * 2f - 1f, x = s * ((r == 0 ? 33f : r == 1 ? 22f : 8f) + 7.5f * (k / 6) + 4f * Hash(k, 150)), z = r == 0 ? -4f : r == 1 ? 10f : 22f, big = (r == 0 ? 3.6f : r == 1 ? 2.6f : 1.6f) * (0.8f + 0.5f * Hash(k, 151)), bow = (r == 0 ? 17f : 9f) * Hash(k, 152);
                var p = new[] { new Vector3(x, -46f, z), new Vector3(x + s * 2f, -18f, z), new Vector3(x + s, 12f, z), new Vector3(x - s * bow * 0.4f, 38f, z), new Vector3(x - s * bow, 60f, z), new Vector3(x - s * bow * 1.7f, 78f, z) };
                row[r].Tube(p, new[] { big * 1.9f, big * 1.05f, big * 0.9f, big * 0.7f, big * 0.45f, big * 0.2f }, 8);
                for (int j = 0; j < 5; j++)
                {
                    Vector3 a = Vector3.Lerp(p[2 + j / 2], p[3 + j / 2], 0.5f * (j % 2)), b = a + new Vector3((j % 2 == 0 ? -s : s) * (9f + 9f * Hash(k * 5 + j, 153)), 7f + 7f * Hash(k * 5 + j, 154), 0f), m = Vector3.Lerp(a, b, 0.5f) + Vector3.down * 1.6f;
                    row[r].Tube(new[] { a, m, b }, new[] { big * 0.36f, big * 0.2f, 0f }, 5).Tube(new[] { m, m + new Vector3((b.x - a.x) * 0.3f, 7f, 0f) }, new[] { big * 0.15f, 0f }, 4);
                }
            }
            Relief(end, row[2].Done("far wood"), new[] { far }, sun);
            Relief(end, row[1].Done("middle wood"), mid, sun);
            Relief(end, row[0].Done("near wood"), near, sun);
            // Her nest, woven of the same trees, low across the foot of it.
            var nest = new Sculpt();
            for (int k = 0; k < 44; k++)
            {
                float x = (k - 21.5f) * 2.7f, y = -31f + 0.006f * x * x + 5f * Hash(k, 155), l = 11f + 9f * Hash(k, 156), a = 0.7f * (Hash(k, 157) - 0.5f);
                nest.Tube(new[] { new Vector3(x - Mathf.Cos(a) * l, y - Mathf.Sin(a) * l, -7f - 3f * Hash(k, 158)), new Vector3(x, y + 1.3f, -9f), new Vector3(x + Mathf.Cos(a) * l, y + Mathf.Sin(a) * l + 2.4f, -7f) }, new[] { 0.3f, 0.95f, 0f }, 6);
            }
            Relief(end, nest.Done("nest"), near, sun, -0.1f);
            Veil v = Before(end);
            for (int k = 0; k < 7; k++) v.Cloud(Look.CloudCard(k), true, new Vector3((k - 3f) * 24f, -24f + 6f * (k % 2), -14f), new Vector3(30f, 11f, 1f), t => t.Fog * 0.34f);
            v.Glow(new Vector3(6f, 25f, -12f), new Vector3(96f, 84f, 1f), t => t.Accent * 0.12f);
            return end;
        }
    }
}
