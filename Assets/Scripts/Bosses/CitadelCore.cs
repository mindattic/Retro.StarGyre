using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 70 (RSG-T74, rebuilt in RSG-T204): the Cordon's command ship, three armoured hulls abreast, with the reactor in her bow behind a
    /// crown of eight hinged petals and four gun batteries on heavy jointed arms. The batteries swing between their stations and fire; the
    /// crown turns, cracks open and throws a spiral, twisted the other way each time. With the batteries gone the crown has to open wide
    /// to vent, and burns a beam while it is open. Under her keel are the cells.
    /// </summary>
    public sealed class CitadelCore : KitBoss
    {
        static readonly Color White = new Color(0.72f, 0.88f, 1f), Alarm = new Color(1f, 0.1f, 0.07f), Lamplight = new Color(1f, 0.8f, 0.5f);
        const int Leaves = 8, Guns = 4, Decks = 5, Doors = 5;

        sealed class Battery
        {
            public Part Part;
            public Skeleton.Limb Arm;
            public Skeleton.Turret Gun;
            public Transform Cradle, Muzzle;
            public Skeleton.Spring Angle, Out;
            public float Rest, To, Firing;
            public bool Gone;
        }

        sealed class Prisoner { public Transform T; public float Late; public Vector3 From, To; }

        readonly Battery[] guns = new Battery[Guns];
        readonly Skeleton.Hinge[] leaves = new Skeleton.Hinge[Leaves], doors = new Skeleton.Hinge[Doors];
        readonly float[] crack = new float[Leaves];
        readonly List<MeshRenderer>[] alarms = new List<MeshRenderer>[Decks];
        readonly MeshRenderer[] seams = new MeshRenderer[Leaves];
        readonly List<Prisoner> prisoners = new List<Prisoner>();
        Skeleton.Float frame;
        Skeleton.Spring crownAt;
        Transform body, crown, cells, reactor, backlight, glare;
        Material hull, trim, steel, dark, alarmLit, alarmDark, seamIdle, glow;
        SweptBeam beam;
        float crownTo, station, open, twist = 1f;
        bool venting, warning, wide, dying;
        int decksLit = Decks;

        public override float Z => 19f;
        protected override float Uptime => 0.5f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.8f;
            hull = Skins.Of(Surface.Plate, new Color(0.3f, 0.32f, 0.36f), 2f, 0.04f);
            trim = Skins.Of(Surface.Plate, new Color(0.48f, 0.5f, 0.54f), 1.5f, 0.05f);
            steel = Skins.Of(Surface.Plate, new Color(0.42f, 0.44f, 0.48f), 0.9f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.12f, 0.125f, 0.14f), 1.2f, 0.03f);
            alarmLit = Look.Glow(Alarm, 2.8f); alarmDark = Look.Lit(new Color(0.16f, 0.02f, 0.02f)); seamIdle = Look.Glow(White, 0.5f);
            glow = Look.Halo(White, 1.2f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.6f, 0.72f, 0.95f), 0.42f, R * 4.6f);

            body = NewNode("Command ship");
            Transform ship = Slipway.Warship(body, "GalacticLeopard", 4, 14.2f, new Vector3(13.9f, 5f, 14.2f), new Color(3.4f, 3.6f, 4f), hull, dark);
            ship.localPosition = new Vector3(0f, 0.7f, 7f);
            BuildBow();
            BuildDecks();
            BuildCells();
            frame = Bones.Hang(body, 0.42f, 0.6f);
            frame.Breath = 0.13f; frame.Roll = 0.5f;
            BuildCrown();
            for (int i = 0; i < Guns; i++) BuildBattery(i);
            SpinSpeed = 0f;
        }

        /// <summary>The reactor's housing on her bow: a deep well in an eight-sided collar, buttressed back to the hull.</summary>
        void BuildBow()
        {
            Transform c = Slipway.Joint(body, "Housing");
            Slipway.Bit(c, "Collar", Slipway.Turned("citadel collar", 8, 0.8f, 2.4f, -0.2f, 2.46f, -0.5f, 2.62f, -0.55f, 3f, -0.2f, 3.35f, 0.7f, 3.5f, 1.8f, 3.1f), hull);
            Slipway.Bit(c, "Well", Slipway.Turned("citadel well", 24, 1.1f, 0f, 1.1f, 1.3f, 0.3f, 1.9f, -0.35f, 2.3f), dark);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                Transform b = Slipway.Joint(c, "Buttress", Slipway.Polar(a, 3.1f, 0f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
                Slipway.Bit(b, "Block", Foundry.Hull("citadel buttress", Slipway.Rib(-0.62f, 0.8f, 0.5f, 0.12f), Slipway.Rib(-0.1f, 1.1f, 0.9f, 0.2f), Slipway.Rib(1.6f, 0.9f, 0.8f, 0.2f), Slipway.Rib(3f, 0.5f, 0.4f, 0.12f, -0.3f)), i % 2 == 0 ? trim : hull, new Vector3(0f, 0.1f, 0f));
                Slipway.Works("SpaceSphinx_PipeSec", 0.45f).Fill(0.26f, 0.5f, 1.4f).Put(b, new Vector3(0.7f, -0.1f, 0.5f));
                Slipway.Works("HyperFalcon_Vents", 0.5f).Fill(0.6f, 0.2f, 0.5f).Put(b, new Vector3(0f, 0.05f, -0.66f), new Vector3(-90f, 0f, 0f));
                Slipway.Bit(c, "Coil", Foundry.Rod("citadel coil" + i, 6, 0.15f, 0.08f, Slipway.Polar(a, 2.2f, -0.2f), Slipway.Polar(a, 1.8f, -0.4f), Slipway.Polar(a, 1.4f, -0.1f), Slipway.Polar(a, 1.15f, 0.7f)), i % 2 == 0 ? steel : dark);
            }
            Kitbash.Join(c);
            reactor = Slipway.Joint(body, "Reactor seat", new Vector3(0f, 0f, -0.05f));
            Heart("Reactor", 76, White, 0.85f);
            Ride(Core, reactor);
            for (int k = 0; k < 3; k++) Lamp(Core.T, Slipway.Turned("citadel reactor ring", 24, -0.07f, 1.12f, 0f, 1.24f, 0.07f, 1.12f, 0f, 1.07f), Vector3.zero).localRotation = Quaternion.Euler(k * 60f, 40f, 0f);
            glare = MeshKit.Child(reactor, "Glare", Look.HaloCard, glow, new Vector3(0f, 0f, -0.9f), Vector3.zero, 0.01f).transform;
        }

        /// <summary>Five decks of alarm lamps down both sides of her, from the command tower to the keel, each on its own gallery.</summary>
        void BuildDecks()
        {
            Transform t = Slipway.Joint(body, "Galleries");
            Slipway.Bit(t, "Tower", Foundry.Hull("citadel tower", Slipway.Rib(-0.3f, 2.4f, 0.9f, 0.24f, 3.9f), Slipway.Rib(0.6f, 3.2f, 1.7f, 0.4f, 3.9f), Slipway.Rib(3f, 3.4f, 2f, 0.4f, 3.7f)), hull);
            Slipway.Bit(t, "Tower brow", Foundry.Hull("citadel brow", Slipway.Rib(-0.6f, 2.2f, 0.14f, 0.04f, 4.42f), Slipway.Rib(0.7f, 3.4f, 0.36f, 0.12f, 4.75f)), trim);
            Slipway.Bit(t, "Command slit", MeshKit.Box(new Vector3(1.9f, 0.13f, 0.12f)), Look.Glow(Lamplight, 1.6f), new Vector3(0f, 4.16f, -0.24f));
            for (int s = -1; s <= 1; s += 2) Slipway.Works("CraizanStar_Detector", 0.5f).Fill(0.5f, 0.4f, 1.8f).Put(t, new Vector3(s * 1.3f, 4.9f, 0.7f), Fitter.Back);
            for (int d = 0; d < Decks; d++)
            {
                alarms[d] = new List<MeshRenderer>();
                float y = 3.6f - 1.55f * d, x = d == 0 ? 1.15f : d == 4 ? 2.1f : Mathf.Lerp(3.3f, 3.9f, 1f - Mathf.Abs(d - 2f)), z = d == 0 ? -0.2f : 0.25f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Slipway.Bit(t, "Gallery", Foundry.Hull("citadel gallery", Slipway.Rib(-0.25f, 0.9f, 0.5f, 0.1f), Slipway.Rib(1.4f, 1.2f, 0.7f, 0.14f)), d % 2 == 0 ? trim : hull, new Vector3(s * x, y, z));
                    for (int k = -1; k <= 1; k += 2) alarms[d].Add(Slipway.Bit(body, "Alarm", MeshKit.Box(new Vector3(0.3f, 0.12f, 0.1f)), alarmDark, new Vector3(s * x + k * 0.22f, y + 0.06f, z - 0.29f)).GetComponent<MeshRenderer>());
                }
            }
            Kitbash.Join(t);
        }

        /// <summary>The cell block, slung under the keel: five doors hinged at the top over one lit corridor, and a ramp.</summary>
        void BuildCells()
        {
            cells = Slipway.Joint(body, "Cells", new Vector3(0f, -4.15f, 0.7f));
            Transform t = Slipway.Joint(cells, "Block");
            Slipway.Bit(t, "Housing", Foundry.Hull("cell housing", Slipway.Rib(0f, 4.6f, 1.2f, 0.2f), Slipway.Rib(0.6f, 5f, 1.5f, 0.3f), Slipway.Rib(3f, 4.6f, 1.3f, 0.3f)), dark);
            Slipway.Bit(t, "Lintel", Foundry.Hull("cell lintel", Slipway.Rib(-0.34f, 4.5f, 0.2f, 0.06f), Slipway.Rib(0.3f, 4.8f, 0.34f, 0.08f)), trim, new Vector3(0f, 0.62f, 0f));
            Slipway.Bit(t, "Sill", Foundry.Hull("cell sill", Slipway.Rib(-1.2f, 4f, 0.08f, 0.02f, -0.12f), Slipway.Rib(-0.1f, 4.5f, 0.16f, 0.04f), Slipway.Rib(0.3f, 4.5f, 0.2f, 0.04f)), steel, new Vector3(0f, -0.56f, 0f));
            for (int k = 0; k <= Doors; k++) Slipway.Works("Bridge_Pillar", 0.5f).Fill(0.16f, 1.1f, 0.3f).Put(t, new Vector3((k - Doors * 0.5f) * 0.84f, 0f, -0.08f));
            for (int s = -1; s <= 1; s += 2) Slipway.Works("Hangars_BeamShort", 0.5f).Fill(0.3f, 1.4f, 0.4f).Put(t, new Vector3(s * 1.7f, 1.2f, 0.9f), new Vector3(0f, 0f, s * 10f));
            Kitbash.Join(t);
            for (int k = 0; k < Doors; k++)
            {
                float x = (k + 0.5f - Doors * 0.5f) * 0.84f;
                Slipway.Bit(cells, "Cell light", MeshKit.Box(new Vector3(0.66f, 0.92f, 0.04f)), Look.Glow(Lamplight, 1.5f), new Vector3(x, 0.02f, -0.03f));
                Transform d = Slipway.Joint(cells, "Cell door", new Vector3(x, 0.5f, -0.16f));
                Slipway.Bit(d, "Door", Foundry.Hull("cell door", Slipway.Rib(-0.1f, 0.54f, 0.84f, 0.06f), Slipway.Rib(-0.02f, 0.68f, 0.98f, 0.06f), Slipway.Rib(0.06f, 0.68f, 0.98f, 0.06f)), hull, new Vector3(0f, -0.49f, 0f));
                for (int b = -1; b <= 1; b++) Slipway.Bit(d, "Bar", MeshKit.Box(new Vector3(0.05f, 0.34f, 0.05f)), steel, new Vector3(b * 0.13f, -0.3f, -0.12f));
                Kitbash.Join(d);
                doors[k] = Bones.Bend(d, Vector3.right, -2f, 96f, 1.6f, 0.6f);
                for (int n = 0; n < 2; n++)
                {
                    Transform man = Slipway.Joint(cells, "Prisoner", new Vector3(x + (n - 0.5f) * 0.24f, -0.44f, 0.06f));
                    Slipway.Bit(man, "Body", Slipway.Turned("prisoner body", 7, 0f, 0f, 0f, 0.05f, 0.2f, 0.055f, 0.36f, 0.09f, 0.42f, 0.05f, 0.42f, 0f), dark, Vector3.zero, new Vector3(-90f, 0f, 0f));
                    Slipway.Bit(man, "Head", MeshKit.Ico(0.05f, 1), dark, new Vector3(0f, 0.48f, 0f));
                    man.gameObject.SetActive(false);
                    prisoners.Add(new Prisoner { T = man, Late = k * 0.12f + n * 0.4f, From = man.localPosition, To = man.localPosition + new Vector3(x * 0.25f, -0.1f, -1.1f - 0.2f * (k % 2)) });
                }
            }
        }

        void BuildCrown()
        {
            crown = Slipway.Joint(body, "Crown");
            Slipway.Bit(crown, "Race", Slipway.Turned("citadel race", 32, 0.2f, 2.3f, -0.62f, 2.34f, -0.76f, 2.5f, -0.72f, 2.75f, -0.45f, 2.86f), steel);
            for (int i = 0; i < Leaves; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / Leaves;
                Transform leaf = Slipway.Leaf(crown, "citadel", Leaves, a, 2.55f, 0.08f, 0.95f, -0.72f, i % 2 == 0 ? hull : trim, i % 2 == 0 ? trim : hull, steel);
                leaves[i] = Bones.Bend(leaf, Vector3.right, -2f, 116f, 1.5f, 0.6f);
                // The seam beside each petal: it turns red before the crown opens.
                seams[i] = Slipway.Bit(leaf, "Seam", Foundry.Rod("citadel seam", 5, 0.05f, 0.02f, SeamAt(0.06f), SeamAt(0.4f), SeamAt(0.7f), SeamAt(0.95f)), seamIdle).GetComponent<MeshRenderer>();
                Slipway.Ram(Bones, crown, Slipway.Polar(a, 1.95f, -0.45f), leaf, new Vector3(0f, -0.75f, -0.2f), 0.07f, dark, steel);
            }
        }

        static Vector3 SeamAt(float v)
        {
            float r = Mathf.Lerp(2.55f, 0.08f, v);
            return new Vector3(r * Mathf.Tan(Mathf.PI / Leaves), r - 2.55f, -0.95f * Mathf.Sin(v * Mathf.PI * 0.5f) - 0.06f);
        }

        /// <summary>A battery: a shoulder at a corner of the bow, two heavy bones, a ram, and three long barrels in an armoured house.</summary>
        void BuildBattery(int i)
        {
            float a = (i + 0.5f) * Mathf.PI * 0.5f;
            Battery b = guns[i] = new Battery { Rest = a, To = a };
            b.Angle.At = a; b.Out.At = 5.3f;
            Transform seat = Slipway.Joint(body, "Shoulder seat", Slipway.Polar(a, 3.3f, 0.1f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            Slipway.Works("Cylinderical_CoreShort", 0.5f).Fill(1.7f, 1.7f, 0.9f).Put(seat, Vector3.zero, Fitter.Back);
            for (int s = -1; s <= 1; s += 2) Slipway.Of("SpaceExcalibur_Armor_01", trim).Fill(0.3f, 0.8f, 1.8f).Mirror(s < 0).Put(seat, new Vector3(s * 0.95f, 0.1f, 0.1f), Fitter.Back);
            Kitbash.Join(seat);
            Transform upper = Slipway.Joint(body, "Upper arm", Slipway.Polar(a, 3.4f, -0.55f)), lower = Slipway.Joint(upper, "Forearm", new Vector3(0f, 0f, 1.9f)), hand = Slipway.Joint(lower, "Wrist", new Vector3(0f, 0f, 1.9f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(1.1f, 1.3f, 1.1f).Put(upper);
            Slipway.Of("MeteorMantis_Arm", hull).Fill(0.95f, 1.2f, 2.1f).Put(upper, new Vector3(0f, 0f, 0.95f));
            for (int s = -1; s <= 1; s += 2) Slipway.Of("SpaceExcalibur_Armor_02", trim).Fill(0.26f, 0.95f, 1.5f).Mirror(s < 0).Put(upper, new Vector3(s * 0.52f, 0.08f, 0.95f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.95f, 1.1f, 0.95f).Put(lower);
            Slipway.Of("StriderOx_Arm", hull).Fill(0.75f, 0.95f, 1.9f).Put(lower, new Vector3(0f, 0f, 0.95f));
            Slipway.Works("SpaceSphinx_PipeSec", 0.5f).Fill(0.24f, 0.4f, 1.3f).Put(lower, new Vector3(0.4f, 0.3f, 0.95f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.7f, 0.85f, 0.7f).Put(hand);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            b.Arm = Bones.Arm(upper, lower, hand, 1.3f, 0.75f);
            b.Arm.Elbow = Vector3.back;
            Slipway.Ram(Bones, upper, new Vector3(0f, 0.58f, 0.4f), lower, new Vector3(0f, 0.5f, 0.7f), 0.13f, dark, steel);

            b.Cradle = Slipway.Joint(hand, "Cradle");
            Transform mount = Slipway.Joint(b.Cradle, "Mount"), barrels = Slipway.Joint(mount, "Barrels", new Vector3(0f, 0f, 0.4f));
            Slipway.Works("CraizanStar_TurretBase", 0.5f).Fill(1.2f, 0.9f, 1f).Put(mount, new Vector3(0f, -0.1f, 0.1f));
            Kitbash.Join(mount, barrels);
            for (int k = -1; k <= 1; k++)
                Slipway.Bit(barrels, "Barrel", Slipway.Turned("citadel barrel", 10, 0f, 0f, 0f, 0.2f, 0.7f, 0.19f, 0.74f, 0.13f, 2.1f, 0.11f, 2.12f, 0.2f, 2.5f, 0.2f, 2.5f, 0.09f, 2.1f, 0f), steel, new Vector3(k * 0.44f, k == 0 ? 0.16f : -0.06f, 0f));
            Slipway.Bit(barrels, "Mantlet", Foundry.Hull("citadel mantlet", Slipway.Rib(0f, 1.6f, 0.8f, 0.2f), Slipway.Rib(0.6f, 1.36f, 0.6f, 0.2f)), trim);
            Kitbash.Join(barrels);
            b.Muzzle = Slipway.Joint(barrels, "Muzzle", new Vector3(0f, 0f, 2.7f));
            b.Gun = Bones.Gun(mount, barrels, 55f, 55f, 55f, 150f);

            b.Part = WeakPoint("Battery" + i, a, 0.38f, 18, Alarm, 0.95f, -1.4f, 1.35f);
            Ride(b.Part, b.Cradle);
            Transform shell = Slipway.Joint(b.Part.T, "House");
            Slipway.Bit(shell, "Shell", Foundry.Hull("citadel house", Slipway.Rib(-1.3f, 1.2f, 0.8f, 0.24f), Slipway.Rib(-0.7f, 2f, 1.3f, 0.36f), Slipway.Rib(0.2f, 2.1f, 1.3f, 0.36f), Slipway.Rib(0.45f, 1.8f, 1f, 0.3f)), hull);
            Slipway.Of("CraizanStar_Armor1", trim).Fill(2.3f, 0.45f, 1.7f).Put(shell, new Vector3(0f, 0.68f, -0.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                Slipway.Of("SpaceExcalibur_Armor_02", trim).Fill(0.26f, 1f, 1.5f).Mirror(s < 0).Put(shell, new Vector3(s * 1.1f, 0f, -0.35f));
                Slipway.Works("SpaceExcalibur_Ammunition", 0.45f).Fill(0.5f, 0.6f, 0.8f).Put(shell, new Vector3(s * 0.7f, -0.62f, -0.5f));
                Lamp(b.Part.T, Foundry.Hull("citadel eye", Slipway.Rib(0.4f, 0.24f, 0.62f, 0.06f), Slipway.Rib(0.62f, 0.16f, 0.46f, 0.05f)), new Vector3(s * 0.86f, 0.05f, 0f));
            }
            Kitbash.Join(shell);
            Lamp(b.Part.T, Foundry.Hull("citadel brow lamp", Slipway.Rib(0.36f, 1.5f, 0.16f, 0.04f), Slipway.Rib(0.6f, 1.3f, 0.1f, 0.03f)), new Vector3(0f, 0.56f, 0f));
        }

        // ---------------------------------------------------------------- the fight

        protected override void OnPartDestroyed(Part p)
        {
            foreach (Battery b in guns)
            {
                if (b.Part != p) continue;
                b.Gone = true;
                Bones.Shed(b.Cradle, new Vector3(b.Cradle.position.x, b.Cradle.position.y, 0f).normalized * 3f + Vector3.back * 1.5f);
            }
            station = 0f;
            if (AnyPartAlive) return;
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.8f);
            Juice.I.Shake(0.6f);
            Juice.I.Flash(Alarm, 0.3f);
        }

        IEnumerator Salvo(int count, float every, float speed)
        {
            Part p = RandomLivePart();
            Battery b = p == null ? null : Array.Find(guns, g => g.Part == p);
            if (b == null) yield break;
            b.Firing = 0.5f + count * every + 0.2f;
            yield return Wait(0.5f);
            for (int i = 0; i < count && !b.Gone; i++)
            {
                if (PlayerReady) G.Shots.FireEnemy(b.Muzzle.position, G.Player.Angle, speed, 1.1f);
                b.Gun.Fire(0.45f);
                b.Arm.Kick(new Vector3(0f, 0f, 2.8f));
                Effects.I.Muzzle(b.Muzzle.position, Alarm, 1.1f);
                AudioHub.I.Play(Sfx.Hit, 0.35f, 0.9f);
                yield return Wait(every);
            }
        }

        float LeafAngle(int i) => (i + 0.5f) * Tunnel.TwoPi / Leaves + crownAt.At;

        /// <summary>The petals crack open but for those over the gap, and the reactor breathes out between them.</summary>
        IEnumerator Volley(int count, float gapDegrees, float speed)
        {
            float safe = Random.value * Tunnel.TwoPi, gap = gapDegrees * Mathf.Deg2Rad * 0.5f;
            AudioHub.I.Play(Sfx.Back, 0.7f, 0.6f);
            for (int i = 0; i < Leaves; i++) if (Mathf.Abs(Tunnel.Delta(safe, LeafAngle(i))) > gap + 0.1f) crack[i] = 1f;
            yield return Wait(0.7f);
            for (int i = 0; i < count; i++)
            {
                float a = safe + gap + (Tunnel.TwoPi - gap * 2f) * (i + 0.5f) / count;
                G.Shots.FireEnemy(BodyPos + Slipway.Polar(a, 2.3f, -1.7f), a, speed, 1.2f);
            }
            Effects.I.Muzzle(reactor.position + Vector3.back * 1.5f, White, 2f);
            frame.Kick(new Vector3(0f, 0f, 2.2f), Vector3.zero);
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
            yield return Wait(0.2f);
        }

        /// <summary>The crown turns an eighth, the way the spiral will go; it cracks, and the spiral comes out, the other way from the last.</summary>
        IEnumerator Spiral(int shots, float step, float every, float speed)
        {
            twist = -twist;
            crownTo += twist * Mathf.PI * 0.5f;
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.5f);
            yield return Wait(0.6f);
            venting = true;
            yield return Wait(0.25f);
            float a = PlayerReady ? G.Player.Angle + Mathf.PI * 0.6f : 0f;
            for (int i = 0; i < shots; i++, a += step * twist)
            {
                G.Shots.FireEnemy(BodyPos + Slipway.Polar(a, 0.9f, -2f), a, speed, 1f);
                if (i % 4 == 0) Effects.I.Muzzle(reactor.position + Vector3.back * 1.6f, White, 1.1f);
                yield return Wait(every);
            }
            venting = false;
        }

        protected override IEnumerator Round()
        {
            if (AnyPartAlive)
            {
                yield return Salvo(4, 0.15f, 19f);
                yield return Wait(0.4f);
                yield return Volley(14, 60f, 13f);
                yield return Wait(0.5f);
                yield return Spiral(14, 0.45f, 0.08f, 14f);
                yield return Wait(0.5f);
                yield return Salvo(3, 0.2f, 21f);
                yield return Wait(0.6f);
                yield break;
            }
            // Shut, she vents what she can through the cracks.
            yield return Spiral(20, 0.31f, 0.07f, 15f);
            yield return Wait(0.4f);
            yield return Volley(18, 50f, 14f);
            yield return Wait(0.5f);

            // The seams go red and the siren sounds, and then the crown has to open.
            warning = true;
            twist = -twist;
            crownTo += twist * Mathf.PI * 0.25f;
            AudioHub.I.Play(Sfx.Warning, 0.6f, 1.3f);
            yield return Wait(1f);
            warning = false;
            wide = true;
            yield return Wait(0.35f);
            float start = PlayerReady ? G.Player.Angle + Mathf.PI * 0.8f : 0f;
            beam = SweptBeam.Create(G.HazardRoot, () => reactor.position + Vector3.back * 0.6f, start, 0.95f * twist, 1f, 2.6f, 0.14f, White);
            G.AddHazard(beam);
            yield return Wait(3.7f);
            yield return AimedBurst(() => reactor.position + Vector3.back, 5, 0.12f, 22f);
            yield return Wait(0.4f);
            wide = false;
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
            yield return Wait(0.8f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            bool fight = State == St.Fight, burning = beam != null && !beam.Dead && beam.Burning;
            crownAt.Tick(crownTo, 0.9f, 0.85f, dt);
            crown.localRotation = Quaternion.Euler(0f, 0f, crownAt.At * Mathf.Rad2Deg);
            open = 0f;
            for (int i = 0; i < Leaves; i++)
            {
                crack[i] -= dt;
                leaves[i].Aim = dying || wide && !AnyPartAlive ? 104f : crack[i] > 0f ? 40f : venting ? 30f : warning ? 6f : 0f;
                open += leaves[i].Angle / Leaves;
                bool red = warning && Mathf.Repeat(FightTime * 6f, 1f) < 0.6f || wide;
                seams[i].sharedMaterial = red ? alarmLit : seamIdle;
            }
            CoreOpen = fight && wide && !AnyPartAlive && open > 55f;
            glare.localScale = Vector3.one * Mathf.Max(0.01f, Mathf.Clamp01(open / 100f) * (burning ? 6.4f : 4.6f));
            // The reactor turns over in its cage, quicker as it is let out.
            reactor.localRotation = Quaternion.Euler(0f, 0f, FightTime * 30f);
            frame.Shift = burning ? new Vector3(0f, 0f, 0.5f) : Vector3.zero;
            if (!dying) frame.Lean = burning ? new Vector3(-Mathf.Sin(beam.Angle), Mathf.Cos(beam.Angle), 0f) * 2.5f : new Vector3(warning ? 3f : 0f, 0f, 0f);

            // The alarms run down the decks.
            for (int d = 0; d < Decks; d++)
            {
                bool lit = fight && d < decksLit && Mathf.Repeat(FightTime * (AnyPartAlive ? 0.8f : 1.7f) - d * 0.2f, 1f) < 0.4f || dying && d >= Decks - decksLit;
                foreach (MeshRenderer m in alarms[d]) m.sharedMaterial = lit ? alarmLit : alarmDark;
            }

            // Every so often the arms take new stations, one after another, and hold them.
            station -= dt;
            if (station <= 0f && fight)
            {
                station = 2.8f;
                float way = Random.value < 0.5f ? -1f : 1f;
                for (int i = 0; i < Guns; i++) guns[i].To = guns[i].Rest + way * (i % 2 == 0 ? 1f : -0.55f) * Random.Range(0.2f, 0.4f);
            }
            for (int i = 0; i < Guns; i++)
            {
                Battery b = guns[i];
                b.Firing -= dt;
                bool on = b.Firing > 0f && !b.Gone;
                b.Angle.Tick(b.Gone ? b.Rest : b.To, 0.75f - 0.05f * i, 0.85f, dt);
                b.Out.Tick(b.Gone ? 4.2f : on ? 6f : 5.4f, 1.4f, 0.8f, dt);
                b.Arm.Reach = Slipway.Polar(b.Angle.At, b.Out.At, b.Gone ? -3f : on ? -2.7f : -1.9f);
                if (b.Gone) continue;
                b.Cradle.rotation = Quaternion.LookRotation(Vector3.back, Slipway.Polar(b.Angle.At, 1f));
                if (PlayerReady && fight) b.Gun.Track(G.Player.Position); else b.Gun.Rest();
            }
        }

        /// <summary>Her alarms go off a deck at a time from the tower down. At the bottom the cells open and the prisoners walk out; their
        /// block lets go of the keel, and she burns out above them.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (beam != null) beam.Remove();
            wide = warning = venting = false;
            Bones.Jolt(1.8f);
            frame.Lean = new Vector3(4f, 0f, -2f);
            for (int d = 0; d < Decks; d++)
            {
                foreach (MeshRenderer m in alarms[d]) Vfx.I.Fireball(m.transform.position, 0.8f, Alarm);
                decksLit = Decks - 1 - d;
                AudioHub.I.Play(Sfx.Boom, 0.7f, 1f - 0.08f * d);
                Juice.I.Shake(0.25f);
                yield return Wait(0.34f);
            }
            for (int k = 0; k < Doors; k++) { doors[k].Aim = 92f; yield return Wait(0.09f); }
            AudioHub.I.Play(Sfx.Back, 0.6f, 0.8f);
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                foreach (Prisoner p in prisoners)
                {
                    float k = Mathf.Clamp01((t - p.Late) / 1.2f);
                    if (k <= 0f) continue;
                    if (!p.T.gameObject.activeSelf) p.T.gameObject.SetActive(true);
                    p.T.localPosition = Vector3.Lerp(p.From, p.To, k) + Vector3.up * (0.03f * Mathf.Abs(Mathf.Sin(k * 14f)));
                    p.T.localRotation = Quaternion.Euler(0f, 0f, k < 1f ? 4f * Mathf.Sin(k * 14f) : 0f);
                }
                yield return null;
            }
            // Out of the boss's own body, so that the blast doesn't take them.
            cells.SetParent(transform.parent, true);
            cells.gameObject.AddComponent<Adrift>();
            Effects.I.Sparks(cells.position + Vector3.up * 0.8f, Lamplight, 8);
            yield return Wait(0.5f);
            Juice.I.Flash(Color.white, 0.8f);
            Blast(8f);
        }

        void OnDestroy() => Destroy(glow);

        /// <summary>The cell block once it is loose: it sinks clear, steady, with everyone on it, and is gone in the distance.</summary>
        sealed class Adrift : MonoBehaviour
        {
            float t;
            void Update()
            {
                t += Time.deltaTime;
                transform.position += new Vector3(0f, -1.1f, 1.5f) * (Mathf.Min(1f, t) * Time.deltaTime * (1f + t * t));
                if (t > 5f) Destroy(gameObject);
            }
            void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
        }
    }
}
