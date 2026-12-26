using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Nothing pops into view (RSG-T216). The distance veil keeps the colours of far scenery back; until it lets them through,
    /// the scenery stands in the haze as dark shapes, and the shapes reach much farther than the scenery itself. What wraps
    /// round the rail is known in advance: a whole turn beyond each thing its shape is already drawn, just where the thing will
    /// be when it goes round, so it never arrives, it was always there. Whatever is made or moved in the distance some other
    /// way gathers out of the fog over a second instead.
    /// </summary>
    public sealed class FarShapes : MonoBehaviour
    {
        // From the camera: shapes begin (the veil has cleared), are darkest, begin to go, are gone.
        const float Begin = 74f, Dark = 122f, Going = 200f, Gone = 372f;
        const float Eye = Tunnel.CameraZ, From = Begin + Eye - 14f, To = Gone + Eye;
        const float Gather = 1.3f, Jump = 25f;
        const float Widest = 34f;       // wider and taller than this, a thing fills the lane
        const int Batch = 250;

        /// <summary>One solid piece of something: what to draw, and since when it has been where it is.</summary>
        public sealed class Piece
        {
            public MeshRenderer R;
            public Transform T;
            public Mesh M;
            public MeshFilter F;
            public float LastZ = float.NaN, Born = -9f;
        }

        sealed class Pile { public readonly List<Matrix4x4> At = new List<Matrix4x4>(); public readonly List<float> Shown = new List<float>(); }

        static FarShapes me;
        static Material shape;
        static readonly int Shown = Shader.PropertyToID("_Shown"), Tint = Shader.PropertyToID("_FarTint"), NearId = Shader.PropertyToID("_FarNear"), Drift = Shader.PropertyToID("_FarDrift");
        readonly Dictionary<Mesh, Pile> piles = new Dictionary<Mesh, Pile>();
        readonly Dictionary<MeshRenderer, Piece> known = new Dictionary<MeshRenderer, Piece>();
        readonly List<Piece> loose = new List<Piece>();
        readonly List<MeshRenderer> found = new List<MeshRenderer>(), gone = new List<MeshRenderer>();
        readonly HashSet<Transform> owned = new HashSet<Transform>();
        readonly Matrix4x4[] matrices = new Matrix4x4[Batch];
        readonly float[] shown = new float[Batch];
        MaterialPropertyBlock block;
        Railscape rail;
        Scenic scenic;
        float listAt = -9f, flown;

        public static void Create(Railscape on)
        {
            shape = Resources.Load<Material>("Materials/far-shape-00");
            if (shape == null || !shape.shader.isSupported) { Debug.LogWarning("[StarGyre] no far shapes on this device"); return; }
            me = on.gameObject.AddComponent<FarShapes>();
            me.rail = on;
            me.block = new MaterialPropertyBlock();
        }

        static bool Fits(MeshRenderer r, out MeshFilter f)
        {
            f = r.GetComponent<MeshFilter>();
            // Ground and water laid along the whole rail reach the horizon by themselves.
            return f != null && f.sharedMesh != null && Solid.IsSolid(r.sharedMaterial) && !Solid.IsBent(r.sharedMaterial) && f.sharedMesh.bounds.size.z * r.transform.lossyScale.z < 110f && !Fills(f);
        }

        /// <summary>
        /// A gate or a wall right across the way (RSG-T285): as a dark shape it would be a hard disc or a square standing on the
        /// sky, so it comes out of the fog by itself.
        /// </summary>
        static bool Fills(MeshFilter f)
        {
            Vector3 b = f.sharedMesh.bounds.size, s = f.transform.lossyScale;
            return Mathf.Abs(b.x * s.x) > Widest && Mathf.Abs(b.y * s.y) > Widest;
        }

        /// <summary>The solid pieces of a streaming thing, found once.</summary>
        static Piece[] PiecesOf(Transform root)
        {
            var list = new List<Piece>();
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                if (Fits(r, out MeshFilter f)) list.Add(new Piece { R = r, T = r.transform, F = f });
            return list.ToArray();
        }

        /// <summary>Find a thing's pieces ahead of time (RSG-T295).</summary>
        internal static void Learn(Scenic.Item it) { if (me != null) it.Pieces ??= PiecesOf(it.T); }

        public static void Showing(Scenic s) { if (me != null) { me.scenic = s; me.listAt = -9f; } }

        void Add(Piece p, Vector3 offset, float how)
        {
            Mesh m = p.F.sharedMesh;
            if (m == null) return;
            if (!piles.TryGetValue(m, out Pile pile)) piles[m] = pile = new Pile();
            Matrix4x4 at = p.T.localToWorldMatrix;
            at.m03 += offset.x; at.m13 += offset.y; at.m23 += offset.z;
            pile.At.Add(at);
            pile.Shown.Add(how);
        }

        void LateUpdate()
        {
            if (rail == null || Juice.I == null || Juice.I.Cam == null) return;
            Color fog = RenderSettings.fogColor;
            Shader.SetGlobalColor(Tint, new Color(fog.r * 0.42f, fog.g * 0.42f, fog.b * 0.46f, 1f));
            Shader.SetGlobalVector(NearId, new Vector4(Begin, Dark, Going, Gone));
            flown = Mathf.Repeat(flown + rail.Speed * Time.deltaTime, 100000f);
            Shader.SetGlobalVector(Drift, new Vector4(flown, Time.time, 0.55f, 0f));

            if (scenic != null && scenic.isActiveAndEnabled) Streaming();
            Loose();
            Draw();
        }

        void Streaming()
        {
            foreach (Scenic.Item it in scenic.Streamed)
            {
                bool live = it.T != null && it.T.gameObject.activeInHierarchy;
                if (it.T == null || (!live && it.Home == null)) continue;
                it.Pieces ??= PiecesOf(it.T);
                float z = it.Pos.z, how = Mathf.Clamp01((Time.time - it.Born) / Gather);
                if (live && z > From && how > 0f) foreach (Piece p in it.Pieces) if (p.R != null && p.R.enabled && p.R.gameObject.activeInHierarchy) Add(p, Vector3.zero, how);
                float next = z + Scenic.Span;
                float past = scenic.Past;
                if (it.Restless || next > To || past <= 0f || !scenic.Shows(it.Home, next)) continue;       // put away now, it may come round again in its own district
                Vector3 offset = rail.Bend(Mathf.Min(next, 200f)) - rail.Bend(Mathf.Min(z, 200f)) + new Vector3(0f, 0f, Scenic.Span);
                foreach (Piece p in it.Pieces) if (p.R != null && p.R.enabled && (!live || p.R.gameObject.activeInHierarchy)) Add(p, offset, past);
            }
        }

        /// <summary>Everything else that stands far off: older sceneries, obstacles on their way in.</summary>
        void Loose()
        {
            if (Time.time - listAt > 0.3f || Time.time < listAt) List();
            foreach (Piece p in loose)
            {
                if (p.R == null || !p.R.enabled || !p.R.gameObject.activeInHierarchy) { p.LastZ = float.NaN; continue; }
                float z = p.T.position.z;
                if (float.IsNaN(p.LastZ) || Mathf.Abs(z - p.LastZ) > Jump) p.Born = Time.time;
                p.LastZ = z;
                if (z > From && z < To) Add(p, Vector3.zero, Mathf.Clamp01((Time.time - p.Born) / Gather));
            }
        }

        void List()
        {
            listAt = Time.time;
            owned.Clear();
            if (scenic != null) foreach (Scenic.Item it in scenic.Streamed) if (it.T != null) owned.Add(it.T);
            loose.Clear();
            gone.Clear();
            foreach (MeshRenderer r in known.Keys) if (r == null) gone.Add(r);
            foreach (MeshRenderer r in gone) known.Remove(r);
            Take(rail);
            Game g = Game.I;
            if (g != null) foreach (Hazard h in g.HazardsView) if (h != null && !h.Dead) Take(h);
        }

        void Take(Component under)
        {
            under.GetComponentsInChildren(false, found);
            foreach (MeshRenderer r in found)
            {
                if (!known.TryGetValue(r, out Piece p))
                {
                    if (!Fits(r, out MeshFilter f) || Streams(r.transform)) p = null;
                    else p = new Piece { R = r, T = r.transform, F = f };
                    known[r] = p;
                }
                if (p != null) loose.Add(p);
            }
        }

        bool Streams(Transform t)
        {
            for (; t != null && t != rail.transform; t = t.parent) if (owned.Contains(t)) return true;
            return false;
        }

        void Draw()
        {
            var how = new RenderParams(shape) { worldBounds = new Bounds(new Vector3(0f, 0f, 180f), Vector3.one * 900f), matProps = block };
            foreach (var kv in piles)
            {
                Pile pile = kv.Value;
                int n = pile.At.Count;
                if (n == 0) continue;
                for (int from = 0; from < n && kv.Key != null; from += Batch)
                {
                    int count = Mathf.Min(Batch, n - from);
                    pile.At.CopyTo(from, matrices, 0, count);
                    pile.Shown.CopyTo(from, shown, 0, count);
                    block.SetFloatArray(Shown, shown);
                    for (int sub = 0; sub < kv.Key.subMeshCount; sub++) Graphics.RenderMeshInstanced(how, kv.Key, sub, matrices, count);
                }
                pile.At.Clear();
                pile.Shown.Clear();
            }
            if (piles.Count > 400) piles.Clear();
        }
    }
}
