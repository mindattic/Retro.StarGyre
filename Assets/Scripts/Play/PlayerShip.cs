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
        /// <summary>Shots, beams and blasts miss: rolling, just landed, just hit, or fresh from a respawn.</summary>
        public bool Invulnerable => !Alive || Rolling || graceLeft > 0f || shieldLeft > 0f || mercyLeft > 0f || knockLeft > 0f;
        /// <summary>Nothing at all can hurt it: the few seconds after a respawn (RSG-T88), and while it is thrown clear of a crash.</summary>
        public bool Shielded => !Alive || shieldLeft > 0f || knockLeft > 0f;

        // The shield (RSG-T192). While any is up a shot is survived; with none left the next one kills. A shot takes half
        // of a plain shield. Running into something solid takes most of it, and kills outright when there is less than that left.
        // Left alone for a moment it comes back. Capsules past plasma make it stronger.
        public const float BaseShield = 100f, MostShield = 200f, ShieldStep = 25f;
        const float ShotCost = 50f, CrashCost = 80f, ShieldWait = 2.2f, ShieldRate = 26f, ShotMercy = 0.3f, CrashMercy = 0.9f;
        public float Shield { get; private set; } = BaseShield;
        public float ShieldMax { get; private set; } = BaseShield;
        public float Shield01 => Alive ? Mathf.Clamp01(Shield / ShieldMax) : 0f;
        /// <summary>How many times it has been strengthened, 0 to 4.</summary>
        public int ShieldLevel => Mathf.RoundToInt((ShieldMax - BaseShield) / ShieldStep);
        /// <summary>1 as the shield takes a hit, fading to 0.</summary>
        public float ShieldHit01 => Mathf.Clamp01(struck);

        // The gun's energy (RSG-T192), as the share of a full charge each shot takes: about 12 seconds of steady laser, 7 of
        // twin laser, 4.5 of plasma. Let go and it comes back at once; run it dry and the gun locks until it has cooled.
        const float LaserDraw = 0.0092f, TwinDraw = 0.0078f, PlasmaDraw = 0.022f, EnergyWait = 0.3f, EnergyRate = 0.6f, CoolRate = 0.42f;
        public float Energy01 { get; private set; } = 1f;
        public bool Overheated { get; private set; }
        /// <summary>1 just after a roll was asked for before it had recharged, fading to 0.</summary>
        public float RollDenied01 => Mathf.Clamp01(deniedLeft / DeniedTime);
        /// <summary>1 as the recharge completes, fading to 0.</summary>
        public float RollReadyFlash01 => Mathf.Clamp01(readyFlash);
        public bool Controllable { get; set; } = true;
        public Vector3 Position => transform.position;
        public int RollCount { get; private set; }

        Transform model;
        Transform shieldRing;
        ShipModel body;
        static readonly Color PlasmaFlash = new Color(0.55f, 0.8f, 1f);
        float velocity;
        float fireTimer;
        // How far off the nose each gun's line of fire is. Whatever is fitted, the guns fire in turn, left and right (RSG-T178).
        const float LaserLine = 0.055f, PlasmaLine = 0.095f;
        int gun = 1;
        const float DeniedTime = 0.35f;
        // How far the nose tips into the tunnel (RSG-T178). A shot runs in at 85 degrees; the ship points along it, held a
        // touch higher so its top still shows.
        const float NoseTip = 78f;
        const float RollTurns = 900f;              // two and a half turns: with the half turn of the far side, it lands right side up
        float rollT, rollFrom, rollDir = 1f, rollCooldownLeft, graceLeft, shieldLeft, deniedLeft, readyFlash;
        float bank, lead;
        float mercyLeft, knockLeft, shieldWait, struck, energyWait;
        MeshRenderer bubble;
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
            body = ShipModel.Create(model);
            bubble = MeshKit.Child(transform, "Shield Flare", Look.HaloCard, Look.Halo(new Color(0.25f, 0.75f, 1f), 1.6f), new Vector3(0f, 0f, -0.9f), Vector3.zero, 5.2f).GetComponent<MeshRenderer>();
            bubble.enabled = false;
            shieldRing = MeshKit.Make("Shield", MeshKit.Circle(1.4f, 32), Look.Glow(Look.ShipTrim, 1.6f), transform).transform;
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
            velocity = bank = lead = 0f;
            deniedLeft = readyFlash = 0f;
            Angle = Tunnel.Wrap(angle);
            model.localScale = Vector3.one;
            rollCooldownLeft = 0f;
            graceLeft = 0f;
            shieldLeft = fresh ? 0.5f : 2.2f;
            if (fresh) { Power = 1; ShieldMax = BaseShield; }
            mercyLeft = knockLeft = shieldWait = struck = energyWait = 0f;
            Shield = ShieldMax;
            Energy01 = 1f;
            Overheated = false;
            gameObject.SetActive(true);
            Place(Tunnel.Ring(Angle), Angle, 0f);
        }

        public void Hide() { Alive = false; gameObject.SetActive(false); }

        /// <summary>The next gun up; past plasma, a stronger shield. Either way shield and energy are filled.</summary>
        public void PowerUp()
        {
            if (Power < 3) Power++;
            else ShieldMax = Mathf.Min(MostShield, ShieldMax + ShieldStep);
            Shield = ShieldMax;
            Energy01 = 1f;
            Overheated = false;
        }
        public bool ShieldFull => ShieldMax >= MostShield;

        /// <summary>
        /// Let the shield take a hit (RSG-T192). False when there is too little left to take it: the ship is lost. A crash throws the
        /// ship clear of what it struck; stay in it and it strikes again.
        /// </summary>
        public bool Absorb(bool crash)
        {
            if (!Alive || SelfTest.Blind || Shield <= 0f || (crash && Shield < CrashCost)) return false;
            Shield = Mathf.Max(0f, Shield - (crash ? CrashCost : ShotCost));
            shieldWait = ShieldWait;
            struck = 1f;
            if (SelfTest.Active) Debug.Log($"[StarGyre] shield took a {(crash ? "crash" : "shot")}, {Shield:0} of {ShieldMax:0} left");
            mercyLeft = ShotMercy;
            if (crash)
            {
                knockLeft = CrashMercy;
                velocity = -velocity * 0.7f;
                Vfx.I.Fireball(transform.position, 0.7f, Look.ShipEngine);
            }
            bool broke = Shield <= 0f;
            Effects.I.Sparks(transform.position, new Color(0.45f, 0.85f, 1f), crash ? 16 : 9);
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.55f);
            if (broke) { AudioHub.I.Play(Sfx.Warning, 0.6f, 1.3f); Effects.I.Sparkle(transform.position, new Color(0.45f, 0.85f, 1f), 10); }
            Juice.I.Shake(crash ? 0.65f : 0.4f);
            Juice.I.Flash(broke ? Look.Danger : new Color(0.3f, 0.7f, 1f), 0.2f);
            Juice.I.Aberrate(crash ? 0.8f : 0.45f);
            Juice.I.HitStop(crash ? 0.07f : 0.03f);
            return true;
        }

        public void Kill()
        {
            if (!Alive) return;
            Alive = false;
            Power = Mathf.Max(1, Power - 1);
            ShieldMax = Mathf.Max(BaseShield, ShieldMax - ShieldStep);
            Vfx.I.Fireball(transform.position, 1.6f, Look.ShipTrim);
            Breakup.I.Scatter(body.transform, transform.position, Vector3.zero, 1.3f, 1.7f, 0.45f, 26);
            Effects.I.Burst(transform.position, Look.ShipTrim, 1.8f, 16, false);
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
            mercyLeft -= dt;
            knockLeft -= dt;
            struck -= dt * 3f;
            shieldWait -= dt;
            if (shieldWait <= 0f && Shield < ShieldMax) Shield = Mathf.Min(ShieldMax, Shield + ShieldRate * dt);
            energyWait -= dt;
            if (Overheated)
            {
                Energy01 += CoolRate * dt;
                if (Energy01 >= 1f) { Energy01 = 1f; Overheated = false; AudioHub.I.Play(Sfx.PowerUp, 0.2f, 1.4f); }
            }
            else if (energyWait <= 0f) Energy01 = Mathf.Min(1f, Energy01 + EnergyRate * dt);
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
                Vfx.I.RollProgress(e, body.WingTip(0), body.WingTip(1));
                if (rollT >= 1f)
                {
                    Rolling = false;
                    Angle = Tunnel.Wrap(rollFrom + Mathf.PI);
                    graceLeft = t.rollGrace;
                    rollCooldownLeft = t.rollCooldown;
                    velocity *= 0.3f;
                    bank = lead = 0f;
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
                bank = Mathf.Lerp(bank, Mathf.Clamp(-turn * 9f, -48f, 48f), 1f - Mathf.Exp(-dt * 10f));
                lead = Mathf.Lerp(lead, Mathf.Clamp(-turn * 3f, -15f, 15f), 1f - Mathf.Exp(-dt * 7f));     // the nose leads the turn
                Place(Tunnel.Ring(Angle), Angle, bank);
                if (Controllable && input.RollPressed)
                {
                    if (rollCooldownLeft <= 0f) StartRoll();
                    else if (deniedLeft <= 0f) { deniedLeft = DeniedTime; AudioHub.I.Play(Sfx.Back, 0.5f, 0.7f); }
                }
            }

            fireTimer -= dt;
            if (Controllable && !Rolling && input.FireHeld && !Overheated && fireTimer <= 0f)
            {
                Energy01 -= Power >= 3 ? PlasmaDraw : Power == 2 ? TwinDraw : LaserDraw;
                energyWait = EnergyWait;
                if (Energy01 <= 0f)
                {
                    // Run dry: the guns vent and lock.
                    Energy01 = 0f;
                    Overheated = true;
                    for (int i = 0; i < 2; i++) Effects.I.Sparks(body.Muzzle(i), Look.ShipEngine, 7);
                    AudioHub.I.Play(Sfx.Back, 0.6f, 0.6f);
                }
                gun = 1 - gun;
                float side = gun == 0 ? -1f : 1f;
                body.Recoil(gun, Power >= 3 ? 1f : 0.45f);
                if (Power >= 3)
                {
                    // Plasma (RSG-T68, RSG-T96): big balls, one line then the other. Each hits for four, so in bursts it does
                    // over twice the twin's damage; it drains the gun fastest (RSG-T192).
                    fireTimer = t.fireInterval * 0.9f;
                    game.Shots.FirePlasma(Angle + side * PlasmaLine, 4);
                    Effects.I.Muzzle(body.Muzzle(gun), PlasmaFlash, 0.85f);
                    AudioHub.I.Play(Sfx.Shot, 0.4f, gun == 1 ? 0.74f : 0.66f);
                }
                else
                {
                    // The twin laser is both guns running at once: twice the single laser's rate.
                    fireTimer = Power == 1 ? t.fireInterval : t.fireInterval * 0.5f;
                    game.Shots.FirePlayer(Angle + side * LaserLine, 1);
                    Effects.I.Muzzle(body.Muzzle(gun), Look.PlayerShot, 0.55f);
                    AudioHub.I.Play(Sfx.Shot, Power == 1 ? 0.35f : 0.26f, gun == 1 ? 1.03f : 0.97f);
                }
            }

            bubble.enabled = struck > 0f;
            if (struck > 0f) Look.Fade(bubble, (Shield <= 0f ? new Color(1f, 0.25f, 0.15f, 1f) : new Color(0.25f, 0.75f, 1f, 1f)) * 1.8f, Color.black, Mathf.Clamp(struck, 0f, 0.99f));
            bool shieldOn = shieldLeft > 0f;
            shieldRing.gameObject.SetActive(shieldOn || graceLeft > 0f);
            if (shieldOn) model.gameObject.SetActive(Mathf.Repeat(Time.time * 12f, 1f) > 0.3f);
            else model.gameObject.SetActive(true);

            // Thrusters (RSG-T95): the flames stream out of the ship's tail and bend round behind it as it orbits,
            // burning harder the faster it goes, and flat out through a roll.
            float throttle = Rolling ? 1f : 0.45f * Mathf.Clamp01(Mathf.Abs(velocity) / Mathf.Max(0.1f, t.orbitSpeed));
            body.Tick(dt, Power, throttle);
            if (model.gameObject.activeSelf) Vfx.I.Exhaust(body.Nozzle(0), body.Nozzle(1), -model.up, throttle);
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
        /// The ship's attitude through the roll (RSG-T87, RSG-T178): its nose comes up level and leads straight across the
        /// middle while it turns about its long axis, then drops into the tunnel again as it lands. Two and a half turns
        /// come out exactly as the pose it keeps on the far side.
        /// </summary>
        void PoseRoll(float e)
        {
            float pitch = e < 0.3f ? NoseTip * (1f - Tunnel.EaseInOut(e / 0.3f)) : (180f - NoseTip) * Tunnel.EaseInOut((e - 0.6f) / 0.4f);
            transform.rotation = Tunnel.FaceCentre(rollFrom);
            model.localRotation = Quaternion.AngleAxis(pitch, Vector3.right) * Quaternion.AngleAxis(e * RollTurns * rollDir, Vector3.up);
            model.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(e * Mathf.PI));      // nearer the camera: the turn reads
        }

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
            // Nose down the tunnel along the line of fire, swung toward where it is going and banked into the turn.
            model.localRotation = Quaternion.AngleAxis(NoseTip, Vector3.right) * Quaternion.AngleAxis(lead, Vector3.forward) * Quaternion.AngleAxis(bankDeg, Vector3.up);
        }
    }
}
