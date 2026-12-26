using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Square plates with round holes cut right through them (RSG-T139): stage 76's plates, its boss's small ones, and its walls of light.</summary>
    static class Pierced
    {
        /// <summary>The heights at which something about the outline changes: even steps, and closer ones round each hole.</summary>
        static List<float> Levels(float half, float hole, Vector2[] at)
        {
            var y = new List<float>();
            for (int i = 0; i <= 8; i++) y.Add(Mathf.Lerp(-half, half, i / 8f));
            foreach (Vector2 c in at) for (int i = -6; i <= 6; i++) y.Add(Mathf.Clamp(c.y + hole * Mathf.Sin(i * Mathf.PI / 12f), -half, half));
            y.Sort();
            for (int i = y.Count - 1; i > 0; i--) if (y[i] - y[i - 1] < half * 0.0005f) y.RemoveAt(i);
            return y;
        }

        static float Across(float y, Vector2 c, float hole) => Mathf.Sqrt(Mathf.Max(0f, hole * hole - (y - c.y) * (y - c.y)));
        static Vector2[] InOrder(Vector2[] at) { var c = (Vector2[])at.Clone(); Array.Sort(c, (a, b) => a.x.CompareTo(b.x)); return c; }

        /// <summary>Its faces look along z both ways; the holes must not overlap or run off the side.</summary>
        public static Mesh Plate(string key, float half, float thick, float hole, params Vector2[] holes) => MeshKit.Keep("pierced " + key, () =>
        {
            Vector2[] at = InOrder(holes);
            var k = new MeshKit();
            float z = thick * 0.5f;
            List<float> y = Levels(half, hole, at);
            void Piece(float a0, float a1, float b0, float b1, float y0, float y1)
            {
                k.Quad(new Vector3(a0, y0, -z), new Vector3(b0, y0, -z), new Vector3(b1, y1, -z), new Vector3(a1, y1, -z), Vector3.back);
                k.Quad(new Vector3(a0, y0, z), new Vector3(b0, y0, z), new Vector3(b1, y1, z), new Vector3(a1, y1, z), Vector3.forward);
            }
            void End(float x0, float x1, float y0, float y1, Vector3 outward) => k.Quad(new Vector3(x0, y0, -z), new Vector3(x1, y1, -z), new Vector3(x1, y1, z), new Vector3(x0, y0, z), outward);
            for (int i = 0; i + 1 < y.Count; i++)
            {
                float y0 = y[i], y1 = y[i + 1], mid = (y0 + y1) * 0.5f, a0 = -half, a1 = -half;
                foreach (Vector2 c in at)
                {
                    if (Mathf.Abs(mid - c.y) >= hole) continue;
                    float w0 = Across(y0, c, hole), w1 = Across(y1, c, hole);
                    Piece(a0, a1, c.x - w0, c.x - w1, y0, y1);
                    End(c.x - w0, c.x - w1, y0, y1, new Vector3(w0 + w1, c.y * 2f - y0 - y1, 0f));
                    End(c.x + w0, c.x + w1, y0, y1, new Vector3(-w0 - w1, c.y * 2f - y0 - y1, 0f));
                    a0 = c.x + w0; a1 = c.x + w1;
                }
                Piece(a0, a1, half, half, y0, y1);
                End(-half, -half, y0, y1, Vector3.left);
                End(half, half, y0, y1, Vector3.right);
            }
            for (int s = -1; s <= 1; s += 2) k.Quad(new Vector3(-half, s * half, -z), new Vector3(half, s * half, -z), new Vector3(half, s * half, z), new Vector3(-half, s * half, z), new Vector3(0f, s, 0f));
            return k.Build("pierced plate");
        });

        /// <summary>A lattice of lines with the same holes in it, and a double line round each.</summary>
        public static Mesh Lattice(string key, float half, int lines, float wide, float hole, params Vector2[] holes) => MeshKit.Keep("lattice " + key, () =>
        {
            var k = new MeshKit();
            void Line(Vector2 a, Vector2 b)
            {
                Vector2 side = (b - a).normalized * wide * 0.5f; side = new Vector2(-side.y, side.x);
                k.Quad(a - side, b - side, b + side, a + side, Vector3.back);
            }
            for (int turn = 0; turn < 2; turn++)
                for (int i = 0; i <= lines; i++)
                {
                    float u = Mathf.Lerp(-half, half, i / (float)lines);
                    Vector2 V(float along) => turn == 0 ? new Vector2(along, u) : new Vector2(u, along);
                    Vector2[] at = turn == 0 ? holes : Array.ConvertAll(holes, c => new Vector2(c.y, c.x));
                    float from = -half;
                    foreach (Vector2 c in InOrder(at))
                    {
                        float w = Across(u, c, hole);
                        if (w <= 0f) continue;
                        if (c.x - w > from) Line(V(from), V(c.x - w));
                        from = c.x + w;
                    }
                    if (from < half) Line(V(from), V(half));
                }
            foreach (Vector2 c in holes)
                for (int r = 0; r < 2; r++)
                    for (int i = 0; i < 40; i++)
                    {
                        float a = i * Tunnel.TwoPi / 40f, b = (i + 1f) * Tunnel.TwoPi / 40f, far = hole * (1f + 0.07f * r);
                        Line(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, c + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * far);
                    }
            return k.Build("lattice");
        });

        /// <summary>A flanged collar for a hole, bolted down.</summary>
        public static void Collar(Transform on, Vector2 at, float hole, float deep, Material metal, Material bolts)
        {
            Transform c = Machining.Node(on, "Collar", at);
            float d = deep * 0.5f, near = hole * 1.01f;
            Machining.Bit(c, "Flange", Machining.Turned($"pierced collar {hole} {deep}", 32, d, near, -d, near, -d, hole * 1.16f, -d * 0.6f, hole * 1.2f, d * 0.6f, hole * 1.2f, d, hole * 1.16f, d, near), metal);
            for (int k = 0; k < 10; k++) Machining.Bit(c, "Bolt", MeshKit.Box(new Vector3(hole * 0.07f, hole * 0.07f, deep * 1.12f)), bolts, Forge.Polar(k * Tunnel.TwoPi / 10f, hole * 1.1f, 0f), new Vector3(0f, 0f, k * 36f));
        }
    }
}
