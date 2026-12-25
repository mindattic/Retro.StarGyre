using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ice planet (RSG-T70): flying low over a frozen sea through a canyon of ice. Floes of pale ice drift
    /// past below the ring with cyan cracks glowing between them; tall spires and canyon walls stand at the sides;
    /// a blizzard streams through (one dynamic speck mesh, blown sideways by a gusting wind); aurora curtains hang
    /// in the sky far ahead and ripple. All scenery, and solid (Solid.cs), so it keeps out of the middle of the view. Positions are kept straight and drawn through the rail's bend; the rail may run
    /// backwards, so everything recycles at whichever end it leaves. While shown it owns the fog and the camera
    /// background: a cold polar dusk.
    /// </summary>
    public sealed class Ice : MonoBehaviour
    {
        const int FloeCount = 34;
        const int CrackCount = 22;
        const int SpireCount = 26;
        const int CurtainCount = 3;
        const int SnowCount = 320;
        const float SeaY = -12f;
        const float ClearRadius = 16f;
        const float FarMin = 145f, FarMax = 185f, NearMin = -12f, NearMax = 4f;
        const float BackLimit = Tunnel.CameraZ - 14f, FrontLimit = 195f;

        static readonly Color IceColor = new Color(0.4f, 0.52f, 0.66f);
        static readonly Color DeepIce = new Color(0.27f, 0.39f, 0.56f);
        static readonly Color CrackColor = new Color(0.35f, 0.95f, 1f);
        static readonly Color FogColor = new Color(0.3f, 0.4f, 0.54f);
        static readonly Color Background = new Color(0.14f, 0.2f, 0.33f);
        static readonly Color[] AuroraColors =
        {
            new Color(0.3f, 1f, 0.65f), new Color(0.35f, 0.85f, 1f), new Color(0.75f, 0.45f, 1f)
        };

        sealed class Thing
        {
            public Transform T;
            public Vector3 Pos;
            public float Phase;
        }

        Railscape rail;
        Thing[] floes, cracks, spires;
        Transform[] curtains;
        Vector3[] snowPos, snowVerts;
        float[] snowSize;
        Mesh snowMesh;
        float clock, sign = 1f, gust;

        public void Init(Railscape rail)
        {
            this.rail = rail;
            Mesh slab = MeshKit.Box(Vector3.one);

            floes = new Thing[FloeCount];
            for (int i = 0; i < FloeCount; i++)
            {
                Color c = Shade(i % 3 == 0 ? DeepIce : IceColor, 0.08f);
                var t = new Thing { T = MeshKit.Make("Floe", Floe(i % 5), Skins.Of(Surface.Ice, c, 9f, 0.12f), transform).transform };
                t.T.localScale = new Vector3(Random.Range(6f, 15f), Random.Range(0.4f, 1.1f), Random.Range(6f, 16f));
                floes[i] = t;
                PlaceFloe(t, Random.Range(NearMin, FarMax));
            }

            cracks = new Thing[CrackCount];
            for (int i = 0; i < CrackCount; i++)
            {
                var t = new Thing { T = MeshKit.Make("Crack", slab, Look.Glow(CrackColor, 1.6f), transform).transform, Phase = Random.value * 10f };
                t.T.localScale = new Vector3(Random.Range(0.12f, 0.3f), 0.08f, Random.Range(10f, 26f));
                cracks[i] = t;
                PlaceCrack(t, Random.Range(NearMin, FarMax));
            }

            spires = new Thing[SpireCount];
            for (int i = 0; i < SpireCount; i++)
            {
                // Spires are clusters of blades standing up out of the sea; every third is a broad cliff of old ice instead.
                bool wall = i % 3 == 0;
                GameObject go = wall
                    ? MeshKit.Make("Canyon Wall", Cliff(i % 4), Skins.Of(Surface.Ice, Shade(DeepIce, 0.1f), 14f, 0.08f, CrackColor * 0.5f), transform)
                    : MeshKit.Make("Spire", Shards(i % 5), Skins.Of(Surface.Ice, Shade(IceColor, 0.1f), 11f, 0.15f, CrackColor * 0.4f), transform);
                var t = new Thing { T = go.transform, Phase = wall ? 1f : 0f };
                spires[i] = t;
                PlaceSpire(t, Random.Range(NearMin, FarMax));
            }

            // Aurora: long folded curtains of light, far beyond everything else (Aurora.shader moves them).
            Shader lights = Resources.Load<Shader>("Shaders/Aurora");
            curtains = new Transform[lights != null && lights.isSupported ? CurtainCount : 0];
            for (int c = 0; c < curtains.Length; c++)
            {
                var m = new Material(lights) { name = "aurora-" + c };
                m.SetColor("_Foot", AuroraColors[c] * (0.95f - 0.2f * c));
                m.SetColor("_Crown", AuroraColors[(c + 2) % 3] * 0.5f);
                m.SetFloat("_Seed", c);
                curtains[c] = MeshKit.Make("Aurora", Curtain(), m, transform).transform;
            }

            snowPos = new Vector3[SnowCount];
            snowSize = new float[SnowCount];
            snowVerts = new Vector3[SnowCount * 4];
            var idx = new int[SnowCount * 6];
            for (int i = 0; i < SnowCount; i++)
            {
                int v = i * 4, q = i * 6;
                idx[q] = v; idx[q + 1] = v + 1; idx[q + 2] = v + 2;
                idx[q + 3] = v; idx[q + 4] = v + 2; idx[q + 5] = v + 3;
                SpawnSnow(i, Random.Range(NearMin, FarMax));
            }
            snowMesh = new Mesh { name = "snow" };
            snowMesh.MarkDynamic();
            snowMesh.vertices = snowVerts;
            snowMesh.triangles = idx;
            snowMesh.bounds = new Bounds(new Vector3(0, 0, 70), new Vector3(260, 200, 220));
            MeshKit.Make("Blizzard", snowMesh, Look.Glow(new Color(0.9f, 0.96f, 1f), 0.9f), transform);

            Show(false);
        }

        // ---------------------------------------------------------------- shapes

        /// <summary>A ring of points round the upright axis: each corner at its own angle and distance, never past the radius.</summary>
        static Vector3[] Round(System.Random rnd, int n, float y, float radius, float rough, float turn = 0f)
        {
            var ring = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = (i + turn) * Mathf.PI * 2f / n, d = radius * (1f - rough * (float)rnd.NextDouble());
                ring[i] = new Vector3(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d);
            }
            return ring;
        }

        static void Side(MeshKit k, Vector3[] low, Vector3[] high)
        {
            for (int i = 0; i < low.Length; i++)
            {
                int j = (i + 1) % low.Length;
                Vector3 mid = (low[i] + low[j]) * 0.5f, outward = new Vector3(mid.x, 0.01f, mid.z);
                k.Quad(low[i], low[j], high[j], high[i], outward);
            }
        }

        static void Lid(MeshKit k, Vector3[] ring, float rise)
        {
            Vector3 c = Vector3.zero;
            foreach (Vector3 p in ring) c += p / ring.Length;
            c.y += rise;
            for (int i = 0; i < ring.Length; i++) k.Tri(ring[i], ring[(i + 1) % ring.Length], c, Vector3.up);
        }

        /// <summary>A plate of broken sea ice, 1 across and 1 thick: a crooked outline, a chipped rim, a ridge pushed up across it.</summary>
        static Mesh Floe(int kind) => MeshKit.Keep("ice floe " + kind, () =>
        {
            var rnd = new System.Random(410 + kind);
            var k = new MeshKit();
            int n = 7 + kind % 3;
            Vector3[] rim = Round(rnd, n, 0.1f, 0.56f, 0.34f), foot = new Vector3[n], top = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                foot[i] = new Vector3(rim[i].x * 0.86f, -0.5f, rim[i].z * 0.86f);
                top[i] = new Vector3(rim[i].x * 0.9f, 0.42f + 0.16f * (float)rnd.NextDouble(), rim[i].z * 0.9f);
            }
            Side(k, foot, rim);
            Side(k, rim, top);
            Lid(k, top, 0.25f);
            return k.Build("ice floe");
        });

        /// <summary>A cliff of old ice, radius 1 and 1 tall: clefts down its faces, ledges where slabs have fallen, a broken top.</summary>
        static Mesh Cliff(int kind) => MeshKit.Keep("ice cliff " + kind, () =>
        {
            var rnd = new System.Random(4100 + kind);
            var k = new MeshKit();
            const int n = 14;
            float[] at = { 0f, 0.3f, 0.34f, 0.63f, 0.66f, 0.9f }, wide = { 1f, 0.95f, 0.84f, 0.8f, 0.66f, 0.6f };
            var cleft = new float[n];
            for (int i = 0; i < n; i++) cleft[i] = i % 2 == 0 ? 1f : 0.76f + 0.18f * (float)rnd.NextDouble();
            Vector3[] last = null;
            for (int s = 0; s < at.Length; s++)
            {
                Vector3[] ring = Round(rnd, n, at[s], wide[s], 0.07f);
                for (int i = 0; i < n; i++)
                {
                    ring[i].x *= cleft[i]; ring[i].z *= cleft[i];
                    if (s > 0) ring[i].y += (s == at.Length - 1 ? 0.1f : 0.018f) * (float)rnd.NextDouble();
                }
                if (last != null) Side(k, last, ring);
                last = ring;
            }
            Lid(k, last, 0.03f);
            return k.Build("ice cliff");
        });

        /// <summary>A cluster of blades within radius 1, the tallest 1 high, all leaning a little away from the middle.</summary>
        static Mesh Shards(int kind) => MeshKit.Keep("ice shards " + kind, () =>
        {
            var rnd = new System.Random(41000 + kind);
            var k = new MeshKit();
            int count = 4 + kind % 3;
            for (int b = 0; b < count; b++)
            {
                float a = b * 2.4f + kind, off = b == 0 ? 0.1f : 0.5f + 0.12f * (float)rnd.NextDouble();
                float tall = b == 0 ? 1f : 0.55f - 0.08f * b + 0.14f * (float)rnd.NextDouble(), wide = b == 0 ? 0.5f : 0.34f;
                var foot = new Vector3(Mathf.Cos(a) * off, 0f, Mathf.Sin(a) * off);
                Vector3 lean = foot * (b == 0 ? 0.4f : 0.6f);
                Vector3[] low = Round(rnd, 5, 0f, wide, 0.25f, b * 0.3f), high = new Vector3[5];
                Vector3 tip = foot + lean + Vector3.up * tall;
                for (int i = 0; i < 5; i++)
                {
                    // Straight-sided for most of the way, then cut to a slanting point, as a crystal breaks.
                    high[i] = foot + lean * 0.7f + new Vector3(low[i].x * 0.6f, tall * (0.62f + 0.16f * (float)rnd.NextDouble()), low[i].z * 0.6f);
                    low[i] += foot;
                }
                for (int i = 0; i < 5; i++)
                {
                    int j = (i + 1) % 5;
                    Vector3 mid = (low[i] + low[j]) * 0.5f - foot;
                    k.Quad(low[i], low[j], high[j], high[i], new Vector3(mid.x, 0f, mid.z));
                    k.Tri(high[i], high[j], tip, new Vector3(mid.x, 0.02f, mid.z));
                }
            }
            return k.Build("ice shards");
        });

        /// <summary>A flat sheet the aurora's shader folds: 420 long and 120 tall, its foot at 0.</summary>
        static Mesh Curtain() => MeshKit.Keep("aurora curtain", () =>
        {
            const int n = 160;
            var v = new Vector3[(n + 1) * 2];
            var uv = new Vector2[v.Length];
            var idx = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                v[i * 2] = new Vector3((u - 0.5f) * 420f, 0f, 0f);
                v[i * 2 + 1] = new Vector3((u - 0.5f) * 420f, 120f, 0f);
                uv[i * 2] = new Vector2(u, 0f);
                uv[i * 2 + 1] = new Vector2(u, 1f);
                if (i == n) break;
                int q = i * 6, a = i * 2;
                idx[q] = a; idx[q + 1] = a + 1; idx[q + 2] = a + 2;
                idx[q + 3] = a + 2; idx[q + 4] = a + 1; idx[q + 5] = a + 3;
            }
            return new Mesh { name = "aurora", vertices = v, uv = uv, triangles = idx, bounds = new Bounds(new Vector3(0f, 60f, 0f), new Vector3(520f, 200f, 120f)) };
        });

        static Color Shade(Color c, float spread)
        {
            float k = 1f + Random.Range(-spread, spread);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k));
        }

        // ---------------------------------------------------------------- placing

        float EntryZ() => sign >= 0f ? Random.Range(FarMin, FarMax) : Random.Range(NearMin, NearMax);

        static float Side(float min, float max) => (Random.value < 0.5f ? -1f : 1f) * Random.Range(min, max);

        void PlaceFloe(Thing t, float z)
        {
            t.Pos = new Vector3(Random.Range(-70f, 70f), SeaY - Random.Range(0f, 0.6f), z);
            t.T.localRotation = Quaternion.Euler(Random.Range(-2f, 2f), Random.Range(0f, 360f), Random.Range(-2f, 2f));
        }

        void PlaceCrack(Thing t, float z)
        {
            t.Pos = new Vector3(Random.Range(-60f, 60f), SeaY + 0.35f, z);
            t.T.localRotation = Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f);
        }

        void PlaceSpire(Thing t, float z)
        {
            bool wall = t.Phase > 0.5f;
            float h = wall ? Random.Range(14f, 30f) : Random.Range(16f, 48f);
            float w = wall ? Random.Range(5f, 9f) : Random.Range(2.2f, 5f);
            // Spires stand well off to the sides so they frame the canyon without covering the ring.
            float x = wall ? Side(24f, 38f) : Side(ClearRadius + 2f, 70f);
            float d = w * Random.Range(1.6f, 2.6f);
            // RSG-T75: a free 0..360 spin swung a wall's long side across the ring; held near along-flight, and pushed
            // out so its inner edge stays 13 clear of the centre line.
            float spin = Random.Range(-15f, 15f);
            if (wall)
            {
                float rad = spin * Mathf.Deg2Rad;
                float reach = w * Mathf.Cos(rad) + d * Mathf.Abs(Mathf.Sin(rad));
                x = Mathf.Sign(x) * Mathf.Max(Mathf.Abs(x), 13f + reach);
            }
            t.Pos = new Vector3(x, SeaY, z);
            t.T.localScale = wall ? new Vector3(w, h, d) : new Vector3(w, h, w);
            t.T.localRotation = wall ? Quaternion.Euler(0f, spin, 0f) : Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));
        }

        void SpawnSnow(int i, float z)
        {
            snowPos[i] = new Vector3(Random.Range(-45f, 45f), Random.Range(-14f, 32f), z);
            snowSize[i] = Random.Range(0.05f, 0.14f);
        }

        // ---------------------------------------------------------------- running

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) clock = 0f;
        }

        bool OutOfRange(float z) => z < BackLimit || z > FrontLimit;

        Vector3 Drawn(Vector3 p) => p + rail.Bend(Mathf.Min(p.z, 200f));

        public void Tick(float dt, float railSpeed)
        {
            clock += dt;
            if (railSpeed != 0f) sign = Mathf.Sign(railSpeed);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 170f;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = Background;

            float move = railSpeed * dt;
            for (int i = 0; i < floes.Length; i++)
            {
                Thing t = floes[i];
                t.Pos.z -= move;
                if (OutOfRange(t.Pos.z)) PlaceFloe(t, EntryZ());
                // A gentle swell rocks the floes.
                Vector3 p = t.Pos;
                p.y += Mathf.Sin(clock * 0.9f + i) * 0.15f;
                t.T.localPosition = Drawn(p);
            }
            for (int i = 0; i < cracks.Length; i++)
            {
                Thing t = cracks[i];
                t.Pos.z -= move;
                if (OutOfRange(t.Pos.z)) PlaceCrack(t, EntryZ());
                t.T.localPosition = Drawn(t.Pos);
            }
            for (int i = 0; i < spires.Length; i++)
            {
                Thing t = spires[i];
                t.Pos.z -= move;
                if (OutOfRange(t.Pos.z)) PlaceSpire(t, EntryZ());
                t.T.localPosition = Drawn(t.Pos);
            }

            // The aurora hangs far off in the sky and never comes closer.
            for (int c = 0; c < curtains.Length; c++)
            {
                curtains[c].localPosition = Drawn(new Vector3(-70f + c * 75f, 38f + c * 24f, 300f + c * 18f));
                curtains[c].localRotation = Quaternion.Euler(0f, 0f, -7f + c * 8f);
            }

            // A gusting wind drives the blizzard sideways as well as past.
            gust = Mathf.Lerp(gust, (Mathf.PerlinNoise(clock * 0.25f, 4.2f) - 0.35f) * 30f, 1f - Mathf.Exp(-dt * 1.5f));
            for (int i = 0; i < SnowCount; i++)
            {
                Vector3 p = snowPos[i];
                p.z -= railSpeed * 1.2f * dt;
                p.x += gust * dt;
                p.y -= 2.5f * dt;
                if (OutOfRange(p.z)) { SpawnSnow(i, EntryZ()); p = snowPos[i]; }
                else if (p.y < SeaY) p.y = 32f;     // settled on the ice: blow in again from above
                if (p.x > 45f) p.x -= 90f; else if (p.x < -45f) p.x += 90f;
                snowPos[i] = p;
                Vector3 at = Drawn(p);
                float s = snowSize[i];
                // A short streak along the way it's blowing.
                Vector3 tail = new Vector3(-gust * 0.02f, 0.05f, Mathf.Clamp(Mathf.Abs(railSpeed) * 0.03f, 0.2f, 1.8f) * sign);
                Vector3 side = new Vector3(s, 0f, 0f), up = new Vector3(0f, s, 0f);
                int v = i * 4;
                snowVerts[v] = at - side - up; snowVerts[v + 1] = at + side - up;
                snowVerts[v + 2] = snowVerts[v + 3] = at + up + tail;   // to a point (RSG-T99)
            }
            snowMesh.vertices = snowVerts;
        }
    }
}
