using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Things come apart when they are destroyed (RSG-T177). The model itself is cut up where it stands: every piece keeps
    /// its own shape, paint and place, then is thrown clear, tumbling and charring, trailing fire and smoke. Some pieces
    /// carry a fuse and go off again a moment later. Enemies, boss parts, whole bosses and asteroids all end this way.
    /// </summary>
    public sealed class Breakup : MonoBehaviour
    {
        public static Breakup I { get; private set; }

        const int MaxLive = 260;

        sealed class Piece
        {
            public Transform T;
            public MeshFilter F;
            public MeshRenderer R;
            public Mesh Own;                // cut for this piece alone, so it goes when the piece does
            public Vector3 Vel, Spin, Scale;
            public Color Base, Glow;
            public float Age, Life, Fuse, Puff, Size, Heat;
        }

        readonly List<Piece> live = new List<Piece>();
        readonly Stack<Piece> pool = new Stack<Piece>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");
        float quiet;

        void Awake() { I = this; }

        /// <summary>
        /// Cut up everything showing under root and throw it outward from centre. drift is the motion it already had; power
        /// how hard it goes; fuses the share of pieces that explode again; heat 0 for cold things (rock, ice), which neither
        /// burn nor smoke. The originals stop being drawn; what becomes of them is the caller's business.
        /// </summary>
        public void Wreck(Transform root, Vector3 centre, Vector3 drift, float power, float life, float fuses, int most, float heat = 1f)
            => Cut(root, centre, drift, power, life, fuses, most, heat, true);

        /// <summary>The same, but the original is left as it was: for a model that will be used again.</summary>
        public void Scatter(Transform root, Vector3 centre, Vector3 drift, float power, float life, float fuses, int most)
            => Cut(root, centre, drift, power, life, fuses, most, 1f, false);

        void Cut(Transform root, Vector3 centre, Vector3 drift, float power, float life, float fuses, int most, float heat, bool spend)
        {
            if (root == null) return;
            var found = new List<MeshRenderer>();
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                var f = r.GetComponent<MeshFilter>();
                // Soft glows and drawn lines aren't made of anything; they just go out.
                if (f != null && f.sharedMesh != null && f.sharedMesh != Look.HaloCard && f.sharedMesh.GetTopology(0) == MeshTopology.Triangles && f.sharedMesh.GetIndexCount(0) > 0 && r.bounds.size.sqrMagnitude > 0.0004f) found.Add(r);
                if (spend) r.enabled = false;
            }
            if (found.Count == 0) return;
            found.Sort((a, b) => b.bounds.size.sqrMagnitude.CompareTo(a.bounds.size.sqrMagnitude));
            most = Mathf.Min(most, MaxLive - live.Count);
            float whole = 0f;
            foreach (MeshRenderer r in found) whole += r.bounds.size.magnitude;
            int made = 0;
            for (int i = 0; i < found.Count && made < most; i++)
            {
                // The bigger the part the more pieces it makes; small ones fly off whole.
                int n = Mathf.Clamp(Mathf.RoundToInt(most * found[i].bounds.size.magnitude / whole), 1, Mathf.Min(9, most - made));
                made += Split(found[i], n, centre, drift, power, life, fuses, heat);
            }
        }

        int Split(MeshRenderer r, int n, Vector3 centre, Vector3 drift, float power, float life, float fuses, float heat)
        {
            Mesh m = r.GetComponent<MeshFilter>().sharedMesh;
            Transform from = r.transform;
            if (!m.isReadable || n <= 1)
            {
                Throw(r, m, null, from.position, r.bounds.center, centre, drift, power, life, fuses, heat, r.bounds.size.magnitude);
                return 1;
            }
            Vector3[] v = m.vertices, normals = m.normals;
            Vector2[] uv = m.uv;
            int[] tris = m.triangles;
            if (tris.Length <= 6 && uv != null && uv.Length == v.Length) { Vector2[] cutUv = uv; Wedges(ref v, ref cutUv, ref tris, n); uv = cutUv; normals = null; }
            int count = tris.Length / 3;
            var seeds = new Vector3[n];
            for (int i = 0; i < n; i++) seeds[i] = Middle(v, tris, Random.Range(0, count));
            var mine = new List<int>[n];
            for (int t = 0; t < count; t++)
            {
                Vector3 c = Middle(v, tris, t);
                int best = 0;
                float near = float.MaxValue;
                for (int i = 0; i < n; i++) { float d = (seeds[i] - c).sqrMagnitude; if (d < near) { near = d; best = i; } }
                (mine[best] ?? (mine[best] = new List<int>())).Add(t);
            }
            int made = 0;
            float size = r.bounds.size.magnitude / Mathf.Sqrt(n);
            foreach (List<int> set in mine)
            {
                if (set == null) continue;
                Vector3 mid = Vector3.zero;
                foreach (int t in set) mid += Middle(v, tris, t);
                mid /= set.Count;
                int k = set.Count * 3;
                var pv = new Vector3[k];
                var pn = normals != null && normals.Length == v.Length ? new Vector3[k] : null;
                var pu = uv != null && uv.Length == v.Length ? new Vector2[k] : null;
                var pt = new int[k * 2];            // seen from inside too: a hull torn open is hollow
                int q = 0;
                foreach (int t in set)
                    for (int c = 0; c < 3; c++, q++)
                    {
                        int at = tris[t * 3 + c];
                        pv[q] = v[at] - mid;
                        if (pn != null) pn[q] = normals[at];
                        if (pu != null) pu[q] = uv[at];
                        pt[q] = q;
                        pt[k + q / 3 * 3 + (2 - q % 3)] = q;
                    }
                var own = new Mesh { name = "piece", vertices = pv };
                if (pn != null) own.normals = pn;
                if (pu != null) own.uv = pu;
                own.triangles = pt;
                if (pn == null) own.RecalculateNormals();
                own.RecalculateBounds();
                Vector3 world = from.TransformPoint(mid);
                Throw(r, own, own, world, world, centre, drift, power, life, fuses, heat, size);
                made++;
            }
            return made;
        }

        static Vector3 Middle(Vector3[] v, int[] t, int i) => (v[t[i * 3]] + v[t[i * 3 + 1]] + v[t[i * 3 + 2]]) / 3f;

        /// <summary>A sprite's card, cut like a pane of glass: ragged wedges round a point off its middle, each split once more.</summary>
        static void Wedges(ref Vector3[] v, ref Vector2[] uv, ref int[] tris, int n)
        {
            Vector3 lo = v[0], hi = v[0];
            Vector2 ulo = uv[0], uhi = uv[0];
            for (int i = 1; i < v.Length; i++) { lo = Vector3.Min(lo, v[i]); hi = Vector3.Max(hi, v[i]); ulo = Vector2.Min(ulo, uv[i]); uhi = Vector2.Max(uhi, uv[i]); }
            int rim = Mathf.Max(5, n);
            var p = new List<Vector2> { new Vector2(Random.Range(0.36f, 0.64f), Random.Range(0.36f, 0.64f)) };
            float turn = Random.value * Tunnel.TwoPi;
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < rim; i++)
                {
                    float a = turn + (i + Random.Range(-0.3f, 0.3f)) * Tunnel.TwoPi / rim;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float edge = 0.5f / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
                    p.Add(ring == 0 ? p[0] + d * Random.Range(0.13f, 0.2f) : new Vector2(0.5f, 0.5f) + d * edge);
                }
            var t = new List<int>();
            for (int i = 0; i < rim; i++)
            {
                int j = (i + 1) % rim, a = 1 + i, b = 1 + j, c = 1 + rim + i, e = 1 + rim + j;
                t.AddRange(new[] { 0, b, a, a, b, c, b, e, c });
            }
            v = new Vector3[p.Count];
            uv = new Vector2[p.Count];
            for (int i = 0; i < p.Count; i++)
            {
                v[i] = new Vector3(Mathf.Lerp(lo.x, hi.x, p[i].x), Mathf.Lerp(lo.y, hi.y, p[i].y), lo.z);
                uv[i] = new Vector2(Mathf.Lerp(ulo.x, uhi.x, p[i].x), Mathf.Lerp(ulo.y, uhi.y, p[i].y));
            }
            tris = t.ToArray();
        }

        void Throw(MeshRenderer like, Mesh mesh, Mesh own, Vector3 at, Vector3 middle, Vector3 centre, Vector3 drift, float power, float life, float fuses, float heat, float size)
        {
            Piece p;
            if (pool.Count > 0) p = pool.Pop();
            else
            {
                GameObject go = MeshKit.Make("Piece", mesh, like.sharedMaterial, transform);
                p = new Piece { T = go.transform, F = go.GetComponent<MeshFilter>(), R = go.GetComponent<MeshRenderer>() };
            }
            Material m = like.sharedMaterial;
            p.F.sharedMesh = mesh;
            p.R.sharedMaterial = m;
            p.R.SetPropertyBlock(null);
            p.Own = own;
            p.T.SetPositionAndRotation(at, like.transform.rotation);
            p.T.localScale = p.Scale = like.transform.lossyScale;
            p.T.gameObject.SetActive(true);
            p.Base = m != null && m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
            p.Glow = m != null && m.HasProperty(EmissionColor) ? m.GetColor(EmissionColor) : Color.black;
            Vector3 way = middle - centre;
            way = way.sqrMagnitude > 0.01f ? way.normalized : Random.onUnitSphere;
            way = (way + Random.insideUnitSphere * 0.55f).normalized;
            way.z = way.z * 0.6f + 0.15f;           // rather down the tunnel than into the player's face
            p.Vel = drift + way * Random.Range(3f, 8.5f) * power;
            p.Spin = Random.onUnitSphere * Random.Range(120f, 460f) / Mathf.Max(1f, size * 0.5f);
            p.Age = 0f;
            p.Life = life * Random.Range(0.7f, 1.25f);
            p.Size = size;
            p.Heat = heat;
            p.Puff = Random.value * 0.05f;
            p.Fuse = heat > 0f && Random.value < fuses ? Random.Range(0.14f, 0.75f) * p.Life : float.MaxValue;
            live.Add(p);
        }

        void Release(int i)
        {
            Piece p = live[i];
            live[i] = live[live.Count - 1];
            live.RemoveAt(live.Count - 1);
            if (p.Own != null) Destroy(p.Own);
            p.Own = null;
            p.F.sharedMesh = null;
            p.T.gameObject.SetActive(false);
            pool.Push(p);
        }

        public void Clear() { for (int i = live.Count - 1; i >= 0; i--) Release(i); }

        void Update()
        {
            float dt = Time.deltaTime;
            quiet -= dt;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Piece p = live[i];
                p.Age += dt;
                if (p.Age >= p.Fuse)
                {
                    // The secondary: what was still in it goes up.
                    Vfx.I.Fireball(p.T.position, Mathf.Clamp(p.Size * 0.75f, 0.45f, 2.6f), Color.white);
                    Effects.I.Sparks(p.T.position, new Color(1f, 0.7f, 0.3f), 3);
                    if (quiet <= 0f) { quiet = 0.07f; AudioHub.I.Play(Sfx.Boom, Mathf.Clamp(0.2f + p.Size * 0.12f, 0.2f, 0.6f), Random.Range(0.75f, 1.35f)); }
                    if (p.Size > 2f) Juice.I.Shake(0.12f);
                    Release(i);
                    continue;
                }
                if (p.Age >= p.Life || p.T.position.z < Tunnel.CameraZ + 1f) { Release(i); continue; }
                float k = p.Age / p.Life;
                p.T.position += p.Vel * dt;
                p.Vel *= 1f - Mathf.Min(0.9f, dt * 0.9f);
                p.T.Rotate(p.Spin * dt, Space.World);
                p.T.localScale = p.Scale * Mathf.Clamp01((1f - k) * 3.5f);
                if (p.Heat <= 0f) continue;
                Look.Fade(p.R, p.Base, p.Glow, Mathf.Lerp(0.98f, 0.18f, Mathf.Clamp01(k * 1.7f)));      // charring
                p.Puff -= dt;
                if (p.Puff > 0f) continue;
                p.Puff = Random.Range(0.035f, 0.07f);
                Vfx.I.Burn(p.T.position, Mathf.Clamp(p.Size * 0.5f, 0.25f, 1.9f) * (1.1f - 0.7f * k), k);
            }
        }
    }
}
