using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A stretch of the ring that changes how the ship flies (RSG-T121): slow, where it crawls, or slick, where it keeps
    /// sliding after you let go. It never kills; what it makes you late for does. It comes out of the deep, lies on the ring
    /// for its time and flies on, flat and streaked and without the hot edges solid things have. A roll goes over it.
    /// </summary>
    public sealed class Patch : Hazard
    {
        const float Rest = 0.6f;            // eases onto the ring, and off it, in this long
        float left, speed, stay, centre, half, drag, slide, was, wash;
        bool slick, known;
        Color color;
        Transform pivot;
        MeshRenderer[] bits;
        Color[] tints;
        Mesh[] made;

        /// <summary>A slow patch halfDeg each side of angle for stay seconds: inside, the ship turns at this share of its speed.</summary>
        public static Patch Slow(Transform parent, Color color, float speed, float angle, float halfDeg = 32f, float stay = 2.5f, float share = 0.35f)
            => New(parent, "Slow Patch", color, speed, angle, halfDeg, stay, false, Mathf.Clamp(share, 0.15f, 1f));

        /// <summary>A slippery patch: inside, the ship takes about glide seconds to answer the stick, and as long to stop.</summary>
        public static Patch Slick(Transform parent, Color color, float speed, float angle, float halfDeg = 32f, float stay = 2.5f, float glide = 0.45f)
            => New(parent, "Slick Patch", color, speed, angle, halfDeg, stay, true, Mathf.Max(0.05f, glide));

        static Patch New(Transform parent, string name, Color color, float speed, float angle, float halfDeg, float stay, bool slick, float drag)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Patch>();
            p.color = color; p.speed = speed; p.centre = angle; p.half = Mathf.Min(150f, halfDeg) * Mathf.Deg2Rad;
            p.stay = stay; p.slick = slick; p.drag = drag;
            p.left = SpawnZ / speed + Rest * 0.5f;
            p.Build();
            p.Draw();
            return p;
        }

        void Build()
        {
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
            pivot.localRotation = Quaternion.Euler(0f, 0f, centre * Mathf.Rad2Deg);
            // Flat bands along the ring: slow lies in three heavy even ones, slick in thin streaks that taper off.
            int rows = slick ? 7 : 3;
            made = new Mesh[rows];
            bits = new MeshRenderer[rows + 1];
            tints = new Color[rows + 1];
            var bed = MeshKit.Arc(0.8f, 1.2f, -half, half * 2f, Mathf.Max(4, Mathf.RoundToInt(half * 14f)), 0.04f);
            bits[rows] = MeshKit.Child(pivot, "Bed", bed, Look.Lit(color * 0.45f, 0.5f), new Vector3(0f, 0f, 0.1f), Vector3.zero).GetComponent<MeshRenderer>();
            tints[rows] = color * 0.45f;
            for (int i = 0; i < rows; i++)
            {
                float r = Mathf.Lerp(0.85f, 1.15f, rows == 1 ? 0.5f : (float)i / (rows - 1)), wide = slick ? 0.012f : 0.035f;
                float h = half * (slick ? Random.Range(0.45f, 0.9f) : 0.94f), mid = slick ? Random.Range(-1f, 1f) * (half - h) : 0f;
                made[i] = Streak(r, wide, mid - h, mid + h);
                bits[i] = MeshKit.Child(pivot, "Streak", made[i], Look.Glow(color, 1.3f), new Vector3(0f, 0f, 0.07f), Vector3.zero).GetComponent<MeshRenderer>();
                tints[i] = color * 1.3f;
            }
            System.Array.Resize(ref made, rows + 1);
            made[rows] = bed;
        }

        /// <summary>A streak along the ring that runs to a sharp point at both ends.</summary>
        static Mesh Streak(float r, float wide, float from, float to)
        {
            const int n = 20;
            var v = new Vector3[n * 2 + 2];
            var tris = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float k = (float)i / n, a = Mathf.Lerp(from, to, k), w = wide * Mathf.Sin(k * Mathf.PI);
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
                v[i * 2] = d * (r - w);
                v[i * 2 + 1] = d * (r + w);
                if (i == n) break;
                int t = i * 6, b = i * 2;
                tris[t] = b; tris[t + 1] = b + 3; tris[t + 2] = b + 1;
                tris[t + 3] = b; tris[t + 4] = b + 2; tris[t + 5] = b + 3;
            }
            var m = new Mesh { name = "streak", vertices = v, triangles = tris };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        void OnDestroy() { if (made != null) foreach (Mesh m in made) if (m != null) Destroy(m); }

        float Z
        {
            get
            {
                if (left >= Rest) return speed * (left - Rest * 0.5f);
                if (left >= 0f) return speed * left * left / (2f * Rest);
                float gone = -left - stay;
                return gone <= 0f ? 0f : gone < Rest ? -speed * gone * gone / (2f * Rest) : -speed * (gone - Rest * 0.5f);
            }
        }

        bool Lying => left <= 0.1f && left > -stay - 0.1f;
        bool Over(float angle) => Mathf.Abs(Tunnel.Delta(centre, angle)) < half;

        public override void Tick(float dt, Game game)
        {
            left -= dt;
            Draw();
            Feel(dt, game.Player);
            if (Z < -12f) Remove();
        }

        void Feel(float dt, PlayerShip ship)
        {
            if (dt <= 0f) return;
            if (!ship.Alive || ship.Rolling) { known = false; slide = 0f; return; }
            float turned = known ? Tunnel.Delta(was, ship.Angle) / dt : 0f;       // how fast it flew this frame by itself
            bool on = Lying && Over(ship.Angle);
            float push = 0f;
            if (on && !slick) push = turned * (drag - 1f);
            else if (slick)
            {
                // What it does lags what was asked of it; off the oil the last of the slide wears away quickly.
                if (!on && Mathf.Abs(slide - turned) < 0.05f) slide = turned;
                else slide = Mathf.Lerp(slide, turned, 1f - Mathf.Exp(-dt / (on ? drag : 0.08f)));
                push = slide - turned;
            }
            if (push != 0f) ship.Drift(Mathf.Clamp(push, -8f, 8f), dt);
            was = ship.Angle;
            known = true;
            wash = Mathf.MoveTowards(wash, on ? 1f : 0f, dt * 5f);
        }

        void Draw()
        {
            float z = Z, scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * scale;
            float f = FadeAt(z), dim = PassDim(z);
            for (int i = 0; i < bits.Length; i++)
            {
                float run = i == bits.Length - 1 ? 1f : 0.6f + 0.4f * Mathf.Sin(left * (slick ? 7f : 2.5f) + i * 1.9f);
                Color c = tints[i] * (dim * run * (1f + 0.5f * wash)); c.a = 1f;
                Look.Fade(bits[i], c, c * 0.5f, Mathf.Min(f, 0.999f));
            }
        }

        /// <summary>Better flown round, but never at the cost of hitting something: with an obstacle close it says nothing.</summary>
        public override bool Threatens(float angle, float within)
        {
            if (left > within || !Over(angle) || left < -stay) return false;
            foreach (Hazard h in Game.I.HazardsView) if (h is Obstacle o && !o.Dead && o.Near(within + 0.5f)) return false;
            return true;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
