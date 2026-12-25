using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 93, Prism Halls (RSG-T280): light bent back on itself so often that it has built rooms. The Rooms Within, glasses set
    /// facing each other so that each is a passage of frames going away for ever, the Kestrel in every one of them but one, where
    /// the ship is white. Through a broken glass to the Splitting Hall, great prisms standing over nothing with white light going in and its
    /// colours coming out. And in between folding leaves to the Kaleidoscope, smoked glass folded like paper round a dark that
    /// turns; dark and plum, for the Hexarch is all mirrors.
    /// </summary>
    public sealed class MirrorRooms : LandPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<MirrorRooms>(93);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Rooms Within", Build = Rooms, Mark = Regress, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.44f, 0.46f, 0.56f); t.Accent = new Color(0.86f, 0.9f, 1f);
                    t.Fog = new Color(0.07f, 0.07f, 0.115f); t.Background = new Color(0.02f, 0.02f, 0.04f);
                    t.FogStart = 30f; t.FogEnd = 158f;
                },
                Air = new Surrounds.Place()
            },
            new District
            {
                Name = "The Splitting Hall", From = 0.3f, Gate = BrokenGlass, Build = Prisms, Mark = Splitter,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.5f, 0.58f); t.Accent = new Color(0.8f, 0.96f, 1f);
                    t.Fog = new Color(0.03f, 0.065f, 0.095f); t.Background = new Color(0.008f, 0.02f, 0.034f);
                    t.FogStart = 32f; t.FogEnd = 164f;
                },
                Air = new Surrounds.Place { Banks = 20, Thick = 0.22f, Size = 34f }
            },
            new District
            {
                Name = "The Kaleidoscope", From = 0.62f, Gate = Leaves, Build = Folds, Mark = Eye, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.36f, 0.25f, 0.42f); t.Accent = new Color(0.86f, 0.55f, 0.85f);
                    t.Fog = new Color(0.055f, 0.03f, 0.075f); t.Background = new Color(0.015f, 0.008f, 0.024f);
                    t.FogStart = 28f; t.FogEnd = 156f;
                },
                Air = new Surrounds.Place()
            }
        };

        /// <summary>The colours of white light, red to violet, none of them pure.</summary>
        static readonly Color[] Bands =
        {
            new Color(0.95f, 0.27f, 0.24f), new Color(1f, 0.56f, 0.24f), new Color(0.98f, 0.86f, 0.38f), new Color(0.38f, 0.88f, 0.5f), new Color(0.28f, 0.66f, 1f), new Color(0.5f, 0.34f, 0.96f)
        };

        Material Polished(Func<Theme, Color> mix, float glow = 0.1f) { Material m = Solid(mix, glow); m.SetFloat("_Smoothness", 0.85f); return m; }

        readonly List<(Transform T, Vector3 Still, float Side, float Late)> seen = new List<(Transform, Vector3, float, float)>();
        readonly List<(Transform T, Quaternion Still, float Late)> hung = new List<(Transform, Quaternion, float)>();
        readonly List<(Transform T, float Rate)> turning = new List<(Transform, float)>();
        MeshRenderer[] split;
        District splitting;

        protected override void Stir(float dt)
        {
            // The one in the glass keeps level with you, a little late.
            foreach (var s in seen) s.T.localPosition = s.Still + new Vector3(0f, 1.1f * Mathf.Sin(Clock * 0.8f - s.Late * 0.4f), s.Side * 1.6f * Mathf.Sin(Clock * 0.5f - s.Late * 0.4f));
            foreach (var h in hung) h.T.localRotation = Quaternion.Euler(0f, 7f * Mathf.Sin(Clock * 0.17f + h.Late * 2f), 0f) * h.Still;
            foreach (var w in turning) w.T.localRotation = Quaternion.Euler(0f, 0f, Clock * w.Rate);
            if (split == null) return;
            float up = Sight(splitting);
            for (int i = 0; i < split.Length; i++)
            {
                Color c = Color.white * ((i == 0 ? 0.5f : 0.42f) + 0.05f * Mathf.Sin(Clock * 0.7f + i));
                c.a = up;
                Look.Fade(split[i], c, Color.black, 0.999f);
            }
        }

        // ---------------------------------------------------------------- the Rooms Within

        /// <summary>A four-sided frame lying on a side wall, x out from the rail: its middle, its height and length, how thick.</summary>
        static void Border(Sculpt s, float x, float y, float high, float wide, float thick, float deep)
        {
            for (int e = -1; e <= 1; e += 2)
            {
                s.Box(new Vector3(x, y + e * high * 0.5f, 0f), new Vector3(deep, thick, wide + thick));
                s.Box(new Vector3(x, y, e * wide * 0.5f), new Vector3(deep, high - thick, thick));
            }
        }

        /// <summary>The Kestrel as a far glass shows her, from the side: nose to +z, 6 long.</summary>
        static Mesh Likeness()
        {
            var s = new Sculpt();
            s.Tube(new[] { new Vector3(0f, 0f, 3.2f), new Vector3(0f, 0.05f, 1.6f), new Vector3(0f, 0.12f, -0.6f), new Vector3(0f, 0.08f, -2.2f) }, new[] { 0f, 0.34f, 0.52f, 0.36f }, 8, 0.8f);
            s.Lump(new Vector3(0f, 0.46f, 0.5f), new Vector3(0.26f, 0.26f, 0.8f), Quaternion.identity, 0f, 10, 6);
            for (int e = -1; e <= 1; e += 2)
            {
                s.Sheet(new Vector3(e * 0.4f, 0f, 0.7f), new Vector3(e * 2.5f, -0.4f, -1.5f), new Vector3(e * 2.5f, -0.4f, -2.2f), new Vector3(e * 0.4f, 0f, -1.7f));
                s.Sheet(new Vector3(e * 0.3f, 0.3f, -1f), new Vector3(e * 0.7f, 1.5f, -2.2f), new Vector3(e * 0.7f, 1.5f, -2.6f), new Vector3(e * 0.3f, 0.3f, -2.1f));
                s.Tube(new[] { new Vector3(e * 0.55f, 0f, -0.8f), new Vector3(e * 0.55f, 0f, -2.5f) }, new[] { 0.3f, 0.24f }, 8);
            }
            return s.Done("likeness");
        }

        void Rooms()
        {
            const float bay = Span / 10f, wide = 15.5f, high = 25f, mid = -1f;
            Material wall = Polished(t => t.Rock * 0.17f), silver = Polished(t => t.Rock * 0.7f, 0.12f), smoke = Polished(t => t.Rock * 0.3f), floor = Polished(t => Color.Lerp(t.Background, t.Rock, 0.12f), 0.2f);
            // Each frame farther in has lost a little more of its light, and gone greener with it, as silvered glass does.
            var deeper = new Material[4];
            for (int i = 0; i < 4; i++) { float k = Mathf.Pow(0.6f, i); deeper[i] = Shine(t => Color.Lerp(t.Fog * 0.8f, Color.Lerp(t.Accent, new Color(0.45f, 0.85f, 0.8f), 0.25f - 0.2f * k), 0.72f * k)); }
            Material inside = Shine(t => t.Background * 0.7f), she = Shine(t => Color.Lerp(t.Fog, new Color(0.42f, 0.56f, 0.78f), 0.7f)), white = Shine(t => new Color(1.15f, 1.12f, 1.05f));
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Sweep("Glass Floor", Half, 10, z => new[] { new Vector2(0f, -19f), new Vector2(side * 21f, -19f) }, new[] { floor }, (r, e) => 0, side, false);
                // Roof in long folds of smoked glass.
                Sweep("Roof", Half, 10, z => new[] { new Vector2(side * 21f, 16f), new Vector2(side * 16.5f, 21f), new Vector2(side * 12f, 19.6f), new Vector2(side * 7f, 24f), new Vector2(side * 3f, 21.6f), new Vector2(0f, 24.6f) }, new[] { wall, smoke }, (r, e) => e % 2, side, false);
            }
            // One passage of frames, sinking back and drawing in.
            Sculpt[] p = Sculpts(6);
            Border(p[0], 19.6f, mid, high + 1.6f, wide + 1.6f, 1.7f, 1.4f);
            for (int k = 0; k < 8; k++)
            {
                float shrink = Mathf.Pow(0.9f, k), x = 20f + 3.1f * k, turn = 0.35f * k;
                Border(p[1 + Mathf.Min(3, k / 2)], x, mid + turn, high * shrink, wide * shrink, 0.34f, 0.3f);
                if (k > 0) for (int e = -1; e <= 1; e += 2) for (int d = -1; d <= 1; d += 2)
                {
                    float was = Mathf.Pow(0.9f, k - 1);
                    p[1 + Mathf.Min(3, k / 2 + 1)].Beam(new Vector3(x - 3.1f, mid + turn - 0.35f + e * high * 0.5f * was, d * wide * 0.5f * was), new Vector3(x, mid + turn + e * high * 0.5f * shrink, d * wide * 0.5f * shrink), 0.12f);
                }
            }
            p[5].Face(new Vector3(45f, -24f, -14f), new Vector3(45f, 24f, -14f), new Vector3(45f, 24f, 14f), new Vector3(45f, -24f, 14f), Vector3.left);
            Mesh[] passage = Cast("Passage", false, p);
            // Between the glasses a pier of cut mirror, its faces each at their own slant.
            Sculpt[] cut = Sculpts(3);
            const int rows = 7;
            Vector3 At(int i, int j) => new Vector3(20.6f - (i == 1 ? 1.9f + 0.7f * Hash(j, 700) : 0f), Mathf.Lerp(-19f, 17f, (j + (i == 1 ? 0.5f * (Hash(j, 701) - 0.5f) : 0f)) / rows), bay * 0.5f + (i - 1) * 2.7f + (i == 1 ? 1.5f * (Hash(j, 702) - 0.5f) : 0f));
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < 2; i++)
                {
                    Vector3 a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), d = At(i, j + 1);
                    var away = new Vector3(-1f, 0f, i == 0 ? -0.6f : 0.6f);
                    cut[(j * 2 + i) % 3].Face(a, b, c, (a + c) * 0.5f, away);
                    cut[(j * 2 + i + 1) % 3].Face(a, c, d, (a + d) * 0.5f, away);
                }
            // The wall over and under the glasses.
            cut[2].Box(new Vector3(21f, -17f, 0f), new Vector3(1.4f, 4.4f, bay)).Box(new Vector3(21f, 15f, 0f), new Vector3(1.4f, 4f, bay));
            Mesh[] pier = Cast("Cut Pier", false, cut);
            Mesh ship = Likeness();
            for (int i = 0; i < 20; i++)
            {
                float side = i % 2 * 2f - 1f, z = (i / 2 + 0.5f) * bay;
                Item it = Set("Passage", passage, new[] { silver, deeper[0], deeper[1], deeper[2], deeper[3], inside }, z, 0f, side < 0f);
                Set("Cut Pier", pier, new[] { silver, smoke, wall }, z, 0f, side < 0f);
                if (i % 3 == 1) continue;
                for (int k = 0; k < 2; k++)
                {
                    // Once near and once again behind, smaller.
                    Transform j = Part(it.T, "Likeness", ship, i == 14 ? white : she, new Vector3(23.4f + 7f * k, -1.5f + 1.2f * k, 0f), new Vector3(0f, side < 0f ? 180f : 0f, 0f), Vector3.one * (1.25f - 0.45f * k));
                    seen.Add((j, j.localPosition, side, i + k));
                }
            }
            // Frames standing right round the way, a room's length apart, and their lights in the floor.
            Sculpt[] arch = Sculpts(2);
            for (int e = -1; e <= 1; e += 2) arch[0].Box(new Vector3(e * 18.6f, -1.5f, 0f), new Vector3(0.9f, 35f, 0.9f)).Beam(new Vector3(e * 18.6f, 16f, 0f), new Vector3(e * 13f, 20f, 0f), 0.9f);
            arch[0].Box(new Vector3(0f, 20f, 0f), new Vector3(26.6f, 0.9f, 0.9f));
            for (int e = -1; e <= 1; e += 2) arch[1].Box(new Vector3(e * 18f, -1.5f, -0.3f), new Vector3(0.16f, 34f, 0.16f));
            arch[1].Box(new Vector3(0f, 19.4f, -0.3f), new Vector3(26f, 0.16f, 0.16f)).Box(new Vector3(0f, -18.9f, 0f), new Vector3(37f, 0.06f, 0.22f));
            Mesh[] frame = Cast("Room Frame", false, arch);
            for (int i = 0; i < 10; i++) Set("Room Frame", frame, new[] { silver, deeper[1] }, i * bay);
            for (int i = 0; i < 12; i++) Card(true, i, new Vector3((i % 2 * 2f - 1f) * 19f, -1f, (i + 0.5f) * Span / 12f), Vector3.zero, new Vector2(12f, 34f), 0.09f, t => t.Accent, 0.2f);
        }

        /// <summary>The landmark of the rooms: the end glass, and in it the hall again, and in that the hall again, each a little turned.</summary>
        Transform Regress()
        {
            Transform on = Node("The Regress", Vector3.zero);
            const int many = 14;
            for (int k = 0; k < many; k++)
            {
                float size = Mathf.Pow(0.8f, k), dim = Mathf.Pow(0.84f, k);
                Material edge = Distant(t => Color.Lerp(t.Background, Color.Lerp(t.Accent, new Color(0.42f, 0.85f, 0.78f), 0.04f * k), 0.75f * dim)), face = Distant(t => Color.Lerp(t.Background, Color.Lerp(t.Fog, t.Rock, 0.5f), (k % 2 == 0 ? 0.55f : 0.32f) * dim));
                Sculpt line = new Sculpt(), leaf = new Sculpt();
                // An eight-sided hall: its frame, and the walls that run back from it to the next.
                Vector3 P(int c, float r, float z) => Around((c + 0.5f) * Mathf.PI / 4f, r, z);
                for (int c = 0; c < 8; c++)
                {
                    line.Beam(P(c, 21f, 0f), P(c + 1, 21f, 0f), 0.55f);
                    if (c % 2 == 0) line.Beam(P(c, 21f, 0f), P(c, 16.8f, 5f), 0.22f);
                    leaf.Face(P(c, 21.4f, 0.3f), P(c + 1, 21.4f, 0.3f), P(c + 1, 16.8f, 5f), P(c, 16.8f, 5f), -Around((c + 1f) * Mathf.PI / 4f, 1f, 0.3f));
                }
                if (k == 0) for (int c = 0; c < 8; c++) leaf.Face(P(c, 21f, 0.2f), P(c + 1, 21f, 0.2f), P(c + 1, 46f, 0.2f), P(c, 46f, 0.2f), Vector3.back);
                Transform j = Joint(on, new Vector3(0f, 0f, 25f * (1f - size)));
                j.localRotation = Quaternion.Euler(0f, 0f, 3.2f * k);
                j.localScale = new Vector3(size, size, size);
                MeshKit.Child(j, "Frame", line.Done("regress"), edge, Vector3.zero, Vector3.zero);
                MeshKit.Child(j, "Leaf", leaf.Done("regress leaf"), face, Vector3.zero, Vector3.zero);
            }
            Veil v = Before(on);
            v.Glow(new Vector3(0f, 0f, 20f), new Vector3(9f, 9f, 1f), t => t.Accent * 0.8f);
            v.Glow(new Vector3(0f, 0f, -4f), new Vector3(50f, 50f, 1f), t => t.Accent * 0.1f);
            return on;
        }

        // ---------------------------------------------------------------- through a glass

        Material[] ice;      // the prisms' faces, dark to light
        Material rim;

        void BrokenGlass()
        {
            Transform g = Hole("Broken Glass", new[] { ice[0], ice[1] }, (a, u) => 15.4f + 1.6f * Hash((int)(a * 5f), 720), a => 74f, -2.5f, 2.5f, 0.2f, (a, r, face) => face == 0 ? 1 : 0, false);
            Sculpt[] s = Sculpts(4);
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0; i < 26; i++)
                {
                    // Cracks run out from the hole, and long splinters still point in at it.
                    float a = i * Tunnel.TwoPi / 26f + 0.12f * Hash(i, e + 722), z = e * (3f + 1.2f * Hash(i, e + 723)), lo = 15f + 3f * Hash(i, e + 724), hi = 27f + 16f * Hash(i, e + 725), half = 0.09f + 0.07f * Hash(i, e + 726);
                    Vector3 tip = Around(a, lo, z + e), l = Around(a - half, hi, z), r = Around(a + half, hi, z), ridge = Around(a, hi * 0.8f, z + e * 1.7f), end = Around(a, hi + 7f, z);
                    s[i % 3].Face(tip, l, ridge, (tip + ridge) * 0.5f, new Vector3(0f, 0f, e)).Face(l, end, ridge, (l + ridge) * 0.5f, new Vector3(0f, 0f, e));
                    s[(i + 1) % 3].Face(tip, ridge, r, (tip + r) * 0.5f, new Vector3(0f, 0f, e)).Face(r, ridge, end, (r + end) * 0.5f, new Vector3(0f, 0f, e));
                    s[3].Beam(tip, ridge, 0.14f).Beam(ridge, end, 0.12f);
                    if (i % 2 == 0) s[3].Beam(Around(a + 0.1f, 24f, e * 3f), Around(a + 0.18f, 62f, e * 3f), 0.12f);
                }
            for (int i = 0; i < 3; i++) On(g, ice[i], s[i]);
            On(g, rim, s[3]);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Splitting Hall

        /// <summary>
        /// A great prism, three faces and bevelled ends, about its own middle: tones for the faces, then the bright edges, then six
        /// bands, for the light that has got in and come apart.
        /// </summary>
        static Sculpt[] Prism(float size, float tall, int seed, bool banded)
        {
            Sculpt[] s = Sculpts(10);
            float top = tall * 0.5f, cut = tall * 0.5f - size * 0.8f;
            Vector3 P(int c, float y, float r) => new Vector3(Mathf.Cos(c * 2.0944f + 0.5f) * r, y, Mathf.Sin(c * 2.0944f + 0.5f) * r);
            Vector3 peak = new Vector3(size * 0.2f * (Hash(1, seed) - 0.5f), top, 0f), foot = new Vector3(0f, -top, size * 0.2f * (Hash(2, seed) - 0.5f));
            for (int c = 0; c < 3; c++)
            {
                Vector3 a = P(c, -cut, size), b = P(c + 1, -cut, size), d = P(c, cut, size), e = P(c + 1, cut, size), out_ = (a + b) * 0.5f; out_.y = 0f;
                // Each face in long facets, a tone apart, as if one saw through it to the back of the next.
                for (int k = 0; k < 4; k++)
                {
                    float u0 = k / 4f, u1 = (k + 1) / 4f, slip = 0.12f;
                    Vector3 l0 = Vector3.Lerp(a, b, Mathf.Clamp01(u0 + (k == 0 ? 0f : slip))), l1 = Vector3.Lerp(a, b, Mathf.Clamp01(u1 + (k == 3 ? 0f : slip))), h0 = Vector3.Lerp(d, e, Mathf.Clamp01(u0 - (k == 0 ? 0f : slip))), h1 = Vector3.Lerp(d, e, Mathf.Clamp01(u1 - (k == 3 ? 0f : slip)));
                    s[(c + k + (k > 1 ? 1 : 0)) % 3].Face(l0, l1, h1, h0, out_);
                }
                s[(c + 1) % 3].Face(d, e, peak, (d + peak) * 0.5f, out_ + Vector3.up * size);
                s[(c + 2) % 3].Face(a, foot, b, (a + b) * 0.5f, out_ - Vector3.up * size);
                float w = size * 0.028f + 0.06f;
                s[3].Beam(a, d, w).Beam(a, b, w).Beam(d, e, w).Beam(d, peak, w).Beam(a, foot, w);
                if (!banded) continue;
                for (int k = 0; k < 6; k++)
                {
                    float y0 = -cut * 0.62f + k * size * 0.17f, y1 = y0 + size * 0.17f, rise = size * 0.55f;
                    Vector3 lift = out_.normalized * 0.05f, up0 = Vector3.up * (y0 + cut), up1 = Vector3.up * (y1 + cut);
                    s[4 + k].Face(Vector3.Lerp(a, b, 0.06f) + up0 + lift, Vector3.Lerp(a, b, 0.94f) + up0 * 1f + Vector3.up * rise + lift, Vector3.Lerp(a, b, 0.94f) + up1 + Vector3.up * (rise + k * 0.05f * size) + lift, Vector3.Lerp(a, b, 0.06f) + up1 + lift, out_);
                }
            }
            return s;
        }

        void Prisms()
        {
            ice = new[] { Polished(t => t.Rock * 0.2f, 0.12f), Polished(t => t.Rock * 0.36f, 0.12f), Polished(t => t.Rock * 0.58f, 0.12f) };
            rim = Shine(t => t.Accent * 0.7f);
            var of = new Material[10];
            for (int i = 0; i < 3; i++) of[i] = ice[i];
            of[3] = rim;
            for (int i = 0; i < 6; i++) { Color c = Bands[i]; of[4 + i] = Shine(t => Color.Lerp(t.Fog, c, 0.42f)); }
            Mesh[] Cut(float size, float tall, int seed, bool banded) { Sculpt[] s = Prism(size, tall, seed, banded); var m = new Mesh[10]; for (int k = 0; k < 10; k++) m[k] = s[k].Done("prism"); return m; }
            var big = new[] { Cut(5.6f, 52f, 730, true), Cut(4.2f, 38f, 731, true), Cut(7f, 64f, 732, true) };
            var small = new[] { Cut(1.5f, 13f, 733, false), Cut(1.1f, 9f, 734, false) };
            void Fill(Transform j, Mesh[] shape) { for (int k = 0; k < 10; k++) if (shape[k].vertexCount > 0) Part(j, "Prism", shape[k], of[k], Vector3.zero, Vector3.zero, Vector3.one); }
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 * 2f - 1f, x = side * (i % 4 < 2 ? 25f + 3f * Hash(i, 740) : 38f + 9f * Hash(i, 741)), y = i % 3 == 0 ? 15f : -13f + 6f * Hash(i, 742);
                Transform t = Node("Great Prism", Vector3.zero), j = Joint(t, new Vector3(x, y, 0f));
                j.localRotation = Quaternion.Euler(6f * (Hash(i, 743) - 0.5f), 120f * Hash(i, 744), side * -(2f + 9f * Hash(i, 745)));
                Fill(j, big[i % 4 < 2 ? i % 3 == 0 ? 1 : 0 : 2]);
                hung.Add((j, j.localRotation, i));
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 16f);
            }
            // Small ones in shoals about their feet, all pointing one way.
            for (int i = 0; i < 24; i++)
            {
                float a = i * 2.399f, r = 17.5f + 9f * Hash(i, 750);
                Transform t = Node("Small Prism", Vector3.zero), j = Joint(t, Around(a, r, 0f));
                j.localRotation = Quaternion.Euler(20f, 40f * Hash(i, 751), 28f + 14f * Hash(i, 752));
                Fill(j, small[i % 2]);
                hung.Add((j, j.localRotation, i + 40));
                Stand(t, 0f, 0f, Back + (i + 0.5f) * Span / 24f);
            }
            // Light coming down white on one side of the hall, and leaving in its colours on the other.
            for (int i = 0; i < 14; i++)
            {
                bool whole = i % 2 == 0;
                float side = i % 4 < 2 ? 1f : -1f;
                Color c = Bands[(i * 5 / 2) % 6];
                Card(true, i, new Vector3(side * (whole ? 27f : -27f), whole ? 12f : -10f, (i + 0.5f) * Span / 14f), new Vector3(0f, 0f, side * (whole ? -20f : 48f)), new Vector2(whole ? 7f : 13f, 60f), whole ? 0.18f : 0.16f, t => whole ? t.Accent : c, 0.3f);
            }
            for (int i = 0; i < 18; i++) { Color c = Bands[i % 6]; Card(false, i, new Vector3((i % 2 * 2f - 1f) * (4f + 34f * Hash(i, 756)), -30f - 6f * Hash(i, 757), (i + 0.5f) * Span / 18f), Vector3.zero, new Vector2(28f, 8f), 0.42f, t => Color.Lerp(Color.Lerp(t.Fog, t.Rock, 0.2f), c, 0.08f), 0.4f); }
            Flecks(Shine(t => t.Accent * 0.6f), 9, 16, 0.06f, 14.5f, 34f, 2f);
        }

        /// <summary>Cut faces as one mesh, each face with its own place on the ramp.</summary>
        static void Facets(Transform on, string name, Sculpt faces, List<float> tones, Material ramp, float play = 0f)
        {
            Mesh m = faces.Done(name);
            int each = m.vertexCount / tones.Count, n = 0;
            Modelling.Shade(on, m, ramp, (p, _) => { int i = n++; return tones[Mathf.Min(i / each, tones.Count - 1)] + play * (i % each) / each; });
        }

        static Material ray;

        /// <summary>Light in a flat sheaf from a point, wide at its far end, soft at both sides and dying away: its colours across it, first to last.</summary>
        static Mesh Sheaf(Vector3 from, float near, float turn, float spread, float length, Func<float, Color> tint, float die)
        {
            const int across = 30, along = 10;
            var v = new Vector3[(across + 1) * (along + 1)];
            var c = new Color[v.Length];
            var uv = new Vector2[v.Length];
            var t = new int[across * along * 6];
            for (int i = 0; i <= across; i++)
                for (int j = 0; j <= along; j++)
                {
                    float u = i / (float)across, w = j / (float)along, a = (turn + (u - 0.5f) * spread) * Mathf.Deg2Rad;
                    var way = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
                    int n = i * (along + 1) + j;
                    v[n] = from + new Vector3(Mathf.Cos(turn * Mathf.Deg2Rad), -Mathf.Sin(turn * Mathf.Deg2Rad), 0f) * ((u - 0.5f) * near) + way * (length * w);
                    c[n] = tint(u);
                    c[n].a = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * u)), 0.8f) * Mathf.Pow(1f - w, die) * Ease(0f, 0.08f, w);
                    uv[n] = new Vector2(0.5f, 0.5f);
                    if (i == across || j == along) continue;
                    int k = (i * along + j) * 6, b = n + 1, d = n + along + 1, e = d + 1;
                    t[k] = n; t[k + 1] = b; t[k + 2] = e; t[k + 3] = n; t[k + 4] = e; t[k + 5] = d;
                }
            var m = new Mesh { name = "sheaf", vertices = v, colors = c, uv = uv, triangles = t };
            m.RecalculateNormals();
            return m;
        }

        static Color Spectrum(float u) { float k = Mathf.Clamp01(u) * 4.999f; int i = (int)k; return Color.Lerp(Bands[i], Bands[i + 1], k - i); }

        /// <summary>The landmark of the splitting hall: one stone hung over the drop, light falling into it whole and leaving it apart.</summary>
        Transform Splitter()
        {
            Transform on = Node("The Splitter", Vector3.zero);
            Material ramp = Ramp(t => t.Background, t => Color.Lerp(t.Background, t.Fog, 0.9f), t => Color.Lerp(t.Fog, new Color(0.22f, 0.4f, 0.5f), 0.55f), t => new Color(0.36f, 0.56f, 0.66f), t => Color.Lerp(new Color(0.6f, 0.8f, 0.88f), t.Accent, 0.4f));
            Material edge = Distant(t => t.Accent * 0.85f), back = Distant(t => Color.Lerp(t.Background, t.Fog, 0.6f));
            // Nine-sided, with a table, a girdle and a long point; the cut faces each a different depth of blue.
            Sculpt line = new Sculpt(), faces = new Sculpt();
            var tones = new List<float>();
            float[] r = { 6f, 15f, 18f, 11f, 0.2f }, y = { 40f, 31f, 22f, 2f, -20f };
            Vector3 G(int l, int k) => Around((k + (l % 2) * 0.5f) * Tunnel.TwoPi / 9f, r[l], 0f);
            Vector3 P(int l, int k) { Vector3 g = G(l, k); return new Vector3(g.x, y[l], g.y * 0.8f); }
            for (int l = 0; l + 1 < r.Length; l++)
                for (int k = 0; k < 9; k++)
                {
                    int m = k + l % 2;
                    for (int half = 0; half < 2; half++)
                    {
                        Vector3 a = half == 0 ? P(l, k) : P(l, k + 1), b = half == 0 ? P(l, k + 1) : P(l + 1, m), c = half == 0 ? P(l + 1, m) : P(l + 1, m + 1);
                        Vector3 mid = (a + b + c) / 3f, out_ = new Vector3(mid.x, 0f, mid.z);
                        if (mid.z > 3f) continue;       // its back is never seen
                        faces.Face(a, b, c, (a + c) * 0.5f, out_);
                        tones.Add(0.16f + 0.68f * Hash(l * 9 + k, half + 760));
                        line.Beam(a, b, 0.2f).Beam(b, c, 0.2f);
                    }
                }
            Facets(on, "splitter", faces, tones, ramp, 0.12f);
            MeshKit.Child(on, "Edges", line.Done("splitter edges"), edge, Vector3.zero, Vector3.zero);
            // Lesser stones a long way behind, in ranks, so that the hall goes on.
            var many = new Sculpt();
            for (int i = 0; i < 26; i++)
            {
                float x = (i % 2 * 2f - 1f) * (30f + 74f * Hash(i, 764)), at = -26f + 74f * Hash(i, 765), big = 2f + 4f * Hash(i, 766), tall = big * (5f + 3f * Hash(i, 767));
                many.Lathe(new[] { new Vector2(0f, at - tall * 0.5f), new Vector2(big, at - tall * 0.34f), new Vector2(big, at + tall * 0.34f), new Vector2(0f, at + tall * 0.5f) }, 3, new Vector3(x, 0f, 14f), Quaternion.Euler(0f, 60f * Hash(i, 768), 0f));
            }
            Mesh far = many.Done("far prisms");
            Rocky(Joint(on, Vector3.zero), far, ramp, new Vector3(-0.7f, 0.4f, -0.5f), p => -0.3f);
            if (ray == null) { ray = Look.Cloud(Color.white, true); ray.SetTexture("_BaseMap", Texture2D.whiteTexture); }
            splitting = Making;
            split = new[]
            {
                MeshKit.Child(on, "White Light", Sheaf(new Vector3(0f, 36f, -13f), 5f, -14f, 3f, 80f, u => new Color(0.9f, 0.97f, 1f), 0.5f), ray, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>(),
                MeshKit.Child(on, "Its Colours", Sheaf(new Vector3(0f, 6f, -13f), 6f, 180f, 74f, 96f, Spectrum, 1.3f), ray, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>()
            };
            Veil v = Before(on);
            v.Glow(new Vector3(0f, 22f, -15f), new Vector3(60f, 60f, 1f), t => t.Accent * 0.22f);
            for (int i = 0; i < 8; i++) { Color c0 = Bands[5 - Mathf.Clamp(i - 1, 0, 5)]; v.Cloud(Look.CloudCard(i), false, new Vector3(-84f + 24f * i, -42f, -16f), new Vector3(28f, 10f, 1f), t => { Color c = Color.Lerp(Color.Lerp(t.Fog, t.Rock, 0.15f), c0, 0.14f); c.a = 0.75f; return c; }); }
            return on;
        }

        // ---------------------------------------------------------------- folding leaves

        Material[] smoked;
        Material crease;

        void Leaves()
        {
            Transform g = Hole("Folding Leaves", new[] { smoked[0], smoked[1] }, (a, u) => 16f + 2.4f * Mathf.Abs(u - 0.5f), a => 72f, -7f, 7f, 0.1f, (a, r, face) => face == 0 ? 0 : 1, false);
            Sculpt[] s = Sculpts(4);
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Tunnel.TwoPi / 12f, step = Tunnel.TwoPi / 12f, z = e * 7.4f;
                    var away = new Vector3(0f, 0f, e);
                    // Two rounds of leaves, valley and ridge by turns, drawn back from the middle.
                    Vector3 a0 = Around(a, 18.6f, z), a1 = Around(a + step, 18.6f, z), b = Around(a + step * 0.5f, 25f, z + e * 5f), c0 = Around(a, 33f, z + e), c1 = Around(a + step, 33f, z + e), d = Around(a + step * 0.5f, 45f, z + e * 7f), f0 = Around(a, 60f, z), f1 = Around(a + step, 60f, z);
                    s[k % 3].Face(a0, a1, b, (a0 + b) * 0.5f, away);
                    s[(k + 1) % 3].Face(a0, b, c0, (a0 + c0) * 0.5f, away);
                    s[(k + 2) % 3].Face(a1, c1, b, (a1 + b) * 0.5f, away);
                    s[k % 3].Face(c0, b, d, (c0 + d) * 0.5f, away).Face(b, c1, d, (b + d) * 0.5f, away);
                    s[(k + 1) % 3].Face(c0, d, f0, (c0 + f0) * 0.5f, away);
                    s[(k + 2) % 3].Face(c1, f1, d, (c1 + d) * 0.5f, away);
                    s[3].Beam(a0, a1, 0.2f).Beam(a0, b, 0.13f).Beam(a1, b, 0.13f).Beam(b, d, 0.13f);
                }
            for (int i = 0; i < 3; i++) On(g, smoked[i], s[i]);
            On(g, crease, s[3]);
            Portal(g);
        }

        // ---------------------------------------------------------------- the Kaleidoscope

        void Folds()
        {
            smoked = new[] { Polished(t => t.Rock * 0.2f, 0.06f), Polished(t => t.Rock * 0.29f, 0.06f), Polished(t => t.Rock * 0.4f, 0.06f) };
            crease = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.4f));
            // The whole way is one sheet, folded: twelve to the round, each ring set half a fold on from the last.
            const int round = 12;
            Vector2[] Ring(int r)
            {
                var line = new Vector2[round * 2 + 1];
                for (int k = 0; k <= round * 2; k++)
                {
                    // Every fold has a bright crease, a hand wide.
                    float a = (k / 2 + (r % 2) * 0.5f + (k % 2) * 0.03f) * Tunnel.TwoPi / round, wide = r % 2 == 1 ? 19.5f + 1.5f * Mathf.Cos(k / 2 * Tunnel.TwoPi / 4f) : k / 2 % 2 == 0 ? 30f : 23.5f;
                    line[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * wide;
                }
                return line;
            }
            Loft("Folds", Span / 8f, 2, Ring, new[] { smoked[0], smoked[1], smoked[2], crease }, (r, e) => e % 2 == 0 ? 3 : (e / 2 % 2 + r) % 3, 1f);
            // Slips of coloured glass loose between the folds, and their own light on the walls by them.
            for (int v = 0; v < 6; v++)
            {
                Color c = Bands[v];
                Material tint = Shine(t => Color.Lerp(t.Fog, c, 0.4f)), deep = Shine(t => Color.Lerp(t.Fog, c, 0.2f));
                Sculpt[] s = Sculpts(3);
                int n = 3 + v % 3;
                for (int k = 0; k < n; k++) { Vector3 a = Around(k * Tunnel.TwoPi / n, 1.3f, 0f), b = Around((k + 1) * Tunnel.TwoPi / n, 1.3f, 0f); foreach (float z in new[] { -0.5f, 0.5f }) s[(k + (z > 0f ? 1 : 0)) % 2].Face(a, b, new Vector3(0f, 0f, z), (a + new Vector3(0f, 0f, z)) * 0.5f, new Vector3(0f, 0f, z)); s[2].Beam(a, b, 0.09f); }
                var made = new Mesh[3];
                for (int k = 0; k < 3; k++) made[k] = s[k].Done("slip");
                for (int i = 0; i < 4; i++)
                {
                    // Six by six: the same slip in every third fold round.
                    int id = i * 6 + v;
                    Transform t = Node("Slips", Vector3.zero);
                    float r = 16.4f + 1.4f * Hash(id, 780), from = Tunnel.TwoPi * Hash(id, 781);
                    for (int k = 0; k < 3; k++)
                    {
                        Transform j = Joint(t, Around(from + k * Tunnel.TwoPi / 3f, r, 0f));
                        j.localRotation = Quaternion.Euler(0f, 0f, k * 120f + 70f * Hash(id, 782)) * Quaternion.Euler(24f, 30f, 0f);
                        for (int p = 0; p < 3; p++) Part(j, "Slip", made[p], p == 0 ? tint : p == 1 ? deep : crease, Vector3.zero, Vector3.zero, Vector3.one);
                    }
                    Stand(t, 0f, 0f, Back + (id + 0.5f) * Span / 24f);
                }
            }
            for (int i = 0; i < 12; i++) { Color c = Bands[(i * 5) % 6]; Card(true, i, new Vector3(0f, 0f, (i + 0.5f) * Span / 12f) + Around(i * 2.399f, 23f, 0f), Vector3.zero, new Vector2(22f, 22f), 0.1f, t => Color.Lerp(t.Accent, c, 0.5f), 0.3f); }
        }

        /// <summary>The landmark of the kaleidoscope: where the folds all run together, six ways alike, turning, and dark in the middle where the Hexarch hangs.</summary>
        Transform Eye()
        {
            Transform on = Node("The Eye", Vector3.zero);
            Material ramp = Ramp(t => t.Background * 0.7f, t => Color.Lerp(t.Background, t.Fog, 0.7f), t => Color.Lerp(t.Fog, new Color(0.34f, 0.2f, 0.42f), 0.35f), t => new Color(0.27f, 0.16f, 0.34f), t => new Color(0.42f, 0.27f, 0.48f));
            Material line = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.28f));
            float[] r = { 3f, 7f, 11.5f, 16f, 21f, 28f, 40f };
            float[] deep = { 40f, 25f, 21f, 9f, 11f, 0f, 2f };
            for (int half = 0; half < 2; half++)
            {
                // Two rounds of it, turning against each other: the inner three rings and the outer.
                Transform wheel = Joint(on, new Vector3(0f, 0f, half * 1.5f));
                wheel.localScale = new Vector3(1f + 0.05f * half, 1f + 0.05f * half, 1f);
                turning.Add((wheel, half == 0 ? 2.2f : -3.4f));
                Sculpt edges = new Sculpt(), faces = new Sculpt();
                var tones = new List<float>();
                for (int l = half == 0 ? 3 : 0; l < (half == 0 ? 6 : 3); l++)
                    for (int k = 0; k < 24; k++)
                    {
                        // A twelfth of the round, over and back again, twelve times.
                        int own = k % 4 < 2 ? k % 4 : 3 - k % 4;
                        float bend = l % 2 * 0.5f, next = (l + 1) % 2 * 0.5f, step = Tunnel.TwoPi / 24f;
                        Vector3 Q(int ll, float kk) => Around(kk * step, r[ll], deep[ll] + (Mathf.RoundToInt(kk * 2f) % 4 == 0 ? 2.4f : 0f));
                        Vector3 a = Q(l, k + bend), b = Q(l, k + 1 + bend), c = Q(l + 1, k + (bend > next ? 1f : 0f) + next), d = Q(l + 1, k + 1 + (bend > next ? 1f : 0f) + next);
                        for (int part = 0; part < 2; part++)
                        {
                            if (part == 0) faces.Face(a, b, c, (a + c) * 0.5f, Vector3.back); else faces.Face(b, d, c, (b + c) * 0.5f, Vector3.back);
                            tones.Add(0.1f + 0.62f * Hash(l * 5 + own, part + 790) * Mathf.InverseLerp(-1f, 5f, l));
                        }
                        if (l > 0) edges.Beam(a, c, 0.12f);
                    }
                Facets(wheel, "eye", faces, tones, ramp);
                MeshKit.Child(wheel, "Folds", edges.Done("eye folds"), line, Vector3.zero, Vector3.zero);
            }
            // The bottom of it, black.
            MeshKit.Child(on, "Pupil", new Sculpt().Lathe(new[] { new Vector2(0f, 0f), new Vector2(12f, 0f) }, 24, new Vector3(0f, 0f, 45f), Quaternion.Euler(90f, 0f, 0f)).Done("pupil"), Distant(t => t.Background * 0.6f), Vector3.zero, Vector3.zero);
            Veil v = Before(on);
            for (int k = 0; k < 6; k++) { Color c = Bands[k]; v.Glow(Around(k * Tunnel.TwoPi / 6f + 0.3f, 20f, -5f), new Vector3(24f, 24f, 1f), t => Color.Lerp(t.Accent, c, 0.6f) * 0.12f); }
            return on;
        }
    }
}
