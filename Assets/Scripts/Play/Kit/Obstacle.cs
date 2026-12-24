using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A solid thing on its way through the ring, made of bars, slices and balls that each move by a rule (RSG-T121). The
    /// ready-made ones are in <see cref="Obstacles"/>. A part's place depends only on how long is left until the obstacle
    /// reaches the ring, so what is drawn, what kills, what stops shots and what the autopilot is told are all one answer.
    /// Places are across the tunnel, in units of the cone's radius: the ship flies at 1. It stands in the scenery, true to
    /// size and moving with it (RSG-T184), unless <see cref="From"/> says something in sight threw it.
    /// </summary>
    public sealed class Obstacle : Fixture
    {
        /// <summary>Where a part is at some moment, from the place it was built at.</summary>
        public struct Pose
        {
            public Vector2 Shift;       // slid across the tunnel
            public float Swing;         // turned about its own hinge, radians
            public float Turn;          // carried round the tunnel's centre, radians
            public float Grow;          // 0 its own size about the centre; -0.5 half of it
            public float Warn;          // 0 calm lamp to 1 alarm
            public bool Ghost;          // not there: only its edges show
        }

        /// <summary>A part's pose with t seconds to go until the ring; below 0 it has arrived.</summary>
        public delegate Pose Motion(float t);

        enum Shape { Bar, Slice, Ball }

        sealed class Part
        {
            public Shape Shape;
            public Vector2 Hinge;
            public Vector2 Mid; public float Deg, Len, Half;                // bar: its centre off the hinge
            public float Inner, Outer;                                       // slice; a ball's radius is Half
            public Motion Move;
            public Pose Now;
            public int Hp;
            public bool Gone;
            public Transform Carrier, Arm;
            public MeshRenderer[] Body;
            public Color[] BodyColor, BodyGlow;
            public float Shown = -1f;
            public readonly List<MeshRenderer> Edges = new List<MeshRenderer>(), Lamps = new List<MeshRenderer>(), Halos = new List<MeshRenderer>();
        }

        const float Stop = 0.6f;            // a standing obstacle eases to a halt, and away again, in this long
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        readonly List<Part> parts = new List<Part>();
        readonly List<Mesh> made = new List<Mesh>();
        ObstacleLook look;
        float left, speed, asked, stay, depth, fade0, age;
        int points, shotHp;
        bool ready, showEdges;
        readonly List<Action<Works>> joints = new List<Action<Works>>();
        bool formed, rooted, loose, built;

        /// <summary>An empty obstacle; add parts to it, then hand it to the game. depth is its thickness, in cone radii.</summary>
        public static Obstacle Create(Transform parent, string name, ObstacleLook look, float speed, float depth = 0.16f, int points = 250)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<Obstacle>();
            o.look = look;
            o.asked = Mathf.Max(4f, speed);
            o.depth = depth;
            o.points = points;
            o.fade0 = 1f;
            o.Join(o.asked);
            o.speed = o.Rush;
            o.left = o.Depth / o.speed;
            return o;
        }

        // ---------------------------------------------------------------- what it is made of (RSG-T184)

        /// <summary>From here on its parts are built out of what the place is made of. rooted: they run on past the ring into
        /// it; loose: they drift, so they thin out instead; machine: always plate and girder, whatever the skin.</summary>
        public Obstacle Formed(bool rooted = true, bool loose = false, bool machine = false)
        {
            formed = true; this.rooted = rooted; this.loose = loose; built = machine;
            return this;
        }

        /// <summary>Is this skin something that was built here, rather than rock, ice or wreck?</summary>
        public static bool Machine(ObstacleLook look) => KinOf(look, false) > Kin.Hull;

        static Kin KinOf(ObstacleLook look, bool machine)
        {
            Kin here = Place.Natural;
            switch (look.Skin)
            {
                case Skin.Stone: return here == Kin.Stone ? Kin.Stone : Kin.Rock;
                case Skin.Crystal: return here == Kin.Ice ? Kin.Ice : Kin.Crystal;
                case Skin.Slab: return here == Kin.Hull && !machine ? Kin.Hull : Kin.Plate;
                default: Kin k = Place.Beams; return k == Kin.Crystal || (machine && k == Kin.Hull) ? Kin.Truss : k;
            }
        }

        Stuff Made()
        {
            Kin k = KinOf(look, built);
            return Place.Stuff(k, k == Place.Natural ? (Color?)null : look.Body * 0.55f, look.Trim);
        }

        /// <summary>Something that stands still round it: a frame, a hinge's shoulder, the wreck's own litter.</summary>
        public Obstacle Joint(Action<Works> build) { joints.Add(build); return this; }

        void Build(Transform on, Vector2 at, float turn, Action<Works> build)
        {
            var w = new Works(Made()) { Deep = Mathf.Clamp(depth / 0.2f, 0.8f, 1.6f) };
            build(w);
            // Works thinks in the ring's own places; the part turns about its own.
            Transform t = w.Done("Body", on, false).transform;
            t.localRotation = Quaternion.Euler(0f, 0f, -turn * Mathf.Rad2Deg);
            t.localPosition = t.localRotation * -at + new Vector3(0f, 0f, parts.Count * 0.011f);      // where two cross, one is in front
        }

        bool Rough => formed && KinOf(look, built) <= Kin.Hull;

        // ---------------------------------------------------------------- parts

        /// <summary>A bar from a to b, half thick each side. hinge is what Swing turns it about (default: the centre).</summary>
        public Obstacle Bar(Vector2 a, Vector2 b, float half, Motion move = null, Vector2 hinge = default)
        {
            Vector2 d = b - a, mid = (a + b) * 0.5f;
            Part p = New(Shape.Bar, move, hinge);
            p.Mid = mid - hinge; p.Deg = Mathf.Atan2(d.y, d.x); p.Len = d.magnitude; p.Half = half;
            Transform on = Holder(p, p.Mid, p.Deg);
            if (formed) Build(on, mid, p.Deg, w => w.Beam(a, b, half, rooted, Place.Far));
            ObstacleArt.Bar(on, look, p.Len, half, depth, made, p.Edges, !formed);
            // Lamps where the bar nears the ring, or in its middle when it doesn't reach that far.
            int n = 0;
            for (int s = -1; s <= 1; s += 2)
            {
                float off = Vector2.Dot(mid, new Vector2(-d.y, d.x).normalized), x = Mathf.Sqrt(Mathf.Max(0f, 0.6f - off * off)) * s - Vector2.Dot(mid, d.normalized);
                if (Mathf.Abs(x) > p.Len * 0.5f - 0.03f || (n > 0 && Mathf.Abs(off) > 0.76f)) continue;
                ObstacleArt.Lamp(on, look, new Vector2(x, 0f), depth, p.Lamps, p.Halos);
                n++;
            }
            if (n == 0) ObstacleArt.Lamp(on, look, Vector2.zero, depth, p.Lamps, p.Halos);
            return this;
        }

        /// <summary>A slice of the ring about angle, half radians each side, between two radii.</summary>
        public Obstacle Slice(float angle, float half, Motion move = null, float inner = 0.28f, float outer = 1.32f)
        {
            Part p = New(Shape.Slice, move, Vector2.zero);
            p.Deg = angle; p.Half = Mathf.Min(half, Mathf.PI); p.Inner = inner; p.Outer = outer;
            Transform on = Holder(p, Vector2.zero, angle);
            if (formed) Build(on, Vector2.zero, angle, w => w.Mass(angle, p.Half, inner, outer, loose ? 2f : rooted ? Place.Reach : outer + 0.1f, loose));
            ObstacleArt.Slice(on, look, inner, outer, p.Half, depth, made, p.Edges, !formed);
            int n = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 1.1f));
            float r = Mathf.Clamp(0.68f, inner + 0.08f, outer - 0.06f);
            for (int i = 0; i < n; i++)
            {
                float a = ((i + 0.5f) / n - 0.5f) * 2f * p.Half;
                ObstacleArt.Lamp(on, look, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, depth, p.Lamps, p.Halos);
            }
            return this;
        }

        /// <summary>A ball at a place across the tunnel.</summary>
        public Obstacle Ball(Vector2 at, float radius, Motion move = null)
        {
            Part p = New(Shape.Ball, move, at);
            p.Half = radius;
            Transform on = Holder(p, Vector2.zero, 0f);
            ObstacleArt.Ball(on, look, radius, made, p.Edges);
            ObstacleArt.Lamp(on, look, Vector2.zero, radius * 2.1f, p.Lamps, p.Halos);
            return this;
        }

        Part New(Shape shape, Motion move, Vector2 hinge)
        {
            var p = new Part { Shape = shape, Move = move ?? Obstacles.Still, Hinge = hinge };
            p.Carrier = new GameObject("Part").transform;
            p.Carrier.SetParent(transform, false);
            p.Arm = new GameObject("Arm").transform;
            p.Arm.SetParent(p.Carrier, false);
            parts.Add(p);
            return p;
        }

        static Transform Holder(Part p, Vector2 at, float turn)
        {
            Transform t = new GameObject("Shape").transform;
            t.SetParent(p.Arm, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
            return t;
        }

        // ---------------------------------------------------------------- what can be added to any of them

        /// <summary>It halts in the ring for this long, still moving by its rules, then flies on. Leave a lane that lasts.</summary>
        public Obstacle Stay(float seconds) { left = Depth / speed + Stop * 0.5f; stay = Mathf.Max(0.1f, seconds); return this; }

        /// <summary>Every part takes this many hits and then breaks; without it shots just spark off.</summary>
        public Obstacle Breakable(int hits) { shotHp = hits; return this; }

        /// <summary>Hang a stage's own models on each part: called with its transform (x along a bar, or out along a
        /// slice) and number. They fade in with the rest. bare hides the plain body, keeping the hot edges and lamps.</summary>
        public Obstacle Dress(Action<Transform, int> hang, bool bare = false)
        {
            if (bare) joints.Clear();
            for (int i = 0; i < parts.Count; i++)
            {
                if (bare) parts[i].Shown = -2f;     // it kills where its edges say: they stay
                Transform on = parts[i].Arm.GetChild(0);
                if (bare)
                    foreach (MeshRenderer r in on.GetComponentsInChildren<MeshRenderer>())
                        if (!parts[i].Edges.Contains(r) && !parts[i].Lamps.Contains(r) && !parts[i].Halos.Contains(r)) DestroyImmediate(r.gameObject);
                hang(on, i);
            }
            return this;
        }

        /// <summary>There one part of the beat and gone the rest: solid for this share of period, about the moment it
        /// arrives when phase is 0.5 and away then when it is 0. Its edges stay, and glow just before it is back.</summary>
        public Obstacle Blink(float period, float share = 0.5f, float phase = 0.5f)
        {
            showEdges = true;
            foreach (Part p in parts)
            {
                Motion was = p.Move;
                p.Move = t =>
                {
                    Pose q = was(t);
                    float u = Mathf.Repeat(-t / period + phase, 1f), from = 0.5f - share * 0.5f;
                    q.Ghost = Mathf.Abs(u - 0.5f) > share * 0.5f;
                    q.Warn = q.Ghost ? Mathf.Clamp01(1f - Mathf.Repeat(from - u, 1f) * period / 0.6f) : 1f;
                    return q;
                };
            }
            return this;
        }

        /// <summary>Thrown from this depth by something already in sight, fading in as it leaves. Never from open sky.</summary>
        public Obstacle From(float z) { Launch(asked, z); speed = asked; joints.Clear(); left = z / speed + (stay > 0f ? Stop * 0.5f : 0f); fade0 = 0f; return this; }

        // ---------------------------------------------------------------- flight

        float ZAt(float t)
        {
            if (stay <= 0f) return speed * t;
            if (t >= Stop) return speed * (t - Stop * 0.5f);
            if (t >= 0f) return speed * t * t / (2f * Stop);
            float gone = -t - stay;
            return gone <= 0f ? 0f : gone < Stop ? -speed * gone * gone / (2f * Stop) : -speed * (gone - Stop * 0.5f);
        }

        float HalfDepth => depth * 0.5f * Tunnel.RingRadius + 0.15f;

        public override void Tick(float dt, Game game)
        {
            if (!ready) Finish();
            // It comes as fast as the scenery does; standing in the ring, it keeps up with you.
            bool holds = stay > 0f && left < Stop;
            if (Riding && !holds && Railscape.I != null) { Railscape.I.Hold(); left -= dt * Mathf.Clamp(Railscape.I.Speed / speed, 0.2f, 3f); }
            else left -= dt;
            age += dt;
            float z = Depth = ZAt(left);
            foreach (Part p in parts) p.Now = p.Move(left);
            Draw(z);
            // Standing in the ring it reaches toward the camera as far as a roll lifts, so nothing rolls over it.
            bool standing = stay > 0f && left <= 0f && left > -stay;
            if (Cross(game, z, standing ? 3.4f : HalfDepth) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.05f);
                game.AddScore(points, game.Player.Position);
                Juice.I.Shake(0.1f);
            }
            if (Past) Remove();
        }

        void Finish()
        {
            ready = true;
            if (joints.Count > 0)
            {
                var w = new Works(Made());
                foreach (Action<Works> j in joints) j(w);
                w.Done("Joints", transform);
            }
            foreach (Part p in parts)
            {
                var body = new List<MeshRenderer>();
                foreach (MeshRenderer r in p.Carrier.GetComponentsInChildren<MeshRenderer>(true))
                    if (!p.Edges.Contains(r) && !p.Lamps.Contains(r) && !p.Halos.Contains(r)) body.Add(r);
                p.Body = body.ToArray();
                p.BodyColor = Array.ConvertAll(p.Body, r => r.sharedMaterial.HasProperty(BaseColor) ? r.sharedMaterial.GetColor(BaseColor) : Color.white);
                p.BodyGlow = Array.ConvertAll(p.Body, r => r.sharedMaterial.HasProperty(EmissionColor) ? r.sharedMaterial.GetColor(EmissionColor) : Color.black);
                p.Hp = shotHp;
                // Rock, ice and wreck have no lit seams: you can see what they are. What blinks out keeps its outline.
                if (Rough && !showEdges && p.Shown > -2f) { foreach (MeshRenderer r in p.Edges) r.enabled = false; }
                p.Shown = -1f;
            }
            if (SelfTest.Active) CheckWay();
        }

        void Draw(float z)
        {
            Settle();
            float f = (Riding ? 1f : FadeAt(z)) * Mathf.Clamp01(fade0 + age / 0.4f), dim = PassDim(z);
            float blink = 0.55f + 0.45f * Mathf.Sin(left * 26f);
            foreach (Part p in parts)
            {
                if (p.Gone) continue;
                Pose q = p.Now;
                p.Carrier.localRotation = Quaternion.Euler(0f, 0f, q.Turn * Mathf.Rad2Deg);
                p.Carrier.localScale = Vector3.one * Mathf.Max(0.01f, 1f + q.Grow);
                p.Arm.localPosition = p.Hinge + q.Shift;
                p.Arm.localRotation = Quaternion.Euler(0f, 0f, q.Swing * Mathf.Rad2Deg);
                float key = Mathf.Min(f, 0.999f) * dim + (q.Ghost ? 10f : 0f);
                bool same = Mathf.Abs(key - p.Shown) < 0.004f;
                if (!same) p.Shown = key;
                for (int i = 0; i < p.Body.Length && !same; i++)
                {
                    if (p.Body[i].enabled == q.Ghost) p.Body[i].enabled = !q.Ghost;
                    if (!q.Ghost) Look.Fade(p.Body[i], DimGlow(p.BodyColor[i], dim), p.BodyGlow[i] * dim, Mathf.Min(f, 0.999f));
                }
                // A built thing is seen by its shape: its seams only smoulder, until it is about to move.
                float hot = (q.Ghost ? 0.12f + 0.7f * q.Warn : formed ? 0.22f + 0.7f * q.Warn * blink : 0.8f + 0.5f * q.Warn * blink) * dim;
                if (p.Edges.Count > 0 && p.Edges[0].enabled) foreach (MeshRenderer r in p.Edges) Look.Fade(r, look.Edge * 2.8f * hot, Color.black, Mathf.Min(f, 0.999f));
                Color lamp = Color.Lerp(look.Calm, look.Alarm, q.Warn * 2f) * Mathf.Lerp(1f, blink, q.Warn);
                foreach (MeshRenderer r in p.Lamps) Look.Fade(r, lamp * 2.6f * dim, Color.black, Mathf.Min(f, 0.999f));
                // The soft glow is added over the veil, so it comes in from nothing (RSG-T144).
                float near = Mathf.Clamp01((95f - z) / 40f) * Mathf.Clamp01(fade0 + age / 0.4f);
                foreach (MeshRenderer r in p.Halos) Look.Fade(r, lamp * (0.25f + 0.6f * q.Warn) * dim, Color.black, Mathf.Min(near, 0.999f));
            }
        }

        void OnDestroy() { foreach (Mesh m in made) if (m != null) Destroy(m); }

        // ---------------------------------------------------------------- what it touches

        static bool Hits(Part p, in Pose q, Vector2 at, float hull)
        {
            if (p.Gone || q.Ghost) return false;
            float size = Mathf.Max(0.01f, 1f + q.Grow);
            at = Turned(at, -q.Turn) / size;
            hull /= size;
            at = Turned(at - p.Hinge - q.Shift, -q.Swing);
            float dx, dy;
            switch (p.Shape)
            {
                case Shape.Ball: return at.magnitude < p.Half + hull;
                case Shape.Slice:
                    float r = at.magnitude;
                    dx = Mathf.Max(0f, Mathf.Max(p.Inner - r, r - p.Outer));
                    dy = Mathf.Max(0f, Mathf.Abs(Tunnel.Delta(p.Deg, Mathf.Atan2(at.y, at.x))) - p.Half) * r;
                    break;
                default:
                    at = Turned(at - p.Mid, -p.Deg);
                    dx = Mathf.Max(0f, Mathf.Abs(at.x) - p.Len * 0.5f);
                    dy = Mathf.Max(0f, Mathf.Abs(at.y) - p.Half);
                    break;
            }
            return dx * dx + dy * dy < hull * hull || (dx == 0f && dy == 0f);
        }

        static Vector2 Turned(Vector2 v, float a)
        {
            if (a == 0f) return v;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        protected override bool Touches(Vector2 at, float hull)
        {
            foreach (Part p in parts) if (Hits(p, p.Now, at, hull)) return true;
            return false;
        }

        // The poses it will hold while it is in the ring, worked out once a frame however many angles are asked about.
        readonly List<Pose[]> ahead = new List<Pose[]>();
        int aheadFrame = -1;
        float aheadWithin;

        void LookAhead(float within)
        {
            if (aheadFrame == Time.frameCount && aheadWithin == within) return;
            aheadFrame = Time.frameCount;
            aheadWithin = within;
            ahead.Clear();
            float early = stay > 0f ? Mathf.Sqrt(2f * Stop * HalfDepth / speed) : HalfDepth / speed;
            float from = Mathf.Min(left, early), to = Mathf.Max(left - within, -stay - early);
            if (from < to) return;
            int n = Mathf.Clamp(Mathf.CeilToInt((from - to) / 0.06f), 2, 40);
            for (int i = 0; i <= n; i++)
            {
                float t = Mathf.Lerp(from, to, (float)i / n);
                ahead.Add(parts.ConvertAll(p => p.Move(t)).ToArray());
            }
        }

        bool Blocked(float angle, float hull)
        {
            Vector2 at = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            foreach (Pose[] pose in ahead)
                for (int i = 0; i < parts.Count; i++)
                    if (Hits(parts[i], pose[i], at, hull)) return true;
            return false;
        }

        /// <summary>Is it in the ring, or will it be within so many seconds?</summary>
        public bool Near(float within) => left < within && left > -stay - 0.2f;

        public override bool Threatens(float angle, float within)
        {
            LookAhead(within);
            return Blocked(angle, HullHalf / Tunnel.RingRadius);
        }

        /// <summary>In a self-test, says how wide its widest way through is, and calls it an error when no ship fits.</summary>
        void CheckWay()
        {
            float keep = left, keepStay = stay;
            left = 0.3f;
            stay = Mathf.Min(stay, 0.1f);        // a lane that moves while it stands is followed, not sat in
            aheadFrame = -1;
            LookAhead(0.5f);
            left = keep;
            stay = keepStay;
            aheadFrame = -1;
            const int n = 180;
            int run = 0, best = 0;
            for (int i = 0; i < n * 2; i++)
            {
                run = Blocked(i * Tunnel.TwoPi / n, HullHalf / Tunnel.RingRadius) ? 0 : run + 1;
                best = Mathf.Max(best, Mathf.Min(run, n));
            }
            string says = $"[StarGyre] {name}: way through {best * 360 / n} degrees";
            if (best < 5) Debug.LogError(says + " - too tight to fly"); else Debug.Log(says);
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!ready || !Meets(Depth, prevZ, zz, a, b, out Vector3 where)) return false;
            Vector2 at = AcrossFrom(where, Depth);
            foreach (Part p in parts)
            {
                if (!Hits(p, p.Now, at, 0.01f)) continue;
                Effects.I.Sparks(where, look.Edge, 2);
                if (shotHp > 0 && (p.Hp -= damage) <= 0)
                {
                    p.Gone = true;
                    p.Carrier.gameObject.SetActive(false);
                    Effects.I.Burst(where, look.Body, 1.4f, 14);
                    Effects.I.Debris(where, look.Body, 5);
                    AudioHub.I.Play(Sfx.Boom, 0.5f, 1f);
                    game.AddScore(150, where);
                }
                return true;
            }
            return false;
        }
    }
}
