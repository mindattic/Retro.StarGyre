using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 73, THE GOVERNOR: a sentry ship that keeps the hall to its speed (RSG-T138). A stock spired warship stands on its stern in the middle
    /// of the Round, with a turned mast on its bow: a bearing on it carries two armoured gun spheres on jointed arms, folded up beside it, and a heavy collar slides over
    /// the reactor throat at its crown. Then it bows, crown toward you, and puts both spheres down on the ring's own plane. How far out they swing
    /// goes by how fast you circle: fly hard and they are on the ring with you, creep and they hang in, and the collar slides off the throat.
    /// </summary>
    public sealed class GovernorShip : KitBoss
    {
        static readonly Color Fire = new Color(1f, 0.48f, 0.2f), Red = new Color(1f, 0.1f, 0.05f), Amber = new Color(1f, 0.66f, 0.24f);
        const float Hinge = 4.4f, Out = 1.45f, Crown = 6.7f;     // up the mast: the arms' pins, how far off its middle they are, and the throat
        const float Bone = 5.9f, Length = 16.5f;
        const float Stout = 1.5f;                                // how much heavier than it is long everything on the mast is
        const float Tilted = 34f;                                 // how far over it stands when it is not bowed
        const float Down = 13.1f;                                // how far off its middle is when it has bowed
        const float Hung = 4.2f, Shut = 5.3f;                    // how far out the spheres hang, and where the collar begins to climb again

        readonly Skeleton.Limb[] arms = new Skeleton.Limb[2];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly Transform[] uppers = new Transform[2], spheres = new Transform[2], muzzles = new Transform[2], sleeves = new Transform[2], rods = new Transform[2], shells = new Transform[2];
        readonly MeshRenderer[] bands = new MeshRenderer[2];
        Transform ship, rotor, collar;
        MeshRenderer hoop;
        Material hull, plate, steel, iron;
        Skeleton.Spring slide, tip;
        FlyRate rate;
        Watch watch;
        float bow, reach, spin, turned;
        bool wantBow, dying, torn, placed;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.4f;
        protected override bool HullTurns => false;
        /// <summary>What there is to hit is the throat, at the top of the mast.</summary>
        protected override Vector3 BodyPos => placed ? ship.TransformPoint(P(0f, 0f, Crown)) : base.BodyPos;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("governor " + key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        /// <summary>The ship lies along its own z, its bow and its mast to +z.</summary>
        protected override void Build()
        {
            hull = Skins.Of(Surface.Plate, new Color(0.24f, 0.22f, 0.2f), 2.6f, 0.07f);
            plate = Skins.Of(Surface.Plate, new Color(0.46f, 0.34f, 0.18f), 2f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.5f, 0.52f, 0.56f), 1.6f, 0.08f);
            iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.095f, 0.09f), 1.8f, 0.05f);
            Body.Radius = 1.4f;
            ship = NewNode("Governor");
            BuildMast();
            rotor = Joint(ship, "Rotor", P(0f, 0f, Hinge));
            BuildRotor();
            for (int i = 0; i < 2; i++) BuildArm(i);
            BuildCollar();
            hoop = MeshKit.Child(NewNode("Reach"), "Hoop", MeshKit.Arc(0.988f, 1.012f, 0f, Tunnel.TwoPi, 72, 0.02f), Signals.Marking, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            hoop.enabled = false;
            slide.At = Crown;
        }

        void BuildMast()
        {
            if (!Smith.Ship(Joint(ship, "Hull", P(0f, 0f, 3.6f - Length * 0.5f)), "CraizanStar", 6, Livery.Grey, Length, 0.9f, 2.1f))
            {
                Bit(ship, "Hull", Foundry.Hull("governor hull", Rib(-14f, 2f, 1.4f, 0.4f), Rib(-9f, 6f, 2.6f, 0.9f), Rib(-3f, 4.4f, 2.4f, 0.8f), Rib(3.4f, 1.4f, 1.2f, 0.3f)), hull);
                for (int s = -1; s <= 1; s += 2) Bit(ship, "Spire", Foundry.Hull("governor spire", Rib(-9f, 1.1f, 1.2f, 0.25f), Rib(-3f, 0.9f, 1.4f, 0.2f), Rib(4f, 0.1f, 0.2f, 0.04f)), plate, P(s * 2.9f, 0f, 0f), P(0f, s * 6f, 0f));
            }
            Transform m = Joint(ship, "Mast", default);
            m.localScale = P(Stout, Stout, 1f);
            Bit(m, "Step", Foundry.Hull("governor step", Rib(0.8f, 1.5f, 1.3f, 0.3f), Rib(2.4f, 1.6f, 1.5f, 0.4f), Rib(3.5f, 1.2f, 1.2f, 0.36f)), hull);
            Bit(m, "Shaft", Turned("shaft", 18, 2.6f, 0f, 2.6f, 0.66f, 3.5f, 0.6f, 3.55f, 0.72f, 3.75f, 0.72f, 3.8f, 0.5f, 5f, 0.5f, 5.05f, 0.6f, 5.2f, 0.6f, 5.25f, 0.5f, 5.9f, 0.5f, 5.95f, 0.74f, 6.1f, 0.74f, 6.15f, 0f), steel);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("SpaceExcalibur_Armor_02", plate).Fill(0.3f, 1.2f, 2.2f).Mirror(s < 0).Put(m, P(s * 0.86f, 0f, 2f));
                Of("Bridge_Truss", steel).Fill(0.3f, 3f, 0.3f).Put(m, P(s * 0.72f, 0.5f, 1.6f), P(90f, 0f, 0f));
                Of("VoidWhale_Parts_Pipe", iron).Fill(0.18f, 2.6f, 0.18f).Put(m, P(s * 0.45f, 0.78f, 2f), P(90f, 0f, 0f));
            }
            // The cage round the throat, and the finial over it.
            for (int k = 0; k < 6; k++) Bit(m, "Post", Foundry.Rod("governor post", 6, 0.07f, 0.07f, P(0.66f, 0f, 6.05f), P(0.74f, 0f, 6.7f), P(0.6f, 0f, 7.3f)), steel, default, P(0f, 0f, k * 60f));
            Bit(m, "Finial", Turned("finial", 18, 7.2f, 0f, 7.2f, 0.66f, 7.32f, 0.76f, 7.44f, 0.6f, 7.6f, 0.34f, 8f, 0.12f, 8.3f, 0f), iron);
            Kitbash.Join(m);
            Transform seat = Joint(ship, "Throat seat", P(0f, 0f, Crown));
            Heart("Reactor throat", 220, Fire, 0.3f);
            Ride(Core, seat);
            for (int k = 0; k < 4; k++) Lamp(Core.T, Turned("throat" + k % 2, 14, -0.12f, 0.3f, -0.08f, k % 2 == 0 ? 0.76f : 0.62f, 0.08f, k % 2 == 0 ? 0.76f : 0.62f, 0.12f, 0.3f), P(0f, 0f, (k - 1.5f) * 0.27f));
        }

        void BuildRotor()
        {
            Transform r = Joint(rotor, "Head", default);
            r.localScale = P(Stout, Stout, 1.3f);
            Bit(r, "Bearing", Turned("bearing", 20, -0.42f, 0.5f, -0.42f, 0.74f, -0.3f, 0.86f, 0.3f, 0.86f, 0.42f, 0.74f, 0.42f, 0.5f), iron);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = -1; k <= 1; k += 2) Bit(r, "Cheek", Foundry.Hull("governor cheek", Rib(0f, 0.14f, 0.7f, 0.05f), Rib(0.5f, 0.14f, 0.56f, 0.05f), Rib(0.76f, 0.12f, 0.3f, 0.04f)), plate, P(s * 0.55f, k * 0.36f, 0f), P(0f, s * 90f, 0f));
                Of("Bridge_TurretLock", steel).Fill(0.7f, 0.4f, 0.5f).Put(r, P(0f, s * 0.9f, 0f), P(0f, 0f, s > 0 ? 0f : 180f));
            }
            Kitbash.Join(r);
        }

        void BuildArm(int i)
        {
            float s = i == 0 ? 1f : -1f;
            Transform upper = uppers[i] = Joint(rotor, "Arm " + i, P(s * Out, 0f, 0f)), lower = Joint(upper, "Lower", P(0f, 0f, Bone)), hand = spheres[i] = Joint(lower, "Sphere", P(0f, 0f, Bone));
            Bit(upper, "Pin", Turned("pin", 12, -0.62f, 0f, -0.62f, 0.36f, 0.62f, 0.36f, 0.62f, 0f), steel, default, P(90f, 0f, 0f));
            for (int k = -1; k <= 1; k += 2) Bit(upper, "Rail", Foundry.Hull("governor rail", Rib(-0.3f, 0.36f, 0.8f, 0.1f), Rib(1.6f, 0.44f, 1.14f, 0.12f), Rib(4.2f, 0.4f, 0.96f, 0.12f), Rib(Bone, 0.3f, 0.7f, 0.1f)), hull, P(k * 0.36f, 0f, 0f));
            for (int k = 0; k < 4; k++) Of("Bridge_TurretLock", k % 2 == 0 ? steel : plate).Fill(0.8f, 0.8f, 0.7f).Put(upper, P(0f, 0.1f, 0.9f + k * 1.3f));
            for (int k = -1; k <= 1; k += 2) Of("SpaceExcalibur_Armor_02", plate).Fill(0.3f, 1.2f, 2.8f).Mirror(k < 0).Put(upper, P(k * 0.62f, 0f, 2.4f));
            Kitbash.Join(upper, lower);
            Of("Cylinderical_Joint", steel).Fill(1.2f, 1.3f, 1.2f).Put(lower);
            Bit(lower, "Boom", Foundry.Hull("governor boom", Rib(0f, 0.7f, 0.7f, 0.18f), Rib(1f, 0.94f, 1.02f, 0.24f), Rib(3.6f, 0.76f, 0.8f, 0.2f), Rib(Bone - 0.7f, 0.6f, 0.56f, 0.14f)), plate);
            Bit(lower, "Ram", Turned("ram", 8, 0f, 0f, 0f, 0.2f, 2f, 0.2f, 2f, 0.12f, 4.4f, 0.12f, 4.4f, 0f), steel, P(0f, 0.62f, 0.2f));
            Bit(lower, "Hose", Foundry.Rod("governor hose", 6, 0.1f, 0.1f, P(0.3f, -0.4f, 0.2f), P(0.5f, -0.6f, 2f), P(0.36f, -0.5f, 3.8f), P(0.3f, -0.2f, 5f)), iron);
            Kitbash.Join(lower, hand);

            // The sphere: a gun-house turned from solid, belted and plated, and its gun in a mantlet on the one side.
            Transform shell = Joint(hand, "House", default);
            Bit(shell, "Ball", Turned("ball", 22, -1.1f, 0f, -1.1f, 0.34f, -0.9f, 0.62f, -0.6f, 0.92f, -0.2f, 1.08f, -0.12f, 1f, 0.12f, 1f, 0.2f, 1.08f, 0.6f, 0.92f, 0.9f, 0.6f, 1.05f, 0f), iron);
            for (int k = 0; k < 6; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, k * 60f);
                Of("SpaceSphinx_ShieldPlate", k % 2 == 0 ? plate : hull).Fill(0.8f, 0.2f, 0.8f).Put(shell, q * P(0f, 0.93f, 0.52f), (q * Quaternion.Euler(34f, 0f, 0f)).eulerAngles);
                Of("SpaceExcalibur_Armor_01", k % 2 == 0 ? hull : plate).Fill(0.2f, 0.7f, 0.7f).Put(shell, q * P(0f, 0.93f, -0.52f), (q * Quaternion.Euler(-34f, 0f, 90f)).eulerAngles);
            }
            Kitbash.Join(shell);
            bands[i] = Bit(hand, "Belt", Turned("belt", 22, -0.1f, 0.98f, -0.08f, 1.06f, 0.08f, 1.06f, 0.1f, 0.98f), Look.Glow(Amber, 1f)).GetComponent<MeshRenderer>();
            shells[i] = Joint(hand, "Cap", P(0f, 0f, -0.95f));
            Of("SpaceSphinx_ShieldPlate", plate).Fill(1f, 0.24f, 1f).Put(shells[i], default, P(-90f, 0f, 0f));
            Kitbash.Join(shells[i]);
            Transform mount = Joint(hand, "Mount", P(0f, 0f, 0.7f)), barrel = Joint(mount, "Barrel", default);
            Bit(barrel, "Mantlet", Foundry.Hull("governor mantlet", Rib(-0.1f, 0.7f, 0.6f, 0.16f), Rib(0.4f, 0.6f, 0.5f, 0.14f), Rib(0.6f, 0.4f, 0.36f, 0.1f)), plate);
            for (int k = -1; k <= 1; k += 2) Bit(barrel, "Tube", Turned("tube", 10, 0f, 0f, 0f, 0.12f, 1f, 0.1f, 1.05f, 0.14f, 1.3f, 0.14f, 1.3f, 0.07f, 1.1f, 0f), steel, P(k * 0.15f, 0f, 0.4f));
            Kitbash.Join(barrel);
            muzzles[i] = Joint(barrel, "Muzzle", P(0f, 0f, 1.75f));
            guns[i] = Bones.Gun(mount, barrel, 170f, 80f, 80f, 260f);
            arms[i] = Bones.Arm(upper, lower, hand, 1.7f, 0.85f);
            arms[i].Elbow = Vector3.forward;
            arms[i].Reach = P(s * 3.1f, 0f, 0.7f);
        }

        /// <summary>The collar, and the two links that run from it to the arms: a sleeve on the one, a rod on the other, sliding in it.</summary>
        void BuildCollar()
        {
            collar = Joint(rotor, "Collar", P(0f, 0f, Crown - Hinge));
            Bit(collar, "Sleeve", Turned("collar", 20, -0.72f, 1.2f, -0.72f, 1.4f, -0.5f, 1.6f, -0.2f, 1.6f, -0.14f, 1.46f, 0.14f, 1.46f, 0.2f, 1.6f, 0.5f, 1.6f, 0.72f, 1.34f, 0.72f, 1.2f), plate);
            Bit(collar, "Bore", Turned("bore", 20, 0.72f, 1.2f, -0.72f, 1.2f), iron);
            for (int k = 0; k < 4; k++) Of("SpaceExcalibur_Armor_02", hull).Fill(1.5f, 0.4f, 1.7f).Put(collar, Quaternion.Euler(0f, 0f, 45f + k * 90f) * P(0f, 1.62f, 0f), P(0f, 0f, 45f + k * 90f));
            for (int k = 0; k < 8; k++) Of("Bridge_TurretLock", k % 2 == 0 ? steel : iron).Fill(0.44f, 0.3f, 1f).Put(collar, Quaternion.Euler(0f, 0f, k * 45f + 22.5f) * P(0f, 1.62f, 0f), P(0f, 0f, k * 45f + 22.5f));
            Kitbash.Join(collar);
            for (int i = 0; i < 2; i++)
            {
                sleeves[i] = Joint(collar, "Link " + i, P(i == 0 ? 1.55f : -1.55f, 0f, -0.4f));
                Bit(sleeves[i], "Tube", Turned("link tube", 10, -0.1f, 0f, -0.1f, 0.24f, 1.7f, 0.2f, 1.7f, 0f), iron);
                rods[i] = Joint(uppers[i], "Rod", P(0f, 0f, 3.6f));
                Bit(rods[i], "Rod", Turned("link rod", 8, -0.1f, 0f, -0.1f, 0.2f, 0.05f, 0.12f, 1.8f, 0.12f, 1.8f, 0f), steel);
            }
        }

        // ---------------------------------------------------------------- how it moves

        /// <summary>How far through the ring's plane the spheres are: 1 when they are down on it.</summary>
        bool Level => reach > 0.97f && bow > 0.99f;
        float Wounded => Core == null || Core.Max <= 0 ? 0f : Mathf.Clamp01(1f - Core.Hp / (float)Core.Max);
        float Pace => 1.1f + 0.75f * Wounded;

        protected override void Pose(float dt)
        {
            rate.Tick(dt, G.Player);
            // Down: it bows, and only then puts its arms out toward you. Up: it takes them back first.
            bow = Mathf.MoveTowards(bow, wantBow || reach > 0.02f ? 1f : 0f, dt / 1f);
            reach = Mathf.MoveTowards(reach, wantBow && bow > 0.98f ? 1f : 0f, dt / 0.8f);
            float b = Tunnel.EaseInOut(bow), r = Tunnel.EaseInOut(reach);
            tip.Tick(dying ? 0f : (1f - b) * 4f * Mathf.Sin(FightTime * 0.8f), 1f, 0.6f, dt);
            // Standing, it leans right over with its deck to you, stern low on one side and mast high on the other.
            Quaternion stood = Quaternion.AngleAxis(-Tilted, Vector3.forward) * Quaternion.Euler(-100f, 0f, 0f);
            Vector3 at = Vector3.Lerp(stood * P(0f, 0f, 1.2f) + P(0f, 0f, CurrentZ + 3f), P(0f, 0f, Down), b);
            ship.SetPositionAndRotation(at, Quaternion.Slerp(stood, Quaternion.Euler(-180f, 0f, 0f), b) * Quaternion.Euler(0f, tip.At, 0f));
            placed = true;

            float want = dying ? (torn ? 0f : 9f) : Pace * Mathf.Lerp(0.6f, 1f, b);
            spin = Mathf.MoveTowards(spin, want, dt * (dying ? 5f : 1.6f));
            turned -= spin * dt;
            rotor.localRotation = Quaternion.Euler(0f, 0f, turned * Mathf.Rad2Deg);

            float wide = Level ? rate.Out(Hung) : Hung;
            // At rest its arms are folded straight up beside the mast, elbows over its head, the spheres in at its shoulders.
            Vector3 rest = P(3.1f + 0.5f * Wounded, 0f, 0.7f + 0.15f * Mathf.Sin(FightTime * 0.9f)), down = P(wide, 0f, Down - Hinge);
            for (int i = 0; i < 2; i++)
            {
                if (torn) break;
                float s = i == 0 ? 1f : -1f;
                Vector3 to = Vector3.Lerp(rest, down, r);
                if (reach > 0f && reach < 1f) to.x = Mathf.Min(to.x, Mathf.Lerp(rest.x, Hung, Mathf.Clamp01(r * 3f)));
                // Running away with itself, it throws them out level, past where they were ever meant to go.
                if (dying && reach <= 0f) to = Vector3.Slerp(rest, P(12f, 0f, -0.5f), spin / 8.5f);
                arms[i].Reach = P(s * to.x, 0f, to.z);
                arms[i].Elbow = P(s * r, 0f, 1f - r);
                if (!guns[i].Limp) guns[i].Track(PlayerReady && reach <= 0f ? G.Player.Position : spheres[i].position + Vector3.back * 30f);
                Vector3 link = uppers[i].TransformPoint(P(0f, 0f, 3.6f));
                Vector3 run = link - sleeves[i].position;
                if (run.sqrMagnitude > 0.01f)
                {
                    sleeves[i].rotation = Quaternion.LookRotation(run, ship.up);
                    rods[i].rotation = Quaternion.LookRotation(-run, ship.up);
                }
            }

            // Hot when they are out far enough to be on the ring with you.
            float far = torn ? 0f : Swung(), hot = Level ? Mathf.Clamp01((far - Hung - 0.3f) / 1.4f) : 0f;
            for (int i = 0; i < 2; i++) if (bands[i] != null) Signals.Tint(bands[i], Color.Lerp(Amber, Red, hot) * (dying ? 0.1f : 0.9f + 1.6f * hot));
            hoop.enabled = Level && !dying;
            if (hoop.enabled)
            {
                hoop.transform.localScale = P(far, far, 1f);
                Signals.Tint(hoop, Color.Lerp(Amber * 0.35f, Red * 0.9f, hot));
            }

            bool open = !dying && State == St.Fight && Level && far < Shut;
            slide.Tick(open ? 5.45f : Crown, 2.2f, 0.7f, dt);
            collar.localPosition = P(0f, 0f, Mathf.Clamp(slide.At, 5.3f, 6.85f) - Hinge);
            CoreOpen = open && slide.At < 6.1f;
        }

        /// <summary>How far out from the lane's middle the spheres really are, wherever their arms have got to.</summary>
        float Swung() => Mathf.Max(((Vector2)spheres[0].position).magnitude, ((Vector2)spheres[1].position).magnitude);

        /// <summary>Would a sphere be on a ship here, at some time in so many seconds, if they stay as far out as they are or are going to be?</summary>
        bool Sweeps(float angle, float within)
        {
            if (!Level || torn || Mathf.Max(Swung(), rate.Out(Hung)) < Shut) return false;
            foreach (Transform s in spheres)
            {
                // Bowed, its own z runs up the tunnel at you, so they go round the way angles are counted.
                float a = Tunnel.AngleOf(s.position), ahead = Mathf.Repeat(Tunnel.Delta(a, angle), Tunnel.TwoPi);
                if (ahead < spin * within + 0.45f || ahead > Tunnel.TwoPi - 0.45f) return true;
            }
            return false;
        }

        /// <summary>Tells whoever flies by what is coming where the spheres are; what they touch, they kill by being there.</summary>
        sealed class Watch : Hazard
        {
            public GovernorShip Of;
            public override void Tick(float dt, Game game) { if (Of == null || Of.dying) Remove(); }
            public override bool Threatens(float angle, float within) => Of != null && Of.Sweeps(angle, within);
            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        }

        // ---------------------------------------------------------------- what it does

        IEnumerator Bow()
        {
            Warn();
            wantBow = true;
            while (!Level) yield return null;
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.5f);
            Juice.I.Shake(0.15f);
            if (watch != null && !watch.Dead) yield break;
            var go = new GameObject("Governor watch");
            go.transform.SetParent(G.HazardRoot, false);
            watch = go.AddComponent<Watch>();
            watch.Of = this;
            G.AddHazard(watch);
        }

        IEnumerator Rise()
        {
            wantBow = false;
            while (bow > 0.01f) yield return null;
        }

        /// <summary>Bowed, it only ever asks for a step to one side at a time: anyone who runs from it brings the spheres down on himself.</summary>
        IEnumerator Correct(int times)
        {
            for (int i = 0; i < times; i++)
            {
                yield return Wait(1.1f);
                float at = PlayerReady ? G.Player.Angle : 0f;
                if (i % 3 == 1) yield return AimedBurst(() => CentrePos, Halved ? 5 : 4, 0.42f, 11f);
                else if (i % 3 == 2) yield return Until(Wire(at - 0.4f, at + 0.4f, true, Fire, 1.5f, 0.45f));
                else
                {
                    if (Halved) Column(Tunnel.Wrap(at + Mathf.PI), 0.4f, Fire, 1.5f, 0.5f);
                    yield return Until(Column(at, 0.4f, Fire, 1.5f, 0.5f));
                }
            }
            yield return Wait(1f);
        }

        protected override IEnumerator Round()
        {
            int n = 0;
            yield return Wait(0.5f);
            yield return AimedBurst(() => { int i = n++ % 2; guns[i].Fire(0.3f); return muzzles[i].position; }, Halved ? 8 : 6, 0.24f, 17f);
            yield return Wait(0.7f);
            yield return RingVolley(16, 70f, 14f);
            yield return Wait(1.3f);
            yield return Bow();
            yield return Correct(Halved ? 5 : 4);
            yield return Rise();
        }

        protected override void OnHalved()
        {
            for (int i = 0; i < 2; i++)
            {
                Effects.I.Burst(shells[i].position, Fire, 1.4f, 12, false);
                Bones.Shed(shells[i], (shells[i].position - CentrePos).normalized * 5f + Vector3.forward * 4f);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.8f);
            Bones.Jolt(0.6f);
        }

        /// <summary>It has nothing left to hold it: it stands up and runs away with itself, the arms go past their stops and tear off, and it winds down and stops.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            wantBow = false;
            foreach (Skeleton.Turret g in guns) g.Limp = true;
            AudioHub.I.Play(Sfx.Warning, 0.8f, 1.5f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                if (Random.value < Time.deltaTime * 26f) Effects.I.Sparks(rotor.position, Fire, 4);
                yield return null;
            }
            torn = true;
            for (int i = 0; i < 2; i++)
            {
                Vector3 out_ = Vector3.ProjectOnPlane(spheres[i].position - rotor.position, ship.forward).normalized;
                Effects.I.Burst(uppers[i].position, Fire, 2f, 16, false);
                // Off at a tangent, and away from you.
                Bones.Shed(uppers[i], out_ * 9f + Vector3.Cross(out_, ship.forward) * 6f + Vector3.forward * 12f);
                sleeves[i].gameObject.SetActive(false);
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.9f);
            Juice.I.Shake(0.5f);
            Railscape rail = Railscape.I;
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                // Everything it kept to its speed winds down with it.
                if (rail != null) rail.SpeedScale = Mathf.Lerp(1f, 0.12f, Tunnel.EaseInOut(t / 2f));
                if (Random.value < Time.deltaTime * 14f * (1f - t / 2.2f)) Effects.I.Sparks(rotor.position, Fire, 3);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f);
            yield return Wait(0.5f);
            if (rail != null) rail.SpeedScale = 1f;
            Blast(5f);
        }
    }
}
