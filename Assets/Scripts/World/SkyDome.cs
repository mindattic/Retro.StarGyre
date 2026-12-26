using UnityEngine;
using UnityEngine.Rendering;

namespace StarGyre
{
    /// <summary>
    /// Painted gradient skies with a horizon glow (RSG-T77), in place of the flat camera clear colour. One
    /// vertex-coloured grid sits a unit in front of the camera, drawn first (Background queue) with depth writes
    /// and its depth passes off, so everything else draws over it; at that distance linear fog (which starts at
    /// 10+ units in every sector) never touches it. It is kept level with the world rather than the camera, so
    /// when the coaster banks the horizon tilts on screen.
    /// <para>The colours are read live every frame from the camera's background colour (the deep top of the sky)
    /// and the fog colour (the bright horizon band), so every sector's scenery that animates those two already
    /// paints its own sky. Faint horizontal haze bands drift slowly across it, like Axelay's banded skies. Open
    /// space (sectors with no scenery) gets the same gradient, much fainter.</para>
    /// <para>A single camera is used on purpose: a URP Base+Overlay stack would render the frame twice (a full
    /// extra camera loop, costly on phones) for what is one full-screen mesh.</para>
    /// </summary>
    public sealed class SkyDome : MonoBehaviour
    {
        const int Cols = 40, Rows = 64;          // rows bunch up towards the horizon, where the detail is
        const float Distance = 1f;               // in front of the camera; well inside every sector's fog start
        const float Horizon = 0.12f;             // horizon height in screen half-heights above centre
        const float Extent = 2.6f;               // how far the rows reach from the horizon, in half-heights

        Mesh mesh;
        Transform sky;
        Vector3[] verts;
        Color[] colors;
        float[] rowT;      // each row's height from the horizon, in screen half-heights (up positive)
        float[] rowS;      // the same, as -1..1 before the bunching (bands are spaced evenly in this)
        float[] colX;      // each column's x, in screen half-heights
        float builtAspect = -1f;
        bool linear;

        void Awake()
        {
            linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int n = (Cols + 1) * (Rows + 1);
            verts = new Vector3[n];
            colors = new Color[n];
            rowT = new float[Rows + 1];
            rowS = new float[Rows + 1];
            colX = new float[Cols + 1];
            var idx = new int[Cols * Rows * 6];
            int t = 0;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int v = r * (Cols + 1) + c;
                    idx[t++] = v; idx[t++] = v + Cols + 1; idx[t++] = v + 1;
                    idx[t++] = v + 1; idx[t++] = v + Cols + 1; idx[t++] = v + Cols + 2;
                }
            mesh = new Mesh { name = "sky" };
            mesh.MarkDynamic();
            BuildGrid(16f / 9f);
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = idx;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(20f, 20f, 1f));

