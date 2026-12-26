using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The hall where captured ships are melted into armour (RSG-T231, stage 67): fire in the dark, on a beat. Rolling lines run
    /// down both sides with white-hot slabs on them, and every second all the forges beside them strike together, so the whole
    /// hall flinches and glows. Ladles as big as houses travel their rails, stop, and tip bright metal into the moulds. Bay
    /// after bay of furnaces glow in the walls. At the end stands the Tap, a blast furnace as tall as the hall with its notch
    /// open, and the river of metal it pours runs all the way down the floor under the lane. Past
    /// a sluice in its end wall lie the Quench and the Heaps (FoundryHallDistricts.cs, RSG-T253).
    /// </summary>
    public sealed partial class FoundryHall : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Biomes.Add<FoundryHall>(Scenery.Foundry, new Biome
        {
            FogStart = 34f, FogEnd = 160f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 12f,
            Round = new Surrounds.Place { Banks = 20, Thick = 0.26f, Size = 26f, Tint = 0.22f, From = 30f, To = 150f }
        });

        const int Bays = 10;
        const float Bay = Span / Bays, Period = Span * 0.5f, Bed = -21f, Wall = 28f, Roof = 36f;
        const float Beat = 1f, Stroke = 7.4f, Anvil = -8.6f;       // one blow a second; how far the hammer falls, and on to what

        enum Shop { Forge, Mill, Hearth, Hooks, Pit }
        static readonly Shop[] Right = { Shop.Forge, Shop.Hearth, Shop.Forge, Shop.Pit, Shop.Hooks }, Left = { Shop.Hearth, Shop.Forge, Shop.Pit, Shop.Mill, Shop.Forge };
        static readonly int[] Pits = { 2, 3, 7, 8 };        // the bays left open for a ladle: left, right, left, right
        const float PotX = 19.6f, PotY = 9.5f, MouldX = 24.4f, Mould = -15.6f, Behind = 2.8f;

        sealed class Forge { public Item It; public Transform Ram; public Vector3 At; public MeshRenderer Glow, Spill; public Transform[] Sparks; public float Side; }
        sealed class Hung { public Item It; public Transform T; public float Seed; }
        sealed class Slab { public Item It; public MeshRenderer Glow; public float Seed; }
        sealed class Ladle { public Item It; public Transform Crab, Pot, Stream; public MeshRenderer Glow, Bay; public Transform[] Drops; public float Seed, Side; }
        sealed class Mouth { public Item It; public MeshRenderer R; public float Seed; }
        sealed class Soft { public Item It; public MeshRenderer R; public float Strength; }

        readonly List<Forge> forges = new List<Forge>();
        readonly List<Hung> hung = new List<Hung>();
        readonly List<Slab> slabs = new List<Slab>();
        readonly List<Ladle> ladles = new List<Ladle>();
        readonly List<Mouth> mouths = new List<Mouth>();
        readonly List<Soft> smoke = new List<Soft>();
        readonly List<Item> falling = new List<Item>();
        readonly Dictionary<string, Transform> made = new Dictionary<string, Transform>();
        Material black, plate, worn, brick, floor, steel, hazard, hull, hot, red, dull, crust, slag, spark, cloud, shine, ray;
        readonly Material[] melt = new Material[3];       // metal under its skin, from the banks to the middle
        readonly List<Soft> heat = new List<Soft>();
        static readonly int LightId = Shader.PropertyToID("_LightColor");
        Transform end;
        MeshRenderer flare, haze, shimmer;
        Color fire, soot;
        int struck;

        // ---------------------------------------------------------------- colours

        static Color Heat(Theme t) => Color.Lerp(t.Accent, new Color(1f, 0.5f, 0.14f), 0.55f);

        protected override void Raise()
        {
            cloud = Look.Cloud(Color.white, false);
            shine = Look.Cloud(Color.white, true);
            ray = Look.Halo(Color.white, 1f);
            run = Course();
        }

        /// <summary>The hall itself: everything in it but the Tap.</summary>
        async void Forges()
        {
            black = Solid(t => Color.Lerp(t.Background, t.Rock, 0.22f), 0.05f, Surface.Plate, 5f);
            plate = Solid(t => Color.Lerp(t.Rock, new Color(0.3f, 0.28f, 0.26f), 0.6f) * 0.32f, 0.05f, Surface.Plate, 8f);
            worn = Solid(t => Color.Lerp(t.Rock, new Color(0.45f, 0.38f, 0.3f), 0.4f) * 0.42f, 0.06f, Surface.Plate, 6f);
            brick = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.2f, 0.12f), 0.55f) * 0.3f, 0.05f, Surface.Stone, 8f);
            floor = Solid(t => Color.Lerp(t.Background, t.Rock, 0.3f) * 0.8f, 0.05f, Surface.Plate, 11f);
            steel = Solid(t => Color.Lerp(t.Rock, Color.white, 0.25f) * 0.42f, 0.06f);
            hazard = Solid(t => Color.Lerp(t.Accent, t.Rock, 0.5f) * 0.42f, 0.08f, Surface.Hazard, 2.4f);
            hull = Solid(t => Color.Lerp(t.Rock, new Color(0.36f, 0.42f, 0.5f), 0.6f) * 0.46f, 0.06f, Surface.Plate, 9f);
            hot = Shine(t => Color.Lerp(Heat(t), t.Accent, 0.6f) * 1.15f);
            red = Shine(t => Heat(t) * 0.95f);
            dull = Shine(t => Heat(t) * new Color(0.62f, 0.3f, 0.2f));
            spark = Shine(t => Color.Lerp(t.Accent, Color.white, 0.2f) * 2f);
            // Skinned over at the banks and hottest down the middle; the veins between the plates carry the light.
            crust = Solid(t => Color.Lerp(t.Rock, Color.black, 0.78f) * 0.36f, 0.12f, Surface.Molten, 6f);
            slag = Solid(t => Color.Lerp(t.Rock, Color.black, 0.8f) * 0.34f, 0.05f, Surface.Rock, 4f);
            melt[0] = Solid(t => Color.Lerp(t.Rock, Color.black, 0.5f) * 0.5f, 0.3f, Surface.Molten, 6.5f);
            melt[1] = Solid(t => Color.Lerp(t.Rock, Heat(t), 0.55f) * 0.5f, 0.5f, Surface.Molten, 5f);
            melt[2] = Solid(t => Color.Lerp(Heat(t), t.Accent, 0.2f) * 0.55f, 0.65f, Surface.Molten, 4f);

            Shell();
            River();
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int b = 0; b < Bays; b++) Stand((s > 0 ? Right : Left)[b % 5], s, b);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Truss(i);
            await Slices.Breath;
            for (int i = 0; i < 10; i++) Billet(i);
            await Slices.Breath;
            for (int i = 0; i < 4; i++) Pour(i);
            Air();
        }

        protected override void Dress(Theme t)
        {
            Take(run, t);
            base.Dress(t);
            fire = Color.Lerp(Heat(t), new Color(1f, 0.42f, 0.1f), 0.4f);
            Color veins = Color.Lerp(Heat(t), t.Accent, 0.25f) * 1.3f;
            crust.SetColor(LightId, veins * 0.8f);
            for (int i = 0; i < 3; i++) melt[i].SetColor(LightId, veins * (1f + 0.25f * i));
            soot = Color.Lerp(t.Fog, t.Background, 0.35f);
            struck = 0;
        }

        // ---------------------------------------------------------------- shaping

        /// <summary>One shop's parts, a mesh for each material, for either side: x is how far out from the rail.</summary>
        sealed class Cast
        {
            readonly Dictionary<Material, Sculpt> by = new Dictionary<Material, Sculpt>();
            public readonly float S;
            /// <summary>Everything is set this much farther out.</summary>
            public float Out;
            public Cast(float side, float out_ = 0f) { S = side; Out = out_; }
            public Sculpt Of(Material m) => by.TryGetValue(m, out Sculpt s) ? s : by[m] = new Sculpt();
            public Vector3 At(float x, float y, float z) => new Vector3(S * (x + Out), y, z);
            /// <summary>tilt leans its top outward.</summary>
            public Cast Box(Material m, float x, float y, float z, float w, float h, float d, float tilt = 0f) { Of(m).Box(At(x, y, z), new Vector3(w, h, d), Quaternion.Euler(0f, 0f, -S * tilt)); return this; }
            public Cast Bar(Material m, float ax, float ay, float az, float bx, float by_, float bz, float thick) { Of(m).Beam(At(ax, ay, az), At(bx, by_, bz), thick); return this; }
            public Cast Pipe(Material m, float r, params Vector3[] path)
            {
                var p = new Vector3[path.Length];
                var thick = new float[path.Length];
                for (int i = 0; i < p.Length; i++) { p[i] = At(path[i].x, path[i].y, path[i].z); thick[i] = r; }
                Of(m).Tube(p, thick, 8);
                return this;
            }
            /// <summary>A block with its near and lane-side edges cut back: castings, housings, columns.</summary>
            public Cast Block(Material m, float x, float y, float z, float w, float h, float d, float cut)
            {
                Sculpt s = Of(m);
                var ring = new[] { new Vector2(-w * 0.5f, d * 0.5f - cut), new Vector2(-w * 0.5f, -d * 0.5f + cut), new Vector2(-w * 0.5f + cut, -d * 0.5f), new Vector2(w * 0.5f, -d * 0.5f), new Vector2(w * 0.5f, d * 0.5f), new Vector2(-w * 0.5f + cut, d * 0.5f) };
                float in_ = 1f - Mathf.Min(0.3f, cut / Mathf.Max(w, d)), y0 = y - h * 0.5f, y1 = y + h * 0.5f, c = Mathf.Min(cut, h * 0.3f);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 a = ring[i], b = ring[(i + 1) % 6], mid = (a + b) * 0.5f;
                    var o = new Vector3(S * mid.x, 0f, mid.y);
                    s.Face(At(x + a.x, y0 + c, z + a.y), At(x + b.x, y0 + c, z + b.y), At(x + b.x, y1 - c, z + b.y), At(x + a.x, y1 - c, z + a.y), o);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        float yc = e < 0 ? y0 + c : y1 - c, ye = e < 0 ? y0 : y1;
                        s.Face(At(x + a.x, yc, z + a.y), At(x + b.x, yc, z + b.y), At(x + b.x * in_, ye, z + b.y * in_), At(x + a.x * in_, ye, z + a.y * in_), o.normalized + Vector3.up * e);
                        s.Face(At(x + a.x * in_, ye, z + a.y * in_), At(x + b.x * in_, ye, z + b.y * in_), At(x, ye, z), At(x, ye, z), Vector3.up * e);
                    }
                }
                return this;
            }
            public void On(Transform t) { foreach (var kv in by) MeshKit.Child(t, "Works", kv.Value.Done("works"), kv.Key, Vector3.zero, Vector3.zero); }
        }

        static Transform Mover(Transform on, string name, Vector3 at)
        {
            Transform j = Joint(on, at);
            j.name = name;
            return j;
        }
        MeshRenderer Halo(Transform on, string name, Vector3 at, float wide, float high, float yaw = 0f)
            => Part(on, name, Look.HaloCard, ray, at, new Vector3(0f, yaw, 0f), new Vector3(wide, high, 1f)).GetComponent<MeshRenderer>();

        // ---------------------------------------------------------------- the hall itself

        void Shell()
        {
            const int rows = 20;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                // Brick to the crane rail, sooty plate above, and a slot of glowing smoke where the wall meets the roof.
                Loft("Wall", Period, rows, r =>
                {
                    float pier = r % 4 == 0 ? 1.6f : 0f;
                    return new[] { new Vector2(side * (Wall - pier), Bed - 1f), new Vector2(side * (Wall - pier), 4f), new Vector2(side * (Wall - pier * 0.6f), 18f), new Vector2(side * (Wall + 0.5f), 19f), new Vector2(side * (Wall + 0.5f), 31f), new Vector2(side * (Wall - 3f), Roof) };
                }, new[] { brick, black, plate }, (r, e) => e < 2 ? 0 : e == 2 ? 2 : 1, side);
                Loft("Roof", Period, rows, r => new[] { new Vector2(side * (Wall - 3f), Roof), new Vector2(side * 9f, Roof + 7f), new Vector2(side * 7.4f, Roof + 7.6f), new Vector2(0f, Roof + 9f) }, new[] { black, dull }, (r, e) => e == 1 && r % 4 != 0 ? 1 : 0, side);
                // Slag gutters let into the floor.
                Loft("Gutter", 55f, 22, r =>
                {
                    float mid = side * 9.6f + 0.25f * Mathf.Sin(r * Tunnel.TwoPi * 3f / 22f), wide = 0.5f + 0.35f * Hash(r, s + 70);
                    return new[] { new Vector2(side * 9.6f - 1.15f, Bed + 0.05f), new Vector2(mid - wide, Bed + 0.12f), new Vector2(mid, Bed + 0.16f), new Vector2(mid + wide, Bed + 0.12f), new Vector2(side * 9.6f + 1.15f, Bed + 0.05f) };
                }, new[] { melt[0], melt[1], melt[2], crust }, (r, e) => e == 0 || e == 3 ? 3 : Hash(r, s + 71) < 0.3f ? 0 : Hash(r * 2 + e, s + 72) < 0.6f ? 1 : 2, 1f, 1.6f);
            }
            var bed = new[]
            {
                new Vector2(-Wall - 1f, Bed), new Vector2(-11f, Bed), new Vector2(-10.6f, Bed + 0.6f), new Vector2(-8.6f, Bed + 0.6f), new Vector2(-8.2f, Bed), new Vector2(-7.4f, Bed), new Vector2(-7f, Bed + 0.9f), new Vector2(-5.9f, Bed + 0.9f), new Vector2(-5.5f, Bed - 0.6f),
                new Vector2(5.5f, Bed - 0.6f), new Vector2(5.9f, Bed + 0.9f), new Vector2(7f, Bed + 0.9f), new Vector2(7.4f, Bed), new Vector2(8.2f, Bed), new Vector2(8.6f, Bed + 0.6f), new Vector2(10.6f, Bed + 0.6f), new Vector2(11f, Bed), new Vector2(Wall + 1f, Bed)
            };
            Loft("Floor", 22f, 4, r => bed, new[] { floor, black, plate }, (r, e) => e == 2 || e == 14 ? -1 : e == 1 || e == 3 || e == 13 || e == 15 ? 2 : e > 4 && e < 12 ? 1 : 0, 1f);
        }

        /// <summary>What the Tap pours: it comes toward you down the middle of the floor, skinning over at the banks, with slag riding on it.</summary>
        void River()
        {
            const int rows = 44, lanes = 11;
            const float half = 5.7f, flow = 4f;
            Loft("River of Metal", Period, rows, r =>
            {
                float u = r * Tunnel.TwoPi / rows;
                var o = new Vector2[lanes + 1];
                for (int i = 0; i <= lanes; i++)
                {
                    float k = i * 2f / lanes - 1f, free = 1f - k * k;
                    o[i] = new Vector2(k * half + free * (0.9f * Mathf.Sin(u * 2f) + 0.3f * Mathf.Sin(u * 7f + i * 2f)), Bed - 0.05f + free * 0.1f * Mathf.Sin(u * 6f + i * 1.3f));
                }
                return o;
            }, new[] { melt[0], melt[1], melt[2], crust }, (r, e) =>
            {
                float off = Mathf.Abs(e - (lanes - 1) * 0.5f) / (lanes * 0.5f), h = Hash(e * 5, r / 2) + 0.35f * Hash(e, r);
                return off > 0.7f && h < 0.7f ? 3 : Mathf.Clamp((int)(3.1f - off * 2.7f - h * 1.2f), 0, 2);
            }, 1f, flow);

            // Slag: a few great rafts, more middling ones, and a scatter of crumbs, crowded toward the banks.
            Transform ride = Node("Slag", Vector3.zero);
            Sculpt top = new Sculpt(), rim = new Sculpt(), seam = new Sculpt();
            for (int i = 0; i < 46; i++)
            {
                float big = i < 5 ? 1.7f + 0.8f * Hash(i, 3) : i < 18 ? 0.7f + 0.6f * Hash(i, 3) : 0.16f + 0.34f * Hash(i, 3), room = half - 0.4f - big * 0.8f;
                float k = Hash(i, 2) * 2f - 1f, x = room * Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 0.6f), z = i < 5 ? (i + 0.3f * Hash(i, 1)) * 11f : Hash(i, 1) * 55f;
                Raft(top, rim, seam, new Vector3(x, Bed + 0.12f, z), big, i);
            }
            MeshKit.Child(ride, "Slag", top.Done("slag"), slag, Vector3.zero, Vector3.zero);
            MeshKit.Child(ride, "Rims", rim.Done("slag rims"), dull, Vector3.zero, Vector3.zero);
            MeshKit.Child(ride, "Seams", seam.Done("slag seams"), hot, Vector3.zero, Vector3.zero);
            Strew(ride, 55f, flow);

            // The air over it, too hot to be still.
            for (int i = 0; i < 16; i++)
            {
                Transform t = Part(transform, "Heat", Look.CloudCard(i), shine, Vector3.zero, new Vector3(0f, 0f, 24f * (Hash(i, 80) - 0.5f)), Vector3.one);
                heat.Add(new Soft { It = Stream(t, new Vector3(3.6f * (Hash(i, 81) * 2f - 1f), Bed + 2f, Back + (i + 0.5f) * Span / 16f)), R = t.GetComponent<MeshRenderer>(), Strength = 0.1f + 0.07f * Hash(i, 82) });
            }
        }

        /// <summary>One raft: a broken-edged plate with a hump of clinker on it, and round it the metal showing where it has pulled away.</summary>
        static void Raft(Sculpt top, Sculpt rim, Sculpt seam, Vector3 at, float big, int seed)
        {
            int n = big > 0.6f ? 11 : 6, own = seed * 13;
            float turn = 6.283f * Hash(seed, 5), stretch = 1.1f + 0.7f * Hash(seed, 6), gap = 1f / Mathf.Max(0.5f, big);
            Vector3 P(int i, float u, float y)
            {
                i %= n;
                float a = i * Tunnel.TwoPi / n + turn, w = big * (0.66f + 0.4f * Hash(i + own, 7)) * u;
                return at + new Vector3(Mathf.Cos(a) * w, y * Mathf.Min(1f, big), Mathf.Sin(a) * w * stretch);
            }
            float Lift(int i) => 0.1f + 0.22f * Hash(i % n + own, 8);
            float Gap(int i) => (0.05f + 0.13f * Hash(i % n + own, 9)) * gap;       // uneven, as slag breaks
            for (int i = 0; i < n; i++)
            {
                int j = i + 1;
                float a = Lift(i), b = Lift(j);
                Vector3 mid = P(i, 1f, 0f) + P(j, 1f, 0f) - at * 2f;
                top.Face(P(i, 0.01f, 0.2f), P(i, 0.55f, a), P(j, 0.55f, b), P(j, 0.01f, 0.2f), Vector3.up);
                top.Face(P(i, 0.55f, a), P(i, 0.94f, a + 0.05f), P(j, 0.94f, b + 0.05f), P(j, 0.55f, b), Vector3.up);
                top.Face(P(i, 0.94f, a + 0.05f), P(i, 1f, 0f), P(j, 1f, 0f), P(j, 0.94f, b + 0.05f), mid + Vector3.up);
                rim.Face(P(i, 0.98f, 0.06f), P(i, 1f + 2f * Gap(i), 0.02f), P(j, 1f + 2f * Gap(j), 0.02f), P(j, 0.98f, 0.06f), Vector3.up);
                if (Hash(i + own, 10) < 0.7f) seam.Face(P(i, 0.98f, 0.12f), P(i, 1f + Gap(i), 0.1f), P(j, 1f + Gap(j), 0.1f), P(j, 0.98f, 0.12f), Vector3.up);
            }
        }

        void Truss(int i)
        {
            Transform t;
            if (made.TryGetValue("truss", out Transform was)) { t = Instantiate(was.gameObject).transform; t.name = was.name; }
            else
            {
                t = Node("Roof Truss", Vector3.zero);
                var c = new Cast(1f);
                float Chord(float x) => Roof + 6f - 0.28f * Mathf.Abs(x);
                for (int d = -1; d <= 1; d += 2)
                {
                    float z = d * 0.8f;
                    c.Bar(black, -Wall + 1f, 28f, z, Wall - 1f, 28f, z, 0.6f);
                    for (int k = -6; k < 6; k++)
                    {
                        float a = k * 4.5f, b = a + 4.5f;
                        c.Bar(black, a, Chord(a), z, b, Chord(b), z, 0.5f).Bar(black, a, 28f, z, a, Chord(a), z, 0.3f);
                        if (k < 0) c.Bar(black, a, 28f, z, b, Chord(b), z, 0.26f); else c.Bar(black, a, Chord(a), z, b, 28f, z, 0.26f);
                    }
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    // Columns down the walls, built up from channels and laced.
                    for (int d = -1; d <= 1; d += 2) c.Bar(plate, s * (Wall - 2.4f), Bed, d * 1.1f, s * (Wall - 2.4f), 29f, d * 1.1f, 0.7f);
                    for (int k = 0; k < 9; k++) c.Bar(black, s * (Wall - 2.4f), Bed + 5.4f * k, k % 2 == 0 ? -1.1f : 1.1f, s * (Wall - 2.4f), Bed + 5.4f * (k + 1), k % 2 == 0 ? 1.1f : -1.1f, 0.32f);
                    c.Bar(plate, s * (Wall - 2.4f), 20f, 0f, s * (Wall - 9f), 28f, 0f, 0.8f);
                    // A shaded lamp on a drop rod.
                    c.Bar(black, s * 13f, 28f, 0f, s * 13f, 24.4f, 0f, 0.14f);
                    c.Of(plate).Lathe(new[] { new Vector2(0.2f, 0.7f), new Vector2(0.4f, 0.4f), new Vector2(1.1f, 0f) }, 12, new Vector3(s * 13f, 24f, 0f), Quaternion.identity);
                    c.Box(red, s * 13f, 24.05f, 0f, 0.8f, 0.16f, 0.8f);
                }
                // Laced across between its two faces, and braced lengthwise under the roof to the next one.
                for (int k = -6; k < 6; k++)
                {
                    float a = k * 4.5f, b = a + 4.5f, e = k % 2 == 0 ? 0.8f : -0.8f;
                    c.Bar(black, a, 28f, -e, b, 28f, e, 0.2f).Bar(black, a, Chord(a), -e, b, Chord(b), e, 0.2f);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    foreach (float x in new[] { 9f, 18f }) c.Bar(black, s * x, Chord(x), 0.8f, s * x, Chord(x), Bay - 0.8f, 0.4f);
                    c.Bar(black, s * 18f, Chord(18f), 0.8f, s * 9f, Chord(9f), Bay - 0.8f, 0.24f);
                }
                c.On(t);
                Weld(t);
                made["truss"] = t;
            }
            Aim(Stream(t, new Vector3(0f, 0f, Back + i * Bay)));
        }

        // ---------------------------------------------------------------- the shops down the sides

        void Stand(Shop shop, float side, int bay)
        {
            string key = $"{shop} {side}";
            Transform t;
            if (made.TryGetValue(key, out Transform was)) t = Instantiate(was.gameObject).transform;
            else
            {
                t = Node(shop.ToString(), Vector3.zero);
                Transform still = Mover(t, "Still", Vector3.zero);
                var c = new Cast(side);
                Line(c);
                switch (shop)
                {
                    case Shop.Forge: c.Out = Behind; Hammer(c, t); break;       // clear of the rolling line
                    case Shop.Mill: Mill(c); break;
                    case Shop.Hearth: Hearth(c, t, still); break;
                    case Shop.Hooks: Hooks(c, t); break;
                }
                c.On(still);
                Weld(still);
                made[key] = t;
            }
            t.name = shop + " Shop";
            Item it = Aim(Stream(t, new Vector3(0f, 0f, Back + (bay + 0.5f) * Bay)));
            if (shop == Shop.Forge)
            {
                Transform ram = t.Find("Ram");
                var f = new Forge { It = it, Ram = ram, At = ram.localPosition, Side = side, Glow = t.Find("Glow").GetComponent<MeshRenderer>(), Spill = t.Find("Spill").GetComponent<MeshRenderer>(), Sparks = new Transform[8] };
                for (int k = 0; k < 8; k++) f.Sparks[k] = Part(t, "Spark", MeshKit.Octa(0.5f, 0.5f, 0.5f), spark, Vector3.zero, Vector3.zero, Vector3.zero);
                forges.Add(f);
            }
            foreach (string name in new[] { "Glow A", "Glow B" }) { Transform g = t.Find(name); if (g != null) mouths.Add(new Mouth { It = it, R = g.GetComponent<MeshRenderer>(), Seed = bay * 1.7f + side + name[5] }); }
            for (int k = 0; k < 3; k++) { Transform h = t.Find("Hung " + k); if (h != null) hung.Add(new Hung { It = it, T = h, Seed = bay * 1.3f + k * 2.1f + side }); }
        }

        /// <summary>The rolling line, which runs past every shop: rollers in a bed, a guard, the drive shaft and its gearboxes.</summary>
        void Line(Cast c)
        {
            const float y = -14.6f;
            for (int e = -1; e <= 1; e += 2) c.Block(plate, 16.6f + e * 1.9f, y - 0.1f, 0f, 0.5f, 1.5f, 22f, 0.12f);
            for (int k = 0; k < 13; k++)
            {
                float z = -10.2f + 1.7f * k;
                c.Pipe(k % 2 == 0 ? steel : worn, 0.42f, new Vector3(14.95f, y + 0.35f, z), new Vector3(18.25f, y + 0.35f, z));
                if (k % 3 == 1) c.Block(black, 16.6f, y - 3.6f, z, 3.4f, 5.6f, 0.9f, 0.15f);
            }
            c.Pipe(black, 0.26f, new Vector3(19.4f, y + 0.2f, -11f), new Vector3(19.4f, y + 0.2f, 11f));
            for (int k = 0; k < 3; k++) c.Block(worn, 19.6f, y + 0.1f, -7f + 7f * k, 1.4f, 1.5f, 2f, 0.3f).Box(black, 19.6f, y - 3f, -7f + 7f * k, 1f, 5f, 1.2f);
            c.Box(hazard, 14.44f, y + 0.1f, 0f, 0.1f, 0.5f, 21.8f);
            // The crane rail on its brackets, high over the line.
            c.Block(plate, 24.6f, 20.6f, 0f, 1.1f, 1.6f, 22.2f, 0.2f).Box(steel, 24.6f, 21.6f, 0f, 0.4f, 0.4f, 22.2f);
            for (int k = -1; k <= 1; k += 2) c.Bar(black, Wall - 0.5f, 15f, k * 5.5f, 24.6f, 19.8f, k * 5.5f, 0.6f).Bar(black, Wall - 0.5f, 19.8f, k * 5.5f, 24.2f, 19.8f, k * 5.5f, 0.6f);
            // Services along the wall behind.
            c.Pipe(worn, 0.9f, new Vector3(Wall - 1.6f, 10.5f, -11.1f), new Vector3(Wall - 1.6f, 10.5f, 11.1f)).Pipe(black, 0.5f, new Vector3(Wall - 1.3f, 12.4f, -11.1f), new Vector3(Wall - 1.3f, 12.4f, 11.1f));
            for (int k = 0; k < 4; k++) c.Block(black, Wall - 1.4f, 11f, -8.2f + 5.5f * k, 2.8f, 3.4f, 0.5f, 0.1f);
        }

        /// <summary>A drop forge: two columns and a crown, with the hammer in its slides and a white billet on the anvil.</summary>
        void Hammer(Cast c, Transform root)
        {
            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * 5.1f;
                c.Block(plate, 19.4f, -1.2f, z, 6.4f, 26f, 2.6f, 0.6f).Block(worn, 16.1f, -2f, z, 0.9f, 20f, 1.5f, 0.2f).Block(black, 19.6f, -18.4f, z, 8.2f, 4.8f, 4f, 0.5f);
                for (int k = 0; k < 6; k++) c.Box(steel, 15.56f, -10.5f + 3.4f * k, z, 0.2f, 0.5f, 0.5f);
                // Tie rods with their nuts standing proud of the crown.
                c.Pipe(steel, 0.42f, new Vector3(17.2f, 8f, z), new Vector3(17.2f, 17.6f, z)).Pipe(black, 0.8f, new Vector3(17.2f, 16.2f, z), new Vector3(17.2f, 17f, z));
                c.Box(hazard, 15.6f, -13.4f, z, 0.12f, 1.6f, 1.6f);
            }
            c.Block(plate, 19.4f, 13.2f, 0f, 7f, 5.4f, 13f, 0.9f).Block(worn, 19.2f, 16.6f, 0f, 4.6f, 2f, 7f, 0.5f);
            for (int k = -1; k <= 1; k++) c.Pipe(worn, 0.95f, new Vector3(19.2f, 17f, k * 2.4f), new Vector3(19.2f, 22.4f, k * 2.4f), new Vector3(22.5f, 24.6f, k * 2.4f), new Vector3(Wall, 24.6f, k * 2.4f));
            for (int k = 0; k < 5; k++) c.Box(steel, 15.8f, 13.2f, -4.8f + 2.4f * k, 0.3f, 0.6f, 0.6f);
            c.Block(black, 19.2f, Anvil - 5.6f, 0f, 5.6f, 8.6f, 6.4f, 0.8f).Block(worn, 19f, Anvil - 0.9f, 0f, 4.4f, 1.4f, 4.6f, 0.4f);
            c.Of(hot).Lump(c.At(18.8f, Anvil + 0.45f, 0f), new Vector3(1.7f, 0.7f, 2.1f), Quaternion.identity, 0.06f, 10, 6);

            Transform ram = Mover(root, "Ram", new Vector3(0f, Anvil + 0.95f, 0f));
            var r = new Cast(c.S, Behind);
            r.Block(worn, 18.9f, 0.9f, 0f, 3.6f, 1.8f, 3.8f, 0.4f).Block(plate, 19.1f, 3.6f, 0f, 4.8f, 3.8f, 7.2f, 0.6f).Box(hazard, 16.66f, 3.6f, 0f, 0.1f, 1.1f, 5.4f);
            for (int k = -1; k <= 1; k++) r.Pipe(steel, 0.62f, new Vector3(19.2f, 5.2f, k * 2.4f), new Vector3(19.2f, 14f, k * 2.4f));
            for (int e = -1; e <= 1; e += 2) r.Block(black, 18.6f, 3.6f, e * 3.8f, 1.8f, 2.8f, 0.7f, 0.15f);
            r.On(ram);
            Weld(ram);
            Halo(root, "Glow", c.At(17.6f, Anvil + 0.6f, -1.2f), 17f, 15f);
            Halo(root, "Spill", c.At(16.6f, -4f, -1.6f), 26f, 36f, c.S * 35f);
        }

        /// <summary>A rolling stand: housings, two great rolls with the slab going between them, screws above.</summary>
        void Mill(Cast c)
        {
            for (int e = -1; e <= 1; e += 2)
            {
                // Each housing is a window frame round the roll necks.
                float x = 16.6f + e * 2.3f;
                c.Block(plate, x + 0.3f, -8.8f, -3.2f, 1f, 16.4f, 1.8f, 0.3f).Block(plate, x + 0.3f, -8.8f, 3.2f, 1f, 16.4f, 1.8f, 0.3f).Block(plate, x + 0.3f, 0.4f, 0f, 1.7f, 3f, 8.6f, 0.5f);
                c.Pipe(steel, 0.55f, new Vector3(x + 0.3f, 1.6f, 0f), new Vector3(x + 0.3f, 4.6f, 0f)).Block(worn, x + 0.3f, -11.4f, 0f, 1.1f, 2.4f, 2.8f, 0.3f).Block(worn, x + 0.3f, -16.6f, 0f, 1.1f, 2.4f, 2.8f, 0.3f);
            }
            foreach (float y in new[] { -11.5f, -15.35f }) c.Pipe(steel, 1.5f, new Vector3(15f, y, 0f), new Vector3(18.4f, y, 0f));
            foreach (float y in new[] { -8.1f, -18.75f }) c.Pipe(worn, 1.9f, new Vector3(14.9f, y, 0f), new Vector3(18.5f, y, 0f));
            c.Block(worn, 16.9f, 4.4f, 0f, 6.4f, 2.4f, 3f, 0.5f).Pipe(black, 1f, new Vector3(16.9f, 6f, -2f), new Vector3(16.9f, 6f, 2.4f));
            // Its motor house behind, with stairs up to a control pulpit.
            c.Block(plate, 24f, -13.6f, 0f, 5f, 14f, 13f, 0.8f).Block(worn, 23.4f, -4.2f, -2f, 5f, 4.4f, 6f, 0.5f).Block(black, 23.4f, -1.6f, -2f, 5.8f, 0.7f, 6.8f, 0.2f).Box(dull, 20.86f, -3.9f, -2f, 0.1f, 1.1f, 4.4f);
            for (int k = 0; k < 8; k++) c.Box(black, 21.2f, -19f + 1.6f * k, 7f - 0.8f * k, 1.5f, 0.2f, 0.9f);
            c.Bar(steel, 20.6f, -17.6f, 7.4f, 20.6f, -5.6f, 1.4f, 0.12f);
            // The accumulator that drives it: a tall pressure vessel, banded.
            c.Of(worn).Lathe(new[] { new Vector2(1.7f, -6f), new Vector2(1.7f, 7f), new Vector2(1.2f, 8.2f), new Vector2(0f, 8.7f) }, 14, c.At(24.6f, 0f, 8f), Quaternion.identity);
            foreach (float y in new[] { -3f, 1f, 5f }) c.Of(black).Lathe(new[] { new Vector2(1.7f, y - 0.3f), new Vector2(1.95f, y - 0.2f), new Vector2(1.95f, y + 0.2f), new Vector2(1.7f, y + 0.3f) }, 14, c.At(24.6f, 0f, 8f), Quaternion.identity);
        }

        /// <summary>A pair of furnaces in the wall, doors up, dull red all through.</summary>
        void Hearth(Cast c, Transform root, Transform still)
        {
            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * 5.2f;
                c.Block(brick, 25.6f, -9f, z, 7f, 24f, 8.8f, 0.7f).Block(black, 25f, 4f, z, 7.4f, 2.4f, 9.4f, 0.6f);
                // The mouth: an arch of blocks, the fire set back behind it, bars across, and a door hung above on its chains.
                for (int k = 0; k <= 8; k++)
                {
                    float a = Mathf.PI * k / 8f, dz = Mathf.Cos(a) * 3f, dy = Mathf.Sin(a) * 2.2f;
                    c.Of(worn).Box(c.At(22f, -9.4f + dy, z + dz), new Vector3(0.9f, 0.8f, 1.15f), Quaternion.Euler(-a * Mathf.Rad2Deg + 90f, 0f, 0f));
                }
                for (int k = -1; k <= 1; k += 2) c.Block(worn, 22f, -12.4f, z + k * 3.1f, 0.9f, 6f, 1f, 0.15f);
                c.Of(melt[1]).Face(c.At(21.98f, -15.2f, z - 2.6f), c.At(21.98f, -15.2f, z + 2.6f), c.At(21.98f, -9.2f, z + 2.6f), c.At(21.98f, -9.2f, z - 2.6f), new Vector3(-c.S, 0f, 0f));
                c.Of(melt[2]).Face(c.At(21.95f, -15.2f, z - 2.2f), c.At(21.95f, -15.2f, z + 2.2f), c.At(21.95f, -12.9f, z + 1.6f), c.At(21.95f, -12.6f, z - 1.4f), new Vector3(-c.S, 0f, 0f));
                for (int k = 0; k < 4; k++) c.Box(black, 21.8f, -12.4f, z - 1.8f + 1.2f * k, 0.2f, 5.6f, 0.22f);
                c.Block(plate, 21.5f, -4f, z, 0.6f, 5f, 6.4f, 0.15f).Box(hazard, 21.16f, -6f, z, 0.08f, 0.7f, 6f);
                for (int k = -1; k <= 1; k += 2) c.Bar(steel, 21.5f, -1.6f, z + k * 2.2f, 21.5f, 5.4f, z + k * 2.2f, 0.18f).Pipe(worn, 0.55f, new Vector3(21.2f, 5.6f, z + k * 2.2f), new Vector3(21.9f, 5.6f, z + k * 2.2f));
                // A flue up into the roof.
                c.Pipe(worn, 1.5f, new Vector3(25.4f, 4.6f, z), new Vector3(25.4f, 13f, z), new Vector3(25.8f, 32f, z));
                Halo(root, e < 0 ? "Glow A" : "Glow B", c.At(20.8f, -11.8f, z - 0.5f), 17f, 15f, c.S * 30f);
            }
            Kitbash.Of("Hangars_Arch").Fill(1.4f, 9f, 21f).Coat(black).Put(still, c.At(21.4f, 8f, 0f));
        }

        /// <summary>Hull plates and a cut bow on chain hoists, waiting their turn to go in.</summary>
        void Hooks(Cast c, Transform root)
        {
            // The monorail they ride, off the crane brackets.
            c.Block(worn, 20.4f, 18.8f, 0f, 0.8f, 1f, 21.6f, 0.15f);
            for (int k = -1; k <= 1; k++) c.Bar(black, 20.4f, 19.2f, k * 8f, 24.6f, 21f, k * 8f, 0.4f);
            for (int k = 0; k < 3; k++)
            {
                float z = -7.2f + 7.2f * k;
                Transform h = Mover(root, "Hung " + k, c.At(20.4f, 18.2f, z));
                var one = new Cast(c.S);
                one.Block(worn, 0f, -0.2f, 0f, 1.3f, 1.3f, 1.7f, 0.3f);
                float drop = 7f + 2.4f * Hash(k, 20);
                for (int j = 0; j < 12; j++) one.Of(steel).Box(new Vector3(0f, -0.9f - drop * (j + 0.5f) / 12f, 0f), new Vector3(j % 2 == 0 ? 0.42f : 0.14f, drop / 13f, j % 2 == 0 ? 0.14f : 0.42f));
                one.Bar(steel, 0f, -0.9f - drop, 0f, 0f, -1.9f - drop, -1.8f, 0.16f).Bar(steel, 0f, -0.9f - drop, 0f, 0f, -1.9f - drop, 1.8f, 0.16f);
                float top = -1.9f - drop;
                if (k == 1)
                {
                    // A bow, sawn off behind the forward guns.
                    Mesh bow = Foundry.Hull("foundry bow", new Foundry.Rib(-3.2f, 3.4f, 4f, 0.9f), new Foundry.Rib(0f, 3.2f, 3.7f, 0.9f), new Foundry.Rib(3f, 2.2f, 2.6f, 0.7f, -0.3f), new Foundry.Rib(5.4f, 0.7f, 1f, 0.3f, -0.6f));
                    MeshKit.Child(h, "Bow", bow, hull, new Vector3(0f, top - 5f, 0f), new Vector3(72f, 0f, 0f));
                    for (int j = 0; j < 4; j++) one.Of(black).Box(new Vector3(0f, top - 2f - 1.5f * j, 0f), new Vector3(3.55f - 0.3f * j, 0.24f, 4.1f - 0.3f * j));
                    one.Bar(black, -1f, top - 0.4f, -1.2f, -1.2f, top - 2.6f, -2.4f, 0.4f).Bar(black, 1f, top - 0.4f, -1.2f, 1.2f, top - 2.6f, -2.4f, 0.4f);
                    // What is left of her name, in raised letters no one now can read.
                    for (int j = 0; j < 7; j++) one.Of(steel).Box(new Vector3(-c.S * 1.76f, top - 3f, -1.5f + 0.5f * j), new Vector3(0.1f, 0.35f + 0.4f * Hash(j, 21), 0.3f));
                }
                else
                {
                    // A curved plate with its frames still riveted to it.
                    for (int j = 0; j < 5; j++)
                    {
                        float a0 = 0.5f * (j - 2.5f), a1 = 0.5f * (j - 1.5f);
                        Vector3 P(float a, float y) => new Vector3(-c.S * (2.6f * Mathf.Cos(a) - 2f), top - 0.2f - y, 2.6f * Mathf.Sin(a) * 1.1f);
                        one.Of(hull).Sheet(P(a0, 0f), P(a1, 0f), P(a1, 8f + 0.8f * Hash(j, 22)), P(a0, 8f + 0.8f * Hash(j - 1, 22)));
                        one.Of(worn).Beam(P(a0, 0.1f), P(a0, 7.6f), 0.24f);
                        for (int y = 1; y < 8; y += 3) one.Of(worn).Beam(P(a0, y), P(a1, y), 0.2f);
                    }
                }
                one.On(h);
                Weld(h);
            }
            c.Block(plate, 24.4f, -13f, 0f, 4.6f, 16f, 18f, 0.8f).Block(black, 24f, -4.6f, 0f, 5.6f, 0.8f, 19f, 0.2f);
            for (int k = 0; k < 5; k++) c.Box(k % 2 == 0 ? hull : worn, 23.6f, -3.8f + 0.5f * k, -5f + 0.8f * Hash(k, 23), 3.6f, 0.4f, 6.4f).Box(k % 2 == 0 ? worn : hull, 23.8f, -3.8f + 0.45f * k, 5f + 0.8f * Hash(k, 24), 3.8f, 0.36f, 5.6f);
        }

        // ---------------------------------------------------------------- what moves in it

        /// <summary>A slab on the rollers, hot at the core and going dark at its ends.</summary>
        void Billet(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Hot Slab", Vector3.zero);
            var c = new Cast(side);
            c.Block(melt[2], 16.6f, -13.4f, 0f, 2.7f, 0.75f, 7f, 0.2f).Block(red, 16.6f, -13.42f, 0f, 2.84f, 0.3f, 7.1f, 0.16f);
            for (int e = -1; e <= 1; e += 2) c.Block(melt[1], 16.6f, -13.4f, e * 3.9f, 2.68f, 0.73f, 0.9f, 0.2f).Block(crust, 16.6f, -13.4f, e * 4.4f, 2.6f, 0.68f, 0.3f, 0.12f);
            c.On(t);
            Weld(t);
            MeshRenderer glow = Halo(t, "Glow", c.At(16.4f, -12.6f, -4.6f), 11f, 9f);
            slabs.Add(new Slab { It = Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Span / 10f))), Glow = glow, Seed = i });
        }

        /// <summary>A ladle in its cradle on the crane rail, and the mould it fills.</summary>
        void Pour(int i)
        {
            float side = i % 2 * 2f - 1f;
            Transform t = Node("Ladle", Vector3.zero);
            var c = new Cast(side);
            // The mould under it, between its fume hoods.
            for (int e = -1; e <= 1; e += 2) c.Block(black, MouldX, -17.6f, e * 3.1f, 5.6f, 5.4f, 1f, 0.2f).Block(black, MouldX + e * 2.4f, -17.6f, 0f, 0.9f, 5.4f, 6f, 0.2f);
            c.Box(red, MouldX, Mould - 0.1f, 0f, 4.2f, 0.2f, 5.2f);
            c.On(t);
            Weld(t);
            // Crab on the rail, hangers, and the yoke with its hooks.
            Transform crab = Mover(t, "Crab", Vector3.zero);
            var k0 = new Cast(side);
            k0.Block(worn, 22.6f, 23.4f, 0f, 7.6f, 2f, 7f, 0.4f).Block(plate, 22.4f, 25.2f, 0f, 3.4f, 1.8f, 4f, 0.4f).Box(hazard, 18.74f, 23.4f, 0f, 0.1f, 1f, 6f);
            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * 5f;
                for (int k = -1; k <= 1; k += 2) k0.Bar(steel, PotX + k * 0.6f, 22.6f, z * 0.6f, PotX + k * 0.3f, 17.2f, z, 0.16f);
                k0.Block(worn, PotX, 13.4f, z, 1.3f, 8f, 0.8f, 0.2f).Block(black, PotX, PotY - 0.6f, z, 2f, 1.8f, 0.9f, 0.4f);
            }
            k0.Block(plate, PotX, 17f, 0f, 1.8f, 1.6f, 11.4f, 0.4f);
            k0.On(crab);
            Weld(crab);

            Transform pot = Mover(crab, "Pot", c.At(PotX, PotY, 0f));
            var p = new Cast(side);
            var line = new[] { new Vector2(0f, -5.4f), new Vector2(2.9f, -5.2f), new Vector2(3.5f, -4.4f), new Vector2(4.1f, 1.6f), new Vector2(4.4f, 1.8f), new Vector2(4.4f, 2.4f), new Vector2(3.8f, 2.4f), new Vector2(3.6f, 1.2f) };
            p.Of(plate).Lathe(line, 20, Vector3.zero, Quaternion.identity);
            foreach (float y in new[] { -3f, -0.4f }) p.Of(worn).Lathe(new[] { new Vector2(3.6f + 0.09f * (y + 4.4f), y - 0.4f), new Vector2(4f + 0.09f * (y + 4.4f), y - 0.3f), new Vector2(4f + 0.09f * (y + 4.4f), y + 0.3f), new Vector2(3.6f + 0.09f * (y + 4.4f), y + 0.4f) }, 20, Vector3.zero, Quaternion.identity);
            p.Of(hot).Lathe(new[] { new Vector2(0f, 1.3f), new Vector2(3.65f, 1.3f) }, 20, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 10; k++) { float a = k * Tunnel.TwoPi / 10f + 0.2f; p.Of(black).Beam(new Vector3(Mathf.Cos(a) * 3.7f, -4.2f, Mathf.Sin(a) * 3.7f), new Vector3(Mathf.Cos(a) * 4.25f, 1.6f, Mathf.Sin(a) * 4.25f), 0.3f); }
            for (int e = -1; e <= 1; e += 2) p.Of(steel).Tube(new[] { new Vector3(0f, 0f, e * 3.6f), new Vector3(0f, 0f, e * 5.7f) }, new[] { 0.75f, 0.75f }, 12);
            // The lip is on the wall's side, so it pours away from the lane.
            p.Of(worn).Beam(new Vector3(side * 3.6f, 2f, -0.9f), new Vector3(side * 5.3f, 2.5f, -0.5f), 0.4f).Beam(new Vector3(side * 3.6f, 2f, 0.9f), new Vector3(side * 5.3f, 2.5f, 0.5f), 0.4f);
            for (int k = 0; k < 5; k++) p.Of(k % 2 == 0 ? dull : crust).Beam(new Vector3(side * 3.9f, 1.4f - 0.2f * k, -1f + 0.5f * k), new Vector3(side * 3.8f, -1.8f + 0.5f * k, -1f + 0.5f * k), 0.2f);
            p.On(pot);
            Weld(pot);

            // The metal falling, drawn from its top so it can be let down and cut off.
            var one = new Ladle { Crab = crab, Pot = pot, Side = side, Seed = i * 2.6f, Drops = new Transform[9] };
            one.Stream = Mover(t, "Stream", c.At(MouldX, 0f, 0f));
            var s = new Sculpt();
            var path = new Vector3[8]; var thick = new float[8];
            for (int k = 0; k < 8; k++) { float u = k / 7f; path[k] = new Vector3(0.16f * Mathf.Sin(k * 2.2f), -u, 0.14f * Mathf.Cos(k * 1.7f)); thick[k] = 0.62f - 0.26f * u; }
            s.Tube(path, thick, 9);
            MeshKit.Child(one.Stream, "Metal", s.Done("pour"), hot, Vector3.zero, Vector3.zero);
            for (int k = 0; k < one.Drops.Length; k++) one.Drops[k] = Part(t, "Drop", MeshKit.Octa(0.5f, 0.5f, 0.5f), spark, Vector3.zero, Vector3.zero, Vector3.zero);
            one.Glow = Halo(t, "Glow", c.At(19.8f, -12f, -4f), 24f, 30f);
            one.Bay = Halo(t, "Lit Bay", c.At(22f, 2f, 2f), 52f, 60f, side * 25f);
            one.It = Aim(Stream(t, new Vector3(0f, 0f, Back + (Pits[i] + 0.5f) * Bay)));
            ladles.Add(one);
        }

        void Air()
        {
            for (int i = 0; i < 22; i++)
            {
                // Smoke under the roof, and a little lying at the feet of the walls.
                bool high = i % 4 != 3;
                float x = high ? Mathf.Lerp(-19f, 19f, Hash(i, 40)) : (i % 8 < 4 ? -1f : 1f) * 19f;
                Transform t = Part(transform, "Smoke", Look.CloudCard(i), cloud, Vector3.zero, new Vector3(0f, 0f, 30f * (Hash(i, 41) - 0.5f)), new Vector3(10f + 6f * Hash(i, 42), high ? 4f + 2f * Hash(i, 43) : 2.6f, 1f));
                Item it = Stream(t, new Vector3(x, high ? 25f + 5f * Hash(i, 44) : -17f, Back + (i + 0.5f) * Span / 22f), default, 0.94f + 0.2f * Hash(i, 45));
                smoke.Add(new Soft { It = it, R = t.GetComponent<MeshRenderer>(), Strength = high ? 0.5f : 0.22f });
            }
            // Scale and sparks coming down out of the roof.
            for (int i = 0; i < 36; i++)
            {
                Transform t = Part(transform, "Falling Spark", MeshKit.Octa(0.5f, 0.5f, 0.5f), i % 3 == 0 ? spark : red, Vector3.zero, Vector3.zero, new Vector3(0.07f, 0.45f, 0.07f));
                falling.Add(Stream(t, new Vector3((i % 2 * 2f - 1f) * (13f + 9f * Hash(i, 47)), 0f, Back + (i + 0.5f) * Span / 36f)));
            }
        }

        // ---------------------------------------------------------------- the horizon

        /// <summary>The Tap: hearth, bosh and stack under four great uptakes, ringed by its blast main, with the notch broken open.</summary>
        void Tap()
        {
            end = Node("The Tap", Vector3.zero);
            const int tones = 7, round = 40;
            var tone = new Material[tones];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                tone[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.4f), Color.Lerp(t.Rock * 0.6f, Heat(t), 0.25f + 0.6f * u) * 0.95f, 0.05f + 0.9f * u * u));
            }
            Material white = Distant(t => Color.Lerp(Heat(t), t.Accent, 0.75f) * 1.35f), gold = Distant(t => Color.Lerp(Heat(t), t.Accent, 0.2f)), ember = Distant(t => Heat(t) * new Color(0.62f, 0.32f, 0.22f));
            var kit = new MeshKit[tones];
            for (int i = 0; i < tones; i++) kit[i] = new MeshKit();
            // Everything is lit from the notch, low in front of it.
            var fireAt = new Vector3(0f, -13f, -26f);
            int Shade(Vector3 at, Vector3 n)
            {
                Vector3 to = fireAt - at;
                float lit = Mathf.Clamp01(Vector3.Dot(n.normalized, to.normalized) * 0.8f + 0.2f) * 26f / (12f + to.magnitude) + 0.05f;
                return Mathf.Clamp((int)(lit * tones), 0, tones - 1);
            }
            void Turned(Vector3 mid, Vector2[] line, int sides, float squash = 0.5f)
            {
                for (int i = 0; i + 1 < line.Length; i++)
                    for (int k = 0; k < sides; k++)
                    {
                        // Only the half that can be seen.
                        float a = Mathf.PI + k * Mathf.PI / sides, b = a + Mathf.PI / sides;
                        Vector3 P(Vector2 l, float t) => mid + new Vector3(Mathf.Cos(t) * l.x, l.y, Mathf.Sin(t) * l.x * squash);
                        Vector3 p = P(line[i], a), q = P(line[i], b), r = P(line[i + 1], b), s = P(line[i + 1], a);
                        Vector2 along = line[i + 1] - line[i];
                        float m = (a + b) * 0.5f;
                        var n = new Vector3(Mathf.Cos(m) * along.y, -along.x, Mathf.Sin(m) * along.y);
                        kit[Shade((p + r) * 0.5f, n)].Quad(p, q, r, s, n);
                    }
            }
            Turned(Vector3.zero, new[]
            {
                new Vector2(15f, -22f), new Vector2(15f, -9f), new Vector2(16.4f, -8.8f), new Vector2(16.4f, -7.6f), new Vector2(14.6f, -7.4f), new Vector2(18f, 2f), new Vector2(18.6f, 2.2f), new Vector2(18.6f, 3.4f), new Vector2(17.6f, 3.6f),
                new Vector2(16f, 12f), new Vector2(16.5f, 12.2f), new Vector2(16.5f, 13f), new Vector2(15.8f, 13.2f), new Vector2(14f, 22f), new Vector2(14.5f, 22.2f), new Vector2(14.5f, 23f), new Vector2(13.8f, 23.2f), new Vector2(11.6f, 33f), new Vector2(12.6f, 33.2f), new Vector2(12.6f, 35f), new Vector2(8f, 38f), new Vector2(5f, 46f)
            }, round);
            // The blast main round its waist, and a pipe down from it to each nozzle.
            var main = new Sculpt(); var pipes = new Sculpt(); var lit = new Sculpt(); var frame = new Sculpt();
            var loop = new Vector3[25]; var fat = new float[25];
            for (int k = 0; k <= 24; k++) { float a = Mathf.PI + k * Mathf.PI / 24f; loop[k] = new Vector3(Mathf.Cos(a) * 21.5f, 0f, Mathf.Sin(a) * 11.4f); fat[k] = 1.9f; }
            main.Tube(loop, fat, 9);
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.PI + (k + 0.5f) * Mathf.PI / 9f;
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.53f);
                pipes.Tube(new[] { o * 21.5f + Vector3.down * 1.4f, o * 20.5f + Vector3.down * 5.5f, o * 15.6f + Vector3.down * 8.4f }, new[] { 0.9f, 0.8f, 0.6f }, 7);
                if (k != 4) lit.Lump(o * 15.8f + new Vector3(0f, -8.2f, -0.6f), Vector3.one * 0.7f, Quaternion.identity, 0f, 7, 5);
            }
            // Uptakes bent over at the top into the downcomer, and the skip bridge climbing the side with its hoist house.
            for (int k = 0; k < 4; k++) { float x = -7.5f + 5f * k; pipes.Tube(new[] { new Vector3(x, 33f, -3f), new Vector3(x * 0.95f, 41f, -3f), new Vector3(x * 0.3f - 2f, 49f, -2f) }, new[] { 1.4f, 1.3f, 1.2f }, 8); }
            main.Tube(new[] { new Vector3(2f, 49f, -2f), new Vector3(-12f, 47f, -2f), new Vector3(-24f, 30f, -2f), new Vector3(-27f, 8f, -2f), new Vector3(-27f, -22f, -2f) }, new[] { 2.2f, 2.4f, 2.4f, 2.6f, 4.4f }, 10);
            for (int e = -1; e <= 1; e += 2) frame.Beam(new Vector3(33f, -22f, -4f + e * 1.4f), new Vector3(8f, 40f, -4f + e * 1.4f), 0.9f);
            for (int k = 0; k < 14; k++) { float u = k / 14f, v = (k + 1f) / 14f; frame.Beam(Vector3.Lerp(new Vector3(33f, -22f, -5.4f), new Vector3(8f, 40f, -5.4f), u), Vector3.Lerp(new Vector3(36.4f, -20.4f, -5.4f), new Vector3(11.4f, 41.6f, -5.4f), v), 0.4f).Beam(Vector3.Lerp(new Vector3(36.4f, -20.4f, -5.4f), new Vector3(11.4f, 41.6f, -5.4f), u), Vector3.Lerp(new Vector3(33f, -22f, -5.4f), new Vector3(8f, 40f, -5.4f), v), 0.4f); }
            frame.Beam(new Vector3(36.4f, -20.4f, -5.4f), new Vector3(11.4f, 41.6f, -5.4f), 0.7f);
            // Galleries, their rails, and the columns that carry the lintel.
            foreach (float y in new[] { 3.4f, 13f, 23f, 35f })
            {
                float r = y < 5f ? 21f : y < 15f ? 19f : y < 25f ? 17f : 15f;
                for (int k = 0; k < 16; k++)
                {
                    float a = Mathf.PI + k * Mathf.PI / 16f, b = a + Mathf.PI / 16f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.55f), q = new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r * 0.55f);
                    frame.Beam(p, q, 0.5f).Beam(p + Vector3.up * 1.6f, q + Vector3.up * 1.6f, 0.22f).Beam(p, p + Vector3.up * 1.6f, 0.2f);
                }
            }
            for (int k = 0; k < 6; k++) { float a = Mathf.PI + (k + 0.5f) * Mathf.PI / 6f; if (k == 2 || k == 3) a += (k == 2 ? -0.16f : 0.16f); frame.Beam(new Vector3(Mathf.Cos(a) * 19f, -22f, Mathf.Sin(a) * 10f), new Vector3(Mathf.Cos(a) * 18.4f, 2.4f, Mathf.Sin(a) * 9.6f), 1.5f); }
            for (int i = 0; i < tones; i++) MeshKit.Child(end, "Furnace", kit[i].Build("tap"), tone[i], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Mains", main.Done("tap mains"), tone[2], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Pipes", pipes.Done("tap pipes"), tone[3], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Frames", frame.Done("tap frames"), tone[1], Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Nozzles", lit.Done("tap nozzles"), gold, Vector3.zero, Vector3.zero);

            // The notch: a ragged breach, white inside, and the metal coming out of it in a sheet on to the runner.
            var breach = new MeshKit(); var rim = new MeshKit(); var fall = new MeshKit(); var edge = new MeshKit();
            const int cuts = 12;
            Vector3 Rag(int k, float r) { float a = k * Tunnel.TwoPi / cuts, j = r * (0.8f + 0.35f * Hash(k % cuts, 60)); return new Vector3(Mathf.Cos(a) * j, -12.4f + Mathf.Sin(a) * j * 0.95f, -8.4f); }
            for (int k = 0; k < cuts; k++)
            {
                breach.Tri(new Vector3(0f, -12.4f, -8.5f), Rag(k, 3.1f) + Vector3.back * 0.1f, Rag(k + 1, 3.1f) + Vector3.back * 0.1f, Vector3.back);
                rim.Quad(Rag(k, 3.1f), Rag(k + 1, 3.1f), Rag(k + 1, 4.5f), Rag(k, 4.5f), Vector3.back);
            }
            for (int k = 0; k < 8; k++)
            {
                float u = k / 8f, v = (k + 1) / 8f;
                Vector3 At(float t, float x) => new Vector3(x * (2.2f + 1.4f * t), -13.4f - 7.4f * Mathf.Pow(t, 1.8f), -8.8f - 10f * t);
                fall.Quad(At(u, -1f), At(u, 1f), At(v, 1f), At(v, -1f), new Vector3(0f, 0.6f, -1f));
                for (int e = -1; e <= 1; e += 2) edge.Quad(At(u, e), At(u, e * 1.35f), At(v, e * 1.35f), At(v, e), new Vector3(0f, 0.6f, -1f));
            }
            // It joins the river in the floor before the haze gives out.
            for (int k = 0; k < 7; k++)
            {
                float a = -18.6f - 4f * k, b = a - 4f, wa = Mathf.Lerp(4.8f, 1.2f, k / 7f), wb = Mathf.Lerp(4.8f, 1.2f, (k + 1) / 7f), ma = 0.5f * Mathf.Sin(k * 1.7f), mb = 0.5f * Mathf.Sin(k * 1.7f + 1.7f);
                fall.Quad(new Vector3(ma - wa * 0.6f, Bed + 0.6f, a), new Vector3(ma + wa * 0.6f, Bed + 0.6f, a), new Vector3(mb + wb * 0.6f, Bed + 0.6f, b), new Vector3(mb - wb * 0.6f, Bed + 0.6f, b), Vector3.up);
                edge.Quad(new Vector3(ma - wa, Bed + 0.4f, a), new Vector3(ma + wa, Bed + 0.4f, a), new Vector3(mb + wb, Bed + 0.4f, b), new Vector3(mb - wb, Bed + 0.4f, b), Vector3.up);
            }
            MeshKit.Child(end, "Breach", breach.Build("breach"), white, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Breach Rim", rim.Build("breach rim"), gold, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Pour", fall.Build("tap pour"), white, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Pour Edge", edge.Build("tap pour edge"), gold, Vector3.zero, Vector3.zero);
            // Furnace mouths going off to either side, in the dark.
            var row = new Sculpt();
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) row.Lump(new Vector3(e * (30f + 9f * k), -14f, 6f), new Vector3(2.2f, 2.8f, 0.4f), Quaternion.identity, 0f, 9, 6);
            MeshKit.Child(end, "Far Mouths", row.Done("far mouths"), ember, Vector3.zero, Vector3.zero);
            haze = Halo(end, "Lit Smoke", new Vector3(0f, 6f, 14f), 150f, 120f);
            flare = Halo(end, "Notch Glare", new Vector3(0f, -13f, -21f), 46f, 38f);
            shimmer = Halo(end, "River Light", new Vector3(0f, Bed + 2f, -34f), 60f, 14f);
        }

        // ---------------------------------------------------------------- motion

        /// <summary>Soft things can't be hidden by distance: they come up out of nothing, and thin away as you reach them.</summary>
        static float Seen(float z) => Ease(116f, 70f, z) * Ease(-12f, 10f, z);
        void Lit(MeshRenderer r, float strength) => Look.Fade(r, fire * strength, Color.black, 0.999f);

        protected override void Live(float dt, float speed)
        {
            float b = Mathf.Repeat(Clock, Beat) / Beat, blow = Mathf.Exp(-5.5f * b * Beat);
            int count = (int)(Clock / Beat);
            if (count != struck)
            {
                struck = count;
                if (AudioHub.I != null) AudioHub.I.Play(Sfx.Boom, 0.07f * Share(run[0]), 0.5f);
            }
            // Down hard on the beat, a moment's rest on the metal, drawn up, held, and let go.
            float up = Ease(0.1f, 0.62f, b), drop = Mathf.InverseLerp(0.84f, 1f, b), high = up * (1f - drop * drop);
            foreach (Forge f in forges) Blow(f, b, blow, high);
            Lights(b, blow);
            foreach (Slab s in slabs)
            {
                // They run between blows and stand still for them.
                s.It.Pos.z += dt * 15f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((b - 0.12f) / 0.76f)) * (s.Seed % 2f < 1f ? 1f : -1f);
                Lit(s.Glow, 0.24f * Seen(s.It.Pos.z));
            }
            foreach (Hung h in hung)
            {
                // Every blow gives the chains a kick, which dies before the next.
                float kick = 1.7f * Mathf.Exp(-3.2f * b) * Mathf.Sin(b * 19f + h.Seed), slow = 1.6f * Mathf.Sin(Clock * 0.8f + h.Seed);
                h.T.localRotation = Quaternion.Euler(slow + kick, 5f * Mathf.Sin(Clock * 0.33f + h.Seed), 0.4f * kick);
            }
            foreach (Ladle l in ladles) Tip(l, dt);
            foreach (Soft s in smoke) { Color c = Color.Lerp(soot, fire * 0.6f, 0.1f + 0.22f * blow); c.a = s.Strength * Seen(s.It.Pos.z); Look.Fade(s.R, c, Color.black, 0.999f); }
            for (int i = 0; i < heat.Count; i++)
            {
                // Comes up off the metal, spreads, wavers, and is gone.
                Soft s = heat[i];
                float t = Mathf.Repeat(Clock * 0.22f + i * 0.618f, 1f);
                s.It.Pos.y = Bed + 1f + 6f * t;
                s.It.T.localScale = new Vector3(3.6f + 2.6f * t + 0.3f * Mathf.Sin(Clock * 5f + i), 1.5f + 1.6f * t, 1f);
                Color c = fire;
                c.a = s.Strength * Ease(0f, 0.25f, t) * Ease(1f, 0.5f, t) * Seen(s.It.Pos.z);
                Look.Fade(s.R, c, Color.black, 0.999f);
            }
            for (int i = 0; i < falling.Count; i++)
            {
                // Down past the outside of the ring.
                float t = Mathf.Repeat(Clock * 0.35f + Hash(i, 48), 1f);
                falling[i].T.localPosition += new Vector3(0f, Mathf.Lerp(24f, -20f, t), 0f);
                falling[i].T.localScale = new Vector3(0.07f, 0.5f, 0.07f) * (Ease(0f, 0.1f, t) * Ease(1f, 0.7f, t));
            }
            Outside(dt);
            float flick = Sight(run[0]) * (1f + 0.08f * Mathf.Sin(Clock * 17f) * Mathf.Sin(Clock * 11f));
            Lit(flare, (0.55f + 0.14f * blow) * flick);
            Lit(haze, (0.17f + 0.06f * blow) * Sight(run[0]));
            Lit(shimmer, 0.22f * flick);
        }

        void Blow(Forge f, float b, float blow, float high)
        {
            float seen = Seen(f.It.Pos.z);
            f.Ram.localPosition = f.At + new Vector3(0f, Stroke * high, 0f);
            Lit(f.Glow, (0.16f + 0.5f * blow) * seen);
            Lit(f.Spill, 0.2f * blow * seen);
            for (int k = 0; k < f.Sparks.Length; k++)
            {
                // Scale squeezed out from between hammer and anvil, along the hall and outward, never at the lane.
                float t = b * 1.5f, a = Mathf.Lerp(-0.4f, Mathf.PI + 0.4f, Hash(k, 50 + struck % 7)), v = 9f + 7f * Hash(k, 51);
                var go = new Vector3(f.Side * Mathf.Sin(a) * v * 0.4f, 3.5f + 3f * Hash(k, 52), Mathf.Cos(a) * v);
                f.Sparks[k].localPosition = new Vector3(f.Side * (18.4f + Behind), Anvil + 0.6f, 0f) + go * t + new Vector3(0f, -11f * t * t, 0f);
                Vector3 along = go + new Vector3(0f, -22f * t, 0f);
                f.Sparks[k].localRotation = Quaternion.FromToRotation(Vector3.up, along);
                f.Sparks[k].localScale = t < 1f && seen > 0.05f ? new Vector3(0.1f, 0.05f * along.magnitude, 0.1f) * (1f - t) : Vector3.zero;
            }
        }

        void Lights(float b, float blow)
        {
            foreach (Mouth m in mouths) Lit(m.R, (0.2f + 0.04f * Mathf.Sin(Clock * 7f + m.Seed) + 0.12f * blow) * Seen(m.It.Pos.z));
        }

        /// <summary>A ladle runs up its rail, stops over the mould, tips slowly, pours, rights itself, and goes back for more.</summary>
        void Tip(Ladle l, float dt)
        {
            const float round = 9f;
            float t = Mathf.Repeat(Clock + l.Seed, round), seen = Seen(l.It.Pos.z);
            // Off along the rail and back between pours, and still for as long as it tips.
            l.Crab.localPosition = new Vector3(0f, 0f, 4.4f * (Ease(0.9f, 0f, t) + Ease(7.6f, 8.4f, t)));
            // It leans back a little before it goes over, and rocks once as it comes upright.
            float over = -4f * Ease(0.6f, 1.3f, t) * Ease(2f, 1.3f, t) + 52f * Ease(1.4f, 3.4f, t) * Ease(7f, 6f, t) - 3f * Ease(6.6f, 7f, t) * Ease(7.8f, 7f, t);
            l.Pot.localRotation = Quaternion.Euler(0f, 0f, -l.Side * over);
            float from = Ease(2.9f, 3.5f, t), cut = Ease(5.9f, 6.5f, t), flow = from * (1f - cut);
            Vector3 lip = new Vector3(l.Side * PotX, PotY, 0f) + l.Pot.localRotation * new Vector3(l.Side * 5.2f, 2.2f, 0f);
            float top = Mathf.Lerp(lip.y, Mould, cut), foot = Mathf.Lerp(lip.y, Mould, from);
            l.Stream.gameObject.SetActive(flow > 0.01f || from > 0f && cut < 0.99f);
            l.Stream.localPosition = new Vector3(lip.x - l.Side * 0.2f * cut, top, 0f);
            l.Stream.localScale = new Vector3(1f + 0.08f * Mathf.Sin(Clock * 21f), Mathf.Max(0.01f, top - foot), 1f + 0.08f * Mathf.Sin(Clock * 17f));
            l.Stream.localRotation = Quaternion.Euler(0f, Clock * 90f, 0f);
            float light = Mathf.Max(flow, 0.35f * Mathf.Exp(-0.9f * Mathf.Max(0f, t - 6.2f)) * Ease(3.3f, 3.6f, t));
            Lit(l.Glow, (0.08f + 0.42f * light) * seen);
            Lit(l.Bay, 0.17f * light * seen);
            for (int k = 0; k < l.Drops.Length; k++)
            {
                float a = Mathf.Repeat(Clock * 1.6f + k * 0.618f, 1f);
                var go = new Vector3(3f * (Hash(k, 55) - 0.5f), 7f + 4f * Hash(k, 56), 8f * (Hash(k, 57) - 0.5f));
                l.Drops[k].localPosition = new Vector3(lip.x, Mould, 0f) + go * a + new Vector3(0f, -11f * a * a, 0f);
                l.Drops[k].localScale = flow > 0.5f && seen > 0.05f ? Vector3.one * (0.24f * (1f - a)) : Vector3.zero;
            }
        }
    }
}
