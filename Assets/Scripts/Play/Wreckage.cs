using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A jam of wreckage in the ship graveyard (RSG-T63): hull plates, girders and a broken capital-ship section
    /// filling the whole ring but for one narrow opening - tighter than a blockage's - that you have to squeeze
    /// through. It is built as two halves meeting at the opening; a scissoring jam comes in with them apart and
    /// closes them down to the final gap as it nears. The whole jam can turn, so the opening drifts. Like a
    /// bulkhead it kills a ship in the metal as it passes Z = 0 and stops shots. It thins out into a field of its own
    /// debris, drifting with it (RSG-T184).
    /// </summary>
    public sealed class Wreckage : Fixture
    {
        const float Inner = 0.28f, Outer = 1.3f;   // in units of the cone's radius, like ArcWall's slab
        const float Overlap = 0.35f;                 // each half reaches past the far side, hiding the seam there

        float gapCentre, drift, gapHalfEnd, gapHalfStart, gapHalf;
        Transform pivot, sideA, sideB;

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
            w.drift = drift;
            w.pivot = new GameObject("Pivot").transform;
            w.pivot.SetParent(go.transform, false);
            w.sideA = w.BuildSide(1f);
            w.sideB = w.BuildSide(-1f);
            w.Turn();
            new Works(Place.Stuff(Kin.Hull)).Strays(48, 2.3f, 4f).Done("Strays", go.transform).GetComponent<Forged>().Drift = drift >= 0f ? 5f : -5f;
            w.Join(speed);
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
            float half = (Mathf.PI + Overlap) * 0.5f;
            var w = new Works(Place.Stuff(Kin.Hull));
            w.Mass(dir * half, half, Inner, Outer, 2.1f, true);
            // Snapped spines laid across the plating and standing out of it, and a length of capital ship with ports still lit.
            for (int i = 0; i < 4; i++)
            {
                float a = dir * (0.5f + i * 0.72f + Random.Range(-0.15f, 0.15f)), lean = Random.Range(-0.2f, 0.2f);
                w.Strut(i % 2 == 0 ? Works.Body : Works.Dark, Polar(a, 0.42f, -0.2f), Polar(a + lean, Random.Range(1.7f, 2.6f), -0.12f), 0.06f, 0.07f);
                for (int k = 0; k < 5; k++) w.Box(Works.Dark, Polar(a + lean * k * 0.16f, 0.6f + 0.26f * k, -0.2f), a * Mathf.Rad2Deg, new Vector3(0.035f, 0.26f - 0.03f * k, 0.05f));
            }
            float s = dir * Random.Range(1.2f, 2f);
            for (int k = 0; k < 4; k++)
            {
                w.Box(Works.Body, Polar(s, 0.86f + k * 0.42f, -0.18f), s * Mathf.Rad2Deg, new Vector3(0.38f, 0.44f - 0.05f * k, 0.2f));
                w.Box(Works.Dark, Polar(s, 1.07f + k * 0.42f, -0.18f), s * Mathf.Rad2Deg, new Vector3(0.05f, 0.46f - 0.05f * k, 0.24f));
                for (int j = -1; j <= 1; j++) w.Box(Works.Hot, Polar(s + j * 0.09f / (0.86f + k * 0.42f), 0.86f + k * 0.42f, -0.285f), s * Mathf.Rad2Deg, new Vector3(0.05f, 0.022f, 0.012f));
            }
            w.Done("Wreck", side);
            return side;
        }

        static Vector3 Polar(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        /// <summary>Turn the halves so their edges sit at the opening's current half-width either side of it.</summary>
        void Turn()
        {
            pivot.localRotation = Quaternion.Euler(0f, 0f, gapCentre * Mathf.Rad2Deg);
            sideA.localRotation = Quaternion.Euler(0f, 0f, gapHalf * Mathf.Rad2Deg);
            sideB.localRotation = Quaternion.Euler(0f, 0f, -gapHalf * Mathf.Rad2Deg);
        }

        public float Z => Depth;

        /// <summary>Is the ring at this angle filled with wreck (anywhere but the opening)?</summary>
        public bool Covers(float angle) => Mathf.Abs(Tunnel.Delta(gapCentre, angle)) >= gapHalf;

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            gapCentre = Tunnel.Wrap(gapCentre + drift * dt);
            // A scissoring jam closes from its wide start to the final gap between mid-distance and the ring.
            float closing = Mathf.Clamp01(1f - (Depth - 12f) / (Tunnel.FarZ - 30f));
            gapHalf = Mathf.Lerp(gapHalfStart, gapHalfEnd, Tunnel.EaseInOut(closing));
            Turn();

            if (Cross(game, Depth, 1f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 1.1f);
                game.AddScore(300, game.Player.Position);
                Juice.I.Shake(0.14f);
            }
            if (Past) Remove();
        }

        protected override float SolidInner => 0.3f;
        protected override float SolidOuter => 1.3f;
        protected override bool Solid(float angle) => Covers(angle);
        public override bool Threatens(float angle, float within)
            => Depth > -1.5f && Depth < Rush * within && Covers(angle - drift * Mathf.Max(0f, Depth) / Rush);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Meets(Depth, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, new Color(1f, 0.75f, 0.4f), 2);
            return true;
        }
    }
}
