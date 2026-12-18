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
    /// out; it arrives out of the dark like every hazard.
    /// </summary>
    public sealed class ThornWall : Hazard
    {
        const float Inner = 0.3f, Outer = 1.3f;    // in units of the cone's radius, like Blockage
        static readonly float[] StrandR = { 0.45f, 0.8f, 1.15f };
        static readonly Color VineColor = new Color(0.22f, 0.36f, 0.12f);
        static readonly Color ThornColor = new Color(0.55f, 0.45f, 0.28f);
        static readonly Color BlossomColor = new Color(1f, 0.2f, 0.3f);

        float z, speed, centre, drift, half, gapHalf, swayPhase;
        float[] gapOffsets;
        bool passed;
        Transform pivot;
        MeshRenderer vineR, thornR;
        MeshRenderer[] blossomR;
        Mesh vineMesh, thornMesh;
        float shownFade = -1f;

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
            w.speed = speed;
            w.drift = drift;
            w.gapHalf = gapHalfDeg * Mathf.Deg2Rad;
            w.swayPhase = Random.value * 10f;
            w.z = SpawnZ;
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
            go.transform.position = new Vector3(0f, 0f, w.z);
            w.ShowFade();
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
                    float ra = r + 0.05f * Mathf.Sin(a * 7f + s * 2f), rb = r + 0.05f * Mathf.Sin(b * 7f + s * 2f);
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
            // Stems crossing the strands from the inner edge to the outer, every so often.
            float stemStep = 0.32f;
            for (float a = from + stemStep * 0.5f; a < to; a += stemStep * Random.Range(0.8f, 1.15f))
            {
                if (InGap(a, 0.06f) || (!full && Mathf.Abs(a) > half - 0.04f)) continue;
                float bend = Random.Range(-0.08f, 0.08f);
                Vector3 p0 = new Vector3(Mathf.Cos(a) * Inner, Mathf.Sin(a) * Inner, 0f);
                Vector3 p1 = new Vector3(Mathf.Cos(a + bend) * 0.8f, Mathf.Sin(a + bend) * 0.8f, -0.05f);
                Vector3 p2 = new Vector3(Mathf.Cos(a) * Outer, Mathf.Sin(a) * Outer, 0f);
                AppendBone(verts, tris, box, p0, p1, 0.07f);
                AppendBone(verts, tris, box, p1, p2, 0.07f);
            }

            vineMesh = Finish(verts, tris, "thorn vines");
            thornMesh = Finish(tVerts, tTris, "thorns");
            vineR = MeshKit.Make("Vines", vineMesh, Look.Lit(VineColor, 0.15f), pivot).GetComponent<MeshRenderer>();
            thornR = MeshKit.Make("Thorns", thornMesh, Look.Lit(ThornColor, 0.1f), pivot).GetComponent<MeshRenderer>();

            // Red blossoms mark where the vines end: either side of each opening and at the ends of a partial wall.
            var edges = new List<float>();
            foreach (float g in gapOffsets) { edges.Add(g - gapHalf); edges.Add(g + gapHalf); }
            if (!full) { edges.Add(-half); edges.Add(half); }
            blossomR = new MeshRenderer[edges.Count * 2];
            Mesh petals = MeshKit.Star(5, 0.12f, 0.05f, 0.04f);
            for (int i = 0; i < edges.Count; i++)
            {
                for (int k = 0; k < 2; k++)
                {
                    float rr = k == 0 ? 0.62f : 1.0f;
                    GameObject b = MeshKit.Make("Blossom", petals, Look.Glow(BlossomColor, 2.6f), pivot);
                    b.transform.localPosition = new Vector3(Mathf.Cos(edges[i]) * rr, Mathf.Sin(edges[i]) * rr, -0.08f);
                    b.transform.localRotation = Quaternion.Euler(0f, 0f, edges[i] * Mathf.Rad2Deg + k * 36f);
                    blossomR[i * 2 + k] = b.GetComponent<MeshRenderer>();
                }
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

        void ShowFade()
        {
            float f = FadeAt(z);
            if (f >= 1f && shownFade >= 1f) return;
            if (Mathf.Abs(f - shownFade) < 0.01f && f < 1f) return;
            shownFade = f;
            Look.Fade(vineR, VineColor, VineColor * 0.15f, f);
            Look.Fade(thornR, ThornColor, ThornColor * 0.1f, f);
            for (int i = 0; i < blossomR.Length; i++) Look.Fade(blossomR[i], BlossomColor * 2.6f, Color.black, f);
        }

        public override void Tick(float dt, Game game)
        {
            float prev = z;
            z -= speed * dt;
            centre = Tunnel.Wrap(centre + drift * dt);
            float scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = new Vector3(scale, scale, scale);
            // The creepers creak and sway a little as they come.
            pivot.localRotation = Quaternion.Euler(0, 0, (centre + Sway) * Mathf.Rad2Deg);
            ShowFade();

            PlayerShip ship = game.Player;
            if (!passed && prev > 0.3f && z <= 0.3f)
            {
                passed = true;
                bool inside = ship.Alive && Covers(ship.Angle);
                if (inside) { if (!ship.Invulnerable) game.PlayerHit(); }   // rolling through the solid part earns nothing (RSG-T75)
                else if (ship.Alive)
                {
                    AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.1f);
                    game.AddScore(250, ship.Position);
                    Juice.I.Shake(0.1f);
                }
            }
            if (z < -12f) Remove();
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!(prevZ <= z && zz >= z)) return false;
            if (!Covers(angle)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), VineColor * 2f, 2);
            return true;
        }
    }
}
