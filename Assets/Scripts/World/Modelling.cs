using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Finishing for meshes made in code (RSG-T253): edges worn round, and shading painted into what the light doesn't reach.</summary>
    static class Modelling
    {
        /// <summary>Share the normals wherever corners of these meshes meet, so that their faces run into one another.</summary>
        public static void Smooth(params Mesh[] meshes)
        {
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 40f);
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                for (int i = 0; i < v.Length; i++) { Vector3Int k = Key(v[i]); sum.TryGetValue(k, out Vector3 was); sum[k] = was + n[i]; }
            }
            foreach (Mesh m in meshes)
            {
                Vector3[] v = m.vertices, n = m.normals;
                for (int i = 0; i < v.Length; i++) n[i] = sum[Key(v[i])].normalized;
                m.normals = n;
            }
        }

        /// <summary>
        /// A landmark shaded smoothly: tone gives each corner, from where it is and which way it faces, its place 0 to 1 in a run of
        /// colours (Winding.Ramp).
        /// </summary>
        public static Mesh Shade(Transform on, Mesh from, Material ramp, Func<Vector3, Vector3, float> tone)
        {
            Mesh m = UnityEngine.Object.Instantiate(from);
            m.name = from.name;
            Vector3[] v = m.vertices, n = m.normals;
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(Mathf.Clamp(tone(v[i], n[i]), 0.01f, 0.99f), 0.5f);
            m.uv = uv;
            MeshKit.Child(on, from.name, m, ramp, Vector3.zero, Vector3.zero);
            return m;
        }

        /// <summary>A sheet of points, across by along, sharing its corners so that it is smooth. No face may be seen from behind.</summary>
        public static Mesh Sheet(string name, int across, int along, Func<int, int, Vector3> at, Vector3 toward)
        {
            var v = new Vector3[(across + 1) * (along + 1)];
            for (int j = 0; j <= along; j++) for (int i = 0; i <= across; i++) v[j * (across + 1) + i] = at(i, j);
            var t = new int[across * along * 6];
            int k = 0;
            for (int j = 0; j < along; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                    bool turn = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]) + Vector3.Cross(v[d] - v[a], v[c] - v[a]), toward) < 0f;
                    t[k++] = a; t[k++] = turn ? d : b; t[k++] = turn ? b : d;
                    t[k++] = a; t[k++] = turn ? c : d; t[k++] = turn ? d : c;
                }
            var m = new Mesh { name = name, vertices = v, triangles = t };
            m.RecalculateNormals();
            return m;
        }

        /// <summary>Smooth noise in space, about -0.6 to 0.6.</summary>
        public static float Noise(Vector3 p, float at) => (Mathf.PerlinNoise(p.x + at, p.y + at * 1.7f) + Mathf.PerlinNoise(p.y + at * 2.3f, p.z + at) + Mathf.PerlinNoise(p.z + at * 0.6f, p.x + at * 3.1f)) / 1.5f - 1f;

        /// <summary>A landmark's solid model, each face given a tone, dark to light, by how it is turned to the sun.</summary>
        public static void Relief(Transform on, Mesh from, Material[] tones, Vector3 sun, float dim = 0f)
        {
            Vector3[] v = from.vertices;
            int[] t = from.triangles;
            var kits = new MeshKit[tones.Length];
            sun = sun.normalized;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) continue;
                int k = Mathf.Clamp((int)((0.5f + 0.5f * Vector3.Dot(n.normalized, sun) - dim) * tones.Length), 0, tones.Length - 1);
                (kits[k] ??= new MeshKit()).Tri(a, b, c, n);
            }
            for (int k = 0; k < kits.Length; k++) if (kits[k] != null) MeshKit.Child(on, from.name, kits[k].Build(from.name), tones[k], Vector3.zero, Vector3.zero);
        }
    }

    /// <summary>
    /// Soft light and cloud hung before a district's landmark (RSG-T253). It is drawn with the other clear things, after the
    /// landmark's solid shapes, so it stands on a node of its own that goes where the landmark goes and fades as it does.
    /// </summary>
    sealed class Veil
    {
        public readonly District Of;
        readonly Transform landmark, node;
        readonly List<KeyValuePair<MeshRenderer, Func<Theme, Color>>> cards = new List<KeyValuePair<MeshRenderer, Func<Theme, Color>>>();
        static Material glowing, hiding, light;

        public Veil(District of, Transform landmark)
        {
            Of = of;
            this.landmark = landmark;
            node = new GameObject(landmark.name + " Veil").transform;
            node.SetParent(landmark.parent, false);
            node.gameObject.SetActive(false);
        }

        /// <summary>A cloud before it: glowing gas, or smoke that hides by the alpha of its colour.</summary>
        public Transform Cloud(Mesh card, bool glows, Vector3 at, Vector3 size, Func<Theme, Color> mix)
        {
            if (glowing == null) { glowing = Look.Cloud(Color.white, true); hiding = Look.Cloud(Color.white, false); }
            return Add(card, glows ? glowing : hiding, at, size, mix);
        }

        /// <summary>A soft round light.</summary>
        public Transform Glow(Vector3 at, Vector3 size, Func<Theme, Color> mix) => Add(Look.HaloCard, light != null ? light : light = Look.Halo(Color.white, 1f), at, size, mix);

        Transform Add(Mesh card, Material m, Vector3 at, Vector3 size, Func<Theme, Color> mix)
        {
            GameObject g = MeshKit.Child(node, "Veil", card, m, at, Vector3.zero);
            g.transform.localScale = size;
            cards.Add(new KeyValuePair<MeshRenderer, Func<Theme, Color>>(g.GetComponent<MeshRenderer>(), mix));
            return g.transform;
        }

        /// <summary>Each frame: whether its landmark is the one up, and how clearly that shows.</summary>
        public void Show(bool up, float sight)
        {
            up &= sight > 0f;
            if (node.gameObject.activeSelf != up) node.gameObject.SetActive(up);
            if (!up) return;
            node.localPosition = landmark.localPosition;
            node.localScale = landmark.localScale;
            foreach (var kv in cards)
            {
                Color c = kv.Value(Of.Seen);
                float a = c.a * sight;
                c *= sight;
                c.a = a;
                Look.Fade(kv.Key, c, Color.black, 0.999f);
            }
        }
    }
}
