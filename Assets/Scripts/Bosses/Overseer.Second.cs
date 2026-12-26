using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Overseer's second form (RSG-T313): what it was before the roof came down on it. It drives both arms into the wall and tears
    /// out the two bucket wheels buried there; its crawler tracks break up through the floor, the four legs fold down and grip
    /// them, and it is loose in the gallery, an excavator that drives round the wall. It lays a wheel on the ring and runs it round, itself
    /// close behind with its lamp bare: keep behind the wheel and shoot the machine. When the wheels bite the rock face to throw it at
    /// you, their hub motors strain and show.
    /// </summary>
    public sealed partial class Overseer
    {
        const int Shoes = 24;
        const float WheelR = 2.05f, Fork = 2.35f, Rides = 4.4f;       // how far out from the middle of the gallery it stands on its tracks

        sealed class Track { public Transform T; public readonly Transform[] Shoe = new Transform[Shoes], Cog = new Transform[2]; public float Run; }
        sealed class Digger
        {
            public Transform Yoke, Wheel;
            public Part Hub;
            public LimbBlow Cut;
            public bool Bites, Gone;
            public float Bite, Rate, Ground;       // the angle it bites the rock face at; how fast it turns; how far the wheel is out on the ring
            public Quaternion Held = Quaternion.identity;
        }

        readonly Track[] tracks = new Track[2];
        readonly Digger[] diggers = new Digger[2];
        Transform gallery;
        bool free, dug, lit2;       // off its legs; its arms are its new ones; its lamp has caught
        float stand, wasAngle, wasZ;

        public override bool HasSecond => true;
        protected override int SecondCore => 100;
        protected override float SecondUptime => 0.32f;

        void BuildSecond()
        {
            for (int i = 0; i < 2; i++) { BuildTrack(i); BuildWheel(i); }
        }

        /// <summary>A crawler: a frame on road wheels, a sprocket at each end, and a belt of shoes that runs round them.</summary>
        void BuildTrack(int i)
        {
            float s = Side(i);
            Track k = tracks[i] = new Track { T = Joint(pelvis, "Track", P(s * 4.1f, -10f, 0f)) };
            Bit(k.T, "Frame", Foundry.Hull("overseer track frame", Rib(-3f, 0.7f, 0.5f, 0.12f), Rib(-2.2f, 0.95f, 0.95f, 0.2f), Rib(2.2f, 0.95f, 0.95f, 0.2f), Rib(3f, 0.7f, 0.5f, 0.12f)), ochre);
            Bit(k.T, "Guard", Foundry.Hull("overseer track guard", Rib(-2.9f, 1.7f, 0.16f, 0.05f), Rib(0f, 1.9f, 0.22f, 0.07f, 0.12f), Rib(2.9f, 1.7f, 0.16f, 0.05f)), ochre, P(0f, 1.3f, 0f));
            Bit(k.T, "Stripe", MeshKit.Box(P(1.92f, 0.12f, 0.9f)), hazard, P(0f, 1.42f, 1.5f));
            for (int n = 0; n < 5; n++) Works("Cylinderical_CoreWide", 0.3f).Fill(0.85f, 0.85f, 1.3f).Put(k.T, P(0f, -0.42f, -2f + n), P(0f, 90f, 0f));
            Works("StriderOx_Support", 0.26f).Fill(1.4f, 0.8f, 1.2f).Put(k.T, P(-s * 1.1f, 0.4f, 0f), P(0f, 0f, s * 20f));
            Kitbash.Join(k.T);
            for (int n = 0; n < 2; n++)
            {
                k.Cog[n] = Joint(k.T, "Sprocket", P(0f, 0f, n == 0 ? -2.9f : 2.9f));
                Bit(k.Cog[n], "Wheel", Turned("sprocket", 16, -0.6f, 0f, -0.6f, 0.3f, -0.42f, 0.34f, -0.4f, 0.72f, -0.22f, 0.74f, -0.2f, 0.42f, 0.2f, 0.42f, 0.22f, 0.74f, 0.4f, 0.72f, 0.42f, 0.34f, 0.6f, 0.3f, 0.6f, 0f), steel, default, P(0f, 90f, 0f));
                for (int c = 0; c < 8; c++) Bit(k.Cog[n], "Tooth", MeshKit.Box(P(0.9f, 0.2f, 0.2f)), pale, Quaternion.Euler(c * 45f, 0f, 0f) * P(0f, 0.72f, 0f), P(c * 45f, 0f, 0f));
                Kitbash.Join(k.Cog[n]);
            }
            for (int n = 0; n < Shoes; n++)
            {
                Transform t = k.Shoe[n] = Joint(k.T, "Shoe", Vector3.zero);
                Bit(t, "Plate", Foundry.Hull("overseer shoe", Rib(-0.36f, 1.7f, 0.1f, 0.03f), Rib(-0.3f, 1.8f, 0.2f, 0.05f), Rib(0.3f, 1.8f, 0.2f, 0.05f), Rib(0.36f, 1.7f, 0.1f, 0.03f)), n % 6 == 0 ? steel : dark);
                Bit(t, "Grouser", MeshKit.Box(P(1.8f, 0.2f, 0.1f)), pale, P(0f, 0.17f, 0f));
                Kitbash.Join(t);
            }
            Roll(k, 0f);
        }

        /// <summary>Lay the belt round its sprockets, moved on by so many metres.</summary>
        static void Roll(Track k, float metres)
        {
            const float half = 2.9f, r = 0.98f;
            float round = Mathf.PI * r, whole = 4f * half + 2f * round;
            k.Run = Mathf.Repeat(k.Run + metres, whole);
            for (int n = 0; n < Shoes; n++)
            {
                float u = Mathf.Repeat(k.Run + n * whole / Shoes, whole);
                Vector3 at; float turn;
                if (u < 2f * half) { at = P(0f, r, -half + u); turn = 0f; }
                else if (u < 2f * half + round) { turn = (u - 2f * half) / r; at = P(0f, Mathf.Cos(turn) * r, half + Mathf.Sin(turn) * r); }
                else if (u < 4f * half + round) { at = P(0f, -r, half - (u - 2f * half - round)); turn = Mathf.PI; }
                else { turn = Mathf.PI + (u - 4f * half - round) / r; at = P(0f, Mathf.Cos(turn) * r, -half + Mathf.Sin(turn) * r); }
                k.Shoe[n].localPosition = at;
                k.Shoe[n].localRotation = Quaternion.Euler(turn * Mathf.Rad2Deg, 0f, 0f);
            }
            foreach (Transform c in k.Cog) c.Rotate(metres / r * Mathf.Rad2Deg, 0f, 0f, Space.Self);
        }

        /// <summary>A bucket wheel in a fork: nine toothed buckets on a spoked rim, and a motor on the axle.</summary>
        void BuildWheel(int i)
        {
            Digger d = diggers[i] = new Digger();
            d.Yoke = Joint(arms[i].Bones.Grip, "Fork", Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Painted("VoidWhale_Parts_Arm", 0.9f).Fill(0.4f, 0.9f, Fork + 0.3f).Put(d.Yoke, P(s * 0.85f, 0f, Fork * 0.5f));
                Bit(d.Yoke, "Boss", Turned("wheel boss", 14, -0.25f, 0f, -0.25f, 0.55f, 0.1f, 0.62f, 0.25f, 0.45f, 0.25f, 0f), steel, P(s * 0.95f, 0f, Fork), P(0f, s * 90f, 0f));
            }
            Of("Cylinderical_Joint", steel).Fill(2.1f, 1.2f, 1.1f).Put(d.Yoke, P(0f, 0f, 0.1f));
            Works("VoidWhale_Parts_Buffer", 0.3f).Fill(0.9f, 0.5f, 1.5f).Put(d.Yoke, P(0f, 0.75f, 0.7f));
            Kitbash.Join(d.Yoke);
            Transform w = d.Wheel = Joint(d.Yoke, "Wheel", P(0f, 0f, Fork));
            Bit(w, "Rim", Turned("bucket rim", 27, -0.36f, 1.28f, -0.42f, 1.62f, -0.16f, 1.72f, 0.16f, 1.72f, 0.42f, 1.62f, 0.36f, 1.28f, 0f, 1.2f, -0.36f, 1.28f), dark, default, P(0f, 90f, 0f));
            Bit(w, "Axle", Turned("bucket axle", 14, -0.75f, 0f, -0.75f, 0.42f, -0.4f, 0.6f, 0.4f, 0.6f, 0.75f, 0.42f, 0.75f, 0f), steel, default, P(0f, 90f, 0f));
            Mesh pail = Foundry.Merge("overseer bucket",
                (Foundry.Hull("overseer pail", Rib(-0.32f, 0.86f, 0.3f, 0.08f, -0.05f), Rib(0f, 1f, 0.52f, 0.1f, 0.08f), Rib(0.34f, 1.06f, 0.62f, 0.08f, 0.16f)), Foundry.At(0f, 0f, 0f)),
                (Foundry.Hull("overseer pail lip", Rib(0.3f, 1.12f, 0.14f, 0.04f, 0.46f), Rib(0.52f, 1.06f, 0.06f, 0.02f, 0.5f)), Foundry.At(0f, 0f, 0f)));
            Mesh tooth = Foundry.Rod("overseer pail tooth", 5, 0.1f, 0.02f, P(0f, 0.46f, 0.42f), P(0f, 0.52f, 0.66f), P(0f, 0.5f, 0.9f));
            for (int n = 0; n < 9; n++)
            {
                Quaternion q = Quaternion.Euler(n * 40f, 0f, 0f);
                Bit(w, "Bucket", pail, n % 3 == 0 ? hazard : ochre, q * P(0f, 1.78f, 0f), q.eulerAngles);
                for (int t = -1; t <= 1; t++) Bit(w, "Tooth", tooth, pale, q * P(t * 0.38f, 1.78f, 0f), q.eulerAngles);
                Bit(w, "Spoke", MeshKit.Box(P(0.34f, 1f, 0.16f)), steel, q * P(0f, 0.92f, 0f), q.eulerAngles);
            }
            Kitbash.Join(w);
            Part p = d.Hub = WeakPoint("Hub motor", i == 0 ? 0f : Mathf.PI, 0.34f, 30, Amber, 1f, -3f, 1.2f);
            p.Form = 2;
            p.Targetable = false;
            Lamp(p.T, Turned("hub lamp", 12, -0.5f, 0f, -0.48f, 0.3f, -0.3f, 0.52f, 0f, 0.56f), P(0f, 0f, -0.55f));
            Bit(p.T, "Shell", Turned("hub shell", 12, -0.75f, 0.5f, -0.8f, 0.68f, -0.4f, 0.78f, 0f, 0.7f, 0f, 0.5f, -0.75f, 0.5f), steel);
            Ride(p, d.Wheel);
            Guard(new When(q => diggers[q == diggers[0].Hub ? 0 : 1].Bites), p);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            shutterUp = 0f; lastLight = false; lightsOut = true;
            nextLeg = 0;
            // Both arms go into the wall, one either side, and this time they do not come out empty.
            for (int i = 0; i < 2; i++)
            {
                arms[i].At = Face(i == 0 ? 0.12f : Mathf.PI - 0.12f, 0.1f);
                arms[i].Blow.Go();
            }
            var go = new Rehang();
            go.At(0.9f, () =>
            {
                for (int i = 0; i < 2; i++)
                {
                    Arm m = arms[i];
                    Vector3 at = transform.TransformPoint(m.At);
                    Vfx.I.Fireball(at, 1.8f, Dust);
                    Effects.I.Debris(at, Dust, 14, 1.8f);
                    Bones.Shed(m.Head.T, new Vector3(-Side(i) * 3f, -2f, -3f), 1.6f);
                    diggers[i].Yoke.gameObject.SetActive(true);
                    diggers[i].Yoke.localScale = Vector3.one * 0.5f;
                    diggers[i].Yoke.localPosition = P(0f, 0f, 0.6f);
                    diggers[i].Held = diggers[i].Yoke.rotation;
                    m.Bones.Hz = 1.5f;
                }
                dug = true;
                quake = 1.6f;
                AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
                Juice.I.Shake(0.8f);
            });
            for (int n = 0; n < 5; n++)
            {
                int k = new[] { 2, 6, 4, 1, 7 }[n];
                go.At(1f + 0.28f * n, () =>
                {
                    if (shed[k]) return;
                    shed[k] = true;
                    Effects.I.Debris(keys[k].position, Dust, 6, 1.4f);
                    Bones.Shed(keys[k], new Vector3(-keys[k].position.x * 0.2f, -4f, -2f));
                    AudioHub.I.Play(Sfx.Boom, 0.6f, 0.5f);
                });
            }
            // The floor breaks under it, first one side and then the other.
            for (int i = 0; i < 2; i++)
            {
                Track k = tracks[i];
                float s = Side(i), from = 1.5f + 0.35f * i;
                go.At(from, () =>
                {
                    k.T.gameObject.SetActive(true);
                    Vector3 at = pelvis.TransformPoint(P(s * 4.1f, -7.6f, 2f));
                    Vfx.I.Fireball(at, 2.2f, Dust);
                    Effects.I.Debris(at, Dust, 16, 2f);
                    AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
                    Juice.I.Shake(0.5f);
                    quake = 1f;
                    free = true;
                });
                go.Take(k.T, pelvis, P(s * 4.1f, -2.35f, 0f), Quaternion.identity, from + 0.02f, 1.35f, P(s * 1.4f, 0f, 0f), 1f, () => Rehang.Clang(k.T.position, Amber, 1f));
            }
            go.At(3.3f, () => { frame.Kick(P(0f, -5f, 0f), P(14f, 0f, 0f)); quake = 1.2f; });
            // It catches: the wheels run up, the lamp comes on, and it looks round.
            go.At(3.75f, () =>
            {
                lightsOut = false; lit2 = true;
                Vfx.I.Fireball(stackTop[1].position, 1.5f, Amber);
                AudioHub.I.Play(Sfx.Roll, 1f, 0.4f);
                Juice.I.Shake(0.4f);
            });
            go.At(4.5f, () => { });
            BodyAngle = -Mathf.PI * 0.5f;
            wasAngle = BodyAngle; wasZ = CurrentZ;
            yield return go.Run(t =>
            {
                float pull = Tunnel.EaseInOut((t - 0.95f) / 1.1f);
                if (dug) for (int i = 0; i < 2; i++)
                {
                    diggers[i].Yoke.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, pull);
                    diggers[i].Yoke.localPosition = P(0f, 0f, Mathf.Lerp(0.6f, 0f, pull));
                    if (pull < 1f && Random.value < 0.4f) Effects.I.Debris(diggers[i].Wheel.position, Dust, 1, 1f);
                }
                stand = Tunnel.EaseInOut((t - 2.6f) / 0.75f);
                BodyOut = stand * Rides / R;
            });
            foreach (Digger d in diggers) d.Hub.Targetable = true;
            foreach (Arm m in arms) m.Bones.Hz = 5f;
            Body.Radius = 2.7f;
        }

        // ---------------------------------------------------------------- how it moves

        protected override void PoseSecond(float dt)
        {
            if (Form == 1)
            {
                for (int i = 0; i < 2; i++) { Show(tracks[i].T, false); Show(diggers[i].Yoke, false); Show(diggers[i].Hub.T, false); }
                return;
            }
            bool dying = State == St.Dying;
            // The gallery stays where it is while the machine drives about in it.
            gallery.position = new Vector3(0f, 0f, Z);
            for (int i = 0; i < 2; i++) Show(diggers[i].Hub.T, dug && diggers[i].Hub.Alive);
            float turned = Tunnel.Delta(wasAngle, BodyAngle) * 8.5f, came = wasZ - CurrentZ;
            wasAngle = BodyAngle; wasZ = CurrentZ;
            for (int i = 0; i < 2; i++) if (tracks[i].T.gameObject.activeSelf) Roll(tracks[i], came + Side(i) * turned * 0.35f + (Turning && stand > 0.2f && stand < 1f ? dt * 2f : 0f));
            if (dying) return;
            if (lit2) lookAt = PlayerReady ? G.Player.Position : lookAt;
            Quaternion on = Quaternion.Euler(0f, 0f, BodyAngle * Mathf.Rad2Deg + 90f);
            float moving = Mathf.Clamp01((Mathf.Abs(turned) + Mathf.Abs(came)) / Mathf.Max(0.001f, dt) / 8f);
            if (dug)
            {
                frame.Rest = Quaternion.Slerp(frame.Rest, on * Quaternion.Euler(0f, 180f, 0f), 1f - Mathf.Exp(-dt * 9f));
                frame.Shift = on * P(0f, 0.12f * moving * Mathf.Sin(FightTime * 23f), 0f);
                frame.Lean = P(-3f, 0f, 0f);
                chestTurn.Aim = Mathf.Sin(FightTime * 0.6f) * 6f;
                for (int i = 0; i < 2; i++) PoseDigger(i, dt);
            }
            if (!free) return;
            // The legs have hold of the tracks, and carry what the ground does to them.
            foreach (Leg l in legs) l.Bones.Limp = false;
            for (int i = 0; i < 4; i++)
            {
                float s = Side(i), fore = i < 2 ? 1f : -1f;
                Vector3 grip = pelvis.InverseTransformPoint(tracks[i % 2].T.TransformPoint(P(s * 0.5f, 1.9f, fore * 2.1f)));
                legs[i].Bones.Reach = grip.y < -6f ? legs[i].Bones.Reach : grip;
                legs[i].Bones.Elbow = P(s * 1.2f, 0.9f, fore * 0.6f);
                legs[i].Sole.rotation = pelvis.rotation * Quaternion.LookRotation(P(s * 0.4f, 0f, fore));
            }
            if (moving > 0.3f && Random.value < dt * 24f) Effects.I.Debris(tracks[Random.Range(0, 2)].T.TransformPoint(P(0f, -1f, Random.Range(-2.5f, 2.5f))), Dust, 1, 0.8f);
        }

        /// <summary>A wheel is carried high, laid on the ring where its blow is, or put to the rock face; the fork always keeps its axle to you.</summary>
        void PoseDigger(int i, float dt)
        {
            Arm m = arms[i];
            Digger d = diggers[i];
            float s = Side(i);
            bool cutting = d.Cut != null && !d.Cut.Dead;
            Vector3 hand = P(s * 6f, 2.7f + 0.3f * Mathf.Sin(FightTime * 0.9f + i * 2f), Mathf.Lerp(3f, 0.6f, Mathf.InverseLerp(Z, 9f, CurrentZ)));
            Vector3 way = mech.TransformDirection(P(s, 0.35f, 0f));
            if (cutting)
            {
                float a = d.Cut.Angle(0.05f), down = d.Cut.Down;
                hand = chest.InverseTransformPoint(Forge.Polar(a, Mathf.Lerp(8f, 8.4f - Fork, down), Mathf.Lerp(6f, 0.3f, down)));
                way = Forge.Polar(a, 1f);
                if (d.Cut.Struck && !d.Cut.Over)
                {
                    Vector3 rim = Forge.Polar(a, 8.4f + WheelR);
                    if (Random.value < 0.6f) Effects.I.Sparks(rim, Amber, 2);
                    if (Random.value < 0.25f) Effects.I.Debris(rim, Dust, 1, 0.9f);
                    Juice.I.Shake(0.03f);
                }
            }
            else if (d.Bites)
            {
                hand = chest.InverseTransformPoint(Forge.Polar(d.Bite, 8.6f, 12.4f) + Random.insideUnitSphere * 0.12f);
                way = Forge.Polar(d.Bite, 1f, 0.05f);
                if (Random.value < 0.5f) Effects.I.Debris(d.Wheel.position + way * WheelR, Dust, 1, 1.1f);
            }
            m.Bones.Reach = Vector3.Lerp(m.Bones.Reach, hand, 1f - Mathf.Exp(-dt * (cutting ? 22f : 6f)));
            m.Bones.Elbow = P(s, 0.9f, -0.6f);
            Quaternion to = Quaternion.LookRotation(way, Vector3.Cross(Vector3.forward, way));
            d.Held = Quaternion.Slerp(d.Held, to, 1f - Mathf.Exp(-dt * (cutting ? 14f : 5f)));
            d.Yoke.rotation = d.Held;
            d.Rate = Mathf.MoveTowards(d.Rate, !lit2 ? 0f : cutting ? 620f : d.Bites ? 160f + 240f * Mathf.PerlinNoise(FightTime * 5f, i) : 70f, dt * 700f);
            if (!d.Gone) d.Wheel.Rotate((i == 0 ? 1f : -1f) * d.Rate * dt, 0f, 0f, Space.Self);
            // The motor sits on the end of the axle, facing you.
            Vector3 hub = d.Yoke.position + way.normalized * Fork;
            if (d.Hub.Alive) d.Hub.T.SetPositionAndRotation(hub + Vector3.back * 1.2f, Quaternion.identity);
        }

        /// <summary>Along the wall to an angle, and out to a depth.</summary>
        IEnumerator Drive(float to, float depth, float seconds)
        {
            float a = BodyAngle, turn = Tunnel.Delta(a, to), z = CurrentZ;
            yield return Over(seconds, e => { BodyAngle = Tunnel.Wrap(a + turn * e); CurrentZ = Mathf.Lerp(z, depth, e); BodyOut = Rides / Tunnel.ConeRadius(CurrentZ); });
        }

        // ---------------------------------------------------------------- what it does

        const float Lead = 0.85f;       // how far the wheel runs ahead of the machine

        /// <summary>One wheel is laid on the ring on the far side from you and run round it, the machine driving after it with its lamp on.</summary>
        IEnumerator Circuit(float way, float sweep, float hold, float warn)
        {
            int arm = way > 0f ? 0 : 1;
            float land = Tunnel.Wrap(Ship + Mathf.PI - way * 0.5f);
            Warn();
            Digger d = diggers[arm];
            d.Cut = Blow(land, way * sweep, d.Gone ? 0.9f : WheelR, warn, hold, 6f, 11.2f, 0.2f);
            shutterUp = 1f;
            StartCoroutine(Drive(land - way * Lead, 9f, warn - 0.1f));
            yield return Wait(warn);
            CoreOpen = true;
            while (!d.Cut.Over)
            {
                BodyAngle = Tunnel.Wrap(d.Cut.Angle() - way * Lead);
                yield return null;
            }
            CoreOpen = false;
        }

        /// <summary>Both wheels bite the rock face and throw what they cut round the ring in a running line.</summary>
        IEnumerator Spoil()
        {
            shutterUp = 0f;
            yield return Drive(BodyAngle, Z, 1.1f);
            Warn();
            for (int i = 0; i < 2; i++)
            {
                if (diggers[i].Gone) continue;
                diggers[i].Bites = true;
                diggers[i].Bite = Tunnel.Wrap(BodyAngle - Side(i) * 1.15f);
            }
            quake = 0.8f;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f);
            yield return Wait(0.7f);
            int count = Halved ? 11 : 9;
            float way = Random.value < 0.5f ? 1f : -1f, a = Ship - way * 0.45f;
            for (int k = 0; k < count; k++, a += way * 0.6f)
            {
                Digger d = diggers[k % 2].Bites ? diggers[k % 2] : diggers[1 - k % 2];
                Vector3 from = d.Bites ? d.Wheel.position : arms[k % 2].Bones.Grip.position;
                G.AddHazard(Lump.Create(G.HazardRoot, from, a, 12f, 12f, k % 3 == 0 ? 1.4f : 1.1f, 0f, 0f, 0, new Color(0.55f, 0.44f, 0.5f)));
                AudioHub.I.Play(Sfx.Boom, 0.35f, Random.Range(0.6f, 0.8f));
                quake = Mathf.Max(quake, 0.5f);
                yield return Wait(Halved ? 0.3f : 0.38f);
            }
            yield return Wait(0.8f);
            foreach (Digger d in diggers) d.Bites = false;
        }

        /// <summary>It pulls the gallery's own steel down across the lane, one set after another.</summary>
        IEnumerator Steel()
        {
            Warn();
            quake = 1f;
            StartCoroutine(Drive(Ship, Z, 1.4f));
            yield return LayChords(Halved ? 4 : 3, 1.9f, 0.45f, Amber, Halved ? 1.25f : 1.5f, 2);
            yield return Wait(1.2f);
        }

        protected override IEnumerator SecondRound()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            yield return Circuit(way, 5.7f, Halved ? 4.1f : 4.7f, 1.7f);
            if (Halved)
            {
                // And back the other way, on the other wheel.
                yield return Wait(0.3f);
                yield return Circuit(-way, 4.6f, 3.6f, 1.5f);
            }
            yield return Spoil();
            yield return Wait(0.5f);
            if (Random.value < (Halved ? 0.8f : 0.6f)) yield return Steel();
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int i = 0; i < 2; i++)
            {
                Digger d = diggers[i];
                if (p != d.Hub) continue;
                d.Gone = true; d.Bites = false;
                Vfx.I.Fireball(d.Wheel.position, 2.4f, Amber);
                Bones.Shed(d.Wheel, new Vector3(-Side(i) * 4f, 1f, -2f), 3f);
                arms[i].Bones.Kick(P(Side(i) * 8f, 6f, 0f));
                quake = 1f;
            }
        }

        protected override void OnSecondHalved()
        {
            Vfx.I.Fireball(chest.position, 2f, Amber);
            Bones.Shed(stacks[1].T, new Vector3(2f, 5f, -2f));
            stacks[1].Limp = true;
            quake = 1f;
        }
    }
}
