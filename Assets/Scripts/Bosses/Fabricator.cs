using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 79, THE FABRICATOR: an armed yard ship lying across the way at an angle, a gantry down her length, racks of weapon parts along both
    /// flanks and two heavy booms on turntables amidships (RSG-T139). She makes the weapons for each attack as she needs them, piece by piece, on the
    /// ends of her own booms: rams, then cutting beams, then cannon, always in that order. While she makes them the inspection sensor under the
    /// gantry is open, to see it done right, and that is when she can be hurt.
    /// </summary>
    public sealed class Fabricator : KitBoss
    {
        const int Rams = 0, Cutters = 1, Cannon = 2, None = -1;
        static readonly Color Eye = new Color(1f, 0.86f, 0.42f), Torch = new Color(0.4f, 0.88f, 1f), Flash = new Color(1f, 0.55f, 0.2f);

        sealed class Stock { public Transform T; public Vector3 Home; public Quaternion Turn; public bool In; }

        sealed class Tool
        {
            public Transform Root, Muzzle, Head;
            public readonly List<Stock> Pieces = new List<Stock>();
            public float Got;
        }

        /// <summary>A boom, what it carries, and the three builder arms that serve it. S is which side of you it works on: -1 your left.</summary>
        sealed class Side
        {
            public float S;
            public Transform Mount, Rack, Table;
            public Skeleton.Limb Arm;
            public readonly Skeleton.Limb[] Builders = new Skeleton.Limb[3];
            public Vector3 Rest, Bench, Pull;
            public Quaternion Aim = Quaternion.Euler(0f, 180f, 0f);
            public readonly Tool[] Tools = new Tool[3];
            public readonly List<Punch> Punches = new List<Punch>();
            public Vector3? Mark;
        }

        readonly Side[] sides = new Side[2];
        readonly Timed gate = new Timed(1f);
        readonly List<Transform> pair = new List<Transform>();
        readonly List<Skeleton.Hinge> fingers = new List<Skeleton.Hinge>();
        Skeleton.Float keel;
        Skeleton.Hinge sway;
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[2];
        Transform frame, deck, eyeSeat, scan, trolley;
        Material hull, plate, steel, iron, edge;
        Torches torches;
        int want = None;
        float quick = 1f;
        bool dying;

        protected override float Uptime => 0.285f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 2.4f;
            hull = Skins.Of(Surface.Plate, new Color(0.1f, 0.105f, 0.115f), 2.4f, 0.06f);
            plate = Skins.Of(Surface.Plate, new Color(0.165f, 0.17f, 0.18f), 1.9f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.27f, 0.275f, 0.28f), 1.3f, 0.1f);
            iron = Skins.Of(Surface.Plate, new Color(0.055f, 0.056f, 0.06f), 1.8f, 0.04f);
            edge = Skins.Of(Surface.Plate, new Color(0.55f, 0.36f, 0.05f), 1.6f, 0.08f);
            frame = NewNode("Yard ship");
            frame.localPosition = P(0f, -1.7f, 1.4f);
            // Across the way: her bow toward you and to your left, leaning over so that her deck is seen from end to end.
            frame.localRotation = Quaternion.Euler(-24f, 0f, 0f) * Quaternion.Euler(0f, 221f, 0f);
            deck = Node(frame, "Deck");
            BuildShip();
            BuildGantry();
            for (int s = -1; s <= 1; s += 2) BuildRack(s);
            BuildSensor();
            sway = Bones.Bend(deck, Vector3.up, -9f, 9f, 0.9f, 0.55f);
            for (int i = 0; i < 2; i++) BuildSide(i);
            keel = Bones.Hang(frame, 0.45f, 0.55f);
            keel.Breath = 0.14f; keel.Roll = 0.5f;
            CoreOpen = true;
            Guard(gate, Core);
        }

        /// <summary>A place as you see it, x to your right and z away from you, from the middle of the fight; in the deck's own space.</summary>
        Vector3 Seen(Vector3 v) => deck.InverseTransformPoint(frame.parent.TransformPoint(v));
        Vector3 Way(Vector3 v) => deck.InverseTransformDirection(frame.parent.TransformDirection(v));

        /// <summary>The hull, a stock heavy freighter with the forge let into her after deck: the only thing on her that glows red.</summary>
        void BuildShip()
        {
            Transform t = Node(deck, "Ship");
            if (!Kitbash.Real || !(Fleet.Make(t, "VoidWhale", 12, Livery.Grey, 19f, 1f) is Transform stock))
                Bit(t, "Hull", Foundry.Hull("fab hull", Rib(-9f, 5f, 2.2f, 0.6f), Rib(-6f, 7f, 3.2f, 0.9f), Rib(4f, 6f, 2.8f, 0.8f), Rib(9f, 3f, 1.4f, 0.4f)), hull);
            else stock.localPosition = Vector3.zero;
            Transform a = Node(deck, "Works deck", P(0f, 1.1f, 0f));
            Bit(a, "Deck", Foundry.Hull("fab deck", Rib(-6.8f, 4.4f, 0.5f, 0.2f), Rib(-6f, 5.4f, 0.7f, 0.25f), Rib(5.6f, 5f, 0.7f, 0.25f), Rib(6.6f, 3.6f, 0.4f, 0.15f)), hull);
            for (int k = 0; k < 7; k++) Bit(a, "Frame", MeshKit.Box(P(5.6f, 0.16f, 0.22f)), k % 2 == 0 ? steel : iron, P(0f, 0.4f, -5.6f + 1.8f * k));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(a, "Coaming", MeshKit.Box(P(0.16f, 0.5f, 12f)), plate, P(s * 2.75f, 0.36f, -0.2f));
                Bit(a, "Coaming edge", MeshKit.Box(P(0.18f, 0.07f, 12f)), edge, P(s * 2.75f, 0.63f, -0.2f));
                for (int k = 0; k < 2; k++) Exhaust.Make(deck, 0.55f - 0.12f * k, 4f, new Color(1f, 0.72f, 0.42f), P(s * (0.9f + 1.5f * k), 0.1f, -9.2f + 0.6f * k), Quaternion.identity);
                Works("Storage_EnergyUnit", 0.16f).Fill(1.1f, 0.8f, 4.4f).Put(a, P(s * 2f, 0.5f, -4.6f));
            }
            // The forge: a barred mouth in a hood.
            Of("Bridge_ModuleConnector", plate).Fill(2.4f, 1.7f, 2.6f).Put(a, P(-1.3f, 0.9f, -6f));
            for (int k = 0; k < 4; k++) Bit(a, "Heat", MeshKit.Box(P(0.05f, 0.12f, 1.6f)), Look.Glow(new Color(1f, 0.16f, 0.04f), 2f), P(-2.52f, 0.55f + 0.24f * k, -6f));
            for (int k = 0; k < 5; k++) Bit(a, "Bar", MeshKit.Box(P(0.12f, 1.1f, 0.09f)), iron, P(-2.58f, 0.9f, -6.7f + 0.35f * k));
            Kitbash.Join(a);
        }

        /// <summary>The spine: a double lattice girder over her length, held up from her far side by raking legs, with a trolley that runs along it.</summary>
        void BuildGantry()
        {
            Transform g = Node(deck, "Gantry");
            const float high = 5.1f, from = -7f, to = 7f;
            for (int e = 0; e < 2; e++)
            {
                float x = 1f + 1.1f * e;
                for (int k = 0; k < 2; k++) Bit(g, "Chord", MeshKit.Box(P(0.24f, 0.24f, to - from)), k == 0 ? plate : steel, P(x, high + 0.9f * k, 0f));
                Bit(g, "Edge", MeshKit.Box(P(0.06f, 0.07f, to - from)), edge, P(x - 0.14f, high + 0.98f, 0f));
                for (int k = 0; k < 14; k++) Bit(g, "Web", MeshKit.Box(P(0.12f, 1.28f, 0.12f)), iron, P(x, high + 0.45f, from + 0.5f + k), P(k % 2 == 0 ? 46f : -46f, 0f, 0f));
            }
            for (int k = 0; k <= 7; k++) Bit(g, "Tie", MeshKit.Box(P(1.2f, 0.12f, 0.12f)), iron, P(1.55f, high + 0.9f * (k % 2), from + 2f * k));
            for (int k = 0; k < 4; k++)
            {
                float z = -6f + 4f * k;
                Bit(g, "Leg", Foundry.Rod("fab leg", 6, 0.3f, 0.2f, P(3.1f, 1.2f, 0f), P(2.9f, 3f, 0f), P(1.6f, 5.1f, 0f)), plate, P(0f, 0f, z));
                Bit(g, "Rake", Foundry.Rod("fab rake" + k % 2, 5, 0.12f, 0.12f, P(3f, 1.4f, 0f), P(1.7f, 5f, k % 2 == 0 ? 1.9f : -1.9f)), steel, P(0f, 0f, z));
                Of("Cylinderical_Joint", steel).Fill(0.7f, 0.7f, 0.7f).Put(g, P(3.1f, 1.2f, z));
                Bit(g, "Foot", MeshKit.Box(P(1f, 0.4f, 1.1f)), iron, P(3f, 1.4f, z));
            }
            // Cable down to the deck at both ends.
            Bit(g, "Stay", Foundry.Rod("fab stay fore", 4, 0.05f, 0.05f, P(1.5f, 6f, 7f), P(0.8f, 3.6f, 7.8f), P(0.2f, 1.2f, 8.4f)), iron);
            Bit(g, "Stay", Foundry.Rod("fab stay aft", 4, 0.05f, 0.05f, P(1.5f, 6f, -7f), P(0.9f, 3.8f, -7.8f), P(0.4f, 1.6f, -8.4f)), iron);
            Kitbash.Join(g);
            trolley = Node(deck, "Trolley", P(1.55f, high + 1.1f, 0f));
            Works("SpaceSphinx_Cannon", 0.18f).Fill(1.5f, 0.6f, 1.6f).Put(trolley);
            Bit(trolley, "Lamp", MeshKit.Box(P(0.3f, 0.07f, 1f)), Look.Glow(Eye, 1.4f), P(-0.66f, -0.1f, 0f));
            for (int s = -1; s <= 1; s += 2) Bit(trolley, "Hook line", Foundry.Rod("fab hook" + s, 4, 0.035f, 0.035f, P(-0.2f, -0.2f, s * 0.5f), P(-0.2f, -1.7f, s * 0.12f)), iron);
            Bit(trolley, "Block", Turned("fab block", 10, -0.16f, 0f, -0.16f, 0.24f, 0.16f, 0.24f, 0.16f, 0f), steel, P(-0.2f, -1.8f, 0f), P(0f, 90f, 0f));
            Kitbash.Join(trolley);
        }

        /// <summary>A rack down one flank, three bays long: barrels, drums, ram heads and lens tubes, lashed down on two shelves.</summary>
        void BuildRack(int s)
        {
            Transform r = Node(deck, "Rack", P(s * 4.1f, 1.5f, -0.6f), P(0f, 0f, s * -16f));
            for (int k = 0; k < 4; k++)
            {
                float z = -5.1f + 3.4f * k;
                Bit(r, "Post", MeshKit.Box(P(0.2f, 2.5f, 0.24f)), plate, P(s * -0.8f, 0.3f, z));
                Bit(r, "Post", MeshKit.Box(P(0.2f, 1.7f, 0.24f)), plate, P(s * 0.9f, 0f, z));
                Bit(r, "Bracket", MeshKit.Box(P(3f, 0.18f, 0.2f)), iron, P(s * -0.4f, -0.8f, z));
                Bit(r, "Edge", MeshKit.Box(P(0.07f, 1.7f, 0.08f)), edge, P(s * 1.02f, 0f, z));
            }
            foreach (float y in new[] { -0.7f, 0.35f }) for (int e = -1; e <= 1; e += 2) Bit(r, "Shelf", MeshKit.Box(P(0.14f, 0.12f, 10.4f)), steel, P(e * 0.62f, y, 0f));
            for (int b = 0; b < 3; b++)
            {
                float z = -3.4f + 3.4f * b;
                for (int k = 0; k < 3; k++) Bit(r, "Stock barrel", Turned("fab stock barrel", 12, -1.45f, 0f, -1.45f, 0.3f, -0.7f, 0.3f, -0.6f, 0.21f, 1.2f, 0.18f, 1.2f, 0.27f, 1.45f, 0.27f, 1.45f, 0f), k == 1 ? steel : iron, P((k - 1) * 0.6f, 0.68f, z));
                if (b % 2 == 0) for (int k = 0; k < 3; k++) Bit(r, "Stock drum", Turned("fab stock drum", 14, -0.36f, 0f, -0.36f, 0.5f, -0.28f, 0.56f, 0.28f, 0.56f, 0.36f, 0.5f, 0.36f, 0f), k == 1 ? plate : steel, P(0f, -0.1f, z - 1f + k));
                else for (int k = 0; k < 2; k++) Bit(r, "Stock head", Turned("fab stock head", 16, -0.5f, 0f, -0.5f, 0.4f, -0.3f, 0.62f, 0.3f, 0.62f, 0.46f, 0.5f, 0.46f, 0f), k == 0 ? steel : plate, P(0f, -0.05f, z - 0.75f + 1.5f * k));
                Bit(r, "Lashing", MeshKit.Box(P(1.9f, 0.06f, 0.14f)), iron, P(0f, 1f, z + 0.5f));
            }
            Kitbash.Join(r);
        }

        /// <summary>The inspection sensor, slung under the gantry amidships and turned your way: a deep armoured well behind two shutters.</summary>
        void BuildSensor()
        {
            Transform h = Node(deck, "Sensor block", P(0.7f, 3.4f, -0.4f));
            h.rotation = frame.parent.rotation * Quaternion.Euler(4f, 180f, 0f);
            Of("SpaceExcalibur_Something", hull).Fill(2.5f, 1.8f, 2f).Put(h, P(0f, 0f, -0.75f));
            Bit(h, "Well", Turned("fab well", 24, 0.42f, 0.86f, -0.1f, 0.78f, -0.1f, 0f), iron);
            Bit(h, "Collar", Turned("fab collar", 24, -0.2f, 0.86f, -0.2f, 1.06f, 0.3f, 1.02f, 0.44f, 0.86f), plate);
            for (int k = 0; k < 8; k++) Bit(h, "Bolt", Turned("fab bolt", 6, 0f, 0.07f, 0.1f, 0.06f, 0.1f, 0f), steel, Forge.Polar((k + 0.5f) * Mathf.PI / 4f, 0.95f, 0.36f));
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(h, "Hanger", Foundry.Rod("fab hanger" + e, 6, 0.14f, 0.14f, P(e * 0.8f, 0.7f, -0.7f), P(e * 0.6f, 1.9f, -0.9f)), steel);
                Bit(h, "Track", MeshKit.Box(P(4.5f, 0.12f, 0.24f)), steel, P(0f, e * 1.14f, 0.46f));
            }
            Kitbash.Join(h);
            eyeSeat = Node(h, "Eye seat", P(0f, 0f, 0.1f));
            Heart("Sensor", 100, Eye, 0.3f);
            Ride(Core, eyeSeat);
            for (int k = 0; k < 3; k++) Lamp(Core.T, Turned("fab eye" + k, 20, -0.04f, 0.24f + 0.17f * k, 0.03f, 0.33f + 0.17f * k, 0.07f, 0.24f + 0.17f * k), P(0f, 0f, -0.06f * k));
            for (int k = 0; k < 2; k++)
            {
                float e = k * 2 - 1;
                Transform l = Node(h, "Shutter", P(e * 1.16f, 0f, 0.5f));
                Bit(l, "Plate", Foundry.Hull("fab shutter", Rib(0f, 1.12f, 2.06f, 0.16f), Rib(0.14f, 1.12f, 2.06f, 0.16f), Rib(0.26f, 0.8f, 1.6f, 0.14f)), plate, P(e * -0.58f, 0f, 0f));
                for (int y = -1; y <= 1; y++) Bit(l, "Rib", MeshKit.Box(P(0.9f, 0.12f, 0.12f)), iron, P(e * -0.58f, y * 0.5f, 0.28f));
                Bit(l, "Edge", MeshKit.Box(P(0.07f, 2f, 0.08f)), edge, P(e * -0.06f, 0f, 0.2f));
                Kitbash.Join(l);
                shutters[k] = Bones.Bend(l, Vector3.up * e, -4f, 130f, 2.6f, 0.55f);
            }
            // What it reads by: a thin fan of light, down onto the work.
            scan = Node(h, "Reading light", P(0f, 0f, 0.5f));
            for (int k = -3; k <= 3; k++) Bit(scan, "Ray", MeshKit.Box(P(0.02f, 0.02f, 4f)), Look.Glow(Eye, 0.7f), Quaternion.Euler(20f, k * 9f, 0f) * P(0f, 0f, 2f), P(20f, k * 9f, 0f));
        }

        /// <summary>A long arm bone of lattice and plate, along +z.</summary>
        void Bone(Transform on, float length, float wide, float high, float taper)
        {
            string key = "fab bone" + length;
            Bit(on, "Box", Foundry.Hull(key, Rib(0f, wide, high, 0.16f), Rib(length * 0.4f, wide * 1.05f, high * 1.1f, 0.18f), Rib(length, wide * taper, high * taper, 0.12f)), hull);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(on, "Flange", MeshKit.Box(P(0.1f, 0.12f, length * 0.94f)), edge, P(s * wide * 0.44f, high * 0.52f, length * 0.48f));
                for (int k = 0; k < 4; k++) Bit(on, "Rib", MeshKit.Box(P(0.12f, high * 0.8f, 0.16f)), steel, P(s * wide * 0.5f, 0f, length * (0.14f + 0.22f * k)));
                Works("SpaceSphinx_PipeSec", 0.2f).Fill(0.14f, 0.14f, length * 0.8f).Put(on, P(s * wide * 0.3f, high * 0.62f, length * 0.5f));
            }
        }

        void BuildSide(int i)
        {
            float s = i * 2 - 1;
            Side d = sides[i] = new Side { S = s, Rest = i == 0 ? P(-5.6f, -1.9f, -4.6f) : P(6f, 0.4f, -3.2f), Bench = i == 0 ? P(-3.5f, -1.7f, -6f) : P(4.35f, 0.85f, -1.3f) };
            // One boom forward and one aft, on the near side of the gantry.
            Vector3 foot = P(-1.4f, 1.6f, i == 0 ? 4.4f : -2.8f);
            d.Table = Node(deck, "Turntable", foot);
            Bit(d.Table, "Race", Turned("fab race", 32, -0.5f, 0f, -0.5f, 1.75f, 0f, 1.75f, 0.1f, 1.6f, 0.3f, 1.5f, 0.3f, 0f), plate, Vector3.zero, P(-90f, 0f, 0f));
            Bit(d.Table, "Race edge", Turned("fab race edge", 32, -0.06f, 1.7f, -0.06f, 1.8f, 0.03f, 1.8f, 0.03f, 1.7f), edge, Vector3.zero, P(-90f, 0f, 0f));
            for (int k = 0; k < 18; k++) Bit(d.Table, "Tooth", MeshKit.Box(P(0.2f, 0.26f, 0.2f)), steel, Quaternion.Euler(0f, k * 20f, 0f) * P(0f, -0.26f, 1.8f), P(0f, k * 20f, 0f));
            for (int e = -1; e <= 1; e += 2) Bit(d.Table, "Cheek", Foundry.Hull("fab cheek", Rib(-1.1f, 0.3f, 0.6f, 0.08f), Rib(0f, 0.36f, 1.7f, 0.12f, 0.5f), Rib(0.9f, 0.3f, 0.7f, 0.08f)), hull, P(e * 0.85f, 0.7f, 0f));
            Works("Storage_Tank", 0.16f).Fill(1.1f, 1.1f, 1.7f).Put(d.Table, P(0f, 0.8f, -1.3f), P(0f, 90f, 0f));
            Kitbash.Join(d.Table);

            Transform upper = Node(deck, "Boom", foot + P(0f, 1.2f, 0f)), lower = Node(upper, "Jib", P(0f, 0f, 4.6f)), hand = Node(lower, "Boom head", P(0f, 0f, 4f));
            Bone(upper, 4.6f, 1.15f, 1.25f, 0.8f);
            Bone(lower, 4f, 0.85f, 0.95f, 0.75f);
            Of("Cylinderical_Joint", steel).Fill(1.5f, 1.1f, 1.1f).Put(upper);
            Of("Cylinderical_Joint", steel).Fill(1.25f, 0.95f, 0.95f).Put(lower);
            Of("Cylinderical_CoreShort", plate).Fill(1f, 1f, 0.8f).Put(hand);
            Kitbash.Join(upper, lower); Kitbash.Join(lower, hand);
            d.Arm = Bones.Arm(upper, lower, hand, 1.7f, 0.6f);
            d.Arm.Elbow = Vector3.up;
            for (int e = -1; e <= 1; e += 2) Ram(Bones, upper, P(e * 0.45f, 0.75f, 1.2f), lower, P(e * 0.35f, 0.62f, 0.9f), 2.6f, 0.15f, iron, steel);

            d.Rack = Node(deck, "Rack mouth", i == 0 ? P(4.1f, 2.2f, 2.6f) : P(-4.1f, 2.2f, -3f));
            for (int k = 0; k < d.Builders.Length; k++) d.Builders[k] = Builder(P(0.8f, 5f, i == 0 ? 6.2f - 2.3f * k : -1.6f - 1.8f * k), k);

            d.Mount = Node(hand, "Mount", P(0f, 0f, 0.35f));
            BuildRam(d); BuildCutter(d); BuildCannon(d);
        }

        /// <summary>A builder arm, hung from the gantry: two thin bones and a wrist, with a claw on some and a welding head on the rest.</summary>
        Skeleton.Limb Builder(Vector3 at, int k)
        {
            Transform a = Node(deck, "Builder", at), b = Node(a, "Builder fore", P(0f, 0f, 3f)), g = Node(b, "Builder wrist", P(0f, 0f, 2.8f));
            Of("MeteorMantis_Arm", plate).Fill(0.36f, 0.46f, 3f).Put(a, P(0f, 0f, 1.5f));
            Of("Cylinderical_Joint", steel).Fill(0.6f, 0.6f, 0.6f).Put(a);
            Of("Cylinderical_Joint", steel).Fill(0.44f, 0.4f, 0.4f).Put(b);
            Bit(b, "Boom", Foundry.Hull("fab boom", Rib(0f, 0.28f, 0.32f, 0.07f), Rib(2.7f, 0.15f, 0.17f, 0.04f)), hull);
            Bit(b, "Edge", MeshKit.Box(P(0.05f, 0.05f, 2.3f)), edge, P(0f, 0.16f, 1.25f), P(1.6f, 0f, 0f));
            Kitbash.Join(a, b); Kitbash.Join(b, g);
            if (k == 1)
            {
                Bit(g, "Torch", Turned("fab torch", 10, -0.1f, 0f, -0.1f, 0.16f, 0.3f, 0.14f, 0.4f, 0.07f, 0.8f, 0.04f, 0.8f, 0f), steel);
                Bit(g, "Tip", Turned("fab torch tip", 8, 0.78f, 0f, 0.78f, 0.05f, 0.9f, 0.02f, 0.9f, 0f), Look.Glow(new Color(1f, 0.25f, 0.08f), 2.2f));
            }
            else for (int c = 0; c < 3; c++) Bit(g, "Claw", Foundry.Rod("fab claw" + c, 5, 0.07f, 0.03f, Vector3.zero, Forge.Polar(c * Tunnel.TwoPi / 3f, 0.3f, 0.24f), Forge.Polar(c * Tunnel.TwoPi / 3f, 0.16f, 0.6f)), steel);
            Kitbash.Join(g);
            Skeleton.Limb l = Bones.Arm(a, b, g, 2f, 0.65f);
            l.Elbow = P(-0.3f, 1f, 0f);
            return l;
        }

        static Tool Begin(Side d, int kind, string name, float muzzle)
        {
            var t = d.Tools[kind] = new Tool { Root = Node(d.Mount, name) };
            t.Muzzle = Node(t.Root, "Muzzle", P(0f, 0f, muzzle));
            return t;
        }

        static Transform Add(Tool t, string name, Vector3 at, Vector3 turn = default)
        {
            Transform p = Node(t.Root, name, at, turn);
            t.Pieces.Add(new Stock { T = p, Home = at, Turn = p.localRotation });
            return p;
        }

        static void Close(Tool t)
        {
            foreach (Stock p in t.Pieces) { Kitbash.Join(p.T); p.T.gameObject.SetActive(false); }
        }

        void BuildRam(Side d)
        {
            Tool t = Begin(d, Rams, "Ram", 1.9f);
            Bit(Add(t, "Breech", P(0f, 0f, 0.1f)), "Breech", Turned("fab breech", 22, -0.4f, 0f, -0.4f, 0.9f, 0.3f, 1.05f, 0.5f, 1.05f, 0.5f, 0f), iron);
            Bit(Add(t, "Barrel", P(0f, 0f, 0.5f)), "Barrel", Turned("fab barrel", 22, 0f, 0f, 0f, 0.84f, 1.3f, 0.84f, 1.35f, 0.98f, 1.7f, 0.98f, 1.7f, 0.7f, 1.2f, 0.66f), steel);
            for (int k = 0; k < 2; k++)
            {
                Transform a = Add(t, "Accumulator", P((k * 2 - 1) * 1.05f, 0f, 0.6f));
                Works("Storage_Tank", 0.4f).Fill(0.5f, 0.5f, 1.7f).Put(a);
            }
            Punch.Head(t.Head = Add(t, "Head", P(0f, 0f, 1.75f)), steel, edge, iron);
            Close(t);
        }

        void BuildCutter(Side d)
        {
            Tool t = Begin(d, Cutters, "Cutter", 2.75f);
            Of("SpaceSphinx_Cannon", plate).Fill(1.2f, 1f, 1.7f).Put(Add(t, "Generator", P(0f, 0f, 0.5f)));
            Bit(Add(t, "Lens tube", P(0f, 0f, 1.2f)), "Tube", Turned("fab lens", 18, 0f, 0f, 0f, 0.34f, 1f, 0.27f, 1.1f, 0.4f, 1.5f, 0.3f, 1.5f, 0.16f, 1.2f, 0.12f), steel);
            for (int k = 0; k < 2; k++)
            {
                float e = k * 2 - 1;
                Transform v = Add(t, "Cooling vane", P(e * 0.62f, 0f, 0.9f));
                for (int f = 0; f < 5; f++) Bit(v, "Fin", MeshKit.Box(P(0.55f, 0.8f - 0.08f * f, 0.07f)), steel, P(e * 0.1f, 0f, f * 0.24f));
                Bit(v, "Feed", MeshKit.Box(P(0.07f, 0.1f, 1.1f)), Look.Glow(Torch, 1.6f), P(e * -0.1f, 0.44f, 0.45f));
            }
            Close(t);
        }

        void BuildCannon(Side d)
        {
            Tool t = Begin(d, Cannon, "Cannon", 3.7f);
            Of("Bridge_TurretLock", plate).Fill(1.5f, 1.4f, 1.5f).Put(Add(t, "Receiver", P(0f, 0f, 0.4f)));
            Bit(Add(t, "Barrel", P(0f, 0f, 1f)), "Barrel", Turned("fab gun", 18, 0f, 0f, 0f, 0.52f, 0.6f, 0.52f, 0.7f, 0.36f, 2.1f, 0.3f, 2.1f, 0.2f), iron);
            Bit(Add(t, "Brake", P(0f, 0f, 3f)), "Brake", Turned("fab brake", 18, 0f, 0.32f, 0f, 0.52f, 0.24f, 0.52f, 0.26f, 0.38f, 0.38f, 0.38f, 0.4f, 0.52f, 0.66f, 0.5f, 0.66f, 0.26f, 0.1f, 0.24f), steel);
            Transform m = Add(t, "Drum", P(0f, -0.95f, 0.5f));
            Bit(m, "Case", Turned("fab drum", 18, -0.6f, 0f, -0.6f, 0.62f, 0.6f, 0.62f, 0.6f, 0f), plate);
            for (int k = 0; k < 6; k++) Bit(m, "Round", Turned("fab round", 8, 0f, 0.13f, 0.14f, 0.11f, 0.3f, 0f), steel, Forge.Polar(k * Tunnel.TwoPi / 6f, 0.4f, 0.6f));
            Close(t);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool read = gate.Open(Core) && !dying;
            if (!dying) foreach (Skeleton.Hinge h in shutters) h.Aim = read ? 122f : 0f;
            scan.gameObject.SetActive(read && Mathf.Repeat(FightTime * 13f, 1f) > 0.12f);
            scan.localRotation = Quaternion.Euler(0f, 24f * Mathf.Sin(FightTime * 2.6f), 0f);
            eyeSeat.localRotation = Quaternion.Euler(0f, 0f, FightTime * (read ? 90f : 20f));
            float lean = 0f;
            foreach (Side d in sides) { PoseSide(d, dt); lean += d.Pull.z * d.S; }
            if (!dying) sway.Aim = Mathf.Clamp(lean * 2.5f, -7f, 7f);
            // The trolley goes to whichever end the work is at, and stops there.
            float to = dying ? 0f : 4.4f * Mathf.Sign(Mathf.Sin(FightTime * 0.9f));
            Vector3 at = trolley.localPosition;
            at.z = Mathf.MoveTowards(at.z, to, dt * 3.4f * Mathf.Clamp01(Mathf.Abs(to - at.z) + 0.1f));
            trolley.localPosition = at;
        }

        void PoseSide(Side d, float dt)
        {
            Vector3 along = d.Mount.position - d.Table.position;
            along = deck.InverseTransformDirection(along); along.y = 0f;
            if (along.sqrMagnitude > 0.01f) d.Table.localRotation = Quaternion.Slerp(d.Table.localRotation, Quaternion.LookRotation(along), 1f - Mathf.Exp(-dt * 9f));
            if (dying) return;
            d.Punches.RemoveAll(p => p == null || p.Dead);
            Vector3 mark = d.Mark ?? (PlayerReady ? G.Player.Position : Vector3.zero);
            bool struck = false;
            d.Pull = Vector3.zero;
            if (d.Punches.Count > 0)
            {
                Punch p = d.Punches[0];
                mark = p.Target;
                struck = d.Punches.Exists(q => q.Extended);
                // Drawn back while it warns, thrown in behind the blow.
                d.Pull = P(0f, 0f, p.Gone ? -1.5f : 1.7f * p.Wind);
            }
            Tool now = want == None ? null : d.Tools[want];
            bool building = now != null && now.Got < 1f;
            // To be worked on, the boom is swung in under the gantry.
            Vector3 at = building ? d.Bench : d.Rest + P(0f, Mathf.Clamp(mark.y * 0.09f, -0.7f, 0.7f), 0f);
            d.Arm.Reach = Seen(at + d.Pull);
            Vector3 way = building ? P(d.S * -0.3f, -0.1f, -1f) : mark - d.Mount.position;
            d.Aim = Quaternion.Slerp(d.Aim, Quaternion.LookRotation(way, Vector3.up), 1f - Mathf.Exp(-dt * 11f));
            d.Mount.rotation = d.Aim;
            Vector3 grip = Vector3.zero;
            bool clear = true;
            foreach (Tool t in d.Tools) if (t != now && t.Got > 0f) clear = false;
            foreach (Tool t in d.Tools)
            {
                float was = t.Got;
                t.Got = Mathf.MoveTowards(t.Got, t == now && clear ? 1f : t == now ? t.Got : 0f, dt * quick / (t == now ? 1.25f : 0.45f));
                if (was == 0f && t.Got == 0f) continue;
                Fit(d, t, ref grip);
            }
            Work(d, building, grip);
            Tool ram = d.Tools[Rams];
            if (ram.Got >= 1f) ram.Head.gameObject.SetActive(!struck);
        }

        /// <summary>The builder arms: one with the piece that is coming, one welding on the last, one going back to the rack. With nothing to build they sort stock.</summary>
        void Work(Side d, bool building, Vector3 grip)
        {
            bool held = grip != Vector3.zero;
            for (int k = 0; k < d.Builders.Length; k++)
            {
                Vector3 at;
                if (building && k == 0 && held) at = deck.InverseTransformPoint(grip);
                else if (building && k == 1)
                {
                    float a = Mathf.Floor(FightTime * 5f) * 2.4f;
                    at = deck.InverseTransformPoint(d.Mount.position) + P(Mathf.Cos(a) * 0.9f, 0.9f, 0.4f * Mathf.Sin(a));
                    if (Random.value < Time.deltaTime * 14f) Effects.I.Sparks(d.Builders[k].Grip.position, Flash, 2);
                }
                else
                {
                    // Set down, held, and on to the next: each arm at its own time.
                    float step = Mathf.Floor(FightTime * 0.75f + k * 0.37f + d.S), along = Forms.Hash((int)step + 40, k) - 0.5f, down = Mathf.Repeat(FightTime * 0.75f + k * 0.37f + d.S, 1f) < 0.55f ? 0f : 1f;
                    at = d.Rack.localPosition + P(d.S * 0.5f * k, 0.3f + 1.1f * down, along * 3.4f);
                }
                d.Builders[k].Reach = at;
            }
        }

        /// <summary>Each piece in turn comes up out of the rack, over the shoulder, and home against its bolts; or goes back the same way.</summary>
        void Fit(Side d, Tool t, ref Vector3 grip)
        {
            int n = t.Pieces.Count;
            for (int k = 0; k < n; k++)
            {
                Stock p = t.Pieces[k];
                float u = Mathf.Clamp01((t.Got * (n + 1f) - k) * 0.5f), e = Tunnel.EaseInOut(u);
                p.T.gameObject.SetActive(u > 0.02f);
                Vector3 home = t.Root.TransformPoint(p.Home), rack = d.Rack.position, over = Vector3.Lerp(rack, home, 0.5f) + Vector3.up * 2.2f;
                p.T.position = Vector3.Lerp(Vector3.Lerp(rack, over, e), Vector3.Lerp(over, home, e), e);
                p.T.localRotation = Quaternion.Slerp(Quaternion.Euler(70f, d.S * 90f, 40f), p.Turn, e);
                if (u > 0.05f && u < 1f) grip = p.T.position + Vector3.up * 0.5f;
                bool home1 = u >= 1f;
                if (home1 && !p.In)
                {
                    Effects.I.Sparks(home, Flash, 7);
                    AudioHub.I.Play(Sfx.Hit, 0.4f, 0.7f + 0.12f * k);
                    d.Arm.Kick(Way(P(0f, -1.6f, 0.8f)));
                }
                p.In = home1;
            }
        }

        protected override void OnHurt(float share) => sway.Kick(Random.value < 0.5f ? 8f : -8f);

        protected override void OnHalved() => Bones.Jolt(1.2f);

        // ---------------------------------------------------------------- what it does

        /// <summary>The shutters open, the old weapons go back and the next are built; they are shut again before they are used.</summary>
        IEnumerator Change(int kind)
        {
            want = kind;
            gate.Show(3f);
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.7f + 0.15f * kind);
            yield return Wait(3f);
            Warn();
            yield return Wait(0.25f);
        }

        void Swing(int i, float angle, float warn)
        {
            Side d = sides[i];
            Punch p = Punch.Create(G.HazardRoot, d.Tools[Rams].Muzzle, angle, warn, steel, edge, iron);
            d.Punches.Add(p);
            G.AddHazard(p);
        }

        /// <summary>One arm and then the other, where you are and then where you are going, and both at once to end on, either side of you.</summary>
        IEnumerator RamSet(int count)
        {
            float before = PlayerReady ? G.Player.Angle : 0f;
            for (int k = 0; k < count; k++)
            {
                float a = PlayerReady ? G.Player.Angle : before, ahead = Mathf.Clamp(Tunnel.Delta(before, a), -0.7f, 0.7f);
                Swing(k % 2, Tunnel.Wrap(a + (k % 2 == 0 ? 0f : ahead)), 0.85f);
                before = a;
                yield return Wait(0.72f);
            }
            yield return Wait(0.35f);
            float at = PlayerReady ? G.Player.Angle : before;
            Swing(0, Tunnel.Wrap(at + 0.52f), 1f); Swing(1, Tunnel.Wrap(at - 0.52f), 1f);
            yield return Wait(1.7f);
        }

        /// <summary>Two beams across from each other, turning together: fly between them, and turn when they turn.</summary>
        IEnumerator CutSet(float hold, bool back)
        {
            float at = PlayerReady ? G.Player.Angle : 0f, way = Random.value < 0.5f ? 1f : -1f;
            torches = Torches.Create(G.HazardRoot, sides[0].Tools[Cutters].Muzzle, sides[1].Tools[Cutters].Muzzle, Tunnel.Wrap(at + Mathf.PI * 0.5f), way * 1.15f, 1.2f, hold, back, Torch);
            G.AddHazard(torches);
            while (torches != null && !torches.Dead)
            {
                for (int i = 0; i < 2; i++) sides[i].Mark = torches.Target(i);
                yield return null;
            }
            foreach (Side d in sides) d.Mark = null;
            torches = null;
        }

        /// <summary>Salvo after salvo from one arm and the other, and a ring with one way through it.</summary>
        IEnumerator GunSet(int salvoes)
        {
            for (int k = 0; k < salvoes; k++)
            {
                Side d = sides[k % 2];
                Tool t = d.Tools[Cannon];
                float a = PlayerReady ? G.Player.Angle : 0f;
                d.Mark = Tunnel.Ring(a);
                for (float w = 0f; w < 0.42f; w += Time.deltaTime) { if (Random.value < 0.4f) Effects.I.Sparks(t.Muzzle.position, Flash, 1); yield return null; }
                int half = k % 2 == 0 ? 1 : 2;
                for (int j = -half; j <= half; j++) G.Shots.FireEnemy(t.Muzzle.position, a + j * 0.36f, 17f, 1.7f);
                d.Arm.Kick(Way(P(d.S * 2f, 2.5f, 13f)));
                sway.Kick(d.S * -14f);
                Vfx.I.Fireball(t.Muzzle.position, 0.7f, Flash);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.75f);
                Juice.I.Shake(0.15f);
                yield return Wait(0.3f);
            }
            foreach (Side d in sides) d.Mark = null;
            yield return RingVolley(20, 74f, 13f);
            yield return Wait(0.8f);
        }

        protected override IEnumerator Round()
        {
            yield return Change(Rams);
            yield return RamSet(Halved ? 6 : 4);
            yield return Change(Cutters);
            yield return CutSet(Halved ? 4.2f : 2.8f, Halved);
            yield return Change(Cannon);
            yield return GunSet(Halved ? 6 : 4);
        }

        /// <summary>It stops waiting to read: all three sets, one straight after another, built at twice the speed with the shutters closed.</summary>
        protected override IEnumerator HalfTime()
        {
            quick = 2f;
            for (int kind = 0; kind < 3; kind++)
            {
                want = kind;
                AudioHub.I.Play(Sfx.PowerUp, 0.6f, 1f + 0.2f * kind);
                yield return Wait(1.05f);
                yield return kind == Rams ? RamSet(2) : kind == Cutters ? CutSet(1.8f, false) : GunSet(2);
            }
            quick = 1.35f;
        }

        // ---------------------------------------------------------------- the end

        /// <summary>One of a pair of hands, as big as its own: a wrist, a palm, four fingers and a thumb, bare metal. Every piece starts out of sight.</summary>
        void BuildHand(Transform bench, float s)
        {
            Transform h = Node(bench, "New hand", P(s * 1.9f, -0.6f, 0f), P(-62f, s * 8f, 0f));
            Transform Next(Transform on, string name, Vector3 at, Vector3 turn = default) { Transform t = Node(on, name, at, turn); t.gameObject.SetActive(false); pair.Add(t); return t; }
            Bit(Next(h, "Wrist", P(0f, 0f, -0.7f)), "Wrist", Turned("fab wrist", 16, -0.4f, 0f, -0.4f, 0.44f, 0.2f, 0.4f, 0.3f, 0.52f, 0.5f, 0.52f, 0.5f, 0f), steel);
            Transform palm = Next(h, "Palm", Vector3.zero);
            Bit(palm, "Palm", Foundry.Hull("fab palm", Rib(-0.2f, 0.9f, 0.42f, 0.12f), Rib(0.5f, 1.3f, 0.5f, 0.14f), Rib(1f, 1.35f, 0.4f, 0.12f)), plate);
            for (int k = 0; k < 5; k++)
            {
                bool thumb = k == 4;
                float u = thumb ? 0.5f : 0.75f - 0.08f * Mathf.Abs(k - 1.4f);
                Transform a = Next(palm, "Finger", thumb ? P(s * -0.68f, 0f, 0.2f) : P((k - 1.5f) * 0.36f, 0f, 1.05f), thumb ? P(0f, s * -48f, 0f) : default), b = Next(a, "Tip", P(0f, 0f, u));
                Mesh bone = Foundry.Hull("fab finger" + u, Rib(0f, 0.24f, 0.26f, 0.06f), Rib(u - 0.06f, 0.2f, 0.22f, 0.06f));
                Bit(a, "Bone", bone, steel); Bit(b, "Bone", bone, steel);
                Bit(a, "Pin", Turned("fab pin", 10, -0.17f, 0f, -0.17f, 0.12f, 0.17f, 0.12f, 0.17f, 0f), iron, Vector3.zero, P(0f, 90f, 0f));
                fingers.Add(Bones.Bend(a, Vector3.left, 0f, 80f, 1f, 0.7f)); fingers.Add(Bones.Bend(b, Vector3.left, 0f, 80f, 1f, 0.7f));
            }
        }

        /// <summary>She starts on another builder, gets as far as the hands, and stops.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            foreach (Side d in sides)
            {
                foreach (Punch p in d.Punches) if (p != null && !p.Dead) p.Remove();
                if (want != None && d.Tools[want].Got > 0f) Bones.Shed(d.Tools[want].Root, P(d.S * 2.5f, 1f, -3f));
                d.Arm.Reach = Seen(P(d.S * 5.8f, -2.2f, -2f));
            }
            if (torches != null && !torches.Dead) torches.Remove();
            Bones.Jolt(1.4f);
            foreach (Skeleton.Hinge h in shutters) h.Aim = 122f;
            scan.gameObject.SetActive(false);
            yield return Wait(0.7f);
            Transform bench = NewNode("Bench");
            bench.localPosition = P(0.3f, 0.7f, -3.8f);
            bench.localRotation = Quaternion.Euler(4f, 180f, 0f);
            // Over the deck, between the turntables, where the arms of both ends reach. Its +x is your left.
            BuildHand(bench, 1f); BuildHand(bench, -1f);
            int half = pair.Count / 2;
            for (int k = 0; k < half; k++)
            {
                float took = Mathf.Lerp(0.22f, 0.13f, k / (float)half);
                // Two at a time, one from each side, set down where the last one was.
                Transform[] piece = { pair[k], pair[k + half] };
                Vector3[] home = { piece[0].localPosition, piece[1].localPosition };
                foreach (Transform t in piece) t.gameObject.SetActive(true);
                for (float t = 0f; t < took; t += Time.deltaTime)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 to = piece[i].parent.TransformPoint(home[i]), from = sides[i].Rack.position + Vector3.up * 1.5f;
                        piece[i].position = Vector3.Lerp(from, to, Tunnel.EaseOut(t / took));
                        for (int b = 0; b < 3; b++) sides[i].Builders[b].Reach = deck.InverseTransformPoint(piece[i].position + P(0.7f * (b - 1), 0.6f, 0.3f));
                    }
                    yield return null;
                }
                for (int i = 0; i < 2; i++) { piece[i].localPosition = home[i]; Effects.I.Sparks(piece[i].position, Flash, 4); }
                AudioHub.I.Play(Sfx.Hit, 0.4f, 0.8f + 0.04f * k);
            }
            // They try themselves: half shut, and no further.
            foreach (Skeleton.Hinge f in fingers) f.Aim = 38f;
            foreach (Side d in sides) for (int b = 0; b < 3; b++) d.Builders[b].Reach = Seen(P(d.S * (2.6f + b), 2.2f, -3f));
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f);
            yield return Wait(0.75f);
            Bones.Pace = 0.25f;
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.4f);
            yield return GoDark(1.3f);
            yield return Wait(0.7f);
            Bones.Pace = 1f;
            foreach (Side d in sides) { d.Arm.Limp = true; foreach (Skeleton.Limb b in d.Builders) b.Limp = true; }
            keel.Limp = true;
            yield return Wait(0.6f);
            Blast(5f);
        }
    }

    /// <summary>A Fabricator's ram (RSG-T139): out of the barrel on its arm, through the ring in three stages of steel, held there, and back. Solid.</summary>
    public sealed class Punch : Standing
    {
        const float Half = 0.15f, Shot = 0.13f, Back = 0.28f;
        Transform muzzle, head;
        readonly Transform[] stages = new Transform[3];
        MeshRenderer mark;
        float angle;

        public static Punch Create(Transform parent, Transform muzzle, float angle, float warn, Material steel, Material band, Material iron)
        {
            Punch p = New<Punch>(parent, "Punch", warn, 0.26f, true);
            p.muzzle = muzzle; p.angle = angle;
            p.mark = Mark(p.transform, angle, Half);
            p.head = Node(p.transform, "Head");
            Head(p.head, steel, band, iron);
            for (int k = 0; k < p.stages.Length; k++)
            {
                float r = 0.62f - 0.13f * k;
                // One long: stretched to what is showing of it.
                p.stages[k] = Node(p.transform, "Stage");
                Bit(p.stages[k], "Tube", Turned("punch stage" + k, 16, 0f, 0f, 0f, r, 1f, r, 1f, 0f), k % 2 == 0 ? steel : iron);
            }
            p.Draw(0f);
            return p;
        }

        /// <summary>The block on the end: a studded face on a neck. Its face is at z 1.</summary>
        public static void Head(Transform on, Material steel, Material band, Material iron)
        {
            Bit(on, "Block", Turned("punch head", 20, 0f, 0f, 0f, 0.6f, 0.25f, 1.12f, 0.85f, 1.12f, 1f, 0.96f, 1f, 0f), steel);
            Bit(on, "Band", Turned("punch band", 20, 0.78f, 1.12f, 0.78f, 1.15f, 0.86f, 1.15f, 0.86f, 1.11f), band);
            for (int k = -1; k <= 1; k++) Bit(on, "Bar", Foundry.Hull("punch bar" + k * k, Rib(-0.1f, 0.42f, 1.75f - 0.5f * k * k, 0.06f), Rib(0.26f, 0.14f, 1.6f - 0.5f * k * k, 0.03f)), iron, P(k * 0.52f, 0f, 1f));
            for (int k = 0; k < 12; k++) Bit(on, "Rib", MeshKit.Box(P(0.16f, 0.12f, 0.36f)), iron, Forge.Polar(k * Tunnel.TwoPi / 12f, 1.12f, 0.54f), P(0f, 0f, k * 30f));
        }

        public Vector3 Target => Tunnel.Ring(angle);
        /// <summary>0 to 1 while it is drawn back; Gone once it has been let go.</summary>
        public float Wind => Mathf.SmoothStep(0f, 1f, Warned01 * 1.6f);
        public bool Gone => Age > WarnTime - Shot;
        public bool Extended => Out > 0.01f;
        float Out => Age < WarnTime ? Mathf.Clamp01(1f - (WarnTime - Age) / Shot) : 1f - Tunnel.EaseInOut(Mathf.Clamp01((Age - LiveTo) / Back));

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            return r > 0.72f && r < 1.3f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + hull / Mathf.Max(0.5f, r);
        }

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime && Blink;
            bool show = muzzle != null && Extended;
            head.gameObject.SetActive(show);
            foreach (Transform s in stages) s.gameObject.SetActive(show);
            if (!show) return;
            Vector3 from = muzzle.position, way = Target - from;
            // A little through the ring, so that the whole block is what stands there.
            float far = (way.magnitude + 0.9f) * Out;
            Quaternion q = Quaternion.LookRotation(way);
            way.Normalize();
            head.SetPositionAndRotation(from + way * (far - 1f), q);
            for (int k = 0; k < stages.Length; k++)
            {
                stages[k].SetPositionAndRotation(from + way * (far * k / 3f - (k == 0 ? 0.4f : 0.2f)), q);
                stages[k].localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, far / 3f + 0.2f - (k == 2 ? 0.7f : 0f)));
            }
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.55f, 1.2f);
            Effects.I.Sparks(Target, new Color(1f, 0.7f, 0.35f), 12);
            Juice.I.Shake(0.35f);
        }
    }

    /// <summary>The Fabricator's two cutting beams (RSG-T139), always across the ring from each other, turning as one, and in its later sets back again. Light: a roll goes through.</summary>
    public sealed class Torches : Standing
    {
        const float Half = 0.13f, Rest = 0.45f;
        readonly Transform[] muzzles = new Transform[2];
        readonly SoftBeam[] beams = new SoftBeam[2];
        readonly MeshRenderer[] marks = new MeshRenderer[4];
        float from, rate;
        bool back;
        Color color;

        public static Torches Create(Transform parent, Transform a, Transform b, float from, float rate, float warn, float hold, bool back, Color color)
        {
            Torches t = New<Torches>(parent, "Torches", warn, hold, false);
            t.muzzles[0] = a; t.muzzles[1] = b; t.from = from; t.rate = rate; t.back = back; t.color = color;
            for (int i = 0; i < 2; i++)
            {
                t.beams[i] = new SoftBeam(t.transform, color, 5);
                t.marks[i] = Mark(t.transform, from + i * Mathf.PI, Half);
                // And the way each will go.
                t.marks[i + 2] = Mark(t.transform, from + i * Mathf.PI + Mathf.Sign(rate) * 0.42f, 0.22f);
            }
            t.Draw(0f);
            return t;
        }

        float AngleAt(float at)
        {
            float u = Mathf.Clamp(at - WarnTime, 0f, Hold);
            if (!back) return from + rate * u;
            float leg = (Hold - Rest) * 0.5f;
            return from + rate * (u < leg ? u : leg - Mathf.Max(0f, u - leg - Rest));
        }

        public Vector3 Target(int i) => Tunnel.Ring(AngleAt(Age) + i * Mathf.PI);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, wide = Half + Mathf.Atan(hull / Mathf.Max(0.08f, r)), off = Tunnel.Delta(AngleAt(at), Mathf.Atan2(p.y, p.x));
            return r > 0.8f && r < 1.2f && (Mathf.Abs(off) < wide || Mathf.PI - Mathf.Abs(off) < wide);
        }

        /// <summary>Halfway between the two, on this side.</summary>
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float at = AngleAt(Age);
            return Tunnel.Wrap(at + Mathf.PI * 0.5f * Mathf.Sign(Tunnel.Delta(at, angle)));
        }

        protected override void Draw(float dt)
        {
            for (int k = 0; k < marks.Length; k++) marks[k].enabled = Age < WarnTime && (k < 2 ? Blink : !Blink);
            float power = Live ? 1f : Age < WarnTime ? 0f : 1f - Left01;
            for (int i = 0; i < 2; i++)
            {
                Vector3 a = muzzles[i] != null ? muzzles[i].position : new Vector3(0f, 0f, 14f), at = Target(i);
                beams[i].Show(a, a + (at - a) * 1.25f, at, Half * Tunnel.RingRadius * 0.8f, power, Age < WarnTime ? Warned01 : power, 1f);
                if (Live && Random.value < dt * 40f) Effects.I.Sparks(at, color, 2);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.5f); Juice.I.Shake(0.25f); }
    }
}
