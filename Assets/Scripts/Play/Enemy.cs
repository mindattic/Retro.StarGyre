using UnityEngine;

namespace StarGyre
{
    public enum EnemyKind
    {
        Drone, Weaver, Gunner, Bruiser, Satellite, SatelliteCore, Gold, Bat,
        // Themed kinds (RSG-T58..T61, T63, T70..T74), each flying and firing like the core kind its spec names.
        Whale, Angler, Germ, Bug, Leech, Pincer, Claw, Crane, Turret, Scrap,
        Frost, Glacier, Ember, Magmite, Wasp, Spore, Sentry, Mech, Guard, Mine,
        // Sectors 16-20 (RSG-T91)
        Cog, Welder, Racer, Enforcer, Wisp, Hulk, Prism, Mirror, Shade, Herald,
        // The order is the sprite atlas's: tools/make_sprites.py draws them in this order. Add at the end.
        // The kinds with a model and an attack of their own aren't listed here: they are all Styled, and Foes.cs has them by name (RSG-T249).
        Styled = 1000
    }

    /// <summary>
    /// One enemy (RSG-T14). Waves bring them in from the sides, from behind or from far ahead (Entries, RSG-T179) onto a spiral
    /// that swoops close to the player's ring, then settle them into a slowly turning formation; from there they dive at the player's
    /// angle and come back round. Satellites hover in a trio and leave; Gold only flies a path (bonus round);
    /// Bats are the Hollow Maw's swarm and dive straight away. EnemyArt.cs holds each kind's numbers and look.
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
        /// <summary>A heavy one, or the head of its group: it leaves salvage (RSG-T193).</summary>
        public bool Leads => role == EnemyKind.Bruiser;

        // Home slot in the formation.
        public float SlotAngle, SlotZ, SlotScale = 1f;

        Transform model;
        MeshRenderer[] renderers;
        Material[] baseMats;
        float flash;
        float t, dur, a0, spin, swoopZ, startZ;
        Vector3 start, lean;
        float holdT, fireTimer, life;
        float diveFromAngle, diveAngle, diveZ0;
        Vector3 diveFrom;
        Color color;
        /// <summary>The core kind it flies and fires like (itself for the core kinds; from its spec).</summary>
        EnemyKind role;

