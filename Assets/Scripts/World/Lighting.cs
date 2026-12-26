using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace StarGyre
{
    /// <summary>
    /// What gives a place its depth (RSG-T323): a key light from the side whose shadows fall across it, light from above, level and below
    /// in the place's own colours, darkness in corners and joints, the light of the engine, guns and blasts on what stands near, and the
    /// grade over it all. Every part has a strength from 0 to 1 that may change at any time; at 0 it draws nothing.
    /// </summary>
    [DefaultExecutionOrder(200)]        // after the scenery has set its haze for the frame
    public sealed class Lighting : MonoBehaviour
    {
        // ---------------------------------------------------------------- the knobs

        /// <summary>Shadows: up to 0.4 near and coarse, up to 0.8 to 90 away, above that fine and to 110.</summary>
        public static float Shadows = 0.75f;
        /// <summary>Dark corners: strength, and how carefully they are looked for.</summary>
        public static float Occlusion = 0.8f;
        /// <summary>Light from things, and the shine it and the sky leave on smooth surfaces.</summary>
        public static float Lights = 1f;
        /// <summary>Tone, contrast, the split of warm and cool.</summary>
        public static float Grade = 1f;
        /// <summary>Blur while the view itself rolls fast.</summary>
        public static float MotionBlur = 0f;
        /// <summary>Texture sharpness: under 0.25 half size, then sharper at a slant.</summary>
        public static float Sharpness = 0.75f;
        /// <summary>Smoothing of edges: 0 none, 1 fast (FXAA), 2 better (SMAA).</summary>
        public static int Smoothing = 1;

        /// <summary>A boss's last light: added to the light from everywhere, until set back to black.</summary>
        public static Color Flood = Color.black;

        /// <summary>The two lights Juice makes.</summary>
        internal static Light Key, Fill;

        // ---------------------------------------------------------------- who throws a shadow

        static Shader skin, lit;

        /// <summary>Whether something of this material throws a shadow: solid scenery, hulls and the ship; no glow, haze or far landmark.</summary>
        public static bool Casts(Material m)
        {
            if (m == null) return false;
            int queue = m.renderQueue;
            if (queue >= 2500 && queue != DangerSlice.ShipQueue) return false;
            Shader s = m.shader;
            if (s == skin || s == lit) return s != null;
            if (skin == null && s.name == "StarGyre/Skin") { skin = s; return true; }
            if (lit == null && s.name == "Universal Render Pipeline/Lit") { lit = s; return true; }
            return false;
        }

        // ---------------------------------------------------------------- light from things

        const int Lamps = 8, Blasts = 4, Lanterns = 3;      // engine, guns near and far, enemy fire; then blasts. Lanterns light plain hulls too.
        struct Blow { public Vector3 At; public Color C; public float Size, Age, Life, Reach; }
        static readonly Blow[] blows = new Blow[Blasts];

        /// <summary>Something blew up: it lights what stands round it and dies away. size as for Vfx.Fireball.</summary>
        public static void Blast(Vector3 at, float size, Color tint)
        {
            int slot = 0;
            float least = float.MaxValue;
            for (int i = 0; i < Blasts; i++)
            {
                float left = blows[i].Life > 0f ? blows[i].Size * Mathf.Clamp01(1f - blows[i].Age / blows[i].Life) : 0f;
                // Blows that come together burn as one light, so a string of them does not flicker.
                if (left > 0.15f && blows[i].Age < 0.25f && (blows[i].At - at).sqrMagnitude < 36f) { slot = i; least = 0f; break; }
                if (left < least) { least = left; slot = i; }
            }
            if (least > size) return;
            float root = Mathf.Sqrt(Mathf.Clamp(size, 0.2f, 9f));
            blows[slot] = new Blow
            {
                At = at, Size = size, Life = 0.35f + 0.22f * root, Reach = 9f + 8f * root,
                C = Color.Lerp(new Color(1f, 0.56f, 0.24f), tint, 0.25f) * (0.75f + 0.3f * root),
            };
        }

        readonly Vector4[] lampAt = new Vector4[Lamps], lampLight = new Vector4[Lamps];
        readonly Vector3[] fire = new Vector3[8];
        readonly Light[] lanterns = new Light[Lanterns];
        float gun, hostile;
        Vector3 hostileAt;
        int lamps;

        void Lamp(Vector3 at, float reach, Color c, float k)
        {
            if (k <= 0.004f || lamps >= Lamps) return;
            lampAt[lamps] = new Vector4(at.x, at.y, at.z, 1f / (reach * reach));
            lampLight[lamps++] = new Vector4(c.r * k, c.g * k, c.b * k, 0f);
        }

        void Burn(float dt)
        {
            lamps = 0;
            Game g = Game.I;
            PlayerShip p = g != null ? g.Player : null;
            bool flying = p != null && p.Alive && p.gameObject.activeInHierarchy;
            float on = Mathf.Clamp01(Lights);
            if (on > 0f && flying)
            {
                Vector3 at = p.Position;
                float flicker = 0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 9f, 0.3f);
                Lamp(at * 1.06f + new Vector3(0f, 0f, -1.4f), 13f, Look.ShipEngine, 0.62f * flicker * on);
                // The stream of shots is one steady light close by and one down the lane, never a flash for each: nine a second would strobe.
                float firing = g.Shots != null ? Mathf.Clamp01(g.Shots.PlayerShotCount / 5f) : 0f;
                gun = Mathf.Lerp(gun, firing, 1f - Mathf.Exp(-dt * 7f));
                Color c = p.Power > 2 ? new Color(0.3f, 0.6f, 1f) : Look.PlayerShot;
                Lamp(Tunnel.Point(p.Angle, 7f, 1.05f), 14f, c, 0.3f * gun * on);
                Lamp(Tunnel.Point(p.Angle, 36f, 1.1f), 26f, c, 0.34f * gun * on);
            }
            else gun = 0f;
            int n = on > 0f && g != null && g.Shots != null ? g.Shots.Hostile(fire) : 0;
            if (n > 0)
            {
                Vector3 mid = Vector3.zero;
                for (int i = 0; i < n; i++) mid += fire[i];
                mid /= n;
                hostileAt = hostile < 0.02f ? mid : Vector3.Lerp(hostileAt, mid, 1f - Mathf.Exp(-dt * 6f));
            }
            hostile = Mathf.Lerp(hostile, Mathf.Clamp01(n / 3f), 1f - Mathf.Exp(-dt * 5f));
            Lamp(hostileAt, 17f, Look.EnemyShot, 0.4f * hostile * on);

            for (int i = 0; i < Blasts; i++)
            {
                float k = 0f;
                if (blows[i].Life > 0f)
                {
                    blows[i].Age += dt;
                    float t = blows[i].Age / blows[i].Life;
                    if (t >= 1f) blows[i].Life = 0f;
                    else k = Mathf.Clamp01(t * 14f + 0.35f) * (1f - t) * (1f - t);
                    Lamp(blows[i].At, blows[i].Reach, blows[i].C, k * on);
                }
                if (i >= Lanterns) continue;
                Light l = lanterns[i];
                bool burn = k * on > 0.01f;
                if (l.enabled != burn) l.enabled = burn;
                if (!burn) continue;
                // Never close on a hull: this kind of light has no upper bound at no distance.
                l.transform.position = blows[i].At + Vector3.back * 2.5f;
                l.range = blows[i].Reach;
                l.color = blows[i].C;
                l.intensity = 9f * k * on;
            }
            Shader.SetGlobalVectorArray(LampAt, lampAt);
            Shader.SetGlobalVectorArray(LampLight, lampLight);
        }

        // ---------------------------------------------------------------- the light of a place

        static readonly int Shade = Shader.PropertyToID("_Shade"), AroundSky = Shader.PropertyToID("_AroundSky"), AroundMid = Shader.PropertyToID("_AroundMid"),
            AroundGround = Shader.PropertyToID("_AroundGround"), FillFrom = Shader.PropertyToID("_FillFrom"), FillLight = Shader.PropertyToID("_FillLight"),
            LampAt = Shader.PropertyToID("_LampAt"), LampLight = Shader.PropertyToID("_LampLight");

        struct Mood { public Vector3 From; public float Key, Around; public bool Hot; }
        static Mood M(float x, float y, float z, float key, float around = 1f, bool hot = false) => new Mood { From = new Vector3(x, y, z).normalized, Key = key, Around = around, Hot = hot };

        /// <summary>Where the key light stands in each kind of place. It is always to one side, so walls differ and shadows cross the view,
        /// and never beyond the scenery: what you fly at is never a black shape.</summary>
        static Mood Of(Theme t)
        {
            if (t == null) return M(-0.62f, 0.6f, -0.5f, 1.55f);
            switch (t.Scenery)
            {
                // Open space: one hard sun and little else.
                case Scenery.None: case Scenery.Asteroids: case Scenery.Battle: case Scenery.Graveyard: case Scenery.RingPlane: case Scenery.ShatteredMoon: case Scenery.BlackHole:
                    return M(-0.8f, 0.36f, -0.48f, 1.75f, 0.82f);
                // A low sun over open ground: long shadows.
                case Scenery.Dunes: case Scenery.SaltCliffs: case Scenery.SignalPlain: case Scenery.Antennas: case Scenery.Tollway: case Scenery.TruceLine: case Scenery.FallenLine: case Scenery.Bones:
                    return M(-0.8f, 0.42f, -0.42f, 1.7f);
                // Down through water, leaves or a high opening.
                case Scenery.Ocean: case Scenery.Reef: case Scenery.Jungle: case Scenery.Canopy: case Scenery.Crevasse: case Scenery.SlotCanyon: case Scenery.Cathedral: case Scenery.Geode:
                    return M(-0.42f, 0.82f, -0.4f, 1.6f);
                // Lit from under: the fire is the ground.
                case Scenery.Lava: case Scenery.StoneRiver: case Scenery.Basalt: case Scenery.Foundry:
                    return M(-0.55f, 0.68f, -0.48f, 1.25f, 1f, true);
                default: return M(-0.62f, 0.6f, -0.5f, 1.55f);
            }
        }

        /// <summary>A colour's hue at full brightness, mixed into white.</summary>
        static Color Hue(Color c, float amount)
        {
            float most = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (most < 0.012f) return Color.white;
            float inv = 1f / most;
            Color h = Color.Lerp(Color.white, new Color(c.r * inv, c.g * inv, c.b * inv), amount);
            float grey = 0.3f * h.r + 0.59f * h.g + 0.11f * h.b;
            return h * Mathf.Min(1.5f, 1f / Mathf.Max(0.3f, grey) * 0.92f);
        }

        Vector3 from = new Vector3(-0.62f, 0.6f, -0.5f);
        Color sky, mid, ground, keyColour = Color.white, fillColour = Color.grey, hue = Color.white;
        Color toldSky = Color.clear, toldGround = Color.clear;
        float keyLevel = 1.5f, warm = 0.5f;
        Theme shown;
        float settle;

        void Place(float dt)
        {
            Theme t = Juice.I != null ? Juice.I.Theme : null;
            if (t != shown) { shown = t; settle = 2.5f; looks = 0; closed = 0f; }
            settle -= dt;
            Mood m = Of(t);
            Color fog = RenderSettings.fog ? RenderSettings.fogColor : new Color(0.03f, 0.03f, 0.06f);
            float most = Mathf.Max(fog.r, Mathf.Max(fog.g, fog.b), 0.012f), lum = 0.3f * fog.r + 0.59f * fog.g + 0.11f * fog.b;
            float warmth = Mathf.Clamp01(0.5f + (fog.r - fog.b) / most * 0.7f);

            // A cold place gets a warm key and a warm one a pale key, so the light stands off the haze instead of being more of it.
            Color wantKey = Color.Lerp(new Color(1f, 0.89f, 0.74f), new Color(0.96f, 0.95f, 1f), warmth);
            Color wantFill = Color.Lerp(Hue(fog, 0.65f), new Color(0.5f, 0.68f, 1.05f), warmth) * 0.36f;
            float level = m.Around * (1f + Mathf.Min(0.5f, lum));
            Color wantSky = Hue(fog, 0.42f) * (0.4f * level), wantMid = Hue(fog, 0.55f) * (0.28f * level);
            Color wantGround = m.Hot ? Hue(Color.Lerp(fog, t.Accent, 0.5f), 0.9f) * 0.42f : Hue(t != null ? t.Rock : fog, 0.5f) * (0.17f * level);

            float k = 1f - Mathf.Exp(-dt * 2.2f);
            if (toldSky.a == 0f) k = 1f;                // the first frame
            from = Vector3.Slerp(from, m.From, k).normalized;
            keyLevel = Mathf.Lerp(keyLevel, m.Key, k);
            keyColour = Color.Lerp(keyColour, wantKey, k); fillColour = Color.Lerp(fillColour, wantFill, k);
            sky = Color.Lerp(sky, wantSky, k); mid = Color.Lerp(mid, wantMid, k); ground = Color.Lerp(ground, wantGround, k);
            hue = Color.Lerp(hue, Hue(fog, 1f), k);
            warm = Mathf.Lerp(warm, warmth, k);

            Vector3 other = new Vector3(-from.x, -0.22f, -0.28f).normalized;
            if (Key != null)
            {
                Key.transform.rotation = Quaternion.LookRotation(-from);
                Key.color = keyColour;
                Key.intensity = keyLevel;
            }
            if (Fill != null)
            {
                Fill.transform.rotation = Quaternion.LookRotation(-other);
                Fill.color = fillColour;
                Fill.intensity = 1f;
            }
            Shader.SetGlobalVector(FillFrom, other);
            Shader.SetGlobalVector(FillLight, fillColour);
            Shader.SetGlobalVector(AroundSky, One(sky + Flood)); Shader.SetGlobalVector(AroundMid, One(mid + Flood)); Shader.SetGlobalVector(AroundGround, One(ground + Flood));

            // What is not skinned takes it from Unity, which works it out afresh at each change: only when it shows.
            Color s = sky + Flood, b = ground + Flood;
            if (Far(s, toldSky) || Far(b, toldGround))
            {
                toldSky = new Color(s.r, s.g, s.b, 1f); toldGround = b;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = s;
                RenderSettings.ambientEquatorColor = mid + Flood;
                RenderSettings.ambientGroundColor = b;
            }
        }
        static Vector4 One(Color c) => new Vector4(c.r, c.g, c.b, 1f);
        static bool Far(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 0.012f || b.a == 0f;

        // ---------------------------------------------------------------- shadows

        // Under a roof or down in a cut the scenery would put everything in its own shade. So it is looked at, a line at a time toward the
        // light, whether the place is shut in; there the walls stop throwing shadows, and only what stands inside them does.
        const float Inside = 12.3f, Open = 90f;
        float closed, reach = Open, lookIn;
        int looks, told = -1;

        void Look4Sky(float dt)
        {
            Railscape rail = Railscape.I;
            lookIn -= dt;
            if (rail != null && lookIn <= 0f)
            {
                lookIn = settle > 0f ? 0.05f : 0.2f;
                float z = 6f + looks * 37 % 90;
                bool shut = Solid.Shades(rail.Bend(z) + new Vector3(0f, 0f, z) + from * 10f, from, 65f);
                looks++;
                closed = Mathf.Lerp(closed, shut ? 1f : 0f, looks < 8 ? 1f / looks : 0.12f);
            }
            bool inside = reach < Open - 1f ? closed > 0.35f : closed > 0.6f;
            reach = Mathf.MoveTowards(reach, inside ? Inside : Open, dt * 60f);
        }

        void Shadow(float dt)
        {
            float s = Mathf.Clamp01(Shadows);
            if (!SystemInfo.supportsShadows || Key == null) s = 0f;
            int step = s <= 0f ? 0 : s <= 0.4f ? 1 : s <= 0.8f ? 2 : 3;
            if (step != told) Tell(step);
            if (step == 0) return;
            Look4Sky(dt);
            Key.shadowStrength = 0.88f * Mathf.Clamp01(s * 5f) * Mathf.Lerp(0.8f, 1f, Mathf.InverseLerp(Inside, 40f, reach));
        }

        void Tell(int step)
        {
            told = step;
            if (Key != null) Key.shadows = step == 0 ? LightShadows.None : LightShadows.Soft;
            if (step == 0) return;
            UniversalRenderPipelineAsset urp = UniversalRenderPipeline.asset;
            if (urp != null)
            {
                urp.mainLightShadowmapResolution = step == 1 ? 1024 : step == 2 ? 2048 : 4096;
                urp.mainLightShadowmapDepthBits = DepthBits.Depth32;        // the ground's pieces are hundreds of metres across: 16 is too few
            }
            Key.GetUniversalAdditionalLightData().softShadowQuality = step == 1 ? SoftShadowQuality.Low : SoftShadowQuality.Medium;
            // From the camera, which is 16 behind the ship: the ship and what it is among always has the finest map.
            far.maxShadowDistance.Override(step == 1 ? 60f : step == 2 ? 90f : 110f);
            far.cascadeCount.Override(step + 1);
            far.cascadeSplit0.Override(step == 1 ? 0.45f : step == 2 ? 0.28f : 0.2f);
            far.cascadeSplit1.Override(step == 2 ? 0.58f : 0.4f);
            far.cascadeSplit2.Override(0.66f);
            far.lastCascadeBorder.Override(0.25f);
        }

        // ---------------------------------------------------------------- the grade

        VolumeProfile look, frame;
        Volume grade;
        ShadowsVolumeOverride far;
        ColorAdjustments adjust;
        SplitToning split;
        MotionBlur blur;
        float rolled;
        bool rolledKnown;

        void MakeVolumes()
        {
            frame = ScriptableObject.CreateInstance<VolumeProfile>();
            far = frame.Add<ShadowsVolumeOverride>();
            blur = frame.Add<MotionBlur>();
            blur.mode.Override(MotionBlurMode.CameraOnly);
            blur.quality.Override(MotionBlurQuality.Low);
            blur.clamp.Override(0.025f);
            blur.intensity.Override(0f);
            Add("Shadows and Blur", frame, 1f);

            look = ScriptableObject.CreateInstance<VolumeProfile>();
            look.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            adjust = look.Add<ColorAdjustments>();
            adjust.postExposure.Override(0.1f);        // Neutral takes a little off the middle
            adjust.contrast.Override(14f);
            adjust.saturation.Override(7f);
            split = look.Add<SplitToning>();
            split.balance.Override(-15f);
            grade = Add("Grade", look, 2f);
        }

        Volume Add(string name, VolumeProfile profile, float priority)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = priority;
            v.sharedProfile = profile;
            return v;
        }

        void Colour(float dt)
        {
            float g = Mathf.Clamp01(Grade);
            if (grade.enabled != g > 0f) grade.enabled = g > 0f;
            if (g > 0f)
            {
                grade.weight = g;
                // Shadows lean to the place's own hue, lights to its key: half grey is no change.
                split.shadows.Override(Color.Lerp(new Color(0.5f, 0.5f, 0.5f), hue * 0.45f, 0.3f));
                split.highlights.Override(Color.Lerp(new Color(0.5f, 0.5f, 0.5f), keyColour * 0.5f, 0.45f));
            }
            Camera cam = Juice.I != null ? Juice.I.Cam : null;
            if (cam == null) return;
            float z = cam.transform.eulerAngles.z, rate = rolledKnown && dt > 0f ? Mathf.Abs(Mathf.DeltaAngle(rolled, z)) / dt : 0f;
            rolled = z;
            rolledKnown = true;
            float smear = Mathf.Clamp01(MotionBlur) * 0.5f * Mathf.InverseLerp(35f, 160f, rate);
            blur.intensity.Override(Mathf.MoveTowards(blur.intensity.value, smear, dt * 4f));       // at 0 nothing is drawn for it
        }

        float toldSharp = -1f;
        int toldSmooth = -1;

        void Fineness()
        {
            if (Smoothing != toldSmooth && Juice.I != null && Juice.I.Cam != null)
            {
                toldSmooth = Smoothing;
                var extra = Juice.I.Cam.GetUniversalAdditionalCameraData();
                extra.antialiasing = Smoothing <= 0 ? AntialiasingMode.None : Smoothing == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                extra.antialiasingQuality = AntialiasingQuality.High;
            }
            if (Sharpness == toldSharp) return;
            toldSharp = Sharpness;
            int less = Sharpness < 0.25f ? 1 : 0;
            if (QualitySettings.globalTextureMipmapLimit != less) QualitySettings.globalTextureMipmapLimit = less;
            QualitySettings.anisotropicFiltering = Sharpness < 0.25f ? AnisotropicFiltering.Disable : AnisotropicFiltering.ForceEnable;
            int slant = Sharpness < 0.5f ? 2 : Sharpness < 0.9f ? 8 : 16;
            Texture.SetGlobalAnisotropicFilteringLimits(slant, slant);
        }

        // ---------------------------------------------------------------- dark corners

        /// <summary>Two draws between the solid scene and everything soft: the corners looked for at half size, then laid over.</summary>
        sealed class Corners : ScriptableRenderPass
        {
            static readonly int View = Shader.PropertyToID("_OccView"), How = Shader.PropertyToID("_OccHow"), Size = Shader.PropertyToID("_OccSize"), Picture = Shader.PropertyToID("_OccPicture"), Fog = Shader.PropertyToID("_OccFog");
            readonly Material m;
            sealed class Data { public Material M; public int Pass; }

            public Corners(Material material)
            {
                m = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;      // after the depth picture, before the veil and the ship
                profilingSampler = new ProfilingSampler("Dark Corners");
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var res = frameData.Get<UniversalResourceData>();
                var cam = frameData.Get<UniversalCameraData>();
                TextureHandle depth = res.cameraDepthTexture, colour = res.activeColorTexture;
                if (!depth.IsValid() || !colour.IsValid()) return;
                int w = Mathf.Max(1, cam.cameraTargetDescriptor.width / 2), h = Mathf.Max(1, cam.cameraTargetDescriptor.height / 2);
                float half = Mathf.Tan(cam.camera.fieldOfView * 0.5f * Mathf.Deg2Rad), k = Mathf.Clamp01(Occlusion);
                m.SetVector(View, new Vector4(half * w / h, half, h * 0.5f / half, 110f));
                m.SetVector(How, new Vector4(Mathf.Lerp(0.55f, 0.95f, k), 3.6f, k < 0.5f ? 6 : k < 0.9f ? 10 : 16, 0f));
                m.SetVector(Size, new Vector4(1f / w, 1f / h, w, h));
                float clear = 1f / Mathf.Max(1f, RenderSettings.fogEndDistance - RenderSettings.fogStartDistance);
                m.SetVector(Fog, RenderSettings.fog ? new Vector4(-clear, RenderSettings.fogEndDistance * clear, 0f, 0f) : new Vector4(0f, 1f, 0f, 0f));
                TextureHandle small = graph.CreateTexture(new TextureDesc(w, h)
                    { name = "Dark Corners", format = GraphicsFormat.R16G16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, clearBuffer = false });
                using (var b = graph.AddRasterRenderPass<Data>("Dark Corners", out Data d, profilingSampler))
                {
                    d.M = m; d.Pass = 0;
                    b.UseTexture(depth);
                    b.SetRenderAttachment(small, 0);
                    b.SetGlobalTextureAfterPass(small, Picture);
                    b.SetRenderFunc(static (Data x, RasterGraphContext c) => c.cmd.DrawProcedural(Matrix4x4.identity, x.M, x.Pass, MeshTopology.Triangles, 3, 1));
                }
                using (var b = graph.AddRasterRenderPass<Data>("Dark Corners Over", out Data d, profilingSampler))
                {
                    d.M = m; d.Pass = 1;
                    b.UseTexture(depth);
                    b.UseTexture(small);
                    b.SetRenderAttachment(colour, 0, AccessFlags.ReadWrite);
                    b.SetRenderFunc(static (Data x, RasterGraphContext c) => c.cmd.DrawProcedural(Matrix4x4.identity, x.M, x.Pass, MeshTopology.Triangles, 3, 1));
                }
            }
        }

        Corners corners;
        Material cornerPaint;

        void OnCamera(ScriptableRenderContext context, Camera cam)
        {
            if (corners == null || Occlusion <= 0.01f || Juice.I == null || cam != Juice.I.Cam) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(corners);
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += OnCamera;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnCamera;

        void OnDestroy()
        {
            if (cornerPaint != null) Destroy(cornerPaint);
            if (look != null) Destroy(look);
            if (frame != null) Destroy(frame);
        }

        // ---------------------------------------------------------------- the frame

        void Awake()
        {
            Flood = Color.black;
            for (int i = 0; i < Blasts; i++) blows[i] = default;
            MakeVolumes();
            for (int i = 0; i < Lanterns; i++)
            {
                var go = new GameObject("Blast Light");
                go.transform.SetParent(transform, false);
                Light l = lanterns[i] = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.enabled = false;
            }
            Shader s = Resources.Load<Shader>("Shaders/Occlusion");
            if (s == null || !s.isSupported || !SystemInfo.IsFormatSupported(GraphicsFormat.R16G16_SFloat, GraphicsFormatUsage.Render))
            { Debug.LogWarning("[StarGyre] no dark corners on this device"); return; }
            cornerPaint = new Material(s) { name = "dark corners" };
            corners = new Corners(cornerPaint);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            Place(dt);
            Shadow(dt);
            Burn(dt);
            Colour(Time.deltaTime);
            Fineness();
            Shader.SetGlobalVector(Shade, new Vector4(told > 0 ? 1f : 0f, reach < Open - 1f ? reach : 1e5f, lamps, Mathf.Clamp01(Lights)));
        }
    }
}
