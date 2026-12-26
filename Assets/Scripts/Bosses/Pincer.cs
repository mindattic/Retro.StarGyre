using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 98, THE LAST RING: a dark warship, one of the fleet's own hulls, lying across your way (RSG-T209). On each flank she carries a truss arm longer
    /// than herself, folded at the elbow, and on its hub four telescoping forearms, each with a toothed jaw. She measures you: a cold white line stands
    /// either side of the stretch of ring you are using and is pushed out as you move, and the jaws follow the lines. Then they draw back, gape, and come
    /// down on exactly that stretch. A roll breaks her aim and she starts again from where you land. Half gone, she sometimes shuts on everything but the
    /// stretch she measured, and strikes twice. The reactor, behind two layers of armour in her side, is bare for as long as she measures.
    /// </summary>
    public sealed class Pincer : KitBoss
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => BossCatalog.Add<Pincer>(98, "two arms of toothed jaws measure the stretch of ring you use and come down on exactly that");

        static readonly Color Gold = new Color(1f, 0.66f, 0.2f), Scan = new Color(0.82f, 0.93f, 1f), Alarm = new Color(1f, 0.16f, 0.08f);
        const int Blades = 4, All = Blades * 2;
        const float Mid = 17f;                          // how far before the ring she lies: depths below are from her middle
        const float Far = 11.2f;                        // how far out a jaw's hinge is when it is down
        const float Tooth = 5.5f;                       // from the hinge in across the ring
        internal const float Half = 0.24f, Inner = 0.7f, Outer = 1.42f;     // what a jaw covers of the ring once it is down
        const float Bone = 9.9f;                        // each of the two lengths of an arm
        const float Run = 4.6f;                       // each of the three lengths of a forearm
        const float Drawn = -0.35f, Hooked = 38f, Gape = -16f;     // how far it draws back; how a jaw hangs at rest and before the blow, in degrees
        const float Blow = 0.24f, Shuts = 0.5f, Lift = 0.8f;

        enum Do { Rest, Measure, Aim, Fan }

        /// <summary>One jaw, and the forearm that carries it.</summary>
        sealed class Blade
        {
            public int Side, K;
            public Transform Sleeve, Middle, Rod, Block, Jaw, Mouth;
            public Skeleton.Turret Gun;
            public Skeleton.Spring Angle, Reach, Hook, Jar;     // Reach: 0 held off, 1 down across the ring, under 0 drawn back
            public float Aim;
        }

        /// <summary>One of the two great arms: shoulder on her flank, elbow, and the hub its four forearms stand on.</summary>
        sealed class Limb { public Transform Shoulder, Upper, Lower, Hub; }

        readonly Blade[] blades = new Blade[All];
        readonly Limb[] limbs = new Limb[2];
        readonly Skeleton.Hinge[] visor = new Skeleton.Hinge[2];
        readonly Transform[] doors = new Transform[2];
        readonly MeshRenderer[] coils = new MeshRenderer[All];
        readonly SoftBeam[] lines = new SoftBeam[2];
        readonly Transform[] lineOn = new Transform[2];
        Transform frame, ship, hung, set, reactor, seat, eye, stock;
        Skeleton.Float poise;
        Skeleton.Spring doorway;
        Material shell, plate, steel, gold, dark, cold, hot;
        Do doing;
        float centre = -Mathf.PI * 0.5f, half = 0.35f, lined, turned, struck = float.MaxValue, strikeIn, spun, coilsLit;
        bool inverse, bright, rolling, dead;

        protected override float Uptime => 0.4f;
        protected override float Grade => 0.5f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3f;
            Body.Solid = true;
            shell = Skins.Of(Surface.Plate, new Color(0.15f, 0.16f, 0.185f), 2.2f, 0.05f);
            plate = Skins.Of(Surface.Plate, new Color(0.17f, 0.15f, 0.215f), 1.7f, 0.05f);
            steel = Skins.Of(Surface.Plate, new Color(0.085f, 0.09f, 0.105f), 0.9f, 0.04f);
            gold = Skins.Of(Surface.Plate, new Color(0.5f, 0.32f, 0.1f), 1.1f, 0.08f);
            dark = Look.Lit(new Color(0.012f, 0.012f, 0.016f));
            cold = Look.Lit(new Color(0.06f, 0.055f, 0.06f), 0.02f);
            hot = Look.Glow(Alarm, 2.4f);

            frame = Joint(Hull, "Frame", Vector3.zero);
            BuildShip();
            BuildReactor();
            for (int i = 0; i < 2; i++) BuildLimb(i);
            Transform mould = null;
            for (int i = 0; i < All; i++) BuildBlade(i, ref mould);
            // Amber from the disc overhead, and the cold of her own scanner from below.
            Transform sky = Joint(Hull, "Lamps", Vector3.zero);
            Rim.Light(sky, new Color(1f, 0.72f, 0.42f), P(3f, 13f, -6f), 2f);
            Rim.Light(sky, new Color(0.6f, 0.75f, 1f), P(-8f, -8f, -9f), 1.5f);
            Stand(0f);
        }

        /// <summary>The warship: a stock hull lying a third of the way across the lane, her bow to your right and near, so that the whole length of her is seen.</summary>
        void BuildShip()
        {
            ship = Joint(frame, "Ship", Vector3.zero);
            hung = Joint(ship, "Hung", Vector3.zero);
            poise = Bones.Hang(hung, 0.55f, 0.7f);
            poise.Breath = 0.1f; poise.Roll = 0.6f;
            set = Joint(hung, "Set", Set, P(-13f, 0f, 0f) + P(0f, -Across, 0f));
            if (Kitbash.Real && Fleet.Make(set, "VoidWhale", 6, Livery.Grey, 27f, 1.6f) is Transform t)
            {
                stock = t;
                t.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                Bit(set, "Hull", Foundry.Hull("pin hull", Rib(-11.4f, 2.6f, 2.4f, 0.8f, -1f), Rib(-9.5f, 5f, 4.8f, 1.2f, -0.6f), Rib(-3f, 5.4f, 5.6f, 1.3f), Rib(5f, 6.8f, 6f, 1.5f), Rib(11f, 6f, 5f, 1.3f)), shell);
                Bit(set, "Deckhouse", Foundry.Hull("pin deckhouse", Rib(-2.4f, 2f, 1.2f, 0.4f, 3.2f), Rib(-1f, 3f, 2.2f, 0.6f, 3.4f), Rib(2f, 2.6f, 1.8f, 0.5f, 3.2f)), plate);
            }
            for (int s = -1; s <= 1; s += 2) Exhaust.Make(set, 0.7f, 5f, new Color(0.62f, 0.5f, 1f), P(s * 1.7f, 0.4f, 13.4f), Quaternion.Euler(0f, 180f, 0f));
        }

        const float Across = 34f;
        static readonly Vector3 Set = new Vector3(0.9f, -0.2f, 8.6f);

        /// <summary>The reactor: a long armoured casemate let into her side, turned to face down the lane. A visor in two leaves, then two sliding doors, and
        /// behind them a bank of fuel rods in clamps. The scanner hangs under it.</summary>
        void BuildReactor()
        {
            reactor = Joint(hung, "Casemate", P(0f, -0.2f, 2.4f));
            reactor.localScale = Vector3.one * 0.86f;
            Transform h = Joint(reactor, "Housing", Vector3.zero);
            Bit(h, "Roof", Foundry.Hull("pin roof", Rib(-1.5f, 4.4f, 0.5f, 0.16f, -0.1f), Rib(-1.1f, 5.6f, 0.9f, 0.28f), Rib(1.4f, 6.2f, 1.3f, 0.4f, 0.12f), Rib(4.4f, 5f, 1.4f, 0.4f, 0f)), shell, P(0f, 1.62f, 0f));
            Bit(h, "Floor", Foundry.Hull("pin floor", Rib(-1.4f, 4.8f, 0.5f, 0.16f, 0.1f), Rib(-1f, 5.8f, 0.8f, 0.26f), Rib(1.4f, 6.2f, 1.1f, 0.36f, -0.1f), Rib(4.4f, 5f, 1.2f, 0.36f)), shell, P(0f, -1.5f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(h, "Cheek", Foundry.Hull("pin cheek", Rib(-1.05f, 0.9f, 2f, 0.3f), Rib(-0.6f, 1.3f, 2.7f, 0.4f), Rib(1.8f, 1.7f, 2.9f, 0.5f), Rib(4.4f, 1.4f, 2.6f, 0.4f)), shell, P(s * 2.7f, 0.05f, 0f));
                Of("SpaceExcalibur_Armor_01", plate).Fill(0.4f, 2f, 2.6f).Mirror(s < 0).Put(h, P(s * 3.45f, 0.1f, 0.9f), P(0f, 180f, 0f));
                Bit(h, "Trunnion", Turned("pin trunnion", 12, -0.3f, 0f, -0.3f, 0.34f, 0.3f, 0.34f, 0.3f, 0f), steel, P(s * 2.55f, 1.05f, -1.02f), P(0f, 90f, 0f));
                Bit(h, "Lower trunnion", Turned("pin trunnion", 12, -0.3f, 0f, -0.3f, 0.34f, 0.3f, 0.34f, 0.3f, 0f), steel, P(s * 2.55f, -0.95f, -1.02f), P(0f, 90f, 0f));
                Works("VoidWhale_Parts_Pipe", 0.2f).Fill(0.26f, 0.26f, 3f).Put(h, P(s * 1.9f, 2.25f, 1.2f));
            }
            Works("HyperFalcon_Vents", 0.22f).Fill(1.6f, 0.3f, 1.1f).Put(h, P(0f, 2.3f, 0.7f));
            Bit(h, "Well", MeshKit.Box(P(4.4f, 2f, 0.1f)), dark, P(0f, 0.05f, 0.9f));
            Kitbash.Join(h);

            seat = Joint(reactor, "Reactor Seat", P(0f, 0.05f, 0.2f));
            Transform c = NewNode("Reactor");
            Mesh rod = Foundry.Rod("pin cell", 8, 0.13f, 0.13f, P(0f, -0.56f, 0f), P(0f, 0.56f, 0f));
            for (int k = 0; k < 7; k++) Lamp(c, rod, P((k - 3) * 0.5f, 0f, k % 2 * 0.16f));
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(c, "Clamp", Foundry.Hull("pin clamp", Rib(-0.3f, 3.6f, 0.26f, 0.06f), Rib(0.4f, 3.8f, 0.34f, 0.08f)), steel, P(0f, e * 0.72f, 0f));
                for (int k = 0; k < 6; k++) Bit(c, "Bolt", MeshKit.Box(P(0.14f, 0.2f, 0.3f)), shell, P((k - 2.5f) * 0.5f, e * 0.6f, -0.2f));
            }
            Bit(c, "Bus bar", MeshKit.Box(P(3.5f, 0.1f, 0.1f)), steel, P(0f, -0.12f, -0.24f), P(0f, 0f, 4f));
            Core = new Part { Name = "Reactor", T = c, Hp = 100, Max = 100, Color = Gold, Size = 2.6f };
            Ride(Core, seat);

            for (int i = 0; i < 2; i++)
            {
                float up = i == 0 ? 1f : -1f;
                // The inner doors part to either side, into the cheeks.
                Transform d = doors[i] = Joint(reactor, "Door", P(up * 0.98f, 0.05f, -0.35f)), dw = Joint(d, "Works", Vector3.zero);
                Bit(dw, "Leaf", Foundry.Hull("pin door", Rib(-0.1f, 1.8f, 1.72f, 0.06f), Rib(0.1f, 1.95f, 1.8f, 0.08f)), shell);
                for (int k = -1; k <= 1; k++) Bit(dw, "Rib", MeshKit.Box(P(1.7f, 0.14f, 0.12f)), steel, P(0f, k * 0.55f, -0.13f));
                Bit(dw, "Seam", MeshKit.Box(P(0.05f, 1.7f, 0.05f)), gold, P(up * -0.93f, 0f, -0.12f));
                Kitbash.Join(dw);
                // The visor: the upper leaf lapped over the lower.
                Transform v = Joint(reactor, "Visor", P(0f, i == 0 ? 1.05f : -0.95f, -1.02f)), vw = Joint(v, "Works", Vector3.zero);
                float deep = i == 0 ? 1.3f : 0.95f;
                Bit(vw, "Leaf", Foundry.Hull("pin visor" + i, Rib(-0.16f, 4.1f, deep - 0.24f, 0.1f, up * -0.5f * deep), Rib(0.04f, 4.5f, deep, 0.14f, up * -0.5f * deep)), plate, P(0f, 0f, i == 0 ? -0.16f : 0f));
                Bit(vw, "Course", Foundry.Hull("pin visor course" + i, Rib(-0.12f, 3f, deep * 0.44f, 0.08f, up * -0.36f * deep), Rib(0.04f, 3.3f, deep * 0.56f, 0.1f, up * -0.36f * deep)), shell, P(0f, 0f, i == 0 ? -0.36f : -0.2f));
                Bit(vw, "Lip", MeshKit.Box(P(3.9f, 0.05f, 0.07f)), gold, P(0f, up * -(deep - 0.12f), i == 0 ? -0.34f : -0.18f));
                for (int s = -1; s <= 1; s += 2) Bit(vw, "Lug", Foundry.Hull("pin lug", Rib(-0.34f, 0.3f, 0.36f, 0.08f), Rib(0.2f, 0.34f, 0.44f, 0.1f)), steel, P(s * 1.7f, 0f, -0.1f));
                Kitbash.Join(vw);
                visor[i] = Bones.Bend(v, P(up, 0f, 0f), -2f, 112f, 1.7f, 0.7f);
            }

            // The scanner: a slit between two jaws of its own, on a short yoke under the casemate, looking at you.
            Transform yoke = Joint(reactor, "Scanner Yoke", P(1.1f, -2.35f, -0.9f), P(0f, 180f, 0f));
            yoke.localScale = Vector3.one * 0.62f;
            Bit(yoke, "Stem", Foundry.Hull("pin stem", Rib(-1.4f, 0.7f, 0.5f, 0.12f, 0.7f), Rib(0f, 0.9f, 0.9f, 0.2f, 0.45f), Rib(0.3f, 0.6f, 0.6f, 0.15f, 0.4f)), shell);
            Transform mount = Joint(yoke, "Mount", P(0f, -0.2f, 0.2f)), head = Joint(mount, "Head", Vector3.zero);
            Bit(head, "Upper", Foundry.Hull("pin scan upper", Rib(-0.5f, 1.4f, 0.5f, 0.14f, 0.38f), Rib(0.5f, 1.9f, 0.46f, 0.14f, 0.4f), Rib(0.95f, 1.6f, 0.2f, 0.06f, 0.32f)), plate);
            Bit(head, "Lower", Foundry.Hull("pin scan lower", Rib(-0.5f, 1.4f, 0.5f, 0.14f, -0.38f), Rib(0.5f, 1.9f, 0.46f, 0.14f, -0.4f), Rib(0.95f, 1.6f, 0.2f, 0.06f, -0.32f)), shell);
            Bit(head, "Back", Foundry.Hull("pin scan back", Rib(-0.6f, 1.2f, 0.9f, 0.2f), Rib(0.1f, 1.3f, 0.6f, 0.1f)), steel);
            Kitbash.Join(head);
            Bit(head, "Slit", MeshKit.Box(P(1.3f, 0.12f, 0.1f)), Look.Glow(Scan, 1.3f), P(0f, 0f, 0.42f));
            eye = Joint(head, "Eye", P(0f, 0f, 1f));
            Bones.Gun(mount, head, 60f, 60f, 60f, 200f).Rest();
            for (int e = 0; e < 2; e++) lines[e] = new SoftBeam(lineOn[e] = Joint(Hull, "Measuring Line", Vector3.zero), Scan, 0);
        }

        // ---------------------------------------------------------------- the arms: a length's own +z is along it, +y its back

        void BuildLimb(int i)
        {
            float s = i == 0 ? 1f : -1f;
            var l = limbs[i] = new Limb();
            Transform root = Joint(hung, "Shoulder Block", i == 0 ? P(5.4f, 1f, 7.8f) : P(-4.8f, 0.8f, 9.4f)), rw = Joint(root, "Works", Vector3.zero);
            Bit(rw, "Bracket", Foundry.Hull("pin bracket", Rib(-1.6f, 2.2f, 1.9f, 0.4f), Rib(0f, 3f, 3f, 0.7f), Rib(2f, 2.4f, 2.4f, 0.6f)), shell, P(s * -1.1f, 0f, 0f), P(0f, 0f, 0f));
            Bit(rw, "Drum", Turned("pin shoulder drum", 16, -1.5f, 0f, -1.5f, 0.9f, -1.3f, 1.25f, -0.5f, 1.25f, -0.4f, 1.05f, 0.4f, 1.05f, 0.5f, 1.25f, 1.3f, 1.25f, 1.5f, 0.9f, 1.5f, 0f), steel, Vector3.zero, P(90f, 0f, 0f));
            Kitbash.Join(rw);
            l.Shoulder = root;

            l.Upper = Joint(frame, "Upper Arm", Vector3.zero);
            Transform u = Joint(l.Upper, "Works", Vector3.zero);
            Bit(u, "Truss", Truss("pin upper truss", Bone, 1.75f, 1.25f, 7, 0.2f), steel);
            Knuckle(u, 1.25f, 1f, shell);
            Bit(u, "Sleeve", Foundry.Hull("pin upper sleeve", Rib(1.3f, 1.9f, 1.9f, 0.4f), Rib(1.8f, 2.7f, 2.7f, 0.6f), Rib(4.6f, 2.5f, 2.5f, 0.55f), Rib(5f, 1.9f, 1.9f, 0.4f)), plate);
            Bit(u, "Sleeve band", Foundry.Hull("pin upper band", Rib(2.9f, 2.76f, 2.76f, 0.62f), Rib(3.3f, 2.74f, 2.74f, 0.62f)), shell);
            Bit(u, "Sleeve edge", Foundry.Hull("pin upper edge", Rib(4.56f, 2.58f, 2.58f, 0.58f), Rib(4.68f, 2.56f, 2.56f, 0.58f)), gold);
            Of("CraizanStar_Armor2", shell).Fill(1.9f, 0.4f, 2.6f).Put(u, P(0f, 1.4f, 3.1f), P(0f, 180f, 0f));
            Of("SpaceSphinx_ShieldPlate", plate).Fill(1.6f, 0.3f, 2f).Put(u, P(0f, 0.9f, 7f), P(-3f, 0f, 0f));
            Cables(u, "pin upper cable", 0.6f, Bone - 0.4f, -1.05f, 0.42f);
            Kitbash.Join(u);

            l.Lower = Joint(frame, "Lower Arm", Vector3.zero);
            Transform w = Joint(l.Lower, "Works", Vector3.zero);
            Bit(w, "Truss", Truss("pin lower truss", Bone, 1.3f, 0.95f, 8, 0.16f), steel);
            Bit(w, "Elbow", Turned("pin elbow", 14, -1.35f, 0f, -1.35f, 0.6f, -1.2f, 0.95f, -0.75f, 0.95f, -0.7f, 0.8f, 0.7f, 0.8f, 0.75f, 0.95f, 1.2f, 0.95f, 1.35f, 0.6f, 1.35f, 0f), shell, Vector3.zero, P(0f, 90f, 0f));
            Bit(w, "Collar", Foundry.Hull("pin lower collar", Rib(1.3f, 1.5f, 1.5f, 0.35f), Rib(1.6f, 1.95f, 1.95f, 0.45f), Rib(2.7f, 1.85f, 1.85f, 0.42f), Rib(2.95f, 1.4f, 1.4f, 0.3f)), shell);
            Bit(w, "Back plate", Foundry.Hull("pin lower back", Rib(3.4f, 1.1f, 0.3f, 0.1f, 0.85f), Rib(3.8f, 1.8f, 0.5f, 0.16f, 0.95f), Rib(6.6f, 1.5f, 0.46f, 0.15f, 0.85f), Rib(7.3f, 0.7f, 0.2f, 0.06f, 0.75f)), plate);
            Bit(w, "Back edge", MeshKit.Box(P(0.06f, 0.06f, 3f)), gold, P(0f, 1.2f, 5.2f), P(2f, 0f, 0f));
            Bit(w, "Wrist sleeve", Foundry.Hull("pin wrist", Rib(7.7f, 1.3f, 1.3f, 0.3f), Rib(8f, 1.6f, 1.6f, 0.4f), Rib(9.1f, 1.5f, 1.5f, 0.36f)), plate);
            Cables(w, "pin lower cable", 0.7f, Bone - 0.6f, -0.82f, 0.3f);
            Kitbash.Join(w);
            for (int e = -1; e <= 1; e += 2) Piston(Bones, l.Upper, P(e * 0.62f, -1.15f, 5.4f), l.Lower, P(e * 0.62f, -0.75f, 1.9f), 4.2f, 0.2f, shell, gold);

            l.Hub = Joint(frame, "Hub", Vector3.zero);
            Transform h = Joint(l.Hub, "Works", Vector3.zero);
            Bit(h, "Hub", Foundry.Hull("pin hub", Rib(-1.1f, 1.8f, 1.2f, 0.4f), Rib(-0.4f, 3f, 1.9f, 0.6f), Rib(0.5f, 3.4f, 1.7f, 0.55f), Rib(0.9f, 2.9f, 1f, 0.3f)), shell);
            Of("CraizanStar_Armor2", plate).Fill(2.6f, 0.4f, 1.8f).Put(h, P(0f, 1f, 0f), P(4f, 180f, 0f));
            for (int k = 0; k < Blades; k++) Bit(h, "Gimbal", Turned("pin gimbal", 10, -0.8f, 0f, -0.8f, 0.34f, -0.62f, 0.46f, 0.62f, 0.46f, 0.8f, 0.34f, 0.8f, 0f), steel, P(Seat(k), 0f, 0.8f), P(90f, 0f, 0f));
            Kitbash.Join(h);
        }

        /// <summary>Where on the hub a forearm stands.</summary>
        static float Seat(int k) => (k - (Blades - 1) * 0.5f) * 0.82f;

        /// <summary>A square lattice girder that narrows along its length: four corner tubes, a batten at every bay, diagonals turn about.</summary>
        static Mesh Truss(string key, float length, float from, float to, int bays, float thick) => MeshKit.Keep(key, () =>
        {
            var s = new Sculpt();
            Vector3 C(int k, float u) { float w = Mathf.Lerp(from, to, u) * 0.5f; return P((k == 0 || k == 3) ? -w : w, k < 2 ? -w : w, Mathf.Lerp(0.3f, length - 0.2f, u)); }
            for (int k = 0; k < 4; k++)
            {
                s.Beam(C(k, 0f), C(k, 1f), thick);
                for (int b = 0; b <= bays; b++)
                {
                    float u = b / (float)bays;
                    s.Beam(C(k, u), C((k + 1) % 4, u), thick * 0.7f);
                    if (b < bays) s.Beam(C(b % 2 == 0 ? k : (k + 1) % 4, u), C(b % 2 == 0 ? (k + 1) % 4 : k, u + 1f / bays), thick * 0.55f);
                }
            }
            return s.Done(key);
        });

        /// <summary>Three lines along an arm's inner side, sagging between their clamps.</summary>
        void Cables(Transform on, string key, float from, float to, float y, float wide)
        {
            for (int c = -1; c <= 1; c++)
            {
                const int spans = 4;
                var path = new Vector3[spans * 4 + 1];
                for (int i = 0; i < path.Length; i++) { float u = i / (float)(path.Length - 1), sag = Mathf.Sin(Mathf.Repeat(u * spans, 1f) * Mathf.PI); path[i] = P(c * wide, y - sag * (0.2f + 0.1f * c) + u * 0.25f, Mathf.Lerp(from, to, u)); }
                Bit(on, "Cable", Foundry.Rod(key + c, 6, c == 0 ? 0.12f : 0.085f, c == 0 ? 0.12f : 0.085f, path), c == 0 ? dark : steel);
            }
            for (int i = 0; i <= 4; i++) Bit(on, "Cable clamp", MeshKit.Box(P(wide * 2f + 0.4f, 0.26f, 0.2f)), shell, P(0f, y + 0.06f * i, Mathf.Lerp(from, to, i / 4f)));
        }

        void BuildBlade(int i, ref Transform mould)
        {
            var b = blades[i] = new Blade { Side = i < Blades ? 1 : -1, K = i % Blades };
            Transform t;
            if (mould == null) { t = mould = Joint(frame, "Forearm", Vector3.zero); BuildForearm(t); }
            else { t = Object.Instantiate(mould, frame, false); t.name = "Forearm"; }
            b.Sleeve = t.Find("Sleeve"); b.Middle = t.Find("Middle"); b.Rod = t.Find("Rod"); b.Block = t.Find("Block"); b.Jaw = b.Block.Find("Jaw");
            Transform mount = b.Block.Find("Gun Mount"), barrel = mount.Find("Barrel");
            b.Gun = Bones.Gun(mount, barrel, 80f, 70f, 70f, 170f);
            b.Mouth = barrel.Find("Muzzle");
            coils[i] = barrel.Find("Coil").GetComponent<MeshRenderer>();
            for (int e = -1; e <= 1; e += 2) Piston(Bones, b.Block, P(e * 0.95f, 0.75f, -1f), b.Jaw, P(e * 0.95f, 0.72f, 1.1f), 1.5f, 0.15f, shell, gold);
            b.Angle.At = b.Aim = RestAngle(b);
            b.Hook.At = Hooked;
        }

        /// <summary>The jaws of an arm lie one over another while they are held off.</summary>
        static float Lap(Blade b) => (b.K - 1.5f) * 0.75f + b.Side * 0.15f;

        void BuildForearm(Transform on)
        {
            // Three lengths, one in another, each lighter than the last.
            Transform a = Joint(on, "Sleeve", Vector3.zero);
            Bit(a, "Sleeve", Foundry.Hull("pin fore sleeve", Rib(0.2f, 0.6f, 0.7f, 0.14f), Rib(0.7f, 1.05f, 1.1f, 0.26f), Rib(3.9f, 0.95f, 1f, 0.24f), Rib(Run, 0.8f, 0.84f, 0.2f)), shell);
            Of("SpaceSphinx_ShieldPlate", plate).Fill(0.95f, 0.24f, 2.4f).Put(a, P(0f, 0.6f, 2.2f));
            Bit(a, "Mouth", Foundry.Hull("pin fore mouth", Rib(Run - 0.3f, 1.12f, 1.14f, 0.28f), Rib(Run, 1.12f, 1.14f, 0.28f)), steel);
            for (int s = -1; s <= 1; s += 2) Works("VoidWhale_Parts_Pipe", 0.18f).Fill(0.15f, 0.15f, 3.4f).Put(a, P(s * 0.58f, -0.2f, 2.4f));
            Kitbash.Join(a);
            Transform m = Joint(on, "Middle", Vector3.zero);
            Bit(m, "Lattice", Truss("pin fore truss", Run, 0.66f, 0.62f, 5, 0.11f), steel);
            Bit(m, "Core", MeshKit.Box(P(0.34f, 0.34f, Run - 0.4f)), shell, P(0f, 0f, Run * 0.5f));
            Bit(m, "Mouth", Foundry.Hull("pin fore mouth 2", Rib(Run - 0.25f, 0.84f, 0.84f, 0.2f), Rib(Run, 0.84f, 0.84f, 0.2f)), plate);
            Kitbash.Join(m);
            Transform r = Joint(on, "Rod", Vector3.zero);
            Bit(r, "Rod", Foundry.Rod("pin fore rod", 8, 0.2f, 0.2f, Vector3.zero, P(0f, 0f, Run)), steel);
            Bit(r, "Rack", MeshKit.Box(P(0.12f, 0.1f, Run - 0.4f)), shell, P(0f, 0.22f, Run * 0.5f));
            Kitbash.Join(r);

            // The block at its end: +z toward you, +y outward.
            Transform k = Joint(on, "Block", Vector3.zero), kw = Joint(k, "Works", Vector3.zero);
            Bit(kw, "Block", Foundry.Hull("pin block", Rib(-1.5f, 1f, 0.9f, 0.22f), Rib(-1f, 1.7f, 1.5f, 0.4f), Rib(-0.1f, 1.8f, 1.5f, 0.4f), Rib(0.35f, 1.3f, 1f, 0.26f)), shell);
            for (int s = -1; s <= 1; s += 2) Bit(kw, "Cheek", Foundry.Hull("pin block cheek", Rib(-0.9f, 0.34f, 1f, 0.1f), Rib(0f, 0.4f, 1.5f, 0.14f), Rib(0.55f, 0.34f, 0.9f, 0.1f)), steel, P(s * 1.05f, 0f, 0f));
            Bit(kw, "Hinge", Turned("pin jaw hinge", 14, -1.5f, 0f, -1.5f, 0.36f, -1.35f, 0.56f, 1.35f, 0.56f, 1.5f, 0.36f, 1.5f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(kw);

            Transform j = Joint(k, "Jaw", Vector3.zero), t = Joint(j, "Tooth", Vector3.zero);
            Bit(t, "Tooth", ToothMesh(), shell);
            Bit(t, "Edges", SawMesh(), steel);
            Bit(t, "Edge lines", LineMesh(), gold);
            Bit(t, "Palate", PalateMesh(), steel);
            // Armour in three courses down its back, and three tines that run out past them.
            Bit(t, "Course", Foundry.Hull("pin course 0", Rib(0.5f, 2.2f, 0.3f, 0.1f, 0.5f), Rib(0.8f, 3.3f, 0.5f, 0.16f, 0.46f), Rib(2f, 3f, 0.5f, 0.16f, 0.42f), Rib(2.2f, 2.4f, 0.3f, 0.1f, 0.4f)), plate);
            Bit(t, "Course", Foundry.Hull("pin course 1", Rib(2.1f, 2.4f, 0.3f, 0.1f, 0.4f), Rib(2.3f, 2.7f, 0.44f, 0.14f, 0.36f), Rib(3.3f, 2.4f, 0.42f, 0.14f, 0.3f), Rib(3.5f, 1.9f, 0.26f, 0.08f, 0.3f)), plate);
            Bit(t, "Course", Foundry.Hull("pin course 2", Rib(3.4f, 1.8f, 0.26f, 0.08f, 0.28f), Rib(3.6f, 2f, 0.36f, 0.12f, 0.24f), Rib(4.5f, 1.7f, 0.32f, 0.1f, 0.16f), Rib(4.7f, 1.2f, 0.18f, 0.06f, 0.14f)), shell);
            for (int s = -1; s <= 1; s++) Bit(t, "Tine", Foundry.Rod("pin tine" + s, 7, s == 0 ? 0.26f : 0.2f, 0f, P(s * 0.7f, 0.62f, 0.2f), P(s * 1.05f, 0.72f, 1.9f), P(s * 0.92f, 0.5f, 3.8f), P(s * 0.72f, 0.05f, Tooth + (s == 0 ? 0.25f : 0.05f))), steel);
            for (int s = -1; s <= 1; s += 2) Bit(t, "Horn", Foundry.Hull("pin horn", Rib(-0.2f, 0.3f, 0.9f, 0.1f, 0.2f), Rib(1.3f, 0.34f, 0.7f, 0.1f, 0.4f)), shell, P(s * 0.95f, 0f, 0f));
            Kitbash.Join(t);

            // A gun on the inner side.
            Transform g0 = Joint(k, "Gun Mount", P(0f, -1.15f, -0.6f)), g = Joint(g0, "Barrel", Vector3.zero), gs = Joint(g, "Works", Vector3.zero);
            Bit(g0, "Ring", Turned("pin gun ring", 12, -0.5f, 0.42f, 0f, 0.46f, 0.12f, 0.34f, 0.12f, 0f), steel, Vector3.zero, P(90f, 0f, 0f));
            Bit(gs, "Breech", Foundry.Hull("pin breech", Rib(-0.5f, 0.5f, 0.42f, 0.1f), Rib(0.1f, 0.66f, 0.54f, 0.14f), Rib(0.5f, 0.42f, 0.36f, 0.08f)), shell);
            Bit(gs, "Tube", Turned("pin tube", 9, 0.4f, 0.15f, 1.5f, 0.12f, 1.5f, 0.19f, 1.85f, 0.17f, 1.85f, 0.1f, 1.5f, 0f), steel);
            Kitbash.Join(gs);
            Bit(g, "Coil", Turned("pin coil", 9, 0.75f, 0.14f, 0.78f, 0.22f, 0.98f, 0.22f, 1.02f, 0.13f), cold);
            Joint(g, "Muzzle", P(0f, 0f, 1.9f));
        }

        /// <summary>How wide a jaw's share of the ring is, this far down it from the hinge.</summary>
        static float Wide(float z) => 2f * Half * (Far - z);

        static Mesh ToothMesh() => Foundry.Hull("pin tooth", Rib(-0.2f, 1.5f, 0.7f, 0.2f), Rib(0.3f, Wide(0.3f) * 0.76f, 0.86f, 0.3f), Rib(2f, Wide(2f) * 0.8f, 0.8f, 0.3f), Rib(4f, Wide(4f) * 0.8f, 0.6f, 0.24f), Rib(5.1f, Wide(5.1f) * 0.74f, 0.34f, 0.14f), Rib(Tooth, Wide(Tooth) * 0.5f, 0.12f, 0.05f));

        /// <summary>Teeth down both sides, raked toward the tip, out to the full width.</summary>
        static Mesh SawMesh() => MeshKit.Keep("pin saw", () =>
        {
            var s = new Sculpt();
            const int teeth = 6;
            for (int e = -1; e <= 1; e += 2)
                for (int k = 0; k < teeth; k++)
                {
                    float z0 = 0.35f + 4.9f * k / teeth, z1 = 0.35f + 4.9f * (k + 1f) / teeth, zp = Mathf.Lerp(z0, z1, 0.8f), thick = Mathf.Lerp(0.3f, 0.12f, k / (teeth - 1f));
                    Vector3 a = P(e * Wide(z0) * 0.36f, 0f, z0), b = P(e * Wide(z1) * 0.36f, 0f, z1), tip = P(e * Wide(zp) * 0.5f, 0f, zp), up = Vector3.up * thick;
                    Vector3 mid = (a + b + tip) / 3f;
                    s.Face(a + up, b + up, tip, tip, Vector3.up).Face(a - up, b - up, tip, tip, Vector3.down);
                    s.Face(a + up, a - up, tip, tip, a - mid).Face(b + up, b - up, tip, tip, b - mid);
                }
            return s.Done("pin saw");
        });

        /// <summary>Its inner face, which you see as it gapes: a keel, ribs, and rows of teeth between them.</summary>
        static Mesh PalateMesh() => MeshKit.Keep("pin palate", () =>
        {
            var s = new Sculpt();
            s.Beam(P(0f, -0.42f, 0.4f), P(0f, -0.14f, 5f), 0.3f);
            for (int k = 0; k < 5; k++)
            {
                float z = 0.8f + 0.95f * k, deep = -Mathf.Lerp(0.44f, 0.17f, k / 4f), w = Wide(z) * 0.36f;
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Beam(P(e * 0.1f, deep, z), P(e * w, deep + 0.08f, z + 0.3f), 0.16f);
                    for (int n = 1; n <= 3; n++)
                    {
                        // A tooth: four faces to a point, leaning back toward the hinge.
                        Vector3 c = P(e * w * (n / 3.4f), deep, z + 0.09f * n), tip = c + P(0f, -0.42f, -0.2f);
                        float h = 0.17f;
                        Vector3 a0 = c + P(-h, 0f, -h), a1 = c + P(h, 0f, -h), a2 = c + P(h, 0f, h), a3 = c + P(-h, 0f, h);
                        s.Face(a0, a1, tip, tip, Vector3.back).Face(a1, a2, tip, tip, Vector3.right).Face(a2, a3, tip, tip, Vector3.forward).Face(a3, a0, tip, tip, Vector3.left);
                    }
                }
            }
            return s.Done("pin palate");
        });

        static Mesh LineMesh() => MeshKit.Keep("pin edge lines", () =>
        {
            var s = new Sculpt();
            for (int e = -1; e <= 1; e += 2) s.Beam(P(e * Wide(0.5f) * 0.37f, 0.3f, 0.5f), P(e * Wide(4.9f) * 0.375f, 0.17f, 4.9f), 0.07f);
            return s.Done("pin edge lines");
        });

        // ---------------------------------------------------------------- how it moves

        float RestAngle(Blade b) => centre + b.Side * (Mathf.PI * 0.5f + (b.K - 1.5f) * 0.16f);

        /// <summary>Where this jaw comes down, measured from the middle of the stretch.</summary>
        static float Lands(int k, float half, bool inverse)
        {
            float from = inverse ? half + Half : 0.2f, to = inverse ? Mathf.PI - 0.2f : Mathf.Max(half - 0.1f, 0.34f);
            return Mathf.Lerp(from, to, k / (Blades - 1f));
        }

        protected override void Pose(float dt)
        {
            dead = State != St.Fight && State != St.Intro;
            if (!bright && FightTime > 0.05f) { bright = true; if (stock != null) Brighten(stock, new Color(1.5f, 1.42f, 1.7f), 1.6f); }       // the entrance clears it
            struck += dt; coilsLit -= dt;
            if (strikeIn > 0f && (strikeIn -= dt) <= 0f) struck = 0f;
            // She rolls after the stretch she means, late and heavily.
            turned = Mathf.LerpAngle(turned, centre * Mathf.Rad2Deg + 90f, 1f - Mathf.Exp(-1.1f * dt));
            ship.localRotation = Quaternion.Euler(0f, 0f, turned);
            poise.Shift = doing == Do.Aim ? Vector3.forward * 1.1f : struck < Shuts ? Vector3.back * 0.9f : Vector3.zero;
            if (!dead) Stand(dt);
            foreach (Skeleton.Hinge v in visor) if (!v.Limp) v.Aim = CoreOpen ? 104f : 0f;
            // The doors after the visor; shut again before it.
            doorway.Tick(CoreOpen && visor[0].Angle > 40f || dead ? 1f : 0f, 1.7f, 0.9f, dt);
            for (int i = 0; i < 2; i++) doors[i].localPosition = P((i == 0 ? 1f : -1f) * (0.98f + 1.72f * doorway.At), 0.05f, -0.35f);
            for (int i = 0; i < All; i++)
            {
                Material m = coilsLit > 0f && !dead ? hot : cold;
                if (coils[i].sharedMaterial != m) coils[i].sharedMaterial = m;
            }
            Lines(dt);
        }

        /// <summary>Every jaw to where it should be. The blow itself is by the clock, so it lands on the instant it was warned of.</summary>
        void Stand(float dt)
        {
            foreach (Blade b in blades)
            {
                float reach = 0f, hook = Hooked + (b.K - 1.5f) * 4f;
                bool down = struck < Shuts + Lift;
                switch (doing)
                {
                    case Do.Rest: b.Aim = RestAngle(b); break;
                    case Do.Measure: b.Aim = centre + b.Side * (half + Half + 0.06f + b.K * 0.17f); hook = 30f + b.K * 5f; break;
                    case Do.Aim: b.Aim = centre + b.Side * Lands(b.K, half, inverse); reach = Drawn; hook = Gape; break;
                    case Do.Fan: b.Aim = spun + (b.Side > 0 ? b.K + 0.5f : -b.K - 0.5f) * Mathf.PI * 0.25f; hook = 12f; break;
                }
                if (strikeIn <= Blow && strikeIn > 0f)
                {
                    float u = 1f - strikeIn / Blow;
                    b.Reach.At = Mathf.Lerp(Drawn, 1f, u * u);
                    b.Hook.At = Mathf.Lerp(Gape, 90f, u * u * u);
                    b.Reach.Speed = b.Hook.Speed = 0f;
                }
                else if (struck < Shuts)
                {
                    // Down, ringing on its stop.
                    b.Reach.At = 1f;
                    b.Hook.At = 90f + 1.3f * Mathf.Exp(-struck * 9f) * Mathf.Sin(struck * 44f + b.K);
                }
                else if (down)
                {
                    // Up again, the outer jaws first.
                    float u = Mathf.Clamp01((struck - Shuts - (Blades - 1 - b.K) * 0.05f) / (Lift - 0.15f));
                    b.Reach.At = 1f - Tunnel.EaseInOut(u);
                    b.Hook.At = Mathf.Lerp(90f, hook, Tunnel.EaseInOut(u * 0.9f));
                    b.Reach.Speed = b.Hook.Speed = 0f;
                }
                else { b.Reach.Tick(reach, 1.7f, 0.85f, dt); b.Hook.Tick(hook, 1.9f, 0.8f, dt); }
                // They do not turn while they are down in the ring.
                if (struck > Shuts + 0.3f && (strikeIn > Blow || strikeIn <= 0f))
                    b.Angle.Tick(b.Angle.At + Tunnel.Delta(b.Angle.At, b.Aim), doing == Do.Aim ? 2.3f : 1.2f, 0.95f, dt);
                b.Jar.Tick(0f, 2.6f, 0.5f, dt);
                b.Gun.Track(State == St.Fight ? G.Player.Position : b.Block.position + Vector3.back * 30f);
            }
            PlaceAll();
        }

        void PlaceAll() { for (int i = 0; i < 2; i++) Place(i); }

        /// <summary>Jaws first, each where its reach and angle put it; then the hub behind the four of them, the arm to the hub, and the forearms between.</summary>
        void Place(int side)
        {
            Limb l = limbs[side];
            int first = side * Blades;
            float mean = 0f, reach = 0f, spread = 0f, from = blades[first].Angle.At;
            for (int k = 0; k < Blades; k++) { mean += Tunnel.Delta(from, blades[first + k].Angle.At) / Blades; reach += blades[first + k].Reach.At / Blades; }
            for (int k = 0; k < Blades; k++) spread = Mathf.Max(spread, Mathf.Abs(Tunnel.Delta(from + mean, blades[first + k].Angle.At)));
            mean += from;

            float down = Mathf.Clamp01(reach), back = Mathf.Max(0f, -reach);
            float wide = Mathf.InverseLerp(0.45f, 1.1f, spread) * (1f - down);
            Vector3 hub = Forge.Polar(mean, Mathf.Lerp(8.5f, 10f, down) - 3f * wide + 3f * back, Mathf.Lerp(2f, -8f, down) + 8f * back);
            Vector3 root = frame.InverseTransformPoint(l.Shoulder.position), way = hub - root;
            float far = way.magnitude, most = Bone * 1.97f;
            if (far > most) { hub = root + way * (most / far); far = most; }
            way = (hub - root) / Mathf.Max(0.01f, far);
            // The elbow stands up over her back, outward and away from you.
            Vector3 off = Forge.Polar(turned * Mathf.Deg2Rad + Mathf.PI * 0.5f, 1f, 0.5f) + Forge.Polar(mean, 0.55f, 0f);
            off = (off - way * Vector3.Dot(off, way)).normalized;
            Vector3 elbow = root + way * (far * 0.5f) + off * Mathf.Sqrt(Mathf.Max(0.01f, Bone * Bone - far * far * 0.25f));
            l.Upper.localPosition = root; l.Upper.localRotation = Quaternion.LookRotation(elbow - root, off);
            l.Lower.localPosition = elbow; l.Lower.localRotation = Quaternion.LookRotation(hub - elbow, off);

            Vector3 middle = Vector3.zero, r = Forge.Polar(mean, 1f, 0f);
            for (int k = 0; k < Blades; k++)
            {
                Blade b = blades[first + k];
                float p = b.Reach.At, a = b.Angle.At, on = Mathf.Clamp01(p);
                Vector3 at = Forge.Polar(a, Mathf.Lerp(11.6f, Far, on) + 1.3f * Mathf.Sin(on * Mathf.PI) + 3f * Mathf.Max(0f, -p), Mathf.Lerp(13f, 0f, on) - Mid + 8f * Mathf.Max(0f, -p) + Lap(b) * (1f - 0.75f * on));
                b.Block.localPosition = at;
                b.Block.localRotation = Quaternion.LookRotation(Vector3.back, Forge.Polar(a, 1f, 0f));
                b.Jaw.localRotation = Quaternion.Euler(b.Hook.At + b.Jar.At, 0f, 0f);
                middle += at / Blades;
            }
            l.Hub.localPosition = hub;
            Quaternion turn = l.Hub.localRotation = Quaternion.LookRotation(middle - hub, r);
            for (int k = 0; k < Blades; k++)
            {
                Blade b = blades[first + k];
                // Each on the seat nearest its own jaw, so that no two cross.
                float order = Vector3.Dot(turn * Vector3.right, Forge.Polar(mean + 0.1f, 1f, 0f) - r) >= 0f ? 1f : -1f;
                Vector3 foot = hub + turn * P(Seat(b.K) * order * b.Side, 0f, 0.8f), to = b.Block.localPosition + Vector3.forward * 1.1f, along = to - foot;
                float length = along.magnitude;
                Quaternion q = Quaternion.LookRotation(along, r);
                b.Sleeve.localPosition = foot; b.Sleeve.localRotation = q;
                b.Rod.localPosition = foot + along * (Mathf.Max(0f, length - Run) / length); b.Rod.localRotation = q;
                b.Middle.localPosition = foot + along * (Mathf.Max(0f, length - Run) * 0.5f / length); b.Middle.localRotation = q;
            }
        }

        /// <summary>The two measuring lines, from the slit to just outside the ring. They are only light.</summary>
        void Lines(float dt)
        {
            lined = Mathf.MoveTowards(lined, doing == Do.Measure && State == St.Fight ? 1f : 0f, dt * 3.5f);
            for (int e = 0; e < 2; e++)
            {
                if (lineOn[e].gameObject.activeSelf != lined > 0f) lineOn[e].gameObject.SetActive(lined > 0f);
                if (lined <= 0f) continue;
                Vector3 from = eye.position, to = Tunnel.Ring(centre + (e == 0 ? half : -half)) * 1.3f;
                lines[e].Show(from, Vector3.Lerp(from + Vector3.back * 0.1f, to, Tunnel.EaseInOut(lined)), to, 0.06f, 0f, 0f, 1f);
            }
        }

        protected override void OnHurt(float share)
        {
            foreach (Blade b in blades) b.Jar.Speed += Random.Range(-1f, 1f) * share * 160f;
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.Ping, 0.4f, 0.55f); }

        protected override void OnHalved()
        {
            Juice.I.Shake(0.5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.6f);
            Vfx.I.Fireball(reactor.TransformPoint(P(2.6f, 1.2f, -0.8f)), 1.6f, Gold);
            foreach (Blade b in blades) b.Jar.Speed += Random.Range(-1f, 1f) * 120f;
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator Round()
        {
            yield return Measure(Halved ? 2.7f : 3.3f);
            yield return Shut(Halved && Random.value < 0.5f);
            if (Halved)
            {
                yield return Measure(1.5f);
                yield return Shut(!inverse);
            }
            yield return Volley(Halved ? 5 : 4);
        }

        /// <summary>The stretch of ring you use, from one end to the other, for so long. If it grows past what the jaws can hold it lets go of
        /// the end you left. A roll loses you, and it begins again where you land.</summary>
        IEnumerator Measure(float seconds)
        {
            const float least = 0.35f, most = 1.25f;
            float from = G.Player.Angle, off = 0f, lo = -least, hi = least, was = from, shot = 0.9f;
            int gun = 0;
            centre = from; half = least;
            doing = Do.Measure;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.Ping, 0.5f, 1.5f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                PlayerShip me = G.Player;
                if (me.Rolling || !me.Alive) rolling = true;
                else
                {
                    if (rolling) { rolling = false; from = was = me.Angle; off = 0f; lo = -least; hi = least; AudioHub.I.Play(Sfx.Ping, 0.5f, 1.8f); }
                    off += Tunnel.Delta(was, me.Angle);
                    was = me.Angle;
                    if (off > hi) { hi = off; lo = Mathf.Max(lo, hi - most * 2f); }
                    if (off < lo) { lo = off; hi = Mathf.Min(hi, lo + most * 2f); }
                    centre = Tunnel.Wrap(from + (lo + hi) * 0.5f);
                    half = (hi - lo) * 0.5f;
                }
                shot -= Time.deltaTime;
                if (shot < 0.45f && coilsLit < 0f && shot > 0.35f) coilsLit = 0.45f;
                if (shot <= 0f && t < seconds - 0.3f)
                {
                    // One gun from each arm in turn, at where you are.
                    shot = Halved ? 0.75f : 0.95f;
                    Shoot(blades[gun % 2 * Blades + gun / 2 % Blades], me.Angle);
                    gun++;
                }
                yield return null;
            }
        }

        void Shoot(Blade b, float at)
        {
            G.Shots.FireEnemy(b.Mouth.position, at, 16f, 1f);
            b.Gun.Fire(0.4f);
            Vfx.I.Wake(b.Mouth.position, new Color(1f, 0.45f, 0.2f), 1.3f);
            AudioHub.I.Play(Sfx.Hit, 0.35f, 1.4f);
        }

        /// <summary>The jaws draw back and gape; the stretch they are going to shut on blinks; they come down on it and stay a moment.</summary>
        IEnumerator Shut(bool allBut)
        {
            inverse = allBut;
            // With everything else shut, what is left must have room in it.
            if (inverse) half = Mathf.Max(half, 0.62f);
            const float warn = 1.15f;
            doing = Do.Aim;
            Warn();
            var at = new float[All];
            for (int i = 0; i < All; i++) at[i] = Tunnel.Wrap(centre + blades[i].Side * Lands(blades[i].K, half, inverse));
            JawStrike strike = JawStrike.Create(G.HazardRoot, at, centre, inverse ? half : -(Lands(Blades - 1, half, false) + Half), warn, Shuts, this);
            G.AddHazard(strike);
            strikeIn = warn;
            while (strikeIn > 0.32f) yield return null;
            CoreOpen = false;
            while (strikeIn > 0f) yield return null;
            foreach (Blade b in blades)
            {
                b.Jar.Speed += b.K % 2 == 0 ? 60f : -60f;
                Effects.I.Sparks(Tunnel.Ring(b.Angle.At + b.Side * 0.1f), Gold, 3);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.5f);
            Juice.I.Shake(0.55f);
            yield return Wait(Shuts + 0.25f);
            doing = Do.Rest;
            yield return Wait(Lift - 0.25f);
        }

        internal bool Fighting => State == St.Fight;

        /// <summary>All eight jaws spread like spokes and turning; every gun fires straight down its own spoke, together.</summary>
        IEnumerator Volley(int times)
        {
            float way = Random.value < 0.5f ? 1f : -1f, every = Halved ? 0.8f : 0.9f;
            spun = centre;
            doing = Do.Fan;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { spun += way * 0.3f * Time.deltaTime; yield return null; }
            for (int n = 0; n < times; n++)
            {
                coilsLit = 0.5f;
                for (float t = 0f; t < every; t += Time.deltaTime) { spun += way * 0.42f * Time.deltaTime; yield return null; }
                foreach (Blade b in blades)
                {
                    Vector3 from = b.Mouth.position;
                    float a = b.Angle.At;
                    if (Halved) { G.Shots.FireEnemy(from, a - 0.1f, 15f, 1f); G.Shots.FireEnemy(from, a + 0.1f, 15f, 1f); }
                    else G.Shots.FireEnemy(from, a, 15f, 1f);
                    b.Gun.Fire(0.45f);
                    Vfx.I.Wake(from, new Color(1f, 0.45f, 0.2f), 1.2f);
                }
                AudioHub.I.Play(Sfx.Boom, 0.45f, 1.1f);
            }
            centre = Tunnel.Wrap(spun);
            doing = Do.Rest;
            yield return Wait(0.8f);
        }

        // ---------------------------------------------------------------- how it ends

        /// <summary>One arm is driven back past its stop, then the other; the reactor bursts between them. She falls away up into the hole with her jaws
        /// open, and the white ship comes up beside you.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            doing = Do.Rest;
            struck = float.MaxValue; strikeIn = 0f;
            var from = new float[All]; var turn = new float[All]; var hook = new float[All];
            for (int i = 0; i < All; i++) { from[i] = blades[i].Reach.At; turn[i] = blades[i].Angle.At; hook[i] = blades[i].Hook.At; }
            float open = turned * Mathf.Deg2Rad - Mathf.PI * 0.5f;
            for (int arm = 0; arm < 2; arm++)
            {
                Vector3 joint = limbs[arm].Shoulder.position;
                Vfx.I.Fireball(joint, 1.7f, Gold);
                AudioHub.I.Play(Sfx.Boom, 0.8f, 0.6f);
                Juice.I.Shake(0.4f);
                for (float t = 0f; t < 0.55f; t += Time.deltaTime)
                {
                    float u = Mathf.Clamp01(t / 0.45f);
                    Wrench(arm, from, turn, hook, open, u * u);
                    yield return null;
                }
                Wrench(arm, from, turn, hook, open, 1f);
                Effects.I.Debris(joint, new Color(0.4f, 0.36f, 0.4f), 9, 0.9f);
                Effects.I.Sparks(limbs[arm].Lower.position, Gold, 6);
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.45f);
            }
            Vector3 heart = seat.position;
            Vfx.I.Fireball(heart, 3.4f, Gold);
            Effects.I.Debris(heart, new Color(0.45f, 0.4f, 0.45f), 16, 1.1f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.9f);
            Juice.I.Flash(Color.Lerp(Gold, Color.white, 0.5f), 0.5f);
            // Her visor goes, both leaves.
            Bones.Shed(visor[0].T, P(1.5f, 6f, -7f), 3f);
            Bones.Shed(visor[1].T, P(-1f, -5f, -8f), 3f);
            Core.T.gameObject.SetActive(false);
            eye.parent.Find("Slit").gameObject.SetActive(false);
            foreach (Blade b in blades) b.Gun.Limp = true;
            yield return Wait(0.5f);

            Alongside.Come(G);
            Vector3 start = frame.localPosition, end = P(0f, 34f, 210f);
            for (float t = 0f; t < 8f; t += Time.deltaTime)
            {
                // Slowly at first, then the hole has her.
                float u = Mathf.Clamp01(t / 8f), k = u * u * (0.35f + 0.65f * u);
                frame.localPosition = Vector3.Lerp(start, end, k);
                frame.localRotation = Quaternion.Euler(-26f * k, 0f, 34f * u * u);
                if (t < 2.4f && Random.value < 2.2f * Time.deltaTime) Vfx.I.Fireball(seat.position + Random.insideUnitSphere * 2f, 0.9f, Gold);
                yield return null;
            }
        }

        /// <summary>One arm's jaws on their way back past the stop.</summary>
        void Wrench(int arm, float[] from, float[] turn, float[] hook, float open, float k)
        {
            for (int i = arm * Blades; i < (arm + 1) * Blades; i++)
            {
                Blade b = blades[i];
                float to = open + b.Side * (Mathf.PI * 0.5f + (b.K - 1.5f) * 0.24f);
                b.Reach.At = Mathf.Lerp(from[i], -0.75f - b.K * 0.05f, k);
                b.Hook.At = Mathf.Lerp(hook[i], -62f - b.K * 9f, k);
                b.Angle.At = turn[i] + Tunnel.Delta(turn[i], to) * k;
            }
            Place(arm);
        }
    }

    /// <summary>
    /// Where the Pincer's teeth come down (RSG-T209): eight slices of the ring, solid for as long as they lie across it. It draws only the warning; the
    /// teeth are the boss's own.
    /// </summary>
    public sealed class JawStrike : Standing
    {
        float[] at;
        Pincer boss;
        MeshRenderer[] marks;

        /// <summary>reach: below 0, the stretch either side of centre that will be shut; above 0, the stretch that will be left.</summary>
        public static JawStrike Create(Transform parent, float[] at, float centre, float reach, float warn, float hold, Pincer boss)
        {
            JawStrike j = New<JawStrike>(parent, "Jaw Strike", warn, hold, true);
            j.at = at; j.boss = boss;
            float half = reach < 0f ? -reach : Mathf.PI - reach, mid = reach < 0f ? centre : centre + Mathf.PI;
            // In lengths, like the blades.
            const int lengths = 8;
            j.marks = new MeshRenderer[lengths];
            for (int i = 0; i < lengths; i++) j.marks[i] = Mark(j.transform, mid + half * ((i + 0.5f) * 2f / lengths - 1f), half / lengths * 0.9f);
            return j;
        }

        protected override bool Covers(Vector2 p, float hull, float when)
        {
            float r = p.magnitude;
            if (r < Pincer.Inner - hull || r > Pincer.Outer + hull) return false;
            float a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            foreach (float b in at) if (Mathf.Abs(Tunnel.Delta(b, a)) < Pincer.Half + wide) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            if (boss == null || !boss.Fighting) { Remove(); return; }
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
        }
    }
}
