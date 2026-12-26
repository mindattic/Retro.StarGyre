using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Stage 98, THE LAST RING (RSG-T209). The hulls that got this far go round in line, eight places to a rank, each held in a yoke that runs on a
    /// piece of the old ring. One place is empty, and you slip up through it. Later a rank moves up one place as you come: the hull that is
    /// going to move blinks, slides over into the empty place, and leaves its own open.
    /// </summary>
    static class TheLastRing
    {
        static float Me(Game g) => g.Player.Angle;

        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(98);
            const float place = HeldRank.Place;
            float at = 0f;          // where the last way through was; the next is measured from it
            Hazard Rank(Game g, float open, int moves = 0, bool two = false, float spin = 0.12f) => HeldRank.Create(g.HazardRoot, open, 36f, spin, moves, two);

            l.Add(new WaveStep(new WaveSpec { Pattern = "NQNNQNNQN", Also = "Phalanx", Streams = 3, SpinTurns = 1f, EnterTime = 2.6f, FormationSpin = 0.35f, DiveEvery = 2.2f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "They are held in line. Find the empty place.", 1.9f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Rank(g, at = Me(g) + 0.6f, 0, true))
                .Add(2.4f, g => Rank(g, at += place, 0, true))
                .Add(2.2f, g => Rank(g, at += place, 0, false))
                .Add(2.2f, g => Rank(g, at -= place * 1.5f, 0, false, -0.12f)));
            l.Add(new BannerStep("", "The line is moving up", 1.6f));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.8f, g => Rank(g, at = Me(g) + place, 1))
                    .Add(3.4f, g => Rank(g, at += place, 1))
                    .Add(3.4f, g => Rank(g, at -= place, -1, false, -0.12f)),
                new WaveStep(new WaveSpec { Pattern = "8N8NN8N8", Also = "Tether Sniper", Streams = 2, SpinTurns = -1.4f, FormationSpin = -0.4f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 18f })));
            l.Add(new WaveStep(new WaveSpec { Pattern = "Q9N9Q9N9Q9N9", Also = "Carrier", Streams = 4, SpinTurns = 1.6f, FormationSpin = 0.35f, DiveEvery = 1.9f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 20f }));
            StageKit.Breather(l, "One of them is still flying", -1.6f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "N8QN8QN8QN8Q", Also = "ShieldBearer Sniper", Streams = 3, SpinTurns = -1.8f, TwoRings = true, FormationSpin = 0.45f, DiveEvery = 1.6f, FireEvery = 2f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            // Up the line, a place at a time, rank after rank.
            l.Add(new HazardStep()
                .Add(0.2f, g => Rank(g, at = Me(g) + place, 1))
                .Add(1.9f, g => Rank(g, at += place, 1))
                .Add(1.8f, g => Rank(g, at += place, 1))
                .Add(1.75f, g => Rank(g, at += place, 1))
                .Add(1.75f, g => Rank(g, at -= place, -1, false, -0.12f))
                .Add(1.7f, g => Rank(g, at -= place, -1, false, -0.12f))
                .Add(1.7f, g => Rank(g, at -= place, -1, false, -0.12f)));
            StageKit.BossFight(l, 98, "It is measuring you");
            return l;
        }
    }

    /// <summary>
    /// A rank of dead hulls held round the ring (RSG-T209). A hoop of the old ring's girder stands well outside the lane; carriages on it hold a hull
    /// each, bow the way you fly, clamped in a yoke as wide as its place. All but one place, or two, is full. When the rank moves up, the hull
    /// in the way through slides over into the empty place while it is still far off. Hulls and yokes are solid. Sizes are in ring radii.
    /// </summary>
    public sealed class HeldRank : Fixture
    {
        const int Places = 8;
        public const float Place = Tunnel.TwoPi / Places;
        const float Half = 0.36f, Inner = 0.78f, Outer = 1.3f, Hoop = 2.4f, Deep = 5.2f;       // Deep: half a hull's length, in metres
        const float MovesFrom = 2.7f, MovesFor = 1.05f;     // seconds before it is level with you
        static readonly List<HeldRank> flying = new List<HeldRank>();
        static readonly (string family, int pick)[] Kinds = { ("VoidWhale", 10), ("CraizanStar", 2), ("LightFox", 5), ("CraizanStar", 10) };

        float at, spin;
        int moves;
        bool two, clanged;
        Transform model, mover;
        MeshRenderer moverLamp;
        Material lamp, alarm;

        /// <summary>at: the way through, as it is when it gets here. moves: 1 or -1 when the hull that starts in it goes over one place that way.
        /// two: the place across from it is empty too.</summary>
        public static HeldRank Create(Transform parent, float at, float speed, float spin, int moves, bool two)
        {
            var go = new GameObject("Held Rank");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<HeldRank>();
            o.at = Tunnel.Wrap(at); o.spin = spin; o.moves = moves; o.two = two;
            o.model = Joint(go.transform, "Rank", Vector3.zero);
            Color rock = StarGyre.Place.Tint(Kin.Rock), accent = Railscape.I != null ? Railscape.I.CurrentTheme.Accent : new Color(1f, 0.7f, 0.36f);
            Material plate = Skins.Of(Surface.Plate, rock * 0.75f, 0.6f, 0.06f), works = Skins.Of(Surface.Plate, rock * 0.4f, 0.5f, 0.05f);
            o.lamp = Look.Glow(accent, 1.5f);
            o.alarm = Look.Glow(new Color(1f, 0.2f, 0.08f), 2.4f);
            Bit(o.model, "Hoop", MeshKit.Keep("held hoop", HoopMesh), works);
            int seed = Random.Range(0, 97);
            for (int i = 0; i < Places; i++)
            {
                bool moving = moves != 0 && i == 0;
                if (!moving && o.Empty(i)) continue;
                Transform c = Joint(o.model, "Carriage", Vector3.zero);
                Bit(c, "Yoke", MeshKit.Keep("held yoke", YokeMesh), plate);
                Bit(c, "Arm", MeshKit.Keep("held arm", ArmMesh), works);
                MeshRenderer lit = Bit(c, "Lamps", MeshKit.Keep("held lamps", LampMesh), o.lamp).GetComponent<MeshRenderer>();
                Hull(c, seed + i, works, plate);
                c.localRotation = Round(i * Place);
                if (moving) { o.mover = c; o.moverLamp = lit; }
            }
            o.Join(speed);
            o.Turn();
            flying.Add(o);
            return o;
        }

        void OnDestroy() => flying.Remove(this);

        /// <summary>Is this place, counted round from the way through, empty by the time it gets here?</summary>
        bool Empty(int i) => i == 0 || two && i == Places / 2 || moves != 0 && i == Wrapped(moves);
        static int Wrapped(int i) => (i % Places + Places) % Places;
        static Quaternion Round(float angle) => Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f);

        // ---------------------------------------------------------------- the shapes: a carriage's own y is outward, x along the ring

        static void Hull(Transform on, int kind, Material works, Material plate)
        {
            (string family, int pick) = Kinds[kind % Kinds.Length];
            Transform h = Joint(on, "Held Hull", new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, kind % 2 == 0 ? 0f : 180f));
            Transform stock = Fleet.Make(h, family, pick, (Livery)(kind / 2 % 3), Deep * 2f / Tunnel.RingRadius, 0f);
            if (stock != null) { Brighten(stock, new Color(1.9f, 1.8f, 1.75f), 0f); return; }
            Bit(h, "Hull", Foundry.Hull("held hull", Rib(-0.64f, 0.24f, 0.2f, 0.05f), Rib(-0.4f, 0.4f, 0.28f, 0.08f), Rib(0.1f, 0.36f, 0.24f, 0.08f), Rib(0.45f, 0.2f, 0.16f, 0.05f), Rib(0.65f, 0.06f, 0.06f, 0.02f)), plate);
            Bit(h, "Tower", Foundry.Hull("held tower", Rib(-0.36f, 0.14f, 0.14f, 0.03f, 0.18f), Rib(-0.12f, 0.1f, 0.12f, 0.03f, 0.17f)), works);
            for (int s = -1; s <= 1; s += 2) Bit(h, "Drive", Turned("held drive", 8, -0.68f, 0f, -0.68f, 0.06f, -0.3f, 0.075f, -0.26f, 0f), works, new Vector3(s * 0.12f, 0f, 0f));
        }

        /// <summary>The yoke: a bridge over the hull's back and a clamp down either side of it, each with three pads.</summary>
        static Mesh YokeMesh()
        {
            var s = new Sculpt();
            s.Box(new Vector3(0f, 1.27f, 0f), new Vector3(0.6f, 0.07f, 0.34f)).Box(new Vector3(0f, 1.32f, 0f), new Vector3(0.26f, 0.08f, 0.24f));
            for (int e = -1; e <= 1; e += 2)
            {
                s.Box(new Vector3(e * 0.325f, 1.02f, 0f), new Vector3(0.07f, 0.44f, 0.4f)).Box(new Vector3(e * 0.31f, 1.25f, 0f), new Vector3(0.1f, 0.1f, 0.46f), Quaternion.Euler(0f, 0f, e * 45f));
                s.Box(new Vector3(e * 0.3f, 0.81f, 0f), new Vector3(0.12f, 0.06f, 0.36f), Quaternion.Euler(0f, 0f, e * 30f));
                for (int k = -1; k <= 1; k++) s.Box(new Vector3(e * 0.25f, 1f, k * 0.14f), new Vector3(0.12f, 0.1f, 0.07f)).Beam(new Vector3(e * 0.33f, 0.84f, k * 0.19f), new Vector3(e * 0.33f, 1.22f, k * 0.19f), 0.03f);
            }
            return s.Done("held yoke");
        }

        /// <summary>The arm from the yoke's back out to the hoop, and the carriage that runs on it.</summary>
        static Mesh ArmMesh()
        {
            var s = new Sculpt();
            Vector3 L(int k, float y) { float w = Mathf.Lerp(0.09f, 0.15f, (y - 1.34f) / 0.9f); return new Vector3((k & 1) == 0 ? -w : w, y, (k & 2) == 0 ? -w : w); }
            const int bays = 5;
            for (int b = 0; b < bays; b++)
            {
                float y0 = 1.34f + 0.9f * b / bays, y1 = 1.34f + 0.9f * (b + 1f) / bays;
                for (int k = 0; k < 4; k++) s.Beam(L(k, y0), L(k, y1), 0.034f);
                s.Beam(L(b % 2, y0), L(1 - b % 2, y1), 0.02f).Beam(L(2 + b % 2, y0), L(3 - b % 2, y1), 0.02f).Beam(L(b % 2 * 2, y0), L(2 - b % 2 * 2, y1), 0.02f).Beam(L(1 + b % 2 * 2, y0), L(3 - b % 2 * 2, y1), 0.02f);
            }
            s.Box(new Vector3(0f, Hoop - 0.16f, 0f), new Vector3(0.62f, 0.1f, 0.5f));
            for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(0f, Hoop, e * 0.21f), new Vector3(0.5f, 0.26f, 0.05f)).Box(new Vector3(e * 0.22f, Hoop - 0.05f, e * 0.25f), new Vector3(0.12f, 0.12f, 0.05f), Quaternion.Euler(0f, 0f, 45f));
            return s.Done("held arm");
        }

        /// <summary>Two strips down the front of the clamps and a short one on the arm: which hull is spoken for.</summary>
        static Mesh LampMesh()
        {
            var s = new Sculpt();
            for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * 0.325f, 1.02f, -0.206f), new Vector3(0.024f, 0.26f, 0.012f));
            s.Box(new Vector3(0f, 1.27f, -0.176f), new Vector3(0.2f, 0.022f, 0.012f));
            return s.Done("held lamps");
        }

        /// <summary>A hoop of box girder with the rack on its inner side, plated every other bay.</summary>
        static Mesh HoopMesh()
        {
            var s = new Sculpt();
            const int n = 48;
            Vector3 On(int i, float r, float z) { float a = i * Tunnel.TwoPi / n; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
            for (int i = 0; i < n; i++)
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    float z = e * 0.13f;
                    s.Beam(On(i, Hoop - 0.07f, z), On(i + 1, Hoop - 0.07f, z), 0.05f).Beam(On(i, Hoop + 0.16f, z), On(i + 1, Hoop + 0.16f, z), 0.06f);
                    s.Beam(On(i, Hoop + (i % 2 == 0 ? -0.07f : 0.16f), z), On(i + 1, Hoop + (i % 2 == 0 ? 0.16f : -0.07f), z), 0.028f);
                }
                float m = (i + 0.5f) * 360f / n;
                Quaternion q = Quaternion.Euler(0f, 0f, m);
                Vector3 mid = q * new Vector3(Hoop + 0.18f, 0f, 0f);
                if (i % 2 == 0) s.Box(mid, new Vector3(0.05f, 0.3f, 0.34f), q);
                for (int k = 0; k < 2; k++) s.Box(Quaternion.Euler(0f, 0f, (i + k * 0.5f) * 360f / n) * new Vector3(Hoop - 0.1f, 0f, 0f), new Vector3(0.05f, 0.07f, 0.2f), Quaternion.Euler(0f, 0f, (i + k * 0.5f) * 360f / n));
            }
            return s.Done("held hoop");
        }

        // ---------------------------------------------------------------- how it moves, and what it hits

        float Off => Depth / Mathf.Max(6f, Rush);
        float Now => Tunnel.Wrap(at - spin * Off);

        void Turn()
        {
            model.localRotation = Quaternion.Euler(0f, 0f, Now * Mathf.Rad2Deg);
            if (mover == null) return;
            float k = Mathf.Clamp01((MovesFrom - Off) / MovesFor);
            mover.localRotation = Round(moves * Place * Tunnel.EaseInOut(k));
            bool blink = k < 1f && Mathf.Repeat(Time.time * 6f, 1f) < 0.55f;
            moverLamp.sharedMaterial = blink ? alarm : lamp;
            if (k < 1f || clanged) return;
            clanged = true;
            AudioHub.I.Play(Sfx.Boom, 0.4f, 0.75f);
            Effects.I.Sparks(mover.TransformPoint(new Vector3(moves * -0.3f, 1f, 0f)), new Color(1f, 0.75f, 0.4f), 5);
        }

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            Turn();
            if (Cross(game, Depth, Deep) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.8f);
                game.AddScore(moves != 0 ? 400 : 300, game.Player.Position);
                Juice.I.Shake(0.12f);
            }
            if (Past && Depth < Tunnel.CameraZ - Deep - 3f) Remove();
        }

        protected override bool Touches(Vector2 p, float hull)
        {
            float slid = mover == null ? 0f : moves * Place * Tunnel.EaseInOut((MovesFrom - Off) / MovesFor);
            return Meet(p, hull, Now, slid);
        }

        bool Meet(Vector2 p, float hull, float turn, float slid)
        {
            float r = p.magnitude;
            if (r < Inner - hull) return false;
            float a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r > Hoop - 0.2f - hull && r < Hoop + 0.2f + hull) return true;
            for (int i = 0; i < Places; i++)
            {
                bool moving = mover != null && i == 0;
                if (!moving && Empty(i)) continue;
                float off = Mathf.Abs(Tunnel.Delta(turn + (moving ? slid : i * Place), a));
                if (r < Outer + hull ? off < Half + wide : off < 0.16f / r + wide) return true;
            }
            return false;
        }

        // A whole wing, and a little over; and as the rank will be when it is here.
        bool Shuts(float angle) => Meet(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.14f, at, moves * Place);

        public override bool Threatens(float angle, float within) => Depth > -Deep - 0.5f && Depth - Deep < Rush * within && Shuts(angle);

        /// <summary>Only the next one to arrive says where to be: the nearer way through.</summary>
        public override float LaneAt(float angle)
        {
            foreach (HeldRank f in flying) if (f != this && f.Depth > -Deep - 0.5f && f.Depth < Depth) return float.NaN;
            if (Depth < -Deep - 0.5f || Off > 2.4f) return float.NaN;
            float to = two && Mathf.Abs(Tunnel.Delta(angle, at)) > Mathf.PI * 0.5f ? at + Mathf.PI : at;
            return Tunnel.Wrap(angle + Mathf.Clamp(Tunnel.Delta(angle, to), -1.3f, 1.3f));
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Meets(Depth - Deep * 0.5f, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, new Color(1f, 0.8f, 0.55f), 2);
            return true;
        }
    }

    /// <summary>The MERIDIAN, as she is: a small white cruiser with a gun on each wing and a crest of masts. The machine's copy (stage 99) is built on the
    /// same hull.</summary>
    static class WhiteShip
    {
        public static Transform Make(Transform on, float span, float shine = 1.8f)
        {
            Transform t = Joint(on, "Meridian", Vector3.zero);
            Transform stock = Fleet.Make(t, "SpaceExcalibur", 2, Livery.Grey, span, shine);
            if (stock != null) { Brighten(stock, new Color(4.4f, 4.5f, 4.7f), 1.4f); return t; }
            Material white = Skins.Of(Surface.Plate, new Color(0.62f, 0.64f, 0.68f), 0.5f * span / 5f, 0.05f), grey = Skins.Of(Surface.Plate, new Color(0.22f, 0.23f, 0.26f), 0.4f * span / 5f, 0.05f);
            Transform h = Joint(t, "Hull", Vector3.zero);
            h.localScale = Vector3.one * (span / 5f);
            Bit(h, "Body", Foundry.Hull("white body", Rib(-1.1f, 0.5f, 0.45f, 0.12f), Rib(-0.6f, 0.8f, 0.6f, 0.18f), Rib(0.4f, 0.62f, 0.5f, 0.15f), Rib(1.2f, 0.24f, 0.2f, 0.06f)), white);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(h, "Wing", Foundry.Sheet("white wing" + s, 6, 2, (u, v) => new Vector3(s * (0.35f + 2.1f * u), 0.04f * u, Mathf.Lerp(-0.7f, 0.35f - 0.5f * u, v)), (u, v) => 0.08f), white);
                Bit(h, "Gun", Turned("white gun", 8, -0.4f, 0f, -0.4f, 0.08f, 0.5f, 0.07f, 0.8f, 0.04f, 0.8f, 0f), grey, new Vector3(s * 1.4f, -0.08f, 0f));
            }
            Bit(h, "Mast", Foundry.Sheet("white mast", 3, 2, (u, v) => new Vector3(0f, 0.25f + 0.6f * v, -0.9f + 0.5f * u - 0.3f * v), (u, v) => 0.06f), grey);
            return t;
        }
    }

    /// <summary>
    /// The MERIDIAN comes up beside you (RSG-T209). She leaves her circle in front of the hole, comes down it, and falls in wing to wing: outside your
    /// ring, where nothing you do can touch her, and always at a little distance.
    /// </summary>
    public sealed class Alongside : StageScene
    {
        const float Out = 1.5f, Beside = 0.72f, Ahead = 4f, Coming = 3.8f;
        Vector3 from, was;
        float side = 1f, bank;
        Skeleton.Spring angle;
        bool placed;
        Transform ship, burn;

        public static void Come(Game g)
        {
            Alongside s = Begin<Alongside>(g, "Alongside");
            s.from = new Vector3(24f, 34f, 190f);
            // She is already there to be seen, going round in front of the hole: this is the same ship.
            GameObject far = GameObject.Find("White Ship");
            if (far != null && far.transform.position.z > 60f) 
            {
                s.from = far.transform.position;
                Transform whole = far.transform.parent;
                (whole != null && whole.name == far.name ? whole.gameObject : far).SetActive(false);
            }
            s.ship = WhiteShip.Make(s.transform, 5.2f);
            Rim.Light(s.ship, new Color(1f, 0.78f, 0.5f), new Vector3(3f, 5f, 3f), 0.9f);
            s.burn = Exhaust.Make(s.ship, 0.2f, 1.5f, new Color(0.6f, 0.85f, 1f), new Vector3(0f, 0f, -1.2f), Quaternion.identity);
            s.was = s.ship.position = s.from;
        }

        protected override void Step(float dt)
        {
            float me = G.Player.Angle;
            // On whichever side of you there is more room to see her.
            float left = Mathf.Abs(Mathf.Cos(me + Beside)), right = Mathf.Abs(Mathf.Cos(me - Beside));
            if (side > 0f ? right > left + 0.25f : left > right + 0.25f) side = -side;
            float to = me + side * Beside;
            if (!placed) { placed = true; angle.At = to; }
            angle.Tick(angle.At + Tunnel.Delta(angle.At, to), 0.45f, 1f, dt);
            Vector3 there = Tunnel.Ring(angle.At) * Out;
            there.z = Ahead + 0.35f * Mathf.Sin(Age * 0.7f);
            float k = Tunnel.EaseInOut(Mathf.Clamp01(Age / Coming));
            // Down a long curve, not a straight line.
            Vector3 over = Vector3.Lerp(from, there, 0.55f) + new Vector3(side * 16f, 6f, 0f), at = Vector3.Lerp(Vector3.Lerp(from, over, k), Vector3.Lerp(over, there, k), k);
            Vector3 way = dt > 0f ? (at - was) / dt : Vector3.zero;
            was = at;
            bank = Mathf.Lerp(bank, Mathf.Clamp(-way.x * 2.4f, -38f, 38f), 1f - Mathf.Exp(-3f * dt));
            ship.position = at;
            // Coming in she looks where she goes; beside you, where you go.
            Vector3 look = Vector3.Slerp(way.sqrMagnitude > 1f ? way.normalized : Vector3.forward, Vector3.forward, Mathf.InverseLerp(0.45f, 0.95f, k));
            ship.rotation = Quaternion.LookRotation(look) * Quaternion.Euler(0f, 0f, bank);
        }
    }
}
