using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 63, THE ANCHOR: the ship the Cordon says holds up forty thousand others (RSG-T136). A stock blunt gunboat, lying askew over the lane, with four jointed
    /// claws closed round a tether projector and seven field coils linked out behind it. It runs its tether straight down the middle of the lane on
    /// a chain, and there the anchor on the end puts out four telescoping flukes across the ring and turns: nobody rolls across, and nobody stays
    /// where he is. The lamp in the anchor's crown can be hit while the chain is wound back in.
    /// </summary>
    public sealed partial class TetherShip : KitBoss
    {
        static readonly Color Lamplight = new Color(1f, 0.2f, 0.12f), Amber = new Color(1f, 0.66f, 0.26f);
        const float Seat = 22.4f, Heavy = 1.45f;    // where the projector is hung, and how much larger than its drawings it is
        const float Size = 1.6f;                    // and the hull behind it
        static readonly Quaternion Lie = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(27f, 30f, 0f) * Quaternion.Euler(0f, 0f, -8f);     // nose down on the projector, stern high and out to one side
        const float Docked = 13.6f, Down = -0.9f;   // where the anchor is, in the claws and when its flukes are level with the ring
        const float Deck = 0.9f;                    // the flukes' pins behind the anchor's middle
        const float Pitch = 0.78f, Mouth = 14.9f;   // from link to link, and where the chain comes out
        const int Links = 20, Coils = 7;

        readonly Transform[] links = new Transform[Links], coils = new Transform[Coils], flukes = new Transform[4], tips = new Transform[4];
        readonly Transform[,] stages = new Transform[4, 2];
        readonly Skeleton.Hinge[] claws = new Skeleton.Hinge[4], fingers = new Skeleton.Hinge[4];
        Transform ship, turret, head;
        Piece hulk;
        Skeleton.Chain tail;
        Material hull, plate, steel, iron, copper;
        Flukes gate;
        float headZ = Docked, turn, aim, gape;
        bool reeling, dying, placed;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.25f;
        protected override bool HullTurns => false;
        /// <summary>What there is to hit is the lamp in the anchor, and that goes up and down the lane.</summary>
        protected override Vector3 BodyPos => Form == 2 ? loose : placed ? P(0f, 0f, headZ) : base.BodyPos;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("tether ship " + key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        /// <summary>The projector and the anchor both face +z of their own, and are turned about to look up the lane at you. The ship hangs on the back of the projector, askew.</summary>
        protected override void Build()
        {
            hull = Skins.Of(Surface.Plate, new Color(0.25f, 0.28f, 0.31f), 2.8f, 0.07f);
            plate = Skins.Of(Surface.Plate, new Color(0.42f, 0.45f, 0.48f), 2.2f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.52f, 0.52f, 0.5f), 1.6f, 0.08f);
            iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.11f, 0.12f), 1.8f, 0.05f);
            copper = Skins.Of(Surface.Plate, new Color(0.5f, 0.27f, 0.14f), 1.2f, 0.09f);
            Body.Radius = 1.25f;
            ship = NewNode("Tether ship");
            ship.localScale = Vector3.one * Size;
            ship.localRotation = Lie;
            turret = NewNode("Tether projector");
            turret.localScale = Vector3.one * Heavy;
            BuildHull();
            for (int i = 0; i < 4; i++) BuildClaw(i);
            BuildTail();
            BuildAnchor();
            Transform shop = NewNode("Pattern");
            Transform one = Joint(shop, "Link", default);
            // A stud link: a long loop with a bar across its middle.
            var loop = new Vector3[17];
            for (int i = 0; i < loop.Length; i++) { float a = i * Tunnel.TwoPi / 16f; loop[i] = P(Mathf.Cos(a) * 0.27f, 0f, Mathf.Sin(a) * 0.36f + Mathf.Sign(Mathf.Round(Mathf.Sin(a) * 100f)) * 0.14f); }
            Bit(one, "Loop", Foundry.Rod("tether link", 6, 0.1f, 0.1f, loop), steel);
            Bit(one, "Stud", Turned("stud", 6, -0.24f, 0.07f, 0.24f, 0.07f), iron, default, P(0f, 90f, 0f));
            Kitbash.Join(one);
            for (int i = 0; i < Links; i++)
            {
                links[i] = Joint(NewNode("Chain " + i), "Link", default, P(0f, 0f, i * 90f));
                Instantiate(one, links[i], false);
            }
            shop.gameObject.SetActive(false);
            hulk = AddPiece("Hulk", 0f, 0f, 3.6f);
            Ride(hulk, Joint(ship, "Hulk seat", P(0f, 0f, -2f)));
            BuildSecond();
        }

        void BuildHull()
        {
            Transform b = Joint(ship, "Works", P(0f, 0f, -4.6f));
            if (!Smith.Ship(b, "StriderOx", 5, Livery.Grey, 10f, 1.1f, 2.2f))
            {
                Bit(ship, "Hull", Foundry.Hull("tether hull", Rib(-5f, 2.6f, 2.2f, 0.5f), Rib(-3f, 4.4f, 3.2f, 0.9f), Rib(2f, 4f, 3f, 0.9f), Rib(4.2f, 2.8f, 2.4f, 0.7f)), hull);
                for (int s = -1; s <= 1; s += 2) Bit(ship, "Cheek", Foundry.Hull("tether cheek", Rib(-4f, 1.2f, 2f, 0.3f), Rib(3f, 1f, 1.7f, 0.3f), Rib(4.2f, 0.6f, 1f, 0.2f)), plate, P(s * 2.3f, -0.3f, 0f));
            }
            BuildTrim(b);
            Transform w = Joint(turret, "Projector", default);
            // Hung in a ball at the bow, so that it looks straight down the lane however the ship lies.
            Bit(w, "Ball", Turned("gimbal", 20, -2f, 0f, -2f, 0.7f, -1.5f, 1.4f, -0.6f, 1.9f, 0.3f, 1.95f, 1.1f, 1.6f, 1.7f, 1.2f, 1.7f, 0f), steel);
            for (int k = 0; k < 4; k++) Bit(w, "Yoke", Foundry.Hull("tether yoke", Rib(-2.2f, 0.5f, 0.5f, 0.12f), Rib(-0.4f, 0.8f, 0.6f, 0.16f), Rib(2f, 0.6f, 0.4f, 0.12f)), hull, Quaternion.Euler(0f, 0f, k * 90f) * P(0f, 1.95f, 0f), P(0f, 0f, k * 90f));
            Bit(w, "Barrel", Turned("projector", 22, 1.6f, 0f, 1.6f, 1.5f, 2.6f, 1.9f, 3f, 1.9f, 3.1f, 1.7f, 4.2f, 1.7f, 4.3f, 2f, 4.8f, 2f, 5f, 1.72f, 5f, 1.36f, 3.4f, 1.2f, 3.4f, 0f), iron);
            Bit(w, "Lip", Turned("projector lip", 22, 4.9f, 1.34f, 4.96f, 1.6f, 5.2f, 1.56f, 5.24f, 1.36f), steel);
            for (int k = 0; k < 8; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, k * 45f);
                if (k % 2 == 0) Of("SpaceExcalibur_Armor_02", plate).Fill(0.9f, 0.34f, 1.6f).Put(w, q * P(0f, 1.86f, 3.6f), P(0f, 0f, k * 45f));
                else Of("Bridge_TurretLock", steel).Fill(0.9f, 0.6f, 1f).Put(w, q * P(0f, 1.9f, 4.4f), P(0f, 0f, k * 45f));
            }
            Kitbash.Join(w);
        }

        void BuildTrim(Transform on)
        {
            Transform w = Joint(on, "Trim", default);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("Bridge_Truss", steel).Fill(0.5f, 5f, 0.5f).Put(w, P(s * 1.7f, 1.5f, 0.4f), P(90f, 0f, 0f));
                Of("VoidWhale_Parts_Pipe", iron).Fill(0.24f, 4.6f, 0.24f).Put(w, P(s * 1.1f, -1.7f, 0.6f), P(90f, 0f, 0f));
                Of("VoidWhale_Parts_Buffer", hull).Fill(1f, 0.9f, 3f).Mirror(s < 0).Put(w, P(s * 2.3f, 0f, -2.6f));
            }
            Bit(w, "Tail mount", Turned("tail mount", 16, -6f, 0f, -6f, 0.8f, -5.2f, 1.1f, -4.2f, 1.2f, -3.6f, 0.9f, -3.6f, 0f), iron, P(0f, 0.5f, 0f));
            Kitbash.Join(w);
        }

        /// <summary>One claw: a hull rib as a shoulder and a curved talon hinged on the end of it. Its own +y is away from the projector.</summary>
        void BuildClaw(int i)
        {
            Transform socket = Joint(turret, "Claw " + i, default, P(0f, 0f, 45f + i * 90f)), upper = Joint(socket, "Shoulder", P(0f, 1.95f, 4.3f));
            Bit(upper, "Pin", Turned("claw pin", 10, -0.6f, 0f, -0.6f, 0.26f, 0.6f, 0.26f, 0.6f, 0f), steel, default, P(0f, 90f, 0f));
            Bit(upper, "Bone", Foundry.Hull("tether claw", Rib(-0.3f, 0.8f, 0.6f, 0.16f), Rib(0.8f, 0.96f, 0.8f, 0.2f, 0.3f), Rib(1.9f, 0.7f, 0.6f, 0.16f, 0.34f), Rib(2.5f, 0.5f, 0.44f, 0.12f, 0.3f)), hull);
            Of("SpaceExcalibur_Armor_01", plate).Fill(0.8f, 0.26f, 1.7f).Put(upper, P(0f, 0.72f, 1f), P(-6f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2) Bit(upper, "Ram", Turned("claw ram", 8, 0f, 0f, 0f, 0.1f, 1.1f, 0.1f, 1.1f, 0.06f, 2f, 0.06f, 2f, 0f), steel, P(s * 0.52f, 0.1f, 0f), P(-8f, 0f, 0f));
            Transform lower = Joint(upper, "Talon", P(0f, 0.3f, 2.5f));
            Kitbash.Join(upper, lower);
            Bit(lower, "Knuckle", Turned("claw knuckle", 10, -0.4f, 0f, -0.4f, 0.32f, 0.4f, 0.32f, 0.4f, 0f), steel, default, P(0f, 90f, 0f));
            Bit(lower, "Blade", Foundry.Hull("tether talon", Rib(0f, 0.6f, 0.5f, 0.14f), Rib(0.8f, 0.66f, 0.5f, 0.14f, -0.1f), Rib(1.6f, 0.46f, 0.36f, 0.1f, -0.6f), Rib(2.2f, 0.12f, 0.12f, 0.03f, -1.3f)), plate);
            Kitbash.Join(lower);
            claws[i] = Bones.Bend(upper, Vector3.left, -8f, 62f, 1.9f - 0.12f * (i % 2), 0.72f);
            fingers[i] = Bones.Bend(lower, Vector3.left, -10f, 50f, 2.3f - 0.12f * (i % 2), 0.68f);
        }

        /// <summary>The field coils: a wound ring on a hub, each one coupled to the last.</summary>
        void BuildTail()
        {
            Transform on = Joint(ship, "Stern", P(0f, 0.6f, -9.4f));
            // It comes off the stern and over the top of the ship in one long arch, across to the other side.
            Vector3 off = P(0.25f, 0.6f, 0.76f).normalized, over = P(-0.94f, -0.3f, -0.12f).normalized;
            on.rotation = Quaternion.LookRotation(off, Vector3.ProjectOnPlane(-over, off));
            float arch = Vector3.Angle(off, over);
            on.localScale = Vector3.one * 0.75f;
            for (int i = 0; i < Coils; i++)
            {
                Transform t = coils[i] = Joint(on, "Coil " + i, i == 0 ? default : P(0f, 0f, 1.7f));
                float r = 1.7f - 0.1f * i;
                Transform c = Joint(t, "Works", P(0f, 0f, 0.8f));
                Bit(c, "Winding", Turned("winding" + i, 24, -0.4f, r - 0.36f, -0.4f, r, -0.28f, r + 0.1f, -0.16f, r, -0.06f, r + 0.1f, 0.06f, r + 0.1f, 0.16f, r, 0.28f, r + 0.1f, 0.4f, r, 0.4f, r - 0.36f, -0.4f, r - 0.36f), copper);
                for (int e = -1; e <= 1; e += 2) Bit(c, "Rim", Turned("coil rim" + i, 24, -0.09f, r - 0.42f, -0.09f, r + 0.2f, 0.09f, r + 0.2f, 0.09f, r - 0.42f, -0.09f, r - 0.42f), plate, P(0f, 0f, e * 0.48f));
                Bit(c, "Hub", Turned("coil hub", 12, -0.8f, 0f, -0.8f, 0.3f, -0.3f, 0.46f, 0.3f, 0.46f, 0.8f, 0.3f, 0.8f, 0f), steel);
                for (int k = 0; k < 3; k++)
                {
                    Bit(c, "Spoke", MeshKit.Box(P(r * 2f - 0.5f, 0.2f, 0.26f)), plate, default, P(0f, 0f, k * 60f));
                    Of("Bridge_TurretLock", steel).Fill(0.5f, 0.4f, 0.9f).Put(c, Quaternion.Euler(0f, 0f, k * 120f) * P(0f, r + 0.2f, 0f), P(0f, 0f, k * 120f));
                }
                Kitbash.Join(c);
                on = t;
            }
            tail = Bones.String(coils, 1.1f, 0.8f, 0.05f);
            tail.Bend = P(arch * 1.2f, 0f, 0f);
            tail.Swim = P(2f, 1.2f, 0f);
            tail.Beats = 0.16f;
        }

        /// <summary>The anchor: a heavy crown with the lamp set in the face of it behind guard ribs, and four flukes pinned round its back that slide out of themselves in three lengths.</summary>
        void BuildAnchor()
        {
            head = NewNode("Anchor");
            Transform c = Joint(head, "Crown", default);
            Bit(c, "Crown", Turned("crown", 20, -1.4f, 0f, -1.4f, 0.4f, -1.2f, 0.72f, -0.5f, 0.8f, -0.4f, 1.05f, 0.3f, 1.12f, 0.8f, 0.96f, 0.96f, 0.8f, 0.96f, 0.62f, 0.3f, 0.52f, 0.3f, 0f), iron);
            Bit(c, "Shackle", Foundry.Rod("tether shackle", 7, 0.13f, 0.13f, P(0.34f, 0f, -1.2f), P(0.36f, 0f, -1.6f), P(0f, 0f, -1.85f), P(-0.36f, 0f, -1.6f), P(-0.34f, 0f, -1.2f)), steel);
            for (int k = 0; k < 6; k++) Bit(c, "Guard", Foundry.Rod("tether guard", 6, 0.08f, 0.06f, P(0f, 0.98f, 0.7f), P(0f, 0.8f, 1.12f), P(0f, 0.44f, 1.3f)), steel, default, P(0f, 0f, k * 60f + 30f));
            for (int k = 0; k < 4; k++) Of("SpaceExcalibur_Armor_01", plate).Fill(0.7f, 0.2f, 1f).Put(c, Quaternion.Euler(0f, 0f, k * 90f + 45f) * P(0f, 1.08f, 0f), P(0f, 0f, k * 90f + 45f));
            Kitbash.Join(c);
            Heart("Projector lamp", 220, Lamplight, 0.2f);
            Ride(Core, Joint(head, "Lamp seat", P(0f, 0f, 0.62f)));
            for (int k = 0; k < 3; k++) Lamp(Core.T, Turned("lamp" + k, 16, -0.06f, 0f, -0.06f, 0.54f - 0.13f * k, 0.03f, 0.5f - 0.13f * k, 0.07f, 0.3f - 0.1f * k, 0.07f, 0f), P(0f, 0f, 0.1f * k));

            for (int i = 0; i < 4; i++)
            {
                Transform socket = Joint(head, "Fluke " + i, default, P(0f, 0f, i * 90f)), t = flukes[i] = Joint(socket, "Arm", P(0f, 0.85f, -Deck));
                Bit(t, "Pin", Turned("fluke pin", 10, -0.5f, 0f, -0.5f, 0.24f, 0.5f, 0.24f, 0.5f, 0f), steel, default, P(90f, 0f, 0f));
                Bit(t, "Sheath", Foundry.Hull("fluke sheath", Rib(0f, 0.7f, 0.9f, 0.16f), Rib(2.9f, 0.62f, 0.8f, 0.14f), Rib(3f, 0.76f, 0.94f, 0.16f)), hull);
                Of("Bridge_TurretLock", steel).Fill(0.5f, 0.4f, 0.7f).Put(t, P(0f, 0.5f, 1.4f));
                Kitbash.Join(t);
                Transform mid = stages[i, 0] = Joint(t, "Second", default), last = stages[i, 1] = Joint(t, "Third", default);
                Bit(mid, "Length", Foundry.Hull("fluke second", Rib(0.1f, 0.48f, 0.64f, 0.1f), Rib(2.9f, 0.44f, 0.6f, 0.1f), Rib(3f, 0.56f, 0.72f, 0.12f)), steel);
                Bit(last, "Length", Foundry.Hull("fluke third", Rib(0.1f, 0.3f, 0.44f, 0.07f), Rib(2.2f, 0.3f, 0.44f, 0.07f)), iron);
                // The fluke itself: a spade, its edge forward and back round the ring.
                Bit(last, "Spade", Foundry.Hull("fluke spade", Rib(1.6f, 0.34f, 0.5f, 0.08f), Rib(2.1f, 0.96f, 0.5f, 0.12f), Rib(2.7f, 0.7f, 0.36f, 0.09f), Rib(3.1f, 0.1f, 0.12f, 0.03f)), plate);
                Kitbash.Join(last);
                tips[i] = Joint(last, "Tip", P(0f, 0f, 2.6f));
            }
        }

        // ---------------------------------------------------------------- how it moves

        bool Gated => gate != null && !gate.Dead;

        protected override void Pose(float dt)
        {
            if (dying || Form == 2) return;
            float slow = FightTime * 0.5f;
            turret.SetPositionAndRotation(P(0f, 0f, Seat), Quaternion.Euler(0f, 180f, 0f));
            ship.SetPositionAndRotation(P(0f, 0f, Seat), Quaternion.Euler(1.5f * Mathf.Sin(slow * 1.3f), 0f, 3f * Mathf.Sin(slow)) * Lie);
            placed = true;
            bool away = headZ < Docked - 0.3f;
            gape = Mathf.MoveTowards(gape, away || aim > 0f ? 1f : 0f, dt / 0.5f);
            aim -= dt;
            for (int i = 0; i < 4; i++)
            {
                claws[i].Aim = 54f * gape + (away ? 2f * Mathf.Sin(FightTime * 1.3f + i * 1.6f) : 0f);
                fingers[i].Aim = 34f * gape;
            }

            float open = Gated ? gate.Open : 0f;
            float to = Gated ? gate.Turn : turn;
            turn = to;
            head.SetPositionAndRotation(P(0f, 0f, headZ), Quaternion.AngleAxis(turn * Mathf.Rad2Deg, Vector3.forward) * Quaternion.Euler(0f, 180f, 0f));
            // Up off the chain first, and then out, each length after the one before.
            float up = Tunnel.EaseInOut(open / 0.55f), reach = Tunnel.EaseInOut((open - 0.5f) / 0.5f);
            for (int i = 0; i < 4; i++)
            {
                flukes[i].localRotation = Quaternion.LookRotation(Vector3.Slerp(P(0f, 0.02f, -1f), Vector3.up, up), Vector3.right);
                stages[i, 0].localPosition = P(0f, 0f, 2.7f * reach);
                stages[i, 1].localPosition = P(0f, 0f, 5.4f * reach);
            }
            for (int i = 0; i < Links; i++)
            {
                float z = headZ + 2.05f + i * Pitch;
                links[i].parent.position = P(0f, 0f, z);
                links[i].gameObject.SetActive(z < Mouth);
            }
            CoreOpen = State == St.Fight && reeling && headZ > 2.4f && headZ < Docked - 1f;
        }

        // ---------------------------------------------------------------- what it does

        Vector3 Talon(int i) => fingers[i % 4].T.TransformPoint(P(0f, -1.1f, 2.1f));

        /// <summary>The claws let go, and it comes straight down the middle to where you are. Then the flukes.</summary>
        IEnumerator Cast(float hold, float swing)
        {
            Warn();
            aim = 1.2f;
            // It turns in the claws first, until you are between two of its flukes.
            float quarter = Mathf.PI * 0.5f, want = (PlayerReady ? G.Player.Angle : 0f) + quarter * 0.5f, by = Mathf.Repeat(want - turn + quarter * 0.5f, quarter) - quarter * 0.5f, was = turn;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) { turn = was + by * Tunnel.EaseInOut(t / 0.7f); yield return null; }
            turn = was + by;
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.6f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) { headZ = Mathf.Lerp(Docked, Down, t / 0.8f * t / 0.8f); yield return null; }
            headZ = Down;
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.5f);
            Juice.I.Shake(0.25f);
            Bones.Jolt(0.5f);
            G.AddHazard(gate = Flukes.Create(G.HazardRoot, turn, hold, swing));
        }

        /// <summary>The chain comes in a few links at a time, and the lamp with it, looking at you all the way.</summary>
        IEnumerator WindIn(float seconds)
        {
            reeling = true;
            const float heaves = 7f;
            int heard = 0, n = 0;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds * heaves, k = Mathf.Floor(u);
                // Off the ring's plane at once; after that it is hard work.
                headZ = Mathf.Lerp(3f, Docked, (k + Tunnel.EaseInOut((u - k) * 1.5f)) / heaves);
                headZ = Mathf.Min(headZ, Mathf.Lerp(Down, Docked, Tunnel.EaseOut(t / 0.8f)));
                if (k > heard)
                {
                    heard = (int)k;
                    AudioHub.I.Play(Sfx.Hit, 0.35f, 0.7f);
                    if (heard % 3 == 1) StartCoroutine(AimedBurst(() => Talon(n++), Halved ? 3 : 2, 0.3f, 15f));
                }
                yield return null;
            }
            headZ = Docked;
            reeling = false;
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.4f);
            Bones.Jolt(0.4f);
        }

        IEnumerator Gate(float hold, float swing)
        {
            yield return Cast(hold, swing);
            int n = 0;
            yield return Wait(Flukes.Warn + 0.9f);
            for (float left = hold - 1.6f; left > 1.2f; left -= 1.7f)
            {
                yield return AimedBurst(() => Talon(n++), 2, 0.35f, 13f);
                yield return Wait(1.3f);
            }
            yield return Until(gate);
            yield return WindIn(Halved ? 5.2f : 6.2f);
        }

        protected override IEnumerator Round()
        {
            int n = 0;
            yield return Wait(0.4f);
            aim = 1.8f;
            yield return AimedBurst(() => Talon(n++), Halved ? 8 : 6, 0.2f, 18f);
            yield return Wait(0.6f);
            yield return RingVolley(18, 75f, 15f);
            yield return Wait(1f);
            float way = Random.value < 0.5f ? 1f : -1f;
            yield return Gate(Halved ? 6.4f : 5.4f, way * (Halved ? 3.1f : 2f));
            yield return Wait(0.6f);
        }

        /// <summary>Half gone, two of its coils tear off; none of what they were for was ever there.</summary>
        protected override void OnHalved()
        {
            Effects.I.Burst(coils[Coils - 2].position, Amber, 2f, 14, false);
            Bones.Shed(coils[Coils - 2], P(Random.Range(-4f, 4f), 5f, 5f));
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f);
            Bones.Jolt(1f);
        }

        /// <summary>The tether parts. The chain goes one way and the ship another, and nothing else anywhere so much as moves.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            CoreOpen = false;
            if (Form == 2) { yield return Sink(); yield break; }
            if (Gated) gate.Remove();
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.1f);
            Juice.I.Shake(0.5f);
            Effects.I.Burst(P(0f, 0f, Mathf.Min(headZ + 2.4f, Mouth)), Lamplight, 2.6f, 22, false);
            Bones.Shed(head, P(Random.Range(-2f, 2f), -3f, 9f), 3.5f);
            for (int i = 0; i < Links; i++) if (links[i].gameObject.activeSelf) Bones.Shed(links[i], Random.insideUnitSphere * 5f + Vector3.forward * 8f, 3f);
            foreach (Skeleton.Hinge c in claws) c.Limp = true;
            foreach (Skeleton.Hinge c in fingers) c.Limp = true;
            tail.Limp = true;
            Vector3 at = ship.position;
            Quaternion was = ship.rotation;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                // It goes over backwards, slowly.
                Vector3 gone = P(0f, -0.5f * t * t, 1.1f * t * t);
                ship.SetPositionAndRotation(at + gone, was * Quaternion.Euler(-4f * t * t, 0f, 5f * t * t));
                turret.SetPositionAndRotation(P(0f, 0f, Seat) + gone, Quaternion.Euler(9f * t * t, 180f, 0f));
                if (Random.value < Time.deltaTime * 14f) Effects.I.Sparks(ship.position + Random.insideUnitSphere * 2.5f, Amber, 4);
                yield return null;
            }
            Blast(6f);
        }

        // ---------------------------------------------------------------- the flukes

        /// <summary>
        /// The clock the anchor's flukes keep while they are across the ring, and what the pilot is told about them. Four marks on the ring show where
        /// they will come before they do. What they touch they kill by being there.
        /// </summary>
        sealed class Flukes : Hazard
        {
            public const float Warn = 1.5f;
            const float Fold = 0.6f, Half = 0.24f;      // half of one, and a whole wing, round the ring
            float age, from, hold, swing;
            readonly MeshRenderer[] marks = new MeshRenderer[4];

            public static Flukes Create(Transform parent, float angle, float hold, float swing)
            {
                var go = new GameObject("Flukes");
                go.transform.SetParent(parent, false);
                var f = go.AddComponent<Flukes>();
                f.from = angle; f.hold = hold; f.swing = swing;
                for (int i = 0; i < 4; i++)
                    f.marks[i] = MeshKit.Child(go.transform, "Mark", MeshKit.Arc(0.95f, 1.05f, -0.08f, 0.16f, 4, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, (angle + i * Mathf.PI * 0.5f) * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
                return f;
            }

            /// <summary>0 folded back along the chain, 1 right across the ring.</summary>
            public float Open => age < Warn ? Mathf.Clamp01((age - 0.35f) / (Warn - 0.35f)) : 1f - Mathf.Clamp01((age - Warn - hold) / Fold);
            public float Turn => At(age);
            /// <summary>Round one way, slowing, and back again; it starts and ends at rest.</summary>
            float At(float when) => from + swing * 0.5f * (1f - Mathf.Cos(Mathf.Clamp01((when - Warn - 0.3f) / (hold - 0.3f)) * Tunnel.TwoPi));

            public override void Tick(float dt, Game game)
            {
                float was = Open;
                age += dt;
                if (was < 1f && Open >= 1f) { AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.8f); Juice.I.Shake(0.15f); }
                bool on = age < Warn && Mathf.Repeat(age * Mathf.Lerp(4f, 11f, age / Warn), 1f) < 0.55f;
                foreach (MeshRenderer m in marks) m.enabled = on;
                if (age > Warn + hold + Fold) Remove();
            }

            public override bool Threatens(float angle, float within)
            {
                if (age > Warn + hold + Fold * 0.5f) return false;
                for (float t = 0f; t <= within + 0.01f; t += 0.1f)
                    if (age + t > Warn * 0.75f && Mathf.Abs(Off(angle, age + t)) < Half) return true;
                return false;
            }

            /// <summary>How far round from the nearest fluke.</summary>
            float Off(float angle, float when) { const float q = Mathf.PI * 0.5f; return Mathf.Repeat(angle - At(when) + q * 0.5f, q) - q * 0.5f; }

            /// <summary>The middle of the quarter you are in, and round with it.</summary>
            public override float LaneAt(float angle)
            {
                if (age > Warn + hold || Mathf.Abs(Off(angle, age + 0.25f)) > 0.42f) return float.NaN;
                float o = Off(angle, age);
                return Tunnel.Wrap(angle - o + Mathf.Sign(o) * Mathf.PI * 0.25f + At(age + 0.2f) - At(age));
            }

            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
            void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
        }
    }
}
