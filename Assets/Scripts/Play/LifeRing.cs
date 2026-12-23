using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// An extra ship inside a golden ring (RSG-T97). There are three in the campaign, one chance at each. A ring comes
    /// down the very middle of the tunnel, where the ship only ever is halfway through a barrel roll, and it is tilted,
    /// so it can only be flown through along one line across the circle: the lights either side of it show which. Line
    /// up with them, and roll so the crossing meets the ring.
    /// The first glides in slowly and holds still. The second is smaller, quicker, and turns. The third turns faster
    /// still, between two girders that turn with it: off the line, the roll ends on the steel. The first two are
    /// counted in by three rising notes: roll on the fourth beat. The third comes in silence.
    /// </summary>
    public sealed class LifeRing : Hazard
    {
        const float CrossZ = -3.2f;             // how far toward the camera the ship is as it crosses the middle
        const float LeadTime = 6f;              // seconds from appearing to reaching the ship
        const int Lights = 4;                   // chevrons on each side

        struct Spec { public float Radius, Speed, Spin, LineDeg, Reach; public bool Beats; }
        // Reach: how far off (in depth) the ring may be as the ship crosses. LineDeg: how far off its line the roll may run.
        static readonly Spec[] Specs =
        {
            new Spec { Radius = 3.1f, Speed = 14f, Spin = 0f,   LineDeg = 24f, Reach = 2.6f, Beats = true },
            new Spec { Radius = 2.6f, Speed = 17f, Spin = 0.8f, LineDeg = 18f, Reach = 2.1f, Beats = true },
            new Spec { Radius = 2.1f, Speed = 20f, Spin = 1.4f, LineDeg = 13f, Reach = 1.7f, Beats = false },
        };

        Spec spec;
        int index, beat;
        float z, line, age, shown = -1f;
        bool judged;
        Transform hoop, ship;
        readonly MeshRenderer[] parts = new MeshRenderer[3];
        readonly MeshRenderer[] lights = new MeshRenderer[Lights * 2];
        Vector3 was;
        bool wasRolling;

        static Color Bright => Look.Gold * 2.6f;
        static readonly Color ShipGlow = new Color(0.25f, 0.95f, 1f) * 1.5f;

        /// <summary>number: 1, 2 or 3, each harder than the last.</summary>
        public static LifeRing Create(Game game, int number)
        {
            var go = new GameObject("Life Ring");
            go.transform.SetParent(game.HazardRoot, false);
            var r = go.AddComponent<LifeRing>();
            r.index = Mathf.Clamp(number, 1, Specs.Length) - 1;
            r.spec = Specs[r.index];
            r.z = CrossZ + r.spec.Speed * LeadTime;
            if (Random.value < 0.5f) r.spec.Spin = -r.spec.Spin;
            // Never already lined up: the line starts a third of a turn or so away from the ship.
            r.line = Tunnel.Wrap(game.Player.Angle + Random.Range(0.9f, 1.4f) * (Random.value < 0.5f ? 1f : -1f));
            r.Build();
            if (r.index == 2) game.AddHazard(BarGate.Girders(game.HazardRoot, r.line, r.spec.Speed, r.spec.Spin, -0.42f, 0.42f).From(r.z));
            AudioHub.I.Play(Sfx.PowerUp, 0.6f, 0.6f);
            return r;
        }

        void Build()
        {
            float R = spec.Radius;
            hoop = new GameObject("Hoop").transform;
            hoop.SetParent(transform, false);
            hoop.localRotation = Quaternion.Euler(0f, 45f, 0f);     // leaning over, so its hole faces along the line
            parts[0] = MeshKit.Child(hoop, "Rim", MeshKit.Arc(R, R + 0.26f, 0f, Tunnel.TwoPi, 48, 0.3f), Look.Glow(Look.Gold, 2.6f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            parts[1] = MeshKit.Child(hoop, "Inner", MeshKit.Circle(R * 0.9f, 48), Look.Glow(Color.white, 1.6f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            // The prize: a little ship turning in the middle.
            ship = MeshKit.Child(transform, "Prize", MeshKit.Ship(), Look.Glow(new Color(0.25f, 0.95f, 1f), 1.5f), Vector3.zero, Vector3.zero, 0.6f).transform;
            parts[2] = ship.GetComponent<MeshRenderer>();
            for (int i = 0; i < lights.Length; i++)
            {
                int side = i < Lights ? -1 : 1, k = i % Lights;
                GameObject c = MeshKit.Child(transform, "Line Light", MeshKit.Prism(3, 0.24f, 0.06f), Look.Glow(Look.Gold, 2.6f),
                    new Vector3(side * Mathf.Lerp(R + 0.5f, 6.6f, k / (Lights - 1f)), 0f, 0f), new Vector3(0f, 0f, side > 0 ? 90f : -90f));
                lights[i] = c.GetComponent<MeshRenderer>();
            }
            Pose();
        }

        void Pose()
        {
            transform.localPosition = new Vector3(0f, 0f, z);
            transform.localRotation = Quaternion.Euler(0f, 0f, line * Mathf.Rad2Deg);
            ship.localRotation = Quaternion.Euler(0f, age * 200f, 0f);
            float f = Mathf.Clamp01(age / 1.2f) * PassDim(z) * (judged ? 0.35f : 1f);
            // The lights run inward along the line.
            for (int i = 0; i < lights.Length; i++)
            {
                float run = Mathf.Repeat(age * 1.8f + (i % Lights) / (float)Lights, 1f);
                Look.Fade(lights[i], Bright, Color.black, Mathf.Min(0.99f, f * (0.2f + 0.8f * run)));
            }
            if (Mathf.Abs(f - shown) < 0.01f) return;
            shown = f;
            float g = Mathf.Min(f, 0.999f);
            Look.Fade(parts[0], Bright, Color.black, g);
            Look.Fade(parts[1], Color.white * 1.6f, Color.black, g);
            Look.Fade(parts[2], ShipGlow, Color.black, g);
        }

        /// <summary>Seconds until the ring reaches the point the roll crosses.</summary>
        float TimeLeft => (z - CrossZ) / spec.Speed;
        static float HalfRoll => Mathf.Max(0.05f, Tuning.D.rollDuration) * 0.5f;

        public override void Tick(float dt, Game game)
        {
            age += dt;
            z -= spec.Speed * dt;
            line = Tunnel.Wrap(line + spec.Spin * dt);
            Pose();

            // Three notes, half a second apart; the roll is the fourth.
            if (spec.Beats && beat < 3 && TimeLeft - HalfRoll <= 1.5f - beat * 0.5f)
            {
                AudioHub.I.Play(Sfx.Ping, 0.7f, 0.8f + beat * 0.2f);
                beat++;
            }

            // The ship crosses the middle once in each roll: the frame its place along its own path changes sign.
            Vector3 at = game.Player.Position;
            if (!judged && game.Player.Alive && game.Player.Rolling && wasRolling && at.x * was.x + at.y * was.y <= 0f)
                Judge(game, at, Mathf.Atan2(at.y - was.y, at.x - was.x));
            was = at;
            wasRolling = game.Player.Alive && game.Player.Rolling;

            if (z < -14f) Remove();
        }

        void Judge(Game game, Vector3 at, float heading)
        {
            float gap = z - at.z;
            if (Mathf.Abs(gap) > spec.Reach + spec.Speed * 0.45f) return;      // nowhere near: that roll was about something else
            float off = Mathf.Abs(Tunnel.Delta(line, heading));
            if (off > Mathf.PI * 0.5f) off = Mathf.PI - off;                    // either way along the line will do
            bool lined = off <= spec.LineDeg * Mathf.Deg2Rad, timed = Mathf.Abs(gap) <= spec.Reach;
            if (SelfTest.Active) Debug.Log($"[StarGyre] life ring {index + 1}: {(lined && timed ? "won" : "missed")} gap {gap:0.0}/{spec.Reach:0.0} off {off * Mathf.Rad2Deg:0}/{spec.LineDeg:0}");
            judged = true;
            if (!lined || !timed)
            {
                game.ShowBanner("", !timed ? (gap > 0f ? "Too early" : "Too late") : "Off the line", 1.4f);
                AudioHub.I.Play(Sfx.Back, 0.6f, 0.6f);
                return;
            }
            Effects.I.Burst(at, Look.Gold, 2.4f, 26);
            Effects.I.Sparkle(at, Color.white, 16, 1.4f);
            Juice.I.Flash(Look.Gold, 0.35f);
            Juice.I.Shake(0.25f);
            game.AwardShip("RING " + (index + 1) + " OF " + Specs.Length + "  -  EXTRA SHIP");
            Remove();
        }

        /// <summary>Where the autopilot should sit for this ring, and whether to roll now. False while it's too far off to matter.</summary>
        public bool Guide(float from, out float angle, out bool roll)
        {
            angle = from;
            roll = false;
            if (judged || TimeLeft < HalfRoll - 0.1f || TimeLeft > 2.6f) return false;
            float there = line + spec.Spin * TimeLeft;          // the line as it will lie at the crossing
            angle = Mathf.Abs(Tunnel.Delta(from, there)) <= Mathf.PI * 0.5f ? Tunnel.Wrap(there) : Tunnel.Wrap(there + Mathf.PI);
            roll = TimeLeft <= HalfRoll;
            return true;
        }

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game) => false;
    }
}
