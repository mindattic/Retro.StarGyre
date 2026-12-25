using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The burn from an engine (RSG-T197): soft light laid in layers, a white-hot core inside a coloured plume inside a long faint tail, each
    /// flickering on its own, with a glare at the nozzle. It blows along its node's -z; scale the node to throttle it (z is its length).
    /// It only adds light, so far off, where nothing would hide it, it is faint and comes up as its ship nears.
    /// </summary>
    public sealed class Exhaust : MonoBehaviour
    {
        static Mesh plume;
        static Material light;

        Transform[] layers;
        MeshRenderer[] faces;
        Transform glare;
        Color color;
        float radius, length, seed;

        // Width, length and brightness of each layer, and how white it is.
        static readonly Vector4[] Shape = { new Vector4(1.15f, 0.8f, 1.15f, 0.12f), new Vector4(0.6f, 0.5f, 1.7f, 0.82f), new Vector4(1.75f, 1.45f, 0.34f, 0f) };

        /// <summary>r is the nozzle's radius. A small one (a drone's) does without the tail and the glare.</summary>
        public static Transform Make(Transform on, float r, float length, Color c, Vector3 at, Quaternion turn)
        {
            var e = new GameObject("Exhaust").AddComponent<Exhaust>();
            e.transform.SetParent(on, false);
            e.transform.localPosition = at;
            e.transform.localRotation = turn;
            e.color = c; e.radius = r; e.length = length; e.seed = Random.value * 90f;
            if (light == null) { light = Look.Particle(1f); light.SetFloat("_Cull", 0f); }
            bool small = r < 0.25f;
            e.layers = new Transform[small ? 2 : 3];
            e.faces = new MeshRenderer[small ? 2 : 4];
            for (int i = 0; i < e.layers.Length; i++)
            {
                e.faces[i] = MeshKit.Child(e.transform, "Plume", Plume, light, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                e.layers[i] = e.faces[i].transform;
            }
            if (!small)
            {
                e.faces[3] = MeshKit.Child(e.transform, "Glare", Look.HaloCard, light, new Vector3(0f, 0f, -r * 0.2f), Vector3.zero, r * 4.4f).GetComponent<MeshRenderer>();
                e.glare = e.faces[3].transform;
            }
            e.LateUpdate();
            return e.transform;
        }

        /// <summary>A flat plume a metre long and half a metre either side, soft across, thinning and fading to nothing at its end.</summary>
        static Mesh Plume
        {
            get
            {
                if (plume != null) return plume;
                const int n = 14;
                var v = new Vector3[(n + 1) * 2]; var uv = new Vector2[v.Length]; var c = new Color[v.Length]; var idx = new int[n * 6];
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n, w = Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(u * 6f)) * Mathf.Pow(1f - 0.82f * u, 0.8f);
                    // Fades down its length, with the beat of shock diamonds near the nozzle.
                    float a = Mathf.Pow(1f - u, 1.5f) * (1f + 0.3f * Mathf.Cos(u * 30f) * Mathf.Clamp01(1f - u * 2f)) * 0.77f;
                    for (int k = 0; k < 2; k++) { int m = i * 2 + k; v[m] = new Vector3((k - 0.5f) * w, 0f, -u); uv[m] = new Vector2(k, 0.5f); c[m] = new Color(1f, 1f, 1f, a); }
                    if (i == n) break;
                    int q = i * 2, f = i * 6;
                    idx[f] = q; idx[f + 1] = q + 1; idx[f + 2] = q + 2; idx[f + 3] = q + 1; idx[f + 4] = q + 3; idx[f + 5] = q + 2;
                }
                plume = new Mesh { name = "exhaust plume", vertices = v, uv = uv, colors = c, triangles = idx };
                plume.RecalculateNormals();
                plume.bounds = new Bounds(new Vector3(0f, 0f, -0.5f), Vector3.one * 1.2f);
                return plume;
            }
        }

        void LateUpdate()
        {
            Camera cam = Juice.I != null ? Juice.I.Cam : null;
            float t = Time.time + seed, near = Mathf.Clamp01((62f - transform.position.z) / 34f);
            // Flat plumes, each turned about its own axis to show you its face.
            Vector3 eye = cam != null ? transform.InverseTransformPoint(cam.transform.position) : Vector3.up;
            Quaternion face = Quaternion.Euler(0f, 0f, Mathf.Atan2(eye.y, eye.x) * Mathf.Rad2Deg - 90f);
            for (int i = 0; i < layers.Length; i++)
            {
                Vector4 s = Shape[i];
                float fast = Mathf.PerlinNoise(t * 13f, i * 7.3f), slow = Mathf.PerlinNoise(t * 3.1f, 40f + i * 5f);
                layers[i].localRotation = face;
                layers[i].localScale = new Vector3(radius * 2.6f * s.x * (0.92f + 0.16f * slow), 1f, length * 1.25f * s.y * (0.76f + 0.26f * fast + 0.22f * slow));
                Tint(faces[i], Color.Lerp(color, Color.white, s.w) * (s.z * near * (0.82f + 0.36f * fast)));
            }
            if (glare == null) return;
            if (cam != null) glare.rotation = cam.transform.rotation;
            Tint(faces[3], Color.Lerp(color, Color.white, 0.25f) * (0.5f * near * (0.85f + 0.3f * Mathf.PerlinNoise(t * 9f, 70f))));
        }

        static void Tint(Renderer r, Color c) { c.a = 1f; Look.Fade(r, c, Color.black, 0.999f); }
    }
}
