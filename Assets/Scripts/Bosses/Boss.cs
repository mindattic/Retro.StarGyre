using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The boss framework (RSG-T18). A boss sits deep in the tunnel at <see cref="Z"/>, built from destructible
    /// parts placed around the rim of the cone of fire (so the player shoots a part by orbiting to its angle) and
    /// a core that only takes damage while it is open. It runs Intro (flies in under a warning), Fight (the
    /// subclass's attack coroutine), Dying (chained explosions) and Done. Shared attack patterns: aimed burst,
    /// ring volley with one safe gap, spiral stream, and a telegraphed sweeping beam.
    /// </summary>
    public abstract class Boss : MonoBehaviour
    {
        public enum St { Intro, Fight, Dying, Done }

        public sealed class Part
        {
            public string Name;
            public Transform T;
            public float Angle;          // relative to the boss's spin
            public float Half = 0.35f;   // angular half-width that catches shots
            public float RadiusScale = 1f;
            public float ZOffset;
            public int Hp, Max;
            public bool Alive = true;
            public bool Targetable = true;
            public Color Color;
            public float Size = 1f;
            public MeshRenderer[] R;
            public Material[] M;
            public float Flash;
            public float WorldAngle(float spin) => Tunnel.Wrap(Angle + spin);
        }

        public abstract string Title { get; }
        public abstract string Subtitle { get; }
        public virtual float Z => 17f;

        /// <summary>
        /// Health against plasma, as a multiple of what it was built with (RSG-T98), set from timed fights so none is over
        /// in seconds. Twin lasers meet a third of the extra, the single laser none, so a better gun is always quicker.
        /// </summary>
        protected virtual float Toughness => 1f;
        public St State { get; private set; } = St.Intro;
        public float CurrentZ { get; protected set; }
        public bool CoreOpen { get; protected set; }

        protected Game G;
        protected readonly List<Part> Parts = new List<Part>();
        protected Part Core;
        protected float Spin;
        protected float SpinSpeed;
        protected float FightTime;

        float introT;
        BossBeam beam;

        public float Health01
        {
            get
            {
                float hp = 0, max = 0;
                foreach (Part p in Parts) { hp += Mathf.Max(0, p.Hp); max += p.Max; }
                if (Core != null) { hp += Mathf.Max(0, Core.Hp); max += Core.Max; }
                return max <= 0 ? 0 : hp / max;
            }
        }

        public void Init(Game game)
        {
            G = game;
            CurrentZ = Tunnel.FarZ - 5f;
            transform.position = new Vector3(0, 0, CurrentZ);
            beam = BossBeam.Create(transform.parent);
            Build();
            SetBudget();
            int gun = game.Player != null ? game.Player.Power : 1;
            float tough = 1f + (Toughness - 1f) * (gun >= 3 ? 1f : gun == 2 ? 0.35f : 0f);
            foreach (Part p in Parts) p.Hp = p.Max = Mathf.RoundToInt(p.Max * tough);
            if (Core != null) Core.Hp = Core.Max = Mathf.RoundToInt(Core.Max * tough);
            foreach (Part p in Parts) Capture(p);
            if (Core != null) Capture(Core);
            AudioHub.I.Play(Sfx.Warning, 0.8f);
        }

        static void Capture(Part p)
        {
            p.R = p.T.GetComponentsInChildren<MeshRenderer>();
            p.M = new Material[p.R.Length];
            for (int i = 0; i < p.R.Length; i++) p.M[i] = p.R[i].sharedMaterial;
        }

        /// <summary>A chance to set the health Build gave each part before the gun is allowed for (the kit's, by stage: RSG-T111).</summary>
        protected virtual void SetBudget() { }

        /// <summary>Make the model, filling <see cref="Parts"/> and <see cref="Core"/>.</summary>
        protected abstract void Build();

        /// <summary>The attack loop; runs until the core dies.</summary>
        protected abstract IEnumerator Fight();

        /// <summary>Per-frame animation (opening plates, sway...).</summary>
        protected virtual void Animate(float dt) { }

        protected virtual void OnPartDestroyed(Part p) { }

        protected Part AddPart(string name, Transform t, float angle, float half, int hp, Color color, float size = 1f, float radiusScale = 1f)
        {
            var p = new Part { Name = name, T = t, Angle = angle, Half = half, Hp = hp, Max = hp, Color = color, Size = size, RadiusScale = radiusScale };
            Parts.Add(p);
            return p;
        }

        protected virtual Vector3 PartPos(Part p) => Tunnel.Point(p.WorldAngle(Spin), CurrentZ + p.ZOffset, p.RadiusScale);
        /// <summary>Where the body is: dead centre, unless the boss moves about the tunnel (RSG-T111).</summary>
        protected virtual Vector3 BodyPos => new Vector3(0, 0, CurrentZ);
        protected Vector3 CentrePos => BodyPos;
        protected bool AnyPartAlive { get { foreach (Part p in Parts) if (p.Alive && p.Targetable) return true; return false; } }

        public void Tick(float dt)
        {
            switch (State)
            {
                case St.Intro:
                    introT += dt;
                    CurrentZ = Mathf.Lerp(Tunnel.FarZ - 5f, Z, Tunnel.EaseOut(introT / 2.8f));
                    if (introT >= 2.8f)
                    {
                        CurrentZ = Z;
                        State = St.Fight;
                        StartCoroutine(Fight());
                    }
                    break;
                case St.Fight:
                    FightTime += dt;
                    break;
            }
            Spin = Tunnel.Wrap(Spin + SpinSpeed * dt);
            transform.position = BodyPos;
            foreach (Part p in Parts)
            {
                if (p.T == null) continue;
                p.T.position = PartPos(p);
                p.T.rotation = Tunnel.FaceCentre(p.WorldAngle(Spin));
                TickFlash(p, dt);
            }
            if (Core != null) TickFlash(Core, dt);
            Animate(dt);
            beam.Tick(dt, G);
        }

        static void TickFlash(Part p, float dt)
        {
            if (p.Flash <= 0f) return;
            p.Flash -= dt;
            if (p.Flash <= 0f) for (int i = 0; i < p.R.Length; i++) if (p.R[i] != null) p.R[i].sharedMaterial = p.M[i];
        }

        static void StartFlash(Part p)
        {
            p.Flash = 0.05f;
            foreach (MeshRenderer r in p.R) if (r != null) r.sharedMaterial = Look.Flash;
        }

        /// <summary>
        /// A player shot's flight this frame, from depth prevZ to z: true when the boss stopped it. One plane just in front
        /// of the body for most bosses; the kit's answer at the depth of each weak point (RSG-T111).
        /// </summary>
        public virtual bool SweepShot(float angle, float prevZ, float z, int damage)
        {
            if (State == St.Done) return false;
            float plane = CurrentZ - 1.5f;
            return prevZ < plane && z >= plane && TakeShot(angle, damage, Tunnel.Point(angle, plane));
        }

        /// <summary>A player shot reached the boss's plane at this angle. Always stops the shot.</summary>
        public bool TakeShot(float angle, int damage, Vector3 at)
        {
            if (State != St.Fight) { Effects.I.Sparks(at, Color.white, 2); return true; }
            Part best = null;
            float bestD = float.MaxValue;
            foreach (Part p in Parts)
            {
                if (!p.Alive || !p.Targetable) continue;
                float d = Mathf.Abs(Tunnel.Delta(p.WorldAngle(Spin), angle));
                if (d < p.Half && d < bestD) { best = p; bestD = d; }
            }
            if (best != null) { Damage(best, damage, at); return true; }
            if (CoreOpen && Core != null && Core.Alive) { Damage(Core, damage, at); return true; }
            Effects.I.Sparks(at, new Color(0.7f, 0.8f, 1f), 2);
            AudioHub.I.Play(Sfx.Ping, 0.25f);
            return true;
        }

        protected void Damage(Part p, int damage, Vector3 at)
        {
            p.Hp -= damage;
            StartFlash(p);
            Effects.I.Sparks(at, p.Color, 3);
            AudioHub.I.Play(Sfx.Hit, 0.4f, p == Core ? 0.8f : 1f);
            if (p.Hp > 0) return;
            p.Alive = false;
            if (p == Core && SelfTest.Active) Debug.Log($"[StarGyre] boss down: {Title} in {FightTime:0.0}s, gun {G.Player.WeaponName}");
            Vector3 pos = p == Core ? CentrePos : PartPos(p);
            Effects.I.Burst(pos, p.Color, 2.6f * p.Size, 22);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.2f);
            Juice.I.Shake(0.4f);
            Juice.I.HitStop(0.06f);
            G.AddScore(p == Core ? 10000 : 1500, pos);
            if (p == Core)
            {
                StopAllCoroutines();
                beam.Stop();
                StartCoroutine(DeathSequence());
                return;
            }
            if (p.T != null) p.T.gameObject.SetActive(false);
            OnPartDestroyed(p);
        }

        /// <summary>For a boss whose end isn't an explosion (the Giant Mouth's swallow, RSG-T58).</summary>
        protected void MarkDying() => State = St.Dying;
        protected void Finish() => State = St.Done;

        protected virtual IEnumerator DeathSequence()
        {
            State = St.Dying;
            G.Shots.ClearEnemyShots();
            SpinSpeed *= 3f;
            float t = 0f;
            while (t < 2.4f)
            {
                Vector3 at = CentrePos + Random.insideUnitSphere * Tunnel.ConeRadius(CurrentZ) * 0.8f;
                Effects.I.Burst(at, Random.value < 0.5f ? Core.Color : Color.white, Random.Range(1.2f, 2.6f), 12);
                AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.7f, 1.1f));
                Juice.I.Shake(0.25f);
                float step = Random.Range(0.08f, 0.18f);
                t += step;
                yield return new WaitForSeconds(step);
            }
            Effects.I.Burst(CentrePos, Color.white, 6f, 48);
            Effects.I.Burst(CentrePos, Core.Color, 4.5f, 30);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(1f);
            Juice.I.Flash(Color.white, 0.8f);
            Juice.I.HitStop(0.15f);
            foreach (Transform c in transform) c.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.2f);
            State = St.Done;
        }

        public void Cleanup()
        {
            if (beam != null) Destroy(beam.gameObject);
            MeshKit.ReleaseOwned(gameObject);   // its arcs are built per boss
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- shared attack patterns

        protected bool PlayerReady => G.Player.Alive;

        protected IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
        }

        protected Part RandomLivePart()
        {
            var live = new List<Part>();
            foreach (Part p in Parts) if (p.Alive && p.Targetable) live.Add(p);
            return live.Count == 0 ? null : live[Random.Range(0, live.Count)];
        }

        /// <summary>Snipes the player's angle from a point, a few shots in a row.</summary>
        /// <param name="stop">Ends the burst early: a part shot away mid-burst stops firing (RSG-T75).</param>
        protected IEnumerator AimedBurst(System.Func<Vector3> from, int count, float interval, float speed, System.Func<bool> stop = null)
        {
            for (int i = 0; i < count; i++)
            {
                if (stop != null && stop()) yield break;
                if (PlayerReady) G.Shots.FireEnemy(from(), G.Player.Angle, speed, 1.1f);
                yield return Wait(interval);
            }
        }

        /// <summary>A ring of shots at the whole orbit, leaving one gap the player must reach.</summary>
        protected IEnumerator RingVolley(int count, float gapDeg, float speed, float? safeAngle = null)
        {
            float safe = safeAngle ?? Random.value * Tunnel.TwoPi;
            float gap = gapDeg * Mathf.Deg2Rad * 0.5f;
            Vector3 from = CentrePos;
            for (int i = 0; i < count; i++)
            {
                float a = safe + gap + (Tunnel.TwoPi - gap * 2f) * (i + 0.5f) / count;
                G.Shots.FireEnemy(from + Tunnel.Point(a, CurrentZ, 0.35f) - new Vector3(0, 0, CurrentZ), a, speed, 1.2f);
            }
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
            yield return Wait(0.2f);
        }

        /// <summary>A corkscrew of shots that forces sustained orbiting.</summary>
        protected IEnumerator SpiralStream(int shots, float stepRad, float interval, float speed, System.Func<Vector3> from = null)
        {
            float a = PlayerReady ? G.Player.Angle + Mathf.PI * 0.6f : Random.value * Tunnel.TwoPi;
            float dir = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < shots; i++)
            {
                Vector3 origin = from != null ? from() : CentrePos;
                G.Shots.FireEnemy(origin, a, speed, 1f);
                a += stepRad * dir;
                yield return Wait(interval);
            }
        }

        /// <summary>Telegraphs a radial beam, then sweeps it around the ring; touching it is death.</summary>
        protected IEnumerator SweepBeam(float startAngle, float speed, float telegraph, float duration, float halfWidth)
        {
            beam.Begin(startAngle, speed, telegraph, duration, halfWidth, () => CurrentZ);
            yield return Wait(telegraph + duration + 0.1f);
        }

        protected Transform NewNode(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }
    }

    /// <summary>The sweeping beam: a flickering warning line first, then a solid beam from the boss to past the ring.</summary>
    public sealed class BossBeam : MonoBehaviour
    {
        Transform body;
        MeshRenderer bodyR;
        float angle, speed, telegraph, duration, half, t;
        bool on;
        System.Func<float> bossZ;

        public static BossBeam Create(Transform parent)
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<BossBeam>();
            b.body = MeshKit.Make("Body", MeshKit.Box(Vector3.one), Look.Glow(Look.Danger, 1f), go.transform).transform;
            b.bodyR = b.body.GetComponent<MeshRenderer>();
            b.body.gameObject.SetActive(false);
            return b;
        }

        public void Begin(float startAngle, float sweepSpeed, float telegraphTime, float activeTime, float halfWidth, System.Func<float> z)
        {
            angle = startAngle; speed = sweepSpeed; telegraph = telegraphTime; duration = activeTime; half = halfWidth;
            bossZ = z;
            t = 0f;
            on = true;
            body.gameObject.SetActive(true);
            AudioHub.I.Play(Sfx.Warning, 0.4f, 1.6f);
        }

        public void Stop() { on = false; body.gameObject.SetActive(false); }

        public void Tick(float dt, Game game)
        {
            if (!on) return;
            t += dt;
            bool active = t >= telegraph;
            if (active) angle = Tunnel.Wrap(angle + speed * dt);
            if (t >= telegraph + duration) { Stop(); return; }

            float z = bossZ();
            Vector3 from = new Vector3(0, 0, z);
            Vector3 to = Tunnel.Ring(angle) * 1.45f;
            to.z = -0.5f;
            float width = active ? Mathf.Tan(half) * Tunnel.RingRadius * 1.1f : 0.08f;
            body.position = (from + to) * 0.5f;
            body.rotation = Quaternion.LookRotation(to - from, Vector3.forward) * Quaternion.identity;
            body.localScale = new Vector3(width, active ? 0.25f : 0.08f, (to - from).magnitude);
            // Face the flat side to the camera.
            body.rotation = Quaternion.LookRotation(to - from, new Vector3(0, 0, -1f));
            bool blink = !active && Mathf.Repeat(t * 10f, 1f) < 0.5f;
            bodyR.sharedMaterial = active ? Look.Glow(new Color(1f, 0.35f, 0.25f), 4f) : Look.Glow(Look.Danger, blink ? 2.5f : 0.6f);

            if (active)
            {
                PlayerShip ship = game.Player;
                if (ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < half) game.PlayerHit();
                if (Random.value < 0.4f) Effects.I.Sparks(Tunnel.Ring(angle) * 1.02f, new Color(1f, 0.5f, 0.3f), 1);
            }
        }
    }
}
