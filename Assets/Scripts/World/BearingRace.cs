using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Between the two races of a bearing as wide as a sea (RSG-T230, stage 75). Below is the inner race, a trough of dark
    /// mirror steel scored by its own work; overhead the outer one slides the other way like a steel sky. Between them roll
    /// spheres as large as moons, rank after rank, seamed, pitted and banded with wear so you can see them turn, and they go your
    /// way but slower, so they come past like planets with the broken bronze of their cage between them. Ahead is the Next
    /// Sphere, black and as wide as the sky, one orange spark sliding over it.
    /// </summary>
    public sealed class BearingRace : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<BearingRace>(Scenery.BearingRace, new Biome
        {
            FogStart = 44f, FogEnd = 170f, Natural = Kin.Plate, Beams = Kin.Plate, Room = 14f,
            Round = new Surrounds.Place { Banks = 14, Thick = 0.14f, Size = 30f, Tint = 0.08f, Pale = 0.12f, From = 205f, To = 335f }
        });

        const float Period = Span * 0.5f, Roll = 0.46f, SkySlides = 26f;       // how fast a rank comes past, beside the race it rolls on
        const int Rows = 40, Ranks = 5, FarTones = 7;

        sealed class Sphere { public Item It; public Transform Whole, Ball; public Vector3 Home; public Quaternion Rest; public float R, Angle, Seed; }
        sealed class Streak { public Item It; public MeshRenderer R; public float X; }

        readonly List<Sphere> spheres = new List<Sphere>();
        readonly List<Streak> streaks = new List<Streak>();
        Material mirror, steel, dark, track, bronze, broken, line, oil, spark, ray;
        readonly Material[] ball = new Material[3];     // what shows: polished, worn, sunk
        bool polished;
        Transform end, next, sparkAt;
        MeshRenderer sparkGlow, sparkLong, skyline;
        Color cool, warm;

        /// <summary>How high the race is, this far to the side.</summary>
        static float Race(float x) => -19f + 0.006f * x * x;
        static float Sky(float x) => 52f - 0.006f * x * x;

        protected override void Raise()
        {
            mirror = Finish.On(Solid(t => Color.Lerp(t.Rock, t.Fog, 0.3f) * 0.26f, 0.08f, Surface.Plate, 34f), Finish.Kind.Steel, 0.7f);
            steel = Finish.On(Solid(t => Color.Lerp(t.Rock, t.Fog, 0.2f) * 0.34f, 0.1f, Surface.Plate, 26f), Finish.Kind.Steel, 0.6f);
            dark = Solid(t => Color.Lerp(t.Rock, t.Background, 0.65f) * 0.36f, 0.06f, Surface.Plate, 12f);
            track = Finish.On(Solid(t => t.Rock * 0.5f, 0.16f, Surface.Plate, 40f), Finish.Kind.Steel, 0.8f);
            bronze = Solid(t => Color.Lerp(t.Accent, new Color(0.62f, 0.36f, 0.14f), 0.7f) * 0.42f, 0.12f, Surface.Plate, 7f);
            broken = Solid(t => Color.Lerp(t.Accent, new Color(0.8f, 0.5f, 0.22f), 0.6f) * 0.55f, 0.2f, Surface.Rock, 5f);
            line = Shine(t => Color.Lerp(t.Rock, Color.white, 0.2f) * 0.62f);
            for (int i = 0; i < 3; i++) ball[i] = Finish.Polished();
            polished = ball[0] != null;
            oil = Finish.Polished();
            if (polished)
            {
                float[] wear = { 0.62f, 0.85f, 0.95f };
                for (int i = 0; i < 3; i++) { ball[i].SetFloat("_Wear", wear[i]); ball[i].SetFloat("_Tracks", 0.22f); ball[i].SetFloat("_Rim", 0.1f); ball[i].SetVector("_Scratch", new Vector4(95f, 4f, 4f, 0f)); }
                oil.SetFloat("_Wear", 0f);
                oil.SetFloat("_Rim", 0.3f);
                oil.SetFloat("_LampAt", 0.35f);
            }
            else { ball[0] = mirror; ball[1] = track; ball[2] = dark; oil = mirror; }
            ray = Look.Halo(Color.white, 1f);
            Races();
            for (int i = 0; i < Ranks; i++) Rank(i);
            for (int i = 0; i < 18; i++)
            {
                // Long highlights lying on the oil, always between you and the light ahead.
                float x = (Hash(i, 1) * 2f - 1f) * 34f;
                MeshRenderer r = Part(transform, "Oil Light", Look.HaloCard, ray, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(1.6f + 2.4f * Hash(i, 2), 26f + 22f * Hash(i, 3), 1f)).GetComponent<MeshRenderer>();
                streaks.Add(new Streak { It = Stream(r.transform, new Vector3(x, Race(x) + 0.35f, Back + (i + 0.5f) * Span / 18f), default, 0.7f), R = r, X = x });
            }
            NextSphere();
        }

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            cool = Color.Lerp(t.Rock, new Color(0.62f, 0.76f, 1f), 0.5f);
            warm = Color.Lerp(t.Accent, new Color(1f, 0.55f, 0.2f), 0.4f);
            if (!polished) return;
            // One steel, ground solid and dark, its rim no brighter than its face; and the oil, black but for the lamps in it.
            Color bare = Color.Lerp(t.Rock, new Color(0.78f, 0.82f, 0.88f), 0.6f);
            foreach (Material m in new[] { ball[0], ball[1], ball[2], oil })
            {
                m.SetColor(BaseColor, bare * (m == ball[2] ? 0.3f : m == oil ? 0.3f : m == ball[1] ? 0.72f : 0.56f));
                m.SetColor("_High", Color.Lerp(t.Background, Color.Lerp(t.Fog, t.Rock, 0.35f), 0.75f));
                m.SetColor("_Low", Color.Lerp(t.Background, t.Rock, 0.2f) * 0.8f);
                m.SetColor("_Line", cool * 0.55f);
                m.SetColor("_Lamp", Color.Lerp(cool, Color.white, 0.4f) * 1.15f);
                m.SetColor("_Ahead", warm * (m == oil ? 0.03f : 0.1f));
            }
        }
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        static void Put(Transform on, string name, Sculpt s, Material m) => MeshKit.Child(on, name, s.Done("bearing " + name), m, Vector3.zero, Vector3.zero);

        // ---------------------------------------------------------------- the races

        void Races()
        {
            const int cuts = 34;
            float X(int i) { float u = i / (float)cuts * 2f - 1f; return Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 1.25f) * 84f; }
            // Worn bright where the spheres run, and at the shoulders a step up to the guide rib.
            bool Worn(float x) { x = Mathf.Abs(x); return x > 36f && x < 47f || x < 5f; }
            Smooth(Loft("Inner Race", Period, Rows / 2, r =>
            {
                var p = new Vector2[cuts + 1];
                for (int i = 0; i <= cuts; i++) { float x = X(i); p[i] = new Vector2(x, Race(x) - (Worn(x) ? 0.25f : 0f) + (Mathf.Abs(x) > 70f ? 9f : 0f)); }
                return p;
            }, new[] { mirror, steel, track, dark }, (r, e) => { float x = (X(e) + X(e + 1)) * 0.5f; return Mathf.Abs(x) > 66f ? 3 : Worn(x) ? 2 : e % 5 == 2 ? 1 : 0; }, 1f));
            Smooth(Loft("Outer Race", Period, Rows / 2, r =>
            {
                var p = new Vector2[cuts + 1];
                for (int i = 0; i <= cuts; i++) { float x = X(i); p[i] = new Vector2(x, Sky(x) - (Mathf.Abs(x) > 70f ? 7f : 0f)); }
                return p;
            }, new[] { mirror, dark, track }, (r, e) => { float x = Mathf.Abs(X(e) + X(e + 1)) * 0.5f; return x > 8f && x < 14f ? 2 : r % 10 == 0 ? 1 : e % 4 == 1 ? 1 : 0; }, -1f, SkySlides));

            // Scores along the race: hair lines, some of them running out; drain slots; and the joints where its sections meet.
            Transform d = Node("Race Marks", Vector3.zero);
            var score = new MeshKit();
            var film = new MeshKit();
            var slot = new Sculpt();
            void Strip(MeshKit k, float x, float wide, float z, float run) => Tongue(k, x, wide, x, wide, z, run);
            void Tongue(MeshKit k, float x0, float w0, float x1, float w1, float z, float run)
            {
                Vector3 P(float x, float at) => new Vector3(x, Race(x) + 0.12f, at);
                k.Quad(P(x0 - w0, z), P(x0 + w0, z), P(x1 + w1, z + run), P(x1 - w1, z + run), Vector3.up);
            }
            for (int i = 0; i < 30; i++)
            {
                float x = (Hash(i, 10) * 2f - 1f) * 46f, from = Hash(i, 11) * 40f, run = 18f + 50f * Hash(i, 12), wide = 0.05f + 0.07f * Hash(i, 13);
                for (int k = 0; k < 6; k++) Strip(score, x, wide * Mathf.Sin((k + 0.5f) / 6f * Mathf.PI), from + k * run / 6f, run / 6f);
            }
            for (int i = 0; i < 9; i++)
            {
                // Oil lying in long tongues.
                float x = (Hash(i, 14) * 2f - 1f) * 28f, from = Hash(i, 15) * 60f, run = 26f + 20f * Hash(i, 16);
                const int parts = 14;
                float Mid(float u) => x + 1.1f * Mathf.Sin(u * 5f + i) * u;
                float Wide(float u) => 1.7f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.7f) * (0.6f + Hash(i, 17)) * (1f + 0.3f * Mathf.Sin(u * 11f + i * 2f));
                for (int k = 0; k < parts; k++) Tongue(film, Mid(k / (float)parts), Wide(k / (float)parts), Mid((k + 1f) / parts), Wide((k + 1f) / parts), from + k * run / parts, run / parts);
            }
            for (int i = 0; i < 10; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * 27f, z = i * 11f + 3f;
                    slot.Box(new Vector3(x, Race(x) + 0.05f, z), new Vector3(1.5f, 0.3f, 6.6f), Quaternion.Euler(0f, 0f, s * 18f));
                    for (int e = -1; e <= 1; e += 2) slot.Box(new Vector3(x, Race(x) + 0.16f, z + e * 4.3f), new Vector3(1.3f, 0.3f, 1.1f), Quaternion.Euler(0f, 0f, s * 18f));
                }
            for (int i = 0; i < 2; i++)
                for (int k = -14; k < 14; k++)
                {
                    float x = k * 3f, y = Race(x + 1.5f), tilt = Mathf.Atan(0.012f * (x + 1.5f)) * Mathf.Rad2Deg;
                    slot.Box(new Vector3(x + 1.5f, y + 0.02f, i * 55f + 6f + 1.2f * (k % 2 == 0 ? 1f : -1f)), new Vector3(3.05f, 0.24f, 0.3f), Quaternion.Euler(0f, 0f, tilt));
                    slot.Box(new Vector3(x + (k % 2 == 0 ? 3f : 0f), Race(x) + 0.02f, i * 55f + 6f), new Vector3(0.3f, 0.24f, 2.6f), Quaternion.Euler(0f, 0f, tilt));
                }
            MeshKit.Child(d, "Scores", score.Build("race scores"), line, Vector3.zero, Vector3.zero);
            MeshKit.Child(d, "Oil", film.Build("race oil"), oil, Vector3.zero, Vector3.zero);
            Put(d, "Drain Slots", slot, dark);
            Strew(d, Period);

            // The sky's own seams, sliding with it: butt straps bolted across.
            Transform top = Node("Sky Seams", Vector3.zero);
            var strap = new Sculpt();
            var bolt = new Sculpt();
            for (int i = 0; i < 3; i++)
                for (int k = -9; k <= 9; k++)
                {
                    float x = k * 6f, tilt = -Mathf.Atan(0.012f * x) * Mathf.Rad2Deg, z = i * Period / 3f;
                    strap.Box(new Vector3(x, Sky(x) - 0.2f, z), new Vector3(6.1f, 0.6f, 3.4f), Quaternion.Euler(0f, 0f, tilt));
                    for (int e = -1; e <= 1; e += 2) bolt.Box(new Vector3(x, Sky(x) - 0.7f, z + e * 1.1f), new Vector3(1f, 0.6f, 1f), Quaternion.Euler(0f, 45f, tilt));
                }
            Put(top, "Straps", strap, dark);
            Put(top, "Bolts", bolt, track);
            Strew(top, Period, SkySlides);
        }

        /// <summary>Round off a surface: every corner shared by several faces is lit as one.</summary>
        static void Smooth(params Length[] pieces)
        {
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 40f);
            foreach (Length l in pieces)
            {
                Vector3[] v = l.Rest, n = l.Mesh.normals;
                for (int i = 0; i < v.Length; i++) { Vector3Int k = Key(v[i]); sum.TryGetValue(k, out Vector3 was); sum[k] = was + n[i]; }
            }
            foreach (Length l in pieces)
            {
                Vector3[] v = l.Rest, n = l.Mesh.normals;
                for (int i = 0; i < v.Length; i++) n[i] = sum[Key(v[i])].normalized;
                l.Mesh.normals = n;
            }
        }

        // ---------------------------------------------------------------- the spheres

        const int Girth = 56, Down = 36;
        static readonly Dictionary<int, Mesh[]> balls = new Dictionary<int, Mesh[]>();

        /// <summary>
        /// A ball of radius 1 that has rolled for ages, its poles on x: a seam round the middle where its halves were joined, a worn
        /// band either side, pits and one long scar. Three meshes: polished, worn, and sunk.
        /// </summary>
        static Mesh[] Ball(int kind)
        {
            if (balls.TryGetValue(kind, out Mesh[] made) && made[0] != null) return made;
            var pit = new Vector4[26];
            for (int i = 0; i < pit.Length; i++)
            {
                float y = Hash(i, kind + 20) * 2f - 1f, a = Hash(i, kind + 21) * Tunnel.TwoPi, w = Mathf.Sqrt(1f - y * y);
                pit[i] = new Vector4(w * Mathf.Cos(a), y, w * Mathf.Sin(a), i < 4 ? 0.13f + 0.07f * Hash(i, kind + 22) : 0.03f + 0.05f * Hash(i, kind + 23));
            }
            float Sunk(Vector3 n)
            {
                float deep = 0f;
                foreach (Vector4 p in pit) { float d = Vector3.Distance(n, p) / p.w; if (d < 1f) deep = Mathf.Max(deep, (1f - d * d) * p.w * 0.16f); }
                // The scar, a gouge wandering a third of the way round.
                float along = Mathf.Atan2(n.z, n.y), off = Mathf.Abs(n.x - 0.42f - 0.09f * Mathf.Sin(along * 3f + kind));
                if (off < 0.035f && along > -0.4f && along < 1.9f) deep = Mathf.Max(deep, 0.012f * (1f - off / 0.035f));
                if (Mathf.Abs(n.x) < 0.02f) deep = Mathf.Max(deep, 0.012f);
                return deep;
            }
            // Rows closer together at the seam, so that it is a line and not a band.
            float Lat(int i) { float u = i / (float)Down * 2f - 1f; return Mathf.Clamp(Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 1.35f), -1f, 1f) * Mathf.PI * 0.5f; }
            var at = new Vector3[Down + 1, Girth + 1];
            var facing = new Vector3[Down + 1, Girth + 1];
            Vector3 Dir(float lat, float a) => new Vector3(Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(a), Mathf.Cos(lat) * Mathf.Sin(a));
            for (int i = 0; i <= Down; i++)
                for (int k = 0; k <= Girth; k++)
                {
                    float lat = Lat(i), a = k % Girth * Tunnel.TwoPi / Girth;
                    Vector3 n = Dir(lat, a);
                    at[i, k] = n * (1f - Sunk(n));
                    // The dents bend the light: the normal leans by how the depth changes.
                    const float h = 0.02f;
                    Vector3 e = Vector3.Cross(Mathf.Abs(n.x) > 0.9f ? Vector3.up : Vector3.right, n).normalized, f = Vector3.Cross(n, e);
                    facing[i, k] = (n + e * ((Sunk((n + e * h).normalized) - Sunk((n - e * h).normalized)) / (2f * h)) + f * ((Sunk((n + f * h).normalized) - Sunk((n - f * h).normalized)) / (2f * h))).normalized;
                }
            var v = new List<Vector3>[3];
            var nn = new List<Vector3>[3];
            for (int m = 0; m < 3; m++) { v[m] = new List<Vector3>(); nn[m] = new List<Vector3>(); }
            for (int i = 0; i < Down; i++)
                for (int k = 0; k < Girth; k++)
                {
                    Vector3 mid = (at[i, k] + at[i + 1, k + 1]) * 0.5f;
                    float x = Mathf.Abs(mid.x);
                    int m = Sunk(mid.normalized) > 0.007f ? 2 : x > 0.1f && x < 0.3f ? 1 : 0;
                    void Three(int a, int b, int c, int d, int e, int f)
                    {
                        Vector3 p = at[a, b], q = at[c, d], r = at[e, f];
                        bool flip = Vector3.Dot(Vector3.Cross(q - p, r - p), p + q + r) < 0f;
                        v[m].Add(p); nn[m].Add(facing[a, b]);
                        v[m].Add(flip ? r : q); nn[m].Add(flip ? facing[e, f] : facing[c, d]);
                        v[m].Add(flip ? q : r); nn[m].Add(flip ? facing[c, d] : facing[e, f]);
                    }
                    if (i > 0) Three(i, k, i, k + 1, i + 1, k + 1);
                    if (i < Down - 1) Three(i, k, i + 1, k + 1, i + 1, k);
                }
            made = new Mesh[3];
            for (int m = 0; m < 3; m++)
            {
                var t = new int[v[m].Count];
                for (int i = 0; i < t.Length; i++) t[i] = i;
                made[m] = new Mesh { name = "bearing sphere" };
                made[m].SetVertices(v[m]); made[m].SetNormals(nn[m]); made[m].SetTriangles(t, 0); made[m].RecalculateBounds();
            }
            return balls[kind] = made;
        }

        void Add(Item it, Transform on, Vector3 at, float r, int seed)
        {
            Transform whole = Joint(on, at), ball = Joint(whole, Vector3.zero);
            Mesh[] m = Ball(seed % 3);
            for (int k = 0; k < 3; k++) MeshKit.Child(ball, "Sphere", m[k], this.ball[k], Vector3.zero, Vector3.zero, r);
            // What can be hit: the shell only mirrors, so there is a ball of plain steel just inside it.
            if (polished) MeshKit.Child(ball, "Sphere Body", MeshKit.Ico(1f, 3), dark, Vector3.zero, Vector3.zero, r * 0.955f);
            // Caps where it was held to be ground, one at each pole.
            for (int s = -1; s <= 1; s += 2)
                Part(ball, "Pole Cap", new Sculpt().Lathe(new[] { new Vector2(0f, 0.012f), new Vector2(0.09f, 0.012f), new Vector2(0.1f, 0f), new Vector2(0.13f, 0f), new Vector2(0.14f, -0.02f) }, 20, new Vector3(s * 0.995f, 0f, 0f), Quaternion.Euler(0f, 0f, -s * 90f)).Done("bearing cap"), dark, Vector3.zero, Vector3.zero, Vector3.one * r);
            var sphere = new Sphere { It = it, Whole = whole, Ball = ball, Home = at, R = r, Seed = 9f * Hash(seed, 30), Rest = Quaternion.Euler(0f, 24f * (Hash(seed, 31) - 0.5f), 30f * (Hash(seed, 32) - 0.5f)), Angle = 360f * Hash(seed, 33) };
            spheres.Add(sphere);
        }

        /// <summary>One rank: a sphere to each side on the inner race, one overhead against the outer, greater ones beyond, and the cage between.</summary>
        void Rank(int i)
        {
            Transform t = Node("Rank", Vector3.zero);
            Item it = Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / Ranks), default, Roll);
            for (int s = -1; s <= 1; s += 2)
            {
                // Resting on the race: up from where it touches, along the way the race faces there.
                float touch = s > 0 == (i % 2 == 0) ? 45f : 52f, r = touch < 50f ? 17f + 1.5f * Hash(i, 40) : 23f + Hash(i, 41), z = s * 6f;
                Vector3 up = new Vector3(-0.012f * touch, 1f, 0f).normalized, at = new Vector3(touch, Race(touch) - 0.2f, 0f) + up * r;
                Add(it, t, new Vector3(at.x * s, at.y, z), r, i * 4 + (s + 1) / 2);
            }
            {
                float x = (1f - i % 2 * 2f) * 9f, r = 16.5f + 1.2f * Hash(i, 42);
                Vector3 down = new Vector3(-0.012f * x, -1f, 0f).normalized;
                Add(it, t, new Vector3(x, Sky(x), 0f) + down * r + Vector3.forward * 20f, r, i * 4 + 2);
            }
            Cage(t, i);
        }

        /// <summary>The cage that kept them apart: a bronze rail low across the race and pockets curving up at the sides, cracked through and in places gone.</summary>
        void Cage(Transform t, int i)
        {
            var rail = new MeshKit();
            var rough = new Sculpt();
            var pin = new Sculpt();
            const int n = 34;
            int gone = 4 + (int)(26f * Hash(i, 50));
            Vector3 At(float u) { float x = (u * 2f - 1f) * 66f, a = Mathf.Abs(x); return new Vector3(x, Race(x) + 1.7f + 13f * Ease(26f, 66f, a), 22f + 5f * Mathf.Cos(x * 0.09f)); }
            Vector2[] cut = { new Vector2(-0.8f, -1.2f), new Vector2(0.8f, -1.2f), new Vector2(1.1f, -0.6f), new Vector2(1.1f, 0.6f), new Vector2(0.8f, 1.2f), new Vector2(-0.8f, 1.2f), new Vector2(-1.1f, 0.6f), new Vector2(-1.1f, -0.6f) };
            for (int k = 0; k < n; k++)
            {
                if (Mathf.Abs(k - gone) < 2) continue;
                Vector3 a = At(k / (float)n), b = At((k + 1f) / n), along = (b - a).normalized, up = Vector3.ProjectOnPlane(Vector3.up, along).normalized, deep = Vector3.Cross(along, up);
                float tall = 0.8f + 0.9f * Ease(22f, 40f, Mathf.Abs(a.x));
                for (int e = 0; e < cut.Length; e++)
                {
                    Vector2 p = cut[e], q = cut[(e + 1) % cut.Length], m = (p + q) * 0.5f;
                    Vector3 pp = up * p.x * tall + deep * p.y * 1.5f, qq = up * q.x * tall + deep * q.y * 1.5f;
                    rail.Quad(a + pp, a + qq, b + qq, b + pp, up * m.x + deep * m.y);
                }
                if (k % 3 == 0) pin.Box(a + up * tall * 1.1f, new Vector3(1.1f, 0.5f, 1.1f), Quaternion.LookRotation(deep, up));
                if (k != gone - 2 && k != gone + 2) continue;
                // The torn ends, coarse and brighter where the metal parted.
                Vector3 tear = k < gone ? b : a, way = k < gone ? along : -along;
                for (int j = 0; j < 7; j++)
                {
                    Vector3 off = up * (Hash(i * 7 + j, 51) - 0.5f) * tall * 1.7f + deep * (Hash(i * 7 + j, 52) - 0.5f) * 3f;
                    rough.Tube(new[] { tear + off - way * 0.7f, tear + off * 0.9f + way * (0.4f + 1.5f * Hash(i * 7 + j, 53)) }, new[] { 0.55f * tall, 0.04f }, 5);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Horns of the pockets, curving up between one sphere and the next.
                var p = new Vector3[7];
                var r = new float[7];
                for (int k = 0; k < 7; k++) { float u = k / 6f; p[k] = At(s > 0 ? 0.93f : 0.07f) + new Vector3(s * (4f * Mathf.Sin(u * 2.4f)), 17f * u, -3f * u * u); r[k] = Mathf.Lerp(2.1f, 0.5f, u * u); }
                rough.Tube(p, r, 9, 0.6f);
            }
            // Flakes of it lying in the race.
            for (int k = 0; k < 7; k++)
            {
                float x = At((gone + 0.5f) / n).x * 0.7f + 9f * (Hash(i * 9 + k, 54) - 0.5f), size = 0.5f + 1.1f * Hash(i * 9 + k, 55);
                rough.Lump(new Vector3(x, Race(x) + 0.25f, 14f - 7f * Hash(i * 9 + k, 56)), new Vector3(size, size * 0.22f, size * 0.7f), Quaternion.Euler(8f, 360f * Hash(k, i + 57), 6f), 0.25f, 6, 4);
            }
            MeshKit.Child(t, "Cage", rail.Build("bearing cage"), bronze, Vector3.zero, Vector3.zero);
            Put(t, "Cage Pins", pin, dark);
            Put(t, "Torn Bronze", rough, broken);
        }

        // ---------------------------------------------------------------- the horizon

        const float Big = 66f, BigY = 40f;

        /// <summary>
        /// The sphere ahead of this rank, all of the sky there is. Its body holds still, for what it shows is only what is round it: a
        /// thin bright skyline, the race below, black above. The marks on it are what turn.
        /// </summary>
        void NextSphere()
        {
            end = Node("The Next Sphere", Vector3.zero);
            var tone = new Material[FarTones];
            for (int i = 0; i < FarTones; i++) { float u = i / (FarTones - 1f); tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.18f), Color.Lerp(t.Rock, new Color(0.75f, 0.86f, 1f), 0.35f), u * u)); }
            Material scar = Distant(t => t.Background * 0.45f), edge = Distant(t => Color.Lerp(t.Fog, t.Rock, 0.45f)), bronzeFar = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.42f)), bronzeDark = Distant(t => Color.Lerp(t.Background, t.Accent, 0.12f));
            spark = Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.6f, 0.25f), 0.4f) * 2.2f);

            Transform squash = Joint(end, new Vector3(0f, BigY, 14f));
            squash.localScale = new Vector3(1f, 1f, 0.2f);
            var k = new MeshKit[FarTones];
            for (int i = 0; i < FarTones; i++) k[i] = new MeshKit();
            const int rows = 84, cuts = 40;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cuts; c++)
                {
                    float a0 = r * Mathf.PI / rows, a1 = (r + 1f) * Mathf.PI / rows, b0 = Mathf.PI * (1f + c / (float)cuts), b1 = Mathf.PI * (1f + (c + 1f) / cuts);
                    Vector3 P(float a, float b) => new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    Vector3 n = P((a0 + a1) * 0.5f, (b0 + b1) * 0.5f);
                    // Polished steel: the skyline is one line bent over it, with the race's bright tracks converging under that.
                    float line = n.y + 0.42f + 0.22f * n.x * n.x, rim = 1f - Mathf.Abs(n.z);
                    float lit = 0.1f + 0.85f * Mathf.Exp(-line * line / 0.0011f) + 0.3f * Mathf.Exp(-(line + 0.09f) * (line + 0.09f) / 0.004f) + 0.32f * Mathf.Exp(-(line - 0.42f) * (line - 0.42f) / 0.03f) + 0.42f * Mathf.Pow(rim, 5f);
                    if (line < 0f) lit += 0.24f * Mathf.Pow(Mathf.Abs(Mathf.Cos(n.x / (0.16f - line) * 1.5f)), 22f);
                    k[Mathf.Clamp((int)(lit * FarTones), 0, FarTones - 1)].Quad(P(a0, b0) * Big, P(a0, b1) * Big, P(a1, b1) * Big, P(a1, b0) * Big, Vector3.back);
                }
            for (int i = 0; i < FarTones; i++) MeshKit.Child(squash, "Next Sphere", k[i].Build("next sphere"), tone[i], Vector3.zero, Vector3.zero);

            next = Joint(squash, Vector3.zero);
            var cut = new MeshKit();
            var lip = new MeshKit();
            Vector3 On(float lat, float a, float r) => new Vector3(Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(a), Mathf.Cos(lat) * Mathf.Sin(a)) * (Big * r);
            const int round = 96;
            foreach (float lat in new[] { -0.02f, 0.36f, -0.4f })
                // The seam, and the edges of the worn bands.
                for (int i = 0; i < round; i++)
                {
                    float a = i * Tunnel.TwoPi / round, b = (i + 1f) * Tunnel.TwoPi / round, wide = lat == -0.02f ? 0.012f : 0.004f;
                    (lat == -0.02f ? cut : lip).Quad(On(lat - wide, a, 1.004f), On(lat + wide, a, 1.004f), On(lat + wide, b, 1.004f), On(lat - wide, b, 1.004f), On(lat, a, 1f));
                    if (lat == -0.02f) lip.Quad(On(lat + wide, a, 1.004f), On(lat + wide + 0.006f, a, 1.004f), On(lat + wide + 0.006f, b, 1.004f), On(lat + wide, b, 1.004f), On(lat, a, 1f));
                }
            for (int i = 0; i < 40; i++)
            {
                // Pits, each with one bright lip; and short gouges all lying the way it rolls.
                float lat = (Hash(i, 60) - 0.5f) * 2f, a = Hash(i, 61) * Tunnel.TwoPi, size = 0.012f + (i < 7 ? 0.05f : 0.018f) * Hash(i, 62), stretch = i % 3 == 0 ? 5f : 1f;
                const int sides = 12;
                for (int e = 0; e < sides; e++)
                {
                    float p = e * Tunnel.TwoPi / sides, q = (e + 1f) * Tunnel.TwoPi / sides, slim = stretch > 1f ? 0.35f : 1f;
                    Vector3 E(float w, float g) => On(lat + Mathf.Cos(w) * size * slim * g, a + Mathf.Sin(w) * size * stretch * g / Mathf.Max(0.3f, Mathf.Cos(lat)), 1.004f);
                    cut.Tri(On(lat, a, 1.004f), E(p, 1f), E(q, 1f), On(lat, a, 1f));
                    if (e < sides / 2) lip.Quad(E(p, 1f), E(q, 1f), E(q, 1.18f), E(p, 1.18f), On(lat, a, 1f));
                }
            }
            MeshKit.Child(next, "Scars", cut.Build("next sphere scars"), scar, Vector3.zero, Vector3.zero);
            MeshKit.Child(next, "Scar Lips", lip.Build("next sphere lips"), edge, Vector3.zero, Vector3.zero);

            // The cage standing before it: two horns and a rail, black bronze with the light along their inner edges.
            var bars = new Sculpt();
            var shine = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                var p = new Vector3[10];
                var r = new float[10];
                var q = new Vector3[10];
                var thin = new float[10];
                for (int i = 0; i < 10; i++) { float a = Mathf.Lerp(-0.62f, 0.5f, i / 9f); p[i] = new Vector3(s * Mathf.Cos(a) * 84f, BigY + Mathf.Sin(a) * 84f, -4f); r[i] = Mathf.Lerp(7f, 1.6f, i / 9f); q[i] = p[i] + new Vector3(-s * Mathf.Cos(a), -Mathf.Sin(a), 0f) * r[i] * 0.86f + Vector3.back * 3.5f; thin[i] = 0.55f - 0.04f * i; }
                bars.Tube(p, r, 10, 0.5f);
                shine.Tube(q, thin, 5);
            }
            for (int i = 0; i < 24; i++)
            {
                if (i == 15 || i == 16) continue;
                float x0 = Mathf.Lerp(-74f, 74f, i / 24f), x1 = Mathf.Lerp(-74f, 74f, (i + 1f) / 24f);
                bars.Beam(new Vector3(x0, Race(x0) + 1f, -6f), new Vector3(x1, Race(x1) + 1f, -6f), 3.4f);
                shine.Beam(new Vector3(x0, Race(x0) + 2.8f, -7.6f), new Vector3(x1, Race(x1) + 2.8f, -7.6f), 0.4f);
            }
            Put(end, "Far Cage", bars, bronzeDark);
            Put(end, "Far Cage Edge", shine, bronzeFar);

            sparkAt = Joint(end, Vector3.zero);
            Part(sparkAt, "Spark", MeshKit.Ico(1f, 2), spark, Vector3.zero, Vector3.zero, new Vector3(1.5f, 1.1f, 0.3f));
            sparkGlow = Part(sparkAt, "Spark Light", Look.HaloCard, ray, Vector3.back * 2f, Vector3.zero, new Vector3(30f, 30f, 1f)).GetComponent<MeshRenderer>();
            sparkLong = Part(sparkAt, "Spark Streak", Look.HaloCard, ray, Vector3.back * 2.2f, Vector3.zero, new Vector3(100f, 3.4f, 1f)).GetComponent<MeshRenderer>();
            skyline = Part(end, "Skyline", Look.HaloCard, ray, new Vector3(0f, BigY - Big * 0.42f, -5f), Vector3.zero, new Vector3(170f, 20f, 1f)).GetComponent<MeshRenderer>();
        }

        // ---------------------------------------------------------------- motion

        static float Seen(float z) => Ease(114f, 72f, z) * Ease(-13f, 6f, z);

        protected override void Live(float dt, float speed)
        {
            foreach (Sphere s in spheres)
            {
                // They turn as they travel; a ball this size does not hurry.
                s.Angle = Mathf.Repeat(s.Angle + speed * (1f - Roll) / s.R * 0.6f * Mathf.Rad2Deg * dt, 360f);
                s.Ball.localRotation = Quaternion.AngleAxis(s.Home.y > 20f ? -s.Angle : s.Angle, Vector3.right) * s.Rest;
                float z = s.It.Pos.z + s.Home.z, close = Mathf.Exp(-z * z / 900f);
                s.Whole.localPosition = s.Home + Vector3.up * (0.05f * close * Mathf.Sin(Clock * 47f + s.Seed));     // the steel hums as it goes by
            }
            foreach (Streak s in streaks) Look.Fade(s.R, (Mathf.Abs(s.X) < 12f ? warm : cool) * (0.26f * Seen(s.It.Pos.z)), Color.black, 0.999f);

            Horizon(end, FarOff);
            next.localRotation = Quaternion.AngleAxis(Mathf.Repeat(Clock * 5f, 360f), Vector3.right) * Quaternion.Euler(0f, 9f, 5f);
            // The spark goes slowly across along the bent skyline, and round again behind.
            float u = Mathf.Repeat(Clock / 26f + 0.32f, 1f) * 2f - 1f, x = u * 0.94f, y = -0.3f - 0.22f * x * x, near = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x - y * y)), shown = Ease(1f, 0.82f, Mathf.Abs(u));
            sparkAt.localPosition = new Vector3(x * Big, BigY + y * Big, 14f - near * Big * 0.2f - 1.5f);
            sparkAt.localScale = new Vector3(Mathf.Max(0.05f, near * shown), Mathf.Max(0.05f, shown), 1f);
            Look.Fade(sparkGlow, warm * (0.8f * shown), Color.black, 0.999f);
            Look.Fade(sparkLong, warm * (0.6f * shown), Color.black, 0.999f);
            Look.Fade(skyline, cool * 0.2f, Color.black, 0.999f);
        }
    }
}
