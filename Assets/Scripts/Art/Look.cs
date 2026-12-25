using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Materials for the flat-shaded neon look (RSG-T29). Two base materials ship in Resources (made by the
    /// editor build script so their URP shaders are included in players): a lit one for hulls and an unlit
    /// one for glowing trim, shots and effects. HDR colours on the unlit one are what the bloom picks up.
    /// </summary>
    public static class Look
    {
        static Material litBase, litEmissiveBase, glowBase;
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), CameraFade = Shader.PropertyToID("_CameraFadeParams");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor"), Dim = Shader.PropertyToID("_Dim");

        static void Ensure()
        {
            if (litBase != null) return;
            litBase = Resources.Load<Material>("Materials/flat-lit-00");
            litEmissiveBase = Resources.Load<Material>("Materials/flat-lit-glow-00");
            glowBase = Resources.Load<Material>("Materials/glow-unlit-00");
            if (litBase == null) litBase = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (litEmissiveBase == null) litEmissiveBase = litBase;
            if (glowBase == null) glowBase = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        }

        static long KeyOf(Color c, float glow, int kind)
        {
            int r = Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255), g = Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255), b = Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255);
            int a = Mathf.RoundToInt(Mathf.Clamp01(c.a) * 255);
            int gl = Mathf.RoundToInt(Mathf.Clamp(glow, 0f, 60f) * 10f);
            return ((long)kind << 50) | ((long)gl << 32) | ((long)r << 24) | ((long)g << 16) | ((long)b << 8) | (long)a;
        }

        /// <summary>A lit hull colour, with an optional self-glow (emission) of the same hue.</summary>
        public static Material Lit(Color c, float emission = 0f)
        {
            Ensure();
            long k = KeyOf(c, emission, 1);
            if (cache.TryGetValue(k, out Material m) && m != null) return m;
            m = new Material(emission > 0f ? litEmissiveBase : litBase) { name = "lit-" + k };
            m.SetColor(BaseColor, c);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor(EmissionColor, c * emission);
            }
            else m.SetColor(EmissionColor, Color.black);
            cache[k] = m;
            return m;
        }

        /// <summary>An unlit glowing colour; intensity above 1 blooms.</summary>
        public static Material Glow(Color c, float intensity = 2f)
        {
            Ensure();
            long k = KeyOf(c, intensity, 2);
            if (cache.TryGetValue(k, out Material m) && m != null) return m;
            m = new Material(glowBase) { name = "glow-" + k };
            Color hdr = c * intensity;
            hdr.a = c.a;
            m.SetColor(BaseColor, hdr);
            cache[k] = m;
            return m;
        }

        static Texture2D softDot;

        /// <summary>Additive, soft-edged particles (RSG-T95), coloured by each particle; intensity above 1 blooms.</summary>
        public static Material Particle(float intensity)
        {
            var source = Resources.Load<Material>("Materials/particle-add-00");
            Material m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            if (softDot == null)
            {
                const int n = 64;
                softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "soft dot", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int i = 0; i < px.Length; i++)
                {
                    float x = (i % n + 0.5f) / n * 2f - 1f, y = (i / n + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                    px[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * a * (3f - 2f * a) * 255f));
                }
                softDot.SetPixels32(px);
                softDot.Apply(false, true);
            }
            m.SetTexture("_BaseMap", softDot);
            m.SetVector(CameraFade, new Vector4(SkyDome.VeilEnd, 1f / (SkyDome.VeilStart - SkyDome.VeilEnd), 0f, 0f));      // it goes into the haze where solid things do
            m.SetColor(BaseColor, new Color(intensity, intensity, intensity, 1f));
            return m;
        }

        /// <summary>Smoke: soft clouds that darken what is behind them, coloured by each particle (RSG-T177).</summary>
        public static Material Smoke()
        {
            Material m = Particle(1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 5;      // the fire burns in front of it
            var clouds = Resources.Load<Texture2D>("Surfaces/mist");
            if (clouds != null) m.SetTexture("_BaseMap", clouds);
            return m;
        }

        static readonly Mesh[] cloudCards = new Mesh[4];

        /// <summary>One of four soft clouds as a flat 2x2 card (radius 1) facing the camera, for <see cref="Cloud"/> (RSG-T174).</summary>
        public static Mesh CloudCard(int i)
        {
            i = (i % 4 + 4) % 4;
            if (cloudCards[i] != null) return cloudCards[i];
            float u = i % 2 * 0.5f, v = i / 2 * 0.5f;
            return cloudCards[i] = new Mesh
            {
                name = "cloud " + i,
                vertices = new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) },
                uv = new[] { new Vector2(u, v), new Vector2(u + 0.5f, v), new Vector2(u + 0.5f, v + 0.5f), new Vector2(u, v + 0.5f) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
        }

        /// <summary>Soft cloud in one colour: glowing gas adds its light; otherwise it hides what is behind it, by its alpha.</summary>
        public static Material Cloud(Color c, bool glowing)
        {
            Material m = Smoke();
            if (glowing)
            {
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            }
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 30;
            m.SetColor(BaseColor, c);
            return m;
        }

        static Mesh halo;

        /// <summary>A flat 1x1 card for <see cref="Particle"/> materials: a soft round glow on a solid thing (RSG-T100).</summary>
        public static Mesh HaloCard => halo != null ? halo : halo = MeshKit.Keep("halo", () => new Mesh       // kept, so that no one thing's end takes it from all the rest
        {
            name = "halo",
            vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
            colors = new[] { Color.white, Color.white, Color.white, Color.white },
            triangles = new[] { 0, 2, 1, 0, 3, 2 },
        });

        /// <summary>A <see cref="Particle"/> material in one colour, for <see cref="HaloCard"/>.</summary>
        public static Material Halo(Color c, float intensity)
        {
            Material m = Particle(1f);
            Color hdr = c * intensity;
            hdr.a = 1f;
            m.SetColor(BaseColor, hdr);
            return m;
        }

        static MaterialPropertyBlock tintBlock;

        /// <summary>
        /// Override one renderer's colours without a new material (RSG-T54): base is the lit or unlit colour, emission
        /// the lit glow. Pass fade 1 to clear the override and show the material as it is.
        /// </summary>
        public static void Fade(Renderer r, Color baseColor, Color emission, float fade)
        {
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            if (fade >= 1f) { r.SetPropertyBlock(null); return; }
            Color b = baseColor * fade; b.a = baseColor.a;
            tintBlock.Clear();
            tintBlock.SetColor(BaseColor, b);
            tintBlock.SetColor(EmissionColor, emission * fade);
            tintBlock.SetFloat(Dim, fade);     // a skin's windows and veins (RSG-T173)
            r.SetPropertyBlock(tintBlock);
        }

        /// <summary>The bright white used for hit flashes.</summary>
        public static Material Flash => Glow(Color.white, 3f);

        // The palette: original, neon on deep space.
        public static readonly Color Ship = new Color(0.82f, 0.86f, 0.95f);
        public static readonly Color ShipTrim = new Color(0.25f, 0.95f, 1f);
        public static readonly Color ShipEngine = new Color(1f, 0.55f, 0.15f);
        public static readonly Color PlayerShot = new Color(0.4f, 1f, 0.95f);
        public static readonly Color EnemyShot = new Color(1f, 0.25f, 0.55f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        public static readonly Color Danger = new Color(1f, 0.18f, 0.2f);
    }
}
