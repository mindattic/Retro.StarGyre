using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A corridor you fly down (RSG-T89): solid walls close on the ring and leave a lane, and the lane bends round it
    /// for as long as the corridor lasts. The walls are the walls: touch them and the ship is gone. A stretch can have
    /// a second lane straight across the tunnel, and a lane can come to a dead end, which leaves only the other one -
    /// a barrel roll away, through the open middle.
    /// </summary>
    public sealed class Corridor : Hazard
    {
        const float Step = 4f;                      // each slab's length along the tunnel
        const float Inner = 0.84f, Outer = 1.5f;    // the walls' reach across the ring, in units of the cone's radius
        const int Quant = 3;                        // lane half-widths are rounded to this many degrees, so meshes are shared

        sealed class Slab
        {
            public float Along, Centre;
            public int HalfDeg;                     // 0: that lane is shut
            public bool Twin;
            public Transform T;
            public MeshRenderer Wall, EdgeA, EdgeB;
            public Color Base;
            public float Shown = -1f;
        }

        readonly List<Slab> slabs = new List<Slab>();
        float head, speed;                          // head: depth of the corridor's mouth
        float centre;
        int lastHalf = 72;
        Color wall, edge;
        bool touched;

        static readonly Dictionary<int, Mesh> walls = new Dictionary<int, Mesh>(), edgesOne = new Dictionary<int, Mesh>();

        /// <summary>A corridor whose mouth opens on startAngle. Add its stretches, then hand it to the game.</summary>
        public static Corridor Create(Transform parent, float startAngle, float speed, Color wall, Color edge)
        {
            var go = new GameObject("Corridor");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Corridor>();
            c.centre = startAngle;
            c.speed = speed;
            c.wall = wall;
            c.edge = edge;
            c.head = SpawnZ;
            return c;
        }

        /// <summary>A stretch of one lane: seconds long, turning by turn radians, narrowing or widening to halfDeg.</summary>
        public Corridor Lane(float seconds, float turn, int halfDeg) => Add(seconds, turn, halfDeg, false);

        /// <summary>A stretch with a second lane straight across the tunnel.</summary>
        public Corridor Twin(float seconds, float turn, int halfDeg) => Add(seconds, turn, halfDeg, true);

        /// <summary>The lane you are most likely in ends; the one across the tunnel goes on. Put it after a Twin.</summary>
        public Corridor DeadEnd(float seconds, float turn, int halfDeg)
        {
            centre += Mathf.PI;
            return Add(seconds, turn, halfDeg, false);
        }

        Corridor Add(float seconds, float turn, int halfDeg, bool twin)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * speed / Step));
            int from = lastHalf;
            for (int i = 0; i < n; i++)
            {
                float k = (i + 1f) / n;
                centre += turn / n;
                int half = Mathf.Max(Quant, Mathf.RoundToInt(Mathf.Lerp(from, halfDeg, Mathf.Min(1f, k * 2f)) / Quant) * Quant);
                Make(half, twin);
            }
            lastHalf = halfDeg;
            return this;
        }

        void Make(int half, bool twin)
        {
            int key = half * 2 + (twin ? 1 : 0), index = slabs.Count;
            if (!walls.TryGetValue(key, out Mesh wm) || wm == null) walls[key] = wm = WallMesh(half, twin);
            if (!edgesOne.TryGetValue(half, out Mesh em) || em == null) edgesOne[half] = em = EdgeMesh(half);
            var s = new Slab { Along = index * Step, Centre = Tunnel.Wrap(centre), HalfDeg = half, Twin = twin };
            // Alternate slabs a shade apart: the banding is what shows the speed.
            s.Base = wall * (index % 2 == 0 ? 1f : 0.72f);
            s.Base.a = 1f;
            GameObject go = MeshKit.Make("Slab", wm, Skins.Grown(Surface.Plate, s.Base, 7f, 0.25f, edge * 0.7f), transform);
            s.T = go.transform;
            s.Wall = go.GetComponent<MeshRenderer>();
            s.T.localRotation = Quaternion.Euler(0f, 0f, s.Centre * Mathf.Rad2Deg);
            s.EdgeA = MeshKit.Make("Edge", em, Look.Glow(edge, 2.2f), s.T).GetComponent<MeshRenderer>();
            if (twin)
            {
                s.EdgeB = MeshKit.Make("Edge", em, Look.Glow(edge, 2.2f), s.T).GetComponent<MeshRenderer>();
                s.EdgeB.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }
            go.SetActive(false);
            slabs.Add(s);
        }

        static Mesh WallMesh(int halfDeg, bool twin)
        {
            float h = halfDeg * Mathf.Deg2Rad;
            var parts = new List<CombineInstance>();
            int arcs = twin ? 2 : 1;
            float sweep = Tunnel.TwoPi / arcs - h * 2f;
            for (int i = 0; i < arcs; i++)
                parts.Add(new CombineInstance { mesh = MeshKit.Arc(Inner, Outer, h + i * Mathf.PI, sweep, Mathf.Max(4, Mathf.RoundToInt(sweep * 5f)), 0.9f), transform = Matrix4x4.identity });
            var m = new Mesh { name = "corridor" };
            m.CombineMeshes(parts.ToArray(), true, false);
            foreach (CombineInstance p in parts) Destroy(p.mesh);
            return m;
        }

        /// <summary>The two lit corners of a lane.</summary>
        static Mesh EdgeMesh(int halfDeg)
        {
            float h = halfDeg * Mathf.Deg2Rad;
            var parts = new CombineInstance[2];
            for (int i = 0; i < 2; i++)
                parts[i] = new CombineInstance { mesh = MeshKit.Arc(Inner - 0.01f, Outer * 0.86f, i == 0 ? h - 0.012f : -h - 0.012f, 0.024f, 1, 0.92f), transform = Matrix4x4.identity };
            var m = new Mesh { name = "corridor edge" };
            m.CombineMeshes(parts, true, false);
            foreach (CombineInstance p in parts) Destroy(p.mesh);
            return m;
        }

        protected override float SolidInner => Inner;
        protected override float SolidOuter => Outer;

        static bool Blocked(Slab s, float angle, float margin = 0f)
        {
            float d = Mathf.Abs(Tunnel.Delta(s.Centre, angle)), h = s.HalfDeg * Mathf.Deg2Rad - margin;
            return d > h && !(s.Twin && Mathf.PI - d < h);
        }

        Slab testing;
        protected override bool Solid(float angle) => Blocked(testing, angle);

        public override void Tick(float dt, Game game)
        {
            head -= speed * dt;
            PlayerShip ship = game.Player;
            float shipZ = ship.Position.z;
            for (int i = 0; i < slabs.Count; i++)
            {
                Slab s = slabs[i];
                float z = head + s.Along;
                bool on = z < SpawnZ && z > -11f;
                if (s.T.gameObject.activeSelf != on) s.T.gameObject.SetActive(on);
                if (!on) continue;
                float scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
                s.T.localPosition = new Vector3(0f, 0f, z);
                s.T.localScale = new Vector3(scale, scale, Step);
                Fade(s, z);
                if (ship.Alive && Mathf.Abs(z - shipZ) < Step * 0.5f + speed * dt * 0.5f)
                {
                    testing = s;
                    Vector3 at = ship.Position;
                    if (Touches(new Vector2(at.x, at.y) / scale, HullHalf / scale))
                    {
                        if (SelfTest.Active && !touched)
                            Debug.Log($"[StarGyre] corridor touch: slab {i}/{slabs.Count} half {s.HalfDeg} twin {s.Twin} off {Tunnel.Delta(s.Centre, ship.Angle) * Mathf.Rad2Deg:0} rolling {ship.Rolling} bar {ship.RollReady01:0.00}");
                        touched = true;
                        game.PlayerCrash();
                    }
                }
            }
            if (slabs.Count == 0 || head + slabs[slabs.Count - 1].Along < -11f)
            {
                if (SelfTest.Active) Debug.Log("[StarGyre] corridor " + (touched ? "hit" : "clean"));
                if (ship.Alive && !touched)
                {
                    AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.9f);
                    game.AddScore(2500, ship.Position);
                    game.ShowBanner("", "Clean run  +2,500", 1.4f);
                }
                Remove();
            }
        }

        void Fade(Slab s, float z)
        {
            float f = FadeAt(z), dim = PassDim(z), key = f * dim;
            if (Mathf.Abs(key - s.Shown) < 0.01f) return;
            s.Shown = key;
            Look.Fade(s.Wall, s.Base, s.Base * 0.3f, Mathf.Min(f, 0.999f));
            Look.Fade(s.EdgeA, edge * 2.2f, Color.black, Mathf.Min(key, 0.999f));
            if (s.EdgeB != null) Look.Fade(s.EdgeB, edge * 2.2f, Color.black, Mathf.Min(key, 0.999f));
        }

        public override bool Threatens(float angle, float within)
        {
            // Close by, the walls themselves. Further on the lane turns under you, so follow the one this angle is in,
            // slab by slab: it is only a threat if it comes to a dead end.
            float near = speed * Mathf.Min(within, 0.35f), far = speed * Mathf.Min(within, 1.2f), lane = float.NaN;
            foreach (Slab s in slabs)
            {
                float z = head + s.Along;
                if (z < -Step) continue;
                if (z > far) break;
                if (z < near && Blocked(s, angle, 0.15f)) return true;
                float from = float.IsNaN(lane) ? angle : lane, reach = float.IsNaN(lane) ? s.HalfDeg * Mathf.Deg2Rad : 0.4f;
                if (Mathf.Abs(Tunnel.Delta(s.Centre, from)) < reach) lane = s.Centre;
                else if (s.Twin && Mathf.Abs(Tunnel.Delta(s.Centre + Mathf.PI, from)) < reach) lane = Tunnel.Wrap(s.Centre + Mathf.PI);
                else return true;
            }
            return false;
        }

        public override float LaneAt(float angle)
        {
            foreach (Slab s in slabs)
            {
                float z = head + s.Along;
                if (z < speed * 0.15f) continue;
                if (z > speed * 0.5f) break;
                return s.Twin && Mathf.Abs(Tunnel.Delta(s.Centre, angle)) > Mathf.PI * 0.5f ? Tunnel.Wrap(s.Centre + Mathf.PI) : s.Centre;
            }
            return float.NaN;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Slab s in slabs)
            {
                float z = head + s.Along;
                if (z < prevZ || z > zz || !Blocked(s, angle)) continue;
                Effects.I.Sparks(Tunnel.Point(angle, z), edge, 2);
                return true;
            }
            return false;
        }
    }
}
