using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The field that turns every cloud over (RSG-T289): one small texture that repeats, shared by the Roil, Billow and Air shaders.
    /// Red is round heads of billow with creases between them, green a smooth field, blue and alpha the currents that fold a cloud.
    /// </summary>
    public static class Churn
    {
        const int N = 256;
        static Texture2D field;
        static float quality = 2f;
        static readonly int NoiseId = Shader.PropertyToID("_RoilNoise"), QualityId = Shader.PropertyToID("_RoilQuality");
        static readonly int HueB = Shader.PropertyToID("_RoilHueB"), HueC = Shader.PropertyToID("_RoilHueC"), Storm = Shader.PropertyToID("_RoilStorm");

        /// <summary>How finely clouds are worked out: 2 everything, 1 one current, 0 one current and flat light. It may change at any time.</summary>
        public static float Quality { get => quality; set { quality = Mathf.Clamp(value, 0f, 2f); Shader.SetGlobalFloat(QualityId, quality); } }

        /// <summary>The two hues this stage's clouds wander to, and how much lightning is in them (0 to 1).</summary>
        public static void Tint(Color b, Color c, float storm)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Shader.SetGlobalVector(HueB, linear ? b.linear : b);
            Shader.SetGlobalVector(HueC, linear ? c.linear : c);
            Shader.SetGlobalFloat(Storm, storm);
        }

        /// <summary>One of the shaders that use the field, or null where it can't run.</summary>
        public static Shader Of(string name)
        {
            var s = Resources.Load<Shader>("Shaders/" + name);
            if (s == null || !s.isSupported) { Debug.LogWarning("[StarGyre] no " + name + " shader on this device"); return null; }
            Ready();
            return s;
        }

        static void Ready()
        {
            if (field != null) return;
            float[] r = Domes(5, 1f, 0.6f, null);
            r = Domes(11, 4f, 0.3f, r);
            r = Domes(23, 7f, 0.14f, r);
            Even(r);
            float[] g = Smooth(4, 9, 19, 10f), b = Smooth(3, 7, 15, 20f), a = Smooth(3, 7, 15, 30f);
            var px = new Color[N * N];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(r[i], g[i], b[i], a[i]);
            field = new Texture2D(N, N, TextureFormat.RGBAHalf, true, true) { name = "churn", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            field.SetPixels(px);
            field.Apply(true, true);
            Shader.SetGlobalTexture(NoiseId, field);
            Quality = quality;
        }

        static float[] Lattice(int cells, float seed)
        {
            var v = new float[cells * cells];
            for (int j = 0; j < cells; j++) for (int i = 0; i < cells; i++) v[j * cells + i] = Chance(i, j, (int)seed);
            return v;
        }

        static float Chance(int i, int j, int seed)
        {
            unchecked
            {
                uint h = (uint)i * 374761393u + (uint)j * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 15)) * 2246822519u;
                return ((h ^ (h >> 16)) & 0xffffu) / 65535f;
            }
        }

        /// <summary>Round heads pressed together, so many to a side, added to what is there.</summary>
        static float[] Domes(int cells, float seed, float weight, float[] on)
        {
            on ??= new float[N * N];
            float[] h1 = Lattice(cells, seed), h2 = Lattice(cells, seed + 1f), h3 = Lattice(cells, seed + 2f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x * cells / (float)N, v = y * cells / (float)N, best = 0f;
                    int i0 = (int)u, j0 = (int)v;
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            int at = (j0 + dj + cells) % cells * cells + (i0 + di + cells) % cells;
                            float p = u - i0 - di - 0.5f - 0.7f * (h1[at] - 0.5f), q = v - j0 - dj - 0.5f - 0.7f * (h2[at] - 0.5f), d = 1f - (p * p + q * q) / 1.1f;
                            if (d <= 0f) continue;
                            d *= 0.7f + 0.3f * h3[at];
                            if (d > best) best = d;
                        }
                    on[y * N + x] += weight * best;
                }
            return on;
        }

        static float[] Smooth(int a, int b, int c, float seed)
        {
            var on = new float[N * N];
            Soft(on, a, seed, 0.6f); Soft(on, b, seed + 1f, 0.28f); Soft(on, c, seed + 2f, 0.12f);
            Even(on);
            return on;
        }

        static void Soft(float[] on, int cells, float seed, float weight)
        {
            float[] l = Lattice(cells, seed);
            for (int y = 0; y < N; y++)
            {
                float v = y * cells / (float)N; int j = (int)v; v = Ease(v - j); int j1 = (j + 1) % cells;
                for (int x = 0; x < N; x++)
                {
                    float u = x * cells / (float)N; int i = (int)u; u = Ease(u - i); int i1 = (i + 1) % cells;
                    float p = l[j * cells + i], q = l[j1 * cells + i];
                    p += (l[j * cells + i1] - p) * u; q += (l[j1 * cells + i1] - q) * u;
                    on[y * N + x] += weight * (p + (q - p) * v);
                }
            }
        }
        static float Ease(float f) => f * f * f * (f * (f * 6f - 15f) + 10f);

        /// <summary>Spread it over 0 to 1, leaving out the last hundredth at either end.</summary>
        static void Even(float[] v)
        {
            var s = (float[])v.Clone();
            System.Array.Sort(s);
            float lo = s[s.Length / 100], hi = s[s.Length - 1 - s.Length / 100], k = 1f / Mathf.Max(0.0001f, hi - lo);
            for (int i = 0; i < v.Length; i++) v[i] = Mathf.Clamp01((v[i] - lo) * k);
        }
    }
}
