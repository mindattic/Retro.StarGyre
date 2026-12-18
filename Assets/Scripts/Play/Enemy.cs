using UnityEngine;

namespace StarGyre
{
    public enum EnemyKind
    {
        Drone, Weaver, Gunner, Bruiser, Satellite, SatelliteCore, Gold, Bat,
        // Themed kinds (RSG-T58..T61): built in Enemy.Sea.cs, Enemy.Gut.cs and Enemy.Rig.cs, each flying and
        // firing like the core kind its builder sets as its role.
        Whale, Angler, Germ, Bug, Leech, Pincer, Claw, Crane,
        Turret, Scrap,  // the ship graveyard (RSG-T63): Enemy.Wreck.cs
        // RSG-T70..T74: Enemy.Ice.cs, Enemy.Lava.cs, Enemy.Jungle.cs, Enemy.Facility.cs, Enemy.Labyrinth.cs
        Frost, Glacier, Ember, Magmite, Wasp, Spore, Sentry, Mech, Guard, Mine
    }

    /// <summary>
    /// One enemy (RSG-T14). Waves bring them out of the vanishing point on a spiral that swoops close to the
    /// player's ring, then settle them into a slowly turning formation; from there they dive at the player's
    /// angle and come back round. Satellites hover in a trio and leave; Gold only flies a path (bonus round);
    /// Bats are the Hollow Maw's swarm and dive straight away.
    /// </summary>
    public sealed partial class Enemy : MonoBehaviour
    {
        public enum Phase { Enter, Hold, Dive, Leave }

        public EnemyKind Kind { get; private set; }
        public Phase State { get; private set; }
        public int Hp { get; private set; }
        public float Radius { get; private set; }
        public int Points { get; private set; }
        public bool Dead { get; private set; }
        public WaveRun Wave { get; private set; }
        public Vector3 Pos => transform.position;

        // Home slot in the formation.
        public float SlotAngle, SlotZ, SlotScale = 1f;

        Transform model;
        MeshRenderer[] renderers;
        Material[] baseMats;
        float flash;
        float t, dur, a0, spin, swoopZ, startZ;
        float holdT, fireTimer, life;
        float diveFromAngle, diveAngle, diveZ0;
        Vector3 diveFrom;
        Color color;
        Vector3 spinAxis;
        /// <summary>The core kind it flies and fires like (itself for the core kinds; set by a themed builder).</summary>
        EnemyKind role;

        // Themed looks, one file per theme. Each sets done when it built this Kind: model children under
        // `model`, and color, Hp, Radius, Points and role.
        partial void BuildSea(ref bool done);
        partial void BuildGut(ref bool done);
        partial void BuildRig(ref bool done);
        partial void BuildWreck(ref bool done);
        partial void BuildIce(ref bool done);
        partial void BuildLava(ref bool done);
        partial void BuildJungle(ref bool done);
        partial void BuildFacility(ref bool done);
        partial void BuildLabyrinth(ref bool done);

        public static Enemy Create(EnemyKind kind, Transform parent)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<Enemy>();
            e.Kind = kind;
            e.Build();
            return e;
        }

