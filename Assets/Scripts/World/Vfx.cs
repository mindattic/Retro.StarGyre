using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ship's ribbon effects (RSG-T78): the ribbons the barrel roll winds off its wing tips,
    /// and its thrusters, which are particles (RSG-T95). Every ribbon is one camera-facing mesh rebuilt in place from preallocated arrays,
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

        // Two real particle systems (RSG-T95): soft additive flame, white-hot at the nozzle and cooling to red, and a
        // few sparks thrown out of it. Particles stay where they were let go, so the plume bends as the ship turns.
        const float FlameRate = 150f, SparkRate = 22f;      // particles a second, each engine
        ParticleSystem flame, sparks;
        ParticleSystem hitGlow, hitSparks;       // a shot landing (RSG-T100)
        float flameDue, sparkDue;
        bool fed, feeding;
        Vector3 feedL, feedR, feedBack, lastL, lastR;
        float throttle;

        void Awake()
        {
            I = this;
            tipL = new Ribbon("Roll Ribbon L", RollPoints, new Color(1f, 0.25f, 0.3f), 2.4f, transform);
            tipR = new Ribbon("Roll Ribbon R", RollPoints, new Color(0.3f, 1f, 0.6f), 2.2f, transform);
            flame = MakeParticles("Thruster Flame", 400, new Color(1f, 0.95f, 0.8f), new Color(1f, 0.6f, 0.15f), new Color(0.9f, 0.12f, 0.03f), 0.75f, 1.35f);
            sparks = MakeParticles("Thruster Sparks", 120, Color.white, new Color(1f, 0.75f, 0.3f), new Color(1f, 0.3f, 0.05f), 1f, 2.4f);
            hitGlow = MakeParticles("Hit Glow", 500, Color.white, Color.white, Color.white, 0.9f, 1.5f);
            hitSparks = MakeParticles("Hit Sparks", 900, Color.white, Color.white, Color.white, 1f, 2.6f);
            // Sparks are drawn out along their flight into needles.
            var sr = hitSparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.07f;
            sr.lengthScale = 1.4f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = hitSparks.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 1000f;
            drag.drag = 3.5f;
        }

        ParticleSystem MakeParticles(string name, int max, Color hot, Color mid, Color cool, float alpha, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;                               // fed by hand, from the engines
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(hot, 0f), new GradientColorKey(mid, 0.3f), new GradientColorKey(cool, 1f) },
                      new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha * 0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = g;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = Look.Particle(intensity);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static readonly Color LaserHit = new Color(0.4f, 1f, 0.95f), PlasmaHit = new Color(0.2f, 0.5f, 1f), PlasmaHot = new Color(0.7f, 0.88f, 1f);

        /// <summary>
        /// A shot lands (RSG-T100): a white flash, and sparks splashed back off the surface toward the ship. Plasma
        /// bursts: a bigger flash, a cloud of its own blue fire rolling outward and three times the sparks.
        /// </summary>
        public void Impact(Vector3 at, bool plasma)
        {
            at.z -= 0.5f;                                           // in front of what it hit, not inside it
            var e = new ParticleSystem.EmitParams { position = at, velocity = Vector3.zero, startColor = Color.white, startSize = plasma ? 2.6f : 1.1f, startLifetime = plasma ? 0.1f : 0.07f };
            hitGlow.Emit(e, 1);
            e.startColor = plasma ? PlasmaHit : LaserHit;
            e.startSize = plasma ? 4.6f : 1.9f;
            e.startLifetime = plasma ? 0.22f : 0.13f;
            hitGlow.Emit(e, 1);
            for (int i = 0; plasma && i < 9; i++)
            {
                Vector2 d = Random.insideUnitCircle.normalized;
                e.position = at + (Vector3)d * 0.3f;
                e.velocity = new Vector3(d.x, d.y, Random.Range(-0.6f, 0.1f)) * Random.Range(3f, 6.5f);
                e.startColor = i % 3 == 0 ? PlasmaHot : PlasmaHit;
                e.startSize = Random.Range(0.7f, 1.3f);
                e.startLifetime = Random.Range(0.2f, 0.38f);
                hitGlow.Emit(e, 1);
            }
            int n = plasma ? 20 : 7;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Random.insideUnitCircle;
                e.position = at;
                e.velocity = new Vector3(d.x, d.y, -Random.Range(0.15f, 0.7f)).normalized * Random.Range(7f, plasma ? 20f : 14f);
                e.startColor = i % 3 == 0 ? Color.white : plasma ? PlasmaHot : LaserHit;
                e.startSize = Random.Range(0.1f, 0.18f) * (plasma ? 1.4f : 1f);
                e.startLifetime = Random.Range(0.16f, plasma ? 0.45f : 0.3f);
                hitSparks.Emit(e, 1);
            }
        }

        /// <summary>A mote of energy crackling off a plasma ball in flight (RSG-T100).</summary>
        public void PlasmaMote(Vector3 at)
        {
            hitGlow.Emit(new ParticleSystem.EmitParams
            {
                position = at + Random.insideUnitSphere * 0.4f, velocity = Random.insideUnitSphere * 1.6f,
                startColor = Random.value < 0.3f ? PlasmaHot : PlasmaHit, startSize = Random.Range(0.25f, 0.5f), startLifetime = Random.Range(0.12f, 0.24f),
            }, 1);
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

        /// <summary>Feed this frame's engine positions, the ship's backward direction and how hard it burns (0 idling, 1 flat out).</summary>
        public void Exhaust(Vector3 left, Vector3 right, Vector3 back, float power)
        {
            fed = true;
            feedL = left;
            feedR = right;
            feedBack = back;
            throttle = Mathf.Clamp01(power);
        }

        public void Clear()
        {
            rollOn = false;
            tipL.Hide();
            tipR.Hide();
            flame.Clear();
            sparks.Clear();
            hitGlow.Clear();
            hitSparks.Clear();
            fed = feeding = false;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 eye = Juice.I != null && Juice.I.Cam != null ? Juice.I.Cam.transform.position : new Vector3(0f, 0f, Tunnel.CameraZ);

            TickRoll(dt, eye);
            TickThrusters(dt);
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
            for (int i = 0; i < n; i++) tipL.Widths[i] = tipR.Widths[i] = RollWidth * i / Mathf.Max(1f, n - 1f) * fade;   // to a point at the tail (RSG-T99)
            tipL.Rebuild(eye, 0.25f + 0.6f * fade);
            tipR.Rebuild(eye, 0.25f + 0.6f * fade);
        }

        void TickThrusters(float dt)
        {
            if (!fed || dt <= 0f) { if (dt > 0f) feeding = false; fed = false; return; }
            fed = false;
            if (!feeding || (feedL - lastL).sqrMagnitude > 9f) { lastL = feedL; lastR = feedR; feeding = true; }   // a new ship: no streak from the old one
            flameDue += FlameRate * (1f + 0.7f * throttle) * dt;
            sparkDue += SparkRate * (0.6f + 2.4f * throttle) * dt;
            int n = Mathf.Min((int)flameDue, 40), s = Mathf.Min((int)sparkDue, 12);
            flameDue -= (int)flameDue;
            sparkDue -= (int)sparkDue;
            var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < n * 2; i++)
            {
                // Spread along the way each engine moved this frame, so a fast turn leaves a flame and not a row of dots.
                float k = Random.value;
                e.position = (i % 2 == 0 ? Vector3.Lerp(lastL, feedL, k) : Vector3.Lerp(lastR, feedR, k)) + Random.insideUnitSphere * 0.05f;
                e.velocity = feedBack * Random.Range(6f, 10f) * (1f + 0.6f * throttle) + Random.insideUnitSphere * 0.9f;
                e.startLifetime = Random.Range(0.1f, 0.2f) * (1f + 0.7f * throttle);
                e.startSize = Random.Range(0.36f, 0.56f) * (1f + 0.25f * throttle);
                e.startColor = Color.white;
                flame.Emit(e, 1);
            }
            for (int i = 0; i < s * 2; i++)
            {
                e.position = i % 2 == 0 ? feedL : feedR;
                e.velocity = feedBack * Random.Range(5f, 12f) + Random.insideUnitSphere * 3f;
                e.startLifetime = Random.Range(0.25f, 0.55f);
                e.startSize = Random.Range(0.1f, 0.2f);
                e.startColor = Color.white;
                sparks.Emit(e, 1);
            }
            lastL = feedL;
            lastR = feedR;
        }
    }
}
