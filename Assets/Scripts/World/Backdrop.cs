using UnityEngine;

namespace StarGyre
{
    /// <summary>A level's look: colours, fog and how fast space streams past (RSG-T15).</summary>
    public sealed class Theme
    {
        public Color Background = new Color(0.01f, 0.01f, 0.03f);
        public Color Fog = new Color(0.02f, 0.02f, 0.06f);
        public Color Tunnel = new Color(0.25f, 0.4f, 1f);
        public Color Stars = new Color(0.7f, 0.85f, 1f);
        public Color Accent = new Color(0.3f, 1f, 0.9f);
        public float StarSpeed = 55f;
        public float TunnelSpeed = 22f;
        public int Music;
        /// <summary>The campaign stage this is the look of, or 0: a biome that several stages share dresses by it (RSG-T223).</summary>
        public int Stage;

        // Rail sectors (RSG-T52). The defaults are sectors 1-3's open space: no scenery, the orbit guide shown.
        public Scenery Scenery = Scenery.None;
        public bool OrbitGuide = true;   // unused since the orbit ring is always shown (RSG-T76)
        public Color Rock = new Color(0.4f, 0.37f, 0.36f);
        public Color Dust = new Color(0.6f, 0.65f, 0.75f);
        public float RailSpeed = 26f;
        public float RailBend = 1f;
        public float RailSwoop;     // 0 a gentle rail; 1 a roller coaster (RSG-T56)
        public float FogStart = 40f, FogEnd = 135f;

        public Theme Copy() => (Theme)MemberwiseClone();
    }

    /// <summary>
    /// The moving space behind the action (RSG-T12): warp streaks flying out of the vanishing point and a faint
    /// guide circle on the player's orbit. Streaks are one mesh updated each frame. It all happens in open space
    /// (RSG-T49): no corridor rings; RingCount stays as the switch should a tunnel sector ever want them back.
    /// A rail sector's theme adds its <see cref="Railscape"/> (RSG-T52): the stars follow the rail's bend too.
    /// </summary>
    public sealed class Backdrop : MonoBehaviour
    {
        const int StarCount = 320;
        const int RingCount = 0;    // open space (RSG-T49)
        const float RingSpacing = 9f;
        const float TunnelRadius = 13f;

        Vector3[] starPos;
        float[] starSpeedMul;
        Vector3[] verts;
        Mesh starMesh;
        MeshRenderer starRenderer;
        Transform[] rings;
        MeshRenderer[] ringRenderers;
        OrbitRing ring;
        Railscape rail;
        Theme theme = new Theme();
        float ringScroll, starry;
        public float SpeedBoost { get; set; } = 1f;

        void Awake()
        {
            starPos = new Vector3[StarCount];
            starSpeedMul = new float[StarCount];
            for (int i = 0; i < StarCount; i++) Respawn(i, Random.Range(-10f, 140f));
            verts = new Vector3[StarCount * 4];
            var idx = new int[StarCount * 6];
            for (int i = 0; i < StarCount; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            starMesh = new Mesh { name = "stars" };
            starMesh.MarkDynamic();
            starMesh.vertices = verts;
            starMesh.triangles = idx;
            starMesh.bounds = new Bounds(new Vector3(0, 0, 60), new Vector3(200, 200, 200));
            GameObject sg = MeshKit.Make("Stars", starMesh, Look.Glow(theme.Stars, 1.4f), transform);
            starRenderer = sg.GetComponent<MeshRenderer>();

            rings = new Transform[RingCount];
            ringRenderers = new MeshRenderer[RingCount];
            Mesh circle = MeshKit.Circle(TunnelRadius, 48);
            for (int i = 0; i < RingCount; i++)
            {
                GameObject r = MeshKit.Make("Ring" + i, circle, Look.Glow(theme.Tunnel, 0.6f), transform);
                rings[i] = r.transform;
                ringRenderers[i] = r.GetComponent<MeshRenderer>();
            }
            // The orbit ring is the one circle always there, in every sector (RSG-T76).
            var ringGo = new GameObject("Orbit Ring");
            ringGo.transform.SetParent(transform, false);
            ring = ringGo.AddComponent<OrbitRing>();
            ring.Init();
            var railGo = new GameObject("Railscape");
            railGo.transform.SetParent(transform, false);
            rail = railGo.AddComponent<Railscape>();
        }

        void Respawn(int i, float z)
        {
            float a = Random.value * Tunnel.TwoPi;
            float r = Random.Range(2.5f, 30f);
            starPos[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            starSpeedMul[i] = Random.Range(0.6f, 1.4f);
        }

        public void SetTheme(Theme t)
        {
            theme = t;
            starRenderer.sharedMaterial = SkyDome.Landmark(Look.Glow(t.Stars, 1.4f));   // the veil would put them out (RSG-T144)
            for (int i = 0; i < RingCount; i++) ringRenderers[i].sharedMaterial = Look.Glow(t.Tunnel, 0.55f);
            ring.SetTheme(t);
            rail.SetTheme(t);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            rail.Tick(dt, SpeedBoost);
            ring.Tick(dt, SpeedBoost);
            starry = rail.Between ? Mathf.MoveTowards(starry, rail.StarsVisible ? 1f : 0f, dt * 0.6f) : rail.StarsVisible ? 1f : 0f;     // they come and go by degrees between worlds (RSG-T295)
            starRenderer.enabled = starry > 0f;   // no sky inside rock or under water (RSG-T52, RSG-T57)
            float speed = theme.StarSpeed * SpeedBoost;
            for (int i = 0; i < StarCount; i++)
            {
                Vector3 p = starPos[i];
                p.z -= speed * starSpeedMul[i] * dt;
                if (p.z < Tunnel.CameraZ + 1f) { Respawn(i, Random.Range(120f, 140f)); p = starPos[i]; }
                starPos[i] = p;
                p += rail.Bend(p.z);
                float len = Mathf.Clamp(speed * starSpeedMul[i] * 0.045f, 0.3f, 9f);
                Vector3 tail = p + Vector3.forward * len + rail.Bend(starPos[i].z + len) - rail.Bend(starPos[i].z);
                Vector3 radial = new Vector3(p.x, p.y, 0f).normalized;
                Vector3 side = new Vector3(-radial.y, radial.x, 0f) * (0.045f * starry);
                int v = i * 4;
                verts[v] = p - side; verts[v + 1] = p + side; verts[v + 2] = verts[v + 3] = tail;   // to a point (RSG-T99)
            }
            starMesh.vertices = verts;

            ringScroll = (ringScroll + theme.TunnelSpeed * SpeedBoost * dt) % RingSpacing;
            for (int i = 0; i < RingCount; i++)
            {
                float z = i * RingSpacing - ringScroll + 2f;
                rings[i].localPosition = new Vector3(0, 0, z);
            }
        }
    }
}
