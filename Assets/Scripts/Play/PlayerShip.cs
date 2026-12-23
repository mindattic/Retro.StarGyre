using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The player's ship (RSG-T7, RSG-T9, RSG-T11). It lives on the ring at Z = 0 as a single angle, always
    /// facing the tunnel centre, with eased orbit speed and a bank into turns. The barrel roll throws it straight
    /// across the diameter (3 o'clock lands at 9): the ship flies nose first through the middle, rolling about its long
    /// axis, and pulls over to face the centre again as it lands (RSG-T87). Shots miss it on the way; anything solid
    /// doesn't (RSG-T88). Nothing marks where it will land. The roll then recharges from empty. RSG-T78 dresses the move: ribbons off
    /// the wing tips, a landing sparkle, an aberration pulse and a small zoom kick; plus muzzle flashes and engine exhaust.
    /// </summary>
    public sealed class PlayerShip : MonoBehaviour
    {
        public float Angle { get; private set; } = -Mathf.PI * 0.5f;
        public bool Alive { get; private set; }
        public bool Rolling { get; private set; }
        public int Power { get; private set; } = 1;      // 1 single laser, 2 twin laser, 3 plasma (RSG-T68)

        /// <summary>The gun's name for the HUD and banners.</summary>
        public string WeaponName => Power >= 3 ? "PLASMA" : Power == 2 ? "TWIN LASER" : "LASER";
        public float RollReady01 => Mathf.Clamp01(1f - rollCooldownLeft / Mathf.Max(0.01f, Tuning.D.rollCooldown));
        /// <summary>Shots, beams and blasts miss: rolling, just landed, or shielded.</summary>
        public bool Invulnerable => !Alive || Rolling || graceLeft > 0f || shieldLeft > 0f;
        /// <summary>Nothing at all can hurt it: the few seconds after a respawn (RSG-T88).</summary>
        public bool Shielded => !Alive || shieldLeft > 0f;
        /// <summary>1 just after a roll was asked for before it had recharged, fading to 0.</summary>
        public float RollDenied01 => Mathf.Clamp01(deniedLeft / DeniedTime);
        /// <summary>1 as the recharge completes, fading to 0.</summary>
        public float RollReadyFlash01 => Mathf.Clamp01(readyFlash);
        public bool Controllable { get; set; } = true;
        public Vector3 Position => transform.position;
        public int RollCount { get; private set; }

        Transform model;
        Transform shieldRing;
        Transform hull, exhaustL, exhaustR;
        static readonly Color PlasmaFlash = new Color(0.55f, 0.8f, 1f);
        float velocity;
        float fireTimer;
        const float PlasmaLine = 0.095f;            // each plasma line's angle off the nose
        int plasmaSide = 1;
        const float DeniedTime = 0.35f;
        const float NoseTip = 35f;                 // how far the nose tips into the tunnel
        const float RollTurns = 900f;              // two and a half turns: with the pull-over, it lands right side up
        float rollT, rollFrom, rollDir = 1f, rollCooldownLeft, graceLeft, shieldLeft, deniedLeft, readyFlash;
        float bank;
        Vector3 rollStart, rollEnd;

        public static PlayerShip Create(Transform parent)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<PlayerShip>();
            p.BuildModel();
            p.gameObject.SetActive(false);
            return p;
        }

        void BuildModel()
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            hull = MeshKit.Child(model, "Hull", MeshKit.Ship(), Look.Lit(Look.Ship, 0.05f), Vector3.zero, Vector3.zero, 0.9f).transform;
            // A clear top and belly, so a roll reads at a glance (RSG-T87): white hull with a blue canopy and twin fins
            // above, a dark keel with orange heat strips below, a red light on the left wing and a green on the right.
            MeshKit.Child(model, "Canopy", MeshKit.Octa(0.14f, 0.34f, 0.13f), Look.Glow(new Color(0.2f, 0.65f, 1f), 1.9f), new Vector3(0f, 0.12f, -0.27f), Vector3.zero);
            MeshKit.Child(model, "Keel", MeshKit.Octa(0.3f, 0.72f, 0.16f), Look.Lit(new Color(0.16f, 0.17f, 0.24f)), new Vector3(0f, 0.02f, 0.17f), Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                MeshKit.Child(model, "Belly Strip", MeshKit.Box(new Vector3(0.1f, 0.62f, 0.06f)), Look.Glow(Look.ShipEngine, 2.6f), new Vector3(side * 0.3f, -0.22f, 0.2f), new Vector3(0f, 0f, side * 18f));
                MeshKit.Child(model, "Fin", MeshKit.Box(new Vector3(0.05f, 0.36f, 0.34f)), Look.Lit(new Color(0.3f, 0.5f, 0.95f), 0.4f), new Vector3(side * 0.34f, -0.42f, -0.24f), new Vector3(0f, side * -14f, 0f));
                MeshKit.Child(model, "Engine", MeshKit.Box(new Vector3(0.14f, 0.14f, 0.14f)), Look.Glow(Look.ShipEngine, 3f), new Vector3(side * 0.22f, -0.5f, 0f), Vector3.zero);
                MeshKit.Child(model, "Wing Light", MeshKit.Box(new Vector3(0.09f, 0.32f, 0.08f)), Look.Glow(side < 0 ? new Color(1f, 0.2f, 0.25f) : new Color(0.25f, 1f, 0.45f), 2.4f), new Vector3(side * 0.84f, -0.38f, 0f), Vector3.zero);
            }
            // Where the flames leave the engines (RSG-T78, RSG-T95).
            exhaustL = new GameObject("Exhaust L").transform;
            exhaustL.SetParent(model, false);
            exhaustL.localPosition = new Vector3(-0.22f, -0.6f, 0f);
            exhaustR = new GameObject("Exhaust R").transform;
            exhaustR.SetParent(model, false);
            exhaustR.localPosition = new Vector3(0.22f, -0.6f, 0f);
            shieldRing = MeshKit.Make("Shield", MeshKit.Circle(1.15f, 32), Look.Glow(Look.ShipTrim, 1.6f), transform).transform;
        }

        /// <summary>A current pushing the ship round the ring (the Giant Mouth's undertow, RSG-T58); not mid-roll.</summary>
        public void Drift(float radiansPerSec, float dt)
        {
            if (Alive && !Rolling) Angle = Tunnel.Wrap(Angle + radiansPerSec * dt);
        }

        public void Spawn(bool fresh, float angle = -Mathf.PI * 0.5f)
        {
            Alive = true;
            Rolling = false;
            velocity = 0f;
            deniedLeft = readyFlash = 0f;
            Angle = Tunnel.Wrap(angle);
            model.localScale = Vector3.one;
            rollCooldownLeft = 0f;
            graceLeft = 0f;
            shieldLeft = fresh ? 0.5f : 2.2f;
            if (fresh) Power = 1;
            gameObject.SetActive(true);
            Place(Tunnel.Ring(Angle), Angle, 0f);
        }

        public void Hide() { Alive = false; gameObject.SetActive(false); }

        public void PowerUp() => Power = Mathf.Min(3, Power + 1);

        public void Kill()
        {
            if (!Alive) return;
            Alive = false;
            Power = Mathf.Max(1, Power - 1);
            Effects.I.Burst(transform.position, Look.ShipTrim, 2.2f, 26);
            Effects.I.Burst(transform.position, Look.ShipEngine, 1.4f, 12);
            AudioHub.I.Play(Sfx.PlayerDie, 0.9f);
            Juice.I.Shake(0.85f);
            Juice.I.Flash(Look.Danger, 0.45f);
            Juice.I.Aberrate(1f);
            Juice.I.HitStop(0.12f);
            gameObject.SetActive(false);
        }

        public void Tick(float dt, Game game)
        {
            if (!Alive) return;
            TuningData t = Tuning.D;
            GameInput input = GameInput.I;
            bool charging = rollCooldownLeft > 0f;
            rollCooldownLeft -= dt;
            graceLeft -= dt;
            shieldLeft -= dt;
            deniedLeft -= dt;
            readyFlash -= dt * 2.2f;
            if (charging && rollCooldownLeft <= 0f)
            {
                readyFlash = 1f;
                AudioHub.I.Play(Sfx.PowerUp, 0.22f, 1.7f);
            }

            if (Rolling)
            {
                rollT += dt / Mathf.Max(0.05f, t.rollDuration);
                float e = Mathf.Clamp01(rollT);
                Vector3 p = RollPoint(e);
                transform.position = p;
                PoseRoll(e);
                Vfx.I.RollProgress(e, model.TransformPoint(new Vector3(-0.84f, -0.38f, 0f)), model.TransformPoint(new Vector3(0.84f, -0.38f, 0f)));
                if (rollT >= 1f)
                {
                    Rolling = false;
                    Angle = Tunnel.Wrap(rollFrom + Mathf.PI);
                    graceLeft = t.rollGrace;
                    rollCooldownLeft = t.rollCooldown;
                    velocity *= 0.3f;
                    bank = 0f;
                    model.localScale = Vector3.one;
                    Place(Tunnel.Ring(Angle), Angle, 0f);
                    // Landing (RSG-T78): the ribbons start to fade and a twinkle of glints marks the spot. No ring.
                    Vfx.I.RollLand();
                    Effects.I.Sparkle(transform.position, Look.ShipTrim, 9);
                }
            }
            else
            {
                float axis = Controllable ? input.RotateAxis : 0f;
                float target = axis * t.orbitSpeed;
                velocity = Mathf.MoveTowards(velocity, target, t.orbitAccel * dt);
                float slide = Controllable ? input.SlideRadians : 0f;
                Angle = Tunnel.Wrap(Angle + velocity * dt + slide);
                float turn = velocity + (dt > 0f ? slide / dt : 0f) * 0.25f;
                bank = Mathf.Lerp(bank, Mathf.Clamp(-turn * 7f, -40f, 40f), 1f - Mathf.Exp(-dt * 10f));
                Place(Tunnel.Ring(Angle), Angle, bank);
                if (Controllable && input.RollPressed)
                {
                    if (rollCooldownLeft <= 0f) StartRoll();
                    else if (deniedLeft <= 0f) { deniedLeft = DeniedTime; AudioHub.I.Play(Sfx.Back, 0.5f, 0.7f); }
                }
            }

            fireTimer -= dt;
            if (Controllable && !Rolling && input.FireHeld && fireTimer <= 0f)
            {
                if (Power >= 3)
                {
                    // Plasma (RSG-T68, RSG-T96): the twin laser's two lines, set wider, with big balls leaving left and
                    // right in turn. Each hits for three, so it does over one and a half times the twin's damage.
                    fireTimer = t.fireInterval * 0.9f;
                    plasmaSide = -plasmaSide;
                    float from = Angle + plasmaSide * PlasmaLine;
                    game.Shots.FirePlasma(from, 3);
                    Effects.I.Muzzle(MuzzleAt(from), PlasmaFlash, 1.35f);
                    AudioHub.I.Play(Sfx.Shot, 0.4f, plasmaSide > 0 ? 0.74f : 0.66f);
                }
                else
                {
                    fireTimer = t.fireInterval;
                    if (Power == 1)
                    {
                        game.Shots.FirePlayer(Angle, 1);
                        Effects.I.Muzzle(MuzzleAt(Angle), Look.PlayerShot, 0.8f);
                    }
                    else
                    {
                        game.Shots.FirePlayer(Angle - 0.045f, 1);
                        game.Shots.FirePlayer(Angle + 0.045f, 1);
                        Effects.I.Muzzle(MuzzleAt(Angle - 0.045f), Look.PlayerShot, 0.7f);
                        Effects.I.Muzzle(MuzzleAt(Angle + 0.045f), Look.PlayerShot, 0.7f);
                    }
                    AudioHub.I.Play(Sfx.Shot, 0.35f);
                }
            }

            bool shieldOn = shieldLeft > 0f;
            shieldRing.gameObject.SetActive(shieldOn || graceLeft > 0f);
            if (shieldOn) model.gameObject.SetActive(Mathf.Repeat(Time.time * 12f, 1f) > 0.3f);
            else model.gameObject.SetActive(true);

            // Thrusters (RSG-T95): the flames stream out of the ship's tail and bend round behind it as it orbits,
            // burning harder the faster it goes, and flat out through a roll.
            float throttle = Rolling ? 1f : 0.45f * Mathf.Clamp01(Mathf.Abs(velocity) / Mathf.Max(0.1f, t.orbitSpeed));
            if (model.gameObject.activeSelf) Vfx.I.Exhaust(exhaustL.position, exhaustR.position, -model.up, throttle);
        }

        /// <summary>The roll's route, e from 0 to 1: straight across the diameter, lifting toward the camera.</summary>
        Vector3 RollPoint(float e)
        {
            // A quick push off, then steady: most of the crossing is at full speed, so the roll is seen in flight.
            float along = Mathf.Lerp(e, Tunnel.EaseInOut(e), 0.6f);
            Vector3 p = Vector3.Lerp(rollStart, rollEnd, along);
            p.z = -Mathf.Sin(along * Mathf.PI) * 3.2f;
            return p;
        }

        /// <summary>
        /// The ship's attitude through the roll (RSG-T87): nose leading across the middle, turning steadily about its
        /// long axis, then pulling its nose up and over toward the camera so that it lands facing the centre again.
        /// Two and a half turns plus the half loop come out exactly as the pose it keeps on the far side.
        /// </summary>
        void PoseRoll(float e)
        {
            float loop = Tunnel.EaseInOut((e - 0.55f) / 0.45f) * 180f;
            float tip = Mathf.Lerp(NoseTip, -NoseTip, Tunnel.EaseInOut(e));
            transform.rotation = Tunnel.FaceCentre(rollFrom) * Quaternion.AngleAxis(-loop, Vector3.right);
            model.localRotation = Quaternion.AngleAxis(tip, Vector3.right) * Quaternion.AngleAxis(e * RollTurns * rollDir, Vector3.up);
            model.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(e * Mathf.PI));      // nearer the camera: the turn reads
        }

        /// <summary>The gun at angle a: the ship's nose, tipped in toward the centre and into the tunnel (RSG-T78).</summary>
        static Vector3 MuzzleAt(float a) => Tunnel.Point(a, 0.45f, 0.92f);

        void StartRoll()
        {
            Rolling = true;
            RollCount++;
            rollT = 0f;
            rollDir = velocity < 0f ? -1f : 1f;      // rolls the way it was turning
            deniedLeft = 0f;
            rollFrom = Angle;
            rollStart = Tunnel.Ring(Angle);
            rollEnd = Tunnel.Ring(Angle + Mathf.PI);
            AudioHub.I.Play(Sfx.Roll, 0.8f);
            // RSG-T78: ribbons off the wing tips, a high whoosh over the roll sound, an aberration pulse and a zoom kick.
            Vfx.I.RollBegin();
            AudioHub.I.Play(Sfx.WallPass, 0.4f, 1.8f);
            Juice.I.Aberrate(0.45f);
            Juice.I.Kick(5f);
            if (GameInput.I.LastRollSource == "Flick") AudioHub.I.Play(Sfx.Flick, 0.5f);
            Juice.I.Shake(0.18f);
        }

        void Place(Vector3 pos, float angle, float bankDeg)
        {
            transform.position = pos;
            transform.rotation = Tunnel.FaceCentre(angle);
            // Nose tipped into the tunnel, banked into the turn.
            model.localRotation = Quaternion.AngleAxis(NoseTip, Vector3.right) * Quaternion.AngleAxis(bankDeg, Vector3.up);
        }
    }
}
