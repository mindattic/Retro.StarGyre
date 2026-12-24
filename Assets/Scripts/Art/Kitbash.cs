using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Pieces new machines and creatures together from ready-made parts (RSG-T196): some 300 hull blocks, engines, wings, guns,
    /// turrets, station modules and insects, by the names in docs/BOSS_PARTS.md:
    /// <code>Kitbash.Of("Bridge_Cockpit").Wide(5f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, Yellow).Put(cab, at, new Vector3(0f, 180f, 0f));</code>
    /// Every part has its nose along +z. What Put returns is unscaled and has its origin at the pivot, so it can be turned like
    /// a joint and hung with more parts. They are licensed files, brought in by tools/import-fleet.py and never committed;
    /// without them each name gives a part of the same size and kind, made in code.
    /// </summary>
    public static class Kitbash
    {
        sealed class Raw
        {
            public Vector3[] V, N;
            public Vector2[] Uv;
            public int[] T;
            public string Coat;         // where its paint is; null for one made here
            public Raw Trim;            // the darker metal of one made here
        }

        sealed class Entry { public Vector3 Size; public string Kind; }

        static Dictionary<string, Raw> parts;
        static Dictionary<string, Entry> known;
        static readonly Dictionary<string, Raw> stand = new Dictionary<string, Raw>();
        static readonly Dictionary<string, Material> coats = new Dictionary<string, Material>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>Whether the real parts are on this machine. -plainParts shows what it looks like without them.</summary>
        public static bool Real { get { Read(); return parts.Count > 0; } }

        public static bool Knows(string name) { Read(); return known.ContainsKey(name); }

        static void Read()
        {
            if (parts != null) return;
            parts = new Dictionary<string, Raw>();
            known = new Dictionary<string, Entry>();
            foreach (string line in Resources.Load<TextAsset>("Parts/catalogue").text.Split('\n'))
            {
                string[] c = line.Trim().Split('|');
                if (c.Length < 5) continue;
                float F(int i) => float.Parse(c[i], CultureInfo.InvariantCulture);
                known[c[0]] = new Entry { Size = new Vector3(F(1), F(2), F(3)), Kind = c[4] };
            }
            var list = Resources.Load<TextAsset>("Parts/parts");
            if (list == null || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-plainParts") >= 0) { Debug.Log("[StarGyre] no boss parts imported: made in code"); return; }
            foreach (string line in list.text.Split('\n'))
            {
                string[] c = line.Trim().Split('|');
                if (c.Length < 3) continue;
                var set = Resources.Load<GameObject>("Parts/" + c[0]);
                if (set == null) { Debug.LogWarning("[StarGyre] boss parts missing: " + c[0]); continue; }
                foreach (MeshFilter f in set.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh m = f.sharedMesh;
                    Matrix4x4 at = f.transform.localToWorldMatrix;
                    var raw = new Raw { V = m.vertices, N = m.normals, Uv = m.uv, T = m.triangles, Coat = c[1] };
                    for (int i = 0; i < raw.V.Length; i++) { raw.V[i] = at.MultiplyVector(raw.V[i]); raw.N[i] = at.MultiplyVector(raw.N[i]).normalized; }
                    parts[c[2] + f.name] = raw;
                }
            }
        }

        static Raw Find(string name)
        {
            Read();
            if (parts.TryGetValue(name, out Raw r)) return r;
            if (stand.TryGetValue(name, out r)) return r;
            if (!known.TryGetValue(name, out Entry e)) { Debug.LogError("[StarGyre] no boss part called " + name + " (docs/BOSS_PARTS.md)"); e = new Entry { Size = Vector3.one, Kind = "hull" }; }
            return stand[name] = MadeHere(name, e.Kind, e.Size);
        }

        public static Job Of(string name) => new Job { Name = name, Stretch = Vector3.one, Livery = Livery.Grey, Tint = Color.white, Lights = 1.2f };

        /// <summary>What is to be done to one part. Each call returns a changed copy, so a half-made one can be kept and used again.</summary>
        public struct Job
        {
            internal string Name;
            internal Vector3 Stretch, Hub, CutA, CutB;
            internal float Size, AtA, AtB, Lights;
            internal int Along;         // what Size measures: 0 the longest side, 1 x, 2 y, 3 z, 4 all three
            internal bool Flip;
            internal Livery Livery;
            internal Color Tint;
            internal Material Skin;

            /// <summary>Its longest side comes out this long; Wide, Tall and Deep set it by x, y or z. Proportions are kept.</summary>
            public Job Fit(float metres) { Job j = this; j.Size = metres; j.Along = 0; return j; }
            public Job Wide(float metres) { Job j = this; j.Size = metres; j.Along = 1; return j; }
            public Job Tall(float metres) { Job j = this; j.Size = metres; j.Along = 2; return j; }
            public Job Deep(float metres) { Job j = this; j.Size = metres; j.Along = 3; return j; }
            /// <summary>Fills a box exactly, out of proportion if need be.</summary>
            public Job Fill(float x, float y, float z) { Job j = this; j.Stretch = new Vector3(x, y, z); j.Along = 4; return j; }
            /// <summary>Longer or thinner than it was, before it is sized.</summary>
            public Job Pull(float x, float y, float z) { Job j = this; j.Stretch = new Vector3(x, y, z); return j; }
            /// <summary>Where its origin goes, -1 to 1 across its box: (0, 0, -1) is the middle of its back end. The joint it turns on.</summary>
            public Job Pivot(float x, float y, float z) { Job j = this; j.Hub = new Vector3(x, y, z); return j; }
            /// <summary>Left hand for right: turned over across x.</summary>
            public Job Mirror(bool yes = true) { Job j = this; j.Flip = yes; return j; }
            /// <summary>Keep what lies beyond a plane facing this way, at -1 to 1 across its box, and close the wound: Cut(Vector3.up, 0f)
            /// keeps the top half. Twice at most. Sizes and pivot are of what is left.</summary>
            public Job Cut(Vector3 keep, float at) { Job j = this; if (j.CutA == Vector3.zero) { j.CutA = keep; j.AtA = at; } else { j.CutB = keep; j.AtB = at; } return j; }
            /// <summary>Its own paint in one of three liveries, tinted, its windows and vents lit this brightly (0 is dead).</summary>
            public Job Paint(Livery livery, Color tint, float lights = 1.2f) { Job j = this; j.Livery = livery; j.Tint = tint; j.Lights = lights; j.Skin = null; return j; }
            /// <summary>Another material altogether: a Skins surface needs no UVs, so any will do.</summary>
            public Job Coat(Material m) { Job j = this; j.Skin = m; return j; }

            /// <summary>Make it, on a node, there.</summary>
            public Transform Put(Transform on, Vector3 at = default, Vector3 degrees = default)
            {
                Raw raw = Find(Name);
                Job j = this;
                string key = string.Format(CultureInfo.InvariantCulture, "part {0} {1} {2} {3} {4} {5} {6} {7} {8} {9}", Name, Stretch, Hub.ToString("F3"), CutA, AtA, CutB, AtB, Size, Along, Flip);
                Material coat = Skin != null ? Skin : raw.Coat != null ? CoatOf(raw.Coat, Livery, Tint, Lights) : Plain(Livery, Tint, 1f);
                Transform t = MeshKit.Child(on, Name, MeshKit.Keep(key, () => Bake(raw, raw, j)), coat, at, degrees).transform;
                if (raw.Trim != null) MeshKit.Child(t, "Trim", MeshKit.Keep(key + " trim", () => Bake(raw.Trim, raw, j)), Skin != null ? Skin : Plain(Livery, Tint, 0.34f), Vector3.zero, Vector3.zero);
                return t;
            }
        }

        /// <summary>Its size in the maker's units, x, y, z: for working out a stretch.</summary>
        public static Vector3 SizeOf(string name) { Read(); return known.TryGetValue(name, out Entry e) ? e.Size : Vector3.one; }

        // ---------------------------------------------------------------- cutting and sizing

        static Mesh Bake(Raw raw, Raw whole, Job j)
        {
            Bounds all = BoundsOf(whole.V);
            Raw r = raw, main = whole;
            if (j.CutA != Vector3.zero) { r = Slice(r, all, j.CutA, j.AtA); main = raw == whole ? r : Slice(main, all, j.CutA, j.AtA); }
            if (j.CutB != Vector3.zero) { r = Slice(r, all, j.CutB, j.AtB); main = raw == whole ? r : Slice(main, all, j.CutB, j.AtB); }
            Bounds b = BoundsOf(main.V);
            Vector3 s = b.size, k = j.Stretch;
            if (j.Along == 4) k = new Vector3(k.x / Mathf.Max(0.001f, s.x), k.y / Mathf.Max(0.001f, s.y), k.z / Mathf.Max(0.001f, s.z));
            else
            {
                Vector3 pulled = Vector3.Scale(s, k);
                float was = j.Along == 1 ? pulled.x : j.Along == 2 ? pulled.y : j.Along == 3 ? pulled.z : Mathf.Max(pulled.x, Mathf.Max(pulled.y, pulled.z));
                if (j.Size > 0f) k *= j.Size / Mathf.Max(0.001f, was);
            }
            if (j.Flip) k.x = -k.x;
            Vector3 hub = b.center + Vector3.Scale(b.extents, new Vector3(j.Flip ? -j.Hub.x : j.Hub.x, j.Hub.y, j.Hub.z));
            var v = new Vector3[r.V.Length];
            var n = new Vector3[r.V.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = Vector3.Scale(r.V[i] - hub, k);
                n[i] = new Vector3(r.N[i].x / k.x, r.N[i].y / k.y, r.N[i].z / k.z).normalized;
            }
            int[] t = r.T;
            if (j.Flip)
            {
                t = (int[])t.Clone();
                for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            var m = new Mesh { name = j.Name };
            m.vertices = v; m.normals = n;
            if (r.Uv != null && r.Uv.Length == v.Length) m.uv = r.Uv;
            m.triangles = t;
            m.RecalculateBounds();
            return m;
        }

        static Bounds BoundsOf(Vector3[] v)
        {
            if (v.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            var b = new Bounds(v[0], Vector3.zero);
            foreach (Vector3 p in v) b.Encapsulate(p);
            return b;
        }

        static Raw Slice(Raw r, Bounds all, Vector3 keep, float at)
        {
            keep.Normalize();
            float edge = Vector3.Dot(all.center, keep) + at * (Mathf.Abs(keep.x) * all.extents.x + Mathf.Abs(keep.y) * all.extents.y + Mathf.Abs(keep.z) * all.extents.z);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var rim = new List<Vector3>();
            Vector2 rimUv = Vector2.zero;
            bool hasUv = r.Uv != null && r.Uv.Length == r.V.Length;
            var pv = new List<Vector3>(4); var pn = new List<Vector3>(4); var pu = new List<Vector2>(4);
            for (int i = 0; i < r.T.Length; i += 3)
            {
                pv.Clear(); pn.Clear(); pu.Clear();
                int cuts = 0;
                for (int c = 0; c < 3; c++)
                {
                    int a = r.T[i + c], b = r.T[i + (c + 1) % 3];
                    float da = Vector3.Dot(r.V[a], keep) - edge, db = Vector3.Dot(r.V[b], keep) - edge;
                    if (da >= 0f) { pv.Add(r.V[a]); pn.Add(r.N[a]); pu.Add(hasUv ? r.Uv[a] : Vector2.zero); }
                    if (da >= 0f == db >= 0f) continue;
                    float f = da / (da - db);
                    pv.Add(Vector3.Lerp(r.V[a], r.V[b], f)); pn.Add(Vector3.Lerp(r.N[a], r.N[b], f).normalized); pu.Add(hasUv ? Vector2.Lerp(r.Uv[a], r.Uv[b], f) : Vector2.zero);
                    rim.Add(pv[pv.Count - 1]); rimUv = pu[pu.Count - 1];
                    cuts++;
                }
                if (cuts == 1) rim.RemoveAt(rim.Count - 1);     // it only touched a corner
                for (int c = 1; c + 1 < pv.Count; c++)
                    foreach (int q in new[] { 0, c, c + 1 }) { t.Add(v.Count); v.Add(pv[q]); n.Add(pn[q]); uv.Add(pu[q]); }
            }
            Vector3 mid = Vector3.zero;
            foreach (Vector3 p in rim) mid += p / rim.Count;
            for (int i = 0; i + 1 < rim.Count; i += 2)
            {
                bool turn = Vector3.Dot(Vector3.Cross(rim[i] - mid, rim[i + 1] - mid), keep) > 0f;
                foreach (Vector3 p in new[] { mid, rim[turn ? i + 1 : i], rim[turn ? i : i + 1] }) { t.Add(v.Count); v.Add(p); n.Add(-keep); uv.Add(rimUv); }
            }
            return new Raw { V = v.ToArray(), N = n.ToArray(), Uv = uv.ToArray(), T = t.ToArray(), Coat = r.Coat };
        }

        /// <summary>
        /// A part taken to bits where its mesh isn't joined: an insect's wings, legs and jaws, a turret's barrels. Longest side of the
        /// whole is fit; the biggest piece comes first and the rest hang on it, each with its origin where it meets that piece, so it
        /// can be turned there. Pieces smaller than least (a share of the whole) stay on the first.
        /// </summary>
        public static Transform[] Loose(string name, Transform on, float fit, Livery livery, Color tint, float lights = 1.2f, float least = 0.12f)
        {
            Raw r = Find(name);
            Bounds all = BoundsOf(r.V);
            float k = fit / Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z));
            // Corners in the same place are the same corner, however many times the model lists it.
            var at = new Dictionary<Vector3Int, int>();
            var boss = new int[r.V.Length];
            int Top(int i) { while (boss[i] != i) i = boss[i] = boss[boss[i]]; return i; }
            for (int i = 0; i < boss.Length; i++)
            {
                boss[i] = i;
                Vector3 p = (r.V[i] - all.min) / all.size.magnitude * 20000f;
                var cell = new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
                if (at.TryGetValue(cell, out int j)) boss[i] = Top(j); else at[cell] = i;
            }
            for (int i = 0; i < r.T.Length; i += 3) { boss[Top(r.T[i + 1])] = Top(r.T[i]); boss[Top(r.T[i + 2])] = Top(r.T[i]); }
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < r.T.Length; i++)
            {
                int top = Top(r.T[i]);
                if (!groups.TryGetValue(top, out List<int> g)) groups[top] = g = new List<int>();
                g.Add(r.T[i]);
            }
            float Volume(List<int> g) { Vector3 s = Box(r, g).size; return (s.x + 0.01f) * (s.y + 0.01f) * (s.z + 0.01f); }
            float Longest(List<int> g) { Vector3 s = Box(r, g).size; return Mathf.Max(s.x, Mathf.Max(s.y, s.z)); }
            var order = new List<List<int>>(groups.Values);
            order.Sort((a, b) => Volume(b).CompareTo(Volume(a)));
            float whole = Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z));
            for (int i = order.Count - 1; i > 0; i--) if (Longest(order[i]) < whole * least) { order[0].AddRange(order[i]); order.RemoveAt(i); }
            Material coat = r.Coat != null ? CoatOf(r.Coat, livery, tint, lights) : Plain(livery, tint, 1f);
            var made = new Transform[order.Count];
            Vector3 middle = Box(r, order[0]).center;
            for (int i = 0; i < made.Length; i++)
            {
                Vector3 hub = middle;
                if (i > 0)
                {
                    float best = float.MaxValue;
                    foreach (int q in order[i]) { float d = (r.V[q] - middle).sqrMagnitude; if (d < best) { best = d; hub = r.V[q]; } }
                }
                List<int> g = order[i];
                Mesh m = MeshKit.Keep($"loose {name} {fit} {least} {i}", () =>
                {
                    var v = new Vector3[g.Count]; var n = new Vector3[g.Count]; var uv = new Vector2[g.Count]; var t = new int[g.Count];
                    for (int q = 0; q < g.Count; q++) { v[q] = (r.V[g[q]] - hub) * k; n[q] = r.N[g[q]]; if (r.Uv != null && r.Uv.Length > 0) uv[q] = r.Uv[g[q]]; t[q] = q; }
                    var mesh = new Mesh { name = name + i, vertices = v, normals = n, uv = uv, triangles = t };
                    mesh.RecalculateBounds();
                    return mesh;
                });
                made[i] = MeshKit.Child(i == 0 ? on : made[0], name + " " + i, m, coat, i == 0 ? Vector3.zero : (hub - middle) * k, Vector3.zero).transform;
            }
            return made;
        }

        static Bounds Box(Raw r, List<int> g)
        {
            var b = new Bounds(r.V[g[0]], Vector3.zero);
            foreach (int i in g) b.Encapsulate(r.V[i]);
            return b;
        }

        /// <summary>
        /// Weld everything under a node that will never move against it into one mesh a material, so a body of a hundred parts
        /// draws as three or four. Nodes in keep, and all on them, are left alone: joints, lamps, anything that turns.
        /// </summary>
        public static void Join(Transform root, params Transform[] keep)
        {
            var by = new Dictionary<Material, List<MeshRenderer>>();
            void Walk(Transform t)
            {
                foreach (Transform c in t) if (c.gameObject.activeSelf && System.Array.IndexOf(keep, c) < 0) Walk(c);
                var r = t.GetComponent<MeshRenderer>();
                if (r == null || !t.GetComponent<MeshFilter>().sharedMesh.isReadable) return;
                if (!by.TryGetValue(r.sharedMaterial, out List<MeshRenderer> l)) by[r.sharedMaterial] = l = new List<MeshRenderer>();
                l.Add(r);
            }
            Walk(root);
            foreach (KeyValuePair<Material, List<MeshRenderer>> kv in by)
            {
                if (kv.Value.Count < 2) continue;
                var c = new CombineInstance[kv.Value.Count];
                for (int i = 0; i < c.Length; i++) c[i] = new CombineInstance { mesh = kv.Value[i].GetComponent<MeshFilter>().sharedMesh, transform = root.worldToLocalMatrix * kv.Value[i].transform.localToWorldMatrix };
                var m = new Mesh { name = "joined", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.CombineMeshes(c, true, true);
                foreach (MeshRenderer r in kv.Value) { Object.DestroyImmediate(r.GetComponent<MeshFilter>()); Object.DestroyImmediate(r); }
                MeshKit.Child(root, "Joined", m, kv.Key, Vector3.zero, Vector3.zero);
            }
        }

        // ---------------------------------------------------------------- paint

        static Material CoatOf(string at, Livery livery, Color tint, float lights)
        {
            string key = $"{at}{livery} {tint} {lights}";
            if (coats.TryGetValue(key, out Material m) && m != null) return m;
            var paint = Resources.Load<Texture2D>(at + livery);
            var glow = lights > 0f ? Resources.Load<Texture2D>(at + "Glow") : null;
            if (paint == null) Debug.LogWarning("[StarGyre] boss part paint missing: " + at + livery);
            m = new Material(Look.Lit(Color.white, 0.5f)) { name = "part-" + key };
            m.SetTexture("_BaseMap", paint);
            m.SetColor(BaseColor, new Color(tint.r * 2.1f, tint.g * 2.1f, tint.b * 2.1f));
            m.SetTexture("_EmissionMap", glow);
            m.SetColor(EmissionColor, glow == null ? Color.black : Color.white * lights);
            coats[key] = m;
            return m;
        }

        static Material Plain(Livery livery, Color tint, float shade)
        {
            Color c = (livery == Livery.Red ? new Color(0.62f, 0.13f, 0.1f) : livery == Livery.Blue ? new Color(0.16f, 0.27f, 0.55f) : new Color(0.44f, 0.45f, 0.48f)) * tint * shade;
            c.a = 1f;
            return Skins.Of(Surface.Plate, c, 1.6f, 0.05f);
        }

        // ---------------------------------------------------------------- the stand-ins

        static Raw FromMesh(Mesh m) => new Raw { V = m.vertices, N = m.normals, Uv = null, T = m.triangles };

        /// <summary>A part of this kind and size made in code, in two metals: chamfered, ribbed and bolted, never a bare block.</summary>
        static Raw MadeHere(string name, string kind, Vector3 s)
        {
            var body = new List<(Mesh, Matrix4x4)>();
            var trim = new List<(Mesh, Matrix4x4)>();
            string id = "stand " + name;
            float x = s.x, y = s.y, z = s.z, least = Mathf.Min(x, Mathf.Min(y, z));
            // Turned things are made along z and laid along their own long (or, for a flat one, short) axis.
            Quaternion lay = Quaternion.identity;
            float len = z, wide = Mathf.Max(x, y);
            if (kind == "tube" || kind == "dish" || kind == "ring" || kind == "gun" || kind == "truss")
            {
                float xy = Mathf.Abs(x - y), yz = Mathf.Abs(y - z), zx = Mathf.Abs(z - x);
                if (yz < xy && yz < zx) { lay = Quaternion.Euler(0f, 90f, 0f); len = x; wide = (y + z) * 0.5f; }
                else if (zx < xy && zx < yz) { lay = Quaternion.Euler(-90f, 0f, 0f); len = y; wide = (x + z) * 0.5f; }
                else wide = (x + y) * 0.5f;
            }
            float r = wide * 0.5f, h = len * 0.5f;
            Matrix4x4 L(float px, float py, float pz, Quaternion? q = null) => Matrix4x4.Rotate(lay) * Matrix4x4.TRS(new Vector3(px, py, pz), q ?? Quaternion.identity, Vector3.one);
            switch (kind)
            {
                case "tube":
                    body.Add((Foundry.Lathe(id + "a", 16, V(-h, 0f), V(-h, r * 0.62f), V(-h * 0.86f, r * 0.8f), V(-h * 0.4f, r * 0.96f), V(h * 0.45f, r * 0.96f), V(h * 0.72f, r * 0.82f), V(h, r * 0.78f), V(h, r * 0.6f), V(h * 0.7f, r * 0.5f), V(h * 0.7f, 0f)), L(0f, 0f, 0f)));
                    for (int i = 0; i < 4; i++) { float at = h * (-0.62f + i * 0.36f); trim.Add((Foundry.Lathe(id + "b", 16, V(-h * 0.05f, r * 0.7f), V(-h * 0.05f, r), V(h * 0.05f, r), V(h * 0.05f, r * 0.7f)), L(0f, 0f, at))); }
                    for (int i = 0; i < 6; i++) { float a = i * 60f; trim.Add((MeshKit.Box(new Vector3(r * 0.2f, r * 0.16f, h * 0.7f)), Matrix4x4.Rotate(lay) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, a)) * Foundry.At(0f, r * 0.93f, 0f))); }
                    break;
                case "gun":
                    body.Add((Foundry.Hull(id + "a", new Foundry.Rib(-h, wide * 0.7f, wide * 0.7f, wide * 0.16f), new Foundry.Rib(-h * 0.8f, wide, wide, wide * 0.2f), new Foundry.Rib(-h * 0.1f, wide, wide * 0.9f, wide * 0.2f), new Foundry.Rib(h * 0.05f, wide * 0.6f, wide * 0.6f, wide * 0.18f)), L(0f, 0f, 0f)));
                    trim.Add((Foundry.Lathe(id + "b", 10, V(-h * 0.1f, 0f), V(-h * 0.1f, r * 0.5f), V(h * 0.7f, r * 0.36f), V(h * 0.72f, r * 0.62f), V(h, r * 0.58f), V(h, r * 0.3f), V(h * 0.72f, r * 0.24f), V(h * 0.72f, 0f)), L(0f, 0f, 0f)));
                    for (int i = 0; i < 3; i++) trim.Add((MeshKit.Box(new Vector3(wide * 1.02f, wide * 0.2f, h * 0.08f)), L(0f, 0f, h * (-0.7f + i * 0.2f))));
                    break;
                case "dish":
                    body.Add((Foundry.Lathe(id + "a", 20, V(-h, 0f), V(-h, r * 0.9f), V(-h * 0.3f, r), V(h * 0.4f, r), V(h, r * 0.84f), V(h * 0.5f, r * 0.6f), V(h * 0.5f, r * 0.34f), V(h, r * 0.26f), V(h, 0f)), L(0f, 0f, 0f)));
                    for (int i = 0; i < 8; i++) trim.Add((MeshKit.Box(new Vector3(r * 0.16f, r * 0.3f, len * 0.5f)), Matrix4x4.Rotate(lay) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, i * 45f)) * Foundry.At(0f, r * 0.8f, h * 0.4f)));
                    break;
                case "ring":
                    body.Add((Foundry.Lathe(id + "a", 24, V(-h, r * 0.78f), V(-h * 0.8f, r * 0.92f), V(0f, r), V(h * 0.8f, r * 0.92f), V(h, r * 0.78f), V(0f, r * 0.72f), V(-h, r * 0.78f)), L(0f, 0f, 0f)));
                    for (int i = 0; i < 12; i++) trim.Add((MeshKit.Box(new Vector3(r * 0.2f, r * 0.26f, len)), Matrix4x4.Rotate(lay) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, i * 30f)) * Foundry.At(0f, r * 0.86f, 0f)));
                    break;
                case "truss":
                    for (int i = 0; i < 4; i++) body.Add((MeshKit.Box(new Vector3(wide * 0.2f, wide * 0.2f, len)), L((i & 1) * wide * 0.8f - wide * 0.4f, (i >> 1) * wide * 0.8f - wide * 0.4f, 0f)));
                    int bays = Mathf.Clamp(Mathf.RoundToInt(len / wide), 2, 8);
                    for (int i = 0; i < bays; i++)
                    {
                        float at = -h + len * (i + 0.5f) / bays, lean = Mathf.Atan2(len / bays, wide) * Mathf.Rad2Deg * (i % 2 == 0 ? 1f : -1f);
                        for (int f = 0; f < 4; f++) trim.Add((MeshKit.Box(new Vector3(Mathf.Sqrt(wide * wide + len * len / bays / bays) * 0.9f, wide * 0.1f, wide * 0.1f)), Matrix4x4.Rotate(lay) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, f * 90f)) * Matrix4x4.TRS(new Vector3(0f, wide * 0.42f, at), Quaternion.Euler(0f, lean, 0f), Vector3.one)));
                    }
                    trim.Add((Foundry.Hull(id + "j", new Foundry.Rib(-h, wide, wide, wide * 0.2f), new Foundry.Rib(-h + wide * 0.4f, wide, wide, wide * 0.2f)), L(0f, 0f, 0f)));
                    trim.Add((Foundry.Hull(id + "k", new Foundry.Rib(h - wide * 0.4f, wide, wide, wide * 0.2f), new Foundry.Rib(h, wide, wide, wide * 0.2f)), L(0f, 0f, 0f)));
                    break;
                case "wing":
                case "pane":
                {
                    // A slab as thin as its thinnest side, tapering to the rear, with a hard edge and ribs across it.
                    bool flat = y <= x;
                    float span = flat ? x : y, thick = Mathf.Max(least, 0.02f);
                    Matrix4x4 stand = flat ? Matrix4x4.identity : Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f));
                    float far = kind == "pane" ? 1f : 0.55f;
                    body.Add((Foundry.Sheet(id + "a", 4, 6, (u, v) => new Vector3((v - 0.5f) * span, 0f, Mathf.Lerp(-z * 0.5f, Mathf.Lerp(z * 0.5f, z * (far - 0.5f), v), u)) + Vector3.down * thick * 0.5f, (u, v) => thick), stand));
                    for (int i = 0; i < 4; i++) { float at = (i + 0.5f) / 4f, deep = Mathf.Lerp(1f, far, at) * z; trim.Add((MeshKit.Box(new Vector3(span * 0.035f, thick * 1.5f, deep * 0.94f)), stand * Foundry.At((at - 0.5f) * span, 0f, -z * 0.5f + deep * 0.5f))); }
                    trim.Add((MeshKit.Box(new Vector3(span * 0.96f, thick * 1.35f, z * 0.05f)), stand * Foundry.At(0f, 0f, -z * 0.46f)));
                    break;
                }
                default:
                {
                    float c = least * 0.2f, nose = kind == "cab" ? 0.55f : 0.86f;
                    body.Add((Foundry.Hull(id + "a", new Foundry.Rib(-z * 0.5f, x * 0.86f, y * 0.86f, c), new Foundry.Rib(-z * 0.42f, x * 0.97f, y * 0.97f, c), new Foundry.Rib(z * 0.18f, x * 0.97f, y * 0.97f, c), new Foundry.Rib(z * 0.5f, x * 0.9f, y * nose, c, y * (nose - 0.97f) * 0.35f)), Matrix4x4.identity));
                    for (int i = 0; i < 4; i++) trim.Add((Foundry.Hull(id + "r" + i, new Foundry.Rib(z * (-0.4f + i * 0.17f), x, y, c), new Foundry.Rib(z * (-0.36f + i * 0.17f), x, y, c)), Matrix4x4.identity));
                    for (int e = -1; e <= 1; e += 2)
                    {
                        body.Add((Foundry.Hull(id + "p" + e, new Foundry.Rib(-z * 0.3f, x * 0.08f, y * 0.4f, c * 0.4f), new Foundry.Rib(z * 0.24f, x * 0.08f, y * 0.34f, c * 0.4f)), Foundry.At(e * x * 0.47f, -y * 0.06f, 0f)));
                        trim.Add((MeshKit.Box(new Vector3(x * 0.14f, y * 0.1f, z * 0.46f)), Foundry.At(e * x * 0.22f, y * 0.47f, -z * 0.12f)));
                    }
                    if (kind == "cab") for (int i = -2; i <= 2; i++) trim.Add((MeshKit.Box(new Vector3(x * 0.15f, y * 0.22f, z * 0.04f)), Foundry.At(i * x * 0.17f, y * 0.12f, z * 0.45f, -28f)));
                    break;
                }
            }
            Raw made = FromMesh(Foundry.Merge(id + " body", body.ToArray()));
            made.Trim = FromMesh(Foundry.Merge(id + " trim", trim.ToArray()));
            return made;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);
    }
}
