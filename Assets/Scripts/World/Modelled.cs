using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Shading for shapes made in code: rounded edges, and light painted into what stands too far off to be lit (RSG-T253).</summary>
    static class Modelled
    {
        /// <summary>Round the edges between faces that turn gently, across all the meshes as if they were one.</summary>
        public static void Smooth(params Mesh[] meshes)
        {
            var meet = new Dictionary<Vector3Int, List<Vector3>>();
            Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 50f);
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                for (int i = 0; i < v.Length; i++)
                {
                    if (!meet.TryGetValue(Key(v[i]), out List<Vector3> l)) meet[Key(v[i])] = l = new List<Vector3>();
                    l.Add(n[i]);
                }
            }
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (Vector3 other in meet[Key(v[i])]) if (Vector3.Dot(other, n[i]) > 0.3f) sum += other;
                    if (sum != Vector3.zero) n[i] = sum.normalized;
                }
                m.normals = n;
            }
        }

        /// <summary>An unlit copy of a shape, each face in the tone that suits how far it is turned to the light. The darkest tone comes first.</summary>
        public static void Relief(Transform on, string name, Mesh from, Material[] tones, Vector3 light, float dim = 0f)
        {
            Vector3[] v = from.vertices;
            int[] t = from.triangles;
            var kits = new MeshKit[tones.Length];
            light = light.normalized;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) continue;
                int k = Mathf.Clamp((int)((0.5f + 0.5f * Vector3.Dot(n.normalized, light) - dim) * tones.Length), 0, tones.Length - 1);
                (kits[k] ??= new MeshKit()).Tri(a, b, c, n);
            }
            for (int k = 0; k < kits.Length; k++) if (kits[k] != null) MeshKit.Child(on, name, kits[k].Build(name), tones[k], Vector3.zero, Vector3.zero);
        }

        /// <summary>A flat ring facing the eye, or a disc from radius nought, in as many wedges as asked.</summary>
        public static void Ring(MeshKit k, Vector3 at, float inner, float outer, int from, int to, int parts)
        {
            Vector3 P(float r, int i) { float a = i * Tunnel.TwoPi / parts; return at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f); }
            for (int i = from; i < to; i++)
                if (inner <= 0f) k.Tri(at, P(outer, i), P(outer, i + 1), Vector3.back);
                else k.Quad(P(inner, i), P(outer, i), P(outer, i + 1), P(inner, i + 1), Vector3.back);
        }

        /// <summary>Many small lights or streaks drawn as one: each a card of the halo picture at a place, with a size, turned round z.</summary>
        public static Mesh Cards(string name, int count, System.Func<int, Matrix4x4> each)
        {
            var all = new CombineInstance[count];
            for (int i = 0; i < count; i++) all[i] = new CombineInstance { mesh = Look.HaloCard, transform = each(i) };
            var m = new Mesh { name = name };
            m.CombineMeshes(all, true, true);
            return m;
        }
    }
}
