using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A worn pair of posts, of the shape and stuff the place's own are of, that gives way ahead of the ship (RSG-T301). It comes out of the
    /// haze standing. Then it creaks: dust, sparks, a shudder. Then either one post breaks at the ragged line where it is rotten
    /// through, topples and lodges against the other, or the beam between them drops out of its sockets on to the brackets below. It
    /// lies there across part of the ring as it goes by, always with well over half of the way round it clear. What it is made of is
    /// solid: Solid tests the ship against these very triangles, standing, falling and fallen.
    /// </summary>
    public sealed class GivingWay : Hazard
    {
        public enum How { Left, Right, Beam }

        const float From = 176f;            // well inside the haze
        const float Inner = 13.2f, Wide = 1.9f, Post = Inner + Wide * 0.5f, Foot = -34f, Bracket = 0.65f;
        internal const float LeastWarning = 1.6f;

        internal sealed class Kit
        {
            public Material Material;
            public Mesh Stump, Falling, Other, Beam;
            public float Break, Lean;
        }

        How how;
        Kit kit;
        Transform falling;
        float z, start, creak, fall, clock;
        bool hit, warned;
        Vector2 a, b;                       // the middle line of what lies across the ring at the end
        int crumbs;

        internal static GivingWay Make(How how, Kit kit)
        {
            var g = new GameObject("Giving Way").AddComponent<GivingWay>();
            g.how = how; g.kit = kit; g.z = From;
            float side = how == How.Right ? -1f : 1f;       // the way it falls
            Transform Add(string name, Mesh m, Vector3 at, bool turned = false)
            {
                Transform t = MeshKit.Child(g.transform, name, m, kit.Material, at, turned ? new Vector3(0f, 180f, 0f) : Vector3.zero).transform;
                return t;
            }
            if (how == How.Beam)
            {
                Add("Post", kit.Other, new Vector3(-Post, 0f, 0f));
                Add("Post", kit.Other, new Vector3(Post, 0f, 0f), true);
                for (int k = -1; k <= 1; k += 2) Add("Bracket", MeshKit.Box(new Vector3(Bracket + 0.3f, 0.8f, Wide * 0.9f)), new Vector3(k * (Inner - Bracket * 0.5f + 0.15f), Rests - Wide * 0.5f - 0.4f, 0f));
                g.falling = Add("Beam", kit.Beam, new Vector3(0f, Top, 0f));
                g.a = new Vector2(-Inner, Rests); g.b = new Vector2(Inner, Rests);
            }
            else
            {
                Add("Stump", kit.Stump, new Vector3(-side * Post, 0f, 0f));
                Add("Post", kit.Other, new Vector3(side * Post, 0f, 0f), true);
                g.falling = Add("Broken Post", kit.Falling, new Vector3(-side * Post, kit.Break, 0f));
                g.a = new Vector2(-side * Post, kit.Break);
                g.b = g.a + new Vector2(side * Mathf.Cos(kit.Lean), Mathf.Sin(kit.Lean)) * Reach(kit.Lean);
            }
            // By time and not by distance: a fast stage starts it further off. It has to be out of the haze, though.
            float pace = Fixture.WorldPace, seen = Mathf.Min(104f, pace * 2.9f), whole = Mathf.Max(LeastWarning, seen / pace);
            g.start = whole * pace;
            g.creak = whole * 0.36f;
            g.fall = whole * 0.38f;
            g.Stand();
            return g;
        }

        const float Top = 15.4f, Rests = 6.7f;

        /// <summary>How long a post is past its break for its leading top edge to meet the other post at this lean.</summary>
        internal static float Reach(float lean) => (2f * Post - Wide * 0.5f - Wide * 0.5f * Mathf.Sin(lean)) / Mathf.Cos(lean) + 0.06f;

        void Stand()
        {
            Railscape rail = Railscape.I;
            Vector3 way = rail.Bend(z + 3f) - rail.Bend(Mathf.Max(0f, z - 3f)) + new Vector3(0f, 0f, 6f);
            transform.SetLocalPositionAndRotation(rail.Bend(z) + new Vector3(0f, 0f, z), Quaternion.LookRotation(way));
        }

        public override void Tick(float dt, Game game)
        {
            Railscape rail = Railscape.I;
            rail.Hold();
            z -= Mathf.Max(6f, rail.Speed) * dt;
            Stand();
            if (z < Scenic.Back) { Remove(); return; }
            if (z > start) return;
            clock += dt;
            float side = how == How.Right ? -1f : 1f, k = Mathf.Clamp01((clock - creak) / fall);
            if (!warned)
            {
                warned = true;
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.45f);
            }
            if (clock < creak)
            {
                // It shudders in its socket, more and more, and sheds dust from where it is going.
                float s = clock / creak;
                Turn(side, 0.012f * s * Mathf.Sin(clock * 47f), 0f);
                if (clock > crumbs * 0.11f)
                {
                    crumbs++;
                    Vector3 at = Weak(side, crumbs % 2 == 0 ? 1f : -1f);
                    if (crumbs % 3 == 1) Effects.I.Sparks(at, new Color(1f, 0.72f, 0.35f), 5);
                    Effects.I.Debris(at, new Color(0.42f, 0.39f, 0.35f), 3, 0.7f);
                    if (crumbs % 4 == 0) AudioHub.I.Play(Sfx.Hit, 0.4f, 0.35f + 0.1f * s);
                }
                return;
            }
            if (k < 1f)
            {
                if (crumbs < 1000)
                {
                    crumbs = 1000;
                    AudioHub.I.Play(Sfx.Boom, 0.7f, 0.55f);
                    Effects.I.Burst(Weak(side, 0f), new Color(0.6f, 0.52f, 0.42f), 1.6f, 14, false);
                }
                Turn(side, how == How.Beam ? 0f : Mathf.Pow(Mathf.Max(0f, k), 2.4f), how == How.Beam ? k * k : 0f);
                return;
            }
            if (!hit)
            {
                hit = true;
                AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f);
                Juice.I.Shake(0.25f);
                Vector3 end = transform.TransformPoint(b);
                Effects.I.Burst(end, new Color(0.62f, 0.55f, 0.45f), 1.8f, 16, false);
                Effects.I.Debris(end, new Color(0.42f, 0.39f, 0.35f), 8, 1f);
                if (how == How.Beam) Effects.I.Debris(transform.TransformPoint(a), new Color(0.42f, 0.39f, 0.35f), 8, 1f);
            }
            // One small bounce, and it lies.
            float since = clock - creak - fall, bounce = Mathf.Max(0f, 0.018f * Mathf.Sin(since * 14f) * (1f - since * 2.6f));
            Turn(side, how == How.Beam ? 0f : 1f - bounce, how == How.Beam ? 1f - bounce : 0f);
        }

        /// <summary>Where it is breaking.</summary>
        Vector3 Weak(float side, float end) => transform.TransformPoint(how == How.Beam ? new Vector3((end == 0f ? 1f : end) * Inner, Top, -Wide * 0.5f) : new Vector3(-side * Post + end * Wide * 0.4f, kit.Break, -Wide * 0.5f));

        void Turn(float side, float over, float down)
        {
            if (how == How.Beam) falling.localPosition = new Vector3(0f, Mathf.Lerp(Top, Rests, down) + over, 0f);
            else falling.localRotation = Quaternion.Euler(0f, 0f, -side * over * (90f - kit.Lean * Mathf.Rad2Deg));
        }

        /// <summary>Whatever lies across the ring in the end counts from the first: there is no use in flying to where it will be.</summary>
        public override bool Threatens(float angle, float within)
        {
            if (z < -3f || z > Fixture.WorldPace * within + 2f) return false;
            Vector2 p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Tunnel.RingRadius, d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return (a + d * t - p).magnitude < Wide * 0.75f + 1f;
        }

        /// <summary>Shots stop where they meet it: Solid sees to that, as for the rest of the place.</summary>
        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game) => false;

        // ---------------------------------------------------------------- what they are made of

        static readonly SmatterBody body = new SmatterBody();
        static readonly List<Mesh> made = new List<Mesh>();
        static readonly Kit[] kits = new Kit[2];
        static Scenic madeFor;

        /// <summary>Two sets for a place, made once and a part at a time, so no frame has to wait for them.</summary>
        internal static IEnumerator Prepare(int which)
        {
            Scenic place = Railscape.I.View;
            if (madeFor != place || (kits[which] != null && kits[which].Other == null))
            {
                foreach (Mesh m in made) if (m != null) Destroy(m, 8f);
                made.Clear();
                kits[0] = kits[1] = null;
                madeFor = place;
            }
            if (kits[which] != null) yield break;
            Source(place, out Mesh from, out Material skin, out Decay kind);
            int seed = Smatter.Stable(place != null ? place.GetType().Name : "none") % 9973 + which * 37;
            var k = new Kit { Material = skin, Break = which == 0 ? -11.8f : -9.6f, Lean = (which == 0 ? 19f : 25f) * Mathf.Deg2Rad };
            float top = k.Break + Reach(k.Lean);

            Chisel c = Worn(from, 0, Foot, top, kind, seed);
            yield return null;
            var whole = new List<Chisel.Corner>(c.All);
            c.Snap(new Vector3(0f, k.Break, 0f), Vector3.up, Wide, seed);
            k.Stump = Kept(c, Vector3.zero, "stump");
            yield return null;
            c.All.Clear();
            c.All.AddRange(whole);
            c.Snap(new Vector3(0f, k.Break, 0f), Vector3.up, Wide, seed, true);
            k.Falling = Kept(c, new Vector3(0f, k.Break, 0f), "broken post");
            yield return null;
            k.Other = Kept(Worn(from, 0, Foot, 18f, kind, seed + 5), Vector3.zero, "post");
            yield return null;
            // Its ends sit in the posts by less than the brackets stand out.
            k.Beam = Kept(Worn(from, 1, -Inner - 0.02f, Inner + 0.02f, kind, seed + 9), Vector3.zero, "beam");
            kits[which] = k;
        }
        internal static Kit Ready(int which) => kits[which];

        static Mesh Kept(Chisel c, Vector3 about, string name) { Mesh m = Smatter.Cast(c.All, Vector3.one, about, name); made.Add(m); return m; }

        static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        static readonly List<int> t = new List<int>();

        /// <summary>The place's own pillar drawn out from one height to another (or from left to right), with its wear.</summary>
        static Chisel Worn(Mesh from, int lying, float lo, float hi, Decay kind, int seed)
        {
            from.GetVertices(v);
            from.GetTriangles(t, 0);
            Bounds b = from.bounds;
            Vector3 s = b.size;
            int y = s.x > s.y ? (s.x > s.z ? 0 : 2) : s.y >= s.z ? 1 : 2, x = (y + 2) % 3, w = (y + 1) % 3;
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 p = v[i] - b.min;
                float up = Mathf.Lerp(lo, hi, p[y] / s[y]), across = (p[x] / s[x] - 0.5f) * Wide, deep = (p[w] / s[w] - 0.5f) * Wide;
                v[i] = lying == 0 ? new Vector3(across, up, -deep) : new Vector3(up, -across, -deep);
            }
            n.Clear();
            body.Read(v, n, t, Vector3.one);
            // Turned inside out by the change of axes? Then every face the other way.
            float vol = 0f;
            for (int i = 0; i < body.P.Count; i += 3) vol += Vector3.Dot(body.P[i], Vector3.Cross(body.P[i + 1], body.P[i + 2]));
            if (vol < 0f) { for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); body.Read(v, n, t, Vector3.one); }
            return new SmatterWearing(body, kind, Overgrowth.None, seed, 0.7f, 1).Cut;
        }

        /// <summary>The slender upright thing the place has most of, or a plain faceted post in the stuff most of the place is of.</summary>
        static void Source(Scenic place, out Mesh mesh, out Material skin, out Decay kind)
        {
            var posts = new Dictionary<(Mesh, Material), int>();
            var stuff = new Dictionary<Material, int>();
            if (place != null)
                foreach (Scenic.Item it in place.Streamed)
                {
                    if (it.T == null || (it.Home != null && !it.T.gameObject.activeSelf)) continue;
                    foreach (MeshRenderer r in it.T.GetComponentsInChildren<MeshRenderer>())
                    {
                        Material m = r.sharedMaterial;
                        var f = r.GetComponent<MeshFilter>();
                        if (m == null || f == null || f.sharedMesh == null || m.shader.name != "StarGyre/Skin" || StarGyre.Solid.IsBent(m) || r.HasPropertyBlock() || Smatter.KindOf(m, f, out _) == Decay.None) continue;
                        stuff[m] = (stuff.TryGetValue(m, out int c) ? c : 0) + 1;
                        Mesh own = f.sharedMesh;
                        if (!Smatter.Fits(own) || own.GetIndexCount(0) > 900) continue;
                        Vector3 s = Vector3.Scale(own.bounds.size, r.transform.lossyScale);
                        s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                        float most = Mathf.Max(s.x, Mathf.Max(s.y, s.z)), least = Mathf.Min(s.x, Mathf.Min(s.y, s.z)), mid = s.x + s.y + s.z - most - least;
                        // Of a post's build in the model too: that is what gets drawn out.
                        Vector3 e = own.bounds.size;
                        float long_ = Mathf.Max(e.x, Mathf.Max(e.y, e.z));
                        if (most < 9f || most < mid * 3.5f || mid > least * 1.8f || (long_ < Mathf.Min(e.x + e.y, Mathf.Min(e.y + e.z, e.z + e.x)) && own.vertexCount > 24)) continue;
                        posts[(own, m)] = (posts.TryGetValue((own, m), out int k) ? k : 0) + 1;
                    }
                }
            mesh = null; skin = null;
            int best = 0;
            foreach (var kv in posts) if (kv.Value > best && One(kv.Key.Item1)) { best = kv.Value; (mesh, skin) = kv.Key; }
            if (mesh == null)
            {
                best = 0;
                foreach (var kv in stuff) if (kv.Value > best) { best = kv.Value; skin = kv.Key; }
                mesh = MeshKit.Prism(8, 1f, 6f);
            }
            if (skin == null) skin = Skins.Of(Surface.Stone, new Color(0.3f, 0.29f, 0.28f), 6f);
            Texture p = skin.GetTexture("_Pattern");
            string name = p != null ? p.name.ToLowerInvariant() : "";
            kind = name.StartsWith("ice") || name.StartsWith("glass") ? Decay.Pitted : name.StartsWith("wood") || name.StartsWith("along") ? Decay.Rot : name.StartsWith("plate") || name.StartsWith("steel") || name.StartsWith("hazard") ? Decay.RippedHull : Decay.Spall;
        }

        /// <summary>One closed solid: it can be broken in two and both halves stay whole.</summary>
        static bool One(Mesh m)
        {
            m.GetVertices(v);
            m.GetTriangles(t, 0);
            n.Clear();
            body.Read(v, n, t, Vector3.one);
            return body.Closed.Count == 1 && body.Closed[0];
        }
    }

    /// <summary>Posts and beams that give way, one after another (RSG-T301): L and R topple from that side, B is the beam between them.</summary>
    public sealed class GiveWayStep : Step
    {
        readonly string plan;
        readonly float every;
        readonly List<Hazard> made = new List<Hazard>();
        public override bool HasWalls => true;

        public GiveWayStep(string plan = "LBR", float every = 2.6f) { this.plan = plan; this.every = every; }

        public override IEnumerator Run(Game g)
        {
            made.Clear();
            for (int i = 0; i < 2; i++) { IEnumerator p = GivingWay.Prepare(i); while (p.MoveNext()) yield return p.Current; }
            for (int i = 0; i < plan.Length; i++)
            {
                if (g.ConsumeSkip()) yield break;
                GivingWay w = GivingWay.Make(plan[i] == 'L' ? GivingWay.How.Left : plan[i] == 'R' ? GivingWay.How.Right : GivingWay.How.Beam, GivingWay.Ready(i % 2));
                g.AddHazard(w);
                made.Add(w);
                yield return g.Wait(every);
            }
            while (true)
            {
                bool any = false;
                foreach (Hazard h in made) if (h != null && !h.Dead) any = true;
                if (!any || g.ConsumeSkip()) yield break;
                yield return null;
            }
        }
    }
}
