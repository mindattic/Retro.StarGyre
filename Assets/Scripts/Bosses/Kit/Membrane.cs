using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Skin stretched between two moving bones (RSG-T205): the cheek between a jaw and the skull, the fold between a lip and
    /// its jaw. Each edge is a row of points fixed to its own bone; the skin is drawn again between them every frame,
    /// gathered to nothing where they meet and hollowed where it is pulled tight.
    /// </summary>
    public sealed class Membrane : MonoBehaviour
    {
        const int Rows = 4;
        Transform a, b;
        Vector3[] onA, onB, v;
        Mesh mesh;
        float hollow;

        /// <summary>The same places, in on's space, are taken as fixed to both bones as they stand now. hollow is how far the skin sinks, of its width.</summary>
        public static Membrane Stretch(Transform on, Transform a, Transform b, Material skin, float hollow, params Vector3[] seam)
        {
            var go = new GameObject("Membrane", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(on, false);
            var m = go.AddComponent<Membrane>();
            int n = seam.Length;
            m.a = a; m.b = b; m.hollow = hollow;
            m.onA = System.Array.ConvertAll(seam, p => a.InverseTransformPoint(on.TransformPoint(p)));
            m.onB = System.Array.ConvertAll(seam, p => b.InverseTransformPoint(on.TransformPoint(p)));
            // Both faces, each with its own points, so either side is lit properly.
            m.v = new Vector3[n * (Rows + 1) * 2];
            var t = new int[(n - 1) * Rows * 12];
            int k = 0, back = n * (Rows + 1);
            for (int r = 0; r < Rows; r++)
                for (int i = 0; i + 1 < n; i++)
                {
                    int p = r * n + i, q = p + n;
                    foreach (int c in new[] { p, q, p + 1, p + 1, q, q + 1 }) t[k++] = c;
                    foreach (int c in new[] { p, p + 1, q, p + 1, q + 1, q }) t[k++] = back + c;
                }
            m.mesh = new Mesh { name = "membrane" };
            m.mesh.MarkDynamic();
            m.Draw();
            m.mesh.SetTriangles(t, 0);
            go.GetComponent<MeshFilter>().sharedMesh = m.mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = skin;
            return m;
        }

        void Draw()
        {
            int n = onA.Length, back = n * (Rows + 1);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = transform.InverseTransformPoint(a.TransformPoint(onA[i])), q = transform.InverseTransformPoint(b.TransformPoint(onB[i]));
                Vector3 sink = new Vector3(-(p.x + q.x) * 0.5f, -(p.y + q.y) * 0.5f, 0f).normalized * ((q - p).magnitude * hollow);
                for (int r = 0; r <= Rows; r++)
                {
                    float u = r / (float)Rows;
                    v[r * n + i] = v[back + r * n + i] = Vector3.Lerp(p, q, u) + sink * (4f * u * (1f - u));
                }
            }
            mesh.vertices = v;
        }

        void LateUpdate()
        {
            if (a == null || b == null) { gameObject.SetActive(false); return; }
            Draw();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        void OnDestroy() => Destroy(mesh);
    }
}
