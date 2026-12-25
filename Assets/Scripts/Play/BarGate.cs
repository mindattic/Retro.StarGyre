using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Solid bars across the tunnel (RSG-T89): girders to fly between, frames to thread, and spinning doors - vanes
    /// turning about a hub, with the gaps between them sweeping round the ring. They are the place's own (RSG-T184): crane
    /// booms on their gantries, skyways between towers, masts of dead ships, shafts of crystal; a turning one runs in a track
    /// or drifts with what it broke off. Touch one, rolling or not, and the ship is gone. They stop shots.
    /// </summary>
    public sealed class BarGate : Fixture
    {
        /// <summary>One bar between two points across the tunnel, in units of the cone's radius.</summary>
        struct Bar { public Vector2 A, B; public float Half; }

        const float Reach = 1.34f;          // bars run out past the ring

        readonly List<Bar> bars = new List<Bar>();
        float speed, spin, rot, hub, age = 1f;
        int points;
        bool raised;
        Color? trim;
        Transform pivot;

        static BarGate New(Transform parent, string name, float speed, float spin, float rot, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<BarGate>();
            g.speed = speed; g.spin = spin; g.rot = rot; g.points = points;
            g.pivot = new GameObject("Pivot").transform;
            g.pivot.SetParent(go.transform, false);
            g.Join(speed);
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
            g.trim = trim;
            return g;
        }

        /// <summary>Parallel girders right across the tunnel, each at an offset from the centre (0 is through it).</summary>
        public static BarGate Girders(Transform parent, float angle, float speed, float spin, params float[] offsets)
        {
            BarGate g = New(parent, "Girders", speed, spin, angle, 300);
            foreach (float o in offsets) g.AddBar(new Vector2(-Chord(o), o), new Vector2(Chord(o), o), 0.075f);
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
            return g;
        }

        /// <summary>Start it here instead of out past the vanishing point: a boss threw it. It fades in as it leaves.</summary>
        public BarGate From(float depth) { age = 0f; Launch(speed, depth); return this; }

        static float Chord(float offset) => Mathf.Sqrt(Mathf.Max(0.1f, Reach * Reach - offset * offset));

        void AddBar(Vector2 a, Vector2 b, float half) => bars.Add(new Bar { A = a, B = b, Half = half });

        /// <summary>Made on its first frame, when it is known whether it stands in the scenery or was thrown.</summary>
        void Raise()
        {
            raised = true;
            bool door = hub > 0f;
            Kin kin = door ? Kin.Plate : Place.Beams;
            bool made = kin == Kin.Plate || kin == Kin.Truss || kin == Kin.Tower;
            Stuff stuff = Place.Stuff(kin, null, trim);
            var w = new Works(door ? Place.Stuff(Kin.Truss, null, trim) : stuff);
            w.Turned = rot;
            // What drifts turns with its own roots; what is driven turns in a track, and only its carriages turn with it.
            bool rooted = Riding && (spin == 0f || !made);
            foreach (Bar b in bars)
            {
                w.Beam(b.A, b.B, b.Half, rooted && !door, Place.Far);
                Vector2 d = (b.B - b.A).normalized, n = new Vector2(-d.y, d.x) * b.Half;
                float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                if (!Riding) for (int k = -1; k <= 1; k += 2) w.Strut(Works.Hot, b.A + n * (k * 0.97f), b.B + n * (k * 0.97f), 0.012f, 0.1f);
                if (rooted && !door) continue;
                for (int e = 0; e < 2; e++)
                {
                    Vector2 end = e == 0 ? b.A : b.B;
                    if (end.magnitude > 1f) w.Box(Works.Body, end, deg, new Vector3(0.14f, b.Half * 3.2f, 0.34f)).Box(Works.Dark, end + d * (e == 0 ? 0.09f : -0.09f), deg, new Vector3(0.06f, b.Half * 2.5f, 0.26f));
                }
            }
            if (door)
            {
                Quaternion toCamera = Quaternion.Euler(-90f, 0f, 0f);
                Mesh drum = MeshKit.Keep("door-drum", () => new Sculpt().Lathe(new[] { new Vector2(0.2f, -0.18f), new Vector2(0.2f, 0.13f), new Vector2(0.175f, 0.19f), new Vector2(0f, 0.19f) }, 16, Vector3.zero, Quaternion.identity).Done("door-drum"));
                Mesh cap = MeshKit.Keep("door-cap", () => new Sculpt().Lathe(new[] { new Vector2(0.15f, 0.17f), new Vector2(0.15f, 0.23f), new Vector2(0.115f, 0.27f), new Vector2(0.07f, 0.255f), new Vector2(0.055f, 0.32f), new Vector2(0f, 0.34f) }, 16, Vector3.zero, Quaternion.identity).Done("door-cap"));
                w.Put(Works.Dark, drum, Vector3.zero, toCamera, Vector3.one);
                w.Put(Works.Body, cap, Vector3.zero, toCamera, Vector3.one);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Tunnel.TwoPi / 8f;
                    w.Put(Works.Body, MeshKit.Prism(6, 0.016f, 0.05f), new Vector3(Mathf.Cos(a) * 0.172f, Mathf.Sin(a) * 0.172f, -0.2f), Quaternion.identity, Vector3.one);
                }
                w.Put(Works.Hot, MeshKit.Octa(0.05f, 0.05f, 0.04f), new Vector3(0f, 0f, -0.35f), Quaternion.identity, Vector3.one);
            }
            w.Done("Bars", pivot);
            if (!Riding) return;
            if (door) new Works(stuff).Frame(Place.Reach, Place.Open).Done("Frame", transform);
            else if (made && spin != 0f) new Works(stuff).Track(Place.Far, Random.value).Done("Track", transform);
            if (kin == Kin.Hull || kin == Kin.Crystal || !made) new Works(Place.Stuff(Place.Natural)).Strays(26, 2.75f, 4.2f).Done("Strays", transform).GetComponent<Forged>().Drift = spin >= 0f ? 4f : -4f;
        }

        protected override void Settle()
        {
            base.Settle();
            transform.localScale *= Mathf.Clamp01(0.05f + age / 0.3f);
            if (pivot != null) pivot.localRotation = Quaternion.Euler(0f, 0f, rot * Mathf.Rad2Deg);
        }

        public override void Tick(float dt, Game game)
        {
            if (!raised) Raise();
            age += dt;
            rot = Tunnel.Wrap(rot + spin * dt);
            Fly(dt);
            if (Cross(game, Depth, 0.8f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.1f);
                game.AddScore(points, game.Player.Position);
                Juice.I.Shake(0.12f);
            }
            if (Past) Remove();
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
            => Depth > -1.5f && Depth < Rush * within
               && Hits(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.05f, rot + spin * Mathf.Max(0f, Depth) / Rush);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Meets(Depth, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, new Color(1f, 0.7f, 0.4f), 2);
            return true;
        }
    }
}
