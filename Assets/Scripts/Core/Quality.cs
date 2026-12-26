using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace StarGyre
{
    /// <summary>
    /// How much the game draws (RSG-T292): the player's choices from the Graphics page, and a governor that takes some of it away
    /// while frames come late and gives it back when there is room. What only dresses a place goes first and the sharpness of the
    /// picture last; nothing that can be hit, or that warns of it, is ever touched.
    /// </summary>
    public sealed class Quality : MonoBehaviour
    {
        /// <summary>What is on offer for the frame rate; 0 is the screen's own.</summary>
        public static readonly int[] Rates = { 0, 30, 60, 90, 120, 144, 240 };

        /// <summary>One thing that can be drawn less of: told how much of it to draw, 0 to 1, whenever that changes.</summary>
        sealed class Part { public Func<float> Chosen; public Action<float> Tell; public float From, To, Least, Told = -1f; }

        static readonly List<Part> parts = new List<Part>();

        /// <summary>From and To: the stretch of the governor's scale, 0 to 1, over which this goes from what was chosen to Least of it.</summary>
        static void Add(float from, float to, float least, Func<float> chosen, Action<float> tell) => parts.Add(new Part { From = from, To = to, Least = least, Chosen = chosen, Tell = tell });

        static Quality()
        {
            TuningData D() => Tuning.D;
            Add(1f, 1f, 1f, () => D().props, v => Props.Amount = v);
            Add(1f, 1f, 1f, () => D().weathering ? 1f : 0f, v => Smatter.On = v > 0.5f);
            Add(0.2f, 0.45f, 0.35f, () => D().air, v => Atmosphere.Density = v);
            Add(0.3f, 0.5f, 0f, () => D().rays, v => Atmosphere.Rays = v);
            Add(0.4f, 0.65f, 0f, () => D().clouds, v => Churn.Quality = v * 2f);
            Add(0.85f, 1f, 0.85f, () => D().renderScale, v => { if (UniversalRenderPipeline.asset != null) UniversalRenderPipeline.asset.renderScale = Mathf.Clamp(v, 0.4f, 1f); });
            Add(0.5f, 0.7f, 0.5f, () => D().water, v => Water.Quality = v < 0.25f ? 0 : v < 0.75f ? 1 : 2);
            Add(0.2f, 0.25f, 0f, () => D().motionBlur, v => Lighting.MotionBlur = v);
            Add(0.45f, 0.6f, 0f, () => D().depth, v => Lighting.Occlusion = v);
            Add(0.55f, 0.75f, 0f, () => D().shadows, v => Lighting.Shadows = v);
            Add(0.6f, 0.8f, 0.3f, () => D().lights, v => Lighting.Lights = v);
            Add(1f, 1f, 1f, () => D().textures, v => Lighting.Sharpness = v);
            Add(1f, 1f, 1f, () => D().smoothEdges, v => Lighting.Smoothing = Mathf.RoundToInt(v * 2f));
            Add(1f, 1f, 1f, () => D().bloom, v => Juice.BloomStrength = v * 1.0f);
            Add(1f, 1f, 1f, () => D().viewDistance, SkyDome.SetView);
        }

        /// <summary>How far the governor has gone: 0 draws all that was chosen, 1 as little as it may.</summary>
        public static float Shed { get; private set; }

        static float asked = -1f, beat = 60f;
        /// <summary>The frames a second the governor holds to.</summary>
        public static float Target
        {
            get
            {
                if (Time.unscaledTime - asked > 3f || asked < 0f) { asked = Time.unscaledTime; beat = (float)Screen.currentResolution.refreshRateRatio.value; }      // asking the screen takes milliseconds
                float screen = beat;
                if (screen < 20f) screen = 60f;
                float want = Tuning.D.frameRate > 0 ? Tuning.D.frameRate : Mathf.Min(60f, screen);
                return Tuning.D.vsync ? Mathf.Min(want, screen) : want;
            }
        }

        const float Late = 1.12f, Patience = 0.35f;
        float mean, late, good, wait = 6f, gaveBack = -99f, holdOff = 2f;
        int stage = -1;

        void Update()
        {
            foreach (Part p in parts)
            {
                float chosen = Mathf.Clamp01(p.Chosen()), k = p.To > p.From ? Mathf.InverseLerp(p.From, p.To, Shed) : 0f;
                float v = Mathf.Round(chosen * Mathf.Lerp(1f, p.Least, k) * 100f) / 100f;
                if (v == p.Told) continue;
                p.Told = v;
                p.Tell(v);
            }
            Props.Shed = Mathf.Clamp01(Shed / 0.3f);        // what only dresses a place goes first
            FrameTimingManager.CaptureFrameTimings();
            Govern(Time.unscaledDeltaTime);
            Count(Time.unscaledDeltaTime);
        }

        // ---------------------------------------------------------------- the counter

        int frames;
        float counted;
        string fps = "";

        /// <summary>Whole frames over half a second, so the number can be read.</summary>
        void Count(float dt)
        {
            frames++;
            counted += dt;
            if (counted < 0.5f) return;
            if (Tuning.D.showFps) fps = Mathf.RoundToInt(frames / counted) + " FPS   " + (1000f * counted / frames).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms";
            frames = 0;
            counted = 0f;
        }

        void OnGUI()
        {
            if (!Tuning.D.showFps || Event.current.type != EventType.Repaint) return;
            Ui.Begin(-20);
            // Bottom right: the score, the radio and the lives have the top.
            Ui.Text(new Rect(Ui.Width - 232f, Ui.Height - 40f, 200f, 20f), fps, 13, Ui.Dim, TextAnchor.LowerRight, FontStyle.Normal);
        }

        static readonly FrameTiming[] timings = new FrameTiming[4];

        /// <summary>Whether the graphics card takes most of the time a frame may take. Where it can't be told, yes.</summary>
        static bool CardLate(float due)
        {
            uint n = FrameTimingManager.GetLatestTimings((uint)timings.Length, timings);
            double sum = 0;
            for (int i = 0; i < n; i++) sum += timings[i].gpuFrameTime;
            return sum <= 0 || sum / n > due * 800.0;
        }

        void Govern(float dt)
        {
            Game g = Game.I;
            if (!Tuning.D.autoQuality) { Shed = 0f; return; }
            if (g == null || g.State != Game.Mode.Playing || g.Paused || !Application.isFocused) { mean = 0f; late = good = 0f; return; }
            if (g.LevelIndex != stage) { stage = g.LevelIndex; holdOff = 2.5f; }      // a place being built is not a slow machine
            if (holdOff > 0f) { holdOff -= dt; mean = 0f; return; }
            float due = 1f / Mathf.Max(20f, Target);
            dt = Mathf.Min(dt, due * 4f);                       // one long hitch is not a slow machine either
            mean = mean <= 0f ? dt : Mathf.Lerp(mean, dt, 1f - Mathf.Exp(-dt * 5f));
            if (mean > due * Late)
            {
                good = 0f;
                late += dt;
                if (late < Patience) return;
                late = 0f;
                if (Time.unscaledTime - gaveBack < 6f) wait = Mathf.Min(60f, wait * 2f);      // what was just given back was too much: ask less often
                // A graphics card with time to spare is not what is late: then only what costs the processor goes, and the picture
                // stays as sharp as it was.
                Shed = Mathf.Max(Shed, Mathf.Min(CardLate(due) ? 1f : 0.5f, Shed + Mathf.Clamp((mean / due - 1f) * 0.35f, 0.04f, 0.2f)));
                return;
            }
            late = 0f;
            if (Shed <= 0f) return;
            good += dt;
            if (good < wait) return;
            good = 0f;
            gaveBack = Time.unscaledTime;
            Shed = Mathf.Max(0f, Shed - 0.07f);
        }

        // ---------------------------------------------------------------- profiles (RSG-T323)

        public const int Auto = -1, Custom = 4;
        static readonly string[] names = { "Low", "Medium", "High", "Ultra", "Custom" };

        /// <summary>props, air, rays, clouds, water, bloom, sharpness, view distance, shadows, depth, moving lights, motion blur, textures, smooth edges. No profile blurs motion: the owner wants the picture sharp.</summary>
        static readonly float[][] profiles =
        {
            new[] { 0.15f, 0.35f, 0f, 0f, 0f, 1f, 0.7f, 0.6f, 0f, 0f, 0f, 0f, 0.4f, 0.5f },
            new[] { 0.45f, 0.7f, 0.5f, 0.5f, 0.5f, 1f, 0.85f, 0.85f, 0.4f, 0.45f, 0.6f, 0f, 0.6f, 0.5f },
            new[] { 0.7f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0.75f, 0.8f, 1f, 0f, 0.8f, 0.5f },
            new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f, 1f, 1f },
        };

        public static string ProfileName => Tuning.D.profile == Auto ? "Auto Detect (" + names[found] + ")" : names[Mathf.Clamp(Tuning.D.profile, 0, Custom)];

        static int found = 2;

        /// <summary>
        /// What this machine should manage, from its graphics card, memory and processor, for the number of pixels it has to fill. The
        /// governor puts right what this gets wrong.
        /// </summary>
        static int Detect()
        {
            float card = SystemInfo.graphicsMemorySize / 1024f, ram = SystemInfo.systemMemorySize / 1024f, pixels = Screen.width * (float)Screen.height / (1920f * 1080f);
            int cores = SystemInfo.processorCount;
            if (Application.isMobilePlatform) return card > 3f && cores >= 8 ? 1 : 0;
            string name = SystemInfo.graphicsDeviceName;
            bool shared = name.Contains("Intel") && !name.Contains("Arc") || name.Contains("Radeon(TM) Graphics") || name.Contains("Vega");      // no memory of its own
            int at = shared || card < 2.5f || !SystemInfo.supportsComputeShaders ? 0 : card < 5.5f ? 1 : card < 9.5f ? 2 : 3;
            if (pixels > 3f && card < 15f) at--;
            if (ram < 7f || cores < 4) at--;
            return Mathf.Clamp(at, 0, 3);
        }

        static void Take(int profile)
        {
            float[] p = profiles[profile];
            TuningData d = Tuning.D;
            d.props = p[0]; d.air = p[1]; d.rays = p[2]; d.clouds = p[3]; d.water = p[4]; d.bloom = p[5]; d.renderScale = p[6]; d.viewDistance = p[7];
            d.shadows = p[8]; d.depth = p[9]; d.lights = p[10]; d.motionBlur = p[11]; d.textures = p[12]; d.smoothEdges = p[13];
        }

        /// <summary>The profile that is chosen, put into force: at the start, and when it changes.</summary>
        public static void Settle()
        {
            int p = Tuning.D.profile;
            if (p == Auto) Take(found = Detect());
            else if (p < Custom) Take(p);
        }

        public static void NudgeProfile(int way)
        {
            Tuning.D.profile = Mathf.Clamp(Tuning.D.profile + way, Auto, Custom);
            Settle();
        }

        void Awake()
        {
            // Drawn smaller, the picture is scaled up with its edges kept: left to itself the engine doubles pixels at some sizes.
            if (UniversalRenderPipeline.asset != null) UniversalRenderPipeline.asset.upscalingFilter = UpscalingFilterSelection.FSR;
            Settle();
            Debug.Log($"[StarGyre] graphics {ProfileName}: {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize} MB, {SystemInfo.processorCount} cores");
        }

        /// <summary>The next or the last of the frame rates on offer.</summary>
        public static void NudgeRate(int way)
        {
            int at = Mathf.Max(0, Array.IndexOf(Rates, Tuning.D.frameRate));
            Tuning.D.frameRate = Rates[Mathf.Clamp(at + way, 0, Rates.Length - 1)];
            Tuning.ApplyVSync();
        }

        static readonly List<Vector2Int> sizes = new List<Vector2Int>();

        /// <summary>Every size this screen can show, smallest first.</summary>
        public static List<Vector2Int> Sizes
        {
            get
            {
                if (sizes.Count > 0) return sizes;
                foreach (Resolution r in Screen.resolutions)
                {
                    var s = new Vector2Int(r.width, r.height);
                    if (!sizes.Contains(s)) sizes.Add(s);
                }
                sizes.Sort((a, b) => a.x != b.x ? a.x - b.x : a.y - b.y);
                return sizes;
            }
        }

        /// <summary>The next size up or down, full screen or in a window.</summary>
        public static void NudgeSize(int way)
        {
            List<Vector2Int> all = Sizes;
            if (all.Count == 0) return;
            int at = 0;
            for (int i = 0; i < all.Count; i++) if (all[i].x < Screen.width || (all[i].x == Screen.width && all[i].y <= Screen.height)) at = i;
            Vector2Int to = all[Mathf.Clamp(at + way, 0, all.Count - 1)];
            Screen.SetResolution(to.x, to.y, Screen.fullScreenMode);
        }
    }
}
