using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A fatty blockage in the eel's gut (RSG-T59): a pale, lumpy mass of fat squeezing down the tunnel that fills
    /// part of the ring - or all of it but for one or two openings you have to orbit round to. Like a bulkhead it
    /// kills a ship inside the fat as it passes Z = 0 and soaks up shots (it can't be shot away); unlike one it is
    /// soft: it wobbles, swells and can creep round the ring. The fat is one mesh of lumps built once, grown out into the
    /// gut's own wall all round, with the openings left out and sores along their edges (RSG-T184).
    /// </summary>
    public sealed class Blockage : Fixture
    {
        const float Inner = 0.3f, Outer = 1.3f;    // in units of the cone's radius, like ArcWall's slab
        static readonly Color FatColor = new Color(0.95f, 0.85f, 0.5f);

        float centre, drift, half, gapHalf, wobblePhase;
        float[] gapOffsets;
        Transform pivot;
        /// <summary>
        /// centre: middle of the fat (radians); halfWidth: how far round it reaches each side (pi fills the ring);
        /// gaps: openings left in it (0-2), spread across the fat; speed: how fast it comes; drift: how fast it
        /// creeps round the ring (radians/s, either way); gapHalfDeg: each opening's half-width.
        /// </summary>
        public static Blockage Create(Transform parent, float centre, float halfWidth, int gaps, float speed, float drift, float gapHalfDeg = 20f)
        {
            var go = new GameObject("Blockage");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Blockage>();
            b.centre = centre;
            b.half = Mathf.Clamp(halfWidth, 0.2f, Mathf.PI);
            b.drift = drift;
            b.gapHalf = gapHalfDeg * Mathf.Deg2Rad;
            b.wobblePhase = Random.value * 10f;
            gaps = Mathf.Clamp(gaps, 0, 2);
            b.gapOffsets = new float[gaps];
            bool full = b.half >= Mathf.PI - 0.01f;
            for (int i = 0; i < gaps; i++)
            {
                // Round a full ring the openings sit apart; in a partial arc, inside it with fat either side.
                float off = full
                    ? Random.value * Tunnel.TwoPi + i * Mathf.PI
                    : (gaps == 1 ? 0f : (i == 0 ? -0.45f : 0.45f)) * b.half + Random.Range(-0.15f, 0.15f) * b.half;
                b.gapOffsets[i] = Tunnel.Wrap(off);
            }
            b.pivot = new GameObject("Pivot").transform;
            b.pivot.SetParent(go.transform, false);
            b.Build(full);
            b.Join(speed);
            return b;
        }

        bool InGap(float offset, float margin)
        {
            for (int i = 0; i < gapOffsets.Length; i++)
                if (Mathf.Abs(Tunnel.Delta(gapOffsets[i], offset)) < gapHalf + margin) return true;
            return false;
        }

        void Build(bool full)
        {
            Stuff flesh = Place.Stuff(Kin.Flesh);
            // The fat between one opening and the next, each piece grown out into the wall.
            var ends = new List<float>();
            var off = new List<float>(gapOffsets);
            off.Sort();
            if (full && off.Count == 0) new Works(flesh).Mass(0f, Mathf.PI, Inner, Outer, 2.5f).Done("Fat", pivot);
            if (!full) ends.Add(-half);
            foreach (float g in off) { ends.Add(g - gapHalf); ends.Add(g + gapHalf); }
            if (!full) ends.Add(half);
            else if (off.Count > 0) { ends.Add(ends[0] + Tunnel.TwoPi); ends.RemoveAt(0); }
            for (int i = 0; i + 1 < ends.Count; i += 2)
                if (ends[i + 1] > ends[i]) new Works(flesh).Mass((ends[i] + ends[i + 1]) * 0.5f, (ends[i + 1] - ends[i]) * 0.5f, Inner, Outer, 2.5f).Done("Fat", pivot);
        }

        /// <summary>Is the ring at this angle filled with fat (not an opening, not past its ends)?</summary>
        /// <summary>The wall's sway off its centre, drawn and tested alike (RSG-T75).</summary>
        float Sway => Mathf.Sin(Time.time * 1.7f + wobblePhase) * 2.5f * Mathf.Deg2Rad;

        public bool Covers(float angle)
        {
            float off = Tunnel.Delta(centre + Sway, angle);
            if (Mathf.Abs(off) >= half) return false;
            return !InGap(off, 0f);
        }

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            centre = Tunnel.Wrap(centre + drift * dt);
            // Soft: it swells and shivers as it squeezes along.
            float swell = 1f + 0.04f * Mathf.Sin(Time.time * 3.1f + wobblePhase);
            transform.localScale = Vector3.Scale(transform.localScale, new Vector3(swell, swell, 1f));
            pivot.localRotation = Quaternion.Euler(0, 0, (centre + Sway) * Mathf.Rad2Deg);

            if (Cross(game, Depth, 1f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.8f);
                game.AddScore(250, game.Player.Position);
                Juice.I.Shake(0.12f);
            }
            if (Past) Remove();
        }

        protected override float SolidInner => Inner;
        protected override float SolidOuter => Outer;
        protected override bool Solid(float angle) => Covers(angle);
        public override bool Threatens(float angle, float within)
            => Depth > -1.5f && Depth < Rush * within && Covers(angle - drift * Mathf.Max(0f, Depth) / Rush);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Meets(Depth, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, FatColor, 2);
            return true;
        }
    }
}
