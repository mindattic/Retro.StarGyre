using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The player's ship (RSG-T7, RSG-T9, RSG-T11). It lives on the ring at Z = 0 as a single angle, always
    /// facing the tunnel centre, with eased orbit speed and a bank into turns. The barrel roll throws it straight
    /// across the diameter (3 o'clock lands at 9) with a 720-degree spin, invulnerable through the move and a
    /// short grace after it, then a cooldown. RSG-T78 dresses the move: a light streak along the real route, hull
    /// afterimages, a landing sparkle, an aberration pulse and a small zoom kick; plus muzzle flashes and engine exhaust.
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
        public bool Invulnerable => !Alive || Rolling || graceLeft > 0f || shieldLeft > 0f;
        public bool Controllable { get; set; } = true;
        public Vector3 Position => transform.position;
        public int RollCount { get; private set; }

        Transform model;
        Transform shieldRing;
        Transform hull, exhaustL, exhaustR;
        readonly Vector3[] rollPath = new Vector3[Vfx.RollPathPoints];   // the roll's route, sampled for its streak (RSG-T78)
        float ghostTimer;
        static readonly Color PlasmaFlash = new Color(0.55f, 0.8f, 1f);
        float velocity;
        float fireTimer;
        float rollT, spinT = 1f, rollFrom, rollCooldownLeft, graceLeft, shieldLeft;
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
            MeshKit.Child(model, "Canopy", MeshKit.Octa(0.13f, 0.28f, 0.12f), Look.Glow(Look.ShipTrim, 2.2f), new Vector3(0f, 0.12f, -0.27f), Vector3.zero);
            MeshKit.Child(model, "Engine L", MeshKit.Box(new Vector3(0.14f, 0.14f, 0.14f)), Look.Glow(Look.ShipEngine, 3f), new Vector3(-0.22f, -0.5f, 0f), Vector3.zero);
            MeshKit.Child(model, "Engine R", MeshKit.Box(new Vector3(0.14f, 0.14f, 0.14f)), Look.Glow(Look.ShipEngine, 3f), new Vector3(0.22f, -0.5f, 0f), Vector3.zero);
            MeshKit.Child(model, "Wing Tip L", MeshKit.Box(new Vector3(0.08f, 0.3f, 0.06f)), Look.Glow(Look.ShipTrim, 2f), new Vector3(-0.82f, -0.38f, 0f), Vector3.zero);
            MeshKit.Child(model, "Wing Tip R", MeshKit.Box(new Vector3(0.08f, 0.3f, 0.06f)), Look.Glow(Look.ShipTrim, 2f), new Vector3(0.82f, -0.38f, 0f), Vector3.zero);
            // Where the exhaust ribbons leave the engines (RSG-T78).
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

        public void Spawn(bool fresh)
        {
            Alive = true;
            Rolling = false;
            spinT = 1f;
            velocity = 0f;
            Angle = -Mathf.PI * 0.5f;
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
            rollCooldownLeft -= dt;
            graceLeft -= dt;
            shieldLeft -= dt;

            if (Rolling)
            {
                rollT += dt / Mathf.Max(0.05f, t.rollDuration);
                spinT += dt / Mathf.Max(0.05f, t.rollDuration * t.rollSpinStretch);
                float e = Tunnel.EaseInOut(rollT);
                Vector3 p = RollPoint(e);
                float face = Mathf.LerpAngle(rollFrom * Mathf.Rad2Deg + 90f, rollFrom * Mathf.Rad2Deg + 270f, e);
                transform.position = p;
                transform.rotation = Quaternion.Euler(0f, 0f, face);
                model.localRotation = Quaternion.AngleAxis(35f, Vector3.right) * Quaternion.AngleAxis(Tunnel.EaseInOut(spinT) * 720f, Vector3.up);
                // RSG-T78: the streak's head rides the ship; afterimages drop off it every few frames.
                Vfx.I.RollProgress(e, p);
                ghostTimer -= dt;
                if (ghostTimer <= 0f && rollT < 1f)
                {
                    ghostTimer = 0.035f;
                    Vfx.I.Ghost(hull.position, hull.rotation, 0.9f);
                }
                if (rollT >= 1f)
                {
                    Rolling = false;
                    Angle = Tunnel.Wrap(rollFrom + Mathf.PI);
                    graceLeft = t.rollGrace;
                    rollCooldownLeft = t.rollCooldown;
                    velocity *= 0.3f;
                    Place(Tunnel.Ring(Angle), Angle, 0f);
                    model.localRotation *= Quaternion.AngleAxis(Tunnel.EaseInOut(spinT) * 720f, Vector3.up);
                    // Landing (RSG-T78): the streak starts to fade and a twinkle of glints marks the spot. No ring.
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
                if (spinT < 1f)
                {
                    // The spin outlasts the crossing a little (RSG-T55): it winds down just after the ship lands.
                    spinT += dt / Mathf.Max(0.05f, t.rollDuration * t.rollSpinStretch);
                    model.localRotation *= Quaternion.AngleAxis(Tunnel.EaseInOut(spinT) * 720f, Vector3.up);
                }

                if (Controllable && input.RollPressed && rollCooldownLeft <= 0f) StartRoll();
            }

            fireTimer -= dt;
            if (Controllable && !Rolling && input.FireHeld && fireTimer <= 0f)
            {
                if (Power >= 3)
                {
                    // Plasma (RSG-T68): one heavy ball, a touch slower, hitting for three, with a deeper shot.
                    fireTimer = t.fireInterval * 1.25f;
                    game.Shots.FirePlasma(Angle, 3);
                    Effects.I.Muzzle(MuzzleAt(Angle), PlasmaFlash, 1.35f);
                    AudioHub.I.Play(Sfx.Shot, 0.45f, 0.7f);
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

            // Engine exhaust (RSG-T78): the plume streams out of the ship's tail and bends round behind it as it orbits.
            if (model.gameObject.activeSelf) Vfx.I.Exhaust(exhaustL.position, exhaustR.position, -model.up);
        }

        /// <summary>The roll's route at eased progress e: straight across the diameter, lifting toward the camera.</summary>
        Vector3 RollPoint(float e)
        {
            Vector3 p = Vector3.Lerp(rollStart, rollEnd, e);
            p.z = -Mathf.Sin(e * Mathf.PI) * 2.2f;          // lifts toward the camera as it crosses
            return p;
        }

        /// <summary>The gun at angle a: the ship's nose, tipped in toward the centre and into the tunnel (RSG-T78).</summary>
        static Vector3 MuzzleAt(float a) => Tunnel.Point(a, 0.45f, 0.92f);

        void StartRoll()
        {
            Rolling = true;
            RollCount++;
            rollT = 0f;
            spinT = 0f;
            rollFrom = Angle;
            rollStart = Tunnel.Ring(Angle);
            rollEnd = Tunnel.Ring(Angle + Mathf.PI);
            AudioHub.I.Play(Sfx.Roll, 0.8f);
            // RSG-T78: the route for the streak, a high whoosh over the roll sound, an aberration pulse and a zoom kick.
            for (int i = 0; i < rollPath.Length; i++) rollPath[i] = RollPoint(i / (float)(rollPath.Length - 1));
            Vfx.I.RollBegin(rollPath);
            ghostTimer = 0f;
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
            model.localRotation = Quaternion.AngleAxis(35f, Vector3.right) * Quaternion.AngleAxis(bankDeg, Vector3.up);
        }
    }
}
