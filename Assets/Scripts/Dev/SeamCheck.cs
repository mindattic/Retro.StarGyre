using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace StarGyre
{
    /// <summary>
    /// Finds what flickers (RSG-T256). Alongside any run that flies a stage (-placeView, -autoplay, -bossOf):
    ///   -seams            look at what is drawn, every few seconds, and log "seams N: clear" or N's faults, worst first
    ///   -seamEvery S      seconds of play between looks (default 3; the first is after 1)
    ///   -seamGap M        surfaces this close fight at any distance (default 0.001 m), plus what depth cannot tell apart there
    ///   -seamSort M       see-through things whose middles are this close in distance may swap (default 0.05 m)
    ///   -seamPixels P     the smallest patch worth naming, in pixels of a 1080-line screen (default 12)
    ///   -seamMax N        the most faults listed for a stage (default 30)
    ///   -seamOnce         quit after the first stage looked at
    /// Two kinds of fault. "fight": triangles that face the same way, lie on each other and look different, one of them at
    /// least writing depth. "sort": see-through renderers of one queue, of different colour, overlapping on screen at the
    /// same distance, so which is drawn on top changes. Only what the camera could see at that moment is looked at. A mesh
    /// that can't be read is counted and left out.
    /// </summary>
    public sealed class SeamCheck : MonoBehaviour
    {
        const int Lines = 1080, Steps = 8;
        const float Parallel = 0.9998f, Thinnest = 0.001f, Cell = 0.5f, Margin = 1.25f, FrameMs = 40f;

        internal struct Dye
        {
            public int Id;                  // equal for equal colours, pattern and shader
            public bool Flat, Writes, Additive, TwoSided;
            public int Queue;
            public Color Colour;
            public string Name;
        }
        internal struct Item { public string Path; public Dye Dye; public Matrix4x4 At; }
        internal struct Tri { public Vector3 A, B, C, N, Lo, Hi; public int Item; }
        internal struct Card { public string Path; public Dye Dye; public Rect Screen; public float Away; }
        internal sealed class Shot
        {
            public readonly List<Item> Items = new List<Item>();
            public readonly List<Tri> Tris = new List<Tri>();
            public readonly List<Card> Cards = new List<Card>();
            public Vector3 Eye, Ahead;
            public float Focal;             // pixels that one metre covers from one metre away
        }
        internal struct Tune { public float Gap, Sort, Pixels, Near; public bool FloatDepth; }
        internal struct Found { public float Pixels, Away, Gap; }
        sealed class Fault { public string Kind, What; public float Pixels, Away, Gap; public int Looks, Last; }
        internal sealed class Stage
        {
            public LevelDef Level;
            public int Number, Looks;
            public readonly Dictionary<string, Found> Now = new Dictionary<string, Found>();      // this look's, by fault
            public readonly SortedSet<string> Unread = new SortedSet<string>();
        }

        readonly Dictionary<string, Fault> faults = new Dictionary<string, Fault>();
        Tune tune = new Tune { Gap = 0.001f, Sort = 0.05f, Pixels = 12f };
        float every = 3f, next;
        int most = 30;
        bool once, leaving, left;
        float asked;
        Stage stage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-seams") < 0) return;
            float F(string flag, float was)
            {
                int i = System.Array.IndexOf(args, flag);
                return i >= 0 && i + 1 < args.Length && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : was;
            }
            var go = new GameObject("SeamCheck");
            DontDestroyOnLoad(go);
            var c = go.AddComponent<SeamCheck>();
            c.every = Mathf.Max(0.1f, F("-seamEvery", c.every));
            c.tune.Gap = F("-seamGap", c.tune.Gap); c.tune.Sort = F("-seamSort", c.tune.Sort); c.tune.Pixels = F("-seamPixels", c.tune.Pixels);
            c.most = Mathf.Max(1, (int)F("-seamMax", c.most));
            c.once = System.Array.IndexOf(args, "-seamOnce") >= 0;
            Application.wantsToQuit += c.MayQuit;
        }

        // The run's own quit waits until the last stage is written down.
        bool MayQuit()
        {
            if (left || stage == null || (leaving && Time.realtimeSinceStartup - asked > 60f)) return true;
            if (!leaving) asked = Time.realtimeSinceStartup;
            leaving = true;
            return false;
        }

        IEnumerator Start()
        {
            while (true)
            {
                yield return null;
                Game g = Game.I;
                if (g == null) continue;
                bool playing = g.State == Game.Mode.Playing;
                if (stage != null && (leaving || !playing || g.Level != stage.Level))
                {
                    Report();
                    stage = null;
                    if (once) leaving = true;
                }
                if (leaving) { left = true; Application.Quit(); yield break; }
                if (!playing || g.Paused || g.Level == null || Juice.I == null || Juice.I.Cam == null || Railscape.I == null) continue;
                if (stage == null)
                {
                    stage = new Stage { Level = g.Level, Number = g.LevelIndex + 1 };
                    faults.Clear();
                    next = Time.time + 1f;
                }
                if (Time.time < next) continue;
                next = Time.time + every;
                Camera cam = Juice.I.Cam;
                tune.Near = cam.nearClipPlane;
                tune.FloatDepth = SystemInfo.usesReversedZBuffer && CoreUtils.GetDefaultDepthStencilFormat().ToString().Contains("SFloat");
                Shot shot = Take(cam, stage);
                var clock = Stopwatch.StartNew();
                yield return Find(shot, tune, stage.Now);
                Keep(stage);
                Debug.Log($"[StarGyre] seams {stage.Number}: look {stage.Looks}, {shot.Items.Count} surfaces, {shot.Tris.Count} triangles, {shot.Cards.Count} see-through, {clock.ElapsedMilliseconds} ms");
            }
        }

        // ---------------------------------------------------------------- the picture, taken in one frame

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor"), LightColor = Shader.PropertyToID("_LightColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), Pattern = Shader.PropertyToID("_Pattern");
        static readonly int DstBlend = Shader.PropertyToID("_DstBlend"), Cull = Shader.PropertyToID("_Cull"), Dim = Shader.PropertyToID("_Dim");
        readonly Dictionary<string, int> looks = new Dictionary<string, int>();
        MaterialPropertyBlock block;

        bool Read(Renderer r, Material m, out Dye look)
        {
            look = default;
            if (m == null) return false;
            string shader = m.shader.name;
            if (m.renderQueue <= (int)RenderQueue.Background || shader.EndsWith("/Veil") || shader.EndsWith("/FarShape")) return false;    // sky, and what ignores depth
            Color colour = m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
            Color glow = m.HasProperty(EmissionColor) ? m.GetColor(EmissionColor) : Color.black;
            Color light = m.HasProperty(LightColor) ? m.GetColor(LightColor) : Color.black;
            float dim = 1f;
            if (r.HasPropertyBlock())
            {
                r.GetPropertyBlock(block);
                if (block.HasColor(BaseColor)) colour = block.GetColor(BaseColor);
                if (block.HasColor(EmissionColor)) glow = block.GetColor(EmissionColor);
                if (block.HasFloat(Dim)) dim = block.GetFloat(Dim);
            }
            Texture picture = m.HasProperty(Pattern) ? m.GetTexture(Pattern) : m.HasProperty(BaseMap) ? m.GetTexture(BaseMap) : null;
            bool custom = shader.StartsWith("StarGyre/");
            bool added = shader.EndsWith("/Aurora") || shader.EndsWith("/Plasma");
            float dst = m.HasProperty(DstBlend) ? m.GetFloat(DstBlend) : 0f;
            bool blended = added || shader.EndsWith("/Mist") || dst != 0f;
            look.Writes = !blended;
            look.Additive = added || dst == (float)BlendMode.One;
            look.TwoSided = custom ? added || shader.EndsWith("/Mist") : m.HasProperty(Cull) && m.GetFloat(Cull) == 0f;
            look.Queue = m.renderQueue;
            look.Colour = colour;
            look.Flat = picture == null && (!custom || shader.EndsWith("/Mist"));
            look.Name = m.name;
            string key = $"{shader} {(picture != null ? picture.name : "")} {colour} {glow} {light} {dim:0.00} {blended}";
            if (!looks.TryGetValue(key, out look.Id)) looks[key] = look.Id = looks.Count;
            return !blended || colour.a > 0.02f;
        }

        /// <summary>Its names from the top, with the type of whatever script sits on each: where to look in the code.</summary>
        static string PathOf(Transform t)
        {
            var path = new StringBuilder();
            for (; t != null; t = t.parent)
            {
                var script = t.GetComponent<MonoBehaviour>();
                string name = t.name;
                if (script != null && script.GetType().Name != name) name += "(" + script.GetType().Name + ")";
                path.Insert(0, path.Length > 0 ? name + "/" : name);
            }
            return path.ToString();
        }

        struct Seen { public MeshRenderer R; public Mesh M; public Dye[] Looks; public Bounds B; public bool Bent, Wanted; }

        Shot Take(Camera cam, Stage into)
        {
            if (block == null) block = new MaterialPropertyBlock();
            Transform eye = cam.transform;
            var shot = new Shot { Eye = eye.position, Ahead = eye.forward, Focal = Lines * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) };
            Railscape rail = Railscape.I;
            Plane[] view = GeometryUtility.CalculateFrustumPlanes(cam);
            var seen = new List<Seen>();
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.forceRenderingOff || (cam.cullingMask & (1 << r.gameObject.layer)) == 0 || r.GetComponent<TextMesh>() != null) continue;
                Material[] mats = r.sharedMaterials;
                if (mats.Length == 0 || mats[0] == null) continue;
                Bounds b = r.bounds;
                bool bent = r is MeshRenderer && Solid.IsBent(mats[0]);
                if (bent)
                {
                    Vector3 lo = b.min, hi = b.max, one = rail.Bend(lo.z), two = rail.Bend((lo.z + hi.z) * 0.5f), three = rail.Bend(hi.z);
                    b.SetMinMax(lo + Vector3.Min(one, Vector3.Min(two, three)), hi + Vector3.Max(one, Vector3.Max(two, three)));
                }
                float nearest = Vector3.Distance(shot.Eye, b.ClosestPoint(shot.Eye));
                if (nearest > SkyDome.VeilEnd || !GeometryUtility.TestPlanesAABB(view, b)) continue;
                var mine = new Dye[mats.Length];
                bool any = false, through = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!Read(r, mats[i], out mine[i])) { mine[i].Name = null; continue; }
                    any = true;
                    through |= !mine[i].Writes;
                }
                if (!any) continue;
                if (through)
                {
                    for (int i = 0; i < mats.Length; i++)
                        if (mine[i].Name != null && !mine[i].Writes)
                        {
                            shot.Cards.Add(new Card { Path = PathOf(r.transform), Dye = mine[i], Screen = OnScreen(cam, b), Away = Vector3.Distance(shot.Eye, b.center) });
                            break;
                        }
                }
                if (!(r is MeshRenderer mr)) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                if (!f.sharedMesh.isReadable) { into.Unread.Add(f.sharedMesh.name); continue; }
                seen.Add(new Seen { R = mr, M = f.sharedMesh, Looks = mine, B = b, Bent = bent });
            }
            // Only what comes near something else can lie on it.
            seen.Sort((a, b) => a.B.min.x.CompareTo(b.B.min.x));
            for (int i = 0; i < seen.Count; i++)
            {
                Seen a = seen[i];
                Bounds box = a.B;
                box.Expand(0.1f);
                if (a.Looks.Length > 1) a.Wanted = true;
                for (int j = i + 1; j < seen.Count && seen[j].B.min.x <= box.max.x; j++)
                    if (box.Intersects(seen[j].B)) { a.Wanted = true; Seen o = seen[j]; o.Wanted = true; seen[j] = o; }
                seen[i] = a;
            }
            var meshes = new Dictionary<Mesh, (Vector3[], int[][])>();
            foreach (Seen s in seen)
            {
                if (!s.Wanted) continue;
                if (!meshes.TryGetValue(s.M, out var mesh))
                {
                    var subs = new int[s.M.subMeshCount][];
                    for (int i = 0; i < subs.Length; i++) subs[i] = s.M.GetTopology(i) == MeshTopology.Triangles ? s.M.GetTriangles(i) : System.Array.Empty<int>();
                    meshes[s.M] = mesh = (s.M.vertices, subs);
                }
                Matrix4x4 to = s.R.transform.localToWorldMatrix;
                var world = new Vector3[mesh.Item1.Length];
                for (int i = 0; i < world.Length; i++)
                {
                    Vector3 v = to.MultiplyPoint3x4(mesh.Item1[i]);
                    if (s.Bent) v += rail.Bend(v.z);
                    world[i] = v;
                }
                bool mirrored = to.determinant < 0f;
                string path = PathOf(s.R.transform);
                for (int sub = 0; sub < mesh.Item2.Length; sub++)
                {
                    Dye look = s.Looks[Mathf.Min(sub, s.Looks.Length - 1)];
                    if (look.Name == null) continue;
                    int item = shot.Items.Count;
                    shot.Items.Add(new Item { Path = path, Dye = look, At = to });
                    int[] t = mesh.Item2[sub];
                    for (int i = 0; i + 2 < t.Length; i += 3) Add(shot, item, world[t[i]], world[t[i + 1]], world[t[i + 2]], mirrored, cam);
                }
            }
            return shot;
        }

        static Rect OnScreen(Camera cam, Bounds b)
        {
            Vector2 lo = new Vector2(1f, 1f), hi = Vector2.zero;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = cam.WorldToViewportPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                if (p.z <= cam.nearClipPlane) return new Rect(0f, 0f, 1f, 1f);
                lo = Vector2.Min(lo, p);
                hi = Vector2.Max(hi, p);
            }
            lo = Vector2.Max(lo, Vector2.zero);
            hi = Vector2.Min(hi, Vector2.one);
            return new Rect(lo.x * Lines * cam.aspect, lo.y * Lines, Mathf.Max(0f, hi.x - lo.x) * Lines * cam.aspect, Mathf.Max(0f, hi.y - lo.y) * Lines);
        }

        /// <summary>Keep a triangle if the camera could see it: facing it, on screen, this side of the veil.</summary>
        internal static void Add(Shot shot, int item, Vector3 a, Vector3 b, Vector3 c, bool mirrored, Camera cam)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            float size = n.magnitude;
            if (size < 1e-6f) return;
            n /= mirrored ? -size : size;
            Vector3 mid = (a + b + c) / 3f, to = mid - shot.Eye;
            if (Vector3.Dot(n, to) >= 0f)
            {
                if (!shot.Items[item].Dye.TwoSided) return;
                n = -n;
            }
            Vector3 lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
            float reach = (hi - lo).magnitude, ahead = Vector3.Dot(to, shot.Ahead);
            if (ahead + reach < 0f || to.magnitude - reach > SkyDome.VeilEnd) return;
            if (cam != null && ahead > reach)
            {
                Vector3 v = cam.WorldToViewportPoint(mid);
                float spare = reach * shot.Focal / ahead / Lines;
                if (Mathf.Abs(v.x - 0.5f) > 0.5f * Margin + spare || Mathf.Abs(v.y - 0.5f) > 0.5f * Margin + spare) return;
            }
            float near = Mathf.Max(1f, ahead - reach);
            if (size * 0.5f * (shot.Focal / near) * (shot.Focal / near) < 0.2f) return;
            shot.Tris.Add(new Tri { A = a, B = b, C = c, N = n, Lo = lo, Hi = hi, Item = item });
        }

        // ---------------------------------------------------------------- the comparing, over as many frames as it takes

        /// <summary>How far apart two surfaces must be, this far ahead, for the depth buffer to tell which is in front.</summary>
        internal static float Tolerance(float away, in Tune tune)
        {
            float z = Mathf.Max(tune.Near, away);
            float step = tune.FloatDepth ? z * 1.2e-7f : z * z / (tune.Near * 16777216f);     // reversed float, or 24 bits
            return tune.Gap + Steps * step;
        }

        static long Key(int level, int x, int y, int z) => ((long)level << 57) ^ ((long)(x & 0x7ffff) << 38) ^ ((long)(y & 0x7ffff) << 19) ^ (long)(z & 0x7ffff);

        /// <summary>
        /// Every fault in the shot, by name, with the patch it covers. Triangles are filed in grids of cells about their own
        /// size, largest first, and each is compared with what is already filed where it lies.
        /// </summary>
        internal static IEnumerator Find(Shot shot, Tune tune, Dictionary<string, Found> found)
        {
            found.Clear();
            var clock = Stopwatch.StartNew();
            int count = shot.Tris.Count;
            var size = new int[count];
            var order = new int[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 e = shot.Tris[i].Hi - shot.Tris[i].Lo;
                float most = Mathf.Max(e.x, Mathf.Max(e.y, e.z));
                int level = 0;
                while (level < 20 && Cell * (1 << level) < most) level++;
                size[i] = level;
                order[i] = i;
            }
            System.Array.Sort(order, (a, b) => size[b] != size[a] ? size[b] - size[a] : a - b);
            var head = new Dictionary<long, int>();
            var link = new List<(int tri, int next)>();
            var levels = new List<int>();
            var poly = new List<Vector3>(12);
            var spare = new List<Vector3>(12);
            for (int k = 0; k < count; k++)
            {
                if (clock.Elapsed.TotalMilliseconds > FrameMs) { yield return null; clock.Restart(); }
                Tri a = shot.Tris[order[k]];
                int own = size[order[k]];
                if (levels.Count == 0 || levels[levels.Count - 1] != own) levels.Add(own);
                float pad = Tolerance(Vector3.Distance(shot.Eye, a.Lo) + (a.Hi - a.Lo).magnitude, tune);
                Vector3 lo = a.Lo - Vector3.one * pad, hi = a.Hi + Vector3.one * pad;
                foreach (int level in levels)
                {
                    float cell = Cell * (1 << level);
                    for (int x = Mathf.FloorToInt(lo.x / cell); x <= Mathf.FloorToInt(hi.x / cell); x++)
                        for (int y = Mathf.FloorToInt(lo.y / cell); y <= Mathf.FloorToInt(hi.y / cell); y++)
                            for (int z = Mathf.FloorToInt(lo.z / cell); z <= Mathf.FloorToInt(hi.z / cell); z++)
                            {
                                if (!head.TryGetValue(Key(level, x, y, z), out int at)) continue;
                                for (; at >= 0; at = link[at].next)
                                {
                                    Tri b = shot.Tris[link[at].tri];
                                    if (Vector3.Dot(a.N, b.N) < Parallel) continue;
                                    Vector3 from = Vector3.Max(lo, b.Lo), till = Vector3.Min(hi, b.Hi);
                                    if (from.x > till.x || from.y > till.y || from.z > till.z) continue;
                                    // Two that share several cells are compared in one of them only.
                                    if (Mathf.FloorToInt(from.x / cell) != x || Mathf.FloorToInt(from.y / cell) != y || Mathf.FloorToInt(from.z / cell) != z) continue;
                                    Compare(shot, tune, a, b, poly, spare, found);
                                }
                            }
                }
                float mine = Cell * (1 << own);
                for (int x = Mathf.FloorToInt(a.Lo.x / mine); x <= Mathf.FloorToInt(a.Hi.x / mine); x++)
                    for (int y = Mathf.FloorToInt(a.Lo.y / mine); y <= Mathf.FloorToInt(a.Hi.y / mine); y++)
                        for (int z = Mathf.FloorToInt(a.Lo.z / mine); z <= Mathf.FloorToInt(a.Hi.z / mine); z++)
                        {
                            long key = Key(own, x, y, z);
                            link.Add((order[k], head.TryGetValue(key, out int first) ? first : -1));
                            head[key] = link.Count - 1;
                        }
            }
            for (int i = 0; i < shot.Cards.Count; i++)
            {
                if (clock.Elapsed.TotalMilliseconds > FrameMs) { yield return null; clock.Restart(); }
                for (int j = i + 1; j < shot.Cards.Count; j++) Compare(tune, shot.Cards[i], shot.Cards[j], found);
            }
            // Too small to notice once all of a pair's pieces are added up.
            var small = new List<string>();
            foreach (var f in found) if (f.Value.Pixels < tune.Pixels) small.Add(f.Key);
            foreach (string s in small) found.Remove(s);
        }

        static void Compare(Shot shot, in Tune tune, in Tri a, in Tri b, List<Vector3> poly, List<Vector3> spare, Dictionary<string, Found> found)
        {
            Item one = shot.Items[a.Item], two = shot.Items[b.Item];
            if (!one.Dye.Writes && !two.Dye.Writes) return;
            if (one.Dye.Id == two.Dye.Id && (one.Dye.Flat || one.At == two.At)) return;      // they draw the same: nothing to see
            float away = Vector3.Dot(a.A - shot.Eye, shot.Ahead), tol = Tolerance(away + (a.Hi - a.Lo).magnitude, tune);
            float h0 = Vector3.Dot(b.A - a.A, a.N), h1 = Vector3.Dot(b.B - a.A, a.N), h2 = Vector3.Dot(b.C - a.A, a.N);
            if (Mathf.Min(h0, Mathf.Min(h1, h2)) > tol || Mathf.Max(h0, Mathf.Max(h1, h2)) < -tol) return;
            // In a's own plane: x and y across it, z how far b stands off it there.
            Vector3 root = a.A, u = (a.B - a.A).normalized, w = Vector3.Cross(a.N, u);
            Vector3 Flat(Vector3 p, float h) => new Vector3(Vector3.Dot(p - root, u), Vector3.Dot(p - root, w), h);
            poly.Clear();
            poly.Add(Flat(b.A, h0)); poly.Add(Flat(b.B, h1)); poly.Add(Flat(b.C, h2));
            Vector3 q = Flat(a.B, 0f), r = Flat(a.C, 0f), o = Vector3.zero;
            float turn = q.x * r.y - q.y * r.x < 0f ? -1f : 1f;
            void Edge(Vector3 from, Vector3 till)
            {
                float nx = -(till.y - from.y) * turn, ny = (till.x - from.x) * turn;
                Clip(poly, spare, nx, ny, 0f, -(nx * from.x + ny * from.y));
            }
            Edge(o, q); Edge(q, r); Edge(r, o);
            // The part of the overlap where the two are within reach of each other, at the distance of that part.
            if (poly.Count < 3) return;
            Vector3 middle = Vector3.zero;
            foreach (Vector3 p in poly) middle += p;
            middle /= poly.Count;
            away = Mathf.Max(tune.Near, Vector3.Dot(a.A + u * middle.x + w * middle.y - shot.Eye, shot.Ahead));
            tol = Tolerance(away, tune);
            Clip(poly, spare, 0f, 0f, -1f, tol);
            Clip(poly, spare, 0f, 0f, 1f, tol);
            if (poly.Count < 3) return;
            float area = 0f, round = 0f, gap = 0f;
            middle = Vector3.zero;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector3 p = poly[i], s = poly[(i + 1) % poly.Count];
                area += p.x * s.y - p.y * s.x;
                round += Mathf.Sqrt((s.x - p.x) * (s.x - p.x) + (s.y - p.y) * (s.y - p.y));
                middle += p;
                gap += Mathf.Abs(p.z);
            }
            area = Mathf.Abs(area) * 0.5f;
            if (area * 2f < Thinnest * round) return;      // a shared edge, not a patch
            middle /= poly.Count;
            Vector3 see = a.A + u * middle.x + w * middle.y - shot.Eye;
            float dist = see.magnitude;
            if (dist > SkyDome.VeilEnd) return;
            away = Mathf.Max(tune.Near, Vector3.Dot(see, shot.Ahead));
            float pixels = area * Mathf.Abs(Vector3.Dot(see / dist, a.N)) * (shot.Focal / away) * (shot.Focal / away);
            string left = $"{one.Path} [{one.Dye.Name}]", right = $"{two.Path} [{two.Dye.Name}]";
            Note(found, "fight", left, right, pixels, dist, gap / poly.Count, true);
        }

        static void Compare(in Tune tune, in Card a, in Card b, Dictionary<string, Found> found)
        {
            if (a.Dye.Queue != b.Dye.Queue || (a.Dye.Additive && b.Dye.Additive)) return;      // added light is the same in any order
            if (a.Dye.Id == b.Dye.Id) return;
            float apart = Mathf.Abs(a.Away - b.Away);
            if (apart > tune.Sort) return;
            float wide = Mathf.Min(a.Screen.xMax, b.Screen.xMax) - Mathf.Max(a.Screen.xMin, b.Screen.xMin);
            float tall = Mathf.Min(a.Screen.yMax, b.Screen.yMax) - Mathf.Max(a.Screen.yMin, b.Screen.yMin);
            if (wide <= 0f || tall <= 0f) return;
            Note(found, "sort", $"{a.Path} [{a.Dye.Name}]", $"{b.Path} [{b.Dye.Name}]", wide * tall, a.Away, apart, false);
        }

        static void Note(Dictionary<string, Found> found, string kind, string one, string two, float pixels, float away, float gap, bool add)
        {
            string key = kind + "\n" + (string.CompareOrdinal(one, two) <= 0 ? one + "  x  " + two : two + "  x  " + one);
            found.TryGetValue(key, out Found f);
            if (pixels > f.Pixels || f.Away == 0f) { f.Away = away; f.Gap = gap; }
            f.Pixels = add ? f.Pixels + pixels : Mathf.Max(f.Pixels, pixels);
            found[key] = f;
        }

        static void Clip(List<Vector3> poly, List<Vector3> spare, float x, float y, float z, float d)
        {
            spare.Clear();
            for (int i = 0; i < poly.Count; i++)
            {
                Vector3 p = poly[i], s = poly[(i + 1) % poly.Count];
                float a = x * p.x + y * p.y + z * p.z + d, b = x * s.x + y * s.y + z * s.z + d;
                if (a >= 0f) spare.Add(p);
                if (a >= 0f != b >= 0f) spare.Add(Vector3.Lerp(p, s, a / (a - b)));
            }
            poly.Clear();
            poly.AddRange(spare);
        }

        // ---------------------------------------------------------------- the list

        void Keep(Stage s)
        {
            s.Looks++;
            foreach (var f in s.Now)
            {
                if (!faults.TryGetValue(f.Key, out Fault x))
                {
                    int cut = f.Key.IndexOf('\n');
                    faults[f.Key] = x = new Fault { Kind = f.Key.Substring(0, cut), What = f.Key.Substring(cut + 1) };
                }
                x.Looks++;
                x.Last = s.Looks;
                if (f.Value.Pixels > x.Pixels) { x.Pixels = f.Value.Pixels; x.Away = f.Value.Away; x.Gap = f.Value.Gap; }
            }
        }

        void Report()
        {
            int n = stage.Number;
            if (stage.Looks == 0) { Debug.Log($"[StarGyre] seams {n}: not looked at"); return; }
            var list = new List<Fault>(faults.Values);
            // Two see-through things that pass each other swap once; only what stays level flickers.
            if (stage.Looks > 1) list.RemoveAll(f => f.Kind == "sort" && f.Looks < 2);
            list.Sort((a, b) => (b.Pixels * b.Looks).CompareTo(a.Pixels * a.Looks));
            if (stage.Unread.Count > 0) Debug.Log($"[StarGyre] seams {n}: left out, can't be read: {string.Join(", ", stage.Unread)}");
            if (list.Count == 0) { Debug.Log($"[StarGyre] seams {n}: clear ({stage.Looks} looks)"); return; }
            var text = new StringBuilder($"[StarGyre] seams {n}: {list.Count} fault{(list.Count == 1 ? "" : "s")} ({stage.Looks} looks)");
            for (int i = 0; i < Mathf.Min(most, list.Count); i++)
            {
                Fault f = list[i];
                text.Append(string.Format(CultureInfo.InvariantCulture, "\n[StarGyre] seams {0} #{1} {2}: {3:0} px, {4}/{5} looks, {6:0.00000} m apart at {7:0} m: {8}",
                    n, i + 1, f.Kind, f.Pixels, f.Looks, stage.Looks, f.Gap, f.Away, f.What));
            }
            Debug.Log(text.ToString());
        }
    }
}
