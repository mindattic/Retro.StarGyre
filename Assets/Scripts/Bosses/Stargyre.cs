using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 100, EVENT HORIZON: the machine the game is named for (RSG-T241). Three armoured rings hung in one another as a gimbal, gun decks
    /// along them, round a captive star in a yoke. Each ring turns on two anchors, and each anchor is a warship it called home, shackled
    /// and still burning to hold it up. A ring that stands on edge cuts the lane in two with the plane it lies in. Break its shackles and
    /// it slides off down the hole, the next one rights itself, comes closer and turns faster; last of all there is only the star.
    /// </summary>
    public sealed class Stargyre : KitBoss
    {
        static readonly Color Gold = new Color(1f, 0.56f, 0.12f), Violet = new Color(0.5f, 0.14f, 1f), Ice = new Color(0.2f, 0.5f, 1f), Fire = new Color(1f, 0.36f, 0.06f);
        const int Rings = 3;

        /// <summary>One ring and the frame its axle lies in: the frame's x is the axle, and an anchor stands at either end of it.</summary>
        sealed class Ring
        {
            public Transform Frame, Turn;
            public readonly Swing Tip = new Swing();        // how far it is tipped about its axle; 0 is face on, 90 on edge
            public readonly Anchor[] Anchors = new Anchor[2];
            public float In, Out, Deep, Rate, Heavy;        // Heavy: where its citadel stands, in radians
            public int Bays;
        }

        sealed class Anchor
        {
            public Part Part;
            public Transform Node, Seat;
            public Skeleton.Hinge Hull;
            public readonly Skeleton.Hinge[] Jaws = new Skeleton.Hinge[2];
        }

        sealed class Gun
        {
            public int Ring;
            public Skeleton.Turret Mount;
            public Transform Muzzle, Cradle, Seat;
            public Skeleton.Limb Boom;                      // only the two long ones have an arm
            public float Last = -9f;
        }

        /// <summary>Something very heavy on an axle: it runs at a rate, or is brought round to a half turn's worth of angle and held there.</summary>
        sealed class Swing
        {
            public float At, Speed;
            float was;
            bool held;
            static float Half(float d) => Mathf.Repeat(d + 90f, 180f) - 90f;
            public void Run(float rate, float dt) { held = false; Speed = Mathf.MoveTowards(Speed, rate, 45f * dt); At = Mathf.Repeat(At + Speed * dt, 360f); }
            public void Hold(float goal, float hz, float dt)
            {
                if (dt <= 0f) return;
                float w = hz * Tunnel.TwoPi, pace = held ? Half(goal - was) / dt : 0f;
                held = true; was = goal;
                Speed += (w * w * Half(goal - At) - 1.8f * w * (Speed - pace)) * dt;
                At = Mathf.Repeat(At + Speed * dt, 360f);
            }
        }

        sealed class Falling { public Transform T; public Vector3 Go, Axis; public float Age; }

        /// <summary>Only the outermost ring's shackles can be got at, once it has settled.</summary>
        sealed class Outermost : Lock
        {
            readonly Stargyre machine;
            public Outermost(Stargyre s) { machine = s; }
            public override bool Open(Part p) => machine.settled >= 1f && machine.lost < Rings && System.Array.Exists(machine.rings[machine.lost].Anchors, a => a.Part == p);
        }

        readonly Ring[] rings = new Ring[Rings];
        readonly List<Gun> guns = new List<Gun>();
        readonly List<Falling> falling = new List<Falling>();
        readonly Skeleton.Hinge[] claws = new Skeleton.Hinge[4];
        readonly Transform[] flares = new Transform[9];
        readonly Swing axle = new Swing();
        Skeleton.Float keel;
        Transform rig, yoke, star, glow, face;
        RingBlades blades;
        Material iron, plate, bronze, steel, dark;
        Quaternion from;
        int lost;
        float settled = 1f, size = 1f, still, starTurn, starRate = 16f, flash;
        float? mark;                // the angle all its guns are laid on; none, and they follow the ship
        bool faceOn, turnedBack, free;

        protected override float Uptime => 0.47f;
        protected override float Grade => 0.85f;
        protected override bool HullTurns => false;
        public override float Z => 20f;

        static float Side(int i) => i == 0 ? 1f : -1f;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Kitbash.Job Works(string name, float shade = 0.24f, float lights = 0f) => Kitbash.Of(name).Paint(Livery.Grey, new Color(shade * 1.05f, shade, shade * 1.16f), lights);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("gyre " + key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 4.6f;
            iron = Skins.Of(Surface.Plate, new Color(0.075f, 0.07f, 0.095f), 2.6f, 0.03f);
            plate = Skins.Of(Surface.Plate, new Color(0.2f, 0.18f, 0.25f), 2.8f, 0.04f);
            bronze = Skins.Of(Surface.Plate, new Color(0.36f, 0.235f, 0.12f), 2.2f, 0.05f);
            steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.29f, 0.33f), 1.2f, 0.03f);
            dark = Look.Lit(new Color(0.02f, 0.018f, 0.026f));

            rig = NewNode("Gimbal");
            rings[0] = new Ring { In = 6.1f, Out = 7.2f, Deep = 1f, Bays = 20, Rate = 15f, Heavy = 1.05f };
            rings[1] = new Ring { In = 4.35f, Out = 5.2f, Deep = 0.75f, Bays = 16, Rate = -24f, Heavy = 3.95f };
            rings[2] = new Ring { In = 2.75f, Out = 3.5f, Deep = 0.55f, Bays = 12, Rate = 38f, Heavy = 2.2f };
            for (int i = 0; i < Rings; i++)
            {
                Ring g = rings[i];
                g.Frame = Joint(i == 0 ? rig : rings[i - 1].Turn, "Axle " + i, Vector3.zero, P(0f, 0f, i == 0 ? 0f : 90f));
                g.Turn = Joint(g.Frame, "Ring " + i, Vector3.zero);
                g.Tip.At = 35f + i * 55f;
                BuildRing(i);
                for (int s = 0; s < 2; s++) BuildAnchor(i, s);
            }
            // Eight guns, five and four, never near an axle, where the ring outside would strike them; and two long ones on booms.
            foreach (float a in new[] { 42f, 60f, 78f, 112f, 222f, 242f, 292f, 334f }) BuildGun(0, a * Mathf.Deg2Rad, 1f);
            foreach (float a in new[] { 52f, 118f, 214f, 238f, 302f }) BuildGun(1, a * Mathf.Deg2Rad, 0.62f);
            foreach (float a in new[] { 62f, 128f, 236f, 300f }) BuildGun(2, a * Mathf.Deg2Rad, 0.52f);
            BuildBoom(136f * Mathf.Deg2Rad);
            BuildBoom(312f * Mathf.Deg2Rad);
            BuildYoke();
            keel = Bones.Hang(rig, 0.35f, 0.5f);
            keel.Breath = 0.2f; keel.Roll = 1.1f;

            var outermost = new Outermost(this);
            foreach (Ring g in rings) foreach (Anchor a in g.Anchors) Guard(outermost, a.Part);
        }

        static bool Within(float a, float middle, float half) => Mathf.Abs(Tunnel.Delta(a, middle)) < half;

        /// <summary>
        /// A box girder bent into a hoop, trenched on both faces, with frames across it and armour laid between them. On one side stands a citadel in
        /// steps; across from it the plating was never finished, and the pipes show.
        /// </summary>
        void BuildRing(int n)
        {
            Ring g = rings[n];
            Transform t = Joint(g.Turn, "Structure", Vector3.zero);
            float a = g.In, b = g.Out, d = g.Deep, h = b - a, m = (a + b) * 0.5f, w = Tunnel.TwoPi * m / g.Bays;
            Bit(t, "Hoop", Turned("hoop" + n, 60, -0.75f * d, a, -d, a + 0.14f * h, -d, m - 0.16f * h, -0.62f * d, m - 0.12f * h, -0.62f * d, m + 0.12f * h, -d, m + 0.16f * h, -d, b - 0.18f * h, -0.72f * d, b,
                -0.22f * d, b, -0.18f * d, b - 0.16f * h, 0.18f * d, b - 0.16f * h, 0.22f * d, b, 0.72f * d, b, d, b - 0.18f * h, d, a + 0.14f * h, 0.75f * d, a, 0.3f * d, a, 0.26f * d, a + 0.12f * h, -0.26f * d, a + 0.12f * h, -0.3f * d, a, -0.75f * d, a), iron);
            var lamps = new List<(Mesh, Matrix4x4)>();
            Mesh slot = MeshKit.Box(P(1f, 1f, 1f));
            for (int k = 0; k < g.Bays; k++)
            {
                float at = (k + 0.5f) * Tunnel.TwoPi / g.Bays, edge = k * Tunnel.TwoPi / g.Bays;
                bool axleBay = Mathf.Abs(Mathf.Sin(at)) < Mathf.Sin(1.1f * Mathf.PI / g.Bays), heavy = Within(at, g.Heavy, 0.5f), bare = Within(at, g.Heavy + Mathf.PI, 0.55f);
                Transform rib = Joint(t, "Frame", Forge.Polar(edge, m), P(0f, 0f, edge * Mathf.Rad2Deg - 90f)), bay = Joint(t, "Bay", Forge.Polar(at, m), P(0f, 0f, at * Mathf.Rad2Deg - 90f));
                Of("Hangars_Beam", k % 4 == 0 ? bronze : steel).Fill(0.15f * w, h + 0.26f, 2f * d + 0.3f).Put(rib);
                // Slots of light inside it, set across the hoop and only on the citadel's half: a lit line round it would be a smile once it tips.
                if (k % 4 != 1 && Within(at, g.Heavy, 1.5f)) lamps.Add((slot, Matrix4x4.TRS(Forge.Polar(at, a + 0.1f * h), Quaternion.Euler(0f, 0f, at * Mathf.Rad2Deg - 90f), P(w * 0.07f, 0.05f, 0.44f * d))));
                if (axleBay) continue;
                for (int f = -1; f <= 1; f += 2)
                {
                    if (bare)
                    {
                        for (int j = -1; j <= 1; j++) Works("VoidWhale_Parts_Pipe", 0.34f).Fill(0.13f * h, w * 1.02f, 0.13f * h).Put(bay, P(0f, j * 0.2f * h, f * 0.8f * d), P(0f, 0f, 90f));
                        if (k % 2 == 0) Works("Storage_Tank", 0.28f).Fill(0.34f * h, 0.34f * h, w * 0.7f).Put(bay, P(0f, -0.1f * h, f * (d + 0.02f)), P(0f, 90f, 0f));
                        continue;
                    }
                    Of(k % 2 == 0 ? "SpaceExcalibur_Armor_02" : "SpaceExcalibur_Armor_01", k % 5 == 2 ? bronze : plate).Fill(0.2f, h * 0.5f, w * 0.84f).Put(bay, P(0f, 0.26f * h, f * (d + 0.06f)), P(f * -7f, f * 90f, 0f));
                    if (k % 3 != 1) Of("SpaceSphinx_ShieldCell", plate).Fill(w * 0.72f, 0.16f, h * 0.34f).Put(bay, P(0f, -0.28f * h, f * (d + 0.03f)), P(f * 90f, 0f, 0f));
                    else Works("HyperFalcon_Vents", 0.2f).Fill(w * 0.66f, 0.18f, h * 0.3f).Put(bay, P(0f, -0.28f * h, f * (d + 0.02f)), P(f * 90f, 0f, 0f));
                }
                // The rim: a slab, a ribbed run or a gallery of windows by turns.
                float top = 0.5f * h;
                if (heavy)
                {
                    float tall = (n == 0 ? 0.52f : 0.34f) * (1f - 0.5f * Mathf.Abs(Tunnel.Delta(at, g.Heavy)) / 0.5f);
                    Bit(bay, "Terrace", Foundry.Hull($"gyre terrace {n} {k}", Rib(-1.05f * d, w * 0.8f, tall * 0.6f, 0.06f), Rib(-0.8f * d, w * 0.98f, tall, 0.1f), Rib(0.8f * d, w * 0.98f, tall, 0.1f), Rib(1.05f * d, w * 0.8f, tall * 0.6f, 0.06f)), plate, P(0f, top + tall * 0.5f, 0f));
                    Works("GalacticLeopard_Parts_ControlRoom", 0.3f, 0.7f).Fill(w * 0.7f, tall * 0.8f, d * 0.9f).Pivot(0f, -1f, 0f).Put(bay, P(0f, top + tall * 0.7f, -0.15f * d), P(0f, 180f, 0f));
                }
                else if (bare) Works("Bridge_Truss", 0.3f).Fill(0.3f * d, w, 0.3f * d).Put(bay, P(0f, top + 0.08f, 0f), P(0f, 0f, 90f));
                else if (k % 3 == 0) Works("HyperFalcon_Tracks", 0.22f).Fill(d * 1.1f, 0.2f, w * 0.9f).Put(bay, P(0f, top + 0.06f, 0f), P(0f, 90f, 0f));
                else Of("CraizanStar_Armor1", k % 3 == 1 ? plate : bronze).Fill(w * 0.9f, 0.18f, d * 1.7f).Put(bay, P(0f, top + 0.05f, 0f));
                if (k % 2 == 0) Works("VoidWhale_Main_Ridge", 0.2f).Fill(w * 0.5f, 0.1f, d * 1.1f).Put(bay, P(0f, -top - 0.02f, 0.5f * d), P(0f, 0f, 180f));
            }
            // The bearing housings its axle runs through.
            for (int s = 0; s < 2; s++)
                Bit(t, "Bearing", Turned("bearing" + n, 18, -0.62f * h, 0f, -0.62f * h, 0.66f * d, -0.45f * h, 0.86f * d, -0.1f * h, 0.86f * d, 0f, 1.02f * d, 0.3f * h, 1.02f * d, 0.4f * h, 0.8f * d, 0.6f * h, 0.7f * d, 0.6f * h, 0f), bronze, P(Side(s) * m, 0f, 0f), P(0f, Side(s) * 90f, 0f));
            Kitbash.Join(t);
            Bit(g.Turn, "Slots", Foundry.Merge("gyre slots" + n, lamps.ToArray()), Look.Glow(Gold, 1.1f));
        }

        /// <summary>
        /// One anchor, built with its y outward along the axle and its z toward you: a captured warship on a cradle at the end of the axle, two hooked
        /// jaws over its back, and round its bow the shackle, whose lamps are what is shot at.
        /// </summary>
        void BuildAnchor(int n, int s)
        {
            Ring g = rings[n];
            float r = n == 0 ? 9.05f : n == 1 ? 5.72f : 3.96f, w = n == 0 ? 4f : n == 1 ? 1.7f : 2.5f, h = n == 0 ? 2.5f : n == 1 ? 0.8f : 0.55f, length = n == 0 ? 10f : n == 1 ? 5.8f : 4.4f;
            float front = n == 0 ? 2.1f : n == 1 ? 1.75f : 1.35f, foot = g.Out - r;      // foot: where the ring's bearing is, below it
            var a = g.Anchors[s] = new Anchor();
            Transform t = a.Node = Joint(g.Frame, "Anchor", P(Side(s) * r, 0f, 0f));
            t.localRotation = Quaternion.LookRotation(Vector3.back, P(Side(s), 0f, 0f));
            string key = n.ToString();

            Transform hull = Joint(t, "Warship", Vector3.zero);
            Transform ship = Fleet.Make(hull, n == 0 ? "GalacticLeopard" : n == 1 ? "VoidWhale" : "CraizanStar", n == 0 ? 13 : n == 1 ? 5 : 11, Livery.Grey, length, 1.7f);
            if (!Kitbash.Real || ship == null) { if (ship != null) Destroy(ship.gameObject); SpareShip(hull, key, w, h, length); }
            hull.localPosition = P(0f, 0f, n == 0 ? 0.6f : 0f);
            a.Hull = Bones.Bend(hull, Vector3.forward, -14f, 14f, 0.5f, 0.35f);

            Transform c = Joint(t, "Cradle", Vector3.zero);
            Bit(c, "Axle", Turned("axle" + key, 14, foot - 0.3f * g.Deep, 0f, foot - 0.3f * g.Deep, 0.5f * g.Deep, -0.52f * h, 0.42f * g.Deep, -0.5f * h, 0f), steel, Vector3.zero, P(-90f, 0f, 0f));
            Bit(c, "Bed", Foundry.Hull("gyre bed" + key, Rib(-0.32f * length, w * 0.3f, h * 0.2f, 0.04f), Rib(-0.2f * length, w * 0.62f, h * 0.32f, 0.08f), Rib(0.16f * length, w * 0.62f, h * 0.32f, 0.08f), Rib(0.24f * length, w * 0.4f, h * 0.2f, 0.04f)), iron, P(0f, -0.5f * h, 0f));
            for (int k = -1; k <= 1; k += 2) Works("SpaceSphinx_PipeSec", 0.3f).Fill(w * 0.12f, h * 0.24f, length * 0.3f).Put(c, P(k * w * 0.36f, -0.5f * h, -0.05f * length));
            // The shackle: a band round the bow, bolted to the bed.
            float bw = w * 0.56f + 0.12f, bh = h * 0.56f + 0.1f;
            Transform band = Joint(c, "Shackle", P(0f, 0f, front));
            Bit(band, "Band", Turned("shackle" + key, 12, -0.3f, 1f, -0.36f, 1.12f, -0.2f, 1.24f, 0.16f, 1.24f, 0.24f, 1.14f, 0.24f, 1.02f, 0.14f, 1f, -0.3f, 1f), bronze).localScale = P(bw, bh, 1f + 0.4f * h);
            for (int k = -1; k <= 1; k += 2)
            {
                Works("Bridge_TurretLock", 0.3f).Fill(0.3f * bw, 0.62f * bh, 0.7f).Put(band, P(k * bw * 1.16f, 0f, 0f));
                Of("StriderOx_Arm", steel).Fill(0.12f * w, 0.24f * h, front * 1.1f).Put(c, P(k * w * 0.42f, -0.56f * h, front * 0.45f));
            }
            Kitbash.Join(c);

            for (int k = 0; k < 2; k++)
            {
                float side = Side(k);
                Transform j = Joint(t, "Jaw", P(side * w * 0.34f, -0.56f * h, -0.1f * length));
                Mesh hook = Foundry.Rod($"gyre jaw {key} {k}", 6, 0.16f * Mathf.Sqrt(h), 0.05f * Mathf.Sqrt(h), Vector3.zero, P(side * w * 0.24f, 0.1f * h, 0f), P(side * w * 0.26f, 0.75f * h, 0f), P(side * w * 0.08f, 1.2f * h, 0f), P(side * w * -0.06f, 1.12f * h, 0f));
                for (int z = 0; z < 2; z++) Bit(j, "Hook", hook, z == 0 ? steel : bronze, P(0f, 0f, z * 0.13f * length));
                Bit(j, "Pin", Turned("jaw pin" + key, 9, -0.04f * length, 0f, -0.04f * length, 0.2f * h, 0.17f * length, 0.2f * h, 0.17f * length, 0f), iron);
                Kitbash.Join(j);
                a.Jaws[k] = Bones.Bend(j, P(0f, 0f, -side), -4f, 80f, 2.4f, 0.35f);
            }

            a.Seat = Joint(t, "Lock", P(0f, 0f, front));
            a.Part = WeakPoint($"Anchor {n * 2 + s + 1}", s * Mathf.PI, 0.35f, n == 0 ? 25 : 27, Gold, r / R, 0f, n == 0 ? 1.7f : 1.2f);
            Ride(a.Part, a.Seat);
            // Three bars down either side and none above or below: a whole ring of them would be an eye, and there are two of them.
            for (int k = 0; k < 6; k++)
            {
                float at = (k % 3 - 1) * 0.5f + (k < 3 ? 0f : Mathf.PI);
                Transform lamp = Lamp(a.Part.T, Foundry.Hull("gyre shackle lamp" + key, Rib(0f, 0.46f * bh, 0.24f * Mathf.Sqrt(h) + 0.07f, 0.03f), Rib(0.14f, 0.38f * bh, 0.16f * Mathf.Sqrt(h) + 0.05f, 0.03f)), P(Mathf.Cos(at) * bw * 1.12f, Mathf.Sin(at) * bh * 1.12f, 0.25f + 0.12f * h));
                lamp.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(Mathf.Cos(at) * bh, -Mathf.Sin(at) * bw) * Mathf.Rad2Deg);
            }
        }

        /// <summary>A warship on the same lines for a machine without the fleet.</summary>
        void SpareShip(Transform on, string key, float w, float h, float length)
        {
            Bit(on, "Hull", Foundry.Hull("gyre spare" + key, Rib(-0.46f * length, w * 0.5f, h * 0.6f, 0.1f * h), Rib(-0.2f * length, w * 0.7f, h * 0.8f, 0.2f * h), Rib(0.2f * length, w * 0.5f, h * 0.7f, 0.2f * h), Rib(0.5f * length, w * 0.16f, h * 0.24f, 0.06f * h)), plate);
            Of("Bridge_Cockpit", iron).Fill(w * 0.3f, h * 0.4f, length * 0.14f).Put(on, P(0f, h * 0.45f, -0.16f * length));
            for (int k = -1; k <= 1; k += 2)
            {
                Of("SpaceExcalibur_Armor_01", iron).Fill(w * 0.1f, h * 0.7f, length * 0.5f).Mirror(k < 0).Put(on, P(k * w * 0.36f, 0f, -0.08f * length));
                Works("Cylinderical_Thruster").Fill(w * 0.3f, h * 0.7f, length * 0.16f).Put(on, P(k * w * 0.2f, 0f, -0.48f * length));
            }
            Kitbash.Join(on);
        }

        Transform Rim(int n, float a) => Seated(rings[n].Turn, Forge.Polar(a, rings[n].Out + 0.1f), a);
        static Transform Seated(Transform on, Vector3 at, float a) { Transform t = Joint(on, "Emplacement", at); t.localRotation = Quaternion.LookRotation(Vector3.back, Forge.Polar(a, 1f)); return t; }

        /// <summary>A twin turret on the rim.</summary>
        void BuildGun(int n, float a, float k)
        {
            Transform seat = Rim(n, a);
            if (Within(a, rings[n].Heavy, 0.5f)) seat.localPosition = Forge.Polar(a, rings[n].Out + (n == 0 ? 0.42f : 0.2f), -rings[n].Deep * 0.62f);
            Transform mount = Joint(seat, "Turret", Vector3.zero), barrel = Joint(mount, "Guns", P(0f, 0.42f * k, 0.2f * k));
            Works("Bridge_TurretHexagonal", 0.3f).Fill(1.3f * k, 0.3f * k, 1.3f * k).Put(seat, P(0f, 0.05f * k, 0f));
            Of("GalacticLeopard_Parts_Turret", plate).Fill(1f * k, 0.6f * k, 1.3f * k).Put(mount, P(0f, 0.36f * k, -0.1f * k));
            Kitbash.Join(mount, barrel);
            for (int s = -1; s <= 1; s += 2) Bit(barrel, "Barrel", Turned("gun" + k, 9, 0f, 0f, 0f, 0.15f * k, 0.7f * k, 0.13f * k, 0.74f * k, 0.09f * k, 1.7f * k, 0.08f * k, 1.72f * k, 0.13f * k, 2f * k, 0.13f * k, 2f * k, 0.06f * k, 1.7f * k, 0.05f * k), steel, P(s * 0.24f * k, 0f, 0f));
            Kitbash.Join(barrel);
            guns.Add(new Gun { Ring = n, Seat = seat, Mount = Bones.Gun(mount, barrel, 88f, n == 0 ? 80f : 22f, n == 0 ? 18f : 40f, 200f), Muzzle = Joint(barrel, "Muzzle", P(0f, 0f, 2.1f * k)) });
        }

        /// <summary>One of the outer ring's two long guns: a shoulder, two bones and a ram, and a cannon that stays level as they turn.</summary>
        void BuildBoom(float a)
        {
            Transform seat = Rim(0, a);
            Works("SpaceSphinx_Crank", 0.3f).Fill(1.3f, 1f, 1.6f).Put(seat, P(0f, 0.2f, 0f));
            Transform upper = Joint(seat, "Boom", P(0f, 0.6f, 0f)), lower = Joint(upper, "Forearm", P(0f, 0f, 1.35f)), hand = Joint(lower, "Fist", P(0f, 0f, 1.3f));
            Of("Cylinderical_Joint", steel).Fill(0.8f, 0.9f, 0.8f).Put(upper);
            Of("ProtonLegacy_Arm", plate).Fill(0.6f, 0.75f, 1.5f).Put(upper, P(0f, 0f, 0.66f));
            Of("Cylinderical_Joint", bronze).Fill(0.62f, 0.7f, 0.62f).Put(lower);
            Of("StriderOx_Arm", plate).Fill(0.46f, 0.6f, 1.4f).Put(lower, P(0f, 0f, 0.62f));
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            var g = new Gun { Ring = 0, Seat = seat, Boom = Bones.Arm(upper, lower, hand, 0.9f, 0.6f), Cradle = Joint(hand, "Gimbal", Vector3.zero) };
            g.Boom.Elbow = Vector3.up;
            Transform mount = Joint(g.Cradle, "Mount", Vector3.zero), barrel = Joint(mount, "Cannon", P(0f, 0.1f, 0.1f));
            Works("CraizanStar_TurretBase", 0.3f).Fill(0.95f, 0.8f, 0.95f).Put(mount, P(0f, -0.12f, 0f));
            Kitbash.Join(mount, barrel);
            Of("SpaceSphinx_Cannon", plate).Fill(0.85f, 0.75f, 1.6f).Put(barrel);
            Bit(barrel, "Tube", Turned("lance", 12, 0.6f, 0f, 0.6f, 0.26f, 1.6f, 0.24f, 1.7f, 0.18f, 3f, 0.15f, 3.1f, 0.25f, 3.6f, 0.25f, 3.7f, 0.2f, 3.7f, 0.12f, 3.3f, 0.1f, 3.3f, 0f), steel);
            for (int k = 0; k < 4; k++) Bit(barrel, "Coil", Turned("lance coil", 12, -0.05f, 0.18f, -0.03f, 0.3f, 0.03f, 0.3f, 0.05f, 0.18f), bronze, P(0f, 0f, 1.85f + k * 0.26f));
            Kitbash.Join(barrel);
            g.Muzzle = Joint(barrel, "Muzzle", P(0f, 0f, 3.8f));
            g.Mount = Bones.Gun(mount, barrel, 85f, 75f, 40f, 160f);
            Transform ram = Joint(upper, "Ram", P(0f, 0.42f, 0.2f)), rod = Joint(lower, "Rod", P(0f, 0.36f, 0.55f));
            Bit(ram, "Barrel", Turned("ram", 9, -0.08f, 0f, -0.08f, 0.09f, 0.7f, 0.09f, 0.72f, 0.12f, 0.8f, 0.12f, 0.8f, 0f), iron);
            Bit(rod, "Rod", Turned("rod", 8, -0.08f, 0f, -0.08f, 0.1f, 0.08f, 0.1f, 0.08f, 0.05f, 1f, 0.05f, 1f, 0f), steel);
            Bones.Push(ram, rod);
            guns.Add(g);
        }

        /// <summary>The star, and the collar on the innermost axle that holds it: four hinged claws over its face, and between them the field coils.</summary>
        void BuildYoke()
        {
            yoke = Joint(rings[2].Frame, "Yoke", Vector3.zero);
            Transform c = Joint(yoke, "Collar", Vector3.zero);
            Bit(c, "Collar", Turned("collar", 32, -0.3f, 1.86f, -0.36f, 2f, -0.2f, 2.06f, -0.2f, 2.2f, -0.3f, 2.26f, -0.2f, 2.42f, 0.4f, 2.42f, 0.55f, 2.2f, 0.45f, 1.86f, -0.3f, 1.86f), iron);
            for (int s = 0; s < 2; s++)
            {
                Bit(c, "Axle", Turned("yoke axle", 12, 2.3f, 0f, 2.3f, 0.34f, 2.5f, 0.26f, 3.5f, 0.24f, 3.62f, 0.32f, 3.7f, 0f), steel, Vector3.zero, P(0f, Side(s) * 90f, 0f));
                Of("Cylinderical_Joint", bronze).Fill(0.7f, 0.8f, 0.8f).Put(c, P(Side(s) * 2.36f, 0f, 0.05f), P(0f, 0f, 90f));
            }
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 0.5f) * Mathf.PI / 4f;
                Transform b = Joint(c, "Bay", Forge.Polar(a, 2.42f, 0.1f), P(0f, 0f, a * Mathf.Rad2Deg - 90f));
                Of("SpaceExcalibur_Armor_02", k % 2 == 0 ? plate : bronze).Fill(0.12f, 0.5f, 1.3f).Put(b, P(0f, 0f, 0f), P(0f, 90f, 90f));
            }
            Kitbash.Join(c);
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI / 2f;
                Transform j = Joint(yoke, "Claw", Forge.Polar(a, 2.2f, -0.2f), P(0f, 0f, a * Mathf.Rad2Deg - 90f));
                Bit(j, "Claw", Foundry.Rod("gyre claw", 6, 0.2f, 0.07f, P(0f, 0f, 0.1f), P(0f, 0.22f, -0.5f), P(0f, 0.02f, -1.15f), P(0f, -0.55f, -1.55f), P(0f, -1.15f, -1.6f)), steel);
                Of("ProtonLegacy_Arm", plate).Fill(0.42f, 0.4f, 0.95f).Put(j, P(0f, 0.2f, -0.45f), P(-12f, 180f, 0f));
                Works("Cylinderical_Joint", 0.3f).Fill(0.5f, 0.42f, 0.42f).Put(j);
                Bit(j, "Tip", Turned("claw tip", 8, -0.12f, 0f, -0.12f, 0.16f, 0.1f, 0.2f, 0.18f, 0.12f, 0.18f, 0f), bronze, P(0f, -1.12f, -1.58f), P(60f, 0f, 0f));
                Kitbash.Join(j);
                claws[k] = Bones.Bend(j, Vector3.right, -6f, 120f, 1.6f, 0.4f);
            }

            star = Joint(yoke, "Star", Vector3.zero);
            Bit(star, "Photosphere", MeshKit.Ico(1.34f, 3), Skins.Of(Surface.Molten, new Color(1f, 0.42f, 0.1f), 1.5f, 1.15f, new Color(1f, 0.72f, 0.3f) * 1.7f));
            for (int k = 0; k < flares.Length; k++)
            {
                // Loops of fire standing on its surface, each its own size.
                float wide = 0.2f + 0.05f * (k % 3), high = 0.34f + 0.12f * (k * 5 % 4);
                flares[k] = Joint(star, "Prominence", Vector3.zero);
                flares[k].localRotation = Quaternion.Euler(k * 83f, k * 137f, k * 51f);
                Bit(flares[k], "Loop", Foundry.Rod("gyre loop" + k, 5, 0.075f, 0.03f, P(-wide, 1.24f, 0f), P(-wide * 1.25f, 1.34f + high * 0.5f, 0.03f), P(-wide * 0.3f, 1.34f + high, 0f), P(wide * 0.8f, 1.34f + high * 0.7f, -0.04f), P(wide, 1.24f, 0f)), Look.Glow(k % 2 == 0 ? Fire : Gold, 1.7f));
            }
            // Its light: a wide one behind it and a hot middle in front, so that it darkens toward its edge.
            glow = Bit(transform, "Corona", Look.HaloCard, Look.Halo(new Color(1f, 0.42f, 0.13f), 0.75f));
            face = Bit(transform, "Glare", Look.HaloCard, Look.Halo(new Color(1f, 0.75f, 0.4f), 0.55f));

            Heart("Star", 72, Gold, 0.2f, 0f);
            Ride(Core, yoke);
            for (int k = 0; k < 4; k++)
                Lamp(Core.T, MeshKit.Keep("gyre coil" + k, () => MeshKit.Arc(2.06f, 2.2f, k * Mathf.PI / 2f - 0.5f, 1f, 8, 0.12f)), P(0f, 0f, -0.3f));
        }

        // ---------------------------------------------------------------- how it moves

        float Pace => (lost == 0 ? 1f : lost == 1 ? 1.35f : 1.75f) * (Halved ? 1.12f : 1f) * (turnedBack ? -1f : 1f);

        protected override void Pose(float dt)
        {
            bool dying = State != St.Fight && State != St.Intro;
            settled = Mathf.MoveTowards(settled, 1f, dt / 1.5f);
            size = Mathf.Lerp(size, lost == 0 ? 1f : lost == 1 ? 1.17f : lost == 2 ? 1.5f : 1.9f, 1f - Mathf.Exp(-dt * 1.8f));
            if (State == St.Fight) CurrentZ = Mathf.MoveTowards(CurrentZ, Z - 1.4f * lost, dt * 1.5f);
            rig.localScale = Vector3.one * size;
            foreach (Ring g in rings) foreach (Anchor a in g.Anchors) a.Part.T.localScale = Vector3.one * size;
            Core.T.localScale = Vector3.one * size;

            PoseGimbal(dt);
            PoseAnchors();
            PoseGuns(dying);
            PoseStar(dt);
            PoseFalling(dt);
            keel.Lean = blades != null && !blades.Dead ? Vector3.zero : P(Mathf.Sin(FightTime * 0.4f) * 3f, Mathf.Sin(FightTime * 0.29f) * 4f, 0f);
        }

        /// <summary>
        /// The frame that is outermost now turns slowly about the lane and its ring about the axle; each ring inside is carried by the one outside it.
        /// With the outer ring on edge the next one's axle lies along the lane, so that one is on edge too, whichever way it is turned.
        /// </summary>
        void PoseGimbal(float dt)
        {
            bool cutting = blades != null && !blades.Dead;
            float run = Mathf.Max(0f, 1f - still);
            if (cutting) axle.Hold(blades.Cut(0) * Mathf.Rad2Deg, Mathf.Lerp(0.6f, 1.6f, blades.Set), dt);
            else axle.Run(8f * Pace * run, dt);
            for (int i = lost; i < Rings; i++)
            {
                Swing tip = rings[i].Tip;
                if (cutting && i == lost) tip.Hold(90f, 0.75f, dt);
                else if (cutting && i == lost + 1 && blades.Count > 1) tip.Hold((Mathf.Sin(rings[lost].Tip.At * Mathf.Deg2Rad) < 0f ? -1f : 1f) * Tunnel.Delta(blades.Cut(0), blades.Cut(1)) * Mathf.Rad2Deg, Mathf.Lerp(0.6f, 1.6f, blades.Set), dt);
                else if (faceOn && i == lost) tip.Hold(12f, 0.6f, dt);
                else tip.Run(rings[i].Rate * Pace * run, dt);
                rings[i].Turn.localRotation = Quaternion.Euler(tip.At, 0f, 0f);
            }
            Transform outer = lost < Rings ? rings[lost].Frame : yoke;
            var level = Quaternion.Euler(0f, 0f, axle.At);
            outer.localRotation = settled >= 1f ? level : Quaternion.Slerp(from, level, Tunnel.EaseInOut(settled));
        }

        void PoseAnchors()
        {
            for (int i = lost; i < Rings; i++)
                for (int s = 0; s < 2; s++)
                {
                    Anchor a = rings[i].Anchors[s];
                    // They strain at the shackles, a pair never quite together.
                    if (a.Part.Alive) a.Hull.Aim = Mathf.Sin(FightTime * 0.9f + i * 2f + s * 1.3f) * (i == 0 ? 1.6f : 0.8f);
                    foreach (Skeleton.Hinge j in a.Jaws) j.Aim = a.Part.Alive ? Mathf.Sin(FightTime * 1.3f + s) * 1.5f : 72f;
                }
        }

        void PoseGuns(bool dying)
        {
            Vector3 at = mark.HasValue ? Tunnel.Ring(mark.Value) : PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 20f;
            foreach (Gun g in guns)
            {
                if (g.Boom != null)
                {
                    g.Boom.Reach = Vector3.Lerp(P(0f, 1.3f, 0.7f), P(0f, 1.2f, 2.2f), mark.HasValue ? 1f : 0.25f) + P(0f, Mathf.Sin(FightTime * 0.8f + g.Seat.GetSiblingIndex()) * 0.1f, 0f);
                    g.Cradle.rotation = g.Seat.rotation;
                }
                if (dying || g.Ring < lost || !rings[lost].Anchors[0].Part.Alive && !rings[lost].Anchors[1].Part.Alive) { g.Mount.Limp = true; if (g.Boom != null) g.Boom.Limp = true; }
                else g.Mount.Track(at);
            }
        }

        void PoseStar(float dt)
        {
            starTurn += starRate * dt * (1f - 0.9f * still);
            star.rotation = transform.rotation * Quaternion.Euler(18f, 0f, 12f) * Quaternion.Euler(0f, starTurn, 0f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 1.4f);
            float awake = CoreOpen ? 1f : 0.35f, beat = 1f + 0.025f * Mathf.Sin(FightTime * (CoreOpen ? 5.3f : 2.1f)) + 0.12f * flash;
            star.localScale = Vector3.one * (beat * (1f - 0.08f * still));
            for (int k = 0; k < flares.Length; k++)
                flares[k].localScale = Vector3.one * (0.8f + 0.2f * Mathf.PerlinNoise(FightTime * 0.7f, k * 7.3f) + awake * 0.45f * Mathf.PerlinNoise(k * 3.1f, FightTime * 1.3f) + 0.3f * flash);
            float wide = size * beat;
            glow.position = CentrePos + Vector3.forward * 1.6f * size;
            glow.localScale = Vector3.one * (wide * (7.2f + 1.5f * awake + 3f * flash + 0.3f * Mathf.Sin(FightTime * 1.7f)) * (1f - 0.35f * still));
            face.position = CentrePos + Vector3.back * 1.5f * size;
            face.localScale = Vector3.one * (wide * 2.5f * (1f - 0.35f * still));
            for (int k = 0; k < claws.Length; k++) claws[k].Aim = free ? 112f : CoreOpen ? 14f + 9f * Mathf.Sin(FightTime * 2.6f + k * 1.6f) + 22f * flash : 0f;
        }

        /// <summary>A loose ring slides off along its own axis, clear of what is inside it, and then the hole has it.</summary>
        void PoseFalling(float dt)
        {
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                Falling f = falling[i];
                f.Age += dt;
                f.Go = Vector3.MoveTowards(f.Go, Vector3.forward * 60f, dt * (f.Age < 1f ? 2f : 26f));
                f.T.position += f.Go * dt;
                if (f.Age > 0.9f) f.T.rotation = Quaternion.AngleAxis(26f * Mathf.Min(1f, f.Age - 0.9f) * dt, f.Axis) * f.T.rotation;
                if (f.Age < 2.6f && Random.value < dt * 9f) Vfx.I.Fireball(f.T.TransformPoint(Quaternion.Euler(0f, 0f, Random.value * 360f) * Vector3.right * 6f), Random.Range(0.7f, 1.6f), Fire);
                if (f.T.position.z < 170f) continue;
                f.T.gameObject.SetActive(false);
                falling.RemoveAt(i);
            }
        }

        protected override void OnHurt(float share) => flash = Mathf.Max(flash, CoreOpen ? 0.25f : 0f);

        protected override void OnPartDestroyed(Part p)
        {
            for (int i = 0; i < Rings; i++)
                foreach (Anchor a in rings[i].Anchors)
                {
                    if (a.Part != p) continue;
                    // The engines die, the paint chars, and the hulk hangs in what is left of its cradle.
                    foreach (MeshRenderer r in a.Hull.T.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = iron;
                    a.Hull.Limp = true; a.Hull.Droop = i == 0 ? 13f : 5f;
                    a.Hull.Kick(70f);
                    foreach (Skeleton.Hinge j in a.Jaws) j.Kick(260f);
                    rings[i].Tip.Speed += 30f;
                    keel.Kick(P(0f, 0f, 2f), P(12f, 0f, a.Seat.position.x > 0f ? -16f : 16f));
                    Vfx.I.Fireball(a.Node.position, 2.2f * size, Fire);
                }
            Bones.Jolt(1f);
            while (lost < Rings && !rings[lost].Anchors[0].Part.Alive && !rings[lost].Anchors[1].Part.Alive) LetGo();
        }

        /// <summary>Both its anchors are gone: the ring falls away, and what hung in it rights itself.</summary>
        void LetGo()
        {
            Ring g = rings[lost];
            Transform next = lost + 1 < Rings ? rings[lost + 1].Frame : yoke;
            next.SetParent(rig, true);
            next.localPosition = Vector3.zero;
            from = next.localRotation;
            Vector3 along = rig.InverseTransformDirection(next.right);
            axle.At = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            axle.Speed = 0f;
            settled = 0f;
            Vector3 way = g.Turn.forward;
            if (way.z < 0f) way = -way;
            g.Frame.SetParent(transform, true);
            falling.Add(new Falling { T = g.Frame, Go = way * 5f, Axis = Random.onUnitSphere });
            lost++;
            faceOn = false;
            mark = null;
            if (blades != null) blades.Quench();
            for (int k = 0; k < 10; k++) Vfx.I.Fireball(g.Turn.TransformPoint(Forge.Polar(k * Tunnel.TwoPi / 10f, (g.In + g.Out) * 0.5f)), Random.Range(1f, 2f), Fire);
            Effects.I.Debris(CentrePos, new Color(0.24f, 0.2f, 0.28f), 14, 1.6f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(0.8f);
            flash = 1f;
            if (lost < Rings) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.6f);
            Juice.I.Flash(Gold, 0.35f);
        }

        // ---------------------------------------------------------------- what it does

        static float Either(float v) => Random.value < 0.5f ? v : -v;
        float Me => PlayerReady ? G.Player.Angle : 0f;

        /// <summary>The gun best laid on the mark that has not just fired.</summary>
        Gun Ready(bool longOnes = false)
        {
            Gun best = null;
            float most = float.MinValue;
            foreach (Gun g in guns)
            {
                if (g.Mount.Limp || (longOnes && g.Boom == null)) continue;
                float score = g.Mount.OnMark * 2f + Mathf.Min(0.9f, FightTime - g.Last);
                if (score > most) { most = score; best = g; }
            }
            return best ?? (longOnes ? Ready() : null);
        }

        Vector3 Fires(Gun g, float kick)
        {
            g.Last = FightTime;
            g.Mount.Fire(kick);
            Effects.I.Muzzle(g.Muzzle.position, Violet, 0.8f);
            return g.Muzzle.position;
        }

        /// <summary>The outer ring turns face on, every gun on it swings round together, and the volley walks after you round the lane.</summary>
        IEnumerator Broadside(int shots, float step, float every)
        {
            Warn();
            faceOn = true;
            float way = Either(1f), a = Me + way * 1.9f;
            mark = a;
            yield return Wait(1f);
            for (int i = 0; i < shots; i++, a += step * way)
            {
                mark = a;
                Gun g = Ready();
                if (g == null) break;
                G.Shots.FireEnemy(Fires(g, 0.2f), a, 15f, 1f);
                if (i % 3 == 0) AudioHub.I.Play(Sfx.Hit, 0.35f, 0.6f);
                yield return Wait(every);
            }
            mark = null; faceOn = false;
        }

        /// <summary>The signature: the rings go up on edge, and the plane each lies in cuts the lane from side to side.</summary>
        IEnumerator Edge(float hold)
        {
            int count = lost < 2 ? 2 : 1;
            float pace = lost == 0 ? 0.55f : lost == 1 ? 0.85f : 1.9f;
            blades = RingBlades.Create(G.HazardRoot, Me + (count == 2 ? Mathf.PI * 0.25f : Mathf.PI * 0.5f), Either(pace), count, 1.7f, hold, i => rings[Mathf.Min(Rings - 1, lost + i)].Out * size, () => CurrentZ, Violet, Ice);
            G.AddHazard(blades);
            Juice.I.Shake(0.15f);
            yield return Until(blades);
        }

        /// <summary>The long guns take turns: a thread of light where you are, and then the whole width of it.</summary>
        IEnumerator Lances(int count, float every)
        {
            still = 0.75f;
            for (int i = 0; i < count; i++)
            {
                float a = Me;
                mark = a;
                yield return Wait(0.18f);
                Gun g = Ready(lost == 0);
                if (g == null) break;
                G.AddHazard(Downpour.Create(G.HazardRoot, g.Muzzle.position, a, 0.13f, 0.72f, 0.3f, false, Gold));
                Fires(g, 0.5f);
                yield return Wait(every);
            }
            mark = null; still = 0f;
        }

        IEnumerator Snipe(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Gun g = Ready();
                if (g == null) yield break;
                if (PlayerReady) G.Shots.FireEnemy(Fires(g, 0.2f), G.Player.Angle, 17f, 1.1f);
                yield return Wait(0.32f);
            }
        }

        /// <summary>The captured ships' own boats, called out against you.</summary>
        IEnumerator Boats(int count)
        {
            Warn();
            for (int i = 0; i < count && lost < Rings; i++)
            {
                Anchor a = rings[lost].Anchors[i % 2];
                if (!a.Part.Alive) a = rings[lost].Anchors[(i + 1) % 2];
                if (PlayerReady) G.SpawnDiver(EnemyKind.Racer, a.Seat.position + Vector3.back * 2f, G.Player.Angle + Random.Range(-0.6f, 0.6f));
                yield return Wait(0.45f);
            }
        }

        /// <summary>The star leans on the lane: a drag one way, and crowns of fire whose gap goes the other. Keep them 1.5 s apart or more: each
        /// has to be gone before the next, whose gap is elsewhere, must be flown for.</summary>
        IEnumerator Tide(int count, float every, float step, Color color)
        {
            float way = Either(1f), a = Me;
            GyreDrag.Dress(Drag(way * 1.2f, every * count + 0.6f, Violet), way, Violet);
            yield return Wait(0.5f);
            for (int i = 0; i < count; i++)
            {
                a -= way * step;
                flash = 0.8f;
                Wave(color, 0.85f, 0.7f, 0.42f, a, a + Mathf.PI);
                yield return Wait(every);
            }
        }

        IEnumerator Walled()
        {
            RingWalls w = Walls(3, Me + Mathf.PI / 3f, new Color(0.32f, 0.26f, 0.42f), 1.2f, 3.2f, Either(0.45f));
            yield return Wait(1.5f);
            yield return Snipe(4);
            yield return Until(w);
        }

        protected override IEnumerator Round()
        {
            int at = lost;
            if (at == 0)
            {
                yield return Broadside(22, 0.32f, 0.09f);
                yield return Wait(0.6f);
                if (lost == at) yield return Edge(5f);
                yield return Wait(0.5f);
                if (lost == at) yield return Lances(3, 0.62f);
                yield return Wait(0.6f);
                if (lost == at) yield return Walled();
            }
            else if (at == 1)
            {
                yield return Boats(4);
                yield return Wait(0.4f);
                if (lost == at) yield return Edge(5.5f);
                yield return Wait(0.4f);
                for (int i = 0; i < 2 && lost == at; i++)
                {
                    float notch = Me + Either(0.9f);
                    GyreField.Dress(BladeWall(0.42f, 13f, new Color(0.3f, 0.25f, 0.4f), 0f, notch, notch + Mathf.PI), notch, 0.42f, Violet);
                    yield return Wait(1.7f);
                }
                if (lost == at) yield return Broadside(20, 0.34f, 0.08f);
            }
            else if (at == 2)
            {
                yield return Tide(4, 1.5f, 0.9f, Gold);
                yield return Wait(0.4f);
                if (lost == at) { StartCoroutine(Later(1.9f, Snipe(8))); yield return Edge(5f); }
                yield return Wait(0.4f);
                if (lost == at) yield return Lances(5, 0.45f);
            }
            else
            {
                // It has never had to defend itself: it only burns, harder and harder.
                yield return Tide(5, 1.6f, 1f, Fire);
                yield return Wait(0.4f);
                flash = 1f;
                yield return Until(Cone(Me + Either(2.2f), 0.3f, Either(1.5f), 3f, Fire));
                float a = Me;
                for (int i = 0; i < 3; i++)
                {
                    flash = 1f;
                    Wire(a - 0.8f, a + 0.8f, true, Gold, 0.95f, 0.45f);
                    yield return Wait(1.05f);
                    a = Me;
                }
            }
            yield return Wait(0.5f);
        }

        IEnumerator Later(float seconds, IEnumerator what) { yield return Wait(seconds); yield return what; }

        protected override void OnHalved()
        {
            Bones.Jolt(1.6f);
            keel.Roll = 2f;
            foreach (Gun g in guns) if (g.Ring == lost && Random.value < 0.35f && g.Boom == null) { g.Mount.Limp = true; Vfx.I.Fireball(g.Seat.position, 0.9f, Fire); }
        }

        /// <summary>The rings slow, stop, and for one breath everything stands still. Then they go round the other way.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.35f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { still = Tunnel.EaseInOut(t); yield return null; }
            still = 1f;
            yield return Wait(1.1f);
            turnedBack = !turnedBack;
            flash = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
            Juice.I.Shake(0.5f);
            keel.Kick(P(0f, 0f, -2f), P(10f, 0f, 24f));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { still = 1f - t; yield return null; }
            still = 0f;
        }

        /// <summary>The claws spring open. The star slows, stops, and turns the other way; and every lane lets go at once, outward.</summary>
        protected override IEnumerator Die()
        {
            if (blades != null) blades.Quench();
            still = 0f; free = true;
            foreach (Skeleton.Hinge c in claws) c.Kick(500f);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
            float was = starRate;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f) { starRate = Mathf.Lerp(was, 0f, Tunnel.EaseOut(t)); still = 0.6f * t; yield return null; }
            for (int k = 0; k < claws.Length; k++) Bones.Shed(claws[k].T, (claws[k].T.position - CentrePos).normalized * 5f + Vector3.forward * 4f, 4f);
            yield return Wait(0.8f);        // nothing in the sky is moving
            AudioHub.I.Play(Sfx.PowerUp, 0.9f, 0.45f);
            float next = 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.4f)
            {
                starRate = Mathf.Lerp(0f, -620f, t * t);
                still = 0.6f * (1f - Mathf.Clamp01(t * 3f));
                flash = Mathf.Max(flash, t);
                size = Mathf.Lerp(size, 2.3f, Time.deltaTime);
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = Mathf.Lerp(0.5f, 0.12f, t);
                    Effects.I.Shock(CentrePos, Color.Lerp(Gold, Color.white, t), 6f + 10f * t, 0.5f);
                    AudioHub.I.Play(Sfx.Ping, 0.4f, 0.5f + t);
                }
                for (int k = 0; k < 3; k++) if (Random.value < Time.deltaTime * 40f * t) Effects.I.Sparks(CentrePos + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(3f, 9f)), Gold, 2);
                Juice.I.Shake(0.04f + 0.12f * t);
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.4f);
            Juice.I.Flash(new Color(1f, 0.93f, 0.8f), 1f);
            for (int k = 0; k < 4; k++) Effects.I.Shock(CentrePos, k % 2 == 0 ? Gold : Color.white, 14f + 8f * k, 0.5f + 0.15f * k);
            Blast(6f);
        }
    }

    /// <summary>
    /// The Stargyre's cuts (RSG-T241). A ring standing on edge throws light out along the plane it lies in, so the lane is cut at two places
    /// across from each other. Two rings make four cuts, which swing toward each other and away while they go round, and never meet; one
    /// makes two, which go round fast and turn back. They are light, so a roll goes through.
    /// </summary>
    public sealed class RingBlades : Standing
    {
        const float Half = 0.055f, Sway = 0.55f;
        readonly List<Transform> beams = new List<Transform>();
        float first, rate;
        System.Func<int, float> reach;
        System.Func<float> depth;
        Color[] colors;
        public int Count { get; private set; }
        /// <summary>0 when it is called to 1 when it can cut: how surely the rings are held.</summary>
        public float Set => Warned01;

        public static RingBlades Create(Transform parent, float first, float rate, int count, float warn, float hold, System.Func<int, float> reach, System.Func<float> depth, params Color[] colors)
        {
            RingBlades b = New<RingBlades>(parent, "Ring Blades", warn, hold, false);
            b.first = first; b.rate = rate; b.Count = count; b.reach = reach; b.depth = depth; b.colors = colors;
            Mesh blade = Foundry.Hull("gyre blade", new Foundry.Rib(0f, 0.35f, 0.6f, 0.1f), new Foundry.Rib(0.8f, 1f, 1f, 0.3f), new Foundry.Rib(1.12f, 0.9f, 1f, 0.3f));
            for (int i = 0; i < count * 2; i++) b.beams.Add(MeshKit.Child(b.transform, "Blade", blade, Look.Glow(colors[i / 2], 2f), Vector3.zero, Vector3.zero).transform);
            b.Draw(0f);
            return b;
        }

        /// <summary>Its rings are gone: it goes out now.</summary>
        public void Quench() { if (Age >= LiveTo) return; WarnTime = Mathf.Min(WarnTime, Age); Hold = Age - WarnTime; }

        float Angle(int i, float at)
        {
            float t = Mathf.Max(0f, at - WarnTime);
            t = t < 1f ? t * t * 0.5f : t - 0.5f;       // it gathers way
            if (Count == 1) return first + rate / 1.3f * Mathf.Sin(t * 1.3f);
            return first + rate * t + (i == 0 ? 0f : Mathf.PI * 0.5f + Sway * Mathf.Sin(t * 1.5f));
        }

        /// <summary>The angle ring i's plane cuts the lane at now; the other end is across from it.</summary>
        public float Cut(int i) => Angle(i, Age);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), wide = Half + Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r < 0.8f || r > 1.2f) return false;
            for (int i = 0; i < Count; i++)
            {
                float d = Mathf.Abs(Tunnel.Delta(Angle(i, at), a));
                if (d < wide || Mathf.PI - d < wide) return true;
            }
            return false;
        }

        /// <summary>The middle of the opening this is in, a moment from now.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float at = Age + 0.12f, a = Angle(0, at), step = Count == 1 ? Mathf.PI : Mathf.PI * 0.5f, middle = Count == 1 ? a + Mathf.PI * 0.5f : a + Tunnel.Delta(a, Angle(1, at)) * 0.5f, best = middle;
            for (float m = middle; m < middle + Tunnel.TwoPi - 0.01f; m += step) if (Mathf.Abs(Tunnel.Delta(angle, m)) < Mathf.Abs(Tunnel.Delta(angle, best))) best = m;
            return Tunnel.Wrap(best);
        }

        protected override void Draw(float dt)
        {
            const float full = 2f * Half * Tunnel.RingRadius;
            float wide = Live ? full * (0.94f + 0.06f * Mathf.Sin(Age * 37f)) : Age < WarnTime ? (Blink ? 0.12f : 0.05f) : full * (1f - Left01), tall = Live ? 1.9f : Mathf.Min(1.9f, wide * 5f);
            for (int k = 0; k < beams.Count; k++)
            {
                float a = Angle(k / 2, Age) + (k % 2) * Mathf.PI;
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 from = way * reach(k / 2) + Vector3.forward * depth(), to = way * (Tunnel.RingRadius + 0.2f), d = to - from;
                beams[k].position = from;
                beams[k].rotation = Quaternion.LookRotation(d, way);
                beams[k].localScale = new Vector3(wide, tall, d.magnitude);
                if (Live && Random.value < dt * 14f) Effects.I.Sparks(to, colors[k / 2], 2);
            }
        }

        protected override void OnStrike() { if (Hold <= 0f) return; AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.3f); Juice.I.Shake(0.35f); }
    }

    /// <summary>
    /// What the Stargyre's thrown wall looks like (RSG-T241): the gyre's own field, gathered in the two sectors that are shut. Light streams
    /// inward through a bank of dust, pieces of the ring that fell hang in it, and a torn bright front runs along every side of it. The wall
    /// itself still moves and still decides what it hits; its first image is only put out. Everything is in ring radii, as the wall is.
    /// </summary>
    sealed class GyreField : MonoBehaviour
    {
        const float Inner = 0.2f, Outer = 1.34f;        // the wall's own
        const int Streams = 54, Points = 6, Along = 30, Wrecks = 15;
        static Material dust;

        struct Streak { public float Turn, Start, Pace, Long, Wide, Bright; }
        sealed class Piece { public Transform T; public Vector3 At, Spin; public float Phase; }

        readonly float[] from = new float[2];
        readonly Streak[] streaks = new Streak[Streams * 2];
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Color> tint = new List<Color>();
        readonly List<int> tri = new List<int>();
        Mesh light;
        MeshRenderer glow;
        float sweep, age;
        Color color;

        public static void Dress(ThrownWall wall, float notch, float notchHalf, Color c)
        {
            foreach (MeshRenderer r in wall.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
            GyreField f = wall.gameObject.AddComponent<GyreField>();
            f.sweep = Mathf.PI - notchHalf * 2f;
            f.color = c;
            for (int s = 0; s < 2; s++) { f.from[s] = notch + s * Mathf.PI + notchHalf; f.Fill(s); }
            f.light = new Mesh { name = "gyre field" };
            f.light.MarkDynamic();
            f.glow = MeshKit.Child(f.transform, "Light", f.light, Signals.Soft, new Vector3(0f, 0f, -0.04f), Vector3.zero).GetComponent<MeshRenderer>();
            f.Lay();
        }

        static Vector3 At(float a, float r) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);

        /// <summary>One sector's dust, wreckage and the courses its light will run.</summary>
        void Fill(int s)
        {
            if (dust == null) { dust = Look.Smoke(); dust.name = "gyre dust"; dust.SetFloat("_Cull", 0f); }
            const int wide = 28, deep = 7;
            var dv = new List<Vector3>(); var du = new List<Vector2>(); var dc = new List<Color>(); var dt = new List<int>();
            for (int i = 0; i <= wide; i++)
                for (int j = 0; j <= deep; j++)
                {
                    float a = from[s] + sweep * i / wide, r = Mathf.Lerp(Inner, Outer, j / (float)deep), thick = Mathf.PerlinNoise(Mathf.Cos(a) * r * 3f + 9f, Mathf.Sin(a) * r * 3f + 9f);
                    dv.Add(At(a, r)); du.Add(new Vector2(0.25f + Mathf.Cos(a) * r * 0.1f, 0.25f + Mathf.Sin(a) * r * 0.1f));
                    dc.Add(Color.Lerp(new Color(0.05f, 0.03f, 0.1f, 0.95f), new Color(0.2f, 0.12f, 0.33f, 0.95f), thick));
                    if (i == wide || j == deep) continue;
                    int n = i * (deep + 1) + j;
                    dt.AddRange(new[] { n, n + 1, n + deep + 2, n, n + deep + 2, n + deep + 1 });
                }
            var bank = new Mesh { name = "gyre dust" };
            bank.SetVertices(dv); bank.SetUVs(0, du); bank.SetColors(dc); bank.SetTriangles(dt, 0); bank.RecalculateNormals(); bank.RecalculateBounds();
            MeshKit.Child(transform, "Dust", bank, dust, new Vector3(0f, 0f, 0.09f), Vector3.zero);

            for (int i = 0; i < Streams; i++)
                streaks[s * Streams + i] = new Streak { Turn = (i + Random.value) / Streams * 1.2f - 0.2f, Start = Random.value, Pace = Random.Range(0.55f, 1.05f), Long = Random.Range(0.12f, 0.3f), Wide = Random.Range(0.012f, 0.034f), Bright = Random.Range(0.35f, 1f) };

            // Wreckage of the ring, thickest where you fly: nobody should take this for something to roll through.
            Material plate = Skins.Grown(Surface.Plate, new Color(0.2f, 0.18f, 0.25f), 0.3f, 0.05f), bronze = Skins.Grown(Surface.Plate, new Color(0.36f, 0.235f, 0.12f), 0.3f, 0.06f);
            string[] parts = { "SpaceExcalibur_Armor_02", "CraizanStar_Armor1", "Hangars_BeamShort", "SpaceSphinx_ShieldCell", "Bridge_TurretRotator" };
            for (int i = 0; i < Wrecks; i++)
            {
                float size = 0.12f + 0.03f * (i * 3 % 5), r = i % 5 == 0 ? Random.Range(0.45f, 0.72f) : Random.Range(0.84f, 1.2f), edge = Mathf.Asin(Mathf.Min(0.9f, (size * 0.5f + 0.03f) / r));
                float a = from[s] + Mathf.Lerp(edge, sweep - edge, (i + 0.5f) / Wrecks);
                Transform t = Kitbash.Of(parts[i % parts.Length]).Fit(size).Coat(i % 3 == 0 ? bronze : plate).Put(transform, At(a, r), Random.insideUnitSphere * 180f);
                pieces.Add(new Piece { T = t, At = At(a, r), Spin = Random.insideUnitSphere * 70f, Phase = Random.value * 9f });
            }
        }

        void Point(Vector3 at, float across, float bright) { v.Add(at); uv.Add(new Vector2(across, 0.5f)); tint.Add(new Color(1f, 1f, 1f, Mathf.Clamp01(bright))); }
        void Join(int points)
        {
            for (int i = 0, n = v.Count - points * 2; i < points - 1; i++, n += 2) { tri.Add(n); tri.Add(n + 1); tri.Add(n + 2); tri.Add(n + 1); tri.Add(n + 3); tri.Add(n + 2); }
        }

        /// <summary>A front along one side of a sector: hard at the very edge of what is shut, and torn away on the inside, the tears running inward.</summary>
        void Front(int s, int side, float deep, float bright)
        {
            for (int k = 0; k <= Along; k++)
            {
                float u = k / (float)Along, a = from[s] + (side == 0 ? 0f : side == 1 ? sweep : sweep * u), r = side < 2 ? Mathf.Lerp(Inner, Outer, u) : side == 2 ? Inner : Outer;
                float torn = deep * (0.35f + 1.3f * Mathf.PerlinNoise(u * 9f + age * 3.2f, s * 5f + side * 11f)) * Mathf.Min(1f, r * 2f);
                Vector3 edge = At(a, r), into = side < 2 ? At(a + (side == 0 ? 1f : -1f) * Mathf.PI * 0.5f, torn) : At(a, side == 2 ? torn : -torn);
                Point(edge, 0.5f, bright); Point(edge + into, 1f, bright);
            }
            Join(Along + 1);
        }

        void Lay()
        {
            v.Clear(); uv.Clear(); tint.Clear(); tri.Clear();
            for (int s = 0; s < 2; s++)
            {
                for (int i = 0; i < Streams; i++)
                {
                    Streak q = streaks[s * Streams + i];
                    float run = Mathf.Repeat(q.Start + age * q.Pace, 1f), head = Mathf.Lerp(Outer + q.Long, Inner, run);
                    for (int k = 0; k < Points; k++)
                    {
                        // Head first; it winds a little as it falls, and is lit only while it is inside the sector.
                        float u = k / (Points - 1f), r = head + q.Long * u, turn = q.Turn + 0.2f * (Outer - r) / (Outer - Inner), a = from[s] + sweep * Mathf.Clamp01(turn), w = q.Wide * (1f - 0.8f * u) * Mathf.Min(1f, 0.4f + r);
                        float seen = Mathf.Clamp01(turn * 40f) * Mathf.Clamp01((1f - turn) * 40f) * Mathf.Clamp01((Outer - r) * 9f) * Mathf.Clamp01((r - Inner) * 9f) * (1f - u) * q.Bright;
                        Vector3 at = At(a, Mathf.Clamp(r, Inner, Outer)), across = At(a + Mathf.PI * 0.5f, Mathf.Min(w * 0.5f, r * sweep * Mathf.Min(Mathf.Clamp01(turn), 1f - Mathf.Clamp01(turn))));
                        Point(at - across, 0f, seen); Point(at + across, 1f, seen);
                    }
                    Join(Points);
                }
                for (int side = 0; side < 4; side++)
                {
                    float full = side < 2 ? 1f : 0.7f;
                    Front(s, side, side < 2 ? 0.2f : 0.1f, 0.6f * full);
                    Front(s, side, 0.035f, full);
                }
            }
            light.Clear();
            light.SetVertices(v); light.SetUVs(0, uv); light.SetColors(tint); light.SetTriangles(tri, 0);
            light.bounds = new Bounds(Vector3.zero, Vector3.one * 3f);
            Signals.Tint(glow, Color.Lerp(color, Color.white, 0.22f) * (2.3f + 0.35f * Mathf.Sin(age * 21f)));
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            age += Time.deltaTime;
            foreach (Piece p in pieces)
            {
                p.T.localPosition = p.At + new Vector3(0f, 0f, 0.02f * Mathf.Sin(age * 1.7f + p.Phase));
                p.T.localRotation = Quaternion.Euler(p.Spin * Time.deltaTime) * p.T.localRotation;
            }
            Lay();
        }
    }

    /// <summary>
    /// What the Stargyre's drag looks like (RSG-T241): burning shreds of the ring's plasma torn off outside the lane and drawn in toward it, each
    /// flying the way you are pulled with its tail behind it. They stand where the drag's own marks stand and are as bright as those are.
    /// </summary>
    sealed class GyreDrag : MonoBehaviour
    {
        const int Points = 10;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MeshRenderer[] marks, heads;
        SoftLine[] tails;
        readonly Vector3[] path = new Vector3[Points];
        MaterialPropertyBlock block;
        Color color;
        float way;

        public static void Dress(Pull pull, float way, Color c)
        {
            GyreDrag d = pull.gameObject.AddComponent<GyreDrag>();
            d.way = Mathf.Sign(way); d.color = c;
            d.block = new MaterialPropertyBlock();
            d.marks = pull.GetComponentsInChildren<MeshRenderer>();
            d.heads = new MeshRenderer[d.marks.Length]; d.tails = new SoftLine[d.marks.Length];
            for (int i = 0; i < d.marks.Length; i++)
            {
                d.marks[i].enabled = false;
                d.tails[i] = new SoftLine(d.transform, "Shred", c, Points, true);
                d.heads[i] = Signals.Light(d.transform, "Head", Look.HaloCard, Vector3.zero, 0.95f);
            }
            d.LateUpdate();
        }

        void LateUpdate()
        {
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i].GetPropertyBlock(block);
                float on = block.GetColor(BaseColor).b / (color.b * 1.8f);
                Vector3 at = marks[i].transform.localPosition;
                float a = Tunnel.AngleOf(at), r = ((Vector2)at).magnitude, longer = 0.23f + 0.05f * Mathf.Sin(i * 2.4f);
                for (int k = 0; k < Points; k++)
                {
                    // Behind the head it lies further out and frays: it is falling inward as it goes round.
                    float u = k / (Points - 1f), far = r + 1.15f * u * u + 0.1f * u * Mathf.Sin(Time.time * 9f + i * 1.9f - u * 7f);
                    path[k] = transform.TransformPoint(Forge.Polar(a - way * longer * u, far));
                }
                tails[i].Lay(path, Points, 0.75f, 0.2f, true, on * 1.7f);
                heads[i].transform.localPosition = at;
                Signals.Tint(heads[i], Color.Lerp(color, Color.white, 0.3f) * (on * 1.9f));
            }
        }

        void OnDestroy() { if (tails != null) foreach (SoftLine t in tails) t.Drop(); }
    }
}
