using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ship's ribbon effects (RSG-T78): the ribbons the barrel roll winds off its wing tips,
    /// and the twin engine exhaust. Every strip is one camera-facing mesh rebuilt in place from preallocated arrays,
    /// so nothing here allocates after start-up. Everything is opaque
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

        // ---------------------------------------------------------------- roll ribbons

        // One thin ribbon off each wing tip (RSG-T87), in its wing light's colour. The ship turns as it crosses, so
        // they wind round each other into a corkscrew: the shape of the roll, left hanging for a moment behind it.
        const int RollPoints = 56;
        const float RollFade = 0.45f, RollWidth = 0.13f;
        Ribbon tipL, tipR;
        bool rollOn;
        float rollLast, landT = -1f;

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
            tipL = new Ribbon("Roll Ribbon L", RollPoints, new Color(1f, 0.25f, 0.3f), 2.4f, transform);
            tipR = new Ribbon("Roll Ribbon R", RollPoints, new Color(0.3f, 1f, 0.6f), 2.2f, transform);
            exhaustL = new Ribbon("Exhaust L", ExhaustPoints, Look.ShipEngine, 3f, transform);
            exhaustR = new Ribbon("Exhaust R", ExhaustPoints, Look.ShipEngine, 3f, transform);
        }

        public void RollBegin()
        {
            rollOn = true;
            landT = -1f;
            rollLast = -1f;
            tipL.Count = tipR.Count = 0;
        }

        /// <summary>How far through the roll the ship is (0..1) and where its wing tips are.</summary>
        public void RollProgress(float e, Vector3 left, Vector3 right)
        {
            if (!rollOn) return;
            // A new point every so often; between them the newest one rides the wing tip.
            if ((tipL.Count == 0 || e - rollLast >= 1f / (RollPoints - 4)) && tipL.Count < RollPoints) { tipL.Count++; tipR.Count++; rollLast = e; }
            tipL.Points[tipL.Count - 1] = left;
            tipR.Points[tipR.Count - 1] = right;
        }

        /// <summary>The ship has landed: the ribbons fade over RollFade seconds.</summary>
        public void RollLand() { if (rollOn) landT = 0f; }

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
            rollOn = false;
            tipL.Hide();
            tipR.Hide();
            exhaustL.Hide();
            exhaustR.Hide();
            fed = false;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 eye = Juice.I != null && Juice.I.Cam != null ? Juice.I.Cam.transform.position : new Vector3(0f, 0f, Tunnel.CameraZ);

            TickRoll(dt, eye);
            TickExhaust(exhaustL, velL, ageL, feedL, dt, eye);
            TickExhaust(exhaustR, velR, ageR, feedR, dt, eye);
            fed = false;
        }

        void TickRoll(float dt, Vector3 eye)
        {
            if (!rollOn) return;
            float fade = 1f;
            if (landT >= 0f)
            {
                landT += dt;
                fade = 1f - landT / RollFade;
                if (fade <= 0f) { rollOn = false; tipL.Hide(); tipR.Hide(); return; }
            }
            int n = tipL.Count;
            for (int i = 0; i < n; i++) tipL.Widths[i] = tipR.Widths[i] = RollWidth * (0.25f + 0.75f * i / Mathf.Max(1f, n - 1f)) * fade;
            tipL.Rebuild(eye, 0.25f + 0.6f * fade);
            tipR.Rebuild(eye, 0.25f + 0.6f * fade);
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
