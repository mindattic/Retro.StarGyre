using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace StarGyre
{
    public enum Decay { None, RippedHull, Rot, Spall, Pitted }
    public enum Overgrowth { None, Lichen, Coral, Frost, Roots, Shrapnel, Masonry }

    /// <summary>
    /// Wear and tear for scenery that would otherwise stand in rows of the same thing (RSG-T299). The mesh a thing was built with is
    /// never touched: a worn copy is made from it, by seed, and the thing shows the one or the other, so it can always be undone.
    /// A worn copy is one key, such as "column-3fa2c1.spall-lichen.1.2_9_2.s1": the mesh, what happened to it, which of its axes points up, about how
    /// large it is, and the seed. Resources/Smattering/approvals.json holds the owner's word on each key: only what is approved
    /// there is shown. Run with -smatter to see those not yet reviewed as well; what is rejected never shows.
    /// Whatever moves, or can't be told to stand still, is left alone.
    /// </summary>
    public static class Smatter
    {
        public const int Most = 220;            // keys in all: every one is looked at by a person
        const int Maker = 1;                    // goes up when the same seed gives another shape: old approvals then no longer count
        const float Steps = 2.2f;               // sizes within a quarter of each other share a copy

        public enum Verdict { None, Approved, Rejected }

        [Serializable]
        public sealed class Entry
        {
            public string key, verdict = "", place = "", made = "", note = "";
            public int stage, reseed;
        }
        [Serializable] sealed class Doc { public int version = 1; public List<Entry> entries = new List<Entry>(); }

        /// <summary>A worn copy and what it was made from. Both meshes are in the model's own space: show them at Size.</summary>
        public sealed class Pair
        {
            public string Key, Support;
            public Mesh Original, Worn;         // Worn is null when nothing could be done to it safely
            /// <summary>The thing's other parts: a second worn one, or what it stands on, the same in both pictures.</summary>
            public readonly List<(Mesh Was, Mesh Worn, Material Of)> More = new List<(Mesh, Mesh, Material)>();
            public Material Material;
            public Vector3 Size, Up;
            public int TrianglesWas, TrianglesNow, TrianglesCut;
            internal string Made;
            internal List<Chisel.Bite> Bites;
            public Vector3 Middle, Whole;       // of the original with all its parts, in its own space
        }

        sealed class Shape { public string Name; public Mesh Mesh; public Material Material; public Decay Kind; public Overgrowth Green; public Vector3 Size; public int Up, Count; public float Amount, Weight; public bool Moves; public float Watched; public readonly HashSet<string> Places = new HashSet<string>(); public int Stage; }

        sealed class Slot
        {
            public Scenic Place; public Scenic.Item It; public MeshFilter F; public Transform T;
            public Mesh Was; public Shape Of; public int Turn; public string Key; public bool Fitted;
            public Vector3 At; public Quaternion Lie, Stood; public bool Known; public float Z;
        }

        static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        static readonly Dictionary<string, Shape> shapes = new Dictionary<string, Shape>();
        static readonly Dictionary<string, Pair> pairs = new Dictionary<string, Pair>();
        static readonly List<Slot> slots = new List<Slot>();
        static readonly Dictionary<Mesh, string> prints = new Dictionary<Mesh, string>();
        static bool loaded, on = true, unreviewed;
        static int looking;

        /// <summary>The one switch for all of it: off, and every original is back at once.</summary>
        public static bool On { get => on; set { if (on == value) return; on = value; Refresh(); } }
        /// <summary>Show what nobody has judged yet too.</summary>
        public static bool Unreviewed { get { Load(); return unreviewed; } set { Load(); if (unreviewed == value) return; unreviewed = value; Refresh(); } }
        /// <summary>For the sheets: look at everything for movement every frame, not a few at a time.</summary>
        internal static bool Watchful;

        // ---------------------------------------------------------------- the owner's word

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            unreviewed = Array.IndexOf(Environment.GetCommandLineArgs(), "-smatter") >= 0;
            var text = Resources.Load<TextAsset>("Smattering/approvals");
            if (text == null) return;
            try { foreach (Entry e in JsonUtility.FromJson<Doc>(text.text).entries) if (!string.IsNullOrEmpty(e.key)) entries[e.key] = e; }
            catch (Exception e) { entries.Clear(); Debug.LogError("[StarGyre] Smattering/approvals.json can't be read, so nothing is worn: " + e.Message); }
        }

        /// <summary>Every key on the review list, in order.</summary>
        public static List<Entry> Keys() { Load(); var all = new List<Entry>(entries.Values); all.Sort((a, b) => string.CompareOrdinal(a.key, b.key)); return all; }

        public static Verdict Of(string key)
        {
            Load();
            if (!entries.TryGetValue(key, out Entry e)) return Verdict.None;
            return e.verdict == "approved" ? Verdict.Approved : e.verdict == "rejected" ? Verdict.Rejected : Verdict.None;
        }

        /// <summary>Say what is to happen with one key. It shows, or the original is back, at once.</summary>
        public static void Judge(string key, Verdict v, string note = null)
        {
            Entry e = Listed(key);
            Pair p = Look(key);
            if (v == Verdict.Approved && p?.Worn == null) v = Verdict.None;       // nobody can have seen it
            e.verdict = v == Verdict.Approved ? "approved" : v == Verdict.Rejected ? "rejected" : "";
            e.made = v == Verdict.None || p == null ? "" : p.Made;
            if (note != null) e.note = note;
            Refresh();
        }

        /// <summary>Another try at it, from another seed. It has to be reviewed again.</summary>
        public static void Reseed(string key)
        {
            Entry e = Listed(key);
            e.reseed++;
            e.verdict = e.made = "";
            foreach (Slot s in slots) if (s.Key == key && pairs.TryGetValue(key, out Pair was) && was.Worn != null && s.F != null && s.F.sharedMesh == was.Worn) s.F.sharedMesh = s.Was;
            if (pairs.TryGetValue(key, out Pair old) && old.Worn != null) UnityEngine.Object.Destroy(old.Worn, 2f);
            Statues.Drop(key);
            pairs.Remove(key);
            Refresh();
        }

        static Entry Listed(string key) { Load(); if (!entries.TryGetValue(key, out Entry e)) entries[key] = e = new Entry { key = key }; return e; }

        /// <summary>Write the list, sorted by key, to be committed.</summary>
        public static void Save(string path)
        {
            string text = JsonUtility.ToJson(new Doc { entries = Keys() }, true).Replace("\r\n", "\n") + "\n", temp = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllText(temp, text);
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        }

        /// <summary>The original and its worn copy, or null when the place it belongs to (Entry.stage) hasn't been built yet.</summary>
        public static Pair Look(string key)
        {
            Load();
            if (pairs.TryGetValue(key, out Pair p)) return p;
            int dot = key.LastIndexOf(".s", StringComparison.Ordinal);
            if (key.StartsWith("statue-")) return (p = Statues.Make(key, entries.TryGetValue(key, out Entry se) ? se.reseed : 0)) == null ? null : pairs[key] = p;
            if (dot < 0 || !shapes.TryGetValue(key.Substring(0, dot), out Shape s) || s.Mesh == null) return null;
            return pairs[key] = Make(key, s, entries.TryGetValue(key, out Entry e) ? e.reseed : 0);
        }

        internal static bool Built(string key) => pairs.ContainsKey(key);

        internal static bool Shows(string key)
        {
            if (!on || key == null) return false;
            switch (Of(key))
            {
                case Verdict.Rejected: return false;
                case Verdict.Approved: return unreviewed || !pairs.TryGetValue(key, out Pair p) || entries[key].made == p?.Made;       // approved as it was then, not as it is now: known once it is built
                default: return unreviewed && (entries.ContainsKey(key) || entries.Count == 0);
            }
        }

        // ---------------------------------------------------------------- a place

        // How a place wears, where it isn't left to its materials: how much, and what grows on it. 0 is not at all.
        const float Live = 0.4f, Old = 0.8f, Ruin = 1.15f;
        static readonly Dictionary<string, (float, Overgrowth)> habits = new Dictionary<string, (float, Overgrowth)>();
        static readonly HashSet<string> spared = new HashSet<string>(StringComparer.OrdinalIgnoreCase), wooden = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        static Smatter()
        {
            void Is(float much, Overgrowth green, string places) { foreach (string p in places.Split(' ')) habits[p] = (much, green); }
            // Alive, a dream, or all of it on the move.
            Is(0f, Overgrowth.None, "Gut GutStretches Swarm SwarmGrounds Nebula DreamingNebula TheLull RecallArray PaleShallows StormwallDistricts Storm Prisms MirrorRooms CaptiveStar Geode Clockwork Ocean");
            Is(Live, Overgrowth.Masonry, "City OuterRelay ArrivalsDocks NeonMile HighWires Checkpoint PatternHall AssemblyHall BearingRace EscapementDistricts CogworksDistricts GovernorStretches Flywheel BlackLab CitadelInside AmberMile HoldingPattern LongLap LightBridge TransmitterNave SignalPlain");
            Is(Live, Overgrowth.Frost, "ColdStore ColdStoreDistricts");
            Is(Ruin, Overgrowth.Shrapnel, "BrokenSpans BrokenArch PrisonHulks LongGraveyard FallenLine FallenSector ScrapGorge WarTrench FlakCorridor GlassFront TruceLine WarshipCut RelayFalling FurnaceGate KillZone FirstFallen LastRing");
            Is(Old, Overgrowth.Coral, "DrownedDistricts CausewayDistricts SpillStretches ReefStretches KelpStretches WhalefallStretches TidefallStretches");
            Is(Old, Overgrowth.Lichen, "BellStretches AscentStretches ConfessionStretches Ossuary Underpass Sump Undercity Hollow");
            Is(Old, Overgrowth.Roots, "Verdance Canopy DeepHollow LumenFalls SporeDark");
            Is(Old, Overgrowth.Frost, "Crevasse Frostfall AvalancheStretches");
            foreach (string w in ("lamp light lights lantern beacon bulb glow glass window windows sign screen flag banner cloth rope wire wires cable cables chain chains stay stays leaf leaves frond fern moss grass kelp weed vine web hair "
                + "beast fish whale bird person ship car truck lorry train tram carriage boat drone probe satellite wreckage "
                + "door doors gate hatch shutter hinge joint wheel gear cog fan rotor blade propeller turbine crane gun turret barrel arm jib piston rod crank bell clock pendulum weight governor cage lift elevator bucket conveyor belt valve ring spinner drum "
                + "flame fire smoke steam spark dust haze water wave ripple foam pool puddle ice-floe floe raft buoy").Split(' ')) spared.Add(w);
            foreach (string w in "trunk bough branch log timber beam-wood plank mast-wood stump root roots tree rafter crate pew post".Split(' ')) wooden.Add(w);
        }

        static bool Says(string name, HashSet<string> words)
        {
            // "Pipe Clamp", "pipeClamp2" and "pipe_clamp" are all pipe and clamp.
            int from = 0;
            for (int i = 0; i <= name.Length; i++)
            {
                bool end = i == name.Length || !char.IsLetter(name[i]) || (i > from && char.IsUpper(name[i]) && char.IsLower(name[i - 1]));
                if (!end) continue;
                if (i > from && words.Contains(name.Substring(from, i - from))) return true;
                from = i < name.Length && char.IsLetter(name[i]) ? i : i + 1;
            }
            return false;
        }

        /// <summary>Find what may wear in a place just built, and show the worn copies that may be shown.</summary>
        internal static void Wear(Scenic place)
        {
            Load();
            string at = place.GetType().Name;
            float amount = Old;
            Overgrowth green = Overgrowth.None;
            bool known = habits.TryGetValue(at, out var h);
            if (known) (amount, green) = h;
            if (amount <= 0f || (!unreviewed && !Watchful && entries.Count == 0)) return;
            slots.RemoveAll(s => s.F == null);
            HashSet<Scenic.Item> stood = Statues.Find(place);
            var of = new Dictionary<Shape, List<Slot>>();
            foreach (Scenic.Item it in place.Streamed)
            {
                if (it.T == null || stood.Contains(it) || it.Spin != Vector3.zero || !Still(it.T)) continue;
                Matrix4x4 stands = Matrix4x4.TRS(it.Pos, place.Rests(it), it.T.localScale) * it.T.worldToLocalMatrix;
                foreach (MeshRenderer r in it.T.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var f = r.GetComponent<MeshFilter>();
                    Material m = r.sharedMaterial;
                    if (f == null || f.sharedMesh == null || m == null || r.sharedMaterials.Length != 1 || !r.enabled || m.shader.name != "StarGyre/Skin" || !Solid.IsSolid(m) || Solid.IsBent(m)) continue;
                    if (r.HasPropertyBlock() || Says(f.sharedMesh.name, spared) || !Fits(f.sharedMesh)) continue;
                    Decay kind = KindOf(m, f, out Overgrowth usual);
                    if (kind == Decay.None) continue;
                    Matrix4x4 how = stands * r.transform.localToWorldMatrix;
                    if (!Square(how, out Vector3 scale)) continue;
                    Vector3 size = Vector3.Scale(f.sharedMesh.bounds.size, scale);
                    float least = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), most = Mathf.Max(size.x, Mathf.Max(size.y, size.z)), middle = size.x + size.y + size.z - least - most;
                    if (middle < 1.4f || most < 3f || most > 70f || least < 0.25f) continue;
                    Shape s = ShapeOf(f.sharedMesh, m, kind, known ? green : usual, scale, how, amount);
                    s.Places.Add(at);
                    if (s.Stage == 0) s.Stage = place.Air0.Stage;
                    s.Count++;
                    s.Weight += middle * most;
                    if (!of.TryGetValue(s, out var list)) of[s] = list = new List<Slot>();
                    var slot = new Slot { Place = place, It = it, F = f, T = r.transform, Was = f.sharedMesh, Of = s, Turn = list.Count };
                    list.Add(slot);
                    slots.Add(slot);
                }
            }
            // One after the other down the lane, so that two next to each other are never the same.
            foreach (var list in of.Values) { list.Sort((a, b) => a.It.Pos.z.CompareTo(b.It.Pos.z)); for (int i = 0; i < list.Count; i++) list[i].Turn = i; }
            Refresh();
        }

        static MaterialPropertyBlock tint;
        static readonly int Base = Shader.PropertyToID("_BaseColor"), Stain = Shader.PropertyToID("_Stain");

        /// <summary>Each one a little darker or paler, warmer or colder, and more or less stained: no mesh or material of its own. Below 0 takes it off again.</summary>
        internal static void Vary(MeshRenderer r, int seed)
        {
            if (seed < 0) { r.SetPropertyBlock(null); return; }
            tint ??= new MaterialPropertyBlock();
            Color c = r.sharedMaterial.GetColor(Base);
            float bright = 0.88f + 0.22f * Chisel.Hash(seed, 71), warm = 0.05f * (Chisel.Hash(seed, 72) - 0.5f);
            tint.SetColor(Base, new Color(c.r * bright * (1f + warm), c.g * bright, c.b * bright * (1f - warm), c.a));
            tint.SetFloat(Stain, 0.6f + 0.6f * Chisel.Hash(seed, 73));
            r.SetPropertyBlock(tint);
        }

        /// <summary>Nothing in it but shapes: no script, no light, no joint, nothing that is animated, and no name that moves.</summary>
        internal static bool Still(Transform t)
        {
            foreach (Component c in t.GetComponentsInChildren<Component>(true))
            {
                if (!(c is Transform || c is MeshFilter || c is MeshRenderer)) return false;
                if (c is Transform && Says(c.name, spared)) return false;
            }
            return true;
        }

        static readonly List<Vector2> flat = new List<Vector2>();
        internal static bool Fits(Mesh m)
        {
            if (!m.isReadable || m.subMeshCount != 1 || m.GetTopology(0) != MeshTopology.Triangles) return false;
            uint n = m.GetIndexCount(0) / 3;
            if (n < 8 || n > 1600) return false;
            return !m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0) && !m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) && !m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3);
        }

        internal static Decay KindOf(Material m, MeshFilter f, out Overgrowth usual)
        {
            Texture t = m.GetTexture("_Pattern");
            string p = t != null ? t.name.ToLowerInvariant() : "";
            usual = Overgrowth.None;
            if (Says(f.name, wooden) || Says(f.sharedMesh.name, wooden)) { usual = Overgrowth.Lichen; return Decay.Rot; }
            if (p.StartsWith("plate") || p.StartsWith("hazard") || p.StartsWith("steel")) { usual = Overgrowth.Masonry; return Decay.RippedHull; }
            if (p.StartsWith("ice") || p.StartsWith("glass")) { usual = Overgrowth.Frost; return Decay.Pitted; }
            if (p.StartsWith("wood") || p.StartsWith("along")) return Decay.Rot;
            if (p.StartsWith("rock") || p.StartsWith("sand") || p.StartsWith("bedded")) return Decay.Spall;
            if (p.StartsWith("stone") || p.StartsWith("windows") || p.StartsWith("upright") || p.StartsWith("concrete") || p.StartsWith("ashlar")) { usual = Overgrowth.Masonry; return Decay.Spall; }
            return Decay.None;      // hide, molten, or something we don't know
        }

        /// <summary>Its scale along each axis, when it isn't skewed.</summary>
        static bool Square(Matrix4x4 m, out Vector3 scale)
        {
            Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
            scale = new Vector3(x.magnitude, y.magnitude, z.magnitude);
            if (scale.x < 1e-3f || scale.y < 1e-3f || scale.z < 1e-3f) return false;
            return Mathf.Abs(Vector3.Dot(x, y)) < 0.02f * scale.x * scale.y && Mathf.Abs(Vector3.Dot(y, z)) < 0.02f * scale.y * scale.z && Mathf.Abs(Vector3.Dot(z, x)) < 0.02f * scale.z * scale.x;
        }

        static readonly List<Vector3> verts = new List<Vector3>(), norms = new List<Vector3>();
        static readonly List<int> tris = new List<int>();

        internal static string PrintOf(Mesh m)
        {
            if (prints.TryGetValue(m, out string p)) return p;
            m.GetVertices(verts);
            uint h = (uint)verts.Count * 2654435761u;
            // Rounded, so that the last bit of a sine makes no difference.
            foreach (Vector3 v in verts) for (int i = 0; i < 3; i++) h = unchecked((h ^ (uint)Mathf.RoundToInt(v[i] * 200f)) * 16777619u);
            string name = "";
            foreach (char c in m.name) if (char.IsLetterOrDigit(c) && name.Length < 20) name += char.ToLowerInvariant(c);
            return prints[m] = (name == "" ? "mesh" : name) + "-" + (h & 0xFFFFFF).ToString("x6");
        }

        static Shape ShapeOf(Mesh mesh, Material m, Decay kind, Overgrowth green, Vector3 scale, Matrix4x4 how, float amount)
        {
            Vector3 up = how.inverse.MultiplyVector(Vector3.up);
            up = Vector3.Scale(up, scale).normalized;
            int axis = Mathf.Abs(up.x) > Mathf.Abs(up.y) ? (Mathf.Abs(up.x) > Mathf.Abs(up.z) ? 0 : 2) : Mathf.Abs(up.y) > Mathf.Abs(up.z) ? 1 : 2;
            if (up[axis] < 0f) axis += 3;
            var step = new Vector3Int(Mathf.RoundToInt(Mathf.Log(scale.x) * Steps), Mathf.RoundToInt(Mathf.Log(scale.y) * Steps), Mathf.RoundToInt(Mathf.Log(scale.z) * Steps));
            string name = $"{PrintOf(mesh)}.{kind}{(green == Overgrowth.None ? "" : "-" + green)}{(amount == Live ? "-little" : amount == Ruin ? "-much" : "")}.{axis}.{step.x}_{step.y}_{step.z}".ToLowerInvariant();
            if (shapes.TryGetValue(name, out Shape s)) { if (s.Mesh == null) { s.Mesh = mesh; s.Material = m; } return s; }
            return shapes[name] = new Shape { Name = name, Mesh = mesh, Material = m, Kind = kind, Green = green, Amount = amount, Up = axis, Size = new Vector3(Mathf.Exp(step.x / Steps), Mathf.Exp(step.y / Steps), Mathf.Exp(step.z / Steps)) };
        }

        // ---------------------------------------------------------------- making one

        static readonly SmatterBody body = new SmatterBody();

        static Pair Make(string key, Shape s, int reseed)
        {
            var p = new Pair { Key = key, Original = s.Mesh, Material = s.Material, Size = s.Size, Up = Vector3.zero };
            p.Up[s.Up % 3] = s.Up < 3 ? 1f : -1f;
            p.Middle = s.Mesh.bounds.center; p.Whole = s.Mesh.bounds.size;
            s.Mesh.GetVertices(verts);
            s.Mesh.GetNormals(norms);
            s.Mesh.GetTriangles(tris, 0);
            p.TrianglesWas = p.TrianglesNow = tris.Count / 3;
            body.Read(verts, norms, tris, s.Size);
            if (body.Sum.Count == 0 || body.Sum[body.Sum.Count - 1] <= 0f) { p.Support = "refused: nothing there"; return p; }
            int seed = Stable(key) + reseed * 7919;
            var w = new SmatterWearing(body, s.Kind, s.Green, seed, s.Amount * (0.8f + 0.4f * Chisel.Hash(seed, 5)), s.Up);
            p.Support = w.Support;
            p.Bites = w.Taken;
            p.Made = $"{Maker}.{reseed}.{w.Cut.All.Count / 3}";
            if (!w.Any) { p.Support = "refused: nowhere it could be bitten or grown on safely"; return p; }
            p.TrianglesNow = w.Cut.All.Count / 3;
            foreach (Chisel.Corner c in w.Cut.All) if (c.N == Vector3.zero) p.TrianglesCut++;
            p.TrianglesCut /= 3;
            p.Worn = Cast(w.Cut.All, s.Size, Vector3.zero, s.Mesh.name + " (worn)");
            return p;
        }

        /// <summary>The mesh of a body that has been worked on, brought back to the model's own size, about the place given.</summary>
        internal static Mesh Cast(List<Chisel.Corner> all, Vector3 size, Vector3 about, string name, int skin = -1)
        {
            if (skin >= 0) { var some = new List<Chisel.Corner>(all.Count); foreach (Chisel.Corner c in all) if (c.Skin == skin) some.Add(c); all = some; }
            var v = new Vector3[all.Count];
            var n = new Vector3[all.Count];
            var worn = new Vector4[all.Count];
            var t = new int[all.Count];
            Vector3 back = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            for (int i = 0; i < all.Count; i += 3)
            {
                for (int k = 0; k < 3; k++) { v[i + k] = Vector3.Scale(all[i + k].P - about, back); t[i + k] = i + k; }
                Vector3 face = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]).normalized;
                for (int k = 0; k < 3; k++)
                {
                    n[i + k] = all[i + k].N == Vector3.zero ? face : all[i + k].N;
                    Vector3 c = all[i + k].Worn;
                    worn[i + k] = new Vector4(c.x, c.y, c.z, 2f);
                }
            }
            var m = new Mesh { name = name, indexFormat = all.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(3, worn);
            m.SetTriangles(t, 0);
            return m;
        }

        internal static int Stable(string s) { uint h = 2166136261u; foreach (char c in s) h = unchecked((h ^ c) * 16777619u); return (int)(h & 0x3FFFFFF); }

        // ---------------------------------------------------------------- which one it shows

        static int Seeds(Shape s) => s.Count >= 12 ? 3 : s.Count >= 3 ? 2 : 1;

        /// <summary>Put on every thing what it should be showing now. Hits are tested on the mesh that is drawn, so they follow.</summary>
        static void Refresh()
        {
            bool any = false;
            crowds.Clear();
            foreach (Slot s in slots)
            {
                if (s.F == null || s.Was == null) continue;
                Mesh want = s.Was;
                if (on && !s.Of.Moves)
                {
                    if (s.Key != null && !Shows(s.Key)) s.Fitted = false;
                    if (!s.Fitted) Fit(s);
                    if (s.Key != null && Shows(s.Key)) want = Look(s.Key)?.Worn ?? s.Was;
                }
                Mesh now = s.F.sharedMesh;
                if (now == want) continue;
                // Someone else has given it another mesh: theirs to take back.
                if (now != s.Was && !(now != null && now.name.EndsWith("(worn)"))) continue;
                s.F.sharedMesh = want;
                Vary(s.F.GetComponent<MeshRenderer>(), want == s.Was ? -1 : Stable(s.Key) + s.Turn * 131);
                any = true;
            }
            crowds.Clear();
            corners.Clear();
            any |= Statues.Refresh();
            if (any) Solid.Again();
        }

        /// <summary>Which copy this one takes: the first in its turn that may be shown and bites nowhere that another part rests on it.</summary>
        static void Fit(Slot s)
        {
            s.Key = null;
            int n = Mathf.Max(3, Seeds(s.Of));
            for (int i = 0; i < n; i++)
            {
                string key = s.Of.Name + ".s" + ((s.Turn + i) % n + 1);
                if (!Shows(key)) continue;
                Pair p = Look(key);
                if (p?.Worn == null || !Shows(key) || Holds(s, p)) continue;
                s.Key = key;
                s.Fitted = true;
                return;
            }
        }

        sealed class Neighbour { public Matrix4x4 How; public Mesh Mesh; public Vector3 At; public float R; public MeshFilter F; }
        static readonly Dictionary<Scenic, List<Neighbour>> crowds = new Dictionary<Scenic, List<Neighbour>>();
        static readonly Dictionary<Mesh, (Vector3[] V, int[] T)> corners = new Dictionary<Mesh, (Vector3[], int[])>();

        static Matrix4x4 Stands(Scenic place, Scenic.Item it, Transform t) => Matrix4x4.TRS(it.Pos, place.Rests(it), it.T.localScale) * it.T.worldToLocalMatrix * t.localToWorldMatrix;

        /// <summary>Would a bite open where some other part of the place, a lamp, a beam or a block standing on it, touches this one?</summary>
        static bool Holds(Slot s, Pair p)
        {
            if (!crowds.TryGetValue(s.Place, out var crowd))
            {
                crowds[s.Place] = crowd = new List<Neighbour>();
                foreach (Scenic.Item it in s.Place.Streamed)
                {
                    if (it.T == null) continue;
                    foreach (MeshFilter f in it.T.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (f.sharedMesh == null) continue;
                        Matrix4x4 how = Stands(s.Place, it, f.transform);
                        Bounds b = f.sharedMesh.bounds;
                        Vector3 e = b.extents;
                        crowd.Add(new Neighbour { How = how, Mesh = f.sharedMesh, F = f, At = how.MultiplyPoint3x4(b.center), R = how.MultiplyVector(new Vector3(e.x, 0f, 0f)).magnitude + how.MultiplyVector(new Vector3(0f, e.y, 0f)).magnitude + how.MultiplyVector(new Vector3(0f, 0f, e.z)).magnitude });
                    }
                }
            }
            Neighbour me = crowd.Find(o => o.F == s.F);
            if (me == null) return true;
            Matrix4x4 mine = Matrix4x4.Scale(p.Size) * me.How.inverse;
            foreach (Neighbour o in crowd)
            {
                if (o.F == s.F || (o.At - me.At).sqrMagnitude > (o.R + me.R + 0.5f) * (o.R + me.R + 0.5f)) continue;
                if (!o.Mesh.isReadable) return true;
                Matrix4x4 to = mine * o.How;
                // Its box, seen from here, against each bite.
                Bounds b = o.Mesh.bounds;
                Vector3 c = to.MultiplyPoint3x4(b.center), x = to.GetColumn(0) * b.extents.x, y = to.GetColumn(1) * b.extents.y, z = to.GetColumn(2) * b.extents.z;
                var half = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
                foreach (Chisel.Bite bite in p.Bites)
                {
                    float r = Mathf.Sqrt(bite.Long * bite.Long + bite.Wide * bite.Wide) + bite.Deep + 0.2f;
                    Vector3 d = bite.At - c;
                    if (Mathf.Abs(d.x) > half.x + r || Mathf.Abs(d.y) > half.y + r || Mathf.Abs(d.z) > half.z + r) continue;
                    if (!corners.TryGetValue(o.Mesh, out var k)) corners[o.Mesh] = k = (o.Mesh.vertices, o.Mesh.triangles);
                    if (k.T.Length > 18000) return true;
                    for (int i = 0; i < k.T.Length; i += 3)
                        if (SmatterBody.Comes(bite, to.MultiplyPoint3x4(k.V[k.T[i]]), to.MultiplyPoint3x4(k.V[k.T[i + 1]]), to.MultiplyPoint3x4(k.V[k.T[i + 2]]))) return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- does it stand still?

        /// <summary>
        /// Each frame a few of the things that wear are looked at. Anything that has turned or shifted by itself is a moving part after
        /// all: every one of its kind gets its original back and is left alone from then on.
        /// </summary>
        internal static void Watch(Scenic place, float dt)
        {
            Statues.Watch(place);
            int n = slots.Count;
            if (n == 0) return;
            for (int i = Watchful ? n : Mathf.Min(12, n); i > 0; i--)
            {
                looking = (looking + 1) % n;
                Slot s = slots[looking];
                if (s.Place != place || s.F == null || s.Of.Moves || s.It.T == null || !s.It.T.gameObject.activeInHierarchy) continue;
                if (!Watchful && s.F.sharedMesh == s.Was) continue;
                Quaternion turn = s.It.T.rotation, against = Quaternion.Inverse(turn), lie = against * s.T.rotation, stood = Quaternion.Inverse(place.Aim0(s.It)) * s.It.T.localRotation;
                Vector3 at = against * (s.T.position - s.It.T.position), off = s.It.T.localPosition - place.Where(s.It);
                bool same = Near(lie, s.Lie) && Near(stood, s.Stood) && (at - s.At).sqrMagnitude < 0.0004f && off.sqrMagnitude < 0.0025f;
                // Just met, or come round again to stand somewhere else.
                if (!s.Known || s.It.Pos.z > s.Z + 50f) { s.Known = true; s.Lie = lie; s.Stood = stood; s.At = at; same = true; }
                else if (same) s.Of.Watched += dt;
                s.Z = s.It.Pos.z;
                if (same) continue;
                s.Of.Moves = true;
                Debug.Log($"[StarGyre] smatter: {s.Of.Name} moves in {place.GetType().Name}, so it is left as it was");
                Refresh();
                return;
            }
        }
        static bool Near(Quaternion a, Quaternion b) => Mathf.Abs(Quaternion.Dot(a, b)) > 0.99998f;

        // ---------------------------------------------------------------- drawing up the list

        /// <summary>
        /// Choose what is worth reviewing from every place seen so far: what stands about most, spread over the places, and only what was
        /// watched for a while and never moved. New keys go on the list as not reviewed. What was judged before stays as it was.
        /// </summary>
        internal static void DrawUp(float watched)
        {
            Load();
            // What a place repeats by the dozen comes first.
            foreach (var (key, stage, at) in Statues.All()) { if (Look(key)?.Worn == null) continue; if (!entries.TryGetValue(key, out Entry e)) entries[key] = e = new Entry { key = key }; e.stage = stage; e.place = at; }
            var left = new List<Shape>();
            foreach (Shape s in shapes.Values) if (!s.Moves && s.Watched >= watched && s.Mesh != null) left.Add(s);
            left.Sort((a, b) => a.Weight != b.Weight ? b.Weight.CompareTo(a.Weight) : string.CompareOrdinal(a.Name, b.Name));
            var has = new Dictionary<string, int>();
            for (int round = 0; round < 4; round++)
                while (entries.Count < Most)
                {
                    Shape best = null;
                    int gain = 0;
                    foreach (Shape s in left)
                    {
                        int g = 0;
                        foreach (string p in s.Places) if ((has.TryGetValue(p, out int k) ? k : 0) <= round) g++;
                        if (g > gain) { gain = g; best = s; }
                    }
                    if (best == null) break;
                    left.Remove(best);
                    bool any = false;
                    for (int i = 1; i <= Seeds(best) && entries.Count < Most; i++)
                    {
                        string key = best.Name + ".s" + i;
                        if (Look(key)?.Worn == null) continue;
                        any = true;
                        if (!entries.TryGetValue(key, out Entry e)) entries[key] = e = new Entry { key = key };
                        e.stage = best.Stage;
                        e.place = string.Join(" ", best.Places);
                    }
                    if (any) foreach (string p in best.Places) has[p] = (has.TryGetValue(p, out int k) ? k : 0) + 1;
                }
        }

        internal static string Tally() { int moving = 0; foreach (Shape s in shapes.Values) if (s.Moves) moving++; return string.Format(CultureInfo.InvariantCulture, "{0} shapes seen, {1} of them move, {2} keys on the list", shapes.Count, moving, entries.Count); }
    }
}

namespace StarGyre
{
    public abstract partial class Scenic
    {
        /// <summary>How a streamed thing is turned by the rail where it is now (RSG-T299): nothing for most, along the rail for what is aimed.</summary>
        internal virtual Quaternion Aim0(Item it) => Quaternion.identity;
        /// <summary>The turn it stands with; one that is aimed is only turned once it is under way.</summary>
        internal virtual Quaternion Rests(Item it) => it.T.localRotation;
        internal Vector3 Where(Item it) => it.Pos + Rail.Bend(Mathf.Min(it.Pos.z, 200f));
        internal Theme Air0 => Rail.CurrentTheme;

        /// <summary>A place is laid out the same way every time, so that what was approved is what is seen.</summary>
        void BuildSteady()
        {
            UnityEngine.Random.State was = UnityEngine.Random.state;
            UnityEngine.Random.InitState(Smatter.Stable(GetType().Name));
            try { Build(); } finally { UnityEngine.Random.state = was; }
            Smatter.Wear(this);
        }
    }
}
