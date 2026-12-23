using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What a wave is made of and how it behaves (RSG-T15). Pattern letters: D drone, W weaver, G gunner, B bruiser.</summary>
    public sealed class WaveSpec
    {
        public string Pattern = "DDDDDDDD";
        public int Streams = 2;
        public float SpawnGap = 0.14f;
        public float SpinTurns = 1.1f;
        public float EnterTime = 2.7f;
        public float SwoopZ = 4.5f;
        public float HoldZ = 10f;
        public bool TwoRings;
        public float FormationSpin = 0.22f;
        public float DiveEvery = 2.6f;
        public float DiveTime = 1.9f;
        public float FireEvery = 2.8f;
        public float ShotSpeed = 15f;
        public bool FireWhileEntering;
        public float TimeLimit = 20f;
        public EntryFrom From;          // RSG-T179
        public bool Bonus;

        public static EnemyKind KindOf(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'W': return EnemyKind.Weaver;
                case 'G': return EnemyKind.Gunner;
                case 'B': return EnemyKind.Bruiser;
                case '*': return EnemyKind.Gold;
                case 'H': return EnemyKind.Whale;    // themed kinds (RSG-T58..T61)
                case 'A': return EnemyKind.Angler;
                case 'E': return EnemyKind.Germ;
                case 'U': return EnemyKind.Bug;
                case 'L': return EnemyKind.Leech;
                case 'P': return EnemyKind.Pincer;
                case 'C': return EnemyKind.Claw;
                case 'R': return EnemyKind.Crane;
                case 'T': return EnemyKind.Turret;   // the ship graveyard (RSG-T63)
                case 'S': return EnemyKind.Scrap;
                case 'F': return EnemyKind.Frost;
                case 'I': return EnemyKind.Glacier;
                case 'M': return EnemyKind.Ember;
                case 'V': return EnemyKind.Magmite;
                case 'J': return EnemyKind.Wasp;
                case 'O': return EnemyKind.Spore;
                case 'N': return EnemyKind.Sentry;
                case 'K': return EnemyKind.Mech;
                case 'Q': return EnemyKind.Guard;
                case 'X': return EnemyKind.Mine;
                case '1': return EnemyKind.Cog;      // sectors 16-20 (RSG-T91)
                case '2': return EnemyKind.Welder;
                case '3': return EnemyKind.Racer;
                case '4': return EnemyKind.Enforcer;
                case '5': return EnemyKind.Wisp;
                case '6': return EnemyKind.Hulk;
                case '7': return EnemyKind.Prism;
                case '8': return EnemyKind.Mirror;
                case '9': return EnemyKind.Shade;
                case '0': return EnemyKind.Herald;
                default: return EnemyKind.Drone;
            }
        }
    }

    /// <summary>A wave in play: its members and the shared formation motion.</summary>
    public sealed class WaveRun
    {
        public readonly WaveSpec Spec;
        public readonly List<Enemy> Members = new List<Enemy>();
        public float FormationRot;
        public float Breath;
        public int Killed;
        public WaveRun(WaveSpec spec) { Spec = spec; }

        public int Alive
        {
            get
            {
                int n = 0;
                foreach (Enemy e in Members) if (e != null && !e.Dead) n++;
                return n;
            }
        }
    }

    /// <summary>Something that isn't an enemy but still kills: asteroids and walls (RSG-T24, RSG-T25).</summary>
    public abstract class Hazard : MonoBehaviour
    {
        public bool Dead { get; protected set; }
        public abstract void Tick(float dt, Game game);
        /// <summary>True if the shot is stopped here.</summary>
        public abstract bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game);
        public void Remove() { Dead = true; Destroy(gameObject); }

        // ---- running into things (RSG-T88)
        // Everything solid is judged the same way: against where the ship really is (mid-roll too), over the whole
        // depth of the obstacle and the width of the hull, not at one instant against one angle. A roll dodges shots,
        // not metal: only the respawn shield lets the ship through.

        /// <summary>Half the ship's width, a little forgiving at the wing tips.</summary>
        public const float HullHalf = 0.5f;

        protected enum Pass { Coming, Cleared, Gone }

        float lastGap = float.MaxValue;
        bool settled, touched;

        /// <summary>The solid ring between these radii (in units of the cone's radius) is what a ship can hit.</summary>
        protected virtual float SolidInner => 0.3f;
        protected virtual float SolidOuter => 1.3f;
        /// <summary>Is there something solid at this angle, between SolidInner and SolidOuter?</summary>
        protected virtual bool Solid(float angle) => false;

        /// <summary>Does the obstacle touch a hull at p (across the tunnel, in units of the cone's radius)?</summary>
        protected virtual bool Touches(Vector2 p, float hull)
        {
            float r = p.magnitude;
            if (r < SolidInner - hull || r > SolidOuter + hull) return false;
            float a = Mathf.Atan2(p.y, p.x), w = Mathf.Atan(hull / Mathf.Max(0.08f, r));
            return Solid(a) || Solid(a - w) || Solid(a + w);
        }

        /// <summary>
        /// Call each frame with the obstacle's depth and half its thickness: crashes the ship if they meet, and says
        /// Cleared once, when the obstacle has gone by without touching it.
        /// </summary>
        protected Pass Cross(Game game, float z, float halfDepth)
        {
            PlayerShip ship = game.Player;
            float gap = z - ship.Position.z, was = lastGap;
            lastGap = gap;
            if (settled) return Pass.Gone;
            if (gap > halfDepth) return Pass.Coming;
            if (ship.Alive && was > -halfDepth)
            {
                float scale = Tunnel.ConeRadius(Mathf.Max(0f, z));
                Vector3 at = ship.Position;
                if (Touches(new Vector2(at.x, at.y) / scale, HullHalf / scale)) { touched = true; game.PlayerCrash(); }
            }
            if (gap > -halfDepth) return Pass.Coming;
            settled = true;
            return ship.Alive && !touched ? Pass.Cleared : Pass.Gone;
        }

        /// <summary>Would it hit a ship sitting at this angle within so many seconds? The autopilot steers by it.</summary>
        public virtual bool Threatens(float angle, float within) => false;

        /// <summary>Where the autopilot should steer from this angle to stay in a lane; NaN when there is none to follow.</summary>
        public virtual float LaneAt(float angle) => float.NaN;

        // Hazards arrive out of the dark (RSG-T54): they start past the vanishing point and fade from black to
        // their colour over FadeDepth, so none pops into view. The veil (RSG-T144) hides them at that distance; fading to
        // black on top of it cut dark holes in a bright sky, so they start at half colour.
        public const float SpawnZ = Tunnel.FarZ + 20f;
        const float FadeDepth = 50f;
        protected static float FadeAt(float z) => 0.5f + 0.5f * Tunnel.EaseInOut((SpawnZ - z) / FadeDepth);

        /// <summary>How bright a wall's glow should be at depth z: full until just ahead of the ring, easing to a
        /// quarter well behind it, so HDR edges sweeping past the lens don't bloom out the frame (RSG-T81).</summary>
        protected static float PassDim(float z) => Mathf.Lerp(0.25f, 1f, Mathf.Clamp01((z + 4f) / 8f));

        /// <summary>A glow piece's HDR colour (any channel over 1) scaled by dim; plain lit colours are left alone.</summary>
        protected static Color DimGlow(Color c, float dim)
        {
            if (c.maxColorComponent <= 1f) return c;
            Color d = c * dim; d.a = c.a;
            return d;
        }
    }

    /// <summary>A tumbling rock curving in from wide of the middle onto its angle (RSG-T179). Small ones break; big ones take a beating.</summary>
    public sealed class Asteroid : Hazard
    {
        float angle, z, speed, radius;
        int hp, points;
        Vector3 spin;
        Transform model;
        MeshRenderer rockR, veinR;
        Color rockColor;
        float shownFade = -1f;
        static readonly Color VeinColor = new Color(0.4f, 1f, 0.8f) * 1.6f;

        public static Asteroid Create(Transform parent, float angle, bool big, float speed)
        {
            var go = new GameObject(big ? "Big Rock" : "Rock");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<Asteroid>();
            a.angle = angle;
            a.z = SpawnZ;
            a.speed = speed;
            a.radius = big ? 1.25f : 0.7f;
            a.hp = big ? 9 : 2;
            a.points = big ? 600 : 150;
            Color c = big ? new Color(0.48f, 0.42f, 0.4f) : new Color(0.58f, 0.5f, 0.44f);
            a.rockColor = c;
            a.model = MeshKit.Child(go.transform, "Rock", MeshKit.Ico(a.radius, 1, 0.28f, Random.Range(0, 6)), Skins.Of(Surface.Rock, c, a.radius * 3.4f), Vector3.zero, Random.rotation.eulerAngles).transform;
            a.rockR = a.model.GetComponent<MeshRenderer>();
            a.veinR = MeshKit.Child(a.model, "Vein", MeshKit.Octa(a.radius * 0.35f, a.radius * 0.2f, a.radius * 0.6f), Look.Glow(new Color(0.4f, 1f, 0.8f), 1.6f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            a.ShowFade();
            a.spin = Random.insideUnitSphere * 140f;
            go.transform.position = Entries.Drift(angle, a.z);
            return a;
        }

        public override void Tick(float dt, Game game)
        {
            z -= speed * dt;
            angle += Mathf.Sin(z * 0.05f) * 0.15f * dt;
            transform.position = Entries.Drift(angle, z);
            ShowFade();
            model.Rotate(spin * dt, Space.Self);
            PlayerShip ship = game.Player;
            if (ship.Alive && !ship.Shielded && Vector3.Distance(transform.position, ship.Position) < radius + 0.45f)
            {
                game.PlayerCrash();
                Effects.I.Burst(transform.position, new Color(0.7f, 0.6f, 0.5f), 1.5f);
                Remove();
                return;
            }
            if (z < -6f) Remove();
        }

        public override bool Threatens(float a, float within)
            => z > -1f && z < speed * within && Mathf.Abs(Tunnel.Delta(angle, a)) < (radius + 0.6f) / Tunnel.RingRadius;

        void ShowFade()
        {
            float f = FadeAt(z);
            if (Mathf.Abs(f - shownFade) < 0.01f && f < 1f) return;
            if (f >= 1f && shownFade >= 1f) return;
            shownFade = f;
            Look.Fade(rockR, rockColor, Color.black, f);
            Look.Fade(veinR, VeinColor, Color.black, f);
        }

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (Tunnel.SegmentDistance(p0, p1, transform.position) > radius + 0.15f) return false;
            hp -= damage;
            if (hp <= 0)
            {
                // Split along its own faces (RSG-T177); stone doesn't burn, so no fire.
                Breakup.I.Wreck(model, transform.position, new Vector3(0f, 0f, -speed * 0.35f), 0.9f, 1.3f, 0f, radius > 1f ? 16 : 9, 0f);
                Effects.I.Burst(transform.position, new Color(0.75f, 0.65f, 0.55f), radius * 1.6f, 12, false);
                AudioHub.I.Play(Sfx.Boom, 0.5f, radius > 1f ? 0.8f : 1.1f);
                game.AddScore(points, transform.position);
                Remove();
            }
            else
            {
                Effects.I.Sparks(Vector3.Lerp(p0, p1, 0.5f), new Color(1f, 0.8f, 0.5f), 3);
                AudioHub.I.Play(Sfx.Hit, 0.3f, 0.7f);
            }
            return true;
        }
    }

    /// <summary>
    /// A wall flying out of the tunnel that covers part of the ring (RSG-T24, RSG-T25). A half-ring barrier covers
    /// 180 degrees, so the fastest way past is a barrel roll to the open side; a bulkhead covers all but a window,
    /// which can shrink as it closes in and drift around the ring. It kills a ship that touches it, and blocks shots.
    /// </summary>
    public sealed class ArcWall : Hazard
    {
        float z, speed, centre, rotSpeed, halfStart, halfEnd;
        float half;
        Transform pivot;
        Transform edgeA, edgeB;
        Color color;
        MeshFilter slab;
        MeshRenderer slabR, edgeAR, edgeBR;
        float shownFade = -1f;
        static readonly Color EdgeColor = Look.Danger * 3f;

        /// <summary>
        /// centre: middle of the solid part; halfWidth: solid half-angle at the player (halfStart while far away);
        /// rotSpeed: how fast the whole wall turns.
        /// </summary>
        public static ArcWall Create(Transform parent, float centre, float halfStart, float halfEnd, float speed, float rotSpeed, Color color)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<ArcWall>();
            w.centre = centre;
            w.halfStart = halfStart;
            w.halfEnd = halfEnd;
            w.half = halfStart;
            w.speed = speed;
            w.rotSpeed = rotSpeed;
            w.color = color;
            w.z = SpawnZ;   // beyond the vanishing point it is a black speck, then it grows out of the dark
            w.pivot = new GameObject("Pivot").transform;
            w.pivot.SetParent(go.transform, false);
            GameObject s = MeshKit.Make("Slab", null, Skins.Grown(Surface.Plate, color, 0.95f, 0.6f, color * 1.6f + Color.white * 0.3f), w.pivot);
            w.slab = s.GetComponent<MeshFilter>();
            w.edgeA = MeshKit.Make("Edge A", MeshKit.Box(new Vector3(0.06f, 1f, 0.5f)), Look.Glow(Look.Danger, 3f), w.pivot).transform;
            w.edgeB = MeshKit.Make("Edge B", MeshKit.Box(new Vector3(0.06f, 1f, 0.5f)), Look.Glow(Look.Danger, 3f), w.pivot).transform;
            w.slabR = s.GetComponent<MeshRenderer>();
            w.edgeAR = w.edgeA.GetComponent<MeshRenderer>();
            w.edgeBR = w.edgeB.GetComponent<MeshRenderer>();
            w.Rebuild();
            w.ShowFade();
            return w;
        }

        int builtKey = -1;

        void Rebuild()
        {
            int key = Mathf.RoundToInt(half * 60f);
            if (key == builtKey) return;
            builtKey = key;
            if (slab.sharedMesh != null) Destroy(slab.sharedMesh);
            int segs = Mathf.Max(4, Mathf.RoundToInt(half * 2f * 9f));
            // Unit-scale ring segment: inner 0.18 .. outer 1.3 of the cone radius, so it covers the ring with margin.
            slab.sharedMesh = MeshKit.Arc(0.18f, 1.3f, -half, half * 2f, segs, 0.06f);
            float mid = (0.18f + 1.3f) * 0.5f, len = 1.3f - 0.18f;
            edgeA.localPosition = new Vector3(Mathf.Cos(-half) * mid, Mathf.Sin(-half) * mid, -0.04f);
            edgeA.localRotation = Quaternion.Euler(0, 0, -half * Mathf.Rad2Deg - 90f);
            edgeA.localScale = new Vector3(1f, len, 0.2f);
            edgeB.localPosition = new Vector3(Mathf.Cos(half) * mid, Mathf.Sin(half) * mid, -0.04f);
            edgeB.localRotation = Quaternion.Euler(0, 0, half * Mathf.Rad2Deg - 90f);
            edgeB.localScale = new Vector3(1f, len, 0.2f);
        }

        // The slab's arc mesh is this wall's own; destroying the object doesn't free it.
        void OnDestroy() { if (slab != null && slab.sharedMesh != null) Destroy(slab.sharedMesh); }

        public float Z => z;
        public bool Covers(float angle) => Mathf.Abs(Tunnel.Delta(centre, angle)) < half;

        public override void Tick(float dt, Game game)
        {
            z -= speed * dt;
            centre = Tunnel.Wrap(centre + rotSpeed * dt);
            float closing = Mathf.Clamp01(1f - (z - 18f) / (Tunnel.FarZ - 20f));
            half = Mathf.Lerp(halfStart, halfEnd, Tunnel.EaseInOut(closing));
            Rebuild();
            float scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = new Vector3(scale, scale, scale * 4f);
            pivot.localRotation = Quaternion.Euler(0, 0, centre * Mathf.Rad2Deg);
            ShowFade();

            if (Cross(game, z, 1f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f);
                game.AddScore(250, game.Player.Position);
                Juice.I.Shake(0.12f);
            }
            if (z < -12f) Remove();
        }

        void ShowFade()
        {
            float f = FadeAt(z);
            float edge = f * PassDim(z);
            if (Mathf.Abs(edge - shownFade) < 0.01f && (edge < 1f || shownFade >= 1f)) return;
            shownFade = edge;
            Look.Fade(slabR, color, color * 0.7f, f);
            Look.Fade(edgeAR, EdgeColor, Color.black, edge);
            Look.Fade(edgeBR, EdgeColor, Color.black, edge);
        }

        protected override float SolidInner => 0.18f;
        protected override float SolidOuter => 1.3f;
        protected override bool Solid(float angle) => Covers(angle);
        public override bool Threatens(float angle, float within)
            => z > -1.5f && z < speed * within && Covers(angle - rotSpeed * Mathf.Max(0f, z) / speed);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!(prevZ <= z && zz >= z)) return false;
            if (Mathf.Abs(Tunnel.Delta(centre, angle)) >= half) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), color, 2);
            return true;
        }
    }
}
