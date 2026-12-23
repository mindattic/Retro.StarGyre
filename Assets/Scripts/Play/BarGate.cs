using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Solid bars across the tunnel (RSG-T89): girders to fly between, frames to thread, and spinning doors - vanes
    /// turning about a hub, with the gaps between them sweeping round the ring. The bars are dark steel edged in
    /// red-hot light, and that edge is the promise: touch one, rolling or not, and the ship is gone. They stop shots.
    /// </summary>
    public sealed class BarGate : Hazard
    {
        /// <summary>One bar between two points across the tunnel, in units of the cone's radius.</summary>
        struct Bar { public Vector2 A, B; public float Half; }

        const float Reach = 1.34f;          // bars run out past the ring
        static readonly Color Steel = new Color(0.24f, 0.26f, 0.32f);
        static readonly Color Hot = new Color(1f, 0.2f, 0.14f);

        readonly List<Bar> bars = new List<Bar>();
        readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        readonly List<Color> colors = new List<Color>(), glows = new List<Color>();
        float z, speed, spin, rot, hub, shown = -1f, age = 1f;
        int points;
        Transform pivot;
        static Mesh rimMesh;

        static BarGate New(Transform parent, string name, float speed, float spin, float rot, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<BarGate>();
            g.speed = speed; g.spin = spin; g.rot = rot; g.points = points;
            g.z = SpawnZ;
            g.pivot = new GameObject("Pivot").transform;
            g.pivot.SetParent(go.transform, false);
            return g;
        }

        /// <summary>A spinning door: vanes about a hub inside a rim. The gaps sweep round at spin radians a second.</summary>
        public static BarGate Door(Transform parent, int vanes, float speed, float spin, Color trim)
        {
            BarGate g = New(parent, "Spinning Door", speed, spin, Random.value * Tunnel.TwoPi, 400);
            g.hub = 0.2f;
            for (int i = 0; i < vanes; i++)
            {
                float a = i * Tunnel.TwoPi / vanes;
                g.AddBar(Vector2.zero, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Reach, 0.085f);
            }
            g.Add("Hub", MeshKit.Prism(8, 0.2f, 0.2f), Steel * 1.3f, Color.black, new Vector3(0f, 0f, -0.05f), 0f, Vector3.one);
            g.Add("Hub Light", MeshKit.Octa(0.09f, 0.09f, 0.06f), trim * 2.6f, Color.black, new Vector3(0f, 0f, -0.2f), 0f, Vector3.one);
            if (rimMesh == null) rimMesh = MeshKit.Arc(1.3f, 1.42f, 0f, Tunnel.TwoPi, 48, 0.16f);
            g.Add("Rim", rimMesh, Steel, trim * 0.25f, Vector3.zero, 0f, Vector3.one);
            g.Show();
            return g;
        }

        /// <summary>Parallel girders right across the tunnel, each at an offset from the centre (0 is through it).</summary>
        public static BarGate Girders(Transform parent, float angle, float speed, float spin, params float[] offsets)
        {
            BarGate g = New(parent, "Girders", speed, spin, angle, 300);
            foreach (float o in offsets) g.AddBar(new Vector2(-Chord(o), o), new Vector2(Chord(o), o), 0.075f);
            g.Show();
            return g;
        }

        /// <summary>A frame of bars with this many sides, turning: fly through the middle or the corners.</summary>
        public static BarGate Frame(Transform parent, int sides, float offset, float speed, float spin)
        {
            BarGate g = New(parent, "Frame", speed, spin, Random.value * Tunnel.TwoPi, 350);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Tunnel.TwoPi / sides;
                Vector2 n = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), along = new Vector2(-n.y, n.x);
                g.AddBar(n * offset - along * Chord(offset), n * offset + along * Chord(offset), 0.07f);
            }
            g.Show();
            return g;
        }

        /// <summary>Start it here instead of out past the vanishing point: a boss threw it. It fades in as it leaves.</summary>
        public BarGate From(float depth) { z = depth; age = 0f; Show(); return this; }

        static float Chord(float offset) => Mathf.Sqrt(Mathf.Max(0.1f, Reach * Reach - offset * offset));

        void AddBar(Vector2 a, Vector2 b, float half)
        {
            bars.Add(new Bar { A = a, B = b, Half = half });
            Vector2 d = b - a;
            float len = d.magnitude, deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Vector2 mid = (a + b) * 0.5f, side = new Vector2(-d.y, d.x) / len;
            Mesh box = MeshKit.Box(Vector3.one);
            Add("Beam", box, Steel, Steel * 0.25f, mid, deg, new Vector3(len, half * 2f, 0.16f));
            for (int s = -1; s <= 1; s += 2)
                Add("Edge", box, Hot * 2.8f, Color.black, (Vector3)(mid + side * half * s) + new Vector3(0f, 0f, -0.07f), deg, new Vector3(len, 0.022f, 0.06f));
            // Cross-braces, so the girder's speed and turn read.
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.24f));
            for (int i = 0; i < n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (i + 0.5f) / n);
                Add("Brace", box, new Color(0.75f, 0.55f, 0.12f), new Color(0.3f, 0.2f, 0.02f), (Vector3)p + new Vector3(0f, 0f, -0.09f), deg + 45f, new Vector3(half * 1.9f, 0.035f, 0.02f));
            }
        }

        void Add(string name, Mesh mesh, Color color, Color glow, Vector3 at, float deg, Vector3 scale)
        {
            bool unlit = color.maxColorComponent > 1f;
            GameObject go = MeshKit.Make(name, mesh, unlit ? Look.Glow(color / color.maxColorComponent, color.maxColorComponent) : Look.Lit(color, 0.25f), pivot);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, deg);
            go.transform.localScale = scale;
            renderers.Add(go.GetComponent<MeshRenderer>());
            colors.Add(color);
            glows.Add(glow);
        }

        void Show()
        {
            float f = FadeAt(z) * Mathf.Clamp01(age / 0.4f), dim = PassDim(z), key = f * dim;
            if (Mathf.Abs(key - shown) < 0.01f) return;
            shown = key;
            for (int i = 0; i < renderers.Count; i++) Look.Fade(renderers[i], DimGlow(colors[i], dim), glows[i] * dim, Mathf.Min(f, 0.999f));
        }

        public override void Tick(float dt, Game game)
        {
            z -= speed * dt;
            age += dt;
            rot = Tunnel.Wrap(rot + spin * dt);
            float scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * scale;
            pivot.localRotation = Quaternion.Euler(0f, 0f, rot * Mathf.Rad2Deg);
            Show();
            if (Cross(game, z, 0.8f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.1f);
                game.AddScore(points, game.Player.Position);
                Juice.I.Shake(0.12f);
            }
            if (z < -12f) Remove();
        }

        protected override bool Touches(Vector2 p, float hull) => Hits(p, hull, rot);

        bool Hits(Vector2 p, float hull, float at)
        {
            float c = Mathf.Cos(-at), s = Mathf.Sin(-at);
            p = new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
            if (p.magnitude < hub + hull) return true;
            foreach (Bar b in bars)
                if (Tunnel.SegmentDistance(b.A, b.B, p) < b.Half + hull) return true;
            return false;
        }

        public override bool Threatens(float angle, float within)
            => z > -1.5f && z < speed * within
               && Hits(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.05f, rot + spin * Mathf.Max(0f, z) / speed);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!(prevZ <= z && zz >= z) || !Hits(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0f, rot)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), new Color(1f, 0.7f, 0.4f), 2);
            return true;
        }
    }
}
