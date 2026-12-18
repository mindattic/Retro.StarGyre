using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ship's ribbon effects (RSG-T78): the barrel roll's light streak across the circle, its afterimage ghosts,
    /// and the twin engine exhaust. Every strip is one camera-facing mesh rebuilt in place from preallocated arrays,
    /// and the ghosts are a fixed ring of renderers, so nothing here allocates after start-up. Everything is opaque
    /// glow (the URP unlit base material), so "fading" means narrowing, shrinking and dimming together.
    /// </summary>
    public sealed class Vfx : MonoBehaviour
    {
        public static Vfx I { get; private set; }

        /// <summary>A camera-facing strip through Points[0..Count), each point Widths[i] wide.</summary>
        sealed class Ribbon
        {
            public readonly Vector3[] Points;
            public readonly float[] Widths;
            public int Count;
            readonly Vector3[] verts;
            readonly Mesh mesh;
            readonly MeshRenderer r;
            readonly Color hdr;

            public Ribbon(string name, int max, Color color, float intensity, Transform parent)
            {
                Points = new Vector3[max];
                Widths = new float[max];
                verts = new Vector3[max * 2];
                var tris = new int[(max - 1) * 12];
                for (int i = 0, t = 0; i < max - 1; i++)
                {
                    int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                    // Both windings, so the strip shows whichever way the path turns it.
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = b; tris[t++] = d; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
                mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                mesh.vertices = verts;
                mesh.triangles = tris;
                hdr = color * intensity;
                hdr.a = 1f;
                GameObject go = MeshKit.Make(name, mesh, Look.Glow(color, intensity), parent);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                r = go.GetComponent<MeshRenderer>();
                r.enabled = false;
            }

            /// <summary>Rebuild the strip facing the eye; towardEye nudges it toward the camera (to layer a core on top).</summary>
            public void Rebuild(Vector3 eye, float brightness, float towardEye = 0f)
            {
                if (Count < 2) { r.enabled = false; return; }
                r.enabled = true;
                for (int i = 0; i < Count; i++)
                {
                    Vector3 p = Points[i];
                    Vector3 toEye = eye - p;
                    Vector3 tan = Points[Mathf.Min(i + 1, Count - 1)] - Points[Mathf.Max(i - 1, 0)];
                    Vector3 side = Vector3.Cross(tan, toEye);
                    float m = side.magnitude;
                    side = m > 1e-5f ? side * (Widths[i] * 0.5f / m) : Vector3.zero;
                    if (towardEye != 0f) p += toEye.normalized * towardEye;
                    verts[i * 2] = p - side;
                    verts[i * 2 + 1] = p + side;
                }
                Vector3 last = verts[Count * 2 - 1];
                for (int i = Count * 2; i < verts.Length; i++) verts[i] = last;   // the unused tail collapses to nothing
                mesh.vertices = verts;
                mesh.RecalculateBounds();
                Look.Fade(r, hdr, Color.black, brightness);
            }

            public void Hide() { Count = 0; r.enabled = false; }
        }

        // ---------------------------------------------------------------- roll streak

        public const int RollPathPoints = 24;
        const float StreakFade = 0.4f;
        Ribbon streak, streakCore;
        readonly Vector3[] rollPath = new Vector3[RollPathPoints];
        bool streakOn;
        float streakE, landT = -1f;
        Vector3 streakHead;

        // ---------------------------------------------------------------- afterimages

        const int GhostCount = 10;
        const float GhostLife = 0.22f;
        readonly Transform[] ghosts = new Transform[GhostCount];
        readonly MeshRenderer[] ghostR = new MeshRenderer[GhostCount];
        readonly float[] ghostLife = new float[GhostCount];
        readonly float[] ghostScale = new float[GhostCount];
        int nextGhost;
        Color ghostHdr;

        // ---------------------------------------------------------------- engine exhaust

        const int ExhaustPoints = 16;
        const float ExhaustLife = 0.15f, ExhaustWidth = 0.24f, ExhaustSpeed = 9f;
        Ribbon exhaustL, exhaustR;
        readonly Vector3[] velL = new Vector3[ExhaustPoints], velR = new Vector3[ExhaustPoints];
        readonly float[] ageL = new float[ExhaustPoints], ageR = new float[ExhaustPoints];
        bool fed;
        Vector3 feedL, feedR, feedBack;

        void Awake()
        {
            I = this;
            streak = new Ribbon("Roll Streak", RollPathPoints + 1, Look.ShipTrim, 3.2f, transform);
            streakCore = new Ribbon("Roll Streak Core", RollPathPoints + 1, Color.white, 4f, transform);
            exhaustL = new Ribbon("Exhaust L", ExhaustPoints, Look.ShipEngine, 3f, transform);
            exhaustR = new Ribbon("Exhaust R", ExhaustPoints, Look.ShipEngine, 3f, transform);

            Color ghostColor = Look.ShipTrim;
            ghostHdr = ghostColor * 2.2f;
            ghostHdr.a = 1f;
            Material gm = Look.Glow(ghostColor, 2.2f);
            for (int i = 0; i < GhostCount; i++)
            {
                GameObject go = MeshKit.Make("Ghost", MeshKit.Ship(), gm, transform);
                ghosts[i] = go.transform;
                ghostR[i] = go.GetComponent<MeshRenderer>();
                go.SetActive(false);
            }
        }

        /// <summary>The roll begins: path holds RollPathPoints samples of the ship's real route, start to landing.</summary>
        public void RollBegin(Vector3[] path)
        {
            System.Array.Copy(path, rollPath, RollPathPoints);
            streakOn = true;
            streakE = 0f;
            streakHead = path[0];
            landT = -1f;
        }

        /// <summary>How far along the route the ship is (the eased 0..1 the roll moves it by) and where it is.</summary>
        public void RollProgress(float e, Vector3 head) { streakE = Mathf.Clamp01(e); streakHead = head; }

        /// <summary>The ship has landed: the whole streak now fades over StreakFade seconds.</summary>
        public void RollLand() { if (streakOn) { streakE = 1f; streakHead = rollPath[RollPathPoints - 1]; landT = 0f; } }

        /// <summary>One afterimage of the ship's hull at this pose.</summary>
        public void Ghost(Vector3 pos, Quaternion rot, float scale)
        {
            int i = nextGhost;
            nextGhost = (nextGhost + 1) % GhostCount;
            ghosts[i].SetPositionAndRotation(pos, rot);
            ghosts[i].localScale = Vector3.one * scale;
            ghostLife[i] = GhostLife;
            ghostScale[i] = scale;
            ghosts[i].gameObject.SetActive(true);
        }

        /// <summary>Feed this frame's engine positions and the ship's backward direction; unfed, the plume dies away.</summary>
        public void Exhaust(Vector3 left, Vector3 right, Vector3 back)
        {
            fed = true;
            feedL = left;
            feedR = right;
            feedBack = back;
        }

        public void Clear()
        {
            streakOn = false;
            streak.Hide();
            streakCore.Hide();
            exhaustL.Hide();
            exhaustR.Hide();
            fed = false;
            for (int i = 0; i < GhostCount; i++) { ghostLife[i] = 0f; ghosts[i].gameObject.SetActive(false); }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 eye = Juice.I != null && Juice.I.Cam != null ? Juice.I.Cam.transform.position : new Vector3(0f, 0f, Tunnel.CameraZ);

            TickStreak(dt, eye);

            for (int i = 0; i < GhostCount; i++)
            {
                if (ghostLife[i] <= 0f) continue;
                ghostLife[i] -= dt;
                if (ghostLife[i] <= 0f) { ghosts[i].gameObject.SetActive(false); continue; }
                float k = ghostLife[i] / GhostLife;
                ghosts[i].localScale = Vector3.one * ghostScale[i] * Mathf.Sqrt(k);
                Look.Fade(ghostR[i], ghostHdr, Color.black, 0.3f + 0.7f * k);
            }

            TickExhaust(exhaustL, velL, ageL, feedL, dt, eye);
            TickExhaust(exhaustR, velR, ageR, feedR, dt, eye);
            fed = false;
        }

        void TickStreak(float dt, Vector3 eye)
        {
            if (!streakOn) return;
            float fade = 1f;
            if (landT >= 0f)
            {
                landT += dt;
                fade = 1f - landT / StreakFade;
                if (fade <= 0f) { streakOn = false; streak.Hide(); streakCore.Hide(); return; }
            }
            // The route up to the ship, then the ship's own position as the head, so the streak never leads it.
            float f = streakE * (RollPathPoints - 1);
            int whole = Mathf.Min(RollPathPoints - 1, Mathf.FloorToInt(f));
            int n = 0;
            for (int i = 0; i <= whole; i++) streak.Points[n++] = rollPath[i];
            if (f > whole + 0.001f) streak.Points[n++] = streakHead;
            for (int i = 0; i < n; i++)
            {
                float u = n > 1 ? i / (float)(n - 1) : 1f;
                float w = 0.5f * (0.3f + 0.7f * u) * fade;                // thin at the take-off, full at the ship
                streak.Widths[i] = w;
                streakCore.Points[i] = streak.Points[i];
                streakCore.Widths[i] = w * 0.32f;
            }
            streak.Count = streakCore.Count = n;
            float bright = 0.35f + 0.65f * fade;
            streak.Rebuild(eye, bright);
            streakCore.Rebuild(eye, bright, 0.06f);
        }

        void TickExhaust(Ribbon rb, Vector3[] vel, float[] age, Vector3 feed, float dt, Vector3 eye)
        {
            Vector3[] p = rb.Points;
            int n = rb.Count;
            for (int i = 0; i < n; i++)
            {
                age[i] += dt;
                p[i] += vel[i] * dt;
            }
            while (n > 0 && age[n - 1] >= ExhaustLife) n--;
            if (fed && dt > 0f)
            {
                if (n == ExhaustPoints) n--;
                for (int i = n; i > 0; i--) { p[i] = p[i - 1]; vel[i] = vel[i - 1]; age[i] = age[i - 1]; }
                p[0] = feed;
                vel[0] = feedBack * ExhaustSpeed;
                age[0] = 0f;
                n++;
            }
            for (int i = 0; i < n; i++)
            {
                float k = 1f - age[i] / ExhaustLife;
                rb.Widths[i] = ExhaustWidth * k * k;
            }
            rb.Count = n;
            if (dt > 0f || n < 2) rb.Rebuild(eye, 1f);
        }
    }
}
