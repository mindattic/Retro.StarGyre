using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The halls of the Called, built round a sound (RSG-T229). Stage 59 is the nave: clustered iron piers, pointed ribs closing
    /// overhead, dark aisles where the Called kneel with their lamps, and transmitters hung on chains in every bay, horn over
    /// horn, all of them aimed down at the way; over the end wall is the Great Horn, bell within bell round a black throat.
    /// Stage 60 is the chamber at the bottom of the halls: galleries tier over tier with thousands of lamps in them, and beyond
    /// the floor a round mouth on to the lane, the captive star small in it. Every few seconds the horns speak, and a pulse
    /// goes down the hall: the lamps dip, the chains shiver and the haze jumps as it passes. Stage 60 goes on through the
    /// Pipe Loft to the Array on the roof (RSG-T253).
    /// </summary>
    public sealed partial class TransmitterNave : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<TransmitterNave>(Scenery.TransmitterNave, new Biome
        {
            FogStart = 30f, FogEnd = 150f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 13f,
            Round = new Surrounds.Place { Banks = 28, Thick = 0.24f, Size = 22f, Tint = 0.12f }
        }, (60, new Biome
        {
            FogStart = 36f, FogEnd = 165f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 13f,
            Round = new Surrounds.Place { Banks = 18, Thick = 0.16f, Size = 26f, Tint = 0.2f, Pale = 0.2f }
        }));

        protected override Surface StoneIs => Surface.Stone;
        protected override float StoneTile => 9f;

        const float Period = Span * 0.5f, Bay = Span / 10f, Floor = -19f;
        const int Rows = 40, FarTones = 6;
        const float PulseEvery = 4.6f, PulseSpeed = 62f;

        sealed class Hung { public Item It; public Transform T; public MeshRenderer Flame, Halo; public float Glow, Swing; }
        sealed class Puff { public MeshRenderer R; public float Angle; }
        sealed class Set
        {
            public bool Round;
            public readonly List<GameObject> All = new List<GameObject>();
            public readonly List<Hung> Hangs = new List<Hung>();
            public readonly List<Puff> Puffs = new List<Puff>();
            public District[] Run;
            public Transform End;
            public MeshRenderer Voice, Wash;
        }
        readonly Dictionary<bool, Set> sets = new Dictionary<bool, Set>();
        Set now;
        Material iron, black, brass, robe, cloth, flame, gleam, cloud, ray, dressed, block, flag, worn, bell, sawn, slabs, timber;
        Color candle, haze;

        protected override void Raise()
        {
            cloud = Look.Cloud(Color.white, false);
            ray = Look.Halo(Color.white, 1f);
        }

        /// <summary>What everything is made of. Made anew for each district, in its colours.</summary>
        void Palette()
        {
            iron = Solid(t => Color.Lerp(t.Rock, t.Background, 0.55f) * 0.42f, 0.1f, Surface.Plate, 5f);
            black = Solid(t => Color.Lerp(t.Rock, t.Background, 0.8f) * 0.5f, 0.1f, Surface.Plate, 3f);
            brass = Solid(t => Color.Lerp(t.Rock, new Color(0.95f, 0.66f, 0.3f), 0.65f) * 0.5f, 0.2f, Surface.Plate, 3f);
            // Both halls are dressed stone in big sawn blocks; the chamber's is paler, and its galleries are fronted in old timber.
            sawn = Finish.On(Solid(t => t.Rock * 0.42f, 0.16f, Surface.Stone, 17f), Finish.Kind.Ashlar, 0.35f, 0.6f);
            slabs = Finish.On(Solid(t => Color.Lerp(t.Rock, t.Background, 0.4f) * 0.4f, 0.12f, Surface.Stone, 17f), Finish.Kind.Ashlar, 0.6f, 0.5f);
            timber = Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.36f, 0.17f, 0.08f), 0.8f) * 0.5f, 0.14f, Surface.Plate, 9f), Finish.Kind.Wood, 0.35f);
            dressed = Finish.On(Solid(t => Color.Lerp(t.Rock, t.Background, 0.18f) * 0.44f, 0.12f, Surface.Stone, 15f), Finish.Kind.Ashlar, 0.3f);
            block = Finish.On(Solid(t => Color.Lerp(t.Rock, t.Background, 0.38f) * 0.42f, 0.1f, Surface.Stone, 15f), Finish.Kind.Ashlar, 0.3f);
            flag = Finish.On(Solid(t => Color.Lerp(t.Rock, t.Background, 0.22f) * 0.4f, 0.1f, Surface.Stone, 18f), Finish.Kind.Ashlar, 0.6f, 0.6f);
            worn = Finish.On(Solid(t => t.Rock * 0.5f, 0.14f, Surface.Stone, 18f), Finish.Kind.Ashlar, 0.75f, 0.35f);
            robe = Solid(t => Color.Lerp(t.Rock, t.Background, 0.7f) * 0.7f, 0.12f);
            cloth = Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.34f, 0.05f, 0.08f), 0.8f) * 0.6f, 0.2f, Surface.Plate, 7f), Finish.Kind.Steel, 0.4f);
            flame = Shine(t => Flame(t) * 1.6f);
            gleam = Shine(t => Flame(t) * 0.7f);
        }

        static Color Flame(Theme t) => Color.Lerp(t.Accent, new Color(1f, 0.7f, 0.34f), 0.5f);

        protected override void Dress(Theme t)
        {
            bool round = t.Stage == 60;
            if (!sets.TryGetValue(round, out now))
            {
                sets[round] = now = new Set { Round = round };
                int first = transform.childCount;
                if (round) now.Run = Course(); else { Palette(); Nave(); }
                for (int i = 0; i < 26; i++)
                    now.Puffs.Add(new Puff { R = Part(transform, "Sounding Haze", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 360f * Hash(i, 1)), Vector3.one).GetComponent<MeshRenderer>(), Angle = (i + 0.6f * Hash(i, 2)) * Tunnel.TwoPi / 26f });
                for (int i = first; i < transform.childCount; i++) now.All.Add(transform.GetChild(i).gameObject);
            }
            foreach (Set s in sets.Values) foreach (GameObject g in s.All) g.SetActive(s == now);
            Take(now.Run, t);
            base.Dress(t);
            candle = Flame(t);
            if (bell != null)
            {
                bell.SetColor("_BaseColor", Color.Lerp(t.Rock, new Color(0.86f, 0.6f, 0.34f), 0.85f));
                bell.SetColor("_High", Color.Lerp(t.Background, t.Fog, 0.8f));
                bell.SetColor("_Low", Color.Lerp(t.Background, candle, 0.24f));
                bell.SetColor("_Line", candle * 0.5f);
                bell.SetColor("_Lamp", candle * 2.4f);
                bell.SetColor("_Ahead", Color.black);
            }
            haze = Color.Lerp(t.Fog * 1.35f, t.Accent, 0.2f);
        }

        // ---------------------------------------------------------------- parts

        static void Put(Transform on, string name, Sculpt s, Material m) => MeshKit.Child(on, name, s.Done("nave " + name), m, Vector3.zero, Vector3.zero);
        Item Stand(Transform t, float z) => Aim(Stream(t, new Vector3(0f, 0f, Back + z)));
        MeshRenderer Halo(Transform on, Vector3 at, Vector2 size) => Part(on, "Light", Look.HaloCard, ray, at, Vector3.zero, new Vector3(size.x, size.y, 1f)).GetComponent<MeshRenderer>();

        /// <summary>A sounding horn along +y from its driver to its mouth: a long throat opening faster and faster, with a rolled lip.</summary>
        static void Horn(Sculpt bell, Sculpt fittings, Vector3 at, Quaternion turn, float length, float mouth, int sides)
        {
            var line = new Vector2[11];
            for (int i = 0; i < 9; i++) { float u = i / 8f; line[i] = new Vector2(mouth * (0.13f + 0.87f * Mathf.Pow(u, 3.2f)), length * u); }
            line[9] = new Vector2(mouth * 1.07f, length * 0.985f); line[10] = new Vector2(mouth * 1.04f, length * 0.95f);
            bell.Lathe(line, sides, at, turn);
            fittings.Lathe(new[] { new Vector2(0f, -length * 0.3f), new Vector2(mouth * 0.34f, -length * 0.28f), new Vector2(mouth * 0.38f, -length * 0.05f), new Vector2(mouth * 0.26f, 0f), new Vector2(mouth * 0.26f, length * 0.05f), new Vector2(mouth * 0.1f, length * 0.06f) }, sides, at, turn);
            for (int i = 1; i <= 2; i++) fittings.Lathe(new[] { new Vector2(line[i * 2].x * 1.02f, line[i * 2].y - 0.05f * length), new Vector2(line[i * 2].x * 1.35f, line[i * 2].y), new Vector2(line[i * 2].x * 1.02f, line[i * 2].y + 0.05f * length) }, sides, at, turn);
        }

        /// <summary>Links, turned a quarter each, from one point down to another.</summary>
        static void Chain(Sculpt s, Vector3 a, Vector3 b, float link)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / link));
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (i + 0.1f) / n), q = Vector3.Lerp(a, b, (i + 0.98f) / n), o = (i % 2 == 0 ? Vector3.right : Vector3.forward) * link * 0.2f;
                s.Beam(p + o, q + o, link * 0.13f).Beam(p - o, q - o, link * 0.13f);
            }
        }

        /// <summary>Somebody hooded, kneeling or standing, their lamp held before them.</summary>
        static void Called(Sculpt body, Sculpt lamps, Vector3 at, float tall, float face)
        {
            Vector3 way = new Vector3(Mathf.Sin(face), 0f, Mathf.Cos(face));
            body.Tube(new[] { at, at + Vector3.up * tall * 0.5f, at + Vector3.up * tall * 0.78f + way * 0.06f, at + Vector3.up * tall * 0.9f + way * 0.12f, at + Vector3.up * tall + way * 0.05f }, new[] { tall * 0.3f, tall * 0.23f, tall * 0.13f, tall * 0.14f, 0f }, 6);
            Vector3 hand = at + Vector3.up * tall * 0.6f + way * tall * 0.36f;
            lamps.Box(hand, new Vector3(0.13f, 0.2f, 0.13f));
        }

        /// <summary>A lamp the size of a ship's boat: a caged fire under a crown, hung at the origin from a long chain.</summary>
        Hung GreatLamp(Transform on, Vector3 pivot, float drop, float size)
        {
            Transform t = Joint(on, pivot);
            var cage = new Sculpt();
            var fire = new Sculpt();
            Vector3 low = Vector3.down * drop;
            Chain(cage, Vector3.zero, low + Vector3.up * size * 1.7f, 0.9f);
            cage.Lathe(new[] { new Vector2(0f, size * 1.75f), new Vector2(size * 0.22f, size * 1.6f), new Vector2(size * 0.35f, size * 1.2f), new Vector2(size * 1.02f, size * 0.86f), new Vector2(size * 1.08f, size * 0.7f), new Vector2(size * 0.9f, size * 0.68f) }, 10, low, Quaternion.identity);
            cage.Lathe(new[] { new Vector2(size * 0.84f, -size * 0.72f), new Vector2(size * 0.98f, -size * 0.8f), new Vector2(size * 0.7f, -size * 1.05f), new Vector2(size * 0.2f, -size * 1.3f), new Vector2(0f, -size * 1.75f) }, 10, low, Quaternion.identity);
            for (int k = 0; k < 10; k++)
            {
                float a = k * Tunnel.TwoPi / 10f;
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size;
                cage.Beam(low + o * 0.92f + Vector3.up * size * 0.72f, low + o * 0.86f - Vector3.up * size * 0.76f, size * 0.09f);
                cage.Beam(low + o * 0.98f + Vector3.up * size * 0.75f, low + o * 1.22f + Vector3.up * size * 1.15f, size * 0.07f);
                fire.Box(low + o * 1.22f + Vector3.up * size * 1.28f, Vector3.one * size * 0.13f);
            }
            fire.Lathe(new[] { new Vector2(0f, size * 0.55f), new Vector2(size * 0.42f, size * 0.3f), new Vector2(size * 0.55f, -size * 0.1f), new Vector2(size * 0.34f, -size * 0.55f), new Vector2(0f, -size * 0.7f) }, 8, low, Quaternion.identity);
            Put(t, "Lamp Cage", cage, brass);
            MeshRenderer f = MeshKit.Child(t, "Lamp Fire", fire.Done("nave lamp fire"), flame, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            return new Hung { T = t, Flame = f, Halo = Halo(t, low + Vector3.back * size * 1.3f, Vector2.one * size * 7f), Glow = 0.5f, Swing = 1f };
        }

        void Hang(Item it, Hung h) { h.It = it; now.Hangs.Add(h); }

        // ================================================================ 59: the nave

        const float Spring = 17f, Half = 19.5f;

        /// <summary>The pointed vault: how high it is this far from the middle.</summary>
        static float Vault(float x) { const float r = 27f; float d = Mathf.Abs(x) + r - Half; return Spring + Mathf.Sqrt(Mathf.Max(0f, r * r - d * d)); }

        void Nave()
        {
            const int perBay = Rows / 5;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                // The arcade: pointed openings into the aisle between the piers, a gallery course, then the vault running up to the ridge.
                Loft("Arcade", Period, Rows, r =>
                {
                    float u = Mathf.Abs(r % perBay / (float)perBay * 2f - 1f), open = Mathf.Lerp(9.5f, -6f, Mathf.Pow(u, 2.6f)), hollow = 1f - u;
                    var p = new List<Vector2> { new Vector2(22.5f, open - 0.6f), new Vector2(Half, open), new Vector2(Half, 11.4f), new Vector2(Half - 1.1f, 12f), new Vector2(Half - 1.1f, 13.2f), new Vector2(Half, 13.8f), new Vector2(Half + 0.8f * hollow, Spring) };
                    for (int k = 1; k <= 8; k++) { float x = Half * (1f - k / 8f); p.Add(new Vector2(x, Vault(x) + 3.4f * hollow * hollow * Mathf.Clamp01(x / 6f))); }
                    return p.ConvertAll(v => new Vector2(v.x * side, v.y)).ToArray();
                }, new[] { dressed, block, worn, iron }, (r, e) => e < 2 ? 2 : e == 3 || e == 4 ? 3 : e >= 6 ? (r / 2 + e) % 3 == 0 ? 1 : 0 : 1, side);
                Loft("Aisle", Period, Rows / 2, r => new[] { new Vector2(44f * side, Floor), new Vector2(44f * side, 4f), new Vector2(41f * side, 12f), new Vector2(33f * side, 16f), new Vector2(23f * side, 12f), new Vector2(22.5f * side, 8f) }, new[] { block, dressed }, (r, e) => (r + e) % 3 == 0 ? 1 : 0, side);
            }
            // The floor: a worn road up the middle, a brass line either side of it, and steps up to the aisles.
            Vector2[] half = { new Vector2(0f, Floor), new Vector2(5.4f, Floor), new Vector2(5.8f, Floor + 0.06f), new Vector2(16f, Floor + 0.06f), new Vector2(16f, Floor + 0.6f), new Vector2(17f, Floor + 0.6f), new Vector2(17f, Floor + 1.2f), new Vector2(44f, Floor + 1.2f) };
            var floor = new Vector2[half.Length * 2 - 1];
            for (int i = 0; i < half.Length; i++) { floor[half.Length - 1 + i] = half[i]; floor[half.Length - 1 - i] = new Vector2(-half[i].x, half[i].y); }
            Loft("Floor", Period, Rows, r => floor, new[] { flag, block, worn, gleam }, (r, e) =>
            {
                int k = e >= half.Length - 1 ? e - half.Length + 1 : half.Length - 2 - e;
                return k == 1 ? 3 : k == 0 ? 2 : k >= 3 && k < 6 ? 2 : 0;
            }, 1f);

            Transform d = Node("Aisle Lamps", Vector3.zero);
            var lights = new Sculpt();
            var slits = new Sculpt();
            for (int b = 0; b < 5; b++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float mid = (b + 0.5f) * Bay;
                    // Tall slits in the aisle wall, in threes, and a row of small lights along the gallery course.
                    for (int k = -1; k <= 1; k++) slits.Box(new Vector3(s * 43.9f, -4f + (k == 0 ? 1.5f : 0f), mid + k * 3.2f), new Vector3(0.2f, k == 0 ? 11f : 8f, 0.8f));
                    for (int k = 0; k < 9; k++) lights.Box(new Vector3(s * (Half - 1.2f), 13.6f, b * Bay + 1.6f + k * 2.35f), new Vector3(0.16f, 0.36f, 0.16f));
                }
            Put(d, "Gallery Lights", lights, flame);
            Put(d, "Aisle Slits", slits, gleam);
            Strew(d, Period);

            for (int i = 0; i < 10; i++) Piers(i);
            for (int i = 0; i < 10; i++) Rack(i);
            for (int i = 0; i < 5; i++)
            {
                Transform t = Node("Nave Lamp", Vector3.zero);
                float x = i % 2 == 0 ? -4.5f : 4.5f;
                Hung h = GreatLamp(t, new Vector3(x, Vault(x) - 1f, 0f), Vault(x) - 1f - 21f, 1.7f);
                Hang(Stand(t, (i * 2f + 1f) * Bay), h);
            }
            for (int i = 0; i < 20; i++) Kneeling(i);
            GreatHorn();
        }

        /// <summary>A pair of clustered piers with the ribs that spring from them, and the cable looms climbing to the horns.</summary>
        void Piers(int i)
        {
            Transform t = Node("Pier", Vector3.zero);
            var shaft = new Sculpt();
            var trim = new Sculpt();
            var loom = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                var c = new Vector3(s * 20.4f, 0f, 0f);
                shaft.Lathe(new[] { new Vector2(2.1f, Floor + 1f), new Vector2(1.5f, Floor + 3f), new Vector2(1.5f, Spring) }, 8, c, Quaternion.identity);
                for (int k = 0; k < 8; k++)
                {
                    // Slim shafts all round the core, bound by collars.
                    float a = (k + 0.5f) * Tunnel.TwoPi / 8f;
                    Vector3 o = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.75f;
                    shaft.Tube(new[] { o + Vector3.up * (Floor + 1.2f), o + Vector3.up * Spring }, new[] { 0.42f, 0.38f }, 6);
                }
                foreach (float y in new[] { Floor + 1.6f, Floor + 3.2f, -4f, 7f, Spring - 0.6f })
                {
                    bool foot = y < Floor + 2f, cap = y > 15f;
                    float w = foot ? 3.1f : cap ? 2.9f : 2.35f;
                    trim.Lathe(new[] { new Vector2(w * 0.8f, y - 0.55f), new Vector2(w, y - 0.25f), new Vector2(w, y + 0.25f), new Vector2(w * 0.8f, y + 0.55f) }, 12, c, Quaternion.identity);
                }
                // Ribs: the great one straight across, and two leaning away to the next pier on.
                var rib = new Vector3[9];
                var fat = new float[9];
                for (int k = 0; k < 9; k++) { float x = Half * (1f - k / 8f); rib[k] = new Vector3(s * (x + 0.4f), Vault(x) - 0.6f, 0f); fat[k] = 0.95f; }
                shaft.Tube(rib, fat, 7);
                for (int way = -1; way <= 1; way += 2)
                {
                    var cross = new Vector3[9];
                    var thin = new float[9];
                    for (int k = 0; k < 9; k++) { float u = k / 8f, x = Half * (1f - u); cross[k] = new Vector3(s * x, Vault(x) + 1.8f * Mathf.Sin(u * Mathf.PI) - 0.1f, way * Bay * 0.5f * u); thin[k] = 0.5f; }
                    trim.Tube(cross, thin, 6);
                }
                for (int k = 0; k < 6; k++)
                {
                    float x = s * (18.1f + 0.36f * k), z = -2.1f - 0.12f * (k % 3);
                    loom.Tube(new[] { new Vector3(x, Floor + 1.2f, z - 0.8f), new Vector3(x, Floor + 5f + k, z), new Vector3(x + 0.12f * Mathf.Sin(k), 2f, z), new Vector3(x, 12f - k, z), new Vector3(s * (18f + 0.2f * k), 15.5f, z + 2f) }, new[] { 0.15f, 0.15f, 0.15f, 0.15f, 0.13f }, 5);
                }
                for (int k = 0; k < 6; k++) trim.Box(new Vector3(s * 19f, -14f + k * 4.4f, -2.2f), new Vector3(2.7f, 0.22f, 0.5f));
            }
            // Where the ribs meet: a boss, carved down to a point.
            trim.Lathe(new[] { new Vector2(0f, Vault(0f) - 4.2f), new Vector2(0.7f, Vault(0f) - 3.1f), new Vector2(1.9f, Vault(0f) - 1.6f), new Vector2(1.4f, Vault(0f)) }, 8, Vector3.zero, Quaternion.identity);
            Put(t, "Shafts", shaft, iron);
            Put(t, "Collars", trim, brass);
            Put(t, "Cable Loom", loom, black);
            Weld(t);
            Stand(t, i * Bay);
        }

        /// <summary>The transmitters of one bay: on each side a yoke on two chains with three horns in it, all turned on the lane.</summary>
        void Rack(int i)
        {
            Transform t = Node("Transmitters", Vector3.zero);
            var hung = new List<Hung>();
            for (int s = -1; s <= 1; s += 2)
            {
                bool dead = (i * 2 + (s + 1) / 2) % 7 == 3;
                float drop = 5.5f + 3.5f * Hash(i, s + 5);
                Transform h = Joint(t, new Vector3(s * 16.4f, Vault(16.4f) - 0.6f, 0f));
                var bell = new Sculpt();
                var frame = new Sculpt();
                var lit = new Sculpt();
                for (int k = -1; k <= 1; k += 2) { Chain(frame, new Vector3(0f, 0f, k * 1.5f), new Vector3(0f, -drop, k * 1.5f), 0.8f); frame.Beam(new Vector3(s * 0.8f, -drop, k * 2.5f), new Vector3(s * 0.8f, -drop - 15f, k * 2f), 0.34f); }
                frame.Beam(new Vector3(0f, -drop, -2.7f), new Vector3(0f, -drop, 2.7f), 0.5f).Beam(new Vector3(s * 0.8f, -drop - 15f, -2.2f), new Vector3(s * 0.8f, -drop - 15f, 2.2f), 0.4f);
                for (int k = 0; k < 3; k++)
                {
                    // Down, across and back toward whoever is coming.
                    float y = -drop - 2.6f - k * 5f, size = 2.15f - 0.25f * k;
                    Quaternion turn = Quaternion.FromToRotation(Vector3.up, new Vector3(-s * 0.55f, -0.28f + 0.16f * k, -1f).normalized);
                    var at = new Vector3(s * 1.6f, y, 1.6f);
                    Horn(bell, frame, at, turn, 4.2f - 0.4f * k, size, 14);
                    frame.Beam(at, new Vector3(s * 0.8f, y, -2.2f), 0.26f).Beam(at, new Vector3(s * 0.8f, y, 2.2f), 0.26f);
                    if (!dead) lit.Lathe(new[] { new Vector2(0f, 0.75f), new Vector2(0.2f * size, 0.7f) }, 8, at, turn);
                }
                Put(h, "Horns", bell, dead ? black : brass);
                Put(h, "Yoke", frame, black);
                var one = new Hung { T = h, Swing = 1.4f };
                if (!dead)
                {
                    one.Flame = MeshKit.Child(h, "Voice", lit.Done("nave voice"), flame, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                    one.Halo = Halo(h, new Vector3(0f, -drop - 7.6f, -3f), new Vector2(8f, 17f));
                    one.Glow = 0.2f;
                }
                hung.Add(one);
            }
            Item it = Stand(t, (i + 0.5f) * Bay);
            foreach (Hung h in hung) Hang(it, h);
        }

        void Kneeling(int i)
        {
            Transform t = Node("The Called", Vector3.zero);
            var body = new Sculpt();
            var lamps = new Sculpt();
            float side = i % 2 * 2f - 1f;
            for (int k = 0; k < 22; k++)
            {
                bool near = k < 6;
                float x = near ? 10.5f + 2f * (k % 3) : 24.5f + 2.6f * (k % 6) + Hash(k, i), z = (near ? k / 3 * 4f - 2f : (k / 6 - 2f) * 4f) + 1.2f * Hash(i, k);
                Called(body, lamps, new Vector3(side * x, near ? Floor + 0.06f : Floor + 1.2f, z), near ? 1.35f : 1.5f + 0.7f * (k % 2), -side * 0.5f * Mathf.PI * (0.7f + 0.3f * Hash(k, i + 3)));
            }
            Put(t, "Robes", body, robe);
            MeshRenderer f = MeshKit.Child(t, "Their Lamps", lamps.Done("nave hand lamps"), flame, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Hang(Stand(t, (i + 0.4f) * Span / 20f), new Hung { Flame = f, Halo = Halo(t, new Vector3(side * 30f, Floor + 3f, -7f), new Vector2(26f, 9f)), Glow = 0.2f });
        }

        Material[] Tones(System.Func<Theme, Color> dark, System.Func<Theme, Color> lit)
        {
            var m = new Material[FarTones];
            for (int i = 0; i < m.Length; i++) { float u = i / (FarTones - 1f); m[i] = Distant(t => Color.Lerp(dark(t), lit(t), u * (0.35f + 0.65f * u))); }
            return m;
        }

        /// <summary>The end of the nave: the wall under its pointed arch, ranks of small horns, and over them the Great Horn.</summary>
        void GreatHorn()
        {
            Transform end = now.End = Node("Great Horn", Vector3.zero);
            end.localScale = Vector3.one * 0.68f;       // it has to show whole between the piers
            Material[] wall = Tones(t => Color.Lerp(t.Background, t.Fog, 0.3f), t => Color.Lerp(t.Fog, t.Rock, 0.55f)), gold = Tones(t => Color.Lerp(t.Background, t.Fog, 0.25f), t => Flame(t) * 0.95f);
            Material fire = Distant(t => Flame(t) * 1.5f), dark = Distant(t => t.Background * 0.5f);
            var w = new MeshKit[FarTones];
            var g = new MeshKit[FarTones];
            for (int i = 0; i < FarTones; i++) { w[i] = new MeshKit(); g[i] = new MeshKit(); }
            // Orders of the great arch, each set back inside the last, up to a point.
            for (int o = 0; o < 6; o++)
            {
                float outer = 58f - o * 4.5f, inner = outer - 4.5f, z = -8f + o * 1.6f;
                const int cuts = 22;
                Vector3 On(float half, float u)
                {
                    // A straight jamb to the springing, then a pointed arch.
                    if (u < 0.35f) return new Vector3(half, Mathf.Lerp(-34f, 4f, u / 0.35f), z);
                    float k = (u - 0.35f) / 0.65f, r = half * 1.35f, x = half * (1f - k), d = x + r - half;
                    return new Vector3(x, 4f + Mathf.Sqrt(Mathf.Max(0f, r * r - d * d)), z);
                }
                for (int c = 0; c < cuts; c++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 a = On(outer, c / (float)cuts), b = On(outer, (c + 1f) / cuts), p = On(inner, c / (float)cuts), q = On(inner, (c + 1f) / cuts);
                        var flip = new Vector3(s, 1f, 1f);
                        Vector3 mid = Vector3.Lerp(p, a, 0.3f), mid2 = Vector3.Lerp(q, b, 0.3f);
                        w[Mathf.Clamp(o - 1 + (int)(1.4f * Hash(c, o)), 0, 4)].Quad(Vector3.Scale(a, flip), Vector3.Scale(b, flip), Vector3.Scale(mid2, flip), Vector3.Scale(mid, flip), Vector3.back);
                        (o % 2 == 1 ? g[2] : w[5 - (o == 0 ? 3 : 1)]).Quad(Vector3.Scale(mid, flip), Vector3.Scale(mid2, flip), Vector3.Scale(q, flip), Vector3.Scale(p, flip), Vector3.back);
                    }
            }
            w[0].Quad(new Vector3(-36f, -36f, 3f), new Vector3(36f, -36f, 3f), new Vector3(36f, 52f, 3f), new Vector3(-36f, 52f, 3f), Vector3.back);
            // The horn itself, looked into: bells one inside another, old dark metal that shows the candles along its rolled lips and
            // its ribs, and goes black toward the throat.
            var at = new Vector3(0f, 5f, 0f);
            bell = Finish.Polished();
            if (bell != null)
            {
                bell.renderQueue = wall[0].renderQueue;
                bell.SetFloat("_LampAt", 2.35f);
                bell.SetFloat("_LampWide", 0.16f);
                bell.SetFloat("_Wear", 0.55f);
                bell.SetVector("_Scratch", new Vector4(1.1f, 1.1f, 5f, 0f));
                bell.SetFloat("_Patch", 0.22f);
                bell.SetFloat("_Throat", 1f);
                bell.SetFloat("_Haze", 0.22f);
            }
            void Bell(float outer, float inner, float z0, float z1, float lip, int sides)
            {
                // Out round the lip, over it, and down inside: a flare with four ribs standing on it.
                var line = new List<Vector3>();     // radius, depth, how far down the throat
                for (int k = 0; k <= 8; k++) { float a = Mathf.Lerp(-0.6f, 1f, k / 8f) * Mathf.PI * 0.62f; line.Add(new Vector3(outer + Mathf.Sin(-a) * lip + lip, z0 - Mathf.Cos(a) * lip, 0f)); }
                const int down = 40;
                for (int k = 1; k <= down; k++)
                {
                    float u = k / (float)down, rib = 0f;
                    foreach (float r in new[] { 0.14f, 0.34f, 0.56f, 0.78f }) rib += Mathf.Exp(-(u - r) * (u - r) / 0.0005f);
                    line.Add(new Vector3(Mathf.Lerp(outer, inner, 1f - (1f - u) * (1f - u)) - rib * lip * 0.4f, Mathf.Lerp(z0, z1, u) - rib * lip * 0.35f, u));
                }
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                for (int k = 0; k < line.Count; k++)
                {
                    Vector3 d = line[Mathf.Min(k + 1, line.Count - 1)] - line[Mathf.Max(k - 1, 0)];
                    var face = new Vector2(-d.y, d.x).normalized;       // out of the metal: inward and at you
                    for (int s = 0; s <= sides; s++)
                    {
                        float a = s * Tunnel.TwoPi / sides, c = Mathf.Cos(a), q = Mathf.Sin(a);
                        v.Add(at + new Vector3(c * line[k].x, q * line[k].x, line[k].y));
                        n.Add(new Vector3(c * face.x, q * face.x, face.y));
                        uv.Add(new Vector2(s / (float)sides, line[k].z));
                        if (k + 1 == line.Count || s == sides) continue;
                        int o = k * (sides + 1) + s;
                        t.AddRange(new[] { o, o + sides + 2, o + 1, o, o + sides + 1, o + sides + 2 });
                    }
                }
                var m = new Mesh { name = "great horn bell" };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
                MeshKit.Child(end, "Great Horn Bell", m, bell != null ? bell : gold[2], Vector3.zero, Vector3.zero);
            }
            Bell(23.4f, 15.6f, -13f, -5f, 0.9f, 96);
            Bell(14.6f, 9f, -15f, -7f, 0.7f, 80);
            Bell(8.3f, 4.4f, -17f, -9f, 0.5f, 64);
            var throat = new MeshKit();
            for (int k = 0; k < 48; k++)
            {
                // Nothing behind any of them but dark.
                float a = k * Tunnel.TwoPi / 48f, b = (k + 1f) * Tunnel.TwoPi / 48f;
                foreach (Vector2 r in new[] { new Vector2(16.4f, -4.9f), new Vector2(9.6f, -6.9f), new Vector2(4.8f, -8.9f) })
                    throat.Tri(at + new Vector3(0f, 0f, r.y), at + new Vector3(Mathf.Cos(a) * r.x, Mathf.Sin(a) * r.x, r.y), at + new Vector3(Mathf.Cos(b) * r.x, Mathf.Sin(b) * r.x, r.y), Vector3.back);
            }
            MeshKit.Child(end, "Throat", throat.Build("horn throat"), dark, Vector3.zero, Vector3.zero);
            // Stays out to the arch, ranks of lesser horns either side, and the steps below with their candles.
            var stays = new Sculpt();
            for (int k = 0; k < 8; k++) { float a = (k + 0.5f) * Tunnel.TwoPi / 8f; stays.Beam(at + new Vector3(Mathf.Cos(a) * 23.5f, Mathf.Sin(a) * 23.5f, -9f), at + new Vector3(Mathf.Cos(a) * 34f, Mathf.Sin(a) * 34f, -2f), 0.9f); }
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 9; k++) { float x = s * (3.5f + k * 3.1f), top = -21.5f + 0.06f * k * k * 1.6f; stays.Tube(new[] { new Vector3(x, -36f, -12f), new Vector3(x, top - 2f, -12f), new Vector3(x, top, -12.5f) }, new[] { 0.5f, 0.6f, 1.25f }, 8); }
            Put(end, "Stays", stays, wall[2]);
            var candles = new Sculpt();
            for (int k = 0; k < 90; k++) { int tier = k % 3; candles.Box(new Vector3((k / 3 - 14.5f) * 1.9f + tier * 0.5f, -25.5f - tier * 1.7f, -15f - tier), new Vector3(0.28f, 0.6f, 0.1f)); }
            Put(end, "Candles", candles, fire);
            for (int i = 0; i < FarTones; i++) { MeshKit.Child(end, "End Wall", w[i].Build("nave end"), wall[i], Vector3.zero, Vector3.zero); MeshKit.Child(end, "Great Horn", g[i].Build("great horn"), gold[i], Vector3.zero, Vector3.zero); }
            now.Wash = Halo(end, new Vector3(0f, -24f, -18f), new Vector2(92f, 34f));
            now.Voice = Halo(end, at + Vector3.back * 19f, Vector2.one * 36f);
        }

        // ================================================================ 60: the chamber

        const int Tiers = 6;
        static float TierY(int k) => -15.5f + 9f * k;
        /// <summary>The fronts of the galleries bow out and in as they go round.</summary>
        static float Bow(float z, int tier) => 19.5f + 5.5f * Mathf.Pow(Mathf.Sin(z / Period * Mathf.PI * 2f), 2f) + tier * 1.1f;

        void Chamber()
        {
            Palette();
            float step = Period / Rows;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Loft("Galleries", Period, Rows, r =>
                {
                    var p = new List<Vector2> { new Vector2(Bow(r * step, 0) - 1.5f, Floor) };
                    for (int k = 0; k < Tiers; k++)
                    {
                        // A front with a moulding along it, the floor behind, the back wall, and the underside of the next.
                        float x = Bow(r * step, k), y = TierY(k), next = Bow(r * step, k + 1);
                        p.Add(new Vector2(x, y - 1f)); p.Add(new Vector2(x - 0.6f, y - 0.5f)); p.Add(new Vector2(x - 0.6f, y + 0.2f)); p.Add(new Vector2(x, y + 0.5f)); p.Add(new Vector2(x, y + 1.9f));
                        p.Add(new Vector2(x + 7.5f, y + 2.6f)); p.Add(new Vector2(next + 7f, y + 6.8f));
                    }
                    p.Add(new Vector2(Bow(r * step, Tiers), TierY(Tiers) - 1.4f)); p.Add(new Vector2(Bow(r * step, Tiers) - 2f, TierY(Tiers) + 1.5f)); p.Add(new Vector2(12f, TierY(Tiers) + 11f)); p.Add(new Vector2(0f, TierY(Tiers) + 14f));
                    return p.ConvertAll(v => new Vector2(v.x * side, v.y)).ToArray();
                }, new[] { sawn, iron, slabs, brass, timber }, (r, e) =>
                {
                    if (e == 0 || e > Tiers * 7) return e == 0 ? 0 : r % 4 == 0 ? 3 : 2;
                    int part = (e - 1) % 7;
                    return part < 3 ? part == 1 ? 3 : 1 : part == 3 ? r % 4 == 0 ? 1 : 4 : part == 5 ? 0 : 2;
                }, side);

                Transform d = Node("Gallery Lamps", Vector3.zero);
                var lights = new MeshKit();
                var people = new MeshKit();
                for (int k = 0; k < Tiers; k++)
                    for (int i = 0; i < 38; i++)
                    {
                        float z = (i + 0.8f * Hash(i, k + 10)) * Period / 38f, x = Bow(z, k) + 0.25f, y = TierY(k) + 2.05f + 0.25f * Hash(i, k + 20);
                        void Lamp1(Vector3 c, float h) => lights.Quad(c + new Vector3(0f, -h, -h), c + new Vector3(0f, -h, h), c + new Vector3(0f, h, h), c + new Vector3(0f, h, -h), Vector3.left * side);
                        void Lamp2(Vector3 c, float h) => lights.Quad(c + new Vector3(-h, -h, 0f), c + new Vector3(h, -h, 0f), c + new Vector3(h, h, 0f), c + new Vector3(-h, h, 0f), Vector3.back);
                        Lamp1(new Vector3(side * x, y, z), 0.17f); Lamp2(new Vector3(side * x, y, z), 0.17f);
                        Lamp2(new Vector3(side * (x + 2.4f + 2f * Hash(i, k + 30)), y + 0.9f + Hash(i, k + 40), z + 1f), 0.13f);
                        // Hooded shapes at the rail.
                        if (i % 2 == 1) continue;
                        var at = new Vector3(side * (x + 0.8f), y - 0.6f, z + 0.7f);
                        Vector3 top = at + Vector3.up * 1.7f, l = at + Vector3.back * 0.5f, m = at + Vector3.forward * 0.5f, b = at + Vector3.right * side * 0.6f, f = at - Vector3.right * side * 0.3f;
                        people.Tri(l, f, top, new Vector3(-side, 0f, -1f)); people.Tri(f, m, top, new Vector3(-side, 0f, 1f)); people.Tri(l, b, top, new Vector3(side, 0f, -1f));
                    }
                MeshKit.Child(d, "Lamps", lights.Build("gallery lamps"), flame, Vector3.zero, Vector3.zero);
                MeshKit.Child(d, "Choir", people.Build("choir"), robe, Vector3.zero, Vector3.zero);
                Strew(d, Period);
            }
            // The floor, laid in rings of pale and dark.
            Loft("Floor", Period, Rows, r =>
            {
                var p = new Vector2[13];
                for (int i = 0; i < 13; i++) p[i] = new Vector2((i / 6f - 1f) * 26f, Floor - 0.35f * Mathf.Cos((i / 6f - 1f) * 2.6f));
                return p;
            }, new[] { sawn, slabs, brass }, (r, e) => { int q = (int)(Mathf.Abs(e - 5.5f) + Mathf.Abs(r % 10 - 4.5f) * 0.9f); return q == 5 ? 2 : q % 2; }, 1f);

            for (int i = 0; i < 10; i++) Mullions(i);
            for (int i = 0; i < 8; i++)
            {
                Transform t = Node("Great Lamp", Vector3.zero);
                float x = (i % 2 * 2f - 1f) * (14f + 4f * Hash(i, 50)), y = 19f + 8f * Hash(i, 51), size = 2.1f + 0.7f * Hash(i, 52);
                Hung h = GreatLamp(t, new Vector3(x * 0.8f, 49f, 0f), 49f - y, size);
                Hang(Stand(t, (i + 0.2f) * Span / 8f), h);
            }
            for (int i = 0; i < 10; i++) Banner(i);
            for (int i = 0; i < 9; i++) Horns(i);
        }

        /// <summary>Slim iron piers running up through all the galleries, with a branch of lamps at each.</summary>
        void Mullions(int i)
        {
            float z = (i + 0.5f) * Span / 10f;
            Transform t = Node("Gallery Pier", Vector3.zero);
            var shaft = new Sculpt();
            var trim = new Sculpt();
            var lights = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                float into = Mathf.Repeat(z, Period);
                var p = new Vector3[Tiers + 1];
                var r = new float[Tiers + 1];
                for (int k = 0; k <= Tiers; k++) { p[k] = new Vector3(s * (Bow(into, k) - 0.7f), k == 0 ? Floor : TierY(k), 0f); r[k] = 0.62f; }
                for (int q = -1; q <= 1; q++) shaft.Tube(System.Array.ConvertAll(p, v => v + new Vector3(s * 0.5f * Mathf.Abs(q), 0f, q * 0.75f)), System.Array.ConvertAll(r, v => q == 0 ? v : v * 0.6f), 7);
                for (int k = 0; k < Tiers; k++)
                {
                    Vector3 at = new Vector3(s * (Bow(into, k) - 0.9f), TierY(k) + 0.6f, 0f);
                    trim.Lathe(new[] { new Vector2(0.9f, -0.7f), new Vector2(1.35f, -0.3f), new Vector2(1.35f, 0.3f), new Vector2(0.9f, 0.7f) }, 10, at, Quaternion.identity);
                    for (int q = -1; q <= 1; q += 2)
                    {
                        trim.Tube(new[] { at + Vector3.up * 1.4f, at + new Vector3(-s * 0.7f, 1f, q * 0.9f), at + new Vector3(-s * 0.9f, 1.7f, q * 1.5f) }, new[] { 0.12f, 0.1f, 0.1f }, 5);
                        lights.Box(at + new Vector3(-s * 0.9f, 2f, q * 1.5f), new Vector3(0.3f, 0.5f, 0.3f));
                    }
                }
            }
            Put(t, "Shafts", shaft, iron);
            Put(t, "Collars", trim, brass);
            MeshRenderer f = MeshKit.Child(t, "Branch Lamps", lights.Done("branch lamps"), flame, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Hang(Stand(t, z), new Hung { Flame = f });
        }

        /// <summary>An iron banner in hinged leaves, hung from a gallery front, a sounding horn cut on it.</summary>
        void Banner(int i)
        {
            float z = (i + 0.02f) * Span / 10f, side = i % 2 * 2f - 1f, x = side * (Bow(Mathf.Repeat(z, Period), 3) - 3.4f), top = TierY(3 + i % 3 / 2) - 0.6f;
            Transform t = Node("Iron Banner", Vector3.zero), h = Joint(t, new Vector3(x, top, 0f));
            var plate = new Sculpt();
            var edge = new Sculpt();
            const float w = 4f;
            edge.Beam(new Vector3(-w * 0.6f, 0f, 0f), new Vector3(w * 0.6f, 0f, 0f), 0.4f).Beam(Vector3.zero, new Vector3(side * 4f, 0.3f, 0f), 0.3f);
            for (int k = 0; k < 4; k++)
            {
                float y = -1.8f - k * 2.9f, narrow = w - k * 0.12f;
                plate.Box(new Vector3(0f, y, 0f), new Vector3(narrow, 2.6f, 0.2f));
                for (int s = -1; s <= 1; s += 2) edge.Box(new Vector3(s * narrow * 0.5f, y, -0.08f), new Vector3(0.24f, 2.7f, 0.34f)).Beam(new Vector3(s * narrow * 0.33f, y + 1.1f, 0f), new Vector3(s * narrow * 0.33f, y + 1.7f, 0f), 0.16f);
            }
            // The tail comes to a point.
            plate.Tube(new[] { new Vector3(0f, -11.9f, 0f), new Vector3(0f, -14.2f, 0f) }, new[] { w * 0.5f, 0f }, 4, 0.06f);
            edge.Lathe(new[] { new Vector2(0.2f, 1.5f), new Vector2(0.35f, 0f), new Vector2(0.75f, -1.2f), new Vector2(1.45f, -2f) }, 12, new Vector3(0f, -5.4f, -0.2f), Quaternion.identity);
            for (int k = 1; k <= 3; k++) for (int a = 0; a < 7; a++) { float p = (-150f + a * 17.2f) * Mathf.Deg2Rad, q = (-150f + (a + 0.9f) * 17.2f) * Mathf.Deg2Rad, r = 1f + k * 0.55f; edge.Beam(new Vector3(Mathf.Cos(p) * r, -7.6f + Mathf.Sin(p) * r, -0.16f), new Vector3(Mathf.Cos(q) * r, -7.6f + Mathf.Sin(q) * r, -0.16f), 0.12f); }
            Put(h, "Banner", plate, i % 3 == 0 ? cloth : black);
            Put(h, "Banner Edge", edge, brass);
            Hang(Stand(t, z), new Hung { T = h, Swing = 1.8f });
        }

        /// <summary>Horns standing on the floor against the galleries, mouths up, the size of bells.</summary>
        void Horns(int i)
        {
            float z = (i + 0.7f) * Span / 9f, side = i % 2 * 2f - 1f;
            Transform t = Node("Floor Horns", Vector3.zero);
            var bell = new Sculpt();
            var frame = new Sculpt();
            for (int k = -1; k <= 1; k++)
            {
                float size = k == 0 ? 2.1f : 1.5f;
                Quaternion turn = Quaternion.FromToRotation(Vector3.up, new Vector3(-side * 0.35f, 1f, -0.55f).normalized);
                var at = new Vector3(side * (15.6f + 0.8f * Mathf.Abs(k)), Floor + 1.4f, k * 3.6f);
                Horn(bell, frame, at, turn, size * 1.5f, size, 14);
                frame.Box(at + Vector3.down * 0.9f, new Vector3(1.8f, 0.9f, 1.8f)).Beam(at + new Vector3(side * 1f, -0.9f, 0f), at + turn * Vector3.up * size, 0.22f);
            }
            Put(t, "Horns", bell, brass);
            Put(t, "Mounts", frame, black);
            Stand(t, z);
        }

        /// <summary>The far curve of the chamber with its lamps, and in the middle of it the way out: a round mouth, the lane, the captive star.</summary>
        Transform Mouth()
        {
            Transform end = Node("The Mouth", Vector3.zero);
            end.localScale = Vector3.one * 0.78f;
            Material[] wall = Tones(t => Color.Lerp(t.Background, t.Fog, 0.35f), t => Color.Lerp(t.Fog, t.Rock, 0.8f)), rim = Tones(t => t.Background * 0.7f, t => Color.Lerp(t.Rock, t.Accent, 0.4f));
            Material fire = Distant(t => Flame(t) * 1.7f), night = Distant(t => t.Background * 0.12f), sun = Distant(t => new Color(2f, 0.95f, 0.35f)), star = Distant(t => Color.white * 0.9f), cage = Distant(t => t.Background * 0.5f);
            var w = new MeshKit[FarTones];
            var g = new MeshKit[FarTones];
            for (int i = 0; i < FarTones; i++) { w[i] = new MeshKit(); g[i] = new MeshKit(); }
            var lamps = new Sculpt();
            var at = new Vector3(0f, 2f, 0f);
            const float mouth = 15.5f;
            const int cuts = 52;
            // Nearer at the sides than in the middle, so every gallery bends up and away from the eye's own height.
            Vector3 On(float c, float y) { float x = (c / cuts * 2f - 1f) * 112f; return new Vector3(x, y * (0.72f + 0.62f * (x / 112f) * (x / 112f)), 10f - 26f * (x / 112f) * (x / 112f)); }
            for (int k = -4; k < 11; k++)
                for (int c = 0; c < cuts; c++)
                {
                    float y = k * 8f;
                    float[] cut = { 0f, 1.2f, 2.8f, 8f };
                    int[] tone = { 5, 4, 1 };
                    for (int e = 0; e < 3; e++)
                    {
                        Vector3 a = On(c, y + cut[e]), b = On(c + 1, y + cut[e]), p = On(c + 1, y + cut[e + 1]), q = On(c, y + cut[e + 1]);
                        if (((Vector2)(a + p) * 0.5f - (Vector2)at).magnitude < mouth * 0.93f) continue;
                        w[Mathf.Clamp(tone[e] - (c % 4 == 0 ? 1 : 0) - (k > 6 ? 1 : 0) + (Hash(c, k + 60) > 0.8f ? 1 : 0), 0, FarTones - 1)].Quad(a, b, p, q, Vector3.back);
                    }
                    for (int n = 0; n < 2; n++)
                    {
                        Vector3 l = On(c + 0.25f + 0.5f * n, y + 3.1f + 1.4f * Hash(c * 2 + n, k + 70)) + Vector3.back;
                        if (((Vector2)(l - at)).magnitude > mouth + 6f && Hash(c * 2 + n, k + 80) > 0.2f) lamps.Box(l, new Vector3(0.42f, 0.42f, 0.1f));
                    }
                }
            // The collar of the mouth: heavy segments, each a wedge with a bright inner lip, and lamps set between them.
            const int parts = 36;
            for (int k = 0; k < parts; k++)
            {
                float a0 = (k + 0.04f) * Tunnel.TwoPi / parts, a1 = (k + 0.96f) * Tunnel.TwoPi / parts, a = (a0 + a1) * 0.5f, up = 0.5f - 0.5f * Mathf.Sin(a);
                float[] r = { mouth - 0.6f, mouth + 0.7f, mouth + 3.4f, mouth + 5.6f };
                for (int e = 0; e < 3; e++)
                    g[Mathf.Clamp(e == 0 ? 5 : e == 1 ? 1 + (int)(2.4f * up) : (int)(1f + 3f * up), 0, FarTones - 1)].Quad(P(r[e], a0), P(r[e], a1), P(r[e + 1], a1), P(r[e + 1], a0), Vector3.back);
                if (k % 3 == 0) lamps.Box(P(mouth + 2.2f, a) + Vector3.back, new Vector3(0.8f, 0.8f, 0.1f));
            }
            Vector3 P(float r, float a) => at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -3f);
            var hole = new MeshKit();
            for (int k = 0; k < parts; k++) { float a = k * Tunnel.TwoPi / parts, b = (k + 1f) * Tunnel.TwoPi / parts; hole.Tri(at + Vector3.back, at + new Vector3(Mathf.Cos(a) * mouth, Mathf.Sin(a) * mouth, -1f), at + new Vector3(Mathf.Cos(b) * mouth, Mathf.Sin(b) * mouth, -1f), Vector3.back); }
            MeshKit.Child(end, "The Lane", hole.Build("lane"), night, Vector3.zero, Vector3.zero);
            var sky = new Sculpt();
            for (int k = 0; k < 46; k++) { float r = mouth * 0.92f * Mathf.Sqrt(Hash(k, 90)), a = Tunnel.TwoPi * Hash(k, 91), s = 0.07f + 0.09f * Hash(k, 92); sky.Box(at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -1.4f), new Vector3(s, s, 0.02f)); }
            Put(end, "Stars", sky, star);
            // The star in its cage.
            var c0 = at + new Vector3(2.6f, 2.2f, -1.8f);
            var ball = new MeshKit();
            for (int k = 0; k < 24; k++) { float a = k * Tunnel.TwoPi / 24f, b = (k + 1f) * Tunnel.TwoPi / 24f; ball.Tri(c0, c0 + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 2f, c0 + new Vector3(Mathf.Cos(b), Mathf.Sin(b)) * 2f, Vector3.back); }
            MeshKit.Child(end, "Captive Star", ball.Build("captive star"), sun, Vector3.zero, Vector3.zero);
            var bars = new Sculpt();
            for (int k = 0; k < 4; k++)
                for (int j = 0; j < 20; j++)
                {
                    float a = j * Tunnel.TwoPi / 20f, b = (j + 1f) * Tunnel.TwoPi / 20f, flat = 0.18f + 0.24f * k;
                    Quaternion q = Quaternion.Euler(0f, 0f, 24f + k * 42f);
                    bars.Beam(c0 + q * new Vector3(Mathf.Cos(a) * 2.7f, Mathf.Sin(a) * 2.7f * flat, 0f) + Vector3.back * 0.3f, c0 + q * new Vector3(Mathf.Cos(b) * 2.7f, Mathf.Sin(b) * 2.7f * flat, 0f) + Vector3.back * 0.3f, 0.14f);
                }
            Put(end, "Star Cage", bars, cage);
            Put(end, "Far Lamps", lamps, fire);
            for (int i = 0; i < FarTones; i++) { MeshKit.Child(end, "Far Galleries", w[i].Build("far galleries"), wall[i], Vector3.zero, Vector3.zero); MeshKit.Child(end, "Collar", g[i].Build("mouth collar"), rim[i], Vector3.zero, Vector3.zero); }
            now.Voice = Halo(end, c0 + Vector3.back * 2f, Vector2.one * 15f);
            now.Wash = Halo(end, new Vector3(0f, -10f, -18f), new Vector2(170f, 70f));
            return end;
        }

        // ---------------------------------------------------------------- motion

        static float Seen(float z) => Ease(114f, 72f, z) * Ease(-13f, 6f, z);

        protected override void Live(float dt, float speed)
        {
            // It leaves the far end and comes down the hall to you and past.
            float t = Mathf.Repeat(Clock, PulseEvery), front = 128f - t * PulseSpeed, step = 1.5f * Mathf.Sin(Clock * 1.15f);
            foreach (Hung h in now.Hangs)
            {
                float z = h.It.Pos.z, age = (z - front) / PulseSpeed, hit = age < 0f ? Mathf.Exp(-age * age * 90f) : Mathf.Exp(-age * 2.4f);
                // Chains swing up and down the hall, never across it.
                if (h.T != null) h.T.localRotation = Quaternion.Euler(h.Swing * (step + (age > 0f ? 2.6f * hit * Mathf.Sin(age * 12f) : 0f)), 0f, 0f);
                float bright = 1f - 0.62f * hit;
                if (h.Flame != null) Look.Fade(h.Flame, h.Flame.sharedMaterial.GetColor(BaseColor) * bright, Color.black, 0.999f);
                if (h.Halo != null) Look.Fade(h.Halo, (h.It.Home == null ? candle : Flame(h.It.Home.Seen)) * (h.Glow * bright * Seen(z)), Color.black, 0.999f);
            }
            // Out on the roof there is no air to carry it.
            float inside = now.Run == null ? 1f : 1f - Share(now.Run[2]);
            Theme round = now.Run == null ? null : Marked.Seen;
            for (int i = 0; i < now.Puffs.Count; i++)
            {
                Puff p = now.Puffs[i];
                float late = 5f * Hash(i, 3), z = front + late, r = 15f + 3.5f * Hash(i, 4), c = Mathf.Cos(p.Angle);
                Transform q = p.R.transform;
                q.localPosition = new Vector3(c * r, Mathf.Sin(p.Angle) * r, z) + Rail.Bend(z);
                q.localScale = new Vector3(4.6f + 2f * Hash(i, 5), 2.6f + Hash(i, 6), 1f);
                Color hue = round == null ? Color.Lerp(haze, candle, 0.3f) : Color.Lerp(Color.Lerp(round.Fog * 1.35f, round.Accent, 0.2f), Flame(round), 0.3f);
                hue.a = 0.3f * Seen(z) * inside;
                Look.Fade(p.R, hue, Color.black, 0.999f);
            }
            float sight = 1f;
            if (now.Run == null) Horizon(now.End, FarOff);
            else { sight = Sight(now.Run[0]); Beyond(t); }
            float speak = Mathf.Exp(-t * 2.2f) + 0.6f * Ease(PulseEvery - 0.5f, PulseEvery, t);
            Look.Fade(now.Voice, now.Round ? new Color(1f, 0.55f, 0.2f) * (0.7f * sight) : candle * (0.12f + 0.6f * speak), Color.black, 0.999f);
            Look.Fade(now.Wash, candle * (now.Round ? 0.14f * sight : 0.42f), Color.black, 0.999f);
        }
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    }
}
