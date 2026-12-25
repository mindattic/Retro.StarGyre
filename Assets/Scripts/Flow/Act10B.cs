using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 96 to 100, the second half of act 10, THE SLOW (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act10B
    {
        const float Pi = Mathf.PI;
        static float Me(Game g) => g.Player.Angle;

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 96: return FirstToFall();
                // 97  THE THROAT, boss THE LONG SHIP
                // 98  THE LAST RING, boss THE CALIPER
                // 99  THE RECALL, boss THE MERIDIAN'S SHADOW
                // 100  EVENT HORIZON, boss THE STARGYRE (hand-made already, in Levels; a case here would replace it)
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Progenitor>(96, "swims a three-looped knot through the ring with you inside the loops");
            BossCatalog.Add<Stargyre>(100, "stands its gimballed rings on edge, and the plane of each cuts the lane in two");
        }

        // ---------------------------------------------------------------- 96

        /// <summary>
        /// Stage 96: one spine lies across another here, and its vertebrae come down the lane in line, the way through each
        /// being the canal the marrow ran in. Snapped ribs lean in from the cage and can be shot away. Then a whole spine, dead
        /// across the lane, draws itself aside as you reach it, joint by joint.
        /// </summary>
        static LevelDef FirstToFall()
        {
            LevelDef l = StageKit.Open(96);
            // The old bones are left in their own dusk, so that what is still moving among them is the pale thing.
            l.Theme.Rock = new Color(0.25f, 0.19f, 0.17f);
            l.Theme.Fog = new Color(0.17f, 0.085f, 0.095f);
            l.Theme.FogStart = 30f; l.Theme.FogEnd = 170f;
            Hazard Bone(Game g, float at, float half = 32f, float turn = 0.16f) => FallenVertebra.Create(g.HazardRoot, at, half, 34f, turn);
            Hazard Ribs(Game g, params float[] at) => SnappedRibs.Create(g.HazardRoot, 34f, at);
            float line = 0f;        // where the first canal of a file was; the rest are turned from it

            l.Add(new WaveStep(new WaveSpec { Pattern = "LLPLLPLLPLLPLL", Also = "BomberWing", Streams = 2, SpinTurns = 1f, EnterTime = 2.9f, FormationSpin = 0.25f, DiveEvery = 2.2f, FireEvery = 2.8f, ShotSpeed = 15f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Pass through the marrow canal", 1.9f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Bone(g, line = Me(g) + 0.9f, 38f))
                .Add(2.4f, g => Bone(g, line += 0.9f, 36f))
                .Add(2.1f, g => Bone(g, line += 0.9f, 34f)));
            l.Add(new BannerStep("", "Broken ribs. They can be shot away.", 1.7f));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.6f, g => Ribs(g, Me(g), Me(g) + 2.6f))
                    .Add(2.6f, g => Ribs(g, Me(g) + 0.3f, Me(g) - 1.7f))
                    .Add(2.4f, g => Ribs(g, Me(g), Me(g) + 2.1f, Me(g) + 4.2f))
                    .Add(2.6f, g => Bone(g, Me(g) - 1f, 34f)),
                new WaveStep(new WaveSpec { Pattern = "PLLPLLPLLPLLPLLP", Also = "Decoy RepairTender", Streams = 3, SpinTurns = -1.4f, FormationSpin = -0.35f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 17f })));
            // A longer file, each hole turned hard against the last, one way and then back.
            l.Add(new HazardStep()
                .Add(0.2f, g => Bone(g, line = Me(g) - 1f, 33f, -0.2f))
                .Add(1.7f, g => Bone(g, line -= 1.05f, 32f, -0.2f))
                .Add(1.7f, g => Bone(g, line -= 1.05f, 31f, -0.2f))
                .Add(1.7f, g => Bone(g, line += 1.2f, 31f, 0.2f))
                .Add(1.7f, g => Bone(g, line += 1.2f, 30f, 0.2f)));
            // The moment.
            l.Add(new WaitStep(0.8f));
            l.Add(new HazardStep().Add(0f, g => ShiftingSpine.Create(g.HazardRoot, Me(g) + 0.5f)));
            StageKit.Breather(l, "Clear water between the ribs", 1.5f);
            l.Add(new HazardStep()
                .Add(0.2f, g => Bone(g, line = Me(g) + 1.1f, 31f, 0.3f))
                .Add(1.5f, g => Bone(g, line += 1.25f, 30f, 0.3f))
                .Add(1.4f, g => Ribs(g, line + 0.9f, line + 2.6f, line + 4.3f))
                .Add(1.6f, g => Bone(g, line -= 0.9f, 30f, -0.3f))
                .Add(1.5f, g => Bone(g, line -= 1.25f, 29f, -0.3f))
                .Add(1.5f, g => Bone(g, line -= 1.25f, 29f, -0.3f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "PLBPLLPBLPLLBPLLPB", Also = "Jammer PackLeader", Streams = 4, SpinTurns = 1.7f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.5f, FireEvery = 2f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 96, "Movement among the remains");
            return l;
        }
    }

    // -------------------------------------------------------------------- old bone (RSG-T143)

    /// <summary>What stage 96 and its boss are made of. Meshes for the lane are in ring radii.</summary>
    static class OldBone
    {
        public static readonly Color Marrow = new Color(1f, 0.24f, 0.1f);

        public static Material Stained => Skins.Grown(Surface.Ice, new Color(0.42f, 0.34f, 0.25f), 1.5f, 0.1f);
        public static Material Worn => Skins.Grown(Surface.Ice, new Color(0.27f, 0.21f, 0.16f), 1.1f, 0.08f);

        public static Vector3 At(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        public static Mesh Once(string name, System.Func<Sculpt> make)
        {
            if (cache.TryGetValue(name, out Mesh m) && m != null) return m;
            return cache[name] = make().Done(name);
        }

        /// <summary>The drum of a vertebra, dished front and back and worn through in the middle, open at angle 0 where the
        /// marrow ran. half is the opening's half angle at the ring.</summary>
        public static Sculpt Drum(float half)
        {
            const int n = 44;
            var rings = new List<Vector3[]>();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(half, Tunnel.TwoPi - half, u);
                float end = Mathf.Min(u, 1f - u) * n, plump = end < 3f ? Mathf.Lerp(0.55f, 1f, Mathf.Sin(end / 3f * Mathf.PI * 0.5f)) : 1f;
                float rough = 0.05f * Mathf.Sin(a * 5f + 1f) + 0.03f * Mathf.Sin(a * 11f), chip = 0.06f * (Forms.Hash(i, 3) - 0.5f);
                // Rim, waist and dish, from the outside of the front face round to the back.
                float[] r = { 0.30f + 0.015f * Mathf.Sin(a * 3f), 0.56f, 0.88f, 1.12f, 1.22f + chip, 1.32f + rough, 1.14f, 1.32f + rough, 1.22f, 1.12f, 0.88f, 0.56f };
                float[] z = { 0f, -0.05f, -0.15f, -0.31f, -0.36f + chip * 0.4f, -0.25f, 0f, 0.25f, 0.36f, 0.31f, 0.15f, 0.05f };
                var ring = new Vector3[r.Length];
                for (int k = 0; k < r.Length; k++) ring[k] = At(a, r[k], z[k] * plump);
                rings.Add(ring);
            }
            return Forms.Loft(new Sculpt(), rings);
        }

        /// <summary>What stands on the drum: the arch over the marrow canal with its long spine, two wings, the horns that lock into the next one.</summary>
        public static Sculpt Processes(float half)
        {
            var s = new Sculpt();
            // Growth rings standing in the dish, as in any backbone.
            float[] ringAt = { 0.5f, 0.68f, 0.84f, 0.98f }, ringZ = { -0.045f, -0.09f, -0.14f, -0.215f };
            for (int n = 0; n < 4; n++)
            {
                var p = new List<Vector3>(); var w = new List<float>();
                for (int i = 0; i <= 40; i++)
                {
                    float a = Mathf.Lerp(half + 0.14f, Tunnel.TwoPi - half - 0.14f, i / 40f);
                    p.Add(At(a, ringAt[n] + 0.012f * Mathf.Sin(a * 9f + n), ringZ[n]));
                    w.Add(i == 0 || i == 40 ? 0f : 0.02f + 0.012f * Forms.Hash(i, n));
                }
                s.Tube(p, w, 5);
            }
            float open = half + 0.1f;
            var arch = new List<Vector3>(); var thick = new List<float>();
            for (int i = 0; i <= 10; i++)
            {
                float u = i / 10f * 2f - 1f;
                arch.Add(At(u * open, 1.2f + 0.55f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)), 0.04f));
                thick.Add(0.15f + 0.05f * (1f - Mathf.Abs(u)));
            }
            s.Tube(arch, thick, 8, 1.3f);
            s.Tube(new[] { new Vector3(1.6f, 0f, 0f), new Vector3(2.1f, 0.03f, 0.1f), new Vector3(2.7f, 0f, 0.35f), new Vector3(3.3f, -0.05f, 0.75f), new Vector3(3.7f, -0.08f, 1.05f) }, new[] { 0.36f, 0.3f, 0.26f, 0.2f, 0f }, 8, 0.55f);
            for (int k = -1; k <= 1; k += 2)
            {
                float a = k * 1.45f;
                s.Tube(new[] { At(a, 1.1f), At(a + k * 0.05f, 1.6f, 0.05f), At(a + k * 0.13f, 2.2f, 0.2f), At(a + k * 0.24f, 2.9f, 0.5f), At(a + k * 0.34f, 3.4f, 0.8f) }, new[] { 0.46f, 0.32f, 0.25f, 0.27f, 0f }, 8, 0.6f);
                s.Lump(At(a + k * 0.1f, 1.42f), new Vector3(0.24f, 0.24f, 0.3f), Quaternion.identity, 0.08f, 10, 7);
                float h = k * (half + 0.24f);
                s.Tube(new[] { At(h, 1.24f), At(h, 1.42f, -0.24f), At(h * 0.94f, 1.5f, -0.5f), At(h * 0.9f, 1.5f, -0.66f) }, new[] { 0.16f, 0.14f, 0.1f, 0f }, 7);
                s.Tube(new[] { At(Pi(k), 1.2f), At(Pi(k), 1.7f, 0.12f), At(Mathf.PI - k * 0.05f, 2.4f, 0.5f) }, new[] { 0.2f, 0.13f, 0f }, 7, 0.7f);
            }
            return s;
        }
        static float Pi(int k) => Mathf.PI - k * 0.16f;

        /// <summary>The lips of the canal, where the marrow still smoulders, and veins of it down the cracks of the drum.</summary>
        public static Sculpt Embers(float half)
        {
            var s = new Sculpt();
            for (int k = -1; k <= 1; k += 2)
            {
                float a = k * (half + 0.015f);
                s.Tube(new[] { At(a, 0.45f, -0.05f), At(a, 0.75f, -0.1f), At(a, 1f, -0.2f), At(a, 1.2f, -0.28f) }, new[] { 0f, 0.022f, 0.028f, 0f }, 5);
                for (int i = 0; i < 3; i++)
                {
                    float b = k * (half + 0.55f + i * 0.62f);
                    s.Tube(new[] { At(b, 0.55f, -0.055f), At(b + 0.06f, 0.7f, -0.105f), At(b - 0.03f, 0.84f, -0.15f), At(b + 0.05f, 1.02f, -0.255f) }, new[] { 0f, 0.012f, 0.014f, 0f }, 4);
                }
            }
            return s;
        }

        /// <summary>Splinters and knuckles drifting round it.</summary>
        public static Sculpt Shards(int seed, int count, float near, float far)
        {
            var s = new Sculpt();
            for (int i = 0; i < count; i++)
            {
                Vector3 c = At(Forms.Hash(seed, i) * Tunnel.TwoPi, Mathf.Lerp(near, far, Forms.Hash(seed + 9, i)), Forms.Hash(seed + 5, i) * 2.4f - 1.2f);
                float z = 0.05f + 0.13f * Forms.Hash(seed + 2, i);
                Vector3 d = new Vector3(Forms.Hash(seed + 3, i) - 0.5f, Forms.Hash(seed + 4, i) - 0.5f, Forms.Hash(seed + 6, i) - 0.5f).normalized;
                if (i % 3 == 0) s.Lump(c, Vector3.one * z, Quaternion.Euler(d * 90f), 0.2f, 7, 5);
                else s.Tube(new[] { c - d * z * 2f, c - d * z * 0.4f + new Vector3(0f, z * 0.3f, 0f), c + d * z * 1.8f }, new[] { z * 0.3f, z * 0.36f, 0f }, 6);
            }
            return s;
        }

        /// <summary>How near a point comes to a line of points.</summary>
        public static float Distance(Vector2[] line, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 ab = line[i + 1] - line[i];
                float t = Mathf.Clamp01(Vector2.Dot(p - line[i], ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                best = Mathf.Min(best, (line[i] + ab * t - p).magnitude);
            }
            return best;
        }
    }

    /// <summary>Stage 96's obstacle: a vertebra the size of a town, turning as it comes, with one way through: the canal its
    /// marrow ran in. Its lips still smoulder. Everything else of it is solid.</summary>
    public sealed class FallenVertebra : Fixture
    {
        static readonly List<FallenVertebra> flying = new List<FallenVertebra>();
        float at, half, spin, age;
        Transform model, strays;

        public static FallenVertebra Create(Transform parent, float at, float halfDeg, float speed, float spin)
        {
            var go = new GameObject("Vertebra");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<FallenVertebra>();
            v.at = at; v.half = halfDeg * Mathf.Deg2Rad; v.spin = spin;
            v.model = new GameObject("Bone").transform;
            v.model.SetParent(go.transform, false);
            string key = "fallen-" + Mathf.RoundToInt(halfDeg);
            int kind = flying.Count % 3;
            MeshKit.Child(v.model, "Drum", OldBone.Once(key + "-drum", () => OldBone.Drum(v.half)), OldBone.Stained, Vector3.zero, Vector3.zero);
            MeshKit.Child(v.model, "Processes", OldBone.Once(key + "-processes", () => OldBone.Processes(v.half)), OldBone.Stained, Vector3.zero, Vector3.zero);
            MeshKit.Child(v.model, "Embers", OldBone.Once(key + "-embers", () => OldBone.Embers(v.half)), Look.Glow(OldBone.Marrow, 1.5f), Vector3.zero, Vector3.zero);
            v.strays = MeshKit.Child(go.transform, "Strays", OldBone.Once("fallen-strays" + kind, () => OldBone.Shards(kind * 17 + 3, 22, 1.7f, 3.2f)), OldBone.Worn, Vector3.zero, Vector3.zero).transform;
            v.Join(speed);
            v.Turn();
            flying.Add(v);
            return v;
        }

        void OnDestroy() => flying.Remove(this);

        // It is square to its hole as it reaches the ring.
        float Now => Tunnel.Wrap(at - spin * Depth / Mathf.Max(6f, Rush));
        void Turn()
        {
            model.localRotation = Quaternion.Euler(0f, 0f, Now * Mathf.Rad2Deg);
            strays.localRotation = Quaternion.Euler(0f, 0f, -age * 5f);
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            Fly(dt);
            Turn();
            if (Cross(game, Depth, 1.5f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.7f);
                game.AddScore(300, game.Player.Position);
                Juice.I.Shake(0.15f);
            }
            if (Past) Remove();
        }

        protected override float SolidInner => 0.3f;
        protected override float SolidOuter => 1.3f;
        protected override bool Solid(float angle) => Mathf.Abs(Tunnel.Delta(Now, angle)) > half - 0.02f;

        public override bool Threatens(float angle, float within)
            => Depth > -2f && Depth < Rush * within && Mathf.Abs(Tunnel.Delta(at, angle)) > half - 0.1f;

        /// <summary>Only the next one to arrive says where to be.</summary>
        public override float LaneAt(float angle)
        {
            foreach (FallenVertebra v in flying) if (v != this && v.Depth > -2f && v.Depth < Depth) return float.NaN;
            if (Depth < -2f || Depth > Rush * 2.4f) return float.NaN;
            return Tunnel.Wrap(angle + Mathf.Clamp(Tunnel.Delta(angle, at), -1.3f, 1.3f));
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Meets(Depth, prevZ, zz, a, b, out Vector3 where)) return false;
            Effects.I.Sparks(where, new Color(0.9f, 0.75f, 0.55f), 2);
            return true;
        }
    }

    /// <summary>Ribs of the cage, snapped and leaning in across the ring. A few hits break one.</summary>
    public sealed class SnappedRibs : Fixture
    {
        const float Thick = 0.13f;
        static readonly Vector2[] line = Curve();
        sealed class Rib { public float Angle; public int Hp; public Transform T; }
        readonly List<Rib> ribs = new List<Rib>();

        // Out along x where it is rooted, bending over as it comes in to end short of the middle.
        static Vector2[] Curve()
        {
            var p = new Vector2[13];
            for (int i = 0; i < p.Length; i++)
            {
                float u = i / 12f, r = Mathf.Lerp(3.1f, 0.4f, u), a = Mathf.Lerp(-0.42f, 0.26f, u * u);
                p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return p;
        }

        static Sculpt Shape()
        {
            var p = new List<Vector3>(); var r = new List<float>();
            for (int i = 0; i < line.Length; i++)
            {
                float u = i / 12f;
                p.Add(new Vector3(line[i].x, line[i].y, 0.55f * (1f - u) * (1f - u)));
                r.Add(Mathf.Lerp(0.2f, 0.12f, u) + 0.012f * Mathf.Sin(i * 2.4f));
            }
            Sculpt s = new Sculpt().Tube(p, r, 9, 1.25f);
            // The break: splinters standing out of the end, and a knuckle where it was rooted.
            Vector3 tip = p[p.Count - 1], way = (tip - p[p.Count - 2]).normalized;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f;
                Vector3 side = new Vector3(-way.y * Mathf.Cos(a), way.x * Mathf.Cos(a), Mathf.Sin(a)) * 0.075f;
                s.Tube(new[] { tip + side - way * 0.06f, tip + side * 1.1f + way * (0.06f + 0.1f * Forms.Hash(i, 8)) }, new[] { 0.05f, 0f }, 5);
            }
            s.Lump(p[0], new Vector3(0.36f, 0.3f, 0.34f), Quaternion.identity, 0.08f, 10, 7);
            return s;
        }

        public static SnappedRibs Create(Transform parent, float speed, float[] angles)
        {
            var go = new GameObject("Snapped Ribs");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<SnappedRibs>();
            Mesh rib = OldBone.Once("snapped-rib", Shape), ember = OldBone.Once("snapped-ember", () =>
            {
                Vector2 tip = line[line.Length - 1];
                return new Sculpt().Lump(new Vector3(tip.x, tip.y, 0f), new Vector3(0.07f, 0.09f, 0.09f), Quaternion.identity, 0.1f, 7, 5);
            });
            for (int i = 0; i < angles.Length; i++)
            {
                Transform t = new GameObject("Rib").transform;
                t.SetParent(go.transform, false);
                t.localPosition = new Vector3(0f, 0f, i * 0.35f);
                t.localRotation = Quaternion.Euler(0f, 0f, angles[i] * Mathf.Rad2Deg);
                MeshKit.Child(t, "Bone", rib, OldBone.Stained, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Ember", ember, Look.Glow(OldBone.Marrow, 1.5f), Vector3.zero, Vector3.zero);
                o.ribs.Add(new Rib { Angle = angles[i], Hp = 7, T = t });
            }
            MeshKit.Child(go.transform, "Strays", OldBone.Once("rib-strays", () => OldBone.Shards(71, 16, 1.6f, 3f)), OldBone.Worn, Vector3.zero, Vector3.zero);
            o.Join(speed);
            return o;
        }

        static float Gap(Rib r, Vector2 p)
        {
            float c = Mathf.Cos(-r.Angle), s = Mathf.Sin(-r.Angle);
            return OldBone.Distance(line, new Vector2(p.x * c - p.y * s, p.x * s + p.y * c)) - Thick;
        }

        protected override bool Touches(Vector2 p, float hull)
        {
            foreach (Rib r in ribs) if (r.Hp > 0 && Gap(r, p) < hull) return true;
            return false;
        }

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            if (Cross(game, Depth, 1.3f) == Pass.Cleared) { AudioHub.I.Play(Sfx.WallPass, 0.5f); game.AddScore(200, game.Player.Position); }
            if (Past) Remove();
        }

        public override bool Threatens(float angle, float within)
            => Depth > -2f && Depth < Rush * within && Touches(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.1f);

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!(prevZ <= Depth && zz >= Depth)) return false;
            Vector3 where = Vector3.Lerp(a, b, zz > prevZ ? (Depth - prevZ) / (zz - prevZ) : 1f);
            Vector2 p = AcrossFrom(where, Depth);
            foreach (Rib r in ribs)
            {
                if (r.Hp <= 0 || Gap(r, p) > 0.05f) continue;
                r.Hp -= damage;
                Effects.I.Sparks(where, new Color(0.95f, 0.8f, 0.6f), 3);
                AudioHub.I.Play(Sfx.Hit, 0.3f, 0.7f);
                if (r.Hp > 0) return true;
                Breakup.I.Wreck(r.T, where, new Vector3(0f, 0f, -Rush * 0.6f), 0.8f, 1.6f, 0f, 14, 0f);
                Effects.I.Burst(where, new Color(0.8f, 0.7f, 0.55f), 1.6f, 14, false);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.75f);
                game.AddScore(150, where);
                r.T.gameObject.SetActive(false);
                return true;
            }
            return false;
        }
    }

    /// <summary>Stage 96's moment: a whole spine with its ribs on, dead across the lane. As you come up to each joint it draws
    /// aside and its ribs part, all the way along, and you fly down the inside of it. The spine itself is still solid.</summary>
    public sealed class ShiftingSpine : Fixture
    {
        const int Count = 34;
        const float Step = 6.4f, Half = 0.6f;
        sealed class Joint { public Transform T, Left, Right; public float Open; }
        readonly Joint[] joints = new Joint[Count];
        float at, age, crack;

        public static ShiftingSpine Create(Transform parent, float at)
        {
            var go = new GameObject("Shifting Spine");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<ShiftingSpine>();
            o.at = at;
            Mesh bone = OldBone.Once("shift-bone", Bone), left = OldBone.Once("shift-left", () => Rib(-1)), right = OldBone.Once("shift-right", () => Rib(1));
            Mesh disc = OldBone.Once("shift-disc", () => new Sculpt().Lathe(new[] { new Vector2(0f, -0.09f), new Vector2(0.24f, -0.08f), new Vector2(0.3f, 0f), new Vector2(0.24f, 0.08f), new Vector2(0f, 0.09f) }, 12, new Vector3(0f, 0f, 0.4f), Quaternion.Euler(90f, 0f, 0f)));
            for (int i = 0; i < Count; i++)
            {
                var j = o.joints[i] = new Joint { T = new GameObject("Joint").transform };
                j.T.SetParent(go.transform, false);
                MeshKit.Child(j.T, "Bone", bone, OldBone.Stained, Vector3.zero, Vector3.zero);
                MeshKit.Child(j.T, "Disc", disc, Look.Lit(new Color(0.34f, 0.08f, 0.05f), 0.5f), Vector3.zero, Vector3.zero);
                j.Left = MeshKit.Child(j.T, "Rib", left, OldBone.Stained, new Vector3(-0.2f, -0.05f, 0f), Vector3.zero).transform;
                j.Right = MeshKit.Child(j.T, "Rib", right, OldBone.Stained, new Vector3(0.2f, -0.05f, 0f), Vector3.zero).transform;
            }
            o.Join(34f);
            return o;
        }

        /// <summary>One joint: y is away from the lane, z on down it.</summary>
        static Sculpt Bone()
        {
            var s = new Sculpt();
            s.Lathe(new[] { new Vector2(0f, -0.33f), new Vector2(0.33f, -0.33f), new Vector2(0.38f, -0.28f), new Vector2(0.28f, -0.14f), new Vector2(0.24f, 0f), new Vector2(0.28f, 0.14f), new Vector2(0.38f, 0.28f), new Vector2(0.33f, 0.33f), new Vector2(0f, 0.33f) }, 14, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            s.Tube(new[] { new Vector3(0f, 0.18f, 0f), new Vector3(0f, 0.7f, 0.08f), new Vector3(0f, 1.2f, 0.25f), new Vector3(0f, 1.75f, 0.6f) }, new[] { 0.22f, 0.15f, 0.12f, 0f }, 7, 0.55f);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Tube(new[] { new Vector3(k * 0.18f, 0.12f, 0f), new Vector3(k * 0.5f, 0.32f, 0.08f), new Vector3(k * 0.85f, 0.62f, 0.25f), new Vector3(k * 1.05f, 0.95f, 0.45f) }, new[] { 0.17f, 0.12f, 0.09f, 0f }, 7, 0.6f);
                s.Lump(new Vector3(k * 0.26f, -0.05f, 0f), new Vector3(0.15f, 0.15f, 0.18f), Quaternion.identity, 0.05f, 9, 6);
                s.Tube(new[] { new Vector3(k * 0.15f, 0.25f, 0.1f), new Vector3(k * 0.19f, 0.4f, 0.32f), new Vector3(k * 0.16f, 0.42f, 0.55f) }, new[] { 0.1f, 0.07f, 0f }, 6);
            }
            return s;
        }

        /// <summary>Round the outside of the ring, from the spine nearly to the far side. Its turning point is its own origin.</summary>
        static Sculpt Rib(int side)
        {
            var p = new List<Vector3>(); var r = new List<float>();
            for (int i = 0; i <= 18; i++)
            {
                float u = i / 18f, a = Mathf.PI * 0.5f - side * Mathf.Lerp(0.16f, 2.75f, u);
                float out_ = Mathf.Lerp(0.98f, 1.62f, Mathf.SmoothStep(0f, 1f, u * 4f)) - 0.12f * u;
                p.Add(new Vector3(Mathf.Cos(a) * out_ - side * 0.2f, Mathf.Sin(a) * out_ - 0.98f + 0.05f, 0.5f * u * Mathf.Sin(u * 2.6f)));
                r.Add(i == 18 ? 0f : Mathf.Lerp(0.12f, 0.055f, u) * (1f + 0.12f * Mathf.Sin(i * 1.9f)));
            }
            return new Sculpt().Tube(p, r, 7, 1.4f);
        }

        // Where joint i lies once it has drawn aside; the lane is the other side of the ring.
        float Lies(float i) => at + 0.85f * Mathf.Sin(i * 0.3f);
        float AngleAt(float z) => Lies(Mathf.Clamp((z - Depth) / Step, 0f, Count - 1));

        protected override void Settle()
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            if (joints[0] == null) return;
            for (int i = 0; i < Count; i++)
            {
                Joint j = joints[i];
                float z = Depth + i * Step;
                bool on = z > Tunnel.CameraZ - 4f;
                if (j.T.gameObject.activeSelf != on) j.T.gameObject.SetActive(on);
                if (!on) continue;
                // Dead it lies near the middle with its ribs shut. The parting runs along it ahead of you.
                float open = Tunnel.EaseInOut((74f - z) / 34f), settle = Mathf.Sin(Mathf.Clamp01((46f - z) / 26f) * Mathf.PI) * 0.12f;
                float a = Lies(i) + 0.5f * (1f - open), r = Mathf.Lerp(0.12f, 0.98f, open) + settle;
                j.T.localPosition = new Vector3(0f, 0f, z) + base.Aside(z) + OldBone.At(a, r) * Tunnel.RingRadius;
                float lean = Mathf.Atan2(OldBone.At(Lies(i + 1f), 1f).x - OldBone.At(Lies(i), 1f).x, Step / Tunnel.RingRadius) * Mathf.Rad2Deg * 0.4f * open;
                j.T.localRotation = Facing(z) * Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f) * Quaternion.Euler(lean, 0f, 0f);
                j.T.localScale = Vector3.one * Tunnel.RingRadius;
                float swing = Mathf.Lerp(-38f, 0f, Tunnel.EaseInOut((68f - z) / 32f)) + 2.5f * Mathf.Sin(age * 1.7f - i * 0.5f);
                j.Left.localRotation = Quaternion.Euler(0f, 0f, -swing);
                j.Right.localRotation = Quaternion.Euler(0f, 0f, swing);
                if (open > 0.05f && j.Open <= 0.05f && crack <= 0f)
                {
                    // Dust shaken out of a joint that hasn't moved in an age, and the crack of it.
                    crack = 0.28f;
                    Effects.I.Debris(j.T.position, new Color(0.7f, 0.6f, 0.48f), 4, 2.2f);
                    AudioHub.I.Play(Sfx.Boom, 0.35f, 0.45f + 0.1f * Forms.Hash(i));
                    Juice.I.Shake(0.12f);
                }
                j.Open = open;
            }
        }

        public override void Tick(float dt, Game game)
        {
            age += dt; crack -= dt;
            Fly(dt);
            PlayerShip ship = game.Player;
            if (ship.Alive && Depth < 1.5f && Depth + Count * Step > -1.5f)
            {
                Vector2 p = (Vector2)ship.Position / Tunnel.RingRadius;
                if (p.magnitude > 0.5f && Mathf.Abs(Tunnel.Delta(AngleAt(0f), Tunnel.AngleOf(ship.Position))) < Half * 0.8f) game.PlayerCrash();
            }
            if (Depth + Count * Step < Tunnel.CameraZ - 4f) { game.AddScore(1500, ship.Position); Remove(); }
        }

        public override bool Threatens(float angle, float within)
        {
            for (float t = 0f; t <= within; t += 0.12f)
            {
                float z = Rush * t;
                if (z < Depth - 2f || z > Depth + Count * Step) continue;
                if (Mathf.Abs(Tunnel.Delta(AngleAt(z), angle)) < Half) return true;
            }
            return false;
        }

        public override float LaneAt(float angle)
        {
            if (Depth > Rush * 2f || Depth + Count * Step < 0f) return float.NaN;
            float lane = Tunnel.Wrap(AngleAt(Rush * 0.3f) + Mathf.PI);
            return Tunnel.Wrap(angle + Mathf.Clamp(Tunnel.Delta(angle, lane), -1.3f, 1.3f));
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Joint j in joints)
            {
                if (!j.T.gameObject.activeSelf || j.T.position.z < prevZ - 2f || j.T.position.z > zz + 2f) continue;
                if (Tunnel.SegmentDistance(a, b, j.T.position) > 2.6f) continue;
                Effects.I.Sparks(b, new Color(0.9f, 0.75f, 0.55f), 2);
                return true;
            }
            return false;
        }
    }
}
