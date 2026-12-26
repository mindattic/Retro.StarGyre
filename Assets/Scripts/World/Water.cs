using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StarGyre
{
    /// <summary>
    /// The sea in every place that has one, and oil and melt with it (RSG-T303). Waves are a real sea's spectrum summed on the GPU
    /// (Ocean.compute, after FFT-Ocean by Ivan Pensionerov, MIT), and round the ship the water answers to what happens to it: wash,
    /// splashes, wakes behind what stands in it (Fluid.compute, after StableFluids by Keijiro Takahashi, public domain).
    /// <para>A place still lays its water as a long piece; the ones listed in <see cref="Styles"/> are drawn here instead. The piece
    /// itself stays, unseen, so shots still stop at it, and it is what is drawn when there is no water like this: at Quality 0, and on
    /// devices that can't compute.</para>
    /// <para>No crest can stand nearer the rail's middle than <see cref="Clear"/>, which is out of the ship's reach.</para>
    /// </summary>
    public sealed class Water : MonoBehaviour
    {
        // ---------------------------------------------------------------- what is where

        internal enum Stuff { Water, Oil, Melt, Under }

        /// <summary>A sea: how high its waves are (the mean of the highest third) and how long, which way they run, how they are shaped.</summary>
        internal sealed class Sea
        {
            public float High = 1.6f, Long = 34f, Heading = -1.9f, Broad = 0.8f, Narrow = 0.2f, Fade = 0.03f, Choppy = 1f, Pace = 1f, Linger = 0.35f, Wide = 150f;
            public float SwellHigh, SwellLong = 60f, SwellHeading = -0.7f;
        }

        /// <summary>One sheet of it: which sea, how much of that sea's height it has, how much foam, whether it hangs overhead.</summary>
        internal sealed class Style
        {
            public Sea Of;
            public float Size = 1f, Foam = 1f, Film;
            public Stuff Is;
            public bool Over;
        }

        static readonly Sea
            Calm = new Sea { High = 1f, Long = 13f, Heading = -1.7f, Broad = 0.6f, Fade = 0.02f, Choppy = 0.8f, Wide = 96f },
            Swell = new Sea { High = 1.7f, Long = 30f, SwellHigh = 1.5f, SwellLong = 62f },
            Race = new Sea { High = 1.5f, Long = 21f, Heading = -1.57f, Broad = 0.9f, Choppy = 1.15f, SwellHigh = 0.8f, SwellLong = 44f, SwellHeading = -2.4f, Linger = 0.22f, Wide = 128f },
            Slick = new Sea { High = 1.5f, Long = 36f, Heading = -2.2f, Broad = 0.95f, Fade = 0.24f, Choppy = 0.9f, Pace = 0.85f, SwellHigh = 1.1f, SwellLong = 58f, SwellHeading = -0.9f },
            Thick = new Sea { High = 1f, Long = 24f, Heading = -1.6f, Broad = 0.5f, Fade = 0.6f, Choppy = 0.7f, Pace = 0.3f, Wide = 110f };

        /// <summary>By the place's class and the name of its long piece.</summary>
        static readonly Dictionary<string, Style> Styles = new Dictionary<string, Style>
        {
            { "SpillStretches/Street Water", new Style { Of = Swell, Size = 0.35f, Foam = 0.6f } },
            { "SpillStretches/Hung Sea", new Style { Of = Swell, Size = 0.45f, Foam = 0.5f, Over = true } },
            { "SpillStretches/Lower Sea", new Style { Of = Swell } },
            { "SpillStretches/Upper Sea", new Style { Of = Swell, Over = true } },
            { "ReefStretches/Surface", new Style { Of = Swell, Size = 0.9f, Is = Stuff.Under, Over = true } },
            { "SeaGorge/Sea Below", new Style { Of = Race, Size = 1.1f } },
            { "SeaGorge/Sea Above", new Style { Of = Race, Size = 1.1f, Over = true } },
            { "TidefallStretches/Pools", new Style { Of = Race, Size = 0.05f, Foam = 0f } },
            { "TidefallStretches/Race", new Style { Of = Race, Foam = 1.2f } },
            { "TidefallStretches/Brine Lake", new Style { Of = Race, Size = 0.08f, Foam = 0f } },
            { "TidefallStretches/Last Face", new Style { Of = Race, Size = 1.2f, Is = Stuff.Under, Over = true } },
            { "GutStretches/Still Pool", new Style { Of = Calm, Size = 0.12f, Foam = 0f } },
            { "RigStretches/Sea", new Style { Of = Slick, Is = Stuff.Oil, Film = 1f, Foam = 0.35f } },
            { "SlotCanyon/Water", new Style { Of = Calm, Size = 0.25f, Foam = 0f } },
            { "ResonanceCut/Still Water", new Style { Of = Calm, Size = 0.1f, Foam = 0f } },
            { "LumenFalls/Black Water", new Style { Of = Calm, Size = 0.1f, Foam = 0f } },
            { "LumenFalls/Channel", new Style { Of = Calm, Size = 0.1f, Foam = 0f } },
            { "Basalt/Water", new Style { Of = Calm, Size = 0.75f, Foam = 0.3f } },
            { "Canopy/Still Water", new Style { Of = Calm, Size = 0.08f, Foam = 0f } },
            { "Underpass/Flood", new Style { Of = Calm, Size = 0.3f, Foam = 0f } },
            { "ArrivalsDocks/Water", new Style { Of = Swell, Size = 0.7f, Foam = 0.8f } },
            { "Undercity/Water", new Style { Of = Calm, Size = 0.6f, Foam = 0.2f } },
            { "DrownedDistricts/Water", new Style { Of = Swell, Size = 0.4f, Foam = 0.5f } },
            { "DrownedDistricts/Hung Sea", new Style { Of = Swell, Size = 1.3f, Foam = 0.6f, Over = true } },
            { "FoundryHall/Water", new Style { Of = Calm, Size = 0.35f, Foam = 0f } },
            { "Verdance/Water", new Style { Of = Calm, Size = 0.3f, Foam = 0f } },
            { "Verdance/River", new Style { Of = Race, Size = 0.38f, Foam = 0.8f } },
            { "WarTrench/Water", new Style { Of = Calm, Size = 0.12f, Foam = 0f } },
            { "YearsOfCalls/Still Water", new Style { Of = Calm, Size = 0.35f, Foam = 0f } },
            { "StoneRiver/River of Lava", new Style { Of = Thick, Is = Stuff.Melt, Size = 0.9f } },
            { "CalderaStretches/Melt", new Style { Of = Thick, Is = Stuff.Melt, Size = 0.5f } },
        };

        /// <summary>One piece of water, drawn in place of what a scenery laid.</summary>
        public sealed class Sheet
        {
            internal Style S;
            internal object Owner, Home;
            internal string Name;
            internal readonly List<MeshRenderer> Laid = new List<MeshRenderer>();
            internal MeshRenderer R;
            internal Material M;
            internal float From = -1000f, To = 1000f, Low = 1e9f, High = -1e9f, Level, Curve;
            internal double Flown;
            internal bool Live;
            double n, sx, sxx, sy, sxy;       // for the curve through what was laid

            /// <summary>How much faster than the ground it runs toward you.</summary>
            public float Drift;
            /// <summary>Its own distance run, for a stage that doesn't ride at the rail's speed; NaN for the rail's.</summary>
            public float Ran = float.NaN;
            /// <summary>The stretch of the lane it fills just now.</summary>
            public void Reach(float from, float to) { From = from; To = to; }

            internal void Fit(Vector3[] rest)
            {
                int step = Mathf.Max(1, rest.Length / 1500);
                for (int i = 0; i < rest.Length; i += step)
                {
                    Vector3 p = rest[i];
                    Low = Mathf.Min(Low, p.x);
                    High = Mathf.Max(High, p.x);
                    double q = p.x * p.x, w = 1.0 / (1.0 + q / 1600.0);      // what is near counts most
                    n += w; sx += w * q; sxx += w * q * q; sy += w * p.y; sxy += w * q * p.y;
                }
                double d = n * sxx - sx * sx;
                Curve = d > 1e-3 * sxx * n ? (float)((n * sxy - sx * sy) / d) : 0f;
                Level = (float)((sy - Curve * sx) / Math.Max(n, 1e-6));
            }
        }

        /// <summary>Whether a place's piece of this name is drawn as moving water.</summary>
        internal static bool Covers(object owner, string name) => Styles.ContainsKey(owner.GetType().Name + "/" + name);

        /// <summary>
        /// Draw a piece of water in place of the mesh a place has laid, if this one is listed. Pieces of one name in one district are
        /// one sheet. rest is where its points lie before the rail bends them.
        /// </summary>
        internal static Sheet Cover(object owner, string name, GameObject on, Vector3[] rest, object home)
        {
            if (rest.Length == 0 || !Styles.TryGetValue(owner.GetType().Name + "/" + name, out Style style) || !Able) return null;
            if (I == null) I = new GameObject("Water").AddComponent<Water>();
            Sheet s = null;
            foreach (Sheet t in I.sheets) if (t.Owner == owner && t.Name == name && t.Home == home) { s = t; break; }
            if (s == null)
            {
                s = new Sheet { S = style, Owner = owner, Name = name, Home = home, M = new Material(paint) { name = "water: " + name } };
                s.R = MeshKit.Make(name, Grid(), s.M, I.transform).GetComponent<MeshRenderer>();
                s.R.shadowCastingMode = ShadowCastingMode.Off;
                s.R.receiveShadows = false;
                s.R.enabled = false;
                I.sheets.Add(s);
            }
            s.Laid.Add(on.GetComponent<MeshRenderer>());
            s.Fit(rest);
            return s;
        }

        // ---------------------------------------------------------------- how good

        static int quality = -1;
        /// <summary>0: the plain surfaces. 1: half as fine. 2: full. It can be changed at any time.</summary>
        public static int Quality
        {
            get => quality >= 0 ? quality : quality = Application.isMobilePlatform ? 0 : 2;
            set { value = Mathf.Clamp(value, 0, 2); if (value == quality) return; quality = value; if (I != null) I.Release(); }
        }

        static Shader paint;
        static ComputeShader ocean, fluid;
        static int able = -1;
        /// <summary>Whether this device can do it at all.</summary>
        public static bool Able
        {
            get
            {
                if (able >= 0) return able == 1;
                able = 0;
                if (!SystemInfo.supportsComputeShaders || SystemInfo.graphicsShaderLevel < 45) return false;
                foreach (RenderTextureFormat f in new[] { RenderTextureFormat.ARGBFloat, RenderTextureFormat.ARGBHalf, RenderTextureFormat.RFloat, RenderTextureFormat.RGHalf })
                    if (!SystemInfo.SupportsRandomWriteOnRenderTextureFormat(f)) return false;
                paint = Resources.Load<Shader>("Shaders/Water/Water");
                ocean = Resources.Load<ComputeShader>("Shaders/Water/Ocean");
                fluid = Resources.Load<ComputeShader>("Shaders/Water/Fluid");
                if (paint == null || !paint.isSupported || ocean == null || fluid == null) { Debug.LogWarning("[StarGyre] no moving water on this device"); return false; }
                foreach (string k in new[] { "Begin", "RowsFull", "ColumnsFull", "RowsHalf", "ColumnsHalf" }) if (!ocean.HasKernel(k) || !ocean.IsSupported(ocean.FindKernel(k))) return false;
                foreach (string k in new[] { "Carry", "Squeeze", "Settle", "Free", "Ripple" }) if (!fluid.HasKernel(k) || !fluid.IsSupported(fluid.FindKernel(k))) return false;
                able = 1;
                return true;
            }
        }

        /// <summary>Whether there is a sheet in sight that would mirror something: water or oil, not melt, nor a surface seen from under it (RSG-T322).</summary>
        public static bool Mirrors
        {
            get
            {
                if (I == null || Quality == 0) return false;
                foreach (Sheet s in I.sheets) if (s.Live && (s.S.Is == Stuff.Water || s.S.Is == Stuff.Oil)) return true;
                return false;
            }
        }

        // ---------------------------------------------------------------- stirring it

        /// <summary>
        /// Something has struck or pressed the water: at, how wide, how hard (1: a missile; 0.3: a shot). What bursts above it counts for
        /// less the higher it is. Costs nothing where there is no water.
        /// </summary>
        public static void Disturb(Vector3 at, float radius, float strength)
        {
            if (I == null || I.main == null || I.drops >= Drops || strength <= 0f) return;
            Vector3 b = Lane(I.main, at.z);
            float over = at.y - b.y - I.main.Level - radius, near = Mathf.Clamp01(1f - over / (radius * 1.6f + 4f));
            if (over > 0f) strength *= near * near;
            if (strength < 0.02f) return;
            I.Drop(at.x - b.x, at.z, Mathf.Max(radius, 0.7f), 7f * strength, Vector2.zero, 0.9f * strength, 5f * strength);
        }

        /// <summary>How high the water nearest under the ship stands there (a few frames old), or false where there is none.</summary>
        public static bool Height(Vector3 at, out float y)
        {
            y = 0f;
            Water w = I;
            if (w == null || w.main == null || !w.known) return false;
            Vector3 b = Lane(w.main, at.z);
            float x = at.x - b.x, u = x, v = at.z;
            Vector4 d = Vector4.zero;
            for (int i = 0; i < 3; i++) { d = w.Sample(u, v); u = x - d.x; v = at.z - d.z; }       // the waves lean, so look for what has moved here
            y = d.y > 0f ? w.rise * (1f - Mathf.Exp(-d.y / w.rise)) : d.y;
            y = b.y + w.main.Level + w.main.Curve * x * x + y;
            return true;
        }

        Vector4 Sample(float x, float z)
        {
            float u = Mathf.Repeat(x / wide[0], 1f) * coarse, v = Mathf.Repeat(z / wide[0] + phase[0], 1f) * coarse;
            int i = (int)u % coarse, j = (int)v % coarse, i1 = (i + 1) % coarse, j1 = (j + 1) % coarse;
            u -= Mathf.Floor(u); v -= Mathf.Floor(v);
            return Vector4.Lerp(Vector4.Lerp(heights[j * coarse + i], heights[j * coarse + i1], u), Vector4.Lerp(heights[j1 * coarse + i], heights[j1 * coarse + i1], u), v) * main.S.Size;
        }

        static Vector3 Lane(Sheet s, float z)
        {
            Railscape rail = Railscape.I;
            if (rail == null) return Vector3.zero;
            return float.IsNaN(s.Ran) ? rail.Bend(z) : (rail.Bend(z) - rail.Bend(0f)) * Mathf.SmoothStep(0f, 1f, z / 14f);
        }

        // ---------------------------------------------------------------- all the rest

        const float Clear = 10.4f;                                   // the ship's lowest point is 9.3 down
        const float Across = 80f, Along = 128f, Begins = -12f;       // the stirred window, and where it starts
        const int Drops = 48, Pillars = 64, Columns = 192, Rows = 240;

        static Water I;
        readonly List<Sheet> sheets = new List<Sheet>();
        Sheet main;
        Sea sea;
        int size, coarse, cellsX, cellsZ;
        float cell, clock, rise = 1f, quiet;
        readonly RenderTexture[] start = new RenderTexture[3], store = new RenderTexture[3], move = new RenderTexture[3], lean = new RenderTexture[3];
        RenderTexture across, along, squeezed;
        readonly RenderTexture[] flow = new RenderTexture[2], press = new RenderTexture[2], ripple = new RenderTexture[2];
        readonly float[] wide = new float[3], phase = new float[3];
        long windowAt;
        bool fresh;
        int drops, pillars;
        readonly Vector4[] dropAt = new Vector4[Drops], push = new Vector4[Drops], pillarAt = new Vector4[Pillars];
        readonly int[] two = new int[2];
        Vector4[] heights;
        bool known, asking;
        int asked;
        Action<AsyncGPUReadbackRequest> answer;

        static readonly int MoveId0 = Shader.PropertyToID("_WaterMove0"), MoveId1 = Shader.PropertyToID("_WaterMove1"), MoveId2 = Shader.PropertyToID("_WaterMove2"),
            LeanId0 = Shader.PropertyToID("_WaterLean0"), LeanId1 = Shader.PropertyToID("_WaterLean1"), LeanId2 = Shader.PropertyToID("_WaterLean2"),
            FlowId = Shader.PropertyToID("_WaterFlow"), RippleId = Shader.PropertyToID("_WaterRipple"), SizesId = Shader.PropertyToID("_WaterSizes"),
            WindowId = Shader.PropertyToID("_WaterWindow"), CellsId = Shader.PropertyToID("_WaterCells"), ZenithId = Shader.PropertyToID("_WaterZenith"),
            DeepId = Shader.PropertyToID("_Deep"), ThinId = Shader.PropertyToID("_Thin"), FoamId = Shader.PropertyToID("_Foam"), HotId = Shader.PropertyToID("_Hot"),
            ShapeId = Shader.PropertyToID("_Shape"), ReachId = Shader.PropertyToID("_Reach"), SeaId = Shader.PropertyToID("_Sea"), KindId = Shader.PropertyToID("_Kind"),
            PhaseId = Shader.PropertyToID("_Phase"), LaneId = Shader.PropertyToID("_Lane"), BaseId = Shader.PropertyToID("_BaseColor");

        static Mesh grid;
        /// <summary>The grid all sheets share: x is how far across, y how far to the next row, z where the row stands. Rows crowd toward the camera.</summary>
        static Mesh Grid()
        {
            if (grid != null) return grid;
            var v = new Vector3[(Columns + 1) * (Rows + 1)];
            var t = new int[Columns * Rows * 6];
            float Z(int r) { float k = r / (float)Rows; return -20f + 214f * (0.35f * k + 0.65f * k * k); }
            for (int r = 0, i = 0; r <= Rows; r++)
                for (int c = 0; c <= Columns; c++, i++)
                {
                    float u = c * 2f / Columns - 1f;
                    v[i] = new Vector3(Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 1.25f), Z(r + 1) - Z(r), Z(r));
                }
            for (int r = 0, i = 0; r < Rows; r++)
                for (int c = 0; c < Columns; c++)
                {
                    int a = r * (Columns + 1) + c, b = a + Columns + 1;
                    t[i++] = a; t[i++] = b; t[i++] = a + 1;
                    t[i++] = a + 1; t[i++] = b; t[i++] = b + 1;
                }
            grid = new Mesh { name = "water", indexFormat = IndexFormat.UInt32, vertices = v, triangles = t };
            grid.bounds = new Bounds(new Vector3(0f, 0f, 90f), Vector3.one * 700f);
            grid.UploadMeshData(true);
            return grid;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Railscape rail = Railscape.I;
            bool on = Quality > 0 && rail != null;
            Sheet best = null;
            bool any = false;
            for (int i = sheets.Count - 1; i >= 0; i--)
            {
                Sheet s = sheets[i];
                if (s.Laid[0] == null) { Destroy(s.R.gameObject); Destroy(s.M); sheets.RemoveAt(i); if (main == s) main = null; continue; }
                bool live = on && s.Laid[0].gameObject.activeInHierarchy && s.From < Tunnel.FarZ + 150f && s.To > Tunnel.CameraZ;
                if (live != s.Live)
                {
                    s.Live = live;
                    s.R.enabled = live;
                    foreach (MeshRenderer r in s.Laid) if (r != null) r.forceRenderingOff = live;      // still there for shots
                }
                if (!live) continue;
                any = true;
                if (float.IsNaN(s.Ran)) s.Flown += (rail.Speed + s.Drift) * Time.deltaTime; else s.Flown = s.Ran;
                // The one the ship is over is the one it stirs; the next one takes over once it lies under what can be seen.
                if (s.S.Over || s.S.Is == Stuff.Under || s.To < 20f) continue;
                if (best == null || s.From < best.From - 1f || (Mathf.Abs(s.From - best.From) <= 1f && s.Level > best.Level)) best = s;
            }
            if (best != main) { main = best; fresh = true; known = false; }
            if (!any) { drops = 0; if (size > 0 && !on) Release(); return; }

            Sea want = main != null ? main.S.Of : null;
            if (want == null) foreach (Sheet s in sheets) if (s.Live) { want = s.S.Of; break; }
            Build();
            bool changed = sea != want;
            if (changed) { sea = want; Begin(); }
            if (dt > 0f || changed) { clock += dt * sea.Pace; Waves(dt); }      // at once if the quality is changed while the game is paused
            float stirred = Stir(dt);
            drops = 0;

            Color fog = RenderSettings.fogColor, sky = Juice.I != null ? Juice.I.Cam.backgroundColor : fog;
            Shader.SetGlobalColor(ZenithId, sky * 0.75f);
            foreach (Sheet s in sheets) if (s.Live) Paint(s, fog, sky, s == main ? stirred : 0f);
            if (main != null) Ask();
        }

        void Paint(Sheet s, Color fog, Color sky, float stirred)
        {
            Color c = Color.black;
            foreach (MeshRenderer r in s.Laid)
            {
                Color of = r.sharedMaterial.GetColor(BaseId);
                if (s.Laid.Count == 1 || of.maxColorComponent > c.maxColorComponent) c = of;
                if (s.S.Is != Stuff.Melt) break;         // the first is the water's own tone; of melt, the hottest
            }
            Color deep, thin, foam;
            switch (s.S.Is)
            {
                case Stuff.Oil: deep = c * 0.4f; thin = c * 0.8f + new Color(0.05f, 0.03f, 0.012f); foam = Color.Lerp(fog, new Color(0.42f, 0.38f, 0.3f), 0.45f); break;
                case Stuff.Melt:
                    deep = Color.Lerp(new Color(0.075f, 0.055f, 0.05f), fog, 0.15f); thin = foam = c;
                    c = Color.Lerp(c / Mathf.Max(0.05f, c.maxColorComponent), new Color(1f, 0.36f, 0.06f), 0.45f) * 0.95f;
                    break;
                case Stuff.Under: deep = Color.Lerp(c, sky, 0.6f); thin = c * 1.1f; foam = Color.Lerp(c, Color.white, 0.4f); break;
                default: deep = c * 0.62f; thin = Color.Lerp(c, new Color(0.1f, 0.42f, 0.42f), 0.35f) * 1.35f + fog * 0.15f; foam = Color.Lerp(fog, new Color(0.8f, 0.9f, 0.92f), 0.55f); break;
            }
            Material m = s.M;
            m.SetColor(DeepId, deep); m.SetColor(ThinId, thin); m.SetColor(FoamId, foam); m.SetColor(HotId, c);
            float level = s.Level + s.Laid[0].transform.localPosition.y;
            float up = s.S.Over ? -1f : 1f, stand = Mathf.Max(0.25f, -up * level - Clear);
            if (s == main) rise = stand;
            m.SetVector(ShapeId, new Vector4(level, s.Curve, (s.High - s.Low) * 0.5f, up));
            m.SetVector(ReachId, new Vector4(Mathf.Max(s.From, -1000f), Mathf.Min(s.To, 1000f), stand, (s.High + s.Low) * 0.5f));
            float high = Mathf.Sqrt(sea.High * sea.High + sea.SwellHigh * sea.SwellHigh);
            // A sheet whose sea is another place's, for the moment both are in sight, keeps its own height.
            float own = Mathf.Sqrt(s.S.Of.High * s.S.Of.High + s.S.Of.SwellHigh * s.S.Of.SwellHigh), part = s.S.Size * own / high;
            m.SetVector(SeaId, new Vector4(part, 0.62f, s.S.Foam * Mathf.Clamp01(part * 1.4f), 0.5f * high * part));
            m.SetVector(KindId, new Vector4(s.S.Is == Stuff.Melt ? 1f : 0f, s.S.Film, s.S.Is == Stuff.Under ? 1f : 0f, stirred));
            Vector4 at = default;
            for (int k = 0; k < 3; k++) at[k] = Turn(s.Flown, wide[k]);
            if (s == main) for (int k = 0; k < 3; k++) phase[k] = at[k];
            at.w = (float)s.Flown;
            m.SetVector(PhaseId, at);
            m.SetFloat(LaneId, float.IsNaN(s.Ran) ? 0f : 1f);
        }
        static float Turn(double far, float round) { double k = far / round; return (float)(k - Math.Floor(k)); }

        // ---------------------------------------------------------------- waves

        static RenderTexture Sheeted(string name, int w, int h, RenderTextureFormat f, bool round, bool mips = false)
        {
            var t = new RenderTexture(w, h, 0, f, RenderTextureReadWrite.Linear)
            {
                name = "water " + name, enableRandomWrite = true, useMipMap = mips, autoGenerateMips = false,
                wrapMode = round ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, anisoLevel = mips ? 4 : 0
            };
            t.Create();
            return t;
        }

        void Build()
        {
            if (size > 0 && move[0].IsCreated() && flow[0].IsCreated()) return;     // a lost device takes them with it
            Release();
            bool full = Quality > 1;
            size = full ? 256 : 128;
            cell = full ? 0.4f : 0.8f;
            cellsX = Mathf.RoundToInt(Across / cell);
            cellsZ = Mathf.RoundToInt(Along / cell);
            across = Sheeted("across", size, size, RenderTextureFormat.ARGBFloat, false);
            along = Sheeted("along", size, size, RenderTextureFormat.ARGBFloat, false);
            for (int i = 0; i < 3; i++)
            {
                start[i] = Sheeted("start", size, size, RenderTextureFormat.ARGBFloat, false);
                store[i] = Sheeted("foam store", size, size, RenderTextureFormat.RFloat, false);
                move[i] = Sheeted("move", size, size, RenderTextureFormat.ARGBHalf, true, true);
                lean[i] = Sheeted("lean", size, size, RenderTextureFormat.ARGBHalf, true, true);
            }
            for (int i = 0; i < 2; i++)
            {
                flow[i] = Sheeted("flow", cellsX, cellsZ, RenderTextureFormat.ARGBHalf, false);
                press[i] = Sheeted("press", cellsX, cellsZ, RenderTextureFormat.RFloat, false);
                ripple[i] = Sheeted("ripple", cellsX, cellsZ, RenderTextureFormat.RGHalf, false);
            }
            squeezed = Sheeted("squeezed", cellsX, cellsZ, RenderTextureFormat.RFloat, false);
            coarse = size >> 2;
            heights = new Vector4[coarse * coarse];
            sea = null;
            fresh = true;
        }

        void Release()
        {
            size = 0;
            asked++;            // whatever is still on its way back is of no use
            asking = known = false;
            Drop(ref across); Drop(ref along); Drop(ref squeezed);
            foreach (RenderTexture[] of in new[] { start, store, move, lean, flow, press, ripple }) for (int i = 0; i < of.Length; i++) Drop(ref of[i]);
        }
        static void Drop(ref RenderTexture t) { if (t == null) return; t.Release(); Destroy(t); t = null; }
        void OnDestroy() { Release(); if (I == this) I = null; }

        /// <summary>A sea's strength for its height: the waves' mean square is strength g²/5w⁴, half as much again for a sharp peak.</summary>
        static Vector4 Strength(float high, float length, float heading)
        {
            const float g = 9.81f, sharp = 3.3f;
            float peak = Mathf.Sqrt(g * Tunnel.TwoPi / length);
            return new Vector4(high * high / 16f * 5f * peak * peak * peak * peak * (1f - 0.287f * Mathf.Log(sharp)) / (g * g), peak, sharp, heading);
        }

        void Begin()
        {
            // Three patterns whose widths never fall into step, so the eye finds no repeat.
            wide[0] = sea.Wide; wide[1] = sea.Wide * 0.2371f; wide[2] = sea.Wide * 0.0573f;
            int k = ocean.FindKernel("Begin");
            ocean.SetInt("_Size", size);
            ocean.SetFloat("_Gravity", 9.81f);
            ocean.SetFloat("_Depth", 500f);
            ocean.SetVector("_WindA", Strength(sea.High, sea.Long, sea.Heading));
            ocean.SetVector("_WindB", new Vector4(sea.Broad, sea.Narrow, sea.Fade, 0f));
            ocean.SetVector("_SwellA", sea.SwellHigh > 0f ? Strength(sea.SwellHigh, sea.SwellLong, sea.SwellHeading) : Vector4.zero);
            ocean.SetVector("_SwellB", new Vector4(1f, 0.85f, Mathf.Max(0.5f, sea.Fade), 0f));
            for (int i = 0; i < 3; i++)
            {
                ocean.SetInt("_Seed", 17 + i * 101);
                ocean.SetFloat("_Length", wide[i]);
                ocean.SetFloat("_CutLow", i == 0 ? 0.0001f : Tunnel.TwoPi / wide[i] * 6f);
                ocean.SetFloat("_CutHigh", i == 2 ? 9999f : Tunnel.TwoPi / wide[i + 1] * 6f);
                ocean.SetTexture(k, "_H0Out", start[i]);
                ocean.SetTexture(k, "_FoamStore", store[i]);
                ocean.Dispatch(k, size / 8, size / 8, 1);
            }
            known = false;
        }

        void Waves(float dt)
        {
            int rows = ocean.FindKernel(size == 256 ? "RowsFull" : "RowsHalf"), columns = ocean.FindKernel(size == 256 ? "ColumnsFull" : "ColumnsHalf");
            ocean.SetFloat("_Gravity", 9.81f);
            ocean.SetFloat("_Depth", 500f);
            ocean.SetFloat("_Clock", clock);
            ocean.SetFloat("_Step", dt);
            ocean.SetFloat("_Choppy", sea.Choppy);
            ocean.SetFloat("_Linger", sea.Linger);
            for (int i = 0; i < 3; i++)
            {
                ocean.SetFloat("_Length", wide[i]);
                ocean.SetTexture(rows, "_H0", start[i]);
                ocean.SetTexture(rows, "_AcrossOut", across);
                ocean.SetTexture(rows, "_AlongOut", along);
                ocean.Dispatch(rows, size, 1, 1);
                ocean.SetTexture(columns, "_Across", across);
                ocean.SetTexture(columns, "_Along", along);
                ocean.SetTexture(columns, "_FoamStore", store[i]);
                ocean.SetTexture(columns, "_MoveOut", move[i]);
                ocean.SetTexture(columns, "_LeanOut", lean[i]);
                ocean.Dispatch(columns, size, 1, 1);
                move[i].GenerateMips();
                lean[i].GenerateMips();
            }
            Shader.SetGlobalTexture(MoveId0, move[0]); Shader.SetGlobalTexture(MoveId1, move[1]); Shader.SetGlobalTexture(MoveId2, move[2]);
            Shader.SetGlobalTexture(LeanId0, lean[0]); Shader.SetGlobalTexture(LeanId1, lean[1]); Shader.SetGlobalTexture(LeanId2, lean[2]);
            Shader.SetGlobalVector(SizesId, new Vector4(wide[0], wide[1], wide[2], size));
        }

        /// <summary>The long waves' heights, asked back from the GPU; they come a few frames late, which waves this slow don't show.</summary>
        void Ask()
        {
            if (asking || !SystemInfo.supportsAsyncGPUReadback) return;
            asking = true;
            int now = ++asked;
            answer ??= Answer;
            pendingAs = now;
            AsyncGPUReadback.Request(move[0], 2, TextureFormat.RGBAFloat, answer);
        }
        int pendingAs;
        void Answer(AsyncGPUReadbackRequest r)
        {
            if (this == null || pendingAs != asked) return;
            asking = false;
            if (r.hasError || heights == null) return;
            var got = r.GetData<Vector4>();
            if (got.Length != heights.Length) return;
            got.CopyTo(heights);
            known = true;
        }

        // ---------------------------------------------------------------- the stirred window

        void Drop(float x, float z, float radius, float down, Vector2 way, float foam, float out_)
        {
            if (drops >= Drops) return;
            dropAt[drops] = new Vector4(x, z, radius, down);
            push[drops++] = new Vector4(way.x, way.y, foam, out_);
        }

        /// <summary>
        /// The ship's wash. The water is far enough below that what lies straight under the ship is out of the picture, so the wash shows
        /// where the ship stands before the water as you see it, and streams back under it from there.
        /// </summary>
        void Wash(float dt)
        {
            Game g = Game.I;
            if (g == null || g.Player == null || !g.Player.Alive) return;
            Vector3 p = g.Player.Position;
            float level = main.Level + main.Laid[0].transform.localPosition.y, near = Mathf.Clamp01((10f - (p.y - level)) / 6f);
            if (p.y > -2f || near <= 0f) return;
            float far = level / p.y, z = Mathf.Min(Tunnel.CameraZ * (1f - far), 40f), k = near * Railscape.I.Speed * dt;       // by how far you have come, so a fast ride leaves as much as a slow one
            if (k <= 0f) return;
            for (int e = -1; e <= 1; e += 2) Drop(p.x * far + e * 1.5f, z, 1f, 1.1f * k, new Vector2(e * 1.6f * k, 0f), 0.6f * k, 0f);
            Drop(p.x * far, z + 1.5f, 1.8f, 0.9f * k, Vector2.zero, 0f, 1.2f * k);
        }

        float Stir(float dt)
        {
            if (main == null) return 0f;
            Wash(dt);
            Standing();
            if (drops > 0 || pillars > 0) quiet = 0f; else quiet += dt;
            // The window moves over the water by whole cells, so nothing in it is smeared by the ride.
            double behind = main.Flown + Begins;
            long at = (long)Math.Floor(behind / cell);
            int slide = (int)Math.Max(-9999, Math.Min(9999, at - windowAt));
            windowAt = at;
            float nearZ = (float)(at * (double)cell - main.Flown);
            if (fresh || Math.Abs(slide) > cellsZ)
            {
                fresh = false;
                slide = 0;
                foreach (RenderTexture t in flow) Wipe(t);
                foreach (RenderTexture t in press) Wipe(t);
                foreach (RenderTexture t in ripple) Wipe(t);
            }
            if (dt > 0f && quiet < 8f) Flow(Mathf.Min(dt, 0.025f), slide, nearZ);
            else if (quiet >= 8f && dt > 0f && quiet - dt < 8f) fresh = true;     // long settled: wiped once
            Shader.SetGlobalTexture(FlowId, flow[0]);
            Shader.SetGlobalTexture(RippleId, ripple[0]);
            Shader.SetGlobalVector(WindowId, new Vector4(-Across * 0.5f, nearZ, 1f / Across, 1f / Along));
            Shader.SetGlobalVector(CellsId, new Vector4(1f / cellsX, 1f / cellsZ, cell, 0f));
            return quiet < 8f ? 1f : 0f;
        }

        static void Wipe(RenderTexture t)
        {
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = t;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = was;
        }

        void Flow(float dt, int slide, float nearZ)
        {
            for (int i = 0; i < drops; i++) { dropAt[i].x += Across * 0.5f; dropAt[i].y -= nearZ; }
            for (int i = 0; i < pillars; i++) { pillarAt[i].x += Across * 0.5f; pillarAt[i].y -= nearZ; }
            int carry = fluid.FindKernel("Carry"), squeeze = fluid.FindKernel("Squeeze"), settle = fluid.FindKernel("Settle"), free = fluid.FindKernel("Free"), rippling = fluid.FindKernel("Ripple");
            int x = (cellsX + 7) / 8, z = (cellsZ + 7) / 8;
            two[0] = cellsX; two[1] = cellsZ;
            fluid.SetInts("_Cells", two);
            fluid.SetFloat("_Cell", cell);
            fluid.SetFloat("_Step", dt);
            fluid.SetFloat("_FoamFade", main.S.Is == Stuff.Melt ? 0.35f : main.S.Is == Stuff.Oil ? 0.8f : 0.5f);
            fluid.SetFloat("_RippleSpeed", main.S.Is == Stuff.Melt ? 2.5f : 7f);
            fluid.SetInt("_DropCount", drops);
            fluid.SetInt("_PillarCount", pillars);
            fluid.SetVectorArray("_Drops", dropAt);
            fluid.SetVectorArray("_Pushes", push);
            fluid.SetVectorArray("_Pillars", pillarAt);
            fluid.SetFloat("_PillarPace", main.Drift);
            two[0] = 0; two[1] = slide;
            fluid.SetInts("_Slide", two);

            fluid.SetTexture(carry, "_Flow", flow[0]);
            fluid.SetTexture(carry, "_FlowOut", flow[1]);
            fluid.Dispatch(carry, x, z, 1);
            fluid.SetTexture(rippling, "_Ripples", ripple[0]);
            fluid.SetTexture(rippling, "_RipplesOut", ripple[1]);
            fluid.Dispatch(rippling, x, z, 1);
            (ripple[0], ripple[1]) = (ripple[1], ripple[0]);

            fluid.SetTexture(squeeze, "_Flow", flow[1]);
            fluid.SetTexture(squeeze, "_SqueezedOut", squeezed);
            fluid.Dispatch(squeeze, x, z, 1);
            fluid.SetTexture(settle, "_Squeezed", squeezed);
            int steps = size == 256 ? 14 : 8;
            for (int i = 0; i < steps; i++)
            {
                if (i == 1) { two[1] = 0; fluid.SetInts("_Slide", two); }
                fluid.SetTexture(settle, "_Press", press[0]);
                fluid.SetTexture(settle, "_PressOut", press[1]);
                fluid.Dispatch(settle, x, z, 1);
                (press[0], press[1]) = (press[1], press[0]);
            }
            fluid.SetTexture(free, "_Flow", flow[1]);
            fluid.SetTexture(free, "_Press", press[0]);
            fluid.SetTexture(free, "_FlowOut", flow[0]);
            fluid.Dispatch(free, x, z, 1);
        }

        // ---------------------------------------------------------------- what stands in it

        readonly Dictionary<Scenic.Item, Vector3[]> feet = new Dictionary<Scenic.Item, Vector3[]>();
        static readonly List<MeshFilter> meshes = new List<MeshFilter>();
        static readonly List<Vector3> points = new List<Vector3>();
        static readonly List<int> corners = new List<int>();
        static readonly Dictionary<Vector2Int, Vector4> marks = new Dictionary<Vector2Int, Vector4>();
        static readonly List<Vector3> found = new List<Vector3>();
        static readonly Vector3[] None = new Vector3[0];
        Scenic of;

        /// <summary>The feet of whatever streams past standing in the water: each makes foam, and a wake where the water runs by it.</summary>
        void Standing()
        {
            pillars = 0;
            var view = main.Owner as Scenic;
            if (view != of) { of = view; feet.Clear(); }
            if (view == null) return;
            bool looked = false;
            foreach (Scenic.Item it in view.Streamed)
            {
                if (it.Pos.z < Begins || it.Pos.z > Along + Begins + 20f || (it.Home != null && !ReferenceEquals(it.Home, main.Home)) || !it.T.gameObject.activeInHierarchy) continue;
                if (!feet.TryGetValue(it, out Vector3[] at))
                {
                    if (looked) continue;      // one a frame
                    looked = true;
                    feet[it] = at = Feet(it);
                }
                foreach (Vector3 f in at)
                {
                    float z = it.Pos.z + f.y;
                    if (pillars >= Pillars || z < Begins || z > Along + Begins) continue;
                    pillarAt[pillars++] = new Vector4(it.Pos.x + f.x, z, f.z, 0f);
                }
            }
        }

        /// <summary>Where a thing's solid faces cut the water's level: rounds of (across, along, radius) about its own place.</summary>
        Vector3[] Feet(Scenic.Item it)
        {
            const float mesh = 3.5f;
            it.T.GetComponentsInChildren(false, meshes);
            marks.Clear();
            Vector3 home = it.T.position;
            float level = main.Level - it.Pos.y;
            foreach (MeshFilter f in meshes)
            {
                Mesh m = f.sharedMesh;
                var r = f.GetComponent<MeshRenderer>();
                if (m == null || r == null || !m.isReadable || !Solid.IsSolid(r.sharedMaterial) || m.vertexCount > 12000) continue;
                Matrix4x4 to = Matrix4x4.Translate(-home) * f.transform.localToWorldMatrix;
                m.GetVertices(points);
                float low = 1e9f, high = -1e9f;
                for (int i = 0; i < points.Count; i++) { Vector3 p = to.MultiplyPoint3x4(points[i]); points[i] = p; low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); }
                if (low > level || high < level) continue;
                for (int sub = 0; sub < m.subMeshCount; sub++)
                {
                    m.GetTriangles(corners, sub);
                    for (int i = 0; i + 2 < corners.Count; i += 3)
                        for (int e = 0; e < 3; e++)
                        {
                            Vector3 a = points[corners[i + e]], b = points[corners[i + (e + 1) % 3]];
                            if (a.y > level == b.y > level) continue;
                            Vector3 p = Vector3.Lerp(a, b, (level - a.y) / (b.y - a.y));
                            var key = new Vector2Int(Mathf.FloorToInt(p.x / mesh), Mathf.FloorToInt(p.z / mesh));
                            marks.TryGetValue(key, out Vector4 was);
                            marks[key] = new Vector4(was.x + p.x, was.y + p.z, was.z + p.x * p.x + p.z * p.z, was.w + 1f);
                        }
                }
            }
            found.Clear();
            foreach (Vector4 k in marks.Values)
            {
                float x = k.x / k.w, z = k.y / k.w;
                found.Add(new Vector3(x, z, Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0f, k.z / k.w - x * x - z * z)), 0.5f, 2.2f)));
                if (found.Count >= 14) break;
            }
            return found.Count == 0 ? None : found.ToArray();
        }
    }
}
