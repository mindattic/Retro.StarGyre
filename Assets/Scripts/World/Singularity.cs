using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A black hole for a landmark: its shadow, the disc of falling gas seen bent up over it and round under it, the last ring of
    /// light and the stars drawn out behind (Shaders/Singularity). Lengths are in masses of the hole: its shadow is 5.2 across the half.
    /// Every path that light takes past it is worked out once, on first use, and kept.
    /// </summary>
    public sealed class Singularity
    {
        /// <summary>What one looks like. Colours are of light, not of paint.</summary>
        public sealed class Look
        {
            public float Mass = 4f;                     // how large one mass is drawn
            public float Tilt = 80f, Roll;              // 0 looks straight down on the disc, 90 along it; then how far it leans over
            public float In = 5.6f, Out = 19f, Extent = 26f;
            public Color Hot = new Color(1.25f, 1f, 0.68f), Warm = new Color(1f, 0.42f, 0.09f), Cold = new Color(0.26f, 0.05f, 0.015f);
            public Color Ring = new Color(1.2f, 0.85f, 0.5f), Stars = new Color(0.8f, 0.85f, 1f);
            public float Beam = 0.6f, Turn = 1f;
        }

        /// <summary>Light that passes nearer than this goes in.</summary>
        public const float Shadow = 5.19615f;
        const int Across = 512, Round = 256, SkyQueue = 2950;
        static readonly int Now = Shader.PropertyToID("_Now"), Show = Shader.PropertyToID("_Show");
        static Texture2D paths;
        static Mesh card;

        public readonly Transform Root;
        readonly Material m;

        public Singularity(Transform on, Look look, Vector3 at)
        {
            Root = new GameObject("Black Hole").transform;
            Root.SetParent(on, false);
            Root.localPosition = at;
            Shader s = Resources.Load<Shader>("Shaders/Singularity");
            if (s == null || !s.isSupported) { Plain(look); return; }
            float i = look.Tilt * Mathf.Deg2Rad, r = look.Roll * Mathf.Deg2Rad;
            m = new Material(s) { name = "singularity", renderQueue = SkyQueue };
            m.SetTexture("_Paths", Paths());
            m.SetVector("_Axis", new Vector4(-Mathf.Sin(i) * Mathf.Sin(r), Mathf.Sin(i) * Mathf.Cos(r), Mathf.Cos(i), 0f));
            m.SetFloat("_Extent", look.Extent);
            m.SetFloat("_In", look.In);
            m.SetFloat("_Out", look.Out);
            m.SetFloat("_Beam", look.Beam);
            m.SetFloat("_Turn", look.Turn);
            m.SetColor("_Hot", look.Hot);
            m.SetColor("_Warm", look.Warm);
            m.SetColor("_Cold", look.Cold);
            m.SetColor("_Ring", look.Ring);
            m.SetColor("_Stars", look.Stars);
            MeshKit.Child(Root, "Hole", Card(), m, Vector3.zero, Vector3.zero).transform.localScale = Vector3.one * (look.Mass * look.Extent);
        }

        /// <summary>Once a frame while it may be seen: the time, and how much of it shows.</summary>
        public void Tick(float clock, float show)
        {
            if (m == null) return;
            m.SetFloat(Now, clock);
            m.SetFloat(Show, show);
        }

        /// <summary>Where a device can't draw it: a black ball, a bright rim and a flat disc.</summary>
        void Plain(Look look)
        {
            Transform Part(string name, Mesh mesh, Color c, Vector3 euler, float size)
            {
                Transform t = MeshKit.Child(Root, name, mesh, StarGyre.Look.Glow(c, 1f), Vector3.zero, euler).transform;
                t.localScale = Vector3.one * (size * look.Mass);
                return t;
            }
            Part("Shadow", MeshKit.Ico(1f, 3), Color.black, Vector3.zero, Shadow * 0.96f);
            Part("Last Light", MeshKit.Arc(1f, 1.05f, 0f, Tunnel.TwoPi, 64, 0.02f), look.Ring * 0.8f, Vector3.zero, Shadow);
            for (int i = 0; i < 6; i++)
            {
                float r = Mathf.Lerp(look.In * 1.2f, look.Out * 0.8f, i / 5f), u = i / 5f;
                Part("Band", MeshKit.Arc(1f, 1.1f, i * 1.3f, Tunnel.TwoPi * 0.9f, 64, 0.01f), (u < 0.4f ? Color.Lerp(look.Hot, look.Warm, u / 0.4f) : Color.Lerp(look.Warm, look.Cold, (u - 0.4f) / 0.6f)) * 0.7f, new Vector3(look.Tilt, 0f, look.Roll), r);
            }
        }

        static Mesh Card() => card != null ? card : card = MeshKit.Keep("singularity", () => new Mesh
        {
            name = "singularity",
            vertices = new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) },
            triangles = new[] { 0, 2, 1, 0, 3, 2 },
        });

        /// <summary>
        /// Light in the field of a hole of one mass: u, 1 over its distance, bends by u'' = 3u² - u as it goes round. Across, how wide of
        /// the hole it would have passed (closer together near Shadow, where it matters most); up, how far round it has gone.
        /// </summary>
        static Texture2D Paths()
        {
            if (paths != null) return paths;
            const int fine = 6;
            const float h = Tunnel.TwoPi / Round / fine, never = Tunnel.TwoPi * 1.2f;
            var c = new Color[Across * Round];
            for (int i = 0; i < Across; i++)
            {
                float s = (i + 0.5f) / Across * 2f - 1f, wide = Mathf.Max(0.02f, Shadow + Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2.5f) * 40f);
                float u = 0f, v = 1f / wide, whole = never, at = 0f;
                bool going = true;
                for (int j = 0; j < Round; j++)
                {
                    for (int n = j == 0 ? fine / 2 : 0; n < fine && going; n++)
                    {
                        float k1 = v, l1 = u * (3f * u - 1f), a = u + 0.5f * h * k1;
                        float k2 = v + 0.5f * h * l1, l2 = a * (3f * a - 1f), b = u + 0.5f * h * k2;
                        float k3 = v + 0.5f * h * l2, l3 = b * (3f * b - 1f), d = u + h * k3;
                        float k4 = v + h * l3, l4 = d * (3f * d - 1f);
                        u += h / 6f * (k1 + 2f * k2 + 2f * k3 + k4);
                        v += h / 6f * (l1 + 2f * l2 + 2f * l3 + l4);
                        at += h;
                        if (u <= 0f) { u = 0f; whole = at; going = false; }         // away again
                        else if (u >= 1f) { u = 1f; going = false; }                // gone in
                    }
                    c[j * Across + i].r = u;
                }
                for (int j = 0; j < Round; j++) c[j * Across + i].g = whole;
            }
            paths = new Texture2D(Across, Round, TextureFormat.RGBAHalf, false, true) { name = "paths of light", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            paths.SetPixels(c);
            paths.Apply(false, true);
            return paths;
        }
    }
}
