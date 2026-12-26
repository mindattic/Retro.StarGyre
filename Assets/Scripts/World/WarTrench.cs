using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A square-cut fighting trench (RSG-T224), all straight edges and hard corners, with a flat floor and batteries in its
    /// walls. Between the two fronts (stage 12) it is cut stone and timber, sandbagged, shelled and half fallen in, with gunfire
    /// on the sky and a broken bastion holding one huge gun at the end; beyond a breach the walls are gone and it is burning
    /// craters under a fallen dreadnought, and past those the enemy's steel line in the sleet (RSG-T252). On the way to the Citadel it is armour plate: roofed in
    /// by leaning eaves and squeezed through armoured throats (68), or clean, fast and cut with the names of ships (69). Each
    /// kind is built the first time a stage shows it. One wall is always in the dark.
    /// </summary>
    public sealed partial class WarTrench : Winding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            var under = new Surrounds.Place { Banks = 20, Thick = 0.2f, Size = 24f, From = 235f, To = 305f };
            Biomes.Add<WarTrench>(Scenery.WarTrench,
                new Biome { FogStart = 38f, FogEnd = 165f, Natural = Kin.Plate, Beams = Kin.Truss, Room = 12f, Round = under },
                (12, new Biome { FogStart = 34f, FogEnd = 160f, Natural = Kin.Stone, Beams = Kin.Truss, Room = 12f, Round = under }));
        }

        enum Mood { Shelled, Throats, Names }
        const float Bay = 22f, Period = Bay * 5f;      // the walls repeat every five bays, so side trenches keep their openings
        const int Bays = 10;
        const float Floor = -19f, Steel = 19f, Cut = 20f;      // how far out the wall behind everything stands

        sealed class Gun { public Transform T; public Quaternion Rest; public float Seed; }
        sealed class Lift { public Transform Car, Weight; public float Seed; }
        sealed class Set
        {
            public readonly List<GameObject> All = new List<GameObject>();
            public readonly List<Gun> Guns = new List<Gun>();
            public readonly List<Lift> Lifts = new List<Lift>();
            public readonly List<KeyValuePair<Item, MeshRenderer>> Smoke = new List<KeyValuePair<Item, MeshRenderer>>();
            public readonly List<MeshRenderer> Flashes = new List<MeshRenderer>();
            public Transform End, Barrel;
            public MeshRenderer Muzzle, Core;
            public District[] Run;
        }
        readonly Dictionary<Mood, Set> sets = new Dictionary<Mood, Set>();
        Set now;
        Mood mood;

        // The first of each pair is the wall in the dark, on the left.
        readonly Material[] plate = new Material[2], dark = new Material[2], trim = new Material[2], stone = new Material[2], block = new Material[2];
        Material iron, hollow, hazard, glow, faint, wood, bag, brass, mud, deep, earth;
        readonly Material[] chase = new Material[5];
        Color smoke, spark, accent;

        protected override void Raise()
        {
            for (int i = 0; i < chase.Length; i++) chase[i] = Shine(t => t.Accent);
        }

        /// <summary>Every material there is, in the colours of whichever district is being made.</summary>
        void Paint()
        {
            Color Metal(Theme t) => Color.Lerp(t.Rock, new Color(0.33f, 0.35f, 0.39f), 0.2f);
            Color Clay(Theme t) => Color.Lerp(t.Rock, new Color(0.28f, 0.23f, 0.19f), 0.5f);
            for (int i = 0; i < 2; i++)
            {
                float lit = i == 0 ? 0.4f : 0.86f;
                plate[i] = Solid(t => Metal(t) * lit, 0.08f, Surface.Plate, 9f);
                dark[i] = Solid(t => Metal(t) * lit * 0.55f, 0.06f, Surface.Plate, 6f);
                trim[i] = Solid(t => Color.Lerp(Metal(t), Color.white, 0.12f) * lit * 1.25f, 0.08f, Surface.Plate, 14f);
                stone[i] = Solid(t => t.Rock * lit * 0.9f, 0.08f, Surface.Stone, 9f);
                block[i] = Solid(t => Color.Lerp(t.Rock, new Color(0.42f, 0.4f, 0.37f), 0.4f) * lit * 0.8f, 0.07f, Surface.Rock, 8f);
            }
            iron = Solid(t => Metal(t) * 0.3f, 0.05f);
            hollow = Solid(t => Color.Lerp(t.Background, t.Fog, 0.5f) * 0.5f, 0.02f);
            hazard = Solid(t => Color.Lerp(t.Accent, new Color(0.6f, 0.45f, 0.15f), 0.6f) * 0.42f, 0.1f, Surface.Hazard, 2.6f);
            wood = Solid(t => Color.Lerp(t.Rock, new Color(0.4f, 0.27f, 0.16f), 0.6f) * 0.55f, 0.06f);
            bag = Solid(t => Color.Lerp(t.Rock, new Color(0.55f, 0.5f, 0.4f), 0.65f) * 0.6f, 0.07f);
            brass = Solid(t => Color.Lerp(t.Rock, new Color(0.5f, 0.34f, 0.14f), 0.75f) * 0.6f, 0.06f);
            mud = Solid(t => Clay(t) * 0.5f, 0.05f, Surface.Rock, 11f);
            earth = Solid(t => Clay(t) * 0.3f, 0.05f, Surface.Rock, 11f);
            deep = Solid(t => Metal(t) * 0.36f, 0.05f, Surface.Plate, 12f);
            glow = Shine(t => t.Accent * 1.5f);
            faint = Shine(t => Color.Lerp(t.Fog, t.Accent, 0.45f) * 0.8f);
        }

        protected override void Dress(Theme t)
        {
            mood = t.Stage == 12 ? Mood.Shelled : t.Stage == 68 ? Mood.Throats : Mood.Names;
            if (!sets.TryGetValue(mood, out now))
            {
                sets[mood] = now = new Set();
                int first = transform.childCount;
                if (mood == Mood.Shelled) now.Run = Course();
                else { Paint(); Plated(); Smoke(); now.End = End(false); }
                Then(() => { for (int i = first; i < transform.childCount; i++) now.All.Add(transform.GetChild(i).gameObject); });
            }
            foreach (Set s in sets.Values) foreach (GameObject g in s.All) g.SetActive(s == now);
            Take(now.Run, t);
            base.Dress(t);
            accent = t.Accent;
            smoke = Color.Lerp(t.Fog, t.Rock, 0.45f);
            spark = Color.Lerp(new Color(1f, 0.72f, 0.45f), t.Accent, 0.3f);
        }

        // ---------------------------------------------------------------- cutting

        /// <summary>
        /// Cuts one bay's parts, a mesh for each material, for either wall: x is always how far out from the rail, and is
        /// turned over for the left. z runs from -11 to 11 along the bay.
        /// </summary>
        sealed class Chisel
        {
            readonly Dictionary<Material, Sculpt> by = new Dictionary<Material, Sculpt>();
            public readonly float S;
            public readonly int Side;
            public Chisel(float side) { S = side; Side = side < 0f ? 0 : 1; }
            public Sculpt Of(Material m) => by.TryGetValue(m, out Sculpt s) ? s : by[m] = new Sculpt();
            public Vector3 At(float x, float y, float z) => new Vector3(S * x, y, z);

            /// <summary>tilt leans its top outward, yaw turns its far end outward, pitch tips its far end down.</summary>
            public Chisel Box(Material m, float x, float y, float z, float w, float h, float d, float tilt = 0f, float yaw = 0f, float pitch = 0f)
            {
                Of(m).Box(At(x, y, z), new Vector3(w, h, d), Quaternion.Euler(pitch, S * yaw, -S * tilt));
                return this;
            }
            public Chisel Bar(Material m, float ax, float ay, float az, float bx, float by, float bz, float thick) { Of(m).Beam(At(ax, ay, az), At(bx, by, bz), thick); return this; }
            public Chisel Pipe(Material m, float r, params Vector3[] path)
            {
                var p = new Vector3[path.Length];
                var thick = new float[path.Length];
                for (int i = 0; i < p.Length; i++) { p[i] = At(path[i].x, path[i].y, path[i].z); thick[i] = r; }
                Of(m).Tube(p, thick, 7);
                return this;
            }
            /// <summary>A slab of armour standing off the wall, its front edges bevelled; x is its face.</summary>
            public Chisel Panel(Material m, float x, float y, float z, float h, float d, float thick, float bevel)
            {
                Sculpt s = Of(m);
                bevel = Mathf.Min(bevel, Mathf.Min(h, d) * 0.45f);
                var front = new Vector3[4]; var edge = new Vector3[4]; var back = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    float u = i == 1 || i == 2 ? 1f : -1f, v = i > 1 ? 1f : -1f;
                    front[i] = At(x, y + v * (h * 0.5f - bevel), z + u * (d * 0.5f - bevel));
                    edge[i] = At(x + bevel, y + v * h * 0.5f, z + u * d * 0.5f);
                    back[i] = At(x + thick, y + v * h * 0.5f, z + u * d * 0.5f);
                }
                var inward = new Vector3(-S, 0f, 0f);
                s.Face(front[0], front[1], front[2], front[3], inward);
                for (int i = 0; i < 4; i++)
                {
                    int k = (i + 1) % 4;
                    Vector3 away = i == 0 ? Vector3.down : i == 1 ? Vector3.forward : i == 2 ? Vector3.up : Vector3.back;
                    s.Face(front[i], front[k], edge[k], edge[i], away + inward);
                    s.Face(edge[i], edge[k], back[k], back[i], away);
                }
                return this;
            }
            /// <summary>A thin mark lying on a wall that faces the lane.</summary>
            public Chisel Mark(Material m, float x, float y, float z, float h, float d)
            {
                Of(m).Face(At(x, y - h * 0.5f, z - d * 0.5f), At(x, y - h * 0.5f, z + d * 0.5f), At(x, y + h * 0.5f, z + d * 0.5f), At(x, y + h * 0.5f, z - d * 0.5f), new Vector3(-S, 0f, 0f));
                return this;
            }
            public void On(Transform t)
            {
                foreach (var kv in by) MeshKit.Child(t, "Works", kv.Value.Done("works"), kv.Key, Vector3.zero, Vector3.zero);
            }
        }

        readonly Dictionary<string, Transform> made = new Dictionary<string, Transform>();

        /// <summary>A bay of one kind on one side: cut once, and copied wherever it comes again.</summary>
        void Stand(string kind, float side, int bay, Action<Chisel, Transform> cut)
        {
            string key = $"{mood} {Making?.Name} {kind} {side}";
            Transform t;
            if (made.TryGetValue(key, out Transform was)) t = Instantiate(was.gameObject).transform;
            else
            {
                t = Node(kind, Vector3.zero);
                Transform still = Joint(t, Vector3.zero);
                still.name = kind;
                var c = new Chisel(side);
                cut(c, t);
                c.On(still);
                Weld(still);
                made[key] = t;
            }
            t.name = kind;
            Transform gun = t.Find("Gun"), car = t.Find("Car");
            if (gun != null) now.Guns.Add(new Gun { T = gun, Rest = gun.localRotation, Seed = bay * 1.7f + side + 1f });
            if (car != null) now.Lifts.Add(new Lift { Car = car, Weight = t.Find("Weight"), Seed = bay * 2.3f + side });
            Aim(Stream(t, new Vector3(side * back, 0f, Back + (bay + 0.5f) * Bay)));
        }
        float back;     // how much farther out than usual the bays being made stand

        static Transform Mover(Transform on, string name, Vector3 at)
        {
            Transform j = Joint(on, at);
            j.name = name;
            return j;
        }

        /// <summary>Somewhere for licensed parts to go that is welded with the rest of the bay.</summary>
        static Transform Works(Transform root) => root.GetChild(0);

        /// <summary>Which bays of the five are open to a side trench.</summary>
        static bool Opens(float side, int bay) => bay % 5 == (side > 0f ? 2 : 4);

        // ---------------------------------------------------------------- armour plate: stages 68 and 69

        void Plated()
        {
            bool names = mood == Mood.Names;
            const int rows = 20;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Loft("Wall", Period, rows, r => new[]
                {
                    new Vector2(side * Steel, Floor - 1f), new Vector2(side * Steel, -4f), new Vector2(side * Steel, 10f), new Vector2(side * Steel, 23f), new Vector2(side * 30f, 23.5f)
                }, new[] { dark[s < 0 ? 0 : 1], deep }, (r, e) => Opens(side, r / 4) && r % 4 > 0 && r % 4 < 3 ? -1 : e == 0 ? 1 : 0, side);
                for (int b = 0; b < Bays; b++)
                {
                    int k = b % 5;
                    if (Opens(side, b)) Stand("Side Trench", side, b, SideTrench);
                    else if (k == 0) Stand("Battery", side, b, Battery);
                    else if (names)
                    {
                        if (k == 2 || k == 3) Stand("Names", side, b, Names);
                        else if (k == 1) Stand(s > 0 ? "Hoist" : "Names", side, b, s > 0 ? Hoist : Names);
                        else Stand("Blast Door", side, b, BlastDoor);
                    }
                    else if (k == 3) Stand("Battery", side, b, Battery);
                    else if (k == (s > 0 ? 1 : 2)) Stand("Gun Slits", side, b, Slits);
                    else if (k == (s > 0 ? 4 : 1)) Stand("Hoist", side, b, Hoist);
                    else Stand("Blast Door", side, b, BlastDoor);
                }
            }
            // The bed: a sunk channel down the middle between two raised walks.
            var bed = new[]
            {
                new Vector2(-20f, -17.6f), new Vector2(-14.4f, -17.6f), new Vector2(-13.8f, Floor), new Vector2(-6.4f, Floor), new Vector2(-5.8f, -19.8f),
                new Vector2(5.8f, -19.8f), new Vector2(6.4f, Floor), new Vector2(13.8f, Floor), new Vector2(14.4f, -17.6f), new Vector2(20f, -17.6f)
            };
            Loft("Bed", 22f, 4, r => bed, new[] { deep, dark[0], dark[1] }, (r, e) => e == 0 || e == 8 || e == 4 ? 0 : (r + e) % 2 == 0 ? 1 : 2, 1f);
            // Two strips let into the floor and one along each walk, in lengths that light one after another.
            var strips = new[]
            {
                new Vector2(-14.25f, -17.5f), new Vector2(-13.95f, -17.5f), new Vector2(-5.1f, -19.72f), new Vector2(-4.3f, -19.72f),
                new Vector2(4.3f, -19.72f), new Vector2(5.1f, -19.72f), new Vector2(13.95f, -17.5f), new Vector2(14.25f, -17.5f)
            };
            Loft("Strip", 55f, 20, r => strips, chase, (r, e) => r % 4 == 3 || e % 2 == 1 || (!names && (e == 2 || e == 4)) ? -1 : r / 4 % 5, 1f);

            for (int i = 0; i < 5; i++)
                if (!names) Throat(Back + (i * 2 + 1f) * Bay);
                else if (i % 2 == 0) Gallery(i == 2 ? 17.5f : 15.6f, Back + (i * 2 + 1f) * Bay);
            if (!names) Gallery(24f, Back + 2f * Bay);
        }

        /// <summary>What every bay of plate has: a stepped buttress at its near end, lamps, sills, and the parapet or the eaves.</summary>
        void Common(Chisel c)
        {
            int i = c.Side;
            c.Panel(plate[i], 14.3f, -12.6f, -10f, 13f, 3.6f, 4.8f, 0.55f).Panel(plate[i], 14.7f, 0.9f, -10f, 12f, 3f, 4.4f, 0.5f).Panel(dark[i], 15.1f, 14f, -10f, 12f, 2.6f, 4f, 0.4f);
            foreach (float y in new[] { -5.5f, 7.4f }) c.Box(iron, 16.4f, y, -10f, 4.8f, 0.8f, 4.2f).Box(trim[i], 16.2f, y + 0.62f, -10f, 4.6f, 0.3f, 3.6f);
            c.Box(glow, 15.7f, -12.4f, -11.85f, 0.28f, 7f, 0.12f).Box(faint, 15.9f, 1f, -11.55f, 0.2f, 6f, 0.12f);
            for (int k = 0; k < 4; k++) c.Box(iron, 14.45f, -17f + k * 2.9f, -11f, 0.4f, 0.5f, 0.5f).Box(iron, 14.45f, -17f + k * 2.9f, -9f, 0.4f, 0.5f, 0.5f);
            // The bed's cross sills, which tick by.
            if (c.S > 0f) c.Box(iron, 0f, -19.35f, -10f, 28f, 0.7f, 0.9f).Box(iron, 0f, -19.6f, 1f, 11f, 0.6f, 0.6f);

            if (mood == Mood.Names)
            {
                // A square parapet with teeth to it.
                c.Panel(plate[i], 15.2f, 22.2f, 1.4f, 4f, 19f, 6f, 0.7f).Box(dark[i], 17.5f, 19.6f, 1.4f, 3.4f, 1.1f, 19.4f);
                for (int k = 0; k < 4; k++) c.Panel(k % 2 == 0 ? plate[i] : trim[i], 15.6f, 25.4f, -7f + k * 5.3f, 2.6f, 3f, 4f, 0.4f);
                return;
            }
            // Eaves of armour lean in over the lane and leave a slot of sky.
            c.Box(plate[i], 13.3f, 18.8f, 0.6f, 1.6f, 15.5f, 20f, -42f).Box(dark[i], 8.4f, 25f, 0.6f, 3.4f, 1.5f, 21f, -30f);
            for (int k = 0; k < 3; k++) c.Box(iron, 13f, 17.8f, -6f + k * 6.6f, 1.4f, 14f, 0.8f, -42f);
            c.Box(faint, 14.9f, 15.6f, 1f, 0.2f, 0.4f, 14f, -42f);
        }

        /// <summary>Conduits low on the wall, clipped to it.</summary>
        void Along(Chisel c, float z0, float z1)
        {
            float z = (z0 + z1) * 0.5f;
            foreach (float y in new[] { -16.4f, -15.4f }) c.Pipe(iron, y < -16f ? 0.42f : 0.26f, new Vector3(15.4f, y, z0), new Vector3(15.4f, y, z), new Vector3(15.4f, y, z1));
            for (float at = z0 + 1.2f; at < z1; at += 3.4f) c.Box(dark[c.Side], 15.7f, -15.9f, at, 1.3f, 2.2f, 0.45f);
        }

        /// <summary>Armour over a stretch of wall, in courses of uneven slabs with a gap between, here and there a grille or a hatch.</summary>
        void Plating(Chisel c, float y0, float y1, float z0, float z1, int high, int along, int seed)
        {
            int i = c.Side;
            float h = (y1 - y0) / high, d = (z1 - z0) / along;
            for (int r = 0; r < high; r++)
                for (int n = 0; n < along; n++)
                {
                    float a = Hash(seed + r * 7, n), y = y0 + (r + 0.5f) * h, z = z0 + (n + 0.5f) * d, face = 15.7f + 0.5f * a;
                    c.Panel(a > 0.78f ? trim[i] : a < 0.25f ? dark[i] : plate[i], face, y, z, h - 0.28f, d - 0.28f, 3.4f, 0.34f);
                    if (a > 0.5f && a < 0.62f && h > 2.4f)
                    {
                        // A grille: dark, with slats standing in it.
                        c.Mark(hollow, face - 0.02f, y, z, h * 0.6f, d * 0.62f);
                        for (int k = 0; k < 4; k++) c.Box(iron, face - 0.08f, y + (k - 1.5f) * h * 0.14f, z, 0.3f, 0.14f, d * 0.6f, 30f);
                    }
                    else if (a > 0.62f && a < 0.72f) c.Panel(dark[i], face - 0.25f, y, z, h * 0.62f, d * 0.4f, 0.5f, 0.16f).Box(iron, face - 0.3f, y, z + d * 0.12f, 0.2f, 0.7f, 0.18f);
                    for (int k = -1; k <= 1; k += 2) c.Box(iron, face - 0.02f, y + h * 0.36f, z + k * d * 0.36f, 0.16f, 0.24f, 0.24f);
                }
        }

        void Upper(Chisel c, int seed) { bool tall = mood == Mood.Names; Plating(c, 9.3f, tall ? 19f : 12.6f, -8f, 11f, tall ? 2 : 1, 3, seed); }

        void Battery(Chisel c, Transform root)
        {
            Common(c); Along(c, -8f, 11f);
            int i = c.Side;
            c.Panel(plate[i], 14.9f, 7f, 1.4f, 4f, 13f, 4.2f, 0.9f).Panel(trim[i], 15.1f, -2.4f, 1.4f, 3.6f, 13f, 4f, 0.7f);
            c.Panel(plate[i], 15.3f, 2.2f, -6.2f, 5.2f, 3.4f, 3.8f, 0.5f).Panel(plate[i], 15.3f, 2.2f, 9f, 5.2f, 3.6f, 3.8f, 0.5f);
            c.Mark(glow, 14.88f, 5.7f, 1.4f, 0.2f, 9f).Mark(hollow, 18.9f, 2.2f, 1.4f, 5.4f, 12f);
            for (int k = 0; k < 5; k++) c.Box(iron, 15.2f, -0.35f, -3.6f + k * 2.5f, 0.8f, 0.5f, 0.5f);
            Plating(c, -14.4f, -4.4f, -8f, 11f, 2, 4, 3); Upper(c, 11);
            // The gun sits back in the slit and swings behind it; the barrels never come nearer the lane than the buttresses.
            Transform gun = Mover(root, "Gun", c.At(17.7f, 2f, 1.4f));
            gun.localRotation = Quaternion.LookRotation(new Vector3(-c.S, 0f, -0.75f));
            Kitbash.Of("CraizanStar_TurretBase").Fit(3.2f).Coat(iron).Put(gun);
            var g = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                float x = k * 0.62f;
                g.Tube(new[] { new Vector3(x, 0.35f, -0.4f), new Vector3(x, 0.35f, 1.1f), new Vector3(x, 0.35f, 1.15f), new Vector3(x, 0.35f, 2.7f) }, new[] { 0.42f, 0.42f, 0.24f, 0.22f }, 8);
                g.Tube(new[] { new Vector3(x, 0.35f, 2.7f), new Vector3(x, 0.35f, 3.2f) }, new[] { 0.34f, 0.34f }, 8);
            }
            g.Box(new Vector3(0f, 0.35f, 0.3f), new Vector3(2.4f, 1.5f, 1.2f)).Box(new Vector3(0f, 1.3f, 0f), new Vector3(1.4f, 0.5f, 1.6f));
            Part(gun, "Barrels", g.Done("trench gun"), dark[1], Vector3.zero, Vector3.zero, Vector3.one);
            Weld(gun);
        }

        void BlastDoor(Chisel c, Transform root)
        {
            Common(c); Along(c, -8f, -5.4f);
            int i = c.Side;
            for (int k = -1; k <= 1; k += 2)
            {
                float z = 1.6f + k * 5.9f;
                c.Panel(plate[i], 14.8f, -10.4f, z, 15f, 2.4f, 4.4f, 0.5f).Box(hazard, 14.86f, -11.4f, z, 0.24f, 9f, 1f);
                // A leaf of the door, ribbed, on two rams.
                Kitbash.Of("Hangars_Gate").Fill(0.8f, 4.5f, 13f).Coat(trim[i]).Put(Works(root), c.At(17.5f, -11f, 1.6f + k * 2.3f), new Vector3(90f, 0f, 0f));
                for (int n = 0; n < 3; n++) c.Box(dark[i], 17f, -15.5f + n * 4.4f, 1.6f + k * 2.3f, 0.7f, 0.9f, 4.1f);
                c.Pipe(iron, 0.32f, new Vector3(16.4f, -6.2f, z), new Vector3(16.6f, -7f, 1.6f + k * 2f)).Pipe(trim[i], 0.2f, new Vector3(16.5f, -14f, z), new Vector3(16.7f, -14f, 1.6f + k * 1.4f));
            }
            c.Panel(plate[i], 14.5f, -1.6f, 1.6f, 3.6f, 15f, 4.8f, 0.8f).Mark(glow, 14.48f, -2.4f, 1.6f, 0.26f, 6f).Box(hazard, 14.6f, -3.6f, 1.6f, 0.4f, 0.7f, 9.4f);
            // An apron, and its steps down to the bed.
            for (int n = 0; n < 3; n++) c.Box(dark[i], 15.4f + n * 0.7f, -18.4f + n * 0.45f, 1.6f, 2.6f, 0.5f, 9f);
            Plating(c, 0.6f, 9.1f, -8f, 11f, 2, 4, 23); Upper(c, 29);
            // A ladder up beside it.
            for (int k = -1; k <= 1; k += 2) c.Bar(iron, 15f, -17f, 9.8f + k * 0.55f, 15f, 8.6f, 9.8f + k * 0.55f, 0.16f);
            for (float y = -16.5f; y < 8.6f; y += 0.95f) c.Box(iron, 15f, y, 9.8f, 0.13f, 0.13f, 1.1f);
        }

        /// <summary>The shaft an ammunition hoist runs in, open to the lane.</summary>
        void Hoist(Chisel c, Transform root)
        {
            Common(c); Along(c, 4.6f, 11f);
            int i = c.Side;
            float top = mood == Mood.Names ? 19f : 12f;
            Plating(c, -14.4f, top, -8f, -2f, 4, 2, 41); Plating(c, -14.4f, top, 5f, 11f, 5, 2, 47);
            c.Mark(hollow, 18.8f, (top - 18f) * 0.5f, 1.5f, top + 18f, 7f);
            for (int k = -1; k <= 1; k += 2)
            {
                Kitbash.Of("Hangars_Beam").Fill(1.1f, top + 18f, 1.2f).Coat(iron).Put(Works(root), c.At(16.4f, (top - 18f) * 0.5f, 1.5f + k * 2.9f));
                c.Bar(trim[i], 15.6f, -18f, 1.5f + k * 2.2f, 15.6f, top, 1.5f + k * 2.2f, 0.2f);
            }
            for (float y = -14f; y < top; y += 4.6f) c.Box(iron, 17.4f, y, 1.5f, 0.5f, 0.6f, 5.8f);
            // The winding drum over it, and the magazine hatch at its foot.
            c.Pipe(plate[i], 1.1f, new Vector3(16.6f, top - 0.4f, -0.9f), new Vector3(16.6f, top - 0.4f, 3.9f)).Panel(plate[i], 14.9f, top - 2.4f, 1.5f, 1.3f, 7.4f, 4f, 0.3f);
            c.Panel(hazard, 15.2f, -17.6f, 1.5f, 1f, 7f, 3.6f, 0.2f);
            Transform car = Mover(root, "Car", c.At(16.2f, 0f, 1.5f)), weight = Mover(root, "Weight", c.At(17.9f, 0f, 1.5f));
            var s = new Sculpt();
            s.Box(new Vector3(0f, -1.5f, 0f), new Vector3(2f, 0.3f, 4f)).Box(new Vector3(0f, 1.6f, 0f), new Vector3(1.2f, 0.4f, 4f));
            for (int k = 0; k < 4; k++) s.Box(new Vector3(k / 2 * 1.6f - 0.8f, 0f, k % 2 * 3.8f - 1.9f), new Vector3(0.18f, 3f, 0.18f));
            s.Beam(new Vector3(0f, 1.7f, 0f), new Vector3(0f, 6f, 0f), 0.14f);
            Part(car, "Basket", s.Done("basket"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            var shells = new Sculpt();
            for (int k = 0; k < 4; k++)
            {
                float z = -1.35f + k * 0.9f;
                shells.Tube(new[] { new Vector3(0f, -1.3f, z), new Vector3(0f, 0.1f, z), new Vector3(0f, 0.7f, z), new Vector3(0f, 1.2f, z) }, new[] { 0.36f, 0.36f, 0.24f, 0f }, 8);
            }
            Part(car, "Shells", shells.Done("shells"), trim[1], Vector3.zero, Vector3.zero, Vector3.one);
            var slabs = new Sculpt();
            for (int k = 0; k < 3; k++) slabs.Box(new Vector3(0f, 1.1f * k, 0f), new Vector3(0.8f, 1f, 2f));
            Part(weight, "Slabs", slabs.Done("weight"), dark[1], Vector3.zero, Vector3.zero, Vector3.one);
        }

        /// <summary>Ranks of narrow embrasures, each under its own hood.</summary>
        void Slits(Chisel c, Transform root)
        {
            Common(c); Along(c, -8f, 11f);
            int i = c.Side;
            Plating(c, -14.4f, -11f, -8f, 11f, 1, 5, 53);
            for (int r = 0; r < 4; r++)
            {
                float y = -8.6f + r * 5.4f;
                c.Panel(r % 2 == 0 ? plate[i] : dark[i], 15.8f, y - 1.5f, 1.5f, 2.2f, 19f, 3.2f, 0.4f).Box(dark[i], 16.4f, y + 2.35f, 1.5f, 3f, 1.1f, 19f);
                for (int k = 0; k < 4; k++)
                {
                    float z = -5.6f + k * 4.75f;
                    c.Panel(plate[i], 15.4f, y + 0.8f, z + 2.35f, 2.6f, 1.5f, 3.6f, 0.3f).Box(trim[i], 15.6f, y + 1.95f, z, 1.6f, 0.4f, 3.2f, -24f);
                    c.Pipe(iron, 0.2f, new Vector3(18f, y + 0.7f, z), new Vector3(14.9f, y + 0.5f, z - 0.9f)).Mark(hollow, 18.6f, y + 0.7f, z, 2.4f, 3.4f);
                    if (Hash(r, k + 60) > 0.55f) c.Mark(faint, 15.7f, y - 0.25f, z, 0.16f, 2.4f);
                }
            }
        }

        /// <summary>Tablets cut with the names of ships, rank over rank.</summary>
        void Names(Chisel c, Transform root)
        {
            Common(c); Along(c, -8f, 11f);
            int i = c.Side;
            Plating(c, -14.4f, -11f, -8f, 11f, 1, 5, 71);
            c.Panel(dark[i], 16.2f, 3.6f, 1.5f, 28.6f, 19f, 3f, 0.3f);
            const int ranks = 11, files = 6;
            for (int r = 0; r < ranks; r++)
            {
                float y = -9.2f + r * 2.55f;
                c.Box(iron, 16.1f, y - 1.2f, 1.5f, 0.6f, 0.16f, 18.6f);
                for (int f = 0; f < files; f++)
                {
                    float z = -6.3f + f * 3.13f;
                    if (Hash(r + 90, f) < 0.04f) continue;      // one not yet hung
                    c.Panel(trim[i], 15.75f, y, z, 2.05f, 2.8f, 0.6f, 0.14f);
                    // The name in tall letters, and under it the smaller lines that say when and where.
                    float at = z - 1.1f;
                    for (int k = 0; at < z + 0.95f && k < 9; k++)
                    {
                        float wide = 0.12f + 0.2f * Hash(r * 11 + f, k);
                        if (Hash(r * 5 + f, k + 40) > 0.16f) c.Mark(hollow, 15.72f, y + 0.36f, at + wide * 0.5f, 0.62f, wide);
                        at += wide + 0.09f;
                    }
                    c.Mark(hollow, 15.72f, y - 0.36f, z - 0.35f, 0.14f, 1.5f).Mark(hollow, 15.72f, y - 0.66f, z - 0.6f, 0.1f, 1f);
                }
            }
            c.Mark(faint, 15.9f, -10.6f, 1.5f, 0.2f, 17f);
        }

        /// <summary>A trench going off to the side between ribbed walls, down to one light in the dark.</summary>
        void SideTrench(Chisel c, Transform root)
        {
            Common(c);
            int i = c.Side;
            float top = mood == Mood.Names ? 20f : 13f;
            for (int k = -1; k <= 1; k += 2)
            {
                c.Panel(plate[i], 15f, -8f, k * 7.3f, 21f, 2.9f, 5f, 0.6f).Panel(trim[i], 15.4f, 2.9f + (top - 2.9f) * 0.5f, k * 7.3f, top - 3.4f, 2.6f, 4.6f, 0.5f);
                c.Box(hazard, 15.05f, -13f, k * 7.3f, 0.3f, 6f, 1.2f);
                c.Box(deep, 40f, 1f, k * 7f, 41f, 44f, 2.4f);
                for (int n = 0; n < 5; n++) c.Box(dark[i], 23f + n * 8f, 1f, k * 5.5f, 1.4f, 42f, 0.9f).Box(iron, 27f + n * 8f, -14f, k * 5.5f, 8f, 0.6f, 0.7f).Box(faint, 27f + n * 8f, -7f, k * 5.72f, 1.6f, 0.3f, 0.12f);
            }
            c.Box(deep, 40f, -19.6f, 0f, 42f, 1.4f, 14f).Box(hollow, 60f, 0f, 0f, 1f, 42f, 14f).Box(glow, 59.3f, -11f, 0f, 0.2f, 3.4f, 2.2f);
            // Struts across its mouth.
            for (int n = 0; n < 3; n++)
            {
                float x = 21f + n * 9f, y = 12.5f + n;
                c.Box(iron, x, y, 0f, 1f, 1.2f, 12f).Bar(iron, x, y - 5f, -5.4f, x, y - 0.4f, -1f, 0.4f).Bar(iron, x, y - 5f, 5.4f, x, y - 0.4f, 1f, 0.4f);
            }
        }

        /// <summary>An armoured gallery right across the way, slits down both faces, on brackets at the walls.</summary>
        void Gallery(float y, float z)
        {
            Transform b = Node("Gallery", Vector3.zero);
            var c = new Chisel(1f);
            Sculpt hull = c.Of(plate[1]), belly = c.Of(dark[0]), rib = c.Of(iron), lit = c.Of(glow), slot = c.Of(hollow), top = c.Of(trim[1]);
            const float half = 19.5f;
            for (int n = 0; n < 7; n++)
            {
                float x = -half + (n + 0.5f) * half * 2f / 7f, w = half * 2f / 7f - 0.25f;
                for (int k = -1; k <= 1; k += 2)
                {
                    hull.Box(new Vector3(x, y + 1.1f, k * 2.7f), new Vector3(w, 1.7f, 0.7f), Quaternion.Euler(k * 14f, 0f, 0f)).Box(new Vector3(x, y + 4.2f, k * 2.6f), new Vector3(w, 1.9f, 0.7f), Quaternion.Euler(-k * 14f, 0f, 0f));
                    slot.Box(new Vector3(x, y + 2.7f, k * 2.4f), new Vector3(w, 1.5f, 0.3f));
                    if (n % 2 == 0) lit.Box(new Vector3(x, y + 2.75f, k * 2.6f), new Vector3(w * 0.7f, 0.22f, 0.1f));
                    rib.Box(new Vector3(x + w * 0.5f, y + 2.6f, k * 2.8f), new Vector3(0.5f, 5f, 0.8f));
                }
                belly.Box(new Vector3(x, y + 0.25f, 0f), new Vector3(w, 0.5f, 5f));
                rib.Beam(new Vector3(x - w * 0.5f, y + 0.1f, -2.2f), new Vector3(x + w * 0.5f, y + 0.1f, 2.2f), 0.3f);
                top.Box(new Vector3(x, y + 5.3f, 0f), new Vector3(w, 0.5f, 5.6f));
            }
            for (int k = -1; k <= 1; k += 2)
                for (int e = -1; e <= 1; e += 2) rib.Beam(new Vector3(k * 18f, y - 5.5f, e * 1.8f), new Vector3(k * 13.2f, y + 0.2f, e * 1.8f), 0.8f);
            c.On(b);
            Aim(Stream(b, new Vector3(0f, 0f, z)));
        }

        /// <summary>A throat of armour the ship goes through: eight wedges round the lane, stepped back in three collars, with
        /// the track a partition runs in cut round the middle one.</summary>
        void Throat(float z) => Aim(Stream(Throat(), new Vector3(0f, 0f, z)));
        Transform Throat()
        {
            Transform b = Node("Throat", Vector3.zero);
            var c = new Chisel(1f);
            for (int e = 0; e < 8; e++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, e * 45f);
                Vector3 At(float r, float u, float d) => q * new Vector3(r, u, 0f) + new Vector3(0f, 0f, d);
                int lit = e == 7 || e < 3 ? 1 : 0;
                // Three collars, the middle one set back.
                foreach ((float r, float d, float deepness, Material m) in new[] { (13.7f, -2.6f, 2f, plate[lit]), (14.7f, 0f, 3.2f, dark[lit]), (13.9f, 2.6f, 2f, plate[lit]) })
                    c.Of(m).Box(At(r + 2.6f, 0f, d), new Vector3(5.2f, (r * 0.4142f + 0.15f) * 2f, deepness), q);
                c.Of(iron).Box(At(14.4f, 0f, 0f), new Vector3(0.7f, 9f, 0.5f), q);
                c.Of(trim[lit]).Box(At(14.9f, 0f, -3.8f), new Vector3(1.6f, 6.4f, 0.5f), q);
                if (e % 2 == 1) c.Of(hazard).Box(At(15.4f, 0f, -4.1f), new Vector3(0.9f, 4.6f, 0.2f), q);
                else c.Of(glow).Box(At(14.9f, 0f, -4.1f), new Vector3(0.26f, 4.4f, 0.12f), q);
                for (int k = -1; k <= 1; k += 2)
                {
                    c.Of(iron).Box(At(16.8f, k * 5.4f, -3.8f), new Vector3(4f, 1.1f, 0.9f), q * Quaternion.Euler(0f, 0f, k * 22.5f));
                    c.Of(iron).Beam(At(18.6f, k * 2f, -4f), At(15.2f, k * 3.2f, -4f), 0.34f);
                }
                // Built into the wall on either hand.
                if (e % 4 == 0) c.Of(plate[lit]).Box(At(20f, 0f, 0f), new Vector3(3f, 36f, 7.6f));
            }
            c.On(b);
            return b;
        }

        // ---------------------------------------------------------------- stone and timber: stage 12

        /// <summary>The bays that have lost the top of their wall.</summary>
        static bool Fallen(float side, int bay) => bay % 5 == (side > 0f ? 4 : 1);

        void Shelled()
        {
            const int rows = 40;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                int salt = s + 5;
                Loft("Revetment", Period, rows, r =>
                {
                    float into = r % 8 / 8f, bite = Fallen(side, r / 8) ? Mathf.Sin(into * Mathf.PI) : 0f, slip = 5f * bite;
                    float top = 21.5f + 2.4f * (Hash(r / 2, salt) - 0.5f) - 11f * bite - (Hash(r, salt + 20) > 0.82f ? 2.6f : 0f);
                    var ys = new[] { Floor - 1.5f, -13f, -6.5f, 0f, 6.5f, Mathf.Min(12.5f, top - 3f), top - 1.4f, top };
                    var p = new Vector2[ys.Length + 1];
                    for (int k = 0; k < ys.Length; k++) p[k] = new Vector2(side * (Cut + 0.5f * Hash(r * 9 + k, salt) + slip * k / 7f), ys[k]);
                    p[ys.Length] = new Vector2(side * 34f, top + 1f);
                    return p;
                }, new[] { stone[s < 0 ? 0 : 1], block[s < 0 ? 0 : 1], earth }, (r, e) =>
                    Opens(side, r / 8) && r % 8 > 1 && r % 8 < 6 ? -1 : e == 7 ? 2 : Hash(r * 3 + e, salt + 8) > 0.8f || (Fallen(side, r / 8) && e > 3) ? 1 : 0, side);
                for (int b = 0; b < Bays; b++)
                {
                    int k = b % 5;
                    if (Opens(side, b)) Stand("Sap", side, b, Sap);
                    else if (Fallen(side, b)) Stand("Fall", side, b, Fall);
                    else if (k == (s > 0 ? 1 : 3)) Stand("Dugout", side, b, Dugout);
                    else if (k == 0) Stand("Casemate", side, b, Casemate);
                    else Stand("Firestep", side, b, Firestep);
                }
            }
            Loft("Mud", 55f, 14, r =>
            {
                var p = new Vector2[10];
                float Hole(float x, float at, float z, float wide) => Mathf.Max(0f, 1f - new Vector2(x - at, r * 3.93f - z).magnitude / wide);
                for (int i = 0; i < 10; i++)
                {
                    float x = (i - 4.5f) * 4.8f;
                    p[i] = new Vector2(x, Floor - 0.4f + 1.1f * Hash(r, i + 70) + 0.08f * Mathf.Abs(x) - 3f * (Hole(x, -7f, 18f, 7f) + Hole(x, 6f, 40f, 6f)));
                }
                return p;
            }, new[] { mud, earth }, (r, e) => Hash(r, e + 80) > 0.62f ? 0 : 1, 1f);

            for (int i = 0; i < Bays; i++) Litter(i);
            Footbridge(17f, 1f, Back + 1.5f * Bay); Footbridge(16f, -1f, Back + 5.6f * Bay); Footbridge(18.5f, 1f, Back + 8.3f * Bay);
        }

        /// <summary>Sandbags laid in courses like bricks, sagging where they have been hit.</summary>
        void Bags(Chisel c, float x, float y, float z0, float z1, int courses, int seed)
        {
            for (int r = 0; r < courses; r++)
                for (float z = z0 + r % 2 * 0.75f; z < z1; z += 1.5f)
                {
                    float h = Hash(seed + r * 5, (int)(z * 4f) + 300);
                    if (r == courses - 1 && h < 0.3f) continue;
                    c.Of(bag).Lump(c.At(x + r * 0.16f + 0.25f * h, y + r * 0.62f, z), new Vector3(0.62f, 0.4f, 0.86f), Quaternion.Euler(8f * (h - 0.5f), 20f * (h - 0.5f), 10f * (h - 0.5f)), 0.1f, 7, 4);
                }
        }

        /// <summary>Timber holding the stone back: posts, a waling beam, planks with some of them sprung, and wire looped along it.</summary>
        void Lining(Chisel c, int seed, float z0, float z1, float top)
        {
            float mid = (z0 + z1) * 0.5f, all = z1 - z0;
            for (float z = z0; z <= z1; z += 4.4f) c.Box(wood, 19.4f, (top - 19f) * 0.5f, z, 0.7f, top + 19f, 0.7f, 1.5f * (Hash(seed, (int)z + 20) - 0.5f));
            c.Box(wood, 19f, top - 2.2f, mid, 0.5f, 0.6f, all + 1f).Box(wood, 19f, -11f, mid, 0.5f, 0.6f, all + 1f);
            for (int r = 0; r < 7; r++)
            {
                float h = Hash(seed + 3, r), len = all * (0.55f + 0.45f * h);
                c.Box(wood, 19.75f, -17.6f + r * 1.05f, z0 + len * 0.5f + (all - len) * Hash(seed, r + 9), 0.26f, 0.9f, len, 0f, 0f, h > 0.8f ? 4f : 0f);
            }
            for (float z = z0; z + 4.4f <= z1; z += 4.4f) c.Pipe(iron, 0.09f, new Vector3(18.95f, 3f, z), new Vector3(18.9f, 2.2f, z + 1.4f), new Vector3(18.9f, 2.2f, z + 3f), new Vector3(18.95f, 3f, z + 4.4f));
        }

        /// <summary>Pickets, and coils of wire against the sky.</summary>
        void Wire(Chisel c, float x, float y, float z0, float z1)
        {
            for (float z = z0; z <= z1; z += 6f) c.Bar(iron, x, y - 1f, z, x - 0.5f, y + 2.6f, z + 0.4f, 0.16f);
            const int n = 46;
            var p = new Vector3[n];
            var thick = new float[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * 0.85f;
                p[i] = c.At(x - 0.2f + 0.9f * Mathf.Cos(a), y + 1.3f + 0.9f * Mathf.Sin(a), Mathf.Lerp(z0, z1, i / (n - 1f)));
                thick[i] = 0.06f;
            }
            c.Of(iron).Tube(p, thick, 3);
        }

        void Buttress(Chisel c)
        {
            int i = c.Side;
            c.Panel(stone[i], 18.8f, -11.5f, -10f, 16f, 3.4f, 4f, 0.4f).Panel(stone[i], 19.1f, 3.5f, -10f, 14f, 2.8f, 4f, 0.4f).Panel(block[i], 18.3f, 15.6f, -10f, 9.6f, 3.4f, 5f, 0.5f);
            c.Box(block[i], 20f, -3.2f, -10f, 3.4f, 0.7f, 4.2f).Box(block[i], 19.6f, 20.8f, -10f, 5.4f, 1.1f, 4.4f, 0f, 0f, 3f);
        }

        void Firestep(Chisel c, Transform root)
        {
            Buttress(c); Lining(c, 7, -7f, 10.6f, 16f); Wire(c, 20.4f, 23f, -9f, 11f);
            Bags(c, 18.6f, 20.4f, -8f, 11f, 4, 3); Bags(c, 18.7f, -18.4f, -4f, 8f, 3, 13);
            c.Box(wood, 18.2f, 13.6f, 1.5f, 3f, 0.4f, 18f);
            for (int k = 0; k < 5; k++) c.Bar(wood, 17f, 13.4f, -6f + k * 4f, 20f, 10f, -6f + k * 4f, 0.4f);
            for (int k = -1; k <= 1; k += 2) c.Bar(wood, 18.6f, -18f, 3f + k * 0.6f, 19.1f, 14f, 3f + k * 0.6f, 0.2f);
            for (float y = -17f; y < 13f; y += 1.2f) c.Box(wood, 18.62f + (y + 18f) * 0.0156f, y, 3f, 0.16f, 0.16f, 1.2f);
        }

        /// <summary>The wall shot down: broken stone run out over the floor, and the beams that were in it.</summary>
        void Fall(Chisel c, Transform root)
        {
            Buttress(c);
            int i = c.Side;
            for (int k = 0; k < 34; k++)
            {
                float h = Hash(k, 101), far = Mathf.Lerp(14.5f, 25f, Hash(k, 102)), size = Mathf.Lerp(0.7f, 2.6f, h * h);
                // A slope: low toward the lane, climbing to the breach.
                Vector3 at = c.At(far, Mathf.Lerp(-19f, 7f, Mathf.InverseLerp(15f, 25f, far)), Mathf.Lerp(-8f, 10.5f, Hash(k, 103)));
                Quaternion q = Quaternion.Euler(360f * Hash(k, 104), 360f * Hash(k, 105), 360f * Hash(k, 106));
                if (k % 3 == 0) c.Of(stone[i]).Box(at, new Vector3(size * 1.5f, size, size * 2f), q);
                else c.Of(block[i]).Lump(at, new Vector3(size, size * 0.8f, size * 1.1f), q, 0.24f, 7, 5);
            }
            c.Bar(wood, 16.4f, -18f, -4f, 23f, 6f, 1f, 0.8f).Bar(wood, 17f, -17f, 7f, 22f, 1f, 4f, 0.7f).Bar(iron, 21f, 9f, -5f, 18.6f, 12.6f, -1f, 0.34f).Bar(iron, 22f, 8f, 6f, 19f, 13f, 5f, 0.3f);
            Bags(c, 16.4f, -17.8f, -3f, 6f, 2, 31);
        }

        void Dugout(Chisel c, Transform root)
        {
            Buttress(c); Lining(c, 17, -7f, -2.4f, 14f); Wire(c, 20.4f, 23f, -9f, 11f); Bags(c, 18.6f, 20.4f, -8f, 11f, 3, 43);
            int i = c.Side;
            // A doorway in the wall's foot between props, with the light of someone still inside.
            c.Box(hollow, 19.9f, -13f, 4f, 0.5f, 10f, 5f).Box(faint, 19.55f, -9.2f, 4f, 0.1f, 0.22f, 3.8f);
            // A lantern on a hook inside, and the blanket hung across half of it.
            c.Bar(iron, 19.2f, -7.8f, 4.6f, 19.2f, -10f, 4.6f, 0.08f).Box(glow, 19.2f, -10.4f, 4.6f, 0.36f, 0.6f, 0.36f).Box(iron, 19.2f, -10f, 4.6f, 0.56f, 0.14f, 0.56f).Box(bag, 19.4f, -13.4f, 2.7f, 0.14f, 8.6f, 2.2f, 1.5f);
            for (int k = -1; k <= 1; k += 2) c.Box(wood, 18.4f, -13f, 4f + k * 3f, 1f, 11.4f, 1f, k * 0.6f);
            c.Box(wood, 18.3f, -7.2f, 4f, 1.4f, 1.2f, 8.4f).Box(iron, 17.4f, -6.2f, 4f, 3.6f, 0.2f, 8.8f, -14f);
            Bags(c, 17.4f, -18.4f, -1.6f, 0.8f, 5, 51); Bags(c, 17.4f, -18.4f, 7.6f, 10.6f, 5, 57); Bags(c, 18f, -5.6f, 0f, 8f, 3, 61);
            // Its stovepipe, and slabs over the roof of it.
            c.Pipe(iron, 0.34f, new Vector3(18.8f, -5f, 7.4f), new Vector3(18.8f, 6f, 7.4f), new Vector3(18.6f, 7.2f, 7.1f), new Vector3(18f, 7.6f, 6.6f));
            for (int k = 0; k < 4; k++) c.Panel(k % 2 == 0 ? block[i] : stone[i], 19.2f, 2f + k * 3.6f, 1f + 2.2f * (k % 2), 3.2f, 7f, 2f, 0.4f);
        }

        /// <summary>A gun house set high in the wall, its gun still searching.</summary>
        void Casemate(Chisel c, Transform root)
        {
            Buttress(c); Lining(c, 27, -7f, 10.6f, 8f);
            int i = c.Side;
            c.Panel(block[i], 16.4f, 19.6f, 1.5f, 3.4f, 14f, 7f, 0.8f).Panel(block[i], 17f, 12.9f, 1.5f, 2.2f, 14f, 6f, 0.5f);
            for (int k = -1; k <= 1; k += 2) c.Panel(stone[i], 16.9f, 16f, 1.5f + k * 5.4f, 4.4f, 3.4f, 6f, 0.4f).Bar(wood, 17.6f, 11.6f, 1.5f + k * 4.5f, 19.8f, 6.5f, 1.5f + k * 4.5f, 0.7f);
            c.Mark(hollow, 19.8f, 16f, 1.5f, 5f, 9f);
            Bags(c, 17f, 21.8f, -5f, 8f, 3, 71);
            Transform gun = Mover(root, "Gun", c.At(19.4f, 15.6f, 1.5f));
            gun.localRotation = Quaternion.LookRotation(new Vector3(-c.S, 0.1f, -0.9f));
            Kitbash.Of("Bridge_TurretBase").Fit(3f).Coat(iron).Put(gun, new Vector3(0f, -1.2f, 0f));
            var g = new Sculpt();
            g.Box(new Vector3(0f, 0f, 0.1f), new Vector3(1.3f, 1.3f, 2.4f)).Box(new Vector3(0f, 0.2f, 1.5f), new Vector3(3f, 2.4f, 0.22f), Quaternion.Euler(-14f, 0f, 0f));
            g.Tube(new[] { new Vector3(0f, 0.1f, 1.2f), new Vector3(0f, 0.1f, 2.7f), new Vector3(0f, 0.1f, 2.75f), new Vector3(0f, 0.1f, 4.4f) }, new[] { 0.44f, 0.42f, 0.28f, 0.24f }, 9);
            g.Tube(new[] { new Vector3(0f, 0.1f, 4.4f), new Vector3(0f, 0.1f, 5f) }, new[] { 0.42f, 0.42f }, 9);
            Part(gun, "Piece", g.Done("field gun"), iron, Vector3.zero, Vector3.zero, Vector3.one);
            Weld(gun);
        }

        /// <summary>A sap dug off to the side, propped, going away into the dark.</summary>
        void Sap(Chisel c, Transform root)
        {
            Buttress(c); Wire(c, 21f, 23f, -9f, -5f);
            int i = c.Side;
            for (int k = -1; k <= 1; k += 2)
            {
                c.Box(block[i], 41f, 1f, k * 7.2f, 42f, 42f, 3f, 0f, k * 1.5f).Panel(stone[i], 18.9f, 0f, k * 7.4f, 40f, 3f, 5f, 0.4f);
                for (int n = 0; n < 6; n++) c.Box(wood, 22f + n * 6f, -3f, k * 5.5f, 0.8f, 32f, 0.8f, 2f * (Hash(n, k + 120) - 0.5f));
                for (int n = 0; n < 4; n++) c.Box(wood, 32f, -17f + n * 1.4f, k * 5.75f, 24f, 1f, 0.3f);
            }
            for (int n = 0; n < 5; n++) c.Box(wood, 22f + n * 6f, 11f - n * 0.6f, 0f, 0.8f, 0.8f, 11.4f, 0f, 0f, 2f * (Hash(n, 131) - 0.5f));
            c.Box(earth, 41f, -19.4f, 0f, 44f, 1.2f, 15f).Box(hollow, 60f, 0f, 0f, 1f, 42f, 15f).Box(faint, 46f, 4f, -5f, 0.5f, 0.7f, 0.5f).Box(faint, 34f, 5f, 5f, 0.5f, 0.7f, 0.5f);
            Bags(c, 19.4f, -18.4f, -5f, -1.5f, 6, 77);
        }

        /// <summary>What lies about on the floor: duckboards, rubble, tank traps, spent cases, and here and there a gun knocked over.</summary>
        void Litter(int i)
        {
            Transform t = Node("Litter", Vector3.zero);
            var c = new Chisel(1f);
            float sway = 2.4f * Mathf.Sin(i * Tunnel.TwoPi / 5f), side = i % 2 * 2 - 1;
            for (int k = 0; k < 13; k++)
            {
                float h = Hash(i, k + 140);
                if (h > 0.14f) c.Box(wood, sway + 0.4f * h, -18.2f + 0.24f * h, -9.4f + k * 1.5f, 3.4f, 0.22f, 0.8f, 7f * (h - 0.5f), 8f * (h - 0.5f));
            }
            for (int k = -1; k <= 1; k += 2) c.Box(wood, sway + k * 1.2f, -18.5f, 0f, 0.3f, 0.3f, 20f);
            for (int k = 0; k < 7; k++)
            {
                float h = Hash(i, k + 160), x = (k % 2 * 2 - 1) * (6f + 8f * Hash(i, k + 170)), z = -10f + 20f * Hash(i, k + 180), size = 0.5f + 1.3f * h;
                c.Of(k % 3 == 0 ? stone[1] : block[1]).Lump(new Vector3(x, -18.6f, z), new Vector3(size, size * 0.7f, size), Quaternion.Euler(0f, h * 360f, 0f), 0.25f, 7, 5);
            }
            if (i % 3 == 0)
                for (int k = 0; k < 3; k++)
                {
                    // Three rails bolted through one another.
                    var at = new Vector3(side * (9f + k * 1.6f), -17f, -6f + k * 4.6f);
                    foreach (Vector3 d in new[] { new Vector3(1f, 0.8f, 0.3f), new Vector3(-0.9f, 0.8f, 0.5f), new Vector3(0.1f, 0.7f, -1f) }) c.Of(iron).Beam(at - d * 1.7f, at + d * 1.7f, 0.34f);
                }
            else if (i % 3 == 1)
            {
                // A field gun on its side: wheels, trail, shield and a split barrel.
                Quaternion q = Quaternion.Euler(-12f, 140f + 40f * side, 34f * side);
                var o = new Vector3(side * 10f, -16.7f, 1f);
                Vector3 P(float x, float y, float z) => o + q * new Vector3(x, y, z);
                for (int k = -1; k <= 1; k += 2)
                {
                    var rim = new Vector3[13]; var thick = new float[13];
                    for (int n = 0; n < 13; n++)
                    {
                        float a = n * Tunnel.TwoPi / 12f;
                        rim[n] = P(k * 1.5f, Mathf.Sin(a) * 1.3f, Mathf.Cos(a) * 1.3f);
                        thick[n] = 0.16f;
                        if (n % 2 == 0) c.Of(wood).Beam(P(k * 1.5f, 0f, 0f), rim[n], 0.14f);
                    }
                    c.Of(iron).Tube(rim, thick, 5).Beam(P(k * 0.3f, 0f, 0f), P(k * 1.1f, -1f, -4f), 0.3f);
                }
                c.Of(iron).Beam(P(-1.5f, 0f, 0f), P(1.5f, 0f, 0f), 0.3f).Box(P(0f, 0.7f, 0.5f), new Vector3(3f, 2f, 0.14f), q * Quaternion.Euler(-16f, 0f, 0f));
                c.Of(iron).Tube(new[] { P(0f, 0.6f, -1f), P(0f, 0.7f, 1f), P(0f, 0.9f, 3.6f), P(0.2f, 1.1f, 4.2f) }, new[] { 0.34f, 0.3f, 0.22f, 0.32f }, 8);
            }
            else
                for (int k = 0; k < 9; k++)
                {
                    var at = new Vector3(side * (9f + 3f * Hash(i, k + 200)), -18.2f + 0.3f * (k % 3), -4f + k * 0.8f);
                    Vector3 d = Quaternion.Euler(0f, 360f * Hash(i, k + 210), 8f) * new Vector3(1.2f, 0f, 0f);
                    c.Of(brass).Tube(new[] { at - d, at + d }, new[] { 0.32f, 0.28f }, 7);
                }
            c.On(t);
            Aim(Stream(t, new Vector3(0f, 0f, Back + (i + 0.5f) * Bay)));
        }

        /// <summary>A footbridge that was: it still hangs from one wall, its broken end drooping short of the other.</summary>
        void Footbridge(float y, float side, float z)
        {
            Transform b = Node("Broken Bridge", Vector3.zero);
            var c = new Chisel(side);
            var line = new[] { new Vector2(20f, y + 1.6f), new Vector2(15.5f, y + 1.4f), new Vector2(11f, y + 1f), new Vector2(6.8f, y + 0.4f), new Vector2(3f, y - 0.4f) };
            for (int n = 0; n + 1 < line.Length; n++)
            {
                Vector2 p = line[n], q = line[n + 1];
                float rail = q.y + (n == 3 ? 1f : 2.4f);
                for (int k = -1; k <= 1; k += 2)
                {
                    c.Bar(iron, p.x, p.y, k * 1.6f, q.x, q.y, k * 1.6f, 0.42f);
                    if (n < 3 || k > 0) c.Bar(iron, p.x, p.y + 2.4f, k * 1.6f, q.x, rail, k * 1.6f, 0.2f).Bar(iron, p.x, p.y, k * 1.6f, q.x, rail, k * 1.6f, 0.2f).Bar(iron, p.x, p.y, k * 1.6f, p.x, p.y + 2.4f, k * 1.6f, 0.26f);
                }
                for (int k = 0; k < 4; k++)
                {
                    float u = (k + 0.5f) / 4f, h = Hash(n * 4 + k, 230);
                    if (n < 2 || h > 0.4f) c.Box(wood, Mathf.Lerp(p.x, q.x, u), Mathf.Lerp(p.y, q.y, u) + 0.3f, 0f, 0.8f, 0.2f, 3.8f, 0f, 14f * (h - 0.5f) * n);
                }
            }
            for (int k = -1; k <= 1; k += 2) c.Bar(wood, 20f, y - 5f, k * 1.6f, 14.8f, y + 1f, k * 1.6f, 0.6f);
            c.On(b);
            Aim(Stream(b, new Vector3(0f, 0f, z)));
        }

        // ---------------------------------------------------------------- the air

        /// <summary>Thin smoke lying in the bottom.</summary>
        void Smoke()
        {
            Material m = Look.Cloud(Color.white, false);
            for (int i = 0; i < 18; i++)
            {
                Transform t = Part(transform, "Smoke", Look.CloudCard(i), m, Vector3.zero, Vector3.zero, new Vector3(9f + 6f * Hash(i, 240), 2.2f + 1.3f * Hash(i, 241), 1f));
                Item it = Stream(t, new Vector3((Hash(i, 242) - 0.5f) * 22f, -17f + 1.4f * Hash(i, 243), Back + (i + 0.5f) * Span / 18f), default, 0.94f + 0.05f * Hash(i, 244));
                now.Smoke.Add(new KeyValuePair<Item, MeshRenderer>(it, t.GetComponent<MeshRenderer>()));
            }
        }

        // ---------------------------------------------------------------- the end of it

        /// <summary>Stepped bastions, one on another, each with its guns: whole for the Citadel; broken, with one huge gun, in no
        /// man's land. The tones are painted on, since the lights don't reach there: lit from the right, like the trench.</summary>
        Transform End(bool broken)
        {
            Transform end = Node(broken ? "Broken Bastion" : "Citadel", Vector3.zero);
            const int tones = 5;
            var paint = new Material[tones + 2];
            for (int i = 0; i < tones; i++)
            {
                float u = i / (tones - 1f);
                paint[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.25f), Color.Lerp(t.Fog, t.Rock, broken ? 0.75f : 0.95f), u) * (0.75f + 0.35f * u) * (broken ? 1f : 1.3f));
            }
            paint[tones] = Distant(t => t.Accent * 1.15f);
            paint[tones + 1] = Distant(t => Color.Lerp(t.Fog, t.Accent, 0.4f));
            var cut = new Sculpt[paint.Length];
            for (int i = 0; i < cut.Length; i++) cut[i] = new Sculpt();

            // The keep, a lower bastion in front of it on each hand, and a gatehouse.
            if (broken) Tower(0f, 0f, new[] { 21f, 18f, 14.5f, 11f, 7.5f }, new[] { -24f, -4f, 9f, 20f, 30f, 38.5f }, 0);
            else Tower(0f, 0f, new[] { 21f, 18f, 14.5f, 11f, 7.5f, 4.6f }, new[] { -24f, -4f, 9f, 20f, 30f, 38.5f, 47f }, 0);
            Tower(-19f, -7f, new[] { 11f, 9f, 6.6f }, new[] { -24f, -6f, 5f, 13f }, 3);
            Tower(19f, -7f, new[] { 11f, 9f, 6.6f, 4.4f }, new[] { -24f, -5f, 7.5f, 17f, 24f }, 5);
            Tower(0f, -13f, new[] { 9f, 7f }, new[] { -24f, -11f, -5f }, 1);
            cut[0].Box(new Vector3(0f, -19f, -17.2f), new Vector3(4.6f, 9f, 0.4f));
            for (int k = -1; k <= 1; k += 2) cut[tones].Box(new Vector3(k * 2.9f, -18f, -17.6f), new Vector3(0.3f, 7f, 0.3f));
            if (!broken) for (int k = 0; k < 3; k++) cut[1].Beam(new Vector3(-1.6f + k * 1.7f, 46f, 0f), new Vector3(-1.6f + k * 1.7f, 53f + 5f * (k % 2), 0f), 0.36f);
            for (int i = 0; i < cut.Length; i++) MeshKit.Child(end, "Masonry", cut[i].Done("masonry"), paint[i], Vector3.zero, Vector3.zero);
            if (!broken) return end;

            // The gun: built up in hoops, on a cradle in the broken crown, laid up and away to the left.
            Transform mount = Joint(end, new Vector3(4f, 27f, -12f));
            mount.localRotation = Quaternion.Euler(0f, 0f, 134f);
            now.Barrel = Joint(mount, Vector3.zero);
            var along = new[] { -8f, -7f, 1f, 1.6f, 9f, 9.6f, 18f, 18.6f, 28f, 28.2f, 31f };
            var thick = new[] { 2.7f, 3.1f, 3.1f, 2.5f, 2.5f, 1.9f, 1.8f, 1.35f, 1.2f, 1.75f, 1.75f };
            for (int band = 0; band < 3; band++)
            {
                // Strips of tone along it: turned over by the mount, so its lit upper side is the first.
                var s = new Sculpt();
                float lo = band == 0 ? -1f : band == 1 ? -0.35f : 0.4f, hi = band == 0 ? -0.35f : band == 1 ? 0.4f : 1f;
                for (int i = 0; i + 1 < along.Length; i++)
                    s.Face(new Vector3(along[i], thick[i] * lo, 0f), new Vector3(along[i + 1], thick[i + 1] * lo, 0f), new Vector3(along[i + 1], thick[i + 1] * hi, 0f), new Vector3(along[i], thick[i] * hi, 0f), Vector3.back);
                Part(now.Barrel, "Hoop", s.Done("great gun"), paint[band == 0 ? 4 : band == 1 ? 2 : 0], Vector3.zero, Vector3.zero, Vector3.one);
            }
            var cradle = new Sculpt();
            cradle.Box(new Vector3(4f, 21f, -13f), new Vector3(9f, 6f, 1f), Quaternion.Euler(0f, 0f, 8f)).Beam(new Vector3(-5f, 19f, -13f), new Vector3(0f, 29f, -13f), 1.4f).Beam(new Vector3(11f, 18f, -13f), new Vector3(6f, 25f, -13f), 1.6f).Box(new Vector3(2f, 17.5f, -13f), new Vector3(20f, 1.4f, 1f));
            Part(end, "Cradle", cradle.Done("cradle"), paint[1], Vector3.zero, Vector3.zero, Vector3.one);
            Material light = Look.Halo(Color.white, 1f);
            now.Muzzle = Part(now.Barrel, "Muzzle Flash", Look.HaloCard, light, new Vector3(34f, 0f, -1f), Vector3.zero, new Vector3(46f, 34f, 1f)).GetComponent<MeshRenderer>();
            now.Core = Part(now.Barrel, "Muzzle Core", Look.HaloCard, light, new Vector3(35f, 0f, -1.5f), Vector3.zero, new Vector3(17f, 8f, 1f)).GetComponent<MeshRenderer>();
            // Guns firing beyond the parapets.
            foreach (float x in new[] { -34f, 27f, -14f, 40f, 12f })
                now.Flashes.Add(Part(end, "Gunfire", Look.HaloCard, light, new Vector3(x, 21f + 0.1f * x, 12f), Vector3.zero, new Vector3(44f, 30f, 1f)).GetComponent<MeshRenderer>());
            return end;

            // wide: half the width of each tier; high: where each begins, and where the last ends. Every tier is a blunt prow,
            // its right side in the light and its left out of it, with a walk under a cornice and a row of guns.
            void Tower(float cx, float cz, float[] wide, float[] high, int seed)
            {
                for (int n = 0; n < wide.Length; n++)
                {
                    float w = wide[n], y0 = high[n], y1 = high[n + 1], nose = -w * 0.42f, back = cz + n * 0.6f, face = back + nose;
                    bool shot = broken && seed == 0 && n >= wide.Length - 3;
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float top = shot && k > 0 ? y0 + (y1 - y0) * (0.3f + 0.4f * Hash(n, 260)) : y1;
                        // Three courses to a face, the light falling off down it: a flat at the prow, and a shoulder beside it.
                        for (int m = 0; m < 3; m++)
                        {
                            float wa = w * Mathf.Lerp(1f, 0.93f, m / 3f), wb = w * Mathf.Lerp(1f, 0.93f, (m + 1) / 3f), ya = Mathf.Lerp(y0, top, m / 3f), yb = Mathf.Lerp(y0, top, (m + 1) / 3f);
                            int shade = (k > 0 ? 1 : 0) + (m == 2 ? 1 : 0) + (n > 2 ? 1 : 0);
                            cut[shade].Face(new Vector3(cx, ya, face), new Vector3(cx + k * wa * 0.42f, ya, face), new Vector3(cx + k * wb * 0.42f, yb - 0.14f, face), new Vector3(cx, yb - 0.14f, face), Vector3.back);
                            cut[k > 0 ? shade + 1 : Mathf.Max(0, shade - 1)].Face(new Vector3(cx + k * wa * 0.42f, ya, face), new Vector3(cx + k * wa, ya, back), new Vector3(cx + k * wb, yb - 0.14f, back), new Vector3(cx + k * wb * 0.42f, yb - 0.14f, face), Vector3.back);
                            // Something behind the joints, so no sky shows through them.
                            cut[0].Face(new Vector3(cx, ya, back + 0.3f), new Vector3(cx + k * wa * 0.97f, ya, back + 0.3f), new Vector3(cx + k * wb * 0.97f, yb, back + 0.3f), new Vector3(cx, yb, back + 0.3f), Vector3.back);
                        }
                        if (shot && k > 0)
                        {
                            // The torn edge: teeth of masonry and bent bars.
                            for (int m = 0; m < 5; m++) cut[1 + m % 2].Box(new Vector3(cx + w * (0.1f + 0.17f * m), top + 0.6f * Hash(m, n + 270), back + nose * 0.6f), new Vector3(w * 0.17f, 1f + 2.4f * Hash(m, n + 280), 1f), Quaternion.Euler(0f, 0f, 24f * (Hash(m, n + 290) - 0.5f)));
                            for (int m = 0; m < 3; m++) cut[0].Beam(new Vector3(cx + w * (0.2f + 0.25f * m), top, face), new Vector3(cx + w * (0.3f + 0.26f * m), top + 3f, face), 0.24f);
                            continue;
                        }
                        // The gallery: a dark slot, a cornice over it, guns standing out of it, buttresses under it.
                        cut[0].Box(new Vector3(cx + k * w * 0.21f, y1 - 1.9f, face - 0.1f), new Vector3(w * 0.42f, 1.3f, 0.3f));
                        cut[k > 0 ? 4 : 2].Box(new Vector3(cx + k * w * 0.23f, y1 - 0.5f, face - 0.7f), new Vector3(w * 0.46f, 0.8f, 1.6f)).Beam(new Vector3(cx + k * w * 0.42f, y1 - 0.5f, face - 0.3f), new Vector3(cx + k * w * 0.96f, y1 - 0.5f, back - 0.3f), 0.8f);
                        int guns = Mathf.Max(1, Mathf.RoundToInt(w / 5f));
                        for (int m = 0; m < guns; m++)
                        {
                            float u = (m + 0.6f) / guns * 0.85f, at = cx + k * w * u, from = u < 0.42f ? face : Mathf.Lerp(face, back, (u - 0.42f) / 0.58f);
                            cut[k > 0 ? 3 : 1].Beam(new Vector3(at, y1 - 2f, from - 0.4f), new Vector3(at + k * 0.7f, y1 - 1.5f, from - 3f), 0.5f);
                            if (!broken || Hash(m, n + seed + 300) > 0.7f) cut[tones + (m + n) % 2].Box(new Vector3(at + 0.9f, y1 - 1.9f, from - 0.8f), new Vector3(0.6f, 0.34f, 0.1f));
                        }
                        for (int m = 0; m < 2; m++) cut[k > 0 ? 3 : 1].Box(new Vector3(cx + k * w * (0.12f + 0.2f * m), (y0 + y1) * 0.5f - 1.6f, face - 0.3f), new Vector3(0.8f, y1 - y0 - 3.6f, 0.5f));
                    }
                }
            }
        }

        // ---------------------------------------------------------------- motion

        /// <summary>Held, then moved to the next place in a moment, and settled there: 0 to 1, a new one each beat.</summary>
        static float Poses(float clock, float seed, float beat, float move)
        {
            float t = clock / beat + seed, n = Mathf.Floor(t);
            return Mathf.Lerp(Hash((int)n, (int)(seed * 10f) + 7), Hash((int)n + 1, (int)(seed * 10f) + 7), Ease(0f, move, (t - n) * beat));
        }

        protected override void Live(float dt, float speed)
        {
            foreach (Gun g in now.Guns) g.T.localRotation = g.Rest * Quaternion.Euler(0f, (Poses(Clock, g.Seed, 3.4f, 1.1f) - 0.5f) * 56f, 0f);
            float top = mood == Mood.Names ? 12.5f : 6f;
            foreach (Lift l in now.Lifts)
            {
                // Up with a load, a stop, and down again; the weight goes the other way.
                float t = Mathf.Repeat(Clock * 0.16f + l.Seed, 1f), u = t < 0.5f ? Ease(0.06f, 0.44f, t) : 1f - Ease(0.56f, 0.94f, t);
                l.Car.localPosition = new Vector3(l.Car.localPosition.x, Mathf.Lerp(-14.5f, top, u), l.Car.localPosition.z);
                l.Weight.localPosition = new Vector3(l.Weight.localPosition.x, Mathf.Lerp(top, -15f, u), l.Weight.localPosition.z);
            }
            if (mood != Mood.Shelled)
                for (int i = 0; i < chase.Length; i++)
                {
                    // Lights running ahead of the ship: they come up at once and die away behind.
                    bool fast = mood == Mood.Names;
                    float p = Mathf.Repeat(Clock * (fast ? 1.9f : 0.7f) - i / (float)chase.Length, 1f);
                    Color c = accent * (fast ? 0.16f + 2.1f * Mathf.Exp(-p * 4f) : 0.12f + 0.5f * Mathf.Exp(-p * 3f));
                    c.a = 1f;
                    chase[i].SetColor("_BaseColor", c);
                }
            foreach (var kv in now.Smoke)
            {
                // Soft things can't be hidden by distance, so they come up from nothing, and thin out as you reach them.
                Theme own = kv.Key.Home?.Seen;
                Color c = own == null ? smoke : Color.Lerp(own.Fog, own.Rock, 0.45f);
                c.a = 0.3f * Ease(112f, 70f, kv.Key.Pos.z) * Ease(-12f, 12f, kv.Key.Pos.z);
                Look.Fade(kv.Value, c, Color.black, 0.999f);
            }
            if (now.Run == null) Horizon(now.End, FarOff); else Burn();
            if (now.Muzzle == null) return;
            float seen = now.Run == null ? 1f : Sight(now.Run[0]);
            if (seen <= 0f) return;

            // The great gun: a flash, the barrel thrown back at once and run out again slowly.
            float since = Mathf.Repeat(Clock + 5f, 9f), kick = since < 0.12f ? since / 0.12f : 1f - Ease(0.5f, 3.2f, since), flash = Mathf.Exp(-since * 5f) * seen;
            now.Barrel.localPosition = new Vector3(-4.5f * kick, 0f, 0f);
            Look.Fade(now.Muzzle, spark * flash * 0.45f, Color.black, 0.999f);
            Look.Fade(now.Core, spark * flash * flash * 2.4f, Color.black, 0.999f);
            float sky = flash * 0.5f;
            for (int i = 0; i < now.Flashes.Count; i++)
            {
                float beat = 1.7f + 0.6f * i, t = Clock / beat + i * 0.37f, n = Mathf.Floor(t), after = (t - n) * beat;
                // Often two close together.
                float v = Hash((int)n, i + 310) < 0.35f ? 0f : (Mathf.Exp(-after * 9f) + 0.7f * Mathf.Exp(-Mathf.Abs(after - 0.22f) * 14f)) * (0.4f + 0.5f * Hash((int)n, i + 320)) * seen;
                sky += v * 0.16f;
                Look.Fade(now.Flashes[i], spark * v * 0.5f, Color.black, 0.999f);
            }
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, spark * 0.6f, Mathf.Min(0.16f, sky * 0.22f));
        }
    }
}
