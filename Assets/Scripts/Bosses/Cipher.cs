using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 76, THE PATTERN HALL: a sentinel with six arms (RSG-T139). A warship stood on its tail with three pairs of jointed arms down its
    /// flanks and a rack of pierced plates behind it. Each pair takes a plate and holds it up, one after another; then, in the same order,
    /// each swings its arms down and throws that plate at you as a wall of light, with the same hole in it. While it shows them, the power
    /// line down every arm is bare.
    /// </summary>
    public sealed class Cipher : KitBoss
    {
        const int Pairs = 3;
        const float Upper = 2.6f, Lower = 2.7f, PlateHalf = 1.5f, Forth = 2.9f;
        /// <summary>On a small plate, how big one ring radius is: the holes stand on it as they will stand on the wall.</summary>
        const float Scale = PlateHalf / CipherWall.Half;
        static readonly float[] High = { 4.1f, 0.6f, -2.9f };
        static readonly Color Line = new Color(0.3f, 1f, 0.8f), Memory = new Color(0.55f, 1f, 0.9f);

        sealed class Arm
        {
            public Skeleton.Limb Limb;
            public Transform Muzzle, Seat, Grip;
            public Part Part;
            public float Side, Y;
            public int Pair;
            public bool Locked;
            public MeshRenderer Eye;
            public Vector3 Held;
        }

        sealed class Sheet
        {
            public Transform T;
            public MeshFilter Face, Ribs;
            public readonly Transform[] Rim = new Transform[2];
            public readonly MeshRenderer[] Light = new MeshRenderer[2];
            public float[] Holes = { 0f };
            /// <summary>Up: 0 in the rack, 1 held out in front.</summary>
            public float Up;
            public bool Lit;
        }

        readonly Arm[] arms = new Arm[Pairs * 2];
        readonly Sheet[] sheets = new Sheet[Pairs];
        readonly Skeleton.Beat[] swing = new Skeleton.Beat[Pairs];
        readonly Transform[] doors = new Transform[2];
        readonly Timed bare = new Timed(1f);
        Skeleton.Float keel;
        Skeleton.Hinge crest;
        Transform ship, heartSeat;
        Material black, hull, plate, steel, bronze, worn, dark;
        float doorAt;
        bool firing, dying;
        int lastHole;

        protected override float Uptime => 0.33f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 2.7f;
            black = Skins.Of(Surface.Plate, new Color(0.075f, 0.08f, 0.095f), 2.6f, 0.05f);
            hull = Skins.Of(Surface.Plate, new Color(0.15f, 0.165f, 0.19f), 2.2f, 0.06f);
            plate = Skins.Of(Surface.Plate, new Color(0.165f, 0.18f, 0.2f), 1.8f, 0.07f);
            steel = Skins.Of(Surface.Plate, new Color(0.27f, 0.29f, 0.31f), 1.4f, 0.08f);
            bronze = Skins.Of(Surface.Plate, new Color(0.2f, 0.15f, 0.085f), 1.5f, 0.09f);
            worn = Skins.Of(Surface.Plate, new Color(0.52f, 0.43f, 0.27f), 1.2f, 0.12f);
            dark = Look.Lit(new Color(0.02f, 0.024f, 0.026f));

            ship = NewNode("Sentinel");
            ship.localRotation = Quaternion.Euler(4f, 180f, 0f);
            // The hall behind it is lit bronze: a dim green haze sets its black outline off.
            MeshKit.Child(NewNode("Haze"), "Halo", Look.HaloCard, Look.Halo(new Color(0.16f, 0.5f, 0.42f), 0.3f), P(0f, 0.5f, 14f), Vector3.zero, 26f);
            BuildTrunk();
            BuildChest();
            BuildRack();
            keel = Bones.Hang(ship, 0.45f, 0.62f);
            keel.Breath = 0.14f; keel.Roll = 0.4f;
            for (int i = 0; i < arms.Length; i++) BuildArm(i);
            for (int i = 0; i < Pairs; i++) { BuildSheet(i); swing[i] = new Skeleton.Beat(0.34f, 0.11f, 0.22f, 0.5f); }
            Guard(bare, Array.ConvertAll(arms, a => a.Part));
        }

        /// <summary>The warship on end, bow up, its keel toward you, with shoulder yokes across it at three heights.</summary>
        void BuildTrunk()
        {
            Transform t = Node(ship, "Trunk");
            if (Kitbash.Real && Fleet.Make(t, "GalacticLeopard", 8, Livery.Grey, 14.5f, 0.8f) is Transform stock)
            {
                stock.localPosition = P(0f, 0.7f, -1.1f);
                stock.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            else
            {
                Bit(t, "Hull", Foundry.Hull("cipher hull", Rib(-7f, 1.6f, 1.6f, 0.4f), Rib(-5f, 3f, 2.4f, 0.6f), Rib(0f, 2.7f, 2.6f, 0.6f), Rib(4f, 2f, 2f, 0.5f), Rib(7.6f, 0.5f, 0.7f, 0.2f)), black, P(0f, 0.5f, -1.1f), P(-90f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) Of("VoidWhale_Main_Wing", hull).Fill(1.6f, 0.4f, 3.4f).Mirror(s < 0).Put(t, P(s * 1.9f, -4.2f, -1.2f), P(-90f, 0f, 0f));
            }
            // A long keel plate down the front in lapped lengths, stopping short of the chest.
            for (int k = 0; k < 6; k++)
            {
                if (k == 2 || k == 3) continue;
                float y = 5.4f - k * 1.95f;
                Bit(t, "Keel", Foundry.Hull("cipher keel" + k, Rib(-0.95f, 1.5f - 0.12f * k, 0.36f, 0.1f), Rib(0.8f, 1.3f - 0.12f * k, 0.5f, 0.14f), Rib(1.05f, 0.9f - 0.1f * k, 0.36f, 0.1f)), k % 2 == 0 ? black : hull, P(0f, y, 0.55f), P(-90f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) Works("VoidWhale_Parts_Pipe", 0.22f).Fill(0.14f, 1.8f, 0.14f).Put(t, P(s * 0.85f, y, 0.5f));
            }
            foreach (float y in High)
            {
                Works("SpaceSphinx_MainPipe", 0.24f).Fill(0.8f, 3.6f, 0.8f).Put(t, P(0f, y, -0.15f), P(0f, 0f, 90f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Of("CraizanStar_Armor1", black).Fill(1.4f, 0.5f, 1.8f).Mirror(s < 0).Put(t, P(s * 1.75f, y + 0.62f, -0.1f), P(0f, 0f, s * -18f));
                    Bit(t, "Boss", Turned("cipher shoulder", 16, -0.2f, 0f, -0.2f, 0.66f, 0.2f, 0.7f, 0.42f, 0.56f, 0.42f, 0.3f, 0.3f, 0.24f, 0.3f, 0f), steel, P(s * 1.7f, y, 0f), P(0f, s * 90f, 0f));
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Of("SpaceExcalibur_Armor_01", hull).Fill(0.4f, 3.2f, 2f).Mirror(s < 0).Put(t, P(s * 1.25f, 2.4f, -0.1f), P(0f, 0f, s * -5f));
                Works("VoidWhale_Parts_Thruster", 0.24f).Fill(0.95f, 0.95f, 2f).Put(t, P(s * 0.9f, -7f, -1.1f), P(-90f, 0f, 0f));
            }
            Kitbash.Join(t);
            for (int s = -1; s <= 1; s += 2) Exhaust.Make(ship, 0.36f, 2.2f, new Color(0.4f, 0.95f, 0.85f), P(s * 0.9f, -8f, -1.1f), Quaternion.Euler(-90f, 0f, 0f));

            // In place of a head, a tall signal fin on a hinge.
            Transform c = Node(ship, "Crest", P(0f, 6.6f, -0.9f));
            Bit(c, "Fin", Foundry.Hull("cipher crest", Rib(-0.2f, 0.5f, 2f, 0.12f), Rib(1.4f, 0.4f, 2.3f, 0.12f), Rib(3.3f, 0.16f, 0.9f, 0.05f)), black, Vector3.zero, P(-90f, 0f, 0f));
            Works("Bridge_Antenna", 0.3f).Fill(0.12f, 2.6f, 0.12f).Pivot(0f, -1f, 0f).Put(c, P(0.3f, 1.2f, 0.4f), P(0f, 0f, -6f));
            Kitbash.Join(c);
            crest = Bones.Bend(c, P(1f, 0f, 0.3f), -14f, 14f, 1.3f, 0.3f);
        }

        /// <summary>The memory core in its chest, deep in a collar, behind two leaves that stay shut until every line is cut.</summary>
        void BuildChest()
        {
            Transform chest = Node(ship, "Chest", P(0f, 0.65f, 0.6f)), frame = Node(chest, "Frame");
            Bit(frame, "Well", Turned("cipher well", 20, 0.62f, 0.86f, 0.1f, 0.8f, -0.3f, 0.72f, -0.3f, 0f), dark);
            Bit(frame, "Collar", Turned("cipher collar", 20, -0.3f, 0.86f, -0.3f, 1.2f, 0.45f, 1.14f, 0.62f, 1f, 0.62f, 0.86f), steel);
            for (int k = 0; k < 6; k++) Bit(frame, "Clamp", Foundry.Hull("cipher clamp", Rib(-0.3f, 0.34f, 0.5f, 0.08f), Rib(0.5f, 0.3f, 0.42f, 0.08f), Rib(0.7f, 0.2f, 0.24f, 0.05f)), k % 2 == 0 ? black : bronze, Forge.Polar((k + 0.5f) * Mathf.PI / 3f, 1.12f, 0f), P(0f, 0f, k * 60f - 60f));
            Kitbash.Join(frame);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                doors[i] = Node(chest, "Leaf", P(s * 0.95f, 0f, 0.66f));
                Of("SpaceSphinx_ShieldPlate", hull).Fill(1.02f, 1.95f, 0.24f).Mirror(s < 0f).Put(doors[i], P(s * -0.48f, 0f, 0.04f));
                Bit(doors[i], "Edge", MeshKit.Box(P(0.1f, 1.7f, 0.2f)), steel, P(s * -0.92f, 0f, 0.1f));
                Kitbash.Join(doors[i]);
            }
            heartSeat = Node(chest, "Heart Seat");
            Heart("Memory core", 46, Memory, 0.3f);
            Ride(Core, heartSeat);
            for (int k = 0; k < 4; k++) Lamp(Core.T, Turned("cipher core ring" + k, 18, -0.03f, 0.42f + 0.08f * k, 0.02f, 0.48f + 0.08f * k, 0.06f, 0.42f + 0.08f * k), P(0f, 0f, -0.2f + 0.16f * k));
        }

        /// <summary>The rack behind its shoulders: a frame with the spare plates standing in it, lapped over each other.</summary>
        void BuildRack()
        {
            Transform r = Node(ship, "Rack", P(0f, 2.4f, -2.8f));
            for (int s = -1; s <= 1; s += 2)
            {
                Works("Bridge_Truss", 0.26f).Fill(0.5f, 7.4f, 0.5f).Put(r, P(s * 2.9f, 0f, 0f));
                Bit(r, "Stay", Foundry.Rod("cipher rack stay" + s, 7, 0.16f, 0.12f, P(s * 2.9f, 1.4f, 0f), P(s * 1.9f, 1.2f, 0.9f), P(s * 1f, 0.4f, 1.6f)), steel);
            }
            for (int k = 0; k < 6; k++)
                Bit(Node(r, "Spare", P(0f, 3.1f - k * 1.18f, -0.2f - 0.12f * k), P(-24f, 0f, (k % 3 - 1) * 1.2f)), "Plate",
                    Pierced.Plate("spare" + k % 3, 1.9f, 0.1f, 0.36f, new Vector2(-0.9f + 0.4f * (k % 3), 0.7f), new Vector2(0.8f, -0.3f + 0.3f * (k % 3))), k % 2 == 0 ? bronze : plate).localScale = P(1.45f, 0.9f, 1f);
            for (int k = 0; k < 6; k++)
            {
                Transform f = Node(r, "Spare frame", P(0f, 3.1f - k * 1.18f, -0.2f - 0.12f * k), P(-24f, 0f, (k % 3 - 1) * 1.2f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(f, "Rail", MeshKit.Box(P(5.6f, 0.2f, 0.3f)), steel, P(0f, s * 1.68f, 0f));
                    Bit(f, "Worn rail", MeshKit.Box(P(5.5f, 0.05f, 0.04f)), worn, P(0f, s * 1.68f + 0.08f, 0.16f));
                    Bit(f, "Side", MeshKit.Box(P(0.2f, 3.4f, 0.3f)), steel, P(s * 2.72f, 0f, 0f));
                }
            }
            Kitbash.Join(r);
        }

        void BuildArm(int i)
        {
            Arm a = arms[i] = new Arm { Pair = i / 2, Side = i % 2 * 2 - 1 };
            a.Y = High[a.Pair];
            float s = a.Side;
            Transform upper = Node(ship, "Upper arm", P(s * 1.95f, a.Y, 0f)), lower = Node(upper, "Forearm", P(0f, 0f, Upper)), hand = Node(lower, "Hand", P(0f, 0f, Lower));
            Of("Cylinderical_Joint", steel).Fill(0.72f, 0.8f, 0.72f).Put(upper);
            Of("VoidWhale_Parts_Arm", black).Fill(0.52f, 0.62f, Upper).Mirror(s < 0f).Put(upper, P(0f, 0f, Upper * 0.5f));
            Of("SpaceExcalibur_Armor_02", hull).Fill(0.15f, 0.62f, 1.7f).Mirror(s < 0f).Put(upper, P(s * 0.33f, 0f, Upper * 0.5f));
            Of("Cylinderical_Joint", steel).Fill(0.6f, 0.72f, 0.6f).Put(lower);
            Of("ProtonLegacy_Arm", black).Fill(0.44f, 0.5f, Lower).Mirror(s < 0f).Put(lower, P(0f, 0f, Lower * 0.5f));
            // A trough along the forearm, open on the side you see: the power line lies in it.
            for (int k = -1; k <= 1; k += 2) Bit(lower, "Trough", Foundry.Hull("cipher trough", Rib(-0.95f, 0.08f, 0.34f, 0.02f), Rib(0.95f, 0.08f, 0.28f, 0.02f)), plate, P(k * 0.2f, 0.3f, Lower * 0.45f), P(0f, 0f, k * -16f));
            for (int k = 0; k < 4; k++) Bit(lower, "Clip", MeshKit.Box(P(0.46f, 0.07f, 0.09f)), bronze, P(0f, 0.36f, 0.45f + k * 0.55f));
            a.Seat = Node(lower, "Line", P(0f, 0.34f, Lower * 0.45f));
            Kitbash.Join(lower, hand, a.Seat);
            Kitbash.Join(upper, lower);

            Transform grip = a.Grip = Node(hand, "Grip");
            Works("Storage_Clamp", 0.34f).Fill(0.6f, 0.7f, 0.8f).Put(grip, P(0f, 0f, 0.1f));
            for (int k = -1; k <= 1; k += 2) Bit(grip, "Finger", Foundry.Rod($"cipher finger{k} {s}", 6, 0.1f, 0.05f, P(0f, k * 0.24f, 0.2f), P(s * -0.2f, k * 0.34f, 0.5f), P(s * -0.36f, k * 0.12f, 0.78f)), steel);
            Bit(grip, "Emitter", Turned("cipher emitter", 12, -0.1f, 0.16f, 0.3f, 0.24f, 0.42f, 0.2f, 0.42f, 0.13f, 0.1f, 0.11f, 0.1f, 0f), plate, P(0f, 0f, 0.3f));
            Kitbash.Join(grip);
            a.Eye = Bit(grip, "Emitter light", Turned("cipher emitter light", 10, 0f, 0.11f, 0.04f, 0f), dark, P(0f, 0f, 0.5f)).GetComponent<MeshRenderer>();
            a.Muzzle = Node(grip, "Muzzle", P(0f, 0f, 0.8f));
            a.Limb = Bones.Arm(upper, lower, hand, 1.7f, 0.72f);
            a.Limb.Elbow = P(s, 0.35f, -0.3f);
            a.Held = Rest(a);

            a.Part = WeakPoint("Power line " + (i + 1), 0f, 0.36f, 13, Line, 0.6f, 0f, 1f);
            Ride(a.Part, a.Seat);
            Lamp(a.Part.T, Foundry.Rod("cipher line", 6, 0.075f, 0.075f, P(0f, 0f, -0.95f), P(0.06f, 0.02f, -0.45f), P(-0.05f, 0f, 0.1f), P(0.05f, 0.02f, 0.6f), P(0f, 0f, 1f)), Vector3.zero);
            Lamp(a.Part.T, Foundry.Rod("cipher line b", 5, 0.045f, 0.045f, P(0.1f, -0.03f, -0.9f), P(-0.06f, 0.03f, -0.2f), P(0.09f, 0f, 0.4f), P(-0.04f, 0f, 0.95f)), Vector3.zero);
        }

        void BuildSheet(int i)
        {
            Sheet s = sheets[i] = new Sheet { T = Node(ship, "Plate " + (i + 1)) };
            s.Face = Bit(s.T, "Face", Cut(s.Holes), bronze).GetComponent<MeshFilter>();
            s.Ribs = Bit(s.T, "Ribs", Ribbed(s.Holes), plate).GetComponent<MeshFilter>();
            // A heavy frame, worn bright along its outer corners, with bolted gussets; in the middle a boss, where no hole ever comes.
            Transform f = Node(s.T, "Frame");
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, k * 90f);
                Vector3 turn = P(0f, 0f, k * 90f);
                Bit(f, "Beam", Foundry.Hull("cipher beam", Rib(-0.22f, PlateHalf * 2f + 0.1f, 0.18f, 0.03f), Rib(-0.14f, PlateHalf * 2f + 0.24f, 0.28f, 0.05f), Rib(0.18f, PlateHalf * 2f + 0.24f, 0.28f, 0.05f), Rib(0.26f, PlateHalf * 2f + 0.1f, 0.18f, 0.03f)), steel, q * P(0f, PlateHalf, 0f), turn);
                Bit(f, "Worn edge", MeshKit.Box(P(PlateHalf * 2f + 0.06f, 0.045f, 0.05f)), worn, q * P(0f, PlateHalf + 0.1f, 0.24f), turn);
                Bit(f, "Gusset", MeshKit.Extrude("cipher gusset", new[] { new Vector2(0f, 0f), new Vector2(-0.62f, 0f), new Vector2(0f, -0.62f) }, 0.36f), plate, q * P(PlateHalf - 0.06f, PlateHalf - 0.06f, 0.02f), turn);
                for (int b = 0; b < 5; b++) Bit(f, "Bolt", Turned("cipher frame bolt", 6, 0f, 0.055f, 0.07f, 0.045f, 0.07f, 0f), worn, q * P((b - 2) * 0.62f, PlateHalf - 0.02f, 0.26f), turn);
            }
            Bit(f, "Boss", Turned("cipher boss", 20, -0.2f, 0f, -0.2f, 0.24f, -0.1f, 0.34f, 0.12f, 0.34f, 0.24f, 0.26f, 0.24f, 0.14f, 0.16f, 0.12f, 0.16f, 0f), steel);
            Bit(f, "Boss edge", Turned("cipher boss edge", 20, 0.2f, 0.25f, 0.2f, 0.29f, 0.25f, 0.27f, 0.25f, 0.23f), worn);
            Kitbash.Join(f);
            float r = CipherWall.Hole * Scale;
            for (int k = 0; k < 2; k++)
            {
                s.Rim[k] = Bit(s.T, "Rim", Turned("cipher plate rim", 24, -0.18f, r, -0.18f, r * 1.24f, 0.18f, r * 1.26f, 0.26f, r * 1.16f, 0.26f, r), steel);
                s.Light[k] = Bit(s.Rim[k], "Light", Turned("cipher plate light", 24, -0.06f, r, -0.04f, r * 0.9f, -0.04f, 0f), dark).GetComponent<MeshRenderer>();
            }
            Punch(s, s.Holes);
        }

        static Mesh Cut(float[] holes) => Pierced.Plate("cipher " + CipherWall.Key(holes), PlateHalf, 0.2f, CipherWall.Hole * Scale, Array.ConvertAll(holes, h => (Vector2)On(h, Scale, 0f)));

        /// <summary>The ribs on both faces of a plate, broken off wherever a hole goes through.</summary>
        static Mesh Ribbed(float[] holes) => MeshKit.Keep("cipher ribs " + CipherWall.Key(holes), () =>
        {
            var k = new MeshKit();
            float clear = CipherWall.Hole * Scale * 1.22f;
            const float low = 0.09f, high = 0.2f, wide = 0.075f, top = 0.04f, end = PlateHalf - 0.12f;
            for (int way = 0; way < 2; way++)
                for (int i = -3; i <= 3; i++)
                {
                    float u = i * 0.4f;
                    // Every other one across, so that the panels are longer than they are high.
                    if (way == 0 && i % 2 != 0) continue;
                    Vector3 V(float along, float aside, float z) => way == 0 ? P(along, u + aside, z) : P(u + aside, along, z);
                    void Bar(float a, float b)
                    {
                        if (b - a < 0.12f) return;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 a0 = V(a, -wide, s * low), a1 = V(a, wide, s * low), b0 = V(b, -wide, s * low), b1 = V(b, wide, s * low);
                            Vector3 c0 = V(a + 0.04f, -top, s * high), c1 = V(a + 0.04f, top, s * high), d0 = V(b - 0.04f, -top, s * high), d1 = V(b - 0.04f, top, s * high);
                            k.Quad(c0, d0, d1, c1, P(0f, 0f, s));
                            k.Quad(a0, b0, d0, c0, V(0f, -1f, 0f) - V(0f, 0f, 0f));
                            k.Quad(a1, b1, d1, c1, V(0f, 1f, 0f) - V(0f, 0f, 0f));
                            k.Quad(a0, a1, c1, c0, V(-1f, 0f, 0f) - V(0f, 0f, 0f));
                            k.Quad(b0, b1, d1, d0, V(1f, 0f, 0f) - V(0f, 0f, 0f));
                        }
                    }
                    var gaps = new List<Vector2>();
                    foreach (float h in holes)
                    {
                        Vector3 c = On(h, Scale, 0f);
                        float along = way == 0 ? c.x : c.y, off = Mathf.Max(0f, Mathf.Abs((way == 0 ? c.y : c.x) - u) - wide);
                        if (off < clear) { float w = Mathf.Sqrt(clear * clear - off * off); gaps.Add(new Vector2(along - w, along + w)); }
                    }
                    gaps.Sort((a, b) => a.x.CompareTo(b.x));
                    float from = -end;
                    foreach (Vector2 g in gaps) { Bar(from, Mathf.Min(g.x, end)); from = Mathf.Max(from, g.y); }
                    Bar(from, end);
                }
            return k.Build("cipher ribs");
        });

        static void Punch(Sheet s, float[] holes)
        {
            s.Holes = holes;
            s.Face.sharedMesh = Cut(holes);
            s.Ribs.sharedMesh = Ribbed(holes);
            for (int k = 0; k < 2; k++)
            {
                s.Rim[k].gameObject.SetActive(k < holes.Length);
                if (k < holes.Length) s.Rim[k].localPosition = On(holes[k], Scale, 0f);
            }
        }

        // ---------------------------------------------------------------- how it moves

        static Vector3 Rest(Arm a) => P(a.Side * (3.5f - 0.25f * a.Pair), a.Y - 1.15f, 1.9f);

        protected override void Pose(float dt)
        {
            float bow = 0f, back = 0f;
            Material lit = Look.Glow(Line, 2.8f);
            for (int i = 0; i < Pairs; i++)
            {
                Skeleton.Beat b = swing[i];
                b.Tick(dt);
                bow += b.Blow; back += b.Draw;
                Sheet s = sheets[i];
                // Out of the rack, over the shoulder and down in front.
                float u = Tunnel.EaseInOut(s.Up);
                s.T.localPosition = Vector3.Lerp(P(0f, High[i] + 1.4f, -2.6f), P(0f, High[i] - 0.2f, Forth), u) + P(0f, 1.6f * Mathf.Sin(u * Mathf.PI) + b.Mix(0f, 0.9f, -1.2f), b.Mix(0f, -0.5f, 1.1f));
                s.T.localRotation = Quaternion.Euler(Mathf.Lerp(-70f, 0f, u) + b.Mix(0f, -22f, 30f), 0f, 0f);
                foreach (MeshRenderer l in s.Light) l.sharedMaterial = s.Lit ? lit : dark;
            }
            foreach (Arm a in arms) PoseArm(a, dt);
            doorAt = Mathf.MoveTowards(doorAt, CoreOpen && !dying && bare.Open(Core) ? 1f : 0f, dt * 3.4f);
            for (int i = 0; i < 2; i++) doors[i].localRotation = Quaternion.Euler(0f, (i * 2 - 1) * 118f * Tunnel.EaseInOut(doorAt), 0f);
            heartSeat.localRotation = Quaternion.Euler(0f, 0f, FightTime * 40f);
            if (dying) return;
            float look = PlayerReady ? Mathf.Cos(G.Player.Angle) : 0f;
            keel.Lean = P(bow * 7f - back * 4f, look * -5f, 0f);
            keel.Shift = P(0f, 0.12f * Mathf.Sin(FightTime * 0.4f), bow * 0.7f);
            crest.Aim = bow * -8f;
        }

        void PoseArm(Arm a, float dt)
        {
            if (a.Limb.Limp) return;
            if (!a.Locked)
            {
                Sheet s = sheets[a.Pair];
                Skeleton.Beat b = swing[a.Pair];
                float u = Tunnel.EaseInOut(s.Up);
                Vector3 rest = Rest(a) + P(0f, 0.1f * Mathf.Sin(FightTime * 0.8f + a.Pair * 1.3f + a.Side), 0f) + P(a.Side * b.Mix(0f, 0.7f, 0.5f), b.Mix(0f, 1.3f, -0.7f), b.Mix(0f, -0.4f, 0.9f));
                Vector3 hold = s.T.localPosition + s.T.localRotation * P(a.Side * (PlateHalf + 0.5f), 0f, -0.35f);
                a.Held = Vector3.Lerp(rest, hold, Mathf.Clamp01(u * 1.6f));
                Vector3 mark = (PlayerReady ? G.Player.Position : Vector3.zero) - a.Grip.position;
                a.Grip.rotation = Quaternion.Slerp(a.Grip.rotation, u > 0.4f ? ship.rotation * Quaternion.Euler(0f, a.Side * -70f, 0f) : Quaternion.LookRotation(mark), 1f - Mathf.Exp(-dt * 9f));
                a.Eye.sharedMaterial = firing || swing[a.Pair].Busy ? Look.Glow(Line, 2.6f) : dark;
            }
            a.Limb.Reach = a.Held;
        }

        protected override void OnPartDestroyed(Part p)
        {
            Arm a = Array.Find(arms, x => x.Part == p);
            a.Limb.Limp = true;
            a.Limb.Kick(P(a.Side * 3f, 2f, 1f));
            a.Eye.sharedMaterial = dark;
            Effects.I.Sparks(a.Seat.position, Line, 14);
            Effects.I.Burst(a.Seat.position, Line, 1.1f, 10, false);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 1.2f);
            keel.Kick(P(0f, 0f, 0.8f), P(0f, a.Side * 18f, a.Side * -14f));
            if (AnyPartAlive) return;
            CoreOpen = true;
            Guard(bare, Core);
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.9f);
        }

        protected override void OnHalved()
        {
            Bones.Jolt(1f);
            keel.Roll = 0.9f;
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.9f);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>One hole, or two well apart; never the same place twice running.</summary>
        float[] Pattern(bool two)
        {
            const float step = Mathf.PI / 4f;
            int at = lastHole = (lastHole + Random.Range(2, 7)) % 8;
            return two ? new[] { at * step, (at + Random.Range(3, 6)) % 8 * step } : new[] { at * step };
        }

        /// <summary>Every pair takes a plate and holds it out, and they light in turn, or all together.</summary>
        IEnumerator Draw(float each, bool together)
        {
            foreach (Sheet s in sheets) Punch(s, Pattern(Random.value < (Halved ? 0.25f : 0.4f)));
            bare.Show(together ? each + 1.2f : each * Pairs + 1.3f);
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.6f);
            yield return Lift(1f, 0.5f, 0.12f);
            for (int i = 0; i < Pairs; i++)
            {
                sheets[i].Lit = true;
                AudioHub.I.Play(Sfx.Ping, 0.7f, 0.8f + 0.2f * i);
                if (together) continue;
                yield return Wait(each);
                sheets[i].Lit = false;
            }
            if (together) { yield return Wait(each); foreach (Sheet s in sheets) s.Lit = false; }
            yield return Wait(0.3f);
        }

        IEnumerator Lift(float to, float seconds, float apart)
        {
            float[] from = Array.ConvertAll(sheets, s => s.Up);
            for (float t = 0f; t < seconds + apart * Pairs; t += Time.deltaTime)
            {
                for (int i = 0; i < Pairs; i++) sheets[i].Up = Mathf.Lerp(from[i], to, Mathf.Clamp01((t - i * apart) / seconds));
                yield return null;
            }
            foreach (Sheet s in sheets) s.Up = to;
        }

        /// <summary>The same three, in the order they were read, full size. A pair with its lines cut still throws, only without its arms.</summary>
        IEnumerator Cast(float every)
        {
            CipherWall last = null;
            for (int i = 0; i < Pairs; i++)
            {
                swing[i].Go();
                sheets[i].Lit = true;
                Warn();
                yield return Wait(0.42f);
                sheets[i].Lit = false;
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.8f + 0.12f * i);
                Juice.I.Shake(0.2f);
                G.AddHazard(last = CipherWall.Cast(G.HazardRoot, arms[i * 2].Muzzle, arms[i * 2 + 1].Muzzle, CentrePos.z - 3f, sheets[i].Holes, 0.95f, Line));
                StartCoroutine(PutBack(sheets[i]));
                if (i < Pairs - 1) yield return Wait(every - 0.42f);
            }
            yield return Until(last);
        }

        IEnumerator PutBack(Sheet s)
        {
            yield return Wait(0.45f);
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 0.6f) { s.Up = t; yield return null; }
            s.Up = 0f;
        }

        /// <summary>Its hands punch a line down the lane, one after another, each where you are or just beside it.</summary>
        IEnumerator Punches(int rows)
        {
            firing = true;
            yield return Wait(0.5f);
            for (int r = 0; r < rows; r++)
            {
                for (int i = 0; i < arms.Length; i++)
                {
                    Arm a = arms[r % 2 == 0 ? i : arms.Length - 1 - i];
                    if (!a.Part.Alive && AnyPartAlive) continue;
                    if (PlayerReady) G.Shots.FireEnemy(a.Muzzle.position, G.Player.Angle + (i % 2 == 0 ? 0f : 0.22f * a.Side), 19f, 1.1f);
                    a.Limb.Kick(P(0f, 0.4f, -3f));
                    Effects.I.Sparks(a.Muzzle.position, Line, 3);
                    AudioHub.I.Play(Sfx.Shot, 0.5f, 0.6f);
                    yield return Wait(0.15f);
                }
                yield return Wait(0.35f);
            }
            firing = false;
        }

        protected override IEnumerator Round()
        {
            yield return Draw(Halved ? 0.62f : 0.85f, false);
            yield return Cast(Halved ? 0.95f : 1.2f);
            yield return Wait(0.4f);
            yield return Punches(2);
            if (!Halved) yield break;
            yield return RingVolley(20, 70f, 13f);
            yield return Wait(0.4f);
        }

        /// <summary>All three at once, for as long as two were, and then thrown quicker than ever.</summary>
        protected override IEnumerator HalfTime()
        {
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.7f);
            yield return Draw(1.7f, true);
            yield return Cast(0.95f);
            yield return Wait(0.6f);
        }

        /// <summary>Its arms lock where they are, left to right; one more wall gets out, and all of that is hole.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            firing = false;
            foreach (Sheet s in sheets) s.Lit = false;
            // As you see it: the ship is turned about, so its own +x side is your left.
            foreach (int i in new[] { 1, 3, 5, 4, 2, 0 })
            {
                Arm a = arms[i];
                a.Limb.Limp = false;
                a.Held = Rest(a) + P(a.Side * 0.6f, 1.8f, 0.4f);
                a.Locked = true;
                a.Eye.sharedMaterial = Look.Glow(Line, 1f);
                a.Limb.Kick(P(0f, 5f, 0f));
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f + 0.05f * i);
                Effects.I.Sparks(a.Seat.position, Line, 6);
                yield return Wait(0.24f);
            }
            yield return Wait(0.5f);
            keel.Lean = P(12f, 0f, 0f);
            G.AddHazard(CipherWall.Cast(G.HazardRoot, arms[2].Muzzle, arms[3].Muzzle, CentrePos.z - 3f, new float[0], 1f, Line));
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.5f);
            yield return Wait(1.3f);
            keel.Limp = true;
            foreach (Arm a in arms) { a.Eye.sharedMaterial = dark; a.Limb.Limp = true; }
            yield return GoDark(1.8f);
        }
    }

    /// <summary>
    /// The Cipher's wall (RSG-T139): a lattice of light as wide as the lane and more, with the holes of the plate it was cast from. It hangs
    /// for a moment before its maker, then comes down the lane to the ring and through it. Light, so a roll goes through one, but the next
    /// is there before you can roll again. With no holes given it is a bare frame, and harmless.
    /// </summary>
    public sealed class CipherWall : Standing
    {
        /// <summary>In ring radii: half its width, and how big its holes are.</summary>
        public const float Half = 1.75f, Hole = 0.4f;
        const float Hang = 0.32f, Thin = 0.14f;
        Vector2[] holes;
        Transform left, right, wall;
        MeshRenderer lattice, frame;
        readonly MeshRenderer[] throws = new MeshRenderer[4];
        Color color;
        float fromZ;

        internal static string Key(float[] holes) => string.Join(" ", Array.ConvertAll(holes, a => Mathf.RoundToInt(a * Mathf.Rad2Deg).ToString()));

        public static CipherWall Cast(Transform parent, Transform left, Transform right, float fromZ, float[] at, float warn, Color color)
        {
            CipherWall w = New<CipherWall>(parent, "Cipher Wall", warn, Thin, false);
            w.left = left; w.right = right; w.fromZ = fromZ; w.color = color;
            w.holes = Array.ConvertAll(at, a => new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            w.wall = Node(w.transform, "Wall");
            if (at.Length > 0) w.lattice = Bit(w.wall, "Lattice", Pierced.Lattice("wall " + Key(at), Half, 24, 0.016f, Hole, w.holes), Look.Glow(color, 1.5f)).GetComponent<MeshRenderer>();
            w.frame = Bit(w.wall, "Frame", Pierced.Lattice("frame " + Key(at), Half, at.Length > 0 ? 4 : 1, 0.045f, Hole, w.holes), Look.Glow(color, 2.4f), P(0f, 0f, -0.01f)).GetComponent<MeshRenderer>();
            for (int i = 0; i < w.throws.Length; i++) w.throws[i] = Signals.Light(w.transform, "Throw", Signals.Ribbon);
            w.Draw(0f);
            return w;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (holes.Length == 0 || Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > Half + hull) return false;
            foreach (Vector2 c in holes) if ((p - c).magnitude < Hole - hull) return false;
            return true;
        }

        public override float LaneAt(float angle)
        {
            float best = float.NaN;
            if (Age < LiveTo)
                foreach (Vector2 c in holes)
                {
                    float a = Mathf.Atan2(c.y, c.x);
                    if (float.IsNaN(best) || Mathf.Abs(Tunnel.Delta(angle, a)) < Mathf.Abs(Tunnel.Delta(angle, best))) best = a;
                }
            return best;
        }

        protected override void Draw(float dt)
        {
            float u = Mathf.Clamp01((Age - Hang) / (WarnTime - Hang)), z = Age < WarnTime ? Mathf.Lerp(fromZ, 0f, u * (0.6f + 0.4f * u)) : -26f * (Age - WarnTime);
            wall.localPosition = new Vector3(0f, 0f, z);
            wall.localScale = Vector3.one * (Tunnel.ConeRadius(Mathf.Max(0f, z)) * Mathf.Lerp(0.18f, 1f, Tunnel.EaseOut(Mathf.Clamp01(Age / Hang))));
            if (lattice != null) lattice.enabled = Left01 < 0.5f;
            frame.enabled = Left01 < 0.8f;
            // While it opens, it is drawn out of the two hands to its corners.
            for (int i = 0; i < throws.Length; i++)
            {
                Transform hand = i < 2 ? left : right;
                bool on = hand != null && Age < Hang * 1.6f;
                throws[i].enabled = on;
                if (!on) continue;
                Vector3 a = hand.position, d = wall.TransformPoint(new Vector3(Mathf.Sign(a.x) * Half, (i % 2 * 2 - 1) * Half, 0f)) - a;
                throws[i].transform.SetPositionAndRotation(a, Quaternion.LookRotation(d, Vector3.Cross(d, Vector3.Cross(Signals.Eye - a, d))));
                throws[i].transform.localScale = new Vector3(0.35f, 1f, d.magnitude);
                Signals.Tint(throws[i], color * (1f - Age / (Hang * 1.6f)));
            }
        }

        protected override void OnStrike() => AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.2f);
    }
}