            var go = new GameObject("Sky");
            go.transform.SetParent(transform, false);
            sky = go.transform;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MakeMaterial();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            MakeVeil();
        }

        // The distance veil (RSG-T144). The same painted sky drawn again over the scene, stronger the farther off what
        // lies behind it is: clear up to VeilStart, nothing but sky from VeilEnd on. Scenery must arrive beyond VeilEnd,
        // so nothing is ever seen to appear; it comes out of the haze.
        public static float VeilStart { get; private set; } = 78f;      // distance from the camera
        public static float VeilEnd { get; private set; } = 136f;

        static readonly System.Collections.Generic.List<(Material m, System.Action<Material> set)> hazed = new System.Collections.Generic.List<(Material, System.Action<Material>)>();
        /// <summary>A material that goes by the haze's distances: set now, and again whenever they change (RSG-T292).</summary>
        public static void Hazed(Material m, System.Action<Material> set) { set(m); hazed.Add((m, set)); }

        /// <summary>The View Distance option, 0 to 1: the haze comes closer, never further, so what arrives still arrives unseen.</summary>
        public static void SetView(float k)
        {
            VeilStart = Mathf.Lerp(46f, 78f, k);
            VeilEnd = Mathf.Lerp(84f, 136f, k);
            hazed.RemoveAll(h => h.m == null);
            foreach (var (m, set) in hazed) set(m);
            if (Juice.I != null && Juice.I.Cam != null) Juice.I.Cam.farClipPlane = k > 0.99f ? 400f : VeilEnd + 60f;
        }
        const int LandmarkQueue = 2950;

        void MakeVeil()
        {
            Shader s = Resources.Load<Shader>("Shaders/Veil");
            if (s == null || !s.isSupported) { Debug.LogWarning("[StarGyre] no distance veil on this device"); return; }
            var m = new Material(s) { name = "veil" };
            Hazed(m, x => { x.SetFloat("_VeilStart", VeilStart); x.SetFloat("_VeilEnd", VeilEnd); });
            var go = new GameObject("Veil");
            go.transform.SetParent(sky, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>Keep something that stands far off on purpose (a sun, a planet, the stars) in sight: drawn after the veil.</summary>
        public static void Landmark(Transform root)
        {
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterial = Landmark(r.sharedMaterial);
                r.shadowCastingMode = ShadowCastingMode.Off;        // too far off to stand in anything's light (RSG-T323)
            }
        }

        /// <summary>The same for a material of the scenery's own, without making a copy, so it still takes each stage's palette.</summary>
        public static Material Keep(Material m) { m.renderQueue = LandmarkQueue; return m; }

        public static Material Landmark(Material m)
        {
            if (m.renderQueue == LandmarkQueue) return m;
            m = new Material(m) { renderQueue = LandmarkQueue };
            if (m.HasProperty("_CameraFadeParams")) m.SetVector("_CameraFadeParams", new Vector4(-1f, 1f, 0f, 0f));     // no distance dims it
            return m;
        }

        /// <summary>The shipped vertex-colour material (made by the build script) set to draw behind everything.</summary>
        static Material MakeMaterial()
        {
            Material baseMat = Resources.Load<Material>("Materials/sky-vertex-00");
            Material m;
            if (baseMat != null) m = new Material(baseMat);
            else
            {
                Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                m = s != null ? new Material(s) : new Material(Resources.Load<Material>("Materials/glow-unlit-00"));
            }
            m.name = "sky";
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetColor("_BaseColor", Color.white);
            m.renderQueue = (int)RenderQueue.Background;
            // A depth prepass or shadow map must never see it, or it would hide the world behind a one-unit wall.
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("DepthNormals", false);
            m.SetShaderPassEnabled("DepthNormalsOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("MotionVectors", false);
            return m;
        }

        /// <summary>Lay the grid out in screen half-heights, wide enough to cover the screen at any roll.</summary>
        void BuildGrid(float aspect)
        {
            builtAspect = aspect;
            float cover = Mathf.Sqrt(1f + aspect * aspect) * 1.1f + 0.1f;   // the screen's half-diagonal, plus shake room
            float halfW = cover;
            for (int c = 0; c <= Cols; c++) colX[c] = Mathf.Lerp(-halfW, halfW, c / (float)Cols);
            float up = cover - Horizon, down = cover + Horizon;
            for (int r = 0; r <= Rows; r++)
            {
                float s = Mathf.Lerp(-1f, 1f, r / (float)Rows);
                rowS[r] = s;
                float k = Mathf.Pow(Mathf.Abs(s), 1.7f);
                rowT[r] = s >= 0f ? k * Mathf.Max(up, Extent) : -k * Mathf.Max(down, Extent);
            }
            for (int r = 0; r <= Rows; r++)
                for (int c = 0; c <= Cols; c++)
                    verts[r * (Cols + 1) + c] = new Vector3(colX[c], rowT[r] + Horizon, 0f);
            mesh.vertices = verts;
        }

        void LateUpdate()
        {
            if (Juice.I == null || Juice.I.Cam == null) return;
            Camera cam = Juice.I.Cam;
            float aspect = cam.aspect;
            if (Mathf.Abs(aspect - builtAspect) > 0.01f) BuildGrid(aspect);

            // Level with the world, a unit ahead of the camera, scaled so one unit is half the screen's height.
            Transform ct = cam.transform;
            Vector3 fwd = ct.forward;
            sky.SetPositionAndRotation(ct.position + fwd * Distance, Quaternion.LookRotation(fwd, Vector3.up));
            float h = Distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            sky.localScale = new Vector3(h, h, 1f);

            Paint(cam.backgroundColor, RenderSettings.fog ? RenderSettings.fogColor : cam.backgroundColor);
        }

        void Paint(Color bg, Color fog)
        {
            Theme theme = Juice.I.Theme;
            bool space = theme == null || theme.Scenery == Scenery.None;
            float strength = space ? 0.35f : 1f;     // open space keeps it to a faint wash

            // The deep top: darker and a touch more saturated than the clear colour.
            float grey = (bg.r + bg.g + bg.b) / 3f;
            Color top = new Color(bg.r + (bg.r - grey) * 0.5f, bg.g + (bg.g - grey) * 0.5f, bg.b + (bg.b - grey) * 0.5f) * 0.5f;
            top = Clamp0(top);
            // The horizon band: the fog colour, brightened.
            Color horizon = Color.Lerp(bg, fog * 1.3f + new Color(0.01f, 0.01f, 0.015f), space ? 0.55f : 1f);
            Color bottom = Color.Lerp(bg, fog, 0.35f) * 0.75f;
            // Bright fog (Frostfall's white-blue) would blow the glow out to a flat white bar under bloom, so it tapers.
            float fogLum = fog.r * 0.3f + fog.g * 0.59f + fog.b * 0.11f;
            Color glow = (fog * (0.7f / (1f + fogLum * 2.5f)) + new Color(0.02f, 0.02f, 0.03f)) * strength;
            Color haze = Color.Lerp(fog, Color.white, 0.25f) * (0.16f * strength);

            float time = Time.time;
            for (int r = 0; r <= Rows; r++)
            {
                float t = rowT[r];
                float s = rowS[r];
                Color baseCol;
                if (t >= 0f)
                {
                    // Horizon to the plain clear colour over the lower half of the sky, then on up into the deep top.
                    baseCol = t < 0.5f
                        ? Color.Lerp(horizon, bg, Smooth(t / 0.5f))
                        : Color.Lerp(bg, top, Smooth(Mathf.Clamp01((t - 0.5f) / 1.1f)));
                }
                else if (space) baseCol = Color.Lerp(horizon, bottom, Smooth(Mathf.Clamp01(-t / 0.55f)));
                // The ground, and the foot of the walls, go into the distance here: mist of the fog's own colour, and only well below
                // that the dark (RSG-T287). Otherwise the floor seems to stop short and what stands on it hangs over a pit.
                else baseCol = Color.Lerp(Color.Lerp(horizon, fog, Smooth(Mathf.Clamp01(-t / 0.14f))), bottom, Smooth(Mathf.Clamp01((-t - 0.42f) / 0.7f)));

                // The haze is brightest at the horizon, over a wide soft band. No sharp line in it: that read as a beam across the way (RSG-T287).
                float g = space ? Mathf.Exp(-(t * t) / (0.1f * 0.1f)) * 0.3f + Mathf.Exp(-(t * t) / (0.26f * 0.26f)) * 0.4f : Mathf.Exp(-(t * t) / (0.34f * 0.34f)) * 0.5f;
                baseCol += glow * g;

                // Haze bands, evenly spaced in the bunched row space, so they thin out towards the horizon like layers
                // seen in perspective, and fade with height. Fainter below the horizon (a reflection of the sky).
                float a = Mathf.Abs(s);
                float band = Mathf.Cos(a * 6.2832f * 5.5f + 0.6f);
                band = band > 0f ? band * band * band * band : 0f;
                float fade = Mathf.Exp(-a * 3.2f) * (s >= 0f ? 1f : 0.45f) * Smooth(Mathf.Clamp01(a * 14f));
                int bandIndex = (int)(a * 5.5f + 0.5f);
                float speed = 0.05f + 0.03f * (bandIndex % 3);
                float phase = bandIndex * 1.7f;
                float freq = 0.7f + 0.35f * (bandIndex % 4);

                int row = r * (Cols + 1);
                for (int c = 0; c <= Cols; c++)
                {
                    Color col = baseCol;
                    if (band > 0f && fade > 0.001f)
                    {
                        float x = colX[c];
                        float m = 0.5f + 0.5f * Mathf.Sin(x * freq + time * speed + phase);
                        float m2 = 0.5f + 0.5f * Mathf.Sin(x * freq * 2.3f - time * speed * 0.6f + phase * 2.1f);
                        col += haze * (band * fade * (0.25f + 0.75f * m * m2));
                    }
                    col.a = 1f;
                    colors[row + c] = linear ? col.linear : col;
                }
            }
            mesh.SetColors(colors);
        }

        static float Smooth(float x) => x * x * (3f - 2f * x);
        static Color Clamp0(Color c) => new Color(Mathf.Max(0f, c.r), Mathf.Max(0f, c.g), Mathf.Max(0f, c.b), 1f);
    }
}
