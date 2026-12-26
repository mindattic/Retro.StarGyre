using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 69, THE SWARMLORD (RSG-T137): a long white carrier, a stock hull with six launch decks folded up against her flanks and a tall bridge
    /// behind mirrored louvres. She launches one gold drone. Again and again she turns the louvres edge on and counts: her call goes from drone to
    /// drone, each answers, and for every one still flying another comes off the decks. The bridge can be hurt for as long as she counts, and if
    /// nothing is left to answer she goes on calling, open. In between the drones shoot, and dive down marked lanes together. Half gone, each drone
    /// answers the call with a shot, and sometimes they dive one after another round the ring.
    /// </summary>
    public sealed class Swarmlord : KitBoss
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => BossCatalog.Add<Swarmlord>(69, "counts her drones, and every one you left alive becomes two");

        internal static readonly Color Gold = new Color(1f, 0.68f, 0.22f);
        static readonly Color Command = new Color(0.45f, 0.85f, 1f);
        const int Slats = 7, Most = 8, Decks = 6;
        const float Long = 20f, Under = -5f;            // the hull's length; how far below the middle it lies, so that its bridge is in the middle
        const float Wide = 3.9f;                        // where a deck is hinged
        static readonly float[] DeckAt = { -6.6f, -2.9f, 6.6f };

        readonly Skeleton.Hinge[] slats = new Skeleton.Hinge[Slats], decks = new Skeleton.Hinge[Decks];
        readonly Transform[] sleds = new Transform[Decks];
        readonly MeshRenderer[] rails = new MeshRenderer[Decks], tally = new MeshRenderer[Most];
        readonly float[] lowered = new float[Decks];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] mouths = new Transform[2];
        readonly List<SwarmDrone> drones = new List<SwarmDrone>();
        Transform ship, tilt, head, seat, dish, stock;
        Skeleton.Float poise;
        Skeleton.Hinge look;
        Skeleton.Turret caller;
        SoftBeam call;
        Transform callOn;
        SwarmDrone calling;
        Material shell, plate, steel, dark, cold, lit, run;
        float wheel, wheelSpeed, called;
        int told;
        bool counting, bright, dead, holding;

        public override float Z => 22f;
        protected override float Uptime => 0.36f;
        protected override float Grade => 0.45f;
        protected override bool HullTurns => false;
        internal bool Fighting => State == St.Fight;

        // ---------------------------------------------------------------- the body: her bow is toward you, at -z

        protected override void Build()
        {
            Body.Radius = 3f;
            Body.Solid = true;
            shell = Skins.Of(Surface.Plate, new Color(0.56f, 0.57f, 0.6f), 2f, 0.06f);
            plate = Skins.Of(Surface.Plate, new Color(0.42f, 0.43f, 0.47f), 1.5f, 0.05f);
            steel = Skins.Of(Surface.Plate, new Color(0.16f, 0.17f, 0.2f), 0.9f, 0.04f);
            dark = Look.Lit(new Color(0.02f, 0.022f, 0.028f));
            cold = Look.Lit(new Color(0.07f, 0.055f, 0.03f), 0.02f);
            lit = Look.Glow(Gold, 2f);
            run = Look.Glow(new Color(0.6f, 0.85f, 1f), 1.7f);

            ship = Joint(Hull, "Ship", P(0f, Under, 4f));
            Transform hung = Joint(ship, "Hung", Vector3.zero);
            poise = Bones.Hang(hung, 0.5f, 0.75f);
            poise.Breath = 0.08f; poise.Roll = 0.4f;
            tilt = Joint(hung, "Tilt", Vector3.zero, P(-7f, 0f, 0f));      // bow down, so that her deck is seen
            BuildHull();
            BuildBridge(hung);
            for (int i = 0; i < Decks; i++) BuildDeck(i);
            for (int i = 0; i < 2; i++) BuildGun(i);
            callOn = Joint(Hull, "Call", Vector3.zero);
            call = new SoftBeam(callOn, Command, 2);
            callOn.gameObject.SetActive(false);
            Transform sky = Joint(Hull, "Lamps", Vector3.zero);
            Rim.Light(sky, new Color(1f, 0.62f, 0.36f), P(-9f, 7f, 12f), 1.5f);       // the Citadel's fire behind her
            Rim.Light(sky, new Color(0.75f, 0.86f, 1f), P(6f, 9f, -11f), 1.3f);
        }

        void BuildHull()
        {
            Transform h = Joint(tilt, "Carrier", Vector3.zero);
            if (Kitbash.Real && Fleet.Make(h, "VoidWhale", 12, Livery.Grey, Long, 1.3f) is Transform t)
            {
                stock = t;
                t.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                Bit(h, "Body", Foundry.Hull("swarm hull", Rib(-6f, 7f, 1.4f, 0.4f), Rib(-3f, 7.8f, 2.2f, 0.7f), Rib(5f, 7.4f, 2.6f, 0.8f), Rib(9f, 4.6f, 2f, 0.6f)), shell);
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(h, "Fork", Foundry.Hull("swarm fork", Rib(-10f, 0.7f, 0.8f, 0.2f), Rib(-9f, 1.4f, 1.2f, 0.35f), Rib(-5.5f, 1.7f, 1.4f, 0.4f)), plate, P(s * 2.9f, 0f, 0f));
                    Bit(h, "Outrigger", Foundry.Hull("swarm outrigger", Rib(0.6f, 2.6f, 0.4f, 0.1f), Rib(3.6f, 2.4f, 0.5f, 0.12f)), plate, P(s * 5f, 0f, 0f));
                    Bit(h, "Nacelle", Turned("swarm nacelle", 12, 0.4f, 0f, 0.4f, 0.4f, 1f, 0.75f, 3.6f, 0.8f, 4.6f, 0.5f, 4.6f, 0f), steel, P(s * 6.2f, 0f, 0f));
                }
            }
            for (int s = -1; s <= 1; s += 2) Exhaust.Make(tilt, 0.55f, 5f, new Color(1f, 0.62f, 0.3f), P(s * 1.3f, 0f, 9.8f), Quaternion.Euler(0f, 180f, 0f));
        }

        /// <summary>The bridge: a braced trunk out of the flight deck, and on it a head that turns to follow you. Seven tall mirrored louvres stand in an arc across
        /// its front; behind them are two tiers of command windows.</summary>
        void BuildBridge(Transform hung)
        {
            const float stand = -1.6f;
            Transform k = Joint(hung, "Trunk", P(0f, 0f, stand)), up = Joint(k, "Upright", Vector3.zero, P(-90f, 0f, 0f));
            Bit(up, "Skirt", Foundry.Hull("swarm skirt", Rib(-0.8f, 3.5f, 4.4f, 0.8f), Rib(0.5f, 3.3f, 4.2f, 0.8f), Rib(1f, 2.5f, 3.2f, 0.6f)), plate);
            Bit(up, "Trunk", Foundry.Hull("swarm trunk", Rib(0.8f, 1.8f, 2.4f, 0.4f), Rib(2.2f, 1.4f, 1.9f, 0.35f), Rib(2.5f, 1.9f, 2.2f, 0.45f), Rib(2.72f, 1.9f, 2.2f, 0.45f)), shell);
            Bit(up, "Turntable", Turned("swarm turntable", 18, 2.66f, 0f, 2.66f, 1.2f, 2.76f, 1.3f, 2.92f, 1.3f, 2.96f, 1.1f, 2.96f, 0f), steel);
            for (int s = -1; s <= 1; s += 2)
                for (int f = -1; f <= 1; f += 2)
                {
                    Vector3 a = P(s * 1.35f, 0.9f, f * 1.7f), b = P(s * 0.8f, 2.55f, f * 0.95f);
                    Bit(k, "Strut", Foundry.Rod($"swarm strut{s}{f}", 7, 0.15f, 0.12f, a, b), steel);
                    Bit(k, "Shoe", Turned("swarm shoe", 8, -0.2f, 0f, -0.2f, 0.28f, 0.1f, 0.24f, 0.1f, 0f), plate, a, P(-90f, 0f, 0f));
                }
            for (int s = -1; s <= 1; s += 2) Works("VoidWhale_Parts_Pipe", 0.34f).Fill(0.2f, 0.2f, 1.9f).Put(k, P(s * 0.86f, 1.7f, 0.5f), P(-90f, 0f, 0f));
            Kitbash.Join(k);

            head = Joint(hung, "Head", P(0f, -Under, stand));
            look = Bones.Bend(head, Vector3.up, -26f, 26f, 0.8f, 0.95f);
            Transform h = Joint(head, "Works", Vector3.zero), v = Joint(h, "Upright", P(0f, 0f, 0.95f), P(-90f, 0f, 0f));
            Bit(v, "Block", Foundry.Hull("swarm block", Rib(-2.05f, 2.2f, 1.4f, 0.4f), Rib(-1.5f, 3f, 1.9f, 0.5f), Rib(1.5f, 3f, 1.9f, 0.5f), Rib(2.2f, 1.7f, 1.2f, 0.35f)), shell);
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(h, "Lip", Foundry.Hull("swarm lip" + e, Rib(-1.72f, 1.9f, 0.2f, 0.06f, e * 0.04f), Rib(-1.25f, 3f, 0.42f, 0.12f), Rib(0f, 3.5f, 0.5f, 0.14f), Rib(1.2f, 3.1f, 0.42f, 0.12f)), plate, P(0f, e * 1.84f, 0f));
                for (int s = -1; s <= 1; s += 2) Bit(h, "Post", Foundry.Rod($"swarm post{e}{s}", 6, 0.11f, 0.11f, P(s * 1.62f, 0f, 0.1f), P(s * 1.62f, e * 1.75f, 0.1f)), steel);
                Of("SpaceExcalibur_Armor_01", plate).Fill(0.3f, 2.6f, 1.5f).Mirror(e < 0).Put(h, P(e * 1.62f, 0f, 0.95f), P(0f, 180f, 0f));
            }
            Bit(h, "Recess", MeshKit.Box(P(2.5f, 3.2f, 0.1f)), dark, P(0f, 0f, 0.1f));
            for (int s = -1; s <= 1; s += 2) Works("Bridge_Antenna", 0.5f).Fill(0.26f, 1.5f, 0.26f).Pivot(0f, -1f, 0f).Put(h, P(s * 1.1f, 2.1f, 1.1f));
            Of("VoidWhale_Parts_Fin", plate).Fill(0.22f, 1.2f, 1.6f).Pivot(0f, -1f, 0f).Put(h, P(0f, 2.2f, 1.2f), P(0f, 180f, 0f));
            // Her count, for anyone to read: a bar for every drone she has out.
            Bit(h, "Tally Case", Foundry.Hull("swarm tally case", Rib(-0.12f, 2.9f, 0.46f, 0.08f), Rib(0.3f, 2.6f, 0.4f, 0.08f)), steel, P(0f, -2.3f, -1.1f), P(12f, 0f, 0f));
            Kitbash.Join(h);
            for (int i = 0; i < Most; i++) tally[i] = Bit(head, "Tally", MeshKit.Box(P(0.2f, 0.28f, 0.05f)), cold, P((i - (Most - 1) * 0.5f) * 0.335f, -2.32f, -1.235f), P(12f, 0f, 0f)).GetComponent<MeshRenderer>();

            // The windows.
            seat = Joint(head, "Command Seat", Vector3.zero);
            Transform c = NewNode("Command deck");
            Mesh pane = Foundry.Hull("swarm pane", Rib(-0.05f, 0.36f, 1.22f, 0.08f), Rib(0.05f, 0.42f, 1.34f, 0.1f));
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 24f * Mathf.Deg2Rad;
                Vector3 at = P(Mathf.Sin(a) * 1.08f, 0f, 0.2f - Mathf.Cos(a) * 0.95f), turn = P(0f, -a * Mathf.Rad2Deg, 0f);
                for (int e = -1; e <= 1; e += 2) Lamp(c, pane, at + P(0f, e * 0.74f, 0f)).localRotation = Quaternion.Euler(turn);
                if (i < 4) { float m = a + 12f * Mathf.Deg2Rad; Bit(c, "Mullion", Foundry.Rod("swarm mullion" + i, 6, 0.06f, 0.06f, P(Mathf.Sin(m) * 1.12f, -1.5f, 0.2f - Mathf.Cos(m) * 0.98f), P(Mathf.Sin(m) * 1.12f, 1.5f, 0.2f - Mathf.Cos(m) * 0.98f)), steel); }
            }
            Bit(c, "Sill", Foundry.Hull("swarm sill", Rib(-0.86f, 1.6f, 0.12f, 0.03f), Rib(0f, 2.4f, 0.16f, 0.04f)), steel);
            Core = new Part { Name = "Command deck", T = c, Hp = 100, Max = 100, Color = Command, Size = 2.6f };
            Ride(Core, seat);

            // The louvres: shut they lap into one mirrored wall; edge on, you see between them.
            Material mirror = Mirrorback.Mirror(0.12f, 1f);
            for (int i = 0; i < Slats; i++)
            {
                float a = (i - (Slats - 1) * 0.5f) * 17.5f;
                Transform on = Joint(head, "Louvre Seat", P(Mathf.Sin(a * Mathf.Deg2Rad) * 1.72f, 0f, 0.25f - Mathf.Cos(a * Mathf.Deg2Rad) * 1.72f), P(0f, -a, 0f)), s = Joint(on, "Louvre", Vector3.zero);
                Bit(s, "Glass", Foundry.Hull("swarm louvre", Rib(-0.045f, 0.46f, 3.06f, 0.06f), Rib(0.035f, 0.56f, 3.16f, 0.08f)), mirror);
                Transform w = Joint(s, "Spindle", Vector3.zero);
                Bit(w, "Shaft", Foundry.Rod("swarm spindle", 6, 0.05f, 0.05f, P(0f, -1.7f, 0.07f), P(0f, 1.7f, 0.07f)), steel);
                for (int e = -1; e <= 1; e++) Bit(w, "Rib", MeshKit.Box(P(0.44f, 0.07f, 0.05f)), steel, P(0f, e * 1.2f, 0.06f));
                Kitbash.Join(w);
                slats[i] = Bones.Bend(s, Vector3.up, -2f, 88f, 2f, 0.72f);
            }

            // On the roof, the aerial she calls them with.
            Transform foot = Joint(head, "Caller Foot", P(0f, 2.15f, -0.45f), P(0f, 180f, 0f)), mount = Joint(foot, "Mount", P(0f, 0.3f, 0f));
            Bit(foot, "Pedestal", Turned("swarm pedestal", 12, 0f, 0f, 0f, 0.42f, 0.16f, 0.36f, 0.3f, 0.26f, 0.3f, 0f), steel, Vector3.zero, P(-90f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2) Bit(mount, "Fork", Foundry.Rod("swarm caller fork" + s, 6, 0.08f, 0.07f, P(s * 0.1f, 0f, 0f), P(s * 0.42f, 0.16f, 0f), P(s * 0.42f, 0.6f, 0f)), plate);
            Transform d = Joint(mount, "Aerial", P(0f, 0.6f, 0f)), dw = Joint(d, "Works", Vector3.zero);
            Bit(dw, "Reflector", Turned("swarm reflector", 16, -0.02f, 0f, 0f, 0.2f, 0.14f, 0.52f, 0.28f, 0.7f, 0.24f, 0.72f, 0.06f, 0.52f, -0.1f, 0.2f, -0.14f, 0f), shell);
            Knuckle(dw, 0.44f, 0.09f, steel);
            for (int i = 0; i < 3; i++) Bit(dw, "Stay", Foundry.Rod("swarm stay" + i, 5, 0.025f, 0.02f, Forge.Polar(i * Tunnel.TwoPi / 3f + 0.5f, 0.6f, 0.2f), P(0f, 0f, 0.7f)), steel);
            Bit(dw, "Feed", Turned("swarm feed", 8, 0.56f, 0f, 0.56f, 0.07f, 0.72f, 0.09f, 0.8f, 0.05f, 0.8f, 0f), plate);
            Kitbash.Join(dw);
            dish = Joint(d, "Focus", P(0f, 0f, 0.82f));
            caller = Bones.Gun(mount, d, 85f, 75f, 75f, 420f);
        }

        /// <summary>A launch deck: folded up it is the armour over a hangar's mouth; down it is a runway that stands out over the flank, with a sled on its rail.</summary>
        void BuildDeck(int i)
        {
            int s = i % 2 == 0 ? 1 : -1;
            float z = DeckAt[i / 2];
            Transform on = Joint(tilt, "Deck Seat", P(s * Wide, -0.15f, z)), hold = Joint(on, "Hold", Vector3.zero);
            Bit(hold, "Mouth", MeshKit.Box(P(0.3f, 1.2f, 2.8f)), dark, P(s * -0.05f, 0.85f, 0f));
            Bit(hold, "Lintel", Foundry.Hull("swarm lintel", Rib(-1.7f, 0.7f, 0.2f, 0.05f), Rib(1.7f, 0.7f, 0.2f, 0.05f)), plate, P(s * -0.1f, 1.55f, 0f));
            for (int e = -1; e <= 1; e += 2) Bit(hold, "Jamb", MeshKit.Box(P(0.6f, 1.6f, 0.22f)), plate, P(s * -0.1f, 0.75f, e * 1.55f));
            Bit(hold, "Sill", Foundry.Hull("swarm deck sill", Rib(-1.8f, 0.9f, 0.36f, 0.1f), Rib(1.8f, 0.9f, 0.36f, 0.1f)), steel, P(s * -0.25f, -0.2f, 0f));
            Kitbash.Join(hold);

            Transform d = Joint(on, "Deck", Vector3.zero), w = Joint(d, "Works", Vector3.zero);
            Bit(w, "Runway", Foundry.Hull("swarm runway", Rib(-1.6f, 2.5f, 0.16f, 0.05f), Rib(-1.35f, 2.8f, 0.22f, 0.07f), Rib(1.35f, 2.8f, 0.22f, 0.07f), Rib(1.6f, 2.5f, 0.16f, 0.05f)), shell, P(s * 1.5f, 0f, 0f));
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(w, "Coaming", MeshKit.Box(P(2.7f, 0.2f, 0.12f)), plate, P(s * 1.5f, 0.16f, e * 1.42f));
                Bit(w, "Girder", Foundry.Rod($"swarm girder{e}{s}", 6, 0.12f, 0.06f, P(s * 0.1f, -0.22f, e * 0.9f), P(s * 1.6f, -0.3f, e * 0.9f), P(s * 2.8f, -0.12f, e * 0.9f)), steel);
            }
            Bit(w, "Rail", MeshKit.Box(P(2.6f, 0.07f, 0.16f)), steel, P(s * 1.5f, 0.14f, 0f));
            Bit(w, "Hinge", Turned("swarm deck hinge", 10, -1.6f, 0f, -1.6f, 0.2f, 1.6f, 0.2f, 1.6f, 0f), steel);
            Of("SpaceSphinx_ShieldPlate", plate).Fill(1.5f, 0.12f, 2f).Put(w, P(s * 1.7f, -0.17f, 0f), P(180f, 0f, 0f));
            Kitbash.Join(w);
            rails[i] = Bit(d, "Rail Lights", RailLights(), cold, P(s * 1.5f, 0.13f, 0f)).GetComponent<MeshRenderer>();
            sleds[i] = Joint(d, "Sled", P(s * 0.4f, 0.24f, 0f));
            Bit(sleds[i], "Sled", MeshKit.Box(P(0.5f, 0.12f, 0.7f)), plate);
            decks[i] = Bones.Bend(d, P(0f, 0f, s), -8f, 106f, 1.5f, 0.72f);
            decks[i].Snap(Folded);
            Piston(Bones, tilt, P(s * (Wide - 0.1f), -1.1f, z + 1.25f), d, P(s * 1.3f, -0.2f, 1.25f), 1.7f, 0.11f, plate, steel);
        }

        const float Folded = 98f;

        static Mesh RailLights() => MeshKit.Keep("swarm rail lights", () =>
        {
            var m = new Sculpt();
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 6; k++) m.Box(P(-1.1f + 0.44f * k, 0f, e * 0.62f), P(0.24f, 0.05f, 0.07f));
            return m.Done("swarm rail lights");
        });

        /// <summary>A gun on each arm of her bow.</summary>
        void BuildGun(int i)
        {
            int s = i == 0 ? 1 : -1;
            Transform foot = Joint(tilt, "Gun Foot", P(s * 2.9f, 0.55f, -7.6f), P(0f, 180f, 0f)), m = Joint(foot, "Gun Mount", Vector3.zero), b = Joint(m, "Barrel", P(0f, 0.34f, 0f)), w = Joint(b, "Works", Vector3.zero);
            Bit(foot, "Ring", Turned("swarm gun ring", 12, -0.3f, 0.62f, 0f, 0.6f, 0.12f, 0.46f, 0.12f, 0f), steel, Vector3.zero, P(-90f, 0f, 0f));
            for (int e = -1; e <= 1; e += 2) Bit(m, "Cheek", Foundry.Hull("swarm gun cheek", Rib(-0.45f, 0.14f, 0.5f, 0.05f), Rib(0.35f, 0.14f, 0.7f, 0.05f)), plate, P(e * 0.42f, 0.32f, 0f));
            Bit(w, "Breech", Foundry.Hull("swarm breech", Rib(-0.6f, 0.44f, 0.4f, 0.1f), Rib(0f, 0.64f, 0.56f, 0.14f), Rib(0.5f, 0.4f, 0.36f, 0.08f)), shell);
            for (int e = -1; e <= 1; e += 2) Bit(w, "Tube", Turned("swarm tube", 9, 0.4f, 0.1f, 1.5f, 0.08f, 1.5f, 0.13f, 1.8f, 0.12f, 1.8f, 0.07f, 1.5f, 0f), steel, P(e * 0.15f, 0f, 0f));
            Knuckle(w, 0.4f, 0.16f, steel);
            Kitbash.Join(w);
            mouths[i] = Joint(b, "Muzzle", P(0f, 0f, 1.85f));
            guns[i] = Bones.Gun(m, b, 70f, 60f, 60f, 150f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            dead = State != St.Fight && State != St.Intro;
            if (!bright && FightTime > 0.05f) { bright = true; if (stock != null) Brighten(stock, new Color(4f, 4.05f, 4.2f), 1.5f); }      // the entrance clears it
            if (dead) return;
            Vector3 me = G.Player.Position;
            look.Aim = State == St.Fight ? Mathf.Clamp(-me.x * 2.6f, -22f, 22f) : 0f;
            poise.Lean = P(0f, 0f, -me.x * 0.22f);
            for (int i = 0; i < Slats; i++) slats[i].Aim = counting ? 84f : 0f;
            foreach (Skeleton.Turret g in guns) if (State == St.Fight) g.Track(me); else g.Rest();
            drones.RemoveAll(d => d == null || d.Dead);
            Wheel(dt);
            for (int i = 0; i < Decks; i++)
            {
                lowered[i] -= dt;
                decks[i].Aim = lowered[i] > 0f ? 0f : Folded;
                Vector3 at = sleds[i].localPosition;
                float side = i % 2 == 0 ? 1f : -1f, out01 = Mathf.MoveTowards(Mathf.InverseLerp(0.4f, 2.5f, at.x * side), 0f, dt * 1.6f);
                sleds[i].localPosition = P(side * Mathf.Lerp(0.4f, 2.5f, out01), at.y, at.z);
                Dress(rails[i], lowered[i] > 0f && decks[i].Angle < 30f && Mathf.Repeat(lowered[i] * 6f, 1f) < 0.6f ? run : cold);
            }
            // The bars follow the count as she makes it, and what is out there in between.
            int bars = counting ? told : drones.Count;
            for (int i = 0; i < Most; i++) Dress(tally[i], i < bars ? lit : cold);
            Call(dt);
        }

        static void Dress(MeshRenderer r, Material m) { if (r.sharedMaterial != m) r.sharedMaterial = m; }

        /// <summary>The drones ride a wheel in front of her, evenly spaced however many are left, and it turns slowly.</summary>
        void Wheel(float dt)
        {
            wheelSpeed = Mathf.MoveTowards(wheelSpeed, holding ? 0f : Halved ? 0.5f : 0.38f, dt * 0.9f);
            wheel += wheelSpeed * dt;
            int n = drones.Count;
            if (n == 0) return;
            drones.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            for (int i = 0; i < n; i++) drones[i].Want = Tunnel.Wrap(wheel + i * Tunnel.TwoPi / n);
        }

        /// <summary>After the number has changed: the wheel is turned so that nobody has far to go.</summary>
        void FormUp()
        {
            int n = drones.Count;
            if (n == 0) return;
            float from = drones[0].Angle, off = 0f;
            foreach (SwarmDrone d in drones) d.Slot = Mathf.Repeat(Tunnel.Delta(from, d.Angle) + 0.001f, Tunnel.TwoPi);
            drones.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            for (int i = 0; i < n; i++) off += Tunnel.Delta(from + i * Tunnel.TwoPi / n, drones[i].Angle);
            wheel = from + off / n;
        }

        /// <summary>Her call: a thread of light from the aerial to the drone she is counting.</summary>
        void Call(float dt)
        {
            called = Mathf.MoveTowards(called, calling != null && !calling.Dead ? 1f : 0f, dt * 12f);
            if (calling != null && !calling.Dead) caller.Track(calling.transform.position);
            else if (counting) caller.Track(Forge.Polar(FightTime * 2.2f, 7f, 12f));       // looking for one to answer
            else caller.Rest();
            bool show = called > 0f && calling != null && !calling.Dead;
            if (callOn.gameObject.activeSelf != show) callOn.gameObject.SetActive(show);
            if (show) call.Show(dish.position, calling.transform.position, calling.transform.position, 0.05f, 0.15f * called, 0.35f * called, 1f);
        }

        protected override void OnHurt(float share) => look.Kick(Random.Range(-1f, 1f) * share * 160f);

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.Ping, 0.4f, 0.55f); }

        protected override void OnHalved()
        {
            Juice.I.Shake(0.5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f);
            // One of her after decks goes: she launches from the other five.
            Vfx.I.Fireball(decks[Gone].T.position, 1.6f, Gold);
            Effects.I.Debris(decks[Gone].T.position, new Color(0.7f, 0.7f, 0.75f), 8, 0.9f);
            decks[Gone].Limp = true;
            decks[Gone].Droop = -8f;
            poise.Kick(P(0f, -1f, 1.5f), P(0f, 0f, 22f));
        }
        const int Gone = 5;

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator Round()
        {
            if (drones.Count == 0) yield return Launch(Halved ? 2 : 1);
            yield return Hunt(Halved ? 3.4f : 4f);
            yield return Count();
            yield return Dives();
        }

        /// <summary>They shoot, one at a time, the more of them the oftener; her own guns help while there are few. Over early if none is left.</summary>
        IEnumerator Hunt(float seconds)
        {
            float next = 0.35f, own = 0.9f;
            int gun = 0;
            for (float t = 0f; t < seconds && drones.Count > 0; t += Time.deltaTime)
            {
                next -= Time.deltaTime; own -= Time.deltaTime;
                if (next <= 0f && PlayerReady)
                {
                    int n = drones.Count, first = Random.Range(0, n);
                    for (int i = 0; i < n; i++) if (drones[(first + i) % n].Ready) { drones[(first + i) % n].Fire(G.Player.Angle, 0.6f); break; }
                    next = n > 4 ? 0.5f : n > 2 ? 0.65f : n > 1 ? 0.85f : 1.15f;
                }
                if (own <= 0f && drones.Count <= 2 && PlayerReady) { own = Halved ? 1.1f : 1.4f; Shoot(gun++ % 2); }
                yield return null;
            }
        }

        void Shoot(int gun)
        {
            Vector3 from = mouths[gun].position;
            G.Shots.FireEnemy(from, G.Player.Angle, 16f, 1f);
            guns[gun].Fire(0.4f);
            Vfx.I.Wake(from, new Color(1f, 0.45f, 0.2f), 1.2f);
            AudioHub.I.Play(Sfx.Hit, 0.35f, 1.3f);
        }

        /// <summary>The louvres turn edge on and she counts them, one after another round the wheel; each still there then brings another. With nobody to answer
        /// she goes on calling, and the bridge stays open longer.</summary>
        IEnumerator Count()
        {
            counting = true;
            told = 0;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 1.4f);
            yield return Wait(0.3f);
            CoreOpen = true;
            var roll = new List<SwarmDrone>(drones);
            float least = 2.5f, each = Mathf.Clamp(1.7f / Mathf.Max(1, roll.Count), 0.2f, 0.5f), spent = 0f;
            foreach (SwarmDrone d in roll)
            {
                if (d == null || d.Dead) continue;
                calling = d;
                told++;
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.9f + 0.09f * told);
                d.Answer();
                if (Halved && PlayerReady) d.Fire(d.Angle, 0.45f);      // straight down its own lane, in the order she calls them
                for (float t = 0f; t < each; t += Time.deltaTime) { spent += Time.deltaTime; yield return null; }
            }
            calling = null;
            drones.RemoveAll(d => d == null || d.Dead);
            if (drones.Count == 0)
            {
                least = Mathf.Max(least, spent) + 0.9f;
                told = 0;
                for (int k = 0; k < 2; k++) { AudioHub.I.Play(Sfx.Ping, 0.45f, 0.7f); float w = (least - spent) * 0.5f; yield return Wait(w); }
            }
            else if (spent < least) yield return Wait(least - spent);
            counting = false;
            yield return Wait(0.2f);
            CoreOpen = false;
            // Every one you left alive becomes two.
            drones.RemoveAll(d => d == null || d.Dead);
            if (drones.Count > 0) yield return Launch(Mathf.Min(drones.Count, Most - drones.Count));
        }

        /// <summary>So many new ones come off the decks, each to fly beside one already out.</summary>
        IEnumerator Launch(int count)
        {
            if (count <= 0) yield break;
            var beside = new List<float>();
            foreach (SwarmDrone d in drones) beside.Add(d.Angle);
            float first = Random.value * Tunnel.TwoPi;
            var from = new int[count];
            var to = new float[count];
            var uses = new int[Decks];
            for (int i = 0; i < count; i++)
            {
                to[i] = i < beside.Count ? Tunnel.Wrap(beside[i] + 0.4f) : Tunnel.Wrap(first + i * Tunnel.TwoPi / count);
                int best = -1;
                for (int k = 0; k < Decks; k++)
                {
                    if (k == Gone && Halved) continue;
                    if (best < 0 || Worth(k, to[i], uses) > Worth(best, to[i], uses)) best = k;
                }
                from[i] = best;
                uses[best]++;
            }
            for (int k = 0; k < Decks; k++) if (uses[k] > 0) lowered[k] = 1f + 0.4f * uses[k];
            AudioHub.I.Play(Sfx.Warning, 0.4f, 1.5f);
            yield return Wait(0.6f);
            var gone = new int[Decks];
            float last = 0f;
            for (int i = 0; i < count; i++)
            {
                float at = gone[from[i]]++ * 0.38f + 0.07f * from[i];
                last = Mathf.Max(last, at);
                StartCoroutine(Off(from[i], to[i], at));
            }
            yield return Wait(last + 0.05f);
            yield return Wait(SwarmDrone.Climb);
        }

        /// <summary>How well this deck serves a place on the wheel: its own side, and not one that has been used already.</summary>
        static float Worth(int deck, float angle, int[] uses) => Mathf.Cos(angle) * (deck % 2 == 0 ? 1f : -1f) - uses[deck] * 0.9f - deck / 2 * 0.1f;

        IEnumerator Off(int deck, float angle, float after)
        {
            yield return Wait(after);
            if (State != St.Fight) yield break;
            float side = deck % 2 == 0 ? 1f : -1f;
            Transform t = decks[deck].T;
            var d = SwarmDrone.Launch(G.HazardRoot, this, t.TransformPoint(P(side * 0.5f, 0.55f, 0f)), t.TransformDirection(P(side, 0f, 0f)), angle);
            G.AddHazard(d);
            drones.Add(d);
            FormUp();
            sleds[deck].localPosition = P(side * 2.5f, sleds[deck].localPosition.y, 0f);
            decks[deck].Kick(-60f);
            Vfx.I.Wake(t.TransformPoint(P(side * 0.7f, 0.5f, 0f)), Gold, 1.3f);
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.7f);
        }

        /// <summary>With two or more out they dive, each down the lane it marks: four at most together, the rest after them; half gone, sometimes one after
        /// another round the ring instead.</summary>
        IEnumerator Dives()
        {
            if (drones.Count < 2) { yield return Wait(0.4f); yield break; }
            yield return Wait(0.45f);       // let them settle into place
            holding = true;
            yield return Wait(0.45f);
            var all = new List<SwarmDrone>(drones);
            bool full = all.Count >= Most, chain = Halved && all.Count > 3 && Random.value < 0.5f;
            int waves = chain ? 1 : all.Count > 4 ? 2 : 1;
            float warn = Halved ? 0.95f : 1.1f, longest = 0f;
            Warn();
            for (int w = 0; w < waves; w++)
            {
                int n = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    if (i % waves != w || all[i] == null || all[i].Dead) continue;
                    float wait = warn + (chain ? 0.24f * n : 0f);
                    longest = Mathf.Max(longest, wait);
                    // With the wheel full, every other one goes home to be made ready again instead of coming round.
                    all[i].Dive(wait, !full || i % 2 == 0);
                    n++;
                }
                if (w < waves - 1) yield return Wait(1.05f);
            }
            yield return Wait(longest + SwarmDrone.Fall + 0.25f);
            holding = false;
            yield return Wait(0.5f);
        }

        /// <summary>One that has gone by comes in again from far ahead; a thing that has passed the ring once is judged afresh.</summary>
        internal void CameBy(SwarmDrone was)
        {
            drones.Remove(was);
            if (was.Again && State == St.Fight)
            {
                SwarmDrone d = SwarmDrone.Return(G.HazardRoot, this, was.Angle, was.Hp);
                d.Slot = was.Slot;
                G.AddHazard(d);
                drones.Add(d);
            }
            FormUp();
        }

        internal void Lost(SwarmDrone d)
        {
            drones.Remove(d);
            if (calling == d) calling = null;
        }

        // ---------------------------------------------------------------- how it ends

        sealed class Comer { public Transform T, On; public Vector3 A, B, Mark; public float Start, Takes; public bool In; }

        /// <summary>The bridge blows out and the call stops. For a moment nothing moves. Then all sixty-four of them come home at full speed, from ahead
        /// and from behind you, and there is nobody to wave them off.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            counting = holding = false;
            calling = null;
            callOn.gameObject.SetActive(false);
            const int flock = 64;
            var all = new List<Comer>();
            Transform sky = Joint(transform, "Flock", Vector3.zero);
            foreach (SwarmDrone d in drones)
            {
                if (d == null || d.Dead) continue;
                Transform t = SwarmDrone.Model(sky);
                t.SetPositionAndRotation(d.transform.position, d.transform.rotation);
                all.Add(new Comer { T = t });
                d.Remove();
            }
            drones.Clear();

            Vector3 at = head.position;
            Vfx.I.Fireball(at + P(0f, 0f, -1.4f), 2.6f, Command);
            Juice.I.Flash(Color.Lerp(Command, Color.white, 0.6f), 0.4f);
            Juice.I.Shake(0.8f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.8f);
            for (int i = 0; i < Slats; i++) Bones.Shed(slats[i].T, P((i - 3) * 2.6f + Random.Range(-1f, 1f), Random.Range(-1f, 5f), Random.Range(-7f, -3f)), 3f);
            Core.T.gameObject.SetActive(false);
            foreach (MeshRenderer r in tally) Dress(r, cold);
            foreach (MeshRenderer r in rails) Dress(r, cold);
            look.Limp = true; look.Droop = 19f;
            caller.Limp = true;
            foreach (Skeleton.Turret g in guns) g.Limp = true;
            foreach (Skeleton.Hinge d in decks) { d.Limp = true; d.Droop = Random.Range(-8f, 12f); }        // the decks fall open
            poise.Kick(P(0f, -1.4f, 2f), P(8f, 0f, -14f));
            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                if (Random.value < 2.5f * Time.deltaTime) Vfx.I.Fireball(at + Random.insideUnitSphere * 1.2f, 0.7f, Gold);
                yield return null;
            }

            // Every drone she ever sent, on its way in.
            while (all.Count < flock)
            {
                int i = all.Count;
                float a = Random.value * Tunnel.TwoPi;
                bool behind = i % 3 == 0;
                var c = new Comer { T = SwarmDrone.Model(sky) };
                c.T.position = behind ? Forge.Polar(a, Random.Range(13.5f, 18f), -30f) : Forge.Polar(a, Random.Range(20f, 34f), 165f);
                c.T.gameObject.SetActive(false);
                all.Add(c);
            }
            for (int i = 0; i < all.Count; i++)
            {
                Comer c = all[i];
                c.A = c.T.position;
                c.On = tilt;
                c.Mark = P(Random.Range(-3.4f, 3.4f), Random.Range(-0.4f, 0.9f), Random.Range(-8.5f, 9f));
                // Out and round first, never through the ring.
                Vector3 side = ((Vector2)c.A).normalized;
                c.B = side * (c.A.z < 0f ? 17f : 24f) + Vector3.forward * (c.A.z < 0f ? 8f : c.A.z > 100f ? 70f : 34f);
                c.Takes = c.A.z > 100f ? 1.35f : c.A.z < 0f ? 1.05f : 1.5f;
                c.Start = i < 8 ? 0.05f * i : 0.15f + 2.9f * Mathf.Sqrt((i - 8f) / (flock - 8f)) + Random.value * 0.12f;
            }
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.7f);
            int home = 0;
            float list = 0f;
            for (float t = 0f; home < all.Count && t < 6f; t += Time.deltaTime)
            {
                foreach (Comer c in all)
                {
                    if (c.In || t < c.Start) continue;
                    if (!c.T.gameObject.activeSelf) c.T.gameObject.SetActive(true);
                    float u = Mathf.Clamp01((t - c.Start) / c.Takes), k = u * (0.45f + 0.55f * u);       // still gathering speed as they hit
                    Vector3 end = c.On.TransformPoint(c.Mark), p = Vector3.Lerp(Vector3.Lerp(c.A, c.B, k), Vector3.Lerp(c.B, end, k), k), way = p - c.T.position;
                    if (way.sqrMagnitude > 1e-5f) c.T.rotation = Quaternion.Slerp(c.T.rotation, Quaternion.LookRotation(way, Vector3.up), 1f - Mathf.Exp(-14f * Time.deltaTime));
                    c.T.position = p;
                    if (u < 1f) continue;
                    c.In = true;
                    c.T.gameObject.SetActive(false);
                    home++;
                    Impact(end, home);
                }
                list = Mathf.MoveTowards(list, home / (float)flock, Time.deltaTime * 0.5f);
                poise.Lean = P(11f * list, 0f, 24f * list);
                poise.Shift = P(0f, -3.4f * list * list, 5f * list);
                yield return null;
            }
            Vfx.I.Fireball(ship.position + P(0f, 0f, -2f), 4.6f, Gold);
            Juice.I.Flash(Color.Lerp(Gold, Color.white, 0.5f), 0.6f);
            Juice.I.Shake(1.1f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            yield return Wait(0.3f);
        }

        void Impact(Vector3 at, int home)
        {
            Effects.I.Sparks(at, Gold, 3);
            if (home % 2 == 0) Vfx.I.Fireball(at, Random.Range(0.8f, 1.5f), Gold);
            if (home % 3 == 0) { AudioHub.I.Play(Sfx.Boom, 0.5f, Random.Range(0.7f, 1.2f)); Juice.I.Shake(0.22f); }
            poise.Kick(P(Random.Range(-0.4f, 0.4f), -0.25f, 0.5f), P(0f, 0f, Random.Range(-5f, 5f)));
            if (home % 9 != 0 || home / 9 > Decks) return;
            // They take the decks off her one after another.
            Skeleton.Hinge d = decks[home / 9 - 1];
            float side = (home / 9 - 1) % 2 == 0 ? 1f : -1f;
            Vfx.I.Fireball(d.T.position, 1.7f, Gold);
            Bones.Shed(d.T, P(side * 7f, 3f, -3f), 3f);
        }
    }

    /// <summary>
    /// One of the Swarmlord's drones (RSG-T137): a gold single-seat hull with nobody in it, and wings that swing. It leaves a deck on the sled, climbs out to
    /// its place on the wheel, shoots when told, and dives down the lane it has marked, right through the ring. It is solid, and can be shot down.
    /// </summary>
    public sealed class SwarmDrone : Hazard
    {
        enum Do { Climb, Keep, Mark, Dive }
        public const float Climb = 1.15f, Fall = 0.65f;         // to its place; from the start of a dive to the ring
        const float Back = 1.75f, Hold = 12f, Drawn = 14.5f, Reach = 0.95f, Lane = 0.34f;

        internal float Angle, Want, Slot;
        internal int Hp = 9;
        internal bool Again { get; private set; }
        internal bool Ready => doing == Do.Keep && charge <= 0f;

        Swarmlord boss;
        Do doing;
        float t, takes, warn, charge, chargeFor, aim, z = Hold, turn, bank, answered, flash;
        Vector3 from, bend;
        readonly Transform[] wings = new Transform[2];
        Skeleton.Spring sweep;
        MeshRenderer glow, core, mark;
        SoftBeam line;
        Transform lineOn, model;

        public override bool Thrown => true;

        internal static SwarmDrone Launch(Transform parent, Swarmlord boss, Vector3 deck, Vector3 way, float angle)
        {
            SwarmDrone d = New(parent, boss, angle);
            d.from = deck; d.bend = deck + way * 5f + new Vector3(0f, 0.8f, -3f); d.takes = Climb;
            d.sweep.At = 78f;
            d.transform.SetPositionAndRotation(deck, Quaternion.LookRotation(way));
            return d;
        }

        internal static SwarmDrone Return(Transform parent, Swarmlord boss, float angle, int hp)
        {
            SwarmDrone d = New(parent, boss, angle);
            d.Hp = hp;
            d.from = Forge.Polar(angle, 26f, 165f); d.bend = Forge.Polar(angle, 15f, 40f); d.takes = Back;
            d.sweep.At = 48f;
            d.transform.SetPositionAndRotation(d.from, Quaternion.LookRotation(d.bend - d.from));
            return d;
        }

        static SwarmDrone New(Transform parent, Swarmlord boss, float angle)
        {
            var go = new GameObject("Swarm Drone");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<SwarmDrone>();
            d.boss = boss; d.Angle = d.Want = Tunnel.Wrap(angle);
            d.model = Model(go.transform);
            for (int i = 0; i < 2; i++) d.wings[i] = d.model.Find("Wing " + i);
            d.glow = Signals.Light(d.model, "Charge", Look.HaloCard, new Vector3(0f, -0.12f, 1.45f));
            d.core = Signals.Light(d.model, "Charge", Look.HaloCard, new Vector3(0f, -0.12f, 1.46f));
            d.glow.enabled = d.core.enabled = false;
            return d;
        }

        /// <summary>The drone itself, nose at +z, wings out: an armoured spine on two engines, a gun under its chin, and each wing on a pin.</summary>
        internal static Transform Model(Transform on)
        {
            Transform t = Foes.Copy("swarmlord drone", on, root =>
            {
                Material gold = Skins.Of(Surface.Plate, new Color(0.66f, 0.43f, 0.13f), 0.8f, 0.12f), steel = Skins.Of(Surface.Plate, new Color(0.17f, 0.17f, 0.19f), 0.5f, 0.05f), pale = Skins.Of(Surface.Plate, new Color(0.5f, 0.5f, 0.53f), 0.6f, 0.05f);
                Transform b = Joint(root, "Body", Vector3.zero);
                Bit(b, "Spine", Foundry.Hull("swarm drone spine", Rib(-1.05f, 0.3f, 0.26f, 0.07f), Rib(-0.55f, 0.52f, 0.44f, 0.13f), Rib(0.15f, 0.46f, 0.42f, 0.13f), Rib(0.75f, 0.27f, 0.24f, 0.07f), Rib(1.2f, 0.08f, 0.08f, 0.02f)), gold);
                Bit(b, "Visor", Foundry.Hull("swarm drone visor", Rib(-0.1f, 0.2f, 0.1f, 0.03f, 0.2f), Rib(0.3f, 0.26f, 0.13f, 0.04f, 0.17f), Rib(0.72f, 0.1f, 0.06f, 0.02f, 0.1f)), steel);
                Of("NightAye_WingMini", pale).Fit(0.62f).Pivot(0f, -1f, 0f).Put(b, P(0f, 0.18f, -0.72f), P(0f, 0f, 0f));
                Bit(b, "Gun", Turned("swarm drone gun", 8, 0f, 0f, 0f, 0.08f, 0.5f, 0.08f, 0.55f, 0.05f, 1.2f, 0.045f, 1.2f, 0.07f, 1.4f, 0.06f, 1.4f, 0f), steel, P(0f, -0.2f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Of("StarSparrow_Thruster", steel).Fill(0.32f, 0.32f, 1f).Put(b, P(s * 0.34f, -0.04f, -0.62f));
                    Bit(b, "Intake", Foundry.Hull("swarm drone intake", Rib(-0.5f, 0.26f, 0.3f, 0.07f), Rib(0.12f, 0.24f, 0.3f, 0.07f), Rib(0.22f, 0.18f, 0.22f, 0.05f)), pale, P(s * 0.34f, -0.02f, 0f));
                }
                Kitbash.Join(b);
                for (int i = 0; i < 2; i++)
                {
                    int s = i == 0 ? 1 : -1;
                    Transform w = Joint(root, "Wing " + i, P(s * 0.4f, 0f, -0.18f));
                    Bit(w, "Blade", Foundry.Sheet("swarm drone wing" + s, 5, 2, (u, v) => P(s * 0.86f * u, -0.1f * u, Mathf.Lerp(-0.42f - 0.12f * u, 0.4f - 0.52f * u, v)), (u, v) => 0.075f - 0.04f * u), gold);
                    Bit(w, "Pin", Turned("swarm drone pin", 8, -0.1f, 0f, -0.1f, 0.12f, 0.1f, 0.12f, 0.1f, 0f), steel, Vector3.zero, P(90f, 0f, 0f));
                    Bit(w, "Tip", Turned("swarm drone tip", 7, -0.5f, 0f, -0.42f, 0.06f, 0.2f, 0.06f, 0.5f, 0f), steel, P(s * 0.86f, -0.1f, -0.2f));
                    Kitbash.Join(w);
                }
            });
            for (int s = -1; s <= 1; s += 2) Exhaust.Make(t, 0.15f, 1.5f, new Color(1f, 0.6f, 0.22f), P(s * 0.34f, -0.04f, -1.12f), Quaternion.identity);
            return t;
        }

        // ---------------------------------------------------------------- orders

        /// <summary>Down this lane, once the gun has charged for so long.</summary>
        internal void Fire(float at, float after)
        {
            if (doing != Do.Keep) return;
            aim = at; charge = chargeFor = after;
            AudioHub.I.Play(Sfx.Ping, 0.3f, 1.9f);
        }

        internal void Answer() => answered = 0.35f;

        /// <summary>Mark the lane it is in for so long, drawing back; then dive down it. again: whether it comes round for another.</summary>
        internal void Dive(float after, bool again)
        {
            if (doing == Do.Climb) { Again = again; return; }       // still on its way out: it sits this one out
            doing = Do.Mark; t = 0f; warn = after; Again = again; charge = 0f;
            lineOn = new GameObject("Lane").transform;
            lineOn.SetParent(transform.parent, false);
            line = new SoftBeam(lineOn, Look.Danger, 0);
            mark = MeshKit.Child(lineOn, "Mark", MeshKit.Keep("swarm lane mark", () => MeshKit.Arc(0.95f, 1.05f, -0.15f, 0.3f, 3, 0.02f)), Signals.Marking, new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, Angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
        }

        // ---------------------------------------------------------------- how it flies

        public override void Tick(float dt, Game game)
        {
            if (boss == null || !boss.Fighting) { if (boss == null || boss.State == Boss.St.Done) Remove(); return; }       // the boss's ending takes over from here
            t += dt; answered -= dt; flash -= dt;
            Vector3 was = transform.position;
            switch (doing)
            {
                case Do.Climb: FlyOut(dt, was); break;
                case Do.Keep: KeepPlace(dt, game); break;
                case Do.Mark: DrawBack(dt); break;
                case Do.Dive: FlyDown(dt, game); break;
            }
            if (Dead) return;
            float to = doing == Do.Dive ? 46f : doing == Do.Mark ? 30f : doing == Do.Climb && takes == Back ? 48f * (1f - t / takes) : 0f;
            sweep.Tick(to, 2f, 0.8f, dt);
            for (int i = 0; i < 2; i++) wings[i].localRotation = Quaternion.Euler(0f, i == 0 ? sweep.At : -sweep.At, 0f);
            Lights();
        }

        void FlyOut(float dt, Vector3 was)
        {
            Angle = Tunnel.Wrap(Angle + Tunnel.Delta(Angle, Want) * (1f - Mathf.Exp(-3f * dt)));
            float u = Mathf.Clamp01(t / takes), k = takes == Back ? Tunnel.EaseOut(u) : Mathf.Lerp(u * u, Tunnel.EaseInOut(u), u);
            Vector3 end = Tunnel.Point(Angle, Hold), p = Vector3.Lerp(Vector3.Lerp(from, bend, k), Vector3.Lerp(bend, end, k), k), way = p - was;
            transform.position = p;
            Quaternion look = way.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(way) : transform.rotation;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Slerp(look, Facing(0f), Mathf.InverseLerp(0.6f, 1f, u)), 1f - Mathf.Exp(-12f * dt));
            if (u >= 1f) { doing = Do.Keep; z = Hold; turn = 0f; }
        }

        /// <summary>Nose to you, its back to the middle, laid over into its turn.</summary>
        Quaternion Facing(float over) => Quaternion.LookRotation(Vector3.back, -Forge.Polar(Angle, 1f, 0f)) * Quaternion.Euler(0f, 0f, over);

        void KeepPlace(float dt, Game game)
        {
            float gap = Tunnel.Delta(Angle, Want);
            turn = Mathf.Lerp(turn, Mathf.Clamp(gap * 4f, -2.4f, 2.4f), 1f - Mathf.Exp(-7f * dt));
            Angle = Tunnel.Wrap(Angle + turn * dt);
            Stand(dt, 1f);
            if (charge <= 0f || (charge -= dt) > 0f) return;
            game.Shots.FireEnemy(Muzzle, aim, Bolt, 1f);
            Vfx.I.Wake(Muzzle, new Color(1f, 0.45f, 0.2f), 1f);
            AudioHub.I.Play(Sfx.Hit, 0.3f, 1.7f);
            z = Hold + 0.6f;        // the kick of it
        }

        const float Bolt = 17f;
        Vector3 Muzzle => model.TransformPoint(new Vector3(0f, -0.2f, 1.45f));

        void Stand(float dt, float roll)
        {
            if (doing == Do.Keep) z = Mathf.Lerp(z, Hold, 1f - Mathf.Exp(-5f * dt));
            bank = Mathf.Lerp(bank, Mathf.Clamp(turn * 34f, -55f, 55f) * roll, 1f - Mathf.Exp(-6f * dt));
            transform.SetPositionAndRotation(Tunnel.Point(Angle, z), Facing(bank));
        }

        void DrawBack(float dt)
        {
            turn = 0f;
            z = Mathf.Lerp(Hold, Drawn, Tunnel.EaseInOut(t / (warn * 0.75f)));
            Stand(dt, 1f);
            float k = Mathf.Clamp01(t / 0.25f);
            Vector3 nose = transform.position + Vector3.back * 1.3f, end = Tunnel.Ring(Angle) + Vector3.back * 1.5f;
            line.Show(nose, Vector3.Lerp(nose + Vector3.back * 0.1f, end, k), end, 0.07f, 0.1f, 0.4f * t / warn, 1f);
            mark.enabled = Mathf.Repeat(t * Mathf.Lerp(4f, 12f, t / warn), 1f) < 0.55f;
            if (t < warn) return;
            doing = Do.Dive; t = 0f;
            Drop();
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 1.5f);
            Vfx.I.Wake(transform.position, Swarmlord.Gold, 1.4f);
        }

        void FlyDown(float dt, Game game)
        {
            z = Drawn - 6f * t - 25.1f * t * t;         // level with the ring at Fall
            Stand(dt, 0f);
            Cross(game, z, 1.3f);
            if (z > -24f) return;
            boss.CameBy(this);
            Remove();
        }

        void Drop() { if (lineOn != null) Destroy(lineOn.gameObject); lineOn = null; }
        void OnDestroy() => Drop();

        void Lights()
        {
            float hot = charge > 0f ? 1f - charge / chargeFor : 0f, lit = Mathf.Max(hot, Mathf.Clamp01(answered / 0.35f) * 0.8f);
            glow.enabled = core.enabled = lit > 0.02f;
            if (!glow.enabled) return;
            Color c = charge > 0f ? new Color(1f, 0.42f, 0.16f) : new Color(0.45f, 0.85f, 1f);
            glow.transform.localScale = Vector3.one * (0.5f + 1.5f * lit); core.transform.localScale = Vector3.one * (0.2f + 0.6f * lit);
            Signals.Tint(glow, c * (0.4f + lit)); Signals.Tint(core, Color.Lerp(c, Color.white, 0.8f) * (0.6f + 1.6f * lit));
        }

        // ---------------------------------------------------------------- what it hits, and what hits it

        /// <summary>Its wings lie along the ring: wide that way, thin the other.</summary>
        protected override bool Touches(Vector2 p, float hull)
        {
            var on = new Vector2(Mathf.Cos(Angle), Mathf.Sin(Angle));
            float along = Mathf.Abs(p.x * -on.y + p.y * on.x), across = Mathf.Abs(Vector2.Dot(p, on) - 1f);
            return along < 0.13f + hull && across < 0.05f + hull;
        }

        public override bool Threatens(float angle, float within)
        {
            float off = Mathf.Abs(Tunnel.Delta(Angle, angle));
            if (doing == Do.Mark || doing == Do.Dive)
            {
                float due = doing == Do.Mark ? warn - t + Fall : Fall - t;
                return off < Lane && due > -0.1f && due - 0.1f < within;
            }
            return charge > 0f && Mathf.Abs(Tunnel.Delta(aim, angle)) < 0.16f && charge + z / Bolt < within;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (Dead || z < 1.5f && doing == Do.Dive) return false;
            Vector3 at = transform.position;
            if (at.z > 60f || Tunnel.SegmentDistance(a, b, at) > Reach) return false;
            Hp -= damage;
            Effects.I.Sparks(at, Swarmlord.Gold, 2);
            AudioHub.I.Play(Sfx.Hit, 0.4f, 1.4f);
            bank += Random.Range(-1f, 1f) * 16f;
            if (Hp > 0) return true;
            Vfx.I.Fireball(at, 0.9f, Swarmlord.Gold);
            Effects.I.Debris(at, new Color(0.7f, 0.5f, 0.2f), 5, 0.6f);
            AudioHub.I.Play(Sfx.Boom, 0.55f, 1.3f);
            game.AddScore(200, at);
            if (boss != null) boss.Lost(this);
            Remove();
            return true;
        }
    }
}
