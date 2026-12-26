using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Six-sided stone (RSG-T228), one rock in two places. Stage 39 is a gorge of basalt columns standing in the open like organ
    /// pipes, rank over rank in terraces, with a violet dusk behind and a wind you can see across the tops; some of the ranks
    /// thrust up in the lane's own beat, three long and two short. Stage 47 is the same stone melted to black glass and closed
    /// into a shaft you fall down: tier after tier steps inward like a tower turned inside out, lava runs over the ledges away
    /// from you, embers come up past you, and at the end of it is the melt.
    /// Each goes on into two more stretches of country (RSG-T253, BasaltDistricts.cs).
    /// </summary>
    public sealed partial class Basalt : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Basalt>(Scenery.Basalt, new Biome
        {
            FogStart = 28f, FogEnd = 165f, Natural = Kin.Stone, Beams = Kin.Stone, Room = 12f,
            Round = new Surrounds.Place { Ground = Surface.Rock, Y = -48f, Rough = 6f, Rise = 62f, Reach = 58f, Banks = 40, Thick = 0.34f, Size = 32f, Tint = 0.16f, From = 195f, To = 345f }
        }, (Pit, new Biome
        {
            FogStart = 30f, FogEnd = 160f, Natural = Kin.Stone, Beams = Kin.Stone, Room = 12f,
            Round = new Surrounds.Place { Banks = 18, Thick = 0.22f, Size = 24f, Tint = 0.4f }
        }));

        const int Pit = 47;
        static readonly float Root3 = Mathf.Sqrt(3f);

        readonly List<GameObject> open = new List<GameObject>(), shut = new List<GameObject>();
        District[] ground, pit;
        readonly List<Veil> veils = new List<Veil>();
        bool falling;

        // Each place is raised the first time a stage shows it.
        protected override void Raise() { }

        protected override void Dress(Theme t)
        {
            falling = t.Stage == Pit;
            Turn(open, !falling, () => ground = OverGround());
            Turn(shut, falling, () => pit = DownTheShaft());
            Take(falling ? pit : ground, t);
            base.Dress(t);
            foreach (var b in burning)
            {
                Color c = b.Light(b.Home.Seen);
                c.a = 1f;
                b.Skin.SetColor(LightId, c);
            }
            if (falling) return;
            tearing = Color.Lerp(t.Fog, t.Accent, 0.34f) * 1.1f;
            scudding = Color.Lerp(t.Fog, t.Accent, 0.2f);
            resting = Color.Lerp(t.Fog, t.Accent, 0.3f) * 1.05f;
        }
        static readonly int LightId = Shader.PropertyToID("_LightColor"), BaseId = Shader.PropertyToID("_BaseColor");

        void Turn(List<GameObject> place, bool on, Action raise)
        {
            if (on && place.Count == 0)
            {
                int from = transform.childCount;
                raise();
                Then(() => { for (int i = from; i < transform.childCount; i++) place.Add(transform.GetChild(i).gameObject); });
            }
            foreach (GameObject g in place) if (g.activeSelf != on) g.SetActive(on);
        }

        // ---------------------------------------------------------------- columns

        const float Closed = 9999f;         // a neighbour that hides the whole side

        /// <summary>
        /// Columns packed as they grow, any number of them, as one mesh for each material. top gives the height of the column at
        /// (q, r) and NaN where there is none; only what stands clear of its neighbours is made. Every column is cracked across
        /// into drums, each a little out of true with the next, and its top is broken off at a slant of its own.
        /// lie takes (across, along the axis, away) to the mesh's space; tone picks the materials of a column's sides and top.
        /// </summary>
        sealed class Columns
        {
            public readonly MeshKit[] Kits;
            readonly float size, drum, foot;
            readonly Func<Vector3, Vector3> lie;
            readonly int seed, caught;

            public Columns(int mats, float size, float drum, float foot, int seed, Func<Vector3, Vector3> lie = null, MeshKit[] onto = null)
            {
                Kits = onto ?? new MeshKit[mats];
                for (int i = 0; i < Kits.Length; i++) Kits[i] ??= new MeshKit();
                this.size = size; this.drum = drum; this.foot = foot; this.seed = seed;
                this.lie = lie ?? (p => p);
                caught = Kits.Length == 4 ? 3 : -1;
            }

            public static Vector2 At(float size, int q, int r) => new Vector2(1.5f * q, Root3 * (r + q * 0.5f)) * size;

            // The neighbour over the side between corner k and the next.
            static readonly int[,] Beside = { { 1, 0 }, { 0, 1 }, { -1, 1 }, { -1, 0 }, { 0, -1 }, { 1, -1 } };

            // Where the last of the light comes from: low, from the left and a little behind you.
            static readonly Vector3 Rose = new Vector3(-0.8f, 0.35f, -0.5f).normalized;

            float Lean(int q, int r, int k)
            {
                float how = Hash(q * 7 + seed, r * 5 - seed), way = Hash(r * 3 + seed, q * 11) * Tunnel.TwoPi;
                float steep = how < 0.14f ? 0.62f : how < 0.5f ? 0.2f : 0.07f;
                return Mathf.Cos(k * Tunnel.TwoPi / 6f - way) * steep * size;
            }

            public void Fill(int q0, int q1, int r0, int r1, Func<int, int, float> top, Func<int, int, Vector2Int> tone)
            {
                for (int q = q0; q <= q1; q++)
                    for (int r = r0; r <= r1; r++)
                    {
                        Vector2Int m = tone(q, r);
                        if (m.x < 0) continue;
                        float t = top(q, r);
                        if (float.IsNaN(t) || t <= foot || t >= Closed) continue;
                        Vector2 c = At(size, q, r);
                        Vector3 mid = lie(new Vector3(c.x, t - 0.06f * size, c.y)), zero = lie(new Vector3(c.x, 0f, c.y)), rise = lie(new Vector3(c.x, 1f, c.y)) - zero;
                        for (int k = 0; k < 6; k++)
                        {
                            float n = top(q + Beside[k, 0], r + Beside[k, 1]);
                            if (float.IsNaN(n)) n = foot;
                            float high0 = t + Lean(q, r, k), high1 = t + Lean(q, r, (k + 1) % 6);
                            Kits[m.y].Tri(mid, P(c, k, high0, 0.95f), P(c, k + 1, high1, 0.95f), rise);
                            float low = Mathf.Max(foot, n - size * 0.7f);
                            if (n >= Closed || low > Mathf.Min(high0, high1)) continue;
                            Vector3 away = lie(new Vector3(c.x + Mathf.Cos((k + 0.5f) * Tunnel.TwoPi / 6f), 0f, c.y + Mathf.Sin((k + 0.5f) * Tunnel.TwoPi / 6f))) - zero;
                            int face = caught >= 0 && Vector3.Dot(away, Rose) > 0.55f ? caught : m.x;
                            // Drum over drum, from the crack below the top down to where the neighbour begins.
                            float at = t - drum * (0.35f + 0.6f * Hash(q + seed, r));
                            float h0 = high0, h1 = high1, wide = 0.95f;
                            for (int d = 0; d < 40; d++)
                            {
                                float to = Mathf.Max(low, Mathf.Min(at, Mathf.Min(h0, h1) - 0.05f)), next = 0.985f + 0.03f * Hash(q * 3 + d, r * 13 + seed);
                                Kits[face].Quad(P(c, k, h0, wide), P(c, k + 1, h1, wide), P(c, k + 1, to, next), P(c, k, to, next), away);
                                if (to <= low + 0.01f) break;
                                h0 = h1 = to;
                                wide = 0.93f + 0.03f * Hash(q + d, r + seed * 3);
                                at = to - drum * (0.7f + 0.6f * Hash(q * 5 + d, r * 3 + seed));
                            }
                        }
                    }
            }

            Vector3 P(Vector2 c, int corner, float h, float wide)
            {
                float a = corner * Tunnel.TwoPi / 6f;
                return lie(new Vector3(c.x + Mathf.Cos(a) * size * wide, h, c.y + Mathf.Sin(a) * size * wide));
            }
        }

        static Mesh[] Done(MeshKit[] kits, string name)
        {
            var m = new Mesh[kits.Length];
            for (int i = 0; i < m.Length; i++) m[i] = kits[i].Build(name);
            return m;
        }

        Transform Dressed(string name, Mesh[] meshes, Material[] mats)
        {
            Transform t = Node(name, Vector3.zero);
            for (int i = 0; i < meshes.Length; i++) if (meshes[i].vertexCount > 0) Part(t, name, meshes[i], mats[i], Vector3.zero, Vector3.zero, Vector3.one);
            return t;
        }

        // ---------------------------------------------------------------- 39: the gorge

        const int Sections = 11, RankCount = 14, Streaks = 54, Scuds = 12, Torn = 11, Lying = 36;
        const float Long = Span / Sections, Near = 13.9f, Wind = 26f;

        Material[] rock;
        readonly List<Item> ranks = new List<Item>(), streaks = new List<Item>(), scuds = new List<Item>(), lying = new List<Item>();
        readonly List<float> rankY = new List<float>(), streakLong = new List<float>();
        Transform organ, plume;
        readonly MeshRenderer[] torn = new MeshRenderer[Torn];
        Color tearing, scudding, resting;
        MaterialPropertyBlock mist;

        /// <summary>The columns' four colours, for whichever district is being made.</summary>
        void Quarry()
        {
            // Dark violet shafts, paler ones among them, tops that catch the last of the rose light, and the sides turned full to it.
            rock = new[]
            {
                Solid(t => Color.Lerp(t.Rock, t.Fog, 0.3f) * 0.42f, 0.08f, Surface.Rock, 18f),
                Solid(t => Color.Lerp(t.Rock, t.Fog, 0.1f) * 0.52f, 0.08f, Surface.Rock, 15f),
                Solid(t => Color.Lerp(t.Rock, t.Accent, 0.45f) * 0.6f, 0.2f, Surface.Rock, 12f),
                Solid(t => Color.Lerp(t.Rock, t.Accent, 0.66f) * 0.62f, 0.42f, Surface.Rock, 18f),
            };
        }

        async void Gorge()
        {
            Quarry();
            var side = new Mesh[4][];
            await Slices.Breath;
            for (int i = 0; i < side.Length; i++) side[i] = Terraces(i);
            Mesh[][] floor = { Bottom(0), Bottom(1), Bottom(2) };
            int[] kinds = { 0, 1, 2, 0, 3, 1, 0, 2, 1, 3, 2 };
            for (int i = 0; i < Sections; i++)
            {
                await Slices.Breath;
                float z = Back + (i + 0.5f) * Long;
                for (int s = 0; s < 2; s++)
                {
                    Transform t = Dressed("Columns", side[kinds[(i + s * 5) % Sections]], rock);
                    t.localRotation = Quaternion.Euler(0f, s * 180f, 0f);
                    Aim(Stream(t, new Vector3(0f, 1.5f * Mathf.Sin(i * 1.7f + s * 2f), z)));
                }
                Transform f = Dressed("Column Bed", floor[i % 3], rock);
                f.localRotation = Quaternion.Euler(0f, i % 2 * 180f, 0f);
                Aim(Stream(f, new Vector3(0f, 0f, z)));
            }
            Ranks();
            Fallen();
            Stacks();
            WindSeen();
            Between();
        }

        /// <summary>One side of the gorge, to the right of the rail: a terrace of slim columns in curved ranks, and thick ones behind, higher.</summary>
        static Mesh[] Terraces(int kind)
        {
            const int rows = 10, broad = 4;
            float slim = Long / (rows * Root3), thick = Long / (broad * Root3);
            float Slim(int q, int r)
            {
                Vector2 c = Columns.At(slim, q, r);
                if (c.x - slim < Near) return float.NaN;
                if (c.x > 28f) return Closed;
                if (Mathf.Abs(c.y) > Long * 0.5f + 0.01f) return Slim(q, r - (int)Mathf.Sign(c.y) * rows) - 3f;       // the next section's: near enough the same
                int rank = Mathf.FloorToInt((c.x - Near) / 3.3f);
                float along = c.y / Long + 0.5f, edge = Mathf.Sin(along * Mathf.PI);
                // Each rank is a row of pipes: it swells and falls along the way, half out of step with the one before it.
                float pipes = Mathf.Abs(Mathf.Sin((along * (kind == 1 ? 1f : 2f) + rank * 0.5f) * Mathf.PI));
                float h = -14f + rank * 3.3f + pipes * 5f;
                if (kind == 1) h += edge * (9f - rank * 1.2f);                                                       // a sheer choir, tallest at the front
                if (kind == 2) h += edge * (rank % 2 == 0 ? 4f : -5f);                                               // a trench between two ranks
                if (kind == 3) h -= edge * (5f + rank * 3f);                                                         // broken low: the plain shows beyond
                return h + 1.1f * Hash(q * 3 + kind, r * 7) - (Hash(q + kind, r * 5 + 1) < 0.09f ? 3.5f : 0f);
            }
            float Thick(int q, int r)
            {
                Vector2 c = Columns.At(thick, q, r);
                if (c.x < 29f) return -14f;
                if (c.x > 58f) return Closed;
                if (Mathf.Abs(c.y) > Long * 0.5f + 0.01f) return Thick(q, r - (int)Mathf.Sign(c.y) * broad) - 5f;
                float along = c.y / Long + 0.5f, edge = Mathf.Sin(along * Mathf.PI), out01 = (c.x - 29f) / 29f;
                float h = 5f + 19f * Mathf.Sqrt(out01) + 5f * Mathf.Sin(c.x * 0.5f + kind * 2f) * edge;
                if (kind == 1) h += 8f * edge * (1f - out01);
                if (kind == 3) h -= 25f * edge;
                return h + 5f * Hash(q + kind * 3, r * 3);
            }
            var near = new Columns(4, slim, 2.5f, -34f, kind);
            near.Fill(7, 17, -20, 12, (q, r) => Slim(q, r), (q, r) => !Mine(slim, q, r) ? Skip : Tone(q, r, kind));
            var far = new Columns(4, thick, 6f, -34f, kind + 9, null, near.Kits);
            far.Fill(6, 14, -11, 5, (q, r) => Thick(q, r), (q, r) => !Mine(thick, q, r) || Columns.At(thick, q, r).x < 29f ? Skip : Tone(q, r, kind));
            return Done(near.Kits, "terraces");

            bool Mine(float size, int q, int r) { float z = Columns.At(size, q, r).y; return z >= -Long * 0.5f - 0.01f && z < Long * 0.5f - 0.01f; }
        }
        static readonly Vector2Int Skip = new Vector2Int(-1, -1);
        static Vector2Int Tone(int q, int r, int kind)
        {
            float h = Hash(q * 5 + kind, r * 3 + 2);
            return new Vector2Int(h < 0.62f ? 0 : 1, h > 0.94f ? 1 : 2);
        }

        /// <summary>The bed of the gorge: broken columns far below, with a crooked trench of mist down the middle.</summary>
        static Mesh[] Bottom(int kind)
        {
            const int rows = 6;
            float size = Long / (rows * Root3);
            float Top(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                if (Mathf.Abs(c.x) > 16f) return Closed;
                if (Mathf.Abs(c.y) > Long * 0.5f + 0.01f) return Top(q, r - (int)Mathf.Sign(c.y) * rows) - 3f;
                float edge = Mathf.Cos(c.y / Long * Mathf.PI), off = Mathf.Abs(c.x - 5f * edge * Mathf.Sin(kind * 2.1f + 0.6f));
                return -18.5f - 9f * Mathf.Exp(-off * off / 14f) - 3.2f * Hash(q + kind * 7, r * 3);
            }
            var k = new Columns(4, size, 3.4f, -46f, kind + 20);
            k.Fill(-6, 6, -10, 10, Top, (q, r) => { float z = Columns.At(size, q, r).y; return z < -Long * 0.5f - 0.01f || z >= Long * 0.5f - 0.01f ? Skip : new Vector2Int(Tone(q, r, kind).x, Hash(q, r + kind) < 0.5f ? 1 : 2); });
            return Done(k.Kits, "column-bed");
        }

        /// <summary>A free-standing bundle with a rounded crown: the highest columns inside, the outer ones sheared away.</summary>
        static Mesh[] Bundle(float size, int across, float foot, float high, float fall, float drum, int seed)
        {
            float Top(int q, int r)
            {
                Vector2 c = Columns.At(1f, q, r);
                float d = c.magnitude / Root3;
                if (d > across + 0.3f || (d > across - 0.7f && Hash(q * 3 + seed, r * 7) < 0.3f)) return float.NaN;
                return high - fall * d * d / (across * across) - fall * 0.35f * Hash(q + seed, r * 3);
            }
            var k = new Columns(4, size, drum, foot, seed);
            k.Fill(-across * 2, across * 2, -across * 2, across * 2, Top, (q, r) => Tone(q, r, seed));
            return Done(k.Kits, "column-bundle");
        }

        /// <summary>Ranks of columns that thrust up out of the terraces and sink again, one after another down the way.</summary>
        void Ranks()
        {
            var made = new Mesh[3][];
            for (int m = 0; m < made.Length; m++)
            {
                int kind = m;
                var k = new Columns(4, 1.3f, 2.4f, -26f, 40 + m);
                // A bowed row, three deep, its pipes rising toward one end.
                k.Fill(-1, 1, -4, 4, (q, r) => Mathf.Abs(r + q * 0.5f) > 3.6f ? float.NaN : (r + 4) * (kind == 1 ? -0.9f : 0.9f) + (kind == 1 ? 7f : 0f) + q * 1.6f + Hash(q, r + kind), (q, r) => Tone(q, r, kind + 2));
                made[m] = Done(k.Kits, "rank");
            }
            for (int i = 0; i < RankCount; i++)
            {
                int s = i % 2 == 0 ? -1 : 1;
                Transform t = Dressed("Rank", made[i % 3], rock);
                t.localRotation = Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f);
                float y = -5f + 3f * Mathf.Sin(i * 2.3f);
                ranks.Add(Aim(Stream(t, new Vector3(s * (17.4f + i % 3), y, Back + (i + 0.5f) * Span / RankCount))));
                rankY.Add(y);
            }
        }

        // The lane's beat, in seconds: three long, two short, and a rest.
        static readonly Vector3[] Beat = { new Vector3(0f, 1.5f, 1f), new Vector3(2.2f, 1.5f, 1f), new Vector3(4.4f, 1.5f, 1f), new Vector3(6.6f, 0.55f, 0.55f), new Vector3(7.9f, 0.55f, 0.55f) };
        static float Thrust(float time)
        {
            time = Mathf.Repeat(time, 10.5f);
            float h = 0f;
            foreach (Vector3 b in Beat)
            {
                float x = time - b.x;
                if (x < -0.18f || x > b.y + 0.5f) continue;
                // Down a little first, up hard, held, and let go.
                h = x < 0f ? -0.1f * Mathf.Sin((x + 0.18f) / 0.18f * Mathf.PI) : b.z * (Ease(0f, 0.22f, x) - Ease(b.y - 0.1f, b.y + 0.42f, x));
            }
            return h;
        }

        /// <summary>Colonnades that have come down: wedged across the gorge overhead, leaning on the terraces, lying in the bed.</summary>
        void Fallen()
        {
            // Lying across: the columns run along x, packed in the plane of y and z.
            Mesh[] Log(int kind, float from, float to, int fat)
            {
                float Top(int q, int r)
                {
                    float d = Columns.At(1f, q, r).magnitude / Root3;
                    return d > fat + 0.2f || (d > fat - 0.6f && Hash(q + kind, r * 3) < 0.35f) ? float.NaN : to - 7f * Hash(q * 5 + kind, r * 3) - 2f * d;
                }
                var k = new Columns(4, 1.25f, 4.2f, from, 60 + kind, p => new Vector3(p.y, p.x, p.z));
                k.Fill(-4, 4, -5, 5, Top, (q, r) => Tone(q, r, kind));
                return Done(k.Kits, "fallen-colonnade");
            }
            Mesh[] whole = Log(0, -36f, 38f, 2), left = Log(1, -38f, -3f, 2), right = Log(2, -38f, -6f, 2);
            for (int i = 0; i < 3; i++)
            {
                Transform t = Node("Column Bridge", Vector3.zero);
                var one = Dressed("Fallen", i == 1 ? left : whole, rock);
                one.SetParent(t, false);
                if (i == 1)
                {
                    // It broke in the middle: two stubs reach for each other.
                    one.localRotation = Quaternion.Euler(0f, 0f, -5f);
                    Transform two = Dressed("Fallen", right, rock);
                    two.SetParent(t, false);
                    two.localRotation = Quaternion.Euler(4f, 180f, -7f);
                }
                t.localRotation = Quaternion.Euler(0f, i * 23f - 20f, i == 0 ? 7f : i == 1 ? 0f : -8f);
                Aim(Stream(t, new Vector3(0f, 21f, Back + Span * (0.16f + i * 0.33f))));
            }
            Mesh[] lean = Bundle(1.3f, 2, -4f, 27f, 7f, 2.6f, 71), drums = Bundle(1.5f, 1, -7f, 6f, 4f, 2.2f, 72);
            for (int i = 0; i < 8; i++)
            {
                int s = i % 2 == 0 ? 1 : -1;
                Transform t = Dressed("Leaning Columns", lean, rock);
                t.localRotation = Quaternion.Euler(i * 31f % 40f - 20f, i * 60f, 0f);
                t.localRotation = Quaternion.Euler(0f, 0f, -s * (24f + i * 7f % 16f)) * t.localRotation;
                Aim(Stream(t, new Vector3(s * 20.5f, -15f, Back + (i + 0.2f) * Span / 8f)));
            }
            for (int i = 0; i < 9; i++)
            {
                Transform t = Dressed("Fallen Drums", drums, rock);
                t.localRotation = Quaternion.Euler(88f - i * 5f % 14f, i * 67f, 0f);
                Aim(Stream(t, new Vector3(8f * Mathf.Sin(i * 2.4f), -21.5f, Back + (i + 0.6f) * Span / 9f)));
            }
        }

        /// <summary>More of the same country, standing up out of the haze to either side.</summary>
        void Stacks()
        {
            Mesh[][] made = { Bundle(3.4f, 3, -60f, 34f, 26f, 8f, 81), Bundle(3f, 4, -60f, 22f, 30f, 7f, 82), Bundle(4f, 2, -60f, 50f, 20f, 9f, 83) };
            for (int i = 0; i < 16; i++)
            {
                Transform t = Dressed("Stack", made[i % 3], rock);
                t.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
                Stream(t, new Vector3((i % 2 == 0 ? -1f : 1f) * (76f + i * 11f % 38f), -4f + 9f * Mathf.Sin(i * 1.3f), Back + (i + 0.5f) * Span / 16f));
            }
        }

        /// <summary>Mist lying on the terraces, between one rank and the next, and along the bed: it parts what is near from what is far.</summary>
        void Between()
        {
            Material cloud = Look.Cloud(Color.white, false);
            for (int i = 0; i < Lying; i++)
            {
                bool bed = i % 4 == 0;
                float wide = bed ? 15f : Random.Range(8f, 13f), side = i % 2 == 0 ? 1f : -1f;
                lying.Add(Stream("Mist", Look.CloudCard(i), cloud, new Vector3(bed ? 5f * Mathf.Sin(i) : (i / 2 % 2 == 0 ? 1f : -1f) * Random.Range(24f, 34f), bed ? -19f : Random.Range(-7f, 5f), Back + (i + 0.5f) * Span / Lying), Vector3.zero, new Vector3(wide * side, wide * 0.42f, 1f)));
            }
        }

        void WindSeen()
        {
            Material thread = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.45f) * 0.95f);
            Mesh sliver = MeshKit.Octa(1f, 1f, 1f);
            for (int i = 0; i < Streaks; i++)
            {
                float length = Random.Range(2.5f, 6.5f);
                streaks.Add(Stream("Wind", sliver, thread, new Vector3(Random.Range(-46f, 46f), Random.Range(15f, 34f), AnyZ), new Vector3(0f, 0f, Random.Range(-5f, 3f)), new Vector3(length, 0.035f, 0.035f)));
                streakLong.Add(length);
            }
            Material scud = Look.Cloud(Color.white, false);
            for (int i = 0; i < Scuds; i++)
            {
                float size = Random.Range(7f, 12f);
                scuds.Add(Stream("Scud", Look.CloudCard(i), scud, new Vector3(Random.Range(-60f, 60f), Random.Range(23f, 36f), AnyZ), Vector3.zero, new Vector3(size * 2f, size * 0.6f, 1f)));
            }
        }

        static float Crest(float x)
        {
            float G(float at, float wide) => Mathf.Exp(-(x - at) * (x - at) / (wide * wide));
            return 14f + 44f * G(-9f, 13f) + 25f * G(24f, 9f) + 17f * G(-41f, 8f) + 9f * G(48f, 7f) - Mathf.Abs(x) * 0.18f;
        }

        /// <summary>The Great Organ: a cliff of pipes a hundred high, lit rose from one side, its feet lost in the haze.</summary>
        Transform GreatOrgan()
        {
            // By side: turned from the light, facing you, turned to it; each paler toward its foot. Then the broken tops.
            Func<Theme, Color>[] face = { t => Color.Lerp(t.Rock * 0.32f, t.Fog, 0.25f), t => Color.Lerp(t.Rock, t.Accent, 0.12f) * 0.62f, t => Color.Lerp(t.Rock, t.Accent, 0.6f) * 0.85f };
            var mats = new Material[10];
            for (int i = 0; i < 9; i++)
            {
                Func<Theme, Color> mix = face[i % 3];
                float lost = i / 3 * 0.38f;
                mats[i] = Distant(t => Color.Lerp(mix(t), t.Fog * 1.1f, lost));
            }
            mats[9] = Distant(t => Color.Lerp(t.Accent, Color.white, 0.1f) * 1.05f);
            var kit = new MeshKit[mats.Length];
            for (int i = 0; i < kit.Length; i++) kit[i] = new MeshKit();
            const float wide = 2.3f, foot = -60f;
            for (int rank = 0; rank < 4; rank++)
                for (int i = -19; i <= 19; i++)
                {
                    float x = (i * 1.5f + (rank % 2) * 0.75f) * wide, z = -rank * wide * 1.7f + (i & 1) * wide * 0.87f, way = Hash(i, rank) * 6f;
                    float top = Crest(x) - rank * (9f + 5f * Hash(i / 3, rank + 5)) - 5f * Hash(i * 3, rank * 7);
                    Vector3 P(int k, float y, float w) { float a = (k + 3) * Tunnel.TwoPi / 6f; return new Vector3(x + Mathf.Cos(a) * wide * w, y, z + Mathf.Sin(a) * wide * w); }
                    float Lean(int k) => Mathf.Cos(k * 1.05f + way) * 0.9f;
                    float y1 = top, w1 = 0.95f;
                    for (int d = 0; y1 > foot; d++)
                    {
                        float y0 = y1 - 9f - 7f * Hash(i + d * 5, rank);
                        int band = y1 > 6f ? 0 : y1 > -14f ? 1 : 2;
                        for (int k = 0; k < 3; k++)
                            kit[band * 3 + k].Quad(P(k, y1 + (d == 0 ? Lean(k) : 0f), w1), P(k + 1, y1 + (d == 0 ? Lean(k + 1) : 0f), w1), P(k + 1, y0, 1f), P(k, y0, 1f), Vector3.back);
                        y1 = y0; w1 = 0.94f;
                    }
                    // Seen from below, only a sliver of the broken top shows: the light on its back edge.
                    for (int k = 0; k < 3; k++) kit[9].Quad(P(k, top + Lean(k), 0.95f), P(k + 1, top + Lean(k + 1), 0.95f), P(k + 1, top + Lean(k + 1) + 0.35f, 0.9f), P(k, top + Lean(k) + 0.35f, 0.9f), Vector3.back);
                }
            organ = Node("Great Organ", Vector3.zero);
            for (int i = 0; i < kit.Length; i++) Part(organ, "Pipes", kit[i].Build("great-organ"), mats[i], Vector3.zero, Vector3.zero, Vector3.one);

            // The wind tears cloud off its crown.
            plume = Node("Plume", Vector3.zero);
            Material torn = Look.Cloud(Color.white, false);
            for (int i = 0; i < Torn; i++) this.torn[i] = Part(plume, "Cloud", Look.CloudCard(i), torn, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
            return organ;
        }

        void BlowGorge(float dt)
        {
            for (int i = 0; i < ranks.Count; i++) ranks[i].Pos.y = rankY[i] + 5.5f * Thrust(Clock - i * 0.24f);
            for (int i = 0; i < streaks.Count; i++)
            {
                Item it = streaks[i];
                it.Pos.x += Wind * (1f + 0.4f * Hash(i, 3)) * dt;
                if (it.Pos.x > 46f) { it.Pos.x -= 92f; it.Pos.y = Random.Range(15f, 34f); }
                it.T.localScale = new Vector3(streakLong[i] * Mathf.Cos(it.Pos.x / 46f * Mathf.PI * 0.5f), 0.035f, 0.035f);     // drawn out of nothing, and back into it
            }
            mist ??= new MaterialPropertyBlock();
            for (int i = 0; i < scuds.Count; i++)
            {
                Item it = scuds[i];
                it.Pos.x += Wind * 0.42f * dt;
                if (it.Pos.x > 60f) it.Pos.x -= 120f;
                Mist(it.T.GetComponent<MeshRenderer>(), scudding, 0.3f * Mathf.Cos(it.Pos.x / 60f * Mathf.PI * 0.5f) * Ease(-8f, 24f, it.Pos.z) * (1f - Ease(110f, 170f, it.Pos.z)));
            }
            Color fog = RenderSettings.fogColor;
            RenderSettings.fogColor = Color.Lerp(fog, Color.Lerp(fog, ground[0].Seen.Accent, 0.13f) * 1.15f, Share(ground[0]));
            for (int i = 0; i < lying.Count; i++)
            {
                float z = lying[i].Pos.z;
                Mist(lying[i].T.GetComponent<MeshRenderer>(), resting, (0.4f + 0.08f * Mathf.Sin(Clock * 0.5f + i * 1.7f)) * Ease(-6f, 22f, z) * (1f - Ease(100f, 160f, z)));
            }
            Shore();
            float seen = Marked == ground[0] ? Sight(ground[0]) : 0f;
            if (plume.gameObject.activeSelf != seen > 0f) plume.gameObject.SetActive(seen > 0f);
            if (seen <= 0f) return;
            plume.localPosition = organ.localPosition;
            for (int i = 0; i < Torn; i++)
            {
                float u = Mathf.Repeat(Clock * 0.055f + i / (float)Torn, 1f), from = i % 3 == 0 ? 22f : i % 3 == 1 ? -9f : -14f, size = Mathf.Lerp(4f, 15f, u);
                Transform t = torn[i].transform;
                t.localPosition = new Vector3(from + 46f * u, Crest(from) - 3f + 7f * u + 2f * Mathf.Sin(i * 2f), -11f - i * 0.2f);
                t.localScale = new Vector3(size * 1.7f, size * 0.7f, 1f);
                Mist(torn[i], tearing, 0.62f * seen * Mathf.Sin(u * Mathf.PI));
            }
        }

        void Mist(MeshRenderer r, Color c, float how)
        {
            c.a = how;
            mist.Clear();
            mist.SetColor(BaseId, c);
            r.SetPropertyBlock(mist);
        }

        // ---------------------------------------------------------------- 47: the shaft

        const int Tiers = 10, Ledges = 4, GoutCount = 60, EmberCount = 80;
        const float Ends = 150f, Tier = Span / Tiers, Half = Tier * 0.5f, Ledge = Tier / Ledges;
        const float Rim = 29.5f, StepIn = 3.4f, Bite = 1.7f;            // the shaft at a tier's head, how far each ledge comes in, the lava's bed
        static readonly float[] Channels = { 0.35f, 1.5f, 2.65f, 3.8f, 5.15f };

        Material glowing;
        readonly List<Item> gouts = new List<Item>();
        readonly List<int> goutIn = new List<int>();
        readonly List<Item> tiers = new List<Item>();
        readonly List<MeshRenderer> tierLight = new List<MeshRenderer>();

        // Whatever has fire under its skin, the light in its cracks, and whose colours it takes.
        readonly List<(Material Skin, Func<Theme, Color> Light, District Home)> burning = new List<(Material, Func<Theme, Color>, District)>();
        Material Burning(Func<Theme, Color> mix, float emission, float tile, Func<Theme, Color> light)
        {
            Material m = Solid(mix, emission, Surface.Molten, tile);
            burning.Add((m, light, Making));
            return m;
        }

        /// <summary>Black glass and lava, for whichever district is being made: two sorts of side, the ledges, scorched stone, the streams, their hot veins.</summary>
        Material[] Glass()
        {
            glowing ??= Look.Halo(Color.white, 0.4f);
            return new[]
            {
                Solid(t => t.Rock * 0.42f, 0.2f, Surface.Ice, 14f),
                Solid(t => Color.Lerp(t.Rock, t.Accent, 0.05f) * 0.6f, 0.2f, Surface.Ice, 11f),
                Solid(t => Color.Lerp(t.Rock, t.Accent, 0.13f) * 0.52f, 0.25f, Surface.Ice, 9f),       // the ledges, which the glow from below catches
                Burning(t => Color.Lerp(t.Rock, t.Accent, 0.15f) * 0.55f, 0.1f, 7f, t => t.Accent * 1.5f),
                Burning(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.5f, 0.5f, 3.6f, t => Color.Lerp(t.Accent, new Color(1f, 0.62f, 0.2f), 0.4f) * 2.1f),
                Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.72f, 0.3f), 0.55f) * 1.35f),
            };
        }

        void Embers(int count)
        {
            Material ember = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.7f, 0.25f), 0.35f) * 1.5f);
            for (int i = 0; i < count; i++)
                Stream("Ember", MeshKit.Octa(0.05f, 0.05f, 0.5f), ember, Around(AnyAngle, Random.Range(12.6f, 24f), AnyZ), Vector3.zero, Vector3.one * Random.Range(0.6f, 1.5f), default, Random.Range(1.3f, 2f));
        }

        static float FromChannel(float angle)
        {
            float best = 9f;
            foreach (float c in Channels) best = Mathf.Min(best, Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, c * Mathf.Rad2Deg)) * Mathf.Deg2Rad);
            return best;
        }

        /// <summary>How far out the lava runs, at a depth in a tier (-Half to Half).</summary>
        static float RunsAt(float z)
        {
            float step = Mathf.Clamp((z + Half) / Ledge, 0f, Ledges - 0.001f);
            int k = (int)step;
            float here = Rim - (k + 1) * StepIn - Bite, before = k == 0 ? Rim - Ledges * StepIn - Bite : here + StepIn;
            return Mathf.Lerp(before, here, Ease(0f, k == 0 ? 0.9f : 0.12f, step - k));
        }

        async void Shaft()
        {
            Material[] glass = Glass();
            Mesh[][] made = { TierOf(0), TierOf(1), TierOf(2) };
            Mesh[] thrown = { Glowing(0), Glowing(1), Glowing(2) };
            for (int i = 0; i < Tiers; i++)
            {
                await Slices.Breath;
                int kind = i % 3 == 0 && i > 5 ? 1 : i % 3;
                Transform t = Dressed("Shaft", made[kind], glass);
                tierLight.Add(Part(t, "Lava Light", thrown[kind], glowing, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>());
                Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Tier)));
                it.Restless = true;         // else its shape a turn beyond would stand across the melt
                tiers.Add(it);
            }

            // Swells of brighter melt ride the streams down, a little faster than you fall.
            for (int i = 0; i < GoutCount; i++)
            {
                await Slices.Breath;
                gouts.Add(Stream("Swell", Look.HaloCard, glowing, new Vector3(0f, 0f, AnyZ), Vector3.zero, new Vector3(Random.Range(1.6f, 2.6f), Random.Range(5f, 9f), 1f), default, -Random.Range(0.12f, 0.42f)));
                goutIn.Add(i % Channels.Length);
            }
            Embers(EmberCount);
        }

        static Mesh[] TierOf(int kind)
        {
            const float size = 1.5f;
            float Top(int q, int r)
            {
                Vector2 c = Columns.At(size, q, r);
                float far = c.magnitude, angle = Mathf.Atan2(c.y, c.x), wild = Ease(0.12f, 0.4f, FromChannel(angle));
                if (far < Rim - Ledges * StepIn + 0.35f) return float.NaN;
                if (far > Rim + 2.5f) return Closed;
                // Wander: between the lava's beds the ledges come and go.
                float wander = 1.7f * Mathf.Sin(angle * 3f + kind * 2f) + 1.2f * Mathf.Sin(angle * 7f + kind * 4f);
                int k = Mathf.Clamp(Mathf.FloorToInt((Rim - far + wander * wild) / StepIn), 0, Ledges - 1);
                float jut = Hash(q * 3 + kind, r * 5) < 0.12f ? 2.8f : 0f;
                return Half - k * Ledge + wild * (1.5f * Hash(q + kind * 5, r * 3) - 0.6f + jut);
            }
            // Down is ahead: the columns' tops face you.
            var k = new Columns(6, size, 2.6f, -Half - 0.4f, kind + 90, p => new Vector3(p.x, p.z, -p.y));
            k.Fill(-14, 14, -24, 24, (q, r) => Top(q, r), (q, r) =>
            {
                Vector2 c = Columns.At(size, q, r);
                if (c.magnitude > Rim + 2.5f) return Skip;
                if (FromChannel(Mathf.Atan2(c.y, c.x)) * c.magnitude < 2.5f) return new Vector2Int(3, 3);
                float h = Hash(q * 5 + kind, r * 3);
                return new Vector2Int(h < 0.7f ? 0 : 1, h < 0.8f ? 2 : 1);
            });

            for (int n = 0; n < Channels.Length; n++)
            {
                // The banks: crust the stream has thrown up on either side of itself.
                float a = Channels[n];
                List<Vector4> line = Course(n, kind);
                for (int i = 0; i + 1 < line.Count; i++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 B(int at, float side, float lift) => Bed(a, line[at], s * (side + 0.22f * Hash(at + n * 9, kind + s)), lift * (0.7f + 0.6f * Hash(at, n + kind * 3 + s)));
                        float fade = i > line.Count - 14 ? 0f : 1f;
                        if (fade == 0f) continue;
                        Vector3 o = -new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) + Vector3.back * 0.6f;
                        k.Kits[3].Quad(B(i, 0.86f, 0.02f), B(i, 1.12f, 0.42f), B(i + 1, 1.12f, 0.42f), B(i + 1, 0.86f, 0.02f), o);
                        k.Kits[3].Quad(B(i, 1.12f, 0.42f), B(i, 1.6f, -0.5f), B(i + 1, 1.6f, -0.5f), B(i + 1, 1.12f, 0.42f), o);
                    }
                // The stream itself, rounded and skinned over.
                const int lanes = 6;
                for (int i = 0; i + 1 < line.Count; i++)
                    for (int e = 0; e < lanes; e++)
                    {
                        float u = e * 2f / lanes - 1f, w = (e + 1) * 2f / lanes - 1f;
                        float L(float x) => 0.36f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)) - 0.04f;
                        k.Kits[4].Quad(Bed(a, line[i], u, L(u)), Bed(a, line[i], w, L(w)), Bed(a, line[i + 1], w, L(w)), Bed(a, line[i + 1], u, L(u)), -new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) + Vector3.back * 0.5f);
                    }
                // Where the skin has parted: a hot vein, now left, now right, closing to a point at both ends.
                for (int v = 0; v < 5; v++)
                {
                    int from = (int)((v + 0.5f * Hash(v, n + kind)) * line.Count / 5f), to = Mathf.Min(line.Count - 2, from + 5 + (int)(7f * Hash(v + 3, n * 2 + kind)));
                    float off = 0.8f * Hash(v * 3, n + kind * 5) - 0.4f;
                    for (int i = from; i < to; i++)
                    {
                        float W(int at) => 0.13f * Mathf.Sin((at - from) / (float)(to - from) * Mathf.PI);
                        float U(int at) => off + 0.16f * Mathf.Sin(at * 0.55f + v * 2f + n);
                        k.Kits[5].Quad(Bed(a, line[i], U(i) - W(i), 0.37f), Bed(a, line[i], U(i) + W(i), 0.37f), Bed(a, line[i + 1], U(i + 1) + W(i + 1), 0.37f), Bed(a, line[i + 1], U(i + 1) - W(i + 1), 0.37f), -new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) + Vector3.back * 0.5f);
                    }
                }
            }
            return Done(k.Kits, "shaft");
        }

        /// <summary>One stream's course through a tier, finely cut: how far down, how far out, its half width, how far it strays sideways.</summary>
        static List<Vector4> Course(int n, int kind)
        {
            var turn = new List<Vector3>();
            float w = 0.7f + 0.4f * Hash(n, kind);
            for (int j = 0; j < Ledges; j++)
            {
                float z = -Half + j * Ledge, r = Rim - (j + 1) * StepIn - Bite;
                if (j == 0) turn.Add(new Vector3(z - 0.35f, r + 2.5f, w * 0.7f));
                else turn.Add(new Vector3(z - 0.4f, r + StepIn * 0.5f, w * 1.7f));
                turn.Add(new Vector3(z - 0.3f, r + 0.35f, w * 1.5f));
                turn.Add(new Vector3(z + 0.8f, r, w * 1.1f));
                turn.Add(new Vector3(z + Ledge * 0.6f, r + 0.1f, w * 0.85f));
                if (j < Ledges - 1) turn.Add(new Vector3(z + Ledge - 0.5f, r + 0.1f, w * 1.1f));
            }
            float last = Rim - Ledges * StepIn - Bite;
            turn.Add(new Vector3(Half + 1.5f, last, w * 0.6f));
            turn.Add(new Vector3(Half + 6f, last + 0.6f, 0.02f));
            var line = new List<Vector4>();
            const int fine = 4;
            for (int i = 0; i + 1 < turn.Count; i++)
                for (int f = 0; f < fine; f++)
                {
                    float u = f / (float)fine;
                    Vector3 p = Vector3.Lerp(turn[i], turn[i + 1], u);
                    float wide = Mathf.Lerp(turn[i].z, turn[i + 1].z, Mathf.SmoothStep(0f, 1f, u));
                    line.Add(new Vector4(p.x, p.y, wide, 0.55f * Mathf.Sin(p.x / Tier * Tunnel.TwoPi * 2f + n * 1.7f) + 0.2f * Mathf.Sin(p.x * 1.3f + n)));
                }
            Vector3 end = turn[turn.Count - 1];
            line.Add(new Vector4(end.x, end.y, end.z, line[line.Count - 1].w));
            return line;
        }

        /// <summary>A point on a stream: across it, -1 to 1 from bank to bank, and so far up off its bed toward you.</summary>
        static Vector3 Bed(float angle, Vector4 p, float across, float lift)
        {
            Vector3 outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f), side = new Vector3(-outward.y, outward.x, 0f);
            return outward * (p.y - lift) + side * (across * p.z + p.w) + Vector3.forward * (p.x - lift * 0.5f);
        }

        /// <summary>The light a tier's streams throw on the stone beside them: brightest on the stream and gone before it has an edge.</summary>
        static Mesh Glowing(int kind)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            float[] across = { -3.4f, -1.5f, 0f, 1.5f, 3.4f }, bright = { 0f, 0.42f, 1f, 0.42f, 0f };
            for (int n = 0; n < Channels.Length; n++)
            {
                List<Vector4> line = Course(n, kind);
                for (int i = 0; i < line.Count; i++)
                {
                    float ends = Mathf.Min(1f, Mathf.Min(i, line.Count - 1 - i) / 6f);
                    Vector4 p = line[i];
                    p.z = Mathf.Max(p.z, 0.7f);
                    for (int k = 0; k < 5; k++) { v.Add(Bed(Channels[n], p, across[k], 0.5f)); float g = bright[k] * ends; c.Add(new Color(g, g, g, g)); }
                    if (i == 0) continue;
                    int at = v.Count - 10;
                    for (int k = 0; k < 4; k++) t.AddRange(new[] { at + k, at + k + 1, at + k + 6, at + k, at + k + 6, at + k + 5 });
                }
            }
            var uv = new Vector2[v.Count];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f);
            // Seen from inside the shaft only.
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], d = v[t[i + 2]], mid = a + b + d;
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), new Vector3(-mid.x, -mid.y, 0f)) < 0f) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            var m = new Mesh { name = "lava-glow" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The Bottom: a lake of melt far below, boiling in six-sided cells, white at the heart and crusted at the rim.</summary>
        Transform Melt(float from, float to)
        {
            var lake = new Lake { Of = Making, T = Node("The Bottom", Vector3.zero), From = from, To = to };
            lakes.Add(lake);
            Material[] heat =
            {
                Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.96f, 0.84f), 0.7f) * 1.5f),
                Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.82f, 0.42f), 0.5f) * 1.05f),
                Distant(t => t.Accent * 0.85f),
                Distant(t => Color.Lerp(t.Accent, new Color(0.35f, 0.02f, 0f), 0.6f) * 0.7f),
                Distant(t => Color.Lerp(t.Rock, new Color(0.3f, 0.03f, 0.01f), 0.6f) * 0.5f),
            };
            const float size = 0.078f;
            var kits = new MeshKit[heat.Length, 2];
            var seams = new MeshKit[heat.Length];
            for (int q = -11; q <= 11; q++)
                for (int r = -18; r <= 18; r++)
                {
                    Vector2 c = Columns.At(size, q, r);
                    float far = c.magnitude, a = Mathf.Atan2(c.y, c.x);
                    // No rim: toward the shore the seams cool through red to nothing, and the last cells go out one by one.
                    float shore = far + 0.05f * Mathf.Sin(a * 5f) + 0.09f * (Hash(q * 7, r * 3) - 0.5f);
                    if (shore > 1f) continue;
                    int seam = shore < 0.5f ? 0 : shore < 0.66f ? 1 : shore < 0.78f ? 2 : shore < 0.89f ? 3 : 4;
                    MeshKit between = seams[seam] ??= new MeshKit();
                    for (int s = 0; s < 6; s++)
                    {
                        float a0 = s * Tunnel.TwoPi / 6f, a1 = (s + 1) * Tunnel.TwoPi / 6f;
                        between.Tri(new Vector3(c.x, c.y, 0.03f), new Vector3(c.x + Mathf.Cos(a0) * size, c.y + Mathf.Sin(a0) * size, 0.03f), new Vector3(c.x + Mathf.Cos(a1) * size, c.y + Mathf.Sin(a1) * size, 0.03f), Vector3.back);
                    }
                    float cool = 0.9f + far * 3.3f + 0.7f * Mathf.Sin(a * 3f + far * 6f) + 1.4f * (Hash(q, r) - 0.5f);
                    int h = Mathf.Clamp(Mathf.FloorToInt(cool), 0, heat.Length - 1), odd = (q * 2 + r) & 1;
                    MeshKit k = kits[h, odd] ??= new MeshKit();
                    Vector3 mid = new Vector3(c.x, c.y, -0.012f);
                    for (int s = 0; s < 6; s++)
                    {
                        float a0 = s * Tunnel.TwoPi / 6f, a1 = (s + 1) * Tunnel.TwoPi / 6f, w = size * (0.86f + 0.07f * Hash(q * 3, r + 5));
                        k.Tri(mid, new Vector3(c.x + Mathf.Cos(a0) * w, c.y + Mathf.Sin(a0) * w, 0f), new Vector3(c.x + Mathf.Cos(a1) * w, c.y + Mathf.Sin(a1) * w, 0f), Vector3.back);
                    }
                }
            for (int h = 0; h < heat.Length; h++)
                for (int odd = 0; odd < 2; odd++)
                    if (kits[h, odd] != null) lake.Cells.Add(Part(lake.T, "Cells", kits[h, odd].Build("melt"), heat[h], Vector3.zero, Vector3.zero, Vector3.one));
            for (int h = 0; h < heat.Length; h++) if (seams[h] != null) Part(lake.T, "Seams", seams[h].Build("melt-seams"), heat[h], Vector3.zero, Vector3.zero, Vector3.one);
            lake.Glare = Node("Glare", Vector3.zero);
            lake.Light = Part(lake.Glare, "Glare", Look.HaloCard, glowing, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
            return lake.T;
        }

        /// <summary>The melt as one district sees it: how large it lies there as the stage opens, and how large it grows.</summary>
        sealed class Lake { public District Of; public Transform T, Glare; public MeshRenderer Light; public float From, To; public readonly List<Transform> Cells = new List<Transform>(); }
        readonly List<Lake> lakes = new List<Lake>();

        /// <summary>Light is added on top of the distance veil, so it has to come up by itself as it nears.</summary>
        void Glimmer(MeshRenderer r, float z)
        {
            Color c = pit[0].Seen.Accent * (0.36f * (1f - Ease(70f, 135f, z)));
            c.a = 1f;
            mist.Clear();
            mist.SetColor(BaseId, c);
            r.SetPropertyBlock(mist);
        }

        void RunShaft(float speed)
        {
            foreach (Item it in tiers)
            {
                // The shaft ends at the melt: a tier's shape gathers a little way behind it, and never far beyond.
                bool here = it.Pos.z < Ends && Shows(it.Home, it.Pos.z);
                if (it.T.gameObject.activeSelf == here) continue;
                it.T.gameObject.SetActive(here);
                it.Born = Time.time;
            }
            mist ??= new MaterialPropertyBlock();
            for (int i = 0; i < tierLight.Count; i++) Glimmer(tierLight[i], tiers[i].Pos.z);
            for (int i = 0; i < gouts.Count; i++)
            {
                Glimmer(gouts[i].T.GetComponent<MeshRenderer>(), gouts[i].Pos.z);
                Item it = gouts[i];
                float local = Mathf.Repeat(it.Pos.z - tiers[0].Pos.z + Half, Tier) - Half, a = Channels[goutIn[i]], r = RunsAt(local) - 0.55f;
                it.Pos.x = Mathf.Cos(a) * r;
                it.Pos.y = Mathf.Sin(a) * r;
                it.T.localRotation = Quaternion.LookRotation(new Vector3(it.Pos.x, it.Pos.y, 0f), Heading(it.Pos.z));
            }
            Falling(speed);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, pit[0].Seen.Accent, 0.1f);        // the melt's light, far down
            foreach (Lake l in lakes)
            {
                float how = Marked == l.Of ? Sight(l.Of) : 0f;
                if (l.Glare.gameObject.activeSelf != how > 0f) l.Glare.gameObject.SetActive(how > 0f);
                if (Marked != l.Of) continue;
                // It lies in the last of the shaft that can be seen, however that has turned, and grows for as long as you fall.
                const float seen = Ends;
                Vector3 eye = new Vector3(0f, 0f, Tunnel.CameraZ), end = Rail.Bend(seen) + new Vector3(0f, 0f, seen);
                l.T.localPosition = Vector3.Lerp(eye, end, (FarOff - eye.z) / (seen - eye.z));
                float size = Mathf.Lerp(l.From, l.To, 1f - Mathf.Exp(-Clock / 110f));
                l.T.localScale = Vector3.one * size;
                l.T.localRotation = Quaternion.Euler(0f, 0f, Clock * 1.2f);
                // Neighbouring cells well up in turn.
                for (int i = 0; i < l.Cells.Count; i++) l.Cells[i].localPosition = new Vector3(0f, 0f, -0.02f - 0.02f * Mathf.Sin(Clock * 0.9f + i * 1.9f));
                l.Glare.localPosition = l.T.localPosition + Vector3.back * 2f;
                l.Glare.localScale = Vector3.one * (size * (2.7f + 0.06f * Mathf.Sin(Clock * 1.7f)));
                Look.Fade(l.Light, l.Of.Seen.Accent * (0.24f * how), Color.black, 0.999f);
            }
        }

        protected override void Live(float dt, float speed)
        {
            foreach (Veil v in veils) v.Show(Marked == v.Of, Sight(v.Of));
            if (falling) RunShaft(speed);
            else BlowGorge(dt);
        }
    }
}
