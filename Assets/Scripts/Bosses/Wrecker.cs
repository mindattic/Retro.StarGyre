using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Ship Graveyard's boss (RSG-T64): a salvage robot that strips the wrecks, a hulking hazard-striped chassis
    /// with seven jointed arms spread round the ring, each ending in a tool. The drill thrusts down a lane, the
    /// wrecking ball drops onto the ring and sweeps round it, the saw cuts with a sweeping torch beam, the hammer
    /// slams a lane, the magnet drags the ship round toward it, and the rivet gun fires bursts. Every attack shows
    /// first: a blinking marker on the ring where it will land, and the tool's warning lamp.
    ///
    /// Its armour turns every shot - except while the CLAW is open. The claw's fingers spread and its sensor palm
    /// flashes (the window: shoot it, and any tool arm, now), it tracks you, locks on, then reaches out down your
    /// angle to grab - be elsewhere when it arrives. Each grab comes sooner and faster. Wreck the palm and the
    /// robot seizes up with its cab laid open: one more hit finishes it, and it shakes itself apart.
    /// </summary>
    public sealed class Wrecker : Boss
    {
        public override string Title => "THE WRECKER";
        public override string Subtitle => "Shoot the claw when it opens - then don't be where it grabs";
        public override float Z => 18f;

        enum Tool { Drill, Ball, Saw, Hammer, Magnet, Rivet, Claw }

        const int ArmCount = 7;
        const float ClawHalf = 0.21f;     // the grab catches the ship within this angle of its lane

        static readonly Color Yellow = new Color(1f, 0.76f, 0.08f);
        static readonly Color Black = new Color(0.07f, 0.07f, 0.08f);
        static readonly Color Steel = new Color(0.42f, 0.43f, 0.47f);
        static readonly Color Scorch = new Color(0.2f, 0.17f, 0.15f);
        static readonly Color Beacon = new Color(1f, 0.5f, 0.1f);
        static readonly Color Sensor = new Color(0.3f, 1f, 0.95f);

        sealed class Arm
        {
            public Tool Kind;
            public float Offset;              // shoulder angle relative to the body's spin
            public float Lane;                // world angle the tool works at
            public float Extend;              // 0 hovering at mid depth, 1 down at the player's ring
            public bool Busy, Telegraph, Detached;
            public Part P;
            public Transform Upper, Fore, Elbow, Tool, Lamp, Spinner;
            public Transform Marker, Marker2;
            public MeshRenderer MarkerR, Marker2R;
            public float Marker2Angle;
            public bool ShowMarker, ShowMarker2;
            public Vector3 FallVel, FallSpin;
            public Vector3 ToolFall;          // a torn-off tool's own place: Boss.Tick would snap it back to the rim (RSG-T75)
            public Quaternion ToolTurn;
            public bool Hot;                  // coming down, or down, somewhere between Lane and End
            public float End;
        }

        readonly Arm[] arms = new Arm[ArmCount];
        Reaching reaching;
        Arm claw;
        Transform chassis, cab, visor;
        Transform[] beacons, fingers;
        Transform sensorLight, sensorHalo;
        Material markerMat, markerHotMat, steelMat, yellowMat, blackMat, scorchMat;
        float clawOpen, clawOpenTarget;
        bool windowOpen, locked, seized, dying;
        int cycle;

        // ---------------------------------------------------------------- build

        protected override void Build()
        {
            steelMat = Look.Lit(Steel, 0.03f);
            yellowMat = Look.Lit(Yellow, 0.12f);
            blackMat = Look.Lit(Black);
            scorchMat = Look.Lit(Scorch);
            markerMat = Look.Glow(Look.Danger, 0.8f);
            markerHotMat = Look.Glow(Look.Danger, 3f);

            // The chassis: a yellow block with hazard stripes, side plates, a cab with a glowing visor, beacons.
            chassis = NewNode("Chassis");
            MeshKit.Child(chassis, "Hull", MeshKit.Box(new Vector3(5.2f, 3.8f, 3f)), yellowMat, Vector3.zero, Vector3.zero);
            for (int s = 0; s < 7; s++)
                MeshKit.Child(chassis, "Stripe" + s, MeshKit.Box(new Vector3(0.45f, 3.4f, 0.08f)), s % 2 == 0 ? blackMat : yellowMat,
                              new Vector3(-2.1f + s * 0.7f, -0.35f, -1.55f), new Vector3(0f, 0f, 35f));
            MeshKit.Child(chassis, "Plate L", MeshKit.Box(new Vector3(0.6f, 4.4f, 3.4f)), scorchMat, new Vector3(-2.9f, 0f, 0f), Vector3.zero);
            MeshKit.Child(chassis, "Plate R", MeshKit.Box(new Vector3(0.6f, 4.4f, 3.4f)), scorchMat, new Vector3(2.9f, 0f, 0f), Vector3.zero);
            MeshKit.Child(chassis, "Exhaust", MeshKit.Prism(6, 0.4f, 1.6f), scorchMat, new Vector3(1.9f, 2.4f, 0.6f), new Vector3(90f, 0f, 0f));
            beacons = new Transform[2];
            for (int b = 0; b < 2; b++)
                beacons[b] = MeshKit.Child(chassis, "Beacon" + b, MeshKit.Octa(0.32f, 0.32f, 0.32f), Look.Glow(Beacon, 3f), new Vector3(b == 0 ? -2.2f : 2.2f, 2.2f, -0.6f), Vector3.zero).transform;

            // The cab is the core: armoured until the claw is wrecked.
            cab = NewNode("Cab");
            MeshKit.Child(cab, "Cab", MeshKit.Box(new Vector3(2.8f, 1.5f, 1.1f)), steelMat, Vector3.zero, Vector3.zero);
            visor = MeshKit.Child(cab, "Visor", MeshKit.Box(new Vector3(2.3f, 0.42f, 0.12f)), Look.Glow(new Color(1f, 0.3f, 0.15f), 2.8f), new Vector3(0f, 0.08f, -0.58f), Vector3.zero).transform;
            Core = new Part { Name = "Cab", T = cab, Hp = 1, Max = 1, Color = Beacon, Size = 2.4f };

            Mesh bone = MeshKit.Box(Vector3.one);
            Tool[] order = { Tool.Drill, Tool.Ball, Tool.Saw, Tool.Claw, Tool.Hammer, Tool.Magnet, Tool.Rivet };
            for (int i = 0; i < ArmCount; i++)
            {
                var a = new Arm { Kind = order[i], Offset = i * Tunnel.TwoPi / ArmCount };
                Transform root = NewNode("Arm" + i);
                a.Upper = MeshKit.Make("Upper", bone, yellowMat, root).transform;
                a.Fore = MeshKit.Make("Fore", bone, steelMat, root).transform;
                a.Elbow = MeshKit.Make("Elbow", MeshKit.Ico(0.42f, 0), blackMat, root).transform;
                a.Tool = NewNode(a.Kind + " Tool");
                BuildTool(a);
                a.Lamp = MeshKit.Child(a.Tool, "Lamp", MeshKit.Octa(0.22f, 0.22f, 0.22f), Look.Glow(Look.Danger, 3.2f), new Vector3(0f, -0.35f, -0.55f), Vector3.zero).transform;
                a.Lamp.gameObject.SetActive(false);
                a.Marker = MeshKit.Make("Marker", MeshKit.Box(new Vector3(0.24f, 1.4f, 0.1f)), markerMat, root).transform;
                a.MarkerR = a.Marker.GetComponent<MeshRenderer>();
                a.Marker.gameObject.SetActive(false);
                a.Marker2 = MeshKit.Make("Marker2", MeshKit.Box(new Vector3(0.24f, 1.4f, 0.1f)), markerMat, root).transform;
                a.Marker2R = a.Marker2.GetComponent<MeshRenderer>();
                a.Marker2.gameObject.SetActive(false);

                // Each tool head is a part: armoured (not targetable) except while the claw is open.
                bool isClaw = a.Kind == Tool.Claw;
                a.P = AddPart(isClaw ? "Claw" : a.Kind.ToString(), a.Tool, a.Offset, isClaw ? 0.3f : 0.22f, isClaw ? 60 : 14, isClaw ? Sensor : Yellow, isClaw ? 1.6f : 1.2f);
                a.P.Targetable = false;
                a.Lane = a.Offset;
                arms[i] = a;
                if (isClaw) claw = a;
            }

            SpinSpeed = 0.12f;
            Spin = Random.value * Tunnel.TwoPi;
        }

        /// <summary>The tool head, built pointing along +Y (the way it reaches).</summary>
        void BuildTool(Arm a)
        {
            Transform t = a.Tool;
            switch (a.Kind)
            {
                case Tool.Drill:
                    MeshKit.Child(t, "Collar", MeshKit.Prism(6, 0.62f, 0.5f), yellowMat, Vector3.zero, new Vector3(90f, 0f, 0f));
                    a.Spinner = new GameObject("Bit").transform;
                    a.Spinner.SetParent(t, false);
                    MeshKit.Child(a.Spinner, "Cone", MeshKit.Pyramid(6, 0.55f, 2f), steelMat, new Vector3(0f, 0.25f, 0f), Vector3.zero);
                    MeshKit.Child(a.Spinner, "Flute", MeshKit.Box(new Vector3(1.05f, 0.14f, 0.14f)), blackMat, new Vector3(0f, 0.8f, 0f), new Vector3(0f, 30f, 0f));
                    MeshKit.Child(a.Spinner, "Flute2", MeshKit.Box(new Vector3(0.75f, 0.12f, 0.12f)), blackMat, new Vector3(0f, 1.3f, 0f), new Vector3(0f, -40f, 0f));
                    break;
                case Tool.Ball:
                    MeshKit.Child(t, "Ball", MeshKit.Ico(1.1f, 1, 0.06f, 3), Look.Lit(new Color(0.18f, 0.18f, 0.2f)), new Vector3(0f, 0.6f, 0f), Vector3.zero);
                    MeshKit.Child(t, "Band", MeshKit.Prism(8, 1.14f, 0.3f), yellowMat, new Vector3(0f, 0.6f, 0f), new Vector3(90f, 0f, 0f));
                    MeshKit.Child(t, "Shackle", MeshKit.Box(new Vector3(0.3f, 0.5f, 0.3f)), steelMat, new Vector3(0f, -0.55f, 0f), Vector3.zero);
                    break;
                case Tool.Saw:
                    MeshKit.Child(t, "Guard", MeshKit.Box(new Vector3(0.5f, 0.9f, 0.5f)), yellowMat, Vector3.zero, Vector3.zero);
                    a.Spinner = new GameObject("Blade").transform;
                    a.Spinner.SetParent(t, false);
                    a.Spinner.localPosition = new Vector3(0f, 0.9f, 0f);
                    MeshKit.Child(a.Spinner, "Disc", MeshKit.Star(14, 1.05f, 0.85f, 0.1f), steelMat, Vector3.zero, Vector3.zero);
                    MeshKit.Child(a.Spinner, "Hub", MeshKit.Prism(6, 0.28f, 0.2f), Look.Glow(Beacon, 2.4f), Vector3.zero, Vector3.zero);
                    break;
                case Tool.Hammer:
                    MeshKit.Child(t, "Shaft", MeshKit.Box(new Vector3(0.35f, 1f, 0.35f)), steelMat, new Vector3(0f, 0.2f, 0f), Vector3.zero);
                    MeshKit.Child(t, "Head", MeshKit.Box(new Vector3(1.8f, 1f, 1f)), Look.Lit(new Color(0.25f, 0.25f, 0.28f)), new Vector3(0f, 1f, 0f), Vector3.zero);
                    for (int s = 0; s < 3; s++)
                        MeshKit.Child(t, "Stripe" + s, MeshKit.Box(new Vector3(0.28f, 1.04f, 1.04f)), yellowMat, new Vector3(-0.6f + s * 0.6f, 1f, 0f), Vector3.zero);
                    break;
                case Tool.Magnet:
                    MeshKit.Child(t, "Bar", MeshKit.Box(new Vector3(1.3f, 0.4f, 0.4f)), steelMat, Vector3.zero, Vector3.zero);
                    MeshKit.Child(t, "Leg L", MeshKit.Box(new Vector3(0.4f, 1.2f, 0.4f)), Look.Lit(new Color(0.85f, 0.15f, 0.12f)), new Vector3(-0.45f, 0.7f, 0f), Vector3.zero);
                    MeshKit.Child(t, "Leg R", MeshKit.Box(new Vector3(0.4f, 1.2f, 0.4f)), Look.Lit(new Color(0.15f, 0.25f, 0.85f)), new Vector3(0.45f, 0.7f, 0f), Vector3.zero);
                    MeshKit.Child(t, "Pole L", MeshKit.Box(new Vector3(0.42f, 0.2f, 0.42f)), Look.Glow(new Color(1f, 0.3f, 0.25f), 2.2f), new Vector3(-0.45f, 1.35f, 0f), Vector3.zero);
                    MeshKit.Child(t, "Pole R", MeshKit.Box(new Vector3(0.42f, 0.2f, 0.42f)), Look.Glow(new Color(0.3f, 0.5f, 1f), 2.2f), new Vector3(0.45f, 1.35f, 0f), Vector3.zero);
                    break;
                case Tool.Rivet:
                    MeshKit.Child(t, "Body", MeshKit.Box(new Vector3(0.75f, 0.9f, 0.75f)), yellowMat, Vector3.zero, Vector3.zero);
                    MeshKit.Child(t, "Barrel", MeshKit.Prism(6, 0.2f, 1.1f), steelMat, new Vector3(0f, 0.9f, 0f), new Vector3(90f, 0f, 0f));
                    MeshKit.Child(t, "Muzzle", MeshKit.Box(new Vector3(0.3f, 0.16f, 0.3f)), Look.Glow(Look.EnemyShot, 3f), new Vector3(0f, 1.5f, 0f), Vector3.zero);
                    MeshKit.Child(t, "Mag", MeshKit.Box(new Vector3(0.35f, 0.6f, 0.4f)), blackMat, new Vector3(0.5f, 0.1f, 0f), Vector3.zero);
                    break;
                default: // Claw: a sensor palm with three fingers that spread open
                    MeshKit.Child(t, "Wrist", MeshKit.Prism(6, 0.55f, 0.5f), yellowMat, Vector3.zero, new Vector3(90f, 0f, 0f));
                    MeshKit.Child(t, "Palm", MeshKit.Ico(0.62f, 1, 0.05f, 2), steelMat, new Vector3(0f, 0.55f, 0f), Vector3.zero);
                    sensorLight = MeshKit.Child(t, "Sensor", MeshKit.Ico(0.34f, 1), Look.Glow(Sensor, 3f), new Vector3(0f, 0.75f, -0.25f), Vector3.zero).transform;
                    sensorHalo = MeshKit.Child(t, "Halo", MeshKit.Octa(0.75f, 0.75f, 0.12f), Look.Glow(Sensor, 1.6f), new Vector3(0f, 0.8f, -0.32f), Vector3.zero).transform;
                    sensorHalo.gameObject.SetActive(false);
                    fingers = new Transform[3];
                    for (int f = 0; f < 3; f++)
                    {
                        var pivot = new GameObject("Finger" + f).transform;
                        pivot.SetParent(t, false);
                        float fa = f * 120f;
                        pivot.localPosition = Quaternion.Euler(0f, fa, 0f) * new Vector3(0f, 0.75f, 0.5f);
                        pivot.localRotation = Quaternion.Euler(0f, fa, 0f);
                        MeshKit.Child(pivot, "Knuckle", MeshKit.Box(new Vector3(0.32f, 0.9f, 0.32f)), yellowMat, new Vector3(0f, 0.45f, 0f), Vector3.zero);
                        MeshKit.Child(pivot, "Talon", MeshKit.Pyramid(4, 0.2f, 1f), blackMat, new Vector3(0f, 0.9f, 0f), new Vector3(-35f, 0f, 0f));
                        fingers[f] = pivot;
                    }
                    break;
            }
        }

        // ---------------------------------------------------------------- per frame

        static void PlaceBone(Transform t, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            t.position = (a + b) * 0.5f;
            if (len > 1e-4f) t.rotation = Quaternion.LookRotation(d / len, Vector3.forward);
            t.localScale = new Vector3(thick, thick, Mathf.Max(0.01f, len));
        }

        Vector3 Shoulder(Arm a) => Tunnel.Point(Spin + a.Offset, CurrentZ - 0.3f, 0.42f);
        Vector3 ToolAt(Arm a)
        {
            Vector3 rest = Tunnel.Point(a.Lane, CurrentZ * 0.55f, 1.12f);
            Vector3 struck = Tunnel.Point(a.Lane, 0.5f, 0.98f);
            return Vector3.Lerp(rest, struck, a.Extend);
        }

        protected override void Animate(float dt)
        {
            bool blink = Mathf.Repeat(FightTime * 8f, 1f) < 0.5f;
            bool fastBlink = Mathf.Repeat(FightTime * 16f, 1f) < 0.5f;

            chassis.position = CentrePos;
            chassis.rotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            if (dying) chassis.position += Random.insideUnitSphere * 0.25f;
            cab.position = CentrePos + chassis.rotation * new Vector3(0f, 0.7f, -2.1f);
            cab.rotation = chassis.rotation;
            visor.localScale = new Vector3(1f, seized ? 1f + Mathf.Sin(FightTime * 20f) * 0.4f : 1f, 1f);
            for (int b = 0; b < beacons.Length; b++)
                beacons[b].localScale = Vector3.one * (Mathf.Repeat(FightTime * 2.5f + b * 0.5f, 1f) < 0.5f ? 1.25f : 0.55f);

            clawOpen = Mathf.MoveTowards(clawOpen, clawOpenTarget, dt * 4f);
            for (int f = 0; f < fingers.Length; f++)
                fingers[f].localRotation = Quaternion.Euler(0f, f * 120f, 0f) * Quaternion.Euler(-10f + clawOpen * 55f, 0f, 0f);
            // The window: the sensor pulses and a halo flashes.
            sensorHalo.gameObject.SetActive(windowOpen && (locked ? fastBlink : blink));
            sensorLight.localScale = Vector3.one * (windowOpen ? 1.1f + Mathf.Sin(FightTime * 18f) * 0.25f : 0.6f);

            for (int i = 0; i < ArmCount; i++)
            {
                Arm a = arms[i];
                if (a.Detached)
                {
                    // Torn off in the breakdown: it tumbles away.
                    a.FallVel += new Vector3(0f, -14f, 0f) * dt;
                    Vector3 step = a.FallVel * dt;
                    a.Upper.position += step; a.Fore.position += step; a.Elbow.position += step;
                    Quaternion r = Quaternion.Euler(a.FallSpin * dt);
                    a.Upper.rotation = r * a.Upper.rotation; a.Fore.rotation = r * a.Fore.rotation;
                    a.ToolFall += step; a.ToolTurn = r * a.ToolTurn;
                    a.Tool.position = a.ToolFall; a.Tool.rotation = a.ToolTurn;
                    continue;
                }
                // Idle arms drift back over their shoulders; a wrecked tool's arm hangs limp.
                if (!a.Busy) a.Lane = Tunnel.Wrap(a.Lane + Tunnel.Delta(a.Lane, Spin + a.Offset) * Mathf.Min(1f, dt * 2.5f));
                bool limp = !a.P.Alive && a != claw;
                Vector3 shoulder = Shoulder(a);
                Vector3 tool = limp ? Tunnel.Point(Spin + a.Offset, CurrentZ * 0.8f, 0.75f) + new Vector3(0f, -1.5f, 0f) : ToolAt(a);
                Vector3 mid = (shoulder + tool) * 0.5f;
                Vector3 outward = new Vector3(mid.x, mid.y, 0f);
                if (outward.sqrMagnitude < 0.01f) outward = new Vector3(tool.x, tool.y, 0f);
                outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Vector3.up;
                Vector3 elbow = mid + outward * (2.2f - a.Extend * 0.9f) + new Vector3(0f, 0f, -1.4f);
                PlaceBone(a.Upper, shoulder, elbow, 0.55f);
                PlaceBone(a.Fore, elbow, tool, 0.4f);
                a.Elbow.position = elbow;
                a.Tool.position = tool;
                Vector3 dir = tool - elbow;
                if (a.Kind == Tool.Ball) dir = Vector3.down + dir.normalized * 0.3f;   // the ball hangs
                if (dir.sqrMagnitude > 1e-4f) a.Tool.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                if (a.Spinner != null && a.P.Alive)
                    a.Spinner.Rotate(a.Kind == Tool.Saw ? Vector3.forward : Vector3.up, (a.Busy ? 900f : 200f) * dt, Space.Self);
                a.Lamp.gameObject.SetActive(a.Telegraph && blink);

                // Shots hit the tool where it is now.
                a.P.Angle = Tunnel.Delta(Spin, a.Lane);

                a.Marker.gameObject.SetActive(a.ShowMarker);
                if (a.ShowMarker)
                {
                    a.Marker.position = Tunnel.Ring(a.Lane) * 1.02f + new Vector3(0f, 0f, -0.2f);
                    a.Marker.rotation = Tunnel.FaceCentre(a.Lane);
                    a.MarkerR.sharedMaterial = (a == claw && locked ? fastBlink : blink) ? markerHotMat : markerMat;
                }
                a.Marker2.gameObject.SetActive(a.ShowMarker2);
                if (a.ShowMarker2)
                {
                    a.Marker2.position = Tunnel.Ring(a.Marker2Angle) * 1.02f + new Vector3(0f, 0f, -0.2f);
                    a.Marker2.rotation = Tunnel.FaceCentre(a.Marker2Angle);
                    a.Marker2R.sharedMaterial = blink ? markerMat : markerHotMat;
                }
            }
        }

        /// <summary>A tool down on the ring hurts a ship inside its lane.</summary>
        void HitLane(float lane, float half, Color c)
        {
            if (seized) return;   // a seized robot's tools are dead weight
            PlayerShip ship = G.Player;
            if (ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(lane, ship.Angle)) < half)
            {
                Effects.I.Sparks(ship.Position, c, 6);
                G.PlayerHit();
            }
        }

        float PlayerAngle => PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
        float Tele => Mathf.Max(0.5f, 0.85f - 0.06f * cycle);

        IEnumerator MoveExtend(Arm a, float to, float seconds)
        {
            float from = a.Extend, t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                a.Extend = Mathf.Lerp(from, to, Tunnel.EaseInOut(t / seconds));
                yield return null;
            }
            a.Extend = to;
        }

        // ---------------------------------------------------------------- tool attacks

        /// <summary>Where its tools are coming down, for the autopilot and for safe respawns; the tools themselves do the hitting.</summary>
        sealed class Reaching : Hazard
        {
            public Wrecker Of;
            public override void Tick(float dt, Game game) { if (Of == null || Of.State != St.Fight) Remove(); }
            public override bool Threatens(float angle, float within)
            {
                const float wide = 0.3f;
                if (Of == null) return false;
                foreach (Arm a in Of.arms)
                {
                    if (!a.Hot) continue;
                    float d = Tunnel.Delta(a.Lane, angle), end = Tunnel.Delta(a.Lane, a.End);
                    if (d > Mathf.Min(0f, end) - wide && d < Mathf.Max(0f, end) + wide) return true;
                }
                return false;
            }
            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        }

        void Aim(Arm a, float end)
        {
            a.Hot = true; a.End = Tunnel.Wrap(end);
            if (reaching != null && !reaching.Dead) return;
            var go = new GameObject("Tools");
            go.transform.SetParent(G.HazardRoot, false);
            reaching = go.AddComponent<Reaching>();
            reaching.Of = this;
            G.AddHazard(reaching);
        }

        IEnumerator Drill(Arm a)
        {
            a.Busy = true;
            a.Lane = PlayerAngle;
            a.Telegraph = a.ShowMarker = true;
            Aim(a, a.Lane);
            AudioHub.I.Play(Sfx.Warning, 0.3f, 1.7f);
            yield return MoveExtend(a, 0.35f, Tele);
            a.Telegraph = false;
            yield return MoveExtend(a, 1f, 0.14f);
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.45f);
            Juice.I.Shake(0.2f);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                HitLane(a.Lane, 0.16f, Steel);
                if (Random.value < 0.5f) Effects.I.Sparks(Tunnel.Ring(a.Lane), Beacon, 1);
                yield return null;
            }
            a.ShowMarker = false;
            yield return MoveExtend(a, 0f, 0.45f);
            a.Busy = a.Hot = false;
        }

        IEnumerator Hammer(Arm a)
        {
            a.Busy = true;
            a.Lane = PlayerAngle;
            a.Telegraph = a.ShowMarker = true;
            Aim(a, a.Lane);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.9f);
            yield return MoveExtend(a, 0.15f, Tele + 0.1f);   // wound back
            a.Telegraph = false;
            yield return MoveExtend(a, 1f, 0.1f);
            HitLane(a.Lane, 0.23f, Steel);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.4f);
            Juice.I.Shake(0.45f);
            Effects.I.Burst(Tunnel.Ring(a.Lane), Yellow, 1.4f, 10, false);
            yield return Wait(0.3f);
            a.ShowMarker = false;
            yield return MoveExtend(a, 0f, 0.5f);
            a.Busy = a.Hot = false;
        }

        IEnumerator Ball(Arm a)
        {
            a.Busy = true;
            // It drops beside you and swings through where you are: outrun it or roll across it.
            float dir = Random.value < 0.5f ? 1f : -1f;
            float player = PlayerAngle;
            float start = Tunnel.Wrap(player - dir * 0.9f);
            float sweep = 2.2f + 0.15f * cycle;   // radians covered
            a.Lane = start;
            a.Marker2Angle = Tunnel.Wrap(start + dir * sweep);
            a.Telegraph = a.ShowMarker = a.ShowMarker2 = true;
            Aim(a, a.Marker2Angle);
            AudioHub.I.Play(Sfx.Warning, 0.4f, 0.6f);
            yield return MoveExtend(a, 0.4f, Tele + 0.25f);
            a.Telegraph = false;
            yield return MoveExtend(a, 1f, 0.22f);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.5f);
            Juice.I.Shake(0.3f);
            float t = 0f, dur = sweep / (2.5f + 0.15f * cycle);
            while (t < dur)
            {
                t += Time.deltaTime;
                a.Lane = Tunnel.Wrap(start + dir * sweep * Mathf.Clamp01(t / dur));
                HitLane(a.Lane, 0.2f, Steel);
                if (Random.value < 0.4f) Effects.I.Sparks(Tunnel.Ring(a.Lane), Beacon, 1);
                yield return null;
            }
            a.ShowMarker = a.ShowMarker2 = false;
            yield return MoveExtend(a, 0f, 0.5f);
            a.Busy = a.Hot = false;
        }

        IEnumerator Saw(Arm a)
        {
            a.Busy = true;
            float dir = Random.value < 0.5f ? 1f : -1f;
            float start = Tunnel.Wrap(PlayerAngle + dir * 0.8f);
            float speed = -dir * (0.95f + 0.08f * cycle), tele = Tele + 0.15f, dur = 1.6f;
            a.Lane = start;
            a.Telegraph = true;
            Aim(a, start + speed * dur);
            StartCoroutine(SweepBeam(start, speed, tele, dur, 0.1f));
            yield return MoveExtend(a, 0.5f, tele);
            a.Telegraph = false;
            // The blade rides the torch beam round.
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                a.Lane = Tunnel.Wrap(start + speed * t);
                yield return null;
            }
            yield return MoveExtend(a, 0f, 0.4f);
            a.Busy = a.Hot = false;
        }

        IEnumerator Magnet(Arm a)
        {
            a.Busy = true;
            a.Lane = Tunnel.Wrap(PlayerAngle + (Random.value < 0.5f ? 1.3f : -1.3f));
            a.Telegraph = true;
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.5f);
            yield return MoveExtend(a, 0.5f, 0.6f);        // it pulls from well in front of the ring
            a.Telegraph = false;
            // It drags you round toward it (slower than you can fly, so you can fight it), sparks streaming in.
            float t = 0f, pull = 1.5f + 0.1f * cycle, spark = 0f;
            while (t < 2.2f && !seized)
            {
                t += Time.deltaTime;
                if (PlayerReady)
                {
                    float d = Tunnel.Delta(G.Player.Angle, a.Lane);
                    if (Mathf.Abs(d) > 0.05f) G.Player.Drift(Mathf.Sign(d) * pull, Time.deltaTime);
                    spark -= Time.deltaTime;
                    if (spark <= 0f) { spark = 0.08f; Effects.I.Sparks(G.Player.Position, new Color(0.5f, 0.6f, 1f), 1); }
                }
                yield return null;
            }
            yield return MoveExtend(a, 0f, 0.4f);
            a.Busy = a.Hot = false;
        }

        IEnumerator Rivet(Arm a)
        {
            a.Busy = true;
            a.Lane = Tunnel.Wrap(PlayerAngle + Random.Range(-0.8f, 0.8f));
            a.Telegraph = true;
            yield return MoveExtend(a, 0.4f, 0.5f);
            a.Telegraph = false;
            Transform tool = a.Tool;
            yield return AimedBurst(() => tool.position, 4 + cycle / 2, Mathf.Max(0.09f, 0.14f - 0.01f * cycle), 17f + cycle, () => seized || !a.P.Alive);   // a seized robot's tools are dead weight (RSG-T75)
            yield return MoveExtend(a, 0f, 0.4f);
            a.Busy = a.Hot = false;
        }

        IEnumerator Attack(Arm a)
        {
            switch (a.Kind)
            {
                case Tool.Drill: return Drill(a);
                case Tool.Ball: return Ball(a);
                case Tool.Saw: return Saw(a);
                case Tool.Hammer: return Hammer(a);
                case Tool.Magnet: return Magnet(a);
                default: return Rivet(a);
            }
        }

        Arm PickTool(bool ranged)
        {
            int start = Random.Range(0, ArmCount);
            for (int k = 0; k < ArmCount; k++)
            {
                Arm a = arms[(start + k) % ArmCount];
                if (a == claw || a.Busy || !a.P.Alive) continue;
                if (ranged && a.Kind != Tool.Rivet && a.Kind != Tool.Drill) continue;
                return a;
            }
            return null;
        }

        bool AnyToolBusy { get { foreach (Arm a in arms) if (a != claw && a.Busy) return true; return false; } }

        // ---------------------------------------------------------------- the claw

        IEnumerator Grab()
        {
            Arm a = claw;
            a.Busy = true;
            a.Lane = PlayerAngle;
            // Open: fingers spread, palm flashing. Every part is open to fire until the grab.
            clawOpenTarget = 1f;
            windowOpen = true;
            foreach (Arm arm in arms) if (arm.P.Alive) arm.P.Targetable = true;
            a.ShowMarker = true;
            AudioHub.I.Play(Sfx.Warning, 0.8f, 1.1f);
            Juice.I.Flash(Sensor, 0.12f);
            StartCoroutine(MoveExtend(a, 0.3f, 0.5f));
            if (cycle >= 1)
            {
                Arm extra = PickTool(true);
                if (extra != null) StartCoroutine(Attack(extra));
            }
            // It tracks you while open...
            float window = Mathf.Max(1.1f, 2f - 0.2f * cycle), t = 0f, turn = 1.1f + 0.15f * cycle;
            while (t < window)
            {
                t += Time.deltaTime;
                if (PlayerReady)
                    a.Lane = Tunnel.Wrap(a.Lane + Mathf.Clamp(Tunnel.Delta(a.Lane, G.Player.Angle), -turn * Time.deltaTime, turn * Time.deltaTime));
                if (seized) { a.Busy = false; yield break; }   // wrecked mid-window: no grab
                yield return null;
            }
            // ...locks on (fast blink)...
            locked = true;
            Aim(a, a.Lane);
            AudioHub.I.Play(Sfx.Warning, 0.5f, 1.8f);
            yield return Wait(Mathf.Max(0.36f, 0.5f - 0.03f * cycle));
            if (seized) { a.Busy = a.Hot = false; yield break; }
            // ...and grabs.
            yield return MoveExtend(a, 1f, Mathf.Max(0.12f, 0.2f - 0.015f * cycle));
            clawOpenTarget = 0f;
            HitLane(a.Lane, ClawHalf, Sensor);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
            Juice.I.Shake(0.35f);
            Effects.I.Sparks(Tunnel.Ring(a.Lane), Yellow, 5);
            locked = false;
            windowOpen = false;
            foreach (Arm o in arms) o.P.Targetable = false;
            a.ShowMarker = false;
            yield return Wait(0.35f);
            yield return MoveExtend(a, 0f, 0.55f);
            a.Busy = a.Hot = false;
        }

        protected override void OnPartDestroyed(Part p)
        {
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.8f);
            Effects.I.Burst(PartPos(p), Beacon, 1.8f, 14, false);
            if (p != claw.P) return;
            // The claw is wrecked: every arm seizes and the cab is laid open - one more hit finishes it.
            seized = true;
            windowOpen = locked = false;
            clawOpenTarget = 1f;
            foreach (Arm a in arms)
            {
                a.Telegraph = a.ShowMarker = a.ShowMarker2 = a.Hot = false;
                if (a.P.Alive) { a.P.Hp = 0; a.P.Alive = false; a.P.Targetable = false; }
            }
            CoreOpen = true;
            SpinSpeed = 0f;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.6f);
            Juice.I.Shake(0.6f);
            Juice.I.Flash(Beacon, 0.3f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                if (seized)
                {
                    // Smoking and twitching until the last shot lands.
                    Effects.I.Sparks(cab.position, Beacon, 3);
                    yield return Wait(0.25f);
                    continue;
                }

                // The tools: a few attacks, staggered.
                int attacks = 3 + Mathf.Min(cycle, 3);
                float gap = Mathf.Max(0.55f, 1.15f - 0.12f * cycle);
                for (int i = 0; i < attacks && !seized; i++)
                {
                    Arm a = PickTool(false);
                    if (a != null) StartCoroutine(Attack(a));
                    yield return Wait(gap);
                }
                float waited = 0f;
                while (AnyToolBusy && waited < 4f) { waited += Time.deltaTime; yield return null; }
                if (seized) continue;

                // The claw.
                yield return Wait(0.3f);
                yield return Grab();
                cycle++;
                SpinSpeed = (0.12f + 0.03f * cycle) * (Random.value < 0.5f ? 1f : -1f);
                yield return Wait(0.6f);
            }
        }

        /// <summary>The breakdown: arms tear off one by one in sparks, then the chassis goes up.</summary>
        protected override IEnumerator DeathSequence()
        {
            MarkDying();
            dying = true;
            G.Shots.ClearEnemyShots();
            foreach (Arm a in arms)
            {
                a.Busy = a.Hot = false;
                a.Telegraph = a.ShowMarker = a.ShowMarker2 = false;
                a.Marker.gameObject.SetActive(false);
                a.Marker2.gameObject.SetActive(false);
            }
            int start = Random.Range(0, ArmCount);
            for (int k = 0; k < ArmCount; k++)
            {
                Arm a = arms[(start + k) % ArmCount];
                a.ToolFall = a.Tool.position;
                a.ToolTurn = a.Tool.rotation;
                a.Detached = true;
                a.Tool.gameObject.SetActive(true);
                Vector3 outward = new Vector3(a.Elbow.position.x, a.Elbow.position.y, 0f).normalized;
                a.FallVel = outward * Random.Range(4f, 8f) + new Vector3(0f, Random.Range(2f, 5f), Random.Range(-6f, -2f));
                a.FallSpin = Random.insideUnitSphere * 240f;
                Effects.I.Burst(Shoulder(a), Random.value < 0.5f ? Beacon : Yellow, Random.Range(1.4f, 2.2f), 14);
                Effects.I.Sparks(a.Elbow.position, Color.white, 6);
                AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.7f, 1f));
                Juice.I.Shake(0.3f);
                yield return new WaitForSeconds(0.22f);
            }
            for (int b = 0; b < 4; b++)
            {
                Effects.I.Burst(CentrePos + Random.insideUnitSphere * 2.5f, b % 2 == 0 ? Yellow : Color.white, Random.Range(1.8f, 2.8f), 14);
                AudioHub.I.Play(Sfx.Boom, 0.8f, Random.Range(0.6f, 0.9f));
                yield return new WaitForSeconds(0.15f);
            }
            Vfx.I.Fireball(CentrePos, 4.5f, Beacon);
            Effects.I.Burst(CentrePos, Beacon, 4.5f, 26, false);
            BlowApart(2f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(1f);
            Juice.I.Flash(Color.white, 0.8f);
            Juice.I.HitStop(0.15f);
            foreach (Transform c in transform) c.gameObject.SetActive(false);
            yield return new WaitForSeconds(2.2f);
            Finish();
        }
    }
}
