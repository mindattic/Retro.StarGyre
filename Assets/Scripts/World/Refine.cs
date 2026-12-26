using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StarGyre
{
    /// <summary>
    /// Finer rock, ice, sand and melt (RSG-T308): what a graphics card's tessellation would do, done once as a place is laid, so that the
    /// shape you can hit is the shape you see, and phones have it too. Long faces near the lane are cut in half until they are short, and
    /// each new corner is pushed out of the flat by a noise. The corners a place was modelled with stay where they are, so what stands on
    /// them still does.
    /// <para>Whether an edge is cut, and where its middle goes, depends on nothing but where its ends lie. So two pieces that meet along an
    /// edge, of one material or two, are cut alike and no crack opens; and the noise repeats with the piece.</para>
    /// </summary>
    static class Refine
    {
        const float Longest = 2.4f, Near = 46f, Clear = 13.9f;     // edge length worth cutting; how far out; nothing comes nearer the rail than this
        const int Passes = 2, Most = 60000;
        /// <summary>Turned off with -plainRock, to compare.</summary>
        internal static bool On = !Application.isMobilePlatform && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-plainRock") < 0;

        internal static bool Wants(Material m)
        {
            if (!On || m == null || !m.HasProperty("_Pattern")) return false;
            Texture t = m.GetTexture("_Pattern");
            string p = t != null ? t.name.ToLowerInvariant() : "";
            return p.StartsWith("rock") || p.StartsWith("ice") || p.StartsWith("sand") || p.StartsWith("molten") || p.StartsWith("bedded");
        }

        static float Rough(Material m) { string p = m.GetTexture("_Pattern").name.ToLowerInvariant(); return p.StartsWith("sand") || p.StartsWith("molten") ? 0.35f : 1f; }

        /// <summary>Cuts and roughens a mesh that repeats along z every period.</summary>
        internal static void Shape(Mesh mesh, Material mat, float period)
        {
            if (mesh.subMeshCount != 1 || mesh.GetTopology(0) != MeshTopology.Triangles) return;
            var v = new List<Vector3>(); mesh.GetVertices(v);
            var uv = new List<Vector4>(); mesh.GetUVs(0, uv);
            var c = new List<Color>(); mesh.GetColors(c);
            var t = new List<int>(); mesh.GetTriangles(t, 0);
            if (v.Count == 0 || t.Count / 3 > Most / 2) return;
            int before = t.Count / 3;
            float rough = Rough(mat);
            for (int pass = 0; pass < Passes; pass++)
            {
                var middles = new Dictionary<long, int>();
                var next = new List<int>(t.Count * 2);
                bool any = false;
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], d = t[i + 2];
                    int ab = Middle(a, b), bd = Middle(b, d), da = Middle(d, a);
                    int cut = (ab >= 0 ? 1 : 0) + (bd >= 0 ? 1 : 0) + (da >= 0 ? 1 : 0);
                    if (cut == 0) { Tri(a, b, d); continue; }
                    any = true;
                    if (cut == 3) { Tri(a, ab, da); Tri(ab, b, bd); Tri(da, bd, d); Tri(ab, bd, da); continue; }
                    // Turned so that the uncut side, or the cut one, comes first.
                    if (cut == 1)
                    {
                        if (ab >= 0) { Tri(a, ab, d); Tri(ab, b, d); }
                        else if (bd >= 0) { Tri(b, bd, a); Tri(bd, d, a); }
                        else { Tri(d, da, b); Tri(da, a, b); }
                        continue;
                    }
                    if (ab < 0) Two(a, b, d, bd, da);
                    else if (bd < 0) Two(b, d, a, da, ab);
                    else Two(d, a, b, ab, bd);
                }
                t = next;
                if (!any || t.Count / 3 > Most) break;

                void Tri(int x, int y, int z) { next.Add(x); next.Add(y); next.Add(z); }
                // Side p-q is whole; q-r is cut at m, r-p at n.
                void Two(int p, int q, int r, int m, int n) { Tri(n, m, r); Tri(p, q, m); Tri(p, m, n); }

                int Middle(int x, int y)
                {
                    long key = x < y ? (long)x << 32 | (uint)y : (long)y << 32 | (uint)x;
                    if (middles.TryGetValue(key, out int at)) return at;
                    Vector3 p = v[x], q = v[y], o = (p + q) * 0.5f;
                    float far = Mathf.Sqrt(o.x * o.x + o.y * o.y), length = (p - q).magnitude;
                    if (length < Longest * Mathf.Max(1f, far / 24f) || far > Near) return middles[key] = -1;
                    v.Add(o + Push(o, length, far, period) * rough);
                    if (uv.Count > 0) uv.Add((uv[x] + uv[y]) * 0.5f);
                    if (c.Count > 0) c.Add((c[x] + c[y]) * 0.5f);
                    return middles[key] = v.Count - 1;
                }
            }
            if (SelfTest.Active) Debug.Log($"[StarGyre] finer: {mesh.name} {before} to {t.Count / 3} faces");
            if (t.Count / 3 == before) return;
            string name = mesh.name;
            mesh.Clear();
            mesh.name = name;
            mesh.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(v);
            if (uv.Count > 0) mesh.SetUVs(0, uv);
            if (c.Count > 0) mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            Winding.Smooth(0.55f, mesh);
        }

        /// <summary>Which way and how far the middle of an edge goes: mostly out from the rail or in toward it, never into the ship's way.</summary>
        static Vector3 Push(Vector3 o, float length, float far, float period)
        {
            float most = Mathf.Min(0.24f * length, 1.2f), n = 2f * Noise(o, 2.6f, period) - 1f, along = 2f * Noise(o + new Vector3(31f, 17f, 0f), 2.6f, period) - 1f;
            float out1 = most * n;
            if (far + out1 < Clear) out1 = Mathf.Abs(out1);
            Vector3 away = far > 0.01f ? new Vector3(o.x / far, o.y / far, 0f) : Vector3.zero;
            return away * out1 + new Vector3(0f, 0f, most * 0.4f * along);
        }

        // A lattice noise whose cells come round again after one period.
        static float Noise(Vector3 p, float cell, float period)
        {
            int round = Mathf.Max(1, Mathf.RoundToInt(period / cell));
            float x = p.x / cell, y = p.y / cell, z = p.z * round / period;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y), k = Mathf.FloorToInt(z);
            x -= i; y -= j; z -= k;
            x = x * x * (3f - 2f * x); y = y * y * (3f - 2f * y); z = z * z * (3f - 2f * z);
            int k0 = (k % round + round) % round, k1 = (k0 + 1) % round;
            return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(H(i, j, k0), H(i + 1, j, k0), x), Mathf.Lerp(H(i, j + 1, k0), H(i + 1, j + 1, k0), x), y),
                Mathf.Lerp(Mathf.Lerp(H(i, j, k1), H(i + 1, j, k1), x), Mathf.Lerp(H(i, j + 1, k1), H(i + 1, j + 1, k1), x), y), z);
        }
        static float H(int x, int y, int z) { uint h = unchecked((uint)(x * 374761393 + y * 668265263 + z * 1440662683)); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
    }
}
