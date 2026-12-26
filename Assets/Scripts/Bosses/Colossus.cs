using System.Collections;
using UnityEngine;
using static StarGyre.Shipwright;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 55, THE COLOSSUS (RSG-T134): a war mech built round a stock gunship hull, hooded in stone-faced armour and buried to the waist in rock it drags along with
    /// it, with two arms longer than the lane is wide and a hand on each as big as the ring. Both hands come through the ring together, ten fingers spread like
    /// spokes, and only the gaps between them are safe. The left palm holds its cannon: between one blow and the next it opens flat to fire, and there it can be hurt.
    /// </summary>
    public sealed class Colossus : KitBoss
    {
        static readonly Color Pale = new Color(1f, 0.9f, 0.62f);
        const float Upper = 10.4f, Fore = 10f;
        internal const float Palm = 3.3f, Gap = Mathf.PI / 5f;          // from finger to finger, all ten the same
        const int Digits = 5, Bones3 = 3;
        static readonly float[] Lengths = { 2.9f, 2.4f, 2f };

        sealed class Hand
        {
            public float Side;
            public Transform T, Cuff;
            public Skeleton.Limb Arm;
            public readonly Skeleton.Hinge[,] Digit = new Skeleton.Hinge[Digits, Bones3];
            public readonly bool[,] Lost = new bool[Digits, Bones3];
            public Vector3 At, Way;
            public Quaternion Turn = Quaternion.identity;
            public ColossusBlow Blow;
        }

        readonly Hand[] hands = { new Hand { Side = -1f }, new Hand { Side = 1f } };
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[2];
        readonly MeshRenderer[] eyes = new MeshRenderer[2];
        Skeleton.Float body;
        Transform frame, cannon;
        Material stone, pale, plate, steel, dark;
        float open, kick, sag, rubble;
        bool dying;

        protected override float Grade => 0.6f;
        protected override float Uptime => 0.4f;
        public override float Z => 18f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            stone = Skins.Of(Surface.Sand, new Color(0.4f, 0.34f, 0.25f), 3.4f, 0.12f);
            pale = Skins.Of(Surface.Sand, new Color(0.5f, 0.44f, 0.34f), 3f, 0.14f);
            plate = Skins.Of(Surface.Plate, new Color(0.27f, 0.25f, 0.22f), 2.4f, 0.07f);
            steel = Skins.Of(Surface.Plate, new Color(0.38f, 0.36f, 0.33f), 1.6f, 0.09f);
            dark = Skins.Of(Surface.Plate, new Color(0.11f, 0.1f, 0.095f), 2f, 0.03f);
            Body.Radius = 2.4f;
            frame = Joint(transform, "Colossus", default);
            body = Bones.Hang(frame, 0.55f, 0.85f);
            body.Breath = 0.2f; body.Roll = 0.6f;
            BuildTorso();
            foreach (Hand h in hands) { BuildArm(h); BuildHand(h); }
            BuildCannon();
        }

        void BuildTorso()
        {
            Transform h = Joint(frame, "Hull", P(0f, 2.2f, 4.6f), P(0f, 180f, 0f));
            if (Kitbash.Real && Fleet.Make(h, "SpaceSphinx", 0, Livery.Grey, 21f, 1f) is Transform stock)
            {
                stock.localPosition = default;
                Brighten(stock, new Color(1.25f, 1.15f, 0.95f), 1f);
            }
            else
            {
                Bit(h, "Hull", Foundry.Hull("colossus hull", Rib(-5f, 5f, 4f, 1f), Rib(0f, 9f, 7f, 2f), Rib(4f, 6f, 6f, 1.6f), Rib(6f, 2.4f, 3f, 0.8f)), plate);
                for (int s = -1; s <= 1; s += 2) Bit(h, "Shoulder", Foundry.Hull("colossus shoulder hull", Rib(-2f, 3f, 3f, 0.8f), Rib(2f, 4f, 3.6f, 1f)), plate, P(s * 6f, 1f, 0f), P(0f, 90f, 0f));
            }
            Transform w = Joint(frame, "Works", default);
            // The hood: slabs lapped over one another from a peak, deep enough that what is under it is only two lamps behind a grille.
            for (int k = 0; k < 5; k++)
            {
                float u = k / 4f;
                for (int s = -1; s <= 1; s += 2)
                    Bit(w, "Hood", Foundry.Sheet($"colossus hood {k}{s}", 6, 6, (a, b) =>
                    {
                        float q = Mathf.Lerp(0.04f, 1.85f, a), r = 3.1f + 0.34f * k + 0.35f * a;
                        return P(s * Mathf.Sin(q) * r, 7.2f + Mathf.Cos(q) * r * 1.25f - 0.12f * k, Mathf.Lerp(-1.9f + 1.5f * u, 1.1f + 1.7f * u, b) + 0.7f * a);
                    }, (a, b) => 0.34f), k % 2 == 0 ? pale : stone);
            }
            Bit(w, "Under hood", Foundry.Hull("colossus head", Rib(-0.6f, 2.6f, 2.8f, 0.7f), Rib(1f, 3.6f, 4f, 1f), Rib(3.6f, 3.6f, 4.4f, 1f)), dark, P(0f, 6.9f, 0.4f));
            for (int k = 0; k < 7; k++) Bit(w, "Grille", MeshKit.Box(P(0.14f, 2f, 0.3f)), steel, P((k - 3f) * 0.34f, 6.7f, -0.3f));
            for (int s = -1; s <= 1; s += 2)
            {
                eyes[s < 0 ? 0 : 1] = Bit(frame, "Lamp", Turned("colossus lamp", 12, -0.1f, 0f, -0.06f, 0.2f, 0.1f, 0.24f, 0.1f, 0f), Look.Glow(Pale, 1f), P(s * 0.62f, 7.35f, -0.24f)).GetComponent<MeshRenderer>();
                // Collar, chest and shoulders.
                Bit(w, "Collar", Foundry.Hull("colossus collar", Rib(-1.6f, 1.4f, 1.6f, 0.4f), Rib(2.4f, 3f, 2f, 0.5f), Rib(6f, 3.2f, 1.6f, 0.4f, -0.4f)), pale, P(s * 1.4f, 4.4f, 1.2f), P(0f, s * 78f, s * -8f));
                Of("SpaceSphinx_ShieldPlate", stone).Fill(4.2f, 1f, 6f).Mirror(s < 0).Put(w, P(s * 3.1f, 2.6f, -0.4f), P(62f, s * 14f, 0f));
                Of("SpaceExcalibur_Armor_01", pale).Fill(1.2f, 4.4f, 5f).Mirror(s < 0).Put(w, P(s * 6.2f, 4.2f, 2f), P(0f, 0f, s * -24f));
                Of("Cylinderical_Joint", steel).Fill(3.2f, 3f, 3.2f).Put(w, P(s * 8f, 2.6f, 1.6f), P(0f, 0f, 90f));
                Bit(w, "Gorget", Foundry.Rod("colossus duct" + s, 8, 0.42f, 0.34f, P(s * 1.2f, 4.6f, -0.2f), P(s * 2.8f, 2.6f, -1.4f), P(s * 3f, -0.6f, -1f), P(s * 1.8f, -3f, 0.2f)), dark);
            }
            for (int k = 0; k < 4; k++) Bit(w, "Belly band", Foundry.Hull("colossus band" + k, Rib(-0.62f, 5.4f - 0.3f * k, 4.6f, 1.4f), Rib(0.62f, 5f - 0.3f * k, 4.2f, 1.4f)), k % 2 == 0 ? stone : plate, P(0f, -0.4f - 1.35f * k, 1.6f), P(-90f, 0f, 0f));
            // It comes out of the rock at the waist, and the rock comes with it.
            for (int k = 0; k < 15; k++)
            {
                float a = k * 2.4f, r = 2.4f + 3.6f * Forms.Hash(k, 3), size = 2.2f + 2.6f * Forms.Hash(k, 5);
                Bit(w, "Rock", new Sculpt().Lump(P(0f, 0f, 0f), P(size, size * 0.8f, size * 0.9f), Quaternion.Euler(60f * Forms.Hash(k, 7), 90f * k, 40f * Forms.Hash(k, 9)), 0.3f).Done("colossus rock"), k % 3 == 0 ? pale : stone, P(Mathf.Cos(a) * r, -7.4f - 0.5f * r - 1.6f * Forms.Hash(k, 11), 2.4f + Mathf.Sin(a) * r * 0.8f));
            }
            Kitbash.Join(w);
        }

        void BuildArm(Hand h)
        {
            float s = h.Side;
            Transform up = Joint(frame, s < 0f ? "Left arm" : "Right arm", P(s * 9f, 2.6f, 1.6f)), low = Joint(up, "Forearm", P(0f, 0f, Upper)), end = h.Cuff = Joint(low, "Wrist", P(0f, 0f, Fore));
            Bit(up, "Bone", Foundry.Hull("colossus upper", Rib(-0.8f, 1.6f, 2f, 0.5f), Rib(1.6f, 2.3f, 2.8f, 0.7f), Rib(6.6f, 1.6f, 2f, 0.5f), Rib(Upper, 1.4f, 1.7f, 0.4f)), plate);
            for (int k = 0; k < 3; k++) Bit(up, "Slab", Foundry.Hull("colossus upper slab" + k, Rib(-1.5f, 2.7f - 0.3f * k, 1f, 0.3f), Rib(1.2f, 3f - 0.3f * k, 1.2f, 0.4f), Rib(1.7f, 2.4f - 0.3f * k, 0.7f, 0.2f)), k % 2 == 0 ? pale : stone, P(0f, 1.4f - 0.18f * k, 1.6f + 2.9f * k), P(-4f, 0f, 0f));
            for (int e = -1; e <= 1; e += 2) Bit(up, "Line", Foundry.Rod("colossus line" + e, 6, 0.2f, 0.2f, P(e * 1.1f, -0.7f, 0f), P(e * 1.25f, -1.2f, 5f), P(e * 0.9f, -0.5f, Upper)), dark);
            Knuckle(up, 1.5f, 1.35f, steel, P(0f, 0f, Upper));
            Kitbash.Join(up, low);
            Bit(low, "Bone", Foundry.Hull("colossus fore", Rib(0f, 1.4f, 1.7f, 0.4f), Rib(1.8f, 2.4f, 2.7f, 0.7f), Rib(7f, 1.9f, 2.1f, 0.6f), Rib(Fore - 0.4f, 1.5f, 1.6f, 0.5f)), plate);
            for (int k = 0; k < 2; k++) Bit(low, "Vambrace", Foundry.Hull("colossus vambrace" + k, Rib(-2f, 3.1f - 0.4f * k, 1.2f, 0.4f), Rib(1.4f, 3.3f - 0.4f * k, 1.4f, 0.5f), Rib(2.2f, 2.5f - 0.4f * k, 0.8f, 0.3f)), k == 0 ? pale : stone, P(0f, 1.2f, 2.6f + 4f * k), P(-3f, 0f, 0f));
            for (int e = -1; e <= 1; e += 2) Bit(low, "Tendon", Foundry.Rod("colossus tendon" + e, 6, 0.17f, 0.14f, P(e * 1f, -1f, 0.8f), P(e * 1.05f, -1.15f, 5f), P(e * 0.6f, -0.6f, Fore)), steel);
            Kitbash.Join(low, end);
            Bit(end, "Ball", MeshKit.Ico(1.15f, 2), steel);
            Bit(end, "Collar", Turned("colossus wrist", 16, -1.1f, 0f, -1.1f, 1.3f, -0.7f, 1.5f, -0.3f, 1.5f, -0.1f, 1.2f, -0.1f, 0f), dark);
            Kitbash.Join(end);
            h.Arm = Bones.Arm(up, low, end, Quick, 1f);
            h.Arm.Elbow = P(s, 0.5f, 0.2f);
            h.At = Rest(h);
            h.Arm.Reach = Wrist(h);
        }

        const float Quick = 7f;

        /// <summary>A hand: half a disc for a palm, facing you, its flat side to the lane's middle; and five fingers out of it like spokes. With the other, a wheel.</summary>
        void BuildHand(Hand h)
        {
            float s = h.Side, mid = s < 0f ? Mathf.PI : 0f;
            Transform t = h.T = Joint(transform, s < 0f ? "Left hand" : "Right hand", default), w = Joint(t, "Palm", default);
            Bit(w, "Back", MeshKit.Arc(0.25f, Palm - 0.25f, mid - Mathf.PI * 0.5f + 0.05f, Mathf.PI - 0.1f, 18, 0.7f), plate, P(0f, 0f, 0.75f));
            Bit(w, "Heel", MeshKit.Arc(0.3f, 1.2f, mid - Mathf.PI * 0.5f + 0.05f, Mathf.PI - 0.1f, 12, 1.2f), dark, P(0f, 0f, 0.4f));
            Bit(w, "Wrist seat", Turned("colossus wrist seat", 14, 0.6f, 0f, 0.6f, 1.3f, 1.4f, 1.2f, 2f, 0.9f, 2f, 0f), steel, P(s * 1.6f, 0f, 0f));
            for (int d = 0; d < Digits; d++)
            {
                float a = mid + (d - 2) * Gap;
                Quaternion q = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);       // +y out along the finger
                bool holds = s < 0f && d >= 1 && d <= 3;                                   // the cannon takes the middle of the left palm
                if (!holds) Bit(w, "Metacarpal", Foundry.Hull("colossus metacarpal", Rib(-1.2f, 0.7f, 0.9f, 0.2f), Rib(0.9f, 1.5f, 1.2f, 0.35f), Rib(1.35f, 1.3f, 1f, 0.3f)), d % 2 == 0 ? pale : stone, q * P(0f, 1.9f, 0f), (q * Quaternion.Euler(-90f, 0f, 0f)).eulerAngles);
                Bit(w, "Knuckle", Turned("colossus knuckle", 14, -0.72f, 0f, -0.72f, 0.42f, -0.5f, 0.6f, 0.5f, 0.6f, 0.72f, 0.42f, 0.72f, 0f), steel, q * P(0f, Palm, 0.1f), (q * Quaternion.Euler(0f, 90f, 0f)).eulerAngles);
                Transform on = Joint(t, "Digit " + d, q * P(0f, Palm, 0.1f), q.eulerAngles);
                for (int b = 0; b < Bones3; b++)
                {
                    Transform f = Joint(on, "Bone " + b, b == 0 ? default : P(0f, Lengths[b - 1], 0f));
                    float len = Lengths[b], wide = 1.12f - 0.14f * b;
                    // Armour on the back and sides, the pad and its tendon showing towards you.
                    Bit(f, "Core", Foundry.Hull("colossus digit" + b, Rib(-0.1f, wide * 0.7f, 0.66f, 0.2f), Rib(len * 0.3f, wide * 0.86f, 0.84f, 0.24f), Rib(len, wide * 0.62f, 0.6f, 0.18f)), plate, default, P(-90f, 0f, 0f));
                    Bit(f, "Armour", Foundry.Hull("colossus digit armour" + b, Rib(0.3f, wide, 0.5f, 0.16f), Rib(len * 0.62f, wide, 0.62f, 0.2f), Rib(len - 0.2f, wide * 0.72f, 0.36f, 0.12f)), b % 2 == 0 ? pale : stone, P(0f, 0f, 0.26f), P(-90f, 0f, 0f));
                    Bit(f, "Pad", MeshKit.Box(P(wide * 0.6f, len * 0.5f, 0.16f)), dark, P(0f, len * 0.5f, -0.42f));
                    if (b < Bones3 - 1) Bit(f, "Joint", Turned("colossus digit joint" + b, 12, -wide * 0.52f, 0f, -wide * 0.52f, 0.36f, wide * 0.52f, 0.36f, wide * 0.52f, 0f), steel, P(0f, len, 0f), P(0f, 90f, 0f));
                    else Bit(f, "Tip", Foundry.Hull("colossus fingertip", Rib(0f, wide * 0.64f, 0.6f, 0.2f), Rib(0.5f, wide * 0.4f, 0.4f, 0.14f), Rib(0.7f, 0.12f, 0.12f, 0.03f)), steel, P(0f, len, 0f), P(-90f, 0f, 0f));
                    Kitbash.Join(f);
                    h.Digit[d, b] = Bones.Bend(f, Vector3.left, -16f, 96f, 5f - 0.5f * b, 0.8f);
                    on = f;
                }
            }
            Kitbash.Join(w);
        }

        /// <summary>The cannon: a short wide bore let into the left palm, under two doors.</summary>
        void BuildCannon()
        {
            cannon = Joint(hands[0].T, "Cannon", P(-1.75f, 0f, 0f));
            Transform w = Joint(cannon, "Bore", default);
            Bit(w, "Drum", Turned("colossus cannon", 20, -0.5f, 0.92f, -0.72f, 1.02f, -0.72f, 1.24f, -0.4f, 1.42f, 0.7f, 1.42f, 0.9f, 1f, 0.9f, 0f), steel);
            for (int k = 0; k < 8; k++) Bit(w, "Lug", MeshKit.Box(P(0.36f, 0.3f, 0.5f)), dark, Quaternion.Euler(0f, 0f, k * 45f + 22f) * P(0f, 1.36f, -0.45f), P(0f, 0f, k * 45f + 22f));
            for (int k = 0; k < 4; k++) Bit(w, "Rifling", MeshKit.Box(P(0.12f, 0.34f, 0.8f)), dark, Quaternion.Euler(0f, 0f, k * 90f) * P(0f, 0.84f, -0.1f), P(0f, 0f, k * 90f));
            Kitbash.Join(w);
            Heart("Palm cannon", 240, Pale, 0.2f);
            Ride(Core, cannon);
            Lamp(Core.T, Turned("colossus breech", 18, -0.34f, 0f, -0.3f, 0.3f, -0.06f, 0.62f, 0.2f, 0.78f, 0.3f, 0f), default);
            Lamp(Core.T, Turned("colossus igniter", 10, -0.62f, 0f, -0.56f, 0.1f, -0.2f, 0.16f, -0.2f, 0f), default);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Transform d = Joint(cannon, "Door", P(0f, s * 1.45f, -0.62f));
                Bit(d, "Slab", Foundry.Hull("colossus door", Rib(0f, 2.3f, 0.36f, 0.12f), Rib(0.7f, 2.7f, 0.46f, 0.14f), Rib(1.42f, 2.6f, 0.4f, 0.12f)), pale, P(0f, 0f, -0.2f), P(s * 90f, 0f, 0f));
                Bit(d, "Bar", MeshKit.Box(P(1.7f, 0.2f, 0.2f)), steel, P(0f, -s * 0.8f, -0.46f));
                Kitbash.Join(d);
                doors[i] = Bones.Bend(d, P(s, 0f, 0f), 0f, 128f, 3f, 0.75f);
            }
        }

        // ---------------------------------------------------------------- how it moves

        /// <summary>Where a hand waits: low and wide, half turned, its weight hanging in the fingers.</summary>
        Vector3 Rest(Hand h)
        {
            float t = FightTime * 0.8f + h.Side;
            return P(h.Side * (7f + 0.3f * Mathf.Sin(t)), -1.4f + 0.4f * Mathf.Sin(t * 1.2f), Z - 5f);
        }

        /// <summary>The place on the back of the hand where the arm takes hold of it, as the frame has it.</summary>
        Vector3 Wrist(Hand h) => frame.InverseTransformPoint(h.At + h.Turn * P(h.Side * 1.6f, 0f, 2f));

        protected override void Pose(float dt)
        {
            open -= dt;
            kick = Mathf.MoveTowards(kick, 0f, dt * 3f);
            bool wide = open > 0f && State == St.Fight && !dying;
            CoreOpen = wide && doors[0].Angle > 70f;
            foreach (Skeleton.Hinge d in doors) d.Aim = wide || dying ? 118f : 0f;
            PlayerShip ship = G.Player;
            float lean = 0f, reach = 0f;

            foreach (Hand h in hands)
            {
                Vector3 to = Rest(h), was = h.At;
                Quaternion turn = Quaternion.Euler(8f, h.Side * -14f, h.Side * -10f);
                float curl = 24f + 3f * Mathf.Sin(FightTime * 1.1f + h.Side), hard = 5f;
                bool struck = h.Blow != null && !h.Blow.Dead;
                if (!struck) h.Blow = null;
                if (struck && !dying)
                {
                    h.Blow.Place(h.Side, out Vector3 on, out Quaternion q, out float held, out float grip);
                    to = Vector3.Lerp(to, on, held);
                    turn = Quaternion.Slerp(turn, q, held);
                    curl = Mathf.Lerp(curl, grip, held);
                    hard = held > 0.98f ? 400f : Mathf.Lerp(5f, 50f, held);
                    reach += h.Blow.Thrust * 0.5f; lean += h.Side * h.Blow.Thrust;
                }
                else if (wide && h.Side < 0f)
                {
                    // The palm comes up flat to you, and swings to follow.
                    Vector2 mark = ship.Alive ? (Vector2)ship.Position : Vector2.zero;
                    to = P(-0.4f + mark.x * 0.16f, 0.6f + mark.y * 0.16f, CurrentZ - 7f + 1.6f * kick);
                    turn = Quaternion.Euler(1.6f * mark.y - 9f * kick, -1.6f * mark.x, 0f);
                    curl = -7f + 14f * kick;
                }
                if (dying) { to = h.At; turn = h.Turn; curl = 10f; }
                float k = 1f - Mathf.Exp(-dt * hard);
                h.At = State == St.Fight || dying ? Vector3.Lerp(h.At, to, k) : to + P(0f, 0f, CurrentZ - Z);
                h.Turn = Quaternion.Slerp(h.Turn, turn, 1f - Mathf.Exp(-dt * Mathf.Max(6f, Mathf.Min(hard, 60f))));
                if (!dying) h.T.SetPositionAndRotation(h.At, h.Turn);
                h.Way = dt > 0f ? Vector3.Lerp(h.Way, (h.At - was) / dt, 0.6f) : h.Way;
                // The arm's own spring is a little behind; it is sent that much ahead, so that the wrist is in its socket at any speed.
                if (!dying) h.Arm.Reach = Wrist(h) + h.Way * (2f / (Tunnel.TwoPi * Quick));
                for (int d = 0; d < Digits; d++)
                    for (int b = 0; b < Bones3; b++)
                        if (!h.Lost[d, b]) h.Digit[d, b].Aim = Mathf.Max(-14f, curl * (b == 0 ? 0.8f : 1f)) + (curl > 12f && curl < 40f ? 2.5f * Mathf.Sin(FightTime * 1.3f + d * 0.7f) : 0f);
            }

            foreach (MeshRenderer e in eyes) Signals.Tint(e, Pale * (dying ? Mathf.Max(0f, 1f - sag) : wide ? 0.9f : 1.6f));
            if (dying) sag += dt;
            float down = Mathf.Max(0f, sag - 2.6f);
            body.Lean = P(5f * reach + 20f * Tunnel.EaseInOut(down / 1.8f), 5f * lean, -3f * lean);
            body.Shift = P(0f, -2f * down * down, -1.1f * reach);

            rubble -= dt;
            if (rubble > 0f || State != St.Fight) return;
            rubble = 0.22f;
            Effects.I.Debris(frame.TransformPoint(P(Random.Range(-5f, 5f), -8f, 0f)), new Color(0.6f, 0.5f, 0.36f), 2, 1.4f);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>Both hands, or one, through the ring, with a gap near you but never on you.</summary>
        ColossusBlow Strike(bool left, bool right, float warn, float turn)
        {
            ColossusBlow b = ColossusBlow.Spread(G.HazardRoot, left, right, turn, CurrentZ - 6.5f, warn, 0.42f, Pale);
            G.AddHazard(b);
            if (left) hands[0].Blow = b;
            if (right) hands[1].Blow = b;
            StartCoroutine(Land(warn));
            return b;
        }

        IEnumerator Land(float warn)
        {
            yield return Wait(warn);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
            Juice.I.Shake(0.7f);
            Bones.Jolt(0.5f);
            Effects.I.Shock(P(0f, 0f, 1f), Pale, 7f);
        }

        /// <summary>The turn of the wheel that puts a finger right over you, so that the next gap is half a finger's spacing away.</summary>
        float OnYou()
        {
            float a = PlayerReady ? G.Player.Angle : 0f;
            return a - Mathf.Round(a / Gap) * Gap;
        }

        IEnumerator Palms(int times)
        {
            float turn = OnYou();
            Warn();
            for (int i = 0; i < times; i++)
            {
                ColossusBlow b = Strike(true, true, i == 0 ? 1.5f : 1.3f, turn);
                yield return Until(b);
                // The next comes down where the gaps have just been.
                turn += turn > 0f ? -Gap * 0.5f : Gap * 0.5f;
                yield return Wait(0.1f);
            }
        }

        /// <summary>The left palm opens to fire. Heavy slow shots, a spread and then one straight at you.</summary>
        IEnumerator Fire(float seconds)
        {
            open = seconds;
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.5f);
            yield return Wait(0.95f);
            while (open > 0.75f)
            {
                float at = PlayerReady ? G.Player.Angle : 0f;
                int n = Halved ? 3 : 2;
                for (int k = -n; k <= n; k++) G.Shots.FireEnemy(cannon.position, at + (k + 0.5f) * 0.36f, 14.5f, 1.5f);
                kick = 1f;
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.8f);
                Juice.I.Shake(0.15f);
                yield return Wait(0.62f);
                if (open < 0.5f) break;
                G.Shots.FireEnemy(cannon.position, PlayerReady ? G.Player.Angle : 0f, 18f, 1.5f);
                kick = 0.8f;
                AudioHub.I.Play(Sfx.Boom, 0.5f, 1f);
                yield return Wait(0.62f);
            }
            while (open > 0f) yield return null;
            yield return Wait(0.35f);
        }

        /// <summary>It shuts its hands and drives them one after the other through the place you are in.</summary>
        IEnumerator Fists(int n)
        {
            Warn();
            yield return Wait(0.35f);
            for (int i = 0; i < n; i++)
            {
                // The hand on that side of the ring, always: the other can't reach. It waits until that one is back.
                float a;
                Hand h;
                while (true)
                {
                    a = PlayerReady ? G.Player.Angle : 0f;
                    h = hands[Mathf.Cos(a) < 0f ? 0 : 1];
                    if (h.Blow == null) break;
                    yield return null;
                }
                ColossusBlow b = ColossusBlow.Fist(G.HazardRoot, a, CurrentZ - 6.5f, Halved ? 0.95f : 1.1f, 0.3f, Pale);
                G.AddHazard(b);
                h.Blow = b;
                StartCoroutine(Land(Halved ? 0.95f : 1.1f));
                yield return Wait(Halved ? 0.95f : 1.2f);
            }
            yield return Wait(1f);
        }

        /// <summary>One hand over your half of the ring, and the other over the other as that one lifts.</summary>
        IEnumerator Turnabout()
        {
            float a = PlayerReady ? G.Player.Angle : 0f, turn = OnYou();
            bool left = Mathf.Cos(a) < 0f;
            Warn();
            ColossusBlow one = Strike(left, !left, 1.3f, turn);
            yield return Wait(1.15f);
            ColossusBlow two = Strike(!left, left, 1.3f, turn);
            yield return Until(one);
            yield return Until(two);
            yield return Wait(0.2f);
        }

        protected override IEnumerator Round()
        {
            yield return Palms(Halved ? 2 : 1);
            yield return Fire(3.4f);
            yield return Fists(Halved ? 4 : 3);
            yield return Turnabout();
            yield return Fire(2.8f);
        }

        void Lose(Hand h, int d, int b, float hard)
        {
            if (h.Lost[d, b]) return;
            Transform t = h.Digit[d, b].T;
            for (int k = b; k < Bones3; k++) h.Lost[d, k] = true;
            Effects.I.Debris(t.position, new Color(0.75f, 0.66f, 0.5f), 4, 1.2f);
            Effects.I.Sparks(t.position, Pale, 5);
            Vector3 out01 = (t.position - h.T.position).normalized;
            Bones.Shed(t, P(out01.x, out01.y, 0f) * hard + P(0f, -1.5f, 2f));
        }

        protected override void OnHalved()
        {
            // It loses armour, not fingers: the count of the gaps is what you have learned.
            foreach (Hand h in hands)
            {
                Effects.I.Burst(h.Cuff.position, Pale, 1.8f, 14, false);
                Effects.I.Debris(h.Cuff.position, new Color(0.7f, 0.6f, 0.45f), 12, 1.8f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
            Bones.Jolt(1.4f);
        }

        /// <summary>The fingers go joint by joint, from the tips in; the light in the palm gutters out; and it goes back down into the rock.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            foreach (Hand h in hands) h.Blow = null;
            Effects.I.Burst(cannon.position, Pale, 2.6f, 22, false);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            Juice.I.Shake(0.7f);
            for (int b = Bones3 - 1; b >= 0; b--)
                for (int d = 0; d < Digits; d++)
                {
                    foreach (Hand h in hands) Lose(h, h.Side < 0f ? d : Digits - 1 - d, b, 2.5f);
                    AudioHub.I.Play(Sfx.Boom, 0.42f, 1.3f - 0.2f * (Bones3 - 1 - b) - 0.04f * d);
                    Bones.Jolt(0.25f);
                    Juice.I.Shake(0.1f);
                    yield return Wait(b == 0 ? 0.16f : 0.11f);
                }
            // Both lights at once, and not all at once.
            foreach (float t in new[] { 0.16f, 0.1f, 0.24f })
            {
                Core.T.gameObject.SetActive(false);
                yield return Wait(0.09f);
                Core.T.gameObject.SetActive(true);
                yield return Wait(t);
            }
            Core.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Ping, 0.5f, 0.25f);
            foreach (Hand h in hands) { h.Arm.Limp = true; h.T.SetParent(h.Cuff, true); }
            sag = 2.6f;
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                if (Random.value < Time.deltaTime * 9f) Effects.I.Debris(frame.TransformPoint(P(Random.Range(-6f, 6f), -5f, -1f)), new Color(0.6f, 0.5f, 0.36f), 4, 2f);
                yield return null;
            }
            Blast(6f);
        }
    }

    /// <summary>
    /// The Colossus's hands coming through the ring. The boss is drawn from this, so the fingers you see are the fingers that kill. Spread: five fingers to a hand,
    /// a tenth of the ring apart. Fist: one hand shut, on one place.
    /// </summary>
    public sealed class ColossusBlow : Standing
    {
        const float Finger = 0.075f, Whole = 0.17f, Punch = 0.3f, Lift = 0.4f, Shut = 0.36f;     // half a finger; a finger and half a ship; seconds out and back; half a fist
        bool left, right, fist;
        float turn, deep;
        Color color;
        MeshRenderer[] marks;

        /// <summary>How far the blow has gone in, 0 to 1.</summary>
        public float Thrust => Tunnel.EaseInOut((Age - (WarnTime - Punch)) / Punch) * (1f - Tunnel.EaseInOut((Age - LiveTo) / Lift));

        public static ColossusBlow Spread(Transform on, bool left, bool right, float turn, float deep, float warn, float hold, Color c)
        {
            var h = New<ColossusBlow>(on, "Colossus Palms", warn, hold, true);
            h.left = left; h.right = right; h.turn = turn; h.deep = deep; h.color = c;
            h.marks = new MeshRenderer[(left ? 5 : 0) + (right ? 5 : 0)];
            int n = 0;
            for (int i = 0; i < 10; i++) if (h.Struck(i)) h.marks[n++] = Mark(h.transform, turn + i * Colossus.Gap, Finger + 0.03f);
            h.Draw(0f);
            return h;
        }

        public static ColossusBlow Fist(Transform on, float at, float deep, float warn, float hold, Color c)
        {
            var h = New<ColossusBlow>(on, "Colossus Fist", warn, hold, true);
            h.fist = true; h.turn = Tunnel.Wrap(at); h.deep = deep; h.color = c;
            h.marks = new[] { Mark(h.transform, at, Shut) };
            h.Draw(0f);
            return h;
        }

        /// <summary>Fingers are counted round from the right: 8, 9, 0, 1 and 2 are the right hand's, 3 to 7 the left's.</summary>
        bool Struck(int i) => i >= 3 && i <= 7 ? left : right;

        /// <summary>Where a hand is, how it is turned, how much it has to be there, and how far its fingers are shut.</summary>
        public void Place(float side, out Vector3 at, out Quaternion q, out float held, out float grip)
        {
            float back = Tunnel.EaseInOut((Age - LiveTo) / Lift), wind = Tunnel.EaseInOut((Age - (WarnTime - Punch - 0.35f)) / 0.3f) * (1f - Mathf.Clamp01((Age - (WarnTime - Punch)) / 0.1f));
            float z = Mathf.Lerp(deep + 1.8f * wind, 0f, Thrust);
            held = Tunnel.EaseInOut(Age / Mathf.Max(0.1f, (WarnTime - Punch) * 0.55f)) * (1f - Tunnel.EaseInOut((Age - LiveTo - 0.1f) / Lift));
            if (fist)
            {
                // The flat of the palm lies out along the radius, and the shut fingers beside it.
                Vector3 round = new Vector3(-Mathf.Sin(turn), Mathf.Cos(turn), 0f);
                at = Tunnel.Point(turn, z) - round * 2.2f;
                q = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg + (side > 0f ? 90f : -90f));
                grip = 88f;
                return;
            }
            at = new Vector3(0f, 0f, z + 0.1f);
            q = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
            grip = Age < WarnTime - Punch - 0.1f ? 13f : back > 0f ? 13f * back : 0f;
        }

        protected override bool Covers(Vector2 p, float hull, float age)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x);
            if (fist) return r > 0.4f && Mathf.Abs(Tunnel.Delta(turn, a)) < Shut + hull / Mathf.Max(0.3f, r);
            float round = Mathf.Repeat(a - turn, Tunnel.TwoPi) / Colossus.Gap;
            int i = Mathf.RoundToInt(round) % 10;
            if (!Struck(i)) return false;
            // Over the palm itself there are no gaps.
            if (r < (Colossus.Palm + 0.4f) / Tunnel.RingRadius + hull) return true;
            return r < 1.45f && Mathf.Abs(round - Mathf.Round(round)) * Colossus.Gap < Finger + hull / r;
        }

        public override bool Threatens(float angle, float within)
        {
            if (Age + within < WarnTime - 0.15f || Age > LiveTo + 0.2f) return false;
            if (fist) return Mathf.Abs(Tunnel.Delta(turn, angle)) < Shut + 0.17f;
            float round = Mathf.Repeat(angle - turn, Tunnel.TwoPi) / Colossus.Gap;
            return Struck(Mathf.RoundToInt(round) % 10) && Mathf.Abs(round - Mathf.Round(round)) * Colossus.Gap < Whole;
        }

        /// <summary>The middle of the nearest gap.</summary>
        public override float LaneAt(float angle)
        {
            if (fist || Age < 0.25f || Age > LiveTo + 0.2f) return float.NaN;
            float round = Mathf.Repeat(angle - turn, Tunnel.TwoPi) / Colossus.Gap;
            int i = Mathf.FloorToInt(round);
            if (!Struck(i % 10) && !Struck((i + 1) % 10)) return float.NaN;
            return Tunnel.Wrap(turn + (i + 0.5f) * Colossus.Gap);
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks)
            {
                m.enabled = Age < WarnTime && Blink;
                Signals.Tint(m, color * Mathf.Lerp(0.5f, 1.4f, Warned01));
            }
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
