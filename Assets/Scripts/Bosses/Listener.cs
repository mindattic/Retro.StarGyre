using System;
using System.Collections;
using UnityEngine;
using static StarGyre.Shipwright;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 52, THE LISTENER (RSG-T134): a stock heavy cruiser with a dish at its bow made of twelve hinged petals, a ring of green range lamps on a frame
    /// round it, and a receiver carried on three jointed struts. Its lamps light from the far side of the ring round both ways towards you; the petals cup;
    /// a wide beam comes on where you are and follows you, narrowing. A dish can't fire and hear at once, so after every beam it has lost you, and the
    /// receiver unfolds from the hub on its struts to find you again. That is when it can be hurt.
    /// </summary>
    public sealed class Listener : KitBoss
    {
        static readonly Color Green = new Color(0.42f, 1f, 0.68f);
        const int PetalCount = 12, Lamps = 24, Struts = 3;
        const float Hub = 1.7f, Rim = 6.4f;

        readonly Skeleton.Hinge[] petals = new Skeleton.Hinge[PetalCount], leaves = new Skeleton.Hinge[3];
        readonly Transform[] tips = new Transform[PetalCount];
        readonly bool[] lost = new bool[PetalCount];
        readonly MeshRenderer[] lamps = new MeshRenderer[Lamps];
        readonly Skeleton.Limb[] struts = new Skeleton.Limb[Struts];
        Skeleton.Spring reach = new Skeleton.Spring();
        Skeleton.Float body;
        Transform frame, head, receiver;
        Material white, plate, steel, dark;
        ListenerBeam beam;
        Vector2 look;
        float target, charge, open, cup, sag, ringOut;
        bool dying;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.4f;
        public override float Z => 17f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            white = Skins.Of(Surface.Plate, new Color(0.4f, 0.43f, 0.46f), 2.4f, 0.12f);
            plate = Skins.Of(Surface.Plate, new Color(0.2f, 0.23f, 0.27f), 2.4f, 0.07f);
            steel = Skins.Of(Surface.Plate, new Color(0.34f, 0.37f, 0.42f), 1.4f, 0.1f);
            dark = Skins.Of(Surface.Plate, new Color(0.1f, 0.115f, 0.14f), 2f, 0.04f);
            Body.Radius = 2.2f;
            frame = Joint(transform, "Listener", default);
            body = Bones.Hang(frame, 0.6f, 0.85f);
            body.Breath = 0.18f; body.Roll = 0.8f;
            BuildShip();
            head = Joint(frame, "Dish", default);
            BuildHub();
            for (int i = 0; i < PetalCount; i++) BuildPetal(i);
            BuildReceiver();
        }

        void BuildShip()
        {
            Transform h = Joint(frame, "Cruiser", P(0f, 0.4f, 20.5f), P(0f, 180f, 0f));
            if (Kitbash.Real && Fleet.Make(h, "VoidWhale", 12, Livery.Grey, 34f, 1.1f) is Transform stock) stock.localPosition = default;
            else
            {
                Bit(h, "Hull", Foundry.Hull("listener hull", Rib(-17f, 5f, 3f, 0.8f), Rib(-8f, 9f, 4.6f, 1.2f), Rib(6f, 8f, 5f, 1.3f), Rib(15f, 5f, 3.6f, 1f), Rib(17f, 3.6f, 3f, 0.8f)), plate);
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(h, "Outrigger", Foundry.Hull("listener outrigger", Rib(-7f, 1.6f, 1.6f, 0.4f), Rib(4f, 2f, 2f, 0.5f), Rib(7f, 1f, 1f, 0.3f)), plate, P(s * 9.4f, 0f, 0f));
                    Bit(h, "Arm", Foundry.Hull("listener outrigger arm", Rib(-3f, 1f, 2.4f, 0.2f), Rib(3f, 1f, 2f, 0.2f)), steel, P(s * 6.4f, 0f, 0f), P(0f, 90f, 0f));
                }
            }
            Transform w = Joint(frame, "Bow works", default);
            // The neck the dish turns on, and its two trunnion arms.
            Bit(w, "Neck", Foundry.Hull("listener neck", Rib(1.4f, 1.8f, 1.8f, 0.5f), Rib(2.6f, 3f, 2.8f, 0.8f), Rib(5.4f, 3.6f, 3.2f, 0.9f)), plate);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(w, "Trunnion arm", Foundry.Rod("listener trunnion" + s, 8, 0.5f, 0.34f, P(s * 1.6f, 0f, 4.6f), P(s * 2.7f, 0f, 3f), P(s * 2.5f, 0f, 1f)), steel);
                Of("Cylinderical_Joint", steel).Fill(1.1f, 1f, 1.1f).Put(w, P(s * 2.45f, 0f, 0.95f), P(0f, 0f, 90f));
                for (int k = 0; k < 3; k++) Bit(w, "Wave guide", Foundry.Rod($"listener guide{s}{k}", 6, 0.13f, 0.13f, P(s * (0.4f + 0.35f * k), 1.5f - 0.2f * k, 5.6f), P(s * (0.6f + 0.35f * k), 1.6f - 0.2f * k, 3f), P(s * (0.3f + 0.25f * k), 0.9f - 0.2f * k, 1.2f)), k == 1 ? white : dark);
            }
            Kitbash.Join(w);
        }

        void BuildHub()
        {
            Transform w = Joint(head, "Hub", default);
            Bit(w, "Drum", Turned("listener drum", 24, -0.35f, 0f, -0.35f, 1.1f, -0.5f, 1.3f, -0.4f, Hub - 0.12f, 0.2f, Hub, 1f, Hub * 0.9f, 1.8f, 1f, 1.8f, 0f), plate);
            // The frame behind the petals, and the lamps on it.
            const float at = 6.95f;
            for (int k = 0; k < 6; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, k * 60f + 15f);
                Bit(w, "Spoke", Foundry.Rod("listener spoke " + k, 6, 0.26f, 0.16f, q * P(0f, 1.2f, 1.2f), q * P(0f, 4f, 1.1f), q * P(0f, at - 0.1f, 0.2f)), steel);
                Bit(w, "Brace", Foundry.Rod("listener brace " + k, 5, 0.1f, 0.1f, q * P(0f, 2.4f, 1.2f), q * P(1.9f, 5.8f, 0.3f)), dark);
            }
            for (int k = 0; k < 12; k++) Bit(w, "Rail", MeshKit.Arc(at - 0.13f, at + 0.13f, k * Tunnel.TwoPi / 12f + 0.02f, Tunnel.TwoPi / 12f - 0.04f, 5, 0.4f), k % 2 == 0 ? plate : steel, P(0f, 0f, 0.15f));
            for (int k = 0; k < Lamps; k++)
            {
                float a = k * Tunnel.TwoPi / Lamps;
                Vector3 p = P(Mathf.Cos(a) * at, Mathf.Sin(a) * at, -0.12f), turn = P(0f, 0f, a * Mathf.Rad2Deg);
                Bit(w, "Lamp box", Foundry.Hull("listener lamp box", Rib(-0.2f, 0.44f, 0.9f, 0.1f), Rib(0.2f, 0.56f, 1f, 0.12f), Rib(0.4f, 0.4f, 0.8f, 0.1f)), dark, p, turn);
                lamps[k] = Bit(head, "Range lamp", MeshKit.Box(P(0.26f, 0.7f, 0.06f)), Look.Glow(Green, 1f), p + P(0f, 0f, -0.21f), turn).GetComponent<MeshRenderer>();
            }
            Kitbash.Join(w);
        }

        /// <summary>A petal: thirty degrees of the dish, ribbed behind, hinged at the hub. It cups towards you.</summary>
        void BuildPetal(int i)
        {
            Transform seat = Joint(head, "Petal seat " + i, default, P(0f, 0f, i * 30f)), t = Joint(seat, "Petal", P(0f, Hub, 0f));
            const float tall = Rim - Hub;
            float X(float u, float v) => (u * 2f - 1f) * Mathf.Tan(14.3f * Mathf.Deg2Rad) * (Hub + v * tall) * (v > 0.9f ? 0.93f : 1f);
            float D(float v, float u) => -1.35f * v * v - 0.12f * (u * 2f - 1f) * (u * 2f - 1f);
            Bit(t, "Skin", Foundry.Sheet("listener petal", 5, 7, (u, v) => P(X(u, v), v * tall, D(v, u)), (u, v) => 0.09f), white);
            for (int s = -1; s <= 1; s++)
                Bit(t, "Rib", Foundry.Rod("listener petal rib" + s, 5, 0.15f, 0.06f, P(s * 0.28f, 0f, 0.24f), P(s * 0.62f, tall * 0.5f, 0.14f), P(s * 1.05f, tall * 0.95f, D(0.95f, 0.5f) + 0.14f)), s == 0 ? steel : dark);
            for (int k = 1; k < 4; k++) Bit(t, "Rung", MeshKit.Box(P(0.55f + 0.42f * k, 0.1f, 0.12f)), dark, P(0f, k * tall / 4f, D(k / 4f, 0.5f) + 0.16f));
            Bit(t, "Pin", Turned("listener petal pin", 8, -0.36f, 0f, -0.36f, 0.16f, 0.36f, 0.16f, 0.36f, 0f), steel, P(0f, 0f, 0.12f), P(0f, 90f, 0f));
            Of("Bridge_TurretLock", steel).Fill(0.5f, 0.4f, 0.4f).Put(t, P(0f, 0.5f, 0.26f));
            // The emitter at its tip.
            Bit(t, "Emitter", Turned("listener emitter", 8, -0.3f, 0f, -0.34f, 0.08f, -0.3f, 0.14f, 0.24f, 0.17f, 0.3f, 0f), dark, P(0f, tall, -1.35f));
            Kitbash.Join(t);
            tips[i] = Joint(t, "Tip", P(0f, tall, -1.7f));
            petals[i] = Bones.Bend(t, Vector3.left, -24f, 34f, 2.2f + 0.12f * (i % 3), 0.62f);
        }

        void BuildReceiver()
        {
            receiver = Joint(head, "Receiver", P(0f, 0f, -0.9f));
            Transform w = Joint(receiver, "Housing", default);
            Bit(w, "Back", Turned("listener receiver", 18, -0.1f, 0.62f, -0.2f, 0.86f, 0.1f, 0.96f, 0.7f, 0.9f, 1f, 0.5f, 1.4f, 0.36f, 1.4f, 0f), plate);
            for (int k = 0; k < 9; k++) Bit(w, "Fin", MeshKit.Box(P(0.07f, 0.34f, 0.7f)), steel, Quaternion.Euler(0f, 0f, k * 40f) * P(0f, 1f, 0.45f), P(0f, 0f, k * 40f));
            Kitbash.Join(w);
            Heart("Receiver", 230, Green, 0.2f);
            Ride(Core, receiver);
            // Four discs on a stalk, each smaller than the last: the feed itself.
            for (int k = 0; k < 4; k++) Lamp(Core.T, Turned("listener feed" + k, 16, -0.09f, 0f, -0.09f, 0.66f - 0.13f * k, 0.09f, 0.66f - 0.13f * k, 0.09f, 0f), P(0f, 0f, -0.35f - 0.33f * k));
            for (int k = 0; k < 3; k++)
            {
                Transform seat = Joint(receiver, "Leaf seat", default, P(0f, 0f, k * 120f + 30f)), t = Joint(seat, "Leaf", P(0f, 0.93f, -0.1f));
                Bit(t, "Shell", Foundry.Sheet("listener leaf", 8, 5, (u, v) =>
                {
                    float a = Mathf.PI * 0.5f + (u - 0.5f) * 2.02f, r = Mathf.Lerp(0.95f, 0.18f, v * v);
                    return P(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.93f, -1.75f * v);
                }, (u, v) => 0.07f), white);
                Bit(t, "Keel", Foundry.Rod("listener leaf keel", 5, 0.08f, 0.05f, P(0f, 0.06f, 0f), P(0f, -0.14f, -0.9f), P(0f, -0.7f, -1.7f)), steel);
                Kitbash.Join(t);
                leaves[k] = Bones.Bend(t, Vector3.right, 0f, 118f, 3f, 0.7f);
            }
            for (int k = 0; k < Struts; k++)
            {
                float a = (90f + 120f * k) * Mathf.Deg2Rad;
                var way = P(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Transform up = Joint(head, "Strut " + k, way * 1.45f + P(0f, 0f, -0.35f)), low = Joint(up, "Lower", P(0f, 0f, 3.5f)), end = Joint(low, "Ball", P(0f, 0f, 3.7f));
                Bit(up, "Tube", Foundry.Hull("listener strut", Rib(-0.2f, 0.3f, 0.4f, 0.08f), Rib(0.4f, 0.42f, 0.55f, 0.12f), Rib(3.1f, 0.3f, 0.4f, 0.08f), Rib(3.6f, 0.36f, 0.46f, 0.08f)), steel);
                Bit(up, "Feeder", Foundry.Rod("listener strut line", 5, 0.05f, 0.05f, P(0.24f, 0.1f, 0.2f), P(0.3f, 0.24f, 1.7f), P(0.22f, 0.1f, 3.3f)), dark);
                Knuckle(up, 0.36f, 0.32f, plate, P(0f, 0f, 3.5f));
                Kitbash.Join(up, low);
                Bit(low, "Tube", Foundry.Hull("listener strut low", Rib(0f, 0.32f, 0.4f, 0.08f), Rib(0.6f, 0.34f, 0.44f, 0.1f), Rib(3.5f, 0.18f, 0.22f, 0.05f)), white);
                Kitbash.Join(low, end);
                Bit(end, "Ball", Turned("listener ball", 10, -0.2f, 0f, -0.14f, 0.16f, 0f, 0.22f, 0.14f, 0.16f, 0.2f, 0f), dark);
                Kitbash.Join(end);
                struts[k] = Bones.Arm(up, low, end, 6f, 0.95f);
                struts[k].Elbow = way * 0.5f + Vector3.back;       // folded, the elbows stand forward, clear of the petals
            }
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            PlayerShip ship = G.Player;
            float to = ship.Alive ? ship.Angle : target;
            if (beam != null && !dying) target = beam.At; else target = Tunnel.Wrap(target + Tunnel.Delta(target, to) * (1f - Mathf.Exp(-dt * (dying ? 1.6f : 4f))));
            // It turns its whole dish towards what it hears, slowly enough that the weight shows.
            Vector2 want = new Vector2(Mathf.Cos(target), Mathf.Sin(target));
            look = Vector2.Lerp(look, want, 1f - Mathf.Exp(-dt * 3.2f));
            head.localRotation = Quaternion.Euler(13f * look.y, -13f * look.x, 0f);      // -z is its front

            open -= dt;
            bool wide = open > 0f && State == St.Fight && !dying;
            CoreOpen = wide && reach.At > 0.45f;
            reach.Tick(dying ? 0.75f : wide ? 1f : 0f, 1.5f, 0.8f, dt);
            float e = Mathf.Max(0f, reach.At), hunt = FightTime * 2.1f;
            // Out, it leans to where it thinks you are and casts about a little.
            Vector3 lean = P(look.x, look.y, 0f) * 1.7f + P(Mathf.Sin(hunt), Mathf.Cos(hunt * 0.8f), 0f) * 0.4f;
            receiver.localPosition = P(0f, 0f, Mathf.Lerp(-0.9f, -5.6f, e)) + lean * e;
            receiver.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(22f * look.y, -22f * look.x, 0f), e);
            foreach (Skeleton.Hinge l in leaves) l.Aim = wide ? 112f : dying ? 60f : 0f;
            for (int k = 0; k < Struts; k++) struts[k].Reach = receiver.localPosition + receiver.localRotation * (Quaternion.Euler(0f, 0f, 120f * k) * P(0f, 0.95f, 0.5f));

            cup = Mathf.MoveTowards(cup, beam != null ? Mathf.Lerp(0.35f, 1f, beam.Narrow) : charge * 0.35f, dt * 1.6f);
            for (int i = 0; i < PetalCount; i++)
                if (!lost[i]) petals[i].Aim = dying ? -8f : wide ? -14f + 3f * Mathf.Sin(FightTime * 1.4f + i * 0.52f) : 25f * cup;

            for (int k = 0; k < Lamps; k++)
            {
                float away = Mathf.Abs(Tunnel.Delta(target, k * Tunnel.TwoPi / Lamps)) / Mathf.PI, on;
                if (dying) on = k < ringOut * Lamps ? 0f : 0.7f;
                else if (beam != null) on = away < Mathf.Lerp(0.3f, 0.1f, beam.Narrow) ? 2.4f : beam.Pair && away > Mathf.Lerp(0.7f, 0.9f, beam.Narrow) ? 2.4f : 0.12f;
                else on = charge > 0f ? (away > 1f - charge ? 1.7f : 0.12f) : 0.22f;
                Signals.Tint(lamps[k], Green * on);
            }

            sag += dying ? dt : 0f;
            float down = Mathf.Max(0f, sag - 2.4f);
            body.Lean = P(3f * look.y - 10f * Tunnel.EaseInOut(down / 2f), -3f * look.x, dying ? 34f * Tunnel.EaseInOut(sag / 4f) : -4f * look.x);
            body.Shift = P(0f, -1.5f * down * down, 0.8f * down);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>The lamps close on you, and then the beam: wide and slow at first, thin and quick at the end.</summary>
        IEnumerator Beam()
        {
            Warn();
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                charge = t / 1.1f;
                yield return null;
            }
            beam = ListenerBeam.Create(G, () => receiver.position + head.TransformDirection(Vector3.back) * 1.6f, target, 1.1f, Halved ? 3.6f : 3.2f, Halved, Green);
            G.AddHazard(beam);
            ListenerBeam mine = beam;
            while (mine != null && !mine.Spent) yield return null;
            beam = null;
            charge = 0f;
        }

        /// <summary>It has lost you: out comes the receiver, and it fires at whatever it hears.</summary>
        IEnumerator Search(float seconds, int bursts)
        {
            open = seconds;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.9f);
            yield return Wait(0.7f);
            for (int i = 0; i < bursts; i++)
            {
                yield return AimedBurst(() => receiver.position, Halved ? 4 : 3, 0.17f, 16.5f);
                yield return Wait(0.55f);
            }
            while (open > 0f) yield return null;
            yield return Wait(0.35f);
        }

        /// <summary>The petals clap one after another from the far side round both ways, a bolt from each, and stop just short of you: the ring shuts to a
        /// pocket with you in it. Then one down the middle of the pocket.</summary>
        IEnumerator Clap()
        {
            float to = PlayerReady ? G.Player.Angle : target;
            charge = 0.6f;
            Warn();
            yield return Wait(0.5f);
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = to + s * (Mathf.PI - 0.27f * i);
                    if (i == 0 && s > 0) continue;
                    int k = Mathf.RoundToInt(Mathf.Repeat(a - Mathf.PI * 0.5f, Tunnel.TwoPi) / (Tunnel.TwoPi / PetalCount)) % PetalCount;      // the first stands at the top
                    if (lost[k]) k = (k + 1) % PetalCount;
                    petals[k].Kick(420f);
                    G.Shots.FireEnemy(tips[k].position, a, 15f, 1.15f);
                }
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.5f + 0.06f * i);
                yield return Wait(0.085f);
            }
            charge = 0f;
            yield return Wait(0.5f);
            yield return AimedBurst(() => tips[0].position, 2, 0.2f, 18f);
            yield return Wait(0.6f);
        }

        protected override IEnumerator Round()
        {
            yield return Beam();
            yield return Search(3f, 2);
            yield return Clap();
            if (Halved) yield return Clap();
            yield return Beam();
            yield return Search(2.6f, 1);
        }

        void Lose(int i, float hard)
        {
            if (lost[i]) return;
            lost[i] = true;
            Vector3 at = petals[i].T.position, out01 = Quaternion.Euler(0f, 0f, i * 30f) * Vector3.up;
            Effects.I.Burst(at, Green, 1.3f, 10, false);
            Bones.Shed(petals[i].T, out01 * hard + P(0f, 0f, 3f));
        }

        protected override void OnHalved()
        {
            Lose(2, 5f); Lose(8, 5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.8f);
            Bones.Jolt(1f);
        }

        /// <summary>The dish comes apart along its seams, a petal at a time, and it goes down with what is left still turned to where you are.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            if (beam != null) beam.Stop();
            beam = null; charge = 0f;
            Effects.I.Burst(receiver.position, Green, 2.4f, 20, false);
            Juice.I.Shake(0.4f);
            for (int n = 0; n < PetalCount; n++)
            {
                int i = (n * 5) % PetalCount;
                ringOut = (n + 1f) / PetalCount;
                if (lost[i]) continue;
                Lose(i, 3.5f);
                AudioHub.I.Play(Sfx.Boom, 0.55f, 1.3f - 0.06f * n);
                Bones.Jolt(0.35f);
                Juice.I.Shake(0.12f);
                yield return Wait(Mathf.Lerp(0.34f, 0.2f, n / 11f));
            }
            for (int k = 0; k < 3; k++)
            {
                AudioHub.I.Play(Sfx.Ping, 0.5f - 0.13f * k, 0.6f - 0.12f * k);
                yield return Wait(0.45f);
            }
            Blast(6f);
        }
    }

    /// <summary>
    /// The Listener's beam. While it warns, a faint thread lies on you and two marks close in on it; for the last of the warning it lets go of you and stands.
    /// Alight, it turns after you, never faster than half your own speed, and narrows as it comes. With a second one opposite, both turn together.
    /// </summary>
    public sealed class ListenerBeam : Standing
    {
        const float Wide = 0.27f, Thin = 0.13f, Lets = 0.5f;
        Game game;
        Func<Vector3> from;
        SoftBeam[] beams;
        MeshRenderer[] marks;
        float rate;
        Color color;

        public float At { get; private set; }
        public bool Pair { get; private set; }
        public bool Spent => Age >= LiveTo;
        /// <summary>0 when it comes on, 1 when it is as thin as it gets.</summary>
        public float Narrow => Mathf.Clamp01((Age - WarnTime) / Hold);
        float Half => Mathf.Lerp(Wide, Thin, Narrow);

        public static ListenerBeam Create(Game g, Func<Vector3> from, float at, float warn, float hold, bool pair, Color c)
        {
            var h = New<ListenerBeam>(g.HazardRoot, "Listener Beam", warn, hold, false);
            h.game = g; h.from = from; h.At = at; h.Pair = pair; h.color = c;
            int n = pair ? 2 : 1;
            h.beams = new SoftBeam[n]; h.marks = new MeshRenderer[n * 2];
            for (int i = 0; i < n; i++) h.beams[i] = new SoftBeam(Smith.Node(h.transform, "Beam " + i), c, 5);
            for (int i = 0; i < h.marks.Length; i++) h.marks[i] = Mark(h.transform, 0f, 0.05f);
            h.Draw(0f);
            return h;
        }

        public void Stop() => Age = Mathf.Max(Age, LiveTo);

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.4f);
            Juice.I.Shake(0.35f);
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (r < 0.5f || r > 1.5f) return false;
            float off = Mathf.Abs(Tunnel.Delta(At, Mathf.Atan2(p.y, p.x)));
            if (Pair) off = Mathf.Min(off, Mathf.PI - off);
            return off < Half + hull / r;
        }

        /// <summary>Told of with what it will turn through in that time.</summary>
        public override bool Threatens(float angle, float within)
        {
            if (Age + within < LiveFrom || Age >= LiveTo) return false;
            float off = Mathf.Abs(Tunnel.Delta(At, angle));
            if (Pair) off = Mathf.Min(off, Mathf.PI - off);
            return off < Half + 0.17f + 2.2f * Mathf.Min(within, 0.3f);
        }

        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - Lets || Age >= LiveTo) return float.NaN;
            float off = Tunnel.Delta(At, angle), lead = Pair ? Mathf.PI * 0.5f : 1.35f;
            return Mathf.Abs(off) > lead + 0.2f && !Pair ? float.NaN : Tunnel.Wrap(At + (off < 0f ? -lead : lead));
        }

        protected override void Draw(float dt)
        {
            PlayerShip ship = game.Player;
            float off = ship.Alive ? Tunnel.Delta(At, ship.Angle) : 0f;
            if (Age < WarnTime - Lets) At = Tunnel.Wrap(At + off * (1f - Mathf.Exp(-dt * 9f)));
            else if (Live)
            {
                float top = Pair ? 1.55f : Mathf.Lerp(1.3f, 2.1f, Narrow);
                rate = Mathf.MoveTowards(rate, Mathf.Clamp(off * 5f, -top, top), dt * 5f);
                At = Tunnel.Wrap(At + rate * dt);
            }
            float on = Age < WarnTime ? 0f : (1f - Left01) * Mathf.Clamp01((Age - WarnTime) / 0.06f), half = Age < WarnTime ? Mathf.Lerp(0.9f, Wide, Tunnel.EaseInOut(Warned01)) : Half;
            for (int i = 0; i < beams.Length; i++)
            {
                float a = At + i * Mathf.PI;
                Vector3 start = from(), ring = Tunnel.Ring(a);
                if (Left01 >= 1f) continue;
                beams[i].Show(start, start + (ring - start) * 1.6f, ring, half * Tunnel.RingRadius * (Age < WarnTime ? 0.3f : 1f), on, Mathf.Lerp(0.3f, 1f, Warned01) * (1f - Left01), 1f);
                for (int s = 0; s < 2; s++)
                {
                    MeshRenderer m = marks[i * 2 + s];
                    m.transform.localRotation = Quaternion.Euler(0f, 0f, (a + (s == 0 ? -half : half)) * Mathf.Rad2Deg);
                    Signals.Tint(m, color * ((Age < WarnTime ? Mathf.Lerp(0.3f, 1.3f, Warned01) : 0.9f) * (1f - Left01)));
                }
            }
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
