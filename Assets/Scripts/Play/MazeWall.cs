using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A blast bulkhead in the Iron Citadel's labyrinth (RSG-T74). Gunmetal plates fill the whole ring except
    /// for one or more doorways, each lit at its edges. Pick the right one. A shutter door is a doorway that seals
    /// as the wall nears: its blast plates slide in from the rim while its edge lights race red. It is sealed
    /// before the wall reaches mid-distance, so you have time to switch to another doorway. The whole wall can turn,
    /// so the doorways drift. Like a bulkhead, it kills a ship in the metal as it passes Z = 0 and stops shots.
    /// It turns in a frame that fills the way out to the citadel's own walls (RSG-T184).
    /// </summary>
    public sealed class MazeWall : Fixture
    {
        const int Sectors = 24;                              // the wall is cut into 15-degree sectors
        const float SectorRad = Mathf.PI * 2f / Sectors;
        const float Inner = 0.28f, Outer = 1.3f;
        const float CloseStart = 85f, CloseEnd = 45f;        // a shutter door seals between these distances

        float drift, rot, closeT, clock;
        readonly bool[] open = new bool[Sectors];
        readonly bool[] shutter = new bool[Sectors];         // open sectors that seal on the way in
        Transform pivot;
        readonly List<Transform> shutterPlates = new List<Transform>();
        readonly List<float> shutterAngles = new List<float>();
        readonly List<MeshRenderer> alarmLights = new List<MeshRenderer>();

        /// <summary>
        /// gapCentres: where the doorways are (radians). gapHalfDeg: each doorway's half-width (at least half a
        /// sector). speed: how fast the wall comes. drift: how fast the whole wall turns (radians/s, either way).
        /// shutterIndex: which doorway (an index into gapCentres) seals on the way in; -1 for none. Use it only
        /// when there is another doorway.
        /// </summary>
        public static MazeWall Create(Transform parent, float[] gapCentres, float gapHalfDeg, float speed, float drift, int shutterIndex = -1)
        {
            var go = new GameObject("MazeWall");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<MazeWall>();
            w.drift = drift;
            w.rot = 0f;
            float half = Mathf.Max(gapHalfDeg * Mathf.Deg2Rad, SectorRad * 0.5f);
            for (int g = 0; g < gapCentres.Length; g++)
                for (int s = 0; s < Sectors; s++)
                {
                    if (Mathf.Abs(Tunnel.Delta(gapCentres[g], SectorCentre(s))) > half) continue;
                    w.open[s] = true;
                    if (g == shutterIndex && gapCentres.Length > 1) w.shutter[s] = true;
                }
            // Never seal every doorway: if nothing would stay open, the shutter is cancelled.
            bool anyStays = false;
            for (int s = 0; s < Sectors; s++) if (w.open[s] && !w.shutter[s]) anyStays = true;
            if (!anyStays) System.Array.Clear(w.shutter, 0, Sectors);
            w.pivot = new GameObject("Pivot").transform;
            w.pivot.SetParent(go.transform, false);
            w.Build();
            w.Join(speed);
            return w;
        }

        static float SectorCentre(int s) => (s + 0.5f) * SectorRad;

        void Build()
        {
            Stuff steel = Place.Stuff(Kin.Plate);
            // Each run of closed sectors is one leaf, its ends striped and sealed where the doorways are.
            var w = new Works(steel);
            int first = System.Array.IndexOf(open, true);
            if (first < 0) w.Leaf(0f, Mathf.PI, Inner, Works.Rim - 0.01f);
            for (int i = 1; first >= 0 && i <= Sectors; i++)
            {
                int run = 0;
                while (i + run < Sectors && !open[(first + i + run) % Sectors]) run++;
                if (run == 0) continue;
                w.Leaf((first + i + run * 0.5f) * SectorRad, run * SectorRad * 0.5f, Inner, Works.Rim - 0.01f);
                i += run;
            }
            w.Wedge(Works.Dark, 0f, Tunnel.TwoPi, Inner - 0.05f, Inner + 0.02f, -0.15f, 0.12f);
            w.Done("Doors", pivot);
            new Works(steel).Frame(Place.Reach, Place.Open).Done("Frame", transform);
            // A shutter door's blast plates wait behind the frame until it seals; its lamps race while they run in.
            for (int s = 0; s < Sectors; s++)
            {
                if (!shutter[s]) continue;
                float a = SectorCentre(s);
                Transform t = new Works(steel).Leaf(0f, SectorRad * 0.5f, Inner, Outer, false).Wedge(Works.Trim, -SectorRad * 0.48f, SectorRad * 0.48f, Inner + 0.01f, Inner + 0.1f, -0.13f, 0f).Done("Shutter", pivot).transform;
                t.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                shutterPlates.Add(t);
                shutterAngles.Add(a);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (open[(s + side + Sectors) % Sectors]) continue;
                    float ea = a + side * (SectorRad * 0.5f + 0.045f);
                    for (int k = 0; k < 4; k++)
                        alarmLights.Add(MeshKit.Child(pivot, "Alarm", MeshKit.Octa(0.035f, 0.035f, 0.03f), Look.Glow(new Color(1f, 0.12f, 0.1f), 3f), new Vector3(Mathf.Cos(ea), Mathf.Sin(ea), 0f) * (0.45f + 0.24f * k) + new Vector3(0f, 0f, -0.2f), Vector3.zero).GetComponent<MeshRenderer>());
                }
            }
        }

        public float Z => Depth;

        /// <summary>Is the ring at this angle filled with metal (anywhere but an open doorway)?</summary>
        public bool Covers(float angle)
        {
            int s = Mathf.FloorToInt(Tunnel.Wrap(angle - rot) / SectorRad) % Sectors;
            if (s < 0) s += Sectors;
            if (!open[s]) return true;
            return shutter[s] && closeT >= 0.5f;
        }

        public override void Tick(float dt, Game game)
        {
            clock += dt;
            Fly(dt);
            rot = Tunnel.Wrap(rot + drift * dt);
            pivot.localRotation = Quaternion.Euler(0f, 0f, rot * Mathf.Rad2Deg);

            if (shutterPlates.Count > 0)
            {
                float was = closeT;
                closeT = Tunnel.EaseInOut(Mathf.Clamp01((CloseStart - Depth) / (CloseStart - CloseEnd)));
                if (was <= 0f && closeT > 0f && Depth < Tunnel.FarZ) AudioHub.I.Play(Sfx.Warning, 0.35f, 1.4f);
                for (int i = 0; i < shutterPlates.Count; i++)
                {
                    float a = shutterAngles[i];
                    shutterPlates[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * ((1f - closeT) * 1.1f) + new Vector3(0f, 0f, 0.24f);
                }
                // The lamps down its edges race while it seals, then stay lit.
                for (int i = 0; i < alarmLights.Count; i++) alarmLights[i].enabled = closeT >= 1f || closeT <= 0f || Mathf.Repeat(clock * 3f - (i & 3) * 0.25f, 1f) < 0.4f;
            }

            if (Cross(game, Depth, 1f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.9f);
                game.AddScore(300, game.Player.Position);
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
            Effects.I.Sparks(where, new Color(0.8f, 0.9f, 1f), 2);
            return true;
        }
    }
}
