using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    public enum Livery { Red, Blue, Grey }

    /// <summary>
    /// The painted warships (RSG-T175): Ebal Studios' "Ultimate Spaceships Creator", the pack SpaceGod flies. Its licence
    /// allows it in a game but not in a public repo, so tools/import-fleet.py copies it into the ignored Assets/ThirdParty
    /// on a machine that owns it. Everything here gives null without it, and callers draw their polygon ships instead.
    /// </summary>
    public static class Fleet
    {
        static Dictionary<string, string[]> hulls;
        static readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        static void Read()
        {
            hulls = new Dictionary<string, string[]>();
            var list = Resources.Load<TextAsset>("Fleet/fleet");
            if (list == null) { Debug.Log("[StarGyre] no fleet imported: polygon ships"); return; }
            foreach (string line in list.text.Split('\n'))
            {
                string[] two = line.Trim().Split(':');
                if (two.Length == 2) hulls[two[0]] = two[1].Split(',');
            }
        }

        public static bool Has(string family) { if (hulls == null) Read(); return hulls.ContainsKey(family); }

        /// <summary>
        /// One of a family's hulls, nose along +z, centred, its longest side length metres. glow lights its engines and
        /// ports; 0 is a dead ship, its paint burnt dark. Null when the pack isn't here.
        /// </summary>
        public static Transform Make(Transform parent, string family, int pick, Livery livery, float length, float glow = 1.6f)
        {
            if (!Has(family)) return null;
            string[] names = hulls[family];
            string name = names[(pick % names.Length + names.Length) % names.Length];
            var source = Resources.Load<GameObject>("Fleet/" + family + "/" + name);
            if (source == null) { Debug.LogWarning("[StarGyre] fleet hull missing: " + name); return null; }
            Transform root = new GameObject(name).transform;
            Transform body = Object.Instantiate(source, root).transform;
            body.localPosition = Vector3.zero;
            Bounds all = default;
            bool first = true;
            foreach (MeshFilter f in body.GetComponentsInChildren<MeshFilter>())
            {
                MeshKit.Keep(f.sharedMesh);
                Bounds b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1));
                    c = f.transform.TransformPoint(c);
                    if (first) { all = new Bounds(c, Vector3.zero); first = false; } else all.Encapsulate(c);
                }
                var r = f.GetComponent<MeshRenderer>();
                r.sharedMaterial = Paint(family, f.name.Contains("Parts") ? "Parts" : "Main", livery, glow);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;       // RSG-T323
            }
            float k = length / Mathf.Max(0.001f, Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z)));
            body.localScale *= k;
            body.localPosition = -all.center * k;
            root.SetParent(parent, false);
            return root;
        }

        static Material Paint(string family, string part, Livery livery, float glow)
        {
            string key = family + part + livery + glow;
            if (paints.TryGetValue(key, out Material m) && m != null) return m;
            string at = "Fleet/" + family + "/Paint/" + part + "_";
            var paint = Resources.Load<Texture2D>(at + livery);
            var lights = Resources.Load<Texture2D>(at + "Glow");
            if (paint == null) Debug.LogWarning("[StarGyre] fleet paint missing: " + at + livery);
            m = new Material(Look.Lit(Color.white, 0.5f)) { name = "fleet-" + key };
            m.SetTexture("_BaseMap", paint);
            m.SetColor(BaseColor, glow > 0f ? new Color(2.1f, 2.1f, 2.1f) : new Color(1.35f, 1.25f, 1.2f));
            m.SetTexture("_EmissionMap", lights);
            m.SetColor(EmissionColor, lights == null ? Color.black : Color.white * glow);
            paints[key] = m;
            return m;
        }
    }
}
