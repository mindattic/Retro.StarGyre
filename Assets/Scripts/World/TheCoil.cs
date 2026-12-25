using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 71, The Coil (RSG-T279): down through one winding to the thing it is wound on. The Outer Winding, brass bands as broad as
    /// roads with the next layer going the other way behind them. Under a binding clamp into the Chart, where the inside of the coil
    /// is dark enamel with the whole galaxy inlaid along it in gold, a good many of its stars since gone out. And past the great
    /// ratchet to the Tight Core: blue steel, turn pressed on turn, and at the end of it the arbor that takes up the slack.
    /// </summary>
    public sealed class TheCoil : Wrought
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<TheCoil>(71);

        static readonly Color Gold = new Color(1f, 0.76f, 0.32f), Brass = new Color(0.56f, 0.4f, 0.17f), Steel = new Color(0.36f, 0.45f, 0.56f), Cold = new Color(0.55f, 0.82f, 1f);
        District outer, chart, core;
        Transform wheel, rule;

        protected override District[] Course() => new[]
        {
            outer = new District
            {
                Name = "The Outer Winding", Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.55f, 0.41f, 0.2f); t.Accent = Gold;
                    t.Fog = new Color(0.19f, 0.135f, 0.062f); t.Background = new Color(0.06f, 0.042f, 0.022f); t.FogStart = 36f; t.FogEnd = 176f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.2f, Size = 34f, Tint = 0.12f },
                Build = Outer, Mark = Down
            },
            chart = new District
            {
                Name = "The Chart", From = 0.32f, Closed = true,
                Look = t =>
                {
                    t.Rock = new Color(0.2f, 0.24f, 0.34f); t.Accent = Gold;
                    t.Fog = new Color(0.062f, 0.082f, 0.135f); t.Background = new Color(0.022f, 0.03f, 0.056f); t.FogStart = 44f; t.FogEnd = 186f;
                },
                Air = new Surrounds.Place { Banks = 12, Thick = 0.12f, Size = 24f, Tint = 0.06f },
                Gate = Clamp, Build = Chart, Mark = Galaxy
            },
            core = new District
            {
                Name = "The Tight Core", From = 0.63f, Closed = true,
                Look = t =>
                {
                    t.Rock = Steel; t.Accent = Cold;
                    t.Fog = new Color(0.15f, 0.2f, 0.265f); t.Background = new Color(0.055f, 0.078f, 0.11f); t.FogStart = 34f; t.FogEnd = 166f;
                },
                Air = new Surrounds.Place { Banks = 18, Thick = 0.18f, Size = 24f, Pale = 0.2f },
                Gate = Ratchet, Build = Tight, Mark = Arbor
            }
        };

        /// <summary>Goes one notch on every so often: a quick push, a hair too far, and back against the pawl.</summary>
        float Notch(float every, float step)
        {
            float u = Clock / every, k = Mathf.Floor(u), f = (u - k) * every, go = Ease(0f, 0.22f, f);
            return (k + go + 0.09f * Mathf.Sin(Mathf.Clamp01((f - 0.16f) / 0.5f) * Mathf.PI) * Ease(0.16f, 0.24f, f)) * step;
        }

        protected override void Going(float dt)
        {
            if (Marked == outer) wheel.localRotation = Quaternion.Euler(0f, 0f, -Notch(1.7f, 7.5f));
            if (Marked == chart) rule.localRotation = Quaternion.Euler(0f, 0f, -Notch(2.6f, 3f));
        }

        // ---------------------------------------------------------------- windings

        /// <summary>
        /// Bands wound round the lane side by side: so many starts, each a turn's share round from the last, one material after another.
        /// section is (radius, along), counter-clockwise.
        /// </summary>
        void Wind(string name, Vector2[] section, float pitch, float hand, int starts, int perTurn, Material[] mats, bool smooth, float drift = 0f, float shift = 0f)
        {
            int same = mats.Length;
            float period = pitch * same / starts;
            Mesh one = Coil(section, pitch, hand, perTurn, Span + pitch + period);
            if (smooth) Modelling.Smooth(one);
            for (int m = 0; m < same; m++)
            {
                var all = new List<CombineInstance>();
                for (int s = m; s < starts; s += same) all.Add(new CombineInstance { mesh = one, transform = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 360f * (s + shift) / starts)) });
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(all.ToArray(), true, true);
                Lay(name, mesh, mats[m], period, drift);
            }
        }

        /// <summary>A plain band's section with its edges eased.</summary>
        static Vector2[] Strap(float inner, float outer, float half, float ease) => new[]
        {
            new Vector2(inner + ease, -half), new Vector2(outer, -half), new Vector2(outer, half), new Vector2(inner + ease, half), new Vector2(inner, half - ease), new Vector2(inner, -half + ease)
        };

        // ---------------------------------------------------------------- the Outer Winding

        void Outer()
        {
            Material brass = Solid(t => Brass * 0.88f, 0.11f, Surface.Plate, 9f), worn = Solid(t => Brass * 1.12f, 0.12f, Surface.Plate, 6f), under = Solid(t => new Color(0.32f, 0.2f, 0.12f), 0.09f, Surface.Plate, 14f), iron = Solid(t => new Color(0.17f, 0.15f, 0.13f), 0.07f, Surface.Plate, 5f), steel = Solid(t => new Color(0.42f, 0.41f, 0.38f), 0.09f, Surface.Plate, 5f);
            Material line = Shine(t => Gold * 0.62f), lamp = Shine(t => Gold * 1.3f);
            foreach (Material m in new[] { brass, worn }) m.SetFloat("_Gloss", 0.46f);
            const float Pitch = 66f, Drift = 9f;
            const int Starts = 3;
            const float Each = Pitch / Starts;
            // Three bands abreast, a road's width each, with a rolled bead along either edge and a scored line down the middle.
            Wind("Band", Strap(20.6f, 23.4f, 7.6f, 0.4f), Pitch, 1f, Starts, 30, new[] { brass }, false, Drift);
            for (int e = -1; e <= 1; e += 2) Wind("Band Bead", new[] { new Vector2(19.7f, e * 7.6f - 0.7f), new Vector2(23.8f, e * 7.6f - 0.7f), new Vector2(23.8f, e * 7.6f + 0.7f), new Vector2(19.7f, e * 7.6f + 0.7f) }, Pitch, 1f, Starts, 30, new[] { worn }, false, Drift);
            Wind("Band Line", new[] { new Vector2(20.5f, -0.12f), new Vector2(20.9f, -0.12f), new Vector2(20.9f, 0.12f), new Vector2(20.5f, 0.12f) }, Pitch, 1f, Starts, 30, new[] { line }, false, Drift);
            // The layer behind, the other way about and half as broad again; and a third, lost in the dark.
            Wind("Under Band", Strap(33f, 36f, 10f, 0.7f), 78f, -1f, 3, 26, new[] { under }, false, Drift * 1.7f);
            Wind("Deep Band", Strap(50f, 54f, 17f, 1f), 88f, 1f, 2, 22, new[] { iron }, false, Drift * 0.6f);

            // Spacers in the gap between turn and turn, all the way along it: they keep the bands from closing.
            Transform keep = Node("Spacers", Vector3.zero);
            Dressed(keep, "Spacers", of =>
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = (i + 0.5f) * Tunnel.TwoPi / 9f, z = Mathf.Repeat(a / Tunnel.TwoPi * Pitch + Each * 0.5f, Each);
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg) * Quaternion.Euler(-18f, 0f, 0f);
                    Slab(of(steel), Around(a, 22.4f, z), new Vector3(2.2f, 2f, 8.4f), 0.4f, q); of(iron).Box(Around(a, 24.4f, z), new Vector3(1.6f, 3.6f, 5f), q);
                    if (i % 3 == 0) of(lamp).Box(Around(a, 21.2f, z), new Vector3(0.2f, 0.5f, 1.4f), q);
                }
            });
            Strew(keep, Each, Drift);

            // Rollers between the layers, each in its own bearing, taking the weight of the turn above; they stand still while the bands go by.
            Transform[] rollers =
            {
                Model("Roller", of =>
                {
                    of(steel).Lathe(new[] { new Vector2(0f, -8f), new Vector2(2.4f, -8f), new Vector2(3f, -7f), new Vector2(3f, 7f), new Vector2(2.4f, 8f), new Vector2(0f, 8f) }, 20, new Vector3(4f, 0f, 0f), Onward);
                    for (int e = -1; e <= 1; e += 2) { Slab(of(iron), new Vector3(4.4f, 0f, e * 9.6f), new Vector3(4f, 7f, 1.8f), 0.6f); of(worn).Lathe(new[] { new Vector2(0f, -1.4f), new Vector2(1.2f, -1.4f), new Vector2(1.6f, 0f) }, 12, new Vector3(4f, 0f, e * 10.6f), e > 0 ? Quaternion.Euler(-90f, 0f, 0f) : Onward); }
                    for (int k = -1; k <= 1; k += 2) of(iron).Beam(new Vector3(5.4f, k * 3f, -10f), new Vector3(5.4f, k * 3f, 10f), 0.8f);
                })
            };
            for (int i = 0; i < 16; i++) Flank(Pick(rollers, i), (i * 0.309f + 0.07f) * Tunnel.TwoPi, 25f, (i + 0.5f) * Span / 16f);
            for (int i = 0; i < 6; i++) { Transform t = Node("Glint", Vector3.zero); float a = (i * 0.381f + 0.1f) * Tunnel.TwoPi; Lantern(t, Around(a, 28f, 0f), 26f, Gold * 0.14f, 0f, 0f); Astride(t, (i + 0.5f) * Span / 6f); }
            Specks(60, Shine(t => Gold * 0.6f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, 19f, 1f, 6610);
        }

        /// <summary>The landmark of the Outer Winding: the coil going on down, turn inside turn, to a wheel that takes it in notch by notch.</summary>
        Transform Down()
        {
            Transform end = Node("The Way Down", Vector3.zero);
            Material[] near = Tones(6, t => t.Background * 0.8f, t => Color.Lerp(Brass * 1.2f, Gold, 0.18f)), mid = Tones(6, t => Color.Lerp(t.Background, t.Fog, 0.35f), t => Color.Lerp(t.Fog, Brass * 1.1f, 0.75f));
            void Turn(Sculpt s, float r, float wide, float z, float deep, float leanX, float leanY)
            {
                // One turn of the band seen into: the inside of it, a lip, and the edge toward us.
                const int n = 60;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Tunnel.TwoPi / n, b = (i + 1f) * Tunnel.TwoPi / n;
                    Vector3 P(float t, float q, float d) => new Vector3(Mathf.Cos(t) * q, Mathf.Sin(t) * q, z + d + leanX * Mathf.Cos(t) + leanY * Mathf.Sin(t));
                    Vector3 inward = -Around((a + b) * 0.5f, 1f, 0f);
                    s.Face(P(a, r, 0f), P(b, r, 0f), P(b, r * 0.94f, deep), P(a, r * 0.94f, deep), inward + Vector3.back * 0.1f);
                    s.Face(P(a, r, 0f), P(b, r, 0f), P(b, r + wide * 0.3f, -0.8f), P(a, r + wide * 0.3f, -0.8f), Vector3.back + inward);
                    s.Face(P(a, r + wide * 0.3f, -0.8f), P(b, r + wide * 0.3f, -0.8f), P(b, r + wide, 0f), P(a, r + wide, 0f), Vector3.back - inward * 0.7f);
                }
            }
            Shape(end, "near turns", near, s => { float r = 92f; for (int k = 0; k < 5; k++) { Turn(s, r, r * 0.13f, -8f + 6f * k, 7f, 1.6f, -1.2f); r *= 0.8f; } }, 0.05f);
            Shape(end, "far turns", mid, s => { float r = 92f * 0.32768f; for (int k = 0; k < 4; k++) { Turn(s, r, r * 0.14f, 24f + 4f * k, 5f, 0.6f, -0.5f); r *= 0.82f; } }, 0.05f);
            wheel = Joint(end, new Vector3(0f, 0f, 44f));
            Material face = Distant(t => Color.Lerp(t.Background, t.Fog, 0.9f)), pale = Distant(t => Color.Lerp(t.Fog, Brass, 0.75f)), deep = Distant(t => t.Background);
            Dressed(wheel, "Take-up Wheel", of =>
            {
                of(deep).Lathe(new[] { new Vector2(0f, 3f), new Vector2(24f, 3f) }, 40, Vector3.zero, Onward);
                of(face).Lathe(new[] { new Vector2(5f, 0f), new Vector2(12f, 0f) }, 40, Vector3.zero, Onward); of(pale).Lathe(new[] { new Vector2(12f, -0.4f), new Vector2(13.4f, -0.4f) }, 40, Vector3.zero, Onward);
                for (int i = 0; i < 12; i++) { float a = i * Tunnel.TwoPi / 12f; Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); of(face).Box(Around(a, 14.6f, 0f), new Vector3(3f, 2.6f, 1f), q); if (i % 2 == 0) of(pale).Box(Around(a, 8.4f, -0.8f), new Vector3(6f, 1.1f, 0.6f), q); }
                of(pale).Lathe(new[] { new Vector2(3f, -1f), new Vector2(5.4f, -1f) }, 24, Vector3.zero, Onward);
            });
            Lit(end, new Vector3(20f, 14f, -2f), 84f, 60f, Gold, 0.13f);
            return end;
        }

        // ---------------------------------------------------------------- the Chart

        /// <summary>A clamp shut round the winding where the layers change: two halves, four bolts, and the coil's own end turned in under it.</summary>
        void Clamp()
        {
            Material dark = Solid(t => new Color(0.1f, 0.09f, 0.08f), 0.06f, Surface.Plate, 5f), iron = Solid(t => new Color(0.23f, 0.21f, 0.19f), 0.08f, Surface.Plate, 9f), pale = Solid(t => new Color(0.32f, 0.29f, 0.25f), 0.09f, Surface.Plate, 9f), brass = Solid(t => Brass * 0.95f, 0.12f, Surface.Plate, 7f), steel = Solid(t => new Color(0.44f, 0.43f, 0.41f), 0.1f, Surface.Plate, 5f), lamp = Shine(t => Gold * 1.3f);
            Transform g = Node("Binding Clamp", Vector3.zero);
            Mass(g, new[] { dark }, (a, u) => 16.4f, -8f, 9f, 96f, 74f, 74f, 0f, (a, r, face) => 0, 56);
            Dressed(g, "Clamp Works", of =>
            {
                Cladding(of(iron), of(pale), a => 36f, 92f, 70f, 70f, -8.4f, 13f, 9f, 6620);
                // The band's end, coming round under the jaws in four laps.
                for (int k = 0; k < 4; k++) of(brass).Lathe(new[] { new Vector2(17f + 0.5f * k, 4f - 4f * k), new Vector2(15.6f + 0.5f * k, 3.4f - 4f * k), new Vector2(15.6f + 0.5f * k, 0.6f - 4f * k), new Vector2(17f + 0.5f * k, 0f - 4f * k) }, 56, Vector3.zero, Onward);
                for (int s = -1; s <= 1; s += 2)
                {
                    // Half a jaw: segments bevelled and butted, ribs over them, and the lugs where it is drawn together.
                    for (int i = 0; i < 9; i++)
                    {
                        float a = (s > 0 ? 0f : Mathf.PI) + (i + 0.5f) * Mathf.PI / 9f;
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        Slab(of(iron), Around(a, 23f, -12f), new Vector3(9f, 7.4f, 8f), 1f, q); Slab(of(pale), Around(a, 30f, -11f), new Vector3(7f, 2.4f, 6f), 0.6f, q); of(steel).Rod(Around(a, 23.6f, -15.8f), Around(a, 23.6f, -17f), 1.2f, 6);
                    }
                    for (int w = -1; w <= 1; w += 2)
                    {
                        Slab(of(pale), new Vector3(w * 33f, s * 3.4f, -13f), new Vector3(17f, 5f, 10f), 1.2f);
                        for (int k = 0; k < 2; k++) { of(steel).Rod(new Vector3(w * (29f + 8f * k), s * 5.6f, -13f), new Vector3(w * (29f + 8f * k), s * 8.6f, -13f), 2.3f, 6); of(steel).Rod(new Vector3(w * (29f + 8f * k), s * 8.6f, -13f), new Vector3(w * (29f + 8f * k), s * 11f, -13f), 1.3f, 12); }
                    }
                    for (int k = -1; k <= 1; k++) of(lamp).Box(new Vector3(k * 7f, s * 19.6f, -16.2f), new Vector3(2.4f, 0.5f, 0.3f));
                }
            });
            Portal(g);
        }

        void Chart()
        {
            Material enamel = Solid(t => t.Rock * 0.5f, 0.09f, Surface.Plate, 26f), seam = Solid(t => t.Rock * 0.22f, 0.05f), brass = Solid(t => Brass * 0.72f, 0.11f, Surface.Plate, 6f), dull = Solid(t => Color.Lerp(Brass, t.Rock, 0.4f) * 0.5f, 0.08f, Surface.Plate, 6f);
            Material star = Shine(t => Gold * 1.15f), fine = Shine(t => Color.Lerp(t.Fog, Gold, 0.5f) * 0.8f), white = Shine(t => new Color(1f, 0.93f, 0.8f) * 1.35f), gone = Shine(t => Color.Lerp(t.Fog, Gold, 0.24f) * 0.8f);
            enamel.SetFloat("_Gloss", 0.72f);
            enamel.SetFloat("_Relief", 0.12f);
            const float Period = Span / 2f, Wall = 27f;
            // The inside of the coil: broad smooth turns, closed up, a dark seam sunk between one and the next.
            const float Pitch = 55f;
            Wind("Enamel", new[] { new Vector2(Wall + 0.5f, -13.3f), new Vector2(Wall + 2.4f, -13.5f), new Vector2(Wall + 2.4f, 13.5f), new Vector2(Wall + 0.5f, 13.3f), new Vector2(Wall, 12.7f), new Vector2(Wall, -12.7f) }, Pitch, 1f, 2, 44, new[] { enamel }, false);
            Wind("Seam", new[] { new Vector2(Wall + 1.5f, -0.9f), new Vector2(Wall + 2.6f, -0.9f), new Vector2(Wall + 2.6f, 0.9f), new Vector2(Wall + 1.5f, 0.9f) }, Pitch, 1f, 2, 30, new[] { seam }, false, 0f, 0.5f);
            for (int e = -1; e <= 1; e += 2) Wind("Inlaid Rule", new[] { new Vector2(Wall - 0.14f, e * 11.6f - 0.16f), new Vector2(Wall + 0.2f, e * 11.6f - 0.16f), new Vector2(Wall + 0.2f, e * 11.6f + 0.16f), new Vector2(Wall - 0.14f, e * 11.6f + 0.16f) }, Pitch, 1f, 2, 44, new[] { brass }, false);

            // The chart. Its two arms wind down the coil the other way; the thick of the stars lies in them, and between them hardly any.
            MeshKit big = new MeshKit(), small = new MeshKit(), hot = new MeshKit(), dead = new MeshKit();
            Vector3 On(float a, float z, float lift = 0.2f) => Around(a, Wall - lift, z);
            void Point(MeshKit k, float a, float z, float size, float lift = 0.2f)
            {
                // Four points cut with a graver: long up and down, short across.
                Vector3 c = On(a, z, lift), x = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f) * size, d = Vector3.forward * size, face = -Around(a, 1f, 0f);
                k.Quad(c - d, c + x * 0.17f, c + d, c - x * 0.17f, face); k.Quad(c - x * 0.72f, c + d * 0.17f, c + x * 0.72f, c - d * 0.17f, face);
            }
            void Line(MeshKit k, float a, float z, float b, float y, float thick)
            {
                // Drawn on the wall, so it bends with it.
                int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(b - a) * 7f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = On(Mathf.Lerp(a, b, i / (float)n), Mathf.Lerp(z, y, i / (float)n), 0.12f), q = On(Mathf.Lerp(a, b, (i + 1f) / n), Mathf.Lerp(z, y, (i + 1f) / n), 0.12f), face = -new Vector3(p.x + q.x, p.y + q.y, 0f).normalized, w = Vector3.Cross(q - p, face).normalized * thick * 0.5f;
                    k.Quad(p - w, p + w, q + w, q - w, face);
                }
            }
            void Circle(MeshKit k, float a, float z, float r, float thick, int n = 14)
            {
                for (int i = 0; i < n; i++) { float u = i * Tunnel.TwoPi / n, v = (i + 1f) * Tunnel.TwoPi / n; Line(k, a + Mathf.Cos(u) * r / Wall, z + Mathf.Sin(u) * r, a + Mathf.Cos(v) * r / Wall, z + Mathf.Sin(v) * r, thick); }
            }
            var named = new List<Vector2>();
            for (int i = 0; i < 560; i++)
            {
                float z = Hash(i, 6630) * Period, off = (Hash(i, 6631) + Hash(i, 6632) + Hash(i, 6633) - 1.5f) * 1.05f, arm = -z / Period * Tunnel.TwoPi + (i % 2) * Mathf.PI, a = Mathf.Repeat(arm + off, Tunnel.TwoPi), much = Hash(i, 6634);
                float size = Mathf.Lerp(0.16f, 0.5f, much * much);
                if (i % 31 == 0) { Point(hot, a, z, 1.5f + 0.9f * much); Circle(small, a, z, 1.2f, 0.07f); named.Add(new Vector2(a, z)); }
                // One in seven went out long ago: the cut is there, and nothing in it.
                else if (i % 7 == 3) Circle(dead, a, z, 0.35f + size, 0.1f, 8);
                else Point(much > 0.55f ? big : small, a, z, size * 1.5f);
            }
            for (int i = 0; i < named.Count; i++)
            {
                // Each named star joined to the nearest that comes after it, and its number cut beside it in short strokes.
                Vector2 p = named[i];
                float best = 26f;
                int to = -1;
                for (int k = 0; k < named.Count; k++)
                {
                    float over = Mathf.DeltaAngle(p.x * Mathf.Rad2Deg, named[k].x * Mathf.Rad2Deg) * Mathf.Deg2Rad * Wall, along = named[k].y - p.y, d = Mathf.Sqrt(over * over + along * along);
                    if (along > 0.5f && d < best) { best = d; to = k; }
                }
                if (to >= 0) { float turn = Mathf.DeltaAngle(p.x * Mathf.Rad2Deg, named[to].x * Mathf.Rad2Deg) * Mathf.Deg2Rad, cut = 1.7f / best; Line(small, p.x + turn * cut, Mathf.Lerp(p.y, named[to].y, cut), p.x + turn * (1f - cut), Mathf.Lerp(p.y, named[to].y, 1f - cut), 0.1f); }
                for (int k = 0; k < 5; k++) { float a = p.x + (2.2f + 0.42f * k) / Wall, half = 0.25f + 0.3f * Hash(k + 5 * i, 6635); Line(small, a, p.y - half, a, p.y + half, 0.1f); }
            }
            Transform sky = Node("Inlay", Vector3.zero);
            MeshKit.Child(sky, "Stars", big.Build("stars"), star, Vector3.zero, Vector3.zero); MeshKit.Child(sky, "Fine Work", small.Build("fine work"), fine, Vector3.zero, Vector3.zero); MeshKit.Child(sky, "Named Stars", hot.Build("named stars"), white, Vector3.zero, Vector3.zero); MeshKit.Child(sky, "Dead Stars", dead.Build("dead stars"), gone, Vector3.zero, Vector3.zero);
            Strew(sky, Period);

            // A reading ring now and then: a graduated hoop on four stand-offs, with a sight that somebody could once set.
            Transform[] rings =
            {
                Model("Reading Ring", of =>
                {
                    of(brass).Hoop(Vector3.zero, Vector3.right, Vector3.up, 21.6f, 0.55f, 60, 8); of(dull).Hoop(new Vector3(0f, 0f, 1.6f), Vector3.right, Vector3.up, 22.4f, 0.34f, 60, 6);
                    for (int i = 0; i < 72; i++) { float a = i * Tunnel.TwoPi / 72f; of(brass).Beam(Around(a, 22f, 0f), Around(a, i % 6 == 0 ? 23.8f : 22.9f, 0f), 0.16f); }
                    for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 4f; Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); Slab(of(dull), Around(a, 24.6f, 0.8f), new Vector3(5f, 1.3f, 1.6f), 0.3f, q); Slab(of(brass), Around(a, 26.6f, 0.8f), new Vector3(1.2f, 4f, 4.4f), 0.4f, q); }
                    float at = 0.62f;
                    Quaternion sight = Quaternion.Euler(0f, 0f, at * Mathf.Rad2Deg);
                    Slab(of(dull), Around(at, 21.4f, -0.9f), new Vector3(3.4f, 2.2f, 1.6f), 0.4f, sight); of(brass).Rod(Around(at, 20.6f, -3f), Around(at, 20.6f, 2.6f), 0.5f, 12); of(star).Box(Around(at, 20.6f, -3.1f), new Vector3(0.5f, 0.5f, 0.1f), sight);
                })
            };
            Lantern(rings[0], Around(0.62f, 20.6f, -3.6f), 5f, Gold * 0.4f, 0f, 0f);
            for (int i = 0; i < 4; i++) Astride(Pick(rings, i), (i + 0.5f) * Span / 4f);
            Specks(40, Shine(t => Color.Lerp(t.Fog, Gold, 0.4f)), new Vector3(0.04f, 0.04f, 0.04f), Vector3.zero, 22f, 1f, 6640);
        }

        /// <summary>The landmark of the Chart: the galaxy whole, laid flat in enamel and gold, and the rule that still goes round over it.</summary>
        Transform Galaxy()
        {
            Transform end = Node("The Galaxy", Vector3.zero);
            Material field = Ramp(t => t.Background * 0.8f, t => Color.Lerp(t.Background, t.Fog, 0.8f), t => Color.Lerp(t.Fog, Gold, 0.24f), t => Color.Lerp(t.Fog, Gold, 0.62f));
            Material[] frame = Tones(6, t => t.Background * 0.7f, t => Color.Lerp(Brass, Gold, 0.3f)), stars = Tones(4, t => Color.Lerp(t.Fog, Gold, 0.35f), t => Color.Lerp(Gold, Color.white, 0.3f) * 1.05f);
            const float Radius = 58f;
            Quaternion lie = Quaternion.Euler(24f, -20f, 0f);
            Transform disc = Joint(end, new Vector3(0f, 2f, 18f));
            disc.localRotation = lie;
            float Arm(float r, float a) => Mathf.Pow(0.5f + 0.5f * Mathf.Cos(2f * (a - 2.5f * Mathf.Log(1f + r / 7f))), 2.4f);
            // The ground of it: lighter where the arms lie, dark between, a warm heart.
            Mesh plate = Modelling.Sheet("galaxy", 96, 26, (i, j) => Around(i / 96f * Tunnel.TwoPi, Mathf.Max(0.05f, j / 26f * Radius), 0f), Vector3.back);
            Modelling.Shade(disc, plate, field, (v, n) =>
            {
                float r = new Vector2(v.x, v.y).magnitude, a = Mathf.Atan2(v.y, v.x);
                return 0.1f + Mathf.Exp(-r * r / 130f) * 0.8f + Arm(r, a) * Mathf.Exp(-r / 34f) * (0.42f + 0.3f * Modelling.Noise(v * 0.13f, 81f));
            });
            var cut = new MeshKit[4];
            for (int i = 0; i < 4; i++) cut[i] = new MeshKit();
            for (int i = 0; i < 2600; i++)
            {
                float r = Radius * 0.96f * Mathf.Pow(Hash(i, 6650), 0.75f), a = Hash(i, 6651) * Tunnel.TwoPi;
                if (Hash(i, 6652) > 0.06f + Arm(r, a) * 1.1f + Mathf.Exp(-r * r / 90f)) continue;
                float much = Hash(i, 6653), size = 0.24f + 0.62f * much * much * much;
                Vector3 c = Around(a, r, -0.3f);
                cut[Mathf.Min(3, (int)(much * 4f))].Quad(c + Vector3.left * size, c + Vector3.up * size, c + Vector3.right * size, c + Vector3.down * size, Vector3.back);
            }
            for (int i = 0; i < 4; i++) MeshKit.Child(disc, "stars", cut[i].Build("galaxy stars"), stars[i], Vector3.zero, Vector3.zero);
            Shape(disc, "galaxy rim", frame, s =>
            {
                s.Hoop(Vector3.zero, Vector3.right, Vector3.up, Radius + 2f, 2.4f, 72, 8); s.Hoop(new Vector3(0f, 0f, 2f), Vector3.right, Vector3.up, Radius + 8f, 1.6f, 72, 8);
                for (int i = 0; i < 72; i++) { float a = i * Tunnel.TwoPi / 72f; s.Box(Around(a, Radius + 5.2f, 0f), new Vector3(i % 6 == 0 ? 4.6f : 2.4f, 0.7f, 1f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
                for (int i = 0; i < 6; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 6f; Slab(s, Around(a, Radius + 22f, 4f), new Vector3(32f, 6f, 4f), 1.4f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            });
            rule = Joint(disc, new Vector3(0f, 0f, -2.4f));
            Shape(rule, "rule", frame, s =>
            {
                Slab(s, new Vector3(27f, 0f, 0f), new Vector3(60f, 1.5f, 1f), 0.3f); Slab(s, new Vector3(-10f, 0f, 0f), new Vector3(16f, 2.6f, 1f), 0.4f);
                s.Lathe(new[] { new Vector2(0f, -1.4f), new Vector2(2.4f, -1.2f), new Vector2(3.2f, 0f) }, 20, Vector3.zero, Onward); s.Hoop(new Vector3(44f, 0f, 0f), Vector3.right, Vector3.up, 3f, 0.4f, 24, 6);
            });
            Lit(end, new Vector3(0f, 2f, 8f), 46f, 38f, Gold, 0.2f);
            return end;
        }

        // ---------------------------------------------------------------- the Tight Core

        /// <summary>The ratchet that has never let it back: a ring of raked teeth as high as houses and three pawls dropped in them.</summary>
        void Ratchet()
        {
            Material dark = Solid(t => new Color(0.085f, 0.1f, 0.13f), 0.06f, Surface.Plate, 5f), blue = Solid(t => Steel * 0.52f, 0.09f, Surface.Plate, 9f), pale = Solid(t => Steel * 0.72f, 0.1f, Surface.Plate, 9f), bright = Solid(t => new Color(0.55f, 0.6f, 0.65f) * 0.9f, 0.11f, Surface.Plate, 6f), brass = Solid(t => Brass * 0.7f, 0.1f, Surface.Plate, 6f), lamp = Shine(t => Cold * 1.3f);
            bright.SetFloat("_Gloss", 0.5f);
            Transform g = Node("Ratchet", Vector3.zero);
            Mass(g, new[] { dark }, (a, u) => 15.6f, -7f, 9f, 96f, 74f, 74f, 0f, (a, r, face) => 0, 56);
            Dressed(g, "Ratchet Works", of =>
            {
                Cladding(of(blue), of(pale), a => 40f, 92f, 70f, 70f, -7.4f, 13f, 9f, 6660);
                of(pale).Lathe(new[] { new Vector2(15.2f, -6f), new Vector2(15.2f, -11f), new Vector2(16.2f, -12.4f), new Vector2(24f, -12.4f), new Vector2(24.6f, -11.6f), new Vector2(24.6f, -6f) }, 64, Vector3.zero, Onward);
                const int Teeth = 24;
                for (int i = 0; i < Teeth; i++)
                {
                    // Steep on the side that holds, long on the side that slips.
                    float a = i * Tunnel.TwoPi / Teeth, b = (i + 1f) * Tunnel.TwoPi / Teeth;
                    Vector3 root = Around(a, 24.4f, 0f), tip = Around(a + 0.03f, 31.4f, 0f), end = Around(b, 24.4f, 0f), near = Vector3.back * 12f, far = Vector3.back * 6.5f, out01 = Around((a + b) * 0.5f, 1f, 0f);
                    Sculpt s = of(bright);
                    s.Face(root + near, tip + near, end + near, end + near, Vector3.back); s.Face(root + near, tip + near, tip + far, root + far, Vector3.Cross(out01, Vector3.back)); s.Face(tip + near, end + near, end + far, tip + far, out01);
                    if (i % 2 == 0) of(dark).Rod(Around(a, 20f, -12.2f), Around(a, 20f, -13.4f), 0.9f, 6);
                }
                for (int i = 0; i < 3; i++)
                {
                    float a = (90f + 120f * i) * Mathf.Deg2Rad;
                    Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                    Vector3 P(float x, float y, float z) => q * new Vector3(x, y, z);
                    // A pawl: its pin and boss, the arm down to the tooth it holds, the spring behind.
                    of(blue).Rod(P(15f, 41f, -8f), P(15f, 41f, -15f), 4.6f, 20); of(brass).Rod(P(15f, 41f, -15f), P(15f, 41f, -16.4f), 2.4f, 16);
                    Slab(of(pale), P(8f, 36.6f, -11.5f), new Vector3(17f, 5.4f, 5f), 1.2f, q * Quaternion.Euler(0f, 0f, 32f)); Slab(of(bright), P(1.6f, 32.4f, -11.5f), new Vector3(4f, 3f, 5f), 0.8f, q * Quaternion.Euler(0f, 0f, 32f));
                    for (int k = 0; k < 6; k++) of(brass).Hoop(P(6f + 0.5f * k, 41f + 2.1f * k, -11.5f), q * Vector3.right, Vector3.forward, 2f, 0.42f, 14, 5);
                    Slab(of(blue), P(9.6f, 55f, -11f), new Vector3(9f, 4f, 7f), 1f, q); of(lamp).Box(P(15f, 41f, -16.6f), new Vector3(1f, 1f, 0.2f), q);
                }
            });
            Portal(g);
        }

        void Tight()
        {
            // Four turns abreast, tempered: the same blue steel, a shade apart where the heat took it.
            Material[] turns = { Solid(t => new Color(0.29f, 0.37f, 0.48f) * 0.86f, 0.1f, Surface.Plate, 11f), Solid(t => new Color(0.27f, 0.36f, 0.49f) * 0.8f, 0.1f, Surface.Plate, 11f), Solid(t => new Color(0.33f, 0.36f, 0.47f) * 0.84f, 0.1f, Surface.Plate, 11f), Solid(t => new Color(0.31f, 0.39f, 0.46f) * 0.88f, 0.1f, Surface.Plate, 11f) };
            Material dark = Solid(t => t.Background * 0.8f, 0.04f), iron = Solid(t => Steel * 0.42f, 0.08f, Surface.Plate, 5f), pale = Solid(t => Steel * 0.95f, 0.11f, Surface.Plate, 6f), brass = Solid(t => Brass * 0.6f, 0.1f, Surface.Plate, 5f);
            Material glow = Shine(t => Cold * 0.42f), lamp = Shine(t => Cold * 1.2f);
            foreach (Material m in turns) { m.SetFloat("_Gloss", 0.58f); m.SetFloat("_Relief", 0.3f); }
            const float Pitch = 60f, Drift = 15f, Half = Pitch / 8f;
            // Each turn rounded toward us and rubbed flat along the middle, hard up against the next.
            var section = new[] { new Vector2(22.6f, -Half), new Vector2(24f, -Half), new Vector2(24f, Half), new Vector2(22.6f, Half), new Vector2(20.7f, Half * 0.9f), new Vector2(19.6f, Half * 0.62f), new Vector2(19.2f, Half * 0.26f), new Vector2(19.2f, -Half * 0.26f), new Vector2(19.6f, -Half * 0.62f), new Vector2(20.7f, -Half * 0.9f) };
            Wind("Turn", section, Pitch, -1f, 4, 38, turns, true, Drift);
            Wind("Turn Gap", new[] { new Vector2(22f, -0.12f), new Vector2(22.6f, -0.12f), new Vector2(22.6f, 0.12f), new Vector2(22f, 0.12f) }, Pitch, -1f, 4, 30, new[] { glow }, false, Drift, 0.5f);

            // Guides that the winding runs through, standing still while it goes: a ring of shoes on a yoke, worn bright.
            Transform[] guides =
            {
                Model("Guide", of =>
                {
                    of(iron).Lathe(new[] { new Vector2(17.6f, -1.8f), new Vector2(16.8f, -1.2f), new Vector2(16.8f, 1.2f), new Vector2(17.6f, 1.8f), new Vector2(18.8f, 1.8f) }, 56, Vector3.zero, Onward); of(iron).Lathe(new[] { new Vector2(18.8f, -1.8f), new Vector2(17.6f, -1.8f) }, 56, Vector3.zero, Onward);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = (i + 0.5f) * Tunnel.TwoPi / 10f;
                        Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        Slab(of(pale), Around(a, 18f, 0f), new Vector3(1.8f, 4.4f, 9f), 0.5f, q); Slab(of(brass), Around(a, 17f, 0f), new Vector3(1f, 2.2f, 5f), 0.3f, q);
                        for (int e = -1; e <= 1; e += 2) of(iron).Rod(Around(a, 17.2f, e * 3.6f), Around(a, 16.6f, e * 3.6f), 0.5f, 6);
                        if (i % 5 == 1) of(lamp).Box(Around(a, 16.4f, 0f), new Vector3(0.2f, 0.4f, 2f), q);
                    }
                })
            };
            for (int i = 0; i < 4; i++) Astride(Pick(guides, i), (i + 0.5f) * Span / 4f);
            for (int i = 0; i < 5; i++) { Transform t = Node("Glint", Vector3.zero); Lantern(t, Around(1.1f + 2.4f * i, 17f, 0f), 24f, Cold * 0.09f, 0f, 0f); Astride(t, (i + 0.3f) * Span / 5f); }
            Specks(50, Shine(t => Color.Lerp(t.Fog, Cold, 0.5f)), new Vector3(0.04f, 0.04f, 0.22f), Vector3.zero, 17f, 1.25f, 6670);
        }

        /// <summary>The landmark of the Tight Core: the arbor, end on, with the winding made fast to it. Dark in the middle, light at the rim.</summary>
        Transform Arbor()
        {
            Transform end = Node("The Arbor", Vector3.zero);
            Material[] face = Tones(7, t => t.Background * 0.75f, t => Color.Lerp(t.Rock, t.Accent, 0.35f) * 1.05f), quiet = Tones(5, t => t.Background * 0.7f, t => Color.Lerp(t.Background, t.Fog, 1.05f));
            Material thin = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.55f));
            var c = new Vector3(0f, 0f, 16f);
            Shape(end, "wound turns", face, s =>
            {
                // The last turns on it, edge on, one outside another.
                for (int k = 0; k < 5; k++) { float r = 44f + 9.4f * k, z = 4f - 2.4f * k; s.Lathe(new[] { new Vector2(r, z), new Vector2(r + 1f, z - 2f), new Vector2(r + 7.4f, z - 2.6f), new Vector2(r + 8.6f, z - 1f), new Vector2(r + 8.6f, z + 3f) }, 72, c, Onward); }
            }, 0.1f);
            Shape(end, "arbor", face, s =>
            {
                s.Lathe(new[] { new Vector2(28f, 0f), new Vector2(29f, -3f), new Vector2(39f, -3f), new Vector2(41.4f, 0f), new Vector2(42.6f, 5f) }, 72, c, Onward);
                // The hook that holds the end of the coil, and keys driven in round the shoulder.
                Slab(s, c + new Vector3(37f, 21f, -5f), new Vector3(19f, 9f, 7f), 2.4f, Quaternion.Euler(0f, 0f, 34f)); Slab(s, c + new Vector3(46f, 14f, -5f), new Vector3(7f, 16f, 7f), 2.2f, Quaternion.Euler(0f, 0f, 20f));
                for (int i = 0; i < 12; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 12f; if (i == 0 || i == 1) continue; Slab(s, c + Around(a, 34f, -4f), new Vector3(7f, 2.8f, 3f), 0.7f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            }, 0.1f);
            Shape(end, "arbor socket", quiet, s =>
            {
                // Inward it only goes down, step under step, to a square hole: nothing there to look at but what is in front of it.
                s.Lathe(new[] { new Vector2(22f, 5f), new Vector2(23f, 3f), new Vector2(27.4f, 3f), new Vector2(28f, 0f) }, 64, c, Onward); s.Lathe(new[] { new Vector2(15f, 9f), new Vector2(16f, 7f), new Vector2(21.6f, 7f), new Vector2(22f, 5f) }, 56, c, Onward); s.Lathe(new[] { new Vector2(0f, 12f), new Vector2(14.6f, 12f), new Vector2(15f, 9f) }, 48, c, Onward);
                for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Tunnel.TwoPi / 4f; Slab(s, c + Around(a, 9.6f, 10.6f), new Vector3(3f, 15f, 2.4f), 0.6f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            }, 0.1f);
            Dressed(end, "Rim Light", of => { for (int i = 0; i < 26; i++) { float a = 0.1f + i * 0.058f; of(thin).Beam(c + Around(a, 41.8f, -1.4f), c + Around(a + 0.058f, 41.8f, -1.4f), 0.5f); } });
            Lit(end, new Vector3(46f, 40f, 0f), 80f, 60f, Cold, 0.16f);
            return end;
        }
    }
}
