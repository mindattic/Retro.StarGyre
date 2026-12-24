using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A wall of thorny vines on the jungle planet (RSG-T72): a woven lattice of creepers strung across the ring -
    /// three strands round it, crossed by stems, bristling with thorns - with one or two openings you must orbit to,
    /// their edges marked by glowing red blossoms. It can cover part of the ring or all of it but the openings, and it
    /// can turn as it comes. Like the gut's fat it kills a ship inside it as it passes Z = 0 and soaks up shots (it
    /// can't be cut away); passing through an opening scores. The vines are one mesh built once, the openings left
    /// out. They hang on roots that come down from the canopy and up from the floor all round (RSG-T184).
    /// </summary>
    public sealed class ThornWall : Fixture
    {
        const float Inner = 0.3f, Outer = 1.3f;    // in units of the cone's radius, like Blockage
        static readonly float[] StrandR = { 0.45f, 0.8f, 1.15f };
        static readonly Color VineColor = new Color(0.17f, 0.26f, 0.09f), RootColor = new Color(0.2f, 0.145f, 0.09f);
        static readonly Color ThornColor = new Color(0.55f, 0.45f, 0.28f);
        static readonly Color BlossomColor = new Color(1f, 0.2f, 0.3f);

        float centre, drift, half, gapHalf, swayPhase;
        float[] gapOffsets;
        Transform pivot;
        Mesh vineMesh, thornMesh, rootMesh;

        /// <summary>
        /// centre: middle of the wall (radians); halfWidth: how far round it reaches each side (pi fills the ring);
        /// gaps: openings left in it (0-2), spread across it; speed: how fast it comes; drift: how fast it turns
        /// round the ring (radians/s, either way); gapHalfDeg: each opening's half-width.
        /// </summary>
        public static ThornWall Create(Transform parent, float centre, float halfWidth, int gaps, float speed, float drift, float gapHalfDeg = 22f)
        {
            var go = new GameObject("Thorn Wall");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<ThornWall>();
            w.centre = centre;
            w.half = Mathf.Clamp(halfWidth, 0.2f, Mathf.PI);
            w.drift = drift;
            w.gapHalf = gapHalfDeg * Mathf.Deg2Rad;
            w.swayPhase = Random.value * 10f;
            gaps = Mathf.Clamp(gaps, 0, 2);
            w.gapOffsets = new float[gaps];
            bool full = w.half >= Mathf.PI - 0.01f;
            for (int i = 0; i < gaps; i++)
            {
                float off = full
                    ? Random.value * Tunnel.TwoPi + i * Mathf.PI
                    : (gaps == 1 ? 0f : (i == 0 ? -0.45f : 0.45f)) * w.half + Random.Range(-0.15f, 0.15f) * w.half;
                w.gapOffsets[i] = Tunnel.Wrap(off);
            }
            w.pivot = new GameObject("Pivot").transform;
            w.pivot.SetParent(go.transform, false);
            w.Build(full);
            w.Join(speed);
            return w;
        }

        bool InGap(float offset, float margin)
        {
            for (int i = 0; i < gapOffsets.Length; i++)
                if (Mathf.Abs(Tunnel.Delta(gapOffsets[i], offset)) < gapHalf + margin) return true;
            return false;
        }

        bool Covered(float offset, bool full) => (full || Mathf.Abs(offset) < half) && !InGap(offset, 0f);

        void Build(bool full)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var tVerts = new List<Vector3>();
            var tTris = new List<int>();
            Mesh box = MeshKit.Box(Vector3.one);
            Mesh thorn = MeshKit.Pyramid(3, 1f, 1f);
            float from = full ? -Mathf.PI : -half;
            float to = full ? Mathf.PI : half;

            // Three strands round the ring, each a chain of short segments that wander in and out a little.
            for (int s = 0; s < StrandR.Length; s++)
            {
                float r = StrandR[s];
                float step = 0.11f / r;
                for (float a = from; a < to - step * 0.5f; a += step)
                {
                    float b = a + step;
                    if (!Covered(a, full) || !Covered(b, full)) continue;
                    float ra = r + 0.05f * Mathf.Sin(a * 7f + s * 2f) + 0.045f * Mathf.Sin(a * 17f + s * 5f + swayPhase), rb = r + 0.05f * Mathf.Sin(b * 7f + s * 2f) + 0.045f * Mathf.Sin(b * 17f + s * 5f + swayPhase);
                    Vector3 pa = new Vector3(Mathf.Cos(a) * ra, Mathf.Sin(a) * ra, 0.04f * Mathf.Sin(a * 5f + s));
                    Vector3 pb = new Vector3(Mathf.Cos(b) * rb, Mathf.Sin(b) * rb, 0.04f * Mathf.Sin(b * 5f + s));
                    AppendBone(verts, tris, box, pa, pb, 0.055f + 0.01f * s);
                    // A thorn on most segments, pointing outward or toward the camera.
                    if (Random.value < 0.7f)
                    {
                        Vector3 mid = (pa + pb) * 0.5f;
                        Vector3 outDir = Random.value < 0.5f ? new Vector3(mid.x, mid.y, 0f).normalized : (Random.value < 0.5f ? Vector3.back : -new Vector3(mid.x, mid.y, 0f).normalized);
                        Append(tVerts, tTris, thorn, Matrix4x4.TRS(mid, Quaternion.FromToRotation(Vector3.up, outDir), new Vector3(0.035f, 0.13f, 0.035f)));
                    }
                }
            }
            // Roots as thick as the ship, wandering in from the forest's own depth to the inner edge, and creepers slung
            // between them. Past the ring they go where they like; inside it they keep off the openings.
            var rVerts = new List<Vector3>();
            var rTris = new List<int>();
            Mesh limb = MeshKit.Prism(6, 0.5f, 1f);
            const float rootStep = 0.42f;
            for (float a = from + rootStep * 0.4f; a < to; a += rootStep * Random.Range(0.75f, 1.2f))
            {
                bool inside = !InGap(a, 0.1f) && (full || Mathf.Abs(a) < half - 0.08f);
                float lean = a, thick = 0.3f;
                Vector3 was = Vector3.zero;
                for (int k = 0; k <= 9; k++)
                {
                    float r = Mathf.Lerp(3f, inside ? Inner : 1.5f, k / 9f);
                    lean += Random.Range(-0.12f, 0.12f) * Mathf.Min(1f, r - 0.2f) * (r > 1.4f ? 1.4f : 0.5f);
                    float at = lean;
                    if (r < 1.42f)      // drawn back to its place among the strands
                        for (int t = 0; t < 8 && (InGap(at, 0.09f) || (!full && Mathf.Abs(at) > half - 0.07f)); t++) at = Mathf.Lerp(at, a, 0.3f);
                    Vector3 p = new Vector3(Mathf.Cos(at) * r, Mathf.Sin(at) * r, Random.Range(-0.06f, 0.06f) * r);
                    thick = Mathf.Lerp(0.085f, 0.34f, Mathf.Clamp01((r - 1f) / 2f));
                    if (k > 0) AppendBone(rVerts, rTris, limb, was, p, thick);
                    was = p;
                }
            }
            for (int i = 0; i < 46; i++)
            {
                // A creeper from one strand to the next, or a loop hung outside them all.
                float a = Random.Range(from, to), b = a + Random.Range(-0.35f, 0.35f), r = i % 3 == 0 ? Random.Range(1.45f, 2.2f) : StrandR[i % 2], q = i % 3 == 0 ? r + Random.Range(-0.05f, 0.5f) : StrandR[i % 2 + 1];
                if (i % 3 != 0 && (!Covered(a, full) || !Covered(b, full) || !Covered((a + b) * 0.5f, full))) continue;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.05f), t = new Vector3(Mathf.Cos(b) * q, Mathf.Sin(b) * q, -0.05f), m = (p + t) * 0.5f + new Vector3(0f, 0f, -0.08f);
                AppendBone(verts, tris, box, p, m, 0.035f);
                AppendBone(verts, tris, box, m, t, 0.035f);
            }
            rootMesh = Finish(rVerts, rTris, "thorn roots");
            MeshKit.Make("Roots", rootMesh, Skins.Grown(Surface.Hide, RootColor, 0.5f, 0.1f), pivot);

            vineMesh = Finish(verts, tris, "thorn vines");
            thornMesh = Finish(tVerts, tTris, "thorns");
            MeshKit.Make("Vines", vineMesh, Skins.Grown(Surface.Hide, VineColor, 0.35f, 0.15f), pivot);
            MeshKit.Make("Thorns", thornMesh, Look.Lit(ThornColor, 0.1f), pivot);

            // Red blossoms mark where the vines end: either side of each opening and at the ends of a partial wall.
            var edges = new List<float>();
            foreach (float g in gapOffsets) { edges.Add(g - gapHalf); edges.Add(g + gapHalf); }
            if (!full) { edges.Add(-half); edges.Add(half); }
            Mesh petals = MeshKit.Star(5, 0.05f, 0.022f, 0.03f);
            for (int i = 0; i < edges.Count; i++)
                for (int k = 0; k < 6; k++)
                {
                    // A straggle of small ones, each just on the vine's side of the edge.
                    float into = i % 2 == 0 && gapOffsets.Length > 0 && i < gapOffsets.Length * 2 || i == edges.Count - 1 && !full ? -1f : 1f, r = 0.5f + 0.15f * k, a = edges[i] + into * Random.Range(0.02f, 0.12f) / r;
                    Transform b = MeshKit.Make("Blossom", petals, Look.Glow(BlossomColor, 2.2f), pivot).transform;
                    b.localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.1f);
                    b.localRotation = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(-25f, 25f), Random.value * 360f);
                    b.localScale = Vector3.one * Random.Range(0.6f, 1.3f);
                }
        }

        static Mesh Finish(List<Vector3> verts, List<int> tris, string name)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static void AppendBone(List<Vector3> verts, List<int> tris, Mesh box, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            Quaternion rot = Quaternion.LookRotation(d / len, Vector3.forward);
            Append(verts, tris, box, Matrix4x4.TRS((a + b) * 0.5f, rot, new Vector3(thick, thick, len + thick)));
        }

        static void Append(List<Vector3> verts, List<int> tris, Mesh src, Matrix4x4 m)
        {
            // The source meshes are flat-shaded (no shared vertices), so copying them keeps their facets.
            Vector3[] sv = src.vertices;
            int[] st = src.triangles;
            int b = verts.Count;
            for (int i = 0; i < sv.Length; i++) verts.Add(m.MultiplyPoint3x4(sv[i]));
            for (int i = 0; i < st.Length; i++) tris.Add(b + st[i]);
        }

        void OnDestroy()
        {
            if (vineMesh != null) Destroy(vineMesh);
            if (thornMesh != null) Destroy(thornMesh);
            if (rootMesh != null) Destroy(rootMesh);
        }

        /// <summary>Is the ring at this angle filled with vines (not an opening, not past its ends)?</summary>
        /// <summary>The wall's sway off its centre, drawn and tested alike (RSG-T75).</summary>
        float Sway => Mathf.Sin(Time.time * 1.3f + swayPhase) * 1.5f * Mathf.Deg2Rad;

        public bool Covers(float angle)
        {
            float off = Tunnel.Delta(centre + Sway, angle);
            if (Mathf.Abs(off) >= half) return false;
            return !InGap(off, 0f);
        }

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            centre = Tunnel.Wrap(centre + drift * dt);
            // The creepers creak and sway a little as they come.
            pivot.localRotation = Quaternion.Euler(0, 0, (centre + Sway) * Mathf.Rad2Deg);

            if (Cross(game, Depth, 0.9f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.1f);
                game.AddScore(250, game.Player.Position);
                Juice.I.Shake(0.1f);
            }
            if (Past) Remove();
        }

        protected override float SolidInner => Inner;
        protected override float SolidOuter => Outer;
        protected override bool Solid(float angle) => Covers(angle);
        public override bool Threatens(float angle, float within)
            => Depth > -1.5f && Depth < Rush * within && Covers(angle - drift * Mathf.Max(0f, Depth) / Rush);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Meets(Depth, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, VineColor * 2f, 2);
            return true;
        }
    }
}
