using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A jam of wreckage in the ship graveyard (RSG-T63): hull plates, girders and a broken capital-ship section
    /// filling the whole ring but for one narrow opening - tighter than a blockage's - that you have to squeeze
    /// through. It is built as two halves meeting at the opening; a scissoring jam comes in with them apart and
    /// closes them down to the final gap as it nears. The whole jam can turn, so the opening drifts. Like a
    /// bulkhead it kills a ship in the metal as it passes Z = 0 and stops shots. It arrives out of the dark.
    /// </summary>
    public sealed class Wreckage : Hazard
    {
        const float Inner = 0.28f, Outer = 1.3f;   // in units of the cone's radius, like ArcWall's slab
        const float Overlap = 0.35f;                 // each half reaches past the far side, hiding the seam there
        static readonly Color Hull = new Color(0.4f, 0.38f, 0.42f);
        static readonly Color Crimson = new Color(0.5f, 0.22f, 0.2f);
        static readonly Color Azure = new Color(0.24f, 0.36f, 0.52f);
        static readonly Color Girder = new Color(0.3f, 0.3f, 0.33f);
        static readonly Color EdgeColor = Look.Danger * 3f;
        static readonly Color PortColor = new Color(1f, 0.55f, 0.25f) * 1.6f;

        float z, speed, gapCentre, drift, gapHalfEnd, gapHalfStart, gapHalf;
        bool passed;
        Transform pivot, sideA, sideB;
        readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        readonly List<Color> baseColors = new List<Color>();
        readonly List<Color> emissions = new List<Color>();
        float shownFade = -1f;

        /// <summary>
        /// gapCentre: where the opening is (radians); gapHalfDeg: the opening's final half-width; speed: how fast
        /// it comes; drift: how fast the whole jam turns (radians/s, either way); scissor: the halves start apart
        /// (an opening about twice as wide) and close to the final gap on the way in.
        /// </summary>
        public static Wreckage Create(Transform parent, float gapCentre, float gapHalfDeg, float speed, float drift, bool scissor)
        {
            var go = new GameObject("Wreckage");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<Wreckage>();
            w.gapCentre = gapCentre;
            w.gapHalfEnd = Mathf.Clamp(gapHalfDeg, 8f, 40f) * Mathf.Deg2Rad;
            w.gapHalfStart = scissor ? w.gapHalfEnd * 2.2f : w.gapHalfEnd;
            w.gapHalf = w.gapHalfStart;
            w.speed = speed;
            w.drift = drift;
            w.z = SpawnZ;
            w.pivot = new GameObject("Pivot").transform;
            w.pivot.SetParent(go.transform, false);
            w.sideA = w.BuildSide(1f);
            w.sideB = w.BuildSide(-1f);
            w.Place();
            go.transform.position = new Vector3(0f, 0f, w.z);
            w.ShowFade();
            return w;
        }

        /// <summary>
        /// One half of the jam, in its own frame with the opening's edge at angle 0 and the metal running round
        /// from there (counter-clockwise for dir 1, clockwise for -1) to just past the far side of the ring.
        /// </summary>
        Transform BuildSide(float dir)
        {
            Transform side = new GameObject(dir > 0f ? "Side A" : "Side B").transform;
            side.SetParent(pivot, false);
            float reach = Mathf.PI + Overlap;

            // Hull plates in two rows, each a slab torn at a slightly different angle and depth.
            int plates = 7;
            for (int row = 0; row < 2; row++)
            {
                float r = row == 0 ? 0.52f : 1.02f;
                for (int i = 0; i < plates; i++)
                {
                    float a = dir * (0.08f + (i + 0.5f) / plates * (reach - 0.08f)) + Random.Range(-0.05f, 0.05f) * dir;
                    float arc = reach / plates * r * 1.25f;
                    Color c = (i + row) % 3 == 0 ? Crimson : (i + row) % 3 == 1 ? Azure : Hull;
                    Add(side, "Plate", MeshKit.Box(Vector3.one), Look.Lit(c, 0.15f), c, c * 0.15f,
                        new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(-0.05f, 0.05f)),
                        new Vector3(Random.Range(-8f, 8f), Random.Range(-8f, 8f), a * Mathf.Rad2Deg + 90f + Random.Range(-12f, 12f)),
                        new Vector3(arc, 0.52f, 0.07f));
                }
            }
            // Girders laid across the plates, like the snapped spines of ships.
            for (int i = 0; i < 4; i++)
            {
                float a = dir * Random.Range(0.3f, reach - 0.2f);
                float r = Random.Range(0.45f, 1.1f);
                Add(side, "Girder", MeshKit.Box(Vector3.one), Look.Lit(Girder), Girder, Color.black,
                    new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.08f),
                    new Vector3(0f, 0f, a * Mathf.Rad2Deg + Random.Range(-50f, 50f)),
                    new Vector3(0.06f, Random.Range(0.5f, 0.9f), 0.06f));
            }
            // A broken capital-ship section with a few ports still lit, partway round.
            {
                float a = dir * Random.Range(1.0f, 2.2f);
                Vector3 at = new Vector3(Mathf.Cos(a) * 0.85f, Mathf.Sin(a) * 0.85f, -0.12f);
                Vector3 euler = new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f);
                Add(side, "Section", MeshKit.Box(Vector3.one), Look.Lit(Hull, 0.1f), Hull, Hull * 0.1f, at, euler, new Vector3(0.9f, 0.34f, 0.16f));
                Quaternion q = Quaternion.Euler(euler);
                for (int k = 0; k < 4; k++)
                    Add(side, "Port", MeshKit.Box(Vector3.one), Look.Glow(PortColor, 1f), PortColor, Color.black,
                        at + q * new Vector3(-0.3f + k * 0.2f, 0f, -0.09f), euler, new Vector3(0.07f, 0.36f, 0.03f));
            }
            // The opening's edge, marked in red.
            Add(side, "Edge", MeshKit.Box(new Vector3(0.05f, 1f, 0.3f)), Look.Glow(Look.Danger, 3f), EdgeColor, Color.black,
                new Vector3((Inner + Outer) * 0.5f, 0f, -0.14f), new Vector3(0f, 0f, -90f), new Vector3(1f, Outer - Inner, 1f));
            return side;
        }

        void Add(Transform parent, string name, Mesh mesh, Material mat, Color baseColor, Color emission, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            GameObject go = MeshKit.Make(name, mesh, mat, parent);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            renderers.Add(go.GetComponent<MeshRenderer>());
            baseColors.Add(baseColor);
            emissions.Add(emission);
        }

        /// <summary>Turn the halves so their edges sit at the opening's current half-width either side of it.</summary>
        void Place()
        {
            pivot.localRotation = Quaternion.Euler(0f, 0f, gapCentre * Mathf.Rad2Deg);
            sideA.localRotation = Quaternion.Euler(0f, 0f, gapHalf * Mathf.Rad2Deg);
            sideB.localRotation = Quaternion.Euler(0f, 0f, -gapHalf * Mathf.Rad2Deg);
        }

        public float Z => z;

        /// <summary>Is the ring at this angle filled with wreck (anywhere but the opening)?</summary>
        public bool Covers(float angle) => Mathf.Abs(Tunnel.Delta(gapCentre, angle)) >= gapHalf;

        void ShowFade()
        {
            float f = FadeAt(z), dim = PassDim(z), key = f * dim;
            if (Mathf.Abs(key - shownFade) < 0.01f && (key < 1f || shownFade >= 1f)) return;
            shownFade = key;
            for (int i = 0; i < renderers.Count; i++) Look.Fade(renderers[i], DimGlow(baseColors[i], dim), emissions[i] * dim, dim < 1f ? Mathf.Min(f, 0.999f) : f);   // a full fade drops the block, and the dim with it
        }

        public override void Tick(float dt, Game game)
        {
            float prev = z;
            z -= speed * dt;
            gapCentre = Tunnel.Wrap(gapCentre + drift * dt);
            // A scissoring jam closes from its wide start to the final gap between mid-distance and the ring.
            float closing = Mathf.Clamp01(1f - (z - 12f) / (Tunnel.FarZ - 30f));
            gapHalf = Mathf.Lerp(gapHalfStart, gapHalfEnd, Tunnel.EaseInOut(closing));
            float scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = new Vector3(scale, scale, scale * 3f);
            Place();
            ShowFade();

            PlayerShip ship = game.Player;
            if (!passed && prev > 0.3f && z <= 0.3f)
            {
                passed = true;
                bool inside = ship.Alive && Covers(ship.Angle);
                if (inside) { if (!ship.Invulnerable) game.PlayerHit(); }   // rolling through the solid part earns nothing (RSG-T75)
                else if (ship.Alive)
                {
                    AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.1f);
                    game.AddScore(300, ship.Position);
                    Juice.I.Shake(0.14f);
                }
            }
            if (z < -12f) Remove();
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!(prevZ <= z && zz >= z)) return false;
            if (!Covers(angle)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), new Color(1f, 0.75f, 0.4f), 2);
            return true;
        }
    }
}
