using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Takes bites out of a body, or roots small things on it (RSG-T299). It works on a copy: loose triangles in the size the thing has
    /// in the world. A bite never removes anything: it presses one closed solid's surface in to a new floor. Its triangles are cut into
    /// cells there, then along its rim, and where the rim drops away the break is walled, so the solid stays closed and in one piece and
    /// every broken edge shows how thick it is. Every choice hangs on where a point is and nothing else, so two faces that share an
    /// edge still share it afterwards.
    /// </summary>
    internal sealed class Chisel
    {
        /// <summary>A corner of a triangle. N is its normal in the mesh's own space, or zero for the face's own. Worn is what it does to the colour: 0 nothing, -1 black. Of is the solid it belongs to, -1 for what was added. Skin is which of the thing's materials it wears.</summary>
        internal struct Corner { public Vector3 P, N, Worn; public int Of; public byte Skin; }

        internal enum Cut { Chip, Pock, Torn, Rotten, Cleft, Crack }

        internal sealed class Bite
        {
            public Cut How;
            public Vector3 At, In, A, B;        // where, which way in, and across (A along the grain)
            public float Long, Wide, Deep;      // how far across along A and along B, and the most it goes in
            public int Seed, Of;
        }

        const int Most = 160;       // triangles in reach of one bite: past this it is left alone
        internal readonly List<Corner> All = new List<Corner>();
        readonly List<Corner> work = new List<Corner>(), next = new List<Corner>(), kept = new List<Corner>();
        readonly List<Vector3> rim = new List<Vector3>();
        Bite b;

        /// <summary>Remember how things are, and go back to it.</summary>
        internal void Mark() { kept.Clear(); kept.AddRange(All); }
        internal void Undo() { All.Clear(); All.AddRange(kept); }

        // ---------------------------------------------------------------- chance and noise

        internal static float Hash(int a, int c)
        {
            uint h = unchecked((uint)(a * 374761393 + c * 668265263) ^ 0x9E3779B9u);
            h = unchecked((h ^ (h >> 15)) * 2246822519u);
            h = unchecked((h ^ (h >> 13)) * 3266489917u);
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
        }

        /// <summary>0 to 1, straight from one tooth to the next, going round n of them.</summary>
        static float Teeth(float turn, int n, int seed)
        {
            float x = Mathf.Repeat(turn, 1f) * n;
            int i = Mathf.Min((int)x, n - 1);
            return Mathf.Lerp(Hash(i, seed), Hash((i + 1) % n, seed), x - i);
        }
        static float Row(float x, int seed) { int i = Mathf.FloorToInt(x); return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), x - i); }
        internal static float Rough(float x, float y, int seed)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = x - i, v = y - j;
            return Mathf.Lerp(Mathf.Lerp(Hash(i + j * 57, seed), Hash(i + 1 + j * 57, seed), u), Mathf.Lerp(Hash(i + (j + 1) * 57, seed), Hash(i + 1 + (j + 1) * 57, seed), u), v);
        }

        // ---------------------------------------------------------------- the shape of a bite

        void Across(Vector3 p, out float x, out float y, out float h)
        {
            Vector3 q = p - b.At;
            x = Vector3.Dot(q, b.A) / b.Long; y = Vector3.Dot(q, b.B) / b.Wide; h = Vector3.Dot(q, b.In);
        }

        /// <summary>How deep the floor lies at this place, never past Deep, and how far inside the outline it is (in units of the bite, below 0 outside).</summary>
        float Floor(float x, float y, out float inside)
        {
            float s = Mathf.Sqrt(x * x + y * y), turn = Mathf.Atan2(y, x) / Tunnel.TwoPi + 0.5f;
            switch (b.How)
            {
                case Cut.Chip:      // a scallop with a few flat faces to it
                    inside = 1f - s - 0.4f * Teeth(turn, 7, b.Seed);
                    return b.Deep * Mathf.Max(0f, 1f - s * s) * (0.62f + 0.38f * Rough(x * 2.2f + 9f, y * 2.2f + 9f, b.Seed + 1));
                case Cut.Pock:
                    inside = 1f - s - 0.42f * Teeth(turn, 6, b.Seed);
                    return b.Deep * Mathf.Max(0f, 1f - s * s) * (0.6f + 0.4f * Rough(x * 2f + 7f, y * 2f + 7f, b.Seed + 5));
                case Cut.Cleft:     // ice and crystal part along a plane: a slanting flat face with a step at its end
                    inside = 1f - s - 0.3f * Teeth(turn, 5, b.Seed);
                    return b.Deep * Mathf.Clamp01(0.55f + 0.45f * x);
                case Cut.Torn:      // straight down into the plate, points and notches all round
                    inside = 1f - s - 0.46f * Teeth(turn, 13, b.Seed);
                    return b.Deep * (0.78f + 0.22f * Rough(x * 2f + 5f, y * 2f + 5f, b.Seed + 2));
                case Cut.Crack:     // it wanders, and closes to nothing at both ends
                    inside = 0.42f * (1f - x * x) - Mathf.Abs(y - 1.1f * (Row(x * 3.5f + 50f, b.Seed) - 0.5f));
                    return b.Deep;
                default:            // rotten: eaten along the grain, the harder fibres left standing and ragged at the ends
                    float fibre = Row(y * 5.5f + 40f, b.Seed), end = 0.55f + 0.45f * Row(y * 6.5f + 80f, b.Seed + 3);
                    inside = Mathf.Min(1f - Mathf.Abs(y) - 0.15f * Row(x * 3f + 30f, b.Seed + 4), end - Mathf.Abs(x));
                    return b.Deep * (0.35f + 0.65f * fibre) * Mathf.Clamp01(0.45f + 1.4f * (1f - Mathf.Abs(y)));
            }
        }

        /// <summary>Above 0 where the surface is to be pressed in.</summary>
        float Inside(Vector3 p)
        {
            Across(p, out float x, out float y, out float h);
            float d = Floor(x, y, out float inside), size = Mathf.Min(b.Long, b.Wide);
            return Mathf.Min(Mathf.Min(inside * size, d - h), h + 0.06f * size + 0.02f);
        }

        Vector3 Pressed(Vector3 p)
        {
            Across(p, out float x, out float y, out float h);
            float d = Floor(x, y, out _);
            return d > h ? p + b.In * (d - h) : p;
        }

        // ---------------------------------------------------------------- biting

        static bool Before(Vector3 p, Vector3 q) => p.x != q.x ? p.x < q.x : p.y != q.y ? p.y < q.y : p.z < q.z;
        static bool Same(Vector3 p, Vector3 q) => p.x == q.x && p.y == q.y && p.z == q.z;

        static Corner Mix(in Corner p, in Corner q, float t, Vector3 at) => new Corner { P = at, N = p.N == Vector3.zero || q.N == Vector3.zero ? Vector3.zero : Vector3.Lerp(p.N, q.N, t), Worn = Vector3.Lerp(p.Worn, q.Worn, t), Of = p.Of, Skin = p.Skin };

        /// <summary>Only a triangle with two corners in one place is nothing: a sliver stays, or its neighbours would no longer meet.</summary>
        static void Add(List<Corner> to, in Corner p, in Corner q, in Corner r)
        {
            if (Same(p.P, q.P) || Same(q.P, r.P) || Same(r.P, p.P)) return;
            to.Add(p); to.Add(q); to.Add(r);
        }

        // The room a bite works in, across it: a little more where the face round it is singed.
        float Room => b.How == Cut.Torn || b.How == Cut.Rotten ? 1.3f : 1.01f;
        float Coord(Vector3 p, int axis) { Across(p, out float x, out float y, out float h); return axis == 0 ? x : axis == 1 ? y : h / b.Deep; }

        /// <summary>Does a triangle come into the bite's room?</summary>
        bool Near(int i)
        {
            if (All[i].Of != b.Of) return false;
            for (int axis = 0; axis < 3; axis++)
            {
                float p = Coord(All[i].P, axis), q = Coord(All[i + 1].P, axis), r = Coord(All[i + 2].P, axis);
                if (Mathf.Min(p, Mathf.Min(q, r)) >= (axis == 2 ? Under : Room) || Mathf.Max(p, Mathf.Max(q, r)) <= (axis == 2 ? -Over : -Room)) return false;
            }
            return true;
        }
        const float Under = 1.02f;      // the floor is nowhere deeper than Deep
        float Over => (0.07f * Mathf.Min(b.Long, b.Wide) + 0.03f) / b.Deep;

        /// <summary>Take a bite out of its solid, cut across into this many cells each way. False, and nothing changed, when there is too much there to cut.</summary>
        internal bool Take(Bite bite, int cells)
        {
            b = bite;
            int near = 0;
            for (int i = 0; i < All.Count; i += 3) if (Near(i)) near++;
            if (near == 0 || near > Most) return false;
            work.Clear();
            int keep = 0;
            for (int i = 0; i < All.Count; i += 3)
            {
                if (Near(i)) { work.Add(All[i]); work.Add(All[i + 1]); work.Add(All[i + 2]); continue; }
                if (keep != i) { All[keep] = All[i]; All[keep + 1] = All[i + 1]; All[keep + 2] = All[i + 2]; }
                keep += 3;
            }
            All.RemoveRange(keep, All.Count - keep);
            rim.Clear();
            cuts.Clear();
            for (int i = 0; i < work.Count; i += 3) Dice(work[i], work[i + 1], work[i + 2], cells);
            Join(keep);
            return true;
        }

        readonly Dictionary<(Vector3, Vector3), List<Corner>> cuts = new Dictionary<(Vector3, Vector3), List<Corner>>();
        static (Vector3, Vector3) Name(Vector3 p, Vector3 q) => Before(p, q) ? (p, q) : (q, p);

        /// <summary>
        /// The faces next to the ones that were cut take the new corners on the edge they share. Left out, the edge would be straight on
        /// one side and in pieces on the other, and the next bite to bend it would open a gap there.
        /// </summary>
        void Join(int upTo)
        {
            next.Clear();
            int to = 0;
            for (int i = 0; i < upTo; i += 3)
            {
                Corner a = All[i], c = All[i + 1], d = All[i + 2];
                bool any = a.Of == b.Of && (cuts.ContainsKey(Name(a.P, c.P)) || cuts.ContainsKey(Name(c.P, d.P)) || cuts.ContainsKey(Name(d.P, a.P)));
                if (!any) { All[to] = a; All[to + 1] = c; All[to + 2] = d; to += 3; continue; }
                var full = Blank();
                Side(a, c); Side(c, d); Side(d, a);
                var mid = new Corner { N = a.N, Of = a.Of, Skin = a.Skin, P = (a.P + c.P + d.P) / 3f, Worn = (a.Worn + c.Worn + d.Worn) / 3f };
                for (int k = 0; k < full.Count; k++) Add(next, mid, full[k], full[(k + 1) % full.Count]);
                spare.Add(full);
                void Side(in Corner p, in Corner q)
                {
                    full.Add(p);
                    if (!cuts.TryGetValue(Name(p.P, q.P), out var on)) return;
                    bool turned = Before(q.P, p.P);
                    for (int k = 0; k < on.Count; k++) { Corner m = on[turned ? on.Count - 1 - k : k]; m.N = p.N; m.Skin = p.Skin; m.Worn = Vector3.zero; full.Add(m); }
                }
            }
            All.RemoveRange(to, upTo - to);
            All.AddRange(next);
        }

        /// <summary>Note the corners that a cut has made along an edge, in order from its lower end.</summary>
        void Note(Vector3 p, Vector3 q)
        {
            var name = Name(p, q);
            if (cuts.ContainsKey(name)) return;
            Vector3 e = name.Item2 - name.Item1;
            float len = e.sqrMagnitude;
            List<Corner> on = null;
            foreach (var s in bits) foreach (Corner k in s) On(k);
            foreach (var s in off) foreach (Corner k in s) On(k);
            if (on != null) cuts[name] = on;
            void On(in Corner k)
            {
                Vector3 f = k.P - name.Item1;
                float t = Vector3.Dot(f, e) / Mathf.Max(1e-12f, len);
                if (Same(k.P, p) || Same(k.P, q) || t <= 0f || t >= 1f || (f - e * t).sqrMagnitude > 1e-9f * Mathf.Max(1f, len)) return;
                on ??= new List<Corner>();
                int at = 0;
                for (; at < on.Count; at++)
                {
                    float u = Vector3.Dot(on[at].P - name.Item1, e) / len;
                    if (Mathf.Abs(u - t) * Mathf.Sqrt(len) < 1e-5f) return;
                    if (u > t) break;
                }
                on.Insert(at, k);
            }
        }

        readonly List<List<Corner>> spare = new List<List<Corner>>(), off = new List<List<Corner>>(), strips = new List<List<Corner>>(), bits = new List<List<Corner>>();
        List<Corner> Blank() { if (spare.Count == 0) return new List<Corner>(12); var l = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); l.Clear(); return l; }

        /// <summary>Cut a flat piece along a plane of the bite's own axes. What is below comes back; what is above stays in the piece.</summary>
        List<Corner> Slice(List<Corner> piece, int axis, float at)
        {
            var low = Blank();
            var high = Blank();
            for (int i = 0; i < piece.Count; i++)
            {
                Corner p = piece[i], q = piece[(i + 1) % piece.Count];
                float u = Coord(p.P, axis) - at, v = Coord(q.P, axis) - at;
                if (Mathf.Abs(u) < 1e-5f) u = 0f;
                if (Mathf.Abs(v) < 1e-5f) v = 0f;
                if (u <= 0f) low.Add(p);
                if (u >= 0f) high.Add(p);
                if (u * v >= 0f) continue;
                // From the same end whichever way the edge is met.
                bool turned = Before(q.P, p.P);
                float t = turned ? v / (v - u) : u / (u - v);
                Corner m = turned ? Mix(q, p, t, q.P + (p.P - q.P) * t) : Mix(p, q, t, p.P + (q.P - p.P) * t);
                low.Add(m); high.Add(m);
            }
            if (low.Count < 3 || Thin(low, axis, at)) low.Clear();
            if (high.Count < 3 || Thin(high, axis, at)) high.Clear();
            piece.Clear();
            piece.AddRange(high);
            spare.Add(high);
            return low;
        }
        /// <summary>Nothing of it but an edge lying in the plane.</summary>
        bool Thin(List<Corner> piece, int axis, float at) { foreach (Corner c in piece) if (Mathf.Abs(Coord(c.P, axis) - at) > 2e-5f) return false; return true; }
        bool Flat(List<Corner> piece, int axis) { float lo = float.MaxValue, hi = float.MinValue; foreach (Corner c in piece) { float x = Coord(c.P, axis); lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x); } return hi - lo < 1e-4f; }

        void Dice(in Corner p, in Corner q, in Corner r, int cells)
        {
            var mid = Blank();
            mid.Add(p); mid.Add(q); mid.Add(r);
            off.Clear(); strips.Clear(); bits.Clear();
            for (int axis = 0; axis < 3; axis++)
            {
                if (mid.Count == 0 || Flat(mid, axis)) continue;
                off.Add(Slice(mid, axis, axis == 2 ? -Over : -Room));
                if (mid.Count == 0) continue;
                var low = Slice(mid, axis, axis == 2 ? Under : Room);
                off.Add(Blank());
                off[off.Count - 1].AddRange(mid);
                mid.Clear();
                mid.AddRange(low);
                spare.Add(low);
            }
            Lines(mid, 0, strips);
            foreach (var s in strips) Lines(s, 1, bits);
            Note(p.P, q.P); Note(q.P, r.P); Note(r.P, p.P);
            // What lies outside the room gets the corners made along its border, so that they meet.
            foreach (var o in off)
            {
                if (o.Count < 3) continue;
                var full = Blank();
                bool more = false;
                for (int i = 0; i < o.Count; i++)
                {
                    Corner c = o[i], d = o[(i + 1) % o.Count];
                    full.Add(c);
                    int from = full.Count;
                    foreach (var s in bits) foreach (Corner k in s) Meet(k);
                    foreach (var s in off) if (s != o) foreach (Corner k in s) Meet(k);
                    more |= full.Count > from;
                    void Meet(in Corner k)
                    {
                        Vector3 e = d.P - c.P, f = k.P - c.P;
                        float len = e.sqrMagnitude, t = Vector3.Dot(f, e) / Mathf.Max(1e-12f, len);
                        if (Same(k.P, c.P) || Same(k.P, d.P) || t <= 0f || t >= 1f || (f - e * t).sqrMagnitude > 1e-8f * Mathf.Max(1f, len)) return;
                        int at = from;
                        for (; at < full.Count; at++)
                        {
                            float u = Vector3.Dot(full[at].P - c.P, e) / len;
                            if (Mathf.Abs(u - t) * Mathf.Sqrt(len) < 1e-5f) return;
                            if (u > t) break;
                        }
                        full.Insert(at, k);
                    }
                }
                if (!more) for (int i = 1; i + 1 < full.Count; i++) Press(full[0], full[i], full[i + 1]);
                else
                {
                    var c = new Corner { N = full[0].N, Of = full[0].Of, Skin = full[0].Skin };
                    foreach (Corner k in full) { c.P += k.P / full.Count; c.Worn += k.Worn / full.Count; }
                    for (int i = 0; i < full.Count; i++) Press(c, full[i], full[(i + 1) % full.Count]);
                }
                spare.Add(full);
            }
            foreach (var s in bits) for (int i = 1; i + 1 < s.Count; i++) Press(s[0], s[i], s[i + 1]);
            foreach (var s in off) spare.Add(s);
            foreach (var s in strips) spare.Add(s);
            foreach (var s in bits) spare.Add(s);
            spare.Add(mid);

            void Lines(List<Corner> piece, int axis, List<List<Corner>> into)
            {
                if (piece.Count < 3) return;
                var left = Blank();
                left.AddRange(piece);
                if (!Flat(left, axis))
                    for (int i = 1; i < cells && left.Count > 2; i++)
                    {
                        var low = Slice(left, axis, Room * (2f * i / cells - 1f));
                        if (low.Count > 2) into.Add(low); else spare.Add(low);
                    }
                if (left.Count > 2) into.Add(left); else spare.Add(left);
            }
        }

        Corner Edge(in Corner p, in Corner q)
        {
            bool turned = Before(q.P, p.P);
            Vector3 lo = turned ? q.P : p.P, hi = turned ? p.P : q.P;
            bool first = Inside(lo) > 0f;
            float a = 0f, c = 1f;
            for (int i = 0; i < 9; i++) { float m = (a + c) * 0.5f; if (Inside(Vector3.Lerp(lo, hi, m)) > 0f == first) a = m; else c = m; }
            float t = (a + c) * 0.5f;
            return Mix(p, q, turned ? 1f - t : t, Vector3.Lerp(lo, hi, t));
        }

        void Press(in Corner p, in Corner q, in Corner r)
        {
            bool i = Inside(p.P) > 0f, j = Inside(q.P) > 0f, k = Inside(r.P) > 0f;
            int n = (i ? 1 : 0) + (j ? 1 : 0) + (k ? 1 : 0);
            if (n == 0) { Outer(p, q, r); return; }
            if (n == 3) { Inner(p, q, r); return; }
            // One corner stands alone on its side of the rim.
            bool lone = n == 1;
            if (i == lone) Rim(p, q, r, lone); else if (j == lone) Rim(q, r, p, lone); else Rim(r, p, q, lone);
        }

        void Rim(in Corner a, in Corner c, in Corner d, bool within)
        {
            Corner m = Edge(a, c), n = Edge(a, d);
            if (within) { Inner(a, m, n); Outer(m, c, d); Outer(m, d, n); }
            else { Outer(a, m, n); Inner(m, c, d); Inner(m, d, n); }
            // The wall between the face as it was and the floor. Within the hole the edge ran m to n, or n to m: the wall runs it the other way.
            Vector3 u = Pressed(m.P), v = Pressed(n.P), tone = Tone(0.45f);
            Corner C(Vector3 at) => new Corner { P = at, Worn = tone, Of = b.Of };
            Corner m0 = C(m.P), n0 = C(n.P), m1 = C(u), n1 = C(v);
            if (within) { Add(All, n0, m1, m0); Add(All, n0, n1, m1); }
            else { Add(All, m0, n1, n0); Add(All, m0, m1, n1); }
            if ((u - m.P).sqrMagnitude > 1e-4f || (v - n.P).sqrMagnitude > 1e-4f) { rim.Add(m.P); rim.Add(n.P); }
        }

        void Inner(in Corner p, in Corner q, in Corner r)
        {
            Corner C(in Corner c)
            {
                Across(c.P, out float x, out float y, out float h);
                float d = Floor(x, y, out _);
                return new Corner { P = Pressed(c.P), Worn = Tone(Mathf.Clamp01((d - h) / Mathf.Max(0.01f, b.Deep))), Of = c.Of, Skin = c.Skin };
            }
            Add(All, C(p), C(q), C(r));
        }

        void Outer(Corner p, Corner q, Corner r)
        {
            Singe(ref p); Singe(ref q); Singe(ref r);
            Add(All, p, q, r);
        }

        /// <summary>What the fire or the damp did to the face round the hole.</summary>
        void Singe(ref Corner c)
        {
            if (b.How != Cut.Torn && b.How != Cut.Rotten) return;
            Across(c.P, out float x, out float y, out float h);
            // Gone by the border of the room the bite works in, or it would run on across the large faces beyond.
            float s = Mathf.Clamp01((1.27f - Mathf.Sqrt(x * x + y * y)) / 0.6f) * Mathf.Clamp01(3f * (1f - h / b.Deep)) * Mathf.Clamp01(3f * (1f + h / (b.Deep * Over)));
            if (s <= 0f) return;
            c.Worn = Vector3.Max(c.Worn - (b.How == Cut.Torn ? new Vector3(0.72f, 0.75f, 0.78f) : new Vector3(0.35f, 0.42f, 0.5f)) * s, Vector3.one * -0.9f);
        }

        /// <summary>The colour of a break, from its rim (0) to its floor (1): burnt metal, brown rot, fresh stone paler than its old skin, frosted ice.</summary>
        Vector3 Tone(float deep)
        {
            switch (b.How)
            {
                case Cut.Torn: return Vector3.Lerp(new Vector3(-0.5f, -0.62f, -0.7f), new Vector3(-0.84f, -0.86f, -0.86f), deep);
                case Cut.Rotten: return Vector3.Lerp(new Vector3(-0.1f, -0.3f, -0.5f), new Vector3(-0.62f, -0.74f, -0.82f), deep);
                case Cut.Cleft: return Vector3.Lerp(new Vector3(0.5f, 0.45f, 0.4f), new Vector3(0.12f, 0.16f, 0.2f), deep);
                case Cut.Crack: return Vector3.Lerp(new Vector3(-0.35f, -0.38f, -0.4f), new Vector3(-0.8f, -0.82f, -0.84f), deep);
                case Cut.Pock: return Vector3.Lerp(new Vector3(0.05f, 0.05f, 0.05f), new Vector3(-0.4f, -0.4f, -0.4f), deep);
                default: return Vector3.Lerp(new Vector3(0.34f, 0.32f, 0.28f), new Vector3(-0.08f, -0.1f, -0.12f), deep);
            }
        }

        /// <summary>The plate round the last bite bent out into lips, each still on the rim it was torn from, standing out no more than proud.</summary>
        internal void Lips(float proud)
        {
            Vector3 hot = new Vector3(-0.45f, -0.55f, -0.6f);
            float size = Mathf.Min(b.Long, b.Wide);
            int made = 0;
            for (int i = 0; i + 1 < rim.Count && made < 9; i += 2)
            {
                Vector3 p = rim[i], q = rim[i + 1], m = (p + q) * 0.5f, away = Vector3.ProjectOnPlane(m - b.At, b.In);
                Across(m, out _, out _, out float h);
                if ((q - p).magnitude < size * 0.12f || h > b.Deep * 0.25f || h < -0.02f || Hash(i, b.Seed + 7) < 0.3f) continue;
                float up = Mathf.Min(proud, size * (0.12f + 0.3f * Hash(i, b.Seed + 8)));
                Vector3 tip = m + away.normalized * (size * (0.12f + 0.2f * Hash(i, b.Seed + 9))) - b.In * up, thick = b.In * (0.05f * size + 0.02f), mid = (p + q + tip) / 3f + thick * 0.3f;
                One(p, q, tip, mid, hot); One(p + thick, q + thick, tip, mid, hot); One(p, p + thick, tip, mid, hot); One(q, q + thick, tip, mid, hot);
                made++;
            }
        }

        void One(Vector3 p, Vector3 q, Vector3 r, Vector3 inside, Vector3 tone)
        {
            if (Vector3.Dot(Vector3.Cross(q - p, r - p), p + q + r - inside * 3f) < 0f) (q, r) = (r, q);
            Add(All, new Corner { P = p, Worn = tone, Of = -1 }, new Corner { P = q, Worn = tone, Of = -1 }, new Corner { P = r, Worn = tone, Of = -1 });
        }

        // ---------------------------------------------------------------- adding: each has its foot sunk in the face it stands on

        /// <summary>A bar whose near end is sunk in what holds it; x and y are its half thicknesses.</summary>
        internal void Bar(Vector3 from, Vector3 to, Vector3 x, Vector3 y, Vector3 tone)
        {
            Vector3 mid = (from + to) * 0.5f;
            void Side(Vector3 a, Vector3 c, Vector3 d, Vector3 e) { One(a, c, d, mid, tone); One(a, d, e, mid, tone); }
            Side(from - x - y, from + x - y, to + x - y, to - x - y); Side(from - x + y, from + x + y, to + x + y, to - x + y);
            Side(from - x - y, from - x + y, to - x + y, to - x - y); Side(from + x - y, from + x + y, to + x + y, to + x - y);
            Side(to - x - y, to + x - y, to + x + y, to - x + y);
        }

        /// <summary>A block from its eight corners, the lower four first.</summary>
        internal void Block(Vector3[] p, Vector3 tone)
        {
            Vector3 mid = Vector3.zero;
            foreach (Vector3 k in p) mid += k / 8f;
            void Side(int a, int c, int d, int e) { One(p[a], p[c], p[d], mid, tone); One(p[a], p[d], p[e], mid, tone); }
            Side(0, 1, 3, 2); Side(4, 5, 7, 6); Side(0, 1, 5, 4); Side(2, 3, 7, 6); Side(0, 2, 6, 4); Side(1, 3, 7, 5);
        }

        /// <summary>A shelf of lichen, coral or bracket fungus: half a disc standing out from a face, thick at the root.</summary>
        internal void Shelf(Vector3 at, Vector3 n, Vector3 up, float wide, float proud, int seed, Vector3 tone)
        {
            const int Sides = 5;
            Vector3 side = Vector3.Cross(up, n).normalized, foot = at - up * (wide * 0.4f) - n * 0.05f, top = at + up * (wide * 0.12f) - n * 0.05f, mid = at + n * proud * 0.3f - up * wide * 0.1f;
            Vector3 Rim(int i) { float a = Mathf.PI * i / Sides, r = 0.8f + 0.2f * Hash(i, seed); return at + side * (Mathf.Cos(a) * wide * r) + n * (Mathf.Sin(a) * proud * r - (i == 0 || i == Sides ? 0.05f : 0f)) + up * (0.12f * wide * (Hash(i, seed + 1) - 0.5f)); }
            for (int i = 0; i < Sides; i++) { One(top, Rim(i), Rim(i + 1), mid, tone * 0.7f); One(foot, Rim(i), Rim(i + 1), mid, Vector3.Max(tone - Vector3.one * 0.3f, Vector3.one * -0.9f)); }
        }

        /// <summary>A splinter standing in a face: crystal, frost, a thorn of ice.</summary>
        internal void Spike(Vector3 foot, Vector3 tip, float thick, Vector3 tone)
        {
            Vector3 d = tip - foot, x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.8f * d.magnitude ? Vector3.right : Vector3.up).normalized * thick, y = Vector3.Cross(d, x).normalized * thick, mid = foot + d * 0.3f;
            Vector3 P(int i) => foot + x * Mathf.Cos(i * 2.0944f) + y * Mathf.Sin(i * 2.0944f);
            for (int i = 0; i < 3; i++) One(P(i), P(i + 1), tip, mid, tone);
        }

        /// <summary>A root, vine or creeper through points already lying on the surface, running out to nothing.</summary>
        internal void Root(List<Vector3> on, List<Vector3> stands, float thick, Vector3 tone)
        {
            Vector3 P(int at, int k)
            {
                float r = thick * (1f - at / (on.Count - 0.9f)), a = k * 2.0944f + 1.571f;
                Vector3 way = at == on.Count - 1 ? on[at] - on[at - 1] : on[at + 1] - on[at], s = Vector3.Cross(stands[at], way).normalized;
                return on[at] + s * (Mathf.Cos(a) * r) + stands[at] * (Mathf.Sin(a) * r);
            }
            for (int i = 0; i + 1 < on.Count; i++)
            {
                Vector3 mid = (on[i] + on[i + 1]) * 0.5f;
                for (int k = 0; k < 3; k++) { One(P(i, k), P(i, (k + 1) % 3), P(i + 1, k), mid, tone); One(P(i, (k + 1) % 3), P(i + 1, (k + 1) % 3), P(i + 1, k), mid, tone); }
            }
        }

        // ---------------------------------------------------------------- breaking clean through (what falls in GivingWay, RSG-T301)

        /// <summary>
        /// Everything past a ragged break is pressed back onto it, so what is left is closed. way points to the side that goes; at is where
        /// the break is, thick how wide the thing is there. Asked twice with way turned round, the two halves fit each other.
        /// </summary>
        internal void Snap(Vector3 at, Vector3 way, float thick, int seed, bool other = false)
        {
            Vector3 a = Vector3.Cross(way, Mathf.Abs(way.y) > 0.8f ? Vector3.right : Vector3.up).normalized, c = Vector3.Cross(way, a);
            float sign = other ? -1f : 1f;
            float Over(Vector3 p)
            {
                Vector3 q = p - at;
                float x = Vector3.Dot(q, a) / thick * 3.1f, y = Vector3.Dot(q, c) / thick * 3.1f;
                return sign * (Vector3.Dot(q, way) - thick * 0.55f * (Rough(x + 20f, y + 20f, seed) - 0.5f));
            }
            Vector3 back = way * sign;
            work.Clear();
            work.AddRange(All);
            float fine = thick * 0.4f;
            bool Here(float u, float v) => Mathf.Min(u, v) < thick * 0.4f && Mathf.Max(u, v) > -thick * 0.4f;
            bool Wide(Vector3 p, Vector3 q) => Vector3.ProjectOnPlane(q - p, way).sqrMagnitude > fine * fine;
            Corner Half(in Corner p, in Corner q) => Mix(p, q, 0.5f, (p.P + q.P) * 0.5f);
            for (int round = 0; round < 6 && work.Count < 9000; round++)
            {
                next.Clear();
                bool any = false;
                for (int i = 0; i < work.Count; i += 3)
                {
                    Corner p = work[i], q = work[i + 1], r = work[i + 2];
                    float u = Over(p.P), v = Over(q.P), w = Over(r.P);
                    // Only edges that reach the break and lie across the way; the answer hangs on the edge alone, so both its faces give it.
                    bool pq = Here(u, v) && Wide(p.P, q.P), qr = Here(v, w) && Wide(q.P, r.P), rp = Here(w, u) && Wide(r.P, p.P);
                    if (!pq && !qr && !rp) { next.Add(p); next.Add(q); next.Add(r); continue; }
                    any = true;
                    if (pq) { Corner m = Half(p, q); Add(next, p, m, r); Add(next, m, q, r); }
                    else if (qr) { Corner m = Half(q, r); Add(next, q, m, p); Add(next, m, r, p); }
                    else { Corner m = Half(r, p); Add(next, r, m, q); Add(next, m, p, q); }
                }
                work.Clear();
                work.AddRange(next);
                if (!any) break;
            }
            Vector3 raw = new Vector3(0.18f, 0.14f, 0.08f);
            Corner Back(in Corner k) { float o = Over(k.P); return new Corner { P = o > 0f ? k.P - back * o : k.P, Worn = raw, Of = k.Of }; }
            Corner Meet(in Corner p, in Corner q)
            {
                bool turned = Before(q.P, p.P);
                Vector3 lo = turned ? q.P : p.P, hi = turned ? p.P : q.P;
                bool first = Over(lo) > 0f;
                float s = 0f, e = 1f;
                for (int i = 0; i < 12; i++) { float m = (s + e) * 0.5f; if (Over(Vector3.Lerp(lo, hi, m)) > 0f == first) s = m; else e = m; }
                float t = (s + e) * 0.5f;
                return Mix(p, q, turned ? 1f - t : t, Vector3.Lerp(lo, hi, t));
            }
            All.Clear();
            for (int i = 0; i < work.Count; i += 3)
            {
                Corner p = work[i], q = work[i + 1], r = work[i + 2];
                bool u = Over(p.P) > 0f, v = Over(q.P) > 0f, w = Over(r.P) > 0f;
                int n = (u ? 1 : 0) + (v ? 1 : 0) + (w ? 1 : 0);
                if (n == 0) { Add(All, p, q, r); continue; }
                if (n == 3) { Flat(Back(p), Back(q), Back(r)); continue; }
                bool lone = n == 1;
                Corner one = u == lone ? p : v == lone ? q : r, two = u == lone ? q : v == lone ? r : p, three = u == lone ? r : v == lone ? p : q;
                Corner m = Meet(one, two), k = Meet(one, three);
                if (lone) { Flat(Back(one), Back(m), Back(k)); Add(All, m, two, three); Add(All, m, three, k); }
                else { Add(All, one, m, k); Flat(Back(m), Back(two), Back(three)); Flat(Back(m), Back(three), Back(k)); }
            }
            // The sides of what is gone fold up to nothing.
            void Flat(in Corner p, in Corner q, in Corner r) { if (Vector3.Cross(q.P - p.P, r.P - p.P).sqrMagnitude > 1e-9f) Add(All, p, q, r); }
        }
    }
}