        void Build()
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            role = Kind;
            switch (Kind)
            {
                case EnemyKind.Drone:
                    color = new Color(0.35f, 0.75f, 1f);
                    MeshKit.Child(model, "Body", MeshKit.Octa(0.55f, 0.42f, 0.32f), Look.Lit(color, 0.45f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.16f, 0.16f, 0.1f), Look.Glow(new Color(1f, 0.9f, 0.4f), 3f), new Vector3(0, 0, -0.3f), Vector3.zero);
                    Hp = 1; Radius = 0.6f; Points = 100; break;
                case EnemyKind.Weaver:
                    color = new Color(0.85f, 0.4f, 1f);
                    MeshKit.Child(model, "Body", MeshKit.Star(4, 0.7f, 0.22f, 0.25f), Look.Lit(color, 0.5f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Core", MeshKit.Octa(0.15f, 0.15f, 0.15f), Look.Glow(new Color(0.4f, 1f, 0.7f), 3f), new Vector3(0, 0, -0.18f), Vector3.zero);
                    Hp = 2; Radius = 0.62f; Points = 150; break;
                case EnemyKind.Gunner:
                    color = new Color(1f, 0.5f, 0.25f);
                    MeshKit.Child(model, "Body", MeshKit.Prism(5, 0.55f, 0.4f, Mathf.PI * 0.5f), Look.Lit(color, 0.45f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Barrel", MeshKit.Box(new Vector3(0.14f, 0.55f, 0.14f)), Look.Lit(new Color(0.3f, 0.3f, 0.35f)), new Vector3(0, -0.45f, -0.1f), Vector3.zero);
                    MeshKit.Child(model, "Muzzle", MeshKit.Box(new Vector3(0.18f, 0.12f, 0.18f)), Look.Glow(Look.EnemyShot, 3f), new Vector3(0, -0.72f, -0.1f), Vector3.zero);
                    Hp = 2; Radius = 0.6f; Points = 200; break;
                case EnemyKind.Bruiser:
                    color = new Color(0.95f, 0.25f, 0.3f);
                    MeshKit.Child(model, "Body", MeshKit.Ico(0.75f, 0, 0f), Look.Lit(color, 0.4f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Plate", MeshKit.Prism(6, 0.5f, 0.2f), Look.Lit(new Color(0.35f, 0.35f, 0.4f)), new Vector3(0, 0, -0.62f), Vector3.zero);
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.2f, 0.2f, 0.12f), Look.Glow(Look.Danger, 3f), new Vector3(0, 0, -0.78f), Vector3.zero);
                    Hp = 4; Radius = 0.8f; Points = 400; break;
                case EnemyKind.Satellite:
                    color = new Color(0.7f, 0.75f, 0.8f);
                    MeshKit.Child(model, "Body", MeshKit.Box(new Vector3(0.45f, 0.45f, 0.45f)), Look.Lit(color), Vector3.zero, new Vector3(45, 45, 0));
                    MeshKit.Child(model, "Panel L", MeshKit.Box(new Vector3(0.7f, 0.3f, 0.04f)), Look.Lit(new Color(0.2f, 0.35f, 0.9f), 0.4f), new Vector3(-0.65f, 0, 0), Vector3.zero);
                    MeshKit.Child(model, "Panel R", MeshKit.Box(new Vector3(0.7f, 0.3f, 0.04f)), Look.Lit(new Color(0.2f, 0.35f, 0.9f), 0.4f), new Vector3(0.65f, 0, 0), Vector3.zero);
                    Hp = 1; Radius = 0.65f; Points = 300; break;
                case EnemyKind.SatelliteCore:
                    color = Look.Gold;
                    MeshKit.Child(model, "Core", MeshKit.Ico(0.5f, 1), Look.Glow(Look.Gold, 2.4f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Halo", MeshKit.Circle(0.85f, 24), Look.Glow(Color.white, 2f), Vector3.zero, Vector3.zero);
                    Hp = 1; Radius = 0.65f; Points = 1000; break;
                case EnemyKind.Gold:
                    color = Look.Gold;
                    MeshKit.Child(model, "Body", MeshKit.Star(5, 0.6f, 0.28f, 0.22f), Look.Glow(Look.Gold, 2f), Vector3.zero, Vector3.zero);
                    Hp = 1; Radius = 0.65f; Points = 500; break;
                case EnemyKind.Bat:
                    color = new Color(0.55f, 1f, 0.35f);
                    MeshKit.Child(model, "Wings", MeshKit.Star(3, 0.65f, 0.18f, 0.12f), Look.Lit(color, 0.3f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.12f, 0.12f, 0.12f), Look.Glow(Look.Danger, 3f), new Vector3(0, 0, -0.12f), Vector3.zero);
                    Hp = 1; Radius = 0.55f; Points = 150; break;
                default:
                {
                    bool done = false;
                    BuildSea(ref done);
                    if (!done) BuildGut(ref done);
                    if (!done) BuildRig(ref done);
                    if (!done) BuildWreck(ref done);
                    if (!done) BuildIce(ref done);
                    if (!done) BuildLava(ref done);
                    if (!done) BuildJungle(ref done);
                    if (!done) BuildFacility(ref done);
                    if (!done) BuildLabyrinth(ref done);
                    if (!done)
                    {
                        // A themed kind whose file isn't in yet: a plain drone, so nothing breaks.
                        color = new Color(0.35f, 0.75f, 1f);
                        MeshKit.Child(model, "Body", MeshKit.Octa(0.55f, 0.42f, 0.32f), Look.Lit(color, 0.45f), Vector3.zero, Vector3.zero);
                        Hp = 1; Radius = 0.6f; Points = 100; role = EnemyKind.Drone;
                    }
                    break;
                }
            }
            renderers = model.GetComponentsInChildren<MeshRenderer>();
            baseMats = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseMats[i] = renderers[i].sharedMaterial;
            spinAxis = Random.onUnitSphere;
            // Formation depth makes them small on screen: scale up so they read at a glance.
            float s = Kind == EnemyKind.Bat ? 1.5f : 1.65f;
            model.localScale = Vector3.one * s;
            Radius *= s * 0.9f;
        }

        // ---------------------------------------------------------------- spawning

        /// <summary>Spiral in from the vanishing point (starting angle a0, turns of spin), swooping to swoopZ, then home.</summary>
        public void Enter(WaveRun wave, float a0, float spinTurns, float duration, float swoopZ)
        {
            Wave = wave;
            this.a0 = a0;
            spin = spinTurns * Tunnel.TwoPi;
            dur = duration;
            this.swoopZ = swoopZ;
            startZ = Tunnel.FarZ - 6f;
            t = 0f;
            State = Phase.Enter;
            fireTimer = Random.Range(0.5f, 2f);
            transform.position = Tunnel.Point(a0, startZ);
        }

        /// <summary>Hover near an angle at depth z for a while, then leave (satellite trio).</summary>
        public void Hover(float angle, float z, float seconds)
        {
            SlotAngle = angle;
            SlotZ = z;
            life = seconds;
            startZ = Tunnel.FarZ - 6f;
            dur = 1.1f;
            t = 0f;
            State = Phase.Enter;
            transform.position = Tunnel.Point(angle, startZ);
        }

        /// <summary>Launch straight into a dive from a point (boss swarms).</summary>
        public void DiveFrom(Vector3 from, float atAngle)
        {
            transform.position = from;
            diveFrom = from;
            diveFromAngle = Tunnel.AngleOf(from);
            diveAngle = atAngle;
            diveZ0 = from.z;
            t = 0f;
            dur = 1.5f;
            State = Phase.Dive;
        }

        public void Leave()
        {
            if (State == Phase.Leave) return;
            State = Phase.Leave;
            t = 0f;
            diveFrom = transform.position;
        }

        // ---------------------------------------------------------------- behaviour

        Vector3 HoldPos()
        {
            float rot = Wave != null ? Wave.FormationRot : 0f;
            float breathe = Wave != null ? Wave.Breath : 0f;
            float wobble = role == EnemyKind.Weaver ? Mathf.Sin(holdT * 3.2f + SlotAngle * 3f) * 0.22f : 0f;
            return Tunnel.Point(SlotAngle + rot + wobble, SlotZ + breathe * 1.5f, SlotScale);
        }

        public void Tick(float dt, Game game)
        {
            if (Dead) return;
            t += dt;
            holdT += dt;
            PlayerShip ship = game.Player;
            WaveSpec spec = Wave?.Spec;

            switch (State)
            {
                case Phase.Enter:
                {
                    float u = Mathf.Clamp01(t / dur);
                    if (Kind == EnemyKind.Satellite || Kind == EnemyKind.SatelliteCore)
                    {
                        transform.position = Vector3.Lerp(Tunnel.Point(SlotAngle, startZ), Tunnel.Point(SlotAngle, SlotZ), Tunnel.EaseOut(u));
                        if (u >= 1f) { State = Phase.Hold; holdT = 0f; }
                        break;
                    }
                    const float swoopEnd = 0.62f;
                    float z = u < swoopEnd ? Mathf.Lerp(startZ, swoopZ, Tunnel.EaseInOut(u / swoopEnd)) : swoopZ;
                    Vector3 path = Tunnel.Point(a0 + spin * u, z);
                    if (Kind == EnemyKind.Gold)
                    {
                        transform.position = path;
                        if (u >= 1f) Leave();
                        break;
                    }
                    if (u > swoopEnd)
                    {
                        float k = Tunnel.EaseInOut((u - swoopEnd) / (1f - swoopEnd));
                        path = Vector3.Lerp(path, HoldPos(), k);
                    }
                    transform.position = path;
                    if (u >= 1f) { State = Phase.Hold; holdT = 0f; }
                    // Late waves shoot on the way in.
                    if (spec != null && spec.FireWhileEntering && (role == EnemyKind.Gunner) && u > 0.25f && u < 0.6f) TryFire(dt, game, ship, 1.4f);
                    break;
                }
                case Phase.Hold:
                {
                    if (Kind == EnemyKind.Satellite || Kind == EnemyKind.SatelliteCore)
                    {
                        transform.position = Tunnel.Point(SlotAngle + Mathf.Sin(holdT * 0.9f) * 0.25f, SlotZ);
                        life -= dt;
                        if (life <= 0f) Leave();
                        break;
                    }
                    transform.position = HoldPos();
                    if (role == EnemyKind.Gunner || role == EnemyKind.Bruiser) TryFire(dt, game, ship, 1f);
                    break;
                }
                case Phase.Dive:
                {
                    float u = Mathf.Clamp01(t / dur);
                    if (ship.Alive) diveAngle += Mathf.Clamp(Tunnel.Delta(diveAngle, ship.Angle), -1.2f * dt, 1.2f * dt);
                    float z = Mathf.Lerp(diveZ0, -7f, u * u * (Kind == EnemyKind.Bat ? 1f : 0.9f) + u * 0.1f);
                    float ang = diveFromAngle + Tunnel.Delta(diveFromAngle, diveAngle) * Tunnel.EaseInOut(Mathf.Min(1f, u * 1.4f));
                    Vector3 target = Tunnel.Point(ang, z);
                    transform.position = Kind == EnemyKind.Bat && u < 0.2f ? Vector3.Lerp(diveFrom, target, u / 0.2f) : target;
                    if (ship.Alive && !ship.Invulnerable && Mathf.Abs(transform.position.z) < 1.3f
                        && Vector3.Distance(transform.position, ship.Position) < Radius + 0.5f)
                    {
                        game.PlayerHit();
                        Die(game, false);
                        return;
                    }
                    if (role == EnemyKind.Gunner && u < 0.4f) TryFire(dt, game, ship, 2f);
                    if (u >= 1f)
                    {
                        if (Kind == EnemyKind.Bat || Wave == null) { Despawn(); return; }
                        // Come back round: re-enter from the far end and settle into the slot again.
                        Enter(Wave, SlotAngle + Wave.FormationRot - 1.2f, 0.2f, 1.6f, SlotZ);
                    }
                    break;
                }
                case Phase.Leave:
                {
                    float u = Mathf.Clamp01(t / 1.4f);
                    float ang = Tunnel.AngleOf(diveFrom) + u * 2.2f;
                    float z = Mathf.Lerp(diveFrom.z, Tunnel.FarZ + 8f, u * u);
                    transform.position = Tunnel.Point(ang, z);
                    if (u >= 1f) { Despawn(); return; }
                    break;
                }
            }

            float twirl = role == EnemyKind.Weaver ? holdT * 220f : Mathf.Sin(holdT * 2f) * 18f;
            model.rotation = Tunnel.FaceCentre(Tunnel.AngleOf(transform.position)) * Quaternion.AngleAxis(twirl, Vector3.forward);
            if (Kind == EnemyKind.Satellite || Kind == EnemyKind.SatelliteCore) model.Rotate(spinAxis, 90f * dt, Space.Self);

            if (flash > 0f)
            {
                flash -= dt;
                if (flash <= 0f) for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = baseMats[i];
            }
        }

        void TryFire(float dt, Game game, PlayerShip ship, float rateMul)
        {
            if (!ship.Alive) return;
            fireTimer -= dt * rateMul;
            if (fireTimer > 0f) return;
            WaveSpec spec = Wave?.Spec;
            fireTimer = (spec != null ? spec.FireEvery : 2.5f) * Random.Range(0.75f, 1.35f);
            float aim = ship.Angle + Random.Range(-0.12f, 0.12f);
            float speed = spec != null ? spec.ShotSpeed : 16f;
            if (role == EnemyKind.Bruiser)
            {
                for (int i = -1; i <= 1; i++) game.Shots.FireEnemy(transform.position, aim + i * 0.32f, speed * 0.85f, 1.1f);
            }
            else game.Shots.FireEnemy(transform.position, aim, speed);
        }

        /// <summary>Start a dive from the formation at the player's current angle.</summary>
        public bool TryDive(Game game)
        {
            if (State != Phase.Hold || Dead) return false;
            diveFrom = transform.position;
            diveFromAngle = Tunnel.AngleOf(diveFrom);
            diveAngle = game.Player.Alive ? game.Player.Angle : diveFromAngle;
            diveZ0 = diveFrom.z;
            t = 0f;
            dur = Wave != null ? Wave.Spec.DiveTime : 1.7f;
            State = Phase.Dive;
            return true;
        }

        /// <summary>True when the hit destroyed it.</summary>
        public bool Hit(int damage, Game game)
        {
            if (Dead) return false;
            Hp -= damage;
            if (Hp <= 0) { Die(game, true); return true; }
            flash = 0.06f;
            foreach (MeshRenderer r in renderers) r.sharedMaterial = Look.Flash;
            AudioHub.I.Play(Sfx.Hit, 0.5f);
            return false;
        }

        void Die(Game game, bool byPlayer)
        {
            Dead = true;
            Effects.I.Burst(transform.position, color, role == EnemyKind.Bruiser ? 1.6f : 1f, shockRing: Railscape.I == null || !Railscape.I.Active);   // no rings on the rail (RSG-T78)
            AudioHub.I.Play(Sfx.Boom, 0.55f);
            Juice.I.Shake(role == EnemyKind.Bruiser ? 0.2f : 0.08f);
            // RSG-T78: tumbling chunks of hull in its colour; a Bruiser breaks into more, bigger ones and a short hit-stop.
            Effects.I.Debris(transform.position, color, role == EnemyKind.Bruiser ? 7 : 4, role == EnemyKind.Bruiser ? 1.3f : 0.85f);
            if (byPlayer && role == EnemyKind.Bruiser) Juice.I.HitStop(0.04f);
            if (byPlayer)
            {
                int pts = Points * (State == Phase.Dive ? 2 : 1);
                game.AddScore(pts, transform.position);
                game.OnEnemyKilled(this);
            }
            if (Kind == EnemyKind.Spore) SporeBurst(game);   // the pod bursts into a ring of seeds (RSG-T72)
            Destroy(gameObject);
        }

        public void Despawn()
        {
            Dead = true;
            Destroy(gameObject);
        }
    }
}