        public static Enemy Create(EnemyKind kind, Transform parent)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<Enemy>();
            e.Kind = kind;
            e.Build();
            return e;
        }

        // ---------------------------------------------------------------- spawning

        /// <summary>Come in from one of the ways in onto a spiral (starting angle a0, turns of spin), swooping to swoopZ, then home.</summary>
        public void Enter(WaveRun wave, EntryFrom from, float a0, float spinTurns, float duration, float swoopZ)
        {
            Wave = wave;
            this.a0 = a0;
            spin = spinTurns * Tunnel.TwoPi;
            dur = duration;
            this.swoopZ = swoopZ;
            Entries.Path(from, a0, out start, out lean, out startZ);
            t = 0f;
            State = Phase.Enter;
            fireTimer = Random.Range(0.5f, 2f);
            transform.position = was = start;
            if (from == EntryFrom.Deep) Arrive(1.5f);     // the others are out of sight when they start
        }

        /// <summary>Hover near an angle at depth z for a while, then leave (satellite trio).</summary>
        public void Hover(float angle, float z, float seconds)
        {
            SlotAngle = angle;
            SlotZ = z;
            life = seconds;
            Entries.Path(Entries.Pick(EntryFrom.Sides, 0, 0), angle, out start, out lean, out startZ);
            dur = 1.6f;
            t = 0f;
            State = Phase.Enter;
            transform.position = was = start;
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
            Arrive(0.7f);
        }

        // ---------------------------------------------------------------- arriving and dying (RSG-T177)

        const float ArriveTime = 0.42f;
        float arrived = ArriveTime, wakeIn;
        Vector3 was, moving;

        /// <summary>It drops out of a jump: a flare of its colour, drawn out long and white-hot, then snapping to its own shape.</summary>
        void Arrive(float flare)
        {
            was = transform.position;
            moving = Vector3.zero;
            if (arrived < ArriveTime) return;
            arrived = 0f;
            flash = 0.16f;
            ShowFlash(true);
            Vfx.I.Warp(transform.position, color, flare * Mathf.Clamp(Radius, 0.7f, 1.6f));
        }

        void TickArrival(float dt)
        {
            if (dt > 0f) moving = Vector3.Lerp(moving, (transform.position - was) / dt, 0.4f);
            was = transform.position;
            if (arrived < ArriveTime)
            {
                arrived += dt;
                float k = Mathf.Clamp01(arrived / ArriveTime), over = 1f + 0.35f * Mathf.Sin(k * Mathf.PI);
                Vector3 s = model.localScale;
                model.localScale = new Vector3(s.x * Mathf.Lerp(0.15f, 1f, k * k) * over, s.y * Mathf.Lerp(3.2f, 1f, Tunnel.EaseOut(k)), s.z);
            }
            if (State != Phase.Enter && State != Phase.Dive) return;
            wakeIn -= dt;
            if (wakeIn > 0f) return;
            wakeIn = 0.03f;
            Vfx.I.Wake(transform.position + Vector3.forward * 0.4f, color * 0.7f, Radius * (State == Phase.Dive ? 0.9f : 1.2f));
        }

        public void Leave()
        {
            if (State == Phase.Leave || (Style != null && !Style.LetGo())) return;
            State = Phase.Leave;
            t = 0f;
            diveFrom = transform.position;
            strayed = Style != null ? diveFrom - Tunnel.Point(Tunnel.AngleOf(diveFrom), diveFrom.z) : Vector3.zero;
        }

        // ---------------------------------------------------------------- behaviour

        const float PastCamera = 1.3f;

        Vector3 HoldPos()
        {
            if (Style != null) return Style.Station();
            float rot = Wave != null ? Wave.FormationRot : 0f;       // where it joins; from there on Drill flies it (RSG-T312)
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
                        transform.position = Entries.Along(start, lean, Tunnel.Point(SlotAngle, SlotZ), Tunnel.EaseOut(u));
                        if (u >= 1f) { State = Phase.Hold; holdT = 0f; }
                        break;
                    }
                    const float swoopEnd = 0.62f;
                    float z = u < swoopEnd ? Mathf.Lerp(startZ, swoopZ, Tunnel.EaseInOut(u / swoopEnd)) : swoopZ;
                    Vector3 path = Tunnel.Point(a0 + spin * u, z);
                    if (u < swoopEnd) path = Entries.Along(start, lean, path, u / swoopEnd);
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
                    if (Style != null) { Style.Step(dt); if (Dead) return; break; }
                    if (Kind == EnemyKind.Satellite || Kind == EnemyKind.SatelliteCore)
                    {
                        transform.position = Tunnel.Point(SlotAngle + Mathf.Sin(holdT * 0.9f) * 0.25f, SlotZ);
                        life -= dt;
                        if (life <= 0f) Leave();
                        break;
                    }
                    transform.position = Drilled(dt);
                    if (role == EnemyKind.Gunner || role == EnemyKind.Bruiser) TryFire(dt, game, ship, 1f);
                    break;
                }
                case Phase.Dive:
                {
                    float u = Mathf.Min(PastCamera, t / dur);      // 1 is just behind the ring; it flies on out of sight
                    if (ship.Alive && u < 1f) diveAngle += Mathf.Clamp(Tunnel.Delta(diveAngle, ship.Angle + diveAside), -1.2f * dt, 1.2f * dt);
                    float z = Mathf.LerpUnclamped(diveZ0, -7f, u * u * (Kind == EnemyKind.Bat ? 1f : 0.9f) + u * 0.1f);
                    float ang = diveFromAngle + Tunnel.Delta(diveFromAngle, diveAngle) * Tunnel.EaseInOut(Mathf.Min(1f, u * 1.4f));
                    Vector3 target = Tunnel.Point(ang, z);
                    transform.position = Kind == EnemyKind.Bat && u < 0.2f ? Vector3.Lerp(diveFrom, target, u / 0.2f) : target;
                    if (role == EnemyKind.Gunner && u < 0.4f) TryFire(dt, game, ship, 2f);
                    if (u >= PastCamera)
                    {
                        if (Kind == EnemyKind.Bat || Wave == null) { Despawn(); return; }
                        // Come back round: past the ship again from behind, and settle into the slot.
                        Enter(Wave, EntryFrom.Behind, SlotAngle + Wave.FormationRot - 1.2f, 0.2f, 2.1f, SlotZ);
                    }
                    break;
                }
                case Phase.Leave:
                {
                    float u = Mathf.Clamp01(t / 1.4f);
                    float ang = Tunnel.AngleOf(diveFrom) + u * 2.2f;
                    float z = Mathf.Lerp(diveFrom.z, Entries.Walled ? Tunnel.FarZ + 8f : 55f, u * u);
                    transform.position = Tunnel.Point(ang, z) + (Entries.Walled ? Vector3.zero : Tunnel.Ring(ang) * (11f * u * u * u))   // off to the side and gone
                                         + strayed * (1f - u);
                    if (u >= 1f) { Despawn(); return; }
                    break;
                }
            }

            if (Style != null) AnimateStyled(dt); else Animate(dt);
            TickArrival(dt);

            // Running into one is the end of both of you, unless you are rolling: then it is only the end of it, and it counts.
            if (Kind != EnemyKind.Gold && ship.Alive && !ship.Shielded
                && Vector3.Distance(transform.position, ship.Position) < Radius * 0.85f + (ship.Ramming ? 1.1f : 0.4f))
            {
                Die(game, game.PlayerMeets(transform.position));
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

        /// <summary>Start a dive from the formation at the player's current angle, or beside it for a wingman.</summary>
        public bool TryDive(Game game, float aside = 0f)
        {
            if (State != Phase.Hold || Dead || Style != null) return false;
            diveFrom = transform.position;
            diveFromAngle = Tunnel.AngleOf(diveFrom);
            diveAside = aside;
            diveAngle = game.Player.Alive ? game.Player.Angle + aside : diveFromAngle;
            diveZ0 = diveFrom.z;
            t = 0f;
            dur = (Wave != null ? Wave.Spec.DiveTime : 1.7f) * (Kind == EnemyKind.Racer ? 0.7f : 1f);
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
            ShowFlash(true);
            // A Mirror throws every hit back (RSG-T91).
            if (Kind == EnemyKind.Mirror && game.Player.Alive) game.Shots.FireEnemy(transform.position, game.Player.Angle, 15f, 0.9f);
            AudioHub.I.Play(Sfx.Hit, 0.5f);
            return false;
        }

        void Die(Game game, bool byPlayer)
        {
            Dead = true;
            Style?.End();
            // It comes apart where it was, still moving the way it was going, and its pieces go off in turn (RSG-T177).
            bool big = role == EnemyKind.Bruiser;
            ShowFlash(false);
            Vfx.I.Fireball(transform.position, big ? 1.7f : 0.95f, color);
            Breakup.I.Wreck(model, transform.position, Vector3.ClampMagnitude(moving, 14f) * 0.55f, big ? 1.35f : 1.05f, big ? 1.5f : 1.1f, big ? 0.55f : 0.4f, big ? 18 : 10);
            Effects.I.Burst(transform.position, color, big ? 1.4f : 0.9f, 8, false);
            AudioHub.I.Play(Sfx.Boom, 0.55f);
            Juice.I.Shake(role == EnemyKind.Bruiser ? 0.2f : 0.08f);
            // RSG-T78: solid lumps of hull among the torn pieces; a Bruiser also stops the clock for a moment.
            Effects.I.Debris(transform.position, color, big ? 5 : 2, big ? 1.2f : 0.7f);
            if (byPlayer && role == EnemyKind.Bruiser) Juice.I.HitStop(0.04f);
            if (byPlayer)
            {
                Destroyed++;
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
            Style?.End();
            Destroy(gameObject);
        }
    }
}
