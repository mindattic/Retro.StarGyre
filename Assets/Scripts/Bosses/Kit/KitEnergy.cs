using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Slices of light on the ring (RSG-T113): one swept round it from the boss as a cone, or several that strike flat
    /// where they stand. Drawn soft, with hard bright edges where the danger ends.</summary>
    public sealed class LightFan : Standing
    {
        float[] angles;
        float half, rate;
        Color color;
        Material soft;
        Transform fan;
        readonly List<MeshRenderer> panes = new List<MeshRenderer>(), edges = new List<MeshRenderer>();

        /// <summary>apexZ: the depth the light comes from; at 0 it lies flat on the ring's plane.</summary>
        public static LightFan Create(Transform parent, float apexZ, float[] angles, float half, float rate, float warn, float hold, Color color)
        {
            LightFan f = New<LightFan>(parent, apexZ > 1f ? "Cone" : "Slices", warn, hold, false);
            f.angles = (float[])angles.Clone(); f.half = half; f.rate = rate; f.color = color;
            f.soft = Look.Halo(color, 1f);
            f.fan = new GameObject("Fan").transform;
            f.fan.SetParent(f.transform, false);
            Mesh pane = Pane(half, apexZ), box = MeshKit.Box(Vector3.one);
            foreach (float a in angles)
            {
                f.panes.Add(MeshKit.Child(f.fan, "Light", pane, f.soft, Vector3.zero, new Vector3(0f, 0f, a * Mathf.Rad2Deg)).GetComponent<MeshRenderer>());
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 from = new Vector3(0f, 0f, apexZ), to = Tunnel.Ring(a + half * s) * 1.3f, d = to - from;
                    Transform e = MeshKit.Child(f.fan, "Edge", box, Look.Glow(color, 2.4f), (from + to) * 0.5f, Vector3.zero).transform;
                    e.localRotation = Quaternion.LookRotation(d, Vector3.back);
                    e.localScale = new Vector3(0.09f, 0.09f, d.magnitude);
                    f.edges.Add(e.GetComponent<MeshRenderer>());
                }
            }
            f.Draw(0f);
            return f;
        }

        static Mesh Pane(float half, float apexZ)
        {
            const int Segs = 10;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (int i = 0; i <= Segs; i++)
            {
                float k = i / (float)Segs * 2f - 1f;
                v.Add(new Vector3(0f, 0f, apexZ)); v.Add(Tunnel.Ring(k * half) * 1.3f);
                var u = new Vector2(0.5f + k * 0.3f, 0.5f);     // the soft dot's middle: bright at the centre, fainter at the sides
                uv.Add(u); uv.Add(u); c.Add(Color.white); c.Add(Color.white);
                if (i < Segs) { int n = i * 2; t.AddRange(new[] { n, n + 1, n + 3, n, n + 3, n + 1 }); }
            }
            var m = new Mesh { name = "light" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        protected override void OnDestroy() { base.OnDestroy(); Destroy(soft); }

        float TurnAt(float at) => rate * Mathf.Clamp(at - WarnTime, 0f, Hold);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x) - TurnAt(at), wide = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            if (r > 1.3f) return false;
            foreach (float x in angles) if (Mathf.Abs(Tunnel.Delta(x, a)) < half + wide) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            fan.localRotation = Quaternion.Euler(0f, 0f, TurnAt(Age) * Mathf.Rad2Deg);
            float b = Age < WarnTime ? (Blink ? 0.16f : 0.05f) : Live ? 0.62f + 0.12f * Mathf.Sin(Age * 30f) : 0.6f * (1f - Left01);
            foreach (MeshRenderer r in panes) Look.Fade(r, color, Color.black, b);
            float e = Age < WarnTime ? (Blink ? 0.6f : 0.25f) : Live ? 0.99f : 1f - Left01;
            foreach (MeshRenderer r in edges) { r.enabled = e > 0.02f; Look.Fade(r, color * 2.4f, Color.black, e); }
            if (!Live) return;
            foreach (float x in angles) if (Random.value < 0.3f) Effects.I.Sparks(Tunnel.Ring(x + TurnAt(Age) + Random.Range(-half, half)), color, 1);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.4f, 1.8f); Juice.I.Shake(0.15f); Juice.I.Flash(color, 0.1f); }
    }

    /// <summary>A round column down one slice of the ring from the boss (RSG-T113): water, air, fire. A thin thread first, then the whole
    /// width at once, with surges running down it.</summary>
    public sealed class Downpour : Standing
    {
        const int Surges = 4;
        float angle, half, wide;
        Transform tube;
        MeshRenderer mark, body;
        Transform thread;
        readonly Transform[] surge = new Transform[Surges];
        static Mesh tubeMesh;

        public static Downpour Create(Transform parent, Vector3 from, float angle, float half, float warn, float hold, bool solid, Color color)
        {
            Downpour d = New<Downpour>(parent, "Column", warn, hold, solid);
            d.angle = Tunnel.Wrap(angle); d.half = half; d.wide = Mathf.Sin(half) * Tunnel.RingRadius;
            if (tubeMesh == null) tubeMesh = Tube();
            Vector3 to = Tunnel.Ring(angle) + new Vector3(0f, 0f, -1f), way = to - from;
            Transform line = new GameObject("Line").transform;
            line.SetParent(d.transform, false);
            line.localPosition = from;
            line.localRotation = Quaternion.LookRotation(way);
            line.localScale = new Vector3(1f, 1f, way.magnitude);
            d.tube = MeshKit.Child(line, "Tube", tubeMesh, solid ? Look.Lit(color * 0.7f, 0.5f) : Look.Glow(color, 1.5f), Vector3.zero, Vector3.zero).transform;
            d.body = d.tube.GetComponent<MeshRenderer>();
            // The warning is a thread of light, not the thing itself: only what has come down is solid.
            d.thread = MeshKit.Child(line, "Thread", tubeMesh, Look.Glow(color, 1.5f), Vector3.zero, Vector3.zero).transform;
            for (int i = 0; i < Surges; i++) d.surge[i] = MeshKit.Child(d.tube, "Surge", MeshKit.Prism(10, 1f, 1f), Look.Glow(Color.Lerp(color, Color.white, 0.45f), solid ? 1.1f : 2.2f), Vector3.zero, Vector3.zero).transform;
            d.mark = Mark(d.transform, angle, half);
            d.Draw(0f);
            return d;
        }

        /// <summary>From the origin along z to 1, widening from a quarter to 1, closed at the far end.</summary>
        static Mesh Tube()
        {
            const int N = 12;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < N; i++)
            {
                float a = i * Tunnel.TwoPi / N, b = (i + 1) * Tunnel.TwoPi / N;
                Vector3 p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), q = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f);
                int n = v.Count;
                v.Add(p * 0.25f); v.Add(q * 0.25f); v.Add(q + Vector3.forward); v.Add(p + Vector3.forward);
                v.Add(p + Vector3.forward); v.Add(q + Vector3.forward); v.Add(Vector3.forward * 1.02f);
                t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n + 4, n + 5, n + 6 });
            }
            var m = new Mesh { name = "column" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // The tube is one mesh for all columns, so only the mark is this one's own.
        protected override void OnDestroy() => MeshKit.ReleaseOwned(mark.gameObject);

        protected override bool Covers(Vector2 p, float hull, float at)
            => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Mathf.Sin(half) + hull;

        protected override void Draw(float dt)
        {
            float w = Age < WarnTime ? (Blink ? 0.06f : 0.02f) : Live ? Mathf.Lerp(0.5f, 1f, (Age - WarnTime) / 0.06f) * (1f + 0.03f * Mathf.Sin(Age * 40f)) : 1f - Mathf.Clamp01(Left01 * (IsSolid ? 2f : 1f));
            tube.localScale = thread.localScale = new Vector3(wide * w, wide * w, 1f);
            body.enabled = Age >= WarnTime;
            thread.gameObject.SetActive(!body.enabled);
            for (int i = 0; i < Surges; i++)
            {
                float k = Mathf.Repeat(Age * 1.8f + i / (float)Surges, 1f), r = Mathf.Lerp(0.25f, 1f, k) * 1.06f;
                surge[i].localPosition = new Vector3(0f, 0f, k * 0.97f);
                surge[i].localScale = new Vector3(r, r, 0.03f);
            }
            mark.enabled = Age < WarnTime && Blink;
            if (Live && Random.value < 0.5f) Effects.I.Sparks(Tunnel.Ring(angle + Random.Range(-half, half)), Color.white, 1);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.7f, 0.8f); Juice.I.Shake(0.2f); }
    }

    /// <summary>A live wire through a string of points (RSG-T113). The points light first, so you see what it will join; then it
    /// jumps between them, crackling.</summary>
    public sealed class LiveWire : Standing
    {
        const float Thick = 0.06f;
        readonly List<Vector2> path = new List<Vector2>();
        Vector3[] at;
        Transform[] links, nodes;
        Color color;
        float reroll;

        public static LiveWire Create(Transform parent, Vector2[] points, int posts, float warn, float hold, Color color)
        {
            LiveWire w = New<LiveWire>(parent, "Live Wire", warn, hold, false);
            w.color = color;
            w.path.Add(points[0]);
            for (int i = 1; i < points.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((points[i] - points[i - 1]).magnitude / 0.17f));
                for (int k = 1; k <= n; k++) w.path.Add(Vector2.Lerp(points[i - 1], points[i], k / (float)n));
            }
            w.at = new Vector3[w.path.Count];
            w.links = new Transform[w.path.Count - 1];
            for (int i = 0; i < w.links.Length; i++) w.links[i] = MeshKit.Child(w.transform, "Spark", MeshKit.Octa(0.5f, 0.5f, 0.5f), Look.Glow(color, 3.5f), Vector3.zero, Vector3.zero).transform;
            w.nodes = new Transform[Mathf.Min(posts, points.Length)];
            for (int i = 0; i < w.nodes.Length; i++)
            {
                Vector2 p = points[w.nodes.Length == 1 ? 0 : i * (points.Length - 1) / (w.nodes.Length - 1)];
                w.nodes[i] = MeshKit.Child(w.transform, "Post", MeshKit.Octa(0.42f, 0.42f, 0.42f), Look.Glow(color, 2.6f), p * Tunnel.RingRadius, Vector3.zero).transform;
            }
            w.Draw(0f);
            return w;
        }

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            for (int i = 1; i < path.Count; i++) if (Tunnel.SegmentDistance(path[i - 1], path[i], p) < Thick + hull) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            foreach (Transform n in nodes)
            {
                n.localScale = Vector3.one * (Age < WarnTime ? (Blink ? 1.3f : 0.6f) * Mathf.Lerp(0.6f, 1.2f, Warned01) : Live ? 1.4f : Mathf.Max(0.01f, 1f - Left01));
                n.Rotate(0f, 0f, 300f * dt);
            }
            reroll -= dt;
            if (reroll > 0f && Live) return;
            reroll = 0.045f;
            // A hair-thin flicker along the route in the second half of the warning.
            float width = Live ? Random.Range(0.3f, 0.5f) : Age < WarnTime && Warned01 > 0.4f && Blink ? 0.05f : 0f;
            float loose = Live ? 0.4f : 0.15f;
            for (int i = 0; i < at.Length; i++) at[i] = (Vector3)(path[i] * Tunnel.RingRadius + (i == 0 || i == at.Length - 1 ? Vector2.zero : Random.insideUnitCircle * loose));
            for (int i = 0; i < links.Length; i++)
            {
                Vector3 d = at[i + 1] - at[i];
                links[i].gameObject.SetActive(width > 0f);
                links[i].localPosition = (at[i] + at[i + 1]) * 0.5f;
                links[i].localRotation = Quaternion.LookRotation(d, Vector3.back);
                links[i].localScale = new Vector3(width, width, d.magnitude * 1.5f);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.45f, 2f); Juice.I.Shake(0.2f); Juice.I.Flash(color, 0.12f); }
    }

    /// <summary>A crown of shards that bursts out of the boss and sweeps out through the ring (RSG-T113), with gaps to stand in, or
    /// none: then a roll timed to it is the way through.</summary>
    public sealed class Shockwave : Standing
    {
        const float Thick = 0.1f;       // seconds either side of the moment it is level with the ring
        const int Count = 44;
        float fromZ, windUp, travel, gapHalf;
        float[] gaps;
        readonly List<(Transform T, float Angle, float Long)> shards = new List<(Transform, float, float)>();
        Transform bud;
        Color color;

        public static Shockwave Create(Transform parent, float fromZ, float windUp, float travel, float[] gaps, float gapHalf, Color color)
        {
            Shockwave s = New<Shockwave>(parent, "Shockwave", windUp + travel - Thick, Thick * 2f, false);
            s.fromZ = fromZ; s.windUp = windUp; s.travel = travel; s.gaps = (float[])gaps.Clone(); s.gapHalf = gapHalf; s.color = color;
            s.bud = MeshKit.Child(s.transform, "Bud", MeshKit.Star(8, 1f, 0.45f, 0.3f), Look.Glow(color, 2.6f), new Vector3(0f, 0f, fromZ - 3f), Vector3.zero).transform;     // in front of the body, or it hides it
            for (int i = 0; i < Count; i++)
            {
                float a = i * Tunnel.TwoPi / Count;
                if (s.InGap(a, 0.05f)) continue;
                Transform t = MeshKit.Child(s.transform, "Shard", MeshKit.Octa(0.3f, 0.9f, 0.3f), Look.Glow(i % 2 == 0 ? color : Color.Lerp(color, Color.white, 0.5f), 2.2f), Vector3.zero, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f)).transform;
                t.gameObject.SetActive(false);
                s.shards.Add((t, a, i % 2 == 0 ? 1.25f : 0.8f));
            }
            return s;
        }

        /// <summary>within: how much of the hull has to be clear.</summary>
        bool InGap(float a, float within)
        {
            foreach (float g in gaps) if (Mathf.Abs(Tunnel.Delta(g, a)) < gapHalf - within) return true;
            return false;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.5f && !InGap(Mathf.Atan2(p.y, p.x), hull);

        /// <summary>With nowhere to stand, the far side is the answer: say so just in time for a roll to be in the air as it passes.</summary>
        public override bool Threatens(float angle, float within)
        {
            if (gaps.Length > 0) return base.Threatens(angle, within);
            float left = windUp + travel - Age;
            return left > -Thick && left < 0.35f && Mathf.Abs(Tunnel.Delta(Game.I.Player.Angle, angle)) < 1.7f;
        }

        protected override void Draw(float dt)
        {
            float k = (Age - windUp) / travel;
            bud.gameObject.SetActive(k < 0f);
            if (k < 0f) { bud.localScale = Vector3.one * (0.5f + 2.2f * Age / windUp) * (Blink ? 1.1f : 0.85f); bud.Rotate(0f, 0f, 260f * dt); return; }
            float z = k < 1f ? fromZ * (1f - k) : -(k - 1f) * 9f, r = k * Tunnel.ConeRadius(Mathf.Max(0f, z)), size = Mathf.Lerp(0.35f, 1f, k) * (1f - Left01);
            foreach (var s in shards)
            {
                s.T.gameObject.SetActive(size > 0.02f);
                s.T.localPosition = new Vector3(Mathf.Cos(s.Angle) * r, Mathf.Sin(s.Angle) * r, z);
                s.T.localScale = new Vector3(size, size * s.Long, size);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Boom, 0.7f, 0.6f); Juice.I.Shake(0.35f); }
    }
}
