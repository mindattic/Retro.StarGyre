using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 64, THE REPEATER: the Cordon's signal warship (RSG-T136). A stock red long-nosed fighter hull drawn out by a spine that forks behind it, folding
    /// antenna fins down both tines, nine wave cannon along its back and one heavy coil hung between the tines at the stern. It sends one
    /// ring volley three times with the way through in the same place, and each time that is half as wide. The coil is what sends it again, and it opens
    /// between one sending and the next on the far side of the ring from the way through: hurt it enough and the rest never goes out.
    /// </summary>
    public sealed class SignalShip : KitBoss
    {
        static readonly Color Signal = new Color(1f, 0.22f, 0.16f), Pale = new Color(1f, 0.72f, 0.6f);
        const float Stern = -7.6f;                      // where the coil hangs, along the ship
        const float Drain = 0.13f;                      // how much of the coil's life breaks a sending off
        const int Guns = 9, Fins = 10;
        static readonly float[] Room = { 0.95f, 0.5f, 0.31f };       // half the way through: each about half of the last, and still wide enough for the wings

        readonly Skeleton.Turret[] guns = new Skeleton.Turret[Guns];
        readonly Transform[] muzzles = new Transform[Guns];
        readonly Skeleton.Hinge[] fins = new Skeleton.Hinge[Fins], covers = new Skeleton.Hinge[4];
        readonly MeshRenderer[] tapes = new MeshRenderer[Fins];
        Transform ship, coil, rotor;
        MeshRenderer way;
        Material hull, plate, steel, iron;
        Skeleton.Spring roll;
        float gap = Mathf.PI * 0.5f, facing = Mathf.PI * 0.5f, charge, spin, dark, opened, sag, wayFor;
        int sent, before;
        bool sending, dying, placed;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.27f;
        protected override bool HullTurns => false;
        /// <summary>What there is to hit is the coil, and that is out at the stern.</summary>
        protected override Vector3 BodyPos => placed ? coil.position : base.BodyPos;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);
        static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe("signal ship " + key, sides, line);
        }

        // ---------------------------------------------------------------- the body

        /// <summary>The ship lies along its own z, bow to +z, its deck and its fins to +y.</summary>
        protected override void Build()
        {
            hull = Skins.Of(Surface.Plate, new Color(0.34f, 0.07f, 0.06f), 2.6f, 0.08f);
            plate = Skins.Of(Surface.Plate, new Color(0.5f, 0.12f, 0.09f), 2f, 0.08f);
            steel = Skins.Of(Surface.Plate, new Color(0.46f, 0.47f, 0.5f), 1.6f, 0.08f);
            iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.095f, 0.1f), 1.8f, 0.05f);
            Body.Radius = 1.75f;
            BodyOut = 0.4f;          // it is off the middle, and has to be gone round to
            ship = NewNode("Signal ship");
            BuildHull();
            for (int i = 0; i < Fins; i++) BuildFin(i);
            for (int i = 0; i < Guns; i++) BuildGun(i);
            BuildCoil();
            Piece bow = AddPiece("Bow", 0f, 0f, 1.5f);
            Ride(bow, Joint(ship, "Bow seat", P(0f, 0f, 4.6f)));
            way = MeshKit.Child(NewNode("Way through"), "Mark", MeshKit.Arc(0.965f, 1.035f, -1f, 2f, 24, 0.02f), Signals.Marking, P(0f, 0f, 0.4f), Vector3.zero, Tunnel.RingRadius).GetComponent<MeshRenderer>();
            way.enabled = false;
        }

        void BuildHull()
        {
            if (Kitbash.Real && Fleet.Make(ship, "AstroEagle", 7, Livery.Red, 8f, 1f) is Transform stock) stock.localPosition = P(0f, 0f, 3f);
            else
            {
                Bit(ship, "Hull", Foundry.Hull("signal hull", Rib(-1f, 1.8f, 1.3f, 0.4f), Rib(2f, 2.2f, 1.4f, 0.4f), Rib(4.6f, 1.2f, 1f, 0.3f), Rib(7f, 0.2f, 0.2f, 0.05f)), hull);
                for (int s = -1; s <= 1; s += 2) Bit(ship, "Wing", Foundry.Hull("signal wing", Rib(-0.6f, 2.6f, 0.24f, 0.08f), Rib(2f, 1.6f, 0.2f, 0.06f), Rib(3.4f, 0.3f, 0.1f, 0.03f)), plate, P(s * 1.8f, 0f, 0f));
            }
            Transform w = Joint(ship, "Spine", default);
            Bit(w, "Keel", Foundry.Hull("signal keel", Rib(-3f, 1.3f, 0.9f, 0.24f), Rib(-1f, 1.5f, 1.1f, 0.3f), Rib(1.6f, 1f, 0.8f, 0.24f)), hull);
            Of("Cylinderical_CoreShort", steel).Fill(1.9f, 1.5f, 1f).Put(w, P(0f, 0f, -2.6f));
            for (int s = -1; s <= 1; s += 2)
            {
                // The fork: a tine each side, bowed out and in again round the coil.
                Bit(w, "Tine", Foundry.Rod("signal tine" + s, 8, 0.36f, 0.2f, P(s * 0.5f, 0f, -2.4f), P(s * 1.5f, 0f, -3.8f), P(s * 2f, 0f, -5.6f), P(s * 2.1f, 0f, -7.6f), P(s * 1.8f, 0f, -9.6f), P(s * 1.3f, 0f, -11f)), plate);
                Bit(w, "Feeder", Foundry.Rod("signal feeder" + s, 6, 0.1f, 0.1f, P(s * 0.4f, 0.5f, -1f), P(s * 1.3f, 0.44f, -3.8f), P(s * 1.8f, 0.4f, -5.6f), P(s * 1.7f, 0.3f, -7.2f)), steel);
                for (int k = 0; k < 4; k++) Of("Bridge_TurretLock", k % 2 == 0 ? steel : iron).Fill(0.7f, 0.5f, 0.6f).Put(w, P(s * (1.6f + 0.17f * k), 0.1f, -4f - k * 1.2f));
                Of("SpaceExcalibur_Armor_02", plate).Fill(0.3f, 0.9f, 2.4f).Mirror(s < 0).Put(w, P(s * 0.86f, 0.1f, -0.8f));
                Bit(w, "Trunnion", Turned("trunnion", 10, 0f, 0.24f, 1f, 0.2f), steel, P(s * 1.1f, 0f, Stern), P(0f, s * 90f, 0f));
            }
            Bit(w, "Yoke", Foundry.Hull("signal yoke", Rib(-1.4f, 0.4f, 0.5f, 0.1f), Rib(1.4f, 0.4f, 0.5f, 0.1f)), hull, P(0f, 0f, -10.8f), P(0f, 90f, 0f));
            Kitbash.Join(w);
        }

        /// <summary>A fin: a tapered frame with a lit tape up its middle and rungs across. Down, it lies back along its tine; up, it stands out from it.</summary>
        void BuildFin(int i)
        {
            float s = i % 2 == 0 ? -1f : 1f, k = i / 2;
            Transform root = Joint(ship, "Fin seat " + i, P(s * (1.35f + 0.2f * k), 0.25f, -3.5f - 1.45f * k), P(0f, 0f, -s * (34f + 5f * k))), t = Joint(root, "Fin", default);
            float tall = 3.3f - 0.26f * k;
            Bit(t, "Pin", Turned("fin pin", 8, -0.3f, 0f, -0.3f, 0.18f, 0.3f, 0.18f, 0.3f, 0f), steel, default, P(0f, 90f, 0f));
            for (int e = -1; e <= 1; e += 2) Bit(t, "Edge", Foundry.Rod($"signal edge{e} {k}", 5, 0.075f, 0.035f, P(0f, 0f, e * 0.2f), P(0f, tall * 0.5f, e * 0.42f), P(0f, tall, e * 0.12f)), plate);
            for (int j = 1; j < 5; j++) Bit(t, "Rung", MeshKit.Box(P(0.07f, 0.07f, 0.74f - 0.1f * Mathf.Abs(j - 2.5f))), steel, P(0f, tall * j / 5f, 0f));
            Of("Bridge_TurretLock", iron).Fill(0.3f, 0.4f, 0.5f).Put(t, P(0f, 0.1f, 0f));
            Kitbash.Join(t);
            tapes[i] = Bit(t, "Tape", MeshKit.Box(P(0.05f, tall * 0.86f, 0.16f)), Look.Glow(Signal, 1f), P(0f, tall * 0.5f, 0f)).GetComponent<MeshRenderer>();
            // Folded it points astern: +y tipped to -z.
            fins[i] = Bones.Bend(t, Vector3.left, -6f, 86f, 2.6f - 0.12f * k, 0.6f);
        }

        /// <summary>A wave cannon: a slotted grey horn in a cradle.</summary>
        void BuildGun(int i)
        {
            float z = 2.2f - 0.55f * i, s = i % 3 - 1f;
            Transform mount = Joint(ship, "Cannon " + i, P(s * 0.62f, 0.72f - 0.12f * Mathf.Abs(s), z), P(0f, 0f, -s * 34f)), barrel = Joint(mount, "Horn", P(0f, 0.3f, 0f));
            Of("Bridge_TurretBase", iron).Fill(0.46f, 0.3f, 0.46f).Put(mount);
            Kitbash.Join(mount, barrel);
            Bit(barrel, "Horn", Turned("horn", 12, -0.36f, 0f, -0.36f, 0.16f, -0.1f, 0.2f, 0f, 0.13f, 0.12f, 0.17f, 0.24f, 0.13f, 0.36f, 0.17f, 0.48f, 0.13f, 0.7f, 0.14f, 1.05f, 0.27f, 1.1f, 0.25f, 0.8f, 0.08f, 0.6f, 0f), steel);
            Kitbash.Join(barrel);
            muzzles[i] = Joint(barrel, "Muzzle", P(0f, 0f, 1.15f));
            guns[i] = Bones.Gun(mount, barrel, 180f, 85f, 40f, 420f);
        }

        /// <summary>The coil: windings on a drum between the tines, in a cage, with four curved covers that swing off it.</summary>
        void BuildCoil()
        {
            coil = Joint(ship, "Coil", P(0f, 0f, Stern));
            rotor = Joint(coil, "Windings", default);
            Transform f = Joint(coil, "Cage", default);
            for (int e = -1; e <= 1; e += 2) Bit(f, "End", Turned("coil end", 20, -0.12f, 0f, -0.12f, 1.02f, -0.05f, 1.12f, 0.05f, 1.12f, 0.12f, 1.02f, 0.12f, 0f), iron, P(0f, 0f, e * 1.05f));
            for (int k = 0; k < 4; k++) Bit(f, "Rail", MeshKit.Box(P(0.14f, 0.14f, 2.1f)), steel, Quaternion.Euler(0f, 0f, k * 90f) * P(0f, 1.05f, 0f), P(0f, 0f, k * 90f));
            Kitbash.Join(f);
            Heart("Repeater coil", 220, Signal, 0.24f);
            Ride(Core, rotor);
            for (int k = 0; k < 7; k++) Lamp(Core.T, Turned("turns" + k % 2, 18, -0.11f, 0.4f, -0.06f, k % 2 == 0 ? 0.88f : 0.76f, 0.06f, k % 2 == 0 ? 0.88f : 0.76f, 0.11f, 0.4f), P(0f, 0f, (k - 3f) * 0.26f));
            for (int k = 0; k < 4; k++)
            {
                Transform seat = Joint(coil, "Cover seat", default, P(0f, 0f, k * 90f + 45f)), t = Joint(seat, "Cover", P(0f, 1.1f, -1.05f));
                // Hinged at the back end of it, along the coil.
                Bit(t, "Shell", MeshKit.Arc(1.16f, 1.32f, Mathf.PI * 0.25f + 0.03f, Mathf.PI * 0.5f - 0.06f, 8, 2f), hull, P(0f, -1.1f, 1.05f));
                Of("SpaceSphinx_ShieldPlate", plate).Fill(0.9f, 0.16f, 1.3f).Put(t, P(0f, 0.24f, 1.05f));
                Bit(t, "Pin", Turned("cover pin", 8, -0.4f, 0f, -0.4f, 0.12f, 0.4f, 0.12f, 0.4f, 0f), steel, default, P(0f, 90f, 0f));
                Kitbash.Join(t);
                covers[k] = Bones.Bend(t, Vector3.left, 0f, 104f, 2.5f, 0.7f);
            }
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            // It comes about until its bow is over the way through and its stern is right across from that.
            float turn = Tunnel.Delta(facing, gap) * (1f - Mathf.Exp(-dt * 2.6f));
            if (!dying) facing = Tunnel.Wrap(facing + turn);
            roll.Tick(dt > 0f ? Mathf.Clamp(turn / dt * 9f, -24f, 24f) : 0f, 0.9f, 0.7f, dt);
            Vector3 side = P(Mathf.Cos(facing), Mathf.Sin(facing), 0f), nose = (side * 0.62f + Vector3.back * 0.78f).normalized;
            sag = dying ? sag + dt * dark : 0f;
            Vector3 at = P(0f, 0.3f * Mathf.Sin(FightTime * 0.7f) - 0.8f * sag * sag, CurrentZ + 1.5f + sag * sag) + side * 0.2f;
            // Deck to the lane's middle, so its fins stand up between you and it.
            Vector3 deck = Vector3.Cross(Vector3.Cross(nose, Vector3.back), nose).normalized;
            ship.SetPositionAndRotation(at, Quaternion.LookRotation(nose, deck) * Quaternion.Euler(6f * sag, 0f, roll.At));
            placed = true;
            BodyAngle = Tunnel.AngleOf(coil.position);

            opened -= dt;
            bool open = opened > 0f && !dying && State == St.Fight;
            CoreOpen = open;
            foreach (Skeleton.Hinge c in covers) c.Aim = dying ? 60f : open ? 98f : 0f;
            spin = Mathf.MoveTowards(spin, dying ? 0f : 60f + 500f * charge, dt * 700f);
            rotor.Rotate(0f, 0f, spin * dt, Space.Self);

            for (int i = 0; i < Fins; i++)
            {
                // They go up from the bow aft as it charges, one pair after another, and drop together when it sends.
                float k = i / 2, up = Mathf.Clamp01(charge * 6f - k);
                fins[i].Aim = Mathf.Lerp(74f, 4f, Tunnel.EaseInOut(up));
                Signals.Tint(tapes[i], Signal * ((0.12f + 1.9f * up * (0.7f + 0.15f * sent)) * (1f - dark)));
            }
            Vector3 mark = PlayerReady ? G.Player.Position : at + Vector3.back * 20f;
            for (int i = 0; i < Guns; i++)
                if (!guns[i].Limp) guns[i].Track(sending ? Tunnel.Ring(gap + Mathf.PI + (i - 4f) * 0.6f) : mark);

            wayFor -= dt;
            way.enabled = wayFor > 0f && Mathf.Repeat(wayFor * 5f, 1f) < 0.7f;
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>The volley: the same every time but for how much of the ring it leaves alone.</summary>
        void Send(int n)
        {
            float half = Room[n], round = Tunnel.TwoPi - 2f * half;
            int shots = Mathf.CeilToInt(round / 0.215f);
            for (int i = 0; i < shots; i++)
            {
                float a = gap + half + round * i / (shots - 1f);
                int gun = Mathf.Clamp(Mathf.RoundToInt(Tunnel.Delta(gap + Mathf.PI, a) / 0.6f) + 4, 0, Guns - 1);
                G.Shots.FireEnemy(muzzles[gun].position, a, 14.5f, 1f + 0.2f * n);
            }
            foreach (Skeleton.Turret g in guns) g.Fire(0.2f + 0.1f * n);
            AudioHub.I.Play(Sfx.Hit, 0.6f + 0.15f * n, 0.5f);
            Juice.I.Shake(0.08f + 0.08f * n);
            Bones.Jolt(0.25f + 0.2f * n);
        }

        IEnumerator Charge(float seconds, int n)
        {
            sending = true;
            wayFor = seconds + 0.6f;
            way.transform.localRotation = Quaternion.Euler(0f, 0f, gap * Mathf.Rad2Deg);
            way.transform.localScale = P(Tunnel.RingRadius, Tunnel.RingRadius, 1f);
            Mesh was = way.GetComponent<MeshFilter>().sharedMesh;
            way.GetComponent<MeshFilter>().sharedMesh = MeshKit.Arc(0.965f, 1.035f, -(Room[n] - 0.16f), 2f * (Room[n] - 0.16f), 16, 0.02f);
            if (was != null) Destroy(was);
            sent = n;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { charge = t / seconds; yield return null; }
            charge = 1f;
            Send(n);
            sending = false;
            yield return Wait(0.12f);
            charge = 0f;
        }

        /// <summary>Three sendings. Between them the coil is bare, on the other side of the ring from where you will have to be.</summary>
        IEnumerator Transmit()
        {
            Warn();
            gap = Tunnel.Wrap((PlayerReady ? G.Player.Angle : 0f) + (Random.value < 0.5f ? 1f : -1f) * Random.Range(1f, 1.9f));
            yield return Wait(0.6f);
            before = Core.Hp;
            for (int n = 0; n < 3; n++)
            {
                yield return Charge(n == 0 ? 1.4f : Halved ? 1.25f : 1.45f, n);
                float bare = n == 2 ? 1.6f : Halved ? 2.3f : 2.7f;
                opened = bare + (n == 2 ? 0f : 0.5f);
                AudioHub.I.Play(Sfx.WallPass, 0.5f, 1.2f);
                for (float t = 0f; t < bare; t += Time.deltaTime)
                {
                    if (n < 2 && before - Core.Hp > Core.Max * Drain) { yield return Falter(); yield break; }
                    yield return null;
                }
            }
        }

        /// <summary>Hurt enough between two sendings, it loses the signal: the fins half rise and drop, and the coil stays bare for a while.</summary>
        IEnumerator Falter()
        {
            opened = 2.6f;
            wayFor = 0f;
            Effects.I.Burst(coil.position, Pale, 2.2f, 18, false);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 1.3f);
            Bones.Jolt(1f);
            for (int k = 0; k < 3; k++)
            {
                for (float t = 0f; t < 0.35f; t += Time.deltaTime) { charge = 0.5f * t / 0.35f; yield return null; }
                charge = 0f;
                Effects.I.Sparks(coil.position + Random.insideUnitSphere, Signal, 8);
                yield return Wait(0.35f);
            }
        }

        /// <summary>A length of the ring is lit up where you are; and then the same again, twice as long.</summary>
        IEnumerator Echo()
        {
            float at = PlayerReady ? G.Player.Angle : 0f;
            yield return Until(Wire(at - 0.45f, at + 0.45f, true, Signal, 1f, 0.4f));
            yield return Wait(0.2f);
            yield return Until(Wire(at - 0.95f, at + 0.95f, true, Signal, 1.1f, 0.5f));
            if (!Halved) yield break;
            yield return Wait(0.2f);
            yield return Until(Wire(at - 1.5f, at + 1.5f, true, Signal, 1.4f, 0.6f));
        }

        protected override IEnumerator Round()
        {
            int n = 0;
            yield return Wait(0.4f);
            yield return AimedBurst(() => { int i = n++ % Guns; guns[i].Fire(0.2f); return muzzles[i].position; }, 3, 0.2f, 17f);
            yield return Wait(0.45f);
            yield return AimedBurst(() => { int i = n++ % Guns; guns[i].Fire(0.2f); return muzzles[i].position; }, 6, 0.16f, 18f);
            yield return Wait(0.6f);
            yield return Transmit();
            yield return Wait(0.6f);
            yield return Echo();
            yield return Wait(0.4f);
        }

        protected override void OnHalved()
        {
            foreach (int i in new[] { 4, 7 })
            {
                Effects.I.Burst(fins[i].T.position, Signal, 1.2f, 10, false);
                Bones.Shed(fins[i].T, P(Random.Range(-4f, 4f), 4f, 4f));
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.9f);
            Bones.Jolt(1f);
        }

        /// <summary>It sends once more, to nobody, and again, slower each time and lower, and then there is nothing.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            sending = false;
            wayFor = 0f;
            foreach (Skeleton.Turret g in guns) g.Limp = true;
            Effects.I.Burst(coil.position, Signal, 2.6f, 22, false);
            Juice.I.Shake(0.4f);
            float beat = 0.32f;
            for (int k = 0; k < 5; k++)
            {
                AudioHub.I.Play(Sfx.Ping, 0.8f - 0.1f * k, Mathf.Max(0.12f, 0.9f - 0.19f * k));
                Effects.I.Burst(coil.position, Signal * (1f - 0.18f * k), 1.6f - 0.25f * k, 10 - 2 * k, false);
                for (float t = 0f; t < beat; t += Time.deltaTime)
                {
                    charge = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / beat)) * (1f - 0.17f * k);
                    dark = Mathf.MoveTowards(dark, 0.2f * k, Time.deltaTime);
                    yield return null;
                }
                beat *= 1.42f;
            }
            charge = 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime) { dark = Mathf.MoveTowards(dark, 1f, Time.deltaTime * 2f); yield return null; }
            Blast(5f);
        }
    }
}
