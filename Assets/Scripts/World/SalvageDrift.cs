using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Salvage (RSG-T193): torn plates that bosses, the leaders of a wave and the gold of the bonus run leave behind. They fly out, slow
    /// down, and drift to the ring, where flying near one takes it. Dull metal, broad and tumbling, so none looks like a shot. They are
    /// not hazards: nothing here can touch the ship.
    /// </summary>
    public sealed class SalvageDrift : MonoBehaviour
    {
        public static SalvageDrift I { get; private set; }

        const int Most = 40, FromLeaders = 8;
        const float Near = 2.6f;            // how far ahead of the ship it slows to be met

        sealed class Shard
        {
            public Transform T;
            public MeshFilter[] Shape;
            public Vector3 At, Push, Axis;
            public float Age, Wait, Angle, Rate, Taken, Size;
            public bool Live;
        }

        readonly List<Shard> pool = new List<Shard>();
        static Mesh[] plates, edges;
        int stage = -1, led, golds;

        public static SalvageDrift Create(Transform parent)
        {
            var go = new GameObject("Salvage");
            go.transform.SetParent(parent, false);
            return I = go.AddComponent<SalvageDrift>();
        }

        // ---------------------------------------------------------------- what leaves it

        public void From(Enemy e)
        {
            if (!Loadout.Live) return;
            Game g = Game.I;
            if (g.LevelIndex != stage) { stage = g.LevelIndex; led = golds = 0; }
            if (e.Kind == EnemyKind.Gold) { if (++golds % 3 == 0) Drop(e.Pos, 1, 0f); }
            else if (e.Leads && led < FromLeaders) { led += 2; Drop(e.Pos, 2, 0f); }
        }

        public void From(Boss b)
        {
            if (Loadout.Live) Drop(new Vector3(b.transform.position.x, b.transform.position.y, b.CurrentZ), 10, 1.4f);
        }

        /// <summary>So many pieces from here. More than two come to the ring one after another round it, to be swept up in one turn.</summary>
        void Drop(Vector3 from, int many, float wait)
        {
            bool centre = new Vector2(from.x, from.y).sqrMagnitude < 4f;
            float a = centre ? Random.value * Tunnel.TwoPi : Tunnel.AngleOf(from), way = Random.value < 0.5f ? -1f : 1f;
            for (int i = 0; i < many; i++)
            {
                Shard s = Free();
                if (s == null) return;
                s.Live = true;
                s.At = from;
                s.Angle = Tunnel.Wrap(a + way * i * (many > 2 ? 0.5f : 0.22f));
                s.Push = new Vector3(Mathf.Cos(s.Angle), Mathf.Sin(s.Angle), Random.Range(-0.2f, 0.5f)) * Random.Range(3f, 5f);
                s.Wait = wait + (many > 2 ? i * 0.2f : i * 0.1f);
                s.Age = 0f;
                s.Taken = -1f;
                s.Axis = Random.onUnitSphere;
                s.Rate = Random.Range(50f, 120f);
                s.Size = Random.Range(0.85f, 1.15f);
                s.T.localRotation = Random.rotation;
                s.T.localScale = Vector3.zero;
                s.T.localPosition = from;
                int kind = Random.Range(0, plates.Length);
                s.Shape[0].sharedMesh = plates[kind];
                s.Shape[1].sharedMesh = edges[kind];
                s.T.gameObject.SetActive(true);
            }
        }

        Shard Free()
        {
            foreach (Shard s in pool) if (!s.Live) return s;
            if (pool.Count >= Most) return null;
            Shapes();
            var one = new Shard { T = new GameObject("Shard").transform, Shape = new MeshFilter[2] };
            one.T.SetParent(transform, false);
            one.Shape[0] = MeshKit.Make("Plate", plates[0], Skins.Of(Surface.Plate, new Color(0.5f, 0.47f, 0.42f), 0.7f, 0.22f), one.T).GetComponent<MeshFilter>();
            one.Shape[1] = MeshKit.Make("Torn Edge", edges[0], Look.Lit(new Color(0.85f, 0.72f, 0.5f), 0.75f), one.T).GetComponent<MeshFilter>();
            pool.Add(one);
            return one;
        }

        public void Clear()
        {
            foreach (Shard s in pool) { s.Live = false; s.T.gameObject.SetActive(false); }
            stage = -1;
        }

        // ---------------------------------------------------------------- the drift

        public void Tick(float dt, PlayerShip ship)
        {
            float reach = Loadout.SalvageReach;
            foreach (Shard s in pool)
            {
                if (!s.Live) continue;
                s.Age += dt;
                s.T.Rotate(s.Axis * (s.Rate * dt), Space.World);
                float grown = Mathf.SmoothStep(0f, 1f, s.Age / 0.35f) * s.Size;
                if (s.Taken >= 0f)
                {
                    // Taken: it runs in to the ship and is gone under its hull.
                    s.Taken += dt / 0.22f;
                    float k = Mathf.Clamp01(s.Taken);
                    s.At = Vector3.Lerp(s.At, ship.Position, k * k);
                    s.T.localPosition = s.At;
                    s.T.localScale = Vector3.one * (grown * (1f - 0.85f * k));
                    if (k >= 1f) End(s);
                    continue;
                }
                s.Push *= Mathf.Exp(-dt * 1.8f);
                s.At += s.Push * dt;
                float pull = Mathf.Clamp01((s.Age - s.Wait - 0.4f) / 1.2f);
                if (pull > 0f)
                {
                    Vector3 ring = Tunnel.Ring(s.Angle);
                    Vector2 to = Vector2.Lerp(s.At, ring, 1f - Mathf.Exp(-dt * 2.6f * pull));
                    // Quick down the tunnel, slow where it can be met, then on its way.
                    float z = s.At.z, pace = z > Near ? 5f + (z - Near) * 1.5f : z > -1f ? 3f : 3f + (-1f - z) * 6f;
                    s.At = new Vector3(to.x, to.y, z - pace * pull * dt);
                }
                s.T.localPosition = s.At;
                s.T.localScale = Vector3.one * grown;
                if (s.At.z < Tunnel.CameraZ - 2f) { End(s); continue; }
                if (!ship.Alive || !ship.Controllable || pull <= 0f || s.At.z > 5f) continue;
                if ((s.At - ship.Position).sqrMagnitude > reach * reach) continue;
                s.Taken = 0f;
                Save.Gain(1);
                AudioHub.I.Play(Sfx.Ping, 0.22f, 1.5f + 0.1f * Random.value);
            }
        }

        static void End(Shard s) { s.Live = false; s.T.gameObject.SetActive(false); }

        // ---------------------------------------------------------------- the pieces themselves

        // Torn plates seen from above: corners in order. The last side of each is the broken one.
        static readonly Vector2[][] Outlines =
        {
            new[] { new Vector2(-0.55f, -0.25f), new Vector2(0.1f, -0.42f), new Vector2(0.6f, -0.18f), new Vector2(0.42f, 0.24f), new Vector2(0.12f, 0.12f), new Vector2(-0.2f, 0.4f) },
            new[] { new Vector2(-0.5f, -0.4f), new Vector2(0.42f, -0.34f), new Vector2(0.5f, 0.1f), new Vector2(0.05f, 0.05f), new Vector2(-0.12f, 0.46f), new Vector2(-0.4f, 0.2f) },
            new[] { new Vector2(-0.68f, -0.14f), new Vector2(0.55f, -0.26f), new Vector2(0.7f, 0.06f), new Vector2(0.2f, 0.2f), new Vector2(-0.1f, 0.08f), new Vector2(-0.5f, 0.26f) },
        };

        static void Shapes()
        {
            if (plates != null && plates[0] != null) return;
            plates = new Mesh[Outlines.Length];
            edges = new Mesh[Outlines.Length];
            for (int i = 0; i < Outlines.Length; i++)
            {
                Vector2[] o = Outlines[i];
                plates[i] = MeshKit.Keep("salvage plate " + i, () => Plate(o));
                edges[i] = MeshKit.Keep("salvage edge " + i, () => Edge(o));
            }
        }

        // Bent along its middle, with a rib across it: a piece of something that was a hull.
        static Vector3 On(Vector2 p, float h) => new Vector3(p.x, h + 0.28f * Mathf.Abs(p.x) - 0.1f, p.y);

        static Mesh Plate(Vector2[] o)
        {
            var k = new MeshKit();
            const float half = 0.045f;
            Vector3 top = On(Vector2.zero, half), low = On(Vector2.zero, -half);
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % o.Length];
                k.Tri(top, On(a, half), On(b, half), Vector3.up);
                k.Tri(low, On(a, -half), On(b, -half), Vector3.down);
                k.Quad(On(a, half), On(b, half), On(b, -half), On(a, -half), new Vector3(a.x + b.x, 0f, a.y + b.y));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = On(new Vector2(s * 0.16f, -0.3f), half), b = On(new Vector2(s * 0.16f, 0.06f), half), up = Vector3.up * 0.09f, side = Vector3.right * 0.03f;
                k.Quad(a - side, b - side, b + up, a + up, Vector3.left);
                k.Quad(a + side, b + side, b + up, a + up, Vector3.right);
            }
            return k.Build("salvage plate");
        }

        /// <summary>The bright bare metal where it tore: a strip along the last three sides.</summary>
        static Mesh Edge(Vector2[] o)
        {
            var k = new MeshKit();
            for (int i = o.Length - 3; i < o.Length; i++)
            {
                Vector2 a = o[i] * 1.03f, b = o[(i + 1) % o.Length] * 1.03f;
                Vector3 outward = new Vector3(a.x + b.x, 0f, a.y + b.y);
                k.Quad(On(a, 0.05f), On(b, 0.05f), On(b, -0.05f), On(a, -0.05f), outward);
                k.Quad(On(a, 0.05f), On(b, 0.05f), On(b * 0.92f, 0.052f), On(a * 0.92f, 0.052f), Vector3.up);
            }
            return k.Build("salvage edge");
        }
    }
}
