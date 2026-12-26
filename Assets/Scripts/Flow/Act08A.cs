using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 71 to 75, the first half of act 8, ORDER THREE (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act08A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 71: return TheCoilStage();
                case 72: return CableCanyon.Stage();
                case 73: return GovernorHall.Stage();
                case 74: return TheSumps.Stage();
                case 75: return BearingStage.Level();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<GovernorShip>(73, "the faster you circle, the wider its gun spheres swing; creep, and its collar slides off the reactor throat");
            BossCatalog.Add<SumpLeech>(74, "floods the ring with coolant so that you slide, then brings its sluices down on every slice but two");
            BossCatalog.Add<Splicer>(72, "ties two far slices of the ring together, so that ship and shots go in at one loop and come out of the other");
            BossCatalog.Add<Constrictor>(71, "winds itself into a tight knot, then its whole body lashes out through the ring as one hoop, open only between head and tail");
            BossCatalog.Add<Mirrorback>(75, "a mirror ball that bounces from wall to wall, always round by the same angle");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);

        // ---------------------------------------------------------------- 71

        static LevelDef TheCoilStage()
        {
            LevelDef l = StageKit.Open(71);
            // A band to a word: - one that stays wide, or where the opening of a tight one is, in degrees, and how many of its twelve shoes are off there.
            Hazard Bands(Game g, float every, string row) => SqueezingBands.Create(g, every, row.Split(' '));

            l.Add(new WaveStep(new WaveSpec { Pattern = "11N11N11N", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "The bands are closing in turn - fly where the shoes stay back", 2.4f));
            l.Add(Do(0.1f, g => Bands(g, 0.62f, "- - 90,4 - - 0,4 - - 180,4 - 150,4 120,4 -")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "N1N1N1N1N1", Also = "WallCrawler Splitter", Streams = 2, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "A tight run coming down the coil - follow it round", 2f));
            l.Add(new TogetherStep(
                Do(0.4f, g => Bands(g, 0.6f, "- 30,4 60,4 90,4 120,4 - - -60,4 -90,4 -120,4 -150,4 - - 0,4 - 180,4")),
                new WaveStep(new WaveSpec { Pattern = "111N111N", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            StageKit.Breather(l, "Slack in the coil - free points", 1.7f);
            l.Add(new BannerStep("", "It is winding tight, end to end", 1.8f));
            l.Add(Do(0.1f, g => Bands(g, 0.56f, "- 90,3 60,3 30,3 0,3 -30,3 -60,3 - - 120,3 150,3 180,3 210,3 240,3 - - 90,4 - - -90,4 - 0,3 30,3 60,3 90,3 -")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "N1N1N1N1N1N1N1N1", Also = "Flanker Homer WallCrawler", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.42f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 71, "Something is wound round the core, and it is moving");
            return l;
        }
    }

    // ================================================================ 71

    /// <summary>
    /// Stage 71's own hazard (RSG-T138): the bands that hold the winding, one after another down the length of it. Each is a collar with twelve
    /// brake shoes on rams, and a tight one drives its shoes in one after another as it comes, all but the few at its opening.
    /// </summary>
    public sealed class SqueezingBands : Works9
    {
        sealed class Band { public bool Tight; public float At; public int Off; public readonly Transform[] Shoes = new Transform[Shoe]; }
        const int Shoe = 12;
        const float Arc = Mathf.PI / 12f - 0.01f, Inner = 6.3f, Drawn = 6.3f, Collar = 15f;
        const float Starts = 92f, Shut = 34f;       // how far off it begins to close, and how far off it is home
        static readonly Color Hot = new Color(1f, 0.42f, 0.1f);

        protected override float Deep => 1.5f;
        protected override float Long => 3f;

        public static SqueezingBands Create(Game g, float every, string[] rows)
        {
            var d = Begin<SqueezingBands>(g, "Squeezing Bands");
            d.Lay(every, rows.Length, i =>
            {
                string[] w = rows[i].Split(',');
                return w[0] == "-" ? new Band() : new Band { Tight = true, At = int.Parse(w[0]) * Mathf.Deg2Rad, Off = int.Parse(w[1]) };
            });
            foreach (string s in new[] { "collar", "shoe" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        /// <summary>The collar stands round the rail; a shoe is drawn home, above the middle, and moves along y.</summary>
        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material brass = Skins.Of(Surface.Plate, new Color(0.42f, 0.29f, 0.11f), 3f, 0.06f), worn = Skins.Of(Surface.Plate, new Color(0.54f, 0.4f, 0.17f), 2.2f, 0.07f), iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.095f, 0.095f), 2.4f, 0.04f), steel = Skins.Of(Surface.Plate, new Color(0.44f, 0.44f, 0.46f), 1.8f, 0.06f), hazard = Skins.Of(Surface.Hazard, new Color(0.5f, 0.42f, 0.24f), 1.4f, 0.05f);
            Transform Bit(string name, Mesh mesh, Material m, Vector3 at = default, Vector3 turn = default) => MeshKit.Child(t, name, mesh, m, at, turn).transform;
            if (key == "collar")
            {
                Bit("Ring", MeshKit.Arc(Collar - 0.5f, Collar + 1.1f, 0f, Tunnel.TwoPi, 48, 2.2f), brass);
                for (int e = -1; e <= 1; e += 2) Bit("Flange", MeshKit.Arc(Collar - 0.8f, Collar + 1.5f, 0f, Tunnel.TwoPi, 48, 0.4f), worn, new Vector3(0f, 0f, e * 1.25f));
                for (int i = 0; i < Shoe; i++)
                {
                    float a = i * 30f;
                    Quaternion q = Quaternion.Euler(0f, 0f, a);
                    // The ram's cylinder, and between every two of them a strut out to the winding it is clamped to.
                    Bit("Cylinder", Foundry.Lathe("band cylinder", 12, new Vector2(-1.9f, 0f), new Vector2(-1.9f, 0.62f), new Vector2(-1.6f, 0.74f), new Vector2(-1.3f, 0.6f), new Vector2(2.2f, 0.6f), new Vector2(2.5f, 0.75f), new Vector2(3f, 0.75f), new Vector2(3f, 0f)), iron, q * new Vector3(0f, Collar, 0f), new Vector3(-90f, 0f, 0f) + Vector3.zero).localRotation = q * Quaternion.Euler(-90f, 0f, 0f);
                    q = Quaternion.Euler(0f, 0f, a + 15f);
                    Bit("Strut", Foundry.Hull("band strut", new Foundry.Rib(0f, 1.5f, 1.1f, 0.25f), new Foundry.Rib(1.4f, 0.8f, 0.8f, 0.2f), new Foundry.Rib(5f, 0.8f, 0.8f, 0.2f), new Foundry.Rib(5.6f, 2.2f, 1.6f, 0.3f)), worn).SetLocalPositionAndRotation(q * new Vector3(0f, Collar + 0.8f, 0f), q * Quaternion.Euler(-90f, 0f, 0f));
                    for (int e = -1; e <= 1; e += 2) Bit("Bolt", Foundry.Lathe("band bolt", 6, new Vector2(-0.1f, 0f), new Vector2(-0.1f, 0.26f), new Vector2(0.12f, 0.22f), new Vector2(0.12f, 0f)), steel, q * new Vector3(e * 1.4f, Collar + 0.4f, -1.5f), new Vector3(0f, 180f, 0f));
                }
                return;
            }
            float half = Mathf.PI / 2f - Arc;
            Bit("Lining", MeshKit.Arc(Inner, Inner + 0.45f, half, Arc * 2f, 6, 2.3f), iron);
            Bit("Shoe", MeshKit.Arc(Inner + 0.4f, Inner + 1f, half, Arc * 2f, 6, 2.7f), worn);
            for (int e = -1; e <= 1; e += 2)
            {
                Bit("Web", MeshKit.Arc(Inner + 0.9f, Inner + 1.9f, half + 0.02f, Arc * 2f - 0.04f, 6, 0.24f), brass, new Vector3(0f, 0f, e * 0.75f));
                Bit("Stripe", MeshKit.Arc(Inner + 0.5f, Inner + 0.9f, half + 0.03f, Arc * 2f - 0.06f, 6, 0.06f), hazard, new Vector3(0f, 0f, e * 1.37f));
                Bit("Arm", Foundry.Rod("band arm" + e, 6, 0.26f, 0.2f, new Vector3(e * 1.35f, Inner + 1.1f, 0f), new Vector3(e * 1.1f, Inner + 2.2f, 0f), new Vector3(e * 0.3f, Inner + 3.4f, 0f)), steel);
                Kitbash.Of("Bridge_TurretLock").Coat(brass).Fill(0.9f, 0.8f, 1.5f).Put(t, new Vector3(e * 1.2f, Inner + 1.5f, 0f));
            }
            Bit("Crosshead", Foundry.Hull("band crosshead", new Foundry.Rib(-0.9f, 1.2f, 0.9f, 0.25f), new Foundry.Rib(-0.6f, 1.7f, 1.3f, 0.35f), new Foundry.Rib(0.6f, 1.7f, 1.3f, 0.35f), new Foundry.Rib(0.9f, 1.2f, 0.9f, 0.25f)), brass, new Vector3(0f, Inner + 2.4f, 0f));
            Bit("Ram", Foundry.Lathe("band ram", 12, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(0.4f, 0.34f), new Vector2(7.6f, 0.34f), new Vector2(7.6f, 0f)), steel, new Vector3(0f, Inner + 2.8f, 0f), new Vector3(-90f, 0f, 0f));
        });

        protected override void Build(Row r)
        {
            var b = (Band)r.Own;
            Part("collar", r.T);
            for (int i = 0; i < Shoe; i++)
            {
                Transform s = b.Shoes[i] = Part("shoe", r.T);
                s.localRotation = Quaternion.Euler(0f, 0f, Angle(i) * Mathf.Rad2Deg - 90f);
                bool shuts = b.Tight && !Clears(b, i);
                MeshKit.Child(s, "Lamp", Foundry.Hull("band lamp", new Foundry.Rib(-0.06f, 0.7f, 0.2f, 0.08f), new Foundry.Rib(0.06f, 0.6f, 0.14f, 0.05f)), Look.Glow(shuts ? Hot : Brine.Foam, shuts ? 2.4f : 0.9f), new Vector3(0f, Inner + 1.4f, -1.2f), Vector3.zero);
            }
        }

        static float Angle(int i) => (i + 0.5f) * Tunnel.TwoPi / Shoe;
        static bool Clears(Band b, int i) => Mathf.Abs(Tunnel.Delta(b.At, Angle(i))) < b.Off * Mathf.PI / Shoe;

        /// <summary>How far home a shoe is, 0 to 1: they go in one after another round from the opening, each with a knock at the end of it.</summary>
        static float Home(Band b, int i, float z)
        {
            if (!b.Tight || Clears(b, i)) return 0f;
            float late = Mathf.Abs(Tunnel.Delta(b.At + Mathf.PI, Angle(i))) / Mathf.PI, u = Mathf.Clamp01((Starts - z) / (Starts - Shut));
            float v = Mathf.Clamp01((u - 0.45f * late) / 0.55f);
            return v * v * (3f - 2f * v);
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            var b = (Band)r.Own;
            for (int i = 0; i < Shoe; i++)
            {
                float a = Angle(i), rest = b.Tight ? 0f : 0.25f * Mathf.Sin(Clock * 1.1f + r.N + i * 0.5f), y = Drawn * (1f - Home(b, i, z)) + rest * 0.6f;
                b.Shoes[i].localPosition = new Vector3(Mathf.Cos(a) * y, Mathf.Sin(a) * y, 0f);
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            var b = (Band)r.Own;
            hull = Clear(hull);
            float m = p.magnitude;
            if (!b.Tight || m < Inner - hull) return false;
            float a = Mathf.Atan2(p.y, p.x), wide = Mathf.Atan(hull / Mathf.Max(1f, m));
            for (int i = 0; i < Shoe; i++) if (!Clears(b, i) && Mathf.Abs(Tunnel.Delta(Angle(i), a)) < Arc + wide) return true;
            return false;
        }

        protected override float Lane(Row r, float t, float from) => ((Band)r.Own).Tight ? ((Band)r.Own).At : float.NaN;

        /// <summary>A shot stops at a shoe that is in its way by now.</summary>
        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            var b = (Band)r.Own;
            float a = Mathf.Atan2(p.y, p.x), m = p.magnitude;
            for (int i = 0; i < Shoe; i++) if (Mathf.Abs(Tunnel.Delta(Angle(i), a)) < Arc) return m > Inner + Drawn * (1f - Home(b, i, at.z));
            return false;
        }
    }
}
