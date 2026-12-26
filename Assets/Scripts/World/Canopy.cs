using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The roof of the jungle (RSG-T225, stage 49), flown just above its leaves. Trunks as thick as towers stand up out of a sea
    /// of crowns, ridged, buttressed and hung with shelves of fungus, and branches as broad as runways join them: two run
    /// beside the way, others cross over and under it, with the survivors' lamps, awnings and rope rails along them. A low sun
    /// comes in from the left through green haze, so everything has one gold side and one dark. Far ahead stands the First
    /// Tree, as wide as a city and lit like one, its crown lost above and a river falling off one limb. All of it sways on one
    /// slow wind, turning about the rail itself, so nothing comes nearer to it however far it leans. This is
    /// the first of the stage's districts; the Understory and the Burn follow it (RSG-T253).
    /// </summary>
    public sealed partial class Canopy : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<Canopy>(Scenery.Canopy, new Biome
        {
            FogStart = 34f, FogEnd = 158f, Natural = Kin.Rock, Beams = Kin.Rock, Room = 13f,
            Round = new Surrounds.Place { Banks = 40, Thick = 0.3f, Size = 30f, Tint = 0.2f, Pale = 0.14f, From = 185f, To = 355f }
        });

        const float Period = Span * 0.5f;
        const int Rows = 28, Rank = 14, Trunks = 12, Crossings = 6, FarTones = 6;
        static readonly Vector3 Sun = new Vector3(-0.9f, 0.38f, -0.2f).normalized;
        static readonly Vector2 RoadLeft = new Vector2(-21f, -9.5f), RoadRight = new Vector2(22.5f, 4.5f);

        /// <summary>Faces sorted into materials by which way they look: the sun's side, the dark side, and what grows on top.</summary>
        sealed class Faces
        {
            readonly MeshKit[] kits;
            readonly System.Func<Vector3, int> pick;
            public Faces(int tones, System.Func<Vector3, int> pick) { kits = new MeshKit[tones]; this.pick = pick; }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-9f) return;
                if (Vector3.Dot(n, outward) < 0f) n = -n;
                Put(pick(n.normalized), a, b, c, outward);
            }
            void Put(int tone, Vector3 a, Vector3 b, Vector3 c, Vector3 outward) => (kits[tone] ?? (kits[tone] = new MeshKit())).Tri(a, b, c, outward);

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
            {
                // Both halves take one tone, or the diagonal shows.
                Vector3 n = Vector3.Cross(c - a, d - b), outward = (a + b + c + d) * 0.25f - inside;
                if (n.sqrMagnitude < 1e-9f) return;
                if (Vector3.Dot(n, outward) < 0f) n = -n;
                int tone = pick(n.normalized);
                Put(tone, a, b, c, n);
                Put(tone, a, c, d, n);
            }

            /// <summary>A limb through the points, its bark in ridges; flat below 1 makes it broader than it is deep.</summary>
            public void Limb(IList<Vector3> p, IList<float> r, int sides, float ridge, float flat = 1f)
            {
                int n = p.Count;
                var ring = new Vector3[n, sides];
                for (int i = 0; i < n; i++)
                {
                    Vector3 along = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                    Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.8f ? Vector3.forward : Vector3.up).normalized, up = Vector3.Cross(side, along).normalized;
                    for (int k = 0; k < sides; k++)
                    {
                        float a = k * Tunnel.TwoPi / sides, bark = 1f + ridge * (k % 2 == 0 ? 0.5f : -0.5f) + ridge * 0.8f * (Hash(k * 7 + i, sides) - 0.5f);
                        ring[i, k] = p[i] + (side * Mathf.Cos(a) + up * (Mathf.Sin(a) * flat)) * (r[i] * bark);
                    }
                }
                for (int i = 0; i + 1 < n; i++)
                    for (int k = 0; k < sides; k++)
                    {
                        int m = (k + 1) % sides;
                        Quad(ring[i, k], ring[i, m], ring[i + 1, m], ring[i + 1, k], (p[i] + p[i + 1]) * 0.5f);
                    }
                for (int k = 0; k < sides; k++) Tri(ring[n - 1, k], ring[n - 1, (k + 1) % sides], p[n - 1], p[n - 1] - p[n - 2]);
            }

            /// <summary>
            /// A crown: small leaves in sprays, laid over each other like shingles on a mass of several rounded boughs, the light coming
            /// through the outer ones and the gaps between them dark.
            /// </summary>
            public void Crown(Vector3 c, Vector3 size, int sprays, float leaf, int around = 9, int down = 5)
            {
                const int boughs = 9, blades = 5;
                var bough = new Vector3[boughs];
                for (int i = 0; i < boughs; i++)
                {
                    float y = 0.95f - 1.3f * (i + 0.5f) / boughs, b = i * 2.39996f + Random.value, w = Mathf.Sqrt(1f - y * y);
                    bough[i] = new Vector3(w * Mathf.Cos(b), y, w * Mathf.Sin(b));
                }
                float Out(Vector3 way)
                {
                    float best = 0f;
                    foreach (Vector3 b in bough) best = Mathf.Max(best, Mathf.Clamp01((Vector3.Dot(way, b) - 0.72f) / 0.28f));
                    return 0.78f + 0.2f * Mathf.Sqrt(best);
                }
                // The dark inside.
                var v = new Vector3[down + 1, around];
                for (int i = 0; i <= down; i++)
                    for (int k = 0; k < around; k++)
                    {
                        float a = i * Mathf.PI / down, b = (k + i % 2 * 0.5f) * Tunnel.TwoPi / around;
                        var way = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                        v[i, k] = c + Vector3.Scale(way * (Out(way) * 0.86f), size);
                    }
                for (int i = 0; i < down; i++)
                    for (int k = 0; k < around; k++)
                    {
                        int m = (k + 1) % around;
                        Vector3 p = v[i, k], q = v[i, m], s = v[i + 1, i % 2 == 0 ? k : m], t = v[i + 1, m], u = v[i, i % 2 == 0 ? m : k];
                        if (i > 0) Put(0, p, q, s, (p + q + s) / 3f - c);
                        if (i < down - 1) Put(0, v[i + 1, k], t, u, (v[i + 1, k] + t + u) / 3f - c);
                    }
                leaf *= 0.62f;
                for (int i = 0; i < sprays; i++)
                {
                    // Spread evenly from the top round to a little below the widest part.
                    float y = 1f - 1.35f * (i + 0.5f) / sprays, b = i * 2.39996f, w = Mathf.Sqrt(1f - y * y);
                    Vector3 way = (new Vector3(w * Mathf.Cos(b), y, w * Mathf.Sin(b)) + Random.insideUnitSphere * 0.14f).normalized;
                    Vector3 at = c + Vector3.Scale(way * Out(way), size), side = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, low = Vector3.Cross(side, way);
                    if (low.y > 0f) low = -low;
                    float grown = leaf * Random.Range(0.75f, 1.2f), turn = Random.Range(-0.5f, 0.5f);
                    for (int k = 0; k < blades; k++)
                    {
                        // A fan hanging down the slope, the middle blade lowest and on top.
                        float a = turn + (k - 2) * 0.62f, layer = Mathf.Abs(k - 2);
                        Vector3 along = (low * Mathf.Cos(a) + side * Mathf.Sin(a) + way * (0.34f - 0.12f * layer)).normalized;
                        Leaf(at - way * (0.1f * layer * grown), along, way, grown * (1.05f - 0.14f * layer), layer > 1.5f ? -1 : 0);
                    }
                }
            }

            /// <summary>One leaf, folded along its rib, broad below the middle and coming to a point; both halves take one tone.</summary>
            void Leaf(Vector3 root, Vector3 along, Vector3 way, float size, int deeper)
            {
                Vector3 across = Vector3.Cross(way, along).normalized, face = Vector3.Cross(along, across).normalized;
                if (Vector3.Dot(face, way) < 0f) face = -face;
                Vector3 tip = root + along * size * 1.5f - way * size * 0.22f, wide = root + along * size * 0.6f - face * size * 0.1f, edge = across * size * 0.36f;
                int tone = Mathf.Clamp(pick((face + way * 0.6f + Random.insideUnitSphere * 0.35f).normalized) + deeper, 0, kits.Length - 1);
                Put(tone, root, tip, wide + edge, way);
                Put(tone, root, tip, wide - edge, way);
            }

            public void On(Transform t, string name, Material[] mats)
            {
                for (int i = 0; i < kits.Length; i++) if (kits[i] != null) MeshKit.Child(t, name, kits[i].Build("canopy " + name), mats[i], Vector3.zero, Vector3.zero);
            }
        }

        sealed class Soft { public Item It; public MeshRenderer R; public float Strength; public bool Gas, Own; }
        sealed class Glider { public Transform Body; public readonly Transform[] Inner = new Transform[2], Outer = new Transform[2]; public Vector3 Home; public float Seed; }
        sealed class Flock { public Item It; public float Way, Height; public readonly List<Glider> Of = new List<Glider>(); }

        readonly List<Item> aimed = new List<Item>(), sea = new List<Item>();
        readonly List<Soft> soft = new List<Soft>();
        readonly List<Flock> flocks = new List<Flock>();
        readonly Transform[] water = new Transform[9];
        Material[] bark, leaf, far;
        Material fungus, plank, cloth, person, pale, lamp, cloud, ray;
        MeshRenderer sunHalo, sunCore, spray;
        District[] run;

        static Faces Bark(bool mossy = true) => new Faces(4, n => mossy && n.y > 0.62f ? 3 : Lit(n) > 0.42f ? 2 : Lit(n) < -0.25f ? 0 : 1);
        static Faces Leaves() => new Faces(4, n => Mathf.Clamp((int)(1.25f + 1.7f * Lit(n) + 0.7f * n.y + Random.Range(-0.55f, 0.55f)), 0, 3));
        static float Lit(Vector3 n) => Vector3.Dot(n, Sun);

        protected override void Raise()
        {
            cloud = Look.Cloud(Color.white, false);
            ray = Look.Halo(Color.white, 1f);
        }

        /// <summary>The colours of everything built with it. Made anew for each district.</summary>
        void Palette()
        {
            Color Green(Theme t) => t.Fog * 1.25f;
            bark = new[]
            {
                Solid(t => Color.Lerp(t.Rock, t.Fog, 0.45f) * 0.4f, 0.1f, Surface.Rock, 9f), Solid(t => Color.Lerp(t.Rock, t.Fog, 0.2f) * 0.55f, 0.12f, Surface.Rock, 9f),
                Solid(t => Color.Lerp(t.Rock, t.Accent, 0.3f) * 0.62f, 0.3f, Surface.Rock, 9f), Solid(t => Color.Lerp(Green(t), t.Accent, 0.13f) * 0.8f, 0.14f, Surface.Hide, 5f)
            };
            leaf = new[]
            {
                Solid(t => Green(t) * 0.36f, 0.08f), Solid(t => Color.Lerp(Green(t), t.Accent, 0.06f), 0.12f),
                Solid(t => Color.Lerp(Green(t), t.Accent, 0.24f) * 1.02f, 0.3f), Solid(t => Color.Lerp(Green(t), t.Accent, 0.5f), 0.55f)      // the sun comes through these
            };
            fungus = Solid(t => Color.Lerp(t.Rock, t.Accent, 0.4f) * 0.75f, 0.22f, Surface.Hide, 3f);
            plank = Solid(t => t.Rock * 0.7f, 0.12f);
            cloth = Solid(t => Color.Lerp(t.Rock, new Color(0.75f, 0.4f, 0.2f), 0.5f) * 0.8f, 0.35f);
            person = Solid(t => Color.Lerp(t.Background, t.Rock, 0.4f), 0.1f);
            pale = Solid(t => Color.Lerp(t.Accent, new Color(0.75f, 0.85f, 0.85f), 0.65f) * 0.6f, 0.3f);
            lamp = Shine(t => Color.Lerp(t.Accent, new Color(1f, 0.62f, 0.25f), 0.65f) * 1.7f);
        }

        async void LeafSea()
        {
            Palette();
            Sea();
            Roads();
            await Slices.Breath;
            for (int i = 0; i < Trunks; i++) Trunk(i);
            await Slices.Breath;
            for (int i = 0; i < Crossings; i++) Crossing(i);
            Air();
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Fliers(i);
        }

        protected override void Dress(Theme t)
        {
            Take(run ??= Course(), t);
            base.Dress(t);
        }

        static Color Gold(Theme t) => Color.Lerp(t.Accent, new Color(1f, 0.68f, 0.3f), 0.55f);
        static Color Mist(Theme t) => Color.Lerp(t.Fog * 1.5f, t.Accent, 0.14f);

        Item Sways(Transform t, float z)
        {
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + z)));
            aimed.Add(it);
            return it;
        }

        // ---------------------------------------------------------------- the sea of leaves

        /// <summary>Ranks of crowns right across, rolling, low under the way and higher off to the sides. Four ranks, used over again.</summary>
        void Sea()
        {
            const int kinds = 4;
            var made = new Mesh[kinds][];
            var with = new Material[kinds][];
            for (int k = 0; k < kinds; k++)
            {
                Transform model = Node("Rank", Vector3.zero);
                Faces f = Leaves();
                for (int i = -5; i <= 5; i++)
                {
                    float x = i * 15.5f + 6f * (Hash(i, k) - 0.5f), wide = 9f + 3.4f * Hash(i, k + 10), high = wide * 0.8f;
                    float top = -17.5f - 4.5f * Hash(i, k + 20) + Mathf.Max(0f, Mathf.Abs(x) - 20f) * 0.14f;
                    f.Crown(new Vector3(x, top - high * 1.06f, 7f * (Hash(i, k + 30) - 0.5f)), new Vector3(wide, high, wide * 0.95f), Mathf.Abs(i) < 4 ? 130 : 70, Mathf.Abs(i) < 4 ? 2.1f : 2.9f);
                }
                f.On(model, "Leaves", leaf);
                var filters = model.GetComponentsInChildren<MeshFilter>();
                made[k] = System.Array.ConvertAll(filters, m => m.sharedMesh);
                with[k] = System.Array.ConvertAll(filters, m => m.GetComponent<MeshRenderer>().sharedMaterial);
                DestroyImmediate(model.gameObject);
            }
            for (int r = 0; r < Rank; r++)
            {
                int k = (r * 3 + r / 4) % kinds;
                Transform t = Node("Leaf Sea", Vector3.zero);
                for (int m = 0; m < made[k].Length; m++) MeshKit.Child(t, "Leaves", made[k][m], with[k][m], Vector3.zero, Vector3.zero);
                sea.Add(Stream(t, new Vector3(r % 2 * 8f - 4f, 0f, Back + (r + 0.5f) * Span / Rank)));
            }
        }

        // ---------------------------------------------------------------- branches beside the way

        static Vector2 RoadAt(int road, float z)
        {
            float u = z / Period * Tunnel.TwoPi;
            return road == 0 ? RoadLeft + new Vector2(2.2f * Mathf.Sin(u + 0.6f), 2f * Mathf.Sin(u * 2f)) : RoadRight + new Vector2(2.4f * Mathf.Sin(u + 2.4f), 2.6f * Mathf.Sin(u + 4f));
        }
        static float RoadWide(int road, float z) => (road == 0 ? 3.5f : 3f) * (1f + 0.14f * Mathf.Sin(z / Period * Tunnel.TwoPi * 3f + road));
        const float RoadDeep = 0.62f;

        /// <summary>Two great limbs that run along with you, worn flat on top and walked on.</summary>
        void Roads()
        {
            const int sides = 14;
            float step = Period / Rows;
            for (int road = 0; road < 2; road++)
            {
                int which = road;
                Loft("Branch Road", Period, Rows, r =>
                {
                    float z = r * step, wide = RoadWide(which, z);
                    Vector2 c = RoadAt(which, z);
                    var p = new Vector2[sides + 1];
                    for (int k = 0; k <= sides; k++)
                    {
                        float a = k % sides * Tunnel.TwoPi / sides, bark = 1f + (k % 2 == 0 ? 0.06f : -0.06f) + 0.09f * (Hash(r * 17 + k % sides, which) - 0.5f);
                        p[k] = c + new Vector2(Mathf.Cos(a) * wide, Mathf.Min(Mathf.Sin(a), 0.72f) * wide * RoadDeep) * bark;
                    }
                    return p;
                }, bark, (r, e) =>
                {
                    float a = (e + 0.5f) * Tunnel.TwoPi / sides;
                    return Mathf.Sin(a) > 0.6f ? 3 : Mathf.Cos(a) < -0.5f ? 2 : Mathf.Sin(a) < -0.3f ? 0 : 1;
                }, -1f);

                Transform d = Node("Branch Dress", Vector3.zero);
                var rail = new Sculpt();
                var lights = new Sculpt();
                Faces growth = Leaves();
                const int posts = 22;
                float inward = road == 0 ? 1f : -1f;
                Vector3 Post(int i)
                {
                    float z = i * Period / posts, wide = RoadWide(which, z);
                    Vector2 c = RoadAt(which, z);
                    return new Vector3(c.x + inward * wide * 0.62f, c.y + wide * RoadDeep * 0.7f, z);
                }
                for (int i = 0; i < posts; i++)
                {
                    Vector3 a = Post(i), b = Post(i + 1);
                    rail.Beam(a - Vector3.up * 0.3f, a + Vector3.up * 1.25f, 0.12f);
                    for (int h = 1; h <= 2; h++)
                    {
                        // Ropes, sagging from post to post.
                        Vector3 up = Vector3.up * (h * 0.58f), low = (a + b) * 0.5f + up - Vector3.up * 0.16f;
                        rail.Beam(a + up, low, 0.06f).Beam(low, b + up, 0.06f);
                    }
                    if (i % 4 == 1) { rail.Beam(a, a + Vector3.up * 2f, 0.14f); lights.Box(a + Vector3.up * 2.1f, new Vector3(0.3f, 0.42f, 0.3f)); }
                    if (i % 3 != 2) continue;
                    float side = -inward * RoadWide(which, a.z);
                    growth.Crown(new Vector3(RoadAt(which, a.z).x + side * 1.05f, a.y - 1.7f - 1.2f * Hash(i, road), a.z), Vector3.one * (1.9f + 1.1f * Hash(i, road + 3)), 22, 1.15f, 6, 4);
                }
                Part(d, "Rope Rail", rail.Done("rope rail"), plank, Vector3.zero, Vector3.zero, Vector3.one);
                Part(d, "Lamps", lights.Done("branch lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
                growth.On(d, "Sprays", leaf);
                Strew(d, Period);
            }
        }

        // ---------------------------------------------------------------- trunks

        void Trunk(int i)
        {
            float side = i % 2 * 2f - 1f, thick = 4.2f + 1.8f * Hash(i, 40), x = side * (28f + 17f * Hash(i, 41)), z = (i + 0.2f + 0.6f * Hash(i, 42)) * Span / Trunks, lean = 5f * (Hash(i, 43) - 0.35f);
            float inward = side > 0f ? Mathf.PI : 0f;
            Transform t = Node("Trunk", Vector3.zero);
            Faces f = Bark(), g = Leaves();
            Vector3 At(float y) => new Vector3(x + side * lean * y * 0.02f + 0.9f * Mathf.Sin(y * 0.07f + i), y, 0.8f * Mathf.Sin(y * 0.05f + i * 2f));
            float Thick(float y) => thick * (1f + 0.85f * Mathf.Exp(-(y + 38f) / 13f)) * (1f - 0.0035f * Mathf.Max(0f, y));
            var p = new Vector3[17];
            var r = new float[17];
            for (int k = 0; k < p.Length; k++) { float y = -38f + k * 7f; p[k] = At(y); r[k] = Thick(y); }
            f.Limb(p, r, 18, 0.13f);
            // Buttresses: thin walls of root, running far up the trunk and spreading under the leaves.
            for (int k = 0; k < 6; k++)
            {
                float a = k * Tunnel.TwoPi / 6f + Hash(i, 44) * 2f, up = 2f + 10f * Hash(i * 6 + k, 45);
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                f.Limb(new[] { At(up) + way * Thick(up) * 0.85f, At(up - 13f) + way * thick * 1.12f, At(-24f) + way * thick * 1.75f, At(-38f) + way * thick * 2.8f }, new[] { 0.35f, 0.8f, 1.15f, 1.5f }, 6, 0.1f);
            }
            // Living limbs, away from the lane and up, each with its own crowns.
            for (int k = 0; k < 4; k++)
            {
                float a = (side > 0f ? 0f : Mathf.PI) + (k - 1.5f) * 0.85f, y = 14f + 9f * k + 5f * Hash(i * 4 + k, 46), run = 13f + 7f * Hash(i * 4 + k, 47);
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 b = At(y), c = b + way * run * 0.5f + Vector3.up * run * 0.16f, e = b + way * run + Vector3.up * run * 0.52f;
                f.Limb(new[] { b, b + way * thick * 1.2f + Vector3.up * 0.6f, c, e }, new[] { thick * 0.52f, thick * 0.36f, thick * 0.25f, thick * 0.12f }, 9, 0.1f);
                g.Crown(e + Vector3.up * 1.5f, new Vector3(6.4f, 4.4f, 6.4f), 62, 2f, 8, 4);
                g.Crown(c + way * 2.5f + Vector3.up * 3.2f + Vector3.Cross(way, Vector3.up) * 3.5f, new Vector3(4.4f, 3f, 4.4f), 34, 1.7f, 7, 4);
            }
            // A limb the storms took: a stub on the lane side, its end torn to splinters.
            {
                float y = 5f + 9f * Hash(i, 48), a = inward + 0.9f * (Hash(i, 49) - 0.5f);
                var way = new Vector3(Mathf.Cos(a), 0.22f, Mathf.Sin(a)).normalized;
                Vector3 b = At(y), end = b + way * (thick + 2.6f);
                f.Limb(new[] { b, b + way * thick, end }, new[] { thick * 0.42f, thick * 0.32f, thick * 0.26f }, 9, 0.12f);
                for (int k = 0; k < 7; k++)
                {
                    float w = k * Tunnel.TwoPi / 7f;
                    Vector3 off = (Vector3.up * Mathf.Sin(w) + Vector3.Cross(way, Vector3.up).normalized * Mathf.Cos(w)) * thick * 0.17f;
                    f.Limb(new[] { end + off - way * 0.4f, end + off * 1.15f + way * (0.6f + 1.1f * Hash(i * 7 + k, 50)) }, new[] { 0.3f, 0.03f }, 4, 0f);
                }
            }
            f.On(t, "Bark", bark);
            g.On(t, "Leaves", leaf);

            // Shelves of fungus climbing the side you see, and moss hanging off their lips.
            var shelf = new Sculpt();
            for (int k = 0; k < 8; k++)
            {
                float y = -13f + 4.6f * k + 2f * Hash(i * 8 + k, 51), a = inward + (side > 0f ? 1f : -1f) * (0.25f + 1.1f * Hash(i * 8 + k, 52)), size = 1.1f + 1.3f * Hash(i * 8 + k, 53);
                Vector3 at = At(y) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Thick(y) * 0.98f;
                shelf.Lump(at, new Vector3(size, size * 0.2f, size * 1.15f), Quaternion.Euler(6f, -a * Mathf.Rad2Deg, 0f), 0.08f, 10, 4);
                shelf.Lump(at + Vector3.down * size * 0.42f, new Vector3(size * 0.62f, size * 0.16f, size * 0.7f), Quaternion.Euler(6f, -a * Mathf.Rad2Deg, 0f), 0.1f, 8, 4);
            }
            Part(t, "Fungus", shelf.Done("shelf fungus"), fungus, Vector3.zero, Vector3.zero, Vector3.one);
            Transform halos = i % 2 == i / 2 % 2 ? Camp(t, At(-4f + 9f * Hash(i, 54)), Thick(0f), side, i) : null;
            Item it = Sways(t, z);
            if (halos != null) soft.Add(new Soft { It = it, R = halos.GetComponent<MeshRenderer>(), Strength = 0.34f });
        }

        /// <summary>Somebody lives here: a deck round the trunk on struts, awnings, lamps, and a rope walk off to the next tree.</summary>
        Transform Camp(Transform on, Vector3 at, float thick, float side, int seed)
        {
            var wood = new Sculpt();
            var tents = new Sculpt();
            var lights = new Sculpt();
            var glow = new List<Vector3>();
            const int n = 12;
            float inner = thick * 0.9f, outer = thick + 2.5f;
            Vector3 P(int k, float r, float y) { float a = k * Tunnel.TwoPi / n; return at + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            for (int k = 0; k < n; k++)
            {
                wood.Face(P(k, inner, 0.16f), P(k + 1, inner, 0.16f), P(k + 1, outer, 0.16f), P(k, outer, 0.16f), Vector3.up);
                wood.Face(P(k, inner, -0.16f), P(k + 1, inner, -0.16f), P(k + 1, outer, -0.16f), P(k, outer, -0.16f), Vector3.down);
                wood.Beam(P(k, outer, 0f), P(k + 1, outer, 0f), 0.36f);
                wood.Beam(P(k, outer * 0.97f, -0.1f), P(k, thick * 0.95f, -3.4f), 0.24f);
                wood.Beam(P(k, outer, 0f), P(k, outer, 1.5f), 0.12f).Beam(P(k, outer, 1.4f), P(k + 1, outer, 1.3f), 0.07f).Beam(P(k, outer, 0.8f), P(k + 1, outer, 0.75f), 0.06f);
                if (k % 3 == seed % 3)
                {
                    lights.Box(P(k, outer, 1.75f), new Vector3(0.32f, 0.46f, 0.32f));
                    glow.Add(P(k, outer + 0.2f, 1.75f));
                    // Canvas from the bark down to the rail.
                    Vector3 hi = P(k, thick * 1.02f, 3.4f), hj = P(k + 1, thick * 1.02f, 3.2f), lo = P(k, outer * 0.96f, 2.3f), lj = P(k + 1, outer * 0.96f, 2.1f);
                    tents.Sheet(hi, hj, lj, lo).Sheet(hj, P(k + 2, thick * 1.02f, 2.6f), P(k + 2, outer * 0.9f, 1.7f), lj);
                }
            }
            // The rope walk sags away from the lane into the leaves.
            Vector3 from = at + new Vector3(side * outer, 0f, 0f), to = from + new Vector3(side * 34f, 4f, 9f);
            Vector3 Walk(float u) => Vector3.Lerp(from, to, u) + Vector3.down * (5f * 4f * u * (1f - u));
            const int planks = 26;
            for (int k = 0; k < planks; k++)
            {
                Vector3 a = Walk(k / (float)planks), b = Walk((k + 1f) / planks);
                wood.Box((a + b) * 0.5f, new Vector3(0.95f, 0.1f, 1.5f), Quaternion.LookRotation(Vector3.forward, Vector3.Cross(Vector3.forward, b - a)));
                for (int s = -1; s <= 1; s += 2) wood.Beam(a + new Vector3(0f, 1.1f, s * 0.8f), b + new Vector3(0f, 1.1f, s * 0.8f), 0.07f);
                if (k % 3 == 0) for (int s = -1; s <= 1; s += 2) wood.Beam(a + new Vector3(0f, 0f, s * 0.75f), a + new Vector3(0f, 1.1f, s * 0.8f), 0.05f);
                if (k % 7 == 5) { lights.Box(a + new Vector3(0f, 1.4f, -0.8f), new Vector3(0.24f, 0.36f, 0.24f)); glow.Add(a + new Vector3(0f, 1.4f, -1f)); }
            }
            Part(on, "Deck", wood.Done("camp deck"), plank, Vector3.zero, Vector3.zero, Vector3.one);
            Part(on, "Awnings", tents.Done("awnings"), cloth, Vector3.zero, Vector3.zero, Vector3.one);
            Part(on, "Lamps", lights.Done("camp lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            return Part(on, "Lamplight", Cards(glow, 4.6f), ray, Vector3.zero, Vector3.zero, Vector3.one);
        }

        /// <summary>Soft round cards facing you, in one mesh.</summary>
        static Mesh Cards(List<Vector3> at, float size)
        {
            var one = new CombineInstance[at.Count];
            for (int i = 0; i < one.Length; i++) one[i] = new CombineInstance { mesh = Look.HaloCard, transform = Matrix4x4.TRS(at[i], Quaternion.identity, Vector3.one * size) };
            var m = new Mesh { name = "canopy lights" };
            m.CombineMeshes(one, true, true);
            return m;
        }

        // ---------------------------------------------------------------- branches across the way

        /// <summary>A branch from tree to tree over the lane or under it, moss trailing, people and their lamps along the top.</summary>
        void Crossing(int i)
        {
            bool under = i % 3 == 1;
            float z = (i + 0.45f) * Span / Crossings, y = under ? -19.4f : 21.5f + 6f * Hash(i, 60), slant = (Hash(i, 61) - 0.5f) * 0.9f, big = under ? 2.9f : 3.1f + 0.8f * Hash(i, 62), arch = under ? 0f : 5f;
            float way = i % 2 * 2f - 1f;
            Transform t = Node("Crossing Branch", Vector3.zero);
            Faces f = Bark(), g = Leaves();
            const int n = 21;
            Vector3 At(float u) => new Vector3(Mathf.Lerp(-64f, 64f, u), y - arch * Mathf.Pow(2f * u - 1f, 2f) * 1.6f + 0.7f * Mathf.Sin(u * 17f + i), Mathf.Lerp(-64f, 64f, u) * slant + 1.6f * Mathf.Sin(u * 11f + i));
            float Thick(float u) => big * (way > 0f ? 1.35f - 0.6f * u : 0.75f + 0.6f * u);
            var p = new Vector3[n];
            var r = new float[n];
            for (int k = 0; k < n; k++) { float u = k / (n - 1f); p[k] = At(u); r[k] = Thick(u); }
            f.Limb(p, r, 12, 0.12f, 0.68f);
            for (int k = 0; k < 8; k++)
            {
                // Forks going up and out, clear of the lane, each in leaf.
                float u = k < 4 ? 0.04f + 0.075f * k : 0.72f + 0.075f * (k - 4), thick = Thick(u);
                Vector3 a = At(u), b = a + new Vector3((u < 0.5f ? -1f : 1f) * 3f, 4f + 2f * Hash(i * 8 + k, 63), (k % 2 * 2 - 1) * 4.5f);
                f.Limb(new[] { a, Vector3.Lerp(a, b, 0.5f) + Vector3.up * 0.5f, b }, new[] { thick * 0.4f, thick * 0.26f, thick * 0.12f }, 7, 0.08f);
                g.Crown(b, new Vector3(4.6f, 2.9f, 4.6f) * (0.8f + 0.4f * Hash(i * 8 + k, 64)), 40, 1.7f, 7, 4);
            }
            // Moss in curtains from the underside, longest where the branch is thickest.
            var hang = new Sculpt();
            for (int k = 0; !under && k < 54; k++)
            {
                float u = 0.12f + 0.76f * Hash(i * 54 + k, 65), thick = Thick(u), across = Hash(i * 54 + k, 66) * 1.5f - 0.75f, length = (0.8f + 2.7f * Hash(k / 6, i + 67)) * (0.6f + 0.6f * Hash(i * 54 + k, 68));
                Vector3 a = At(u) + new Vector3(0f, -thick * 0.68f * Mathf.Sqrt(1f - across * across) * 0.9f, across * thick), sway = new Vector3(0.25f * Mathf.Sin(k), 0f, 0.2f * Mathf.Cos(k * 2f));
                hang.Tube(new[] { a, a + Vector3.down * length * 0.55f + sway, a + Vector3.down * length }, new[] { 0.26f, 0.17f, 0f }, 4);
            }
            f.On(t, "Bark", bark);
            g.On(t, "Leaves", leaf);
            if (!under) Part(t, "Moss", hang.Done("hanging moss"), bark[3], Vector3.zero, Vector3.zero, Vector3.one);

            var wood = new Sculpt();
            var tents = new Sculpt();
            var folk = new Sculpt();
            var lights = new Sculpt();
            var glow = new List<Vector3>();
            for (int k = 0; k < 20; k++)
            {
                float u = 0.2f + 0.6f * k / 20f, v = u + 0.03f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = At(u) + new Vector3(0f, Thick(u) * 0.52f, s * Thick(u) * 0.66f), b = At(v) + new Vector3(0f, Thick(v) * 0.52f, s * Thick(v) * 0.66f);
                    wood.Beam(a - Vector3.up * 0.3f, a + Vector3.up * 1.2f, 0.12f).Beam(a + Vector3.up * 1.15f, b + Vector3.up * 1.15f, 0.06f).Beam(a + Vector3.up * 0.65f, b + Vector3.up * 0.65f, 0.05f);
                    if (k % 4 != (s > 0 ? 1 : 3)) continue;
                    lights.Box(a + Vector3.up * 1.5f, new Vector3(0.32f, 0.44f, 0.32f));
                    glow.Add(a + new Vector3(0f, 1.5f, -0.3f));
                }
                Vector3 top = At(u) + new Vector3(0f, Thick(u) * 0.64f, (Hash(i * 20 + k, 69) - 0.5f) * Thick(u) * 1.1f);
                if (k % 5 == 2)
                {
                    // A ridge tent, open at one end.
                    Vector3 ridge = Vector3.up * 1.5f, along = Vector3.right * 1.5f, out1 = Vector3.forward * 1.1f;
                    tents.Sheet(top - along + ridge, top + along + ridge, top + along + out1, top - along + out1).Sheet(top - along + ridge, top + along + ridge, top + along - out1, top - along - out1);
                }
                else if (Hash(i * 20 + k, 70) > 0.25f)
                    folk.Tube(new[] { top - Vector3.up * 0.1f, top + Vector3.up * 0.55f, top + Vector3.up * 0.95f, top + Vector3.up * 1.05f }, new[] { 0.14f, 0.2f, 0.22f, 0.08f }, 6).Lump(top + Vector3.up * 1.25f, Vector3.one * 0.14f, Quaternion.identity, 0f, 6, 4);
            }
            Part(t, "Rope Rail", wood.Done("crossing rail"), plank, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "Tents", tents.Done("tents"), cloth, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "Survivors", folk.Done("survivors"), person, Vector3.zero, Vector3.zero, Vector3.one);
            Part(t, "Lamps", lights.Done("crossing lamps"), lamp, Vector3.zero, Vector3.zero, Vector3.one);
            MeshRenderer halo = Part(t, "Lamplight", Cards(glow, 4f), ray, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
            soft.Add(new Soft { It = Sways(t, z), R = halo, Strength = 0.3f });
        }

        // ---------------------------------------------------------------- light and air

        void Air()
        {
            for (int i = 0; i < 9; i++)
            {
                // Bars of evening sun, all from the same low place on the left, with pollen turning in them.
                Transform b = Node("Sunbeam", Vector3.zero);
                float y = -8f + 26f * Hash(i, 80), tilt = -24f;
                Transform card = Part(b, "Beam", Look.HaloCard, ray, new Vector3(-12f, y, 0f), new Vector3(0f, 0f, tilt), new Vector3(120f, 5f + 5f * Hash(i, 81), 1f));
                var at = new List<Vector3>();
                for (int k = 0; k < 46; k++)
                {
                    Vector3 p = new Vector3(-12f, y, 0f) + Quaternion.Euler(0f, 0f, tilt) * new Vector3(Random.Range(-32f, 38f), Random.Range(-3f, 3f), 0f) + Vector3.forward * Random.Range(-10f, 10f);
                    if (((Vector2)p).magnitude > 10.5f) at.Add(p);
                }
                Transform pollen = Part(b, "Pollen", Cards(at, 0.17f), ray, Vector3.zero, Vector3.zero, Vector3.one);
                Item it = Stream(b, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 9f));
                soft.Add(new Soft { It = it, R = card.GetComponent<MeshRenderer>(), Strength = 0.1f });
                soft.Add(new Soft { It = it, R = pollen.GetComponent<MeshRenderer>(), Strength = 0.75f });
            }
            for (int i = 0; i < 22; i++)
            {
                float x = (Hash(i, 82) * 2f - 1f) * 46f;
                Transform m = Part(transform, "Mist", Look.CloudCard(i), cloud, Vector3.zero, Vector3.zero, new Vector3(13f + 8f * Hash(i, 83), 4f + 2.4f * Hash(i, 84), 1f));
                Item it = Stream(m, new Vector3(x, -18.5f + Mathf.Abs(x) * 0.09f - 3f * Hash(i, 85), Back + (i + 0.5f) * Span / 22f), default, 0.94f + 0.1f * Hash(i, 86));
                soft.Add(new Soft { It = it, R = m.GetComponent<MeshRenderer>(), Strength = 0.26f, Gas = true });
            }
        }

        /// <summary>A flock of long-winged gliders. They cross high over the way as it carries you under them.</summary>
        void Fliers(int i)
        {
            var flock = new Flock { Way = i % 2 * 2f - 1f, Height = 27f + 4f * i };
            Transform root = Node("Flock", Vector3.zero);
            Mesh body = new Sculpt().Tube(new[] { new Vector3(0f, 0.02f, 1.3f), new Vector3(0f, 0.05f, 0.95f), new Vector3(0f, 0f, 0.2f), new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, -2.7f) }, new[] { 0.05f, 0.2f, 0.32f, 0.16f, 0f }, 7, 0.7f)
                .Sheet(new Vector3(0f, 0f, -1.5f), new Vector3(0.5f, 0.05f, -2.4f), new Vector3(0f, 0f, -2.2f), new Vector3(-0.5f, 0.05f, -2.4f)).Done("glider");
            Mesh Wing(float s, float root0, float root1, float tip0, float tip1, float span) => new Sculpt()
                .Sheet(new Vector3(0f, 0f, root0), new Vector3(s * span, 0f, tip0), new Vector3(s * span, 0f, tip1), new Vector3(0f, 0f, root1))
                .Tube(new[] { new Vector3(0f, 0f, root0), new Vector3(s * span, 0f, tip0) }, new[] { 0.09f, 0.05f }, 4).Done("glider wing");
            Mesh[] near = { Wing(-1f, 0.7f, -0.75f, 0.85f, -0.35f, 1.7f), Wing(1f, 0.7f, -0.75f, 0.85f, -0.35f, 1.7f) }, tip = { Wing(-1f, 0.85f, -0.35f, -0.55f, -0.65f, 2.1f), Wing(1f, 0.85f, -0.35f, -0.55f, -0.65f, 2.1f) };
            for (int k = 0; k < 7; k++)
            {
                // A loose wedge behind a leader.
                int rank = (k + 1) / 2;
                var g = new Glider { Home = new Vector3((k % 2 * 2 - 1) * rank * 3.9f, 1.4f * Hash(k, i + 90) - 0.5f * rank, -rank * 3.1f - Hash(k, i + 91)), Seed = 9f * Hash(k, i + 92) };
                g.Body = Joint(root, g.Home);
                g.Body.localScale = Vector3.one * (0.85f + 0.3f * Hash(k, i + 93));
                Part(g.Body, "Body", body, pale, Vector3.zero, Vector3.zero, Vector3.one);
                for (int s = 0; s < 2; s++)
                {
                    g.Inner[s] = Joint(g.Body, new Vector3((s * 2 - 1) * 0.2f, 0.06f, 0.1f));
                    Part(g.Inner[s], "Wing", near[s], pale, Vector3.zero, Vector3.zero, Vector3.one);
                    g.Outer[s] = Joint(g.Inner[s], new Vector3((s * 2 - 1) * 1.7f, 0f, 0f));
                    Part(g.Outer[s], "Wing Tip", tip[s], pale, Vector3.zero, Vector3.zero, Vector3.one);
                }
                flock.Of.Add(g);
            }
            flock.It = Stream(root, new Vector3(0f, flock.Height, Back + (i + 0.5f) * Span / 3f), default, 0.62f);
            flocks.Add(flock);
        }

        // ---------------------------------------------------------------- the First Tree

        const float FallX = 41f, FallTop = 25f, FallFoot = -30f;
        static float Girth(float y) => 17f + 20f * Mathf.Exp(-(y + 26f) / 12f) + 9f * Ease(34f, 80f, y);

        Transform FirstTree()
        {
            Transform tree = Node("First Tree", Vector3.zero);
            far = new Material[FarTones];
            for (int i = 0; i < FarTones; i++)
            {
                float u = i / (FarTones - 1f);
                far[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f + 0.4f * u), Color.Lerp(t.Rock, t.Accent, 0.55f) * 1.15f, u * u * 0.95f));
            }
            Material light = Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.65f, 0.3f), 0.5f) * 1.5f), stream = Distant(t => Color.Lerp(t.Fog * 1.6f, Color.Lerp(t.Accent, Color.white, 0.6f), 0.5f)), bright = Distant(t => Color.Lerp(t.Accent, Color.white, 0.65f));

            // The trunk: folds of bark running the whole height, gold down one side, going out into the haze above.
            const int across = 30, rows = 30;
            const float foot = -40f, step = 4.2f;
            float lift = 0f;
            int Tone(Vector3 n) => Mathf.Clamp((int)((0.2f + 0.62f * Mathf.Max(0f, Lit(n)) + 0.2f * (Random.value - 0.5f)) * Mathf.Lerp(1f, 0.45f, lift) * FarTones), 0, FarTones - 1);
            var f = new Faces(FarTones, Tone);
            Vector3 P(int c, int r)
            {
                float a = Mathf.PI * (1f - c / (float)across), y = foot + r * step, fold = 1f + 0.05f * Mathf.Sin(c * 2.1f + y * 0.03f) + 0.045f * (c % 2 * 2 - 1) + 0.05f * Mathf.Exp(-(y + 26f) / 12f) * Mathf.Sin(c * 1.1f);
                return new Vector3(Mathf.Cos(a) * Girth(y) * fold + 2.5f * Mathf.Sin(y * 0.035f), y, -Mathf.Sin(a) * 15f * fold);
            }
            for (int r = 0; r < rows; r++)
            {
                lift = Ease(18f, 76f, foot + r * step);
                for (int c = 0; c < across; c++) f.Quad(P(c, r), P(c + 1, r), P(c + 1, r + 1), P(c, r + 1), new Vector3(0f, foot + (r + 0.5f) * step, 10f));
            }
            // Limbs the size of rivers. The one on the right carries the water.
            void Bough(float y, float s, float run, float rise, float thick)
            {
                lift = Ease(20f, 80f, y + rise * 0.5f);
                Vector3 a = new Vector3(s * Girth(y) * 0.7f, y, -8f), e = new Vector3(s * run, y + rise, -10f);
                f.Limb(new[] { a, Vector3.Lerp(a, e, 0.3f) + Vector3.up * rise * 0.05f, Vector3.Lerp(a, e, 0.65f) + Vector3.up * rise * 0.1f, e }, new[] { thick, thick * 0.72f, thick * 0.5f, thick * 0.2f }, 9, 0.12f);
                for (int k = 0; k < 4; k++)
                {
                    float u = 0.5f + 0.17f * k, size = 8f + 5f * Hash(k, (int)y);
                    f.Crown(Vector3.LerpUnclamped(a, e, u) + new Vector3(0f, 5f + 3f * Hash(k, (int)y + 1), 3f - k), new Vector3(size * 1.3f, size * 0.62f, 5f), 44, 2.6f, 10, 5);
                }
            }
            Bough(FallTop - 4f, 1f, 62f, 9f, 5.5f);
            Bough(30f, -1f, 74f, 16f, 6.2f);
            Bough(4f, -1f, 44f, 9f, 3.4f);
            Bough(47f, 1f, 92f, 17f, 6.5f);
            Bough(56f, -1f, 100f, 14f, 6.5f);
            // Leaves crowding in at the foot, where the sea runs up against it.
            lift = 0f;
            for (int k = -5; k <= 5; k++) f.Crown(new Vector3(k * 13f + 4f * Hash(k, 100), -31f - 3f * Hash(k, 101), -18f), new Vector3(9.5f, 7f, 4f), 40, 2.4f);
            f.On(tree, "First Tree", far);

            // Its people: lit galleries winding up the bark.
            var town = new Sculpt();
            for (int k = 0; k < 150; k++)
            {
                float u = Hash(k, 102), y = -20f + k * 0.42f + 1.3f * Hash(k, 103), c = Mathf.Repeat(k * 0.021f * 7f + 0.09f * u, 1f) * across;
                if (c < 2f || c > across - 2f) continue;
                Vector3 at = Vector3.Lerp(P((int)c, 0), P((int)c + 1, 0), c - (int)c);
                float fit = Girth(y) / Girth(foot);
                town.Box(new Vector3(at.x * fit, y, at.z * 1.12f - 0.8f), new Vector3(0.3f + 0.35f * u, 0.32f, 0.2f));
            }
            Part(tree, "Lamps", town.Done("tree town"), light, Vector3.zero, Vector3.zero, Vector3.one);

            var river = new MeshKit();
            const int drops = 12;
            for (int k = 0; k < drops; k++)
            {
                float y0 = Mathf.Lerp(FallTop, FallFoot, k / (float)drops), y1 = Mathf.Lerp(FallTop, FallFoot, (k + 1f) / drops);
                river.Quad(new Vector3(FallX - Wide(y0), y0, -17f), new Vector3(FallX + Wide(y0), y0, -17f), new Vector3(FallX + Wide(y1), y1, -17f), new Vector3(FallX - Wide(y1), y1, -17f), Vector3.back);
            }
            Part(tree, "Waterfall", river.Build("waterfall"), stream, Vector3.zero, Vector3.zero, Vector3.one);
            Mesh tear = MeshKit.Keep("canopy tear", () => { var k = new MeshKit(); k.Tri(new Vector3(-0.5f, 0.15f), new Vector3(0f, 1f), new Vector3(0.5f, 0.15f), Vector3.back); k.Tri(new Vector3(-0.5f, 0.15f), new Vector3(0f, -0.4f), new Vector3(0.5f, 0.15f), Vector3.back); return k.Build("tear"); });
            for (int k = 0; k < water.Length; k++) water[k] = Part(tree, "Water", tear, bright, Vector3.zero, Vector3.zero, Vector3.one);
            spray = Part(tree, "Spray", Look.HaloCard, ray, new Vector3(FallX, FallFoot + 5f, -21f), Vector3.zero, new Vector3(34f, 20f, 1f)).GetComponent<MeshRenderer>();
            sunHalo = Part(tree, "Sunlight", Look.HaloCard, ray, new Vector3(-62f, 6f, 12f), Vector3.zero, new Vector3(190f, 120f, 1f)).GetComponent<MeshRenderer>();
            sunCore = Part(tree, "Sun", Look.HaloCard, ray, new Vector3(-62f, 6f, 11f), Vector3.zero, new Vector3(46f, 40f, 1f)).GetComponent<MeshRenderer>();
            return tree;
        }

        static float Wide(float y) => Mathf.Lerp(1.5f, 3.6f, Mathf.InverseLerp(FallTop, FallFoot, y));

        // ---------------------------------------------------------------- motion

        static float Seen(float z) => Ease(114f, 72f, z) * Ease(-12f, 8f, z);

        /// <summary>One slow wind, in degrees; it reaches the far trees late.</summary>
        float Wind(float z) => 0.62f * Mathf.Sin(Clock * 0.52f - z * 0.013f) + 0.24f * Mathf.Sin(Clock * 0.91f - z * 0.021f + 1f);

        protected override void Live(float dt, float speed)
        {
            foreach (Item it in aimed) it.T.localRotation *= Quaternion.Euler(0f, 0f, Wind(it.Pos.z));
            foreach (Item it in sea) it.T.localRotation = Quaternion.Euler(0f, 0f, 0.8f * Wind(it.Pos.z));
            foreach (Soft s in soft)
            {
                float a = s.Strength * Seen(s.It.Pos.z);
                Theme at = s.It.Home.Seen;
                Color c = s.Gas ? Mist(at) : (s.Own ? at.Accent : Gold(at)) * a;
                if (s.Gas) c.a = a;
                Look.Fade(s.R, c, Color.black, 0.999f);
            }
            foreach (Flock f in flocks) Fly(f);

            Drift();
            Beyond();
            float sight = Sight(run[0]);
            if (sight <= 0f) return;
            Color gold = Gold(run[0].Seen) * sight, mist = Mist(run[0].Seen) * sight;
            for (int i = 0; i < water.Length; i++)
            {
                // Water falls faster the farther it has gone.
                float t = Mathf.Repeat(Clock * 0.17f + i / (float)water.Length, 1f), down = 0.3f * t + 0.7f * t * t, y = Mathf.Lerp(FallTop - 1f, FallFoot + 6f, down);
                water[i].localPosition = new Vector3(FallX + (Hash(i, 110) * 2f - 1f) * Wide(y) * 0.6f, y, -17.5f);
                water[i].localScale = new Vector3((0.5f + 0.7f * Hash(i, 111)) * Ease(0f, 0.1f, t), Mathf.Lerp(3f, 11f, t) * Ease(1f, 0.85f, t), 1f);
            }
            Look.Fade(spray, mist * 0.75f, Color.black, 0.999f);
            Look.Fade(sunHalo, gold * 0.34f, Color.black, 0.999f);
            Look.Fade(sunCore, gold * 0.75f, Color.black, 0.999f);
        }

        void Fly(Flock f)
        {
            float z = f.It.Pos.z, u = Mathf.InverseLerp(Front, Back, z);
            f.It.Pos.x = f.Way * Mathf.Lerp(-74f, 74f, u);
            f.It.Pos.y = f.Height + 2f * Mathf.Sin(u * 9f);
            f.It.T.localRotation = Quaternion.Euler(0f, f.Way * 72f, -f.Way * 6f);
            foreach (Glider g in f.Of)
            {
                // Mostly they hold their wings out and slide; now and then three strokes, the tips a beat behind.
                float t = Mathf.Repeat(Clock * 0.16f + g.Seed, 1f), stroke = Ease(0f, 0.05f, t) * Ease(0.42f, 0.34f, t), beat = Clock * 7.5f + g.Seed;
                float inner = 7f + stroke * 26f * Mathf.Sin(beat), outer = -5f + stroke * 30f * Mathf.Sin(beat - 1f);
                for (int s = 0; s < 2; s++)
                {
                    float w = s * 2f - 1f;
                    g.Inner[s].localRotation = Quaternion.Euler(0f, 0f, w * inner);
                    g.Outer[s].localRotation = Quaternion.Euler(0f, 0f, w * outer);
                }
                g.Body.localPosition = g.Home + new Vector3(0.5f * Mathf.Sin(Clock * 0.4f + g.Seed), 0.7f * Mathf.Sin(Clock * 0.55f + g.Seed * 2f) - stroke * 0.18f * Mathf.Sin(beat), 0f);
            }
        }
    }
}
