using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 67, THE SMELTER: THE CRUCIBLE (RSG-T137), a broad-shouldered warship rebuilt as a foundry crane and hung like a pair of scales. Over
    /// its hull a tower carries one long crossbeam on a single pin, and from each end hangs a jointed arm with a vat-cannon in its yoke. Metal runs
    /// down the beam into one vat; that end sinks, the ring tilts with it, and you slide toward the side it is about to fire at. As the beam swings
    /// back past level the jaws over the pin open, and that is the only time it can be hurt.
    /// </summary>
    public sealed class Crucible : KitBoss
    {
        static readonly Color White = new Color(1f, 0.86f, 0.52f), Hot = new Color(1f, 0.42f, 0.1f), Iron = new Color(0.17f, 0.155f, 0.145f), Brass = new Color(0.44f, 0.3f, 0.12f);
        const int Links = 3, Gauges = 5;
        const float Link = 2.25f, Root = 1.1f, Tipped = 15f, Low = 0.62f, High = 3.3f;

        /// <summary>One end of it: +1 is the right of the screen, -1 the left.</summary>
        sealed class Side
        {
            public float S, Fill, Stare;
            public readonly Skeleton.Hinge[] Beam = new Skeleton.Hinge[Links];
            public readonly MeshRenderer[] Run = new MeshRenderer[Links], Gauge = new MeshRenderer[Gauges], Girder = new MeshRenderer[Links];
            public Skeleton.Hinge Hang, Tip;
            public Transform Muzzle, Melt;
            public MeshRenderer Surface, Glare;
            public PourJet Jet;
            /// <summary>Which way down is when this end is.</summary>
            public float Down => S > 0f ? -Low : Mathf.PI + Low;
        }

        readonly Side[] sides = { new Side { S = -1f }, new Side { S = 1f } };
        readonly Transform[] jaws = new Transform[2], muzzles = new Transform[2];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        Skeleton.Float frame;
        Skeleton.Spring tip, jaw;
        Transform rig, beam, pin, backlight;
        float tipTo, smoke, soft;
        bool level;

        protected override float Uptime => 0.34f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body; its front is at -z

        static Kitbash.Job Works(string part, float shade = 1f) => Kitbash.Of(part).Paint(Livery.Grey, new Color(0.34f, 0.3f, 0.27f) * shade, 0f);

        protected override void Build()
        {
            Body.Radius = 3.4f;
            Material iron = Skins.Of(Surface.Plate, Iron, 6f, 0.06f), pale = Skins.Of(Surface.Plate, new Color(0.4f, 0.36f, 0.32f), 6f, 0.07f), brass = Skins.Of(Surface.Plate, Brass, 5f, 0.08f), hazard = Skins.Of(Surface.Hazard, new Color(0.55f, 0.38f, 0.08f), 1.4f, 0.1f);
            backlight = Around.Backlight(NewNode("Light"), new Color(1f, 0.55f, 0.24f), 0.3f, R * 4.8f);
            rig = NewNode("Rig");
            BuildHull(iron, pale, hazard);
            BuildPin(iron, pale, brass, hazard);
            foreach (Side s in sides) BuildSide(s, iron, pale, brass, hazard);
            frame = Bones.Hang(rig, 0.5f, 0.85f);
            frame.Breath = 0.1f;
            frame.Roll = 0.3f;
        }

        /// <summary>The ship it was, bow on, its bridge cut away for the tower; and the tower, braced fore and aft.</summary>
        void BuildHull(Material iron, Material pale, Material hazard)
        {
            Transform ship = SiegeYard.Node(rig, "Hull", new Vector3(0f, -1.7f, 2.4f), new Vector3(6f, 180f, 0f));
            SiegeYard.Ship(ship, "GalacticLeopard", 6, Livery.Grey, 10.5f, 1.6f, Vector3.zero, t =>
            {
                Works("GalacticLeopard_Main_Storage", 1.2f).Fill(4.4f, 2.6f, 8f).Put(t);
                for (int e = -1; e <= 1; e += 2) Works("GalacticLeopard_Main_Engine").Fill(2.6f, 2.2f, 5f).Mirror(e < 0).Put(t, new Vector3(e * 3.7f, 0f, 0f));
            });
            Transform tower = SiegeYard.Node(rig, "Tower", Vector3.zero);
            for (int e = -1; e <= 1; e += 2)
            {
                // Two legs a side, spread at the foot and drawn in to the bearing.
                SiegeYard.Put(tower, "Leg", Foundry.Rod("crucible leg" + e, 8, 0.5f, 0.34f, new Vector3(e * 2.5f, -2.2f, 0.2f), new Vector3(e * 1.7f, 0.6f, 0f), new Vector3(e * 1.05f, High - 0.4f, -0.2f)), iron);
                SiegeYard.Put(tower, "Back leg", Foundry.Rod("crucible back leg" + e, 8, 0.44f, 0.3f, new Vector3(e * 2.2f, -1.8f, 4f), new Vector3(e * 1.6f, 0.9f, 2.3f), new Vector3(e * 1.05f, High - 0.3f, 0.4f)), iron);
                for (int k = 0; k < 3; k++)
                {
                    float y = -1.2f + 1.3f * k, x = Mathf.Lerp(2.25f, 1.3f, k / 2f);
                    SiegeYard.Put(tower, "Strut", Foundry.Rod("crucible strut" + e + k, 6, 0.13f, 0.13f, new Vector3(e * x, y, 0.1f), new Vector3(0f, y + 0.55f, 0.1f), new Vector3(-e * x * 0.94f, y + 1.1f, 0f)), pale);
                }
                Works("Cylinderical_Joint", 1.2f).Fill(1.3f, 1.3f, 1.3f).Put(tower, new Vector3(e * 2.4f, -2.1f, 0.2f));
                // The furnace feed up the outside of the tower.
                SiegeYard.Put(tower, "Main", Foundry.Rod("crucible main" + e, 8, 0.26f, 0.22f, new Vector3(e * 3f, -2f, 1.4f), new Vector3(e * 2.7f, 0.2f, 1.2f), new Vector3(e * 1.6f, 2.4f, 0.9f), new Vector3(e * 0.8f, High + 0.3f, 0.7f)), pale);
            }
            Works("GalacticLeopard_Parts_Silo", 1.2f).Fill(2.2f, 1.6f, 1.6f).Put(tower, new Vector3(0f, -1.1f, -0.9f));
            SiegeYard.Put(tower, "Stripe", MeshKit.Box(new Vector3(2.1f, 0.34f, 0.1f)), hazard, new Vector3(0f, -0.2f, -1.72f));
            Kitbash.Join(tower);
            for (int i = 0; i < 2; i++)
            {
                float e = i == 0 ? -1f : 1f;
                Transform seat = SiegeYard.Node(rig, "Battery", new Vector3(e * 3.2f, -0.9f, -1.2f), Quaternion.LookRotation(Vector3.back, Vector3.up)), mount = SiegeYard.Node(seat, "Turret", new Vector3(0f, 0.2f, 0f)), barrels = SiegeYard.Node(mount, "Barrels", new Vector3(0f, 0.45f, 0.4f));
                Works("Bridge_TurretBase").Fill(1.3f, 0.4f, 1.3f).Put(seat);
                Kitbash.Of("GalacticLeopard_Parts_Turret").Fill(1.05f, 0.75f, 1.4f).Paint(Livery.Grey, new Color(0.5f, 0.44f, 0.38f), 0.8f).Put(mount, new Vector3(0f, 0.42f, 0f));
                for (int k = -1; k <= 1; k += 2) Works("CraizanStar_TurretBarrel", 1.3f).Fill(0.2f, 0.26f, 1.8f).Pivot(0f, 0f, -0.8f).Put(barrels, new Vector3(k * 0.24f, 0f, 0f));
                Kitbash.Join(barrels);
                muzzles[i] = SiegeYard.Node(barrels, "Muzzle", new Vector3(0f, 0f, 1.8f));
                guns[i] = Bones.Gun(mount, barrels, 65f, 60f, 45f, 150f);
            }
        }

        /// <summary>The pin the whole thing balances on, in its bearing at the top of the tower, and the two jaws that shut over it.</summary>
        void BuildPin(Material iron, Material pale, Material brass, Material hazard)
        {
            beam = SiegeYard.Node(rig, "Crossbeam", new Vector3(0f, High, 0f));
            Transform hub = SiegeYard.Node(beam, "Hub", Vector3.zero);
            SiegeYard.Put(hub, "Block", Foundry.Hull("crucible hub", new Foundry.Rib(-0.7f, 2f, 1.5f, 0.34f), new Foundry.Rib(0f, 2.6f, 1.9f, 0.4f), new Foundry.Rib(0.8f, 2.2f, 1.6f, 0.34f)), iron);
            SiegeYard.Put(hub, "Bearing", Foundry.Lathe("crucible bearing", 24, new Vector2(-0.6f, 0.86f), new Vector2(-1.1f, 0.9f), new Vector2(-1.16f, 1.12f), new Vector2(-0.6f, 1.22f)), brass);
            for (int k = 0; k < 8; k++) SiegeYard.Put(hub, "Bolt", MeshKit.Prism(6, 0.09f, 0.16f), pale, Forge.Polar(k * Mathf.PI / 4f, 1.02f, -1.16f));
            Kitbash.Join(hub);
            pin = NewNode("Pin");
            Lamp(pin, Foundry.Lathe("crucible pin", 10, new Vector2(0.4f, 0.78f), new Vector2(-0.3f, 0.78f), new Vector2(-0.46f, 0.6f), new Vector2(-0.3f, 0.4f), new Vector2(-0.52f, 0.3f), new Vector2(-0.52f, 0f)), Vector3.zero);
            for (int k = 0; k < 5; k++) SiegeYard.Put(pin, "Web", Foundry.Rod("crucible web", 5, 0.05f, 0.05f, new Vector3(0.86f, 0f, -0.34f), new Vector3(0.6f, 0f, -0.62f), new Vector3(0.1f, 0f, -0.62f)), pale, Vector3.zero, new Vector3(0f, 0f, k * 72f + 18f));
            Core = new Part { Name = "Pivot", T = pin, Hp = 100, Max = 100, Color = Hot, Size = 2.4f };
            Ride(Core, SiegeYard.Node(beam, "Seat", new Vector3(0f, 0f, -0.75f)));
            for (int i = 0; i < 2; i++)
            {
                float e = i == 0 ? 1f : -1f;
                Transform j = jaws[i] = SiegeYard.Node(beam, "Jaw", Vector3.zero);
                SiegeYard.Put(j, "Plate", Foundry.Sheet("crucible jaw" + i, 8, 4, (u, v) =>
                {
                    float x = (u - 0.5f) * 2.3f;
                    return new Vector3(x, e * Mathf.Lerp(0.02f, 1.2f, v), -1.44f + 0.34f * v * v + 0.12f * Mathf.Abs(x));
                }, (u, v) => 0.2f), iron);
                SiegeYard.Put(j, "Stripe", MeshKit.Box(new Vector3(1.8f, 0.2f, 0.06f)), hazard, new Vector3(0f, e * 0.2f, -1.6f));
                for (int k = -1; k <= 1; k += 2) SiegeYard.Put(j, "Ram", Foundry.Rod("crucible jaw ram", 6, 0.1f, 0.1f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.6f, 0.1f), new Vector3(0f, 1.2f, 0.2f)), pale, new Vector3(k * 0.8f, e * 0.6f, -1.25f), new Vector3(0f, 0f, e < 0f ? 180f : 0f));
                Kitbash.Join(j);
            }
        }

        /// <summary>One end: the beam in three jointed lengths with its open run of metal along the front, the arm hung plumb from the last, and the vat in its yoke.</summary>
        void BuildSide(Side s, Material iron, Material pale, Material brass, Material hazard)
        {
            float e = s.S;
            Transform on = SiegeYard.Node(beam, "Half", new Vector3(e * Root, 0f, 0f));
            for (int k = 0; k < Links; k++)
            {
                Transform t = SiegeYard.Node(on, "Length", Vector3.zero);
                float tall = 1.35f - 0.22f * k;
                Mesh girder = MeshKit.Keep("crucible girder" + e + k, () =>
                {
                    var g = new Sculpt();
                    for (int v = -1; v <= 1; v += 2)
                    {
                        g.Box(new Vector3(e * Link * 0.5f, v * tall * 0.5f, 0f), new Vector3(Link + 0.1f, 0.24f, 1.1f));
                        for (int z = -1; z <= 1; z += 2) for (int n = 0; n < 3; n++) g.Beam(new Vector3(e * Link * n / 3f, v * tall * 0.44f, z * 0.42f), new Vector3(e * Link * (n + 1f) / 3f, -v * tall * 0.44f, z * 0.42f), 0.15f);
                    }
                    g.Box(new Vector3(e * Link * 0.5f, 0f, 0.1f), new Vector3(Link, tall * 0.7f, 0.5f));
                    return g.Done("crucible girder");
                });
                s.Girder[k] = SiegeYard.Put(t, "Girder", girder, iron).GetComponent<MeshRenderer>();
                SiegeYard.Put(t, "Knuckle", MeshKit.Prism(12, tall * 0.42f, 1.4f), brass);
                SiegeYard.Put(t, "Trough", MeshKit.Box(new Vector3(Link, 0.1f, 0.36f)), pale, new Vector3(e * Link * 0.5f, -0.16f, -0.62f));
                s.Run[k] = SiegeYard.Put(t, "Run", MeshKit.Box(new Vector3(Link * 0.98f, 0.12f, 0.24f)), Look.Glow(White, 1f), new Vector3(e * Link * 0.5f, -0.04f, -0.64f)).GetComponent<MeshRenderer>();
                if (k == 1) SiegeYard.Put(t, "Stripe", MeshKit.Box(new Vector3(Link * 0.7f, 0.22f, 0.05f)), hazard, new Vector3(e * Link * 0.5f, tall * 0.5f, -0.57f));
                s.Beam[k] = Bones.Bend(t, Vector3.forward, -80f, 80f, 1.1f, 0.8f);
                on = SiegeYard.Node(t, "Joint", new Vector3(e * Link, 0f, 0f));
            }
            Transform arm = SiegeYard.Node(on, "Arm", Vector3.zero), rods = SiegeYard.Node(arm, "Rods", Vector3.zero);
            Works("Cylinderical_Joint", 1.3f).Fill(1.3f, 1.3f, 1.5f).Put(rods);
            for (int z = -1; z <= 1; z += 2)
            {
                SiegeYard.Put(rods, "Rod", Foundry.Rod("crucible rod" + z, 7, 0.2f, 0.17f, new Vector3(0f, 0f, z * 0.5f), new Vector3(0f, -1.1f, z * 0.62f), new Vector3(0f, -2.1f, z * 0.34f)), pale);
                SiegeYard.Put(rods, "Ram", Foundry.Rod("crucible ram" + z, 8, 0.3f, 0.3f, new Vector3(0.34f, -0.3f, z * 0.36f), new Vector3(0.36f, -0.9f, z * 0.36f), new Vector3(0.34f, -1.4f, z * 0.34f)), iron);
            }
            SiegeYard.Put(rods, "Head", Foundry.Hull("crucible yoke head", new Foundry.Rib(-0.7f, 2.4f, 0.5f, 0.14f), new Foundry.Rib(0.7f, 2.4f, 0.5f, 0.14f)), iron, new Vector3(0f, -2.25f, 0f));
            for (int x = -1; x <= 1; x += 2)
            {
                SiegeYard.Put(rods, "Cheek", Foundry.Rod("crucible cheek" + x, 7, 0.26f, 0.32f, new Vector3(x * 1.1f, -2.3f, 0f), new Vector3(x * 1.72f, -2.9f, 0f), new Vector3(x * 1.72f, -4.05f, 0f)), iron);
                SiegeYard.Put(rods, "Trunnion", MeshKit.Prism(12, 0.42f, 0.5f), brass, new Vector3(x * 1.72f, -4.05f, 0f), new Vector3(0f, 90f, 0f));
            }
            Kitbash.Join(rods);
            s.Hang = Bones.Bend(arm, Vector3.forward, -70f, 70f, 0.75f, 0.55f);

            // The vat: a banded vessel that is also a barrel. Its mouth is at -z; at rest it hangs mouth up.
            Transform vat = SiegeYard.Node(arm, "Vat", new Vector3(0f, -4.05f, 0f)), v0 = SiegeYard.Node(vat, "Vessel", Vector3.zero);
            SiegeYard.Put(v0, "Shell", Foundry.Lathe("crucible vat", 22, new Vector2(1.5f, 0f), new Vector2(1.45f, 0.7f), new Vector2(1f, 1.2f), new Vector2(0f, 1.42f), new Vector2(-1.1f, 1.3f), new Vector2(-1.5f, 1.12f), new Vector2(-1.75f, 1.2f), new Vector2(-1.95f, 1.16f), new Vector2(-1.95f, 0.9f), new Vector2(-1.4f, 0.82f), new Vector2(-0.9f, 0.9f), new Vector2(0.4f, 0.9f), new Vector2(0.4f, 0f)), iron);
            foreach (float z in new[] { -0.9f, 0.1f, 0.9f }) SiegeYard.Put(v0, "Band", Foundry.Lathe("crucible vat band" + z, 22, new Vector2(-0.12f, 1.3f), new Vector2(-0.12f, 1.5f), new Vector2(0.12f, 1.5f), new Vector2(0.12f, 1.26f)), z == 0.1f ? brass : pale, new Vector3(0f, 0f, z));
            for (int k = 0; k < 6; k++) SiegeYard.Put(v0, "Rib", Foundry.Rod("crucible vat rib", 5, 0.09f, 0.09f, new Vector3(1.3f, 0f, 1f), new Vector3(1.48f, 0f, 0f), new Vector3(1.3f, 0f, -1.1f)), pale, Vector3.zero, new Vector3(0f, 0f, 30f + 60f * k));
            Kitbash.Join(v0);
            // Slots down the side that show how full it is, lit from the bottom up. They face you when the vat hangs, and look down when it fires.
            for (int k = 0; k < Gauges; k++) s.Gauge[k] = SiegeYard.Put(vat, "Gauge", MeshKit.Box(new Vector3(0.62f, 0.1f, 0.24f)), Look.Glow(White, 1f), new Vector3(0f, -1.46f, 0.72f - 0.4f * k)).GetComponent<MeshRenderer>();
            s.Melt = SiegeYard.Node(vat, "Melt", Vector3.zero);
            s.Surface = SiegeYard.Put(s.Melt, "Surface", Foundry.Lathe("crucible melt", 18, new Vector2(0f, 0.84f), new Vector2(-0.07f, 0.5f), new Vector2(-0.1f, 0f)), Look.Glow(White, 1f)).GetComponent<MeshRenderer>();
            s.Muzzle = SiegeYard.Node(vat, "Muzzle", new Vector3(0f, 0f, -2f));
            s.Glare = Signals.Light(s.Muzzle, "Glare", Look.HaloCard, new Vector3(0f, 0f, -0.1f), 4.4f);
            s.Tip = Bones.Bend(vat, Vector3.right, -12f, 95f, 1.3f, 0.75f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            bool late = Halved;
            // Left arm, right arm, on the beat of the works.
            foreach (Side s in sides)
            {
                yield return Pour(s, late);
                yield return Swing(late ? 1.9f : 2.2f, late);
            }
            if (late) yield return Both();
        }

        /// <summary>One vat filled, and fired down the hill it has made.</summary>
        IEnumerator Pour(Side s, bool late)
        {
            float fill = late ? 1.35f : 1.7f;
            level = false;
            tipTo = -s.S * Tipped;
            s.Stare = 0f;
            Lean(s.Down, late ? 2f : 1.6f, fill + PourJet.Warn + PourJet.Hold + 0.5f, Hot);
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.35f);
            bool shot = false;
            for (float t = 0f; t < fill; t += Time.deltaTime)
            {
                s.Fill = t / fill;
                // The hull's own guns, while the light arm rides high.
                if (!shot && t > fill * 0.4f) { shot = true; StartCoroutine(AimedBurst(Gun, late ? 4 : 3, 0.2f, 14f, () => State != St.Fight)); }
                yield return null;
            }
            s.Fill = 1f;
            yield return Fire(s, s.Down, late ? 0.3f : 0f);
            // It splashes: what comes off either side of the pour rolls on down the ring's plane past you.
            for (int k = -1; k <= 1; k += 2) Hurl(s.Down + k * (late ? 0.95f : 1.1f), Hot, 0.95f, 14f);
        }

        IEnumerator Fire(Side s, float at, float follow)
        {
            s.Jet = PourJet.Create(G.HazardRoot, s.Muzzle, at, follow, () => State == St.Fight, White, Hot);
            G.AddHazard(s.Jet);
            yield return Wait(PourJet.Warn);
            frame.Kick(new Vector3(0f, 0f, 3f), new Vector3(-10f, 0f, s.S * 12f));
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
            Juice.I.Shake(0.3f);
            for (float t = 0f; t < PourJet.Hold; t += Time.deltaTime) { s.Fill = 1f - t / PourJet.Hold; yield return null; }
            s.Fill = 0f;
        }

        /// <summary>Lightened, the beam swings back to level and hangs there a moment with its jaws open before the other end starts to fill.</summary>
        IEnumerator Swing(float seconds, bool late)
        {
            tipTo = 0f;
            level = true;
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.5f);
            yield return Wait(0.7f);
            yield return RingVolley(late ? 18 : 14, late ? 64f : 76f, 12f, G.Player.Angle + (Random.value < 0.5f ? -0.9f : 0.9f));
            yield return Wait(seconds - 0.9f);
            level = false;
        }

        /// <summary>From half its health on: both vats at once. The ring stays level and the pin stays bare, but both sides are taken: go to the top or the bottom.</summary>
        IEnumerator Both()
        {
            tipTo = 0f;
            level = true;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.5f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { foreach (Side s in sides) s.Fill = t / 1.2f; yield return null; }
            StartCoroutine(Fire(sides[0], Mathf.PI, 0f));
            yield return Fire(sides[1], 0f, 0f);
            yield return Wait(0.8f);
            level = false;
            yield return Wait(0.3f);
        }

        Vector3 Gun()
        {
            int i = Tunnel.Ring(G.Player.Angle).x < 0f ? 0 : 1;
            guns[i].Fire(0.4f);
            Effects.I.Muzzle(muzzles[i].position, Hot, 0.7f);
            AudioHub.I.Play(Sfx.Shot, 0.35f, 0.55f);
            return muzzles[i].position;
        }

        protected override void OnHalved()
        {
            frame.Kick(new Vector3(0f, -2f, 2f), new Vector3(12f, 0f, 20f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.4f);
            Effects.I.Debris(beam.position, Iron, 8, 1.4f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            Around.Fade(backlight, CurrentZ - Z);
            foreach (Skeleton.Turret g in guns) g.Track(G.Player.Position);
            tip.Tick(tipTo, 0.62f, 0.72f, dt);
            beam.localRotation = Forge.Turn(tip.At);
            bool bare = !dying && level && Mathf.Abs(tip.At) < 7f;
            CoreOpen = bare;
            jaw.Tick(bare || dying ? 1f : 0f, 2.6f, 0.8f, dt);
            for (int i = 0; i < 2; i++) jaws[i].localPosition = new Vector3(0f, (i == 0 ? 1f : -1f) * 0.95f * Mathf.Max(0f, jaw.At), 0.25f * Mathf.Max(0f, jaw.At));
            if (!dying)
            {
                // The hull is dragged over a little by the heavy end.
                frame.Lean = new Vector3(0f, 0f, tip.At * 0.22f);
                frame.Shift = new Vector3(-tip.At * 0.03f, -Mathf.Abs(tip.At) * 0.02f, 0f);
            }
            foreach (Side s in sides)
            {
                float bent = tip.At + frame.Lean.z;
                foreach (Skeleton.Hinge h in s.Beam) bent += h.Angle;
                s.Hang.Aim = -bent;
                bool fires = s.Jet != null && !s.Jet.Dead;
                s.Tip.Aim = fires || dying ? 4f : 90f;
                float full = Mathf.Clamp01(s.Fill);
                s.Melt.localPosition = new Vector3(0f, 0f, Mathf.Lerp(0.3f, -1.55f, full));
                Color heat = Color.Lerp(Hot * 0.5f, White * 1.5f, full);
                Look.Fade(s.Surface, heat, Color.black, 0.999f);
                Signals.Tint(s.Glare, White * (0.75f * full * full));
                for (int k = 0; k < Gauges; k++) Look.Fade(s.Gauge[k], Color.Lerp(Hot * 0.08f, White * 1.4f, Mathf.Clamp01(full * Gauges - k)), Color.black, 0.999f);
                // Metal runs out along the beam while the vat is filling, length by length, and drains after it.
                float running = fires || full <= 0f || full >= 1f ? 0f : 1f;
                for (int k = 0; k < Links; k++)
                {
                    Look.Fade(s.Run[k], Color.Lerp(Hot * 0.1f, White * 1.3f, running * Mathf.Clamp01(full * 8f - k)), Color.black, 0.999f);
                    if (soft > 0f) Look.Fade(s.Girder[k], Color.Lerp(Iron, new Color(1f, 0.3f, 0.06f), soft), Hot * (1.8f * soft), 0.999f);
                }
            }
            if (Halved && (smoke -= dt) < 0f) { smoke = 0.13f; Vfx.I.Burn(beam.TransformPoint(new Vector3(-2.6f, 0.6f, -0.4f)), 1.4f, Random.value); }
        }

        /// <summary>Both arms discharge at once. The beam goes red, sags at every joint, and folds down into its own fire.</summary>
        protected override IEnumerator Die()
        {
            tipTo = 0f;
            level = false;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.4f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { foreach (Side s in sides) s.Fill = Mathf.Max(s.Fill, t / 0.6f); yield return null; }
            foreach (Side s in sides)
            {
                Vfx.I.Fireball(s.Muzzle.position, 2.6f, White);
                Effects.I.Burst(s.Muzzle.position, Hot, 2.4f, 20, false);
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Flash(White, 0.35f);
            Juice.I.Shake(0.6f);
            frame.Kick(new Vector3(0f, 0f, 5f), new Vector3(-18f, 0f, 0f));
            float next = 0f;
            const float seconds = 2.9f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                soft = Mathf.Clamp01(t / 1.1f);
                float sag = Tunnel.EaseInOut(Mathf.Clamp01((t - 0.45f) / 2.1f));
                foreach (Side s in sides)
                {
                    s.Fill = Mathf.Max(0f, 1f - t * 1.6f);
                    // Softest where it is longest: the far joints go first and furthest.
                    for (int k = 0; k < Links; k++) s.Beam[k].Aim = -s.S * sag * (14f + 13f * k);
                }
                frame.Shift = new Vector3(0f, -2.6f * sag * sag, 0f);
                frame.Lean = new Vector3(16f * sag, 0f, 5f * sag);
                if (t >= next)
                {
                    next = t + Mathf.Lerp(0.26f, 0.09f, t / seconds);
                    Side s = sides[Random.Range(0, 2)];
                    Vector3 at = s.Girder[Random.Range(0, Links)].transform.TransformPoint(new Vector3(s.S * Link * Random.value, 0f, -0.5f));
                    Vfx.I.Fireball(at, Random.Range(0.8f, 1.7f), Hot);
                    Effects.I.Sparks(at, White, 6);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.6f, 0.9f));
                    Juice.I.Shake(0.14f);
                }
                yield return null;
            }
            Blast(6.5f);
        }
    }

    /// <summary>
    /// The Crucible's shot (RSG-T137): a rope of molten metal from the mouth of a vat on to one place on the ring, that splashes up and out where it lands.
    /// The place is marked first, and only the pour itself kills. It can creep after you while it runs, slower than you fly.
    /// </summary>
    public sealed class PourJet : Hazard
    {
        internal const float Warn = 1.1f, Hold = 0.95f;
        const float Half = 0.4f, Reaches = 0.16f;
        const int Beads = 26;
        readonly Transform[] beads = new Transform[Beads];
        readonly MeshRenderer[] glow = new MeshRenderer[2];
        Transform from;
        MeshRenderer mark;
        System.Func<bool> on;
        float angle, follow, age;
        Color white, hot;

        internal static PourJet Create(Transform parent, Transform from, float angle, float follow, System.Func<bool> on, Color white, Color hot)
        {
            var p = new GameObject("Pour").AddComponent<PourJet>();
            p.transform.SetParent(parent, false);
            p.from = from; p.angle = Tunnel.Wrap(angle); p.follow = follow; p.on = on; p.white = white; p.hot = hot;
            Material melt = Skins.Of(Surface.Molten, new Color(0.9f, 0.5f, 0.2f), 2.2f, 0.9f, new Color(2.6f, 1.5f, 0.5f));
            for (int i = 0; i < Beads; i++) p.beads[i] = MeshKit.Child(p.transform, "Metal", MeshKit.Ico(1f, 2, 0.16f, i % 4), melt, Vector3.zero, Vector3.zero).transform;
            for (int i = 0; i < 2; i++) p.glow[i] = Signals.Light(p.transform, "Heat", Signals.Ribbon);
            p.mark = MeshKit.Child(p.transform, "Mark", MeshKit.Arc(0.93f, 1.07f, -Half, Half * 2f, 7, 0.02f), Signals.Marking, new Vector3(0f, 0f, 0.4f), Vector3.zero, Tunnel.RingRadius).GetComponent<MeshRenderer>();
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.6f);
            p.Draw();
            return p;
        }

        bool Pours => age > Warn && age < Warn + Hold;
        /// <summary>From the moment its head is on the ring until the last of its tail is off it: whenever there is metal there.</summary>
        bool Lands => age > Warn + Reaches * 0.75f && age < Warn + Hold + Reaches;

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (!on() || age > Warn + Hold + Reaches) { Remove(); return; }
            if (Pours && follow > 0f) angle = Tunnel.Wrap(angle + Mathf.Clamp(Tunnel.Delta(angle, game.Player.Angle), -follow * dt, follow * dt));
            if (Lands && game.Player.Alive && Mathf.Abs(Tunnel.Delta(angle, game.Player.Angle)) < Half) game.PlayerCrash();
            if (Lands && Random.value < dt * 24f) Effects.I.Sparks(Tunnel.Ring(angle) + (Vector3)Random.insideUnitCircle * 1.4f, white, 3);
            Draw();
        }

        /// <summary>Along the rope: to 0.8 it falls from the vat to the ring, and past that it is thrown up outward off it, away from you.</summary>
        Vector3 Along(float u, Vector3 a)
        {
            Vector3 ring = Tunnel.Ring(angle), outward = ring / Tunnel.RingRadius;
            if (u < 0.8f)
            {
                float k = u / 0.8f;
                return Vector3.Lerp(a, ring, k) + outward * (1.5f * Mathf.Sin(k * Mathf.PI) * (1f - k));
            }
            float o = (u - 0.8f) / 0.2f;
            return ring + outward * (5f * o) + new Vector3(0f, 0f, 2.4f * o);
        }

        void Draw()
        {
            Vector3 a = from.position;
            // Its head runs out from the vat, and when the vat is empty its tail runs after it.
            float head = Mathf.Clamp01((age - Warn) / Reaches), tail = Mathf.Clamp01((age - Warn - Hold) / Reaches);
            for (int i = 0; i < Beads; i++)
            {
                float u = Mathf.Repeat((i + 0.5f) / Beads + age * 1.9f, 1f);
                bool shown = age > Warn && u < head && u >= tail;
                if (beads[i].gameObject.activeSelf != shown) beads[i].gameObject.SetActive(shown);
                if (!shown) continue;
                Vector3 at = Along(u, a), d = Along(Mathf.Min(1f, u + 0.02f), a) - at;
                float wide = u < 0.8f ? Mathf.Lerp(0.72f, 1.6f, u / 0.8f) : Mathf.Lerp(1.6f, 0.4f, (u - 0.8f) / 0.2f);
                beads[i].SetPositionAndRotation(at, d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d) * Quaternion.Euler(0f, 0f, i * 47f) : Quaternion.identity);
                beads[i].localScale = new Vector3(wide, wide, wide * 1.35f);
            }
            Vector3 to = Tunnel.Ring(angle) - a;
            for (int i = 0; i < 2; i++)
            {
                glow[i].enabled = age > Warn && tail <= 0f;
                glow[i].transform.SetPositionAndRotation(a, Quaternion.LookRotation(to, Vector3.back));
                glow[i].transform.localScale = new Vector3(i == 0 ? 7f : 3.6f, 1f, Mathf.Max(0.01f, to.magnitude * head));
                Signals.Tint(glow[i], (i == 0 ? hot : white) * 0.45f);
            }
            mark.transform.localRotation = Forge.Turn(angle * Mathf.Rad2Deg);
            // One that creeps after you takes its mark along, so that the metal is never outside it.
            mark.enabled = age < Warn + Reaches ? Mathf.Repeat(age * Mathf.Lerp(4f, 12f, age / Warn), 1f) < 0.55f : follow > 0f;
        }

        public override bool Threatens(float a, float within)
            => Mathf.Abs(Tunnel.Delta(angle, a)) < Half + 0.08f + follow * 0.3f && age + within > Warn && age < Warn + Hold + Reaches;
        public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game) => false;
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
