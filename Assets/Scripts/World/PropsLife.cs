using System.Collections.Generic;
using UnityEngine;
using Random = StarGyre.PropsDice;

namespace StarGyre
{
    /// <summary>
    /// The small lives beside the way (RSG-T310). Each goes about its own business until the ship comes near, then runs, flies or swims
    /// off, always away from the rail, and is gone into a crack or the haze. They are drawn with the props; their legs, wings and tails
    /// move in the shader, so each is only a place and a direction here.
    /// </summary>
    static class PropsLife
    {
        internal sealed class Critter
        {
            public string Kind;
            public PropDef Def;
            public readonly Vector3[] P = new Vector3[4], N = new Vector3[4];     // where it potters (0 to 1) and where it runs to (2, then 3)
            public Vector3 Away, Last;
            public Vector4 Tint;
            public Quaternion Faces;
            public float Late, Keep, Shown, Size, U, Goal, Wait, Beat, Nerve, Fled, Wide;
            public bool Walks, Perches, Known;
        }

        static readonly Stack<Critter> spare = new Stack<Critter>();
        internal static void Free(Critter k) => spare.Push(k);

        internal static bool Walks(string kind) => kind == "crab" || kind == "beetle" || kind == "rat" || kind == "lizard" || kind == "bird";
        internal static int Many(string kind)
        {
            switch (kind)
            {
                case "fish": return Random.Range(6, 12);
                case "moth": return Random.Range(4, 8);
                case "bat": return Random.Range(3, 7);
                case "bird": return Random.Range(3, 7);
                case "drone": return Random.Range(1, 3);
                case "lizard": return Random.Range(1, 3);
                default: return Random.Range(3, 6);
            }
        }

        internal static Critter New(string kind)
        {
            Critter k = spare.Count > 0 ? spare.Pop() : new Critter();
            k.Kind = kind;
            k.Def = PropShapes.Of(kind);
            k.Perches = kind == "bird";
            k.Walks = Walks(kind) && !k.Perches;
            k.Size = Random.Range(k.Def.Min, k.Def.Max);
            k.Late = Random.value * 6f;
            k.U = Random.value;
            k.Goal = Random.value;
            k.Wait = Random.Range(0f, 1.5f);
            k.Beat = Random.value * 6f;
            k.Nerve = Random.Range(24f, 40f);          // how near the ship may come, in metres of rail
            k.Fled = 0f;
            k.Known = false;
            k.Wide = kind == "fish" ? 2.6f : kind == "moth" ? 1.3f : kind == "drone" ? 1.8f : 3f;
            return k;
        }

        static float Pace(string kind) => kind == "beetle" ? 0.5f : kind == "crab" ? 0.7f : kind == "lizard" ? 1.3f : 1.1f;
        static float Dash(string kind) => kind == "beetle" ? 3.2f : kind == "crab" ? 4.5f : 7f;

        internal static void Go(Critter k, Props.Cluster c, Railscape rail, float dt, float clock, float share, float fade)
        {
            bool stays = k.Keep <= share;
            k.Shown = Mathf.MoveTowards(k.Shown, stays ? 1f : 0f, fade);
            if (k.Shown <= 0f) return;
            float z = c.At(k.P[0], rail).z;
            if (z < Tunnel.CameraZ) return;
            bool scared = k.Fled > 0f || z < k.Nerve;
            if (scared) k.Fled += dt;
            if (k.Walks) Walk(k, c, rail, dt, scared);
            else Fly(k, c, rail, dt, clock, scared);
        }

        static void Show(Critter k, PropDef d, Vector3 at, Quaternion turn, float size, float swing) => d.Draw(Matrix4x4.TRS(at, turn, Vector3.one * size), k.Tint, k.Beat, swing, k.Late);

        /// <summary>On foot: from one spot to another with rests between, then away as fast as it can and into its hole.</summary>
        static void Walk(Critter k, Props.Cluster c, Railscape rail, float dt, bool scared)
        {
            // U runs 0 to 1 while it potters, on to 3 along the way out.
            float pace = 0f;
            Vector3 a, b, na, nb;
            float u;
            if (!scared)
            {
                a = k.P[0]; b = k.P[1]; na = k.N[0]; nb = k.N[1];
                float len = Mathf.Max(0.3f, (b - a).magnitude);
                if (k.Wait > 0f) k.Wait -= dt;
                else
                {
                    pace = Pace(k.Kind);
                    k.U = Mathf.MoveTowards(k.U, k.Goal, pace * dt / len);
                    if (Mathf.Abs(k.U - k.Goal) < 0.001f) { k.Wait = Random.Range(0.3f, 2.4f); k.Goal = Random.value; }
                }
                u = k.U;
                if (k.Goal < k.U) { Vector3 t = a; a = b; b = t; t = na; na = nb; nb = t; u = 1f - u; }
            }
            else
            {
                if (!k.Known) { k.Known = true; k.P[1] = Vector3.Lerp(k.P[0], k.P[1], k.U); k.N[1] = Vector3.Slerp(k.N[0], k.N[1], k.U); k.U = 1f; }
                pace = Dash(k.Kind);
                int i = k.U < 2f ? 1 : 2;
                a = k.P[i]; b = k.P[i + 1]; na = k.N[i]; nb = k.N[i + 1];
                k.U = Mathf.Min(3f, k.U + pace * dt / Mathf.Max(0.3f, (b - a).magnitude));
                u = Mathf.Clamp01(k.U - i);
            }
            Vector3 up = Vector3.Slerp(na, nb, u), way = Vector3.ProjectOnPlane(b - a, up);
            if (way.sqrMagnitude < 1e-4f) way = Vector3.Cross(up, Vector3.right);
            Quaternion face = Quaternion.LookRotation(way, up);
            if (k.Kind == "crab") face *= Quaternion.Euler(0f, 90f, 0f);       // sideways, as they do
            k.Faces = k.Faces == default ? face : Quaternion.Slerp(k.Faces, face, 1f - Mathf.Exp(-dt * (scared ? 16f : 7f)));
            k.Beat += dt * pace * 11f / k.Size;
            float hole = scared ? Mathf.Clamp01((3f - k.U) * 3f) : 1f;
            if (hole <= 0f) return;
            Show(k, k.Def, c.At(Vector3.Lerp(a, b, u), rail), c.Turn * k.Faces, k.Size * k.Shown * hole, pace > 0f ? 1f : 0f);
        }

