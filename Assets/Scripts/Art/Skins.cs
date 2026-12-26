using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What an important model is made of (RSG-T173); each is a pair of tiling images in Resources/Surfaces.</summary>
    public enum Surface { Rock, Plate, Windows, Ice, Hide, Sand, Stone, Molten, Hazard }

    /// <summary>
    /// Textured materials beside <see cref="Look"/>'s flat ones (RSG-T173). Most of the game stays flat polygons; what
    /// matters or stands close gets a surface: hulls plated, rock cratered, towers full of lit windows. A skinned material
    /// takes the same _BaseColor and _EmissionColor as a lit one, so it can stand in for one anywhere.
    /// </summary>
    public static class Skins
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly Dictionary<Surface, Texture2D[]> images = new Dictionary<Surface, Texture2D[]>();
        static Shader shader;
        static bool looked;
        static readonly Dictionary<Surface, ResourceRequest[]> asked = new Dictionary<Surface, ResourceRequest[]>();

        /// <summary>Have a surface's images read in the background; true once they are here (RSG-T295).</summary>
        internal static bool Ahead(Surface s)
        {
            if (images.ContainsKey(s)) return true;
            if (!asked.TryGetValue(s, out ResourceRequest[] two))
            {
                string name = "Surfaces/" + s.ToString().ToLowerInvariant();
                asked[s] = two = new[] { Resources.LoadAsync<Texture2D>(name), Resources.LoadAsync<Texture2D>(name + "-n") };
            }
            if (!two[0].isDone || !two[1].isDone) return false;
            images[s] = new[] { two[0].asset as Texture2D, two[1].asset as Texture2D };
            asked.Remove(s);
            return true;
        }

        /// <summary>
        /// tile is how many metres one repeat of the image covers. light is the colour of the image's own lights (windows,
        /// hull slots, veins, fire in the cracks); none leaves them dark. Returned materials are shared: copy before changing.
        /// </summary>
        public static Material Of(Surface s, Color c, float tile, float emission = 0.05f, Color? light = null)
            => Make(s, c, tile, emission, light, 1f);

        /// <summary>For things drawn at unit size and grown as they near (walls and gates on the cone of fire): tile is in the
        /// model's own units, so the pattern grows with it instead of crawling.</summary>
        public static Material Grown(Surface s, Color c, float tile, float emission = 0.05f, Color? light = null)
            => Make(s, c, tile, emission, light, 0f);

        static MaterialPropertyBlock riding;

        /// <summary>Mark a long strip whose points are moved along the rail each frame, so its pattern stays fixed to the ground.</summary>
        public static void Ride(GameObject strip)
        {
            if (riding == null) { riding = new MaterialPropertyBlock(); riding.SetFloat("_Ride", 1f); }
            strip.GetComponent<MeshRenderer>().SetPropertyBlock(riding);
        }

        static Material Make(Surface s, Color c, float tile, float emission, Color? light, float byScale)
        {
            if (!looked)
            {
                looked = true;
                shader = Resources.Load<Shader>("Shaders/Skin");
                if (shader == null || !shader.isSupported) { Debug.LogWarning("[StarGyre] no skins on this device: flat colours instead"); shader = null; }
            }
            if (shader == null) return Look.Lit(c, emission);
            Color lit = light ?? Color.black;
            string key = $"{s} {c} {tile} {emission} {lit} {byScale}";
            if (cache.TryGetValue(key, out Material m) && m != null) return m;
            if (!images.TryGetValue(s, out Texture2D[] two))
            {
                string name = "Surfaces/" + s.ToString().ToLowerInvariant();
                images[s] = two = new[] { Resources.Load<Texture2D>(name), Resources.Load<Texture2D>(name + "-n") };
                if (two[0] == null) Debug.LogError("[StarGyre] missing surface: " + name);
            }
            m = new Material(shader) { name = "skin-" + s };
            m.SetTexture("_Pattern", two[0]);
            m.SetTexture("_Bumps", two[1]);
            m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", c * emission);
            m.SetColor("_LightColor", lit);
            m.SetFloat("_Tile", tile);
            m.SetFloat("_ByScale", byScale);
            m.SetFloat("_Upright", s == Surface.Windows ? 1f : 0f);
            m.SetFloat("_Gloss", s == Surface.Plate ? 0.5f : s == Surface.Ice ? 0.75f : s == Surface.Windows ? 0.55f : s == Surface.Hide ? 0.45f : 0.12f);
            m.SetFloat("_Ship", ShipMirror.Clear(s, c));
            cache[key] = m;
            return m;
        }
    }
}
