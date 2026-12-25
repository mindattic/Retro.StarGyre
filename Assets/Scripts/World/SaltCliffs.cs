using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// White salt in a vacuum (RSG-T226, stage 51). Cliffs of cubic salt go up either side in giant undercut steps, every
    /// crystal turned a little from the next and many hollowed in square terraces as salt grows; tall pillars stand on worn
    /// feet out on a dead flat pan cracked into polygons, with stars down to the ground. There is no air, so there is no haze:
    /// far things sink into blue-black, and behind everything lies one hard shadow, away from the small sun that shows through
    /// the cleft of the Split Pinnacle. Nothing moves but you, until a pillar goes: it falls without a sound, and its dust flies
    /// out and drops in clean curves, as it does where nothing holds it up.
    /// </summary>
    public sealed class SaltCliffs : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<SaltCliffs>(Scenery.SaltCliffs, new Biome
        {
            Stars = true, FogStart = Clearly, FogEnd = Lost, Natural = Kin.Stone, Beams = Kin.Stone, Room = 12f,
            Round = new Surrounds.Place { Ground = Surface.Stone, Y = Pan - 0.7f, Rough = 0f, Rise = 0f, Tile = 24f, Tone = 0.34f, Banks = 0 }
        });

        const int Sections = 11, Kinds = 5, Standing = 16, Doomed = 4, Dust = 90;
        const float Long = Span / Sections, Pan = -22f, Near = 14.3f, Clearly = 48f, Lost = 178f, FallAt = 118f, Weight = 3.4f;

        Material[] salt;        // as weathered, in shade, rose with something in it, freshly broken
        Material crust, shade, grain;

        sealed class Fall { public Item Pillar, Shadow, Dust; public float Side, Tall, Angle, Speed, Since; }
        readonly List<Fall> doomed = new List<Fall>();

        /// <summary>What distance fades to here: the black of the sky with a little blue, not mist.</summary>
        static Color Deep(Theme t) => Color.Lerp(t.Background, t.Fog, 0.22f);

        /// <summary>A colour for the landmark; the base class makes up for the stage's own fog, and this for the darker one used here.</summary>
        Material Far(Func<Theme, Color> mix) => Distant(t => mix(t) + (t.Fog - Deep(t)) * Mathf.InverseLerp(Clearly, Lost, FarOff - Tunnel.CameraZ));

        protected override void Raise()
        {
            salt = new[]
            {
                Solid(t => t.Rock * 0.38f, 0.04f, Surface.Stone, 17f),
                Solid(t => Color.Lerp(t.Rock, t.Fog, 0.45f) * 0.34f, 0.04f, Surface.Stone, 13f),
                Solid(t => Color.Lerp(t.Rock, t.Accent, 0.5f) * 0.33f, 0.04f, Surface.Stone, 15f),
                Solid(t => Color.Lerp(t.Rock, t.Fog, 0.15f) * 0.32f, 0.08f, Surface.Ice, 6f),
            };
            crust = Solid(t => Color.Lerp(t.Rock, t.Fog, 0.2f) * 0.32f, 0.04f, Surface.Stone, 9f);
            shade = Shine(t => Deep(t) * 0.35f);
            grain = Shine(t => t.Rock * 0.62f);

            var cliff = new Mesh[Kinds][];
            for (int i = 0; i < Kinds; i++) cliff[i] = Cliff(i);
            Mesh[] pan = { Polygons(0), Polygons(1) };
            // Never the same on both sides at once: where one wall stands, the other lets the plain in.
            int[] right = { 0, 1, 2, 4, 0, 3, 1, 4, 2, 0, 3 }, left = { 4, 2, 0, 1, 3, 0, 4, 2, 1, 3, 0 };
            for (int i = 0; i < Sections; i++)
            {
                float z = Back + (i + 0.5f) * Long;
                for (int s = 0; s < 2; s++)
                {
                    Transform t = Dressed("Salt Cliff", cliff[(s == 0 ? right : left)[i]]);
                    t.localRotation = Quaternion.Euler(0f, s * 180f, 0f);
                    Aim(Stream(t, new Vector3(0f, 0f, z)));
                }
                Transform p = Node("Salt Pan", Vector3.zero);
                Part(p, "Salt Pan", pan[i % 2], crust, Vector3.zero, Vector3.zero, Vector3.one);
                Stream(p, new Vector3(0f, Pan, z));
            }
            Pillars();
            Broken();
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
            public readonly Sculpt[] Of = { new Sculpt(), new Sculpt(), new Sculpt(), new Sculpt() };
            public Mesh[] Done(string name) => new[] { Of[0].Done(name), Of[1].Done(name), Of[2].Done(name), Of[3].Done(name) };
        }

        static readonly Vector3[] Ways = { Vector3.left, Vector3.back, Vector3.up, Vector3.right, Vector3.forward, Vector3.down };

        /// <summary>
        /// One crystal of salt: a block with its edges worn off. hopper picks faces, by bit in the order of Ways, that grew faster
        /// at their edges than in the middle and so go in by square steps, the way salt does.
        /// </summary>
        static void Crystal(Sculpt on, Sculpt within, Vector3 c, Vector3 size, Quaternion q, int hopper)
        {
            Vector3 h = size * 0.5f;
            bool small = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 1.3f;      // too small for its edges to show
            float worn = small ? 0f : Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.11f;
            Vector3 P(float x, float y, float z) => c + q * new Vector3(x, y, z);
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = Ways[f], a = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, b = Vector3.Cross(n, a);
                float hn = Mathf.Abs(Vector3.Dot(n, h)), ha = Mathf.Abs(Vector3.Dot(a, h)) - worn, hb = Mathf.Abs(Vector3.Dot(b, h)) - worn;
                Vector3 At(float u, float v, float deep) => c + q * (n * (hn - deep) + a * (u * ha) + b * (v * hb));
                Vector3 outward = q * n;
                if ((hopper >> f & 1) == 0) { on.Face(At(-1f, -1f, 0f), At(1f, -1f, 0f), At(1f, 1f, 0f), At(-1f, 1f, 0f), outward); continue; }
                const int steps = 3;
                float wide = 1f, deep = 0f, drop = Mathf.Min(ha, hb) * 0.13f;
                for (int s = 0; s < steps; s++)
                {
                    float next = wide - (s == 0 ? 0.2f : 0.25f);
                    for (int e = 0; e < 4; e++)
                    {
                        // The four sides of this step's tread, and the riser down to the next.
                        Vector2 p = Corner(e), r = Corner(e + 1), mid = (p + r) * 0.5f;
                        on.Face(At(p.x * wide, p.y * wide, deep), At(r.x * wide, r.y * wide, deep), At(r.x * next, r.y * next, deep), At(p.x * next, p.y * next, deep), outward);
                        within.Face(At(p.x * next, p.y * next, deep), At(r.x * next, r.y * next, deep), At(r.x * next, r.y * next, deep + drop), At(p.x * next, p.y * next, deep + drop), q * -(a * mid.x + b * mid.y));
                    }
                    wide = next; deep += drop;
                }
                on.Face(At(-wide, -wide, deep), At(wide, -wide, deep), At(wide, wide, deep), At(-wide, wide, deep), outward);
            }
            if (small) return;
            // The worn edges, and the corners where three of them meet.
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                    {
                        int zero = (x == 0 ? 1 : 0) + (y == 0 ? 1 : 0) + (z == 0 ? 1 : 0);
                        if (zero > 1) continue;
                        Vector3 o = q * new Vector3(x, y, z);
                        float ix = h.x - worn, iy = h.y - worn, iz = h.z - worn;
                        if (zero == 0) { Vector3 p = P(x * h.x, y * iy, z * iz), r = P(x * ix, y * h.y, z * iz), s = P(x * ix, y * iy, z * h.z); on.Face(p, r, s, s, o); }
                        else if (x == 0) on.Face(P(-ix, y * h.y, z * iz), P(ix, y * h.y, z * iz), P(ix, y * iy, z * h.z), P(-ix, y * iy, z * h.z), o);
                        else if (y == 0) on.Face(P(x * h.x, -iy, z * iz), P(x * h.x, iy, z * iz), P(x * ix, iy, z * h.z), P(x * ix, -iy, z * h.z), o);
                        else on.Face(P(x * h.x, y * iy, -iz), P(x * h.x, y * iy, iz), P(x * ix, y * h.y, iz), P(x * ix, y * h.y, -iz), o);
                    }
        }
        static Vector2 Corner(int e) => (e & 3) switch { 0 => new Vector2(-1f, -1f), 1 => new Vector2(1f, -1f), 2 => new Vector2(1f, 1f), _ => new Vector2(-1f, 1f) };

        /// <summary>How far a turned block reaches to either side of its middle.</summary>
        static float Reach(Vector3 size, Quaternion q) => (Mathf.Abs((q * Vector3.right).x) * size.x + Mathf.Abs((q * Vector3.up).x) * size.y + Mathf.Abs((q * Vector3.forward).x) * size.z) * 0.5f;

        /// <summary>A knot of small crystals grown into one another at any angle.</summary>
        static void Knot(Growth g, Vector3 at, float size, int n, int seed)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Hash(i, seed) * Tunnel.TwoPi, w = size * (0.35f + 0.65f * Hash(i, seed + 3));
                Vector3 c = at + new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a)) * (size * 0.7f * Hash(i, seed + 5));
                Crystal(g.Of[i % 3 == 0 ? 2 : 0], g.Of[1], c, new Vector3(w, w * (0.8f + 0.5f * Hash(i, seed + 7)), w), Quaternion.Euler(Hash(i, seed + 9) * 50f - 25f, Hash(i, seed + 11) * 90f, Hash(i, seed + 13) * 50f - 25f), w > size * 0.7f ? 0b000111 : 0);
            }
        }

        // ---------------------------------------------------------------- the cliffs

        // For each course of the wall, from the pan up: how tall it is, and how far back from the narrowest place its face stands.
        static readonly float[] Course = { 6.5f, 8f, 7.5f, 9f, 8f, 9f };
        static readonly float[][] Set =
        {
            new[] { 5.5f, 1f, 0f, 4.5f, 9f, 15f },          // the great steps
            new[] { 7f, 3f, 1.2f, 0f, 1.6f, 7f },           // sheer, and leaning out higher up
            new[] { 4f, 3f, 9f, 16f },                      // worn down to a bench
            new[] { 3f, 0.4f, 6f, 6.6f, 14f, 15f },         // two high walls with a broad ledge between
            new[] { 9f },                                   // nothing but its footings: the plain
        };

        /// <summary>A stretch of the right-hand cliff.</summary>
        static Mesh[] Cliff(int kind)
        {
            var g = new Growth();
            float[] set = Set[kind];
            const float half = Long * 0.5f;
            float y = Pan - 0.5f;
            for (int c = 0; c < set.Length; c++)
            {
                float z = -half - 0.6f;
                for (int i = 0; z < half; i++)
                {
                    int seed = kind * 31 + c * 7;
                    float wide = 4f + 4.5f * Hash(i, seed);
                    if (z + wide > half - 2.5f) wide = half + 0.6f - z;
                    float tall = Course[c] + 0.8f + 2.2f * Hash(i, seed + 1), deep = kind == 4 ? 6f + 5f * Hash(i, seed + 2) : 9f + 5f * Hash(i, seed + 2);
                    if (kind == 4) tall *= 0.35f + 0.6f * Hash(i, seed + 5);
                    float back = set[c] + 2.6f * Hash(i, seed + 3) * (c < 2 ? 0.7f : 1f);
                    Quaternion q = Quaternion.Euler(3f * Hash(i, seed + 4) - 1.5f, 13f * Hash(i, seed + 6) - 6.5f, 5f * Hash(i, seed + 8) - 2.5f);
                    var size = new Vector3(deep, tall, wide + 0.5f);
                    var at = new Vector3(Near + back + Reach(size, q), y + tall * 0.5f, z + wide * 0.5f);
                    float pick = Hash(i * 3, seed + 9);
                    int m = c == 0 && kind != 4 ? 1 : pick < 0.2f ? 2 : pick < 0.42f ? 1 : 0;       // the undercut feet lie in shade
                    int hopper = (Hash(i, seed + 10) < 0.42f ? 0b000001 : 0) | (Hash(i, seed + 12) < 0.35f ? 0b000010 : 0) | (Hash(i, seed + 14) < 0.3f ? 0b000100 : 0);
                    Crystal(g.Of[m], g.Of[1], at, size, q, hopper);
                    // A slab standing half off the face, the wall behind it newly broken.
                    if (kind != 4 && Hash(i, seed + 15) < 0.2f)
                    {
                        var thin = new Vector3(0.7f, tall * 0.8f, wide * 0.7f);
                        Quaternion lean = Quaternion.Euler(0f, 0f, -7f) * q;
                        Crystal(g.Of[3], g.Of[1], new Vector3(Mathf.Max(Near + Reach(thin, lean), at.x - Reach(size, q) - 0.7f), at.y - 0.6f, at.z), thin, lean, 0);
                    }
                    // Small crystals along the ledge this block makes.
                    if (Hash(i, seed + 16) < 0.6f)
                    {
                        float w = 0.9f + 1.5f * Hash(i, seed + 17);
                        Knot(g, new Vector3(Near + back + 1.8f * w, y + tall, z + wide * Hash(i, seed + 18)), w, 4, seed + i);
                    }
                    z += wide;
                }
                y += Course[c];
            }
            // What has come off it already, at the foot.
            for (int i = 0; i < 7; i++) Knot(g, new Vector3(Near + 1.5f + 5f * Hash(i, kind + 70), Pan + 0.4f, -half + (i + 0.5f) * Long / 7f), 1f + 1.8f * Hash(i, kind + 71), 3, kind * 11 + i);
            // The country behind: flat-topped, in huge blocks.
            if (kind != 4 && kind != 2)
                for (int i = 0; i < 2; i++)
                {
                    var size = new Vector3(20f, 44f + 16f * Hash(i, kind + 80), 11.5f);
                    Crystal(g.Of[i], g.Of[1], new Vector3(Near + 33f + 7f * Hash(i, kind + 81), Pan + size.y * 0.5f, (i - 0.5f) * 10f), size, Quaternion.Euler(0f, 8f * Hash(i, kind + 82) - 4f, 0f), 0b000011);
                }
            return g.Done("salt-cliff");
        }

        /// <summary>The pan: salt dried into polygons, each with its rim pushed up where it met the next, and black cracks between.</summary>
        static Mesh Polygons(int kind)
        {
            const int rows = 4, across = 17;
            const float deep = Long / rows, wide = deep * 1.04f;
            var k = new MeshKit();
            // Corners of a honeycomb, each moved a little; the same ones again a section on, so the sections meet.
            Vector3 Corner(int q, int r, int c)
            {
                float a = (c + 0.5f) * Tunnel.TwoPi / 6f, x = (q + (r & 1) * 0.5f) * wide + Mathf.Cos(a) * wide * 0.577f, z = (r + 0.5f + Mathf.Sin(a) * 2f / 3f) * deep;
                int ix = Mathf.RoundToInt(x * 4f), iz = Mathf.RoundToInt(Mathf.Repeat(z + 0.1f, Long) * 4f);
                bool edge = z < 0.6f * deep || z > Long - 0.6f * deep;
                int seed = edge ? 0 : kind * 17;
                return new Vector3(x + (Hash(ix, iz + seed) - 0.5f) * 1.7f, 0f, z - Long * 0.5f + (edge ? 0f : (Hash(iz, ix + seed) - 0.5f) * 1.3f));
            }
            for (int r = 0; r < rows; r++)
                for (int q = -across; q <= across; q++)
                {
                    Vector3 mid = Vector3.zero;
                    var p = new Vector3[6];
                    for (int c = 0; c < 6; c++) { p[c] = Corner(q, r, c); mid += p[c] / 6f; }
                    float tilt = 0.12f * Hash(q, r * 3 + kind);
                    for (int c = 0; c < 6; c++)
                    {
                        Vector3 a = p[c], b = p[(c + 1) % 6];
                        Vector3 In(Vector3 v, float u, float y) => Vector3.Lerp(mid, v, u) + Vector3.up * y;
                        k.Tri(mid + Vector3.up * tilt, In(a, 0.8f, 0f), In(b, 0.8f, 0f), Vector3.up);
                        k.Quad(In(a, 0.8f, 0f), In(b, 0.8f, 0f), In(b, 0.92f, 0.26f), In(a, 0.92f, 0.26f), Vector3.up);
                        k.Quad(In(a, 0.92f, 0.26f), In(b, 0.92f, 0.26f), In(b, 0.96f, -0.6f), In(a, 0.96f, -0.6f), (a + b) * 0.5f - mid + Vector3.up);
                    }
                }
            return k.Build("salt-pan");
        }

        // ---------------------------------------------------------------- pillars

        /// <summary>A free-standing pillar from its foot at the origin: great cubes piled as they weathered out, on a waist worn thin.</summary>
        static Mesh[] Pillar(int kind, out float tall)
        {
            var g = new Growth();
            float y = -0.4f, turn = 0f, x = 0f, z = 0f;
            for (int i = 0; i < 5; i++) Knot(g, new Vector3(Mathf.Cos(i * 1.3f) * 2f, 0.3f, Mathf.Sin(i * 1.3f) * 2f), 1.3f, 3, kind * 5 + i);
            // The waist: fresh salt, cracked through, that the rest stands on.
            for (int i = 0; i < 3; i++) Crystal(g.Of[3], g.Of[1], new Vector3(0.7f * Mathf.Cos(i * 2.1f), 1.4f, 0.7f * Mathf.Sin(i * 2.1f)), new Vector3(1.7f, 4f, 1.7f), Quaternion.Euler(4f * i - 4f, i * 37f, 3f - 3f * i), 0);
            y += 3f;
            int n = 5 + kind;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), wide = (3.2f + 2.4f * Mathf.Sin(Mathf.Sqrt(u) * 2.6f)) * (0.9f + 0.3f * Hash(i, kind + 20)), h = 3.6f + 2.6f * Hash(i, kind + 21);
                turn += 26f * Hash(i, kind + 22) - 13f;
                x += 1.1f * (Hash(i, kind + 23) - 0.5f); z += 1.1f * (Hash(i, kind + 24) - 0.5f);
                Quaternion q = Quaternion.Euler(3f * Hash(i, kind + 25) - 1.5f, turn, 3f * Hash(i, kind + 26) - 1.5f);
                Crystal(g.Of[i % 4 == 2 ? 2 : i % 3 == 1 ? 1 : 0], g.Of[1], new Vector3(x, y + h * 0.5f, z), new Vector3(wide, h + 0.3f, wide * (0.8f + 0.35f * Hash(i, kind + 27))), q, (int)(Hash(i, kind + 28) * 7.9f));
                // A smaller cube grown out of its side.
                if (i % 2 == 0) Crystal(g.Of[0], g.Of[1], new Vector3(x, y + h * 0.4f, z) + q * new Vector3(wide * 0.5f, 0f, wide * (Hash(i, kind + 29) - 0.5f)), Vector3.one * wide * 0.42f, q * Quaternion.Euler(12f, 20f, 8f), 0b000110);
                y += h;
            }
            Knot(g, new Vector3(x, y, z), 1.8f, 5, kind + 90);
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
                Part(t, "Shadow", cast[m], shade, new Vector3(0f, 0.34f, 0f), new Vector3(0f, s * 5f, 0f), Vector3.one);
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
                Part(dark, "Shadow", cast[m], shade, new Vector3(0f, 0.34f, 0f), Vector3.zero, Vector3.one);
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
                    Crystal(g.Of[i % 3 == 1 ? 2 : i % 3 == 2 ? 1 : 0], g.Of[3], new Vector3(i * 5.2f, w * 0.42f, 2.4f * Mathf.Sin(i * 1.9f + kind)), new Vector3(3.4f + 1.4f * Hash(i, kind + 51), w, w),
                        Quaternion.Euler(24f * Hash(i, kind + 52), 34f * Hash(i, kind + 53) - 17f, 16f * Hash(i, kind + 54) - 8f), 0b000110);
                    Knot(g, new Vector3(i * 5.2f + 2.4f, 0.2f, -2.6f + kind), 1.1f, 3, i + kind * 9);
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

        Transform peak;

        /// <summary>
        /// A mountain of the same cubes, cloven from top to foot, against the sun: its near faces are slate, and only what looks
        /// into the cleft is lit, white near the sun and rose away from it.
        /// </summary>
        void Pinnacle()
        {
            Material[] face = { Far(t => Color.Lerp(Deep(t), t.Rock, 0.07f)), Far(t => Color.Lerp(Deep(t), t.Rock, 0.14f)), Far(t => Color.Lerp(Deep(t), t.Rock, 0.23f)) };
            Material under = Far(t => Deep(t) * 0.5f), white = Far(t => Color.Lerp(t.Rock, Color.white, 0.6f) * 1.15f), rose = Far(t => Color.Lerp(t.Rock, t.Accent, 0.75f) * 0.62f);
            Material sun = Far(t => Color.Lerp(Color.white, t.Accent, 0.08f) * 3.2f);
            var front = new[] { new MeshKit(), new MeshKit(), new MeshKit() };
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
                        Vector3 P(float a, float b, float d) => new Vector3(s * (x + a * wide), y + b * h, z + d * 5f + (a - 0.5f) * wide * turn);
                        MeshKit on = front[(int)(Hash(i * 7, c * 3 + s) * 2.99f)];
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
                        // A stepped hollow in some of the faces.
                        if (wide > 7f && h > 6f)
                        {
                            dark.Quad(P(0.2f, 0.2f, -0.01f), P(0.8f, 0.2f, -0.01f), P(0.8f, 0.8f, -0.01f), P(0.2f, 0.8f, -0.01f), Vector3.back);
                            on.Quad(P(0.26f, 0.2f, -0.02f), P(0.8f, 0.2f, -0.02f), P(0.8f, 0.72f, -0.02f), P(0.26f, 0.72f, -0.02f), Vector3.back);
                        }
                        x += wide * 0.97f;
                    }
                    y += tall;
                }
            }
            peak = Node("Split Pinnacle", Vector3.zero);
            for (int i = 0; i < 3; i++) Part(peak, "Salt", front[i].Build("pinnacle"), face[i], Vector3.zero, Vector3.zero, Vector3.one);
            Part(peak, "Shade", dark.Build("pinnacle"), under, Vector3.zero, Vector3.zero, Vector3.one);
            Part(peak, "Lit Edge", bright.Build("pinnacle"), white, Vector3.zero, Vector3.zero, Vector3.one);
            Part(peak, "Rose Edge", warm.Build("pinnacle"), rose, Vector3.zero, Vector3.zero, Vector3.one);
            Part(peak, "Sun", MeshKit.Prism(28, 1f, 0.02f), sun, new Vector3(0.2f, sunY, 11f), Vector3.zero, new Vector3(2.7f, 2.7f, 1f));
        }

        // ---------------------------------------------------------------- each frame

        protected override void Dress(Theme t)
        {
            base.Dress(t);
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
