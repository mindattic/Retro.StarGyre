using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What holds up what (RSG-T299). A mesh is sorted into its solids: triangles that share corners. A solid may be bitten only when it is
    /// closed (every edge has just two faces), and only where no other solid of the mesh comes near the bite: so whatever leant on it,
    /// stood on it or was let into it still does. The bitten solid itself has to come through <see cref="Whole"/>.
    /// </summary>
    internal sealed class SmatterBody
    {
        public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>();      // three to a triangle
        public readonly List<int> Of = new List<int>();            // the solid each triangle belongs to
        public readonly List<bool> Closed = new List<bool>();      // by solid
        public readonly List<Bounds> Box = new List<Bounds>();
        public readonly List<float> Sum = new List<float>(), Length = new List<float>();     // areas and edge lengths so far
        public readonly List<(Vector3 A, Vector3 B, Vector3 N, Vector3 M, int Of)> Edges = new List<(Vector3, Vector3, Vector3, Vector3, int)>();
        public Vector3 Low, High;

        readonly Dictionary<Vector3Int, int> spots = new Dictionary<Vector3Int, int>();
        readonly Dictionary<(int, int), (int Tri, int Count, bool Turned, Vector3 N)> edges = new Dictionary<(int, int), (int, int, bool, Vector3)>();
        readonly List<int> root = new List<int>(), at = new List<int>();
        int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }

        public void Read(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 scale)
        {
            P.Clear(); N.Clear(); Of.Clear(); Closed.Clear(); Box.Clear(); Sum.Clear(); Length.Clear(); Edges.Clear(); spots.Clear(); edges.Clear(); root.Clear(); at.Clear();
            Low = Vector3.one * float.MaxValue; High = -Low;
            for (int i = 0; i < t.Count; i++)
            {
                Vector3 p = Vector3.Scale(v[t[i]], scale);
                P.Add(p);
                N.Add(n.Count == v.Count ? n[t[i]] : Vector3.zero);
                Low = Vector3.Min(Low, p); High = Vector3.Max(High, p);
            }
            float grain = Mathf.Max(1e-4f, (High - Low).magnitude * 2e-5f);
            for (int i = 0; i < P.Count; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(P[i].x / grain), Mathf.RoundToInt(P[i].y / grain), Mathf.RoundToInt(P[i].z / grain));
                if (!spots.TryGetValue(k, out int s)) { spots[k] = s = root.Count; root.Add(s); }
                at.Add(s);
            }
            for (int i = 0; i < at.Count; i += 3) { root[Root(at[i])] = Root(at[i + 1]); root[Root(at[i + 1])] = Root(at[i + 2]); }
            var name = new Dictionary<int, int>();
            for (int i = 0; i < at.Count; i += 3)
            {
                int r = Root(at[i]);
                if (!name.TryGetValue(r, out int k)) { name[r] = k = Closed.Count; Closed.Add(true); Box.Add(new Bounds(P[i], Vector3.zero)); }
                Of.Add(k);
                Bounds b = Box[k];
                for (int c = 0; c < 3; c++) b.Encapsulate(P[i + c]);
                Box[k] = b;
            }
            float sum = 0f, run = 0f;
            for (int i = 0; i < P.Count; i += 3)
            {
                Vector3 c = Vector3.Cross(P[i + 1] - P[i], P[i + 2] - P[i]);
                float area = c.magnitude * 0.5f;
                sum += area;
                Sum.Add(sum);
                Vector3 face = area > 1e-9f ? c / (area * 2f) : Vector3.zero;
                for (int k = 0; k < 3; k++)
                {
                    int a = at[i + k], b = at[i + (k + 1) % 3];
                    if (a == b) continue;
                    var key = a < b ? (a, b) : (b, a);
                    if (!edges.TryGetValue(key, out var was)) { edges[key] = (i, 1, a > b, face); continue; }
                    edges[key] = (was.Tri, was.Count + 1, was.Turned, was.N);
                    if (was.Count > 1 || was.Turned == a > b) { Closed[Of[i / 3]] = false; continue; }      // more than two faces, or two that disagree which side is out
                    if (Vector3.Dot(was.N, face) > 0.72f || Vector3.Dot(was.N, P[i + (k + 2) % 3] - P[i + k]) > -1e-4f) continue;
                    float len = (P[i + (k + 1) % 3] - P[i + k]).magnitude;
                    if (len < 0.3f) continue;
                    run += len;
                    Edges.Add((P[i + k], P[i + (k + 1) % 3], was.N, face, Of[i / 3]));
                    Length.Add(run);
                }
            }
            foreach (var e in edges.Values) if (e.Count != 2) Closed[Of[e.Tri / 3]] = false;
        }

        /// <summary>How far a line runs before it meets a face of this solid (any solid for -1), or most.</summary>
        public float Ray(Vector3 o, Vector3 d, float most, int of, bool leaving, out int hit)
        {
            hit = -1;
            for (int i = 0; i < P.Count; i += 3)
            {
                if (of >= 0 && Of[i / 3] != of) continue;
                Vector3 p = P[i], e = P[i + 1] - p, f = P[i + 2] - p, h = Vector3.Cross(d, f);
                float det = Vector3.Dot(e, h);
                if (det > -1e-8f && det < 1e-8f || leaving && det > 0f) continue;      // det is above 0 where the line comes at the face from outside
                float inv = 1f / det;
                Vector3 w = o - p;
                float u = Vector3.Dot(w, h) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(w, e);
                float r = Vector3.Dot(d, q) * inv;
                if (r < 0f || u + r > 1f) continue;
                float k = Vector3.Dot(f, q) * inv;
                if (k > 0.001f && k < most) { most = k; hit = i; }
            }
            return most;
        }

        /// <summary>Does any other solid of the mesh come into the room a bite takes, or right up to it?</summary>
        public bool Leant(Chisel.Bite b)
        {
            for (int i = 0; i < P.Count; i += 3) if (Of[i / 3] != b.Of && Comes(b, P[i], P[i + 1], P[i + 2])) return true;
            return false;
        }

        /// <summary>Judged on the generous side.</summary>
        internal static bool Comes(Chisel.Bite b, Vector3 p, Vector3 q, Vector3 r)
        {
            const float slack = 1.06f;
            float beyond = 0.12f + 0.05f * b.Deep;
            Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            for (int k = 0; k < 3; k++)
            {
                Vector3 d = (k == 0 ? p : k == 1 ? q : r) - b.At, c = new Vector3(Vector3.Dot(d, b.A) / b.Long, Vector3.Dot(d, b.B) / b.Wide, Vector3.Dot(d, b.In));
                lo = Vector3.Min(lo, c); hi = Vector3.Max(hi, c);
            }
            return lo.x < slack && hi.x > -slack && lo.y < slack && hi.y > -slack && lo.z < b.Deep + beyond && hi.z > -beyond;
        }

        // ---------------------------------------------------------------- the proof

        const int Cells = 24;
        readonly float[] turns = new float[Cells * Cells * Cells];
        readonly bool[] was = new bool[Cells * Cells * Cells], now = new bool[Cells * Cells * Cells], seen = new bool[Cells * Cells * Cells];
        readonly Stack<int> todo = new Stack<int>();
        int filled = -1;

        /// <summary>A new mesh has been read: what was worked out for the last one no longer holds.</summary>
        public void Forget() => filled = -1;

        /// <summary>
        /// Is a bitten solid still one that can stand? It is filled with small cells, before and after. What is left must hang together in
        /// one piece, and every cut across it, in all three directions, must keep at least 60 in 100 of what was there: so it is nowhere cut
        /// through, and nowhere so thin that what is above it could not be carried.
        /// </summary>
        public bool Whole(List<Chisel.Corner> after, int solid, out string why)
        {
            Bounds b = Box[solid];
            if (filled != solid)
            {
                for (int i = 0; i < turns.Length; i++) turns[i] = 0f;
                for (int i = 0; i < P.Count; i += 3) if (Of[i / 3] == solid) Fill(P[i], P[i + 1], P[i + 2], b);
                Settle(was);
                filled = solid;
            }
            for (int i = 0; i < turns.Length; i++) turns[i] = 0f;
            for (int i = 0; i < after.Count; i += 3) if (after[i].Of == solid) Fill(after[i].P, after[i + 1].P, after[i + 2].P, b);
            Settle(now);
            int first = Pieces(was), left = Pieces(now);
            if (first < 1) { why = "nothing solid in it"; return false; }
            if (left > first) { why = $"falls into {left} pieces"; return false; }
            for (int axis = 0; axis < 3; axis++)
            {
                int step = axis == 0 ? 1 : axis == 1 ? Cells : Cells * Cells, u = axis == 0 ? Cells : 1, v = axis == 2 ? Cells : Cells * Cells;
                for (int s = 0; s < Cells; s++)
                {
                    int a = 0, c = 0;
                    for (int i = 0; i < Cells; i++) for (int j = 0; j < Cells; j++) { int k = s * step + i * u + j * v; if (was[k]) { a++; if (now[k]) c++; } }
                    // The very ends of a rounded thing are a few cells: they carry nothing.
                    if (a >= 8 && c < a * 0.6f) { why = $"only {100 * c / a}% left across it"; return false; }
                }
            }
            why = "one piece";
            return true;
        }

        /// <summary>Does what is left of a solid after a break hang together? Anything of three cells or more by itself is a chip in the air.</summary>
        public bool OnePiece(List<Chisel.Corner> after)
        {
            if (after.Count == 0) return false;
            var b = new Bounds(after[0].P, Vector3.zero);
            foreach (Chisel.Corner c in after) b.Encapsulate(c.P);
            for (int i = 0; i < turns.Length; i++) turns[i] = 0f;
            for (int i = 0; i < after.Count; i += 3) Fill(after[i].P, after[i + 1].P, after[i + 2].P, b);
            Settle(now);
            return Pieces(now, 3) == 1;
        }

        /// <summary>Lines through the middle of each column of cells, along z: every face they cross turns inside to out or back.</summary>
        void Fill(Vector3 p, Vector3 q, Vector3 r, Bounds b)
        {
            Vector3 lo = b.min, s = b.size;
            float cx = Mathf.Max(1e-5f, s.x / Cells), cy = Mathf.Max(1e-5f, s.y / Cells), cz = Mathf.Max(1e-5f, s.z / Cells);
            // A hair off the middle, so that no line runs along an edge.
            float ox = 0.5f + 0.0137f, oy = 0.5f - 0.0213f;
            float area = (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            if (Mathf.Abs(area) < 1e-12f) return;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(p.x, Mathf.Min(q.x, r.x)) - lo.x) / cx - ox)), x1 = Mathf.Min(Cells - 1, Mathf.CeilToInt((Mathf.Max(p.x, Mathf.Max(q.x, r.x)) - lo.x) / cx - ox));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(p.y, Mathf.Min(q.y, r.y)) - lo.y) / cy - oy)), y1 = Mathf.Min(Cells - 1, Mathf.CeilToInt((Mathf.Max(p.y, Mathf.Max(q.y, r.y)) - lo.y) / cy - oy));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float X = lo.x + (x + ox) * cx, Y = lo.y + (y + oy) * cy;
                    float u = ((q.x - X) * (r.y - Y) - (q.y - Y) * (r.x - X)) / area, v = ((r.x - X) * (p.y - Y) - (r.y - Y) * (p.x - X)) / area, w = 1f - u - v;
                    if (u < 0f || v < 0f || w < 0f) continue;
                    float z = (p.z * u + q.z * v + r.z * w - lo.z) / cz - 0.5f;
                    int from = Mathf.Max(0, Mathf.CeilToInt(z));
                    if (from < Cells) turns[from * Cells * Cells + y * Cells + x] += area > 0f ? -1f : 1f;       // turned to +z it is a way out
                }
        }

        void Settle(bool[] into)
        {
            for (int c = 0; c < Cells * Cells; c++)
            {
                float t = 0f;
                for (int z = 0; z < Cells; z++) { t += turns[z * Cells * Cells + c]; into[z * Cells * Cells + c] = t > 0.5f; }
            }
        }

        int Pieces(bool[] of, int least = 1)
        {
            System.Array.Clear(seen, 0, seen.Length);
            int n = 0;
            for (int i = 0; i < of.Length; i++)
            {
                if (!of[i] || seen[i]) continue;
                int cells = 0;
                seen[i] = true;
                todo.Push(i);
                while (todo.Count > 0)
                {
                    cells++;
                    int k = todo.Pop(), x = k % Cells, y = k / Cells % Cells, z = k / (Cells * Cells);
                    if (x > 0) Go(k - 1); if (x < Cells - 1) Go(k + 1);
                    if (y > 0) Go(k - Cells); if (y < Cells - 1) Go(k + Cells);
                    if (z > 0) Go(k - Cells * Cells); if (z < Cells - 1) Go(k + Cells * Cells);
                }
                if (cells >= least) n++;
            }
            return n;
            void Go(int k) { if (!of[k] || seen[k]) return; seen[k] = true; todo.Push(k); }
        }
    }

    /// <summary>One worn copy being made from a body, which stays as it is.</summary>
    internal sealed class SmatterWearing
    {
        /// <summary>The most that anything added may stand out from the face it is on.</summary>
        internal const float Proud = 0.3f;

        readonly SmatterBody body;
        internal readonly Chisel Cut = new Chisel();
        internal readonly List<Chisel.Bite> Taken = new List<Chisel.Bite>();
        internal int Refused, Grown;
        internal int Bites => Taken.Count;
        internal string Support;
        readonly int seed, up, sign;        // the axis that points up, and which way along it
        readonly Vector3 size, middle;
        readonly float mid, large;
        readonly List<(Vector3 At, float R)> taken = new List<(Vector3, float)>();
        int dice;
        float Roll() => Chisel.Hash(++dice, seed);

        internal bool Any => Bites + Grown > 0;

        /// <summary>up: 0 to 2 for x, y, z pointing up, 3 to 5 for pointing down.</summary>
        public SmatterWearing(SmatterBody from, Decay kind, Overgrowth green, int seed, float amount, int up)
        {
            body = from; this.seed = seed; this.up = up % 3; sign = up < 3 ? 1 : -1;
            for (int i = 0; i < from.P.Count; i++) Cut.All.Add(new Chisel.Corner { P = from.P[i], N = from.N[i], Of = from.Of[i / 3] });
            from.Forget();
            size = from.High - from.Low;
            middle = (from.High + from.Low) * 0.5f;
            large = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            mid = Mathf.Max(Mathf.Min(size.x, size.y), Mathf.Min(Mathf.Max(size.x, size.y), size.z));
            float about = Mathf.Clamp(Mathf.Sqrt(size.x * size.y + size.y * size.z + size.z * size.x) / 7f, 0.6f, 2.4f);
            int n = Mathf.RoundToInt(amount * about * (kind == Decay.Spall ? 5f : kind == Decay.Rot ? 4f : kind == Decay.Pitted ? 4.5f : 2.6f) + 0.5f);
            for (int i = 0; i < Mathf.Clamp(n, 1, 12); i++) One(kind, i);
            if (green != Overgrowth.None) Grow(green, Mathf.Clamp(Mathf.RoundToInt(amount * about * 1.7f), 1, 5));
            Support = $"{Bites} bites, each in one closed solid clear of every other, the solid still one piece and 60% or more across; {Refused} refused; {Grown} growths, all rooted";
        }

        /// <summary>How high a place is on a solid, 0 at its foot and 1 at its top.</summary>
        float High01(Vector3 p, Bounds b) { float u = (p[up] - b.min[up]) / Mathf.Max(0.01f, b.size[up]); return sign > 0 ? u : 1f - u; }

        /// <summary>One bite, tried in a few places until there is one that harms nothing.</summary>
        void One(Decay kind, int index)
        {
            for (int go = 0; go < 14; go++)
            {
                bool edge = body.Edges.Count > 0 && Roll() < (kind == Decay.Spall ? 0.75f : kind == Decay.Pitted ? 0.65f : kind == Decay.Rot ? 0.5f : 0.45f);
                Vector3 at, way, grain;
                int of;
                if (edge)
                {
                    int k = body.Length.BinarySearch(Roll() * body.Length[body.Length.Count - 1]);
                    var e = body.Edges[Mathf.Min(k < 0 ? ~k : k, body.Edges.Count - 1)];
                    float u = Roll();
                    // A corner now and then, else somewhere along the edge.
                    at = Vector3.Lerp(e.A, e.B, u < 0.16f ? 0.01f : u > 0.84f ? 0.99f : u);
                    grain = (e.B - e.A).normalized;
                    way = -(e.N + e.M).normalized;
                    of = e.Of;
                    // A sheet of plate is torn in from its edge, not across it.
                    float p = Thick(at - e.M * 0.02f, -e.N, of), q = Thick(at - e.N * 0.02f, -e.M, of);
                    if (Mathf.Min(p, q) < 0.45f || kind == Decay.RippedHull) way = p > q ? -e.N : -e.M;
                }
                else
                {
                    int i = Face(out at, out Vector3 n);
                    way = -n;
                    of = body.Of[i / 3];
                    grain = Vector3.zero;
                    for (int k = 0; k < 3; k++) { Vector3 e = body.P[i + (k + 1) % 3] - body.P[i + k]; if (e.sqrMagnitude > grain.sqrMagnitude) grain = e; }
                }
                if (!body.Closed[of]) { Refused++; continue; }
                Bounds box = body.Box[of];
                Vector3 b = box.size;
                int along = b.x > b.y ? (b.x > b.z ? 0 : 2) : b.y > b.z ? 1 : 2;
                float length = b[along], broad = Mathf.Max(b[(along + 1) % 3], b[(along + 2) % 3]), narrow = Mathf.Min(b[(along + 1) % 3], b[(along + 2) % 3]);
                bool slender = length > broad * 1.8f;
                if (kind == Decay.Rot && slender) { grain = Vector3.zero; grain[along] = 1f; }
                float thick = Thick(at + way * 0.01f, way, of);
                if (thick < 0.22f) continue;
                var bite = new Chisel.Bite { At = at, In = way, Seed = seed + index * 101 + go * 13, Of = of, A = Vector3.ProjectOnPlane(grain, way).normalized };
                if (bite.A.sqrMagnitude < 0.5f) bite.A = Vector3.Cross(way, Mathf.Abs(way.y) > 0.8f ? Vector3.right : Vector3.up).normalized;
                bite.B = Vector3.Cross(way, bite.A);
                float big = Mathf.Min(broad * 0.42f, length * 0.2f), r;
                switch (kind)
                {
                    case Decay.RippedHull:
                        r = Mathf.Clamp(big * (0.5f + 0.7f * Roll()), 0.45f, 3.2f);
                        bite.How = Chisel.Cut.Torn; bite.Long = r * 1.25f; bite.Wide = r;
                        bite.Deep = Mathf.Min(thick * 0.38f, Mathf.Min(r * (edge ? 0.7f : 0.42f), 1.5f));
                        break;
                    case Decay.Rot:
                        r = Mathf.Clamp(big * (0.35f + 0.5f * Roll()), 0.3f, 1.8f);
                        bite.How = Chisel.Cut.Rotten; bite.Long = r * 1.9f; bite.Wide = r;
                        bite.Deep = Mathf.Min(thick * 0.36f, r * 0.75f);
                        break;
                    case Decay.Pitted:
                        r = Mathf.Clamp(big * (0.35f + 0.6f * Roll()), 0.3f, 2.8f);
                        bite.How = edge || Roll() < 0.4f ? Chisel.Cut.Cleft : Chisel.Cut.Pock; bite.Long = r * 1.2f; bite.Wide = r;
                        bite.Deep = Mathf.Min(thick * 0.34f, r * (edge ? 0.6f : 0.32f));
                        break;
                    default:
                        r = Mathf.Clamp(big * (edge ? 0.4f + 0.7f * Roll() : 0.2f + 0.35f * Roll()), 0.28f, 3f);
                        bite.How = edge ? Chisel.Cut.Chip : Chisel.Cut.Pock; bite.Long = r * (edge ? 1.35f : 1f + 0.8f * Roll()); bite.Wide = r;
                        bite.Deep = Mathf.Min(thick * 0.36f, r * (edge ? 0.62f : 0.36f));
                        break;
                }
                // The foot carries the thing and is let alone; so are both ends of a long thing, where it is held or holds. A top that is
                // nothing's support may only lose its edges.
                float reach = Mathf.Max(bite.Long, bite.Wide), high = High01(at, box);
                if (high * b[up] < reach + 0.08f * b[up] && b[up] > narrow * 0.5f) { Refused++; continue; }
                if (slender)
                {
                    float end = Mathf.Min(at[along] - box.min[along], box.max[along] - at[along]);
                    if (end < reach * 0.8f + 0.08f * length) { Refused++; continue; }
                }
                else if (high > 0.97f && !edge) { Refused++; continue; }
                // Out to its sides the thing may be thinner.
                for (int k = 0; k < 8; k++)
                {
                    Vector3 off = (k % 4 < 2 ? bite.A * bite.Long : bite.B * bite.Wide) * ((k % 2 == 0 ? 1f : -1f) * (k < 4 ? 0.4f : 0.8f));
                    float there = body.Ray(at + off - way * 0.02f, way, 60f, of, true, out int hit);
                    if (hit >= 0 && there > 0.04f) bite.Deep = Mathf.Min(bite.Deep, there * 0.6f);
                }
                if (bite.Deep < 0.07f) continue;
                float round = reach + bite.Deep;
                if (!Free(at, round)) continue;
                if (body.Leant(bite)) { Refused++; continue; }
                Cut.Mark();
                bool cut = Cut.Take(bite, kind == Decay.Rot || kind == Decay.RippedHull ? 5 : bite.How == Chisel.Cut.Chip ? 4 : 3);
                if (!cut) continue;
                if (!body.Whole(Cut.All, of, out _)) { Cut.Undo(); Refused++; continue; }
                if (kind == Decay.RippedHull) Cut.Lips(Proud);
                taken.Add((at, round));
                Taken.Add(bite);
                return;
            }
        }

        /// <summary>How much of a solid there is behind a place, going in.</summary>
        float Thick(Vector3 from, Vector3 way, int of) { float d = body.Ray(from, way, 1000f, of, true, out int hit); return hit < 0 ? 0f : d; }

        int Face(out Vector3 at, out Vector3 n)
        {
            int k = body.Sum.BinarySearch(Roll() * body.Sum[body.Sum.Count - 1]);
            int i = Mathf.Min(k < 0 ? ~k : k, body.Sum.Count - 1) * 3;
            float u = Mathf.Sqrt(Roll()), v = Roll();
            at = body.P[i] * (1f - u) + body.P[i + 1] * (u * (1f - v)) + body.P[i + 2] * (u * v);
            n = Vector3.Cross(body.P[i + 1] - body.P[i], body.P[i + 2] - body.P[i]).normalized;
            return i;
        }

        bool Free(Vector3 at, float r) { foreach (var o in taken) if ((o.At - at).sqrMagnitude < (o.R + r) * (o.R + r)) return false; return true; }

        // ---------------------------------------------------------------- what is added

        void Grow(Overgrowth what, int n)
        {
            Vector3 top = Vector3.zero;
            top[up] = sign;
            for (int i = 0, go = 0; i < n && go < n * 6; go++)
            {
                int tri = Face(out Vector3 at, out Vector3 out_);
                if (!body.Closed[body.Of[tri / 3]] || !Free(at, 0.5f)) continue;      // a sheet seen from behind has nothing to root in
                Vector3 side = Vector3.Cross(out_, Mathf.Abs(Vector3.Dot(out_, top)) > 0.8f ? new Vector3(top.y, top.z, top.x) : top).normalized, rise = Vector3.Cross(side, out_).normalized;
                if (Vector3.Dot(rise, top) < 0f) { rise = -rise; side = -side; }
                float room = Mathf.Clamp(mid * 0.35f, 0.4f, 2.6f);
                bool done;
                switch (what)
                {
                    case Overgrowth.Lichen: done = Shelves(at, out_, rise, top, room, new Vector3(0.12f, 0.2f, -0.35f)); break;
                    case Overgrowth.Coral: done = Roll() < 0.6f ? Shelves(at, out_, rise, top, room, new Vector3(0.75f, 0.05f, -0.1f)) : Spikes(at, out_, side, rise, room * 0.6f, new Vector3(0.6f, 0.35f, 0.05f)); break;
                    case Overgrowth.Frost: done = Spikes(at, out_, side, rise, room * 0.7f, new Vector3(0.45f, 0.5f, 0.55f)); break;
                    case Overgrowth.Roots: done = Roots(at, out_, side, rise); break;
                    case Overgrowth.Shrapnel: done = Splinters(at, out_, side, rise, room); break;
                    default: done = Mended(at, out_, side, rise, room); break;
                }
                if (!done) continue;
                taken.Add((at, 0.6f));
                Grown++;
                i++;
            }
        }

        /// <summary>Where the surface is, near a place on it; false when it has turned away, ended or been bitten.</summary>
        bool Lies(Vector3 near, Vector3 out_, float clear, out Vector3 at, out Vector3 n)
        {
            float d = body.Ray(near + out_ * 0.8f, -out_, 1.7f, -1, false, out int hit);
            at = near + out_ * (0.8f - d);
            n = hit < 0 ? out_ : Vector3.Cross(body.P[hit + 1] - body.P[hit], body.P[hit + 2] - body.P[hit]).normalized;
            return hit >= 0 && body.Closed[body.Of[hit / 3]] && Vector3.Dot(n, out_) > 0.45f && Free(at, clear);
        }

        bool Shelves(Vector3 at, Vector3 out_, Vector3 rise, Vector3 top, float room, Vector3 tone)
        {
            if (Mathf.Abs(Vector3.Dot(out_, top)) > 0.75f) return false;
            int n = 2 + (int)(Roll() * 3f), made = 0;
            Vector3 side = Vector3.Cross(rise, out_);
            float wide = Mathf.Min(room * (0.3f + 0.25f * Roll()), 0.8f);
            for (int i = 0; i < n; i++)
            {
                float w = Mathf.Max(0.25f, wide * (1f - 0.18f * i));
                // Its whole width has to lie against the face.
                if (!Lies(at + rise * (i * wide * 0.62f) + side * ((Roll() - 0.5f) * wide * 0.9f), out_, w, out Vector3 p, out Vector3 m)
                    || !Lies(p + side * w, m, 0f, out Vector3 l, out _) || !Lies(p - side * w, m, 0f, out Vector3 r, out _) || Mathf.Abs(Vector3.Dot(l - p, m)) + Mathf.Abs(Vector3.Dot(r - p, m)) > 0.05f) continue;
                Cut.Shelf(p, m, rise, w, Mathf.Min(Proud, w * 0.9f), seed + i * 5 + dice, tone * (0.8f + 0.4f * Roll()));
                made++;
            }
            return made > 0;
        }

        bool Spikes(Vector3 at, Vector3 out_, Vector3 side, Vector3 rise, float room, Vector3 tone)
        {
            int n = 5 + (int)(Roll() * 4f), made = 0;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, r = Mathf.Min(0.7f, room * 0.42f) * Mathf.Sqrt(i / (float)n), high = Mathf.Min(Proud, room * (0.5f + 0.7f * Roll()));
                if (!Lies(at + side * (Mathf.Cos(a) * r) + rise * (Mathf.Sin(a) * r), out_, 0.15f, out Vector3 p, out Vector3 m)) continue;
                Vector3 lean = Vector3.ProjectOnPlane(side * Mathf.Cos(a) + rise * Mathf.Sin(a), m) * (high * 0.45f);
                Cut.Spike(p - m * 0.08f, p + m * high + lean, 0.08f + high * 0.24f, tone * (0.6f + 0.5f * Roll()));
                made++;
            }
            return made > 0;
        }

        readonly List<Vector3> on = new List<Vector3>(), stands = new List<Vector3>();
        bool Roots(Vector3 at, Vector3 out_, Vector3 side, Vector3 rise)
        {
            int strands = 2 + (int)(Roll() * 2f), made = 0;
            float step = Mathf.Clamp(large * 0.05f, 0.3f, 0.9f);
            for (int s = 0; s < strands; s++)
            {
                on.Clear(); stands.Clear();
                Vector3 p = at, n = out_, way = (-rise + side * ((Roll() - 0.5f) * 1.6f)).normalized;
                if (s % 2 == 1) way = (rise * 0.7f + side * (Roll() - 0.5f) * 2f).normalized;
                for (int i = 0; i < 7; i++)
                {
                    Vector3 was = n;
                    if (!Lies(p, n, 0.12f, out p, out n) || (i > 0 && Vector3.Dot(was, n) < 0.85f)) break;       // it doesn't leap round corners
                    on.Add(p); stands.Add(n);
                    way = Vector3.ProjectOnPlane(way + side * ((Roll() - 0.5f) * 0.9f), n).normalized;
                    p += way * step;
                }
                if (on.Count < 3) continue;
                Cut.Root(on, stands, Mathf.Min(0.16f, 0.07f + step * 0.1f), new Vector3(-0.32f, -0.3f, -0.55f));
                made++;
            }
            return made > 0;
        }

        /// <summary>Pieces of something else's plate, driven in and left standing.</summary>
        bool Splinters(Vector3 at, Vector3 out_, Vector3 side, Vector3 rise, float room)
        {
            int n = 1 + (int)(Roll() * 3f), made = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 where = i == 0 ? at : at + side * ((Roll() - 0.5f) * room) + rise * ((Roll() - 0.5f) * room);
                if (!Lies(where, out_, 0.2f, out Vector3 p, out Vector3 m)) continue;
                float a = Roll() * Tunnel.TwoPi, len = Mathf.Min(0.9f, room * (0.5f + 0.5f * Roll()) + 0.1f), high = Mathf.Min(Proud, len * 0.7f);
                Vector3 lie = Vector3.ProjectOnPlane(side * Mathf.Cos(a) + rise * Mathf.Sin(a), m).normalized, over = Vector3.Cross(m, lie).normalized;
                Vector3 foot = p - m * 0.12f, tip = p + m * high + lie * Mathf.Sqrt(Mathf.Max(0.02f, len * len - high * high)), w = over * (len * (0.2f + 0.14f * Roll())), thick = Vector3.Cross(tip - foot, over).normalized * 0.04f, b = Vector3.Lerp(foot, tip, 0.45f);
                float tone = -0.55f + 0.5f * Roll();
                Cut.Bar(foot, b, w * 0.8f, thick, new Vector3(tone, tone - 0.05f, tone - 0.08f));
                Cut.Spike(b - (tip - foot) * 0.05f, tip, w.magnitude * 0.8f, new Vector3(tone, tone - 0.05f, tone - 0.08f));
                made++;
            }
            return made > 0;
        }

        /// <summary>Somebody has been here with iron: a plate or a strap let into the face, and the bolts that hold it.</summary>
        bool Mended(Vector3 at, Vector3 out_, Vector3 side, Vector3 rise, float room)
        {
            float w = room * (0.45f + 0.35f * Roll()), h = Roll() < 0.5f ? w * 0.7f : Mathf.Max(0.14f, w * 0.2f), high = Mathf.Min(Proud * 0.5f, 0.05f + 0.05f * w);
            for (int i = 0; i < 4; i++)
                // It has to lie flat all over.
                if (!Lies(at + side * (i % 2 == 0 ? w : -w) + rise * (i < 2 ? h : -h), out_, 0.1f, out Vector3 p, out Vector3 m) || Vector3.Dot(m, out_) < 0.995f || Mathf.Abs(Vector3.Dot(p - at, out_)) > 0.03f) return false;
            if (!Free(at, Mathf.Sqrt(w * w + h * h))) return false;
            float tone = -0.35f + 0.3f * Roll(), bolt = Mathf.Clamp(h * 0.14f, 0.04f, 0.12f);
            Cut.Bar(at - out_ * 0.05f, at + out_ * high, side * w, rise * h, new Vector3(tone + 0.08f, tone, tone - 0.06f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = at + side * (w * (i % 2 == 0 ? 0.82f : -0.82f)) + rise * (h * (i < 2 ? 0.7f : -0.7f)) + out_ * high;
                Cut.Spike(c - out_ * 0.02f, c + out_ * bolt, bolt, new Vector3(-0.5f, -0.52f, -0.55f));
            }
            return true;
        }
    }
}
