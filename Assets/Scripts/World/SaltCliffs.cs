using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Halite in a vacuum (RSG-T226, stage 51). Cubes of clear salt as big as houses stand grown into one another up either
    /// side, white at the skin and rose or faint blue at the heart, hollowed in square steps as salt grows, every edge a line of
    /// light. Between them lies a dead flat pan of white polygons with thin pools of brine that hold the sky, and tall pillars
    /// stand on worn feet. The sky is black to the ground and far things sink into it; one hard sun shows through the cleft of
    /// the Split Pinnacle. Next to nothing moves: salt dust creeps low over the pan, an edge flashes as you pass, and now and
    /// then a pillar goes without a sound, its dust thrown out in clean curves.
    /// <para>Each kind of ground is built by a method of its own: Massif, Flats, Brine, Pillars, Broken.</para>
    /// </summary>
    public sealed class SaltCliffs : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<SaltCliffs>(Scenery.SaltCliffs, new Biome
        {
            Stars = true, FogStart = Clearly, FogEnd = Lost, Natural = Kin.Stone, Beams = Kin.Stone, Room = 12f,
            Round = new Surrounds.Place { Ground = Surface.Sand, Y = Pan - 0.7f, Rough = 0f, Rise = 0f, Tile = 24f, Tone = 0.4f, Banks = 0 }
        });

        const int Sections = 11, Kinds = 5, Standing = 16, Doomed = 4, Dust = 90, Veils = 22, Flashes = 34;
        const float Long = Span / Sections, Pan = -22f, Near = 14.3f, Clearly = 52f, Lost = 195f, FallAt = 118f, Weight = 3.4f;

        // What a crystal is painted with: its clear skin, a blue heart or a rose one, its edges, and salt grown too fast to be clear.
        const int Clean = 0, Blue = 1, Rose = 2, Edge = 3, Milk = 4, Paints = 5;
        Material[] salt;
        Material pan, ridge, shade, grain, brine, starlight;
        readonly List<Item> creeping = new List<Item>(), flashes = new List<Item>();
        readonly List<float> flashSize = new List<float>();
        MaterialPropertyBlock block;
        Color dust;
        static readonly int BaseId = Shader.PropertyToID("_BaseColor");

        sealed class Fall { public Item Pillar, Shadow, Dust; public float Side, Tall, Angle, Speed, Since; }
        readonly List<Fall> doomed = new List<Fall>();

        /// <summary>What distance fades to here: the black of the sky with a little blue, not mist.</summary>
        static Color Deep(Theme t) => Color.Lerp(t.Background, t.Fog, 0.3f);

        /// <summary>A colour for the landmark; the base class makes up for the stage's own fog, and this for the darker one used here.</summary>
        Material Far(Func<Theme, Color> mix) => Distant(t => mix(t) + (t.Fog - Deep(t)) * Mathf.InverseLerp(Clearly, Lost, FarOff - Tunnel.CameraZ));

        protected override void Raise()
        {
            // Lit well up from within, so that it glows where the light doesn't reach, as clear salt does.
            var sky = new Color(0.5f, 0.68f, 1f);
            salt = new[]
            {
                Solid(t => t.Rock * 0.42f, 0.26f, Surface.Ice, 46f),
                Solid(t => Color.Lerp(t.Rock, sky, 0.5f) * 0.32f, 0.42f, Surface.Ice, 34f),
                Solid(t => Color.Lerp(t.Rock, t.Accent, 0.62f) * 0.34f, 0.42f, Surface.Ice, 34f),
                Solid(t => Color.Lerp(t.Rock, Color.white, 0.5f) * 0.74f, 0.55f),
                Solid(t => t.Rock * 0.36f, 0.24f, Surface.Sand, 26f),
            };
            pan = Solid(t => t.Rock * 0.4f, 0.2f, Surface.Sand, 24f);
            ridge = Solid(t => Color.Lerp(t.Rock, Color.white, 0.35f) * 0.68f, 0.34f);
            shade = Shine(t => Color.Lerp(Deep(t), sky * 0.2f, 0.35f) * 0.8f);
            brine = Shine(t => Color.Lerp(Deep(t), sky, 0.16f));
            starlight = Shine(t => Color.Lerp(t.Rock, Color.white, 0.7f) * 1.1f);
            grain = Shine(t => t.Rock * 0.75f);

            Massifs();
            Flats();
            Brine();
            Pillars();
            Broken();
            Creeping();
            Pinnacle();
        }

        Transform Dressed(string name, Mesh[] m)
        {
            Transform t = Node(name, Vector3.zero);
            for (int i = 0; i < m.Length; i++) if (m[i].vertexCount > 0) Part(t, name, m[i], salt[i], Vector3.zero, Vector3.zero, Vector3.one);
            return t;
        }

        // ---------------------------------------------------------------- crystals

        sealed class Growth
        {
            public readonly Sculpt[] Of = { new Sculpt(), new Sculpt(), new Sculpt(), new Sculpt(), new Sculpt() };
            public Mesh[] Done(string name) { var m = new Mesh[Paints]; for (int i = 0; i < Paints; i++) m[i] = Of[i].Done(name); return m; }
        }

        static readonly Vector3[] Ways = { Vector3.left, Vector3.back, Vector3.up, Vector3.right, Vector3.forward, Vector3.down };

        /// <summary>
        /// One crystal: a block whose edges catch the light, its faces clear round the rim and coloured at the heart. hopper picks
        /// faces, by bit in the order of Ways, that grew faster at their edges than in the middle and so go in by square steps, the
        /// way salt does. A plain one is for small crystals and far ones.
        /// </summary>
        static void Crystal(Growth g, Vector3 c, Vector3 size, Quaternion q, int hopper, int heart, bool plain = false)
        {
            Vector3 h = size * 0.5f;
            float least = Mathf.Min(h.x, Mathf.Min(h.y, h.z)), worn = least * (plain ? 0.1f : 0.055f);
            bool small = least < 0.65f;
            if (small) worn = 0f;
            Vector3 P(float x, float y, float z) => c + q * new Vector3(x, y, z);
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = Ways[f], a = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, b = Vector3.Cross(n, a);
                float hn = Mathf.Abs(Vector3.Dot(n, h)), ha = Mathf.Abs(Vector3.Dot(a, h)) - worn, hb = Mathf.Abs(Vector3.Dot(b, h)) - worn;
                Vector3 At(float u, float v, float deep) => c + q * (n * (hn - deep) + a * (u * ha) + b * (v * hb));
                Vector3 outward = q * n;
                void Whole(int on, float w, float deep) => g.Of[on].Face(At(-w, -w, deep), At(w, -w, deep), At(w, w, deep), At(-w, w, deep), outward);
                if (plain) { Whole(heart, 1f, 0f); continue; }
                bool steps = (hopper >> f & 1) != 0;
                float wide = 1f, deepAt = 0f, drop = Mathf.Min(ha, hb) * 0.12f;
                for (int s = 0; s < (steps ? 4 : 1); s++)
                {
                    float next = wide - (s == 0 ? 0.16f : 0.17f);
                    for (int e = 0; e < 4; e++)
                    {
                        // The four sides of this step's tread, and the riser down to the next, which shines like any other edge.
                        Vector2 p = Corner(e), r = Corner(e + 1), mid = (p + r) * 0.5f;
                        g.Of[s < 2 ? Clean : heart].Face(At(p.x * wide, p.y * wide, deepAt), At(r.x * wide, r.y * wide, deepAt), At(r.x * next, r.y * next, deepAt), At(p.x * next, p.y * next, deepAt), outward);
                        if (steps) g.Of[e % 2 == 0 ? Edge : Clean].Face(At(p.x * next, p.y * next, deepAt), At(r.x * next, r.y * next, deepAt), At(r.x * next, r.y * next, deepAt + drop), At(p.x * next, p.y * next, deepAt + drop), q * -(a * mid.x + b * mid.y));
                    }
                    wide = next;
                    if (steps) deepAt += drop;
                }
                Whole(heart, wide, deepAt);
            }
            if (small) return;
            // The edges, and the corners where three of them meet.
            Sculpt bright = g.Of[Edge];
            float ix = h.x - worn, iy = h.y - worn, iz = h.z - worn;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                    {
                        int zero = (x == 0 ? 1 : 0) + (y == 0 ? 1 : 0) + (z == 0 ? 1 : 0);
                        if (zero > 1) continue;
                        Vector3 o = q * new Vector3(x, y, z);
                        if (zero == 0) { Vector3 p = P(x * h.x, y * iy, z * iz), r = P(x * ix, y * h.y, z * iz), s = P(x * ix, y * iy, z * h.z); bright.Face(p, r, s, s, o); }
                        else if (x == 0) bright.Face(P(-ix, y * h.y, z * iz), P(ix, y * h.y, z * iz), P(ix, y * iy, z * h.z), P(-ix, y * iy, z * h.z), o);
                        else if (y == 0) bright.Face(P(x * h.x, -iy, z * iz), P(x * h.x, iy, z * iz), P(x * ix, iy, z * h.z), P(x * ix, -iy, z * h.z), o);
                        else bright.Face(P(x * h.x, y * iy, -iz), P(x * h.x, y * iy, iz), P(x * ix, y * h.y, iz), P(x * ix, y * h.y, -iz), o);
                    }
        }
        static Vector2 Corner(int e) => (e & 3) switch { 0 => new Vector2(-1f, -1f), 1 => new Vector2(1f, -1f), 2 => new Vector2(1f, 1f), _ => new Vector2(-1f, 1f) };

        /// <summary>How far a turned block reaches to either side of its middle.</summary>
        static float Reach(Vector3 size, Quaternion q) => (Mathf.Abs((q * Vector3.right).x) * size.x + Mathf.Abs((q * Vector3.up).x) * size.y + Mathf.Abs((q * Vector3.forward).x) * size.z) * 0.5f;

        static int Heart(float pick) => pick < 0.4f ? Clean : pick < 0.68f ? Blue : pick < 0.88f ? Rose : Milk;

        /// <summary>A great cube with lesser ones grown out of its corners and edges, most of them true to it and one or two not.</summary>
        static void Cluster(Growth g, Vector3 at, Vector3 size, Quaternion q, int lesser, int seed, float least)
        {
            int hopper = (Hash(seed, 1) < 0.5f ? 0b000001 : 0) | (Hash(seed, 2) < 0.5f ? 0b000010 : 0) | (Hash(seed, 3) < 0.4f ? 0b000100 : 0) | (Hash(seed, 4) < 0.4f ? 0b010000 : 0);
            Crystal(g, at, size, q, hopper, Heart(Hash(seed, 5)));
            for (int i = 0; i < lesser; i++)
            {
                float k = 0.24f + 0.34f * Hash(seed, i + 6);
                var way = new Vector3(Hash(seed + 1, i) < 0.75f ? -0.5f : 0.5f, Hash(seed + 2, i) - 0.42f, Hash(seed + 3, i) < 0.6f ? -0.5f : 0.5f);
                Vector3 c = at + q * Vector3.Scale(way, size) * 0.96f, s = Vector3.one * (Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * k);
                Quaternion turn = Hash(seed + 4, i) < 0.7f ? q : q * Quaternion.Euler(35f, 45f * Hash(seed, i + 20), 20f);
                c.x = Mathf.Max(c.x, least + Reach(s, turn));
                Crystal(g, c, s, turn, 0b000001, Heart(Hash(seed + 5, i)), s.x < 4.2f);
            }
        }

        /// <summary>A crust of small crystals on a ledge or round a foot.</summary>
        static void Druse(Growth g, Vector3 at, float size, int n, int seed, float least = -999f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Hash(i, seed) * Tunnel.TwoPi, w = size * (0.35f + 0.65f * Hash(i, seed + 3));
                Vector3 c = at + new Vector3(Mathf.Cos(a), 0.2f, Mathf.Sin(a)) * (size * 0.9f * Hash(i, seed + 5));
                Quaternion q = Quaternion.Euler(Hash(i, seed + 9) * 60f - 30f, Hash(i, seed + 11) * 90f, Hash(i, seed + 13) * 60f - 30f);
                c.x = Mathf.Max(c.x, least + Reach(Vector3.one * w, q));
                Crystal(g, c, Vector3.one * w, q, 0, Heart(Hash(i, seed + 7)), true);
            }
        }

        // ---------------------------------------------------------------- the great crystals either side

        void Massifs()
        {
            var made = new Mesh[Kinds][];
            for (int i = 0; i < Kinds; i++) made[i] = Massif(i);
            // Never the same on both sides at once: where one wall stands, the other lets the plain in.
            int[] right = { 0, 1, 2, 4, 0, 3, 1, 4, 2, 0, 3 }, left = { 4, 2, 0, 1, 3, 0, 4, 2, 1, 3, 0 };
            for (int i = 0; i < Sections; i++)
                for (int s = 0; s < 2; s++)
                {
                    Transform t = Dressed("Salt Crystals", made[(s == 0 ? right : left)[i]]);
                    t.localRotation = Quaternion.Euler(0f, s * 180f, 0f);
                    Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Long)));
                }
        }

        // For each kind, from the pan up: how far back from the narrowest place each tier of cubes stands.
        static readonly float[][] Set =
        {
            new[] { 1.5f, 0f, 5f, 11f, 18f },       // great steps
            new[] { 2f, 0.6f, 0f, 2f, 6f },         // sheer, of cubes standing on their corners
            new[] { 0.5f, 5f, 14f },                // worn down to a bench
            new[] { 0f, 1f, 8f, 9f, 17f },          // two high walls with a broad ledge between
            new float[0],                           // seedlings on the open pan
        };

        /// <summary>A stretch of the right-hand wall.</summary>
        static Mesh[] Massif(int kind)
        {
            var g = new Growth();
            const float half = Long * 0.5f;
            float[] set = Set[kind];
            for (int c = 0; c < set.Length; c++)
            {
                float y = Pan - 2f + c * 7.6f;
                // Cloudy salt fills in behind, wherever a gap between cubes would show the sky.
                g.Of[Milk].Box(new Vector3(Near + set[c] + 14.5f, y + 2.6f, 0f), new Vector3(14f, 9.5f, Long + 0.6f));
                // The cubes of a tier overlap, stand at all heights and never line up into courses.
                for (int i = 0; i < 4; i++)
                {
                    int seed = kind * 101 + c * 17 + i;
                    float w = Mathf.Lerp(9.5f, 6.5f, c / 5f) * (0.72f + 0.62f * Hash(seed, 31));
                    var size = new Vector3(w * 1.15f, w * (0.8f + 0.55f * Hash(seed, 32)), w);
                    Quaternion q = kind == 1 || Hash(seed, 33) < 0.24f
                        ? Quaternion.Euler(24f + 22f * Hash(seed, 34), 45f * Hash(seed, 35), 30f * Hash(seed, 36) - 15f)
                        : Quaternion.Euler(12f * Hash(seed, 34) - 6f, 26f * Hash(seed, 35) - 13f, 14f * Hash(seed, 36) - 7f);
                    float z = -half + (i + 0.5f) * Long / 4f + 3f * (Hash(seed, 37) - 0.5f);
                    var at = new Vector3(Near + set[c] + 2.8f * Hash(seed, 38) + Reach(size, q), y + w * 0.5f + 3.6f * (Hash(seed, 39) - 0.4f), z);
                    Cluster(g, at, size, q, 1 + (int)(2.6f * Hash(seed, 40)), seed, Near);
                    if (Hash(seed, 41) < 0.55f) Druse(g, new Vector3(at.x - w * 0.15f, at.y + size.y * 0.5f, z), 1.6f, 4, seed + 50, Near);
                }
            }
            for (int i = 0; i < 7; i++) Druse(g, new Vector3(Near + 0.8f + 4f * Hash(i, kind + 70), Pan + 0.3f, -half + (i + 0.5f) * Long / 7f), 1.2f + 1.4f * Hash(i, kind + 71), 4, kind * 11 + i, Near - 0.3f);
            if (set.Length == 0)
                for (int i = 0; i < 6; i++)
                {
                    float w = 2f + 3.4f * Hash(i, 75);
                    Quaternion q = Quaternion.Euler(50f * Hash(i, 76) - 10f, 90f * Hash(i, 77), 40f * Hash(i, 78) - 20f);
                    Cluster(g, new Vector3(Near + Reach(Vector3.one * w, q) + 15f * Hash(i, 79), Pan + w * 0.28f, -half + (i + 0.5f) * Long / 6f), Vector3.one * w, q, 3, 900 + i, Near);
                }
            // Behind, the largest of all, leaning every way against the sky.
            if (set.Length > 3)
                for (int i = 0; i < 2; i++)
                {
                    float w = 21f + 8f * Hash(i, kind + 80);
                    Cluster(g, new Vector3(Near + 36f + 9f * Hash(i, kind + 81), Pan + w * (0.75f + 0.4f * Hash(i, kind + 82)), (i - 0.5f) * 10f), new Vector3(w, w * 1.25f, w), Quaternion.Euler(30f * Hash(i, kind + 83) - 6f, 45f * Hash(i, kind + 84), 26f * Hash(i, kind + 85) - 13f), 2, kind * 7 + i + 700, Near);
                }
            return g.Done("salt-crystals");
        }

        // ---------------------------------------------------------------- the flats

        /// <summary>The pan: white salt dried into great polygons, a bright ridge pushed up where each meets the next.</summary>
        void Flats()
        {
            const int kinds = 3;
            var flat = new Mesh[kinds];
            var edge = new Mesh[kinds];
            for (int i = 0; i < kinds; i++) Polygons(i, out flat[i], out edge[i]);
            for (int i = 0; i < Sections; i++)
            {
                Transform t = Node("Salt Pan", Vector3.zero);
                Part(t, "Salt Pan", flat[i % kinds], pan, Vector3.zero, Vector3.zero, Vector3.one);
                Part(t, "Ridges", edge[i % kinds], ridge, Vector3.zero, Vector3.zero, Vector3.one);
                Stream(t, new Vector3(0f, Pan, Back + (i + 0.5f) * Long));
            }
        }

        static void Polygons(int kind, out Mesh flat, out Mesh edge)
        {
            const int rows = 2, across = 9;
            const float deep = Long / rows, wide = deep * 1.1f;
            MeshKit k = new MeshKit(), up = new MeshKit();
            // Corners of a honeycomb, each moved a little; the same ones again a section on, so the sections meet.
            Vector3 At(int q, int r, int c)
            {
                float a = (c + 0.5f) * Tunnel.TwoPi / 6f, x = (q + (r & 1) * 0.5f) * wide + Mathf.Cos(a) * wide * 0.57735f, z = (r + 0.5f + Mathf.Sin(a) * 2f / 3f) * deep;
                int ix = Mathf.RoundToInt(x * 2f / wide), iz = Mathf.RoundToInt(Mathf.Repeat(z / deep + 0.01f, rows) * 6f);
                bool ends = z < 0.3f * deep || z > Long - 0.3f * deep;
                int seed = ends ? 0 : 7 + kind * 17;
                return new Vector3(x + (Hash(ix, iz + seed) - 0.5f) * 3.6f, 0f, z - Long * 0.5f + (ends ? 0f : (Hash(iz, ix + seed) - 0.5f) * 2.8f));
            }
            for (int r = 0; r < rows; r++)
                for (int q = -across; q <= across; q++)
                {
                    Vector3 mid = Vector3.zero;
                    var p = new Vector3[6];
                    for (int c = 0; c < 6; c++) { p[c] = At(q, r, c); mid += p[c] / 6f; }
                    for (int c = 0; c < 6; c++)
                    {
                        // Two pieces to a side, so the ridge can wander off the straight.
                        Vector3 a = p[c], b = p[(c + 1) % 6], m = (a + b) * 0.5f;
                        foreach ((Vector3 e, Vector3 f) in new[] { (a, m), (m, b) })
                        {
                            Vector3 In(Vector3 v, float u, float y) => Vector3.Lerp(mid, v, u) + Vector3.up * y;
                            float j = e == a ? 0.9f : 0.86f, l = f == b ? 0.9f : 0.86f;
                            k.Tri(mid, In(e, j, 0.02f), In(f, l, 0.02f), Vector3.up);
                            up.Quad(In(e, j, 0.02f), In(f, l, 0.02f), In(f, 0.965f, 0.34f), In(e, 0.965f, 0.34f), Vector3.up);
                            up.Quad(In(e, 0.965f, 0.34f), In(f, 0.965f, 0.34f), In(f, 0.985f, -0.7f), In(e, 0.985f, -0.7f), m - mid + Vector3.up);
                        }
                    }
                }
            flat = k.Build("salt-pan");
            edge = up.Build("salt-ridges");
        }

        /// <summary>Brine: thin still pools with a curb of crystals, dark as the sky they hold, its stars in them and the sun's long track.</summary>
        void Brine()
        {
            for (int kind = 0; kind < 3; kind++)
            {
                MeshKit water = new MeshKit(), curb = new MeshKit(), light = new MeshKit();
                const int n = 26;
                Vector3 P(int i, float u, float y)
                {
                    float a = i % n * Tunnel.TwoPi / n, w = 6.5f + 1.5f * Mathf.Sin(a * 2f + kind) + 0.9f * Mathf.Sin(a * 5f + kind * 2f) + 0.4f * Mathf.Sin(a * 9f);
                    return new Vector3(Mathf.Cos(a) * w * 1.25f * u, y, Mathf.Sin(a) * w * u);
                }
                for (int i = 0; i < n; i++)
                {
                    water.Tri(Vector3.up * 0.4f, P(i, 1f, 0.4f), P(i + 1, 1f, 0.4f), Vector3.up);
                    float h0 = 0.62f + 0.2f * Hash(i, kind), h1 = 0.62f + 0.2f * Hash((i + 1) % n, kind);
                    curb.Quad(P(i, 0.97f, 0.38f), P(i + 1, 0.97f, 0.38f), P(i + 1, 1.06f, h1), P(i, 1.06f, h0), Vector3.up);
                    curb.Quad(P(i, 1.06f, h0), P(i + 1, 1.06f, h1), P(i + 1, 1.22f, 0f), P(i, 1.22f, 0f), Vector3.up);
                }
                for (int i = 0; i < 26; i++)
                {
                    float w = 0.025f + 0.05f * Hash(i, kind + 5);
                    Vector3 at = P((int)(Hash(i, kind + 3) * n), Mathf.Sqrt(Hash(i, kind + 4)) * 0.92f, 0.42f);
                    light.Quad(at + new Vector3(-w, 0f, 0f), at + new Vector3(0f, 0f, -w * 3f), at + new Vector3(w, 0f, 0f), at + new Vector3(0f, 0f, w * 3f), Vector3.up);
                }
                for (int i = 0; i < 13; i++)
                {
                    // The sun in it, broken by the faintest swell.
                    float z = -5f + i * 0.78f, w = (0.75f - 0.05f * Mathf.Abs(i - 6)) * (0.55f + 0.6f * Hash(i, kind + 8)), x = 0.4f * (Hash(i, kind + 9) - 0.5f);
                    light.Quad(new Vector3(x - w, 0.42f, z), new Vector3(x, 0.42f, z - 0.13f), new Vector3(x + w, 0.42f, z), new Vector3(x, 0.42f, z + 0.13f), Vector3.up);
                }
                Mesh pool = water.Build("brine"), rim = curb.Build("brine-curb"), stars = light.Build("brine-light");
                for (int i = 0; i < 3; i++)
                {
                    int j = i * 3 + kind;
                    Transform t = Node("Brine Pool", Vector3.zero);
                    Part(t, "Brine", pool, brine, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Curb", rim, ridge, Vector3.zero, Vector3.zero, Vector3.one);
                    Part(t, "Light", stars, starlight, Vector3.zero, Vector3.zero, Vector3.one);
                    Stream(t, new Vector3(j % 3 == 2 ? (j % 2 * 2 - 1) * 30f : 7f * Mathf.Sin(j * 2.2f), Pan, Back + (j + 0.5f) * Span / 9f));
                }
            }
        }

        // ---------------------------------------------------------------- pillars

        /// <summary>A free-standing pillar from its foot at the origin: great cubes piled as they weathered out, on a waist worn thin.</summary>
        static Mesh[] Pillar(int kind, out float tall)
        {
            var g = new Growth();
            float y = -0.4f, turn = 0f, x = 0f, z = 0f;
            Druse(g, new Vector3(0f, 0.3f, 0f), 2.2f, 9, kind * 5);
            // The waist: clear salt, cracked through, that the rest stands on.
            for (int i = 0; i < 3; i++) Crystal(g, new Vector3(0.7f * Mathf.Cos(i * 2.1f), 1.4f, 0.7f * Mathf.Sin(i * 2.1f)), new Vector3(1.7f, 4f, 1.7f), Quaternion.Euler(4f * i - 4f, i * 37f, 3f - 3f * i), 0, i == 1 ? Rose : Blue);
            y += 3f;
            int n = 5 + kind;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), wide = (3.1f + 2.2f * Mathf.Sin(Mathf.Sqrt(u) * 2.6f)) * (0.85f + 0.3f * Hash(i, kind + 20)), h = 3.6f + 2.6f * Hash(i, kind + 21);
                turn += 40f * Hash(i, kind + 22) - 20f;
                x += 1.1f * (Hash(i, kind + 23) - 0.5f); z += 1.1f * (Hash(i, kind + 24) - 0.5f);
                Quaternion q = Quaternion.Euler(18f * Hash(i, kind + 25) - 9f, turn, 18f * Hash(i, kind + 26) - 9f);
                Cluster(g, new Vector3(x, y + h * 0.5f, z), new Vector3(wide, h + 1.6f, wide * (0.8f + 0.3f * Hash(i, kind + 27))), q, 2, kind * 40 + i + 300, -999f);
                y += h;
            }
            Druse(g, new Vector3(x, y + 0.4f, z), 1.8f, 6, kind + 90);
            tall = y;
            return g.Done("salt-pillar");
        }

        /// <summary>A shadow laid on the pan toward you, from the sun ahead: hard-edged and black, notched like what casts it.</summary>
        static Mesh Shadow(int kind, float tall)
        {
            var k = new MeshKit();
            int n = 5 + kind;
            float length = tall * 1.5f, w0 = 0.9f;
            for (int i = 0; i <= n; i++)
            {
                float a = i / (n + 1f), b = (i + 1f) / (n + 1f), w = i == 0 ? 0.9f : 1.9f + 1.4f * Mathf.Sin(Mathf.Sqrt(a) * 2.6f) * (0.8f + 0.4f * Hash(i, kind + 20)), off = 0.8f * (Hash(i, kind + 40) - 0.5f);
                k.Quad(new Vector3(off - Mathf.Max(w0, w), 0f, -a * length), new Vector3(off + Mathf.Max(w0, w), 0f, -a * length), new Vector3(off + w, 0f, -b * length), new Vector3(off - w, 0f, -b * length), Vector3.up);
                w0 = w * 0.8f;
            }
            return k.Build("shadow");
        }

        // Where the cliffs leave off, as Raise lays them: which side, and which section.
        static readonly Vector2[] Gaps = { new Vector2(1f, 3f), new Vector2(-1f, 0f), new Vector2(1f, 7f), new Vector2(-1f, 6f) };

        void Pillars()
        {
            var made = new Mesh[3][];
            var cast = new Mesh[3];
            var tall = new float[3];
            for (int i = 0; i < 3; i++) { made[i] = Pillar(i, out tall[i]); cast[i] = Shadow(i, tall[i]); }
            for (int i = 0; i < Standing; i++)
            {
                int s = i % 2 == 0 ? 1 : -1, m = i * 2 % 3;
                float grown = 0.85f + 0.4f * Hash(i, 60);
                Transform t = Node("Salt Pillar", Vector3.zero), p = Dressed("Salt Pillar", made[m]);
                p.SetParent(t, false);
                p.localRotation = Quaternion.Euler(0f, i * 77f, 0f);
                Part(t, "Shadow", cast[m], shade, new Vector3(0f, 0.46f, 0f), new Vector3(0f, s * 5f, 0f), Vector3.one);
                t.localScale = Vector3.one * grown;
                // Two stand in each gap in the cliffs, clear of the ring; the rest go off across the plain.
                Vector2 gap = Gaps[i / 2 % Gaps.Length];
                if (i < Gaps.Length * 2) Stream(t, new Vector3(gap.x * (23f + 3f * Hash(i, 61)), Pan, Back + (gap.y + 0.5f) * Long - s * 6f));
                else Stream(t, new Vector3(s * (68f + 34f * Hash(i, 62)), Pan, Back + (i - Gaps.Length * 2 + 0.5f) * Span / (Standing - Gaps.Length * 2)));
            }

            var fan = new Sculpt();
            for (int i = 0; i < Dust; i++)
            {
                // Each grain where it would be a second after it was thrown, so growing the whole moves every one of them.
                float a = Random.value * Tunnel.TwoPi, w = Random.Range(0.05f, 0.16f);
                Vector3 v = new Vector3(Random.Range(-14f, 14f), Random.Range(1f, 9f), Mathf.Sin(a) * Random.Range(2f, 13f));
                fan.Lump(v, new Vector3(w, w, w), Quaternion.Euler(a * 50f, a * 90f, 0f), 0.2f, 4, 2);
            }
            Mesh spray = fan.Done("salt-dust");
            for (int i = 0; i < Doomed; i++)
            {
                float side = Gaps[i].x, z = Back + (Gaps[i].y + 0.5f) * Long;
                int m = (i + 1) % 3;
                var at = new Vector3(side * (36f + 3f * i), Pan, z);
                var f = new Fall { Side = side, Tall = tall[m] };
                f.Pillar = Stream(Dressed("Falling Pillar", made[m]), at);
                Transform dark = Node("Shadow", Vector3.zero);
                Part(dark, "Shadow", cast[m], shade, new Vector3(0f, 0.46f, 0f), Vector3.zero, Vector3.one);
                f.Shadow = Stream(dark, at);
                f.Dust = Stream("Salt Dust", spray, grain, at, Vector3.zero, Vector3.zero);
                f.Pillar.Restless = f.Shadow.Restless = true;           // it comes round again standing
                doomed.Add(f);
            }
        }

        /// <summary>Pillars that went long ago, lying across the pan in pieces.</summary>
        void Broken()
        {
            for (int kind = 0; kind < 2; kind++)
            {
                var g = new Growth();
                for (int i = 0; i < 7; i++)
                {
                    float w = 3.6f + 1.6f * Hash(i, kind + 50);
                    Cluster(g, new Vector3(i * 5.2f, w * 0.42f, 2.4f * Mathf.Sin(i * 1.9f + kind)), new Vector3(3.4f + 1.4f * Hash(i, kind + 51), w, w),
                        Quaternion.Euler(44f * Hash(i, kind + 52), 34f * Hash(i, kind + 53) - 17f, 24f * Hash(i, kind + 54) - 12f), 1, kind * 20 + i + 500, -999f);
                    Druse(g, new Vector3(i * 5.2f + 2.4f, 0.2f, -2.6f + kind), 1.1f, 4, i + kind * 9);
                }
                Mesh[] m = g.Done("fallen-pillar");
                for (int i = 0; i < 4; i++)
                {
                    int s = i % 2 == 0 ? 1 : -1;
                    Transform t = Dressed("Fallen Pillar", m);
                    t.localRotation = Quaternion.Euler(0f, (s > 0 ? 0f : 180f) + 40f * Hash(i, kind + 55) - 20f, 0f);
                    // One in four lies right across beneath you.
                    Stream(t, new Vector3(i == 3 && kind == 0 ? 16f : s * (27f + 9f * Hash(i, kind + 56)), Pan, Back + (i * 2 + kind + 0.8f) * Span / 8f));
                }
            }
        }

        // ---------------------------------------------------------------- the Split Pinnacle

        /// <summary>What little stirs: dust let down out of the dark that slides low over the pan, and edges that flash as you pass them.</summary>
        void Creeping()
        {
            Material veil = Look.Cloud(Color.white, false);
            for (int i = 0; i < Veils; i++)
                creeping.Add(Stream("Salt Haze", Look.CloudCard(i), veil, new Vector3(Random.Range(-40f, 40f), Pan + 1.7f + 0.8f * Hash(i, 3), Back + (i + 0.5f) * Span / Veils), Vector3.zero, new Vector3(Random.Range(9f, 17f), Random.Range(1.3f, 2.4f), 1f)));
            Material flash = Look.Halo(new Color(1f, 0.97f, 0.95f), 1.1f);
            for (int i = 0; i < Flashes; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Transform t = Node("Flash", Vector3.zero);
                Part(t, "Flash", Look.HaloCard, flash, Vector3.zero, Vector3.zero, new Vector3(0.28f, 3.2f, 1f));
                Part(t, "Flash", Look.HaloCard, flash, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.28f, 2.2f, 1f));
                flashes.Add(Stream(t, new Vector3(side * Random.Range(14.6f, 19f), Random.Range(-16f, 14f), AnyZ)));
                flashSize.Add(Random.Range(0.5f, 1.2f));
            }
        }

        void Stir(float dt)
        {
            block ??= new MaterialPropertyBlock();
            for (int i = 0; i < creeping.Count; i++)
            {
                Item it = creeping[i];
                it.Pos.x += (3.5f + 2.5f * Hash(i, 5)) * dt;
                if (it.Pos.x > 42f) it.Pos.x -= 84f;
                Color c = dust;
                c.a = 0.34f * Mathf.Cos(it.Pos.x / 42f * Mathf.PI * 0.5f) * Ease(-8f, 14f, it.Pos.z) * (1f - Ease(85f, 135f, it.Pos.z));
                block.Clear();
                block.SetColor(BaseId, c);
                it.T.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            }
            for (int i = 0; i < flashes.Count; i++)
            {
                // Each at its own angle to the sun: once on the way past, there and gone.
                float at = 18f + 50f * Hash(i, 7), near = 1f - Mathf.Clamp01(Mathf.Abs(flashes[i].Pos.z - at) / 7f);
                flashes[i].T.localScale = Vector3.one * (flashSize[i] * near * near);
            }
        }

        Transform peak;

        /// <summary>
        /// A mountain of the same cubes, cloven from top to foot, against the sun: its near faces are slate, and only what looks
        /// into the cleft is lit, white near the sun and rose away from it.
        /// </summary>
        void Pinnacle()
        {
            Material[] face = { Far(t => Color.Lerp(Deep(t), t.Rock, 0.15f)), Far(t => Color.Lerp(Deep(t), t.Rock, 0.24f)), Far(t => Color.Lerp(Deep(t), t.Rock, 0.35f)), Far(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.62f), Far(t => Color.Lerp(t.Rock, Color.white, 0.4f) * 0.9f) };
            Material under = Far(t => Color.Lerp(Deep(t), t.Rock, 0.09f)), white = Far(t => Color.Lerp(t.Rock, Color.white, 0.6f) * 1.15f), rose = Far(t => Color.Lerp(t.Rock, t.Accent, 0.75f) * 0.62f);
            Material sun = Far(t => Color.Lerp(Color.white, t.Accent, 0.08f) * 3.2f);
            var front = new[] { new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit(), new MeshKit() };
            MeshKit dark = new MeshKit(), bright = new MeshKit(), warm = new MeshKit();
            const float foot = -26f, high = 62f, sunY = 25f;
            for (int s = -1; s <= 1; s += 2)
            {
                float top = s < 0 ? high : high - 9f, y = foot;
                for (int c = 0; y < top; c++)
                {
                    float tall = 5f + 4f * Hash(c, s + 5), u = (y - foot) / (top - foot);
                    float gap = 1.3f + 3.6f * u * u + 0.9f * Hash(c, s + 6) + s * 1.6f * Mathf.Sin(c * 0.9f), to = Mathf.Lerp(47f, 5.5f, Mathf.Pow(u, 0.62f)) + 4f * Hash(c, s + 7);
                    gap = Mathf.Max(0.9f, gap);
                    float x = gap;
                    for (int i = 0; x < Mathf.Max(to, gap + 3f); i++)
                    {
                        float wide = 4f + 6f * Hash(i, c * 3 + s), h = tall + 0.5f + (x + wide >= to ? -1.5f : 1.5f) * Hash(i, c + 9), z = -6f * (1f - u) * Hash(i * 3, c + s) + x * 0.18f, turn = (Hash(i, c * 5 + s) - 0.5f) * 0.5f;
                        // Each cube stands at an angle of its own; those by the cleft less, so as not to close it.
                        float lean = (Hash(i * 5, c * 7 + s) - 0.5f) * (i == 0 ? 0.16f : 0.8f), co = Mathf.Cos(lean), si = Mathf.Sin(lean);
                        Vector3 P(float a, float b, float d)
                        {
                            float px = (a - 0.5f) * wide * 1.12f, py = (b - 0.5f) * h * 1.12f;
                            return new Vector3(s * (x + wide * 0.56f + px * co - py * si), y + h * 0.5f + px * si + py * co, z + d * 5f + (a - 0.5f) * wide * turn);
                        }
                        // The sun shines through the salt nearest it.
                        float through = Mathf.Abs(y + h * 0.5f - sunY) / 13f + i * 0.9f + 0.5f * Hash(i, c + 21);
                        MeshKit on = front[through < 0.75f ? 4 : through < 1.7f ? 3 : (int)(Hash(i * 7, c * 3 + s) * 2.99f)];
                        const float e = 0.05f;
                        on.Quad(P(e, e, 0f), P(1f - e, e, 0f), P(1f - e, 1f - e, 0f), P(e, 1f - e, 0f), Vector3.back);
                        // Edges worn off: the one toward the sun is a line of light.
                        bool lit = Mathf.Abs(y + h * 0.5f - sunY) < 22f - i * 5f;
                        MeshKit edge = lit ? bright : warm;
                        edge.Quad(P(e, e, 0f), P(0f, e, 0.12f), P(0f, 1f - e, 0.12f), P(e, 1f - e, 0f), Vector3.back);
                        edge.Quad(P(0f, e, 0.12f), P(0f, e, 1.4f), P(0f, 1f, 1.4f), P(0f, 1f - e, 0.12f), new Vector3(-s, 0f, 0f));
                        (y + h < sunY && i < 4 ? edge : dark).Quad(P(e, 1f - e, 0f), P(1f - e, 1f - e, 0f), P(1f, 1f, 0.12f), P(0f, 1f, 0.12f), Vector3.back);
                        dark.Quad(P(1f - e, e, 0f), P(1f, e, 0.12f), P(1f, 1f - e, 0.12f), P(1f - e, 1f - e, 0f), Vector3.back);
                        dark.Quad(P(e, e, 0f), P(1f - e, e, 0f), P(1f, 0f, 0.2f), P(0f, 0f, 0.2f), Vector3.back);
                        // Stepped hollows, each step a shade deeper into the salt.
                        if (Hash(i * 3, c * 5 + s) < 0.6f)
                            for (int k = 1; k <= 3; k++)
                            {
                                float inset = 0.05f + k * 0.12f;
                                MeshKit step = k % 2 == 1 ? front[(k + i) % 3] : on;
                                step.Quad(P(inset, inset, -0.01f * k), P(1f - inset, inset, -0.01f * k), P(1f - inset, 1f - inset, -0.01f * k), P(inset, 1f - inset, -0.01f * k), Vector3.back);
                            }
                        x += wide * 0.97f;
                    }
                    y += tall;
                }
            }
            peak = Node("Split Pinnacle", Vector3.zero);
            for (int i = 0; i < front.Length; i++) Part(peak, "Salt", front[i].Build("pinnacle"), face[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(peak, "Shade", dark.Build("pinnacle"), under, Vector3.zero, Vector3.zero, Vector3.one);
            Part(peak, "Lit Edge", bright.Build("pinnacle"), white, Vector3.zero, Vector3.zero, Vector3.one);
            Part(peak, "Rose Edge", warm.Build("pinnacle"), rose, Vector3.zero, Vector3.zero, Vector3.one);
            Part(peak, "Sun", MeshKit.Prism(28, 1f, 0.02f), sun, new Vector3(0.2f, sunY, 11f), Vector3.zero, new Vector3(2.7f, 2.7f, 1f));
        }

        // ---------------------------------------------------------------- each frame

        protected override void Dress(Theme t)
        {
            base.Dress(t);
            dust = Color.Lerp(t.Rock, t.Accent, 0.15f) * 0.75f;
            foreach (Fall f in doomed) Stand(f);
        }

        void Stand(Fall f)
        {
            f.Angle = f.Speed = 0f;
            f.Since = -1f;
            f.Pillar.T.localRotation = Quaternion.identity;
            f.Shadow.T.localScale = Vector3.one;
            f.Dust.T.localScale = Vector3.zero;
        }

        protected override void Live(float dt, float speed)
        {
            RenderSettings.fogColor = Deep(Rail.CurrentTheme);
            Horizon(peak, FarOff);
            Stir(dt);
            foreach (Fall f in doomed)
            {
                float z = f.Pillar.Pos.z;
                f.Shadow.Pos.z = z;
                if (z > FallAt) { if (f.Angle > 0f) Stand(f); f.Dust.Pos = f.Pillar.Pos; continue; }
                if (f.Since < 0f)
                {
                    // It leans out over the worn side of its foot, slowly, then all at once: away from the way.
                    f.Speed += (0.12f + Mathf.Sin(f.Angle)) * Weight / (f.Tall * 0.045f) * dt;
                    f.Angle += f.Speed * dt;
                    if (f.Angle >= 1.5f) { f.Angle = 1.5f; f.Since = 0f; }
                    f.Pillar.T.localRotation = Quaternion.Euler(0f, 0f, -f.Side * f.Angle * Mathf.Rad2Deg);
                    f.Shadow.T.localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, Mathf.Cos(f.Angle)));
                }
                f.Dust.Pos = f.Pillar.Pos + Vector3.right * (f.Side * f.Tall * 0.55f);
                if (f.Since < 0f) continue;
                f.Since += dt;
                // Thrown, and falling: nothing slows it and nothing holds it up.
                f.Dust.Pos.y += -0.5f * Weight * f.Since * f.Since;
                f.Dust.T.localScale = f.Since < 7f ? new Vector3(1f, f.Since, f.Since) : Vector3.zero;
            }
        }
    }
}
