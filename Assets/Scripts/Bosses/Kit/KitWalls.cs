using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Something a boss puts on the ring itself (RSG-T113): it shows itself for its warning time, is deadly for its hold, and
    /// leaves. Where it is deadly is one question of place and time, <see cref="Covers"/>, so what kills the ship and what
    /// the autopilot is told can't disagree. Solid ones crash a rolling ship too; the rest a roll goes through.
    /// Places are across the tunnel, in units of the ring's radius.
    /// </summary>
    public abstract class Standing : Hazard
    {
        protected const float Leave = 0.4f;
        protected float Age, WarnTime, Hold;
        protected bool IsSolid;
        /// <summary>When it can first hurt; before this it is only a warning.</summary>
        protected virtual float LiveFrom => WarnTime;
        protected float LiveTo => WarnTime + Hold;
        protected bool Live => Age >= LiveFrom && Age < LiveTo;
        /// <summary>0 to 1 through the warning, and through the leaving.</summary>
        protected float Warned01 => Mathf.Clamp01(Age / Mathf.Max(0.01f, WarnTime));
        protected float Left01 => Mathf.Clamp01((Age - LiveTo) / Leave);
        /// <summary>The warning blink: faster and faster.</summary>
        protected bool Blink => Mathf.Repeat(Age * Mathf.Lerp(4f, 12f, Warned01), 1f) < 0.55f;

        /// <summary>Is a hull this wide, here, touching it at this moment of its life?</summary>
        protected abstract bool Covers(Vector2 p, float hull, float at);
        protected abstract void Draw(float dt);
        protected virtual void OnStrike() { }

        bool struck;

        protected static T New<T>(Transform parent, string name, float warn, float hold, bool solid) where T : Standing
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<T>();
            h.WarnTime = warn; h.Hold = hold; h.IsSolid = solid;
            AudioHub.I.Play(Sfx.Warning, 0.35f, solid ? 0.9f : 1.6f);
            return h;
        }

        public override void Tick(float dt, Game game)
        {
            Age += dt;
            if (!struck && Age >= WarnTime) { struck = true; OnStrike(); }
            Draw(dt);
            PlayerShip ship = game.Player;
            if (Live && ship.Alive)
            {
                Vector2 p = (Vector2)ship.Position / Tunnel.RingRadius;
                if (Covers(p, IsSolid ? HullHalf / Tunnel.RingRadius : 0.01f, Age)) { if (IsSolid) game.PlayerCrash(); else game.PlayerHit(); }
            }
            if (Age >= LiveTo + Leave) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            // A solid one is still in the way for a moment after it lets go, while the last of it flies past.
            float from = Mathf.Max(Age, LiveFrom), to = Mathf.Min(Age + within, LiveTo + (IsSolid ? Leave * 0.5f : 0f));
            if (from > to) return false;
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            int steps = Mathf.Clamp(Mathf.CeilToInt((to - from) / 0.08f), 1, 24);
            for (int i = 0; i <= steps; i++) if (Covers(p, IsSolid ? HullHalf / Tunnel.RingRadius + 0.02f : 0.04f, Mathf.Lerp(from, to, i / (float)steps))) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;

        protected virtual void OnDestroy() => MeshKit.ReleaseOwned(gameObject);

        /// <summary>A solid thing's place while it comes up out of the deep, stands, and flies on past the camera: it is level
        /// with the ring at the very moment it starts to kill.</summary>
        protected void Carry(Transform model, float fromZ)
        {
            float k = Warned01, z = Left01 > 0f ? -14f * Left01 * Left01 : fromZ * (1f - k * k);
            model.localPosition = new Vector3(0f, 0f, z);
            model.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z));
        }

        /// <summary>A flickering patch of the ring: something is coming down here.</summary>
        protected static MeshRenderer Mark(Transform on, float angle, float half)
            => MeshKit.Child(on, "Mark", MeshKit.Arc(0.95f, 1.05f, -half, half * 2f, Mathf.Max(2, Mathf.CeilToInt(half * 8f)), 0.02f), Signals.Marking,
                new Vector3(0f, 0f, 0.4f), new Vector3(0f, 0f, angle * Mathf.Rad2Deg), Tunnel.RingRadius).GetComponent<MeshRenderer>();
    }

    /// <summary>Solid walls standing on the ring, each a slice of it: spokes, a cell, jaws that meet, an iris that shuts (RSG-T113).</summary>
    public sealed class RingWalls : Standing
    {
        sealed class Wall { public float From, Half, Rate; public int Hp; public Transform T; public MeshRenderer Mark; }

        const float IrisOpen = 2f;
        readonly List<Wall> walls = new List<Wall>();
        float inner, outer, fromZ, moveFor;
        bool iris;
        Color color;
        Transform model;

        /// <summary>moveFor: how long after they land the walls keep moving. iris: they close in from outside instead of coming up from the deep.</summary>
        public static RingWalls Create(Transform parent, float fromZ, float inner, float outer, float warn, float hold, float moveFor, bool iris, Color color)
        {
            RingWalls w = New<RingWalls>(parent, iris ? "Iris" : "Ring Walls", warn, hold, true);
            w.fromZ = fromZ; w.inner = inner; w.outer = outer; w.moveFor = moveFor; w.iris = iris; w.color = color;
            w.model = new GameObject("Model").transform;
            w.model.SetParent(w.transform, false);
            return w;
        }

        /// <summary>hp above 0: shots fired from close beside it break it.</summary>
        public RingWalls Add(float angle, float half, float rate = 0f, int hp = 0)
        {
            var w = new Wall { From = Tunnel.Wrap(angle), Half = half, Rate = rate, Hp = hp };
            w.T = new GameObject("Wall").transform;
            w.T.SetParent(model, false);
            int segs = Mathf.Max(1, Mathf.CeilToInt(half * 14f));
            // Deep toward the camera, as tall as a rolling ship flies: it looks as unjumpable as it is.
            MeshKit.Child(w.T, "Stone", MeshKit.Arc(inner, outer, -half, half * 2f, segs, 0.34f), Look.Lit(color * 0.45f, 0.2f), new Vector3(0f, 0f, -0.12f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = half * s;
                Vector3 mid = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (inner + outer) * 0.5f + new Vector3(0f, 0f, -0.3f);
                MeshKit.Child(w.T, "Edge", MeshKit.Box(Vector3.one), Look.Glow(color, 2.4f), mid, new Vector3(0f, 0f, a * Mathf.Rad2Deg)).transform.localScale = new Vector3(outer - inner, 0.022f, 0.04f);
            }
            MeshKit.Child(w.T, "Lip", MeshKit.Arc(inner - 0.02f, inner + 0.02f, -half, half * 2f, segs, 0.05f), Look.Glow(hp > 0 ? Color.white : color, 2f), new Vector3(0f, 0f, -0.3f), Vector3.zero);
            if (!iris) w.Mark = Mark(transform, w.From, half);
            walls.Add(w);
            Draw(0f);
            return this;
        }

        protected override float LiveFrom => iris ? 0f : WarnTime;      // an iris is solid all the way in

        float AngleAt(Wall w, float at) => w.From + w.Rate * Mathf.Clamp(at - WarnTime, 0f, moveFor);
        float ScaleAt(float at) => !iris ? 1f : 1f + IrisOpen * (at <= LiveTo ? 1f - Tunnel.EaseInOut(at / WarnTime) : Mathf.Pow((at - LiveTo) / Leave, 2f));

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, s = ScaleAt(at);
            if (r < inner * s - hull || r > outer * s + hull) return false;
            if (r < hull && inner * s < hull) return walls.Count > 0;      // where spokes with no hole meet, no angle is clear
            float a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            foreach (Wall w in walls) if (Mathf.Abs(Tunnel.Delta(AngleAt(w, at), a)) < w.Half + wide) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            if (iris) model.localScale = Vector3.one * Tunnel.RingRadius * ScaleAt(Age);
            else Carry(model, fromZ);
            foreach (Wall w in walls)
            {
                w.T.localRotation = Quaternion.Euler(0f, 0f, AngleAt(w, Age) * Mathf.Rad2Deg);
                if (w.Mark != null) w.Mark.enabled = Age < WarnTime && Blink;
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.8f, 0.45f); Juice.I.Shake(0.25f); }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Live || iris || prevZ > 1.5f) return false;
            foreach (Wall w in walls)
            {
                float at = AngleAt(w, Age);
                if (w.Hp <= 0 || Mathf.Abs(Tunnel.Delta(at, angle)) > w.Half + 0.22f) continue;
                w.Hp -= damage;
                Vector3 where = Tunnel.Ring(at);
                Effects.I.Sparks(where, color, 2);
                AudioHub.I.Play(Sfx.Hit, 0.4f, 1.3f);
                if (w.Hp > 0) return true;
                Effects.I.Debris(where, color, 8, 1.2f);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 1.3f);
                MeshKit.ReleaseOwned(w.T.gameObject);
                Destroy(w.T.gameObject);
                walls.Remove(w);
                return true;
            }
            return false;
        }
    }

    /// <summary>A girder laid straight across the ring, and left there (RSG-T113).</summary>
    public sealed class LaidChord : Standing
    {
        const float Half = 0.07f, Reach = 1.45f;
        float angle, offset, fromZ, len;
        Transform model;
        MeshRenderer markA, markB;

        public static LaidChord Create(Transform parent, float fromZ, float angle, float offset, float warn, float hold, Color color)
        {
            LaidChord c = New<LaidChord>(parent, "Laid Chord", warn, hold, true);
            c.fromZ = fromZ; c.angle = angle; c.offset = offset;
            c.len = 2f * Mathf.Sqrt(Reach * Reach - offset * offset);
            c.model = new GameObject("Model").transform;
            c.model.SetParent(c.transform, false);
            c.model.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            Mesh box = MeshKit.Box(Vector3.one);
            void Put(string name, Material m, float x, float y, float z, float turn, Vector3 size)
                => MeshKit.Child(c.model, name, box, m, new Vector3(offset + x, y, z), new Vector3(0f, 0f, turn)).transform.localScale = size;
            Put("Girder", Look.Lit(new Color(0.26f, 0.27f, 0.31f), 0.15f), 0f, 0f, -0.1f, 0f, new Vector3(Half * 2f, c.len, 0.34f));
            for (int s = -1; s <= 1; s += 2) Put("Flange", Look.Glow(color, 2.4f), Half * s, 0f, -0.28f, 0f, new Vector3(0.02f, c.len, 0.03f));
            int n = Mathf.CeilToInt(c.len / 0.2f);
            for (int i = 0; i < n; i++) Put("Lattice", Look.Lit(color * 0.7f, 0.5f), 0f, ((i + 0.5f) / n - 0.5f) * c.len, -0.275f, i % 2 == 0 ? 50f : -50f, new Vector3(Half * 2.2f, 0.025f, 0.02f));
            float end = Mathf.Acos(offset);
            c.markA = Mark(c.transform, angle + end, 0.1f);
            c.markB = Mark(c.transform, angle - end, 0.1f);
            c.Draw(0f);
            return c;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle), x = p.x * c + p.y * s, y = p.y * c - p.x * s;
            return Mathf.Abs(x - offset) < Half + hull && Mathf.Abs(y) < len * 0.5f + hull;
        }

        protected override void Draw(float dt) { Carry(model, fromZ); markA.enabled = markB.enabled = Age < WarnTime && Blink; }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.6f, 0.5f); Juice.I.Shake(0.3f); }
    }

    /// <summary>A wall across the whole tunnel, thrown at the ring, with a way through: a blade with notches in it, or a net with
    /// a torn hole (RSG-T113). It stops shots, except through the gap.</summary>
    public sealed class ThrownWall : Hazard
    {
        const float Inner = 0.2f, Outer = 1.34f;
        float z, speed, spin, turned, age, notchHalf, hole;
        float[] notches;
        Color color;

        static ThrownWall New(Transform parent, string name, float z, float speed, float spin, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<ThrownWall>();
            w.z = z; w.speed = speed; w.spin = spin; w.color = color;
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.8f);
            return w;
        }

        public static ThrownWall Blade(Transform parent, float z, float speed, float spin, float notchHalf, Color color, float[] notches)
        {
            ThrownWall w = New(parent, "Blade Wall", z, speed, spin, color);
            w.notchHalf = notchHalf;
            w.notches = (float[])notches.Clone();
            System.Array.Sort(w.notches);
            Mesh box = MeshKit.Box(Vector3.one);
            for (int i = 0; i < w.notches.Length; i++)
            {
                float from = w.notches[i] + notchHalf, next = i + 1 < w.notches.Length ? w.notches[i + 1] : w.notches[0] + Tunnel.TwoPi, sweep = next - notchHalf - from;
                if (sweep <= 0.02f) continue;
                MeshKit.Child(w.transform, "Blade", MeshKit.Arc(Inner, Outer, from, sweep, Mathf.CeilToInt(sweep * 8f), 0.1f), Look.Lit(new Color(0.42f, 0.44f, 0.5f), 0.12f), Vector3.zero, Vector3.zero);
                MeshKit.Child(w.transform, "Rust", MeshKit.Arc(0.62f, 0.7f, from, sweep, Mathf.CeilToInt(sweep * 8f), 0.03f), Look.Lit(color * 0.6f, 0.3f), new Vector3(0f, 0f, -0.06f), Vector3.zero);
                MeshKit.Child(w.transform, "Edge", MeshKit.Arc(Inner, Inner + 0.03f, from, sweep, Mathf.CeilToInt(sweep * 8f), 0.03f), Look.Glow(color, 2.4f), new Vector3(0f, 0f, -0.06f), Vector3.zero);
                for (int s = 0; s < 2; s++)
                {
                    float a = from + s * sweep;
                    MeshKit.Child(w.transform, "Edge", box, Look.Glow(color, 2.6f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (Inner + Outer) * 0.5f + new Vector3(0f, 0f, -0.06f), new Vector3(0f, 0f, a * Mathf.Rad2Deg)).transform.localScale = new Vector3(Outer - Inner, 0.03f, 0.05f);
                }
            }
            w.Pose();
            return w;
        }

        public static ThrownWall Net(Transform parent, float z, float speed, float spin, float holeAngle, float hole, Color color)
        {
            ThrownWall w = New(parent, "Net", z, speed, spin, color);
            w.hole = hole;
            w.notches = new[] { holeAngle };
            const int Spokes = 20, Rings = 6, Parts = 4;
            var v = new List<Vector3>();
            var t = new List<int>();
            void Rope(Vector2 a, Vector2 b)
            {
                if (!w.Shut((a + b) * 0.5f, 0f)) return;
                Vector2 d = b - a, side = new Vector2(-d.y, d.x).normalized * 0.011f;
                int n = v.Count;
                v.Add(a - side); v.Add(a + side); v.Add(b + side); v.Add(b - side);
                t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n, n + 2, n + 1, n, n + 3, n + 2 });
            }
            Vector2 At(float a, float r) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            for (int i = 0; i < Spokes; i++)
            {
                float a = i * Tunnel.TwoPi / Spokes, b = (i + 1) * Tunnel.TwoPi / Spokes;
                for (int j = 0; j < Rings; j++)
                {
                    float r0 = Outer * j / Rings, r1 = Outer * (j + 1) / Rings;
                    for (int k = 0; k < Parts; k++)
                    {
                        Rope(At(a, Mathf.Lerp(r0, r1, k / (float)Parts)), At(a, Mathf.Lerp(r0, r1, (k + 1f) / Parts)));
                        // The cross ropes sag between the spokes.
                        float Sag(float q) => r1 - 0.05f * Mathf.Sin(q * Mathf.PI);
                        float q0 = k / (float)Parts, q1 = (k + 1f) / Parts;
                        Rope(At(Mathf.Lerp(a, b, q0), Sag(q0)), At(Mathf.Lerp(a, b, q1), Sag(q1)));
                    }
                }
            }
            var mesh = new Mesh { name = "net" };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            MeshKit.Child(w.transform, "Ropes", mesh, Look.Glow(color, 1.5f), Vector3.zero, Vector3.zero);
            // Torn ends, hot, pointing into the hole, and scrap caught in the mesh.
            Vector2 c = At(holeAngle, 1f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Tunnel.TwoPi / 14f;
                MeshKit.Child(w.transform, "Torn", Foundry.Rod("kit torn rope", 5, 0.013f, 0.003f, Vector3.zero, new Vector3(0.012f, 0.035f, -0.01f), new Vector3(-0.004f, 0.07f, -0.022f), new Vector3(0.016f, 0.1f, -0.02f)), Look.Glow(Look.Danger, 2.6f), c + At(a, hole + 0.02f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f));
                Vector2 at = At(holeAngle + 1f + i * 0.33f, 0.45f + 0.55f * Mathf.Repeat(i * 0.618f, 1f));
                if (w.Shut(at, 0.08f)) MeshKit.Child(w.transform, "Scrap", MeshKit.Ico(0.055f, 0, 0.3f, i % 4), Skins.Grown(Surface.Plate, new Color(0.4f, 0.36f, 0.32f), 0.09f, 0.1f), at, new Vector3(i * 40f, i * 70f, 0f));
            }
            w.Pose();
            return w;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);

        /// <summary>Is this place, in the wall's own turning, not wholly inside a way through?</summary>
        bool Shut(Vector2 p, float hull)
        {
            float r = p.magnitude;
            if (r > Outer + hull) return false;
            if (hole > 0f) return (p - new Vector2(Mathf.Cos(notches[0]), Mathf.Sin(notches[0]))).magnitude > hole - hull;
            if (r < Inner - hull) return false;
            float a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            foreach (float n in notches) if (Mathf.Abs(Tunnel.Delta(n, a)) < notchHalf - wide) return false;
            return true;
        }

        static Vector2 Turn(Vector2 p, float by) { float c = Mathf.Cos(by), s = Mathf.Sin(by); return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); }

        void Pose()
        {
            transform.localPosition = new Vector3(0f, 0f, z);
            // It unfurls as it leaves the boss.
            transform.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)) * Tunnel.EaseOut(0.1f + age / 0.35f));
            transform.localRotation = Quaternion.Euler(0f, 0f, turned * Mathf.Rad2Deg);
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            z -= speed * dt;
            turned += spin * dt;
            Pose();
            if (Cross(game, z, 0.8f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.9f);
                game.AddScore(300, game.Player.Position);
                Juice.I.Shake(0.12f);
            }
            if (z < -12f) Remove();
        }

        protected override bool Touches(Vector2 p, float hull) => Shut(Turn(p, -turned), hull);

        public override bool Threatens(float angle, float within)
            => z > -1.5f && z < speed * within && Shut(Turn(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), -turned - spin * Mathf.Max(0f, z) / speed), 0.08f);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!(prevZ <= z && zz >= z) || !Shut(Turn(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), -turned), 0f)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), color, 2);
            return true;
        }
    }
}
