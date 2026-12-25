using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Shapes that the military road and the supply line share (RSG-T268): piers, plates with a hole, armoured wagons.</summary>
    static class Builder
    {
        public static Sculpt With(this Sculpt s, Action<Sculpt> make) { make(s); return s; }

        /// <summary>A pier with its corners taken off, by levels of (height, half width, half depth) from the foot up.</summary>
        public static Sculpt Pier(this Sculpt s, Vector3 foot, IList<Vector3> levels, float corner, Quaternion lie)
        {
            Vector3 P(int l, int k)
            {
                Vector3 v = levels[l];
                float c = Mathf.Min(corner, Mathf.Min(v.y, v.z) * 0.6f), x = v.y, z = v.z;
                Vector2 at = (k & 7) switch { 0 => new Vector2(x, -z + c), 1 => new Vector2(x, z - c), 2 => new Vector2(x - c, z), 3 => new Vector2(c - x, z), 4 => new Vector2(-x, z - c), 5 => new Vector2(-x, c - z), 6 => new Vector2(c - x, -z), _ => new Vector2(x - c, -z) };
                return foot + lie * new Vector3(at.x, v.x, at.y);
            }
            for (int l = 0; l + 1 < levels.Count; l++)
            {
                Vector3 mid = foot + lie * new Vector3(0f, (levels[l].x + levels[l + 1].x) * 0.5f, 0f);
                bool ledge = Mathf.Abs(levels[l].x - levels[l + 1].x) < 0.01f;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 a = P(l, k), b = P(l, k + 1), c = P(l + 1, k + 1), d = P(l + 1, k);
                    s.Face(a, b, c, d, ledge ? lie * (levels[l].y > levels[l + 1].y ? Vector3.up : Vector3.down) : (a + b + c + d) * 0.25f - mid);
                }
            }
            int top = levels.Count - 1;
            Vector3 up = lie * Vector3.up;
            s.Face(P(top, 0), P(top, 1), P(top, 2), P(top, 3), up).Face(P(top, 0), P(top, 3), P(top, 4), P(top, 7), up).Face(P(top, 4), P(top, 5), P(top, 6), P(top, 7), up);
            return s;
        }

        /// <summary>The outer edge of a plate that Winding.Bore makes, when that edge can be seen.</summary>
        public static Mesh Rim(Func<float, float> outer, float near, float far, int around)
        {
            var k = new MeshKit();
            Vector3 P(int i, float z) { float a = i % around * Tunnel.TwoPi / around, r = outer(a); return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
            for (int i = 0; i < around; i++) { Vector3 o = P(i, 0f) + P(i + 1, 0f); k.Quad(P(i, near), P(i + 1, near), P(i + 1, far), P(i, far), o); }
            return k.Build("rim");
        }

        /// <summary>How far a rectangle's edge is from the middle, by angle.</summary>
        public static float Edge(float a, float half, float top, float bottom)
        {
            float c = Mathf.Abs(Mathf.Cos(a)), s = Mathf.Sin(a);
            return Mathf.Min(half / Mathf.Max(c, 1e-4f), (s > 0f ? top : bottom) / Mathf.Max(Mathf.Abs(s), 1e-4f));
        }

        public const float WagonLong = 13f;

        /// <summary>
        /// An armoured supply wagon standing on y 0, along z, 5 wide and as high: 0 a closed hull, 1 tanks in a cradle, 2 a
        /// flat with a gun carriage under its sheet, 3 the engine. Its meshes are hull, iron and lamps. Without its gear it has no
        /// wheels or frame, for where wagons lie in heaps.
        /// </summary>
        public static Mesh[] Wagon(int kind, bool gear = true)
        {
            Sculpt h = new Sculpt(), i = new Sculpt(), l = new Sculpt();
            const float half = WagonLong * 0.46f;
            for (int e = -1; gear && e <= 1; e += 2)
            {
                i.Beam(new Vector3(e * 1.6f, 1.15f, -half), new Vector3(e * 1.6f, 1.15f, half), 0.5f);
                for (int b = -1; b <= 1; b += 2)
                {
                    i.Box(new Vector3(e * 1.75f, 0.85f, b * 3.9f), new Vector3(0.3f, 0.7f, 3f));
                    for (int w = -1; w <= 1; w += 2) i.Rod(new Vector3(e * 1.3f, 0.6f, b * 3.9f + w * 1f), new Vector3(e * 1.65f, 0.6f, b * 3.9f + w * 1f), 0.6f, 10);
                    i.Rod(new Vector3(e * 1.2f, 1.3f, b * half), new Vector3(e * 1.2f, 1.3f, b * (half + 0.45f)), 0.34f, 8);
                }
            }
            if (kind == 0 || kind == 3)
            {
                float top = kind == 3 ? 5.2f : 4.7f;
                Vector2[] cut = { new Vector2(-1.9f, 1.4f), new Vector2(1.9f, 1.4f), new Vector2(2.5f, 2.3f), new Vector2(2.05f, top - 0.6f), new Vector2(1.3f, top), new Vector2(-1.3f, top), new Vector2(-2.05f, top - 0.6f), new Vector2(-2.5f, 2.3f) };
                float nose = kind == 3 ? 0.55f : 0.93f;
                float[] at = { -half, -half + 0.6f, half - (kind == 3 ? 3.2f : 0.6f), half };
                Vector3 On(int c, int z) { float k = z == 0 ? 0.93f : z == 3 ? nose : 1f; return new Vector3(cut[c & 7].x * k, 1.4f + (cut[c & 7].y - 1.4f) * k, at[z]); }
                for (int z = 0; z < 3; z++) for (int c = 0; c < 8; c++) { Vector3 m = (On(c, z) + On(c + 1, z + 1)) * 0.5f; h.Face(On(c, z), On(c + 1, z), On(c + 1, z + 1), On(c, z + 1), new Vector3(m.x, m.y - 3f, 0f)); }
                for (int z = 0; z <= 3; z += 3) { Vector3 o = z == 0 ? Vector3.back : Vector3.forward; h.Face(On(0, z), On(1, z), On(2, z), On(7, z), o).Face(On(7, z), On(2, z), On(3, z), On(6, z), o).Face(On(6, z), On(3, z), On(4, z), On(5, z), o); }
                // Straps over it, a hatch, slits low along the side.
                for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2)
                {
                    float z = Mathf.Lerp(-half + 1.2f, half - (kind == 3 ? 3.6f : 1.2f), k / 3f);
                    i.Beam(new Vector3(e * 2.56f, 2.3f, z), new Vector3(e * 2.14f, top - 0.55f, z), 0.28f).Beam(new Vector3(e * 2.14f, top - 0.55f, z), new Vector3(e * 1.3f, top + 0.08f, z), 0.28f);
                    if (k < 3) l.Box(new Vector3(e * 2.33f, 3.1f, z + 1.6f), new Vector3(0.12f, 0.26f, 1.3f), Quaternion.Euler(0f, 0f, e * 11f));
                }
                if (kind == 3)
                {
                    i.Box(new Vector3(0f, top + 0.35f, -2.2f), new Vector3(1.8f, 0.8f, 3f)).Rod(new Vector3(-0.35f, top + 0.5f, -0.8f), new Vector3(-0.35f, top + 0.9f, 1.9f), 0.13f, 6).Rod(new Vector3(0.35f, top + 0.5f, -0.8f), new Vector3(0.35f, top + 0.9f, 1.9f), 0.13f, 6);
                    i.Box(new Vector3(0f, 0.75f, half + 0.35f), new Vector3(4.4f, 0.9f, 0.3f), Quaternion.Euler(-24f, 0f, 0f));
                    for (int e = -1; e <= 1; e += 2) l.Box(new Vector3(e * 0.8f, 2.3f, half + 0.06f), new Vector3(0.5f, 0.42f, 0.14f));
                }
                else i.Box(new Vector3(0f, top + 0.1f, 0f), new Vector3(1.5f, 0.3f, 2.2f));
            }
            else if (kind == 1)
            {
                for (int k = 0; k < 2; k++)
                {
                    float z = (k - 0.5f) * 5.7f;
                    h.Tube(new[] { new Vector3(0f, 3.2f, z - 2.7f), new Vector3(0f, 3.2f, z - 2.2f), new Vector3(0f, 3.2f, z + 2.2f), new Vector3(0f, 3.2f, z + 2.7f) }, new[] { 1.1f, 1.85f, 1.85f, 1.1f }, 14);
                    i.Rod(new Vector3(0f, 5f, z), new Vector3(0f, 5.5f, z), 0.5f, 9);
                    for (int b = -1; b <= 1; b += 2) i.Hoop(new Vector3(0f, 3.2f, z + b * 1.4f), Vector3.right, Vector3.up, 1.93f, 0.13f, 14, 4);
                }
                for (int e = -1; e <= 1; e += 2) i.Beam(new Vector3(e * 2.1f, 1.7f, -half), new Vector3(e * 2.1f, 1.7f, half), 0.36f);
            }
            else
            {
                i.Box(new Vector3(0f, 1.6f, 0f), new Vector3(4.6f, 0.35f, half * 2f));
                h.Lump(new Vector3(0f, 2.8f, -1.6f), new Vector3(1.9f, 1.5f, 2.6f), Quaternion.identity, 0.09f, 11, 6).Lump(new Vector3(0f, 2.3f, 1.9f), new Vector3(1.3f, 0.8f, 1.9f), Quaternion.identity, 0.1f, 9, 5);
                i.Rod(new Vector3(0f, 3.3f, 0.4f), new Vector3(0f, 4.5f, half + 0.6f), 0.24f, 8);
                for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2) i.Beam(new Vector3(e * 2.2f, 1.75f, -4f + k * 2f), new Vector3(e * 0.9f, 3.6f, -2.6f + k * 0.8f), 0.09f);
            }
            l.Box(new Vector3(2f, 1.9f, -half - 0.03f), new Vector3(0.36f, 0.36f, 0.12f));
            return new[] { h.Done("wagon"), i.Done("wagon iron"), l.Done("wagon lamps") };
        }
    }
}
