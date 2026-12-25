using UnityEngine;

namespace StarGyre
{
    /// <summary>Living insides the creature bosses share (RSG-T205).</summary>
    public static class Flesh
    {
        /// <summary>
        /// A lit organ at the bottom of a throat: a dark funnel ringed with muscle, veins running down it, and a clutch of
        /// lobes about a heart that burns brightest at its middle. r is the funnel's mouth; it opens toward -z. Gives back
        /// the heart, to be made to beat.
        /// </summary>
        public static Transform Organ(string key, Transform on, float r, Color c, Material muscle)
        {
            Color deep = Color.Lerp(c, Color.black, 0.72f), hot = Color.Lerp(c, new Color(1f, 0.85f, 0.6f), 0.55f);
            deep.a = 1f;
            MeshKit.Child(on, "Funnel", Foundry.Lathe(key + " funnel", 20, new Vector2(3.2f, 0.05f), new Vector2(2.8f, r * 0.42f), new Vector2(1.9f, r * 0.5f), new Vector2(1f, r * 0.68f), new Vector2(0.3f, r * 0.8f), new Vector2(-0.2f, r)), Look.Lit(deep, 0.35f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float z = 0.45f + 0.75f * i, w = r * (0.76f - 0.11f * i);
                MeshKit.Child(on, "Ring" + i, Foundry.Lathe(key + " muscle" + i, 20, new Vector2(z + 0.24f, w * 1.03f), new Vector2(z + 0.1f, w * 0.88f), new Vector2(z - 0.12f, w * 0.88f), new Vector2(z - 0.26f, w * 1.03f)), muscle, Vector3.zero, Vector3.zero);
            }
            Mesh vein = Foundry.Rod(key + " vein", 5, 0.05f, 0.15f, new Vector3(0f, r * 0.94f, -0.15f), new Vector3(0.12f * r, r * 0.68f, 0.35f), new Vector3(-0.04f * r, r * 0.5f, 1.2f), new Vector3(0.05f * r, r * 0.3f, 2.1f), new Vector3(0f, r * 0.1f, 2.3f));
            for (int i = 0; i < 11; i++)
                MeshKit.Child(on, "Vein", vein, Look.Glow(c, 0.75f), Vector3.zero, new Vector3(0f, 0f, i * 360f / 11f + 8f * Mathf.Sin(i * 2.7f))).transform.localScale = new Vector3(i % 2 == 0 ? 1f : -1f, 1f, 1f);

            Transform heart = new GameObject("Heart").transform;
            heart.SetParent(on, false);
            heart.localPosition = new Vector3(0f, 0f, 1.9f);
            Mesh lobe = Foundry.Lathe(key + " lobe", 9, new Vector2(-r * 0.24f, 0.02f), new Vector2(-r * 0.19f, r * 0.09f), new Vector2(-r * 0.05f, r * 0.15f), new Vector2(r * 0.12f, r * 0.13f), new Vector2(r * 0.25f, 0.03f));
            for (int i = 0; i < 7; i++)
            {
                float a = i * Tunnel.TwoPi / 7f, size = 0.85f + 0.3f * Mathf.Sin(i * 3.1f);
                MeshKit.Child(heart, "Lobe" + i, lobe, Look.Glow(Color.Lerp(deep, c, 0.55f + 0.1f * (i % 3)), 0.85f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r * 0.24f, new Vector3(-Mathf.Sin(a) * 24f, Mathf.Cos(a) * 24f, 0f)).transform.localScale = Vector3.one * size;
            }
            MeshKit.Child(heart, "Core", lobe, Look.Glow(hot, 1.9f), new Vector3(0f, 0f, -r * 0.1f), Vector3.zero);
            return heart;
        }
    }
}
