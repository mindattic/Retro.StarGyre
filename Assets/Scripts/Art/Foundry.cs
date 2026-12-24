using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Bigger shapes than <see cref="MeshKit"/>'s, for bodies that must not look like boxes and balls (RSG-T196): turned
    /// forms, chamfered hulls, bent plate, all made in code. Each is flat-shaded, runs along +z, and is kept by its key, so
    /// two calls with one key must ask for the same shape. Lay a skin (<see cref="Skins"/>) over them; it needs no UVs.
    /// </summary>
    public static class Foundry
    {
        /// <summary>Turned on a lathe round the z axis: x of each point is how far along, y how far out. Pipes, nozzles, joints,
        /// barrels, drums. Give the outline twice over (out and back in) for a hollow mouth.</summary>
        public static Mesh Lathe(string key, int sides, params Vector2[] line) => MeshKit.Keep("lathe " + key, () =>
        {
            var k = new MeshKit();
            Vector3 P(int i, int s) { float a = (s + 0.5f) * Tunnel.TwoPi / sides; return new Vector3(Mathf.Cos(a) * line[i].y, Mathf.Sin(a) * line[i].y, line[i].x); }
            for (int i = 0; i + 1 < line.Length; i++)
            {
                // Which way is out of the metal: to the left of the line as it is drawn, wherever that points.
                Vector2 along = line[i + 1] - line[i];
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + 1f) * Tunnel.TwoPi / sides;
                    var outward = new Vector3(Mathf.Cos(a) * along.x, Mathf.Sin(a) * along.x, -along.y);
                    k.Quad(P(i, s), P(i, s + 1), P(i + 1, s + 1), P(i + 1, s), outward);
                }
            }
            return k.Build("lathe");
        });

        /// <summary>One rib of a <see cref="Hull"/>: where along it, how wide and tall, how much corner is cut off, how far it is raised.</summary>
        public readonly struct Rib
        {
            public readonly float Z, W, H, Cut, Y;
            public Rib(float z, float w, float h, float cut, float y = 0f) { Z = z; W = w; H = h; Cut = cut; Y = y; }
        }

        /// <summary>A closed body with its corners cut, skinned over a row of ribs: heads, limbs, cabs, housings.</summary>
        public static Mesh Hull(string key, params Rib[] ribs) => MeshKit.Keep("hull " + key, () =>
        {
            var k = new MeshKit();
            Vector3[] Ring(Rib r)
            {
                float w = r.W * 0.5f, h = r.H * 0.5f, c = Mathf.Min(r.Cut, Mathf.Min(w, h) * 0.95f);
                return new[]
                {
                    new Vector3(w, -h + c + r.Y, r.Z), new Vector3(w, h - c + r.Y, r.Z), new Vector3(w - c, h + r.Y, r.Z), new Vector3(-w + c, h + r.Y, r.Z),
                    new Vector3(-w, h - c + r.Y, r.Z), new Vector3(-w, -h + c + r.Y, r.Z), new Vector3(-w + c, -h + r.Y, r.Z), new Vector3(w - c, -h + r.Y, r.Z)
                };
            }
            for (int i = 0; i + 1 < ribs.Length; i++)
            {
                Vector3[] a = Ring(ribs[i]), b = Ring(ribs[i + 1]);
                var mid = new Vector3(0f, (ribs[i].Y + ribs[i + 1].Y) * 0.5f, (ribs[i].Z + ribs[i + 1].Z) * 0.5f);
                for (int s = 0; s < 8; s++)
                {
                    int t = (s + 1) % 8;
                    Vector3 n = Vector3.Cross(b[s] - a[t], b[t] - a[s]), away = (a[s] + a[t] + b[s] + b[t]) * 0.25f - mid;
                    k.Quad(a[s], a[t], b[t], b[s], Vector3.Dot(n, away) < 0f ? -n : n);
                }
            }
            for (int e = 0; e < 2; e++)
            {
                Rib r = ribs[e == 0 ? 0 : ribs.Length - 1];
                Vector3[] a = Ring(r);
                for (int s = 0; s < 8; s++) k.Tri(new Vector3(0f, r.Y, r.Z), a[s], a[(s + 1) % 8], e == 0 ? Vector3.back : Vector3.forward);
            }
            return k.Build("hull");
        });

        /// <summary>
        /// A bent plate with real thickness: at(u, v), each 0 to 1, is its near face; it is thick(u, v) deep behind that.
        /// Plough blades, wing cases, jaws, armour, sails. "Near" is the side facing -z as far as the bend allows.
        /// </summary>
        public static Mesh Sheet(string key, int across, int up, System.Func<float, float, Vector3> at, System.Func<float, float, float> thick) => MeshKit.Keep("sheet " + key, () =>
        {
            var k = new MeshKit();
            var near = new Vector3[across + 1, up + 1];
            var far = new Vector3[across + 1, up + 1];
            const float e = 0.004f;
            for (int i = 0; i <= across; i++)
                for (int j = 0; j <= up; j++)
                {
                    float u = i / (float)across, v = j / (float)up;
                    Vector3 du = at(Mathf.Min(1f, u + e), v) - at(Mathf.Max(0f, u - e), v), dv = at(u, Mathf.Min(1f, v + e)) - at(u, Mathf.Max(0f, v - e));
                    Vector3 n = Vector3.Cross(du, dv).normalized;
                    if (n.z < 0f) n = -n;
                    near[i, j] = at(u, v);
                    far[i, j] = near[i, j] + n * thick(u, v);
                }
            for (int i = 0; i < across; i++)
                for (int j = 0; j < up; j++)
                {
                    Vector3 through = far[i, j] - near[i, j] + (far[i + 1, j + 1] - near[i + 1, j + 1]);
                    k.Quad(near[i, j], near[i + 1, j], near[i + 1, j + 1], near[i, j + 1], -through);
                    k.Quad(far[i, j], far[i + 1, j], far[i + 1, j + 1], far[i, j + 1], through);
                }
            for (int i = 0; i < across; i++)
            {
                k.Quad(near[i, 0], near[i + 1, 0], far[i + 1, 0], far[i, 0], near[i, 0] - near[i, 1]);
                k.Quad(near[i, up], near[i + 1, up], far[i + 1, up], far[i, up], near[i, up] - near[i, up - 1]);
            }
            for (int j = 0; j < up; j++)
            {
                k.Quad(near[0, j], near[0, j + 1], far[0, j + 1], far[0, j], near[0, j] - near[1, j]);
                k.Quad(near[across, j], near[across, j + 1], far[across, j + 1], far[across, j], near[across, j] - near[across - 1, j]);
            }
            return k.Build("sheet");
        });

        /// <summary>A round bar bent along a path: pipes, cables, handrails, ribs; horns and claws, when end is 0.</summary>
        public static Mesh Rod(string key, int sides, float start, float end, params Vector3[] path) => MeshKit.Keep("rod " + key, () =>
        {
            var thick = new float[path.Length];
            for (int i = 0; i < thick.Length; i++) thick[i] = Mathf.Lerp(start, end, i / (thick.Length - 1f));
            return new Sculpt().Tube(path, thick, sides).Done("rod");
        });

        /// <summary>Several meshes as one, each where its matrix puts it: rivets on a plate, ribs in a hull. A mirrored one keeps its faces out.</summary>
        public static Mesh Merge(string key, params (Mesh mesh, Matrix4x4 at)[] parts) => MeshKit.Keep("merge " + key, () =>
        {
            var v = new List<Vector3>(); var t = new List<int>();
            foreach ((Mesh mesh, Matrix4x4 at) in parts)
            {
                int first = v.Count;
                foreach (Vector3 p in mesh.vertices) v.Add(at.MultiplyPoint3x4(p));
                int[] tris = mesh.triangles;
                bool flip = at.determinant < 0f;
                for (int i = 0; i < tris.Length; i += 3) { t.Add(first + tris[i]); t.Add(first + tris[flip ? i + 2 : i + 1]); t.Add(first + tris[flip ? i + 1 : i + 2]); }
            }
            var m = new Mesh { name = "merged" };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        });

        public static Matrix4x4 At(float x, float y, float z, float ex = 0f, float ey = 0f, float ez = 0f) => Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(ex, ey, ez), Vector3.one);
    }
}
