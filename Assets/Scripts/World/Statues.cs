using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The robed figures of The Long Ascent, each worn in its own way (RSG-T299). They are the thing that place repeats, so they get more
    /// than bites: a hand gone at the sleeve, the hood broken across, the head lost down to a ragged neck with nothing left above it, the
    /// hem of the cloak broken away, cracks, moss or salt in the folds, and what fell lying at the foot, where there is stone to lie on.
    /// Two dozen for the giants. Which one stands where is dealt as they come round: none is met twice within the last several. Turn,
    /// lean, sink, stain and shade differ for every one that stands there. The built meshes are never touched.
    /// </summary>
    internal static class Statues
    {
        [Flags]
        enum Loss { None = 0, Left = 1, Right = 2, Head = 4, Hood = 8, Hem = 16, Cracks = 32, Chips = 64, Piece = 128, Moss = 256, Salt = 512, Back = 1024 }

        // No two alike; the giants get the first twelve on one side of the lane and the last twelve on the other.
        static readonly Loss[] recipes =
        {
            Loss.Left | Loss.Moss | Loss.Chips, Loss.Head | Loss.Piece | Loss.Cracks, Loss.Hood | Loss.Salt, Loss.Hem | Loss.Moss | Loss.Cracks,
            Loss.Right | Loss.Hood | Loss.Chips, Loss.Left | Loss.Right | Loss.Salt, Loss.Cracks | Loss.Chips | Loss.Moss, Loss.Head | Loss.Left | Loss.Moss | Loss.Piece,
            Loss.Hem | Loss.Hood | Loss.Piece, Loss.Chips | Loss.Salt | Loss.Hem, Loss.Right | Loss.Cracks | Loss.Moss, Loss.Hood | Loss.Left | Loss.Hem | Loss.Salt,
            Loss.Right | Loss.Piece | Loss.Salt, Loss.Hood | Loss.Moss | Loss.Cracks, Loss.Head | Loss.Hem | Loss.Salt, Loss.Left | Loss.Cracks | Loss.Piece,
            Loss.Chips | Loss.Moss | Loss.Back, Loss.Head | Loss.Right | Loss.Chips, Loss.Hem | Loss.Left | Loss.Moss, Loss.Hood | Loss.Right | Loss.Piece | Loss.Moss,
            Loss.Cracks | Loss.Salt | Loss.Hem, Loss.Left | Loss.Right | Loss.Hood | Loss.Moss, Loss.Salt | Loss.Cracks | Loss.Back, Loss.Head | Loss.Left | Loss.Right | Loss.Hem | Loss.Piece
        };

        /// <summary>All that may stand in for each other: the same figures on the same side of the lane.</summary>
        sealed class Group { public string Name, Place; public int Stage, Keys, First; public bool Alone, Moves; public readonly List<Source> From = new List<Source>(); public readonly List<Slot> Slots = new List<Slot>(); public int[] Last; public int Dealt; }
        sealed class Source { public string Print; public Mesh Cloth, Dark; public Material Of, Shade; public readonly List<(Mesh, Material)> Rest = new List<(Mesh, Material)>(); }
        sealed class Slot { public Scenic Place; public Scenic.Item It; public MeshFilter Cloth, Dark; public Mesh Was, WasDark; public int Key = -1, Deal; public float Z; public Vector3 Foot; public bool Changed; }

        static readonly Dictionary<string, Group> groups = new Dictionary<string, Group>();
        static readonly HashSet<Scenic.Item> none = new HashSet<Scenic.Item>();
        static readonly SmatterBody body = new SmatterBody(), under = new SmatterBody();

        // ---------------------------------------------------------------- finding them

        internal static HashSet<Scenic.Item> Find(Scenic place)
        {
            if (!(place is AscentStretches)) return none;
            var mine = new HashSet<Scenic.Item>();
            foreach (Group g in groups.Values) g.Slots.RemoveAll(s => s.Cloth == null);
            foreach (Scenic.Item it in place.Streamed)
            {
                if (it.T == null || it.Spin != Vector3.zero || !Smatter.Still(it.T)) continue;
                // What is under the hoods, and how many of each kind to make for either side.
                int dark, keys, first;
                switch (it.T.name)
                {
                    case "Giant": dark = 1; keys = 12; first = 0; break;
                    case "Frieze": dark = 1; keys = 4; first = 3; break;
                    case "Unfinished": dark = 1; keys = 2; first = 8; break;
                    case "Buttress": dark = 2; keys = 3; first = 5; break;
                    default: continue;
                }
                MeshFilter[] f = it.T.GetComponentsInChildren<MeshFilter>(true);
                if (f.Length <= dark || !f[0].sharedMesh.isReadable) continue;
                Gather(f[0].sharedMesh, f[dark].sharedMesh);
                List<Figure> figures = Figures();
                if (figures.Count == 0) continue;
                bool alone = it.T.name == "Unfinished" || it.T.name == "Buttress";     // built into what stands round it
                string print = Smatter.PrintOf(f[0].sharedMesh), name = "statue-" + it.T.name.ToLowerInvariant() + (f[0].sharedMesh.bounds.center.x > 0f ? "-r" : "-l") + (alone ? "-" + print.Substring(print.Length - 6) : "");
                if (!groups.TryGetValue(name, out Group g)) groups[name] = g = new Group { Name = name, Place = place.GetType().Name, Stage = place.Air0.Stage, Keys = keys, First = first + (name.Contains("-l") ? 12 : 0), Alone = figures.Count == 1 && !alone, Last = new int[keys] };
                Source s = g.From.Find(o => o.Print == print);
                if (s == null)
                {
                    g.From.Add(s = new Source { Print = print });
                    g.From.Sort((a, b) => string.CompareOrdinal(a.Print, b.Print));
                }
                if (s.Cloth == null)
                {
                    s.Cloth = f[0].sharedMesh; s.Dark = f[dark].sharedMesh;
                    s.Of = f[0].GetComponent<MeshRenderer>().sharedMaterial; s.Shade = f[dark].GetComponent<MeshRenderer>().sharedMaterial;
                    for (int i = 1; i < f.Length; i++) if (i != dark) s.Rest.Add((f[i].sharedMesh, f[i].GetComponent<MeshRenderer>().sharedMaterial));
                }
                g.Slots.Add(new Slot { Place = place, It = it, Cloth = f[0], Dark = f[dark], Was = f[0].sharedMesh, WasDark = f[dark].sharedMesh, Foot = figures[0].Foot, Z = it.Pos.z });
                mine.Add(it);
            }
            foreach (Group g in groups.Values) g.Slots.Sort((a, b) => a.It.Pos.z.CompareTo(b.It.Pos.z));
            return mine;
        }

        internal static IEnumerable<(string key, int stage, string place)> All()
        {
            foreach (Group g in groups.Values) if (!g.Moves) for (int i = 0; i < g.Keys; i++) yield return (KeyOf(g, i), g.Stage, g.Place);
        }
        static string KeyOf(Group g, int i) => g.Name + ".s" + (i + 1);

        // ---------------------------------------------------------------- which one stands where

        internal static bool Refresh()
        {
            bool any = false;
            clock.Restart();
            whole = null;
            foreach (Group g in groups.Values) foreach (Slot s in g.Slots) any |= Deal(g, s, false);
            return any;
        }

        /// <summary>
        /// Give a place in the row one of its kind. The one longest unseen comes first, and none that stands in sight of it; when fewer are
        /// approved than that takes, what was built stands there instead.
        /// </summary>
        static bool Deal(Group g, Slot s, bool anew)
        {
            if (s.Cloth == null) return false;
            if (!anew && s.Key >= 0 && Smatter.On && !g.Moves && Smatter.Shows(KeyOf(g, s.Key))) return Put(g, s);
            s.Key = -1;
            if (Smatter.On && !g.Moves)
            {
                int best = -1;
                for (int i = 0; i < g.Keys; i++)
                {
                    if ((best >= 0 && g.Last[i] >= g.Last[best]) || !Smatter.Shows(KeyOf(g, i))) continue;
                    // Only so much is made at once: the rest follow a few at a time, and stand there from the next time round.
                    if (!Smatter.Built(KeyOf(g, i)) && clock.ElapsedMilliseconds > 90) continue;
                    if (Smatter.Look(KeyOf(g, i))?.Worn == null || !Smatter.Shows(KeyOf(g, i))) continue;
                    bool near = false;
                    foreach (Slot o in g.Slots) if (o != s && o.Key == i) { float d = Mathf.Abs(o.It.Pos.z - s.It.Pos.z); near |= Mathf.Min(d, Scenic.Span - d) < 0.48f * Scenic.Span; }
                    if (!near) best = i;
                }
                if (best >= 0) { s.Key = best; g.Last[best] = ++g.Dealt; }
                s.Deal++;
            }
            return Put(g, s);
        }

        static bool Put(Group g, Slot s)
        {
            Smatter.Pair p = s.Key < 0 ? null : Smatter.Look(KeyOf(g, s.Key));
            Mesh cloth = p?.Worn ?? s.Was, dark = p == null || p.Worn == null ? s.WasDark : p.More[0].Worn;
            if (s.Cloth.sharedMesh == cloth && s.Changed == (p != null)) return false;
            s.Cloth.sharedMesh = cloth;
            s.Dark.sharedMesh = dark;
            s.Changed = p != null;
            int seed = p == null ? -1 : Smatter.Stable(p.Key) + s.Deal * 977 + g.Slots.IndexOf(s) * 53;
            Smatter.Vary(s.Cloth.GetComponent<MeshRenderer>(), seed);
            Quaternion turn = Quaternion.identity;
            Vector3 at = Vector3.zero;
            // One that stands by itself with its foot let into its drum may have settled: turned, leaning, sunk, the foot still well in.
            if (p != null && g.Alone)
            {
                turn = Quaternion.Euler(1.2f * (Chisel.Hash(seed, 81) - 0.5f) * 2f, 12f * (Chisel.Hash(seed, 82) - 0.5f), 1.2f * (Chisel.Hash(seed, 83) - 0.5f) * 2f);
                at = s.Foot - turn * s.Foot + Vector3.down * (0.5f * Chisel.Hash(seed, 84));
            }
            s.Cloth.transform.SetLocalPositionAndRotation(at, turn);
            s.Dark.transform.SetLocalPositionAndRotation(at, turn);
            return true;
        }

        /// <summary>One that has just gone round to the far end, out of sight in the haze, comes back as another.</summary>
        internal static void Watch(Scenic place)
        {
            if (groups.Count == 0) return;
            bool any = false;
            if (Time.frameCount % 20 == 0) MakeOne(place);
            foreach (Group g in groups.Values)
                foreach (Slot s in g.Slots)
                {
                    if (s.Place != place) continue;
                    if (s.It.Pos.z > s.Z + 100f) any |= Deal(g, s, true);
                    s.Z = s.It.Pos.z;
                }
            if (any) Solid.Again();
        }

        static readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        static Scenic whole;        // the place all of whose copies are made

        static void MakeOne(Scenic place)
        {
            if (whole == place || !Smatter.On) return;
            foreach (Group g in groups.Values)
                if (g.Slots.Count > 0 && g.Slots[0].Place == place)
                    for (int i = 0; i < g.Keys; i++) { string key = KeyOf(g, i); if (!Smatter.Shows(key) || Smatter.Built(key)) continue; Smatter.Look(key); return; }
            whole = place;
        }

        /// <summary>A key is to be made afresh: whoever wears it puts it off first.</summary>
        internal static void Drop(string key)
        {
            foreach (Group g in groups.Values) foreach (Slot s in g.Slots) if (s.Key >= 0 && s.Cloth != null && KeyOf(g, s.Key) == key) { s.Key = -1; Put(g, s); }
        }

        // ---------------------------------------------------------------- the figures in a mesh

        internal sealed class Figure { public int Body, Head; public readonly List<int> Arms = new List<int>(); public Vector3 Foot, Front, Right; public float High; }

        static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(), v2 = new List<Vector3>(), n2 = new List<Vector3>();
        static readonly List<int> t = new List<int>(), t2 = new List<int>();
        static int cloths;      // triangles of the cloth: the rest are what is under the hoods

        /// <summary>Cloth and hood lining together: only then is a hood a closed thing.</summary>
        static void Gather(Mesh cloth, Mesh dark)
        {
            cloth.GetVertices(v); cloth.GetNormals(n); cloth.GetTriangles(t, 0);
            dark.GetVertices(v2); dark.GetNormals(n2); dark.GetTriangles(t2, 0);
            Join();
        }
        internal static void Join(List<Vector3> a, List<int> at, List<Vector3> b, List<int> bt)
        {
            v.Clear(); n.Clear(); t.Clear(); v2.Clear(); n2.Clear(); t2.Clear();
            v.AddRange(a); t.AddRange(at); v2.AddRange(b); t2.AddRange(bt);
            Join();
        }
        static void Join()
        {
            cloths = t.Count / 3;
            int from = v.Count;
            bool lit = n.Count == v.Count && n2.Count == v2.Count;
            v.AddRange(v2);
            if (lit) n.AddRange(n2); else n.Clear();
            foreach (int i in t2) t.Add(i + from);
            body.Read(v, n, t, Vector3.one);
        }

        /// <summary>A hood is a solid with lining in it. Its body is the tall one right under it; the sleeves are the two that come out at its sides.</summary>
        internal static List<Figure> Figures()
        {
            var found = new List<Figure>();
            var heads = new SortedSet<int>();
            for (int i = cloths; i < body.Of.Count; i++) heads.Add(body.Of[i]);
            var has = new HashSet<int>();
            for (int i = 0; i < cloths; i++) has.Add(body.Of[i]);
            foreach (int h in heads)
            {
                if (!has.Contains(h)) continue;
                Bounds head = body.Box[h];
                var f = new Figure { Head = h, Body = -1 };
                float best = float.MaxValue;
                for (int s = 0; s < body.Box.Count; s++)
                {
                    Bounds b = body.Box[s];
                    if (s == h || heads.Contains(s) || !body.Closed[s] || b.size.y < head.size.y * 2.5f || b.max.y < head.min.y - head.size.y * 0.3f || b.max.y > head.max.y) continue;
                    Vector3 d = b.center - head.center;
                    d.y = 0f;
                    // In a row of them the nearest is its own. Blocks are square: a robe has many more faces.
                    if (d.sqrMagnitude < best && d.magnitude < head.size.y * 1.5f && Count(s) > 60) { best = d.sqrMagnitude; f.Body = s; }
                }
                if (f.Body < 0) continue;
                Bounds o = body.Box[f.Body];
                f.High = o.size.y / 0.815f;
                f.Foot = Middle(f.Body, o.min.y + o.size.y * 0.02f);
                for (int s = 0; s < body.Box.Count; s++)
                {
                    Bounds b = body.Box[s];
                    if (s == h || s == f.Body || heads.Contains(s) || !body.Closed[s] || b.size.y > f.High * 0.42f || b.size.y < f.High * 0.12f) continue;
                    float y = (b.center.y - f.Foot.y) / f.High;
                    Vector3 d = b.center - o.center;
                    d.y = 0f;
                    if (y > 0.5f && y < 0.78f && d.magnitude < f.High * 0.24f && Count(s) > 40) f.Arms.Add(s);
                }
                // It faces the way its sleeves meet.
                if (f.Arms.Count != 2) continue;
                Vector3 a = body.Box[f.Arms[0]].center, c = body.Box[f.Arms[1]].center, front = (a + c) * 0.5f - f.Foot, across = a - c;
                front.y = across.y = 0f;
                f.Right = across.normalized;
                f.Front = Vector3.Cross(f.Right, Vector3.up);
                if (Vector3.Dot(f.Front, front) < 0f) f.Front = -f.Front;
                found.Add(f);
            }
            return found;
        }
        static int Count(int solid) { int c = 0; foreach (int s in body.Of) if (s == solid) c++; return c; }
        static Vector3 Middle(int solid, float below)
        {
            Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            for (int i = 0; i < body.P.Count; i++) if (body.Of[i / 3] == solid && body.P[i].y < below) { lo = Vector3.Min(lo, body.P[i]); hi = Vector3.Max(hi, body.P[i]); }
            return (lo + hi) * 0.5f;
        }

        // ---------------------------------------------------------------- wearing one

        internal static Smatter.Pair Make(string key, int reseed)
        {
            int dot = key.LastIndexOf(".s", StringComparison.Ordinal);
            if (!groups.TryGetValue(key.Substring(0, dot), out Group g) || !int.TryParse(key.Substring(dot + 2), out int which) || g.From.Count == 0) return null;
            Source s = g.From[(which - 1) % g.From.Count];
            if (s.Cloth == null) return null;
            Gather(s.Cloth, s.Dark);
            under.Read(new List<Vector3>(), new List<Vector3>(), new List<int>(), Vector3.one);
            var uv = new List<Vector3>();
            var ut = new List<int>();
            foreach (var (m, _) in s.Rest) { int from = uv.Count; uv.AddRange(m.vertices); foreach (int i in m.triangles) ut.Add(i + from); }
            if (ut.Count > 0) under.Read(uv, new List<Vector3>(), ut, Vector3.one);
            int seed = Smatter.Stable(key) + reseed * 7919;
            Chisel c = Work(g.First + which - 1, seed, ut.Count > 0, out string said, out int harm);
            Bounds all = s.Cloth.bounds;
            foreach (var (m, _) in s.Rest) all.Encapsulate(m.bounds);
            var p = new Smatter.Pair { Key = key, Original = s.Cloth, Material = s.Of, Size = Vector3.one, Up = Vector3.up, Support = said, Middle = all.center, Whole = all.size, TrianglesWas = t.Count / 3, TrianglesNow = c.All.Count / 3, Made = $"s2.{reseed}.{c.All.Count / 3}" };
            foreach (Chisel.Corner k in c.All) if (k.N == Vector3.zero) p.TrianglesCut++;
            p.TrianglesCut /= 3;
            if (harm > 0) p.Worn = Smatter.Cast(c.All, Vector3.one, Vector3.zero, s.Cloth.name + " (worn)", 0);
            p.More.Add((s.Dark, harm > 0 ? Smatter.Cast(c.All, Vector3.one, Vector3.zero, s.Dark.name + " (worn)", 1) : s.Dark, s.Shade));
            foreach (var (m, of) in s.Rest) p.More.Add((m, m, of));
            return p;
        }

        static Chisel c;
        static int dice, sown;
        static float Roll() => Chisel.Hash(++dice, sown);

        /// <summary>Every figure in the mesh that was gathered, by its recipe. said is what was done; harm counts it.</summary>
        internal static Chisel Work(int recipe, int seed, bool ground, out string said, out int harm)
        {
            c = new Chisel();
            sown = seed; dice = 0;
            for (int i = 0; i < body.P.Count; i++) c.All.Add(new Chisel.Corner { P = body.P[i], N = body.N[i], Of = body.Of[i / 3], Skin = (byte)(i / 3 < cloths ? 0 : 1) });
            body.Forget();
            List<Figure> figures = Figures();
            harm = 0;
            int refused = 0, lost = 0, lying = 0;
            for (int i = 0; i < figures.Count; i++)
            {
                Figure f = figures[i];
                Loss what = recipes[(recipe + i * 7) % recipes.Length];
                // The weather was there before the breaks, which are bare.
                if ((what & (Loss.Moss | Loss.Salt)) != 0) { Stain(f, (what & Loss.Moss) != 0); harm++; }
                if ((what & Loss.Head) != 0) { if (HeadOff(f)) { harm++; lost++; } else refused++; }
                else if ((what & Loss.Hood) != 0) { if (HoodOff(f)) { harm++; lost++; } else refused++; }
                for (int k = 0; k < 2; k++) if ((what & (k == 0 ? Loss.Left : Loss.Right)) != 0) { if (HandOff(f, k)) { harm++; lost++; } else refused++; }
                if ((what & Loss.Hem) != 0) for (int k = 0; k < 2; k++) Count(Bite(f, Chisel.Cut.Chip, 0.05f + 0.03f * Roll(), (k - 0.5f) * 90f + 40f * (Roll() - 0.5f), 0.095f, 0.06f, 0.05f, 5), ref harm, ref refused);
                if ((what & Loss.Back) != 0) Count(Bite(f, Chisel.Cut.Chip, 0.4f, 60f, 0.1f, 0.05f, 0.035f, 5), ref harm, ref refused);
                if ((what & Loss.Cracks) != 0) for (int k = 0; k < 2; k++) Count(Bite(f, Chisel.Cut.Crack, 0.22f + 0.22f * k + 0.06f * Roll(), (k - 0.5f) * 70f + 30f * (Roll() - 0.5f), 0.19f, 0.03f, 0.014f, 9), ref harm, ref refused);
                if ((what & Loss.Chips) != 0) for (int k = 0; k < 4; k++) Count(Bite(f, Roll() < 0.5f ? Chisel.Cut.Chip : Chisel.Cut.Pock, 0.12f + 0.36f * Roll(), 200f * (Roll() - 0.5f), 0.02f + 0.03f * Roll(), 0.02f + 0.015f * Roll(), 0.018f, 3), ref harm, ref refused);
                if ((what & Loss.Piece) != 0 && ground) { if (Lie(f)) { harm++; lying++; } else refused++; }
            }
            said = $"{figures.Count} figures; {lost} ends broken off with nothing beyond them; bites each in one closed solid, still one piece and 60% or more across; {lying} fallen pieces on level stone; {refused} refused";
            return c;
            static void Count(bool done, ref int harm, ref int refused) { if (done) harm++; else refused++; }
        }

        /// <summary>Break one solid across: what is past the line is gone, with everything beyond it, and the stump is closed.</summary>
        static bool Break(int solid, Vector3 at, Vector3 way, float thick)
        {
            var one = new Chisel();
            foreach (Chisel.Corner k in c.All) if (k.Of == solid) one.All.Add(k);
            one.Snap(at, way.normalized, thick, sown % 9000 + solid + dice);
            // A hollow hood can come apart in two when it is cut across: then not like that.
            if (!body.OnePiece(one.All)) return false;
            c.All.RemoveAll(k => k.Of == solid);
            c.All.AddRange(one.All);
            return true;
        }

        static bool HeadOff(Figure f)
        {
            for (int go = 0; go < 5; go++)
            {
                if (!Break(f.Body, f.Foot + Vector3.up * (f.High * (0.785f + 0.02f * Roll())), Vector3.up + f.Front * (0.5f * (Roll() - 0.3f)) + f.Right * (0.5f * (Roll() - 0.5f)), f.High * 0.075f)) continue;
                c.All.RemoveAll(k => k.Of == f.Head);
                return true;
            }
            return false;
        }

        /// <summary>The peak and the brow of the hood, back to a slanting break.</summary>
        static bool HoodOff(Figure f)
        {
            if (!Capped(f.Head)) return false;
            Bounds h = body.Box[f.Head];
            for (int go = 0; go < 8; go++)
            {
                Vector3 way = Vector3.up * (0.7f + 0.5f * Roll()) + f.Front * (0.9f * Roll()) + f.Right * (1.1f * (Roll() - 0.5f));
                if (Break(f.Head, h.center + Vector3.up * (h.size.y * (0.02f + 0.12f * Roll())), way, f.High * 0.09f)) return true;
            }
            return false;
        }

        static bool HandOff(Figure f, int arm)
        {
            Bounds b = body.Box[f.Arms[arm]];
            float side = arm == 0 ? 1f : -1f;
            // Between the elbow and the wrist, square to the forearm. The shoulder end is let into the body and holds the rest.
            Vector3 at = f.Foot + f.Right * (side * f.High * (0.085f + 0.035f * Roll())) + f.Front * (f.High * 0.155f);
            at.y = b.min.y + b.size.y * 0.24f;
            return Break(f.Arms[arm], at, f.Right * (-side * 0.8f) + f.Front * 0.45f, f.High * 0.085f);
        }

        /// <summary>A hood is open where it sits on the neck. Closed there it is a solid, and can be broken. False if that isn't its only opening.</summary>
        static bool Capped(int solid)
        {
            var open = new Dictionary<Vector3Int, (Vector3 P, Vector3 Q)>();
            var ends = new HashSet<(Vector3Int, Vector3Int)>();
            Vector3Int K(Vector3 p) => Vector3Int.RoundToInt(p * 500f);
            for (int i = 0; i < c.All.Count; i += 3)
                if (c.All[i].Of == solid) for (int k = 0; k < 3; k++) { Vector3Int a = K(c.All[i + k].P), b = K(c.All[i + (k + 1) % 3].P); if (a != b) ends.Add((a, b)); }
            for (int i = 0; i < c.All.Count; i += 3)
                if (c.All[i].Of == solid) for (int k = 0; k < 3; k++) { Vector3 p = c.All[i + k].P, q = c.All[i + (k + 1) % 3].P; if (K(p) != K(q) && !ends.Contains((K(q), K(p)))) { if (open.ContainsKey(K(p))) return false; open[K(p)] = (p, q); } }
            if (open.Count == 0) return true;
            Vector3 mid = Vector3.zero;
            foreach (var e in open.Values) { if (!open.ContainsKey(K(e.Q))) return false; mid += e.P / open.Count; }
            // All one ring?
            var start = default(Vector3Int);
            foreach (Vector3Int k in open.Keys) { start = k; break; }
            Vector3Int now = start;
            int steps = 0;
            do { now = K(open[now].Q); steps++; } while (now != start && steps <= open.Count);
            if (steps != open.Count) return false;
            foreach (var e in open.Values) { c.All.Add(new Chisel.Corner { P = e.Q, Of = solid }); c.All.Add(new Chisel.Corner { P = e.P, Of = solid }); c.All.Add(new Chisel.Corner { P = mid, Of = solid }); }
            return true;
        }

        /// <summary>A bite in the robe at this height, turned so far from the front. Sizes in parts of the figure's height.</summary>
        static bool Bite(Figure f, Chisel.Cut how, float up, float turn, float along, float wide, float deep, int cells)
        {
            Vector3 way = -(Quaternion.AngleAxis(turn, Vector3.up) * f.Front), o = f.Foot + Vector3.up * (up * f.High) - way * f.High;
            float d = body.Ray(o, way, f.High * 1.2f, f.Body, false, out int hit);
            if (hit < 0) return false;
            var b = new Chisel.Bite { How = how, At = o + way * d, In = way, Seed = sown % 9000 + dice, Of = f.Body, Long = along * f.High, Wide = wide * f.High };
            Vector3 lie = Quaternion.AngleAxis(how == Chisel.Cut.Crack ? 24f * (Roll() - 0.5f) : 70f + 30f * Roll(), way) * Vector3.up;
            b.A = Vector3.ProjectOnPlane(lie, way).normalized;
            b.B = Vector3.Cross(way, b.A);
            float thick = body.Ray(b.At + way * 0.01f, way, f.High, f.Body, true, out hit);
            b.Deep = Mathf.Min(deep * f.High, hit < 0 ? 0f : thick * 0.36f);
            if (b.Deep < 0.002f * f.High || body.Leant(b)) return false;
            c.Mark();
            if (!c.Take(b, cells)) return false;
            if (body.Whole(c.All, f.Body, out _)) return true;
            c.Undo();
            return false;
        }

        /// <summary>Damp comes up from the foot and lies in the folds; salt dries on whatever faces up and on the ridges.</summary>
        static void Stain(Figure f, bool moss)
        {
            Vector3 Along(Vector3 p) => new Vector3(Vector3.Dot(p - f.Foot, f.Right), p.y - f.Foot.y, Vector3.Dot(p - f.Foot, f.Front)) / f.High;
            // How far out the robe stands on the whole at each height, to tell a fold from a ridge.
            var ring = new Dictionary<int, (float Sum, int N)>();
            float Out(Vector3 a) => Mathf.Sqrt(a.x * a.x / 0.0256f + a.z * a.z / 0.0144f);
            for (int i = 0; i < body.P.Count; i++)
            {
                if (body.Of[i / 3] != f.Body) continue;
                Vector3 a = Along(body.P[i]);
                if (Out(a) < 0.3f) continue;
                int at = Mathf.RoundToInt(a.y * 40f);
                ring.TryGetValue(at, out var r);
                ring[at] = (r.Sum + Out(a), r.N + 1);
            }
            for (int i = 0; i < c.All.Count; i++)
            {
                Chisel.Corner k = c.All[i];
                bool robe = k.Of == f.Body;
                if (k.Skin != 0 || !(robe || k.Of == f.Head || f.Arms.Contains(k.Of))) continue;
                Vector3 a = Along(k.P), up = k.N;
                float patch = Chisel.Rough(a.x * 9f + a.z * 7f + 40f, a.y * 11f + 40f, sown % 9000), fold = 0f;
                if (robe && ring.TryGetValue(Mathf.RoundToInt(a.y * 40f), out var r) && r.N > 0) fold = Mathf.Clamp((r.Sum / r.N - Out(a)) * 7f, -1f, 1f);
                float w = moss ? Mathf.Clamp01(patch * 1.9f - 0.85f + 0.4f * fold + 0.8f * (0.3f - a.y)) : Mathf.Clamp01(patch * 1.7f - 0.75f + 0.35f * Mathf.Max(0f, up.y) + 0.2f * Mathf.Abs(fold));
                k.Worn = Vector3.Max(k.Worn + (moss ? new Vector3(-0.5f, -0.36f, -0.6f) : new Vector3(0.38f, 0.38f, 0.4f)) * w, Vector3.one * -0.9f);
                c.All[i] = k;
            }
        }

        /// <summary>What came off it, in two pieces at its foot: only where there is level stone under the whole of them.</summary>
        static bool Lie(Figure f)
        {
            bool any = false;
            for (int k = 0; k < 2; k++)
            {
                float size = f.High * (k == 0 ? 0.021f : 0.013f), turn = k == 0 ? 14f * (Roll() - 0.5f) : 26f;
                Vector3 way = Quaternion.AngleAxis(turn, Vector3.up) * f.Front, o = f.Foot + way * f.High + Vector3.up * (0.045f * f.High);
                float d = body.Ray(o, -way, f.High * 1.2f, f.Body, false, out int hit);
                if (hit < 0) continue;
                Vector3 at = o - way * (d - size * 1.25f), side = Vector3.Cross(Vector3.up, way);
                float low = float.MaxValue, high = float.MinValue;
                bool level = true;
                for (int i = 0; i < 5; i++)
                {
                    Vector3 from = at + (i == 4 ? Vector3.zero : way * (i % 2 == 0 ? size : -size) * 0.8f + side * (i < 2 ? size : -size) * 0.9f) + Vector3.up * (0.05f * f.High);
                    float down = under.Ray(from, Vector3.down, f.High * 0.2f, -1, false, out int on);
                    if (on < 0) { level = false; break; }
                    low = Mathf.Min(low, from.y - down); high = Mathf.Max(high, from.y - down);
                }
                if (!level || high - low > size * 0.2f) continue;
                at.y = low;
                Quaternion q = Quaternion.LookRotation(way, Vector3.up) * Quaternion.Euler(0f, 50f * (Roll() - 0.5f), 0f);
                var p = new Vector3[8];
                for (int i = 0; i < 8; i++)
                {
                    bool top = i > 3;
                    float inn = top ? 0.6f + 0.25f * Roll() : 0.85f + 0.15f * Roll();
                    p[i] = at + q * new Vector3((i % 2 == 0 ? -1f : 1f) * inn * 1.1f, top ? 1.0f + 0.45f * Roll() : -0.08f, (i % 4 < 2 ? -1f : 1f) * inn * 0.85f) * size;
                }
                c.Block(p, new Vector3(0.12f, 0.1f, 0.06f));
                any = true;
            }
            return any;
        }
    }
}
