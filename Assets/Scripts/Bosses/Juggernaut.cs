using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 65, THE UNDERPASS: a land battleship in two hulls (RSG-T137). A blunt armoured tractor tows a siege gun three times its length on one
    /// coupling, and the load is so far over that the frame glows at its joints. When it brakes the back end comes round: the rig folds at the
    /// coupling, the gun drops the spade off its barrel through the ring, and the whole gun hull sweeps right round it like a gate. The
    /// coupling's guards only part while it is bent. In line again, it lays the gun on you and fires.
    /// </summary>
    public sealed class Juggernaut : KitBoss
    {
        static readonly Color Hot = new Color(1f, 0.45f, 0.1f), Sodium = new Color(1f, 0.66f, 0.3f);
        const int Legs = 6, Guards = 6;
        const float Reach = 16.33f, Bore = 1.5f, Slide = 8f;    // down the bore to the ring when it is folded; how high the bore is over the coupling; how far the barrel runs in
        static readonly Vector3 Home_ = new Vector3(-6f, 1.4f, 1.5f);      // where the coupling is at rest, on the boss

        /// <summary>The coupling: bare only while the rig is bent at it.</summary>
        sealed class Bent : Lock
        {
            readonly Juggernaut rig;
            public Bent(Juggernaut rig) { this.rig = rig; }
            public override bool Open(Part p) => rig.bared > 0.6f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => float.NaN;        // anywhere the gun is not
        }

        readonly Skeleton.Hinge[] legs = new Skeleton.Hinge[Legs], shins = new Skeleton.Hinge[Legs], guards = new Skeleton.Hinge[Guards];
        readonly Skeleton.Turret[] flak = new Skeleton.Turret[2];
        readonly Transform[] muzzles = new Transform[2], brakes = new Transform[4], drives = new Transform[2];
        readonly List<MeshRenderer> seams = new List<MeshRenderer>();
        readonly Skeleton.Beat kick = new Skeleton.Beat(0.01f, 0.05f, 0.05f, 0.9f);
        Transform rig, lead, gun, barrel, spade, muzzle, breech, pin, backlight, glare;
        Material armour, dark, rust, steel;
        GunGate gate;
        Vector3 pivot = new Vector3(0f, 0f, 10f);
        Quaternion gunAt = Quaternion.identity, leadAt = Quaternion.identity;
        float bared, folded, run = 1f, braking, load = 0.5f, aimAt, laid;
        bool aiming;
        int fired;

        protected override float Uptime => 0.4f;
        protected override bool HullTurns => false;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        // ---------------------------------------------------------------- the rig

        protected override void Build()
        {
            Body.Radius = 3.4f;
            armour = Smith.Plate(new Color(0.33f, 0.33f, 0.36f), 3f);
            dark = Smith.Plate(new Color(0.14f, 0.14f, 0.17f), 2.2f);
            rust = Smith.Plate(new Color(0.4f, 0.23f, 0.14f), 2.2f);
            steel = Smith.Plate(new Color(0.26f, 0.27f, 0.32f), 1.8f);
            backlight = Around.Backlight(Hull, new Color(1f, 0.6f, 0.3f), 0.36f, R * 4.6f);
            rig = Smith.Node(Hull, "Rig", Home_);
            BuildLead();
            BuildGun();
            BuildCoupling();
            for (int i = 0; i < Legs; i++) BuildLeg(i);
            for (int i = 0; i < 2; i++) BuildFlak(i);
            Rim.Light(gun, new Color(0.7f, 0.78f, 1f), P(-4f, 7f, 8f), 0.8f);
            Rim.Light(lead, new Color(1f, 0.6f, 0.3f), P(4f, 6f, 6f), 0.7f);
            Guard(new Bent(this), Core);
        }

        /// <summary>A line of metal so overloaded that it glows.</summary>
        void Seam(Transform on, Vector3 at, Vector3 size, Vector3 turn = default) => seams.Add(Smith.Bit(on, "Stress", MeshKit.Box(size), Look.Glow(Hot, 1f), at, turn).GetComponent<MeshRenderer>());

        /// <summary>The tractor: a short, blunt wedge of armour. Its nose is along its +z, the coupling at its foot.</summary>
        void BuildLead()
        {
            lead = Smith.Node(rig, "Tractor");
            Transform h = Smith.Node(lead, "Hull", P(0f, 0f, 5.4f));
            if (!Smith.Ship(h, "ForceBadger", 8, Livery.Grey, 8.6f, 1.2f, 0.8f))
            {
                Smith.Bit(h, "Wedge", Foundry.Hull("jugg wedge", Smith.Rib(-4.2f, 5f, 3.2f, 0.8f), Smith.Rib(-1f, 6.4f, 4f, 1.1f), Smith.Rib(3f, 4.6f, 2.8f, 0.8f), Smith.Rib(4.3f, 2.6f, 1.2f, 0.4f)), armour);
                Kitbash.Join(h);
            }
            Transform f = Smith.Node(lead, "Fittings");
            Smith.Bit(f, "Ram", Foundry.Hull("jugg ram", Smith.Rib(0f, 5.4f, 2.4f, 0.6f), Smith.Rib(0.8f, 5.8f, 2.9f, 0.7f), Smith.Rib(1.5f, 4.4f, 1.6f, 0.4f)), dark, P(0f, -0.4f, 9.1f));
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Of("SpaceExcalibur_Armor_02", armour).Fill(0.8f, 2.6f, 5.6f).Mirror(s < 0).Put(f, P(s * 3.1f, 0f, 4.8f));
                Smith.Of("StriderOx_Arm", dark).Fill(1f, 1.1f, 4.4f).Put(f, P(s * 1.7f, -0.8f, 1.6f), P(0f, s * 16f, 0f));
                Transform pod = Smith.Node(f, "Pod", P(s * 2.5f, -1.4f, 2.7f));
                Smith.Of("CraizanStar_Thruster", steel).Fill(1.7f, 1.7f, 4f).Put(pod);
                drives[(s + 1) / 2] = Exhaust.Make(lead, 0.6f, 4f, Hot, P(s * 2.5f, -1.4f, 0.6f), Quaternion.identity);
                for (int e = 0; e < 2; e++) brakes[(s + 1) + e] = Exhaust.Make(lead, 0.42f, 5f, new Color(0.7f, 0.85f, 1f), P(s * (1.6f + 1.3f * e), 0.6f - 0.8f * e, 9.6f - 0.8f * e), Quaternion.Euler(0f, 180f - s * 14f, 0f));
            }
            Smith.Of("CraizanStar_Bridge", dark).Fill(2f, 1.2f, 2.6f).Put(f, P(0f, 2.2f, 4.2f));
            Kitbash.Join(f);
            for (int i = -1; i <= 1; i++) Seam(lead, P(i * 1.6f, 1.3f, 1.4f), P(0.9f, 0.1f, 0.14f));
        }

        /// <summary>The gun hull: a long carriage of ribs and racks, and through it from end to end the gun, its muzzle at the far end from the coupling.</summary>
        void BuildGun()
        {
            gun = Smith.Node(rig, "Gun Hull");
            Transform h = Smith.Node(gun, "Carriage", P(0f, -0.4f, 6.9f));
            if (!Smith.Ship(h, "GalacticLeopard", 3, Livery.Grey, 11.4f, 0.8f, 0.85f))
            {
                Smith.Bit(h, "Beam", Foundry.Hull("jugg beam", Smith.Rib(-5.6f, 2.4f, 2.4f, 0.6f), Smith.Rib(-4f, 3.4f, 3f, 0.8f), Smith.Rib(4f, 3f, 2.6f, 0.7f), Smith.Rib(5.7f, 1.8f, 1.8f, 0.5f)), armour);
                Kitbash.Join(h);
            }
            Transform f = Smith.Node(gun, "Fittings");
            // The cradle the gun slides in: six hoops down the back of the carriage, and four long recoil cylinders.
            for (int i = 0; i < 6; i++)
            {
                float z = 2.6f + 1.75f * i;
                Smith.Bit(f, "Hoop", Foundry.Lathe("jugg hoop", 18, new Vector2(-0.28f, 1.02f), new Vector2(-0.28f, 1.36f), new Vector2(0f, 1.5f), new Vector2(0.28f, 1.36f), new Vector2(0.28f, 1.02f), new Vector2(-0.28f, 1.02f)), i % 2 == 0 ? dark : armour, P(0f, 1.5f, z));
                for (int s = -1; s <= 1; s += 2) Smith.Bit(f, "Saddle", MeshKit.Box(P(0.5f, 1.8f, 0.5f)), steel, P(s * 1.25f, 0.6f, z), P(0f, 0f, s * 14f));
                Seam(gun, P(0f, 2.98f, z), P(0.9f, 0.1f, 0.16f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Bit(f, "Recoil", Foundry.Rod("jugg recoil" + s, 9, 0.3f, 0.3f, P(s * 1.45f, 2.1f, 2.4f), P(s * 1.45f, 2.1f, 11.6f)), rust);
                Smith.Of("SpaceExcalibur_Armor_01", armour).Fill(0.7f, 2.2f, 5f).Mirror(s < 0).Put(f, P(s * 2.1f, 0f, 9f));
                Smith.Of("VoidWhale_Parts_Arm", dark).Fill(0.9f, 1.2f, 4.6f).Put(f, P(s * 1.9f, -0.6f, 3.4f));
                Smith.Bit(f, "Hydraulic", Foundry.Rod("jugg line" + s, 6, 0.11f, 0.11f, P(s * 1.9f, 1.2f, 1.6f), P(s * 2.2f, 1.6f, 4f), P(s * 2f, 1.3f, 8f), P(s * 1.5f, 1.5f, 11.8f)), rust);
            }
            Kitbash.Join(f);
            breech = Smith.Node(gun, "Breech", P(0f, 1.5f, 1.7f));
            Smith.Bit(breech, "Block", Foundry.Hull("jugg breech", Smith.Rib(-0.9f, 1.7f, 1.8f, 0.4f), Smith.Rib(-0.5f, 2.3f, 2.4f, 0.5f), Smith.Rib(0.7f, 2.2f, 2.3f, 0.5f)), dark);
            Smith.Bit(breech, "Screw", Foundry.Lathe("jugg screw", 14, new Vector2(-1.2f, 0f), new Vector2(-1.2f, 0.5f), new Vector2(-0.9f, 0.62f), new Vector2(-0.7f, 0.62f)), rust);
            Smith.Bit(breech, "Lever", Foundry.Rod("jugg lever", 6, 0.13f, 0.18f, P(0f, 0f, -1.05f), P(0.9f, 0.3f, -1.15f), P(1.5f, 0.4f, -0.9f)), steel);
            Kitbash.Join(breech);

            // The gun itself, run out: stepped jackets, a fume extractor, a slotted muzzle brake with ears.
            Smith.Bit(gun, "Jacket", Foundry.Lathe("jugg jacket", 18, new Vector2(1.6f, 0.9f), new Vector2(7f, 0.95f), new Vector2(7.1f, 1f), new Vector2(11.4f, 0.96f), new Vector2(11.6f, 1.12f), new Vector2(12.1f, 1.12f), new Vector2(12.2f, 0.74f)), steel, P(0f, Bore, 0f));
            barrel = Smith.Node(gun, "Barrel", P(0f, Bore, 0f));
            Transform b = Smith.Node(barrel, "Tube");
            Smith.Bit(b, "Jacket", Foundry.Lathe("jugg barrel", 18, new Vector2(10f, 0f), new Vector2(10f, 0.7f), new Vector2(13.2f, 0.68f), new Vector2(13.4f, 0.86f), new Vector2(14.3f, 0.86f), new Vector2(14.5f, 0.64f), new Vector2(17.4f, 0.56f), new Vector2(17.5f, 0.74f), new Vector2(17.9f, 0.76f), new Vector2(18f, 0.52f), new Vector2(18.3f, 0.52f), new Vector2(18.4f, 0.76f), new Vector2(18.9f, 0.74f), new Vector2(18.9f, 0.42f), new Vector2(16f, 0.4f), new Vector2(16f, 0f)), steel);
            for (int s = -1; s <= 1; s += 2) Smith.Bit(b, "Ear", Foundry.Hull("jugg ear", Smith.Rib(-0.6f, 0.3f, 0.7f, 0.1f), Smith.Rib(0.5f, 0.6f, 1f, 0.16f)), dark, P(s * 0.86f, 0f, 18.3f));
            Kitbash.Join(b);
            // The spade: a plate as long as a fighter, folded along the barrel; swung across it is dropped right through the ring.
            spade = Smith.Node(barrel, "Spade", P(0f, 0f, Reach));
            Smith.Bit(spade, "Blade", Foundry.Hull("jugg spade", Smith.Rib(-2.6f, 0.3f, 1f, 0.1f), Smith.Rib(-2f, 0.62f, 1.7f, 0.2f), Smith.Rib(2.6f, 0.7f, 2f, 0.22f), Smith.Rib(3.5f, 0.16f, 1.6f, 0.05f)), dark);
            Smith.Bit(spade, "Edge", Foundry.Hull("jugg spade edge", Smith.Rib(-2.3f, 0.7f, 0.3f, 0.08f), Smith.Rib(2.9f, 0.8f, 0.36f, 0.1f)), Skins.Of(Surface.Hazard, new Color(0.85f, 0.5f, 0.12f), 1.4f, 0.2f), P(0f, 0.95f, 0f));
            for (int e = -1; e <= 1; e += 2) Smith.Bit(spade, "Web", Foundry.Rod("jugg web" + e, 6, 0.2f, 0.14f, P(0f, 0f, 0f), P(e * 0.42f, 0.2f, 1.4f), P(e * 0.3f, 0.5f, 2.8f)), steel);
            Kitbash.Join(spade);
            muzzle = Smith.Node(barrel, "Muzzle", P(0f, 0f, 19f));
            glare = Lastlight.Glow(muzzle, P(0f, 0f, 0.3f), Hot, 6f, 0.9f);
        }

        /// <summary>The coupling: two forged yokes on one pin, rams either side, and six guard plates round it that ride up as it bends.</summary>
        void BuildCoupling()
        {
            Transform c = Smith.Node(rig, "Coupling");
            for (int s = -1; s <= 1; s += 2)
            {
                Smith.Bit(lead, "Yoke", Foundry.Hull("jugg yoke", Smith.Rib(-0.7f, 1.7f, 0.5f, 0.16f), Smith.Rib(0.4f, 1.9f, 0.6f, 0.18f), Smith.Rib(2f, 2.6f, 0.9f, 0.24f)), dark, P(0f, s * 1.25f, 0f));
                Smith.Bit(gun, "Yoke", Foundry.Hull("jugg yoke", Smith.Rib(-0.7f, 1.7f, 0.5f, 0.16f), Smith.Rib(0.4f, 1.9f, 0.6f, 0.18f), Smith.Rib(2f, 2.6f, 0.9f, 0.24f)), rust, P(0f, s * 0.72f, 0f));
            }
            // The slewing drum stands forward off the yokes, open toward you, with the king pin down the middle of it.
            Smith.Bit(c, "Drum", Foundry.Lathe("jugg drum", 20, new Vector2(1.4f, 0f), new Vector2(1.4f, 1.7f), new Vector2(0.4f, 2f), new Vector2(-0.9f, 2.05f), new Vector2(-1.3f, 2.3f), new Vector2(-1.5f, 2.2f), new Vector2(-1.5f, 1.85f), new Vector2(-0.4f, 1.7f), new Vector2(-0.4f, 0f)), dark);
            Smith.Bit(c, "Pin", Foundry.Lathe("jugg pin", 12, new Vector2(-1.5f, 0f), new Vector2(-1.5f, 0.42f), new Vector2(-1.3f, 0.56f), new Vector2(-0.3f, 0.5f), new Vector2(-0.3f, 0f)), steel);
            for (int k = 0; k < 10; k++) { float a = k * Mathf.PI / 5f; Smith.Bit(c, "Bolt", MeshKit.Prism(6, 0.15f, 0.24f), rust, P(Mathf.Cos(a) * 2.05f, Mathf.Sin(a) * 2.05f, -1.5f)); }
            pin = Smith.Node(c, "Eye", P(0f, 0f, -1f));
            Heart("Coupling", 100, Hot, 0.3f, -2.2f);
            Ride(Core, pin);
            // What shows down in the drum: the bearing race and its rollers, running white.
            Lamp(Core.T, Foundry.Lathe("jugg race", 20, new Vector2(-0.1f, 1.36f), new Vector2(-0.22f, 1.44f), new Vector2(-0.22f, 1.62f), new Vector2(0.1f, 1.66f)), Vector3.zero);
            Lamp(Core.T, Foundry.Lathe("jugg inner race", 16, new Vector2(0.1f, 0.6f), new Vector2(-0.2f, 0.62f), new Vector2(-0.2f, 0.78f), new Vector2(0.1f, 0.84f)), Vector3.zero);
            for (int k = 0; k < 9; k++) { float a = k * Mathf.PI / 4.5f; Lamp(Core.T, Foundry.Rod("jugg roller" + k, 7, 0.17f, 0.17f, P(Mathf.Cos(a) * 0.88f, Mathf.Sin(a) * 0.88f, 0f), P(Mathf.Cos(a + 0.16f) * 1.34f, Mathf.Sin(a + 0.16f) * 1.34f, 0f)), Vector3.zero); }
            for (int i = 0; i < Guards; i++)
            {
                Transform hub = Smith.Node(c, "Guard Hub"); hub.localRotation = Quaternion.Euler(0f, 0f, i * 60f + 30f);
                Transform g = Smith.Node(hub, "Guard", P(2.15f, 0f, -1.45f));
                Smith.Bit(g, "Plate", Foundry.Sheet("jugg guard", 5, 4, (u, v) => { float w = v * 2f - 1f; return P(-1.95f * u, w * Mathf.Lerp(1.15f, 0.16f, u), -1.25f * Mathf.Sin(u * 1.35f) + 0.12f * w * w); }, (u, v) => 0.17f), i % 2 == 0 ? armour : dark);
                Smith.Bit(g, "Rib", Foundry.Rod("jugg guard rib", 6, 0.17f, 0.09f, P(0f, 0f, -0.1f), P(-0.9f, 0f, -0.92f), P(-1.8f, 0f, -1.36f)), rust);
                Kitbash.Join(g);
                guards[i] = Bones.Bend(g, Vector3.up, -6f, 118f, 1.9f, 0.62f);
            }
        }

        /// <summary>One of the carriage's outriggers: a thigh, a shin and a lift pad that keeps it off the road.</summary>
        void BuildLeg(int i)
        {
            float s = i % 2 * 2 - 1, z = 3.2f + 3.6f * (i / 2);
            Transform hub = Smith.Node(gun, "Outrigger", P(s * 1.6f, -1f, z)); hub.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
            Transform t = Smith.Node(hub, "Thigh"), n = Smith.Node(t, "Shin", P(2.7f, 0f, 0f));
            Smith.Of("Cylinderical_Joint", dark).Fill(1.1f, 1.1f, 1.1f).Put(t);
            Smith.Bit(t, "Bone", Foundry.Hull("jugg thigh", Smith.Rib(0f, 0.8f, 0.9f, 0.2f), Smith.Rib(1.3f, 1f, 1.1f, 0.26f), Smith.Rib(2.7f, 0.6f, 0.7f, 0.16f)), armour, Vector3.zero, P(0f, 90f, 0f));
            Smith.Bit(t, "Ram", Foundry.Rod("jugg leg ram", 7, 0.15f, 0.1f, P(0.2f, 0.7f, 0f), P(1.4f, 0.8f, 0f), P(2.6f, 0.4f, 0f)), rust);
            Smith.Bit(n, "Bone", Foundry.Hull("jugg shin", Smith.Rib(0f, 0.6f, 0.7f, 0.16f), Smith.Rib(1.8f, 0.42f, 0.5f, 0.1f)), steel, Vector3.zero, P(90f, 0f, 0f));
            Smith.Bit(n, "Pad", Foundry.Lathe("jugg pad", 12, new Vector2(-0.3f, 0f), new Vector2(-0.3f, 0.6f), new Vector2(0.1f, 0.95f), new Vector2(0.34f, 0.9f), new Vector2(0.2f, 0.5f), new Vector2(0.2f, 0f)), dark, P(0f, -1.95f, 0f), P(90f, 0f, 0f));
            Kitbash.Join(n);
            Kitbash.Join(t, n);
            legs[i] = Bones.Bend(t, Vector3.forward, -60f, 40f, 1.6f, 0.6f);
            shins[i] = Bones.Bend(n, Vector3.forward, -50f, 70f, 2f, 0.6f);
        }

        void BuildFlak(int i)
        {
            Transform seat = Smith.Node(lead, "Flak Seat", P((i * 2 - 1) * 1.8f, 2f, 6.4f - 0.6f * i));
            Smith.Of("Bridge_TurretHexagonal", dark).Fill(1.4f, 0.5f, 1.4f).Put(seat);
            Transform swivel = Smith.Node(seat, "Swivel", P(0f, 0.5f, 0f)); swivel.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Transform mount = Smith.Node(swivel, "Mount"), tube = Smith.Node(mount, "Barrels");
            Smith.Of("CraizanStar_TurretBase", armour).Fill(1.2f, 0.9f, 1.2f).Put(mount, Vector3.zero, P(90f, 0f, 0f));
            Smith.Of("Bridge_TurretGattling", steel).Fill(0.8f, 0.8f, 2.4f).Put(tube, P(0f, 0f, 1f));
            Kitbash.Join(tube);
            muzzles[i] = Smith.Node(tube, "Muzzle", P(0f, 0f, 2.3f));
            flak[i] = Bones.Gun(mount, tube, 85f, 80f, 80f, 200f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            yield return Gate();
            yield return Wait(0.5f);
            for (int i = 0; i < (Halved ? 3 : 2); i++) yield return Shell(Halved ? 1.15f : 1.35f);
            aiming = false;
            yield return Wait(0.2f);
            yield return AimedBurst(Flak, Halved ? 5 : 3, 0.18f, 15f);
            yield return Wait(0.9f);
        }

        /// <summary>It brakes and the back end comes round. The spade goes through the ring on the far side from you, and then you had better keep moving.</summary>
        IEnumerator Gate()
        {
            aiming = false;
            Warn();
            braking = 1f;
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.45f);
            Juice.I.Shake(0.25f);
            float way = Random.value < 0.5f ? 1f : -1f;
            gate = GunGate.Create(G.HazardRoot, Tunnel.Wrap(G.Player.Angle + Mathf.PI - way * 0.35f), way, 1.9f, Halved);
            G.AddHazard(gate);
            yield return Until(gate);
            braking = 0f;
        }

        /// <summary>The gun laid on where you are, and one shell down it.</summary>
        IEnumerator Shell(float warn)
        {
            aiming = true;
            laid = 0f;
            aimAt = G.Player.Angle;
            G.AddHazard(SiegeBurst.Create(G.HazardRoot, aimAt, warn));
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.4f);
            yield return Wait(warn - 0.12f);
            kick.Go();
            Vfx.I.Fireball(muzzle.position, 2f, Hot);
            Effects.I.Muzzle(muzzle.position, Hot, 2.2f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.45f);
            foreach (Skeleton.Hinge l in legs) l.Kick(120f);
            yield return Wait(0.75f);
        }

        Vector3 Flak()
        {
            int s = fired++ % 2;
            flak[s].Fire(0.3f);
            Effects.I.Muzzle(muzzles[s].position, Sodium, 0.9f);
            return muzzles[s].position;
        }

        protected override void OnLit(Part p, bool open) { if (open) AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.6f); }

        /// <summary>Half gone: two outriggers fold under it and the carriage starts to burn. It cannot stop straight at all now: the gate comes back.</summary>
        protected override void OnHalved()
        {
            for (int i = 1; i < Legs; i += 3) { legs[i].Limp = shins[i].Limp = true; legs[i].Droop = -50f; Vfx.I.Fireball(legs[i].T.position, 1.6f, Hot); }
            Bones.Jolt(1.5f);
        }

        protected override void Pose(float dt)
        {
            kick.Tick(dt);
            Around.Fade(backlight, CurrentZ - Z);
            if (State == St.Dying) return;
            bool gating = gate != null && !gate.Dead;
            // The coupling comes to the middle of the way while it folds, and drops back when the gun is to be laid.
            float to = gating ? gate.Folded : 0f;
            folded = gating ? to : Mathf.MoveTowards(folded, 0f, dt * 1.1f);
            laid = Mathf.MoveTowards(laid, aiming ? 1f : 0f, dt * 2.4f);
            float fold = Tunnel.EaseInOut(folded);
            Vector3 rest = Hull.TransformPoint(Home_ + P(0.25f * Mathf.Sin(FightTime * 0.5f), 0.2f * Mathf.Sin(FightTime * 0.8f), 9f * laid));
            bared = Mathf.MoveTowards(bared, folded > 0.75f ? 1f : 0f, dt * 2.6f);
            CoreOpen = bared > 0.6f;

            // The gun hull: along the way at rest, laid on its mark to fire, and where the gate says when it is one.
            Quaternion straight = Quaternion.LookRotation(P(1f, -0.1f + 0.02f * Mathf.Sin(FightTime * 0.7f), 0.12f), P(0f, 0.35f, -1f));
            Vector3 mark = Tunnel.Ring(aimAt);
            Quaternion want = Quaternion.Slerp(straight, Quaternion.LookRotation(mark - rest, P(0f, 1f, -0.6f)), Tunnel.EaseInOut(laid));
            gunAt = Quaternion.Slerp(gunAt, want, 1f - Mathf.Exp(-dt * 6f));
            Quaternion turned = gunAt;
            Vector3 radial = Vector3.right, along = Vector3.up;
            if (gating)
            {
                // The coupling goes to the other side of the ring from the muzzle and wheels round with it, so the gun lies right across the way.
                radial = P(Mathf.Cos(gate.Angle), Mathf.Sin(gate.Angle), 0f); along = P(-radial.y, radial.x, 0f) * gate.Way;
                pivot = P(-radial.x * 5f, -radial.y * 5f, 10f);
                turned = Quaternion.Slerp(gunAt, Quaternion.LookRotation(radial * Tunnel.RingRadius - pivot, along) * Quaternion.FromToRotation(P(0f, Bore, Reach), Vector3.forward), fold);
                if (gate.Through) gunAt = turned;
            }
            rig.position = Vector3.Lerp(rest, pivot, fold);
            gun.rotation = turned;
            // It leans on the coupling: the tractor is thrown the other way.
            Vector3 pull = turned * Vector3.forward;
            Quaternion front = Quaternion.Slerp(Quaternion.LookRotation(P(-1f, 0.22f, 0.1f), P(0f, 0.35f, -1f)), Quaternion.LookRotation(P(-pull.x * 0.9f, -pull.y * 0.9f, 0.75f), P(0f, 1f, -0.7f)), fold);
            leadAt = Quaternion.Slerp(leadAt, front, 1f - Mathf.Exp(-dt * 3.2f));
            lead.rotation = leadAt * Quaternion.Euler(-5f * braking * Mathf.Exp(-folded * 2f), 0f, 0f);

            // The barrel is run in while the rig comes round, and dropped home on the ring at the instant the gate shuts.
            run = gating ? gate.Out : Mathf.MoveTowards(run, folded > 0.02f ? 0f : 1f, dt * 1.4f);
            barrel.localPosition = P(0f, Bore, -Slide * (1f - run) - 1.7f * kick.Mix(0f, 0f, 1f));
            spade.rotation = Quaternion.Slerp(barrel.rotation, gating ? Quaternion.LookRotation(radial, -along) : barrel.rotation, gating ? Mathf.Clamp01(run * 1.4f - 0.2f) * fold : 0f);

            load = Mathf.Lerp(load, 0.45f + 0.4f * fold + 0.5f * kick.Mix(0f, 0f, 1f) + (Halved ? 0.3f : 0f), 1f - Mathf.Exp(-dt * 5f));
            for (int i = 0; i < seams.Count; i++) Look.Fade(seams[i], Hot * (2.2f * load * (0.85f + 0.15f * Mathf.Sin(FightTime * 5f + i))), Color.black, 0.999f);
            glare.localScale = Vector3.one * (aiming ? 1.5f + 5f * laid : 0.01f);
            for (int i = 0; i < Guards; i++) guards[i].Aim = 108f * bared + 2f * Mathf.Sin(FightTime * 2f + i);
            for (int i = 0; i < Legs; i++)
            {
                float s = Mathf.Sin(FightTime * 1.6f + i * 1.1f);
                if (!legs[i].Limp) { legs[i].Aim = 8f + 4f * s + 18f * fold; shins[i].Aim = -6f + 5f * s + 26f * fold; }
            }
            for (int i = 0; i < 2; i++) { if (PlayerReady) flak[i].Track(G.Player.Position); drives[i].localScale = P(1f, 1f, Mathf.Max(0.05f, 0.9f - braking)); }
            foreach (Transform b in brakes) b.localScale = P(1f, 1f, braking * (0.8f + 0.2f * Mathf.Sin(FightTime * 37f)) * (gating ? 1f - 0.6f * fold : 0f) + 0.01f);
        }

        /// <summary>The pin shears. The tractor goes off on its own, over and over; the gun hull carries straight on past it with its breech swinging
        /// open, climbs, and goes off against the roof.</summary>
        protected override IEnumerator Die()
        {
            if (gate != null) gate.Remove();
            gate = null;
            foreach (MeshRenderer m in Core.T.GetComponentsInChildren<MeshRenderer>()) m.enabled = false;
            foreach (Skeleton.Hinge l in legs) l.Limp = true;
            foreach (Transform t in brakes) t.localScale = P(1f, 1f, 0.01f);
            Vfx.I.Fireball(rig.position, 3.4f, Hot);
            Effects.I.Sparks(rig.position, Sodium, 18);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 1.1f);
            Juice.I.Shake(0.7f); Juice.I.HitStop(0.08f);
            Vector3 leadFrom = lead.position, gunFrom = gun.position;
            Quaternion leadTurn = lead.rotation, gunTurn = gun.rotation, up = Quaternion.LookRotation(P(0.12f, 0.42f, 1f), P(0f, 1f, -0.5f));
            const float flight = 2.9f;
            float spark = 0f;
            for (float t = 0f; t < flight; t += Time.deltaTime)
            {
                lead.position = leadFrom + P(-4.5f * t, -1.2f * t * t, 2f * t);
                lead.rotation = Quaternion.Euler(40f * t, 25f * t, 75f * t) * leadTurn;
                float k = t / flight;
                gun.rotation = Quaternion.Slerp(gunTurn, up, Tunnel.EaseInOut(Mathf.Clamp01(t / 1.6f)));
                gun.position = Vector3.Lerp(gunFrom, P(0f, 0f, 17f), Tunnel.EaseInOut(Mathf.Clamp01(t / 1.4f))) + P(1.5f * k * k, 9f * k * k * k, 26f * k * k);
                breech.localRotation = Quaternion.Euler(0f, 105f * Tunnel.EaseOut(Mathf.Clamp01(t / 0.7f)), 0f);
                barrel.localPosition = P(0f, 1.5f, -Slide * 0.6f * Mathf.Clamp01(t));
                foreach (MeshRenderer m in seams) Look.Fade(m, Hot * (1.5f + 3f * k), Color.black, 0.999f);
                if (t > spark) { spark = t + 0.16f; Effects.I.Sparks(gun.TransformPoint(P(Random.Range(-1f, 1f), 1.5f, 0.4f)), Hot, 5); if (Random.value < 0.4f) Vfx.I.Fireball(gun.TransformPoint(P(0f, 1.6f, Random.Range(1f, 10f))), 1f, Hot); }
                yield return null;
            }
            Vector3 at = gun.TransformPoint(P(0f, 1f, 11f));
            Vfx.I.Fireball(at, 9f, Hot);
            for (int i = 0; i < 5; i++) Vfx.I.Fireball(gun.TransformPoint(P(Random.Range(-1.5f, 1.5f), 1f, 1f + 3.4f * i)), 3.4f, Sodium);
            Effects.I.Debris(at, new Color(0.4f, 0.4f, 0.45f), 26, 5f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Shake(1f); Juice.I.Flash(new Color(1f, 0.8f, 0.55f), 0.6f); Juice.I.HitStop(0.12f);
            backlight.gameObject.SetActive(false);
            Hull.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// The Juggernaut's gun hull as it comes round: one bar through the ring, from the far side, all the way about it, and with half its health
    /// gone half the way back. The rig is the boss's own and is set by this.
    /// </summary>
    public sealed class GunGate : Standing
    {
        const float Half = 0.1f, Wing = 0.13f, Ramp = 0.45f, Stop = 0.55f, Drop = 0.16f;
        float start, rate, sweep, back, first, second, passed;
        MeshRenderer mark;
        readonly MeshRenderer[] ahead = new MeshRenderer[5];
        Transform sign;

        public float Way { get; private set; }
        public float Angle => At(Age);
        /// <summary>The bar is through the ring.</summary>
        public bool Through => Live;
        /// <summary>How far the rig is folded: on the way in through the warning, and out again after.</summary>
        public float Folded => Age < WarnTime ? Mathf.Clamp01(Age / (WarnTime - Drop - 0.1f)) : 1f;
        /// <summary>How far the barrel is run out: in while it comes round, dropped home at the end of the warning, and drawn in again.</summary>
        public float Out => Age < WarnTime - Drop ? 1f - Mathf.Clamp01(Age / 0.5f) : Age < WarnTime ? Mathf.Pow((Age - WarnTime + Drop) / Drop, 2f) : 1f - Tunnel.EaseInOut(Left01);

        protected override float LiveFrom => WarnTime - 0.05f;

        public static GunGate Create(Transform parent, float start, float way, float warn, bool returns)
        {
            float rate = returns ? 2.35f : 2.05f, sweep = Tunnel.TwoPi * 0.93f, back = returns ? Mathf.PI : 0f;
            float first = sweep / rate + Ramp, second = back > 0f ? Stop + back / rate + Ramp : 0f;
            GunGate g = New<GunGate>(parent, "Gun Gate", warn, first + second, true);
            g.start = start; g.Way = way; g.rate = rate; g.sweep = sweep; g.back = back; g.first = first; g.second = second;
            g.mark = Mark(g.transform, start, Half + Wing);
            g.sign = Smith.Node(g.transform, "Which Way");
            for (int i = 0; i < g.ahead.Length; i++) g.ahead[i] = MeshKit.Child(g.sign, "Chevron", Chevron, Signals.Marking, Vector3.zero, Vector3.zero, Tunnel.RingRadius).GetComponent<MeshRenderer>();
            g.Draw(0f);
            return g;
        }

        /// <summary>An arrow lying on the ring at angle nought, pointing against the clock; in ring radii.</summary>
        static Mesh Chevron => MeshKit.Keep("gun gate chevron", () =>
        {
            var k = new MeshKit();
            Vector3 On(float r, float a) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            k.Quad(On(0.93f, -0.04f), On(0.93f, 0f), On(1f, 0.08f), On(1f, 0.04f), Vector3.back);
            k.Quad(On(1f, 0.04f), On(1f, 0.08f), On(1.07f, 0f), On(1.07f, -0.04f), Vector3.back);
            return k.Build("gun gate chevron");
        });

        /// <summary>It gathers way as it goes, and stops as if it had hit something.</summary>
        float Run(float t, float far) => Mathf.Clamp(rate * (t - Ramp * (1f - Mathf.Exp(-Mathf.Max(0f, t) / Ramp))), 0f, far);

        float At(float age)
        {
            float t = Mathf.Max(0f, age - WarnTime), gone = Run(t, sweep);
            if (back > 0f && t > first + Stop) gone -= Run(t - first - Stop, back);
            return Tunnel.Wrap(start + Way * gone);
        }

        /// <summary>Which way it is going at this moment.</summary>
        float Going(float age) => back > 0f && age - WarnTime > first + Stop * 0.3f ? -Way : Way;

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(At(at), Mathf.Atan2(p.y, p.x))) < Half + Wing + hull;

        /// <summary>Keep ahead of it, or fall in well behind.</summary>
        public override float LaneAt(float from)
        {
            if (Age < WarnTime - 0.8f || Age > LiveTo) return float.NaN;
            float lead = Tunnel.Delta(Angle, from) * Going(Age);         // above nought: it is coming for you
            if (lead > 0f && lead < 1.9f) return Tunnel.Wrap(from + Going(Age) * 0.9f);
            if (lead <= 0f && lead > -0.7f) return Tunnel.Wrap(from - Going(Age) * 0.6f);
            return float.NaN;
        }

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime;
            float t = Age - WarnTime;
            bool turning = back > 0f && t > first && t < first + Stop;
            bool on = Age < WarnTime || turning;
            for (int i = 0; i < ahead.Length; i++)
            {
                // They run away from it, the way it is about to go.
                float go = Going(Age), a = Angle + go * (0.42f + 0.26f * i);
                ahead[i].enabled = on && Mathf.Repeat(Age * 3.2f - i * 0.2f, 1f) < 0.6f;
                ahead[i].transform.localRotation = Quaternion.Euler(0f, go > 0f ? 0f : 180f, 0f) * Quaternion.Euler(0f, 0f, (go > 0f ? a : Mathf.PI - a) * Mathf.Rad2Deg);
                ahead[i].transform.localPosition = new Vector3(0f, 0f, 0.4f);
            }
            if (Live && (passed -= dt) <= 0f) { passed = 0.12f; Effects.I.Sparks(Tunnel.Ring(Angle), new Color(1f, 0.6f, 0.25f), 2); }
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.3f);
            Juice.I.Shake(0.5f);
            Effects.I.Sparks(Tunnel.Ring(start), new Color(1f, 0.6f, 0.25f), 14);
        }
    }

    /// <summary>One siege shell: a marked length of the ring, and at the end of the warning it is all blast. A roll goes through it.</summary>
    public sealed class SiegeBurst : Standing
    {
        const float Half = 0.34f, Wing = 0.1f;
        float angle;
        MeshRenderer mark, wash;
        SoftLine trace;
        readonly Vector3[] line = new Vector3[2];

        public static SiegeBurst Create(Transform parent, float angle, float warn)
        {
            SiegeBurst b = New<SiegeBurst>(parent, "Siege Burst", warn, 0.2f, false);
            b.angle = Tunnel.Wrap(angle);
            b.mark = Mark(b.transform, b.angle, Half);
            b.wash = Signals.Light(b.transform, "Blast", Signals.Tongues, Tunnel.Ring(angle), 1f);
            b.trace = new SoftLine(b.transform, "Shell", new Color(1f, 0.6f, 0.25f), 2, true);
            b.Draw(0f);
            return b;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + Wing;

        public override float LaneAt(float from)
        {
            float off = Tunnel.Delta(angle, from);
            return Age > LiveTo || Mathf.Abs(off) > Half + 0.2f ? float.NaN : Tunnel.Wrap(angle + (off >= 0f ? 1f : -1f) * (Half + 0.3f));
        }

        protected override void Draw(float dt)
        {
            mark.enabled = Age < WarnTime;
            // The shell itself, for the last eighth of a second.
            float fly = Mathf.InverseLerp(WarnTime - 0.12f, WarnTime, Age), t = Age - WarnTime;
            Vector3 at = Tunnel.Ring(angle);
            line[0] = Vector3.Lerp(at * 0.4f + new Vector3(0f, 0f, 12f), at, fly);
            line[1] = Vector3.Lerp(line[0], at * 0.4f + new Vector3(0f, 0f, 12f), 0.6f);
            trace.Lay(line, 2, 1.6f, 0.3f, true, fly > 0f && t < 0f ? 2f : 0f);
            float k = Mathf.Clamp01(t / 0.45f);
            wash.enabled = t >= 0f && k < 1f;
            if (!wash.enabled) return;
            wash.transform.localScale = Vector3.one * (2.2f + 3.4f * Tunnel.EaseOut(k));
            Signals.Tint(wash, new Color(1f, 0.5f, 0.15f) * (1.8f * (1f - k)));
        }

        protected override void OnStrike()
        {
            for (int i = -1; i <= 1; i++) Vfx.I.Fireball(Tunnel.Ring(angle + i * 0.24f), i == 0 ? 2.6f : 1.9f, new Color(1f, 0.5f, 0.15f));
            Effects.I.Debris(Tunnel.Ring(angle), new Color(0.5f, 0.45f, 0.4f), 8, 1.8f);
            AudioHub.I.Play(Sfx.Boom, 0.9f, 0.7f);
            Juice.I.Shake(0.4f);
        }

        protected override void OnDestroy() { trace?.Drop(); base.OnDestroy(); }
    }
}
