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
    /// It arrives out of the dark.
    /// </summary>
    public sealed class MazeWall : Hazard
    {
        const int Sectors = 24;                              // the wall is cut into 15-degree sectors
        const float SectorRad = Mathf.PI * 2f / Sectors;
        const float Inner = 0.28f, Outer = 1.3f, Mid = (Inner + Outer) * 0.5f;
        const float CloseStart = 85f, CloseEnd = 45f;        // a shutter door seals between these distances
        static readonly Color Plate = new Color(0.27f, 0.28f, 0.31f);
        static readonly Color PlateDark = new Color(0.16f, 0.165f, 0.18f);
        static readonly Color Trim = new Color(0.85f, 0.92f, 1f);
        static readonly Color DoorEdge = new Color(0.4f, 0.85f, 1f);
        static readonly Color Alarm = new Color(1f, 0.12f, 0.1f);

        float z, speed, drift, rot, closeT, clock;
        readonly bool[] open = new bool[Sectors];
        readonly bool[] shutter = new bool[Sectors];         // open sectors that seal on the way in
        Transform pivot;
        readonly List<Transform> shutterPlates = new List<Transform>();
        readonly List<float> shutterAngles = new List<float>();
        readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        readonly List<Color> baseColors = new List<Color>();
        readonly List<Color> emissions = new List<Color>();
        readonly List<MeshRenderer> alarmLights = new List<MeshRenderer>();
        float shownFade = -1f;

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
            w.speed = speed;
            w.drift = drift;
            w.z = SpawnZ;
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
            go.transform.position = new Vector3(0f, 0f, w.z);
            w.ShowFade();
            return w;
        }

        static float SectorCentre(int s) => (s + 0.5f) * SectorRad;

        void Build()
        {
            Mesh box = MeshKit.Box(Vector3.one);
            Material lit = Skins.Grown(Surface.Plate, Plate, 1.1f, 0.04f, Trim * 1.2f), dark = Skins.Grown(Surface.Plate, PlateDark, 0.8f, 0f, Trim), trim = Look.Glow(Trim, 1.5f);
            Material edge = Look.Glow(DoorEdge, 3f), alarm = Look.Glow(Alarm, 3.2f);
            float plateW = 2f * Outer * Mathf.Tan(SectorRad * 0.5f) * 1.04f;
            for (int s = 0; s < Sectors; s++)
            {
                float a = SectorCentre(s);
                Vector3 euler = new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f);
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                if (!open[s])
                {
                    bool alt = s % 2 == 0;
                    Add(pivot, "Plate", box, alt ? lit : dark, alt ? Plate : PlateDark, alt ? Plate * 0.04f : Color.black,
                        dir * Mid, euler, new Vector3(plateW, Outer - Inner, 0.08f));
                    // A rib and a light strip across every other plate.
                    if (alt)
                    {
                        Add(pivot, "Rib", box, dark, PlateDark, Color.black, dir * (Mid + 0.12f) + new Vector3(0f, 0f, -0.06f), euler, new Vector3(plateW * 0.7f, 0.08f, 0.05f));
                        Add(pivot, "Strip", box, trim, Trim * 1.5f, Color.black, dir * (Inner + 0.12f) + new Vector3(0f, 0f, -0.06f), euler, new Vector3(plateW * 0.4f, 0.03f, 0.03f));
                    }
                    continue;
                }
                // A doorway's edges, lit where it meets the metal on each side.
                for (int side = -1; side <= 1; side += 2)
                {
                    int n = (s + side + Sectors) % Sectors;
                    if (open[n]) continue;
                    float ea = a + side * SectorRad * 0.5f;
                    Vector3 eDir = new Vector3(Mathf.Cos(ea), Mathf.Sin(ea), 0f);
                    bool sh = shutter[s];
                    MeshRenderer r = Add(pivot, "Edge", box, sh ? alarm : edge, sh ? Alarm * 3.2f : DoorEdge * 3f, Color.black,
                        eDir * Mid + new Vector3(0f, 0f, -0.08f), new Vector3(0f, 0f, ea * Mathf.Rad2Deg - 90f), new Vector3(0.05f, Outer - Inner, 0.12f));
                    if (sh) alarmLights.Add(r);
                }
                // A shutter door's blast plate, retracted into the rim until it seals.
                if (shutter[s])
                {
                    MeshRenderer r = Add(pivot, "Shutter", box, dark, PlateDark, Color.black, dir * (Outer + 0.6f), euler, new Vector3(plateW, Outer - Inner, 0.1f));
                    Add(r.transform, "Stripe", box, alarm, Alarm * 3.2f, Color.black, new Vector3(0f, -0.38f, -0.6f), Vector3.zero, new Vector3(0.8f, 0.05f, 0.5f));
                    shutterPlates.Add(r.transform);
                    shutterAngles.Add(a);
                }
            }
        }

        MeshRenderer Add(Transform parent, string name, Mesh mesh, Material mat, Color baseColor, Color emission, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            GameObject go = MeshKit.Make(name, mesh, mat, parent);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            renderers.Add(r);
            baseColors.Add(baseColor);
            emissions.Add(emission);
            return r;
        }

        public float Z => z;

        /// <summary>Is the ring at this angle filled with metal (anywhere but an open doorway)?</summary>
        public bool Covers(float angle)
        {
            int s = Mathf.FloorToInt(Tunnel.Wrap(angle - rot) / SectorRad) % Sectors;
            if (s < 0) s += Sectors;
            if (!open[s]) return true;
            return shutter[s] && closeT >= 0.5f;
        }

        void ShowFade()
        {
            float f = FadeAt(z), dim = PassDim(z), key = f * dim;
            if (Mathf.Abs(key - shownFade) < 0.01f && (key < 1f || shownFade >= 1f)) return;
            shownFade = key;
            for (int i = 0; i < renderers.Count; i++) Look.Fade(renderers[i], DimGlow(baseColors[i], dim), emissions[i] * dim, dim < 1f ? Mathf.Min(f, 0.999f) : f);   // a full fade drops the block, and the dim with it
        }

        public override void Tick(float dt, Game game)
        {
            clock += dt;
            z -= speed * dt;
            rot = Tunnel.Wrap(rot + drift * dt);
            float scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = new Vector3(scale, scale, scale * 3f);
            pivot.localRotation = Quaternion.Euler(0f, 0f, rot * Mathf.Rad2Deg);

            if (shutterPlates.Count > 0)
            {
                float was = closeT;
                closeT = Tunnel.EaseInOut(Mathf.Clamp01((CloseStart - z) / (CloseStart - CloseEnd)));
                if (was <= 0f && closeT > 0f && z < Tunnel.FarZ) AudioHub.I.Play(Sfx.Warning, 0.35f, 1.4f);
                for (int i = 0; i < shutterPlates.Count; i++)
                {
                    float a = shutterAngles[i];
                    float r = Mathf.Lerp(Outer + 0.6f, Mid, closeT);
                    shutterPlates[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                }
                // The doorway's edges race red while it seals, then stay lit.
                bool on = closeT >= 1f || closeT <= 0f || Mathf.Repeat(clock * 9f, 1f) < 0.5f;
                for (int i = 0; i < alarmLights.Count; i++) alarmLights[i].enabled = on;
            }
            ShowFade();

            if (Cross(game, z, 1f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.9f);
                game.AddScore(300, game.Player.Position);
                Juice.I.Shake(0.12f);
            }
            if (z < -12f) Remove();
        }

        protected override float SolidInner => Inner;
        protected override float SolidOuter => Outer;
        protected override bool Solid(float angle) => Covers(angle);
        public override bool Threatens(float angle, float within)
            => z > -1.5f && z < speed * within && Covers(angle - drift * Mathf.Max(0f, z) / speed);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!(prevZ <= z && zz >= z)) return false;
            if (!Covers(angle)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), new Color(0.8f, 0.9f, 1f), 2);
            return true;
        }
    }
}
