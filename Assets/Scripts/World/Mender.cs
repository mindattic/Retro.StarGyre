using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Checks that what stands really stands, and puts it right (RSG-T298, RSG-T300). While you fly, each piece that comes down the lane is
    /// looked at once or twice on another thread: does every foot of it reach something, and if it holds something up, does it reach that?
    /// What misses by a little was meant to touch, so it is let down, or drawn out, until it does; what misses by a lot hangs or flies, and
    /// is left alone. The correction is put on while the piece is out of sight and saved, and it is there from the start the next time.
    /// <para>One asset fitted into its place, then, never an altered copy of it: Resources/mends.json holds only by how much.
    /// Run with -placeView all -mendSave FILE to look at every place and write that file; -noMend turns it off.</para>
    /// </summary>
    static class Mender
    {
        [Serializable] internal sealed class Mend { public string key; public float down, taller; }
        [Serializable] sealed class Book { public List<Mend> mends = new List<Mend>(); }

        const float Touch = 0.07f, Sunk = 0.12f, MostGap = 3f, MostRise = 2.5f;

        static readonly bool on = !Application.isMobilePlatform && Array.IndexOf(Environment.GetCommandLineArgs(), "-noMend") < 0;
        static Dictionary<string, Mend> book;
        static string saveTo;
        static string Own => Path.Combine(Application.persistentDataPath, "mends.json");

        sealed class Seen { public Scenic.Item It; public string Key; public int Looks; public float Down, Taller, LastZ; public bool Fixed; }
        sealed class Body { public Vector3[] V; public int[] T; public Matrix4x4 At; public bool Own; }

        static Scenic place;
        static int known;
        static readonly List<Seen> seen = new List<Seen>();
        static readonly Dictionary<string, int> named = new Dictionary<string, int>();
        static readonly Dictionary<Mesh, (Vector3[] v, int[] t)> shapes = new Dictionary<Mesh, (Vector3[] v, int[] t)>();
        static Task<(float down, float taller)> work;
        static Seen at;
        static int next;
        static float wait;
        static bool dirty;

        static void Load()
        {
            if (book != null) return;
            book = new Dictionary<string, Mend>();
            TextAsset t = Resources.Load<TextAsset>("mends");
            if (t != null) Take(t.text);
            try { if (File.Exists(Own)) Take(File.ReadAllText(Own)); } catch (Exception e) { Debug.LogWarning("[StarGyre] mends: " + e.Message); }
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-mendSave");
            if (i >= 0 && i + 1 < args.Length) saveTo = args[i + 1];
            Application.quitting += Save;
        }
        static void Take(string json) { foreach (Mend m in JsonUtility.FromJson<Book>(json).mends) if (!string.IsNullOrEmpty(m.key)) book[m.key] = m; }

        static void Save()
        {
            if (!dirty && saveTo == null) return;
            var b = new Book();
            foreach (Mend m in book.Values) b.mends.Add(m);
            b.mends.Sort((x, y) => string.CompareOrdinal(x.key, y.key));
            try { File.WriteAllText(saveTo ?? Own, JsonUtility.ToJson(b, true)); dirty = false; } catch (Exception e) { Debug.LogWarning("[StarGyre] mends: " + e.Message); }
            Debug.Log($"[StarGyre] mends: {b.mends.Count} kept");
        }

        /// <summary>Told once a frame which place is being flown.</summary>
        internal static void Watch(Scenic p, float dt)
        {
            if (!on) return;
            Load();
            if (place != p)
            {
                if (dirty && saveTo == null) Save();
                place = p; known = 0; next = 0; at = null; work = null;
                seen.Clear(); named.Clear(); shapes.Clear();
            }
            Meet();
            foreach (Seen s in seen)
            {
                if (s.It.T == null) continue;
                float z = s.It.Pos.z;
                if (z > s.LastZ + 60f && (s.Down > 0f || s.Taller > 0f) && !s.Fixed) { s.Fixed = true; Put(s); }       // it has just gone round to the far end
                s.LastZ = z;
            }
            if (work != null)
            {
                if (!work.IsCompleted) return;
                if (work.IsFaulted) Debug.LogWarning("[StarGyre] mender: " + work.Exception.GetBaseException().Message);
                else if (at != null) Judge(at, work.Result);
                work = null; at = null;
            }
            wait -= dt;
            if (wait > 0f || seen.Count == 0) return;
            wait = 0.05f;
            for (int tries = 0; tries < 24; tries++)
            {
                Seen s = seen[next++ % seen.Count];
                float z = s.It.Pos.z;
                if (s.Looks > 1 || s.Fixed || s.It.T == null || z < 15f || z > 130f || !s.It.T.gameObject.activeInHierarchy || !Look(s)) continue;
                break;
            }
        }

        /// <summary>Pieces that weren't there before: give each its name, and what was found out about it another time.</summary>
        static void Meet()
        {
            IReadOnlyList<Scenic.Item> all = place.Streamed;
            for (; known < all.Count; known++)
            {
                Scenic.Item it = all[known];
                if (it.T == null) continue;
                string name = place.GetType().Name + "/" + (it.Home != null ? it.Home.Name : "") + "/" + it.T.name;
                named.TryGetValue(name, out int n);
                named[name] = n + 1;
                if (it.Spin != Vector3.zero || it.Mul != 1f || it.Restless || !Smatter.Still(it.T)) continue;
                var s = new Seen { It = it, Key = name + "/" + n, LastZ = it.Pos.z };
                if (book.TryGetValue(s.Key, out Mend m)) { s.Down = m.down; s.Taller = m.taller; s.Fixed = true; Put(s); }
                seen.Add(s);
            }
        }

        static void Put(Seen s)
        {
            s.It.Pos.y -= s.Down;
            if (s.Taller > 0f) { Vector3 k = s.It.T.localScale; k.y *= 1f + s.Taller; s.It.T.localScale = k; }
        }

        static void Judge(Seen s, (float down, float taller) r)
        {
            s.Looks++;
            if (r.down <= 0f && r.taller <= 0f) return;
            s.Down = Mathf.Max(s.Down, r.down); s.Taller = Mathf.Max(s.Taller, r.taller);
            book[s.Key] = new Mend { key = s.Key, down = (float)Math.Round(s.Down, 3), taller = (float)Math.Round(s.Taller, 4) };
            dirty = true;
            Debug.Log($"[StarGyre] mended {s.Key}: {(r.down > 0f ? $"{r.down:0.00} down" : "")} {(r.taller > 0f ? $"{r.taller * 100f:0.0}% taller" : "")}");
        }

        // ---------------------------------------------------------------- looking

        static bool Look(Seen s)
        {
            var bodies = new List<Body>();
            Bounds b = default;
            bool any = false;
            foreach (MeshRenderer r in s.It.T.GetComponentsInChildren<MeshRenderer>())
            {
                if (!Take(r, bodies, true)) continue;
                if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
            }
            // Below the ring or well beside it: letting it down can't bring it into the ship's way.
            Vector3 rail = Railscape.I.Bend(s.It.Pos.z);
            if (!any || b.size.y < 1.5f || (b.max.y - rail.y > -9.6f && b.min.x - rail.x < 12.5f && b.max.x - rail.x > -12.5f)) { s.Looks = 9; return false; }
            foreach (Scenic.Item other in place.Streamed)
            {
                if (other == s.It || other.T == null || !other.T.gameObject.activeInHierarchy || Mathf.Abs(other.Pos.z - s.It.Pos.z) > 60f) continue;
                foreach (MeshRenderer r in other.T.GetComponentsInChildren<MeshRenderer>())
                {
                    Bounds o = r.bounds;
                    if (o.max.x < b.min.x || o.min.x > b.max.x || o.max.z < b.min.z || o.min.z > b.max.z) continue;
                    Take(r, bodies, false);
                }
            }
            if (place is Winding w) for (int i = 0; i < w.LongPieces; i++) if (w.Standing(i, out Vector3[] now, out Mesh mesh)) bodies.Add(new Body { V = (Vector3[])now.Clone(), T = Of(mesh).t, At = Matrix4x4.identity });
            at = s;
            Vector3 lo = b.min, hi = b.max;
            work = Task.Run(() => Weigh(bodies, lo, hi));
            return true;
        }

        static bool Take(MeshRenderer r, List<Body> to, bool own)
        {
            var f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null || !f.sharedMesh.isReadable || r.sharedMaterial == null || !Solid.IsSolid(r.sharedMaterial)) return false;
            var (v, t) = Of(f.sharedMesh);
            to.Add(new Body { V = v, T = t, At = r.transform.localToWorldMatrix, Own = own });
            return true;
        }

        static (Vector3[] v, int[] t) Of(Mesh m)
        {
            if (!shapes.TryGetValue(m, out var s)) shapes[m] = s = (m.vertices, m.triangles);
            return s;
        }

        /// <summary>How far it must come down, and by what part of its height it must be drawn out. All in the world as it lay at one moment.</summary>
        static (float, float) Weigh(List<Body> bodies, Vector3 lo, Vector3 hi)
        {
            float high = hi.y - lo.y;
            Vector3 mid = (lo + hi) * 0.5f;
            // Its lowest points: the lowest of all, and the lowest in each quarter of it that comes nearly as far down, for the legs of an arch.
            var low = new Vector3[4]; var top = new Vector3(0f, -1e9f, 0f);
            for (int k = 0; k < 4; k++) low[k] = new Vector3(0f, 1e9f, 0f);
            foreach (Body b in bodies)
            {
                if (!b.Own) continue;
                foreach (Vector3 v in b.V)
                {
                    Vector3 p = b.At.MultiplyPoint3x4(v);
                    int q = (p.x > mid.x ? 1 : 0) + (p.z > mid.z ? 2 : 0);
                    if (p.y < low[q].y) low[q] = p;
                    if (p.y > top.y) top = p;
                }
            }
            float down = 0f, foot = Mathf.Min(Mathf.Min(low[0].y, low[1].y), Mathf.Min(low[2].y, low[3].y));
            bool stands = false, hangs = false;
            foreach (Vector3 p in low)
            {
                if (p.y > foot + 0.3f * high) continue;
                float under = -1e9f; bool held = false;
                foreach (float y in Over(bodies, p)) { if (y >= p.y - Touch && y <= p.y + 0.5f * high) held = true; else if (y < p.y && y > under) under = y; }
                if (held) stands = true;
                else if (p.y - under < MostGap) down = Mathf.Max(down, p.y - under + Sunk);
                else if (p.y <= foot + 0.01f) hangs = true;
            }
            if (hangs && !stands) return (0f, 0f);
            float taller = 0f;
            // A pillar: does it reach what it stands under?
            if ((stands || down > 0f) && high > 6f && Mathf.Max(hi.x - lo.x, hi.z - lo.z) < 0.6f * high)
            {
                float over = 1e9f; bool meets = false;
                foreach (float y in Over(bodies, top)) { if (y <= top.y + Touch && y >= top.y - 0.4f * high) meets = true; else if (y > top.y && y < over) over = y; }
                float gap = over - top.y + down;
                if (!meets && gap < MostRise + down) taller = (gap + Sunk) / high;
            }
            return (down, taller);
        }

        /// <summary>The heights at which anything else lies straight over or under a point.</summary>
        static List<float> Over(List<Body> bodies, Vector3 p)
        {
            var at = new List<float>();
            foreach (Body b in bodies)
            {
                if (b.Own) continue;
                bool still = b.At.isIdentity;
                // Upright line through the point, in the body's own space.
                for (int i = 0; i + 2 < b.T.Length; i += 3)
                {
                    Vector3 a = b.V[b.T[i]], c = b.V[b.T[i + 1]], d = b.V[b.T[i + 2]];
                    if (!still) { a = b.At.MultiplyPoint3x4(a); c = b.At.MultiplyPoint3x4(c); d = b.At.MultiplyPoint3x4(d); }
                    if ((a.x > p.x && c.x > p.x && d.x > p.x) || (a.x < p.x && c.x < p.x && d.x < p.x) || (a.z > p.z && c.z > p.z && d.z > p.z) || (a.z < p.z && c.z < p.z && d.z < p.z)) continue;
                    float det = (c.x - a.x) * (d.z - a.z) - (d.x - a.x) * (c.z - a.z);
                    if (Mathf.Abs(det) < 1e-7f) continue;
                    float u = ((p.x - a.x) * (d.z - a.z) - (d.x - a.x) * (p.z - a.z)) / det, w = ((c.x - a.x) * (p.z - a.z) - (p.x - a.x) * (c.z - a.z)) / det;
                    if (u < 0f || w < 0f || u + w > 1f) continue;
                    at.Add(a.y + u * (c.y - a.y) + w * (d.y - a.y));
                }
            }
            return at;
        }
    }
}
