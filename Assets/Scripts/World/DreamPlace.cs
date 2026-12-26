using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What the places in the Dreaming are built with (RSG-T284): dust that heaps up like cloud, pillars of it, old hulls and chain.</summary>
    public abstract class DreamPlace : Parted
    {
        /// <summary>Dust: no shine to it, and enough light of its own that its shadows never go hard.</summary>
        protected Material Vapour(Func<Theme, Color> mix, float glow) { Material m = Solid(mix, glow); m.SetFloat("_Smoothness", 0.02f); mixes[m] = mix; return m; }
        readonly Dictionary<Material, Func<Theme, Color>> mixes = new Dictionary<Material, Func<Theme, Color>>();

        const int Steps = 64;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        /// <summary>
        /// Cloud: one run of colours from the dark of a crease to a head in the light, through the three dusts given. Its light is painted
        /// in (Banked), as none of the lamps reaches a wall of it, and there is no edge anywhere between one tone and the next.
        /// </summary>
        protected Material Cloud(Material shade, Material body, Material crown)
        {
            Func<Theme, Color> low = mixes[shade], mid = mixes[body], top = mixes[crown];
            return Roiled(Painted(0f, t => low(t) * 0.5f, low, mid, t => top(t) * 1.1f, t => Color.Lerp(top(t) * 1.5f, t.Accent, 0.16f)), 1f, 0.45f);
        }

        static Shader billow;
        static bool billowTried;

        /// <summary>Set a painted face of dust boiling (RSG-T289): heads rise over its tones, and it swells by swell. As it was where that shader can't run.</summary>
        protected static Material Roiled(Material m, float strength, float swell)
        {
            if (!billowTried) { billowTried = true; billow = Churn.Of("Billow"); }
            if (billow == null) return m;
            m.shader = billow;
            m.SetFloat("_Strength", strength);
            m.SetFloat("_Swell", swell);
            return m;
        }

        /// <summary>
        /// A run of colours, dark to light, for something near: a mesh takes its place in the run from its uv.x (Toned, Banked), and no lamp touches it. With ripple,
        /// every whole step of uv.y is one ripple of that strength, which goes flat with distance and does not shimmer.
        /// </summary>
        protected Material Painted(float ripple, params Func<Theme, Color>[] stops)
        {
            int up = ripple > 0f ? 8 : 1;
            var band = new Texture2D(Steps, up, TextureFormat.RGBAHalf, up > 1 ? 4 : 1, true) { name = "painted", filterMode = up > 1 ? FilterMode.Trilinear : FilterMode.Bilinear, wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat };
            Material m = Shine(t =>
            {
                var at = Array.ConvertAll(stops, s => s(t));
                var run = new Color[Steps * up];
                for (int j = 0; j < up; j++)
                {
                    float wave = 1f + ripple * Mathf.Sin((j + 0.5f) * Tunnel.TwoPi / up);
                    for (int i = 0; i < Steps; i++) { float u = i / (Steps - 1f) * (at.Length - 1); int k = Mathf.Min((int)u, at.Length - 2); Color c = Color.Lerp(at[k], at[k + 1], u - k) * wave; c.a = 1f; run[j * Steps + i] = c; }
                }
                band.SetPixels(run);
                band.Apply(up > 1);
                return Color.white;
            });
            m.SetTexture(BaseMap, band);
            return m;
        }

        /// <summary>Paint a mesh for Painted: a tone from 0 to 1 at each point, by where it is and which way it faces.</summary>
        protected static Mesh Toned(Mesh m, Func<Vector3, Vector3, float> tone)
        {
            Vector3[] v = m.vertices, n = m.normals;
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(Mathf.Clamp(tone(v[i], n[i]), 0.01f, 0.99f), 0.5f);
            m.uv = uv;
            return m;
        }

        /// <summary>The heads of cloud on a sheet nu by nv of them, worked out once, 0 to 1: each a true dome, so that they are round all over and meet in a crease. It comes round again every nu, nv.</summary>
        sealed class Heads
        {
            readonly int nu, nv;
            readonly Vector3[] head;
            public Heads(int nu, int nv, int seed)
            {
                this.nu = nu; this.nv = nv;
                head = new Vector3[nu * nv];
                for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int at = i + j * 31; head[j * nu + i] = new Vector3(0.5f + 0.6f * (Hash(at, seed) - 0.5f), 0.5f + 0.6f * (Hash(at, seed + 1) - 0.5f), 0.72f + 0.28f * Hash(at, seed + 2)); }
            }
            public float At(float u, float v)
            {
                int i0 = Mathf.FloorToInt(u), j0 = Mathf.FloorToInt(v);
                float best = 0f;
                for (int j = j0 - 1; j <= j0 + 1; j++)
                    for (int i = i0 - 1; i <= i0 + 1; i++)
                    {
                        Vector3 h = head[((j % nv + nv) % nv) * nu + (i % nu + nu) % nu];
                        float x = u - i - h.x, y = v - j - h.y;
                        best = Mathf.Max(best, h.z * Mathf.Sqrt(Mathf.Max(0f, 1f - (x * x + y * y) / 0.7f)));
                    }
                return best;
            }
        }
        /// <summary>Great heads, and lesser ones riding on them.</summary>
        static Func<float, float, float> Piled(int nu, int nv, int seed)
        {
            Heads great = new Heads(nu, nv, seed), small = new Heads(nu * 3, nv * 3, seed + 7);
            return (u, v) => great.At(u, v) + 0.42f * small.At(u * 3f, v * 3f);
        }

        static readonly Vector3 Light = new Vector3(-0.42f, 0.78f, -0.46f).normalized;

        /// <summary>
        /// A surface of cloud from its points, row on row of them, across + 1 to a row, sharing every one so that it is smooth. It is lit from high on the left on
        /// your side, or as given: a tone for each point by how it lies to that, and how far out of the creases it stands. round: each row closes on itself.
        /// It faces the way the rows go on crossed with the way each runs.
        /// </summary>
        protected static Mesh Banked(string name, Vector3[] v, float[] heap, int across, bool round, float low, float high, Vector3? light = null)
        {
            int wide = across + 1, rows = v.Length / wide;
            Vector3 sun = light ?? Light;
            var n = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < wide; i++)
                {
                    int at = j * wide + i, left = i > 0 ? at - 1 : round ? at + across - 1 : at, right = i < across ? at + 1 : round ? at - across + 1 : at, down = j > 0 ? at - wide : at, up = j + 1 < rows ? at + wide : at;
                    n[at] = Vector3.Cross(v[up] - v[down], v[right] - v[left]).normalized;
                    float open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(low - 0.1f, high + 0.34f, heap[at])), lit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.5f, 1f, Vector3.Dot(n[at], sun)));
                    uv[at] = new Vector2(Mathf.Clamp(0.03f + (0.2f + 0.8f * open) * (0.33f + 0.54f * lit) + 0.14f * open * open * lit, 0.01f, 0.99f), 0.5f);
                }
            var t = new int[(rows - 1) * across * 6];
            int k = 0;
            for (int j = 0; j + 1 < rows; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * wide + i, b = a + wide, c = a + 1, d = b + 1;
                    t[k++] = a; t[k++] = b; t[k++] = c; t[k++] = b; t[k++] = d; t[k++] = c;
                }
            var m = new Mesh { name = name, vertices = v, normals = n, uv = uv, triangles = t };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>How far dust heaps up at a place on it, 0 to 1: round heads pressed together, with a crease where two meet. It comes round again every nu, nv heads.</summary>
        protected static float Heap(float u, float v, int nu, int nv, int seed)
        {
            int i0 = Mathf.FloorToInt(u), j0 = Mathf.FloorToInt(v);
            float best = 0f;
            for (int i = i0 - 1; i <= i0 + 1; i++)
                for (int j = j0 - 1; j <= j0 + 1; j++)
                {
                    int at = (i % nu + nu) % nu + ((j % nv + nv) % nv) * 31;
                    float x = u - i - 0.5f - 0.6f * (Hash(at, seed) - 0.5f), y = v - j - 0.5f - 0.6f * (Hash(at, seed + 1) - 0.5f), r = 1f - (x * x + y * y) / 1.25f;
                    if (r > best) best = Mathf.Max(best, (0.72f + 0.28f * Hash(at, seed + 2)) * r);
                }
            return best;
        }
        protected static float Heaped(float u, float v, int seed) => Heap(u, v, 997, 991, seed) + 0.36f * Heap(u * 2.7f, v * 2.7f, 997, 991, seed + 7);

        protected static float Sun(Vector3 n, Vector3 sun) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.3f, 1f, Vector3.Dot(n, sun)));

        /// <summary>
        /// Dust banked along the lane. line gives where it lies at u (0 to 1 along the cut) and how far through its period, and which way it
        /// faces; it runs so that its face is on its left. mats go from the creases to the heads: heaped less than low it is a crease, more than high a head.
        /// </summary>
        protected void Billows(string name, float period, int rows, int cuts, int nu, int nv, float deep, int seed, Func<float, float, KeyValuePair<Vector2, Vector2>> line, Material[] mats, float low, float high)
        {
            // The points are shared, so it can be twice as fine as a Loft of the same cost.
            rows *= 2; cuts *= 2;
            Func<float, float, float> pile = Piled(nu, nv, seed);
            float step = period / rows;
            int count = Mathf.CeilToInt((Span + period) / step), wide = cuts + 1;
            var v = new Vector3[(count + 1) * wide];
            var heap = new float[v.Length];
            for (int r = 0; r <= count; r++)
                for (int k = 0; k <= cuts; k++)
                {
                    int at = r * wide + k;
                    if (r >= rows) { v[at] = v[at - rows * wide] + Vector3.forward * period; heap[at] = heap[at - rows * wide]; continue; }
                    float u = k / (float)cuts, w = r / (float)rows;
                    var bed = line(u, w);
                    heap[at] = pile(u * nu, w * nv);
                    Vector2 p = bed.Key + bed.Value * (deep * heap[at]);
                    v[at] = new Vector3(p.x, p.y, Back + r * step);
                }
            bool round = ((Vector2)(v[cuts] - v[0])).sqrMagnitude < 0.01f;
            Lay(name, Banked(name, v, heap, cuts, round, low, high), Cloud(mats[0], mats[1], mats[2]), period);
        }

        /// <summary>A bed lying across the way, flat for flat units either side of the middle and rising to high at wide.</summary>
        protected static KeyValuePair<Vector2, Vector2> Trough(float u, float wide, float floor, float high, float power)
        {
            float k = u * 2f - 1f, f = Mathf.Abs(k), s = Mathf.Sign(k);
            return new KeyValuePair<Vector2, Vector2>(new Vector2(s * f * (0.6f + 0.4f * f) * wide, floor + high * Mathf.Pow(f, power)), new Vector2(-s * high * power * Mathf.Pow(f, power - 1f) / wide, 1f).normalized);
        }

        /// <summary>A bank of dust right across the way with a hole of inner through it: heads of it over both faces, and rolled over the lip all round.</summary>
        protected void Mouthed(Transform g, float inner, int seed, Material shade, Material body, Material crown)
        {
            const int around = 180, along = 110;
            const float thick = 4.5f, deep = 4.2f;
            float lip = inner + 1.42f * deep + thick;
            Func<float, float, float> pile = Piled(15, 14, seed);
            var v = new Vector3[(along + 1) * (around + 1)];
            var heap = new float[v.Length];
            for (int j = 0; j <= along; j++)
                for (int i = 0; i <= around; i++)
                {
                    float a = i % around * Tunnel.TwoPi / around, t = j / (float)along * 2f - 1f, f = Mathf.Abs(t), turn = Mathf.Clamp(t / 0.26f, -1f, 1f) * Mathf.PI * 0.5f;
                    var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    Vector3 way = -o * Mathf.Cos(turn) + Vector3.forward * Mathf.Sin(turn);
                    int at = j * (around + 1) + i;
                    heap[at] = pile(i % around * 15f / around, j * 13f / along);
                    v[at] = o * (lip + 80f * Mathf.Pow(Mathf.Max(0f, f - 0.26f) / 0.74f, 1.4f)) + way * (thick + deep * heap[at]);
                }
            MeshKit.Child(g, "Bank", Banked("dust bank", v, heap, around, true, 0.6f, 1f), Cloud(shade, body, crown), Vector3.zero, Vector3.zero);
        }

        /// <summary>How thick a pillar of dust is at u (0 foot, 1 top): spread at the foot, waisted, a heavy head.</summary>
        static float Girth(float u) => (0.62f + 1.1f * Mathf.Pow(1f - u, 4f) + 0.42f * Mathf.Exp(-(u - 0.86f) * (u - 0.86f) / 0.014f)) * Mathf.Sqrt(Mathf.Clamp01((1f - u) * 9f));

        /// <summary>A pillar of dust, foot at y 0, its head drawn over toward lean, fingers of it standing away from the side.</summary>
        protected Made Pillar(int seed, float tall, float r, Vector2 lean, Material shade, Material body, Material crown)
        {
            var made = new Made { Name = "dust pillar" };
            Material cloud = Cloud(shade, body, crown);
            Vector3 Mid(float u) => new Vector3(lean.x * u * u + 1.6f * Mathf.Sin(u * 5f + seed), tall * u, lean.y * u * u + 1.4f * Mathf.Cos(u * 4f + seed));
            Func<float, float, float> pile = Piled(7, 12, seed);
            made.Parts.Add(new KeyValuePair<Material, Mesh>(cloud, Limb("dust pillar", 48, 64, (a, u) => pile(a * 7f, u * 9f), Mid, u => r * Girth(u), 0.42f)));
            for (int k = 0; k < 4; k++)
            {
                float u = 0.42f + 0.13f * k, a = seed * 1.7f + k * 2.2f, len = r * (1.1f + 0.7f * Hash(k, seed + 40));
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), at = Mid(u) + o * r * Girth(u) * 0.7f;
                int salt = k * 5;
                made.Parts.Add(new KeyValuePair<Material, Mesh>(cloud, Limb("dust finger", 16, 16, (b, w) => pile(b * 7f + salt, w * 3f + salt), w => at + o * len * 0.7f * Mathf.Sqrt(w) + Vector3.up * len * 1.7f * w, w => r * 0.36f * Mathf.Sqrt(Mathf.Max(0f, 1f - w)), 0.42f)));
            }
            return made;
        }

        /// <summary>An upright limb of dust along mid, r thick, its heads standing out by swell of that. heap is asked by how far round (0 to 1) and how far up.</summary>
        protected static Mesh Limb(string name, int around, int up, Func<float, float, float> heap, Func<float, Vector3> mid, Func<float, float> r, float swell, Vector3? light = null)
        {
            var v = new Vector3[(up + 1) * (around + 1)];
            var h = new float[v.Length];
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= around; i++)
                {
                    float u = j / (float)up, b = i % around / (float)around, a = b * Tunnel.TwoPi;
                    int at = j * (around + 1) + i;
                    h[at] = heap(b, u);
                    v[at] = mid(u) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r(u) * (0.72f + swell * h[at]));
                }
            return Banked(name, v, h, around, true, 0.6f, 1f, light);
        }

        /// <summary>A hull along z from its stations: each z, half its beam, keel and deck heights. Its sides turn in below the turn of the bilge.</summary>
        protected static void Hull(Sculpt side, Sculpt deck, Vector4[] at)
        {
            Vector3 P(Vector4 s, int k, int e)
            {
                float t = k / 4f, wide = s.y * Mathf.Pow(Mathf.Sin(Mathf.Min(1f, 0.12f + t * 1.1f) * Mathf.PI * 0.5f), 0.7f);
                return new Vector3(e * (k == 0 ? s.y * 0.1f : wide), Mathf.Lerp(s.z, s.w, t * t * 0.4f + t * 0.6f), s.x);
            }
            for (int i = 0; i + 1 < at.Length; i++)
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int k = 0; k < 4; k++) side.Face(P(at[i], k, e), P(at[i], k + 1, e), P(at[i + 1], k + 1, e), P(at[i + 1], k, e), new Vector3(e, k < 2 ? -0.6f : 0f, 0f));
                    side.Face(P(at[i], 0, e), P(at[i + 1], 0, e), new Vector3(0f, at[i + 1].z, at[i + 1].x), new Vector3(0f, at[i].z, at[i].x), Vector3.down);
                    deck.Face(P(at[i], 4, e) + Vector3.down * 0.3f, P(at[i + 1], 4, e) + Vector3.down * 0.3f, new Vector3(0f, at[i + 1].w - 0.2f, at[i + 1].x), new Vector3(0f, at[i].w - 0.2f, at[i].x), Vector3.up);
                }
            foreach (int i in new[] { 0, at.Length - 1 })
                for (int k = 0; k < 4; k++) side.Face(P(at[i], k, -1), P(at[i], k, 1), P(at[i], k + 1, 1), P(at[i], k + 1, -1), new Vector3(0f, 0f, i == 0 ? -1f : 1f));
        }

        /// <summary>Links of heavy chain from a to b, hanging by dip, every other one turned; each is as long as link.</summary>
        protected static void Links(Sculpt s, Vector3 a, Vector3 b, float dip, float link)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / (link * 0.72f)));
            Vector3 At(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (dip * 4f * u * (1f - u));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n;
                Vector3 way = (At(u + 0.5f / n) - At(u - 0.5f / n)).normalized;
                Quaternion q = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up) * Quaternion.Euler(0f, 0f, i % 2 * 90f);
                var p = new Vector3[9];
                var r = new float[9];
                for (int k = 0; k < 9; k++) { float t = k * Tunnel.TwoPi / 8f; p[k] = At(u) + q * new Vector3(Mathf.Cos(t) * link * 0.27f, 0f, Mathf.Sin(t) * link * 0.4f); r[k] = link * 0.105f; }
                s.Tube(p, r, 6);
            }
        }
    }
}
