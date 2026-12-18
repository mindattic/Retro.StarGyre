using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A fatty blockage in the eel's gut (RSG-T59): a pale, lumpy mass of fat squeezing down the tunnel that fills
    /// part of the ring - or all of it but for one or two openings you have to orbit round to. Like a bulkhead it
    /// kills a ship inside the fat as it passes Z = 0 and soaks up shots (it can't be shot away); unlike one it is
    /// soft: it wobbles, swells and can creep round the ring. The fat is one mesh of jittered lumps built once,
    /// with the openings left out and their edges marked in red. It arrives out of the dark like every hazard.
    /// </summary>
    public sealed class Blockage : Hazard
    {
        const float Inner = 0.3f, Outer = 1.3f;    // in units of the cone's radius, like ArcWall's slab
        static readonly Color FatColor = new Color(0.95f, 0.85f, 0.5f);
        static readonly Color EdgeColor = Look.Danger * 3f;

        float z, speed, centre, drift, half, gapHalf, wobblePhase;
        float[] gapOffsets;
        bool passed;
        Transform pivot;
        MeshRenderer fatR;
        MeshRenderer[] edgeR;
        Mesh fatMesh;
        float shownFade = -1f;

        /// <summary>
        /// centre: middle of the fat (radians); halfWidth: how far round it reaches each side (pi fills the ring);
        /// gaps: openings left in it (0-2), spread across the fat; speed: how fast it comes; drift: how fast it
        /// creeps round the ring (radians/s, either way); gapHalfDeg: each opening's half-width.
        /// </summary>
        public static Blockage Create(Transform parent, float centre, float halfWidth, int gaps, float speed, float drift, float gapHalfDeg = 20f)
        {
            var go = new GameObject("Blockage");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Blockage>();
            b.centre = centre;
            b.half = Mathf.Clamp(halfWidth, 0.2f, Mathf.PI);
            b.speed = speed;
            b.drift = drift;
            b.gapHalf = gapHalfDeg * Mathf.Deg2Rad;
            b.wobblePhase = Random.value * 10f;
            b.z = SpawnZ;
            gaps = Mathf.Clamp(gaps, 0, 2);
            b.gapOffsets = new float[gaps];
            bool full = b.half >= Mathf.PI - 0.01f;
            for (int i = 0; i < gaps; i++)
            {
                // Round a full ring the openings sit apart; in a partial arc, inside it with fat either side.
                float off = full
                    ? Random.value * Tunnel.TwoPi + i * Mathf.PI
                    : (gaps == 1 ? 0f : (i == 0 ? -0.45f : 0.45f)) * b.half + Random.Range(-0.15f, 0.15f) * b.half;
                b.gapOffsets[i] = Tunnel.Wrap(off);
            }
            b.pivot = new GameObject("Pivot").transform;
            b.pivot.SetParent(go.transform, false);
            b.Build(full);
            go.transform.position = new Vector3(0f, 0f, b.z);
            b.ShowFade();
            return b;
        }

        bool InGap(float offset, float margin)
        {
            for (int i = 0; i < gapOffsets.Length; i++)
                if (Mathf.Abs(Tunnel.Delta(gapOffsets[i], offset)) < gapHalf + margin) return true;
            return false;
        }

        void Build(bool full)
        {
            // Lumps in rows from the inner edge outward, each a jittered low-poly ball, skipped where an opening is.
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int seed = 0;
            for (float r = Inner + 0.12f; r < Outer; r += 0.26f)
            {
                float size = 0.16f + 0.07f * r;
                float step = size * 1.35f / r;
                float from = full ? -Mathf.PI : -half + step * 0.3f;
                float to = full ? Mathf.PI - step * 0.5f : half - step * 0.3f;
                for (float a = from + Random.Range(0f, step * 0.5f); a <= to; a += step * Random.Range(0.8f, 1.1f))
                {
                    if (InGap(a, size / r * 0.6f)) continue;
                    float rr = r + Random.Range(-0.05f, 0.05f);
                    Vector3 at = new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, Random.Range(-0.08f, 0.08f));
                    AppendLump(verts, tris, MeshKit.Ico(1f, 1, 0.3f, seed++ % 6), at, size * Random.Range(0.85f, 1.25f));
                }
            }
            fatMesh = new Mesh { name = "fat" };
            if (verts.Count > 65000) fatMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            fatMesh.SetVertices(verts);
            fatMesh.SetTriangles(tris, 0);
            fatMesh.RecalculateNormals();
            fatMesh.RecalculateBounds();
            GameObject fat = MeshKit.Make("Fat", fatMesh, Look.Lit(FatColor, 0.2f), pivot);
            fatR = fat.GetComponent<MeshRenderer>();

            // Red edges where the fat meets an opening (and at the ends of a partial blockage).
            var edges = new List<float>();
            foreach (float g in gapOffsets) { edges.Add(g - gapHalf); edges.Add(g + gapHalf); }
            if (!full) { edges.Add(-half); edges.Add(half); }
            edgeR = new MeshRenderer[edges.Count];
            float mid = (Inner + Outer) * 0.5f, len = Outer - Inner;
            for (int i = 0; i < edges.Count; i++)
            {
                float a = edges[i];
                GameObject e = MeshKit.Make("Edge", MeshKit.Box(new Vector3(0.05f, 1f, 0.3f)), Look.Glow(Look.Danger, 3f), pivot);
                e.transform.localPosition = new Vector3(Mathf.Cos(a) * mid, Mathf.Sin(a) * mid, -0.1f);
                e.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f);
                e.transform.localScale = new Vector3(1f, len, 1f);
                edgeR[i] = e.GetComponent<MeshRenderer>();
            }
        }

        static void AppendLump(List<Vector3> verts, List<int> tris, Mesh src, Vector3 at, float size)
        {
            // The source ball is flat-shaded (no shared vertices), so copying it keeps its facets.
            Vector3[] sv = src.vertices;
            int[] st = src.triangles;
            int b = verts.Count;
            Quaternion rot = Random.rotation;
            for (int i = 0; i < sv.Length; i++) verts.Add(at + rot * (sv[i] * size));
            for (int i = 0; i < st.Length; i++) tris.Add(b + st[i]);
        }

        void OnDestroy() { if (fatMesh != null) Destroy(fatMesh); }

        /// <summary>Is the ring at this angle filled with fat (not an opening, not past its ends)?</summary>
        /// <summary>The wall's sway off its centre, drawn and tested alike (RSG-T75).</summary>
        float Sway => Mathf.Sin(Time.time * 1.7f + wobblePhase) * 2.5f * Mathf.Deg2Rad;

        public bool Covers(float angle)
        {
            float off = Tunnel.Delta(centre + Sway, angle);
            if (Mathf.Abs(off) >= half) return false;
            return !InGap(off, 0f);
        }

        void ShowFade()
        {
            float f = FadeAt(z), edge = f * PassDim(z);
            if (Mathf.Abs(edge - shownFade) < 0.01f && (edge < 1f || shownFade >= 1f)) return;
            shownFade = edge;
            Look.Fade(fatR, FatColor, FatColor * 0.2f, f);
            for (int i = 0; i < edgeR.Length; i++) Look.Fade(edgeR[i], EdgeColor, Color.black, edge);
        }

        public override void Tick(float dt, Game game)
        {
            float prev = z;
            z -= speed * dt;
            centre = Tunnel.Wrap(centre + drift * dt);
            float scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            // Soft: it swells and shivers as it squeezes along.
            float swell = 1f + 0.04f * Mathf.Sin(Time.time * 3.1f + wobblePhase);
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = new Vector3(scale * swell, scale * swell, scale);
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
                    AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.8f);
                    game.AddScore(250, ship.Position);
                    Juice.I.Shake(0.12f);
                }
            }
            if (z < -12f) Remove();
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!(prevZ <= z && zz >= z)) return false;
            if (!Covers(angle)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), FatColor, 2);
            return true;
        }
    }
}
