using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 91, THE AMBER MILE: an old raider warship held in stopped time (RSG-T203). It is a stock hull with a boarder's fittings bolted
    /// on: two jointed scythe arms at its shoulders, six jointed vanes on its back, each stopped at another moment, a jointed tail with a
    /// stinger gun arched over all of it, and a projector under its bow that blows bubbles of slow time. What goes into a bubble hangs
    /// there, your shots and its stings alike, until it bursts and they all go on at once: yours into the reactor on its deck, whose
    /// shutters it springs. It starts sunk in hard amber. A third gone, its arms and tail break out and it cuts at you; two thirds gone,
    /// the last of the amber goes, its vanes beat together and it comes down on you.
    /// </summary>
    public sealed class Preserved : KitBoss
    {
        static readonly Color Amber = new Color(1f, 0.52f, 0.1f), Bead = new Color(0.55f, 0.12f, 1f), Sting = new Color(1f, 0.16f, 0.1f), Burn = new Color(1f, 0.45f, 0.12f);
        const float Size = 1.1f, Upper = 2.5f, Fore = 2.7f;
        const int Vanes = 6, Links = 6, Leaves = 4;
        // Where each vane was when time stopped for it: how far it had beaten, and how far its outer half had folded.
        static readonly float[] Caught = { 20f, -17f, 9f, -23f, 14f, -6f }, Folded = { -24f, 18f, 30f, 12f, -34f, 22f };

        sealed class Vane { public float Hand; public Skeleton.Hinge Beat, Sweep, Tip; public Transform Out; }

        readonly Vane[] vanes = new Vane[Vanes];
        readonly Skeleton.Limb[] arms = new Skeleton.Limb[2];
        readonly Skeleton.Beat[] cut = { new Skeleton.Beat(0.78f, 0.14f, 0.25f, 0.7f), new Skeleton.Beat(0.78f, 0.14f, 0.25f, 0.7f) };
        readonly Skeleton.Beat jab = new Skeleton.Beat(0.24f, 0.08f, 0.05f, 0.4f), blow = new Skeleton.Beat(0.3f, 0.12f, 0.3f, 0.6f);
        readonly Vector3[] cutAt = new Vector3[2];
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[Leaves];
        readonly List<Transform> armAmber = new List<Transform>(), lastAmber = new List<Transform>(), fires = new List<Transform>();
        readonly List<float> fireLong = new List<float>();
        readonly List<MeshRenderer> glass = new List<MeshRenderer>();
        readonly List<SlowBubble> bubbles = new List<SlowBubble>();
        readonly Transform[] rings = new Transform[3];
        Transform ship, stock, muzzle, sting, backlight;
        Skeleton.Float keel;
        Skeleton.Chain tail;
        Skeleton.Turret projector;
        Material shell, steel, bone, dark, resin, pane;
        Bubbled bead;
        int phase = 1;
        float free, together, dive, slip;
        bool beating, diving;

        /// <summary>The reactor opens only when a bubble bursts; until then the place to be is under one that still has room.</summary>
        sealed class Bubbled : Lock
        {
            public float Left;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left > 0f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (Left > 0f) return Game.I.Player.Angle;
                foreach (SlowBubble b in ((Preserved)boss).bubbles) if (b != null && !b.Dead && b.Filling) return b.Angle;
                return float.NaN;
            }
        }

        protected override float Uptime => 0.5f;
        protected override float Grade => 0.2f;
        protected override bool HullTurns => false;
        protected override float BodyDepth => 2.2f;

        // ---------------------------------------------------------------- the body

        // The ship faces you: its bow is at -z. Everything but the stock hull is built that way round.

        protected override void Build()
        {
            Body.Radius = 4.2f;
            shell = Skins.Of(Surface.Plate, new Color(0.15f, 0.115f, 0.1f), 2.2f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.25f, 0.235f, 0.23f), 0.9f, 0.03f);
            bone = Skins.Of(Surface.Plate, new Color(0.4f, 0.31f, 0.21f), 1.7f, 0.04f);
            dark = Look.Lit(new Color(0.02f, 0.016f, 0.015f));
            resin = Skins.Of(Surface.Ice, Amber * 0.42f, 1.8f, 0.4f, Amber * 0.7f);
            pane = Skins.Of(Surface.Ice, new Color(0.34f, 0.17f, 0.06f), 1.2f, 0.25f, Amber * 0.5f);
            backlight = Around.Backlight(Hull, new Color(1f, 0.5f, 0.12f), 0.3f, R * 3.4f);
            ship = NewNode("Ship");
            ship.localScale = Vector3.one * Size;
            BuildHull();
            BuildReactor();
            BuildProjector();
            keel = Bones.Hang(ship, 0.5f, 0.5f);
            keel.Breath = 0.18f; keel.Roll = 0.8f;
            for (int i = 0; i < Leaves; i++) BuildShutter(i);
            for (int i = 0; i < Vanes; i++) BuildVane(i);
            for (int i = 0; i < 2; i++) BuildArm(i);
            BuildTail();
            BuildAmber();
        }

        void BuildHull()
        {
            if (Kitbash.Real && Fleet.Make(ship, "SpaceSphinx", 3, Livery.Grey, 11f, 1.2f) is Transform made)
            {
                stock = made;
                stock.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Brighten(stock, new Color(3.6f, 3.1f, 2.6f), 1.2f);
            }
            else BuildSpareHull();

            Transform k = Joint(ship, "Fittings", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                // Shoulder armour over the wing engines, and the pedestal each arm stands on.
                Of("SpaceSphinx_ShieldPlate", shell).Fill(2f, 0.6f, 1.7f).Mirror(s < 0).Put(k, P(s * 3.4f, -0.7f, -1.15f), P(-78f, 180f, s * 8f));
                Works("HyperFalcon_Vents", 0.34f).Fill(1.3f, 0.26f, 0.9f).Put(k, P(s * 3.4f, -1.15f, -1.5f), P(-90f, 0f, 0f));
                Bit(k, "Pedestal", Foundry.Hull("pres pedestal", Rib(-1.3f, 0.9f, 0.8f, 0.2f, -0.1f), Rib(-0.4f, 1.5f, 1.3f, 0.3f), Rib(1.1f, 1.3f, 1.2f, 0.3f), Rib(1.9f, 0.7f, 0.6f, 0.2f)), shell, P(s * 2.15f, 0.1f, 0f), P(0f, s * -14f, 0f));
                Works("Cylinderical_Joint", 0.32f).Fill(0.9f, 1.1f, 1.1f).Put(k, P(s * 2.3f, 0.45f, -0.55f), P(0f, 0f, 90f));
                Of("SpaceExcalibur_Armor_02", bone).Fill(0.4f, 1.1f, 2.4f).Mirror(s < 0).Put(k, P(s * 2.85f, 0.75f, 0.5f), P(0f, 180f, s * -38f));
                // Pipes from the shoulders back to the reactor.
                Bit(k, "Pipe", Foundry.Rod("pres pipe" + s, 8, 0.17f, 0.17f, P(s * 1f, 0.7f, -1.3f), P(s * 1.5f, 1.25f, -1f), P(s * 2f, 1f, -0.2f), P(s * 2.1f, 0.6f, 0.7f)), steel);
                // Engines, and lift jets under the wings.
                Fire(P(s * 1.5f, 1.4f, 4.9f), Quaternion.Euler(0f, 180f, 0f), 0.55f, 5f);
                Bit(k, "Lift jet", Turned("pres lift jet", 12, -0.7f, 0f, -0.7f, 0.5f, 0f, 0.56f, 0.5f, 0.7f, 0.6f, 0.66f, 0.2f, 0.42f, 0.1f, 0f), steel, P(s * 3.7f, -2.1f, 1f), P(66f, 0f, 0f));
                Fire(P(s * 3.7f, -2.62f, 1.25f), Quaternion.Euler(-114f, 0f, 0f), 0.42f, 2.6f);
            }
            Kitbash.Join(k);
            Rim.Light(ship, new Color(1f, 0.72f, 0.4f), P(4f, 7f, -5f), 1.1f);
        }

        void Fire(Vector3 at, Quaternion turn, float r, float length)
        {
            fires.Add(Exhaust.Make(ship, r, length, Burn, at, turn));
            fireLong.Add(1f);
        }

        /// <summary>The same lines for a machine without the fleet.</summary>
        void BuildSpareHull()
        {
            stock = Joint(ship, "Hull", Vector3.zero);
            Bit(stock, "Spine", Foundry.Hull("pres spine", Rib(-3f, 1.1f, 1.4f, 0.3f, -0.6f), Rib(-2f, 1.8f, 2.2f, 0.5f, -0.5f), Rib(0f, 2.4f, 2.4f, 0.6f), Rib(2.4f, 2.6f, 2f, 0.6f, 0.7f), Rib(4.8f, 1.8f, 0.9f, 0.3f, 2f)), shell);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("SpaceSphinx_MainWing_part2", shell).Fill(3.4f, 2.4f, 3f).Mirror(s < 0).Put(stock, P(s * 3f, -1f, 0.7f), P(0f, 180f, 0f));
                Of("SpaceSphinx_MainWing_part3", steel).Fill(2.6f, 0.9f, 1.8f).Mirror(s < 0).Put(stock, P(s * 4.4f, -1.7f, 1f), P(0f, 180f, 0f));
                Of("SpaceSphinx_MainPipe", steel).Fill(1.2f, 1f, 3.2f).Put(stock, P(s * 1.5f, 1.4f, 3.2f), P(0f, 180f, 0f));
            }
            Of("SpaceSphinx_MecHand1", steel).Fill(1.8f, 2f, 3.4f).Put(stock, P(0f, -1.7f, -3.2f), P(0f, 180f, 0f));
            Kitbash.Join(stock);
        }

        /// <summary>The weak point's housing: a deep armoured well on the foredeck, a bead of stopped time caged between lens rings at the bottom.</summary>
        void BuildReactor()
        {
            Transform h = Joint(ship, "Reactor", P(0f, 1.05f, 0f));
            Bit(h, "Well", Turned("pres well", 16, 1.8f, 0.9f, 1.2f, 1.28f, -1.5f, 1.28f, -1.72f, 1.42f, -2.1f, 1.42f, -2.24f, 1.28f, -2.24f, 1.08f, -2f, 0.98f, -1f, 0.92f, -0.85f, 0f), shell);
            Bit(h, "Race", Turned("pres race", 16, -2.3f, 1.1f, -2.36f, 1.22f, -2.26f, 1.34f, -2.18f, 1.2f), steel);
            for (int k = 0; k < 8; k++)
            {
                Transform q = Joint(h, "Buttress", Vector3.zero, P(0f, 0f, k * 45f + 22.5f));
                Bit(q, "Rib", Foundry.Hull("pres buttress", Rib(-2f, 0.2f, 0.34f, 0.06f, 0f), Rib(-1.4f, 0.5f, 0.42f, 0.1f), Rib(0.6f, 0.42f, 0.42f, 0.1f)), k % 2 == 0 ? bone : steel, P(1.42f, 0f, 0f));
            }
            Of("VoidWhale_Parts_Buffer", shell).Fill(1.9f, 1f, 1.6f).Put(h, P(0f, -1f, -1.1f), P(0f, 180f, 0f));
            for (int k = 0; k < 4; k++)
                Bit(h, "Prong", Foundry.Rod("pres prong" + k, 6, 0.09f, 0.04f, Forge.Polar(k * Mathf.PI * 0.5f, 0.92f, -1f), Forge.Polar(k * Mathf.PI * 0.5f, 0.86f, -1.4f), Forge.Polar(k * Mathf.PI * 0.5f + 0.2f, 0.5f, -1.75f), Forge.Polar(k * Mathf.PI * 0.5f + 0.35f, 0.3f, -1.7f)), steel);
            Kitbash.Join(h);
            Transform seat = Joint(ship, "Bead Seat", P(0f, 1.05f, -1.4f));
            Heart("Reactor", 100, Bead, 0.26f);
            Ride(Core, seat);
            Core.T.localScale = Vector3.one * Size;
            for (int k = 0; k < rings.Length; k++)
            {
                float r = 0.82f - k * 0.17f;
                rings[k] = Lamp(Core.T, Turned("pres lens" + k, 8, 0.05f, r - 0.1f, 0f, r, -0.1f, r - 0.05f, -0.05f, r - 0.1f), P(0f, 0f, 0.3f - k * 0.16f));
            }
            Guard(bead = new Bubbled(), Core);
        }

        /// <summary>One of four shutters over the well: a ribbed leaf hinged at the rim that stands up clear when the reactor is sprung.</summary>
        void BuildShutter(int i)
        {
            Transform on = Joint(ship, "Shutter", P(0f, 1.05f, 0f), P(0f, 0f, i * 90f + 45f)), t = Joint(on, "Leaf", P(1.12f, 0f, -2.3f));
            Vector3 At(float u, float v) => P(-1.1f * u, (v - 0.5f) * Mathf.Lerp(1.62f, 0.12f, u * u * 0.4f + u * 0.6f), -0.1f - 0.16f * Mathf.Sin(u * 1.6f));
            Bit(t, "Plate", Foundry.Sheet("pres leaf", 6, 4, At, (u, v) => 0.09f), shell);
            for (int s = -1; s <= 1; s++) Bit(t, "Rib", Foundry.Rod("pres leaf rib" + s, 6, 0.07f, 0.05f, At(0.02f, 0.5f + s * 0.32f), At(0.35f, 0.5f + s * 0.3f), At(0.75f, 0.5f + s * 0.22f)), s == 0 ? bone : steel, P(0f, 0f, -0.05f));
            Bit(t, "Pin", Turned("pres leaf pin", 8, -0.62f, 0f, -0.62f, 0.12f, 0.62f, 0.12f, 0.62f, 0f), steel, Vector3.zero, P(90f, 0f, 0f));
            Kitbash.Join(t);
            shutters[i] = Bones.Bend(t, Vector3.up, -114f, 2f, 2.4f, 0.5f);
        }

        /// <summary>The projector under the bow that blows the bubbles: a bell on a gimbal, with three field prongs.</summary>
        void BuildProjector()
        {
            Transform mount = Joint(Joint(ship, "Projector Seat", P(0f, -1.35f, -3.4f), P(0f, 180f, 0f)), "Projector", Vector3.zero), bell = Joint(mount, "Bell", Vector3.zero);
            Works("Bridge_TurretNeck", 0.32f).Fill(1f, 0.7f, 1f).Put(mount);
            Kitbash.Join(mount, bell);
            Bit(bell, "Bell", Turned("pres bell", 14, -0.5f, 0f, -0.5f, 0.36f, 0.2f, 0.4f, 0.5f, 0.34f, 1.1f, 0.62f, 1.5f, 0.84f, 1.56f, 0.76f, 1.1f, 0.5f, 0.6f, 0f), steel);
            for (int k = 0; k < 3; k++) Bit(bell, "Prong", Foundry.Rod("pres bell prong", 6, 0.09f, 0.03f, P(0.66f, 0f, 0.7f), P(1f, 0f, 1.3f), P(0.92f, 0f, 1.95f), P(0.62f, 0f, 2.3f)), bone, Vector3.zero, P(0f, 0f, 90f + k * 120f));
            Bit(bell, "Coil", Turned("pres bell coil", 12, 0.7f, 0.5f, 0.76f, 0.66f, 0.92f, 0.66f, 0.98f, 0.52f), Look.Glow(Amber, 1.1f));
            Kitbash.Join(bell);
            muzzle = Joint(bell, "Muzzle", P(0f, 0f, 1.7f));
            projector = Bones.Gun(mount, bell, 55f, 50f, 40f, 160f);
        }

        /// <summary>A vane on the ship's back: an armoured root on a pin, a long spar and ribs with amber panes, and an outer half on its own
        /// hinge. It lies along its node's +x.</summary>
        void BuildVane(int i)
        {
            int k = i % 3;
            float s = i < 3 ? 1f : -1f, up = 58f - 34f * k, a = 2.5f - 0.28f * k, b = 2.7f - 0.35f * k, wide = 1.35f - 0.12f * k;
            Vane v = vanes[i] = new Vane { Hand = s };
            Vector3 at = P(s * (1.15f + 0.1f * k), 1.75f - 0.55f * k, 2f + 0.55f * k);
            Bit(ship, "Pylon", Foundry.Rod($"pres pylon {k} {s}", 8, 0.36f, 0.3f, P(s * 0.4f, 0.9f - 0.3f * k, 2.4f), Vector3.Lerp(P(s * 0.4f, 0.9f - 0.3f * k, 2.4f), at, 0.6f), at), shell);
            Transform beat = Joint(ship, "Vane", at, P(0f, 0f, s > 0f ? up : 180f - up)), sweep = Joint(beat, "Sweep", Vector3.zero), tip = Joint(sweep, "Tip", P(a, 0f, 0.05f));
            v.Out = sweep;
            Bit(beat, "Hub", Turned("pres vane hub", 10, -0.5f, 0f, -0.5f, 0.3f, -0.3f, 0.42f, 0.3f, 0.42f, 0.5f, 0.3f, 0.5f, 0f), steel, Vector3.zero, P(90f, 0f, 0f));

            // The chord hangs to the trailing side, which is down on both sides of the ship.
            string key = $"pres vane {k} {s}";
            Vector3 In(float u, float w) => P(a * u, -s * wide * Mathf.Lerp(0.55f, 1f, u) * w + s * 0.12f, 0.1f * Mathf.Sin(w * 3f));
            Vector3 Outer(float u, float w) => P(b * u, -s * (wide * w * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u * 0.96f)) + 0.35f * u * u) + s * 0.12f, 0.1f * Mathf.Sin(w * 3f) + 0.12f * u * u);
            for (int half = 0; half < 2; half++)
            {
                Transform t = half == 0 ? sweep : tip;
                Func<float, float, Vector3> On = half == 0 ? In : Outer;
                Bit(t, "Spar", Foundry.Rod(key + " spar" + half, 7, half == 0 ? 0.24f : 0.17f, half == 0 ? 0.18f : 0.05f, On(0f, 0f), On(0.5f, 0f), On(1f, 0f)), bone);
                for (int r = 0; r < 4; r++)
                {
                    float u = 0.12f + r * 0.27f;
                    Bit(t, "Rib", Foundry.Rod($"{key} rib {half} {r}", 5, 0.075f, 0.035f, On(u, 0f), On(u + 0.02f, 0.5f), On(Mathf.Min(1f, u + 0.05f), 1.04f)), steel, P(0f, 0f, -0.03f));
                    if (r < 3)
                    {
                        // One pane of the outer half was broken before it ever stopped.
                        if (half == 1 && r == (i + 1) % 3) continue;
                        float u1 = u + 0.25f;
                        glass.Add(Bit(t, "Pane", Foundry.Sheet($"{key} pane {half} {r}", 2, 3, (x, y) => On(Mathf.Lerp(u + 0.02f, u1, x), Mathf.Lerp(0.08f, 0.94f, y)), (x, y) => 0.04f), pane).GetComponent<MeshRenderer>());
                    }
                }
                Bit(t, "Trailing edge", Foundry.Rod(key + " edge" + half, 5, 0.05f, 0.03f, On(0.1f, 1f), On(0.5f, 1f), On(0.93f, 1f)), steel);
            }
            Of("SpaceExcalibur_Tiny_Wing", shell).Fill(0.3f, 0.75f, 1.7f).Put(sweep, P(0.85f, -s * 0.18f, -0.14f), P(0f, 90f, 0f));
            Bit(tip, "Hinge", Turned("pres vane pin", 8, -0.26f, 0f, -0.26f, 0.17f, 0.26f, 0.17f, 0.26f, 0f), steel, P(0f, s * 0.1f, 0f));
            Kitbash.Join(tip);
            Kitbash.Join(sweep, tip);
            v.Beat = Bones.Bend(beat, Vector3.forward * s, -34f, 38f, 1.9f, 0.6f);
            v.Sweep = Bones.Bend(sweep, Vector3.up, -72f, 14f, 1.7f, 0.6f);
            v.Tip = Bones.Bend(tip, Vector3.forward * s, -52f, 44f, 1.5f, 0.5f);
        }

        /// <summary>A scythe arm: stock arm plating on two bones, and for a hand a long curved blade with a ground edge.</summary>
        void BuildArm(int i)
        {
            float s = i * 2 - 1;
            Transform upper = Joint(ship, "Scythe Arm", P(s * 2.35f, 0.5f, -0.75f)), lower = Joint(upper, "Forearm", P(0f, 0f, Upper)), hand = Joint(lower, "Scythe", P(0f, 0f, Fore));
            Knuckle(upper, 0.72f, 0.5f, steel);
            Of("MeteorMantis_Arm", shell).Fill(0.95f, 1.05f, Upper + 0.3f).Mirror(s < 0f).Put(upper, P(0f, 0f, Upper * 0.5f));
            Of("SpaceSphinx_ShieldPlate", bone).Fill(1.05f, 0.3f, 1.5f).Put(upper, P(0f, 0.55f, Upper * 0.45f));
            Kitbash.Join(upper, lower);
            Knuckle(lower, 0.62f, 0.44f, steel);
            Of("StriderOx_Arm", shell).Fill(0.62f, 0.9f, Fore + 0.2f).Put(lower, P(0f, 0f, Fore * 0.5f));
            Bit(lower, "Sinew", Foundry.Rod("pres sinew", 7, 0.1f, 0.1f, P(0f, -0.42f, 0.2f), P(0f, -0.62f, 1.1f), P(0f, -0.34f, 2.3f)), steel);
            Kitbash.Join(lower, hand);
            Knuckle(hand, 0.46f, 0.34f, steel);
            Of("CraizanStar_Wing3", bone).Fill(0.24f, 1.15f, 4.4f).Put(hand, P(0f, -0.15f, 1.9f));
            Vector3 Back(float u) => P(0f, 0.36f - 0.95f * u * u, 0.1f + 4.1f * u);
            Bit(hand, "Back", Foundry.Rod("pres scythe back", 6, 0.2f, 0.03f, Back(0f), Back(0.35f), Back(0.7f), Back(1f)), shell);
            for (int k = 0; k < 5; k++)
            {
                Vector3 root = Back(0.2f + k * 0.14f) + P(0f, -0.5f, 0f);
                Bit(hand, "Tooth", Foundry.Rod("pres scythe tooth", 5, 0.12f, 0.01f, Vector3.zero, P(0f, -0.3f, 0.05f), P(0f, -0.5f, -0.18f)), steel, root);
            }
            Kitbash.Join(hand);
            arms[i] = Bones.Arm(upper, lower, hand, 2f, 0.62f);
            arms[i].Elbow = P(s * 0.75f, 1f, 0.1f);
            Piston(Bones, ship, P(s * 1.95f, 0.1f, -1.5f), upper, P(0f, -0.35f, 1.5f), 1.3f, 0.13f, shell, steel);
            Piston(Bones, upper, P(0f, 0.55f, 0.9f), lower, P(0f, 0.42f, 0.8f), 1.5f, 0.11f, shell, steel);
        }

        /// <summary>The tail: six armoured links from a turntable on the stern, arched up and over the ship, and the stinger gun they carry.</summary>
        void BuildTail()
        {
            Transform on = Joint(ship, "Tail Root", P(0f, 2.3f, 4f));
            Works("Bridge_TurretHexagonal", 0.34f).Fill(2f, 0.5f, 2f).Put(on);
            Bit(on, "Collar", Turned("pres tail collar", 12, -0.2f, 0.7f, 0f, 0.8f, 0.4f, 0.62f, 0.5f, 0.4f), shell, Vector3.zero, P(-90f, 0f, 0f));
            Kitbash.Join(on);
            var links = new Transform[Links];
            for (int i = 0; i < Links; i++)
            {
                float r = 0.62f - 0.055f * i;
                Transform t = links[i] = Joint(i == 0 ? on : links[i - 1], "Link", i == 0 ? P(0f, 0.2f, 0f) : P(0f, 0f, 1.22f), P(i == 0 ? -58f : -27f, 0f, 0f));
                Knuckle(t, r * 1.12f, r * 0.62f, steel);
                Bit(t, "Link", Foundry.Hull("pres link" + i, Rib(0.05f, r * 0.9f, r * 0.9f, r * 0.2f), Rib(0.3f, r * 1.5f, r * 1.5f, r * 0.4f), Rib(0.95f, r * 1.35f, r * 1.35f, r * 0.35f), Rib(1.15f, r * 0.8f, r * 0.8f, r * 0.2f)), shell);
                // A lapped plate down its back and a rib either side, so each link reads as a link.
                Of("SpaceSphinx_ShieldPlate", i % 2 == 0 ? bone : steel).Fill(r * 1.7f, r * 0.5f, 1.15f).Put(t, P(0f, r * 0.8f, 0.6f));
                for (int s = -1; s <= 1; s += 2) Bit(t, "Hose", Foundry.Rod($"pres hose {i} {s}", 6, 0.07f, 0.07f, P(s * r * 0.6f, -r * 0.55f, 0.1f), P(s * r * 0.72f, -r * 0.8f, 0.6f), P(s * r * 0.5f, -r * 0.5f, 1.12f)), steel);
                if (i < Links - 1) continue;
                Transform gun = Joint(t, "Stinger", P(0f, 0f, 1.2f), P(26f, 0f, 0f));
                Works("StarSparrow_Plasma", 0.36f).Fill(0.8f, 0.72f, 1.5f).Put(gun, P(0f, 0f, 0.4f));
                Bit(gun, "Barrel", Turned("pres stinger", 10, 0.9f, 0f, 0.9f, 0.24f, 1.5f, 0.16f, 2.2f, 0.12f, 2.2f, 0.2f, 2.5f, 0.17f, 2.5f, 0.09f, 2.3f, 0f), steel);
                for (int s = -1; s <= 1; s += 2) Bit(gun, "Barb", Foundry.Rod("pres barb" + s, 6, 0.13f, 0.01f, P(s * 0.34f, 0f, 0.4f), P(s * 0.62f, 0f, 1.1f), P(s * 0.4f, 0f, 2f)), bone);
                Bit(gun, "Charge", Turned("pres sting charge", 10, 1.55f, 0.15f, 1.6f, 0.23f, 1.75f, 0.23f, 1.8f, 0.14f), Look.Glow(Sting, 1.7f));
                sting = Joint(gun, "Muzzle", P(0f, 0f, 2.6f));
            }
            for (int i = 0; i < Links; i++) if (i < Links - 1) Kitbash.Join(links[i], links[i + 1]); else Kitbash.Join(links[i]);
            tail = Bones.String(links, 2.5f, 0.85f, 0.05f);
        }

        /// <summary>What still holds it: hard amber in broken lumps, run together, with drips where it was still soft.</summary>
        void BuildAmber()
        {
            armAmber.Add(Lumps(arms[1].T, "arm", P(0f, 0.1f, 0.6f), P(0.75f, 0.7f, 1.3f), 7));
            armAmber.Add(Lumps(arms[0].Grip, "blade", P(0f, 0f, 0.9f), P(0.5f, 0.65f, 1.2f), 6));
            armAmber.Add(Lumps(tail[1], "tail", P(0f, 0f, 0.6f), P(0.8f, 0.8f, 0.9f), 7));
            armAmber.Add(Lumps(ship, "shoulder", P(2.6f, 0.9f, 0.5f), P(1.3f, 0.8f, 1.2f), 9));
            lastAmber.Add(Lumps(ship, "back", P(-1.6f, 1.4f, 2.2f), P(1.3f, 1f, 1f), 10));
            lastAmber.Add(Lumps(ship, "wing", P(-4.2f, -1.3f, 0.2f), P(1.2f, 0.8f, 1.1f), 9));
            lastAmber.Add(Lumps(vanes[1].Out, "vane", P(1.5f, -0.4f, 0f), P(0.9f, 0.6f, 0.35f), 6));
            lastAmber.Add(Lumps(vanes[3].Out, "high vane", P(1f, 0.4f, 0f), P(0.8f, 0.6f, 0.35f), 6));
        }

        Transform Lumps(Transform on, string name, Vector3 at, Vector3 over, int count)
        {
            Transform t = Joint(on, "Amber", at);
            var s = new Sculpt();
            int seed = name.Length * 31;
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f, h = Forms.Hash(i, seed), g = Forms.Hash(i, seed + 7);
                Vector3 c = Vector3.Scale(over, P(Mathf.Cos(a) * (0.3f + 0.7f * h), Mathf.Sin(a) * (0.3f + 0.7f * h), g * 2f - 1f)) * 0.8f;
                float big = Mathf.Min(over.x, over.y) * (0.42f + 0.4f * g);
                s.Lump(c, P(big, big * (0.8f + 0.5f * h), big * 1.1f), Quaternion.Euler(a * 40f, a * 70f, a * 57f), 0.15f, 9, 6);
            }
            Forms.Put(t, "Lumps", s, resin);
            return t;
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            foreach (Skeleton.Beat b in cut) b.Tick(dt);
            jab.Tick(dt); blow.Tick(dt);
            Around.Fade(backlight, CurrentZ - Z);
            bool dying = State != St.Fight && State != St.Intro;
            if (!dying) CoreOpen = bead.Open(Core);
            free = Mathf.MoveTowards(free, phase >= 2 ? 1f : 0f, dt * 0.9f);
            together = Mathf.MoveTowards(together, beating ? 1f : 0f, dt * 1.1f);
            dive = Mathf.MoveTowards(dive, diving ? 1f : 0f, dt * 1.6f);
            float loose = Tunnel.EaseInOut(free), fold = Tunnel.EaseInOut(dive);
            Vector3 mark = PlayerReady ? G.Player.Position : CentrePos + Vector3.back * 17f;
            Vector3 to = ship.InverseTransformPoint(mark);

            if (!dying)
            {
                // Held, it hardly stirs; loose, it leans after you and throws its weight behind each cut.
                float swing = cut[1].Mix(0f, 6f, -8f) - cut[0].Mix(0f, 6f, -8f);
                keel.Lean = P(Mathf.Clamp(to.y / 8f, -1f, 1f) * 3f * loose + blow.Mix(0f, -3f, 3f) - 10f * fold, Mathf.Clamp(to.x / 8f, -1f, 1f) * -6f * loose + swing, Mathf.Sin(FightTime * 0.5f) * 2f * loose);
                keel.Shift = P(Mathf.Sin(FightTime * 0.33f) * 0.35f * loose, Mathf.Sin(FightTime * 2.6f) * 0.25f * together, blow.Mix(0f, 0.3f, -0.4f));
            }

            PoseArms(loose, fold);
            PoseVanes(dt, loose, fold);
            tail.Bend = P(jab.Mix(0f, 34f, -42f) * (0.35f + 0.65f * loose) + 95f * fold + (CoreOpen ? 16f : 0f) + Mathf.Sin(FightTime * 0.8f) * 7f * loose, Mathf.Clamp(to.x / 8f, -1f, 1f) * -30f * loose, 0f);

            for (int i = 0; i < Leaves; i++)
                if (!shutters[i].Limp) shutters[i].Aim = CoreOpen ? -106f + Mathf.Sin(FightTime * 7f + i) * 2f : 0f;
            for (int k = 0; k < rings.Length; k++) rings[k].localRotation = Quaternion.Euler(0f, 0f, FightTime * (CoreOpen ? 60f : 6f) * (k % 2 == 0 ? 1f : -1f));

            for (int i = 0; i < fires.Count; i++)
            {
                // Its engines stopped too: short still flames that lengthen as time comes back to them.
                bool main = i % 2 == 0;
                float want = (main ? 0.25f + 0.6f * loose + 1.2f * fold : 0.45f + 0.4f * loose + 0.35f * together) * (dying && !diving ? 0.3f : 1f);
                fireLong[i] = Mathf.MoveTowards(fireLong[i], want, dt * 1.5f);
                fires[i].localScale = P(Mathf.Lerp(0.7f, 1f, fireLong[i]), Mathf.Lerp(0.7f, 1f, fireLong[i]), fireLong[i]);
            }
        }

        void PoseArms(float loose, float fold)
        {
            for (int i = 0; i < 2; i++)
            {
                if (arms[i].Limp) continue;
                float s = i * 2 - 1, breath = Mathf.Sin(FightTime * 1.3f + i * 1.4f) * 0.14f * loose;
                // One was caught at the top of a stroke, the other at the bottom of it. Loose, they fold like a mantis's.
                Vector3 held = i == 1 ? P(4.3f, 3.2f, -2.6f) : P(-3.9f, -1.9f, -3.9f), guard = P(s * 3.2f, 0.9f + breath, -3.6f + breath);
                float wrist = i == 1 ? 34f : 12f;
                Vector3 rest = Vector3.Lerp(held, guard, loose);
                rest = Vector3.Lerp(rest, P(s * 3f, 1.2f, -5.2f), fold);
                if (CoreOpen) rest += P(s * 1.1f, 0.5f, 0.5f) * loose;     // thrown wide when the reactor is sprung
                arms[i].Reach = cut[i].Mix(rest, P(s * 3.8f, 3.6f, -1.4f), cutAt[i]);
                arms[i].Wrist = P(cut[i].Mix(Mathf.Lerp(Mathf.Lerp(wrist, 104f, loose), 20f, fold), 74f, 6f), 0f, 0f);
            }
        }

        void PoseVanes(float dt, float loose, float fold)
        {
            // While time holds them, now and then one slips a little further through its beat, and stops again.
            slip -= dt;
            if (slip <= 0f && State == St.Fight)
            {
                slip = Random.Range(0.5f, 1.3f);
                Vane v = vanes[Random.Range(0, Vanes)];
                if (together < 0.5f && !v.Beat.Limp) { v.Beat.Kick(Random.Range(-1f, 1f) * 130f); v.Tip.Kick(Random.Range(-1f, 1f) * 170f); }
            }
            for (int i = 0; i < Vanes; i++)
            {
                Vane v = vanes[i];
                if (v.Beat.Limp) continue;
                int k = i % 3;
                float at = FightTime * 1.35f * Tunnel.TwoPi - k * 0.35f, beat = Mathf.Sin(at) * 25f, late = Mathf.Cos(at) * -26f;
                v.Beat.Aim = Mathf.Lerp(Caught[i], beat, together);
                v.Tip.Aim = Mathf.Lerp(Folded[i], late, together);
                v.Sweep.Aim = Mathf.Lerp(-6f - 5f * k + blow.Mix(0f, -10f, 6f) * loose, -10f, together) - 52f * fold;
            }
        }

        protected override void OnLit(Part p, bool open) => AudioHub.I.Play(open ? Sfx.Roll : Sfx.Hit, 0.45f, open ? 0.7f : 0.6f);

        // ---------------------------------------------------------------- what it does

        T Put<T>(T h) where T : Hazard { G.AddHazard(h); return h; }

        protected override IEnumerator Round()
        {
            int now = Health01 > 0.67f ? 1 : Health01 > 0.34f ? 2 : 3;
            while (phase < now) yield return BreakOut();
            float way = Random.value < 0.5f ? 1f : -1f;
            bubbles.RemoveAll(b => b == null || b.Dead);
            for (int i = 0; i < (phase == 1 ? 1 : 2); i++)
            {
                float at = G.Player.Angle + (i == 0 ? 0.35f * way : -1.9f * way);
                projector.Track(Tunnel.Ring(at));
                blow.Go();
                yield return Wait(0.32f);
                bubbles.Add(Put(SlowBubble.Blow(this, at, i == 0 ? 4.2f : 6.2f, () => muzzle.position, () => Core.T.position, Burst)));
                projector.Fire(0.3f);
                AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f);
                yield return Wait(0.35f);
            }
            // It stings its own bubbles: those hang there too.
            for (float t = 0f, next = 0.5f; bubbles.Exists(b => b != null && !b.Dead); t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next = t + (phase == 1 ? 1.05f : 0.8f);
                    StartCoroutine(Jab());
                }
                yield return null;
            }
            yield return Wait(1.7f);
            if (phase >= 2) yield return Cuts(way);
            if (phase == 3)
            {
                // Every vane beats together for once, it folds them back, and it comes down.
                diving = true;
                Body.Radius = 6.4f;
                yield return Charge(G.Player.Angle, 1f, 1.35f, 1.1f);
                Body.Radius = 4.2f;
                diving = false;
                yield break;
            }
            float gap = G.Player.Angle + 1.2f * way;
            blow.Go();
            Wave(Sting, 0.95f, 1f, 0.5f, gap, gap + Mathf.PI);
            yield return Wait(2.1f);
        }

        /// <summary>The tail draws back and drives a sting down your lane.</summary>
        IEnumerator Jab()
        {
            jab.Go();
            yield return Wait(0.3f);
            if (State != St.Fight || !PlayerReady) yield break;
            G.Shots.FireEnemy(sting.position, G.Player.Angle + Random.Range(-0.25f, 0.25f), 13f, 1.1f);
            Effects.I.Sparks(sting.position, Sting, 4);
        }

        /// <summary>The arms cut by turns, each at the slice of the ring you are on when it is drawn back; the last time both at once.</summary>
        IEnumerator Cuts(float way)
        {
            int n = phase == 2 ? 3 : 4;
            for (int k = 0; k < n; k++)
            {
                float a = G.Player.Angle + (k % 2 == 0 ? 0f : 0.25f * way);
                bool both = phase == 3 && k == n - 1;
                int hand = Mathf.Cos(a) > 0f ? 1 : 0;
                Cut(hand, a);
                if (both) { Cut(1 - hand, a + Mathf.PI); Slices(0.42f, Sting, 0.95f, 0.3f, a, a + Mathf.PI); }
                else Slices(0.34f, Sting, 0.92f, 0.3f, a);
                yield return Wait(both ? 1.6f : 1.05f);
            }
            yield return Wait(0.3f);
        }

        void Cut(int i, float angle)
        {
            cutAt[i] = ship.InverseTransformPoint(Tunnel.Ring(angle) * 0.75f + Vector3.forward * 5f);
            cut[i].Go();
            AudioHub.I.Play(Sfx.Roll, 0.5f, 0.6f);
        }

        /// <summary>A bubble has let go: your shots land on the bead all at once, and its shutters are sprung for a moment after.</summary>
        void Burst(float full)
        {
            if (full > 0.05f) Strike(Core, 0.08f * full);
            if (full > 0.4f) bead.Left = 1.9f;
            keel.Kick(Vector3.forward * 3f * full, P(-20f * full, 0f, 0f));
        }

        /// <summary>It strains, and the next of the amber goes.</summary>
        IEnumerator BreakOut()
        {
            Warn();
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                keel.Kick(Random.insideUnitSphere * (20f * Time.deltaTime), Random.insideUnitSphere * (300f * Time.deltaTime));
                yield return null;
            }
            phase++;
            List<Transform> off = phase == 2 ? armAmber : lastAmber;
            while (off.Count > 0)
            {
                Transform a = off[0];
                off.RemoveAt(0);        // so that dying half way through doesn't break it twice
                Effects.I.Debris(a.position, Amber, 5, 0.8f);
                Breakup.I.Wreck(a, CentrePos, Vector3.zero, 1.3f, 1.8f, 0f, 14, 0f);
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.6f);
                Juice.I.Shake(0.15f);
                yield return Wait(0.09f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.3f);
            Bones.Jolt(0.8f);
            if (phase == 3)
            {
                beating = true;
                Material hot = Skins.Of(Surface.Ice, new Color(0.4f, 0.09f, 0.04f), 1.2f, 0.4f, new Color(1f, 0.25f, 0.05f) * 0.7f);
                foreach (MeshRenderer m in glass) if (m != null) m.sharedMaterial = hot;
            }
            yield return Wait(0.8f);
        }

        /// <summary>One shutter is blown off its pin and one arm's plating goes.</summary>
        protected override void OnHalved()
        {
            shutters[2].Limp = true; shutters[2].Droop = -70f;
            Effects.I.Burst(shutters[2].T.position, Amber, 1.6f, 14, false);
            keel.Roll = 1.8f;
            Bones.Jolt(1.4f);
        }

        /// <summary>Its vanes come loose one after the next and it tears itself free and makes for the end of the lane; but every wound it was
        /// spared while time stood still comes due at once, and it goes to pieces on the way.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            foreach (Transform a in armAmber) Breakup.I.Wreck(a, CentrePos, Vector3.zero, 1.2f, 1.6f, 0f, 10, 0f);
            foreach (Transform a in lastAmber) Breakup.I.Wreck(a, CentrePos, Vector3.zero, 1.2f, 1.6f, 0f, 10, 0f);
            armAmber.Clear(); lastAmber.Clear();
            phase = 3;
            foreach (Skeleton.Hinge h in shutters) { h.Limp = true; h.Droop = -96f; h.Kick(-300f); }
            Core.T.gameObject.SetActive(false);
            Vfx.I.Fireball(ship.TransformPoint(P(0f, 1.05f, -1.8f)), 1.6f, Bead);
            for (int i = 0; i < Vanes; i++)
            {
                vanes[i].Beat.Kick(220f);
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f + 0.08f * i);
                Effects.I.Sparkle(vanes[i].Out.TransformPoint(P(2f, 0f, 0f)), Amber, 8, 1.3f);
                yield return Wait(0.16f);
            }
            beating = true; diving = true;
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.6f);
            Juice.I.Shake(0.4f);
            float next = 0.4f;
            int torn = 0;
            Transform[] shed = { vanes[4].Beat.T, arms[0].T, vanes[2].Beat.T, tail[0], vanes[1].Beat.T, arms[1].T };
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                // Up and round to one side, nose lifting, then away down the lane, shedding what it carries.
                float e = t / 2.6f;
                BodyAngle = 0.5f + 1.3f * e;
                BodyOut = 0.7f * Mathf.Sin(Mathf.Min(1f, e * 1.5f) * Mathf.PI * 0.5f);
                CurrentZ = Z - 3f * Mathf.Sin(Mathf.Min(1f, e * 2.5f) * Mathf.PI) + 28f * e * e * e;
                keel.Lean = P(-14f * e, 150f * Tunnel.EaseInOut(e * 1.2f), 24f * Mathf.Sin(e * 3f));
                if (t > next)
                {
                    next += Mathf.Lerp(0.38f, 0.24f, e);
                    Vector3 at = CentrePos + (Vector3)Random.insideUnitCircle * R * 0.5f;
                    if (torn < shed.Length)
                    {
                        at = shed[torn].position;
                        Bones.Shed(shed[torn++], (at - CentrePos).normalized * 5f + Vector3.back * 3f);
                    }
                    Vfx.I.Fireball(at, Random.Range(1f, 1.8f), Amber);
                    AudioHub.I.Play(Sfx.Boom, 0.8f, Random.Range(0.6f, 1f));
                    Juice.I.Shake(0.25f);
                }
                yield return null;
            }
            Vfx.I.Fireball(CentrePos, 4.2f, Bead);
            Blast(5f);
        }
    }

    /// <summary>
    /// The Preserved's bubble of slow time. It takes every shot that flies into it and holds it there. Full, or out of time, it
    /// shudders over the slice of ring under it, then lets everything go: yours on to the bead, its stings down on that slice.
    /// </summary>
    public sealed class SlowBubble : Standing
    {
        const float Shudder = 1f, Flight = 0.3f, Depth = 8.5f, Size = 2.1f, Room = 42f, Spread = 0.62f;
        KitBoss boss;
        Func<Vector3> mouth, heart;
        Action<float> burst;
        readonly List<Transform> yours = new List<Transform>(), stings = new List<Transform>();
        readonly List<Vector3> yourAt = new List<Vector3>(), stingAt = new List<Vector3>();
        Transform skin, glow, clouds;
        static Material mist;
        MeshRenderer mark, film;
        float life, held;
        bool ending;
        public float Angle { get; private set; }
        public bool Filling => !ending && Age > 0.3f;
        float Full => Mathf.Clamp01(held / Room);
        Vector3 Middle => Tunnel.Point(Angle, Depth);

        public static SlowBubble Blow(KitBoss boss, float angle, float life, Func<Vector3> mouth, Func<Vector3> heart, Action<float> burst)
        {
            SlowBubble b = New<SlowBubble>(Game.I.HazardRoot, "Slow Bubble", life + Shudder + Flight, 0.3f, false);
            b.boss = boss; b.Angle = Tunnel.Wrap(angle); b.life = life; b.mouth = mouth; b.heart = heart; b.burst = burst;
            Color honey = new Color(1f, 0.6f, 0.14f), light = new Color(1f, 0.86f, 0.5f);
            b.skin = new GameObject("Skin").transform;
            b.skin.SetParent(b.transform, false);
            b.film = MeshKit.Child(b.skin, "Film", MeshKit.Arc(0.93f, 1f, 0f, Tunnel.TwoPi, 32, 0.05f), Look.Glow(honey, 1.7f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            // Thick air inside it, turning slowly, and three bright seams bent over its near side.
            if (mist == null) mist = Look.Cloud(new Color(1f, 0.5f, 0.12f, 0.5f), true);
            b.clouds = new GameObject("Clouds").transform;
            b.clouds.SetParent(b.skin, false);
            for (int i = 0; i < 3; i++) MeshKit.Child(b.clouds, "Cloud", Look.CloudCard(i), mist, new Vector3(0.12f * (i - 1), 0.1f * (i % 2), 0.15f * i), new Vector3(0f, 0f, 120f * i), 0.98f);
            for (int i = 0; i < 3; i++) MeshKit.Child(b.skin, "Seam", MeshKit.Arc(0.93f, 0.97f, 0.5f + i * 0.4f, 1.9f - 0.3f * i, 14, 0.03f), Look.Glow(honey, 0.9f), Vector3.zero, new Vector3(66f - 9f * i, 0f, 20f + 118f * i));
            MeshKit.Child(b.skin, "Shine", MeshKit.Arc(0.74f, 0.8f, 1.9f, 0.8f, 8, 0.03f), Look.Glow(light, 1.5f), new Vector3(0f, 0f, -0.4f), Vector3.zero);
            b.glow = MeshKit.Child(b.skin, "Glow", Look.HaloCard, Look.Halo(honey, 0.6f), new Vector3(0f, 0f, 0.3f), Vector3.zero, 2.9f).transform;
            for (int i = 0; i < 6; i++)
            {
                b.stings.Add(MeshKit.Child(b.transform, "Sting", MeshKit.Octa(0.16f, 0.16f, 0.75f), Look.Glow(new Color(1f, 0.16f, 0.1f), 2f), Vector3.zero, Vector3.zero).transform);
                b.stingAt.Add(new Vector3(Mathf.Cos(i * 1.05f), Mathf.Sin(i * 1.05f), 0f) * Size * (0.35f + 0.1f * (i % 3)));
            }
            b.mark = Mark(b.transform, b.Angle, Spread);
            b.Draw(0f);
            return b;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.75f && Mathf.Abs(Tunnel.Delta(Angle, Mathf.Atan2(p.y, p.x))) < Spread + hull;

        /// <summary>While it has room, the place to be is under it.</summary>
        public override float LaneAt(float angle) => Filling && held < Room ? angle + Mathf.Clamp(Tunnel.Delta(angle, Angle), -1.3f, 1.3f) : float.NaN;

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Filling || prevZ > Depth || z < Depth || Mathf.Abs(Tunnel.Delta(Angle, angle)) > Size / Tunnel.ConeRadius(Depth)) return false;
            held += damage;
            if (yours.Count < 14)
            {
                yours.Add(MeshKit.Child(transform, "Held", MeshKit.Octa(0.14f, 0.14f, 0.8f), Look.Glow(new Color(0.15f, 0.55f, 1f), 2f), Vector3.zero, Vector3.zero).transform);
                Vector2 at = Random.insideUnitCircle * Size * 0.7f;
                yourAt.Add(new Vector3(at.x, at.y, Random.Range(-0.6f, 0.6f)));
            }
            AudioHub.I.Play(Sfx.Flick, 0.35f, 0.6f + Full);
            if (held >= Room) End();
            return true;
        }

        void End()
        {
            ending = true;
            WarnTime = Age + Shudder + Flight;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 1.5f);
        }

        protected override void OnDestroy() => Hulks.Release(gameObject);        // its mist is on cards that everyone shares

        protected override void Draw(float dt)
        {
            if (boss == null || boss.State != Boss.St.Fight) { Remove(); return; }
            if (!ending && Age >= life) End();
            float left = WarnTime - Age;                                // until the stings are at the ring
            float grown = Tunnel.EaseOut(Age / 0.7f), off = ending ? Mathf.Clamp01(1f - (left - Flight) / Shudder) : 0f;
            Vector3 mid = Vector3.Lerp(mouth(), Middle, Tunnel.EaseInOut(Age / 0.7f));
            bool gone = ending && left <= Flight;
            float shake = off * 0.22f;
            mid += new Vector3(Mathf.Sin(Age * 61f), Mathf.Cos(Age * 53f), 0f) * shake;
            skin.position = mid;
            skin.localScale = Vector3.one * Mathf.Max(0.01f, gone ? 0.01f : Size * grown * (1f + 0.12f * off + 0.03f * Mathf.Sin(Age * 3f)));
            skin.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(Age * 0.9f));
            clouds.localRotation = Quaternion.Euler(0f, 0f, Age * 26f);
            if (gone && film.enabled)
            {
                film.enabled = false;
                Effects.I.Burst(Middle, new Color(1f, 0.7f, 0.25f), 1.8f, 16, false);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 1.5f);
            }
            float fly = gone ? Mathf.Clamp01(1f - left / Flight) : 0f;
            for (int i = 0; i < stings.Count; i++)
            {
                Vector3 at = mid + stingAt[i] * grown, to = Tunnel.Ring(Angle + Spread * (i / 2.5f - 1f)) * 1.03f;
                if (Age >= WarnTime) at = to + (to - Middle).normalized * (Age - WarnTime) * 40f; else at = Vector3.Lerp(at, to, fly * fly);
                stings[i].position = at;
                stings[i].rotation = Quaternion.LookRotation(to - Middle);
            }
            for (int i = 0; i < yours.Count; i++)
            {
                Vector3 to = heart();
                yours[i].position = Vector3.Lerp(mid + yourAt[i], to, fly * fly);
                yours[i].rotation = Quaternion.LookRotation(gone ? to - Middle : Vector3.forward);
                if (Age >= WarnTime && yours[i].gameObject.activeSelf) yours[i].gameObject.SetActive(false);
            }
            mark.enabled = ending && Age < LiveTo && (gone || Mathf.Repeat(Age * Mathf.Lerp(5f, 13f, off), 1f) < 0.6f);
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.6f);
            Juice.I.Shake(0.2f);
            burst(Full);
        }
    }
}
