using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 62, THE INQUISITOR: a long Cordon search gunship lying across the way, a scanner turret on a lattice mast amidships, folding
    /// radiators along her after deck and two long guns on trusses out of her flank (RSG-T136). Her beam goes round the ring and does no harm by
    /// itself: but whoever moves while it is on them it stops on, and both guns fire there. After each sweep the scanner's sleeve runs back while
    /// it records, and the optics are bare.
    /// </summary>
    public sealed class Inquisitor : KitBoss
    {
        static readonly Color Lime = new Color(0.72f, 1f, 0.36f), Fire = new Color(1f, 0.22f, 0.1f);

        sealed class Gun
        {
            public float S;
            public Transform Mount, Muzzle, Barrel;
            public Skeleton.Spring Back;
            public Quaternion Aim;
        }

        const int Panels = 4, Folds = 4;
        readonly Gun[] guns = new Gun[2];
        readonly Timed gate = new Timed(1f);
        /// <summary>The radiators from the stern forward, and every joint of them from the deck outward.</summary>
        readonly List<Transform> radiators = new List<Transform>();
        readonly List<Skeleton.Hinge> joints = new List<Skeleton.Hinge>();
        Skeleton.Float keel;
        Skeleton.Hinge mast;
        Skeleton.Spring sleeveAt;
        Transform frame, yoke, head, sleeve, eye, reel;
        Quaternion look;
        Material plate, dark, steel, iron, olive;
        SearchBeam beam;
        Vector3? gunsAt;
        float folded = 1f;
        bool caught, dying;

        protected override float Uptime => 0.38f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 2.2f;
            plate = Skins.Of(Surface.Plate, new Color(0.165f, 0.17f, 0.18f), 1.9f, 0.08f);
            dark = Skins.Of(Surface.Plate, new Color(0.1f, 0.104f, 0.112f), 2.2f, 0.05f);
            steel = Skins.Of(Surface.Plate, new Color(0.27f, 0.275f, 0.285f), 1.4f, 0.09f);
            iron = Skins.Of(Surface.Plate, new Color(0.055f, 0.057f, 0.062f), 1.8f, 0.04f);
            olive = Skins.Of(Surface.Plate, new Color(0.2f, 0.24f, 0.1f), 1.9f, 0.07f);
            frame = NewNode("Search gunship");
            frame.localPosition = P(0.8f, -1.2f, 2.6f);
            // Across the way: her bow to your right and a little toward you, leaning over so that her deck is seen.
            frame.localRotation = Quaternion.Euler(-17f, 0f, 0f) * Quaternion.Euler(0f, 124f, 0f);
            BuildShip();
            for (int k = 0; k < Panels; k++) BuildRadiator(k);
            BuildScanner();
            for (int i = 0; i < 2; i++) BuildGun(i);
            look = frame.rotation;
            keel = Bones.Hang(frame, 0.6f, 0.5f);
            keel.Breath = 0.12f; keel.Roll = 0.5f;
            CoreOpen = true;
            Guard(gate, Core);
        }

        /// <summary>The ship, a stock long-hulled gunship; the footings of what was added to her, and two small turrets on her far side.</summary>
        void BuildShip()
        {
            Transform t = Node(frame, "Ship");
            if (!Kitbash.Real || !(Fleet.Make(t, "VoidWhale", 9, Livery.Grey, 18f, 0.5f) is Transform stock))
                Bit(t, "Hull", Foundry.Hull("inq hull", Rib(-9f, 4f, 2f, 0.5f), Rib(-6f, 6.4f, 3f, 0.8f), Rib(0f, 5.4f, 2.2f, 0.6f), Rib(5f, 4f, 1.6f, 0.4f), Rib(9f, 1.2f, 0.6f, 0.2f)), plate);
            else stock.localPosition = Vector3.zero;
            Transform b = Node(frame, "Footings");
            Bit(b, "Mast deck", Foundry.Hull("inq mast deck", Rib(-1.5f, 1.9f, 0.4f, 0.12f), Rib(-1.2f, 2.3f, 0.6f, 0.16f), Rib(1.2f, 2.3f, 0.6f, 0.16f), Rib(1.5f, 1.9f, 0.4f, 0.12f)), dark, P(0f, 1f, 1.4f));
            Bit(b, "Radiator deck", Foundry.Hull("inq radiator deck", Rib(-3.1f, 0.9f, 0.4f, 0.1f), Rib(-2.8f, 1.2f, 0.6f, 0.14f), Rib(2.8f, 1.2f, 0.6f, 0.14f), Rib(3.1f, 0.9f, 0.4f, 0.1f)), dark, P(-0.3f, 1.2f, -4.8f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(b, "Deck edge", MeshKit.Box(P(0.07f, 0.09f, 2.4f)), olive, P(s * 1.12f, 1.28f, 1.4f));
                Works("SpaceSphinx_PipeSec", 0.18f).Fill(0.16f, 0.16f, 5f).Put(b, P(s * 0.75f, 1.35f, -1.8f));
                Exhaust.Make(frame, 0.42f, 3.4f, new Color(0.85f, 1f, 0.7f), P(s * 0.9f, 0.2f, -9f), Quaternion.identity);
                // On the far flank, trained along her: a pair of light turrets that never fire.
                float z = s * 2.4f + 0.6f;
                Of("Bridge_Truss", steel).Fill(0.4f, 1.9f, 0.4f).Put(b, P(-3f, 0.2f, z), P(0f, 0f, 90f));
                Of("Bridge_TurretHexagonal", plate).Fill(1f, 0.4f, 1f).Put(b, P(-4f, 0.45f, z));
                Of("Bridge_TurretLock", dark).Fill(0.7f, 0.5f, 1f).Put(b, P(-4f, 0.8f, z));
                for (int e = -1; e <= 1; e += 2) Bit(b, "Light barrel", Turned("inq light barrel", 8, 0f, 0f, 0f, 0.09f, 0.5f, 0.09f, 0.55f, 0.05f, 1.8f, 0.045f, 1.8f, 0f), iron, P(-4f + e * 0.17f, 0.85f, z + 0.4f));
            }
            Kitbash.Join(b);
        }

        /// <summary>One radiator: four thin finned panels, each hinged on the last with its edge lapped over, that fold flat on the deck.</summary>
        void BuildRadiator(int k)
        {
            Transform on = Node(frame, "Radiator", P(-0.3f, 1.5f, -7f + 1.45f * k), P(-20f, 0f, 0f));
            radiators.Add(on);
            const float tall = 1.22f, wide = 1.1f;
            for (int q = 0; q < Folds; q++)
            {
                Transform p = Node(on, "Panel", q == 0 ? Vector3.zero : P(0f, tall, 0f));
                float w = wide - 0.1f * q;
                Bit(p, "Sheet", MeshKit.Box(P(0.06f, tall + 0.1f, w)), dark, P(0f, tall * 0.5f, 0f));
                for (int e = -1; e <= 1; e += 2) Bit(p, "Spar", MeshKit.Box(P(0.12f, tall + 0.06f, 0.07f)), e > 0 ? olive : steel, P(0f, tall * 0.5f, e * w * 0.5f));
                for (int l = 0; l < 5; l++) Bit(p, "Fin", MeshKit.Box(P(0.16f, 0.035f, w - 0.14f)), l % 2 == 0 ? steel : iron, P(0f, 0.2f + 0.21f * l, 0f));
                Bit(p, "Pin", Turned("inq pin" + q, 8, w * -0.56f, 0f, w * -0.56f, 0.085f, w * 0.56f, 0.085f, w * 0.56f, 0f), steel);
                on = p;
                Skeleton.Hinge h = Bones.Bend(p, Vector3.forward, -175f, 175f, 1.5f, 0.75f);
                joints.Add(h);
                h.Snap(Fold(joints.Count - 1, 1f));
            }
            Kitbash.Join(on);
            for (Transform p = on.parent; p != radiators[k]; p = p.parent) Kitbash.Join(p, p.Find("Panel"));
        }

        /// <summary>How a joint is held: 0, the radiator stands, each panel a little askew to the one below; 1, they lie zigzag over her far side.</summary>
        static float Fold(int joint, float folded)
        {
            int k = joint / Folds, q = joint % Folds;
            float stands = q == 0 ? (k % 2 == 0 ? 10f : -6f) : q % 2 == 0 ? 8f : -8f, lies = q == 0 ? 84f : q % 2 == 0 ? 172f : -172f;
            return Mathf.Lerp(stands, lies, folded);
        }

        /// <summary>The scanner: a slim tube in a fork, on a four-legged lattice mast amidships. A sleeve covers its optics and runs back along it.</summary>
        void BuildScanner()
        {
            Transform m = Node(frame, "Mast", P(0f, 1.2f, 1.4f));
            const float high = 2.9f;
            Vector3 Leg(int c, float u) { float w = Mathf.Lerp(0.72f, 0.24f, u); return P((c == 0 || c == 3 ? -1f : 1f) * w, u * high, (c < 2 ? -1f : 1f) * w); }
            for (int c = 0; c < 4; c++)
            {
                Bit(m, "Leg", Foundry.Rod("inq leg" + c, 5, 0.085f, 0.06f, Leg(c, 0f), Leg(c, 1f)), steel);
                for (int q = 0; q < 4; q++)
                {
                    int d = (c + 1) % 4;
                    Bit(m, "Tie", Foundry.Rod($"inq tie{c}{q}", 4, 0.035f, 0.035f, Leg(c, q * 0.25f), Leg(d, q * 0.25f)), iron);
                    Bit(m, "Brace", Foundry.Rod($"inq brace{c}{q}", 4, 0.035f, 0.035f, Leg(q % 2 == 0 ? c : d, q * 0.25f), Leg(q % 2 == 0 ? d : c, (q + 1) * 0.25f)), iron);
                }
            }
            Bit(m, "Cable", Foundry.Rod("inq cable", 5, 0.05f, 0.05f, P(0f, 0f, 0f), P(0.06f, high * 0.5f, 0.04f), P(0f, high, 0f)), iron);
            Bit(m, "Race", Turned("inq race", 20, -0.08f, 0f, -0.08f, 0.46f, 0.08f, 0.46f, 0.08f, 0f), plate, P(0f, high, 0f), P(-90f, 0f, 0f));
            yoke = Node(m, "Yoke", P(0f, high + 0.1f, 0f));
            Kitbash.Join(m, yoke);
            mast = Bones.Bend(m, Vector3.right, -55f, 55f, 1.6f, 0.5f);
            Bit(yoke, "Cross", MeshKit.Box(P(1.48f, 0.14f, 0.4f)), steel, P(0f, 0.05f, 0f));
            for (int s = -1; s <= 1; s += 2) Bit(yoke, "Fork", Foundry.Hull("inq fork", Rib(0f, 0.12f, 0.44f, 0.03f), Rib(0.74f, 0.1f, 0.3f, 0.03f)), plate, P(s * 0.7f, 0.05f, 0f), P(-90f, 0f, 0f));
            reel = Node(yoke, "Record reel", P(0f, 0.2f, -0.42f));
            Kitbash.Join(yoke, reel);
            Bit(reel, "Reel", Turned("inq reel", 16, -0.34f, 0f, -0.34f, 0.2f, -0.28f, 0.2f, -0.28f, 0.13f, 0.28f, 0.13f, 0.28f, 0.2f, 0.34f, 0.2f, 0.34f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            for (int k = 0; k < 4; k++) Bit(reel, "Slot", MeshKit.Box(P(0.5f, 0.025f, 0.05f)), Look.Glow(Lime, 1.2f), Quaternion.Euler(k * 90f, 0f, 0f) * P(0f, 0.135f, 0f), P(k * 90f, 0f, 0f));
            Kitbash.Join(reel);

            head = Node(yoke, "Scanner", P(0f, 0.72f, 0f));
            Transform t = Node(head, "Tube");
            Bit(t, "Tube", Turned("inq tube", 20, -1.2f, 0f, -1.2f, 0.24f, -1.05f, 0.36f, 0.25f, 0.36f, 0.32f, 0.28f, 0.32f, 0f), dark);
            Bit(t, "Core rod", Turned("inq core rod", 12, 0.3f, 0.13f, 1.05f, 0.1f, 1.05f, 0f), iron);
            Bit(t, "Lens", Turned("inq lens", 12, 1.05f, 0.11f, 1.12f, 0.07f, 1.13f, 0f), Look.Glow(Lime, 2f));
            Bit(t, "Trunnion", Turned("inq trunnion", 12, -0.72f, 0f, -0.72f, 0.12f, 0.72f, 0.12f, 0.72f, 0f), steel, Vector3.zero, P(0f, 90f, 0f));
            for (int k = 0; k < 3; k++) Bit(t, "Band", Turned("inq band", 20, -0.04f, 0.35f, -0.04f, 0.4f, 0.04f, 0.4f, 0.04f, 0.35f), steel, P(0f, 0f, -0.9f + 0.32f * k));
            for (int s = -1; s <= 1; s += 2) Bit(t, "Rail", MeshKit.Box(P(0.05f, 0.05f, 2.1f)), steel, P(0f, s * 0.39f, 0f));
            Kitbash.Join(t);
            eye = Node(head, "Optics", P(0f, 0f, 1.05f));
            Heart("Optics", 100, Lime, 0.2f);
            Ride(Core, eye);
            for (int k = 0; k < 3; k++) Lamp(Core.T, Turned("inq optic" + k, 18, -0.05f, 0.14f, -0.04f, 0.25f + 0.05f * k, 0.04f, 0.25f + 0.05f * k, 0.05f, 0.14f), P(0f, 0f, -0.12f - 0.22f * k));
            sleeve = Node(head, "Sleeve");
            Bit(sleeve, "Shell", Turned("inq sleeve", 22, 0.1f, 0.44f, 0.1f, 0.5f, 0.2f, 0.53f, 1.2f, 0.53f, 1.36f, 0.48f, 1.36f, 0.44f, 0.1f, 0.44f), plate);
            Bit(sleeve, "Edge", Turned("inq sleeve edge", 22, 1.16f, 0.52f, 1.16f, 0.555f, 1.24f, 0.535f, 1.24f, 0.49f), olive);
            Kitbash.Join(sleeve);
        }

        /// <summary>A long gun in a slim house, on a barbette at the end of a short truss out of her near flank: one aft, one forward.</summary>
        void BuildGun(int i)
        {
            Gun g = guns[i] = new Gun { S = i * 2 - 1 };
            Vector3 at = P(4.3f, 0f, i == 0 ? -4.6f : 4.2f);
            Transform t = Node(frame, "Gun truss", at);
            Bit(t, "Root", Foundry.Hull("inq root", Rib(-1.2f, 0.9f, 0.7f, 0.12f), Rib(-0.9f, 1.2f, 1f, 0.16f), Rib(0.9f, 1.2f, 1f, 0.16f), Rib(1.2f, 0.9f, 0.7f, 0.12f)), dark, P(-2.5f, -0.1f, 0f));
            Bit(t, "Root edge", MeshKit.Box(P(0.06f, 0.08f, 1.8f)), olive, P(-1.9f, 0.34f, 0f));
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Bit(t, "Chord", Foundry.Rod($"inq chord{y}{z}", 5, 0.09f, 0.08f, P(-2.4f, y * 0.35f - 0.1f, z * 0.8f), P(-0.3f, y * 0.35f, z * 0.32f)), steel);
                    Bit(t, "Web", Foundry.Rod($"inq web{y}{z}", 4, 0.045f, 0.045f, P(-2f, y * 0.35f - 0.1f, z * 0.7f), P(-0.9f, y * -0.35f, z * 0.45f)), iron);
                }
            Bit(t, "Barbette", Turned("inq barbette", 18, -0.62f, 0f, -0.62f, 0.4f, -0.4f, 0.56f, 0.4f, 0.56f, 0.5f, 0.48f, 0.5f, 0f), plate, Vector3.zero, P(-90f, 0f, 0f));
            Kitbash.Join(t);

            g.Mount = Node(frame, "Gun house", at + P(0f, 0.92f, 0f));
            g.Aim = frame.rotation;
            Transform m = Node(g.Mount, "House");
            Bit(m, "House", Foundry.Hull("inq house", Rib(-1.1f, 0.6f, 0.46f, 0.1f), Rib(-0.7f, 0.92f, 0.72f, 0.16f), Rib(0.4f, 0.92f, 0.72f, 0.16f), Rib(0.95f, 0.5f, 0.46f, 0.1f)), plate);
            for (int e = -1; e <= 1; e += 2) Bit(m, "House edge", MeshKit.Box(P(0.05f, 0.06f, 1f)), olive, P(e * 0.33f, 0.36f, -0.15f));
            Bit(m, "Feed", Turned("inq feed", 14, -0.3f, 0f, -0.3f, 0.26f, 0.3f, 0.26f, 0.3f, 0f), dark, P(0f, -0.1f, -1f), P(0f, 90f, 0f));
            Kitbash.Join(m);
            g.Barrel = Node(g.Mount, "Barrel", P(0f, 0f, Seat));
            Bit(g.Barrel, "Tube", Turned("inq barrel", 14, 0f, 0f, 0f, 0.24f, 1.3f, 0.22f, 1.4f, 0.14f, 4f, 0.1f, 4f, 0.17f, 4.5f, 0.17f, 4.55f, 0.1f), iron);
            for (int k = 0; k < 4; k++) Bit(g.Barrel, "Cooling ring", Turned("inq fin", 12, 0f, 0.2f, 0f, 0.28f, 0.07f, 0.28f, 0.07f, 0.2f), steel, P(0f, 0f, 0.3f + 0.24f * k));
            Bit(g.Barrel, "Brace", MeshKit.Box(P(0.05f, 0.05f, 2.1f)), steel, P(0f, 0.2f, 2.3f), P(1.6f, 0f, 0f));
            Kitbash.Join(g.Barrel);
            g.Muzzle = Node(g.Barrel, "Muzzle", P(0f, 0f, 4.6f));
        }
        /// <summary>Where a barrel sits in its house when it has not just fired.</summary>
        const float Seat = 0.75f;

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            if (FightTime > 0f) folded = Mathf.MoveTowards(folded, 0f, dt / 1.5f);
            float f = Tunnel.EaseInOut(folded);
            for (int j = 0; j < joints.Count; j++) joints[j].Aim = Fold(j, f);
            if (dying) { Steady(dt); return; }
            bool bare = gate.Open(Core);
            sleeveAt.Tick(bare ? -1.12f : 0f, 1.8f, 0.8f, dt);
            reel.Rotate((bare ? 420f : beam != null ? 90f : 0f) * dt, 0f, 0f, Space.Self);
            // The scanner always looks along its own beam. Until the radiators are up it and the guns lie along the hull.
            Vector3 you = PlayerReady ? G.Player.Position : Vector3.zero, mark = beam != null && !beam.Dead ? beam.Middle : you, at = gunsAt ?? you;
            bool stowed = folded > 0.4f;
            look = Quaternion.Slerp(look, stowed ? frame.rotation : Quaternion.LookRotation(mark - head.position, frame.up), 1f - Mathf.Exp(-dt * (stowed ? 8f : 12f)));
            foreach (Gun g in guns)
                g.Aim = Quaternion.Slerp(g.Aim, stowed ? frame.rotation : Quaternion.LookRotation(at - g.Mount.position, frame.up), 1f - Mathf.Exp(-dt * (caught ? 14f : 8f)));
            Steady(dt);
        }

        /// <summary>Scanner and guns as they are held, whatever carries them.</summary>
        void Steady(float dt)
        {
            Vector3 up = yoke.parent.up, flat = Vector3.ProjectOnPlane(look * Vector3.forward, up);
            if (flat.sqrMagnitude > 0.01f) yoke.rotation = Quaternion.LookRotation(flat, up);
            head.rotation = look;
            sleeve.localPosition = P(0f, 0f, sleeveAt.At);
            foreach (Gun g in guns)
            {
                g.Mount.rotation = g.Aim;
                g.Back.Tick(0f, 3f, 0.7f, dt);
                g.Barrel.localPosition = P(0f, 0f, Seat + g.Back.At);
            }
        }

        protected override void OnHurt(float share) => mast.Kick(Random.value < 0.5f ? 14f : -14f);

        void Recoil(Gun g)
        {
            g.Back.Speed -= 9f;
            keel.Kick(Vector3.forward * 0.7f, P(0f, g.S * -4f, 0f));
            Vfx.I.Fireball(g.Muzzle.position, 0.6f, Fire);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>It saw you move: the beam stays on you, and one gun and then the other fires where you are.</summary>
        IEnumerator Sentence()
        {
            caught = true;
            AudioHub.I.Play(Sfx.Warning, 0.9f, 1.7f);
            Juice.I.Shake(0.15f);
            for (int k = 0; k < 2; k++)
            {
                Gun g = guns[k];
                float at = PlayerReady ? G.Player.Angle : 0f;
                gunsAt = Tunnel.Ring(at);
                G.AddHazard(DuelCut.Create(G.HazardRoot, g.Muzzle, at, 0f, 0.75f, 0.3f, Fire, 0.7f));
                StartCoroutine(Later(0.75f, () => Recoil(g)));
                yield return Wait(0.5f);
            }
            yield return Wait(0.55f);
            gunsAt = null;
            caught = false;
        }

        IEnumerator Later(float seconds, System.Action then) { yield return Wait(seconds); then(); }

        IEnumerator Burst(int i, int count)
        {
            Gun g = guns[i];
            yield return AimedBurst(() => { g.Back.Speed -= 3f; return g.Muzzle.position; }, count, 0.12f, 17f);
        }

        SearchBeam Search(int beams, float half, float from, float rate, float turn, float warn, float hold)
        {
            beam = SearchBeam.Create(G.HazardRoot, eye, beams, half, from, rate, turn, warn, hold, Lime, Fire);
            G.AddHazard(beam);
            return beam;
        }

        /// <summary>Once round and a little more. Between passes the guns shoot at you, so that you have had to move; never as it comes to you.</summary>
        IEnumerator Scan(int beams, float rate)
        {
            float me = PlayerReady ? G.Player.Angle : 0f, way = Random.value < 0.5f ? 1f : -1f, rest = 0.6f;
            SearchBeam b = Search(beams, 0.46f, me + way * (beams == 1 ? 1.2f : Mathf.PI * 0.5f), rate * way, Tunnel.TwoPi * 1.05f, 0.9f, 99f);
            int next = 0;
            while (b != null && !b.Dead)
            {
                if (b.Caught) { yield return Sentence(); b.Release(); rest = 0.7f; }
                rest -= Time.deltaTime;
                if (rest <= 0f && PlayerReady && b.Due(G.Player.Angle) > 1.75f)
                {
                    rest = 1.1f;
                    StartCoroutine(Burst(next++ % 2, 3));
                }
                yield return null;
            }
            beam = null;
        }

        /// <summary>The sleeve runs back, and the reel turns; the guns keep you off it.</summary>
        IEnumerator Record(float seconds)
        {
            gate.Show(seconds);
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 1.3f);
            yield return Wait(0.35f);
            float at = PlayerReady ? G.Player.Angle : 0f;
            Slices(0.24f, Fire, 1.1f, 0.35f, at, at + Mathf.PI * 0.5f, at + Mathf.PI, at - Mathf.PI * 0.5f);
            foreach (Gun g in guns) StartCoroutine(Later(1.1f, () => Recoil(g)));
            yield return Wait(1.6f);
            yield return Burst(0, 3);
            yield return Burst(1, 3);
            yield return Wait(Mathf.Max(0.2f, seconds - 2.7f));
            Warn();
        }

        protected override IEnumerator Round()
        {
            yield return Scan(Halved ? 2 : 1, Halved ? 1.35f : 1.6f);
            yield return Record(3.4f);
            yield return Scan(Halved ? 2 : 1, Halved ? -1.35f : -1.7f);
            yield return Record(3.4f);
            yield return RingVolley(20, 78f, 13f);
            yield return Wait(1f);
        }

        /// <summary>The whole ring lit at once, three times: hold; and in the dark between, move.</summary>
        protected override IEnumerator HalfTime()
        {
            for (int k = 0; k < 3; k++)
            {
                SearchBeam b = Search(6, Mathf.PI / 6f, 0f, 0f, 0f, 1f, 1.1f);
                bool done = false;
                while (b != null && !b.Dead) { if (b.Caught && !done) { done = true; yield return Sentence(); b.Release(); } yield return null; }
                beam = null;
                StartCoroutine(Burst(0, 3));
                yield return Burst(1, 3);
                yield return Wait(0.65f);
            }
        }

        /// <summary>The beam swings back along its own hull. The guns follow it, and fire on whatever moves until nothing does.</summary>
        protected override IEnumerator Die()
        {
            dying = true;
            sleeveAt.At = -1.12f;
            if (beam != null && !beam.Dead) beam.Remove();
            Transform own = Node(transform, "Own fire");
            var light = new SoftBeam(own, Lime, 3);
            var shot = new[] { new SoftBeam(own, Fire, 2), new SoftBeam(own, Fire, 2) };
            // Down her own length, from the stern to the scanner itself: the last thing still moving.
            Vector3[] marks = { P(0.4f, 1f, -7.4f), P(1.6f, 0.8f, -5f), P(0.6f, 1f, -2.6f), P(1.6f, 0.5f, 5.6f), P(0.6f, 1.1f, 1.8f) };
            float[] lit = new float[2];
            for (int k = 0; k <= marks.Length; k++)
            {
                int shooter = k % 2;
                bool fired = false;
                float took = Mathf.Lerp(0.75f, 0.42f, k / (float)marks.Length);
                for (float t = 0f; t < took; t += Time.deltaTime)
                {
                    float dt = Time.deltaTime, turn = 1f - Mathf.Exp(-dt * 10f);
                    Vector3 at = k < marks.Length ? frame.TransformPoint(marks[k]) : head.position;
                    if (k < marks.Length) look = Quaternion.Slerp(look, Quaternion.LookRotation(at - head.position, frame.up), turn);
                    foreach (Gun g in guns) g.Aim = Quaternion.Slerp(g.Aim, Quaternion.LookRotation(at - g.Mount.position, frame.up), turn);
                    Vector3 falls = eye.position + look * Vector3.forward * (k < marks.Length ? (at - eye.position).magnitude : 7f);
                    light.Show(eye.position, falls, falls, 0.25f, 0.6f, 0.6f, 1f);
                    if (!fired && t > took * 0.6f)
                    {
                        fired = true; lit[shooter] = 1f;
                        Recoil(guns[shooter]);
                        Vfx.I.Fireball(at, 1.7f, Fire);
                        Effects.I.Burst(at, Lime, 1.4f, 14, false);
                        AudioHub.I.Play(Sfx.Boom, 0.8f, 0.7f + 0.06f * k);
                        Juice.I.Shake(0.35f);
                        Bones.Jolt(1.2f);
                        if (k < Panels) Bones.Shed(radiators[k], new Vector3(Random.Range(-4f, 4f), Random.Range(1f, 5f), -4f), 2.2f);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        lit[i] = Mathf.MoveTowards(lit[i], 0f, dt * 5f);
                        Vector3 from = guns[i].Muzzle.position, to = from + guns[i].Aim * Vector3.forward * (at - from).magnitude;
                        shot[i].Show(from, to, to, 0.4f, lit[i], lit[i], 1f);
                    }
                    yield return null;
                }
            }
            own.gameObject.SetActive(false);
            mast.Droop = 42f;
            mast.Limp = keel.Limp = true;
            yield return GoDark(1f);
            yield return Wait(0.5f);
            Blast(5f);
        }
    }

    /// <summary>
    /// The Inquisitor's searching beam (RSG-T136), one or more of them evenly round the ring. It hurts nothing. If you move while you are well inside
    /// one it is Caught and stops where it is, red, until it is let go. Hold still, and it goes by.
    /// </summary>
    public sealed class SearchBeam : Standing
    {
        const float Grace = 0.2f, Moving = 0.4f, Seen = 0.07f;      // seconds inside before it counts; radians a second; seconds of that
        Transform eye;
        SoftBeam[] wide, near, far, red;
        Transform[] arcs, hot;
        float half, from, rate, turn, went, inside, moved, speed, last = float.NaN, me;

        public bool Caught { get; private set; }

        public static SearchBeam Create(Transform parent, Transform eye, int count, float half, float from, float rate, float turn, float warn, float hold, Color color, Color alarm)
        {
            SearchBeam b = New<SearchBeam>(parent, "Search Beam", warn, hold, false);
            b.eye = eye; b.half = half; b.from = from; b.rate = rate; b.turn = turn;
            b.wide = new SoftBeam[count]; b.near = new SoftBeam[count]; b.far = new SoftBeam[count]; b.red = new SoftBeam[count];
            b.arcs = new Transform[count]; b.hot = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                b.wide[i] = new SoftBeam(b.transform, color, 0); b.near[i] = new SoftBeam(b.transform, color, 0); b.far[i] = new SoftBeam(b.transform, color, 0);
                b.red[i] = new SoftBeam(b.transform, alarm, 3);
                b.arcs[i] = Arc(b.transform, half, Look.Glow(color, 1.8f)); b.hot[i] = Arc(b.transform, half, Look.Glow(alarm, 2.4f));
            }
            b.Draw(0f);
            return b;
        }

        /// <summary>The stretch it lights, as a pair of fine lines outside and inside the ring, closed at the ends.</summary>
        static Transform Arc(Transform on, float half, Material m)
        {
            Transform t = Node(on, "Lit stretch");
            t.localScale = Vector3.one * Tunnel.RingRadius;
            int n = Mathf.CeilToInt(half * 14f);
            foreach (float r in new[] { 0.84f, 1.16f }) Bit(t, "Line", MeshKit.Arc(r - 0.006f, r + 0.006f, -half, half * 2f, n, 0.01f), m);
            for (int s = -1; s <= 1; s += 2) Bit(t, "End", MeshKit.Box(P(0.32f, 0.02f, 0.01f)), m, Forge.Polar(s * half, 1f, 0f), P(0f, 0f, s * half * Mathf.Rad2Deg));
            Kitbash.Join(t);
            return t;
        }

        float At(int i) => from + Mathf.Sign(rate) * went + i * Tunnel.TwoPi / wide.Length;
        /// <summary>Where the head should look: at its beam, or down the middle when there are more.</summary>
        public Vector3 Middle => wide.Length == 1 ? Tunnel.Ring(At(0)) : wide.Length == 2 ? Tunnel.Ring(At(0)) * 0.3f : Vector3.zero;

        /// <summary>How many radians the next of them still has to go before it lights this angle; 0 while one does.</summary>
        public float Due(float angle)
        {
            float least = Tunnel.TwoPi;
            for (int i = 0; i < wide.Length; i++)
            {
                float d = Tunnel.Delta(At(i), angle);
                if (Mathf.Abs(d) <= half) return 0f;
                least = Mathf.Min(least, Mathf.Repeat(d * Mathf.Sign(rate), Tunnel.TwoPi) - half);
            }
            return least;
        }

        public void Release() { Caught = false; inside = -0.6f; moved = 0f; }

        protected override bool Covers(Vector2 p, float hull, float at) => false;

        /// <summary>Hold still, when it is on you or about to be.</summary>
        public override float LaneAt(float angle) => !Caught && Age < LiveTo && Age > WarnTime - 0.35f && (rate == 0f || Due(angle) < Mathf.Abs(rate) * 0.4f) ? angle : float.NaN;

        public override void Tick(float dt, Game game)
        {
            PlayerShip ship = game.Player;
            if (ship.Alive)
            {
                me = ship.Angle;
                float now = float.IsNaN(last) || dt <= 0f ? 0f : Mathf.Abs(Tunnel.Delta(last, me)) / dt;
                last = me;
                speed = Mathf.Lerp(speed, now, 1f - Mathf.Exp(-dt * 22f));
                if (Live && !Caught)
                {
                    went += Mathf.Abs(rate) * dt;
                    if (rate != 0f && went >= turn) Hold = Age - WarnTime;
                    inside = Due(me) <= 0f ? inside + dt : Mathf.Min(inside, 0f);
                    moved = inside > Grace && speed > Moving ? moved + dt : 0f;
                    if (moved > Seen) Caught = true;
                }
            }
            else last = float.NaN;
            if (Caught) Hold += dt;
            base.Tick(dt, game);
        }

        protected override void Draw(float dt)
        {
            if (eye == null) return;
            float on = Age < WarnTime ? 0f : 1f - Left01;
            bool shown = Age < WarnTime ? Blink : Left01 < 0.5f;
            Vector3 a = eye.position, you = Tunnel.Ring(me);
            for (int i = 0; i < wide.Length; i++)
            {
                float at = At(i);
                bool mine = Caught && Mathf.Abs(Tunnel.Delta(at, me)) < half + 0.3f;
                Vector3 mid = Tunnel.Ring(at), one = Tunnel.Ring(at - half), two = Tunnel.Ring(at + half);
                wide[i].Show(a, a + (mid - a) * 1.2f, mid, 1.1f, mine ? 0f : 0.3f * on, 0.3f, 1f);
                near[i].Show(a, a + (one - a) * 1.2f, one, 0.12f, mine ? 0f : 0.5f * on, 0f, 1f);
                far[i].Show(a, a + (two - a) * 1.2f, two, 0.12f, mine ? 0f : 0.5f * on, 0f, 1f);
                red[i].Show(a, a + (you - a) * 1.2f, you, 0.2f, mine ? 0.8f : 0f, mine ? 1f : 0f, 1f);
                arcs[i].gameObject.SetActive(shown && !mine);
                hot[i].gameObject.SetActive(mine);
                arcs[i].localRotation = hot[i].localRotation = Quaternion.Euler(0f, 0f, at * Mathf.Rad2Deg);
            }
        }

        protected override void OnStrike() => AudioHub.I.Play(Sfx.Ping, 0.6f, 0.7f);
    }
}
