using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 60, THE CHOIR (RSG-T135): eight tall black gunships standing bow up in a ring, each on a jointed docking arm out of a white command core. One
    /// leads: its cowl goes back and it plays a phrase onto the ring, and the ships round from it play the same phrase after it, each one place further on.
    /// The leader's bare throat is where it can be silenced, and while there is no leader the core is uncovered. A silenced ship leaves a rest in
    /// every phrase after it.
    /// </summary>
    public sealed partial class TheChoir : KitBoss
    {
        const int Voices = 8;
        const float Place = Tunnel.TwoPi / Voices, Out = 4.7f;
        static readonly Color Song = new Color(1f, 0.86f, 0.55f), Answer = new Color(0.62f, 0.8f, 1f);

        sealed class Voice
        {
            public Transform T, Throat;
            public Skeleton.Limb Arm;
            public Skeleton.Hinge Cowl, Chin;
            public readonly Skeleton.Hinge[] Skirt = new Skeleton.Hinge[3];
            public readonly Skeleton.Beat Bow = new Skeleton.Beat(0.42f, 0.1f, 0.2f, 0.6f);
            public readonly MeshRenderer[] Seams = new MeshRenderer[3];
            public MeshRenderer Halo;
            public Part Part;
            public float Lit, Smoke;
            public bool Silent, Out;
        }

        /// <summary>Only the one that leads can be hurt, and only with its cowl back.</summary>
        sealed class Leading : Lock
        {
            internal Part Now;
            public override bool Open(Part p) => p == Now;
        }

        readonly Voice[] voices = new Voice[Voices];
        readonly Skeleton.Hinge[] shutters = new Skeleton.Hinge[Voices];
        readonly Leading leading = new Leading();
        Skeleton.Float keel;
        Skeleton.Spring turn;
        Transform rig, collar, heart, nave;
        MeshRenderer glow;
        Timed bare;
        float turnAt, open, held;
        int leader = -1;
        bool hushed;

        protected override float Uptime => 0.4f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body: facing you, so its angles are the ring's

        protected override void Build()
        {
            Body.Radius = 1.9f;
            Material black = Skins.Of(Surface.Plate, new Color(0.05f, 0.047f, 0.055f), 2.4f, 0.04f), iron = Skins.Of(Surface.Plate, new Color(0.13f, 0.125f, 0.135f), 2f, 0.05f), white = Skins.Of(Surface.Plate, new Color(0.36f, 0.35f, 0.33f), 2.4f, 0.09f), gilt = Skins.Of(Surface.Plate, new Color(0.48f, 0.35f, 0.15f), 2f, 0.08f);
            rig = NewNode("Rig");
            BuildCore(iron, white, gilt);
            for (int i = 0; i < Voices; i++) BuildVoice(i, black, iron, white, gilt);
            keel = Bones.Hang(rig, 0.6f, 0.85f);
            keel.Breath = 0.12f;
            keel.Roll = 0.4f;
            Heart("Command core", 60, Color.white, 0.1f);
            Bit(Core.T, "Lamp", Turned("choir core", 18, -0.62f, 0f, -0.55f, 0.36f, -0.15f, 0.6f, 0.3f, 0.6f, 0.5f, 0f), Look.Lit(Color.black));
            for (int k = 0; k < 4; k++) Bit(Core.T, "Hoop", Turned("choir core hoop", 18, -0.05f, 0.58f, -0.05f, 0.7f, 0.05f, 0.7f, 0.05f, 0.58f), gilt, P(0f, 0f, -0.3f + 0.2f * k));
            Ride(Core, heart);
            bare = Guard(new Timed(1f), Core);
            CoreOpen = true;
            BuildSecond();
        }

        /// <summary>The command core: a white turned hull end on to you, its face shut by eight leaves, in a collar that carries the arms round.</summary>
        void BuildCore(Material iron, Material white, Material gilt)
        {
            Transform c = nave = Joint(rig, "Core hull", Vector3.zero);
            Bit(c, "Hull", Turned("choir hull", 30, -5.4f, 0f, -5.2f, 0.9f, -4.4f, 1.4f, -2.6f, 1.55f, -2.4f, 1.9f, -0.6f, 1.95f, 0.2f, 1.7f, 0.6f, 1.42f, 0.4f, 1.2f, -0.4f, 1.1f, -0.5f, 0f), white, default, P(0f, 180f, 0f));
            for (int k = 0; k < 4; k++) Bit(c, "Band", Turned("choir band" + k, 30, -0.09f, 1.4f, -0.09f, k == 0 ? 1.78f : 2.02f - 0.12f * (k - 1), 0.09f, k == 0 ? 1.78f : 2.02f - 0.12f * (k - 1), 0.09f, 1.4f), gilt, P(0f, 0f, new[] { -0.25f, 0.7f, 2.9f, 3.9f }[k]));
            for (int k = 0; k < 4; k++) Bit(c, "Fin", Foundry.Sheet("choir fin", 5, 3, (u, v) => P(1.3f + 1.5f * u, 0f, 3.2f + 1.4f * u + v * (2.4f - 1.2f * u)), (u, v) => 0.12f * (1f - 0.5f * u)), white, default, P(0f, 0f, 45f + 90f * k));
            for (int k = 0; k < 12; k++) Bit(c, "Port", MeshKit.Box(P(0.05f, 0.16f, 0.34f)), Look.Glow(new Color(1f, 0.9f, 0.7f), 1.2f), Forge.Polar(k * Tunnel.TwoPi / 12f + 0.13f, 1.96f, 1.9f), Refit.Spoke(k * Tunnel.TwoPi / 12f + 0.13f));
            Kitbash.Join(c);
            heart = Joint(rig, "Seat", P(0f, 0f, 0.1f));
            glow = Signals.Light(heart, "Glow", Look.HaloCard, P(0f, 0f, -0.9f), 4.6f);
            for (int k = 0; k < Voices; k++)
            {
                float a = (k + 0.5f) * Place;
                Transform root = Joint(rig, "Shutter root", Forge.Polar(a, 1.42f, -0.55f), Refit.Spoke(a)), s = Joint(root, "Shutter", Vector3.zero);
                Bit(s, "Leaf", Foundry.Sheet("choir shutter", 5, 4, (u, v) => { float r = Mathf.Lerp(1.42f, 0.06f, v), b = (u - 0.5f) * Place * 1.04f; return P(r * Mathf.Cos(b) - 1.42f, r * Mathf.Sin(b), -0.62f * Mathf.Sin(v * Mathf.PI * 0.5f)); }, (u, v) => 0.09f), k % 2 == 0 ? white : gilt);
                Knuckle(s, 0.4f, 0.1f, iron);
                Kitbash.Join(s);
                shutters[k] = Bones.Bend(s, Vector3.up, -118f, 4f, 2f, 0.72f);
            }
            collar = Joint(rig, "Collar", P(0f, 0f, 1.7f));
            Transform w = Joint(collar, "Works", Vector3.zero);
            Bit(w, "Ring", Turned("choir collar", 32, -0.6f, 1.95f, -0.6f, 2.3f, -0.3f, 2.5f, 0.3f, 2.5f, 0.6f, 2.3f, 0.6f, 1.95f), iron);
            for (int k = 0; k < Voices; k++) Bit(w, "Socket", Foundry.Hull("choir socket", Rib(-0.5f, 0.7f, 0.7f, 0.15f), Rib(0.5f, 0.7f, 0.7f, 0.15f)), iron, Forge.Polar(k * Place, 2.35f), Refit.Spoke(k * Place));
            Kitbash.Join(w);
        }

        /// <summary>One of the eight: the arm it stands on, and the ship, upright whatever the arm does, in a cowl.</summary>
        void BuildVoice(int i, Material black, Material iron, Material white, Material gilt)
        {
            var v = voices[i] = new Voice();
            float a = i * Place;
            Transform upper = Joint(collar, "Arm", Forge.Polar(a, 2.45f)), lower = Joint(upper, "Fore", P(0f, 0f, 1.7f)), hand = Joint(lower, "Clamp", P(0f, 0f, 1.7f));
            Transform one = Joint(upper, "Works", Vector3.zero), two = Joint(lower, "Works", Vector3.zero), three = Joint(hand, "Works", Vector3.zero);
            Knuckle(one, 0.6f, 0.3f, gilt); Knuckle(two, 0.5f, 0.27f, gilt);
            for (int e = -1; e <= 1; e += 2)
            {
                Bit(one, "Beam", Foundry.Hull("choir beam", Rib(0f, 0.18f, 0.5f, 0.05f), Rib(0.9f, 0.2f, 0.36f, 0.05f), Rib(1.7f, 0.18f, 0.44f, 0.05f)), white, P(0.24f * e, 0f, 0f));
                Bit(two, "Line", Foundry.Rod("choir line" + e, 5, 0.06f, 0.06f, P(0.24f * e, 0.2f, 0f), P(0.3f * e, 0.32f, 0.8f), P(0.2f * e, 0.15f, 1.7f)), black);
            }
            Bit(one, "Brace", MeshKit.Box(P(0.4f, 0.1f, 1f)), iron, P(0f, 0f, 0.85f));
            Bit(two, "Tube", Turned("choir fore", 12, 0f, 0.2f, 0.5f, 0.24f, 0.6f, 0.17f, 1.7f, 0.14f), white);
            for (int k = 0; k < 3; k++) { Bit(three, "Claw", Foundry.Rod("choir claw", 5, 0.12f, 0.06f, Vector3.zero, P(0.42f, 0f, 0.1f), P(0.5f, 0f, 0.55f)), iron, default, P(0f, 0f, 120f * k)); }
            Bit(three, "Plate", Turned("choir clamp", 12, -0.1f, 0f, -0.1f, 0.34f, 0.12f, 0.34f, 0.12f, 0f), gilt);
            Kitbash.Join(one); Kitbash.Join(two); Kitbash.Join(three);
            v.Arm = Bones.Arm(upper, lower, hand, 1.7f, 0.85f);
            v.Arm.Elbow = P(0f, 0f, 1f);

            v.T = Joint(rig, "Voice", Forge.Polar(a, Out));
            Transform hull = Joint(v.T, "Hull", Vector3.zero, P(0f, 180f, 0f));
            Refit.Ship(hull, "MeteorMantis", 6, 4.9f, 1.1f, new Color(0.24f, 0.23f, 0.28f), t =>
            {
                Bit(t, "Body", Foundry.Hull("choir ship", Rib(-2.4f, 0.7f, 0.7f, 0.2f), Rib(-1.2f, 1.3f, 1f, 0.3f), Rib(1f, 1f, 0.9f, 0.25f), Rib(2.4f, 0.3f, 0.3f, 0.1f)), black, default, P(-90f, 0f, 0f));
            });
            // The cowl: a hood of two leaves over the prow, its peak forward, on a hinge behind; under it a chin plate, and between them the slit.
            Transform head = Joint(v.T, "Head", P(0f, 1.3f, -0.35f)), works = Joint(head, "Works", Vector3.zero);
            Bit(works, "Collar", Turned("choir gorget", 16, -0.3f, 0.5f, -0.24f, 0.74f, 0.1f, 0.66f, 0.42f, 0.5f), iron, P(0f, -0.4f, 0.1f), P(-90f, 0f, 0f));
            Bit(works, "Throat", Turned("choir throat", 14, -0.5f, 0f, -0.45f, 0.4f, 0.2f, 0.42f, 0.32f, 0.36f, 0.2f, 0.26f, 0f, 0f), black, P(0f, 0.1f, 0f), P(0f, 180f, 0f));
            Bit(works, "Gun", Turned("choir gun", 10, 0f, 0.13f, 0.5f, 0.1f, 0.5f, 0.16f, 0.72f, 0.16f, 0.72f, 0.07f), iron, P(0f, -0.2f, -0.2f), P(0f, 180f, 0f));
            Kitbash.Join(works);
            v.Throat = Joint(head, "Bare", P(0f, 0.12f, -0.34f));
            Transform cowl = Joint(head, "Cowl", P(0f, 0.35f, 0.5f)), chin = Joint(head, "Chin", P(0f, -0.35f, -0.1f));
            for (int e = -1; e <= 1; e += 2)
            {
                int s = e;
                Bit(cowl, "Leaf", Foundry.Sheet("choir cowl" + e, 6, 6, (u, w) => { float r = 0.78f * Mathf.Sin(Mathf.Lerp(0.5f, 1.5f, w)), b = u * 1.75f; return P(s * r * Mathf.Sin(b), 1.15f * Mathf.Cos(b * 0.9f) - 0.5f - 0.5f * w * u, 0.15f - 1.35f * w - 0.32f * w * (1f - u)); }, (u, w) => 0.09f), black);
                Bit(cowl, "Hem", Foundry.Rod("choir cowl hem" + e, 5, 0.06f, 0.05f, P(0f, 0.68f, -1.52f), P(0.5f * s, 0.4f, -1.34f), P(0.8f * s, -0.2f, -1.24f), P(0.76f * s, -0.95f, -1.2f)), gilt);
            }
            Kitbash.Join(cowl);
            v.Cowl = Bones.Bend(cowl, Vector3.right, -4f, 100f, 1.8f, 0.75f);
            Bit(chin, "Plate", Foundry.Sheet("choir chin", 6, 3, (u, w) => { float b = (u - 0.5f) * 2.2f; return P(0.62f * Mathf.Sin(b), -0.1f - 0.8f * w, -0.5f * Mathf.Cos(b) - 0.24f + 0.2f * w); }, (u, w) => 0.08f), iron);
            v.Chin = Bones.Bend(chin, Vector3.right, -40f, 10f, 2f, 0.75f);
            // Three long plates hung from the waist, that swing as it moves.
            for (int k = 0; k < 3; k++)
            {
                Transform s = Joint(v.T, "Skirt", P((k - 1f) * 0.62f, -0.55f, -0.42f + 0.12f * Mathf.Abs(k - 1f)), P(0f, (k - 1f) * -24f, 0f));
                Bit(s, "Plate", Foundry.Sheet("choir skirt", 3, 7, (u, w) => P((u - 0.5f) * (0.62f + 0.24f * w), -2.3f * w, -0.16f * Mathf.Sin(w * 2.4f)), (u, w) => 0.07f), black);
                Bit(s, "Weight", Foundry.Rod("choir skirt hem", 5, 0.06f, 0.06f, P(-0.43f, -2.3f, -0.1f), P(0.43f, -2.3f, -0.1f)), gilt);
                v.Seams[k] = Signals.Light(s, "Seam", Signals.Ribbon, P(0f, -0.1f, -0.24f));
                v.Seams[k].transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.back);
                v.Seams[k].transform.localScale = P(0.2f, 1f, 2.2f);
                v.Skirt[k] = Bones.Bend(s, Vector3.right, -34f, 34f, 0.9f, 0.5f);
            }
            v.Halo = Signals.Light(v.Throat, "Halo", Look.HaloCard, P(0f, 0f, -0.5f), 2.6f);
            v.Part = WeakPoint("Voice " + (i + 1), a, 0.3f, 7, Song, Out / Tunnel.ConeRadius(Z), -0.6f, 1.1f);
            Bit(v.Part.T, "Lamp", Turned("choir lamp", 12, -0.24f, 0f, -0.2f, 0.2f, 0f, 0.29f, 0.14f, 0.24f, 0.18f, 0f), Look.Lit(Color.black));
            v.Part.Form = 1;
            Ride(v.Part, v.Throat);
            Guard(leading, v.Part);
        }

        // ---------------------------------------------------------------- the fight

        /// <summary>The place in the ring where a voice stands now, counted from the right.</summary>
        int PlaceOf(int i) => i + Mathf.RoundToInt(turnAt / (Place * Mathf.Rad2Deg));

        protected override IEnumerator Round()
        {
            var up = new List<int>();
            for (int i = 0; i < Voices; i++) if (!voices[i].Silent) up.Add(i);
            if (up.Count == 0) { yield return Alone(); yield break; }

            // The ring goes round a place, and another takes the lead.
            int way = Random.value < 0.5f ? 1 : -1, was = leader;
            leader = up[Random.Range(0, up.Count)];
            if (leader == was && up.Count > 1) leader = up[(up.IndexOf(leader) + 1) % up.Count];
            turnAt += way * Place * Mathf.Rad2Deg;
            hushed = false;
            AudioHub.I.Play(Sfx.Warning, 0.45f, 0.8f);
            yield return Wait(0.55f);
            leading.Now = voices[leader].Part;

            bool late = Halved;
            // The phrase, in places on from whoever plays it, and how far the next one is behind.
            int[] phrase = late ? new[] { 0, 3, 5 } : Random.value < 0.5f ? new[] { 0, 3 } : new[] { 0, 2 };
            float every = late ? 0.56f : 0.64f;
            for (int time = 0; time < 2 && !hushed; time++)
            {
                for (int n = 0; n < Voices && !hushed; n++)
                {
                    int i = (leader + way * n + Voices * 2) % Voices;
                    if (!voices[i].Silent) Play(i, phrase, way, Song);
                    // The second voice comes in half way through, from across the ring, going the other way round.
                    int j = (leader + 4 - way * (n - 3) + Voices * 3) % Voices;
                    if (late && n >= 3 && !voices[j].Silent && j != i) Play(j, new[] { 0 }, -way, Answer);
                    yield return Wait(every);
                }
                if (!hushed) yield return Wait(0.8f);
            }
            leading.Now = null;
            if (!hushed) { yield return Wait(0.4f); yield break; }

            // Nobody leads. The leaves of the core stand open until someone takes it up again.
            bare.Show(2.5f);
            open = 1f;
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.7f);
            for (int n = 0; n < 2; n++)
            {
                yield return Wait(0.8f);
                int i = Random.Range(0, Voices);
                if (!voices[i].Silent) StartCoroutine(AimedBurst(() => voices[i].Throat.position, 2, 0.2f, 13.5f, () => State != St.Fight));
            }
            yield return Wait(0.8f);
            open = 0f;
        }

        void Play(int i, int[] phrase, int way, Color color)
        {
            Voice v = voices[i];
            v.Bow.Go();
            foreach (int note in phrase)
                G.AddHazard(Downpour.Create(G.HazardRoot, v.Throat.position, (PlaceOf(i) + way * note) * Place, 0.33f, 0.95f, 0.3f, false, color));
            AudioHub.I.Play(Sfx.Ping, 0.5f, 0.5f * Mathf.Pow(2f, new[] { 0, 2, 3, 5, 7, 8, 10, 12 }[(i - leader + Voices) % Voices] / 12f));
        }

        /// <summary>All eight are silent, and the core has only its own guns.</summary>
        IEnumerator Alone()
        {
            bare.Show(8f);
            open = 1f;
            float a = Tunnel.Wrap(G.Player.Angle);
            for (int n = 0; n < 4; n++)
            {
                Slices(0.3f, Color.white, 0.95f, 0.3f, a, a + Mathf.PI * 0.5f, a + Mathf.PI, a - Mathf.PI * 0.5f);
                a += 0.52f;
                yield return Wait(0.95f);
            }
            yield return AimedBurst(() => heart.position, 4, 0.18f, 15f, () => State != St.Fight);
            yield return Wait(0.6f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int n = 0; n < 2; n++) if (p == palms[n]) { StillHand(n); return; }
            foreach (Voice v in voices)
            {
                if (v.Part != p) continue;
                v.Silent = true;
                hushed = true;
                leading.Now = null;
                Vfx.I.Fireball(v.Throat.position, 1.1f, Song);
                AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.9f);
                Juice.I.Shake(0.35f);
                v.Arm.Kick(P(0f, -3f, 5f));
                v.Cowl.Limp = v.Chin.Limp = true;
                v.Cowl.Droop = 70f; v.Chin.Droop = -30f;
            }
        }

        protected override void OnHalved()
        {
            keel.Kick(P(0f, 0.6f, 2f), P(8f, 0f, 14f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.4f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            bool dying = State == St.Dying;
            if (Form == 2) return;
            turn.Tick(turnAt, 0.8f, 0.85f, dt);
            collar.localRotation = Quaternion.Euler(0f, 0f, turn.At);
            keel.Lean = P(1.6f * Mathf.Sin(FightTime * 0.45f), 2.2f * Mathf.Sin(FightTime * 0.31f), 0f);
            for (int k = 0; k < Voices; k++) shutters[k].Aim = -108f * open - (open > 0f ? 3f * Mathf.Sin(FightTime * 6f + k) : 0f);
            // They come in drawn close about the core, and stand out from it as it stops.
            float spread = Mathf.Lerp(0.7f, 1f, Tunnel.EaseInOut(Mathf.Clamp01(1f - (CurrentZ - Z) / 30f))), near = Mathf.Clamp01(1f - (CurrentZ - Z) / 60f);
            Signals.Tint(glow, new Color(1f, 0.95f, 0.85f) * (near * (dying ? 0.15f : 0.1f + 0.75f * open)));
            for (int i = 0; i < Voices; i++)
            {
                Voice v = voices[i];
                v.Bow.Tick(dt);
                bool leads = leading.Now == v.Part && !dying, dead = v.Silent || v.Out;
                float sing = v.Bow.Busy && !dead ? 1f : 0f, breath = 0.1f * Mathf.Sin(FightTime * 1.2f + i * Place);
                v.Lit = Mathf.MoveTowards(v.Lit, dead ? 0f : Mathf.Max(leads ? 0.8f : 0.3f, sing), dt * (sing > 0f ? 4f : 1.6f));
                // The arm draws back, then sets the ship forward on its note; the leader stands in front of the others all the time.
                float push = dead ? 1.3f : v.Bow.Mix(0f, 0.7f, -1.1f) - (leads ? 1.1f : 0f);
                v.Arm.Reach = Forge.Polar(i * Place, (Out + (dead ? 0.25f : breath)) * spread, -0.55f + push);
                Transform grip = v.Arm.Grip;
                Vector3 at = rig.InverseTransformPoint(grip.position) + P(0f, dead ? -0.35f : 0f, -0.85f);
                float drift = (at.x - v.T.localPosition.x) / Mathf.Max(0.001f, dt);
                v.T.localPosition = at;
                float bow = dead ? 26f : v.Bow.Mix(0f, -10f, 16f);
                v.T.localRotation = Quaternion.Slerp(v.T.localRotation, Quaternion.Euler(-bow, 0f, dead ? 9f * Mathf.Sin(i * 2.4f) : Mathf.Clamp(-drift * 1.6f, -14f, 14f)), 1f - Mathf.Exp(-dt * 7f));
                if (!v.Cowl.Limp)
                {
                    v.Cowl.Aim = leads ? 82f : sing * 14f;
                    v.Chin.Aim = leads ? -28f : -8f * sing;
                }
                for (int k = 0; k < 3; k++) v.Skirt[k].Aim = Mathf.Clamp(bow * 0.9f + 4f * Mathf.Sin(FightTime * 1.4f + i + k), -30f, 30f);
                Color c = leads ? Color.Lerp(Song, Color.white, 0.3f) : Song;
                float flick = 0.9f + 0.1f * Mathf.Sin(Time.time * 19f + i);
                for (int k = 0; k < 3; k++) Signals.Tint(v.Seams[k], c * (near * v.Lit * flick * 1.3f));
                Signals.Tint(v.Halo, c * (near * flick * (v.Lit * 0.5f + held * (v.Out || dead ? 0f : 0.9f))));
                v.Smoke -= dt;
                if (v.Silent && !dying && v.Smoke < 0f) { v.Smoke = 0.35f; Vfx.I.Burn(v.Throat.position, 0.7f, Random.value); }
            }
        }

        protected override IEnumerator Die()
        {
            // Whoever is still singing stops, one after another. The last goes on alone for as long as it can.
            leading.Now = null; open = 1f;
            Vfx.I.Fireball(heart.position, 1.6f, Color.white);
            AudioHub.I.DuckMusic(true);
            var up = new List<int>();
            for (int i = 0; i < Voices; i++) if (!voices[i].Silent) up.Add(i);
            // If you had silenced them all, one of them finds its voice again for this.
            if (up.Count == 0) { voices[leader < 0 ? 0 : leader].Silent = false; up.Add(leader < 0 ? 0 : leader); }
            foreach (int i in up) voices[i].Bow.Go();
            yield return Wait(0.8f);
            for (int n = 0; n < up.Count - 1; n++)
            {
                Voice v = voices[up[n]];
                v.Out = true;
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.75f - 0.05f * n);
                yield return Wait(Mathf.Max(0.22f, 0.42f - 0.03f * n));
            }
            Voice last = voices[up[up.Count - 1]];
            for (float t = 0f; t < 2.4f; t += 0.3f)
            {
                held = Mathf.Lerp(1f, 0.35f, t / 2.4f);
                last.Bow.Go();
                AudioHub.I.Play(Sfx.Ping, 0.4f * held + 0.1f, 0.5f);
                yield return Wait(0.3f);
            }
            held = 0f;
            last.Out = true;
            yield return Wait(1f);
            yield return GoDark(1.8f);
            AudioHub.I.DuckMusic(false);
            HideAll();
            yield return Wait(0.4f);
        }
    }
}
