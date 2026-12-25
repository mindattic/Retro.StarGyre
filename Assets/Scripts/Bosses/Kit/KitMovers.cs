using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>The kit's attacks that move by themselves (RSG-T147). As in KitAttacks.cs, each call puts one in play and hands it
    /// back, and what is asked for is held to what a ship can answer.</summary>
    public abstract partial class KitBoss
    {
        const float ChaseMost = 3.2f;       // the ship flies at 4.6

        /// <summary>A roll dodges it, and shots kill it: it bends toward the ship at turn (radians a second), then whitens and holds its
        /// course for the last 0.45 s. from is the angle it leaves the boss at.</summary>
        protected Seeker Seek(float from, Color color, float speed = 11f, float turn = 2f, int hp = 3)
            => Put(Seeker.Create(G.HazardRoot, from, ThrowZ, ThrowSpeed(speed), Mathf.Clamp(turn, 0f, ChaseMost), Mathf.Max(1, hp), color));

        /// <summary>A roll jumps it: it lands on the ring well away from the ship and runs it down, slower than the ship flies and slow to turn
        /// about, then burns out.</summary>
        protected Hound Hound(Color color, float speed = 2.8f, float seconds = 5f, float warn = 1f)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            return Put(StarGyre.Hound.Create(G.HazardRoot, G.Player.Angle + side * 2.2f, ThrowZ, Mathf.Clamp(speed, 0.5f, ChaseMost), seconds, Mathf.Max(warn, CrossTime), color));
        }

        /// <summary>Solid: a tumbling lump thrown at an angle. With a rate it stays and rolls on round the ring for so many seconds before it
        /// falls away; hp above 0 lets shots break it, otherwise it stops them.</summary>
        protected Lump Hurl(float angle, Color color, float radius = 1.1f, float speed = 11f, float rate = 0f, float seconds = 2.5f, int hp = 0)
            => Put(Lump.Create(G.HazardRoot, BodyPos, angle, ThrowZ, ThrowSpeed(speed), Mathf.Clamp(radius, 0.4f, 2f), Mathf.Clamp(rate, -2.2f, 2.2f), rate == 0f ? 0f : seconds, hp, color));

        /// <summary>Small guards that circle in front of the boss. One at a time winks, and then fires at where the ship was when it winked.
        /// They go home after so many seconds; shots kill them, and they stop the shots they take.</summary>
        protected Minions Minions(int count, Color color, float seconds = 8f, float every = 1f, float rate = 0.7f, int hp = 4, float shotSpeed = 13f)
        {
            float z = Mathf.Max(8f, CurrentZ - 6f);
            return Put(StarGyre.Minions.Create(G.HazardRoot, G.Player.Angle, Mathf.Clamp(count, 1, 8), z, seconds, Mathf.Max(every, 0.5f), Mathf.Clamp(rate, -2f, 2f), Mathf.Max(1, hp), Mathf.Clamp(shotSpeed, 6f, z / GlanceTime), color));
        }

        /// <summary>Its young: enemies let out one by one from the body, each diving at a place near the ship.</summary>
        protected IEnumerator Brood(EnemyKind kind, int count, float every = 0.6f, float spread = 0.6f)
        {
            for (int i = 0; i < count; i++)
            {
                if (PlayerReady) G.SpawnDiver(kind, BodyPos + new Vector3(0f, 0f, -2f), G.Player.Angle + Random.Range(-spread, spread));
                yield return Wait(Mathf.Max(every, 0.35f));
            }
        }

        /// <summary>A roll dodges the blast: charges stuck outside the ring that do nothing until their fuses end, then blow in the order given,
        /// every seconds apart. Where one has blown is safe again.</summary>
        protected Charges PlantCharges(float half, Color color, float fuse = 1.6f, float every = 0.5f, params float[] angles)
        {
            if (angles.Length == 0) angles = new[] { G.Player.Angle };
            return Put(Charges.Create(G.HazardRoot, BodyPos, (float[])angles.Clone(), Mathf.Clamp(half, 0.1f, 0.6f), Mathf.Max(fuse, CrossTime), Mathf.Max(every, 0.35f), color));
        }

        /// <summary>Harmless alone: the ring tilts, and the ship slides to its low side, fastest from halfway up. Always slower than it can fly.
        /// Move <see cref="Tilt.Low"/> to rock it.</summary>
        protected Tilt Lean(float low, float rate, float seconds, Color color) => Put(Tilt.Create(G.HazardRoot, low, Mathf.Clamp(rate, 0f, 2.4f), seconds, color));
    }

    /// <summary>One thing with a place and a course (RSG-T147). Where it will be is one question, <see cref="At"/>, so its
    /// warning to the autopilot follows its flight.</summary>
    public abstract class Mover : Hazard
    {
        protected float Angle, Z, Age, Reach = 1.1f;

        /// <summary>Its angle and depth this many seconds from now, if it holds its course; false when it can hurt nobody then.</summary>
        protected abstract bool At(float ahead, out float angle, out float z);

        protected static T New<T>(Transform parent, string name, float pitch) where T : Mover
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            AudioHub.I.Play(Sfx.Warning, 0.35f, pitch);
            return go.AddComponent<T>();
        }

        protected bool Meets(PlayerShip ship) => ship.Alive && Vector3.Distance(transform.position, ship.Position) < Reach;

        public override bool Threatens(float angle, float within)
        {
            float wide = (Reach + 0.15f) / Tunnel.RingRadius;
            for (float s = 0f; s <= within; s += 0.05f)
                if (At(s, out float a, out float z) && Mathf.Abs(z) < Reach && Mathf.Abs(Tunnel.Delta(a, angle)) < wide) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;

        protected virtual void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>A ribbon through where a thing has been, narrowing to nothing at its far end.</summary>
    public sealed class Tail
    {
        const int Most = 22;
        readonly Transform t;
        readonly Mesh mesh = new Mesh { name = "tail" };
        readonly List<Vector3> been = new List<Vector3>(), v = new List<Vector3>();
        readonly List<int> tri = new List<int>();
        readonly float wide;
        float due;

        public Tail(Transform on, Color color, float wide)
        {
            this.wide = wide;
            mesh.MarkDynamic();
            t = MeshKit.Child(on, "Tail", mesh, Look.Glow(color, 1.8f), Vector3.zero, Vector3.zero).transform;
        }

        public void Tick(Vector3 at, float dt)
        {
            t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);     // it is drawn in the world, not on the thing
            due -= dt;
            if (been.Count == 0 || due <= 0f) { due = 0.02f; been.Insert(0, at); if (been.Count > Most) been.RemoveAt(Most); }
            else been[0] = at;
            v.Clear(); tri.Clear();
            var eye = new Vector3(0f, 0f, Tunnel.CameraZ);
            for (int i = 0; i < been.Count; i++)
            {
                Vector3 way = been[Mathf.Max(0, i - 1)] - been[Mathf.Min(been.Count - 1, i + 1)];
                Vector3 side = Vector3.Cross(way, been[i] - eye).normalized * (wide * (1f - i / (float)Mathf.Max(1, been.Count - 1)));
                v.Add(been[i] - side); v.Add(been[i] + side);
                if (i == 0) continue;
                int n = i * 2 - 2;
                tri.AddRange(new[] { n, n + 1, n + 3, n, n + 3, n + 2, n, n + 3, n + 1, n, n + 2, n + 3 });
            }
            mesh.Clear();
            mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
        }
    }

    /// <summary>A shot that bends after the ship, then locks (RSG-T147).</summary>
    public sealed class Seeker : Mover
    {
        const float LockTime = 0.45f;
        float speed, turn;
        int hp;
        bool locked;
        Color color;
        Transform dart;
        Tail tail;

        public static Seeker Create(Transform parent, float angle, float z, float speed, float turn, int hp, Color color)
        {
            Seeker s = New<Seeker>(parent, "Seeker", 1.8f);
            s.Angle = Tunnel.Wrap(angle); s.Z = z; s.speed = speed; s.turn = turn; s.hp = hp; s.color = color;
            s.dart = MeshKit.Child(s.transform, "Dart", MeshKit.Octa(0.34f, 0.34f, 0.8f), Look.Glow(color, 2.4f), Vector3.zero, Vector3.zero).transform;
            MeshKit.Child(s.transform, "Halo", Look.HaloCard, Look.Halo(color, 1f), new Vector3(0f, 0f, 0.4f), Vector3.zero, 2.6f);
            s.tail = new Tail(s.transform, color, 0.22f);
            s.Place();
            return s;
        }

        void Place() => transform.position = Tunnel.Point(Angle, Z, Tunnel.EaseOut(0.15f + Age / 0.4f));      // out of the body, onto the cone

        public override void Tick(float dt, Game game)
        {
            Age += dt;
            Z -= speed * dt;
            if (!locked && Z <= speed * LockTime)
            {
                locked = true;
                dart.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Color.white, 3f);
                AudioHub.I.Play(Sfx.Ping, 0.5f, 1.6f);
            }
            if (!locked && game.Player.Alive) Angle = Tunnel.Wrap(Angle + Mathf.Clamp(Tunnel.Delta(Angle, game.Player.Angle), -turn * dt, turn * dt));
            Vector3 was = transform.position;
            Place();
            Vector3 way = transform.position - was;
            if (way.sqrMagnitude > 1e-6f) dart.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, Age * 500f);
            dart.localScale = locked ? new Vector3(1f, 1f, 1.5f) : Vector3.one * (1f + 0.15f * Mathf.Sin(Age * 25f));
            tail.Tick(transform.position, dt);
            if (Age > 0.4f && StarGyre.Solid.Stops(was + Vector3.back * (Fixture.WorldPace * dt), transform.position, transform, out Vector3 struck, out Vector3 face, out Transform on))
            {
                StarGyre.Solid.Struck(struck, face, on, color, 1.4f);
                Remove();
                return;
            }
            if (Meets(game.Player)) game.PlayerHit();
            if (Z < -9f) Remove();
        }

        // Until it locks it is aimed wherever the ship is, so there is no place to be warned of.
        protected override bool At(float ahead, out float angle, out float z) { angle = Angle; z = Z - speed * ahead; return locked; }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (Z < 0.6f || Tunnel.SegmentDistance(a, b, transform.position) > 0.95f) return false;
            hp -= damage;
            Effects.I.Sparks(transform.position, color, 2);
            if (hp > 0) { AudioHub.I.Play(Sfx.Hit, 0.4f, 1.5f); return true; }
            Effects.I.Burst(transform.position, color, 1f, 10, false);
            AudioHub.I.Play(Sfx.Boom, 0.5f, 1.4f);
            game.AddScore(100, transform.position);
            Remove();
            return true;
        }
    }

    /// <summary>A thing of fire that runs round the ring after the ship, and burns out (RSG-T147).</summary>
    public sealed class Hound : Mover
    {
        const float Turnabout = 7f, Fade = 0.5f;
        float fromZ, speed, seconds, warn, vel;
        Color color;
        Transform body;
        Tail tail;

        public static Hound Create(Transform parent, float angle, float z, float speed, float seconds, float warn, Color color)
        {
            Hound h = New<Hound>(parent, "Hound", 0.7f);
            h.Angle = Tunnel.Wrap(angle); h.Z = h.fromZ = z; h.speed = speed; h.seconds = seconds; h.warn = warn; h.color = color; h.Reach = 1.15f;
            h.body = new GameObject("Body").transform;
            h.body.SetParent(h.transform, false);
            // Runs along its own +x: a wedge of a head, a lean back, two ears laid flat, two eyes.
            MeshKit.Child(h.body, "Back", MeshKit.Octa(0.95f, 0.38f, 0.42f), Look.Glow(color, 1.5f), new Vector3(-0.35f, 0f, 0f), Vector3.zero);
            MeshKit.Child(h.body, "Head", MeshKit.Octa(0.6f, 0.34f, 0.34f), Look.Lit(color * 0.4f, 0.3f), new Vector3(0.55f, 0.02f, -0.15f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(h.body, "Ear", MeshKit.Pyramid(4, 0.12f, 0.6f), Look.Glow(color, 2.2f), new Vector3(0.25f, 0.24f * s, -0.3f), new Vector3(0f, 0f, 90f - 25f * s));
                MeshKit.Child(h.body, "Eye", MeshKit.Octa(0.13f, 0.08f, 0.1f), Look.Glow(Color.white, 3f), new Vector3(0.75f, 0.13f * s, -0.4f), Vector3.zero);
            }
            h.tail = new Tail(h.transform, color, 0.38f);
            h.Place();
            return h;
        }

        void Place()
        {
            transform.position = Tunnel.Point(Angle, Z);
            body.rotation = Quaternion.Euler(0f, 0f, Angle * Mathf.Rad2Deg + (vel < 0f ? -90f : 90f));
        }

        public override void Tick(float dt, Game game)
        {
            Age += dt;
            float left = warn + seconds - Age, k = Mathf.Clamp01(Age / warn);
            Z = fromZ * (1f - k * k);
            if (Age > warn && left > 0f)
            {
                float d = game.Player.Alive ? Tunnel.Delta(Angle, game.Player.Angle) : vel;
                vel = Mathf.MoveTowards(vel, Mathf.Sign(d) * speed, Turnabout * dt);
            }
            else if (left <= 0f) vel = Mathf.MoveTowards(vel, 0f, 5f * dt);
            Angle = Tunnel.Wrap(Angle + vel * dt);
            Place();
            float size = left > 0f ? 1f + 0.08f * Mathf.Sin(Age * 22f) : Mathf.Max(0.01f, 1f + left / Fade);
            body.localScale = Vector3.one * (1.1f * size);
            tail.Tick(transform.position, dt);
            if (Random.value < 0.5f) Effects.I.Sparks(transform.position, color, 1);
            if (left > 0f && Meets(game.Player)) game.PlayerHit();
            if (left > -Fade) return;
            Effects.I.Burst(transform.position, color, 0.8f, 8, false);
            AudioHub.I.Play(Sfx.Hit, 0.4f, 0.6f);
            Remove();
        }

        /// <summary>It follows, so only the next stretch of its run is worth keeping out of.</summary>
        protected override bool At(float ahead, out float angle, out float z)
        {
            float t = Age + ahead;
            angle = Angle + vel * ahead; z = t >= warn ? 0f : fromZ * (1f - t * t / (warn * warn));
            return t < warn + seconds && (Age < warn || ahead < 0.45f);
        }
    }

    /// <summary>A solid tumbling lump, which may stay and roll on round the ring (RSG-T147).</summary>
    public sealed class Lump : Mover
    {
        float speed, radius, rate, roll, from, fromOut, startZ;
        int hp;
        Color color;
        Vector3 spin;
        Transform model;
        MeshRenderer mark;

        public static Lump Create(Transform parent, Vector3 body, float angle, float z, float speed, float radius, float rate, float roll, int hp, Color color)
        {
            Lump l = New<Lump>(parent, "Lump", 0.8f);
            l.Angle = Tunnel.Wrap(angle); l.Z = l.startZ = z; l.speed = speed; l.radius = radius; l.rate = rate; l.roll = roll; l.hp = hp; l.color = color; l.Reach = radius + 0.45f;
            l.from = Tunnel.AngleOf(body);
            l.fromOut = new Vector2(body.x, body.y).magnitude;
            l.spin = Random.onUnitSphere * 260f;
            l.model = MeshKit.Child(l.transform, "Lump", MeshKit.Ico(radius, 1, 0.22f, Random.Range(0, 6)), Look.Lit(color * 0.6f, 0.12f), Vector3.zero, Random.rotation.eulerAngles).transform;
            for (int i = 0; i < 5; i++)
            {
                Vector3 d = Random.onUnitSphere;
                MeshKit.Child(l.model, "Vein", MeshKit.Octa(radius * 0.16f, radius * 0.16f, radius * 0.4f), Look.Glow(hp > 0 ? Color.white : color, 2.2f), d * radius * 0.85f, Quaternion.LookRotation(d).eulerAngles);
            }
            float half = l.Reach / Tunnel.RingRadius;
            l.mark = MeshKit.Child(l.transform, "Mark", MeshKit.Arc(0.95f, 1.05f, -half, half * 2f, 4, 0.02f), Signals.Marking, Vector3.zero, Vector3.zero, Tunnel.RingRadius).GetComponent<MeshRenderer>();
            l.Place();
            return l;
        }

        void Place()
        {
            // Out of the body, onto the cone, over the first third of the throw.
            float k = Tunnel.EaseOut((startZ - Z) / (startZ * 0.35f));
            transform.position = Vector3.Lerp(new Vector3(Mathf.Cos(from) * fromOut, Mathf.Sin(from) * fromOut, Z), Tunnel.Point(Angle, Z), k);
            mark.transform.SetPositionAndRotation(new Vector3(0f, 0f, 0.4f), Quaternion.Euler(0f, 0f, Angle * Mathf.Rad2Deg));
            mark.enabled = Z > 1f && Mathf.Repeat(Age * Mathf.Lerp(12f, 4f, Z / startZ), 1f) < 0.55f;
        }

        public override void Tick(float dt, Game game)
        {
            Age += dt;
            bool rolling = Z <= 0f && roll > 0f;
            if (rolling)
            {
                roll -= dt;
                Angle = Tunnel.Wrap(Angle + rate * dt);
                if (Random.value < 0.4f) Effects.I.Sparks(transform.position + (Vector3)Random.insideUnitCircle * radius, color, 1);
            }
            else
            {
                bool above = Z > 0f;
                Z -= speed * dt;
                if (above && Z <= 0f)
                {
                    if (roll > 0f) Z = 0f;
                    AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f);
                    Juice.I.Shake(0.2f);
                }
            }
            Place();
            if (rolling) model.Rotate(0f, 0f, -rate * Tunnel.RingRadius / radius * Mathf.Rad2Deg * dt, Space.World);
            else model.Rotate(spin * dt, Space.World);
            if (Meets(game.Player)) game.PlayerCrash();
            if (Z < -12f) Remove();
        }

        protected override bool At(float ahead, out float angle, out float z)
        {
            float lands = Mathf.Max(0f, Z) / speed, rolled = Mathf.Clamp(ahead - lands, 0f, Mathf.Max(0f, roll));
            angle = Angle + rate * rolled;
            z = Z - speed * (ahead - rolled);
            return true;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (Z < 0f || Tunnel.SegmentDistance(a, b, transform.position) > radius + 0.15f) return false;
            Effects.I.Sparks(Vector3.Lerp(a, b, 0.5f), color, 2);
            if (hp <= 0) { AudioHub.I.Play(Sfx.Ping, 0.25f); return true; }
            hp -= damage;
            AudioHub.I.Play(Sfx.Hit, 0.4f, 0.8f);
            if (hp > 0) return true;
            Effects.I.Debris(transform.position, color, 10, radius);
            Effects.I.Burst(transform.position, color, radius * 1.4f, 14, false);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.9f);
            game.AddScore(200, transform.position);
            Remove();
            return true;
        }
    }

    /// <summary>Small guards circling at depth (RSG-T147): one winks, then fires; each can be shot. It is over when the last has gone.</summary>
    public sealed class Minions : Hazard
    {
        const float Wink = 0.7f, Out = 0.6f, Radius = 0.62f;
        sealed class One { public float Angle; public int Hp; public Transform T, Eye; }

        readonly List<One> all = new List<One>();
        readonly List<(float Angle, float When)> shots = new List<(float, float)>();
        float z, seconds, every, rate, speed, age, next, winkAt, aim;
        One winker;
        Color color;

        public static Minions Create(Transform parent, float first, int count, float z, float seconds, float every, float rate, int hp, float speed, Color color)
        {
            var go = new GameObject("Minions");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<Minions>();
            m.z = z; m.seconds = seconds; m.every = every; m.rate = rate; m.speed = speed; m.color = color; m.next = Out + 0.3f;
            for (int i = 0; i < count; i++)
            {
                var o = new One { Angle = first + (i + 0.5f) * Tunnel.TwoPi / count, Hp = hp, T = new GameObject("Minion").transform };
                o.T.SetParent(go.transform, false);
                MeshKit.Child(o.T, "Shell", MeshKit.Ico(0.52f, 0), Look.Lit(color * 0.55f, 0.15f), Vector3.zero, new Vector3(20f, 30f, 0f));
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(o.T, "Wing", MeshKit.Pyramid(4, 0.16f, 0.75f), Look.Glow(color, 1.6f), new Vector3(0.42f * s, 0f, 0f), new Vector3(0f, 0f, -90f * s));
                o.Eye = MeshKit.Child(o.T, "Eye", MeshKit.Octa(0.26f, 0.26f, 0.2f), Look.Glow(Color.white, 2.8f), new Vector3(0f, 0f, -0.5f), Vector3.zero).transform;
                m.all.Add(o);
            }
            m.Pose();
            AudioHub.I.Play(Sfx.Warning, 0.35f, 1.4f);
            return m;
        }

        void Pose()
        {
            float k = Tunnel.EaseInOut(Mathf.Min(age, seconds + Out - age) / Out);      // out of the body, and home to it
            foreach (One o in all)
            {
                o.T.localPosition = Tunnel.Point(o.Angle, Mathf.Lerp(z + 5f, z, k), k);
                o.T.localRotation = Quaternion.Euler(0f, 0f, o.Angle * Mathf.Rad2Deg + 90f + 12f * Mathf.Sin(age * 5f + o.Angle));
                o.T.localScale = Vector3.one * Mathf.Max(0.05f, k);
                float w = o == winker ? (age - winkAt) / Wink : 0f;
                // The wink: the lid shuts, then the eye swells until it fires.
                o.Eye.localScale = w <= 0f ? Vector3.one * 0.8f : w < 0.25f ? new Vector3(1f, 0.1f, 1f) : Vector3.one * Mathf.Lerp(0.8f, 2.4f, (w - 0.25f) / 0.75f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            foreach (One o in all) o.Angle = Tunnel.Wrap(o.Angle + rate * dt);
            shots.RemoveAll(s => s.When < age - 0.15f);
            if (winker == null && age >= next && age < seconds - Wink && all.Count > 0 && game.Player.Alive)
            {
                winker = all[Random.Range(0, all.Count)];
                winkAt = age; aim = game.Player.Angle; next = age + Mathf.Max(every, Wink + 0.05f);
                AudioHub.I.Play(Sfx.Ping, 0.4f, 1.9f);
            }
            if (winker != null && age >= winkAt + Wink)
            {
                game.Shots.FireEnemy(winker.T.position, aim, speed);
                shots.Add((aim, age + Flight(winker)));
                winker = null;
            }
            Pose();
            if (age >= seconds + Out && all.Count > 0) { foreach (One o in all) Destroy(o.T.gameObject); all.Clear(); }
            if (all.Count == 0 && shots.Count == 0) Remove();       // it outlives them until their last shot has landed, to go on warning of it
        }

        float Flight(One o) => Vector3.Distance(o.T.position, Tunnel.Ring(aim)) / speed;

        public override bool Threatens(float angle, float within)
        {
            const float Wide = 0.14f;
            foreach (var s in shots) if (s.When < age + within && Mathf.Abs(Tunnel.Delta(s.Angle, angle)) < Wide) return true;
            return winker != null && winkAt + Wink + Flight(winker) < age + within && Mathf.Abs(Tunnel.Delta(aim, angle)) < Wide;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (One o in all)
            {
                Vector3 at = o.T.position;
                if (Tunnel.SegmentDistance(a, b, at) > Radius + 0.15f) continue;
                o.Hp -= damage;
                Effects.I.Sparks(at, color, 2);
                AudioHub.I.Play(Sfx.Hit, 0.4f, 1.4f);
                if (o.Hp > 0) return true;
                Effects.I.Burst(at, color, 1.1f, 12, false);
                AudioHub.I.Play(Sfx.Boom, 0.5f, 1.3f);
                game.AddScore(150, at);
                if (winker == o) winker = null;     // shot before it could fire
                Destroy(o.T.gameObject);
                all.Remove(o);
                return true;
            }
            return false;
        }
    }

    /// <summary>Charges on fuses, just outside the ring, that blow one after another (RSG-T147).</summary>
    public sealed class Charges : Standing
    {
        const float Blast = 0.22f, Fly = 0.5f;
        sealed class One { public Transform T, Lamp, Fire; public MeshRenderer Mark; public bool Blown; }

        readonly List<One> all = new List<One>();
        float[] angles;
        float half, every;
        Vector3 from;
        Color color;

        public static Charges Create(Transform parent, Vector3 from, float[] angles, float half, float fuse, float every, Color color)
        {
            Charges c = New<Charges>(parent, "Charges", fuse, (angles.Length - 1) * every + Blast, false);
            c.angles = angles; c.half = half; c.every = every; c.from = from; c.color = color;
            foreach (float a in angles)
            {
                var o = new One { T = new GameObject("Charge").transform };
                o.T.SetParent(c.transform, false);
                o.T.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                MeshKit.Child(o.T, "Case", MeshKit.Prism(6, 0.55f, 0.5f), Look.Lit(new Color(0.22f, 0.23f, 0.27f), 0.1f), Vector3.zero, Vector3.zero);
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(o.T, "Claw", MeshKit.Pyramid(4, 0.13f, 0.6f), Look.Lit(color * 0.6f, 0.2f), new Vector3(-0.25f, 0.45f * s, 0f), new Vector3(0f, 0f, 90f));
                o.Lamp = MeshKit.Child(o.T, "Lamp", MeshKit.Octa(0.3f, 0.3f, 0.25f), Look.Glow(color, 2.8f), new Vector3(0f, 0f, -0.35f), Vector3.zero).transform;
                o.Mark = Mark(c.transform, a, half);
                // The blast: a many-pointed flash as wide as the danger.
                o.Fire = MeshKit.Child(c.transform, "Fire", MeshKit.Star(9, 1f, 0.5f, 0.3f), Look.Glow(Color.Lerp(color, Color.white, 0.4f), 2.4f), Tunnel.Ring(a), Vector3.zero).transform;
                c.all.Add(o);
            }
            c.Draw(0f);
            return c;
        }

        float When(int i) => WarnTime + i * every;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (p.magnitude < 0.55f) return false;
            float a = Mathf.Atan2(p.y, p.x);
            for (int i = 0; i < angles.Length; i++)
                if (at >= When(i) && at < When(i) + Blast && Mathf.Abs(Tunnel.Delta(angles[i], a)) < half + hull) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < all.Count; i++)
            {
                One o = all[i];
                float left = When(i) - Age, burn = -left / Blast;
                o.T.gameObject.SetActive(left > 0f);
                o.T.localPosition = Vector3.Lerp(from, Tunnel.Ring(angles[i]) * 1.17f, Tunnel.EaseOut(Age / Fly));
                // Each fuse is its own: slow, then frantic, so the order can be read.
                bool blink = Mathf.Repeat(Age * (left < 0.6f ? 11f : left < 1.2f ? 5f : 2f), 1f) < 0.5f;
                o.Lamp.localScale = Vector3.one * (blink ? 1.4f : 0.5f);
                o.Mark.enabled = left > 0f && left < 0.9f && blink;
                o.Fire.gameObject.SetActive(burn >= 0f && burn < 1.6f);
                o.Fire.localScale = Vector3.one * (Mathf.Sin(half) * Tunnel.RingRadius * (burn < 1f ? Tunnel.EaseOut(0.4f + burn) : Mathf.Max(0.02f, 1f - (burn - 1f) / 0.6f)));
                o.Fire.Rotate(0f, 0f, 500f * dt);
                if (left > 0f || o.Blown) continue;
                o.Blown = true;
                Effects.I.Burst(Tunnel.Ring(angles[i]), color, 1.8f, 16, false);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.8f + 0.06f * i);
                Juice.I.Shake(0.25f);
            }
        }
    }

    /// <summary>The ring tilts (RSG-T147): the ship slides to its low side, and grit streams down that way outside the ring. It never
    /// kills by itself.</summary>
    public sealed class Tilt : Hazard
    {
        const int Grit = 16;
        /// <summary>The low side. Move it smoothly to rock the ring.</summary>
        public float Low;

        readonly float[] at = new float[Grit];      // how far round from the low side, either way
        readonly MeshRenderer[] bits = new MeshRenderer[Grit];
        float rate, seconds, t;
        Color color;

        public static Tilt Create(Transform parent, float low, float rate, float seconds, Color color)
        {
            var go = new GameObject("Tilt");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Tilt>();
            p.Low = low; p.rate = rate; p.seconds = seconds; p.color = color;
            for (int i = 0; i < Grit; i++)
            {
                p.at[i] = Random.Range(0.1f, 3f) * (i % 2 == 0 ? 1f : -1f);
                p.bits[i] = MeshKit.Child(go.transform, "Grit", MeshKit.Octa(0.45f, 0.13f, 0.13f), Look.Glow(color, 1.8f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            }
            p.Lay(0f, 0f);
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.4f);
            return p;
        }

        void Lay(float strength, float dt)
        {
            for (int i = 0; i < Grit; i++)
            {
                float d = Mathf.Abs(at[i]) - (0.6f + 2.4f * Mathf.Sin(Mathf.Abs(at[i]))) * strength * dt;
                if (d < 0.12f) d = Random.Range(2.5f, 3f);
                at[i] = d * Mathf.Sign(at[i]);
                float a = Low + at[i], b = strength * Mathf.Clamp01((d - 0.12f) / 0.3f) * Mathf.Clamp01((3f - d) / 0.4f);
                Transform bit = bits[i].transform;
                bit.localPosition = Tunnel.Ring(a) * (1.12f + 0.03f * (i % 4));
                bit.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                bit.localScale = new Vector3(0.6f + Mathf.Sin(d), 1f, 1f);
                bits[i].enabled = b > 0.02f;
                Look.Fade(bits[i], color * 1.8f, Color.black, b);
            }
        }

        public override void Tick(float dt, Game game)
        {
            t += dt;
            float strength = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((seconds - t) / 0.8f);
            Lay(strength, dt);
            // Nothing at the bottom or the very top, most halfway up.
            game.Player.Drift(rate * Mathf.Sin(Tunnel.Delta(game.Player.Angle, Low)) * strength, dt);
            if (t >= seconds) Remove();
        }

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game) => false;
    }
}
