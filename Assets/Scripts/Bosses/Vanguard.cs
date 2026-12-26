using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 97, THE THROAT: an alien battle ark a hundred miles long (RSG-T208). A stock bow draws sixteen hulls behind it on a jointed keel,
    /// down the middle of the lane, over your head and out past you: gun decks the whole length, and seven bridges. Its broadside runs away
    /// down the hull, deck after deck, each firing all the way round but for one slot, and the slot travels. Each bridge comes level once,
    /// throws its shutters back and can be hit; any that get by come round again when the ark comes about. Half gone, the hull rolls about its
    /// keel as it passes. With no bridge left to steer it, the drive section cuts itself loose, turns end for end and burns at you with its engines.
    /// </summary>
    public sealed class Vanguard : KitBoss
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => BossCatalog.Add<Vanguard>(97, "a hull that never stops coming slides past overhead while its broadside runs away down it");

        static readonly Color Sight = new Color(0.2f, 0.85f, 1f), Drive = new Color(0.35f, 0.7f, 1f), Hot = new Color(1f, 0.42f, 0.1f);
        const int Count = 17, Last = Count - 1, Guns = 8, Rounds = 3;       // rounds: how many bolts a gun throws at once
        const float Step = 7.5f;                        // from one keel joint to the next
        const float Leave = 26f, Aside = 16.5f;         // where the hull starts up out of the middle, and how far out it goes by
        const float Near = 19f, Far = 52f;              // a bridge is level with you between these depths
        const float Slide = 7f, Bolt = 15f, Beat = 0.55f;
        const float Hurry = 30f;                        // its pace once it has nothing more to show you on a pass
        // Which way each bridge stands out of the hull, in eighths of a turn: guns stand between.
        static readonly int[] Stands = { 4, 2, 5, 7, 3, 0, 6 };

        sealed class Gun { public Transform T, Muzzle; public MeshRenderer Coil; public Vector3 At; public Skeleton.Spring Run; public bool Lit; }
        sealed class Tower { public Part Part; public Transform Head, Seat, Stump; public Skeleton.Hinge Brow, Sill; }
        /// <summary>One hull on the keel.</summary>
        sealed class Link
        {
            public int I;
            public Transform T;
            public Piece Lump;
            public Gun[] Guns;
            public Tower Tower;
            public Skeleton.Spring X, Y;        // how far recoil has thrown it off the keel's line
            public float Z, Up, Charge, Gap;
        }

        /// <summary>A bridge can be hurt while it is level with you.</summary>
        sealed class Level : Lock
        {
            readonly Vanguard ark;
            public Level(Vanguard ark) { this.ark = ark; }
            public override bool Open(Part p)
            {
                foreach (Link l in ark.links) if (l.Tower != null && l.Tower.Part == p) return l.Z > Near && l.Z < Far;
                return false;
            }
        }

        readonly Link[] links = new Link[Count];
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[4];
        readonly Transform[] bells = new Transform[4], burns = new Transform[4];
        readonly float[] arc = new float[420];
        const int ArcFrom = -80;
        Transform tail, cage, stockBow;
        Skeleton.Hinge about;
        Skeleton.Float poise;
        Material shell, plate, steel, dark, ports, cold, charged;
        float head, pace, wanted, exit = Mathf.PI * 0.5f, roll, rolling, throttle = 0.4f, wash, gap, way = 1f, over = 1f, loose;
        bool cast, bright, dying;
        Vector3 castFrom;

        protected override float Uptime => 0.33f;
        protected override float Grade => 0.6f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the way it goes

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static float Out(float z) => Aside * Smooth((Leave - z) / (Leave + 2f));
        static float In(float z) => 14f * Smooth((z - 46f) / 70f);

        /// <summary>How long the way is to each depth, so that the hulls keep their distance along it round the bends.</summary>
        void Survey()
        {
            for (int i = 1; i < arc.Length; i++)
            {
                float z = ArcFrom + i, a = Out(z) - Out(z - 1f), b = In(z) - In(z - 1f);
                arc[i] = arc[i - 1] + Mathf.Sqrt(1f + a * a + b * b);
            }
            float at = arc[17 - ArcFrom] - 17f;
            for (int i = 0; i < arc.Length; i++) arc[i] -= at;
        }

        float DepthAt(float along)
        {
            int lo = 0, hi = arc.Length - 1;
            if (along <= arc[0]) return ArcFrom + along - arc[0];
            if (along >= arc[hi]) return ArcFrom + hi + along - arc[hi];
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (arc[m] <= along) lo = m; else hi = m; }
            return ArcFrom + lo + (along - arc[lo]) / (arc[hi] - arc[lo]);
        }

        /// <summary>Down the middle while it is level with you, then up over the ring and away; it comes in from the other side, far off.</summary>
        Vector3 OnWay(float along)
        {
            float z = DepthAt(along), from = exit + Mathf.PI + 0.7f + 0.25f * Mathf.Sin(FightTime * 0.21f);
            Vector3 p = Forge.Polar(exit, Out(z), z);
            return p + Forge.Polar(from, In(z), 0f);
        }

        // ---------------------------------------------------------------- the body

        // Each hull is built with its bow to -z and aft to +z; +y is the side it turns to whichever way the ark leaves.

        protected override void Build()
        {
            Survey();
            Body.Radius = 4f;
            Body.Solid = false;
            shell = Skins.Of(Surface.Plate, new Color(0.2f, 0.225f, 0.27f), 2.4f, 0.05f, Sight * 0.7f);
            plate = Skins.Of(Surface.Plate, new Color(0.36f, 0.385f, 0.43f), 1.8f, 0.05f);
            steel = Skins.Of(Surface.Plate, new Color(0.13f, 0.14f, 0.17f), 0.9f, 0.03f);
            ports = Skins.Of(Surface.Windows, new Color(0.1f, 0.12f, 0.15f), 1.7f, 0.05f, new Color(0.75f, 1.35f, 1.6f));
            dark = Look.Lit(new Color(0.014f, 0.017f, 0.022f));
            cold = Look.Lit(new Color(0.05f, 0.05f, 0.055f), 0.02f);
            charged = Look.Glow(Hot, 2.4f);

            Transform deck = null, other = null;
            var level = new Level(this);
            for (int i = 0; i < Count; i++)
            {
                Link l = links[i] = new Link { I = i, T = NewNode("Hull " + i) };
                l.Lump = AddPiece("Lump " + i, 0f, 0f, 2.7f);
                l.Lump.Solid = false;
                Ride(l.Lump, l.T);
                if (i == 0) { BuildBow(l.T); continue; }
                if (i == Last) { BuildDrive(l); continue; }
                bool bridge = i % 2 == 0;
                // Two hulls are built; the rest are struck from the same moulds.
                ref Transform mould = ref (bridge ? ref other : ref deck);
                Transform body = mould == null ? mould = BuildDeck(l.T, bridge) : Object.Instantiate(mould, l.T, false);
                Arm(l, body);
                if (bridge) BuildBridge(l, i / 2 - 1, level);
            }
            // Fixed lamps for it to pass under: cold above, the gorge's own fire from below, one far down the hull.
            Transform sky = NewNode("Lamps");
            Rim.Light(sky, new Color(0.7f, 0.88f, 1f), P(6f, 8f, -5f), 1.5f);
            Rim.Light(sky, new Color(1f, 0.5f, 0.22f), P(-7f, -7f, 2f), 1f);
            Rim.Light(sky, new Color(0.6f, 0.82f, 1f), P(-9f, 9f, 22f), 1.1f);
            Follow(0f);
        }

        /// <summary>The bow: a stock warship in this fleet's grey, with a ram collar where the keel takes hold of it.</summary>
        void BuildBow(Transform on)
        {
            Transform b = Joint(on, "Bow", Vector3.zero);
            if (Kitbash.Real && Fleet.Make(b, "CraizanStar", 8, Livery.Grey, 12f, 1.8f) is Transform stock)
            {
                stock.localRotation = Quaternion.Euler(0f, 180f, 0f);
                stock.localPosition = P(0f, 0f, -2f);
                stockBow = stock;
            }
            else
            {
                Bit(b, "Forepart", Foundry.Hull("van forepart", Rib(-8f, 0.6f, 0.5f, 0.15f, -0.2f), Rib(-6f, 2f, 1.2f, 0.4f, -0.1f), Rib(-2.5f, 3.6f, 2.4f, 0.8f), Rib(1.5f, 3.9f, 3f, 1f), Rib(3.4f, 3f, 2.8f, 0.9f)), shell);
                for (int s = -1; s <= 1; s += 2) Of("CraizanStar_Armor2", plate).Fill(1.8f, 0.6f, 5.4f).Mirror(s < 0).Put(b, P(s * 1.5f, 0.9f, -1.6f), P(0f, 180f, s * -16f));
                Of("CraizanStar_Bridge", plate).Fill(1.5f, 1f, 2f).Pivot(0f, -1f, 0f).Put(b, P(0f, 1.3f, 0.6f), P(0f, 180f, 0f));
            }
            Transform k = Joint(on, "Collar", Vector3.zero);
            Bit(k, "Ram collar", Turned("van collar", 8, 1.6f, 1.3f, 1.9f, 2f, 2.7f, 2.15f, 3.1f, 1.7f, 3.2f, 0.9f), plate);
            Coupling(k);
            Kitbash.Join(k);
        }

        /// <summary>The keel's joint at a hull's after end: a ball in a cup, and four rams across it.</summary>
        void Coupling(Transform on)
        {
            Of("Cylinderical_Joint", steel).Fill(1.5f, 1.5f, 1.5f).Put(on, P(0f, 0f, Step * 0.5f), P(90f, 0f, 0f));
            Bit(on, "Cup", Turned("van cup", 12, 2.7f, 0.85f, 3f, 1.15f, 3.55f, 1.2f, 3.75f, 1.02f, 3.5f, 0.8f), plate);
            for (int k = 0; k < 4; k++)
            {
                Vector3 a = Forge.Polar((k + 0.5f) * Mathf.PI * 0.5f, 1.35f, 2.6f), b = Forge.Polar((k + 0.5f) * Mathf.PI * 0.5f, 1.25f, 4.9f);
                Bit(on, "Ram", Foundry.Rod("van keel ram" + k, 7, 0.15f, 0.15f, a, Vector3.Lerp(a, b, 0.55f)), shell);
                Bit(on, "Ram rod", Foundry.Rod("van keel rod" + k, 6, 0.08f, 0.08f, Vector3.Lerp(a, b, 0.5f), b), steel);
            }
        }

        /// <summary>A gun deck: an eight-sided citadel in lapped armour round the keel, a gallery of lit ports, and a belt of eight guns.</summary>
        Transform BuildDeck(Transform on, bool bridge)
        {
            Transform d = Joint(on, "Deck", Vector3.zero), b = Joint(d, "Body", Vector3.zero);
            Bit(b, "Keel", Turned("van keel", 12, -3.75f, 0f, -3.75f, 0.7f, -2.4f, 0.8f, 2.4f, 0.8f, 3.3f, 0.7f), steel);
            Bit(b, "Citadel", Foundry.Hull("van citadel", Rib(-2.85f, 2.5f, 2.5f, 0.74f), Rib(-2.4f, 3.5f, 3.5f, 1.02f), Rib(-0.35f, 3.7f, 3.7f, 1.08f), Rib(0.05f, 3.7f, 3.7f, 1.08f), Rib(2.2f, 3.4f, 3.4f, 1f), Rib(2.8f, 2.4f, 2.4f, 0.7f)), shell);
            Bit(b, "Gallery", Foundry.Hull("van gallery", Rib(0.55f, 3.72f, 3.72f, 1.09f), Rib(1.35f, 3.62f, 3.62f, 1.06f)), ports);
            for (int k = 0; k < Guns; k++)
            {
                Transform q = Joint(b, "Side", Vector3.zero, P(0f, 0f, k * 45f));
                if (!(bridge && k % 2 == 1)) Of(k % 2 == 0 ? "SpaceExcalibur_Armor_02" : "CraizanStar_Armor2", plate).Fill(1.25f, 0.34f, 2.5f).Put(q, P(0f, 1.92f, -1.5f), P(0f, 180f, 0f));
                Of("SpaceSphinx_ShieldPlate", shell).Fill(1.35f, 0.3f, 1.3f).Put(q, P(0f, 1.86f, 2f), P(-6f, 0f, 0f));
                if (k % 2 == 0) Works("HyperFalcon_Vents", 0.34f).Fill(0.8f, 0.24f, 0.7f).Put(q, P(0f, 2.02f, 0.35f));
                else Works("VoidWhale_Parts_Pipe", 0.32f).Fill(0.3f, 0.3f, 3.6f).Put(q, P(0.45f, 1.95f, 0.6f));
                // The sponson each gun runs out of.
                Transform s = Joint(b, "Sponson", Vector3.zero, P(0f, 0f, (k + 0.5f) * 45f));
                Bit(s, "Housing", Foundry.Hull("van sponson", Rib(-1.35f, 0.62f, 0.5f, 0.14f, 2.05f), Rib(-0.8f, 0.86f, 0.86f, 0.2f, 2.05f), Rib(0.5f, 0.8f, 0.8f, 0.2f, 1.95f), Rib(1.1f, 0.5f, 0.4f, 0.1f, 1.85f)), steel);
                Bit(s, "Mantlet", Turned("van mantlet", 10, 0.3f, 0.2f, 0f, 0.24f, -0.1f, 0.32f, 0.15f, 0.42f, 0.5f, 0.4f), plate, P(0f, 2.22f, -1.45f), P(-20f, 0f, 0f));
            }
            Coupling(b);
            Kitbash.Join(b);
            for (int k = 0; k < Guns; k++) Barrel(d, k);
            return d;
        }

        /// <summary>One gun of the belt, laid along its own +z.</summary>
        void Barrel(Transform on, int k)
        {
            Quaternion side = Quaternion.Euler(0f, 0f, (k + 0.5f) * 45f);
            Transform g = Joint(on, "Gun " + k, side * P(0f, 2.18f, -1.1f));
            g.localRotation = side * Quaternion.LookRotation(P(0f, Mathf.Sin(20f * Mathf.Deg2Rad), -Mathf.Cos(20f * Mathf.Deg2Rad)), Vector3.up);
            Transform b = Joint(g, "Tube", Vector3.zero);
            Bit(b, "Barrel", Turned("van gun", 10, 0f, 0.17f, 0.9f, 0.15f, 1.35f, 0.13f, 1.35f, 0.23f, 1.75f, 0.21f, 1.75f, 0.12f, 1.4f, 0f), plate);
            Bit(b, "Jacket", Turned("van gun jacket", 10, 0f, 0.2f, 0.6f, 0.2f, 0.66f, 0.15f), steel);
            Kitbash.Join(b);
            Bit(g, "Coil", Turned("van gun coil", 10, 0.78f, 0.15f, 0.82f, 0.24f, 0.9f, 0.24f, 0.94f, 0.15f, 1.02f, 0.15f, 1.06f, 0.23f, 1.14f, 0.23f, 1.18f, 0.14f), cold);
            Joint(g, "Muzzle", P(0f, 0f, 1.85f));
        }

        static void Arm(Link l, Transform body)
        {
            l.Guns = new Gun[Guns];
            for (int k = 0; k < Guns; k++)
            {
                Transform t = body.Find("Gun " + k);
                l.Guns[k] = new Gun { T = t, At = t.localPosition, Muzzle = t.Find("Muzzle"), Coil = t.Find("Coil").GetComponent<MeshRenderer>() };
            }
        }

        /// <summary>A bridge on a tall armoured pylon: a stock command deck, its three raked windows behind shutters, masts behind.</summary>
        void BuildBridge(Link l, int n, Level level)
        {
            var w = l.Tower = new Tower();
            Transform t = Joint(l.T, "Tower", Vector3.zero, P(0f, 0f, Stands[n] * 45f));
            Transform foot = Joint(t, "Pylon", Vector3.zero);
            Bit(foot, "Pylon", Foundry.Hull("van pylon", Rib(-1.5f, 0.5f, 1f, 0.12f, 2.2f), Rib(-0.9f, 1.05f, 1.6f, 0.25f, 2.4f), Rib(0.9f, 1.15f, 1.7f, 0.28f, 2.45f), Rib(2.1f, 0.6f, 1.1f, 0.14f, 2.2f)), shell);
            for (int s = -1; s <= 1; s += 2) Of("SpaceExcalibur_Armor_01", plate).Fill(0.24f, 1.1f, 2.4f).Mirror(s < 0).Put(foot, P(s * 0.6f, 2.45f, 0.1f), P(0f, 180f, 0f));
            Kitbash.Join(foot);
            w.Stump = Joint(t, "Stump", P(0f, 3f, 0f));
            Transform h = w.Head = Joint(t, "Bridge", P(0f, 3.75f, 0f));
            Of("CraizanStar_Bridge", plate).Fill(2.1f, 1.25f, 2.5f).Put(h, P(0f, 0f, 0.2f), P(0f, 180f, 0f));
            Bit(h, "Window case", Foundry.Hull("van window case", Rib(-1.3f, 2.1f, 0.74f, 0.16f), Rib(-0.6f, 2.35f, 1.05f, 0.24f), Rib(0.2f, 1.9f, 0.9f, 0.2f)), shell);
            Of("VoidWhale_Parts_Fin", steel).Fill(0.24f, 1.1f, 1.3f).Put(h, P(0f, 0.95f, 0.9f));
            for (int s = -1; s <= 1; s += 2)
            {
                Works("Bridge_Antenna", 0.4f).Fill(0.24f, 1f, 0.24f).Put(h, P(s * 0.75f, 0.95f, 0.5f));
                Bit(h, "Wing", Foundry.Hull("van bridge wing", Rib(-0.5f, 0.7f, 0.2f, 0.05f), Rib(0.7f, 0.9f, 0.26f, 0.06f)), plate, P(s * 1.25f, 0.05f, -0.1f));
            }
            Kitbash.Join(h);
            w.Seat = Joint(h, "Windows", P(0f, 0f, -1.32f));
            w.Brow = Shutter(h, 1f);
            w.Sill = Shutter(h, -1f);

            Part p = w.Part = WeakPoint("Bridge " + (n + 1), 0f, 0.36f, 7, Sight, 0.7f, 0f, 1.3f);
            Mesh pane = Foundry.Hull("van pane", Rib(-0.05f, 0.56f, 0.34f, 0.08f), Rib(0.06f, 0.62f, 0.44f, 0.1f));
            for (int k = -1; k <= 1; k++) Lamp(p.T, pane, P(k * 0.67f, 0f, Mathf.Abs(k) * 0.07f));
            Ride(p, w.Seat);
            Guard(level, p);
        }

        /// <summary>Half the armour over a bridge's windows, hinged above or below them.</summary>
        Skeleton.Hinge Shutter(Transform on, float up)
        {
            Transform t = Joint(on, "Shutter", P(0f, up * 0.42f, -1.46f));
            Bit(t, "Plate", Foundry.Hull("van shutter" + up, Rib(-0.06f, 1.95f, 0.36f, 0.08f, up * -0.2f), Rib(0.05f, 2.1f, 0.42f, 0.1f, up * -0.2f)), plate);
            for (int s = -1; s <= 1; s++) Bit(t, "Hinge", Turned("van shutter hinge", 8, -0.16f, 0f, -0.16f, 0.075f, 0.16f, 0.075f, 0.16f, 0f), steel, P(s * 0.7f, 0f, 0.02f), P(0f, 90f, 0f));
            Kitbash.Join(t);
            return Bones.Bend(t, P(up, 0f, 0f), -2f, 112f, 1.9f, 0.6f);
        }

        /// <summary>The drive section: a heavier hull with its own belt of guns, four gimballed bells aft, and between them the drive core
        /// in a cage behind four doors.</summary>
        void BuildDrive(Link l)
        {
            tail = Joint(l.T, "Drive", Vector3.zero);
            about = Bones.Bend(tail, Vector3.right, -4f, 184f, 0.5f, 0.78f);
            Transform hung = Joint(tail, "Hung", Vector3.zero);
            poise = Bones.Hang(hung, 0.6f, 0.6f);
            poise.Breath = 0.08f; poise.Roll = 0.5f;
            // Its belt of guns looks aft: stern chasers, until it turns about.
            Arm(l, BuildDeck(Joint(hung, "Belt", Vector3.zero, P(180f, 0f, 0f)), false));
            Transform b = Joint(hung, "Engines", Vector3.zero);
            Bit(b, "Block", Foundry.Hull("van block", Rib(1.6f, 3.4f, 3.4f, 1f), Rib(2.2f, 4.5f, 4.5f, 1.3f), Rib(3.6f, 4.3f, 4.3f, 1.25f)), shell);
            Bit(b, "Well", Turned("van drive well", 16, 4.3f, 1.28f, 4.45f, 1.5f, 4.2f, 1.72f, 3.5f, 1.78f), plate);
            Bit(b, "Throat", Turned("van drive throat", 16, 4.4f, 1.3f, 3.6f, 1.2f, 3.55f, 0f), dark);
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Works("GalacticLeopard_Parts_Thruster", 0.4f).Fill(1.3f, 1.3f, 2.6f).Put(b, Forge.Polar(a, 2.45f, 2.5f));
                Of("SpaceExcalibur_Armor_01", plate).Fill(0.4f, 1.8f, 2.4f).Put(b, Forge.Polar(k * Mathf.PI * 0.5f, 2.35f, 2.8f), P(0f, 0f, k * 90f));
            }
            Kitbash.Join(b);
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Transform bell = bells[k] = Joint(hung, "Bell", Forge.Polar(a, 2.45f, 3.9f));
                Of("Cylinderical_Joint", steel).Fill(0.8f, 0.8f, 0.8f).Put(bell);
                Bit(bell, "Bell", Turned("van bell", 16, 0f, 0.36f, 0.3f, 0.44f, 0.9f, 0.76f, 1.5f, 0.92f, 1.55f, 0.84f, 0.95f, 0.66f, 0.35f, 0.34f, 0.25f, 0f), plate);
                Bit(bell, "Band", Turned("van bell band", 16, 0.95f, 0.76f, 0.98f, 0.88f, 1.1f, 0.9f, 1.13f, 0.8f), steel);
                Kitbash.Join(bell);
                burns[k] = Exhaust.Make(bell, 0.62f, 4.2f, Drive, P(0f, 0f, 1.3f), Quaternion.Euler(0f, 180f, 0f));
            }
            // The core: five rods in a cage, down in the throat between the bells.
            cage = Joint(hung, "Cage", P(0f, 0f, 4.05f));
            for (int k = 0; k < 5; k++)
            {
                float a = (k + 0.5f) * Tunnel.TwoPi / 5f;
                Bit(cage, "Bar", Foundry.Rod("van cage bar" + k, 6, 0.07f, 0.05f, Forge.Polar(a, 1f, -0.4f), Forge.Polar(a, 0.98f, 0.25f), Forge.Polar(a, 0.62f, 0.52f), Forge.Polar(a, 0.2f, 0.56f)), steel);
            }
            Bit(cage, "Boss", Turned("van cage boss", 10, 0.46f, 0f, 0.46f, 0.26f, 0.6f, 0.24f, 0.66f, 0f), plate);
            Kitbash.Join(cage);
            Transform c = NewNode("Drive core");
            Mesh rod = Turned("van drive rod", 6, -0.4f, 0f, -0.4f, 0.13f, 0.32f, 0.13f, 0.4f, 0f);
            for (int k = 0; k < 5; k++) Lamp(c, rod, Forge.Polar(k * Tunnel.TwoPi / 5f, 0.52f, 0f));
            for (int k = 0; k < 2; k++) Bit(c, "Grid", Turned("van drive grid", 10, -0.04f, 0.28f, -0.04f, 0.76f, 0.04f, 0.76f, 0.04f, 0.28f), steel, P(0f, 0f, k * 0.34f - 0.17f));
            Core = new Part { Name = "Drive core", T = c, Hp = 30, Max = 30, Color = Drive, Size = 2.4f };
            Ride(Core, cage);
            for (int k = 0; k < 4; k++)
            {
                Transform on = Joint(hung, "Door Seat", P(0f, 0f, 4.62f), P(0f, 0f, k * 90f)), d = Joint(on, "Door", P(0f, 1.3f, 0f));
                Bit(d, "Leaf", Foundry.Sheet("van drive door", 6, 3, (u, v) => { float r = Mathf.Lerp(0f, 1.3f, v), x = (u * 2f - 1f) * Mathf.Max(0.02f, r * 0.94f); return P(x, r - 1.3f, 0.1f * (1f - v)); }, (u, v) => 0.09f), plate);
                Bit(d, "Rib", Foundry.Rod("van drive door rib", 6, 0.08f, 0.04f, P(0f, -0.05f, 0.1f), P(0f, -0.6f, 0.17f), P(0f, -1.15f, 0.2f)), steel);
                Kitbash.Join(d);
                doors[k] = Bones.Bend(d, Vector3.left, -2f, 116f, 1.7f, 0.6f);
            }
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            dying = State != St.Fight && State != St.Intro;
            if (State == St.Intro) head = CurrentZ;
            else if (!dying || cast)
            {
                // A thing this long gathers way slowly; it checks itself hard as it comes in again.
                pace = Mathf.MoveTowards(pace, wanted, dt * (cast || pace > wanted || wanted > 10f ? 28f : 5f));
                head -= pace * dt;
            }
            rolling = Mathf.MoveTowards(rolling, Halved && !cast && !dying ? over * 32f : 0f, dt * 20f);
            roll += rolling * dt;
            if (cast) loose += dt;
            if (!bright && FightTime > 0.05f) { bright = true; if (stockBow != null) Brighten(stockBow, new Color(3.6f, 4f, 4.6f), 1.8f); }      // the entrance clears it
            Follow(dt);
            PoseDrive(dt);
        }

        /// <summary>Every hull to its place on the way, thrown off it a little by its own guns.</summary>
        void Follow(float dt)
        {
            foreach (Link l in links)
            {
                float along = head + l.I * Step;
                bool mine = l.I == Last && cast;
                Vector3 at = mine ? Stern(out Vector3 aft) : Going(along, out aft);
                l.Z = at.z;
                l.X.Tick(0f, 1.3f, 0.55f, dt);
                l.Y.Tick(0f, 1.3f, 0.55f, dt);
                l.Up = exit + (roll - rolling * l.I * 0.05f) * Mathf.Deg2Rad;
                l.T.position = at + P(l.X.At, l.Y.At, 0f);
                l.T.rotation = Quaternion.LookRotation(aft, Forge.Polar(l.Up, 1f, 0f));
                bool seen = l.Z > Tunnel.CameraZ - 9f && l.Z < 215f;
                if (l.T.gameObject.activeSelf != seen) l.T.gameObject.SetActive(seen);
                // Up where it leaves the middle it is between you and whatever is behind it; down the middle your shots pass alongside.
                l.Lump.Solid = !mine && State == St.Fight && l.Z > 0f && l.Z < Near && ((Vector2)at).magnitude > 3f;
                if (seen) PoseGuns(l, dt);
                if (l.Tower != null && l.Tower.Part.Alive)
                {
                    bool open = State == St.Fight && l.Z > Near && l.Z < Far + 6f;
                    l.Tower.Brow.Aim = open ? 106f : 0f;
                    l.Tower.Sill.Aim = open ? 98f : 0f;
                }
            }
        }

        void PoseGuns(Link l, float dt)
        {
            if (l.Guns == null) return;
            l.Charge -= dt;
            // Run out as the hull comes within range, run in again as it goes over.
            float run = State == St.Fight && l.Z > 8f && l.Z < 66f || dying ? 0f : -0.85f;
            for (int k = 0; k < Guns; k++)
            {
                Gun g = l.Guns[k];
                g.Run.Tick(run, 1.8f, 0.7f, dt);
                g.T.localPosition = g.At + g.T.localRotation * Vector3.forward * g.Run.At;
                bool lit = dying ? cast && l.I == Last : l.Charge > 0f && Bears(l, k) && Mathf.Repeat(l.Charge * 9f, 1f) < 0.7f;
                if (lit != g.Lit) { g.Lit = lit; g.Coil.sharedMaterial = lit ? charged : cold; }
            }
        }

        const float Slot = 0.5f;            // no bolt nearer than this to the middle of the slot
        float Clear => Halved ? Slot - 0.04f : Slot;
        /// <summary>Three bolts to a gun, about the way its muzzle really stands out from the hull.</summary>
        static float BoltAngle(Link l, int gun, int round) => Tunnel.AngleOf(l.Guns[gun].Muzzle.position - l.T.position) + (round - 1) * Tunnel.TwoPi / (Guns * Rounds);
        bool Fires(Link l, int gun, int round) => Mathf.Abs(Tunnel.Delta(BoltAngle(l, gun, round), l.Gap)) > Clear;
        /// <summary>Has this gun anything to fire at, or does it look down the slot?</summary>
        bool Bears(Link l, int gun) { for (int r = 0; r < Rounds; r++) if (Fires(l, gun, r)) return true; return false; }

        Vector3 Going(float along, out Vector3 aft)
        {
            aft = (OnWay(along + Step * 0.5f) - OnWay(along - Step * 0.5f)).normalized;
            return OnWay(along);
        }

        /// <summary>Where the drive section is once it is on its own: in from where it was cut loose; at the end, out after the rest.</summary>
        Vector3 Stern(out Vector3 aft)
        {
            if (dying)
            {
                Vector3 on = Going(sternAlong, out aft);
                aft = Vector3.Slerp(Vector3.forward, aft, letGo);
                return Vector3.Lerp(CentrePos, on, letGo);
            }
            float k = Tunnel.EaseInOut(loose / castFor);
            aft = Vector3.Slerp(castAft, Vector3.forward, k);
            return Vector3.Lerp(castFrom, CentrePos, k);
        }
        Vector3 castAft = Vector3.forward;
        float castFor = 2f, sternAlong = 17f, letGo;

        void PoseDrive(float dt)
        {
            bool facing = cast && !dying && loose > castFor * 0.3f;
            about.Aim = facing ? 180f : 0f;
            // Its bells lean into the burn, two each way, whichever way round it is.
            Vector3 lean = burning ? tail.InverseTransformDirection(Forge.Polar(wash, 1f, 0f)) : Vector3.zero;
            throttle = Mathf.MoveTowards(throttle, dying ? 0f : burning ? 1.15f : facing ? 0.22f : 0.75f, dt * 1.6f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 to = k % 2 == 0 ? lean : -lean;
                Quaternion turn = Quaternion.Euler(-to.y * 22f, to.x * 22f, 0f);
                bells[k].localRotation = Quaternion.Slerp(bells[k].localRotation, turn, 1f - Mathf.Exp(-5f * dt));
                float burn = throttle * (0.92f + 0.16f * Mathf.PerlinNoise(FightTime * 6f, k * 5f));
                burns[k].localScale = P(0.55f + 0.45f * throttle, 0.55f + 0.45f * throttle, Mathf.Max(0.02f, burn));
            }
            for (int k = 0; k < 4; k++) if (!doors[k].Limp) doors[k].Aim = CoreOpen ? 108f : 0f;
        }
        bool burning;

        protected override void OnHurt(float share)
        {
            foreach (Link l in links)
                if (l.Z > 10f && l.Z < Far) { l.X.Speed += Random.Range(-1f, 1f) * share * 40f; l.Y.Speed += Random.Range(-1f, 1f) * share * 40f; }
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.Ping, 0.35f, p == Core ? 0.6f : 0.85f); }

        /// <summary>The bridge comes off its pylon and is left behind, and the stump burns.</summary>
        protected override void OnPartDestroyed(Part p)
        {
            foreach (Link l in links)
            {
                Tower w = l.Tower;
                if (w == null || w.Part != p) continue;
                Vector3 at = w.Head.position, away = (at - l.T.position).normalized;
                Ride(p, w.Stump);
                Bones.Shed(w.Head, away * 7f + Vector3.back * 3f);
                Vfx.I.Fireball(at, 1.8f, Hot);
                Effects.I.Debris(at, new Color(0.4f, 0.44f, 0.5f), 9, 0.8f);
                l.X.Speed -= away.x * 5f; l.Y.Speed -= away.y * 5f;
                foreach (Link n in links) if (Mathf.Abs(n.I - l.I) == 1) { n.X.Speed -= away.x * 2.5f; n.Y.Speed -= away.y * 2.5f; }
            }
            if (!AnyPartAlive) AudioHub.I.Play(Sfx.Warning, 0.8f, 0.6f);
        }

        /// <summary>Fires break out along the hull, and it begins to roll.</summary>
        protected override void OnHalved()
        {
            over = Random.value < 0.5f ? 1f : -1f;
            Juice.I.Shake(0.5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.5f);
            foreach (Link l in links)
                if (l.I % 3 == 1 && l.Z > 12f && l.Z < 90f) Vfx.I.Fireball(l.T.TransformPoint(Forge.Polar(l.I * 1.3f, 2.2f, 0f)), 1.6f, Hot);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>The hull nearest a depth, with guns to fire; null when none is near it.</summary>
        Link DeckAt(float z)
        {
            Link best = null;
            foreach (Link l in links)
                if (l.Guns != null && cast == (l.I == Last) && l.Z > 13f && (best == null || Mathf.Abs(l.Z - z) < Mathf.Abs(best.Z - z))) best = l;
            return best != null && Mathf.Abs(best.Z - z) < Step ? best : null;
        }

        /// <summary>Is there a bridge still to come within reach on this pass?</summary>
        bool Ahead()
        {
            foreach (Link l in links) if (l.Tower != null && l.Tower.Part.Alive && l.Z > Near + 1f) return true;
            return false;
        }

        /// <summary>The next bridge you can get at, or none.</summary>
        Link NextBridge()
        {
            Link best = null;
            foreach (Link l in links)
                if (l.Tower != null && l.Tower.Part.Alive && l.Z > Near + 3f && l.Z < 66f && (best == null || l.Z < best.Z)) best = l;
            return best;
        }

        /// <summary>The broadside. It starts at the near end and runs away down the hull, so its rings come through one behind another; the slot
        /// starts where you are and travels, toward the next bridge when there is one.</summary>
        IEnumerator Broadside(int rings)
        {
            gap = G.Player.Angle;
            if (!Halved) way = Random.value < 0.5f ? 1f : -1f;
            for (int n = 0; n < rings; n++)
            {
                Link l = DeckAt(22f + 3.6f * n);
                if (l == null) { yield return Wait(Beat); continue; }
                if (n > 0)
                {
                    Link to = cast ? null : NextBridge();
                    float left = to != null ? Tunnel.Delta(gap, AimAt(to.Tower.Part)) : 0f, most = Halved ? 0.62f : 0.52f;
                    // Never still: when it has reached the bridge it runs on past.
                    if (Mathf.Abs(left) > 0.3f) way = Mathf.Sign(left);
                    gap = Tunnel.Wrap(gap + way * (to != null ? Mathf.Clamp(Mathf.Abs(left), 0.26f, most) : most * 0.85f));
                }
                StartCoroutine(Fire(l, gap));
                yield return Wait(Beat);
            }
            // The last of them are still on their way down to you.
            yield return Wait(2.2f);
        }

        /// <summary>One deck: its coils heat, all but the ones that look down the slot, and then it fires.</summary>
        IEnumerator Fire(Link l, float at)
        {
            l.Gap = at;
            l.Charge = 0.6f;
            yield return Wait(0.6f);
            if (l.Z < 9f) yield break;
            for (int k = 0; k < Guns; k++)
            {
                Gun g = l.Guns[k];
                if (!Bears(l, k)) continue;
                for (int r = 0; r < Rounds; r++) if (Fires(l, k, r)) G.Shots.FireEnemy(g.Muzzle.position, BoltAngle(l, k, r), Bolt, 1f);
                g.Run.Speed -= 9f;
                Vfx.I.Wake(g.Muzzle.position, Hot, 1.5f);
            }
            // Every gun but those at the slot pushes: it is thrown toward the slot.
            l.X.Speed += Mathf.Cos(at) * 4f; l.Y.Speed += Mathf.Sin(at) * 4f;
            AudioHub.I.Play(Sfx.Boom, 0.55f, 0.7f + 0.004f * l.Z);
            Juice.I.Shake(0.1f);
        }

        IEnumerator FromBridge()
        {
            Link l = NextBridge();
            if (l == null) yield break;
            Tower w = l.Tower;
            yield return AimedBurst(() => w.Seat.position, Halved ? 4 : 3, 0.17f, 16f, () => !w.Part.Alive || l.Z < 12f);
        }

        protected override IEnumerator Round()
        {
            if (!cast && AnyPartAlive) yield return Pass();
            else
            {
                if (!cast) yield return CastOff();
                yield return Burn();
            }
        }

        IEnumerator Pass()
        {
            wanted = Slide;
            yield return Wait(0.7f);
            while (links[Last].Z > 30f && Ahead())
            {
                // Hulls whose bridges are gone run by quickly; it checks itself for the next that still has one.
                wanted = Hurry;
                while (Ahead() && NextBridge() == null) yield return null;
                wanted = Halved ? Slide + 0.8f : Slide;
                yield return Broadside(Halved ? 7 : 6);
                if (!Ahead()) break;
                yield return FromBridge();
                yield return Wait(0.5f);
            }
            if (!AnyPartAlive) yield break;
            // The drive section leaves hunters behind it as it comes level.
            wanted = Hurry;
            while (links[Last].Z > 17f) yield return null;
            if (!AnyPartAlive) yield break;
            for (int i = 0, n = Halved ? 4 : 3; i < n; i++) { Seek(exit + (i - (n - 1) * 0.5f) * 1.1f, Hot); yield return Wait(0.35f); }
            while (links[Last].Z > Tunnel.CameraZ - 10f) yield return null;
            // About, and in again from the far end by another way.
            exit = Tunnel.Wrap(G.Player.Angle + Mathf.PI + Random.Range(-0.6f, 0.6f));
            head = 205f;
            Warn();
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.4f);
            while (head > 34f)
            {
                // As fast as it can still check itself from.
                wanted = Mathf.Min(72f, Mathf.Sqrt(Slide * Slide + 2f * 20f * Mathf.Max(0f, head - 40f)));
                yield return null;
            }
        }

        /// <summary>Nothing is steering it. The keel is blown behind the last deck, the ark runs on out of the fight, and the drive section comes in
        /// alone and turns about.</summary>
        IEnumerator CastOff()
        {
            Link l = links[Last];
            Warn();
            Vector3 joint = l.T.TransformPoint(P(0f, 0f, -Step * 0.5f));
            for (int i = 0; i < 4; i++)
            {
                joint = l.T.TransformPoint(P(0f, 0f, -Step * 0.5f));
                Vfx.I.Fireball(joint + Random.insideUnitSphere, 1.2f, Hot);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.8f + 0.1f * i);
                yield return Wait(0.12f);
            }
            Vfx.I.Fireball(joint, 3f, Hot);
            Effects.I.Debris(joint, new Color(0.35f, 0.38f, 0.44f), 14, 1f);
            Juice.I.Shake(0.6f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
            castFrom = l.T.position;
            castAft = l.T.forward;
            castFor = Mathf.Clamp((castFrom - CentrePos).magnitude / 22f, 2.4f, 4.6f);
            loose = 0f;
            cast = true;
            wanted = 42f;           // the rest of it, without that weight behind it
            yield return Wait(castFor);
            foreach (Link n in links) n.Lump.Solid = false;
            Body.Solid = true;
            CoreOpen = true;
            foreach (Skeleton.Hinge d in doors) d.Kick(160f);
            yield return Wait(0.4f);
        }

        /// <summary>Two arms of its drive fire swept round the ring, then its own guns, then hunters.</summary>
        IEnumerator Burn()
        {
            float turn = Random.value < 0.5f ? 1f : -1f, rate = turn * 1.05f, from = G.Player.Angle + Mathf.PI * 0.5f;
            const float warn = 1.2f, hold = 3.2f;
            wash = from;
            burning = true;
            Warn();
            LightFan a = Cone(from, 0.42f, rate, hold, Drive, warn);
            Cone(from + Mathf.PI, 0.42f, rate, hold, Drive, warn);
            for (float t = 0f; t < warn + hold; t += Time.deltaTime)
            {
                wash = from + rate * Mathf.Max(0f, t - warn);
                poise.Shift = Vector3.back * (0.5f * Mathf.Clamp01(t - warn));
                yield return null;
            }
            burning = false;
            poise.Shift = Vector3.zero;
            yield return Until(a);
            gap = G.Player.Angle;
            way = turn;
            for (int n = 0; n < 4; n++)
            {
                StartCoroutine(Fire(links[Last], gap = Tunnel.Wrap(gap + (n > 0 ? way * 0.55f : 0f))));
                yield return Wait(0.8f);
            }
            for (int i = -1; i <= 1; i += 2) Seek(G.Player.Angle + i * 1.4f, Hot);
            yield return Wait(1.6f);
        }

        /// <summary>The drive goes out. It turns bow-first again, every gun along it lit, and slides down past you after the rest.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = burning = false;
            Core.T.gameObject.SetActive(false);
            foreach (Skeleton.Hinge d in doors) { d.Limp = true; d.Droop = 70f; }
            if (!cast) { cast = true; castFrom = links[Last].T.position; loose = 99f; }
            if (links[Last - 1].Z < 0f)
            {
                // Down, this time; the hull itself keeps the way up it had.
                roll += Mathf.DeltaAngle(-90f, exit * Mathf.Rad2Deg);
                exit = -Mathf.PI * 0.5f;
            }
            Vector3 core = cage.position;
            Vfx.I.Fireball(core, 2.6f, Drive);
            poise.Kick(Vector3.forward * 3f, P(20f, 0f, 30f));
            StartCoroutine(Rupture(3.4f, 0.3f));
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { letGo = Tunnel.EaseInOut(t / 1.4f); yield return null; }
            letGo = 1f;
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.35f);
            float speed = 0f;
            for (float t = 0f; t < 6f && sternAlong > -34f; t += Time.deltaTime)
            {
                speed = Mathf.Min(22f, speed + 9f * Time.deltaTime);
                sternAlong -= speed * Time.deltaTime;
                roll += 14f * Time.deltaTime;
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Shake(1f);
            Juice.I.Flash(Color.Lerp(Drive, Color.white, 0.6f), 0.6f);
        }
    }
}
