using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A gorge whose walls are ships (RSG-T227, stage 66): crushed, baled, stacked and sorted by what they will fetch, so the
    /// way runs past stretches of one thing at a time. The flanks of whole ships, strapped bales, engine bells, bare ribs, flattened hulls, and one
    /// stretch that is all airlock doors, where a door cycles as you pass. Whole hulls lie across the rims between the
    /// gantry cranes; the cranes carry slabs on magnets that swing with the weight. Torches throw sparks down the walls and
    /// chutes spill. At the end stands the Carcass, a capital ship on its stern, being cut down from the top.
    /// The rest of the stage is in ScrapGorgeDistricts.cs.
    /// </summary>
    public sealed partial class ScrapGorge : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<ScrapGorge>(Scenery.ScrapGorge, new Biome
        {
            FogStart = 24f, FogEnd = 140f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 30, Thick = 0.26f, Size = 28f, Tint = 0.3f, From = 200f, To = 340f }
        });

        const int Bays = 10;
        const float Bay = Span / Bays, Period = Span * 0.5f, Bed = -21f, Rim = 21f;

        // The sorting: what each stretch of a wall is made of.
        enum Sort { Bales, Doors, Bells, Ribs, Hulls, Flank }
        static readonly Sort[] Right = { Sort.Flank, Sort.Doors, Sort.Doors, Sort.Bells, Sort.Hulls, Sort.Flank, Sort.Flank, Sort.Bales, Sort.Ribs, Sort.Hulls };
        static readonly Sort[] Left = { Sort.Bells, Sort.Ribs, Sort.Flank, Sort.Flank, Sort.Bales, Sort.Hulls, Sort.Bells, Sort.Bales, Sort.Flank, Sort.Ribs };

        sealed class Door { public Item It; public Transform Fore, Aft; public Vector3 ForeAt, AftAt; public MeshRenderer Light; }
        sealed class Loose { public Item It; public Transform T; public Vector3 At; public float Gone = -1f; public MeshRenderer Dust; }
        sealed class Crane { public Item It; public Transform Trolley, Hang; public float Z, From, To, Since, X, V, Angle, Turn, Hold, Seed; }
        sealed class Chute { public Item It; public Transform[] Bits; public float Side, Seed; }
        sealed class Torch { public Item It; public MeshRenderer Tip, Wall; public Transform[] Sparks; public MeshRenderer[] R; public Transform Arm; public float Side, Seed; }
        sealed class Soft { public Item It; public MeshRenderer R; public float Strength; }
        sealed class Row { public Transform T; public float Y, Fell = -1f; }

        readonly List<Door> doors = new List<Door>();
        readonly List<Loose> settling = new List<Loose>();
        readonly List<Crane> cranes = new List<Crane>();
        readonly List<Chute> chutes = new List<Chute>();
        readonly List<Torch> torches = new List<Torch>();
        readonly List<Soft> smog = new List<Soft>();
        readonly List<Row> rows = new List<Row>();
        readonly List<Transform> embers = new List<Transform>();
        readonly Dictionary<string, Transform> made = new Dictionary<string, Transform>();
        readonly Material[] rust = new Material[3], paint = new Material[4];
        Material iron, hollow, hazard, soot, warm, spark, cloud, ray;
        Transform end, cut;
        MeshRenderer flare, glare;
        Color haze, light;

        // ---------------------------------------------------------------- colours

        static Color Rust(Theme t) => Color.Lerp(t.Rock, new Color(0.55f, 0.27f, 0.12f), 0.35f);
        static Color Old(Theme t, float r, float g, float b) => Color.Lerp(t.Rock, new Color(r, g, b), 0.5f);

        protected override void Raise()
        {
            cloud = Look.Cloud(Color.white, false);
            ray = Look.Halo(Color.white, 1f);
            run = Stretch();
        }

        async void Sorted()
        {
            for (int i = 0; i < rust.Length; i++) { float lit = 0.4f + 0.17f * i; rust[i] = Solid(t => Rust(t) * lit, 0.07f, Surface.Plate, 5f + 2f * i); }
            // What is left of four fleets' paint.
            paint[0] = Solid(t => Old(t, 0.55f, 0.16f, 0.1f) * 0.62f, 0.07f, Surface.Plate, 7f);
            paint[1] = Solid(t => Old(t, 0.22f, 0.34f, 0.42f) * 0.62f, 0.07f, Surface.Plate, 7f);
            paint[2] = Solid(t => Old(t, 0.62f, 0.55f, 0.42f) * 0.6f, 0.07f, Surface.Plate, 9f);
            paint[3] = Solid(t => Color.Lerp(Old(t, 0.6f, 0.45f, 0.12f), t.Accent, 0.15f) * 0.55f, 0.07f, Surface.Plate, 8f);
            iron = Solid(t => t.Rock * 0.24f, 0.05f, Surface.Plate, 4f);
            soot = Solid(t => Color.Lerp(t.Rock * 0.2f, t.Background, 0.4f), 0.03f, Surface.Plate, 11f);
            hollow = Solid(t => t.Background * 0.5f, 0.02f);
            hazard = Solid(t => Color.Lerp(t.Accent, t.Rock, 0.45f) * 0.45f, 0.08f, Surface.Hazard, 2.4f);
            warm = Shine(t => t.Accent * 1.35f);
            spark = Shine(t => Color.Lerp(t.Accent, Color.white, 0.35f) * 2.2f);

            Ground();
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int b = 0; b < Bays; b++)
                {
                    Sort sort = (s > 0 ? Right : Left)[b];
                    // The same sort comes round in two builds, so no two near each other match.
                    int build = sort == Sort.Doors ? b % 2 : b / 5;
                    Stand(sort, s, b, build);
                }
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Across(i);
            await Slices.Breath;
            for (int i = 0; i < 3; i++) Gantry(i);
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Spill(i);
            await Slices.Breath;
            for (int i = 0; i < 5; i++) Cutter(i);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Stack(i);
            Smog();
        }

        protected override void Dress(Theme t)
        {
            Take(run, t);
            base.Dress(t);
            haze = Color.Lerp(t.Fog, t.Rock, 0.5f);
            light = Color.Lerp(t.Accent, new Color(1f, 0.6f, 0.25f), 0.35f);
            foreach (Row r in rows) { r.Fell = -1f; r.T.gameObject.SetActive(true); }
        }

        // ---------------------------------------------------------------- shaping

        /// <summary>One thing's parts, a mesh for each material, for either wall: x is how far out from the rail.</summary>
        sealed class Shears
        {
            readonly Dictionary<Material, Sculpt> by = new Dictionary<Material, Sculpt>();
            public readonly float S;
            public Shears(float side) { S = side; }
            public Sculpt Of(Material m) => by.TryGetValue(m, out Sculpt s) ? s : by[m] = new Sculpt();
            public Vector3 At(float x, float y, float z) => new Vector3(S * x, y, z);
            /// <summary>tilt leans its top outward, yaw turns its far end outward, pitch tips its far end down.</summary>
            public Shears Box(Material m, float x, float y, float z, float w, float h, float d, float tilt = 0f, float yaw = 0f, float pitch = 0f)
            {
                Of(m).Box(At(x, y, z), new Vector3(w, h, d), Quaternion.Euler(pitch, S * yaw, -S * tilt));
                return this;
            }
            public Shears Bar(Material m, float ax, float ay, float az, float bx, float by, float bz, float thick) { Of(m).Beam(At(ax, ay, az), At(bx, by, bz), thick); return this; }
            public void On(Transform t) { foreach (var kv in by) MeshKit.Child(t, "Scrap", kv.Value.Done("scrap"), kv.Key, Vector3.zero, Vector3.zero); }
        }

        /// <summary>
        /// A block of crushed plate: every face a field of dents and folds. It only ever shrinks inside its box, so x is the
        /// nearest it comes to the lane. Faces that look away from anyone flying by are left out.
        /// </summary>
        static void Crush(Shears c, Material m, float x, float y, float z, Vector3 size, int seed, float crush = 0.2f, bool whole = false)
        {
            const int n = 4;
            Vector3 half = size * 0.5f;
            Sculpt s = c.Of(m);
            Vector3 P(Vector3 u)
            {
                int key = Mathf.RoundToInt((u.x + 1f) * 2f) + Mathf.RoundToInt((u.y + 1f) * 2f) * 7 + Mathf.RoundToInt((u.z + 1f) * 2f) * 53;
                var v = new Vector3(u.x * (1f - crush * Hash(key, seed)), u.y * (1f - crush * Hash(key, seed + 1)), u.z * (1f - crush * Hash(key, seed + 2)));
                return c.At(x + half.x + v.x * half.x, y + v.y * half.y, z + v.z * half.z);
            }
            void Side(Vector3 o, Vector3 a, Vector3 b)
            {
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 At(int p, int q) => P(o + a * (p * 2f / n - 1f) + b * (q * 2f / n - 1f));
                        s.Face(At(i, k), At(i + 1, k), At(i + 1, k + 1), At(i, k + 1), new Vector3(c.S * o.x, o.y, o.z));
                    }
            }
            Side(Vector3.left, Vector3.up, Vector3.forward);
            Side(y > 2f ? Vector3.down : Vector3.up, Vector3.right, Vector3.forward);
            Side(Vector3.back, Vector3.right, Vector3.up);
            if (!whole) return;
            Side(y > 2f ? Vector3.up : Vector3.down, Vector3.right, Vector3.forward);
            Side(Vector3.right, Vector3.up, Vector3.forward);
            Side(Vector3.forward, Vector3.right, Vector3.up);
        }

        /// <summary>
        /// A length of ship: plates on ribs, some plates gone and the dark inside showing. It runs along z of the frame given,
        /// from -1 to 1 of its half length; wide gives its half width there, flat how far it has been pressed.
        /// </summary>
        void Hulk(Shears c, Matrix4x4 at, float half, Func<float, float> wide, float flat, int stations, Material skin, Material patch, int seed, float missing)
        {
            const int sides = 10;
            Vector3 P(int i, int k, float k1)
            {
                float t = i * 2f / stations - 1f, a = (k + 0.5f) * Tunnel.TwoPi / sides, r = wide(t) * k1;
                float dent = 1f - 0.16f * Hash(i * 13 + k % sides, seed);
                return at.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * r * dent, Mathf.Sin(a) * r * dent * flat, t * half));
            }
            for (int i = 0; i < stations; i++)
            {
                Vector3 mid = at.MultiplyPoint3x4(new Vector3(0f, 0f, ((i + 0.5f) * 2f / stations - 1f) * half));
                for (int k = 0; k < sides; k++)
                {
                    float h = Hash(i * 17 + k, seed + 5);
                    Vector3 a = P(i, k, 1f), b = P(i, k + 1, 1f), d = P(i + 1, k, 1f), e = P(i + 1, k + 1, 1f), o = (a + e) * 0.5f - mid;
                    c.Of(hollow).Face(P(i, k, 0.86f), P(i, k + 1, 0.86f), P(i + 1, k + 1, 0.86f), P(i + 1, k, 0.86f), o);
                    c.Of(iron).Beam(P(i, k, 0.96f), P(i, k + 1, 0.96f), 0.45f);
                    if (h < missing) { if (k % 2 == 0) c.Of(iron).Beam((a + b) * 0.5f, (d + e) * 0.5f, 0.28f); continue; }
                    c.Of(h > 0.86f ? patch : skin).Face(a, b, e, d, o);
                }
            }
            // Open at the ends: decks showing where it was sawn through.
            for (int e = 0; e <= stations; e += stations)
            {
                float t = e == 0 ? -1f : 1f, r = wide(t) * 0.85f;
                if (r < 0.4f) continue;
                Vector3 o = at.MultiplyVector(new Vector3(0f, 0f, t));
                for (int d = -1; d <= 1; d++)
                {
                    float y = d * 0.45f * r * flat, x = r * Mathf.Sqrt(Mathf.Max(0f, 1f - d * d * 0.22f));
                    c.Of(iron).Beam(at.MultiplyPoint3x4(new Vector3(-x, y, t * half * 0.99f)), at.MultiplyPoint3x4(new Vector3(x, y, t * half * 0.99f)), 0.4f);
                }
                for (int k = 0; k < sides; k++)
                    c.Of(hollow).Face(at.MultiplyPoint3x4(new Vector3(0f, 0f, t * half * 0.9f)), P(e, k, 0.86f), P(e, k + 1, 0.86f), at.MultiplyPoint3x4(new Vector3(0f, 0f, t * half * 0.9f)), o);
            }
        }

        static Transform Mover(Transform on, string name, Vector3 at)
        {
            Transform j = Joint(on, at);
            j.name = name;
            return j;
        }

        // ---------------------------------------------------------------- the ground and the heaps behind

        void Ground()
        {
            const int n = 20;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                // The heap the sorted stacks lean against, and the tops of the next heaps beyond it.
                Loft("Heap", Period, n, r =>
                {
                    float J(int e) => Hash(r * 5 + e, s + 7);
                    return new[]
                    {
                        new Vector2(side * 18.6f, Bed - 1f), new Vector2(side * (18.4f + 1.5f * J(1)), -8f), new Vector2(side * (18.8f + 1.5f * J(2)), 6f), new Vector2(side * (20f + 1.5f * J(3)), Rim - 1f + 1.4f * J(4)),
                        new Vector2(side * (29f + 2f * J(5)), Rim + 1f + 4f * J(6)), new Vector2(side * (42f + 5f * J(7)), 26f + 13f * J(8) * J(8)), new Vector2(side * (62f + 6f * J(9)), 22f + 20f * J(10)), new Vector2(side * 96f, 12f + 12f * J(11))
                    };
                }, new[] { soot, rust[0] }, (r, e) => e < 4 || Hash(r / 5 * 3 + e, s + 40) < 0.5f ? 0 : 1, side);
            }
            Loft("Bed", Period, n, r =>
            {
                var p = new Vector2[11];
                for (int i = 0; i < 11; i++) { float k = i / 5f - 1f; p[i] = new Vector2(k * 19.5f, Bed + 3f * k * k * k * k + 1.3f * Hash(r * 11 + i, 60)); }
                return p;
            }, new[] { soot, rust[0], iron }, (r, e) => e < 2 || e > 7 ? 1 : Hash(r / 4 * 7 + e / 3, 61) < 0.75f ? 0 : 2, 1f);
            // Loose plate lying in drifts, and the bones of small craft among it.
            Transform drift = Node("Drift", Vector3.zero);
            var c = new Shears(1f);
            for (int i = 0; i < 14; i++)
            {
                float x = Mathf.Lerp(-16f, 16f, Hash(i, 62)), z = (i + Hash(i, 63)) * 55f / 14f, big = 3f + 4f * Hash(i, 64);
                Material m = i % 7 == 3 ? paint[i / 7 % 4] : i % 3 == 0 ? iron : rust[0];
                c.Of(m).Box(new Vector3(x, Bed + 0.7f + 2.6f * Mathf.Pow(Mathf.Abs(x) / 17f, 4f), z), new Vector3(big, 0.2f, big * (0.6f + 0.6f * Hash(i, 65))), Quaternion.Euler(16f * (Hash(i, 66) - 0.5f), 360f * Hash(i, 67), 16f * (Hash(i, 68) - 0.5f)));
            }
            for (int i = 0; i < 5; i++)
                for (int k = 0; k < 4; k++)
                {
                    float z = 8f + 26f * (i / 4f), x = -3f + 7f * Hash(i / 3, 69), r = 2.4f - 0.3f * k;
                    c.Of(iron).Beam(new Vector3(x + r * Mathf.Cos(k * 0.8f), Bed + r * Mathf.Sin(k * 0.8f), z), new Vector3(x + r * Mathf.Cos(k * 0.8f + 0.8f), Bed + r * Mathf.Sin(k * 0.8f + 0.8f), z), 0.3f);
                }
            c.On(drift);
            Strew(drift, 55f);
        }

        // ---------------------------------------------------------------- the walls, a stretch at a time

        void Stand(Sort sort, float side, int bay, int build)
        {
            string key = $"{sort} {side} {build}";
            Transform t;
            if (made.TryGetValue(key, out Transform was)) t = Instantiate(was.gameObject).transform;
            else
            {
                t = Node(sort.ToString(), Vector3.zero);
                Transform still = Mover(t, "Still", Vector3.zero);
                var c = new Shears(side);
                int seed = (int)sort * 100 + build * 37 + (side > 0f ? 11 : 0);
                switch (sort)
                {
                    case Sort.Bales: Bales(c, t, seed, build); break;
                    case Sort.Doors: Doors(c, t, seed); break;
                    case Sort.Bells: Bells(c, seed); break;
                    case Sort.Ribs: Ribs(c, seed); break;
                    case Sort.Flank: Flank(c, seed, build); break;
                    default: Flattened(c, still, seed); break;
                }
                Common(c, seed);
                c.On(still);
                Weld(still);
                made[key] = t;
            }
            t.name = sort + " Wall";
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (bay + 0.5f) * Bay)));
            Transform fore = t.Find("Fore"), loose = t.Find("Loose");
            if (fore != null)
            {
                Transform aft = t.Find("Aft");
                doors.Add(new Door { It = it, Fore = fore, Aft = aft, ForeAt = fore.localPosition, AftAt = aft.localPosition, Light = t.Find("Light").GetComponent<MeshRenderer>() });
            }
            if (loose != null) settling.Add(new Loose { It = it, T = loose, At = loose.localPosition, Dust = t.Find("Dust").GetComponent<MeshRenderer>() });
        }

        /// <summary>What every stretch has: the crane rail along its rim, a footing of crushed plate, a lamp and a sorter's plate.</summary>
        void Common(Shears c, int seed)
        {
            for (int k = -1; k <= 1; k += 2) c.Box(iron, 19.6f, Rim + 1.4f, k * 5.5f, 1.1f, 5f, 1.1f).Bar(iron, 19.6f, Rim + 3f, k * 5.5f, 23.5f, Rim - 0.5f, k * 5.5f, 0.6f);
            c.Box(rust[1], 19.6f, Rim + 4.1f, 0f, 1.5f, 0.35f, 22.3f).Box(iron, 19.6f, Rim + 4.7f, 0f, 0.4f, 0.9f, 22.3f).Box(rust[1], 19.6f, Rim + 5.3f, 0f, 0.9f, 0.4f, 22.3f);
            for (int k = 0; k < 3; k++)
                Crush(c, k == 1 ? iron : rust[0], 14.8f + 1.5f * Hash(k, seed), Bed + 1.4f, -7.4f + 7.4f * k, new Vector3(5f, 4.4f, 8.4f), seed + 50 + k, 0.24f);
            for (int k = 0; k < 2; k++)
                c.Box(k == 0 ? iron : rust[0], 15.8f + 1.4f * Hash(k, seed + 1), Bed + 3.4f + Hash(k, seed + 2), -6f + 11f * k, 4.2f, 0.2f, 5f, -30f + 50f * Hash(k, seed + 3), 40f * Hash(k, seed + 4), 60f * (Hash(k, seed + 5) - 0.5f));
            // A lamp on a bracket at the near end, and stripes under it.
            c.Bar(iron, 18f, 12.6f, -10.4f, 14.9f, 13.4f, -10.4f, 0.28f).Box(iron, 14.9f, 13f, -10.4f, 0.9f, 0.5f, 0.9f).Box(warm, 14.9f, 12.68f, -10.4f, 0.65f, 0.16f, 0.65f);
            c.Box(iron, 16.6f, -4f, -10.6f, 1.2f, 34f, 0.9f).Box(hazard, 15.95f, -9f, -10.6f, 0.14f, 6f, 0.8f);
        }

        /// <summary>Crushed cubes in courses, strapped, one livery to a stretch with the odd stray in it.</summary>
        void Bales(Shears c, Transform root, int seed, int build)
        {
            Material main = paint[(build * 2 + (c.S > 0f ? 0 : 1)) % 4];
            for (int r = 0; r < 5; r++)
            {
                float y = Bed + 4.2f + 8.4f * r, shift = r % 2 * 2.4f - 1.2f;
                for (int k = 0; k < 2; k++)
                {
                    int id = r * 2 + k;
                    float h = Hash(id, seed), z = (k - 0.5f) * 10.6f + shift, face = 14.7f + 1.5f * Hash(id, seed + 1) + 0.09f * Mathf.Max(0f, y);
                    Material m = h < 0.7f ? main : h < 0.88f ? rust[0] : rust[1];
                    if (r == 3 && k == 1)
                    {
                        // This one is badly stacked, and drops as you come up to it.
                        Transform loose = Mover(root, "Loose", new Vector3(0f, y, z));
                        var one = new Shears(c.S);
                        Bale(one, main, 14.4f, 0f, 0f, seed + 90);
                        one.On(loose);
                        Part(root, "Dust", Look.CloudCard(seed), cloud, c.At(15f, y - 4.2f, z), Vector3.zero, new Vector3(4.6f, 2f, 1f));
                        continue;
                    }
                    Bale(c, m, face, y, z, seed + id * 3);
                }
            }
        }

        void Bale(Shears c, Material m, float x, float y, float z, int seed)
        {
            Crush(c, m, x, y, z, new Vector3(6.4f, 8.1f, 10.3f), seed, 0.13f);
            for (int k = -1; k <= 1; k += 2) c.Box(iron, x + 0.16f, y, z + k * 2.6f, 0.24f, 7.9f, 0.6f).Box(iron, x + 0.05f, y + 1.3f * k, z + k * 2.6f, 0.34f, 0.8f, 1.1f);
        }

        /// <summary>Airlock doors, hundreds of them, stood up in their frames edge to edge.</summary>
        void Doors(Shears c, Transform root, int seed)
        {
            const float high = 7f, along = 5.5f;
            for (int r = 0; r < 6; r++)
                for (int k = 0; k < 4; k++)
                {
                    int id = r * 4 + k;
                    float y = Bed + 4.4f + high * r, z = (k - 1.5f) * along, x = 15.1f + 0.5f * Hash(id, seed) + 0.07f * Mathf.Max(0f, y);
                    bool opens = r == 3 && k == 1;
                    if (opens) x = 14.9f;
                    AirlockFrame(c, x, y, z, id + seed);
                    Material leaf = Hash(id, seed + 2) < 0.3f ? rust[0] : Hash(id, seed + 2) < 0.9f ? paint[seed / 37 % 2 + 1] : paint[3];
                    if (!opens) { Leaf(c, leaf, x + 0.55f, y, z, -1f, id); Leaf(c, leaf, x + 0.55f, y, z, 1f, id); continue; }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Transform t = Mover(root, s < 0 ? "Fore" : "Aft", Vector3.zero);
                        var one = new Shears(c.S);
                        Leaf(one, leaf, x + 0.55f, y, z, s, id);
                        one.On(t);
                    }
                    // Behind it a lock with its lamp still burning.
                    c.Of(warm).Face(c.At(x + 2.6f, y - 2.4f, z - 1.7f), c.At(x + 2.6f, y - 2.4f, z + 1.7f), c.At(x + 2.6f, y + 2.4f, z + 1.7f), c.At(x + 2.6f, y + 2.4f, z - 1.7f), new Vector3(-c.S, 0f, 0f));
                    for (int b = 0; b < 3; b++) c.Box(hollow, x + 2.3f, y - 1.6f + 1.6f * b, z, 0.3f, 0.35f, 3.4f);
                    Part(root, "Light", Look.HaloCard, ray, c.At(x - 0.2f, y, z), Vector3.zero, new Vector3(9f, 9f, 1f));
                }
        }

        void AirlockFrame(Shears c, float x, float y, float z, int id)
        {
            const float hy = 3.3f, hz = 2.55f, cut = 1.05f;
            var edge = new[] { new Vector2(-hz + cut, -hy), new Vector2(hz - cut, -hy), new Vector2(hz, -hy + cut), new Vector2(hz, hy - cut), new Vector2(hz - cut, hy), new Vector2(-hz + cut, hy), new Vector2(-hz, hy - cut), new Vector2(-hz, -hy + cut) };
            for (int i = 0; i < 8; i++)
            {
                Vector2 a = edge[i], b = edge[(i + 1) % 8];
                c.Bar(rust[1], x + 0.4f, y + a.y, z + a.x, x + 0.4f, y + b.y, z + b.x, 0.62f);
            }
            c.Box(hollow, x + 3.2f, y, z, 0.3f, high(hy), 5.4f);
            if (Hash(id, 22) < 0.4f) c.Box(hazard, x + 0.1f, y - hy + 0.12f, z, 0.24f, 0.5f, 2.6f);
            c.Box(iron, x + 0.05f, y + 0.4f, z + hz + 0.02f, 0.3f, 0.8f, 0.36f);
            if (Hash(id, 23) < 0.16f) c.Box(warm, x - 0.12f, y + 0.6f, z + hz + 0.02f, 0.1f, 0.2f, 0.2f);
            float high(float h) => h * 2f + 0.4f;
        }

        /// <summary>Half of a door: a braced panel with its corners cut, the seal down its inner edge, and on some a brace or a handle.</summary>
        void Leaf(Shears c, Material m, float x, float y, float z, float s, int id)
        {
            float mid = z + s * 1.12f;
            c.Box(m, x + 0.15f, y, mid, 0.3f, 4.5f, 2.16f);
            for (int k = -1; k <= 1; k += 2) c.Box(m, x + 0.15f, y + k * 2.55f, z + s * 0.76f, 0.3f, 0.7f, 1.44f);
            c.Box(iron, x - 0.04f, y, z + s * 0.12f, 0.16f, 5.6f, 0.16f);
            if (Hash(id, 25) < 0.3f) c.Bar(iron, x - 0.05f, y - 2f, mid - 0.8f, x - 0.05f, y - 0.5f, mid + 0.8f, 0.2f).Bar(iron, x - 0.05f, y + 2f, mid - 0.8f, x - 0.05f, y + 0.5f, mid + 0.8f, 0.2f);
            if (Hash(id, 24) < 0.5f) c.Box(iron, x - 0.12f, y + 0.1f, mid + s * 0.2f, 0.18f, 0.2f, 1f, 0f, 0f, 35f);
        }

        /// <summary>Engine bells laid on their sides, mouths to the lane, nested like pipes in a yard.</summary>
        void Bells(Shears c, int seed)
        {
            Quaternion face = Quaternion.FromToRotation(Vector3.up, new Vector3(-c.S, 0f, 0f));
            for (int r = 0; r < 5; r++)
                for (int k = 0; k < 2; k++)
                {
                    int id = r * 3 + k;
                    float big = 3.6f + 0.5f * Hash(id, seed), y = Bed + 4.8f + 8.6f * r, z = (k - 0.5f) * 10.4f + (r % 2 == 0 ? -1.2f : 1.2f), mouth = 14.9f + 1.3f * Hash(id, seed + 1) + 0.07f * Mathf.Max(0f, y);
                    Quaternion q = Quaternion.Euler(0f, 16f * (Hash(id, seed + 2) - 0.5f), 12f * (Hash(id, seed + 3) - 0.5f)) * face;
                    Vector3 foot = c.At(mouth + 5.2f, y, z);
                    Material m = Hash(id, seed + 4) < 0.2f ? paint[1] : rust[1];
                    c.Of(m).Lathe(new[] { new Vector2(big * 0.34f, 0.4f), new Vector2(big * 0.56f, 1.7f), new Vector2(big * 0.8f, 3.3f), new Vector2(big * 0.94f, 4.7f) }, 14, foot, q);
                    c.Of(iron).Lathe(new[] { new Vector2(big * 0.94f, 4.7f), new Vector2(big * 1.06f, 4.75f), new Vector2(big * 1.04f, 4.95f), new Vector2(big * 0.93f, 4.9f) }, 14, foot, q);
                    c.Of(iron).Lathe(new[] { new Vector2(big * 0.67f, 2.3f), new Vector2(big * 0.62f, 2.35f), new Vector2(big * 0.68f, 2.6f) }, 14, foot, q);
                    c.Of(hollow).Lathe(new[] { new Vector2(0f, 0.8f), new Vector2(big * 0.45f, 0.9f) }, 10, foot, q);
                    // The injector plate at the bottom of the throat.
                    for (int j = 0; j < 3; j++) { float a = j * 2.09f + id; c.Of(rust[0]).Beam(foot + q * new Vector3(Mathf.Cos(a) * big * 0.3f, 1f, Mathf.Sin(a) * big * 0.3f), foot + q * new Vector3(0f, 1.1f, 0f), 0.24f); }
                }
            // Racking that keeps them there.
            for (int k = 0; k < 3; k++) c.Box(iron, 17.2f, 0f, -10.4f + 10.4f * k, 1.4f, 40f, 0.5f);
            for (int r = 0; r < 5; r++) c.Box(iron, 17.2f, Bed + 0.5f + 8.6f * r, 0f, 1.6f, 0.4f, 21f);
        }

        /// <summary>Frames stripped of their plates, leaning in ranks with what the cutters left still hanging on them.</summary>
        void Ribs(Shears c, int seed)
        {
            const int points = 8;
            Vector3 P(int rib, float t)
            {
                float y = Mathf.Lerp(Bed - 0.5f, Rim + 4f * Hash(rib, seed) - 1f, t), bow = Mathf.Sin(t * Mathf.PI);
                return new Vector3(18.6f - 3.5f * bow, y, -9f + 3.6f * rib + 1.6f * t);
            }
            for (int b = 0; b < 6; b++)
            {
                var p = new Vector3[points];
                var r = new float[points];
                for (int i = 0; i < points; i++) { Vector3 v = P(b, i / (points - 1f)); p[i] = c.At(v.x, v.y, v.z); r[i] = 0.62f - 0.24f * i / (points - 1f); }
                c.Of(rust[1 + b % 2]).Tube(p, r, 5, 1.7f);
                // Web behind the flange, with holes to lighten it.
                for (int i = 0; i + 1 < points; i++)
                {
                    Vector3 u = P(b, i / (points - 1f)), v = P(b, (i + 1f) / (points - 1f));
                    c.Bar(iron, u.x + 1.5f, u.y, u.z, v.x + 1.5f, v.y, v.z, 0.32f).Bar(iron, u.x + 0.3f, u.y, u.z, v.x + 1.5f, v.y, v.z, 0.24f);
                }
            }
            for (int k = 1; k < 7; k++)
            {
                float t = k / 7f;
                Vector3 a = P(0, t), b = P(5, t);
                if (k % 3 != 0) c.Bar(rust[0], a.x + 0.5f, a.y, a.z - 0.8f, b.x + 0.5f, b.y, b.z + 0.8f, 0.42f);
                for (int g = 0; g < 5; g++)
                {
                    if (Hash(k * 5 + g, seed + 1) > 0.3f) continue;
                    // A plate the torch missed, its lower edge curled.
                    Vector3 p0 = P(g, t), p1 = P(g + 1, t), q0 = P(g, t + 0.14f), q1 = P(g + 1, t + 0.14f);
                    float curl = 0.6f * Hash(g, k);
                    c.Of(paint[seed / 37 % 4]).Sheet(c.At(p0.x + 0.7f, p0.y, p0.z), c.At(p1.x + 0.4f + curl, p1.y + 0.8f, p1.z), c.At(q1.x + 0.8f, q1.y, q1.z), c.At(q0.x + 0.8f, q0.y - 0.5f, q0.z));
                }
            }
            // Behind them, more of the same lying on its side.
            for (int i = 0; i < 5; i++) Crush(c, rust[i % 2], 18f, Bed + 6f + 8f * i, (i % 2 - 0.5f) * 9f, new Vector3(5f, 7f, 13f), seed + 20 + i, 0.3f);
        }

        /// <summary>Whole small ships pressed flat and piled like boards.</summary>
        void Flattened(Shears c, Transform still, int seed)
        {
            for (int i = 0; i < 5; i++)
            {
                float y = Bed + 5f + 8.6f * i, wide = 6.4f + 1.2f * Hash(i, seed), z = 3f * (Hash(i, seed + 1) - 0.5f);
                float out_ = 14.9f + wide * 1.02f + 0.07f * Mathf.Max(0f, y);
                int kind = i;
                var at = Matrix4x4.TRS(c.At(out_, y, z), Quaternion.Euler(4f * (Hash(i, seed + 2) - 0.5f), 0f, c.S * 10f * (Hash(i, seed + 3) - 0.35f)), Vector3.one);
                Hulk(c, at, 10.2f, t => wide * (kind % 2 == 0 ? Mathf.Lerp(0.45f, 1f, Ease(-1f, -0.2f, t)) : Mathf.Lerp(1f, 0.5f, Ease(0.1f, 1f, t))), 0.55f, 5, i % 2 == 0 ? paint[(i / 2 + seed) % 4] : rust[1], rust[0], seed + i * 7, 0.08f);
                // A fin folded over the one below.
                c.Box(rust[(i + 1) % 3], out_ - wide * 0.5f, y + 2.6f, z + 3f, wide * 0.8f, 0.22f, 4.6f, 14f, 12f, 8f);
                c.Bar(iron, out_ - wide * 0.6f, y + 1.6f, z - 7f, out_ - wide * 0.3f, y + 2.6f, z + 7f, 0.34f);
            }
            for (int k = 0; k < 2; k++) Kitbash.Of("CraizanStar_Base2").Fit(8f).Coat(rust[1 + k]).Put(still, c.At(20.6f, -2f + 13f * k, 4f - 8f * k), new Vector3(0f, 90f, 90f));
        }

        /// <summary>The flank of one great ship laid along the wall from floor to rim: broad plates, belts of armour, and her ports.</summary>
        void Flank(Shears c, int seed, int build)
        {
            const float tall = 19f, flat = 0.4f, mid = 23.4f;
            var at = Matrix4x4.TRS(c.At(mid, -1f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one);
            Hulk(c, at, 11.1f, t => tall, flat, 4, build == 0 ? rust[1] : paint[c.S > 0f ? 2 : 1], rust[0], seed, 0.05f);
            // How far out her side is at a height, so that what is fixed to it lies on it.
            float Side(float y) => mid - tall * flat * Mathf.Sqrt(Mathf.Max(0f, 1f - (y + 1f) * (y + 1f) / (tall * tall)));
            foreach (float y in new[] { -7f, 6f }) c.Box(iron, Side(y) + 0.1f, y, 0f, 0.7f, 1.1f, 22f, y > 0f ? 12f : -12f);
            for (int k = 0; k < 6; k++) c.Box(hollow, Side(2f) + 0.15f, 2f, -9.2f + 3.6f * k, 0.5f, 0.9f, 1.5f, 6f);
            if (build == 0) c.Box(soot, Side(-2f) + 0.2f, -2f, 3f, 0.6f, 4.4f, 6.4f);
        }

        // ---------------------------------------------------------------- over the rims

        /// <summary>A whole hull laid across the gorge, resting on both rims.</summary>
        void Across(int i)
        {
            Transform t = Node("Hull Across", Vector3.zero);
            string family = i % 2 == 0 ? "VoidWhale" : "GalacticLeopard";
            Transform ship = i == 1 ? null : Fleet.Make(t, family, i * 2 + 1, i == 0 ? Livery.Red : Livery.Blue, 58f, 0f);
            if (ship != null)
            {
                ship.localPosition = new Vector3(2f - 3f * i, 37f, 0f);
                ship.localRotation = Quaternion.Euler(8f, 90f + 14f * (i - 1), 12f);
            }
            else
            {
                var c = new Shears(1f);
                var at = Matrix4x4.TRS(new Vector3(2f, 33.5f, 0f), Quaternion.Euler(4f, 82f, 0f), Vector3.one);
                Hulk(c, at, 29f, u => 7.4f * Mathf.Lerp(0.5f, 1f, Ease(-1f, -0.35f, u)) * Mathf.Lerp(1f, 0.72f, Ease(0.4f, 1f, u)), 0.92f, 12, paint[(i + 1) % 4], rust[1], 300 + i, 0.24f);
                // Its spine, a tower bent over, and the bells still on the stern.
                c.Of(iron).Beam(at.MultiplyPoint3x4(new Vector3(0f, 7f, -20f)), at.MultiplyPoint3x4(new Vector3(0f, 7.2f, 24f)), 1.1f);
                c.Of(rust[2]).Box(at.MultiplyPoint3x4(new Vector3(0f, 9.4f, 10f)), new Vector3(4f, 5f, 8f), Quaternion.Euler(4f, 82f, 14f)).Box(at.MultiplyPoint3x4(new Vector3(1f, 12.6f, 9f)), new Vector3(5.4f, 1.6f, 5f), Quaternion.Euler(4f, 82f, 14f));
                for (int k = -1; k <= 1; k += 2)
                    c.Of(iron).Lathe(new[] { new Vector2(1f, 0f), new Vector2(1.7f, 1.6f), new Vector2(2.4f, 4f) }, 12, at.MultiplyPoint3x4(new Vector3(k * 2.4f, 0f, 28f)), Quaternion.Euler(0f, 82f, 0f) * Quaternion.Euler(90f, 0f, 0f));
                c.On(t);
            }
            // Slings and chocks at each rim.
            var hold = new Shears(1f);
            for (int s = -1; s <= 1; s += 2)
            {
                Crush(hold, rust[0], s * 22f - 4f, 25f, 0f, new Vector3(8f, 5f, 12f), 320 + i * 2 + s, 0.25f, true);
                hold.Of(iron).Beam(new Vector3(s * 21f, 44f, -4f), new Vector3(s * 27f, 23f, -7f), 0.36f).Beam(new Vector3(s * 21f, 44f, 4f), new Vector3(s * 27f, 23f, 7f), 0.36f);
            }
            hold.On(t);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (3.3f * i + 1.6f) * Bay)));
        }

        /// <summary>A travelling crane on the rim rails, with its magnet out over the gorge and a slab on it.</summary>
        void Gantry(int i)
        {
            Transform t = Node("Crane", Vector3.zero);
            Transform frame = Mover(t, "Frame", Vector3.zero);
            var c = new Shears(1f);
            const float low = 30f, high = 33.4f, reach = 23f;
            for (int d = -1; d <= 1; d += 2)
            {
                float z = d * 1.9f;
                Sculpt s = c.Of(rust[2]);
                s.Beam(new Vector3(-reach, low, z), new Vector3(reach, low, z), 0.6f).Beam(new Vector3(-reach + 2f, high, z), new Vector3(reach - 2f, high, z), 0.5f);
                for (int k = 0; k < 11; k++)
                {
                    float x = -20f + 4f * k, side = k % 2 == 0 ? low : high;
                    if (k < 10) c.Of(iron).Beam(new Vector3(x, side, z), new Vector3(x + 4f, low + high - side, z), 0.26f);
                    c.Of(iron).Beam(new Vector3(x, low, z), new Vector3(x, high, z), 0.2f);
                    if (d < 0) c.Of(iron).Beam(new Vector3(x, high, -1.9f), new Vector3(x, high, 1.9f), 0.2f);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Legs spread to a bogie on each rail.
                float x = s * 19.6f;
                for (int d = -1; d <= 1; d += 2)
                {
                    c.Of(rust[2]).Beam(new Vector3(x, low, d * 1.9f), new Vector3(x, Rim + 7f, d * 3.6f), 0.7f);
                    c.Of(iron).Box(new Vector3(x, Rim + 6f, d * 3.6f), new Vector3(1.3f, 1f, 2.4f));
                    c.Of(hazard).Box(new Vector3(x - s * 0.72f, Rim + 6.9f, d * 3.6f), new Vector3(0.12f, 0.7f, 2.2f));
                }
                c.Of(iron).Beam(new Vector3(x, Rim + 7f, -3.6f), new Vector3(x, Rim + 7f, 3.6f), 0.5f);
            }
            // The driver's cab slung under one end, and working lamps along the lower chord.
            float cab = i % 2 == 0 ? 14f : -14f;
            c.Of(paint[3]).Box(new Vector3(cab, 27.8f, -0.4f), new Vector3(3.4f, 2.6f, 3f)).Box(new Vector3(cab, 29.3f, -0.2f), new Vector3(3.8f, 0.4f, 3.6f));
            c.Of(hollow).Box(new Vector3(cab, 28f, -1.95f), new Vector3(2.8f, 1.1f, 0.12f));
            for (int k = -1; k <= 1; k += 2) c.Of(warm).Box(new Vector3(k * 7f, 29.55f, -1.9f), new Vector3(0.9f, 0.22f, 0.5f));
            c.On(frame);
            Weld(frame);

            var one = new Crane { Z = Back + (3.3f * i + 3.2f) * Bay, From = -8f + 8f * i, Seed = i * 1.9f, Hold = 1.5f + i };
            one.To = one.X = one.From;
            one.Trolley = Mover(t, "Trolley", new Vector3(one.X, low - 0.4f, 0f));
            var car = new Shears(1f);
            car.Of(iron).Box(Vector3.zero, new Vector3(3.6f, 0.7f, 4.6f)).Box(new Vector3(0f, 0.9f, 0f), new Vector3(2.2f, 1.2f, 2.6f));
            car.Of(rust[1]).Tube(new[] { new Vector3(-1.5f, 1.1f, 0f), new Vector3(1.5f, 1.1f, 0f) }, new[] { 0.85f, 0.85f }, 10);
            car.On(one.Trolley);
            one.Hang = Mover(one.Trolley, "Hang", new Vector3(0f, -0.3f, 0f));
            var load = new Shears(1f);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f + 0.785f;
                load.Of(iron).Beam(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f), new Vector3(Mathf.Cos(a) * 0.5f, -6.4f, Mathf.Sin(a) * 0.5f), 0.12f);
                load.Of(iron).Beam(new Vector3(0f, -6.6f, 0f), new Vector3(Mathf.Cos(a) * 1.9f, -8f, Mathf.Sin(a) * 1.9f), 0.2f);
            }
            load.Of(rust[2]).Box(new Vector3(0f, -6.6f, 0f), new Vector3(1.8f, 0.8f, 1.2f));
            load.Of(iron).Lathe(new[] { new Vector2(0f, -7.7f), new Vector2(1f, -7.6f), new Vector2(1.2f, -8f), new Vector2(2.5f, -8.1f), new Vector2(2.6f, -8.9f), new Vector2(0f, -8.9f) }, 16, Vector3.zero, Quaternion.identity);
            load.Of(hazard).Lathe(new[] { new Vector2(2.63f, -8.25f), new Vector2(2.66f, -8.7f) }, 16, Vector3.zero, Quaternion.identity);
            Crush(load, paint[i % 3], -3.4f, -9.7f, 0f, new Vector3(6.8f, 1.6f, 5f), 340 + i, 0.24f, true);
            load.On(one.Hang);
            one.It = Aim(Stream(t, new Vector3(0f, 0f, one.Z)));
            cranes.Add(one);
        }

        /// <summary>A chute down the wall from the sorting deck, with scrap coming off its lip.</summary>
        void Spill(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Chute", Vector3.zero);
            Transform frame = Mover(t, "Frame", Vector3.zero);
            var c = new Shears(side);
            var way = new[] { new Vector2(25f, 26f), new Vector2(19.4f, 19f), new Vector2(16.4f, 10f), new Vector2(15.4f, 2f) };
            for (int k = 0; k + 1 < way.Length; k++)
            {
                Vector2 a = way[k], b = way[k + 1];
                c.Of(rust[2]).Sheet(c.At(a.x, a.y, -1.7f), c.At(a.x, a.y, 1.7f), c.At(b.x, b.y, 1.5f), c.At(b.x, b.y, -1.5f));
                for (int d = -1; d <= 1; d += 2)
                {
                    c.Of(rust[1]).Sheet(c.At(a.x, a.y, d * 1.7f), c.At(b.x, b.y, d * 1.5f), c.At(b.x - 0.9f, b.y + 0.6f, d * 1.6f), c.At(a.x - 0.9f, a.y + 0.8f, d * 1.9f));
                    c.Bar(iron, a.x - 0.9f, a.y + 0.8f, d * 1.9f, b.x - 0.9f, b.y + 0.6f, d * 1.6f, 0.26f);
                }
                c.Bar(iron, b.x + 0.2f, b.y, -1.9f, b.x + 0.2f, b.y, 1.9f, 0.4f).Bar(iron, b.x, b.y - 0.3f, 1.8f, b.x + 3.6f, b.y - 3f, 1.8f, 0.3f).Bar(iron, b.x, b.y - 0.3f, -1.8f, b.x + 3.6f, b.y - 3f, -1.8f, 0.3f);
            }
            c.Box(paint[3], 25.4f, 28f, 0f, 5f, 4f, 5.6f).Box(iron, 22.8f, 27.2f, 0f, 0.4f, 2f, 4f);
            for (int k = 0; k < 7; k++) c.Box(rust[k % 3], 14.6f + 0.5f * k, Bed + 2f + 0.5f * k, 2.4f * (Hash(k, 71 + i) - 0.5f) * 2f, 2.4f, 0.3f, 1.8f, 40f * Hash(k, 72), 60f * Hash(k, 73), 30f);
            c.On(frame);
            Weld(frame);
            var one = new Chute { Side = side, Seed = 0.37f * i, Bits = new Transform[7] };
            for (int k = 0; k < one.Bits.Length; k++)
            {
                one.Bits[k] = Mover(t, "Bit", c.At(15f, 0f, 0f));
                var bit = new Shears(1f);
                bit.Of(k % 2 == 0 ? rust[2] : paint[k % 4]).Box(Vector3.zero, new Vector3(0.9f, 0.12f, 0.7f)).Box(new Vector3(0.3f, 0.2f, 0f), new Vector3(0.12f, 0.5f, 0.66f));
                bit.On(one.Bits[k]);
            }
            one.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 4f)));
            chutes.Add(one);
        }

        /// <summary>A cutting station: a bracketed stage with a jointed arm, its torch on the wall and sparks going down it.</summary>
        void Cutter(int i)
        {
            float side = i % 2 * 2f - 1f, y = new[] { 7f, -8f, 11f, -3f, 3f }[i];
            Transform t = Node("Cutting Station", Vector3.zero);
            Transform frame = Mover(t, "Frame", Vector3.zero);
            var c = new Shears(side);
            c.Box(iron, 15.9f, y - 2.4f, 0f, 3.4f, 0.3f, 5f).Bar(iron, 14.4f, y - 2.5f, -2.3f, 17.8f, y - 6f, -2.3f, 0.35f).Bar(iron, 14.4f, y - 2.5f, 2.3f, 17.8f, y - 6f, 2.3f, 0.35f);
            for (int k = -2; k <= 2; k++) c.Bar(iron, 14.3f, y - 2.3f, k * 1.2f, 14.3f, y - 1.1f, k * 1.2f, 0.1f);
            c.Bar(iron, 14.3f, y - 1.1f, -2.4f, 14.3f, y - 1.1f, 2.4f, 0.14f).Bar(iron, 14.3f, y - 1.7f, -2.4f, 14.3f, y - 1.7f, 2.4f, 0.1f);
            c.Box(paint[3], 16.4f, y - 1.4f, 1.5f, 1.4f, 1.7f, 1.3f).Box(iron, 15.8f, y - 1.2f, -1.7f, 0.8f, 2.2f, 0.8f);
            for (int k = 0; k < 2; k++) c.Of(paint[0]).Tube(new[] { c.At(16.6f + 0.7f * k, y - 2.2f, 2.8f), c.At(16.6f + 0.7f * k, y - 0.6f, 2.8f), c.At(16.6f + 0.7f * k, y - 0.4f, 2.8f) }, new[] { 0.32f, 0.32f, 0.1f }, 8);
            c.On(frame);
            Weld(frame);
            var one = new Torch { Side = side, Seed = i * 2.7f };
            one.Arm = Mover(t, "Arm", c.At(15.8f, y, -1.7f));
            var arm = new Shears(side);
            arm.Bar(rust[2], 0f, 0f, 0f, -0.5f, 1.9f, -1.6f, 0.42f).Bar(rust[2], -0.5f, 1.9f, -1.6f, 0.3f, 1.2f, -3.5f, 0.3f).Bar(iron, 0.3f, 1.2f, -3.5f, 0.75f, 0.9f, -3.9f, 0.16f);
            arm.Of(iron).Lump(arm.At(-0.5f, 1.9f, -1.6f), Vector3.one * 0.42f, Quaternion.identity, 0f, 8, 5);
            arm.On(one.Arm);
            Vector3 tip = new Vector3(side * 0.75f, 0.9f, -3.95f);
            one.Tip = Part(one.Arm, "Torch", Look.HaloCard, ray, tip + new Vector3(-side * 0.4f, 0f, -0.2f), Vector3.zero, Vector3.one * 5f).GetComponent<MeshRenderer>();
            one.Wall = Part(one.Arm, "Lit Wall", Look.HaloCard, ray, tip + new Vector3(0f, -2f, -0.6f), new Vector3(0f, side * 60f, 0f), new Vector3(17f, 21f, 1f)).GetComponent<MeshRenderer>();
            one.Sparks = new Transform[16];
            one.R = new MeshRenderer[16];
            for (int k = 0; k < 16; k++)
            {
                one.Sparks[k] = Part(t, "Spark", MeshKit.Octa(0.5f, 0.5f, 0.5f), spark, Vector3.zero, Vector3.zero, new Vector3(0.09f, 0.7f, 0.09f));
                one.R[k] = one.Sparks[k].GetComponent<MeshRenderer>();
            }
            one.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.8f) * Span / 5f)));
            torches.Add(one);
        }

        /// <summary>Furnace stacks beyond the rims, each with its smoke, among heaps with whole bows sticking out of them.</summary>
        void Stack(int i)
        {
            float side = i % 2 * 2f - 1f, x = 40f + 26f * Hash(i, 80), high = 26f + 22f * Hash(i, 81);
            Transform t = Node("Stack", Vector3.zero);
            Transform frame = Mover(t, "Frame", Vector3.zero);
            var c = new Shears(side);
            Vector3 foot = c.At(x, 20f, 0f);
            c.Of(rust[0]).Lathe(new[] { new Vector2(3.8f, 0f), new Vector2(3f, high * 0.4f), new Vector2(2.4f, high * 0.94f), new Vector2(2.9f, high * 0.97f), new Vector2(2.9f, high), new Vector2(2.2f, high) }, 14, foot, Quaternion.identity);
            for (int k = 1; k < 5; k++) { float u = k / 5f, r = Mathf.Lerp(3.8f, 2.4f, u) + 0.28f; c.Of(iron).Lathe(new[] { new Vector2(r - 0.3f, high * u - 0.4f), new Vector2(r, high * u - 0.35f), new Vector2(r, high * u + 0.35f), new Vector2(r - 0.3f, high * u + 0.4f) }, 14, foot, Quaternion.identity); }
            c.Bar(iron, x - 3.2f, 21f, -2.4f, x - 2.4f, 20f + high, -1.6f, 0.3f);
            Hulk(c, Matrix4x4.TRS(c.At(x - 11f, 30f, 7f), Quaternion.Euler(-64f, side * 30f, 20f), Vector3.one), 13f, u => 4.6f * Mathf.Lerp(1f, 0.22f, Ease(-0.2f, 1f, u)), 0.7f, 7, paint[i % 4], rust[1], 400 + i, 0.18f);
            for (int k = 0; k < 4; k++) Crush(c, rust[k % 3], x - 14f + 6f * k, 24f + 3f * Hash(k, i + 82), -8f + 5f * (k % 3), new Vector3(9f, 9f, 9f), 420 + i * 4 + k, 0.4f, true);
            c.On(frame);
            Weld(frame);
            Item it = Stream(t, new Vector3(0f, 0f, Back + (i + 0.4f) * Span / 10f));
            for (int k = 0; k < 3; k++)
            {
                Transform puff = Part(t, "Smoke", Look.CloudCard(i + k), cloud, c.At(x, 20f + high, 0f) + new Vector3(4f + 7f * k, 4f + 5f * k, 0.5f * k), new Vector3(0f, 0f, 70f * k + 40f * i), new Vector3(5f + 3f * k, 4f + 2f * k, 1f));
                smog.Add(new Soft { It = it, R = puff.GetComponent<MeshRenderer>(), Strength = 0.5f - 0.12f * k });
            }
        }

        void Smog()
        {
            // Haze between the layers: down the faces of the walls, and under the hulls that lie across the rims.
            for (int i = 0; i < 20; i++)
            {
                bool rim = i % 5 == 4;
                float side = i % 2 * 2f - 1f, x = rim ? 12f * (Hash(i, 100) * 2f - 1f) : side * (17f + 3f * Hash(i, 100)), y = rim ? 25f + 3f * Hash(i, 101) : Mathf.Lerp(-15f, 15f, Hash(i, 101));
                Transform t = Part(transform, "Haze", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 40f * (Hash(i, 102) - 0.5f)), new Vector3(rim ? 20f : 12f, rim ? 6f : 10f, 1f));
                smog.Add(new Soft { It = Stream(t, new Vector3(x, y, Back + (i + 0.5f) * Span / 20f)), R = t.GetComponent<MeshRenderer>(), Strength = 0.24f });
            }
            for (int i = 0; i < 18; i++)
            {
                // Lying in the bottom and hanging under the rims, never across the middle.
                float a = i % 3 == 0 ? Mathf.Lerp(0.9f, 2.2f, Hash(i, 90)) : Mathf.Lerp(-2.7f, -0.45f, Hash(i, 90));
                Transform t = Part(transform, "Smog", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 30f * (Hash(i, 91) - 0.5f)), new Vector3(9f + 6f * Hash(i, 92), 3f + 2f * Hash(i, 93), 1f));
                Item it = Stream(t, Around(a, 17f + 4f * Hash(i, 94), Back + (i + 0.5f) * Span / 18f), default, 0.95f + 0.2f * Hash(i, 95));
                smog.Add(new Soft { It = it, R = t.GetComponent<MeshRenderer>(), Strength = 0.16f + 0.12f * Hash(i, 96) });
            }
        }

        // ---------------------------------------------------------------- the horizon

        const int Courses = 26, Around0 = 12, Seam = 7;
        const float Stern = -13f, Course = 3.4f, Uncut = 44f, Lowest = -2f, Crawl = 0.42f;

        /// <summary>Half the Carcass's width at a height: a broad stern, long flanks, and a bow like an axe.</summary>
        static float Beamed(float y)
        {
            float s = Mathf.InverseLerp(Stern, Stern + Courses * Course, y);
            return Mathf.Lerp(14f, 17.5f, Ease(0f, 0.2f, s)) - 3.5f * Ease(0.42f, 0.5f, s) - 4.5f * Ease(0.66f, 0.8f, s) - 8f * Ease(0.84f, 1f, s);
        }
        static Vector3 Skin(float y, float k)
        {
            float a = Mathf.Lerp(-1.5f, 1.5f, k / Around0), w = Beamed(y);
            return new Vector3(Mathf.Sin(a) * w, y, -Mathf.Cos(a) * w * 0.55f);
        }

        void Carcass()
        {
            end = Node("Carcass", Vector3.zero);
            const int tones = 7;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.35f), Color.Lerp(Rust(t), t.Accent, 0.3f * u) * 0.95f, 0.1f + 0.8f * u));
            }
            Material hot = Distant(t => Color.Lerp(t.Accent, Color.white, 0.55f) * 2.2f), glow = Distant(t => Color.Lerp(t.Accent, new Color(1f, 0.45f, 0.15f), 0.55f) * 0.9f);
            var fixed_ = new MeshKit[tones];
            for (int i = 0; i < tones; i++) fixed_[i] = new MeshKit();
            void Lay3(MeshKit[] on, int shade, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => (on[shade] ?? (on[shade] = new MeshKit())).Quad(a, b, c, d, Vector3.back);
            int Shade(int r, int k)
            {
                // The late sun is low on the left; every plate took the years a little differently.
                float a = Mathf.Lerp(-1.5f, 1.5f, (k + 0.5f) / Around0), lit = 0.42f + 0.5f * Mathf.Cos(a + 0.8f) + 0.3f * (Hash(r * 13 + k, 500) - 0.5f);
                return Mathf.Clamp((int)(lit * tones), 1, tones - 1);
            }
            for (int r = 0; r < Courses; r++)
            {
                float y0 = Stern + r * Course, y1 = y0 + Course;
                bool goes = y0 >= Lowest - 0.1f;
                MeshKit[] off = goes ? new MeshKit[tones] : fixed_;
                for (int k = 0; k < Around0; k++)
                {
                    bool right = k >= Seam;
                    if (right && y0 >= Uncut) continue;
                    MeshKit[] on = right ? off : fixed_;
                    Lay3(on, Shade(r, k), Skin(y0 + 0.14f, k + 0.04f), Skin(y0 + 0.14f, k + 0.96f), Skin(y1, k + 0.96f), Skin(y1, k + 0.04f));
                    Lay3(on, 0, Skin(y0, k) + Vector3.forward * 0.3f, Skin(y0, k + 1) + Vector3.forward * 0.3f, Skin(y1, k + 1) + Vector3.forward * 0.3f, Skin(y1, k) + Vector3.forward * 0.3f);
                }
                if (goes && y0 < Uncut)
                {
                    Transform row = Mover(end, "Course", new Vector3(0f, y0, 0f));
                    for (int i = 0; i < tones; i++) if (off[i] != null) MeshKit.Child(row, "Plate", off[i].Build("carcass plate"), tone[i], new Vector3(0f, -y0, 0f), Vector3.zero);
                    rows.Add(new Row { T = row, Y = y0 });
                }
                // What the cut lays open: a deck to each course, bulkheads between, and here and there a compartment with torchlight in it.
                float left = Skin(y0, Seam).x, out0 = Beamed(y0) * 0.95f, out1 = Beamed(y1) * 0.95f;
                Vector3 In(float x, float y, float z) => new Vector3(x, y, z);
                Lay3(fixed_, 0, In(left - 1f, y0, 2f), In(out0, y0, 2f), In(out1, y1, 2f), In(left - 1f, y1, 2f));
                Lay3(fixed_, 4, In(left, y0, -1f), In(out0, y0, -1f), In(out0, y0 + 0.42f, -1f), In(left, y0 + 0.42f, -1f));
                for (int k = 0; k < 4; k++)
                {
                    float x = Mathf.Lerp(left, out0, (k + 0.6f * Hash(r, k + 510)) / 4f), wide = (out0 - left) / 4f;
                    Lay3(fixed_, 3, In(x, y0, -0.6f), In(x + 0.35f, y0, -0.6f), In(x + 0.35f, y1, -0.6f), In(x, y1, -0.6f));
                    if (Hash(r, k + 520) < 0.55f) Lay3(fixed_, 1 + (int)(Hash(r, k + 530) * 1.99f), In(x + 0.5f, y0 + 0.5f, 1f), In(x + wide * 0.8f, y0 + 0.5f, 1f), In(x + wide * 0.8f, y1 - 0.4f, 1f), In(x + 0.5f, y1 - 0.4f, 1f));
                }
                Lay3(fixed_, 5, In(out0 - 0.7f, y0, -1.4f), In(out0, y0, -1.4f), In(out1, y1, -1.4f), In(out1 - 0.7f, y1, -1.4f));
            }
            // What stood on the hull: the bridge tower and gun decks on the uncut side, keel fins, the bells it stands on.
            var s = new Sculpt();
            var d = new Sculpt();
            for (int k = 0; k < 5; k++) { float y = 6f + 3.6f * k, w = 7.5f - 1.1f * k; s.Box(new Vector3(-Beamed(y) - w * 0.5f + 2.6f, y, -2f), new Vector3(w, 3f, 5f)); d.Box(new Vector3(-Beamed(y) - w * 0.5f + 2.8f, y + 1.7f, -2f), new Vector3(w - 0.8f, 0.7f, 4.6f)); }
            s.Beam(new Vector3(-22f, 21f, -2f), new Vector3(-28f, 30f, -2f), 0.7f).Beam(new Vector3(-23f, 17f, -2f), new Vector3(-30f, 22f, -2f), 0.5f);
            foreach (float y in new[] { 33f, 40f, 52f })
                for (int k = -1; k <= 1; k++) { s.Box(new Vector3(-8f + 0.6f * k, y, -Beamed(y) * 0.5f - 0.6f), new Vector3(4f, 3f, 2f)); d.Beam(new Vector3(-8f + 1.1f * k, y + 1.4f, -Beamed(y) * 0.5f - 1f), new Vector3(-8f + 1.1f * k, y + 7f, -Beamed(y) * 0.5f - 1.6f), 0.5f); }
            for (int k = 0; k < 4; k++) d.Lathe(new[] { new Vector2(3.4f, -8f), new Vector2(2.6f, -5f), new Vector2(1.5f, -1.5f), new Vector2(1.7f, 0f) }, 12, new Vector3(-10.5f + 7f * k, Stern + 0.5f, -3f), Quaternion.identity);
            // Shoring round its foot, and a derrick each side with a line to the bow.
            for (int k = -1; k <= 1; k += 2)
            {
                for (int j = 0; j < 3; j++) d.Beam(new Vector3(k * (26f + 4f * j), -22f, -3f), new Vector3(k * Beamed(-4f + 8f * j), -4f + 8f * j, -3f), 0.8f);
                float x = k * 31f, top = k < 0 ? 62f : 70f;
                for (int e = -1; e <= 1; e += 2) d.Beam(new Vector3(x + e * 2.4f, -22f, 1f), new Vector3(x + e * 1f, top, 1f), 0.6f);
                for (int j = 0; j < 14; j++) { float a = -20f + j * (top + 20f) / 14f, b = a + (top + 20f) / 14f; int e = j % 2 * 2 - 1; d.Beam(new Vector3(x + e * 2.2f, a, 1f), new Vector3(x - e * 2.1f, b, 1f), 0.34f); }
                d.Beam(new Vector3(x + k * 9f, top - 1f, 1f), new Vector3(k * 5f, top + 6f, 1f), 1f).Beam(new Vector3(k * 6f, top + 5.6f, 1f), new Vector3(k * 6f, k > 0 ? 50f : 60f, 0f), 0.22f).Beam(new Vector3(x, top + 8f, 1f), new Vector3(k * 6f, top + 5.6f, 1f), 0.24f).Beam(new Vector3(x, top, 1f), new Vector3(x, top + 8f, 1f), 0.5f);
            }
            MeshKit.Child(end, "Works", s.Done("carcass works"), tone[3], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Rig", d.Done("carcass rig"), tone[1], Vector3.zero, Vector3.zero);
            for (int i = 0; i < tones; i++) MeshKit.Child(end, "Hull", fixed_[i].Build("carcass"), tone[i], Vector3.zero, Vector3.zero);
            // Heaps and stacks along the skyline.
            var far = new Sculpt();
            for (int i = 0; i < 22; i++)
            {
                float x = -125f + 12f * i, y = 8f + 16f * Hash(i, 540);
                far.Lump(new Vector3(x, 4f, 14f), new Vector3(15f, y, 5f), Quaternion.Euler(0f, 0f, 30f * (Hash(i, 541) - 0.5f)), 0.3f, 9, 6);
                if (i % 3 != 0 || Mathf.Abs(x) < 34f) continue;
                far.Tube(new[] { new Vector3(x, 0f, 12f), new Vector3(x, 40f + 24f * Hash(i, 542), 12f), new Vector3(x, 42f + 24f * Hash(i, 542), 12f) }, new[] { 3f, 1.9f, 2.4f }, 8);
            }
            MeshKit.Child(end, "Skyline", far.Done("scrap skyline"), Distant(t => Color.Lerp(t.Fog, t.Background, 0.35f)), Vector3.zero, Vector3.zero);

            // The cut itself, which runs across the plates and crawls down.
            cut = Mover(end, "Cut", Vector3.zero);
            var line = new Sculpt();
            var edge = new Sculpt();
            for (int k = Seam; k < Around0; k++) { Vector3 a = Skin(20f, k), b = Skin(20f, k + 1); a.y = b.y = 0f; line.Beam(a + Vector3.back * 0.5f, b + Vector3.back * 0.5f, 0.5f); edge.Beam(a + new Vector3(0f, -0.7f, -0.3f), b + new Vector3(0f, -0.7f, -0.3f), 0.9f); }
            MeshKit.Child(cut, "Line", line.Done("cut"), hot, Vector3.zero, Vector3.zero);
            MeshKit.Child(cut, "Hot Edge", edge.Done("cut edge"), glow, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 18; i++) embers.Add(Part(end, "Ember", MeshKit.Octa(0.5f, 0.5f, 0.5f), i % 2 == 0 ? hot : glow, Vector3.zero, Vector3.zero, new Vector3(0.3f, 1.5f, 0.3f)));
            flare = Part(cut, "Flare", Look.HaloCard, ray, new Vector3(10f, 0f, -12f), Vector3.zero, Vector3.one * 15f).GetComponent<MeshRenderer>();
            glare = Part(end, "Smoky Sky", Look.HaloCard, ray, new Vector3(-22f, 24f, 24f), Vector3.zero, new Vector3(300f, 170f, 1f)).GetComponent<MeshRenderer>();
        }

        // ---------------------------------------------------------------- motion

        /// <summary>Soft things can't be hidden by distance: they come up out of nothing, and thin away as you reach them.</summary>
        static float Seen(float z) => Ease(116f, 70f, z) * Ease(-12f, 10f, z);
        static void Tint(MeshRenderer r, Color c, float alpha) { c.a = alpha; Look.Fade(r, c, Color.black, 0.999f); }
        void Lit(MeshRenderer r, float strength) => Look.Fade(r, light * strength, Color.black, 0.999f);

        protected override void Live(float dt, float speed)
        {
            foreach (Soft s in smog) Tint(s.R, haze, s.Strength * Seen(s.It.Pos.z));
            foreach (Door d in doors)
            {
                // It is opening by the time you can see what it is, and shuts behind you.
                float open = Ease(78f, 30f, d.It.Pos.z) * Ease(-16f, 0f, d.It.Pos.z);
                d.Fore.localPosition = d.ForeAt + new Vector3(0f, 0f, -1.75f * open);
                d.Aft.localPosition = d.AftAt + new Vector3(0f, 0f, 1.75f * open);
                Lit(d.Light, 0.75f * open * Seen(d.It.Pos.z));
            }
            foreach (Loose l in settling) Settle(l, dt);
            foreach (Crane c in cranes) Work(c, dt);
            foreach (Chute c in chutes)
                for (int k = 0; k < c.Bits.Length; k++)
                {
                    float t = Mathf.Repeat(Clock * 0.55f + c.Seed + k / (float)c.Bits.Length, 1f), fall = Ease(0f, 0.25f, t) * 1.2f + 19f * t * t;
                    c.Bits[k].localPosition = new Vector3(c.Side * (15f - 0.5f * t), 2.3f - fall, 1.6f * (Hash(k, 74) - 0.5f));
                    c.Bits[k].localRotation = Quaternion.Euler(500f * t + 50f * k, 90f * k, 310f * t);
                }
            foreach (Torch t in torches) Burn(t);
            Fell(dt);
            Elsewhere(dt);
        }

        void Settle(Loose l, float dt)
        {
            float z = l.It.Pos.z;
            if (z > 100f) l.Gone = -1f;
            else if (l.Gone < 0f && z < 52f) l.Gone = 0f;
            float drop = 0f, puff = 0f;
            if (l.Gone >= 0f)
            {
                l.Gone += dt;
                // Down with a jolt, one short bounce, and still.
                float t = l.Gone;
                drop = t < 0.3f ? t * t / 0.09f : 1f - 0.16f * Mathf.Exp(-7f * (t - 0.3f)) * Mathf.Abs(Mathf.Sin((t - 0.3f) * 14f));
                puff = Ease(0.25f, 0.4f, t) * (1f - Ease(0.5f, 1.6f, t));
            }
            l.T.localPosition = l.At + new Vector3(0f, 0.75f * (1f - drop), 0f);
            l.T.localRotation = Quaternion.Euler(4f * (1f - drop), 0f, 0f);
            Tint(l.Dust, haze, 0.55f * puff * Seen(z));
        }

        /// <summary>The trolley runs from one place to the next and stops, and what hangs from it catches up.</summary>
        void Work(Crane c, float dt)
        {
            const float w = 1.15f, damp = 0.16f, length = 9f, run = 3.4f;
            dt = Mathf.Min(dt, 0.05f);
            c.Since += dt;
            if (c.Since > run + c.Hold) { c.Since = 0f; c.From = c.To; c.To = c.To > 0f ? -3f - 6f * Hash((int)Clock, 77) : 3f + 6f * Hash((int)Clock, 78); }
            float was = c.V, x = Mathf.Lerp(c.From, c.To, Ease(0f, run, c.Since));
            c.V = dt > 0f ? (x - c.X) / dt : 0f;
            c.X = x;
            float push = dt > 0f ? Mathf.Clamp((c.V - was) / dt, -6f, 6f) : 0f;
            c.Turn += (-w * w * c.Angle - 2f * damp * w * c.Turn - push / length) * dt;
            c.Angle = Mathf.Clamp(c.Angle + c.Turn * dt, -0.2f, 0.2f);
            c.Trolley.localPosition = new Vector3(c.X, c.Trolley.localPosition.y, 0f);
            c.Hang.localRotation = Quaternion.Euler(1.2f * Mathf.Sin(Clock * w + c.Seed), 0f, c.Angle * Mathf.Rad2Deg);
            // The whole crane creeps along the rims while it is seen near.
            if (c.It.Pos.z < 90f) c.It.Pos.z += 2.2f * dt * Mathf.Sin(Clock * 0.35f + c.Seed);
        }

        void Burn(Torch t)
        {
            float seen = Seen(t.It.Pos.z), on = Ease(-0.55f, -0.35f, Mathf.Sin(Clock * 0.7f + t.Seed)), flick = 0.75f + 0.25f * Mathf.Sin(Clock * 47f + t.Seed) * Mathf.Sin(Clock * 31f);
            t.Arm.localRotation = Quaternion.Euler(5f * Mathf.Sin(Clock * 0.45f + t.Seed), 0f, 0f);
            Lit(t.Tip, 2.4f * on * flick * seen);
            Lit(t.Wall, 0.34f * on * flick * seen);
            Vector3 from = t.Arm.localPosition + t.Arm.localRotation * new Vector3(t.Side * 0.5f, 0.9f, -4f);
            for (int k = 0; k < t.Sparks.Length; k++)
            {
                float age = Mathf.Repeat(Clock * 1.1f + k * 0.618f, 1f), lane = Hash(k, 85) - 0.5f;
                // Thrown along the wall and a little out from it, then straight down.
                var v = new Vector3(-t.Side * (0.4f + 0.5f * Hash(k, 86)), 2.5f + 4f * Hash(k, 87), -2f + 9f * lane);
                t.R[k].enabled = on > 0.3f && seen > 0.05f;
                t.Sparks[k].localPosition = from + v * age + new Vector3(0f, -11f * age * age, 0f);
                Vector3 going = v + new Vector3(0f, -22f * age, 0f);
                t.Sparks[k].localRotation = Quaternion.FromToRotation(Vector3.up, going);
                t.Sparks[k].localScale = new Vector3(0.1f, 0.3f + 0.05f * going.magnitude, 0.1f) * (1f - 0.8f * age);
            }
        }

        void Fell(float dt)
        {
            float at = Mathf.Max(Lowest, Uncut - Crawl * Clock), torch = 0.5f + 0.5f * Mathf.Sin(Clock * 0.8f), flick = 0.8f + 0.2f * Mathf.Sin(Clock * 39f) * Mathf.Sin(Clock * 23f);
            float wide = Beamed(at) / Beamed(20f);
            cut.localPosition = new Vector3(0f, at, 0f);
            cut.localScale = new Vector3(wide, 1f, wide);
            Vector3 tip = Skin(20f, Mathf.Lerp(Seam, Around0 - 1f, torch));
            flare.transform.localPosition = new Vector3(tip.x, 0f, tip.z - 2f);
            Lit(flare, 1.5f * flick * Sight(run[0]));
            Lit(glare, 0.2f * Sight(run[0]));
            foreach (Row r in rows)
            {
                // Cut through at its foot, a course leans out from the hull and goes.
                if (r.Fell < 0f && at < r.Y) r.Fell = 0f;
                if (r.Fell < 0f) { r.T.localPosition = new Vector3(0f, r.Y, 0f); r.T.localRotation = Quaternion.identity; continue; }
                if (r.Fell > 5f) { if (r.T.gameObject.activeSelf) r.T.gameObject.SetActive(false); continue; }
                r.Fell += dt;
                float lean = Ease(0f, 1.4f, r.Fell), fall = Mathf.Max(0f, r.Fell - 0.9f);
                r.T.localPosition = new Vector3(2.5f * lean + 2f * fall, r.Y - 4.5f * fall * fall, -3f * lean);
                r.T.localRotation = Quaternion.Euler(-16f * lean, 0f, -9f * lean - 14f * fall);
            }
            for (int i = 0; i < embers.Count; i++)
            {
                float age = Mathf.Repeat(Clock * 0.5f + i * 0.618f, 1f), x = tip.x * wide + (Hash(i, 550) - 0.5f) * 9f * age;
                embers[i].localPosition = new Vector3(x, at - 26f * age * age - 1f, tip.z * wide - 2f);
                embers[i].localScale = new Vector3(0.32f, 0.8f + 2f * age, 0.32f) * (1f - 0.75f * age);
            }
        }
    }
}