        /// <summary>On the wing or in the water: round its own patch of air, then off and away.</summary>
        static void Fly(Critter k, Props.Cluster c, Railscape rail, float dt, float clock, bool scared)
        {
            float t = k.Fled, beat, swing = 1f, size = k.Size * k.Shown;
            Vector3 at;
            if (k.Perches)
            {
                if (!scared)
                {
                    PropDef sits = PropShapes.Of("perched");
                    float look = 40f * Mathf.Sin(Mathf.Floor(clock * 0.8f + k.Late) * 2.4f);
                    Quaternion turn = Quaternion.FromToRotation(Vector3.up, k.N[0]) * Quaternion.Euler(0f, k.Late * 60f + look, 0f);
                    k.Faces = k.Faces == default ? turn : Quaternion.Slerp(k.Faces, turn, 1f - Mathf.Exp(-dt * 9f));
                    Show(k, sits, c.At(k.P[0], rail), c.Turn * k.Faces, size, 0f);
                    k.Last = k.P[0];
                    return;
                }
                // A spring, a hard climb, then away on a long curve.
                float gone = 12f * (t - 0.35f * (1f - Mathf.Exp(-t / 0.35f)));
                at = k.P[0] + Vector3.up * (0.4f + 0.7f * (1f - Mathf.Exp(-t * 5f))) + k.Away * gone + Vector3.right * (0.05f * gone * Mathf.Sin(t * 1.7f + k.Late));
                beat = Mathf.Lerp(23f, 13f, Mathf.Clamp01(t));
                size *= Mathf.Clamp01((3.6f - t) * 1.5f);
            }
            else
            {
                float round, w = k.Wide, a;
                switch (k.Kind)
                {
                    case "fish":
                        round = 0.55f; beat = 8f; a = clock * round + k.Late * 0.32f;
                        at = new Vector3(0.45f * w * Mathf.Sin(a) + 0.35f * Mathf.Sin(k.Late * 7f), 0.22f * w * Mathf.Sin(a * 2f + 1f) + 0.5f * Mathf.Sin(k.Late * 5f), w * Mathf.Cos(a));
                        break;
                    case "moth":
                        beat = 17f; a = clock * 1.6f + k.Late * 2f;
                        at = new Vector3(w * 0.8f * Mathf.Sin(a) * Mathf.Cos(a * 0.37f + k.Late), w * 0.6f * Mathf.Sin(a * 1.31f + k.Late), w * 0.8f * Mathf.Cos(a * 0.83f));
                        break;
                    case "drone":
                        beat = 0f; swing = 0f; a = clock * 0.35f + k.Late * 3f;
                        at = new Vector3(w * 0.6f * Mathf.Sin(a), 0.4f * w * Mathf.Sin(a * 0.7f + 2f), w * 0.8f * Mathf.Cos(a * 0.6f));
                        break;
                    default:        // bats
                        beat = 15f; a = clock * 1.5f + k.Late * 1.4f;
                        at = new Vector3(w * 0.8f * Mathf.Sin(a), w * 0.35f * Mathf.Sin(a * 1.7f + k.Late), w * Mathf.Cos(a));
                        break;
                }
                if (scared)
                {
                    float e = 1f - Mathf.Exp(-t * 3f), far = k.Kind == "drone" ? 1.6f * e : (k.Kind == "fish" ? 8f : 9f) * (t - 0.3f * (1f - Mathf.Exp(-t / 0.3f)));
                    at = at * (1f + (k.Kind == "drone" ? 0f : 0.45f * e)) + k.Away * far;
                    beat *= 1f + 0.7f * e;
                    if (k.Kind != "drone") size *= Mathf.Clamp01((2.6f - t) * 1.4f);
                }
                at += k.P[0];
            }
            if (size <= 0f) return;
            k.Beat += dt * beat;
            Vector3 way = at - k.Last;
            if (k.Known || k.Perches)
            {
                if (dt > 0f && way.sqrMagnitude > 1e-8f)
                {
                    if (k.Kind == "drone") way = Vector3.Slerp(Vector3.ProjectOnPlane(way, Vector3.up).normalized, Vector3.forward, 0.3f) + Vector3.down * 0.05f;
                    Quaternion face = Quaternion.LookRotation(way, Vector3.up);
                    k.Faces = k.Faces == default ? face : Quaternion.Slerp(k.Faces, face, 1f - Mathf.Exp(-dt * (k.Kind == "drone" ? 2f : 9f)));
                }
            }
            else k.Faces = Quaternion.identity;
            k.Known = true;
            k.Last = at;
            Show(k, k.Def, c.At(at, rail), c.Turn * k.Faces, size, swing);
        }
    }
}
