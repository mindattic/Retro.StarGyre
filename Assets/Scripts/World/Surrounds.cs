using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What lies outside the course (RSG-T174): the land running out to hills in the haze, a roof where the place is
    /// shut in, and banks of fog or dust drifting beside the way. Each scenery keeps its own set pieces; this fills the
    /// emptiness round them, so a stage is somewhere and not a tube of things. All of it stays outside the play field,
    /// and like all scenery it never collides.
    /// </summary>
    public sealed class Surrounds : MonoBehaviour
    {
        // ---------------------------------------------------------------- what each scenery gets

        public sealed class Place
        {
            public Surface? Ground; public float Y = -30f, Rough = 5f, Rise = 34f, Reach = 34f, Tile = 24f, Tone = 0.6f;
            public bool Roof;                       // the same land again overhead: caves and halls
            public float Lights;                    // how strongly the ground's own lights show, in the accent's colour
            public int Banks = 34; public float Thick = 0.3f, Size = 34f, Tint = 0.12f, Pale = 0.1f;
            public float From = 0f, To = 360f;      // where round the rail the banks lie, in degrees; 270 is straight down
        }

        static Place For(Theme t)
        {
            Biome biome = Biomes.Of(t);
            if (biome != null) return biome.Round;
            if (t.Scenery == Scenery.Cavern && Biomes.Owned(t.Stage)) return new Place { Banks = 30, Thick = 0.3f, Size = 26f };      // it brings its own rock (RSG-T270)
            if (t.Scenery == Scenery.City && t.Stage == 85 && Biomes.Owned(85)) return new Place { Banks = 34, Thick = 0.28f, Size = 42f, Tint = 0.3f, From = 195f, To = 345f };      // it hangs over a drop, with no ground (RSG-T273)
            switch (t.Scenery)
            {
                case Scenery.None: return new Place { Banks = 22, Thick = 0.16f, Size = 52f, Tint = 0.5f };
                case Scenery.Battle: return new Place { Banks = 30, Thick = 0.26f, Size = 46f, Tint = 0.3f };
                case Scenery.Graveyard: return new Place { Banks = 36, Thick = 0.3f, Size = 42f };
                case Scenery.Asteroids: return new Place { Banks = 34, Thick = 0.3f, Size = 44f, Tint = 0.2f };
                case Scenery.AsteroidCanyon: return new Place { Banks = 44, Thick = 0.36f, Size = 40f };
                case Scenery.RingPlane: return new Place { Banks = 24, Thick = 0.2f, Size = 44f };
                case Scenery.BlackHole: return new Place { Banks = 26, Thick = 0.24f, Size = 46f, Tint = 0.45f };
                case Scenery.Nebula: return new Place { Banks = 24, Thick = 0.22f, Size = 48f, Tint = 0.4f };
                case Scenery.Canyon: return new Place { Ground = Surface.Rock, Y = -31f, Rough = 5f, Rise = 52f, Reach = 30f, Banks = 44, Thick = 0.34f, Size = 30f, From = 195f, To = 345f };
                case Scenery.Bridges: return new Place { Ground = Surface.Rock, Y = -52f, Rough = 9f, Rise = 74f, Reach = 26f, Banks = 48, Thick = 0.4f, Size = 40f, From = 190f, To = 350f };
                case Scenery.Cavern: return new Place { Ground = Surface.Rock, Y = -27f, Rough = 6f, Rise = 44f, Reach = 20f, Roof = true, Banks = 30, Thick = 0.3f, Size = 26f };
                case Scenery.Gut: return new Place { Ground = Surface.Hide, Y = -25f, Rough = 4f, Rise = 42f, Reach = 16f, Roof = true, Tile = 12f, Lights = 0.5f, Banks = 26, Thick = 0.3f, Size = 24f };
                case Scenery.Facility: return new Place { Ground = Surface.Plate, Y = -26f, Rough = 0f, Rise = 44f, Reach = 24f, Roof = true, Tile = 16f, Lights = 1.2f, Banks = 22, Thick = 0.24f, Size = 26f };
                case Scenery.Labyrinth: return new Place { Ground = Surface.Plate, Y = -30f, Rough = 0f, Rise = 48f, Reach = 26f, Roof = true, Tile = 24f, Lights = 1.2f, Banks = 26, Thick = 0.28f, Size = 28f };
                case Scenery.Clockwork: return new Place { Ground = Surface.Plate, Y = -40f, Rough = 0f, Rise = 60f, Reach = 34f, Roof = true, Tile = 24f, Lights = 0.9f, Banks = 30, Thick = 0.3f, Size = 34f };
                case Scenery.City: return new Place { Ground = Surface.Plate, Y = -24.6f, Rough = 0f, Rise = 0f, Tile = 24f, Tone = 0.4f, Lights = 1.4f, Banks = 44, Thick = 0.34f, Size = 30f, Tint = 0.3f, From = 195f, To = 345f };
                case Scenery.Jungle: return new Place { Banks = 42, Thick = 0.32f, Size = 26f, From = 180f, To = 360f };
                case Scenery.Ice: return new Place { Banks = 40, Thick = 0.36f, Size = 36f, Pale = 0.35f, From = 170f, To = 370f };
                case Scenery.Lava: return new Place { Banks = 40, Thick = 0.4f, Size = 34f, Tint = 0.25f };
                case Scenery.Ocean: case Scenery.Rig: return new Place { Banks = 24, Thick = 0.22f, Size = 40f, Pale = 0.25f, From = -10f, To = 190f };
                case Scenery.Reef: return new Place { Banks = 26, Thick = 0.26f, Size = 32f };
                case Scenery.Storm: return new Place { Banks = 44, Thick = 0.4f, Size = 36f };
                case Scenery.Prisms: return new Place { Banks = 26, Thick = 0.24f, Size = 34f, Tint = 0.45f };
                default: return new Place { Banks = 32, Thick = 0.3f, Size = 32f };
            }
        }

        // ---------------------------------------------------------------- the land

        const float Chunk = 48f;            // every tile size used divides it, so the pattern meets at the seams
        const int Chunks = 5, Across = 34, Along = 12;
        const float Near = Tunnel.CameraZ - 20f, Wide = 190f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor"), LightColor = Shader.PropertyToID("_LightColor");

        sealed class Land { public readonly List<Transform> Pieces = new List<Transform>(); public GameObject Root; public Material M; }
        readonly Dictionary<(Scenery, Place), Land> lands = new Dictionary<(Scenery, Place), Land>();
        bool same;                              // both worlds lie in it
        Land land, was;                         // was: of the world that is ending (RSG-T295)
        Color wantBase, wantLight, nowBase, nowLight, accent;
        float pale;

        /// <summary>Raise a stage's land ahead of time, put away.</summary>
        internal void Ready(Theme t)
        {
            Place p = For(t);
            if (!p.Ground.HasValue) return;
            var key = (t.Scenery, Biomes.Of(t)?.Round);
            if (lands.ContainsKey(key)) return;
            lands[key] = Raise(p);
            lands[key].Root.SetActive(false);
        }

        /// <summary>All land but the one that is showing.</summary>
        internal void LetGoOthers(Crossing to)
        {
            var gone = new List<(Scenery, Place)>();
            foreach (var kv in lands) if (kv.Value != land) gone.Add(kv.Key);
            foreach (var key in gone)
            {
                Land l = lands[key];
                lands.Remove(key);
                var own = new List<Object> { l.M };
                foreach (Transform t in l.Pieces) own.Add(t.GetComponent<MeshFilter>().sharedMesh);
                l.Root.SetActive(false);
                to.Discard(l.Root, own);
            }
            was = null;
        }

        /// <summary>One world's land runs out where that world ends and the next one's begins with it: whole slabs, sunk the more the nearer the break.</summary>
        void Set(Land l, bool ends, bool begins)
        {
            Crossing by = Crossing.I;
            int sides = l.Pieces.Count / Chunks;
            for (int i = 0; i < l.Pieces.Count; i++)
            {
                float z = Near + Mathf.Repeat(i / sides * Chunk - gone, Chunk * Chunks) - Chunk, sunk = 0f;
                bool on = true;
                if (by != null && by.Busy)
                {
                    float left = Mathf.Max(ends ? by.Ends - z - Chunk : -999f, begins ? z - by.Begins : -999f);
                    on = left > -Chunk * 0.5f;
                    float k = Mathf.Clamp01(1f - left / 170f) * Mathf.InverseLerp(4f, 130f, z);
                    sunk = k * k * 34f * (by.Swapped ? 1f : by.Loose) * (i % sides == 0 ? -1f : 1f);
                }
                if (l.Pieces[i].gameObject.activeSelf != on) l.Pieces[i].gameObject.SetActive(on);
                l.Pieces[i].localPosition = new Vector3(0f, sunk, z);
            }
        }
        Place place, air;         // air: whose banks of fog drift by, the place's own or a district's
        Railscape rail;
        float gone;

        public void Init(Railscape rail)
        {
            this.rail = rail;
            MakeBanks();
        }

        public void SetTheme(Theme t)
        {
            bool over = rail.Changing;
            place = air = For(t);
            if (was != null) was.Root.SetActive(false);
            was = over && Crossing.I.Both ? land : null;
            same = false;
            if (land != null && was == null) land.Root.SetActive(false);
            land = null;
            if (place.Ground.HasValue)
            {
                var key = (t.Scenery, Biomes.Of(t)?.Round);      // a biome may lie in different land in different stages
                if (!lands.TryGetValue(key, out land)) lands[key] = land = Raise(place);
                land.Root.SetActive(true);
                Color c = Color.Lerp(t.Rock, t.Fog, 0.25f) * place.Tone;
                c.a = 1f;
                wantBase = c;
                wantLight = t.Accent * place.Lights;
                if (land == was) { was = null; same = true; }             // the same land goes on, and only its colours change
                else { nowBase = wantBase; nowLight = wantLight; }
                if (!over) { nowBase = wantBase; nowLight = wantLight; }
                Paint();
            }
            if (over) return;                   // the fog stays, and thins into the next place's as it goes round
            accent = t.Accent;
            pale = place.Pale;
            for (int i = 0; i < BankCount; i++) Drift(i, Random.Range(Near, FarBank));
        }

        void Paint()
        {
            land.M.SetColor(BaseColor, nowBase);
            land.M.SetColor(EmissionColor, nowBase * 0.12f);
            land.M.SetColor(LightColor, nowLight);
        }

        /// <summary>Another district's banks (RSG-T252); null for the place's own.</summary>
        public void Shift(Place p, bool now)
        {
            air = p ?? place;
            if (now && !rail.Changing) for (int i = 0; i < BankCount; i++) Drift(i, Random.Range(Near, FarBank));
        }

        /// <summary>Straight pieces of ground laid end to end; the Skin shader bends them along the rail.</summary>
        Land Raise(Place p)
        {
            var l = new Land { Root = new GameObject("Land") };
            l.Root.transform.SetParent(transform, false);
            l.M = new Material(Skins.Of(p.Ground.Value, Color.gray, p.Tile)) { name = "land" };
            l.M.SetFloat("_Bent", 1f);
            for (int n = 0; n < Chunks; n++)
                for (int side = 0; side < (p.Roof ? 2 : 1); side++)
                {
                    float up = side == 0 ? 1f : -1f;
                    Mesh m = Piece(p, n, up);
                    Transform t = MeshKit.Make(up > 0f ? "Ground" : "Roof", m, l.M, l.Root.transform).transform;
                    l.Pieces.Add(t);
                }
            return l;
        }

        static Mesh Piece(Place p, int n, float up)
        {
            var at = new Vector3[Across + 1, Along + 1];
            for (int i = 0; i <= Across; i++)
            {
                // Closer together over the middle, where the ground is seen best.
                float u = i / (float)Across * 2f - 1f, x = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 1.5f) * Wide;
                for (int k = 0; k <= Along; k++)
                {
                    float z = k * Chunk / Along, h = Height(p, x, n * Chunk + z, up);
                    at[i, k] = new Vector3(x, h, z);
                }
            }
            var v = new Vector3[Across * Along * 6];
            int q = 0;
            for (int i = 0; i < Across; i++)
                for (int k = 0; k < Along; k++)
                {
                    Vector3 a = at[i, k], b = at[i, k + 1], c = at[i + 1, k + 1], d = at[i + 1, k];
                    if (up > 0f) { v[q++] = a; v[q++] = b; v[q++] = c; v[q++] = a; v[q++] = c; v[q++] = d; }
                    else { v[q++] = a; v[q++] = c; v[q++] = b; v[q++] = a; v[q++] = d; v[q++] = c; }
                }
            var idx = new int[v.Length];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            var m = new Mesh { name = "land", vertices = v, triangles = idx };
            m.RecalculateNormals();
            m.bounds = new Bounds(new Vector3(0f, 0f, Chunk * 0.5f), new Vector3(900f, 900f, Chunk));    // the bend moves it far aside
            return m;
        }

        /// <summary>Flat enough under the way, climbing to hills out past Reach. up -1 is the roof, the same upside down.</summary>
        static float Height(Place p, float x, float z, float up)
        {
            const float period = Chunk * Chunks;
            float hills = 0.62f * Noise(x / 30f, z, 8, period, up) + 0.28f * Noise(x / 13f, z, 20, period, up + 5f) + 0.1f * Noise(x / 5f, z, 48, period, up + 9f);
            float out01 = Mathf.Clamp01((Mathf.Abs(x) - p.Reach) / 74f);
            float climb = p.Rise * Mathf.Pow(out01, 0.75f) * (p.Rough <= 0f ? 1f : 0.45f + 1.1f * hills);
            return up * (p.Y + p.Rough * (hills - 0.5f) * 2f + climb);
        }

        /// <summary>Smooth noise, 0..1, that repeats after period metres of z.</summary>
        static float Noise(float x, float z, int cells, float period, float seed)
        {
            float v = Mathf.Repeat(z / period, 1f) * cells;
            int j = (int)v, i = Mathf.FloorToInt(x);
            float fx = x - i, fz = v - j;
            fx = fx * fx * (3f - 2f * fx); fz = fz * fz * (3f - 2f * fz);
            int j1 = (j + 1) % cells;
            return Mathf.Lerp(Mathf.Lerp(Dot(i, j, seed), Dot(i + 1, j, seed), fx), Mathf.Lerp(Dot(i, j1, seed), Dot(i + 1, j1, seed), fx), fz);
        }
        static float Dot(int i, int j, float seed) => Mathf.Repeat(Mathf.Sin(i * 127.1f + j * 311.7f + seed * 74.7f) * 43758.547f, 1f);

        // ---------------------------------------------------------------- the banks of fog

        const int BankCount = 48;
        const float FarBank = 125f;
        struct Bank { public Vector3 At; public float Half, Turn, Spin, Mul, Strength, Mix, Thick; public int Cell; }
        readonly Bank[] banks = new Bank[BankCount];
        readonly Vector3[] verts = new Vector3[BankCount * 4];
        readonly Color[] colours = new Color[BankCount * 4];
        readonly Vector2[] uvs = new Vector2[BankCount * 4];
        readonly Vector4[] cards = new Vector4[BankCount * 4];      // for Roil: the place on the card, which bank, 1
        Mesh sheet;

        void MakeBanks()
        {
            var shader = Resources.Load<Shader>("Shaders/Mist");
            if (shader == null || !shader.isSupported) { Debug.LogWarning("[StarGyre] no fog banks on this device"); return; }
            var m = new Material(shader) { name = "mist" };
            m.SetTexture("_Sheet", Resources.Load<Texture2D>("Surfaces/mist"));
            SkyDome.Hazed(m, x => x.SetFloat("_Far", SkyDome.VeilEnd));
            // The banks roil like every other cloud (RSG-T289), where that shader runs.
            Shader roil = Churn.Of("Roil");
            if (roil != null)
            {
                m = Look.Roil(Color.white, false, 0.3f);
                m.SetVector("_Near", new Vector4(9f, 30f, 0f, 0f));
                SkyDome.Hazed(m, x => x.SetVector("_CameraFadeParams", new Vector4(SkyDome.VeilEnd, 1f / (SkyDome.VeilEnd * -0.28f), 0f, 0f)));
                m.SetFloat("_Soft", 7f);
                m.SetFloat("_Fogged", 0f);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 40;
            }
            var idx = new int[BankCount * 6];
            for (int i = 0; i < BankCount; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 2; idx[t + 2] = v + 1; idx[t + 3] = v; idx[t + 4] = v + 3; idx[t + 5] = v + 2;
            }
            sheet = new Mesh { name = "mist" };
            sheet.MarkDynamic();
            sheet.vertices = verts;
            sheet.triangles = idx;
            sheet.bounds = new Bounds(new Vector3(0f, 0f, 60f), Vector3.one * 600f);
            MeshKit.Make("Mist", sheet, m, transform);
        }

        void Drift(int i, float z)
        {
            float half = air.Size * Random.Range(0.35f, 0.7f), a = Random.Range(air.From, air.To) * Mathf.Deg2Rad;
            // Clear of the ring by the card's own size, so no bank ever hangs over the fight.
            float r = 13f + half * 0.8f + Mathf.Pow(Random.value, 1.6f) * 46f;
            banks[i] = new Bank
            {
                At = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z), Half = half, Turn = Random.Range(-0.35f, 0.35f), Spin = Random.Range(-0.03f, 0.03f),
                Mul = Random.Range(0.86f, 1f), Strength = Random.Range(0.55f, 1f), Mix = Random.value * air.Tint, Cell = Random.Range(0, 4),
                Thick = i < air.Banks ? Mathf.Min(0.85f, air.Thick * 1.9f) : 0f
            };
            float u = (banks[i].Cell % 2) * 0.5f, w = (banks[i].Cell / 2) * 0.5f;
            int v = i * 4;
            uvs[v] = new Vector2(u, w); uvs[v + 1] = new Vector2(u + 0.5f, w); uvs[v + 2] = new Vector2(u + 0.5f, w + 0.5f); uvs[v + 3] = new Vector2(u, w + 0.5f);
            float seed = Random.Range(0f, 40f);
            cards[v] = new Vector4(-1f, -1f, seed, 1f); cards[v + 1] = new Vector4(1f, -1f, seed, 1f); cards[v + 2] = new Vector4(1f, 1f, seed, 1f); cards[v + 3] = new Vector4(-1f, 1f, seed, 1f);
        }

        /// <summary>Runs after the scenery, which sets the fog this takes its colour from.</summary>
        public void Tick(float dt, float speed)
        {
            if (place == null) return;
            if (land != null || was != null)
            {
                gone = Mathf.Repeat(gone + speed * dt, Chunk * Chunks);
                Crossing by = Crossing.I;
                if (was != null && !by.Busy) { was.Root.SetActive(false); was = null; }
                if (land != null) Set(land, same || !by.Swapped, by.Swapped);
                if (was != null) Set(was, true, false);
                if (land != null && nowBase != wantBase)
                {
                    nowBase = Color.Lerp(nowBase, wantBase, 1f - Mathf.Exp(-dt * 1.5f));
                    nowLight = Color.Lerp(nowLight, wantLight, 1f - Mathf.Exp(-dt * 1.5f));
                    Paint();
                }
            }
            if (sheet == null) return;
            Theme t = rail.CurrentTheme;
            float ease = 1f - Mathf.Exp(-dt * 1.5f);
            accent = Color.Lerp(accent, t.Accent, ease);
            pale = Mathf.Lerp(pale, place.Pale, ease);
            Color fog = RenderSettings.fogColor, basis = Color.Lerp(fog * 2.3f + new Color(0.035f, 0.036f, 0.045f), Color.white, pale * 0.5f);
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < BankCount; i++)
            {
                Bank b = banks[i];
                b.At.z -= speed * b.Mul * dt;
                b.Turn += b.Spin * dt;
                banks[i] = b;
                if (b.At.z < Near || b.At.z > FarBank + 60f) { Drift(i, Random.Range(FarBank - 4f, FarBank + 6f)); b = banks[i]; }
                Vector3 c = b.At + rail.Bend(b.At.z);
                float s = Mathf.Sin(b.Turn) * b.Half, k = Mathf.Cos(b.Turn) * b.Half;
                Vector3 x = new Vector3(k, s, 0f), y = new Vector3(-s, k, 0f) * 0.8f;
                int v = i * 4;
                verts[v] = c - x - y; verts[v + 1] = c + x - y; verts[v + 2] = c + x + y; verts[v + 3] = c - x + y;
                Color colour = Color.Lerp(basis, accent * (0.35f + fog.maxColorComponent * 0.8f), b.Mix);
                if (linear) colour = colour.linear;
                colour.a = b.Thick * b.Strength;
                colours[v] = colours[v + 1] = colours[v + 2] = colours[v + 3] = colour;
            }
            sheet.vertices = verts;
            sheet.uv = uvs;
            sheet.SetUVs(1, cards);
            sheet.colors = colours;
        }
    }
}
