using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What the enemy's fire and its warnings look like (RSG-T266): shots are burning light and never a lump of glowing
    /// solid, and a mark on the ring is running hazard stripes you see through.</summary>
    public static class Signals
    {
        static Material bolt, marking;
        static Mesh boltMesh;

        public static Material Bolt => bolt != null ? bolt : bolt = Of("EnemyBolt", Look.EnemyShot, 2.6f);
        public static Material Marking => marking != null ? marking : marking = Of("Marking", Look.Danger, 1.7f);

        static Material Of(string shader, Color c, float bright)
        {
            Shader s = Resources.Load<Shader>("Shaders/" + shader);
            if (s == null) return Look.Glow(c, bright);
            var m = new Material(s) { name = shader };
            Color hdr = c * bright;
            hdr.a = 1f;
            m.SetColor("_BaseColor", hdr);
            return m;
        }

        /// <summary>Two cards, a head and a tail, that the shader stands up and turns to the camera. Forward is where the shot flies.</summary>
        public static Mesh BoltMesh
        {
            get
            {
                if (boltMesh != null) return boltMesh;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var part = new List<Vector2>();
                var t = new List<int>();
                for (int k = 1; k >= 0; k--)        // the tail first, so the head lies over it
                {
                    int n = v.Count;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = i == 1 || i == 2 ? 1f : -1f, y = i >= 2 ? 1f : k == 1 ? 0f : -1f;
                        // Where the corners roughly are, for anything that draws this mesh without the shader.
                        v.Add(k == 1 ? new Vector3(x * 0.1f, 0f, -2f * y) : new Vector3(x * 0.3f, y * 0.3f, 0f));
                        uv.Add(new Vector2(x, y));
                        part.Add(new Vector2(k, 0f));
                    }
                    t.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
                }
                boltMesh = new Mesh { name = "enemy-bolt" };
                boltMesh.SetVertices(v);
                boltMesh.SetUVs(0, uv);
                boltMesh.SetUVs(1, part);
                boltMesh.SetTriangles(t, 0);
                boltMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6f);
                return boltMesh;
            }
        }
    }
}
