using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 25, Whalefall (RSG-T269): the skeleton of something longer than a city. The Nave, down inside the cage of its ribs with the
    /// spine for a roof; out, once the skull is behind (Act03B.SkullPassage), through a hole worn in the shoulder blade on to the Fall
    /// Ground, the plain it came down on, where jaws stand up like gates among smoking vents; and in at the broken end of a long bone to
    /// the Marrow, a porous honeycomb with an ember behind it, which the Carrion has made its nest.
    /// </summary>
    public sealed class WhalefallStretches : SeaPlace
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Own<WhalefallStretches>(25);

        static readonly Color Ember = new Color(1f, 0.36f, 0.12f);

        protected override District[] Stretch() => new[]
        {
            new District
            {
                Name = "The Nave", Build = Nave, Mark = Skull, Up = 2f,
                Look = t => { t.FogStart = 32f; t.FogEnd = 168f; },
                Air = new Surrounds.Place { Banks = 26, Thick = 0.26f, Size = 28f, From = 190f, To = 350f }
            },
            new District
            {
                Name = "The Fall Ground", From = 0.54f, Gate = Scapula, Build = FallGround, Mark = Flipper,
                Look = t => { t.Rock = new Color(0.4f, 0.38f, 0.32f); t.Accent = new Color(1f, 0.62f, 0.34f); t.Fog = new Color(0.075f, 0.1f, 0.115f); t.Background = new Color(0.022f, 0.034f, 0.048f); t.FogStart = 40f; t.FogEnd = 190f; },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.36f, Size = 34f, Pale = 0.2f, From = 200f, To = 340f }
            },
            new District
            {
                Name = "The Marrow", From = 0.69f, Gate = BoneEnd, Build = Marrow, Mark = Core, Closed = true,
                Look = t => { t.Rock = new Color(0.44f, 0.36f, 0.28f); t.Accent = new Color(1f, 0.5f, 0.22f); t.Fog = new Color(0.125f, 0.042f, 0.026f); t.Background = new Color(0.04f, 0.012f, 0.01f); t.FogStart = 22f; t.FogEnd = 140f; },
                Air = new Surrounds.Place { Banks = 12, Thick = 0.14f, Size = 16f, Tint = 0.3f }
            }
        };

        Material[] Bone(float dark, float pale) => Run(4, dark, pale, Surface.Rock, 10f, t => t.Rock, 0.2f);

        // ---------------------------------------------------------------- the Nave

        const int Joints = 24;
        const float Apart = Span / Joints;

        async void Nave()
        {
            Material[] bone = Bone(0.8f, 1.2f);
            Material life = Shine(t => t.Accent * 0.95f), crust = Solid(t => Color.Lerp(t.Rock * 0.6f, Turned(t.Accent, 0.06f, 0.8f, 0.4f), 0.45f), 0.15f, Surface.Hide, 6f), disc = Solid(t => Color.Lerp(t.Rock * 0.35f, t.Accent, 0.3f) * 0.7f, 0.3f), skin = Solid(t => Color.Lerp(t.Rock * 0.45f, t.Fog, 0.3f), 0.12f, Surface.Hide, 7f);
            Mesh[] joint = { Bones.Vertebra(Apart, true), Bones.Vertebra(Apart, false) };
            await Slices.Breath;
            Mesh cushion = new Sculpt().Tube(new[] { new Vector3(0f, 0f, Apart * 0.5f - 0.9f), new Vector3(0f, 0f, Apart * 0.5f), new Vector3(0f, 0f, Apart * 0.5f + 0.9f) }, new[] { 2f, 2.5f, 2f }, 12).Done("cushion");
            const int kinds = 4;
            var rib = new Mesh[kinds, 2];
            var lights = new Mesh[kinds, 2];
            var shells = new Mesh[kinds, 2];
            await Slices.Breath;
            for (int k = 0; k < kinds; k++) for (int s = 0; s < 2; s++) { rib[k, s] = Bones.Rib(k, s * 2 - 1, out lights[k, s], out shells[k, s]); Smooth(rib[k, s]); }
            var hide = new Mesh[3][];
            await Slices.Breath;
            for (int k = 0; k < 3; k++) hide[k] = Hide(k);
            for (int i = 0; i < Joints; i++)
            {
                await Slices.Breath;
                // The keel of a cathedral overhead: the spine runs true, and the ribs come down from it on both hands.
                Transform n = Node("Joint", Vector3.zero);
                Material b = bone[(i * 3) % 4];
                Part(n, "Vertebra", joint[i % 5 == 2 ? 1 : 0], b, new Vector3(0f, 21f, 0f), Vector3.zero, Vector3.one);
                Part(n, "Cushion", cushion, disc, new Vector3(0f, 21f, 0f), Vector3.zero, Vector3.one);
                for (int s = 0; s < 2; s++)
                {
                    int roll = (i * 7 + s * 5) % 12, kind = roll < 7 ? 0 : roll < 10 ? 1 : roll < 11 ? 2 : 3;
                    Vector3 hinge = Bones.Hinge(s * 2 - 1);
                    Part(n, "Rib", rib[kind, s], b, hinge, Vector3.zero, Vector3.one);
                    Part(n, "Life", lights[kind, s], life, hinge, Vector3.zero, Vector3.one);
                    Part(n, "Crust", shells[kind, s], crust, hinge, Vector3.zero, Vector3.one);
                }
                Stand(n, 0f, 0f, Back + (i + 0.5f) * Apart);
                if (i % 2 == 0) Set("Hide", hide[i / 2 % 3], new[] { skin }, (i + 1f) * Apart, 0f, i % 4 == 0);
            }

            // The silt under it, drifted against the ribs, and what the ribs have let fall.
            Material[] silt = Run(4, 0.42f, 0.74f, Surface.Sand, 14f, t => Color.Lerp(t.Rock, t.Fog, 0.35f), 0.12f);
            Sweep("Silt", Half, 24, z =>
            {
                float u = Round(z);
                var p = new Vector2[23];
                for (int i = 0; i < 23; i++) { float x = (i - 11) * 6f, far = Mathf.Abs(x); p[i] = new Vector2(x, -20.5f + 0.7f * Mathf.Sin(u * 3f + x * 0.2f) + 0.5f * Mathf.Sin(u * 8f + x * 0.07f) + 5.5f * Ease(13f, 24f, far) - 9f * Ease(26f, 60f, far)); }
                return p;
            }, silt, (r, e) => (e * 3 + 1) % 4, 1f);
            for (int i = 0; i < 12; i++)
            {
                await Slices.Breath;
                Sculpt s = new Sculpt(), g = new Sculpt();
                float side = i % 2 * 2f - 1f;
                for (int k = 0; k < 3; k++)
                {
                    // Splinters of rib lying half in the silt.
                    Vector3 at = new Vector3(side * (3f + 5f * k + 3f * Hash(i, k + 420)), -20f, 8f * (Hash(i, k + 424) - 0.5f)), way = new Vector3(Hash(i, k + 428) - 0.5f, 0.12f, Hash(i, k + 432) - 0.5f).normalized * (2.6f + 2f * Hash(i, k + 436));
                    s.Tube(new[] { at - way, at + Vector3.up * 0.7f, at + way }, new[] { 0.75f, 0.8f, 0.2f }, 8, 0.7f);
                    for (int q = 0; q < 3; q++) g.Lump(at + way * (0.3f * q - 0.2f) + Vector3.up * 1.4f, Vector3.one * (0.14f + 0.12f * Hash(i, q + 440)), Quaternion.identity, 0f, 5, 3);
                }
                Set("Splinters", Cast("splinters", true, s, g), new[] { bone[i % 4], life }, (i + 0.5f) * Span / 12f);
            }

            // Others of its kind lie farther out: ribs like bare hills in the murk.
            Mesh hill = null;
            await Slices.Breath;
            {
                var s = new Sculpt();
                for (int i = 0; i < 6; i++)
                {
                    var p = new Vector3[8];
                    var r = new float[8];
                    for (int k = 0; k < 8; k++) { float a = Mathf.Lerp(-0.5f, 2.5f - 0.2f * (i % 3), k / 7f); p[k] = new Vector3(-Mathf.Cos(a) * 26f, Mathf.Sin(a) * 38f, (i - 2.5f) * 8f + 3f * Mathf.Sin(a)); r[k] = 2.6f * Mathf.Pow(1f - k / 7.01f, 0.5f); }
                    s.Tube(p, r, 8, 0.7f);
                }
                hill = s.Done("far ribs");
                Smooth(hill);
            }
            for (int i = 0; i < 6; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f;
                Transform t = Node("Far Ribs", Vector3.zero);
                Part(t, "Far Ribs", hill, bone[0], Vector3.zero, new Vector3(0f, side > 0f ? 180f : 0f, 7f * (Hash(i, 450) - 0.5f)), Vector3.one * (0.8f + 0.4f * Hash(i, 451)));
                Stand(t, side * (74f + 16f * Hash(i, 452)), -30f, Back + (i + 0.5f) * Span / 6f);
            }
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float side = i % 2 * 2f - 1f; Card(true, i, new Vector3(side * (17f + 9f * Hash(i, 455)), 6f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, side * -16f), new Vector2(6f + 5f * Hash(i, 456), 52f), 0.15f, t => t.Accent, 0.5f); }
        }

        /// <summary>What is left of the hide between two ribs: a torn curtain hanging outside them on the right.</summary>
        static Mesh[] Hide(int kind)
        {
            var s = new Sculpt();
            const int across = 7, down = 10;
            Vector3 P(int i, int j)
            {
                float a = Mathf.Lerp(76f, -30f - 24f * Hash(i, kind + 460), j / (float)down) * Mathf.Deg2Rad, r = 21.4f + 1.4f * Mathf.Sin(i * 1.3f + j * 0.5f) + 0.7f * Hash(i * 11 + j, kind + 461);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, (i / (float)across - 0.5f) * Apart * 0.94f);
            }
            for (int i = 0; i < across; i++)
                for (int j = 0; j < down; j++)
                {
                    // Holes, more of them the lower it hangs.
                    if (Hash(i * 13 + j, kind + 462) < 0.08f + 0.36f * j / down) continue;
                    s.Sheet(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1));
                }
            return Cast("hide", false, s);
        }

        /// <summary>
        /// The landmark: the skull at the end of the spine, turned three-quarters away: a long toothed beak toward you on the
        /// left, the eye's hollow under its brow, the pit behind it, the jaw dropped. Shaped as one solid and lit corner by corner.
        /// </summary>
        Transform Skull()
        {
            Transform end = Node("The Skull", Vector3.zero);
            Material bone = Ramp(t => t.Background * 0.45f, t => Color.Lerp(t.Background, t.Fog, 0.5f), t => Color.Lerp(t.Fog, t.Rock, 0.4f), t => Color.Lerp(t.Fog, t.Rock * 1.25f, 0.75f), t => Color.Lerp(t.Rock * 1.5f, t.Accent, 0.16f));
            MeshKit.Child(end, "Skull", MeshKit.Keep("whale skull", Carved), bone, Vector3.zero, Vector3.zero);
            Before(end).Glow(new Vector3(4f, 14f, 16f), new Vector3(130f, 90f, 1f), t => t.Accent * 0.2f);
            return end;
        }

        static float Ball(Vector3 p, float x, float y, float z, float a, float b, float c)
        {
            p.x -= x; p.y -= y; p.z -= z;
            float k = Mathf.Sqrt(p.x * p.x / (a * a) + p.y * p.y / (b * b) + p.z * p.z / (c * c));
            return (k - 1f) * Mathf.Min(a, Mathf.Min(b, c));
        }
        static float Limb(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            Vector3 d = b - a, o = p - a;
            float u = Mathf.Clamp01(Vector3.Dot(o, d) / d.sqrMagnitude);
            return (o - d * u).magnitude - (ra + (rb - ra) * u);
        }
        static float Join(float a, float b, float soft) { float h = Mathf.Max(soft - Mathf.Abs(a - b), 0f) / soft; return Mathf.Min(a, b) - h * h * soft * 0.25f; }
        static float Less(float a, float b, float soft) => -Join(-a, b, soft);

        /// <summary>How far a point is from the skull: beak along x, crown up y, the side you see at z above 0.</summary>
        static float Bony(Vector3 p)
        {
            var even = new Vector3(p.x, p.y, Mathf.Abs(p.z));
            float d = Ball(p, 0f, 0f, 0f, 14f, 10.5f, 11.5f);
            d = Join(d, Ball(p, -9f, 7f, 0f, 4f, 7f, 9f), 4f);
            d = Join(d, Limb(new Vector3(p.x, p.y, p.z * 0.8f), new Vector3(8f, -1f, 0f), new Vector3(48f, -9.5f, 0f), 7.6f, 1.9f), 6f);
            d = Join(d, Limb(p, new Vector3(4f, 8.5f, 0f), new Vector3(33f, -2f, 0f), 2.4f, 1.2f), 4f);
            d = Join(d, Ball(even, 11f, 4.6f, 9f, 7.5f, 2.3f, 5f), 2.5f);
            d = Join(d, Ball(even, -9f, -5f, 11.5f, 4.4f, 5.5f, 4f), 3f);
            d = Less(d, Ball(even, 10.5f, -0.7f, 12f, 5f, 3.7f, 7f), 1.4f);
            d = Less(d, Ball(even, -1.5f, 1.8f, 14f, 6.8f, 5.4f, 6f), 2f);
            // The nose, high on the beak, its rim broken; and a hole knocked in the crown.
            d = Less(d, Ball(p, 21f, 5.4f, 1.8f, 6f, 3.4f, 2.5f), 1f);
            d = Less(d, Ball(p, 27f, 3.6f, 3.4f, 2.4f, 2.6f, 1.5f), 0.8f);
            d = Less(d, Ball(p, -4f, 9.6f, 6.5f, 2.6f, 3.4f, 2.2f), 0.7f);
            d = Join(d, Limb(even, new Vector3(15f, -4f, 9.5f), new Vector3(-8f, -5.4f, 14f), 1.1f, 1.7f), 1.6f);
            // The jaw, dropped at the hinge and bowed out.
            float jaw = Join(Limb(even, new Vector3(-8f, -10f, 11.5f), new Vector3(8f, -17f, 10f), 2.1f, 2.9f), Limb(even, new Vector3(8f, -17f, 10f), new Vector3(43f, -20.5f, 1.4f), 2.7f, 1.3f), 2f);
            jaw = Join(jaw, Ball(even, 0f, -10.5f, 11.4f, 3.4f, 4.4f, 1.2f), 2f);
            d = Mathf.Min(d, jaw);
            if (d < 5f && p.x > 14f)
                for (int i = 0; i < 11; i++)
                {
                    if (i == 3 || i == 8) continue;
                    float x = 17f + 2.6f * i, u = i / 10f, side = Mathf.Lerp(6.6f, 2.2f, u), up = -7f - 3.6f * u, low = -17f - 1.6f * u, long_ = 2.9f - 1.1f * u;
                    d = Mathf.Min(d, Limb(even, new Vector3(x, up, side), new Vector3(x - 0.7f, up - long_, side + 0.3f), 0.75f, 0.12f));
                    if (i != 5) d = Mathf.Min(d, Limb(even, new Vector3(x + 1.2f, low, Mathf.Lerp(8f, 2.4f, u)), new Vector3(x + 0.6f, low + 1.6f + long_, Mathf.Lerp(7.8f, 2.4f, u)), 0.75f, 0.12f));
                }
            // Worn: pitted and gnawed at the edges, cracked along the seams.
            if (d < 1.5f) d += 0.55f * Modelling.Noise(p * 0.32f, 31f) + 0.3f * Modelling.Noise(p * 0.9f, 57f) + 0.32f * Mathf.Exp(-Mathf.Abs(Modelling.Noise(p * 0.13f, 12f)) * 38f);
            return d;
        }

        static Mesh Carved()
        {
            const int across = 72, along = 61;
            const float left = -62f, low = -39f, step = 1.35f, size = 1.3f, shown = 0.76f, flat = 0.28f;
            Quaternion turn = Quaternion.Inverse(Quaternion.Euler(0f, 222f, 0f) * Quaternion.Euler(0f, 0f, -5f));
            float Far(Vector3 at) => Bony(turn * (at / size)) * size;
            bool Hit(float x, float y, out Vector3 at)
            {
                at = new Vector3(x, y, -74f);
                for (int i = 0; i < 60 && at.z < 40f; i++) { float d = Far(at); if (d < 0.06f) return true; at.z += Mathf.Max(0.05f, d * 0.85f); }
                return false;
            }
            Vector3 sun = new Vector3(-0.35f, 0.8f, -0.48f).normalized;
            int wide = across + 1;
            var v = new Vector3[wide * (along + 1)];
            var uv = new Vector2[v.Length];
            var on = new bool[v.Length];
            for (int k = 0; k < v.Length; k++) on[k] = Hit(left + k % wide * step, low + k / wide * step, out v[k]);
            // The outline: a point off the edge is brought in to where the edge is.
            var held = (bool[])on.Clone();
            for (int k = 0; k < v.Length; k++)
            {
                if (on[k]) continue;
                int x = k % wide, y = k / wide, by = x > 0 && on[k - 1] ? k - 1 : x < across && on[k + 1] ? k + 1 : y > 0 && on[k - wide] ? k - wide : y < along && on[k + wide] ? k + wide
                    : x > 0 && y > 0 && on[k - wide - 1] ? k - wide - 1 : x < across && y > 0 && on[k - wide + 1] ? k - wide + 1 : x > 0 && y < along && on[k + wide - 1] ? k + wide - 1 : x < across && y < along && on[k + wide + 1] ? k + wide + 1 : -1;
                if (by < 0) continue;
                Vector3 off = new Vector3(left + x * step, low + y * step, 0f), good = v[by];
                for (int i = 0; i < 4; i++) { if (Hit((off.x + good.x) * 0.5f, (off.y + good.y) * 0.5f, out Vector3 mid)) good = mid; else off = mid; }
                v[k] = good;
                held[k] = true;
            }
            for (int k = 0; k < v.Length; k++)
            {
                if (!held[k]) continue;
                Vector3 p = v[k];
                const float e = 0.35f;
                float d = Far(p);
                Vector3 n = new Vector3(Far(p + Vector3.right * e) - d, Far(p + Vector3.up * e) - d, Far(p + Vector3.forward * e) - d).normalized;
                float open = Mathf.Clamp01(Far(p + n * 1.6f) / 1.6f) * 0.45f + Mathf.Clamp01(Far(p + n * 5f) / 5f) * 0.55f, shade = 1f, go = 1.2f;
                for (int i = 0; i < 9 && go < 40f; i++) { float s = Far(p + n * 0.4f + sun * go); shade = Mathf.Min(shade, Mathf.Clamp01(0.15f + 7f * s / go)); go += Mathf.Max(1f, s); }
                float tone = open * open * (0.16f + 0.78f * Mathf.Max(0f, Vector3.Dot(n, sun)) * shade + 0.12f * Mathf.Max(0f, -n.z)) + 0.02f;
                uv[k] = new Vector2(Mathf.Clamp(tone, 0.01f, 0.99f), 0.5f);
            }
            var t = new List<int>();
            void Tri(int a, int b, int c) { if (held[a] && held[b] && held[c] && (on[a] || on[b] || on[c])) { t.Add(a); t.Add(b); t.Add(c); } }
            for (int y = 0; y < along; y++) for (int x = 0; x < across; x++) { int a = y * wide + x; Tri(a, a + wide, a + wide + 1); Tri(a, a + wide + 1, a + 1); }
            for (int k = 0; k < v.Length; k++) v[k] = held[k] ? new Vector3(v[k].x + 14f, v[k].y + 6f, v[k].z * flat) * shown : Vector3.zero;
            var m = new Mesh { name = "whale skull", vertices = v, triangles = t.ToArray(), uv = uv };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------------------------------------------------------------- out through the shoulder blade

        async void Scapula()
        {
            Material[] bone = Bone(0.6f, 1.1f);
            Transform g = Hole("Shoulder Blade", bone, (a, u) => 14.6f + 2.6f * Mathf.Abs(Mathf.Sin(a * 1.5f + 0.6f)) + 0.9f * Mathf.Abs(Mathf.Sin(a * 9f + u * 2f)) + 2.6f * Mathf.Abs(u - 0.5f), a => 78f + 14f * Mathf.Sin(a + 0.7f), -8f, 8f, 1.6f, (a, r, face) => face == 0 ? 0 : r < 20f ? 3 : r < 40f ? 2 : 1);
            // Its ridge, a wall of bone standing off the blade from corner to corner.
            Sculpt ridge = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                await Slices.Breath;
                ridge.Tube(new[] { new Vector3(k * 17f, 10f, -8f), new Vector3(k * 28f, 17f, -12f), new Vector3(k * 46f, 25f, -14f), new Vector3(k * 74f, 34f, -10f) }, new[] { 1f, 3f, 4.4f, 5f }, 12, 0.7f);
                ridge.Tube(new[] { new Vector3(k * 16f, -13f, -8f), new Vector3(k * 26f, -23f, -11f), new Vector3(k * 44f, -40f, -11f) }, new[] { 0.8f, 2.4f, 3.4f }, 10, 0.7f);
            }
            On(g, bone[2], ridge);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Fall Ground

        static float Plain(float x, float z)
        {
            float u = Round(z), far = Mathf.Max(0f, Mathf.Abs(x) - 40f) / 70f;
            return -20.5f + 1.1f * Mathf.Sin(u * 2f + x * 0.05f) + 0.8f * Mathf.Sin(u * 5f - x * 0.09f) + 0.5f * Mathf.Sin(x * 0.31f + u) + 8f * far * far;
        }

        async void FallGround()
        {
            Material[] silt = Run(5, 0.5f, 0.92f, Surface.Sand, 16f, t => Color.Lerp(t.Rock, new Color(0.34f, 0.35f, 0.34f), 0.5f), 0.1f), bone = Bone(0.85f, 1.3f);
            Sweep("Plain", Half, 26, z => { var p = new Vector2[39]; for (int i = 0; i < 39; i++) { float x = (i - 19) * 6f; p[i] = new Vector2(x + 1.4f * Mathf.Sin(Round(z) * 2f + i), Plain(x, z)); } return p; }, silt, (r, e) => (int)(Hash(e / 2, 480) * 4.9f), 1f);

            // Jaws: pairs of them stood up out of the silt where the head of one came down, meeting high over the way, teeth inward.
            var jaw = new Mesh[2][];
            for (int k = 0; k < 2; k++)
            {
                await Slices.Breath;
                Sculpt s = new Sculpt(), teeth = new Sculpt();
                for (int side = -1; side <= 1; side += 2)
                {
                    const int n = 14;
                    var p = new Vector3[n];
                    var r = new float[n];
                    float top = k == 0 || side > 0 ? 1f : 0.62f;      // one of the second pair is broken off short
                    for (int i = 0; i < n; i++)
                    {
                        float u = i / (n - 1f) * top;
                        p[i] = new Vector3(side * (22f + 6f * Mathf.Sin(u * 2.9f) - 9f * u * u * u), Mathf.Lerp(-24f, 38f, u) - 4f * u * u, -13f * u * u + 6f * Mathf.Sin(u * 3f) + 2f * side);
                        r[i] = Mathf.Lerp(4f, 0.8f, Mathf.Pow(u, 0.8f)) * (i == n - 1 && top < 1f ? 0.6f : 1f);
                    }
                    s.Tube(p, r, 11, 0.72f);
                    for (int i = 4; i < n - 1; i++)
                    {
                        Vector3 inward = new Vector3(-side, 0.35f, -0.5f).normalized, foot = p[i] + inward * r[i] * 0.6f;
                        float len = Mathf.Min(3.4f, new Vector2(foot.x, foot.y).magnitude - 14.3f) * (0.7f + 0.3f * Hash(i, k + 491));
                        if (len > 0.7f) teeth.Tube(new[] { foot, foot + (inward + Vector3.back * 0.5f).normalized * len * 0.6f, foot + inward * len + Vector3.back * 0.2f }, new[] { 0.62f, 0.42f, 0f }, 7);
                    }
                }
                jaw[k] = Cast("jaw", true, s, teeth);
            }
            Material ivory = Solid(t => Color.Lerp(t.Rock, Color.white, 0.3f) * 1.1f, 0.16f);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Set("Jaws", jaw[i % 2], new[] { bone[2 + i % 2], ivory }, (i + 0.5f) * Span / 5f, 5f * (Hash(i, 490) - 0.5f), i % 4 == 3);

            // Vertebrae strewn over the plain, each as big as a house, on their sides, silt up to the wings.
            Mesh[] joint = { Bones.Vertebra(10f, true), Bones.Vertebra(10f, false) };
            for (int i = 0; i < 16; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, big = 1.1f + 0.9f * Hash(i, 495), x = side * (25f + 7f * big + 38f * Hash(i, 496) * Hash(i, 497));
                Transform t = Node("Vertebra", Vector3.zero);
                Part(t, "Vertebra", joint[i % 2], bone[i % 4], Vector3.zero, new Vector3(20f * Hash(i, 498), 360f * Hash(i, 499), 30f + 80f * Hash(i, 500)), Vector3.one * big);
                Stand(t, x, Plain(x, 0f) + 1.2f * big, Back + (i + 0.5f * Hash(i, 501)) * Span / 16f);
            }

            // Vents: crooked chimneys built up of their own smoke, worms packed about their feet, lit from under.
            Material[] crust = Run(3, 0.3f, 0.62f, Surface.Rock, 5f, t => new Color(0.36f, 0.27f, 0.22f), 0.08f);
            Material tube = Solid(t => new Color(0.5f, 0.47f, 0.42f), 0.14f), plume = Solid(t => new Color(0.6f, 0.1f, 0.07f), 0.5f), hot = Shine(t => t.Accent * 1.5f);
            for (int i = 0; i < 11; i++)
            {
                await Slices.Breath;
                float side = i % 2 * 2f - 1f, x0 = side * (17.5f + 15f * Hash(i, 510));
                Sculpt a = new Sculpt(), b = new Sculpt(), w = new Sculpt(), h = new Sculpt(), f = new Sculpt();
                for (int c = 0; c < 4; c++)
                {
                    float x = x0 + side * 2.6f * c * Hash(i, c + 511), z = 3.2f * (c - 1.5f), high = (c == 1 ? 15f : 5f) + 8f * Hash(i, c + 515), foot = Plain(x, 0f) - 1f;
                    const int n = 9;
                    var p = new Vector3[n];
                    var r = new float[n];
                    for (int k = 0; k < n; k++) { float u = k / (n - 1f); p[k] = new Vector3(x + 1.1f * Mathf.Sin(u * 5f + i + c), foot + high * u, z + 0.8f * Mathf.Cos(u * 4f + c)); r[k] = (Mathf.Lerp(1.9f, 0.62f, u) + 0.4f * Hash(k * 5 + c, i + 520)) * (k == n - 1 ? 0.8f : 1f); }
                    (c % 2 == 0 ? a : b).Tube(p, r, 9);
                    h.Lump(p[n - 1] + Vector3.up * 0.1f, new Vector3(0.5f, 0.24f, 0.5f), Quaternion.identity, 0f, 8, 4);
                    if (c == 1) Card(false, i, new Vector3(p[n - 1].x, p[n - 1].y + 8f, (i + 0.3f) * Span / 11f), new Vector3(0f, 0f, 90f + side * 8f), new Vector2(21f, 8f), 0.55f, t => new Color(0.05f, 0.045f, 0.045f), 0.9f);
                }
                for (int q = 0; q < 30; q++)
                {
                    float ang = q * 2.399f, r = 1.8f + 0.5f * Mathf.Sqrt(q), x = x0 + Mathf.Cos(ang) * r * 1.3f, z = Mathf.Sin(ang) * r * 1.6f, len = 1.4f + 1.9f * Hash(q, i + 530);
                    Vector3 foot = new Vector3(x, Plain(x, 0f) - 0.4f, z), tip = foot + new Vector3(0.5f * Mathf.Cos(ang), len, 0.4f * Mathf.Sin(ang));
                    w.Tube(new[] { foot, (foot + tip) * 0.5f, tip }, new[] { 0.13f, 0.15f, 0.17f }, 5);
                    f.Tube(new[] { tip, tip + (tip - foot).normalized * 0.7f, tip + (tip - foot).normalized * 1.1f }, new[] { 0.15f, 0.26f, 0f }, 6);
                }
                Set("Vent", Cast("vent", true, a, b, w, f, h), new[] { crust[i % 3], crust[(i + 1) % 3], tube, plume, hot }, (i + 0.3f) * Span / 11f);
                Card(true, i, new Vector3(x0, -16f, (i + 0.3f) * Span / 11f - 2f), Vector3.zero, new Vector2(26f, 12f), 0.24f, t => t.Accent, 1.3f);
            }
        }

        /// <summary>The landmark: the bones of its forelimb stood up out of the plain, a flipper of five long fingers as high as towers.</summary>
        Transform Flipper()
        {
            Transform end = Node("The Flipper", Vector3.zero);
            Material[] tone = Hazes(t => Color.Lerp(t.Rock * 2f, t.Accent, 0.3f), 0.8f);
            Vector3 light = new Vector3(0.75f, 0.35f, -0.4f);
            var s = new Sculpt();
            void Long(Vector3 a, Vector3 b, float thick) => s.Tube(new[] { a, Vector3.Lerp(a, b, 0.1f), Vector3.Lerp(a, b, 0.3f), Vector3.Lerp(a, b, 0.7f), Vector3.Lerp(a, b, 0.9f), b }, new[] { thick * 0.8f, thick * 1.15f, thick * 0.66f, thick * 0.6f, thick * 1.05f, thick * 0.7f }, 12);
            // Two bones of the arm, the wrist in cobbles, then the fingers, joint on joint, falling away to the right.
            Long(new Vector3(-20f, -44f, 0f), new Vector3(-13f, -12f, 0f), 4.6f);
            Long(new Vector3(-6f, -44f, 2f), new Vector3(-3f, -13f, 1f), 3.8f);
            for (int i = 0; i < 9; i++) s.Lump(new Vector3(-16f + 4.6f * (i % 5) + (i > 4 ? 2f : 0f), i > 4 ? -4.4f : -9f, -0.5f), new Vector3(3f + Hash(i, 535), 2.1f + 0.9f * Hash(i, 536), 1.6f), Quaternion.Euler(0f, 0f, 50f * (Hash(i, 537) - 0.5f)), 0.16f, 9, 6);
            for (int f = 0; f < 5; f++)
            {
                Vector3 p = new Vector3(-15f + 4.6f * f, -1f - 0.8f * Mathf.Abs(f - 1.5f), 0.4f * f);
                float a = 104f - 8f * f, len = f == 0 ? 8f : 13f - 1f * f;
                int joints = f == 0 ? 4 : f == 4 ? 6 : 8;
                for (int k = 0; k < joints; k++)
                {
                    if (f == 3 && k > 4) break;         // this one lost its end
                    Vector3 way = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), -0.06f);
                    Long(p, p + way * len, 2f - 0.19f * k);
                    p += way * (len + 0.7f);
                    a -= 3.2f + 1.4f * f;
                    len *= 0.84f;
                }
            }
            Mesh m = s.Done("flipper");
            Smooth(0.4f, m);
            Relief(end, m, tone, light, 0.06f);
            var land = new Sculpt();
            for (int i = 0; i < 22; i++) { float x = (i - 10.5f) * 10f, w = 9f + 5f * Hash(i, 540); land.Lump(new Vector3(x, -36f + 5f * Hash(i, 541), -5f), new Vector3(w, 9f, 3f), Quaternion.identity, 0.07f, 12, 7); }
            Relief(end, land.Done("far plain"), tone, light, 0.3f);
            Before(end).Glow(new Vector3(34f, -20f, 8f), new Vector3(120f, 50f, 1f), t => t.Accent * 0.32f);
            return end;
        }

        // ---------------------------------------------------------------- in at the end of a long bone

        async void BoneEnd()
        {
            Material[] bone = Bone(0.5f, 1.05f);
            Transform g = Hole("Broken Bone", bone, (a, u) => 14.7f + 1.8f * Mathf.Abs(Mathf.Sin(a * 5f + 0.3f)) * (1f - u) + 1.1f * Mathf.Abs(Mathf.Sin(a * 8f + u * 6f)), a => 74f + 12f * Mathf.Sin(a * 2f), -9f, 12f, 2.6f, (a, r, face) => face == 0 ? 0 : r < 24f ? 1 : r < 32f ? 2 : 3);
            // The hard wall of the bone broken off in splinters round the soft inside.
            var splinter = new Sculpt();
            for (int i = 0; i < 30; i++)
            {
                await Slices.Breath;
                float a = i * Tunnel.TwoPi / 30f + 0.1f * Hash(i, 550), r = 27f + 6f * Hash(i, 551), len = 5f + 9f * Hash(i, 552);
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), side = new Vector3(-o.y, o.x, 0f);
                splinter.Tube(new[] { o * r + Vector3.back * 7f, o * (r + 0.8f) + Vector3.back * (9f + len * 0.5f) + side * 0.6f, o * (r + 1f + 2f * Hash(i, 553)) + Vector3.back * (10f + len) }, new[] { 2.5f, 1.5f, 0f }, 6, 0.5f);
            }
            On(g, bone[3], splinter);
            On(g, Shine(t => Ember * 0.9f), Pores(24, 15.8f, 23f, -11.8f));
            await Slices.Breath;
            Portal(g);
        }

        /// <summary>Small deep pits with the ember in them, about a face.</summary>
        static Sculpt Pores(int n, float from, float to, float z)
        {
            var s = new Sculpt();
            for (int i = 0; i < n; i++) { float a = i * 2.399f, r = Mathf.Lerp(from, to, Hash(i, 560)), k = 0.35f + 0.6f * Hash(i, 561); s.Lump(new Vector3(Mathf.Cos(a) * (r + 1f), Mathf.Sin(a) * (r + 1f), z), new Vector3(k, k * 0.8f, 0.3f), Quaternion.Euler(0f, 0f, i * 40f), 0.1f, 7, 4); }
            return s;
        }

        // ---------------------------------------------------------------- the Marrow

        const int Cells = 13, Courses = 4, Lengths = 11;

        async void Marrow()
        {
            // The shell of the bone, far out, ember showing through it where it is thin.
            Material[] shell = { Solid(t => t.Rock * 0.24f, 0.1f, Surface.Hide, 9f), Solid(t => Color.Lerp(t.Rock * 0.3f, Ember, 0.12f), 0.3f, Surface.Hide, 9f), Solid(t => Color.Lerp(t.Rock * 0.3f, Ember, 0.32f), 0.7f, Surface.Hide, 9f), Shine(t => Ember * 0.62f) };
            Sweep("Shell", Half, 26, z =>
            {
                var p = new Vector2[31];
                for (int i = 0; i < 31; i++) { float a = i % 30 * Tunnel.TwoPi / 30f, u = Round(z), r = 31f + 2.6f * Mathf.Sin(a * 5f + 2f * Mathf.Sin(u)) * Mathf.Sin(u * 4f + a * 2f); p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
                return p;
            }, shell, (r, e) => { float k = Hash(e, 570); return k < 0.12f ? 3 : k < 0.36f ? 2 : k < 0.66f ? 1 : 0; }, 1f);

            // The honeycomb: three nets of bone one behind another, tied together, every joint of them swollen.
            Material[] bone = Bone(0.62f, 1.1f);
            Material life = Shine(t => new Color(0.62f, 1f, 0.94f) * 1.15f);
            var made = new Mesh[3][];
            await Slices.Breath;
            for (int k = 0; k < 3; k++) made[k] = Comb(k);
            await Slices.Breath;
            for (int i = 0; i < Lengths; i++) Set("Honeycomb", made[i * 2 % 3], new[] { bone[3], bone[1], bone[0], life }, i * Span / Lengths);
            await Slices.Breath;
            for (int i = 0; i < 12; i++) { float a = i * 2.399f; Card(true, i, new Vector3(Mathf.Cos(a) * 27f, Mathf.Sin(a) * 27f, (i + 0.5f) * Span / 12f), new Vector3(0f, 0f, i * 50f), new Vector2(26f, 22f), 0.26f, t => Ember, 0.9f); }
        }

        /// <summary>
        /// One length of the honeycomb, from its own z 0 to the start of the next. Its first and last rings are the same in every kind,
        /// so they join. The inner net, the middle one, the outer one, and the swarm's lights sitting on them.
        /// </summary>
        static Mesh[] Comb(int kind)
        {
            const float Long = Span / Lengths;
            Sculpt[] net = { new Sculpt(), new Sculpt(), new Sculpt() };
            var life = new Sculpt();
            Vector3 At(int layer, int c, int i)
            {
                i = (i % Cells + Cells) % Cells;
                int seed = 580 + 10 * layer + (c % Courses == 0 ? 0 : kind * 37 + c * 3);
                float a = (i + 0.5f * (c % 2) + 0.33f * layer + 0.6f * (Hash(i, seed) - 0.5f)) * Tunnel.TwoPi / Cells;
                float r = 16.6f + 4.6f * layer + 2.4f * Hash(i, seed + 1);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, (c + (c % Courses == 0 ? 0f : 0.6f * (Hash(i, seed + 2) - 0.5f))) * Long / Courses);
            }
            void Strut(Sculpt s, Vector3 a, Vector3 b, float thick) { Vector3 d = b - a; s.Tube(new[] { a, a + d * 0.22f, a + d * 0.5f, a + d * 0.78f, b }, new[] { thick * 1.5f, thick * 0.85f, thick * 0.62f, thick * 0.85f, thick * 1.5f }, 6); }
            for (int layer = 0; layer < 3; layer++)
                for (int c = 0; c < Courses; c++)
                    for (int i = 0; i < Cells; i++)
                    {
                        Vector3 p = At(layer, c, i);
                        float thick = 0.62f + 0.16f * layer + 0.24f * Hash(i * 5 + c, kind + 600);
                        // Each joint goes on to the two before it in the next ring, and to one beside it: cells of five and six sides.
                        int odd = c % 2;
                        if (Hash(i * 7 + c, kind + 610 + layer) > 0.12f) Strut(net[layer], p, At(layer, c + 1, i), thick);
                        if (Hash(i * 7 + c, kind + 620 + layer) > 0.22f) Strut(net[layer], p, At(layer, c + 1, odd == 1 ? i + 1 : i - 1), thick * 0.9f);
                        if (Hash(i * 7 + c, 630 + layer + (c == 0 ? 0 : kind)) < 0.4f) Strut(net[layer], p, At(layer, c, i + 1), thick * 0.9f);
                        if (layer < 2 && Hash(i * 7 + c, kind + 640) < 0.5f) Strut(net[layer + 1], p, At(layer + 1, c, i), thick * 0.8f);
                        net[layer].Lump(p, Vector3.one * thick * 1.62f, Quaternion.identity, 0.1f, 8, 5);
                        if (layer < 2 && Hash(i * 3 + c, kind + 650) < 0.16f)
                            for (int k = 0; k < 6; k++) life.Lump(p - (Vector3)((Vector2)p).normalized * thick * 1.4f + new Vector3(1.2f * (Hash(k, i + 660) - 0.5f), 1.2f * (Hash(k, i + 661) - 0.5f), 1.6f * (Hash(k, i + 662) - 0.5f)), Vector3.one * (0.1f + 0.1f * Hash(k, c + 663)), Quaternion.identity, 0f, 5, 3);
                    }
            return Cast("honeycomb", true, net[0], net[1], net[2], life);
        }

        /// <summary>The landmark: the heart of the bone, cell within cell of it black against the ember.</summary>
        Transform Core()
        {
            Transform end = Node("The Core", Vector3.zero);
            Material[] heat = new Material[6];
            for (int i = 0; i < 6; i++) { float u = i / 5f; heat[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.8f), Color.Lerp(Ember, new Color(1.1f, 0.8f, 0.45f), Mathf.Max(0f, u * 1.6f - 0.6f)), Mathf.Pow(u, 1.5f))); }
            Material[] tone = Hazes(t => t.Rock * 1.1f, 0.5f);
            // The glow in rings that waver, brightest a little below the middle.
            var kit = new MeshKit[6];
            for (int i = 0; i < 6; i++) kit[i] = new MeshKit();
            const int around = 48, rings = 16;
            Vector3 P(int i, int j) { float a = i * Tunnel.TwoPi / around, r = 6f * j * (1f + 0.07f * Mathf.Sin(a * 5f + j)); return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 3f, 4f); }
            for (int i = 0; i < around; i++) for (int j = 0; j < rings; j++) kit[Mathf.Clamp((int)(6.4f * Mathf.Exp(-j * 0.2f) + 0.7f * Mathf.Sin(i * 0.8f + j * 1.7f) * Mathf.Exp(-j * 0.1f)), 0, 5)].Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), Vector3.back);
            for (int i = 0; i < 6; i++) MeshKit.Child(end, "Ember", kit[i].Build("ember"), heat[i], Vector3.zero, Vector3.zero);
            // The honeycomb across it, finer toward the middle, two nets of it.
            for (int layer = 0; layer < 2; layer++)
            {
                var s = new Sculpt();
                const int n = 15, courses = 8;
                Vector3 On(int c, int i) { i = (i + n) % n; float a = (i + 0.5f * (c % 2) + 0.5f * (Hash(i, c + 670 + layer) - 0.5f)) * Tunnel.TwoPi / n + 0.2f * layer, r = 6.5f * Mathf.Pow(1.42f, c + 0.4f * layer) * (0.9f + 0.2f * Hash(i, c + 680 + layer)); return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 3f, -4f * layer - 0.6f * c); }
                for (int c = 0; c < courses; c++)
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = On(c, i);
                        float thick = 0.045f * (new Vector2(p.x, p.y).magnitude + 6f);
                        foreach (int to in new[] { i, c % 2 == 1 ? i + 1 : i - 1 }) { Vector3 q = On(c + 1, to), d = q - p; s.Tube(new[] { p, p + d * 0.3f, p + d * 0.7f, q }, new[] { thick * 1.4f, thick * 0.75f, thick * 0.8f, thick * 1.9f }, 7); }
                        if (Hash(i, c + 690 + layer) < 0.5f) s.Tube(new[] { p, On(c, i + 1) }, new[] { thick, thick }, 6);
                        s.Lump(p, Vector3.one * thick * 1.6f, Quaternion.identity, 0.1f, 8, 5);
                    }
                Relief(end, s.Done("core comb"), tone, new Vector3(0f, -0.2f, -1f), layer == 0 ? 0.6f : 0.42f);
            }
            Before(end).Glow(new Vector3(0f, -3f, -14f), new Vector3(80f, 72f, 1f), t => Ember * 0.42f);
            return end;
        }
    }
}
