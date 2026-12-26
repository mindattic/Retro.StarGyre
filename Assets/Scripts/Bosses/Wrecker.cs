using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 30 (RSG-T46, rebuilt in RSG-T204): a war machine built round a dead battleship. Round her bow turns a geared collar with seven
    /// jointed arms on it, the upper bone of each the hull of another ship, and on each a different weapon: boring lance, iron mass, cutting
    /// disc, ram, tractor beam, autocannon, and the claw. The collar slews to bring the claw round to you. Everything is armoured until the
    /// claw opens to grab. Wreck the claw and the rest seizes, and the shutters over the furnace at her heart let go.
    /// Then the arms go too, and it takes the ship it lay in: Wrecker.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class Wrecker : KitBoss
    {
        enum Weapon { Lance, Mass, Disc, Ram, Tractor, Gun, Claw }

        const int Count = 7;
        const float Bone = 7.2f, Shoulder = 3.75f, ShoulderZ = -0.3f;
        const float LanceHalf = 0.16f, MassHalf = 0.2f, DiscHalf = 0.15f, RamHalf = 0.23f, ClawHalf = 0.21f;    // what each kills either side of its lane

        static readonly Color Open = new Color(0.3f, 1f, 0.95f), Ember = new Color(1f, 0.4f, 0.1f), Sight = new Color(1f, 0.16f, 0.08f), Field = new Color(0.45f, 0.5f, 1f);
        // Every arm was a different ship, in her own colours.
        static readonly (string family, int pick, Vector3 size, Color tint)[] Keels =
        {
            ("GalacticLeopard", 5, new Vector3(2.6f, 1.4f, 7f), new Color(4.2f, 2.9f, 1.5f)), ("VoidWhale", 5, new Vector3(2.1f, 1.1f, 7f), new Color(3.2f, 3.5f, 4f)),
            ("GalacticLeopard", 3, new Vector3(2.6f, 1.3f, 7f), new Color(3.6f, 1.8f, 1.3f)), ("VoidWhale", 7, new Vector3(3.2f, 1.3f, 7f), new Color(3.7f, 3.5f, 3f)),
            ("GalacticLeopard", 1, new Vector3(2.3f, 1.3f, 7f), new Color(2f, 2.7f, 3.8f)), ("VoidWhale", 9, new Vector3(2.8f, 1.3f, 7f), new Color(3.9f, 3.2f, 1.6f)),
            ("GalacticLeopard", 12, new Vector3(2.8f, 1.8f, 7f), new Color(3.4f, 3.6f, 3.6f)),
        };

        sealed class Arm
        {
            public Weapon Kind;
            public Part Part;
            public float Offset, Lane, Extend, Long;       // Extend: under 0 drawn back, 0 poised, 1 down on the ring; Long: from the wrist to the tip
            public float IdleLane, IdleExtend, IdleFor;
            public bool Busy, Dropped;
            public bool Hot;            // coming down, or down, somewhere between Lane and End
            public float End;
            public float Aiming, SightAt;
            public Transform Upper, Cradle, Muzzle, Spinner, Line, Spot;
            public Skeleton.Limb Limb;
            public float Turning;
        }

        readonly Arm[] arms = new Arm[Count];
        readonly Skeleton.Hinge[] knuckles = new Skeleton.Hinge[4], talons = new Skeleton.Hinge[4], shutters = new Skeleton.Hinge[4];
        Arm claw, leading, last;
        Reaching reaching;
        Skeleton.Float frame;
        Timed window;
        Transform body, collar, pistonHead, pull, backlight;
        Material pullMat, spotMat;
        Material hull, trim, steel, dark, ember, sightMat;
        float grip, pulling, piston;
        bool seized, dying;
        int round;

        public override float Z => 14f;
        protected override float Uptime => 0.3f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3.1f;
            hull = Skins.Of(Surface.Plate, new Color(0.3f, 0.28f, 0.27f), 1.7f, 0.04f);
            trim = Skins.Of(Surface.Plate, new Color(0.42f, 0.25f, 0.12f), 1.4f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.44f, 0.45f, 0.48f), 0.9f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.13f, 0.13f, 0.14f), 1.2f, 0.03f);
            ember = Look.Glow(Ember, 1.5f);
            sightMat = Look.Glow(Sight, 2.4f);
            spotMat = Look.Halo(Sight, 1f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.72f, 0.5f, 0.36f), 0.42f, R * 4.4f);

            body = NewNode("Wreck");
            // Her two empty launch bays are the middle of it, their mouths just ahead of the collar.
            Transform ship = Slipway.Warship(body, "VoidWhale", 11, 22.7f, new Vector3(11.5f, 9.4f, 22.7f), new Color(3f, 3f, 3.1f), hull, dark);
            ship.localPosition = new Vector3(0f, 0.7f, 9.4f);
            warship = ship;
            BuildScars();
            BuildFurnace();
            BuildCollar();
            frame = Bones.Hang(body, 0.55f, 0.65f);
            frame.Breath = 0.1f; frame.Roll = 0.5f;
            Weapon[] order = { Weapon.Lance, Weapon.Mass, Weapon.Disc, Weapon.Claw, Weapon.Ram, Weapon.Tractor, Weapon.Gun };
            for (int i = 0; i < Count; i++) BuildArm(i, order[i]);
            window = Guard(new Timed(0f), System.Array.ConvertAll(arms, a => a.Part));
            pullMat = Look.Halo(Field, 0.9f);
            pull = Slipway.Bit(NewNode("Pull"), "Field", Slipway.Sleeve, pullMat);
            pull.gameObject.SetActive(false);
            Spin = Random.value * Tunnel.TwoPi;
            BuildCrusher();
        }

        /// <summary>What killed her: ribs showing through the flanks, embers in the bays, plates from other ships bolted over the holes.</summary>
        void BuildScars()
        {
            Transform t = scars = Slipway.Joint(body, "Scars");
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 6; k++) Slipway.Bit(t, "Embers", MeshKit.Box(new Vector3(0.62f - 0.09f * (k % 3), 0.09f, 0.08f)), ember, new Vector3(s * 1.25f, -1.45f + k * 0.58f, -1.54f));
                for (int k = 0; k < 6; k++)
                {
                    float z = 4.6f + k * 1.1f, lean = 0.12f * Mathf.Sin(k * 2.3f + s);
                    Slipway.Bit(t, "Rib", Foundry.Rod("wrecker rib" + k + s, 5, 0.17f, 0.07f, new Vector3(s * 1.9f, 2.5f, z), new Vector3(s * (3.5f + lean), 1.9f, z), new Vector3(s * (4.1f + lean), 0.2f, z + lean), new Vector3(s * 3.4f, -1.7f - lean, z), new Vector3(s * 2.2f, -2.4f, z)), k % 2 == 0 ? steel : trim);
                }
                Slipway.Bit(t, "Stringer", Foundry.Rod("wrecker stringer" + s, 5, 0.12f, 0.12f, new Vector3(s * 4.05f, 0.5f, 4.2f), new Vector3(s * 4.15f, 0.4f, 7f), new Vector3(s * 4f, 0.6f, 10.6f)), steel);
                Slipway.Of("SpaceExcalibur_Armor_02", trim).Fill(0.4f, 2.6f, 2.2f).Mirror(s < 0).Put(t, new Vector3(s * 2.35f, 0.4f, -0.2f), new Vector3(0f, s * 6f, s * 9f));
                Slipway.Of("CraizanStar_Armor2", hull).Fill(1.9f, 0.5f, 2.4f).Put(t, new Vector3(s * 1.1f, 2.35f, -0.4f), new Vector3(0f, s * 14f, s * -8f));
                Slipway.Works("VoidWhale_Parts_Pipe", 0.4f).Fill(0.3f, 4f, 0.3f).Put(t, new Vector3(s * 2f, -2.4f, 0.6f), new Vector3(90f, s * 7f, 0f));
                Slipway.Works("GalacticLeopard_Parts_Turret", 0.36f).Fill(1f, 0.6f, 1.6f).Put(t, new Vector3(s * 0.9f, 3.3f, 3.3f), new Vector3(12f, 180f + s * 38f, s * 14f));
            }
            // Cables hang slack from the tower to the collar.
            for (int k = 0; k < 5; k++)
            {
                float x = -1.6f + k * 0.8f, sag = 0.5f + 0.35f * Mathf.Sin(k * 1.7f);
                Slipway.Bit(t, "Cable", Foundry.Rod("wrecker cable" + k, 5, 0.05f, 0.05f, new Vector3(x * 0.6f, 4.3f, 4.6f), new Vector3(x * 0.9f, 3.9f - sag, 3.2f), new Vector3(x * 1.3f, 3.35f - sag * 0.3f, 1.7f)), dark);
            }
            Kitbash.Join(t);
        }

        /// <summary>The furnace that runs it, cased between the bays behind four shutters.</summary>
        void BuildFurnace()
        {
            Transform f = Slipway.Joint(body, "Furnace", new Vector3(0f, 0f, -2.3f));
            Slipway.Bit(f, "Case", Slipway.Turned("wrecker case", 16, 1.6f, 0.9f, 1.4f, 0.98f, 0f, 1.05f, -0.5f, 1.1f, -0.7f, 1.28f, -0.55f, 1.5f, 0.6f, 1.6f, 1.8f, 1.2f), dark);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                Slipway.Works("Bridge_TurretLock", 0.45f).Fill(0.6f, 0.45f, 0.6f).Put(f, Slipway.Polar(a, 1.55f, -0.1f), new Vector3(0f, 180f, a * Mathf.Rad2Deg - 90f));
                Slipway.Bit(f, "Stay", Foundry.Rod("wrecker stay" + i, 6, 0.2f, 0.14f, Slipway.Polar(a, 1.4f, 0.2f), Slipway.Polar(a, 2.1f, 0.7f), Slipway.Polar(a, 2.7f, 2f)), trim);
            }
            Kitbash.Join(f);
            Transform seat = Slipway.Joint(f, "Seat", new Vector3(0f, 0f, 0.1f));
            Heart("Furnace", 24, Open, 0.72f);
            Ride(Core, seat);
            for (int i = 0; i < 4; i++)
                shutters[i] = Bones.Bend(Slipway.Leaf(f, "wrecker", 4, i * Mathf.PI * 0.5f, 1.2f, 0.05f, 0.45f, -0.62f, trim, hull, steel), Vector3.right, -2f, 112f, 1.4f, 0.5f);
        }

        void BuildCollar()
        {
            collar = Slipway.Joint(body, "Collar");
            Slipway.Bit(collar, "Race", Slipway.Turned("wrecker race", 36, 2.2f, 3.2f, 0.9f, 3.2f, 0.7f, 3.45f, 0.8f, 3.85f, 1.3f, 4f, 2.2f, 3.8f), dark);
            for (int i = 0; i < 28; i++)
            {
                float a = i * Tunnel.TwoPi / 28f;
                Slipway.Bit(collar, "Tooth", Foundry.Hull("wrecker tooth", Slipway.Rib(-0.2f, 0.3f, 0.26f, 0.05f), Slipway.Rib(0.4f, 0.42f, 0.36f, 0.06f)), steel, Slipway.Polar(a, 3.98f, 1.5f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            }
            for (int i = 0; i < Count; i++)
            {
                float a = i * Tunnel.TwoPi / Count;
                Transform foot = Slipway.Joint(collar, "Foot", Slipway.Polar(a, Shoulder, 0f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
                Slipway.Bit(foot, "Bracket", Foundry.Hull("wrecker bracket", Slipway.Rib(0f, 0.9f, 0.9f, 0.2f), Slipway.Rib(0.8f, 1.5f, 1.1f, 0.24f), Slipway.Rib(1.8f, 1.2f, 0.7f, 0.2f)), i % 2 == 0 ? trim : hull);
                for (int s = -1; s <= 1; s += 2) Slipway.Bit(foot, "Cheek", Foundry.Hull("wrecker cheek", Slipway.Rib(-0.85f, 0.2f, 0.8f, 0.07f), Slipway.Rib(0.7f, 0.28f, 1.3f, 0.08f)), steel, new Vector3(s * 0.82f, 0f, 0f));
                float b = a + Mathf.PI / Count;
                Slipway.Of("SpaceExcalibur_Armor_02", hull).Fill(0.3f, 1f, 1.1f).Put(collar, Slipway.Polar(b, 3.75f, 0.75f), new Vector3(0f, 0f, b * Mathf.Rad2Deg));
            }
            Kitbash.Join(collar);
        }

        /// <summary>One arm: another ship's hull for the upper bone, a riveted keel for the lower, rams at the elbow, and its weapon on a wrist that always points at the ring.</summary>
        void BuildArm(int i, Weapon kind)
        {
            var a = arms[i] = new Arm { Kind = kind, Offset = i * Tunnel.TwoPi / Count, IdleFor = Random.value * 2f };
            Transform upper = Slipway.Joint(body, "Arm " + kind, Slipway.Polar(a.Offset, Shoulder, ShoulderZ)), lower = Slipway.Joint(upper, "Forearm", new Vector3(0f, 0f, Bone)), hand = Slipway.Joint(lower, "Wrist", new Vector3(0f, 0f, Bone));
            a.Upper = upper;
            var keel = Keels[i];
            Transform ship = Slipway.Warship(upper, keel.family, keel.pick, Bone * 0.94f, keel.size, keel.tint, i % 2 == 0 ? trim : hull, dark);
            ship.localPosition = new Vector3(0f, 0f, Bone * 0.5f);
            Slipway.Of("Cylinderical_Joint", steel).Fill(1.35f, 1.5f, 1.35f).Put(upper);
            Slipway.Of("Cylinderical_Joint", steel).Fill(1.3f, 1.5f, 1.3f).Put(lower);
            Slipway.Bit(lower, "Keel", Foundry.Hull("wrecker keel", Slipway.Rib(0.3f, 0.75f, 0.95f, 0.18f), Slipway.Rib(2f, 0.62f, 1.05f, 0.2f), Slipway.Rib(5.4f, 0.5f, 0.7f, 0.16f), Slipway.Rib(6.8f, 0.55f, 0.55f, 0.16f)), i % 2 == 0 ? hull : trim);
            string[] of = { "StriderOx_Arm", "ProtonLegacy_Arm", "MeteorMantis_Arm", "VoidWhale_Parts_Arm", "Storage_Arm", "StriderOx_Arm", "ProtonLegacy_Arm" };
            Slipway.Works(of[i], 0.42f).Fill(1f, 1.2f, 3.2f).Put(lower, new Vector3(0f, 0f, 2f));
            for (int k = 0; k < 4; k++)
                for (int s = -1; s <= 1; s += 2) Slipway.Bit(lower, "Frame", Foundry.Hull("wrecker frame", Slipway.Rib(-0.1f, 0.14f, 1f, 0.04f), Slipway.Rib(0.1f, 0.14f, 1f, 0.04f)), steel, new Vector3(s * 0.33f, 0f, 3.9f + k * 0.75f));
            Slipway.Works("VoidWhale_Parts_Pipe", 0.36f).Fill(0.18f, 5f, 0.18f).Put(lower, new Vector3(0.4f, -0.3f, 3.6f), new Vector3(90f, 0f, 0f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.95f, 1f, 0.95f).Put(hand);
            Kitbash.Join(lower, hand);
            a.Limb = Bones.Arm(upper, lower, hand, 3.2f, 0.85f);
            Slipway.Ram(Bones, upper, new Vector3(0f, 0.75f, Bone - 2.6f), lower, new Vector3(0f, 0.55f, 1.9f), 0.17f, dark, steel);

            a.Cradle = Slipway.Joint(hand, "Cradle");
            Transform c = a.Cradle;
            Slipway.Bit(c, "Collar", Slipway.Turned("wrecker wrist", 12, -0.35f, 0f, -0.35f, 0.42f, 0f, 0.56f, 0.35f, 0.56f, 0.45f, 0.44f, 0.45f, 0f), dark);
            a.Part = WeakPoint(kind.ToString(), a.Offset, kind == Weapon.Claw ? 0.3f : 0.22f, kind == Weapon.Claw ? 66 : 2, Open, 1f, -6f, kind == Weapon.Claw ? 1.6f : 1.1f);
            a.Part.Form = 1;
            Ride(a.Part, c);
            if (kind != Weapon.Claw) Lamp(a.Part.T, Slipway.Turned("wrecker lamp band", 14, 0.1f, 0.57f, 0.12f, 0.63f, 0.26f, 0.63f, 0.28f, 0.57f), Vector3.zero);
            BuildWeapon(a);
            a.Line = Slipway.Bit(NewNode("Sight"), "Line", MeshKit.Prism(6, 1f, 1f), sightMat);
            a.Spot = MeshKit.Child(a.Line.parent, "Spot", Look.HaloCard, spotMat, Vector3.zero, Vector3.zero, 0.01f).transform;
            a.Line.parent.gameObject.SetActive(false);
            a.Lane = Spin + a.Offset;
            if (kind == Weapon.Claw) claw = a;
        }

        /// <summary>The weapon, along +z from the wrist; x is round the ring.</summary>
        void BuildWeapon(Arm a)
        {
            Transform c = a.Cradle;
            switch (a.Kind)
            {
                case Weapon.Lance:
                    a.Long = 3f;
                    Slipway.Works("GalacticLeopard_Parts_Thruster", 0.45f).Fill(1.2f, 1.2f, 1.1f).Put(c, new Vector3(0f, 0f, 0.8f), Fitter.Back);
                    a.Spinner = Slipway.Joint(c, "Bit");
                    Slipway.Bit(a.Spinner, "Shank", Slipway.Turned("wrecker bit", 12, 1f, 0f, 1f, 0.5f, 1.35f, 0.6f, 1.7f, 0.42f, 2.4f, 0.22f, 3f, 0f), steel);
                    for (int k = 0; k < 3; k++)
                    {
                        var flute = new Vector3[9];
                        for (int j = 0; j < 9; j++) { float u = j / 8f; flute[j] = Slipway.Polar(k * Tunnel.TwoPi / 3f + u * 5.2f, Mathf.Lerp(0.62f, 0.05f, u), Mathf.Lerp(1.25f, 2.95f, u)); }
                        Slipway.Bit(a.Spinner, "Flute", Foundry.Rod("wrecker flute" + k, 5, 0.12f, 0.04f, flute), trim);
                    }
                    Kitbash.Join(a.Spinner);
                    break;
                case Weapon.Mass:
                    a.Long = 3f;
                    for (int s = -1; s <= 1; s += 2) Slipway.Bit(c, "Yoke", Foundry.Rod("wrecker yoke" + s, 6, 0.2f, 0.16f, new Vector3(s * 0.35f, 0f, 0.3f), new Vector3(s * 1.15f, 0f, 0.9f), new Vector3(s * 1.25f, 0f, 1.95f)), steel);
                    a.Spinner = Slipway.Joint(c, "Iron", new Vector3(0f, 0f, 1.95f));
                    Slipway.Bit(a.Spinner, "Ball", MeshKit.Ico(1.05f, 2, 0.05f, 3), Skins.Of(Surface.Plate, new Color(0.24f, 0.24f, 0.26f), 0.8f, 0.03f));
                    for (int k = 0; k < 14; k++)
                    {
                        float y = 1f - 2f * (k + 0.5f) / 14f, r = Mathf.Sqrt(1f - y * y), t = k * 2.4f;
                        var n = new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r);
                        Transform stud = Slipway.Bit(a.Spinner, "Stud", Slipway.Turned("wrecker stud", 6, 0f, 0f, 0f, 0.2f, 0.16f, 0.16f, 0.24f, 0f), steel, n);
                        stud.localRotation = Quaternion.LookRotation(n);
                    }
                    Kitbash.Join(a.Spinner);
                    break;
                case Weapon.Disc:
                    a.Long = 2.9f;
                    for (int s = -1; s <= 1; s += 2) Slipway.Bit(c, "Fork", Foundry.Hull("wrecker fork", Slipway.Rib(0.2f, 0.5f, 0.16f, 0.05f), Slipway.Rib(1.9f, 0.34f, 0.16f, 0.05f)), trim, new Vector3(0f, s * 0.3f, 0f));
                    Slipway.Bit(c, "Guard", Foundry.Sheet("wrecker guard", 6, 2, (u, v) => new Vector3(Mathf.Sin((u - 0.5f) * 2.6f) * 1.35f, (v - 0.5f) * 0.6f, 1.7f - Mathf.Cos((u - 0.5f) * 2.6f) * 1.35f), (u, v) => 0.1f), hull);
                    a.Spinner = Slipway.Joint(c, "Disc", new Vector3(0f, 0f, 1.7f), new Vector3(90f, 0f, 0f));
                    Slipway.Bit(a.Spinner, "Plate", MeshKit.Star(22, 1.2f, 1f, 0.12f), steel);
                    Slipway.Bit(a.Spinner, "Hub", Slipway.Turned("wrecker hub", 10, -0.2f, 0f, -0.2f, 0.3f, 0.2f, 0.3f, 0.2f, 0f), dark);
                    for (int k = 0; k < 5; k++) Slipway.Bit(a.Spinner, "Slot", MeshKit.Box(new Vector3(0.34f, 0.12f, 0.14f)), dark, Slipway.Polar(k * Tunnel.TwoPi / 5f, 0.66f), new Vector3(0f, 0f, k * 72f));
                    Kitbash.Join(a.Spinner);
                    break;
                case Weapon.Ram:
                    a.Long = 2.9f;
                    Slipway.Works("Cylinderical_CoreShort", 0.42f).Fill(1.3f, 1.3f, 1.4f).Put(c, new Vector3(0f, 0f, 0.9f));
                    pistonHead = Slipway.Joint(c, "Ram head", new Vector3(0f, 0f, 1.5f));
                    Slipway.Bit(pistonHead, "Shaft", Slipway.Turned("wrecker shaft", 10, -1f, 0f, -1f, 0.34f, 0.7f, 0.34f, 0.7f, 0f), steel);
                    Slipway.Bit(pistonHead, "Head", Foundry.Hull("wrecker ram", Slipway.Rib(0.5f, 1.2f, 0.9f, 0.24f), Slipway.Rib(0.7f, 2.1f, 1.3f, 0.3f), Slipway.Rib(1.2f, 2.2f, 1.35f, 0.3f), Slipway.Rib(1.4f, 1.9f, 1.05f, 0.24f)), hull);
                    for (int s = -1; s <= 1; s++) Slipway.Bit(pistonHead, "Tooth", Foundry.Hull("wrecker ram tooth", Slipway.Rib(1.3f, 0.4f, 1.1f, 0.1f), Slipway.Rib(1.62f, 0.16f, 0.8f, 0.06f)), trim, new Vector3(s * 0.62f, 0f, 0f));
                    Kitbash.Join(pistonHead);
                    break;
                case Weapon.Tractor:
                    a.Long = 2f;
                    Slipway.Works("Cylinderical_CoreMain", 0.42f).Fill(1.2f, 1.2f, 0.9f).Put(c, new Vector3(0f, 0f, 0.7f));
                    for (int k = 0; k < 3; k++)
                    {
                        float t = k * Tunnel.TwoPi / 3f + 0.5f;
                        Slipway.Bit(c, "Pole", Foundry.Rod("wrecker pole" + k, 6, 0.24f, 0.13f, Slipway.Polar(t, 0.5f, 0.7f), Slipway.Polar(t, 1f, 1.2f), Slipway.Polar(t, 0.85f, 2f)), k == 0 ? trim : steel);
                        for (int j = 0; j < 3; j++) Slipway.Bit(c, "Winding", Slipway.Turned("wrecker winding", 8, -0.05f, 0.2f, -0.05f, 0.3f, 0.05f, 0.3f, 0.05f, 0.2f), dark, Slipway.Polar(t, 0.95f - j * 0.02f, 1.3f + j * 0.2f));
                    }
                    a.Muzzle = Slipway.Joint(c, "Focus", new Vector3(0f, 0f, 1.7f));
                    break;
                case Weapon.Gun:
                    a.Long = 2.6f;
                    Slipway.Works("GalacticLeopard_Parts_Turret", 0.42f).Fill(1.4f, 1f, 1.7f).Put(c, new Vector3(0f, 0f, 0.8f));
                    Slipway.Works("Storage_Capsule", 0.36f).Fill(0.7f, 0.7f, 1f).Put(c, new Vector3(0.85f, 0.1f, 0.6f));
                    a.Spinner = Slipway.Joint(c, "Barrels");
                    for (int k = 0; k < 6; k++) Slipway.Bit(a.Spinner, "Barrel", Slipway.Turned("wrecker barrel", 7, 1f, 0f, 1f, 0.1f, 2.55f, 0.085f, 2.55f, 0.04f, 2.2f, 0f), steel, Slipway.Polar(k * Tunnel.TwoPi / 6f, 0.24f));
                    foreach (float z in new[] { 1.5f, 2.3f }) Slipway.Bit(a.Spinner, "Band", Slipway.Turned("wrecker gun band", 12, -0.06f, 0f, -0.06f, 0.37f, 0.06f, 0.37f, 0.06f, 0f), dark, new Vector3(0f, 0f, z));
                    Kitbash.Join(a.Spinner);
                    a.Muzzle = Slipway.Joint(c, "Muzzle", new Vector3(0f, 0f, 2.7f));
                    break;
                default:
                    a.Long = 2.7f;
                    Slipway.Bit(c, "Palm", Slipway.Turned("wrecker palm", 12, 0.3f, 0f, 0.3f, 0.6f, 0.7f, 0.85f, 1f, 0.8f, 1.05f, 0.6f, 0.85f, 0.5f), hull);
                    Lamp(a.Part.T, MeshKit.Ico(0.5f, 2), new Vector3(0f, 0f, 1f));
                    for (int f = 0; f < 4; f++)
                    {
                        Transform root = Slipway.Joint(c, "Finger", Quaternion.Euler(0f, 0f, f * 90f + 45f) * new Vector3(0f, 0.68f, 0.8f), new Vector3(0f, 0f, f * 90f + 45f)), tip = Slipway.Joint(root, "Talon", new Vector3(0f, 0.12f, 1.1f));
                        Slipway.Bit(root, "Knuckle", Slipway.Turned("wrecker knuckle", 9, -0.26f, 0f, -0.26f, 0.22f, 0.26f, 0.22f, 0.26f, 0f), steel, Vector3.zero, new Vector3(0f, 90f, 0f));
                        Slipway.Bit(root, "Digit", Foundry.Hull("wrecker digit", Slipway.Rib(0f, 0.42f, 0.34f, 0.08f), Slipway.Rib(0.6f, 0.46f, 0.42f, 0.1f, 0.1f), Slipway.Rib(1.1f, 0.34f, 0.3f, 0.08f, 0.12f)), trim);
                        Slipway.Bit(tip, "Joint", Slipway.Turned("wrecker finger joint", 9, -0.2f, 0f, -0.2f, 0.17f, 0.2f, 0.17f, 0.2f, 0f), steel, Vector3.zero, new Vector3(0f, 90f, 0f));
                        Slipway.Bit(tip, "Nail", Foundry.Hull("wrecker nail", Slipway.Rib(0f, 0.32f, 0.3f, 0.07f), Slipway.Rib(0.55f, 0.26f, 0.24f, 0.06f, -0.04f), Slipway.Rib(1.15f, 0.06f, 0.06f, 0.01f, -0.3f)), steel);
                        Kitbash.Join(tip);
                        Kitbash.Join(root, tip);
                        knuckles[f] = Bones.Bend(root, Vector3.left, -30f, 45f, 3f, 0.7f);
                        talons[f] = Bones.Bend(tip, Vector3.left, -60f, 25f, 3f, 0.7f);
                    }
                    break;
            }
            Kitbash.Join(c, System.Array.FindAll(new[] { a.Spinner, a.Kind == Weapon.Ram ? pistonHead : null, a.Muzzle, a.Kind == Weapon.Claw ? knuckles[0].T : null, a.Kind == Weapon.Claw ? knuckles[1].T : null, a.Kind == Weapon.Claw ? knuckles[2].T : null, a.Kind == Weapon.Claw ? knuckles[3].T : null }, t => t != null));
        }

        // ---------------------------------------------------------------- how it moves

        Vector3 Root(Arm a) => Slipway.Polar(Spin + a.Offset, Shoulder, ShoulderZ);

        /// <summary>Where on the ring the weapon is laid, in the body's space.</summary>
        Vector3 Mark(Arm a) => body.InverseTransformPoint(Tunnel.Ring(a.Lane) * 0.98f + new Vector3(0f, 0f, 0.3f));

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (Form == 2) { PoseCrusher(dt); return; }
            Slew(dt);
            collar.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            frame.Lean = new Vector3(0f, 0f, -SpinSpeed * 4f);
            CoreOpen = seized && State == St.Fight && shutters[0].Angle > 60f;
            foreach (Skeleton.Hinge h in shutters) h.Aim = seized ? 100f : 0f;
            for (int f = 0; f < 4; f++) { knuckles[f].Aim = Mathf.Lerp(-16f, 30f, grip); talons[f].Aim = Mathf.Lerp(-42f, 4f, grip); }
            piston = Mathf.MoveTowards(piston, 0f, dt * 1.1f);
            if (pistonHead != null) pistonHead.localPosition = new Vector3(0f, 0f, 1.5f - 0.65f * piston);

            foreach (Arm a in arms)
            {
                a.Upper.localPosition = Root(a);
                float home = Spin + a.Offset;
                if (!a.Busy)
                {
                    // Idle arms hold a pose over their shoulders, then shift to another.
                    a.IdleFor -= dt;
                    if (a.IdleFor <= 0f && !seized) { a.IdleFor = Random.Range(1.4f, 3.2f); a.IdleLane = Random.Range(-0.14f, 0.14f); a.IdleExtend = Random.Range(-0.12f, 0.1f); }
                    a.Lane = Tunnel.Wrap(a.Lane + Tunnel.Delta(a.Lane, home + a.IdleLane) * Mathf.Min(1f, dt * 3f));
                    a.Extend = Mathf.MoveTowards(a.Extend, a.IdleExtend, dt * 0.5f);
                }
                Vector3 mark = Mark(a), line = (mark - a.Upper.localPosition).normalized, struck = mark - line * a.Long;
                Vector3 outward = Slipway.Polar(Spin + a.Offset, 1f), side = Slipway.Polar(Spin + a.Offset + Mathf.PI * 0.5f, 1f);
                Vector3 poised = Slipway.Polar(a.Lane, 5.5f, -5.2f);
                a.Limb.Elbow = outward * 0.62f + side * 0.7f + Vector3.forward * 0.2f;
                if (a.Dropped) a.Limb.Reach = Slipway.Polar(home, 6.4f, -3f) + Vector3.down * 3.5f;
                else if (seized && a != claw) a.Limb.Reach = Slipway.Polar(home, 5.8f, -4.2f) + Vector3.down * 1.3f;
                else a.Limb.Reach = Vector3.LerpUnclamped(poised, struck, a.Extend);
                if (a.Dropped) continue;

                Vector3 at = body.TransformPoint(mark), d = at - a.Cradle.position;
                if (d.sqrMagnitude > 0.01f && !(seized && a != claw)) a.Cradle.rotation = Quaternion.LookRotation(d, new Vector3(at.x, at.y, 0f));
                if (a.Spinner != null)
                {
                    a.Turning = Mathf.MoveTowards(a.Turning, seized ? 0f : a.Busy ? 1f : 0.12f, dt * 2f);
                    if (a.Kind != Weapon.Mass) a.Spinner.Rotate(0f, 0f, 1100f * a.Turning * dt, Space.Self);
                    else a.Spinner.Rotate(0f, 260f * a.Turning * (a.Hot ? dt : 0f), 0f, Space.Self);
                }
                a.Aiming -= dt;
                bool sight = a.Aiming > 0f && !seized;
                a.Line.parent.gameObject.SetActive(sight);
                if (!sight) continue;
                Vector3 tip = a.Cradle.position + a.Cradle.forward * a.Long, to = Tunnel.Ring(a.SightAt);
                a.Line.position = (tip + to) * 0.5f;
                if ((to - tip).sqrMagnitude > 0.001f) a.Line.rotation = Quaternion.LookRotation(to - tip);
                a.Line.localScale = new Vector3(0.045f, 0.045f, (to - tip).magnitude);
                a.Spot.position = to;
                a.Spot.localScale = Vector3.one * 1.3f;
            }

            pulling -= dt;
            Arm tractor = System.Array.Find(arms, a => a.Kind == Weapon.Tractor);
            bool pullOn = pulling > 0f && !seized && G.Player.Alive;
            pull.gameObject.SetActive(pullOn);
            if (pullOn)
            {
                Slipway.Span(pull, tractor.Muzzle.position, G.Player.Position, 0.75f + 0.1f * Mathf.Sin(FightTime * 23f));
                pullMat.SetColor("_BaseColor", Field * (0.5f + 0.25f * Mathf.Sin(FightTime * 31f)));
            }
        }

        /// <summary>The collar turns its weight into a swing, or brings the claw round to where you are, but never past an arm that is working.</summary>
        void Slew(float dt)
        {
            float want = 0f;
            if (!seized && !dying && State == St.Fight)
            {
                float off = leading != null ? Tunnel.Delta(Spin + leading.Offset, leading.Lane) : PlayerReady ? Tunnel.Delta(Spin + claw.Offset, G.Player.Angle) : 0f;
                want = Mathf.Abs(off) < 0.12f ? 0f : Mathf.Clamp(off * 1.6f, -1.1f, 1.1f);
                foreach (Arm a in arms)
                    if (a.Busy && a != leading) { float o = Tunnel.Delta(Spin + a.Offset, a.Lane); if (Mathf.Abs(o) > 0.95f && Mathf.Sign(want) != Mathf.Sign(o)) want = 0f; }
            }
            SpinSpeed = Mathf.MoveTowards(SpinSpeed, want, 2.6f * dt);
        }

        // ---------------------------------------------------------------- the weapons

        /// <summary>Where its weapons are coming down, for the autopilot and for safe respawns; the weapons themselves do the hitting.</summary>
        sealed class Reaching : Hazard
        {
            public Wrecker Of;
            public override void Tick(float dt, Game game) { if (Of == null || Of.State != St.Fight) Remove(); }
            public override bool Threatens(float angle, float within)
            {
                const float wide = 0.33f;      // the ball, and the saw's guard, reach this far beside their middle with a wing on them
                if (Of == null) return false;
                foreach (Arm a in Of.arms)
                {
                    if (!a.Hot) continue;
                    float d = Tunnel.Delta(a.Lane, angle), end = Tunnel.Delta(a.Lane, a.End);
                    // The arm is sprung, so in a swing the weapon itself trails the lane it was laid on.
                    Vector3 head = a.Cradle.position + a.Cradle.forward * (a.Long - 1.1f);
                    float trail = Tunnel.Delta(a.Lane, Mathf.Atan2(head.y, head.x));
                    if (d > Mathf.Min(0f, Mathf.Min(end, trail)) - wide && d < Mathf.Max(0f, Mathf.Max(end, trail)) + wide) return true;
                }
                return false;
            }
            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        }

        /// <summary>The weapon's sight comes on and lies on its lane, or runs along the way it is about to swing.</summary>
        IEnumerator Lay(Arm a, float lane, float end, float seconds, float draw)
        {
            a.Busy = a.Hot = true;
            a.Lane = lane; a.End = Tunnel.Wrap(end);
            if (reaching == null || reaching.Dead)
            {
                var go = new GameObject("Weapons");
                go.transform.SetParent(G.HazardRoot, false);
                reaching = go.AddComponent<Reaching>();
                reaching.Of = this;
                G.AddHazard(reaching);
            }
            AudioHub.I.Play(Sfx.Warning, 0.35f, 1.2f);
            float from = a.Extend, way = Tunnel.Delta(lane, end);
            for (float t = 0f; t < seconds && !seized; t += Time.deltaTime)
            {
                a.Aiming = 0.1f;
                a.SightAt = lane + way * Tunnel.EaseInOut(Mathf.Clamp01(t / seconds * 1.25f));
                a.Extend = Mathf.Lerp(from, draw, Tunnel.EaseInOut(t / seconds));
                yield return null;
            }
        }

        IEnumerator Reach(Arm a, float to, float seconds)
        {
            float from = a.Extend;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { a.Extend = Mathf.Lerp(from, to, Tunnel.EaseInOut(t / seconds)); yield return null; }
            a.Extend = to;
        }

        IEnumerator Strike(Arm a, float seconds) { yield return Reach(a, 1f, seconds); yield return Wait(0.06f); }

        IEnumerator Back(Arm a, float seconds = 0.6f)
        {
            float from = a.Extend;
            // The weapon is still over its lane as it starts back.
            for (float t = 0f; t < seconds; t += Time.deltaTime) { a.Extend = Mathf.Lerp(from, 0f, Tunnel.EaseInOut(t / seconds)); a.Hot &= a.Extend > 0.5f; yield return null; }
            a.Extend = 0f;
            a.Hot = a.Busy = false;
        }

        void HitLane(Arm a, float half)
        {
            if (seized) return;
            PlayerShip ship = G.Player;
            Vector3 at = ship.Position;
            // Metal, so a roll is no way through it, but a ship on its way across the middle has left the lane.
            if (ship.Alive && new Vector2(at.x, at.y).magnitude > Tunnel.RingRadius * 0.72f && Mathf.Abs(Tunnel.Delta(a.Lane, Tunnel.AngleOf(at))) < half) G.PlayerCrash();
        }

        float Notice => Mathf.Max(0.55f, 0.85f - 0.06f * round);

        IEnumerator Lance(Arm a)
        {
            float lane = G.Player.Angle;
            yield return Lay(a, lane, lane, Notice, -0.22f);
            yield return Strike(a, 0.14f);
            if (!seized) { AudioHub.I.Play(Sfx.Hit, 0.7f, 0.45f); Juice.I.Shake(0.2f); }
            for (float t = 0f; t < 0.4f && !seized; t += Time.deltaTime)
            {
                HitLane(a, LanceHalf);
                if (Random.value < 0.5f) Effects.I.Sparks(Tunnel.Ring(a.Lane), Ember, 1);
                yield return null;
            }
            yield return Back(a);
        }

        IEnumerator Ram(Arm a)
        {
            float lane = G.Player.Angle;
            yield return Lay(a, lane, lane, Notice + 0.1f, -0.3f);
            piston = 1f;
            yield return Reach(a, 0.9f, 0.1f);
            piston = 0f;
            yield return Strike(a, 0.03f);
            if (!seized)
            {
                HitLane(a, RamHalf);
                AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.4f);
                Juice.I.Shake(0.45f);
                Effects.I.Burst(Tunnel.Ring(a.Lane), Ember, 1.4f, 10, false);
            }
            yield return Wait(0.3f);
            yield return Back(a);
        }

        /// <summary>Comes down beside you and swings through where you are; the collar turns with it.</summary>
        IEnumerator Swing(Arm a, float before, float sweep, float speed, float half, float notice)
        {
            float dir = Mathf.Sign(Tunnel.Delta(G.Player.Angle, Spin + a.Offset) + 0.0001f), start = G.Player.Angle - dir * before;
            leading = a;
            yield return Lay(a, Tunnel.Wrap(start), start + dir * sweep, notice, -0.15f);
            yield return Strike(a, 0.2f);
            if (!seized) { AudioHub.I.Play(Sfx.Boom, 0.6f, 0.5f); Juice.I.Shake(0.3f); }
            for (float t = 0f; t < sweep / speed && !seized; t += Time.deltaTime)
            {
                a.Lane = Tunnel.Wrap(start + dir * speed * t);
                HitLane(a, half);
                if (Random.value < 0.45f) Effects.I.Sparks(Tunnel.Ring(a.Lane), Ember, 1);
                yield return null;
            }
            if (leading == a) leading = null;
            yield return Back(a);
        }

        /// <summary>Drags you round toward it, slower than you can fly.</summary>
        IEnumerator Tractor(Arm a)
        {
            a.Busy = true;
            a.Lane = Tunnel.Wrap(G.Player.Angle + Mathf.Clamp(Tunnel.Delta(G.Player.Angle, Spin + a.Offset), -1.3f, 1.3f));
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.5f);
            yield return Reach(a, 0.35f, 0.6f);
            float rate = 1.5f + 0.1f * Mathf.Min(round, 4), spark = 0f;
            for (float t = 0f; t < 2.2f && !seized && a.Part.Alive; t += Time.deltaTime)
            {
                pulling = 0.1f;
                if (PlayerReady)
                {
                    float d = Tunnel.Delta(G.Player.Angle, a.Lane);
                    if (Mathf.Abs(d) > 0.05f) G.Player.Drift(Mathf.Sign(d) * rate, Time.deltaTime);
                    if ((spark -= Time.deltaTime) <= 0f) { spark = 0.08f; Effects.I.Sparks(G.Player.Position, Field, 1); }
                }
                yield return null;
            }
            yield return Back(a, 0.5f);
        }

        IEnumerator Gun(Arm a)
        {
            a.Busy = true;
            a.Lane = Tunnel.Wrap(G.Player.Angle + Random.Range(-0.35f, 0.35f));
            yield return Reach(a, 0.22f, 0.55f);
            int shots = 4 + round / 2;
            for (int i = 0; i < shots && !seized && a.Part.Alive; i++)
            {
                if (PlayerReady) G.Shots.FireEnemy(a.Muzzle.position, G.Player.Angle, 17f + Mathf.Min(round, 4), 1.1f);
                Effects.I.Muzzle(a.Muzzle.position, Ember, 0.9f);
                a.Limb.Kick(new Vector3(0f, 0f, 3f));
                AudioHub.I.Play(Sfx.Hit, 0.35f, 0.8f);
                yield return Wait(Mathf.Max(0.1f, 0.15f - 0.01f * round));
            }
            yield return Back(a, 0.5f);
        }

        IEnumerator Attack(Arm a)
        {
            last = a;
            switch (a.Kind)
            {
                case Weapon.Lance: return Lance(a);
                case Weapon.Mass: return Swing(a, 0.9f, 2.2f, 2.5f + 0.1f * Mathf.Min(round, 4), MassHalf, Notice + 0.25f);
                case Weapon.Disc: return Swing(a, 0.8f, 1.6f, 1f + 0.08f * Mathf.Min(round, 4), DiscHalf, Notice + 0.15f);
                case Weapon.Ram: return Ram(a);
                case Weapon.Tractor: return Tractor(a);
                default: return Gun(a);
            }
        }

        /// <summary>One of the arms that can get at you from where the collar stands, and not the one that went last.</summary>
        Arm Pick(bool quick)
        {
            var can = new List<Arm>();
            foreach (Arm a in arms)
            {
                if (a == claw || a == last || a.Busy || !a.Part.Alive || a.Dropped) continue;
                bool swings = a.Kind == Weapon.Mass || a.Kind == Weapon.Disc;
                if (quick && a.Kind != Weapon.Gun && a.Kind != Weapon.Lance) continue;
                if (swings && leading != null) continue;
                if (Mathf.Abs(Tunnel.Delta(Spin + a.Offset, G.Player.Angle)) < (a.Kind == Weapon.Tractor ? 2.4f : a.Kind == Weapon.Gun ? 1.7f : 1.25f)) can.Add(a);
            }
            return can.Count == 0 ? null : can[Random.Range(0, can.Count)];
        }

        bool Working { get { foreach (Arm a in arms) if (a != claw && a.Busy) return true; return false; } }

        /// <summary>The claw opens and every weapon's armour with it; it follows you, stops, and grabs.</summary>
        IEnumerator Grab()
        {
            Arm a = claw;
            for (float t = 0f; t < 1.6f && !seized && Mathf.Abs(Tunnel.Delta(Spin + a.Offset, G.Player.Angle)) > 0.9f; t += Time.deltaTime) yield return null;
            if (seized) yield break;
            a.Busy = true;
            leading = a;
            a.Lane = Tunnel.Wrap(Spin + a.Offset + Mathf.Clamp(Tunnel.Delta(Spin + a.Offset, G.Player.Angle), -1f, 1f));
            grip = 1f;
            float open = Mathf.Max(1.7f, 2.3f - 0.15f * round), turn = 1.1f + 0.12f * Mathf.Min(round, 4), hold = Mathf.Max(0.42f, 0.52f - 0.03f * round);
            window.Show(open + hold + 0.12f);
            AudioHub.I.Play(Sfx.Warning, 0.8f, 1.1f);
            StartCoroutine(Reach(a, 0.24f, 0.5f));
            if (round >= 1) { Arm other = Pick(true); if (other != null) StartCoroutine(Attack(other)); }
            for (float t = 0f; t < open && !seized; t += Time.deltaTime)
            {
                if (PlayerReady) a.Lane = Tunnel.Wrap(a.Lane + Mathf.Clamp(Tunnel.Delta(a.Lane, G.Player.Angle), -turn * Time.deltaTime, turn * Time.deltaTime));
                yield return null;
            }
            if (!seized) yield return Lay(a, a.Lane, a.Lane, hold, -0.1f);
            if (seized) yield break;
            grip = 0.8f;
            yield return Strike(a, 0.14f);
            window.Hide();
            if (seized) yield break;
            grip = 0f;
            HitLane(a, ClawHalf);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
            Juice.I.Shake(0.4f);
            Effects.I.Sparks(Tunnel.Ring(a.Lane), Ember, 5);
            yield return Wait(0.35f);
            leading = null;
            yield return Back(a);
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (Form == 2) { RamGone(p); return; }
            foreach (Arm a in arms) if (a.Part == p && a != claw) Drop(a);
            if (p != claw.Part) return;
            // Without the claw's sensor every arm seizes, and the furnace shutters let go.
            seized = true;
            leading = null;
            grip = 0.45f;
            window.Hide();
            foreach (Arm a in arms) { a.Hot = false; if (a != claw && a.Part.Alive) { a.Part.Hp = 0; a.Part.Alive = false; a.Part.Targetable = false; } }
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.6f);
            Juice.I.Shake(0.7f);
            Bones.Jolt(1.4f);
        }

        /// <summary>The weapon comes off at the wrist and the arm sags.</summary>
        void Drop(Arm a)
        {
            if (a.Dropped) return;
            a.Dropped = true;
            a.Hot = false;
            a.Line.parent.gameObject.SetActive(false);
            if (leading == a) leading = null;
            Vector3 at = a.Cradle.position;
            Effects.I.Burst(at, Ember, 1.8f, 14, false);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.8f);
            Bones.Shed(a.Cradle, new Vector3(at.x, at.y, 0f).normalized * 2.5f + Vector3.back * 1.5f);
        }

        protected override IEnumerator Round()
        {
            if (seized)
            {
                Effects.I.Sparks(CentrePos + Vector3.back * 3f, Ember, 3);
                yield return Wait(0.25f);
                yield break;
            }
            int attacks = 3 + Mathf.Min(round, 2);
            float gap = Mathf.Max(0.6f, 1f - 0.1f * round);
            for (int i = 0; i < attacks && !seized; i++)
            {
                if (PlayerReady) { Arm a = Pick(false); if (a != null) StartCoroutine(Attack(a)); }
                yield return Wait(gap);
            }
            for (float t = 0f; t < 2.5f && Working && !seized; t += Time.deltaTime) yield return null;
            if (!seized) yield return Grab();
            round++;
            yield return Wait(0.35f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>It drops its weapons one by one; the claw reaches out for you once, opens, and falls away from the ring.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            StopSights();
            if (Form == 2) { yield return DieCrushed(); yield break; }
            foreach (Arm a in arms)
            {
                if (a == claw || a.Dropped) continue;
                Drop(a);
                Juice.I.Shake(0.25f);
                yield return Wait(0.24f);
            }
            claw.Busy = true;
            claw.Lane = Spin + claw.Offset;
            grip = 1f;
            yield return Reach(claw, 0.62f, 1.1f);
            yield return Wait(0.35f);
            grip = 0.2f;
            yield return Wait(0.3f);
            claw.Dropped = true;        // the arm sags with the claw still on it
            yield return Rupture(0.8f, 0.05f);
            Blast(6.5f);
        }

        void StopSights() { foreach (Arm a in arms) a.Line.parent.gameObject.SetActive(false); }

        void OnDestroy() { Destroy(pullMat); Destroy(spotMat); }
    }
}
