using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 53 (RSG-T27, rebuilt in RSG-T204): THE WARDEN, a containment mech hung from a rail in the roof of the hall. Four long jointed
    /// arms carry turret pods, each covering its own quarter of the ring. With all four gone the two armour doors on its chest have to open,
    /// and behind them is the beam emitter. It dies from the feet up, and the emitter goes out last.
    /// </summary>
    public sealed class FacilityBoss : KitBoss
    {
        static readonly Color Red = new Color(1f, 0.2f, 0.11f), Amber = new Color(1f, 0.66f, 0.2f);
        const int Arms = 4, Ports = 16;
        const float Bone = 4.7f, PortOut = 2.25f;

        sealed class Arm
        {
            public Part Part;
            public Skeleton.Limb Limb;
            public Skeleton.Turret Gun;
            public Transform Cradle, Muzzle, Drum;
            public Vector3 Shoulder;
            public float Quarter, At, To, Wait, Firing;
            public bool Gone;
        }

        readonly Arm[] arms = new Arm[Arms];
        readonly Skeleton.Hinge[] doors = new Skeleton.Hinge[2], lamps = new Skeleton.Hinge[2];
        readonly MeshRenderer[] ports = new MeshRenderer[Ports];
        readonly Transform[] beacons = new Transform[2];
        SweptBeam beam;
        Skeleton.Float frame;
        Transform body, seat, last, coil, backlight, wash;
        Material shell, plate, steel, dark, hazard, portLit, portDark, washMat;
        float charge, alarm;

        public override float Z => 15f;
        protected override float Uptime => 0.52f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3f;
            shell = Skins.Of(Surface.Plate, new Color(0.46f, 0.49f, 0.53f), 1.9f, 0.04f);
            plate = Skins.Of(Surface.Plate, new Color(0.27f, 0.31f, 0.37f), 1.6f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.42f, 0.44f, 0.48f), 0.9f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.12f, 0.13f, 0.155f), 1.2f, 0.03f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.7f, 0.5f, 0.16f), 1.4f, 0.03f);
            portLit = Look.Glow(Amber, 2.4f); portDark = Look.Lit(new Color(0.05f, 0.05f, 0.06f));
            backlight = Around.Backlight(NewNode("Light"), new Color(0.45f, 0.62f, 0.8f), 0.42f, R * 4.4f);
            washMat = Look.Halo(Red, 0.3f);
            wash = MeshKit.Child(NewNode("Alarm"), "Wash", Look.HaloCard, washMat, new Vector3(0f, 0f, 6f), Vector3.zero, 1f).transform;

            BuildRail();
            body = NewNode("Mech");
            // A blunt armoured hull stood in the hall: her visor is its head, her cargo door its chest.
            Transform hull = Slipway.Warship(body, "GalacticLeopard", 15, 23f, new Vector3(7.4f, 10f, 23f), new Color(3.7f, 3.9f, 4.2f), shell, plate);
            hull.localPosition = new Vector3(0f, 0.7f, 10f);
            BuildChest();
            frame = Bones.Hang(body, 0.6f, 0.7f);
            frame.Breath = 0.06f; frame.Roll = 0.5f;
            for (int i = 0; i < 2; i++) doors[i] = BuildDoor(i == 0 ? -1f : 1f);
            for (int i = 0; i < Arms; i++) BuildArm(i);
            BuildHead();
        }

        /// <summary>Two girders along the roof, and the trolley that grips them.</summary>
        void BuildRail()
        {
            Transform t = NewNode("Rail");
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 6; k++) Slipway.Works("Hangars_Beam", 0.42f).Fill(0.9f, 1.1f, 7f).Put(t, new Vector3(s * 1.9f, 8.6f, -4f + k * 7f));
                Slipway.Bit(t, "Track", Foundry.Hull("warden track", Slipway.Rib(-8f, 0.5f, 0.35f, 0.06f), Slipway.Rib(36f, 0.5f, 0.35f, 0.06f)), hazard, new Vector3(s * 1.9f, 7.95f, 0f));
                for (int k = 0; k < 2; k++)
                {
                    Vector3 at = new Vector3(s * 1.9f, 7.5f, 1.2f + k * 3.4f);
                    Slipway.Works("Bridge_TurretLock", 0.5f).Fill(1.3f, 1f, 1.3f).Put(t, at, new Vector3(180f, 0f, 0f));
                    Slipway.Bit(t, "Wheel", Slipway.Turned("warden wheel", 14, -0.16f, 0f, -0.16f, 0.4f, -0.08f, 0.5f, 0.08f, 0.5f, 0.16f, 0.4f, 0.16f, 0f), steel, at + new Vector3(s * 0.62f, 0.55f, 0f), new Vector3(0f, 90f, 0f));
                    Slipway.Bit(t, "Hanger", Slipway.Turned("warden hanger", 10, 0f, 0f, 0f, 0.34f, 0.9f, 0.34f, 0.95f, 0.22f, 2.6f, 0.22f, 2.6f, 0f), steel, at + new Vector3(0f, -0.2f, 0f), new Vector3(90f, 0f, 0f));
                }
            }
            Slipway.Bit(t, "Trolley", Foundry.Hull("warden trolley", Slipway.Rib(0f, 4.6f, 0.6f, 0.2f), Slipway.Rib(5.8f, 4.6f, 0.6f, 0.2f)), plate, new Vector3(0f, 6.9f, 0f));
            Kitbash.Join(t);
        }

        /// <summary>The emitter's housing and its ports, the shoulder yokes, and the hips it was never given legs for.</summary>
        void BuildChest()
        {
            Transform t = Slipway.Joint(body, "Chest");
            Slipway.Bit(t, "Housing", Slipway.Turned("warden housing", 28, 0.6f, 1.2f, -1.7f, 1.42f, -2.3f, 1.62f, -2.45f, 1.8f, -2.4f, 2.45f, -2f, 2.7f, 0.4f, 2.9f), plate);
            Slipway.Bit(t, "Striping", Slipway.Turned("warden striping", 28, -2.5f, 1.82f, -2.52f, 1.9f, -2.52f, 2.02f, -2.44f, 2.06f), hazard);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Tunnel.TwoPi / 6f;
                Slipway.Works("Bridge_TurretLock", 0.46f).Fill(0.8f, 0.55f, 0.8f).Put(t, Slipway.Polar(a, 2.75f, -1.7f), new Vector3(0f, 180f, a * Mathf.Rad2Deg - 90f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Slipway.Bit(t, "Yoke", Foundry.Hull("warden yoke", Slipway.Rib(-0.9f, 2f, 1.6f, 0.4f), Slipway.Rib(0.4f, 2.8f, 2f, 0.5f), Slipway.Rib(2.6f, 2.4f, 1.8f, 0.4f)), shell, new Vector3(s * 3.4f, 2.6f, 0f), new Vector3(0f, 0f, s * 16f));
                Slipway.Bit(t, "Low yoke", Foundry.Hull("warden low yoke", Slipway.Rib(-0.7f, 1.6f, 1.2f, 0.3f), Slipway.Rib(0.4f, 2.4f, 1.6f, 0.4f), Slipway.Rib(2.4f, 2f, 1.4f, 0.3f)), plate, new Vector3(s * 3f, -2.2f, 0f), new Vector3(0f, 0f, s * -24f));
                Slipway.Of("SpaceExcalibur_Armor_02", shell).Fill(0.6f, 3.4f, 3f).Mirror(s < 0).Put(t, new Vector3(s * 3.25f, 0.2f, 0.2f));
                Slipway.Works("HyperFalcon_Vents", 0.36f).Fill(1.2f, 0.4f, 1f).Put(t, new Vector3(s * 1.9f, 3.5f, -1.3f), new Vector3(70f, 0f, 0f));
                // Its power comes down from the roof.
                for (int k = 0; k < 2; k++) Slipway.Bit(t, "Hose", Foundry.Rod("warden hose" + s + k, 7, 0.17f, 0.17f, new Vector3(s * (1.2f + k * 0.5f), 7f, 3.6f), new Vector3(s * (3.6f + k * 0.6f), 5.6f, 3.2f), new Vector3(s * (4.4f + k * 0.5f), 3.8f, 2f), new Vector3(s * (3.6f + k * 0.4f), 2.6f, 1f)), k == 0 ? dark : steel);
                Slipway.Works("StarSparrow_Thruster", 0.38f).Fill(1.3f, 1.3f, 1.8f).Put(t, new Vector3(s * 1.5f, -5f, 1.6f), new Vector3(90f, 0f, 0f));
            }
            Slipway.Bit(t, "Hips", Foundry.Hull("warden hips", Slipway.Rib(-0.6f, 3f, 1.2f, 0.4f), Slipway.Rib(1f, 4.4f, 1.6f, 0.5f), Slipway.Rib(3f, 3.4f, 1.2f, 0.4f)), plate, new Vector3(0f, -4.4f, 0f));
            Kitbash.Join(t);
            for (int i = 0; i < Ports; i++)
            {
                Transform p = Slipway.Joint(body, "Port", Slipway.Polar(i * Tunnel.TwoPi / Ports, PortOut, -2.5f), Fitter.Back);
                Slipway.Bit(p, "Shroud", Slipway.Turned("warden chest port", 8, -0.1f, 0.2f, 0.16f, 0.19f, 0.16f, 0.14f, 0f, 0.12f, 0f, 0f), dark);
                ports[i] = Slipway.Bit(p, "Port light", Slipway.Turned("warden chest port light", 8, 0.02f, 0f, 0.02f, 0.12f, 0.1f, 0.09f, 0.12f, 0f), portDark).GetComponent<MeshRenderer>();
            }
            seat = Slipway.Joint(body, "Emitter", new Vector3(0f, 0f, -1.9f));
            Slipway.Bit(seat, "Barrel", Slipway.Turned("warden emitter", 20, 1.4f, 0.4f, 0.2f, 0.72f, -0.2f, 0.86f, -0.3f, 1f, -0.2f, 1.16f, 0.6f, 1.2f, 1.6f, 1f), steel);
            coil = Slipway.Joint(seat, "Coil");
            for (int i = 0; i < 6; i++)
            {
                float a = i * Tunnel.TwoPi / 6f;
                Slipway.Bit(coil, "Winding", Foundry.Rod("warden winding" + i, 6, 0.13f, 0.09f, Slipway.Polar(a, 1.28f, 0.7f), Slipway.Polar(a, 1.3f, 0f), Slipway.Polar(a + 0.12f, 1.05f, -0.42f)), i % 2 == 0 ? dark : hazard);
            }
            Kitbash.Join(coil);
            Heart("Emitter", 160, Red, 0.7f);
            Ride(Core, seat);
            Lamp(Core.T, Slipway.Turned("warden lens rim", 20, -0.32f, 0.88f, -0.36f, 0.94f, -0.34f, 1f, -0.3f, 0.98f), Vector3.zero);
            // The same light again, for when it is dying: the last one to go out.
            last = Slipway.Bit(seat, "Last light", MeshKit.Ico(0.72f, 2), Look.Glow(Red, 2.6f));
            last.gameObject.SetActive(false);
        }

        /// <summary>One of the chest's two doors: thick curved armour hinged down its outer edge.</summary>
        Skeleton.Hinge BuildDoor(float s)
        {
            Transform t = Slipway.Joint(body, "Door", new Vector3(s * 1.95f, 0f, -2.5f));
            Vector3 At(float u, float v, float lift)
            {
                float y = (v * 2f - 1f) * 1.8f, w = Mathf.Sqrt(Mathf.Max(0.05f, 1f - y * y / 5.2f)) * 1.93f;
                return new Vector3(-s * u * w, y, -0.55f * Mathf.Sin(u * Mathf.PI * 0.5f) - lift);
            }
            Slipway.Bit(t, "Armour", Foundry.Sheet("warden door" + s, 6, 6, (u, v) => At(s > 0f ? u : 1f - u, v, 0f), (u, v) => 0.28f), shell);
            Slipway.Bit(t, "Outer armour", Foundry.Sheet("warden door outer" + s, 4, 4, (u, v) => At(0.12f + 0.6f * (s > 0f ? u : 1f - u), 0.2f + 0.6f * v, 0.2f), (u, v) => 0.16f), plate);
            for (int k = -1; k <= 1; k++) Slipway.Bit(t, "Hinge", Slipway.Turned("warden hinge", 10, -0.3f, 0f, -0.3f, 0.22f, 0.3f, 0.22f, 0.3f, 0f), steel, new Vector3(0f, k * 1.2f, 0f), new Vector3(90f, 0f, 0f));
            for (int k = -1; k <= 1; k += 2) Slipway.Bit(t, "Brace", Foundry.Rod("warden brace" + s + k, 6, 0.11f, 0.08f, new Vector3(-s * 0.1f, k * 1.1f, -0.2f), new Vector3(-s * 0.9f, k * 0.8f, -0.62f), new Vector3(-s * 1.7f, k * 0.35f, -0.7f)), steel);
            Kitbash.Join(t);
            return Bones.Bend(t, Vector3.up * -s, -1f, 118f, 1.1f, 0.6f);
        }

        void BuildArm(int i)
        {
            float quarter = Mathf.PI * 0.25f + i * Mathf.PI * 0.5f, s = Mathf.Sign(Mathf.Cos(quarter));
            bool upper = Mathf.Sin(quarter) > 0f;
            var a = arms[i] = new Arm { Quarter = quarter, At = quarter, To = quarter, Shoulder = new Vector3(s * (upper ? 4.5f : 4f), upper ? 3f : -2.8f, 0.2f) };
            Transform t = Slipway.Joint(body, "Arm", a.Shoulder), fore = Slipway.Joint(t, "Forearm", new Vector3(0f, 0f, Bone)), hand = Slipway.Joint(fore, "Wrist", new Vector3(0f, 0f, Bone));
            Slipway.Of("Cylinderical_Joint", steel).Fill(1.7f, 1.9f, 1.7f).Put(t);
            Slipway.Of("CraizanStar_Armor2", shell).Fill(2.3f, 0.7f, 2.4f).Put(t, new Vector3(0f, 0.95f, 0.5f));
            Slipway.Bit(t, "Bone", Foundry.Hull("warden upper arm", Slipway.Rib(0.4f, 0.8f, 1f, 0.2f), Slipway.Rib(1.8f, 1.05f, 1.3f, 0.3f), Slipway.Rib(4.1f, 0.7f, 0.85f, 0.2f)), plate);
            for (int k = -1; k <= 1; k += 2) Slipway.Of("SpaceExcalibur_Armor_02", shell).Fill(0.28f, 1.2f, 2.6f).Mirror(k < 0).Put(t, new Vector3(k * 0.62f, 0.1f, 2.2f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(1.15f, 1.5f, 1.15f).Put(fore);
            Slipway.Of("StriderOx_Arm", shell).Fill(0.95f, 1.1f, 3.6f).Put(fore, new Vector3(0f, 0f, 2f));
            Slipway.Bit(fore, "Bone", Foundry.Hull("warden forearm", Slipway.Rib(0.4f, 0.7f, 0.8f, 0.2f), Slipway.Rib(2f, 0.72f, 0.95f, 0.22f), Slipway.Rib(4.3f, 0.5f, 0.55f, 0.14f)), dark);
            Slipway.Works("VoidWhale_Parts_Pipe", 0.42f).Fill(0.16f, 3.2f, 0.16f).Put(fore, new Vector3(0.44f, 0.36f, 2.1f), new Vector3(90f, 0f, 0f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.8f, 0.95f, 0.8f).Put(hand);
            Kitbash.Join(fore, hand);
            Kitbash.Join(t, fore);
            a.Limb = Bones.Arm(t, fore, hand, 1.9f, 0.85f);
            a.Limb.Elbow = new Vector3(s * 0.9f, upper ? 0.75f : -0.55f, 0.5f);
            for (int k = -1; k <= 1; k += 2) Slipway.Ram(Bones, t, new Vector3(k * 0.42f, 0.6f, 1.9f), fore, new Vector3(k * 0.36f, 0.5f, 1.5f), 0.12f, dark, steel);

            a.Cradle = Slipway.Joint(hand, "Cradle");
            Transform mount = Slipway.Joint(a.Cradle, "Mount"), guns = Slipway.Joint(mount, "Guns", new Vector3(0f, 0f, 0.3f));
            Slipway.Works("CraizanStar_TurretBase", 0.44f).Fill(1.7f, 1.3f, 1.3f).Put(mount);
            Slipway.Bit(guns, "Breech", Foundry.Hull("warden pod breech", Slipway.Rib(-0.7f, 1f, 0.9f, 0.24f), Slipway.Rib(0.1f, 1.3f, 1.1f, 0.3f), Slipway.Rib(0.9f, 1f, 0.8f, 0.24f)), shell);
            a.Drum = Slipway.Joint(guns, "Barrels");
            for (int k = 0; k < 3; k++) Slipway.Bit(a.Drum, "Barrel", Slipway.Turned("warden pod barrel", 9, 0.8f, 0f, 0.8f, 0.17f, 1.7f, 0.15f, 1.74f, 0.1f, 2.9f, 0.09f, 2.92f, 0.16f, 3.2f, 0.16f, 3.2f, 0.06f, 2.9f, 0f), steel, Slipway.Polar(k * Tunnel.TwoPi / 3f + 0.5f, 0.26f));
            Slipway.Bit(a.Drum, "Clamp", Slipway.Turned("warden pod clamp", 12, 2f, 0f, 2f, 0.42f, 2.2f, 0.42f, 2.2f, 0f), dark);
            Kitbash.Join(a.Drum);
            Kitbash.Join(guns, a.Drum);
            Kitbash.Join(mount, guns);
            a.Muzzle = Slipway.Joint(guns, "Muzzle", new Vector3(0f, 0f, 3.3f));
            a.Gun = Bones.Gun(mount, guns, 55f, 55f, 55f, 190f);

            a.Part = WeakPoint("Pod" + i, quarter, 0.36f, 36, Red, 1f, -2.6f, 1.3f);
            Ride(a.Part, a.Cradle);
            Transform pod = Slipway.Joint(a.Part.T, "Pod");
            for (int k = -1; k <= 1; k += 2)
            {
                Slipway.Bit(pod, "Cheek", Foundry.Hull("warden pod cheek", Slipway.Rib(-1f, 0.4f, 1.1f, 0.12f), Slipway.Rib(0f, 0.5f, 1.7f, 0.16f), Slipway.Rib(1f, 0.34f, 1.2f, 0.12f)), shell, new Vector3(k * 1.05f, 0f, 0f));
                Slipway.Bit(pod, "Stripe", Foundry.Hull("warden pod stripe", Slipway.Rib(-0.3f, 0.54f, 1.5f, 0.14f), Slipway.Rib(0.1f, 0.54f, 1.72f, 0.16f)), hazard, new Vector3(k * 1.06f, 0f, 0f));
                Lamp(a.Part.T, Slipway.Turned("warden pod lens", 12, 0.96f, 0f, 0.96f, 0.3f, 1.12f, 0.24f, 1.18f, 0f), new Vector3(k * 1.05f, 0f, 0f));
            }
            Kitbash.Join(pod);
        }

        /// <summary>A rotating alarm lamp at either side of its brow, and searchlight brackets that look about.</summary>
        void BuildHead()
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2f - 1f;
                Transform t = Slipway.Joint(body, "Brow lamp", new Vector3(s * 2.7f, 5.4f, 3.4f), Fitter.Back);
                Slipway.Works("Bridge_TurretNeck", 0.44f).Fill(0.6f, 0.8f, 0.6f).Put(t);
                Slipway.Bit(t, "Can", Slipway.Turned("warden lamp can", 12, -0.3f, 0f, -0.3f, 0.3f, 0.5f, 0.46f, 0.52f, 0.38f, 0.3f, 0.3f, 0.3f, 0f), steel, new Vector3(0f, 0.6f, 0f));
                Kitbash.Join(t);
                lamps[i] = Bones.Bend(t, Vector3.up, -45f, 45f, 0.9f, 0.8f);
                beacons[i] = Slipway.Joint(body, "Beacon", new Vector3(s * 3.4f, 4.5f, 0.2f));
                Slipway.Bit(beacons[i], "Base", Slipway.Turned("warden beacon base", 10, 0f, 0f, 0f, 0.42f, 0.2f, 0.36f, 0.2f, 0f), dark, Vector3.zero, new Vector3(-90f, 0f, 0f));
                Slipway.Bit(beacons[i], "Lamp", MeshKit.Box(new Vector3(0.5f, 0.3f, 0.12f)), Look.Glow(Amber, 2.6f), new Vector3(0f, 0.4f, 0f));
                Slipway.Bit(beacons[i], "Shade", Foundry.Sheet("warden beacon shade", 6, 1, (u, v) => new Vector3(Mathf.Cos(u * Mathf.PI) * 0.34f, 0.2f + v * 0.45f, Mathf.Sin(u * Mathf.PI) * 0.34f), (u, v) => 0.04f), steel);
            }
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            bool shut = AnyPartAlive;
            foreach (Skeleton.Hinge d in doors) d.Aim = shut ? 0f : 112f;
            CoreOpen = !shut && State == St.Fight && doors[0].Angle > 60f;
            // The alarm: the hall goes red and back while it is hunting.
            alarm = Mathf.MoveTowards(alarm, State == St.Fight ? 1f : 0f, dt * 1.5f);
            float beat = Mathf.Repeat(FightTime * (shut ? 0.8f : 1.4f), 1f), glow = alarm * (0.35f + 0.65f * Mathf.Pow(1f - beat, 2f));
            washMat.SetColor("_BaseColor", new Color(Red.r * 0.34f, Red.g * 0.2f, Red.b * 0.2f, 1f) * glow);
            wash.localScale = Vector3.one * Mathf.Max(0.001f, R * 7f * Mathf.Clamp01(1f - (CurrentZ - Z) / 28f));
            foreach (Transform b in beacons) b.localRotation = Quaternion.Euler(0f, FightTime * 260f, 0f);
            coil.Rotate(0f, 0f, dt * Mathf.Lerp(12f, 520f, charge), Space.Self);
            charge = Mathf.MoveTowards(charge, beam != null && beam.Lit ? 1f : 0f, dt * 1.6f);

            float you = PlayerReady ? G.Player.Angle : -Mathf.PI * 0.5f;
            Vector3 toward = Slipway.Polar(beam != null && beam.Lit ? beam.Angle : you, 1f);
            frame.Lean = State == St.Fight ? new Vector3(-toward.y * 2.2f, toward.x * 4f, 0f) : Vector3.zero;
            foreach (Skeleton.Hinge l in lamps) l.Aim = -toward.x * 34f;

            foreach (Arm a in arms)
            {
                a.Firing -= dt;
                bool on = a.Firing > 0f && !a.Gone;
                a.Wait -= dt;
                if (a.Wait <= 0f && !on)
                {
                    // Each covers its own quarter: toward you if you are in it, or it searches, stops, and searches again.
                    float d = Tunnel.Delta(a.Quarter, you);
                    a.To = Mathf.Abs(d) < 0.95f ? Mathf.Clamp(d, -0.55f, 0.55f) : Random.Range(-0.5f, 0.5f);
                    a.Wait = Random.Range(0.9f, 1.9f);
                }
                a.At = a.Quarter + Mathf.MoveTowards(Tunnel.Delta(a.Quarter, a.At), a.To, 0.9f * dt);
                float outward = a.Gone ? 4.8f : on ? 6.3f : 5.8f;
                a.Limb.Reach = a.Gone ? a.Shoulder + new Vector3(Mathf.Sign(a.Shoulder.x) * 1.4f, -5.6f, -2.2f) : Slipway.Polar(a.At, outward, on ? -4f : -3f);
                if (a.Gone) continue;
                a.Cradle.rotation = Quaternion.LookRotation(Vector3.back, Slipway.Polar(a.At, 1f));
                if (PlayerReady && State == St.Fight) a.Gun.Track(G.Player.Position); else a.Gun.Rest();
                if (on) a.Drum.Rotate(0f, 0f, 700f * dt, Space.Self);
            }
        }

        // ---------------------------------------------------------------- the fight

        Arm Any()
        {
            Part p = RandomLivePart();
            return p == null ? null : System.Array.Find(arms, a => a.Part == p);
        }

        /// <summary>One arm runs its pod forward, the barrels spin up, and it fires.</summary>
        IEnumerator Snipe(Arm a, int count, float every, float speed)
        {
            if (a == null) yield break;
            a.Firing = 0.4f + count * every + 0.2f;
            yield return Wait(0.4f);
            for (int i = 0; i < count && !a.Gone; i++)
            {
                if (PlayerReady) Shoot(a, G.Player.Angle, speed);
                yield return Wait(every);
            }
        }

        void Shoot(Arm a, float angle, float speed)
        {
            G.Shots.FireEnemy(a.Muzzle.position, angle, speed, 1.1f);
            a.Gun.Fire(0.3f);
            a.Limb.Kick(new Vector3(0f, 0f, 2f));
            Effects.I.Muzzle(a.Muzzle.position, Amber, 0.9f);
            AudioHub.I.Play(Sfx.Hit, 0.3f, 1.2f);
        }

        /// <summary>The ports round the chest light, all but the ones over the gap, then fire together.</summary>
        IEnumerator Volley(int count, float gapDegrees, float speed)
        {
            float safe = Random.value * Tunnel.TwoPi, gap = gapDegrees * Mathf.Deg2Rad * 0.5f;
            for (int i = 0; i < Ports; i++) ports[i].sharedMaterial = Mathf.Abs(Tunnel.Delta(safe, i * Tunnel.TwoPi / Ports)) > gap ? portLit : portDark;
            AudioHub.I.Play(Sfx.Flick, 0.6f, 0.7f);
            yield return Wait(0.65f);
            for (int i = 0; i < count; i++)
            {
                float a = safe + gap + (Tunnel.TwoPi - gap * 2f) * (i + 0.5f) / count;
                G.Shots.FireEnemy(BodyPos + Slipway.Polar(a, PortOut, -2.8f), a, speed, 1.2f);
            }
            foreach (MeshRenderer m in ports) { if (m.sharedMaterial == portLit) Effects.I.Muzzle(m.transform.position, Amber, 0.6f); m.sharedMaterial = portDark; }
            frame.Kick(new Vector3(0f, 0f, 2.4f), Vector3.zero);
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
            yield return Wait(0.2f);
        }

        protected override IEnumerator Round()
        {
            if (AnyPartAlive)
            {
                for (int k = 0; k < 2; k++)
                {
                    yield return Snipe(Any(), 3, 0.16f, 18f);
                    yield return Wait(0.45f);
                }
                yield return Volley(12, 70f, 13f);
                yield return Wait(0.8f);
                Arm a = Any();
                if (a != null)
                {
                    a.Firing = 1.6f;
                    yield return Wait(0.35f);
                    yield return SpiralStream(10, 0.55f, 0.1f, 14f, () => { Arm b = a.Gone ? Any() : a; return b != null ? b.Muzzle.position : CentrePos; });
                }
                yield return Wait(0.9f);
                yield break;
            }
            while (!CoreOpen) yield return null;
            float start = PlayerReady ? G.Player.Angle + Mathf.PI * 0.8f : 0f;
            beam = SweptBeam.Create(G.HazardRoot, () => seat.position + Vector3.back * 0.6f, start, Random.value < 0.5f ? 1.1f : -1.1f, 1f, 3.2f, 0.15f, Red);
            G.AddHazard(beam);
            yield return Until(beam);
            yield return Wait(0.4f);
            yield return AimedBurst(() => seat.position + Vector3.back, 6, 0.11f, 21f);
            yield return Wait(0.5f);
            yield return Volley(16, 55f, 14f);
            yield return Wait(0.5f);
            yield return SpiralStream(22, 0.3f, 0.06f, 15f, () => seat.position + Vector3.back);
            yield return Wait(0.8f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            foreach (Arm a in arms)
            {
                if (a.Part != p) continue;
                a.Gone = true;
                Vector3 at = a.Cradle.position;
                Bones.Shed(a.Cradle, new Vector3(at.x, at.y, 0f).normalized * 3f + Vector3.back * 2f);
            }
            if (AnyPartAlive) return;
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.8f);
            Juice.I.Shake(0.6f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>The charges in its own frame go off from the hips up, each leaving what it passed dark; the emitter burns on alone, gutters, and goes out.</summary>
        protected override IEnumerator Die()
        {
            if (beam != null && !beam.Dead) beam.Remove();
            foreach (MeshRenderer m in ports) m.sharedMaterial = portDark;
            last.gameObject.SetActive(true);
            Core.T.gameObject.SetActive(false);
            MeshRenderer[] all = body.GetComponentsInChildren<MeshRenderer>();
            MeshRenderer light = last.GetComponent<MeshRenderer>();
            System.Array.Sort(all, (x, y) => x.bounds.center.y.CompareTo(y.bounds.center.y));
            Material dead = Look.Lit(new Color(0.05f, 0.05f, 0.06f));
            const int Charges = 11;
            int gone = 0;
            for (int i = 0; i < Charges; i++)
            {
                float u = i / (Charges - 1f), s = i % 2 == 0 ? -1f : 1f;
                Vector3 at = CentrePos + new Vector3(s * (1.4f + 1.6f * Mathf.Sin(u * Mathf.PI)), Mathf.Lerp(-5.4f, 7f, u), -1f);
                Vfx.I.Fireball(at, 1.7f + 0.5f * u, Amber);
                Effects.I.Sparks(at, Amber, 6);
                AudioHub.I.Play(Sfx.Boom, 0.75f, 0.6f + 0.4f * u);
                Juice.I.Shake(0.3f);
                frame.Kick(new Vector3(s * 0.8f, 0.8f, 1f), new Vector3(4f, 0f, s * 12f));
                for (int upTo = Mathf.CeilToInt(all.Length * (i + 1f) / Charges); gone < upTo; gone++) if (all[gone] != null && all[gone] != light) all[gone].sharedMaterial = dead;
                yield return Wait(0.2f);
            }
            yield return Wait(0.5f);
            for (int i = 0; i < 5; i++) { light.enabled = !light.enabled; AudioHub.I.Play(Sfx.Ping, 0.4f, 0.5f - 0.05f * i); yield return Wait(0.09f + 0.05f * i); }
            light.enabled = false;
            yield return Wait(0.55f);
            Blast(6f);
        }

        void OnDestroy() { Destroy(washMat); }
    }
}
