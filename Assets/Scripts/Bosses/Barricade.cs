using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 61, THE BARRICADE: a Cordon blockade monitor whose whole bow is a wall of interlocking armour, each plate on a hinged arm of its own
    /// (RSG-T136). The middle of the wall unlocks, and out of the breech behind it comes one huge folded plate that spreads as it tumbles, hangs
    /// on its edge, and slams down flat across half the ring. The breech stands empty and open for as long as that plate is in the air.
    /// </summary>
    public sealed class Barricade : KitBoss
    {
        const float Flight = 2.1f, Front = 3f;
        static readonly Color Stop = new Color(1f, 0.2f, 0.12f), Powder = new Color(1f, 0.5f, 0.2f);

        /// <summary>One plate of the wall, on an arm from the hull and hinged again where the arm holds it.</summary>
        sealed class Leaf
        {
            public Skeleton.Hinge Arm, Wrist;
            public Transform T;
            public bool Door;
            public float Late, Way, Aside;      // how long after the order it moves, how far round it stands, and how far it goes to let the doors by
        }

        readonly List<Leaf> wall = new List<Leaf>();
        readonly Timed gate = new Timed(1f);
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] muzzles = new Transform[2];
        Skeleton.Float keel;
        Skeleton.Hinge finder;
        Skeleton.Spring ramAt;
        Transform frame, bow, breech, load, seat;
        Material dark, plate, steel, iron, hazard;
        float order, flare;
        bool open, spread, loaded = true, dying;

        protected override float Uptime => 0.4f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3f;
            dark = Skins.Of(Surface.Plate, new Color(0.115f, 0.115f, 0.125f), 2.4f, 0.05f);
            plate = Skins.Of(Surface.Plate, new Color(0.2f, 0.19f, 0.18f), 1.9f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.295f, 0.285f), 1.4f, 0.09f);
            iron = Skins.Of(Surface.Plate, new Color(0.055f, 0.054f, 0.057f), 1.8f, 0.04f);
            hazard = Skins.Of(Surface.Plate, new Color(0.5f, 0.32f, 0.05f), 1.8f, 0.07f);
            frame = NewNode("Monitor");
            frame.localPosition = P(0.6f, -0.9f, 0.6f);
            // Turned a little and leaning over, so that the length of her stands behind the wall and over it.
            frame.localRotation = Quaternion.Euler(-13f, 0f, 0f) * Quaternion.Euler(0f, 203f, 0f);
            BuildShip();
            BuildBreech();
            BuildWall();
            BuildTower();
            keel = Bones.Hang(frame, 0.5f, 0.55f);
            keel.Breath = 0.1f; keel.Roll = 0.3f;
            CoreOpen = true;
            Guard(gate, Core);
        }

        /// <summary>The ship behind the wall: a stock heavy with a high square bow, her bridge, gun decks and engines standing over it, and the girders that carry the wall.</summary>
        void BuildShip()
        {
            Transform t = Node(frame, "Ship", P(0f, 1.5f, -8.2f));
            if (!Kitbash.Real || !(Fleet.Make(t, "VoidWhale", 6, Livery.Grey, 18f, 0.06f) is Transform stock))
                Bit(t, "Hull", Foundry.Hull("bar hull", Rib(-9f, 4f, 3.2f, 0.6f), Rib(-3f, 6f, 5f, 0.9f), Rib(6f, 5f, 5.6f, 0.8f), Rib(9f, 4.4f, 5f, 0.6f)), plate);
            else stock.localPosition = Vector3.zero;
            bow = Node(frame, "Bow");
            Of("Bridge_ModuleConnector", dark).Fill(4.4f, 3.6f, 3.4f).Put(bow, P(0f, -0.4f, -0.9f));
            Bit(bow, "Beam", MeshKit.Box(P(9.4f, 0.5f, 0.6f)), steel, P(0f, 0.9f, -0.5f));
            Bit(bow, "Beam", MeshKit.Box(P(8.2f, 0.44f, 0.6f)), steel, P(0f, -2.1f, -0.5f));
            for (int s = -1; s <= 1; s += 2)
            {
                Of("Bridge_Truss", steel).Fill(0.7f, 4f, 0.7f).Put(bow, P(s * 2.2f, -0.5f, 0.6f));
                Of("Bridge_Truss", dark).Fill(0.6f, 3.4f, 0.6f).Put(bow, P(s * 4.4f, -0.6f, -0.5f));
                Works("Storage_Tank", 0.2f).Fill(0.9f, 0.9f, 3f).Put(bow, P(s * 2.9f, -1.5f, -2f));
                // A gun deck along each side of her, three twin mounts stepped up towards the bridge.
                for (int k = 0; k < 3; k++)
                {
                    Vector3 at = P(s * (2.3f + 0.1f * k), 2.5f + 0.35f * k, -2.6f - 2.5f * k);
                    Of("Bridge_TurretHexagonal", plate).Fill(1.5f, 0.4f, 1.5f).Put(bow, at);
                    Of("Bridge_TurretLock", dark).Fill(1f, 0.7f, 1.1f).Put(bow, at + P(0f, 0.45f, 0f));
                    for (int e = -1; e <= 1; e += 2) Bit(bow, "Barrel", Turned("bar deck gun", 10, 0f, 0f, 0f, 0.13f, 0.5f, 0.13f, 0.6f, 0.085f, 1.7f, 0.075f, 1.7f, 0.12f, 1.9f, 0.12f, 1.9f, 0f), iron, at + P(e * 0.25f, 0.5f, 0.4f), P(-7f, s * 7f, 0f));
                }
                Exhaust.Make(frame, 0.7f, 4.4f, new Color(1f, 0.6f, 0.4f), P(s * 1.2f, 1.6f, -17.4f), Quaternion.identity);
            }
            Bit(bow, "Finder bracket", Foundry.Rod("bar finder bracket", 7, 0.34f, 0.26f, P(1.3f, 1.5f, -1.6f), P(2.6f, 2.1f, -1.4f), P(3.3f, 2.9f, -1.2f)), steel);
            Kitbash.Join(bow);
        }

        /// <summary>One wide launch breech under the bow: a square throat with rails down both sides, the drive at the back of it, and the next plate folded in it.</summary>
        void BuildBreech()
        {
            breech = Node(frame, "Breech", P(0f, -1.1f, 1.2f));
            Transform t = Node(breech, "Throat");
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "Side", MeshKit.Box(P(0.3f, 2.5f, 2f)), iron, P(s * 1.75f, 0f, 0f));
                Bit(t, "Lip", MeshKit.Box(P(3.8f, 0.3f, 2f)), iron, P(0f, s * 1.2f, 0f));
                Bit(t, "Rail", MeshKit.Box(P(0.14f, 0.22f, 2.1f)), steel, P(s * 1.52f, -0.5f, 0.1f));
                Bit(t, "Rail", MeshKit.Box(P(0.14f, 0.22f, 2.1f)), steel, P(s * 1.52f, 0.5f, 0.1f));
                Bit(t, "Sill", MeshKit.Box(P(3.9f, 0.16f, 0.2f)), hazard, P(0f, s * 1.24f, 1.02f));
            }
            Bit(t, "Back", MeshKit.Box(P(3.4f, 2.4f, 0.2f)), iron, P(0f, 0f, -0.95f));
            Bit(t, "Collar", Turned("bar collar", 26, -0.2f, 0.72f, -0.2f, 1.02f, 0.24f, 0.96f, 0.34f, 0.72f), steel, P(0f, 0f, -0.75f));
            for (int k = 0; k < 8; k++) Bit(t, "Bolt", Turned("bar bolt", 6, 0f, 0.1f, 0.13f, 0.08f, 0.13f, 0f), iron, Forge.Polar((k + 0.5f) * Mathf.PI / 4f, 0.86f, -0.46f));
            Kitbash.Join(t);
            seat = Node(breech, "Drive seat", P(0f, 0f, -0.6f));
            Heart("Launch drive", 100, Powder, 0.3f);
            Ride(Core, seat);
            for (int k = 0; k < 3; k++) Lamp(Core.T, Turned("bar drive" + k, 20, -0.04f, 0.2f + 0.17f * k, 0.03f, 0.29f + 0.17f * k, 0.07f, 0.2f + 0.17f * k), P(0f, 0f, 0.06f * k));

            load = Node(breech, "Next plate", P(0f, 0f, 0.2f), P(90f, 0f, 0f));
            HurledPlate.Model(load, plate, iron, hazard, Look.Glow(Stop, 2.2f), null);
            load.localScale = Vector3.one * HurledPlate.Folded;
        }

        /// <summary>One plate: a sloped slab with a worn bright edge, ribs across its face, a row of bolts, and keys standing out of its sides that fit the next one's.</summary>
        void Slab(Transform on, float w, float h, bool pale, int n)
        {
            Material face = pale ? plate : dark, rib = pale ? dark : plate;
            string key = w + " " + h;
            float cut = Mathf.Min(w, h) * 0.2f;
            Bit(on, "Slab", Foundry.Hull("bar slab " + key, Rib(-0.34f, w - 0.7f, h - 0.7f, cut), Rib(-0.2f, w, h, cut), Rib(0.12f, w, h, cut), Rib(0.26f, w - 0.34f, h - 0.34f, cut)), face);
            Bit(on, "Worn edge", Foundry.Hull("bar worn " + key, Rib(0.06f, w + 0.03f, h + 0.03f, cut), Rib(0.13f, w + 0.03f, h + 0.03f, cut)), steel);
            int across = Mathf.Max(2, Mathf.RoundToInt(w / 0.8f));
            for (int k = 0; k < across; k++)
            {
                float x = w * 0.72f * ((k + 0.5f) / across - 0.5f) * 1.1f, tall = h - 0.7f - (k == 0 || k == across - 1 ? cut * 0.9f : 0f);
                Bit(on, "Rib", Foundry.Hull("bar rib " + tall, Rib(0f, 0.26f, tall, 0.08f), Rib(0.26f, 0.13f, tall - 0.24f, 0.05f)), rib, P(x, 0f, 0.24f));
                Bit(on, "Bolt", Turned("bar bolt", 6, 0f, 0.1f, 0.13f, 0.08f, 0.13f, 0f), steel, P(x + 0.32f, (n % 2 == 0 ? 1f : -1f) * (h * 0.5f - 0.32f), 0.24f));
            }
            Bit(on, "Stringer", MeshKit.Box(P(w - 0.6f, 0.2f, 0.16f)), rib, P(0f, h * (n % 2 == 0 ? 0.12f : -0.14f), 0.32f));
            for (int s = -1; s <= 1; s += 2)
            {
                float y = s * h * 0.2f;
                Bit(on, "Key", Foundry.Hull("bar key " + h, Rib(-0.16f, 0.46f, h * 0.24f, 0.05f), Rib(0.1f, 0.46f, h * 0.24f, 0.05f), Rib(0.18f, 0.34f, h * 0.17f, 0.04f)), steel, P(s * (w * 0.5f + 0.1f), y, -0.02f));
                if (w > 2f) Bit(on, "Tooth", MeshKit.Box(P(w * 0.2f, 0.36f, 0.26f)), steel, P(s * w * 0.2f, s * (h * 0.5f + 0.06f), -0.04f));
            }
        }

        /// <summary>Ten plates of four sizes, no two neighbours equally far out, keyed into each other. The two over the breech are its doors.</summary>
        void BuildWall()
        {
            // Where each is, how wide and high, how far out it stands, and how far it is swept back to the side.
            (float x, float y, float w, float h, float z, float swept)[] at =
            {
                (0f, -0.5f, 3.5f, 1.3f, -0.2f, 0f), (0f, -1.85f, 3.5f, 1.3f, -0.2f, 0f),
                (0f, 1.15f, 4.8f, 1.6f, 0.45f, 0f), (0.2f, -3.35f, 3f, 1.1f, 0.3f, 0f),
                (-3.75f, -0.75f, 3.6f, 3.5f, 0.1f, 17f), (3.75f, -0.75f, 3.6f, 3.5f, 0f, 17f),
                (-3.6f, 1.85f, 2.3f, 1.3f, -0.45f, 17f), (3.7f, 1.95f, 2.3f, 1.5f, -0.35f, 17f),
                (-6.15f, -0.1f, 1.7f, 2.5f, -0.95f, 38f), (6.15f, -1.1f, 1.7f, 2.9f, -1f, 38f)
            };
            for (int i = 0; i < at.Length; i++)
            {
                (float x, float y, float w, float h, float z, float swept) = at[i];
                bool door = i < 2;
                // The doors are hung above and below the breech; the rest swing out from the middle.
                Vector3 outward = door ? P(0f, i == 0 ? 1f : -1f, 0f) : P(x, y * 0.9f, 0f).normalized;
                Vector3 root = door ? P(x, -1.15f + (i == 0 ? 1.35f : -1.35f), 1.7f) : P(Mathf.Clamp(x * 0.8f, -4.4f, 4.4f), y > 0f ? 0.9f : -2.1f, -0.3f), hold = P(x, y, Front + z) - root;
                Transform arm = Node(frame, "Arm", root), leaf = Node(arm, "Plate", hold);
                // A box girder arm to a knuckle behind the plate.
                Vector3 knee = P(hold.x * 0.25f, hold.y * 0.3f, hold.z * 0.55f);
                Bit(arm, "Link", Foundry.Rod("bar link" + i, 6, 0.3f, 0.24f, Vector3.zero, knee, hold - P(0f, 0f, 0.3f)), steel);
                Of("Cylinderical_Joint", dark).Fill(0.8f, 0.8f, 0.8f).Put(arm);
                Of("Cylinderical_Joint", steel).Fill(0.6f, 0.6f, 0.6f).Put(arm, knee);
                Of("Cylinderical_Joint", dark).Fill(0.6f, 0.6f, 0.5f).Put(arm, hold - P(0f, 0f, 0.4f));
                Kitbash.Join(arm, leaf);
                Transform face = Node(leaf, "Face", Vector3.zero, P(0f, Mathf.Sign(x) * swept, 0f));
                Slab(face, w, h, i % 3 != 1, i);
                if (door) Bit(face, "Band", MeshKit.Box(P(w * 0.9f, 0.09f, 0.06f)), hazard, P(0f, i == 0 ? -0.58f : 0.58f, 0.28f));
                else if (i == 4 || i == 5 || i == 2) Bit(face, "Seam light", MeshKit.Box(P(w * 0.44f, 0.06f, 0.05f)), Look.Glow(Stop, 1.5f), P(0f, -h * 0.42f, 0.27f));
                Kitbash.Join(leaf);
                Vector3 axis = Vector3.Cross(Vector3.forward, outward);
                wall.Add(new Leaf { T = arm, Door = door, Late = door ? 0.12f : i == 2 ? 0f : 0.04f + 0.035f * i, Aside = i == 2 ? 58f : i == 3 ? 40f : 9f, Arm = Bones.Bend(arm, axis, -25f, 125f, door ? 3.2f : 2.4f, door ? 0.6f : 0.5f), Wrist = Bones.Bend(leaf, axis, -110f, 40f, 2.6f, 0.5f) });
                if (!door && i >= 4) Ram(Bones, frame, P(root.x * 0.55f, root.y * 0.5f, 0.3f), arm, knee * 1.1f, 2.4f, 0.16f, iron, steel);
            }
        }

        /// <summary>On her shoulder, a range-finder in an armoured block; and a gun either side of the wall.</summary>
        void BuildTower()
        {
            Transform mast = Node(frame, "Finder mast", P(3.3f, 3.2f, -1.2f));
            Of("Bridge_TurretNeck", steel).Fill(0.9f, 0.9f, 0.9f).Put(mast);
            Transform head = Node(mast, "Finder", P(0f, 0.75f, 0f));
            Of("SpaceSphinx_Cannon", plate).Fill(1f, 1.5f, 1.9f).Put(head);
            Bit(head, "Window", MeshKit.Box(P(0.3f, 1f, 0.1f)), Look.Glow(Stop, 1.9f), P(0f, 0.02f, 0.98f));
            Bit(head, "Brow", MeshKit.Box(P(0.9f, 0.12f, 0.6f)), iron, P(0f, 0.68f, 1f));
            for (int s = -1; s <= 1; s += 2) Bit(head, "Blinker", MeshKit.Box(P(0.1f, 1.3f, 0.5f)), iron, P(s * 0.36f, 0.02f, 1f));
            Kitbash.Join(head);
            finder = Bones.Bend(mast, Vector3.up, -50f, 50f, 1.8f, 0.7f);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform mount = Node(frame, "Gun mount", P(s * 5.2f, 2.3f, -2.6f)), swivel = Node(mount, "Swivel"), barrel = Node(swivel, "Barrel", P(0f, 0.35f, 0.3f));
                Of("Bridge_TurretsArm", dark).Fill(0.8f, 0.8f, 3.8f).Put(mount, P(s * -1.8f, -0.3f, 0f), P(0f, 90f, 0f));
                Of("Bridge_TurretRotator", plate).Fill(1.1f, 1.2f, 1.2f).Put(swivel, P(0f, 0.1f, 0f));
                Works("Bridge_TurretGattling", 0.3f).Fill(0.6f, 0.6f, 2.3f).Put(barrel, P(0f, 0f, 0.9f));
                muzzles[i] = Node(barrel, "Muzzle", P(0f, 0f, 2.1f));
                guns[i] = Bones.Gun(swivel, barrel, 70f, 60f, 40f, 160f);
            }
        }

        // ---------------------------------------------------------------- how it moves

        void Order(bool doors, bool all) { if (open == doors && spread == all) return; open = doors; spread = all; order = 0f; }

        protected override void Pose(float dt)
        {
            order += dt;
            flare = Mathf.MoveTowards(flare, 0f, dt * 2f);
            Vector3 mark = PlayerReady ? G.Player.Position : Vector3.zero;
            foreach (Leaf l in wall)
            {
                if (order > l.Late) l.Way = l.Door ? (open ? 104f : 0f) : spread ? Mathf.Max(40f, l.Aside) : open ? l.Aside : 0f;
                l.Arm.Aim = l.Way;
                l.Wrist.Aim = l.Door ? 0f : l.Way * -0.75f;
            }
            foreach (Skeleton.Turret g in guns) if (!dying) g.Track(mark);
            Vector3 way = frame.InverseTransformPoint(mark) - P(3.3f, 3.2f, -1.2f);
            finder.Aim = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            // The rammer pushes the next plate up into the throat.
            ramAt.Tick(loaded ? 0f : -1.1f, 2.4f, 0.7f, dt);
            load.gameObject.SetActive(loaded);
            load.localPosition = P(0f, 0f, 0.3f + ramAt.At);
            seat.localRotation = Quaternion.Euler(0f, 0f, FightTime * 160f);
        }

        protected override void OnHurt(float share) => keel.Kick(P(0f, 0f, -0.4f), Vector3.zero);

        // ---------------------------------------------------------------- what it does

        /// <summary>The doors go back, and it is thrown: over the half of the ring about this angle.</summary>
        IEnumerator Throw(float angle, float hold, float flight = Flight)
        {
            Order(true, spread);
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
            yield return Wait(0.45f);
            HurledPlate p = HurledPlate.Create(G.HazardRoot, load.position, angle, flight, hold, plate, iron, hazard, Stop);
            G.AddHazard(p);
            loaded = false;
            ramAt.At = -1.1f; ramAt.Speed = 0f;
            gate.Show(flight + 0.25f);
            keel.Kick(P(0f, 0.6f, -5f), P(-40f, 0f, 0f));
            foreach (Leaf l in wall) l.Arm.Kick(l.Door ? 0f : 90f);
            Vfx.I.Fireball(breech.position + Vector3.back * 1.6f, 1.6f, Powder);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
            Juice.I.Shake(0.35f);
        }

        float Mark() => (PlayerReady ? G.Player.Angle : 0f) + Random.Range(-0.45f, 0.45f);

        IEnumerator Shut()
        {
            Order(false, false);
            yield return Wait(0.35f);
            loaded = true;
        }

        IEnumerator One(float hold)
        {
            yield return Throw(Mark(), hold);
            yield return Wait(Flight + hold * 0.5f);
            yield return Shut();
        }

        /// <summary>A second one after the first, a quarter round from it, landing while the first still lies there.</summary>
        IEnumerator Two()
        {
            float a = Mark(), side = Random.value < 0.5f ? 1f : -1f;
            yield return Throw(a, 1.5f);
            yield return Wait(0.35f);
            loaded = true;
            yield return Wait(0.2f);
            yield return Throw(a + side * Mathf.PI * 0.5f, 0.9f);
            yield return Wait(Flight + 0.5f);
            yield return Shut();
        }

        IEnumerator Crossfire(int bursts)
        {
            for (int k = 0; k < bursts; k++)
            {
                int i = k % 2;
                guns[i].Fire(0.6f);
                yield return AimedBurst(() => muzzles[i].position, 4, 0.1f, 17f);
                yield return Wait(0.32f);
            }
        }

        protected override IEnumerator Round()
        {
            yield return One(0.9f);
            yield return Crossfire(3);
            if (Halved) yield return Two(); else yield return One(0.9f);
            yield return RingVolley(20, 78f, 13f);
            yield return Wait(0.7f);
        }

        /// <summary>The whole wall swings back out of the way, and four go one after another, each a quarter further round.</summary>
        protected override IEnumerator HalfTime()
        {
            float a = PlayerReady ? G.Player.Angle : 0f, side = Random.value < 0.5f ? 1f : -1f;
            Order(true, true);
            AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.6f);
            yield return Wait(0.6f);
            for (int k = 0; k < 4; k++)
            {
                loaded = true;
                yield return Wait(0.35f);
                yield return Throw(a + side * k * Mathf.PI * 0.5f, 0.75f, Flight + 0.2f);
                yield return Wait(0.35f);
            }
            yield return Wait(Flight + 0.4f);
            yield return Shut();
        }

        /// <summary>Its plates unlock one after another, and what they were holding together comes apart along its seams.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            Order(true, true);
            keel.Kick(P(0f, 0f, -6f), P(50f, 0f, 30f));
            yield return Wait(0.6f);
            for (int i = wall.Count - 1; i >= 0; i--)
            {
                Leaf l = wall[i];
                Vector3 at = l.T.position, away = (at - CentrePos).normalized;
                Effects.I.Sparks(at, Powder, 10);
                Effects.I.Burst(at, Powder, 0.9f, 8, false);
                Bones.Shed(l.T, new Vector3(away.x, away.y, 0f) * 5f + P(0f, 1.5f, -5f), 2.2f);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.7f + 0.05f * i);
                Bones.Jolt(0.5f);
                Juice.I.Shake(0.2f);
                yield return Wait(Mathf.Lerp(0.1f, 0.28f, i / 9f));
            }
            foreach (Skeleton.Turret g in guns) g.Limp = true;
            keel.Limp = true;
            Vfx.I.Fireball(breech.position, 2.4f, Powder);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
            yield return Wait(0.8f);
            Blast(6f);
        }
    }

    /// <summary>
    /// The Barricade's plate (RSG-T136): it leaves the breech folded, its leaves run out to both sides as it tumbles, the tumbling dies, it hangs
    /// a moment on its edge, and then it slams down flat over half the ring. The edge that will lie across the middle is lit. Solid.
    /// </summary>
    public sealed class HurledPlate : Standing
    {
        public const float Folded = 0.24f;
        const float Edge = 1.1f, Tall = 9.6f, Leaf = 4.9f, Slam = 0.24f, Hang = 0.2f;      // how far from the middle its edge lies
        const int Leaves = 5;
        Transform model;
        readonly Transform[] leaves = new Transform[Leaves];
        Vector3 from;
        Vector2 way;
        MeshRenderer mark;

        public static HurledPlate Create(Transform parent, Vector3 from, float angle, float warn, float hold, Material plate, Material iron, Material band, Color lit)
        {
            HurledPlate p = New<HurledPlate>(parent, "Hurled Plate", warn, hold, true);
            p.from = from; p.way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            p.model = Node(p.transform, "Plate");
            Model(p.model, plate, iron, band, Look.Glow(lit, 2.6f), p.leaves);
            p.mark = Mark(p.transform, angle, Mathf.Acos(Edge / Tunnel.RingRadius));
            p.Draw(0f);
            return p;
        }

        /// <summary>Its lit edge is along -y, its face along -z. Without a list of leaves to fill it stays folded.</summary>
        public static void Model(Transform on, Material plate, Material iron, Material band, Material lit, Transform[] fill)
        {
            for (int i = 0; i < Leaves; i++)
            {
                int n = i - Leaves / 2;
                Transform l = Node(on, "Leaf", P(0f, 0f, 0.14f * Mathf.Abs(n)));
                if (fill != null) fill[i] = l;
                Bit(l, "Slab", Foundry.Hull("hurled leaf", Rib(-0.3f, Leaf - 0.5f, Tall - 0.7f, 0.5f), Rib(-0.12f, Leaf, Tall, 0.6f), Rib(0.3f, Leaf, Tall, 0.6f)), plate);
                Bit(l, "Panel", Foundry.Hull("hurled panel", Rib(-0.44f, Leaf - 1.7f, 2.4f, 0.3f), Rib(-0.2f, Leaf - 1.4f, 2.8f, 0.3f)), iron, P(0f, 2.3f, 0f));
                Bit(l, "Panel", Foundry.Hull("hurled panel", Rib(-0.44f, Leaf - 1.7f, 2.4f, 0.3f), Rib(-0.2f, Leaf - 1.4f, 2.8f, 0.3f)), iron, P(0f, -1.3f, 0f));
                for (int s = -1; s <= 1; s += 2) Bit(l, "Rib", MeshKit.Box(P(0.22f, Tall - 1.2f, 0.3f)), iron, P(s * (Leaf * 0.5f - 0.3f), 0f, -0.3f));
                Bit(l, "Band", MeshKit.Box(P(Leaf - 0.7f, 0.42f, 0.1f)), band, P(0f, -Tall * 0.5f + 0.9f, -0.3f));
                Bit(l, "Lit edge", MeshKit.Box(P(Leaf - 0.1f, 0.16f, 0.5f)), lit, P(0f, -Tall * 0.5f + 0.02f, 0f));
                Kitbash.Join(l);
            }
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.sqrMagnitude < 1.7f && Vector2.Dot(p, way) > Edge / Tunnel.RingRadius - hull;

        /// <summary>The middle of the half it leaves.</summary>
        public override float LaneAt(float angle) => Age >= LiveTo ? float.NaN : Mathf.Atan2(-way.y, -way.x);

        protected override void Draw(float dt)
        {
            float tumbles = WarnTime - Slam - Hang, u = Mathf.Clamp01(Age / tumbles), slam = Mathf.Clamp01((Age - WarnTime + Slam) / Slam), left = Left01;
            mark.enabled = Age < WarnTime && Age > WarnTime * 0.35f && Blink;
            // Two whole turns and slower all the time, till it hangs edge on to you; then flat.
            float turn = 90f + 720f * (1f - u) * (1f - u);
            Vector3 over = (Vector3)way * (Edge + Tall * 0.5f), at;
            if (slam <= 0f) at = Vector3.Lerp(from, over + Vector3.forward * 7.4f, Tunnel.EaseOut(u));
            else
            {
                turn = 90f * (1f - slam * slam);
                float s = Mathf.Sin(turn * Mathf.Deg2Rad);
                at = over + Vector3.forward * (Tall * 0.5f * s + 2.6f * (1f - slam) * s + 0.2f);
            }
            if (left > 0f) { at.z -= 16f * left * left; turn = -20f * left; }
            model.localPosition = at;
            model.localRotation = Quaternion.LookRotation(Vector3.forward, way) * Quaternion.Euler(turn, 0f, 0f);
            model.localScale = Vector3.one * Mathf.Lerp(Folded, 1f, Tunnel.EaseOut(Mathf.Clamp01(u * 2.6f)));
            float run = Tunnel.EaseInOut(Mathf.Clamp01((u - 0.12f) * 2.4f));
            for (int i = 0; i < Leaves; i++) { int n = i - Leaves / 2; leaves[i].localPosition = new Vector3(n * Leaf * 0.985f * run, 0f, 0.14f * Mathf.Abs(n) * (1f - run)); }
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Vector3 along = new Vector3(-way.y, way.x, 0f);
            for (int k = -2; k <= 2; k++) Effects.I.Sparks((Vector3)way * Edge + along * (k * 3f), new Color(1f, 0.6f, 0.3f), 6);
            Juice.I.Shake(0.6f);
        }
    }
}
