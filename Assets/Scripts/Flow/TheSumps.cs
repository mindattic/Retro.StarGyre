using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Stage 74, THE SUMPS (RSG-T138), called from Act08A: what flies in it, the coolant that comes down across the lane and lies on the ring, and the pool with a star in it.</summary>
    public static class TheSumps
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(74);
            // A word to a row, a fall to each part of it: how far off the middle it comes down, how wide it is, and v when a valve lets it go only as you come.
            HazardStep Falls(float delay, float every, string rows) => new HazardStep().Add(delay, g => CoolantFalls.Create(g, every, rows.Split(' ')));

            l.Add(new WaveStep(new WaveSpec { Pattern = "LLGLLGLLG", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.7f, DiveEvery = 2.2f, FireEvery = 2.7f, ShotSpeed = 16.5f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Coolant on the ring - let go early and slide", 2.4f));
            l.Add(Falls(0.1f, 1.9f, "-6,5 6,5 0,4 -5,7"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GLGLGLGL", Also = "Burrower Mortar", Streams = 2, SpinTurns = -1.5f, EnterTime = 2.6f, FormationSpin = 0.3f, DiveEvery = 2f, FireEvery = 2.5f, ShotSpeed = 17f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Drips under a valve mean it is about to open", 2f));
            l.Add(new TogetherStep(
                Falls(0.4f, 1.7f, "5,6v -5,6v 0,5v -7,3/7,3 4,8v -4,8v"),
                new WaveStep(new WaveSpec { Pattern = "LLGLLGLL", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.8f, FormationSpin = 0.28f, DiveEvery = 2.8f, FireEvery = 2.9f, ShotSpeed = 16.5f, TimeLimit = 15f })));
            // The moment: a pool with nothing moving on it, and a star in it.
            l.Add(new SceneStep(g => StillPool.Create(g), 13f));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("LBR", 2.6f));      // RSG-T301
            StageKit.Breather(l, "Dry pipe - free points", 1.6f);
            l.Add(new BannerStep("", "Every valve in the sump is going", 1.8f));
            l.Add(Falls(0.1f, 1.45f, "-5,7v 5,7v -8,3/0,2v/8,3 5,8 -5,8v 0,6v 7,4/-3,4v -7,4/3,4v 0,5"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GLGLGLGLGLGLGL", Also = "Mortar Minelayer Burrower", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.38f, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 17.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 74, "Something is coming up out of the pool");
            return l;
        }
    }

    /// <summary>
    /// Stage 74's own hazard: coolant coming down across the lane out of the mains overhead, in ropes and in sheets. It is heavy enough to break a
    /// ship. Where it crosses the ring it leaves the ring running wet. A valve drips before it opens.
    /// </summary>
    public sealed class CoolantFalls : Works9
    {
        sealed class Fall { public float X, Wide; public bool Valve; public Transform Sheet, Run; public Transform[] Drips; public int Said; }
        const float Lip = 13.4f, Turn = 2.4f;         // how high it comes from, and how often the sheet repeats going down
        const float Opens = 1.55f, Drops = 0.65f;   // seconds before it is level with you, and how long its front takes to go by
        Slick slick;

        protected override float Deep => 1.7f;
        protected override float Long => 3f;

        public static CoolantFalls Create(Game g, float every, string[] rows)
        {
            var d = Begin<CoolantFalls>(g, "Coolant Falls");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split('/'), one =>
            {
                string[] w = one.TrimEnd('v').Split(',');
                return new Fall { X = int.Parse(w[0]), Wide = int.Parse(w[1]), Valve = one.EndsWith("v") };
            }));
            foreach (string s in new[] { "main", "spout", "run" }) Destroy(d.Part(s, d.transform).gameObject);
            d.slick = Slick.On(g, d);
            return d;
        }

        /// <summary>A run of coolant is one across and hangs down from y = 0; the spout is one across too, with its lip at y = 0.</summary>
        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material pipe = Skins.Of(Surface.Plate, new Color(0.2f, 0.17f, 0.105f), 3f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.36f, 0.33f, 0.25f), 2f, 0.06f), iron = Skins.Of(Surface.Plate, new Color(0.09f, 0.08f, 0.06f), 2.2f, 0.04f);
            if (key == "main")
            {
                // The main it all comes from, right across above the lane and into the walls, on hangers.
                MeshKit.Child(t, "Main", Foundry.Lathe("sump main", 18, new Vector2(-46f, 1.5f), new Vector2(46f, 1.5f)), pipe, new Vector3(0f, Lip + 3.6f, 0f), new Vector3(0f, 90f, 0f));
                for (int k = -7; k <= 7; k++) MeshKit.Child(t, "Flange", Foundry.Lathe("sump flange", 18, new Vector2(-0.3f, 1.4f), new Vector2(-0.3f, 1.95f), new Vector2(0.3f, 1.95f), new Vector2(0.3f, 1.4f)), steel, new Vector3(k * 6.2f, Lip + 3.6f, 0f), new Vector3(0f, 90f, 0f));
                for (int k = -2; k <= 2; k++) Kitbash.Of("Bridge_Truss").Coat(iron).Fill(1f, 12f, 1f).Put(t, new Vector3(k * 11f + 3f, Lip + 10.6f, 0f));
                return;
            }
            if (key == "spout")
            {
                MeshKit.Child(t, "Throat", Foundry.Hull("sump spout", new Foundry.Rib(-0.6f, 1.02f, 2.2f, 0.12f), new Foundry.Rib(0.6f, 1.04f, 2.4f, 0.12f), new Foundry.Rib(2.6f, 0.8f, 2f, 0.2f)), pipe, Vector3.zero, new Vector3(-90f, 0f, 0f));
                MeshKit.Child(t, "Lip", Foundry.Hull("sump lip", new Foundry.Rib(-0.3f, 1.1f, 2.6f, 0.08f), new Foundry.Rib(0.2f, 1.1f, 2.6f, 0.08f)), steel, new Vector3(0f, -0.3f, 0f), new Vector3(-90f, 0f, 0f));
                return;
            }
            Material wet = new Material(Look.Lit(new Color(0.055f, 0.075f, 0.026f), 0.35f)) { name = "coolant" };
            wet.SetFloat("_Smoothness", 0.94f);
            // A sheet with folds in it, closed front and back. The folds repeat, so it can run for ever.
            const int across = 10, down = 140;
            var k2 = new MeshKit();
            Vector3 At(int i, int j, float face)
            {
                float u = i / (float)across, y = -j * 0.3f, a = -y / Turn * Tunnel.TwoPi, edge = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(2f * u - 1f), 3f)));
                float fold = 0.62f + 0.16f * Mathf.Sin(u * 17f + 0.9f * Mathf.Sin(a)) + 0.13f * Mathf.Sin(a * 2f + u * 9f) + 0.08f * Mathf.Sin(a * 3f - u * 23f);
                return new Vector3((u - 0.5f) * (0.97f + 0.03f * Mathf.Sin(a + 2f)), y, face * edge * fold);
            }
            for (int j = 0; j < down; j++)
                for (int i = 0; i < across; i++)
                    for (int f = -1; f <= 1; f += 2) k2.Quad(At(i, j, f), At(i + 1, j, f), At(i + 1, j + 1, f), At(i, j + 1, f), new Vector3(0f, 0f, f));
            Mesh sheet = k2.Build("coolant sheet");
            Modelling.Smooth(sheet);
            MeshKit.Child(t, "Sheet", sheet, wet, Vector3.zero, Vector3.zero);
        });

        protected override void Build(Row r)
        {
            Part("main", r.T);
            foreach (Fall f in (Fall[])r.Own)
            {
                Transform s = Part("spout", r.T);
                s.localPosition = new Vector3(f.X, Lip, 0f);
                s.localScale = new Vector3(f.Wide, 1f, 1f);
                f.Sheet = Smith.Node(r.T, "Fall", new Vector3(f.X, Lip, 0f));
                f.Run = Part("run", f.Sheet);
                f.Run.localScale = new Vector3(f.Wide, 1f, 1f);
                f.Drips = new Transform[f.Valve ? 5 : 0];
                Mesh drop = Foundry.Lathe("slick gout", 8, new Vector2(-1.6f, 0f), new Vector2(-0.6f, 0.26f), new Vector2(0.2f, 0.5f), new Vector2(0.7f, 0.36f), new Vector2(0.9f, 0f));
                for (int i = 0; i < f.Drips.Length; i++) f.Drips[i] = MeshKit.Child(r.T, "Drip", drop, Look.Glow(new Color(0.62f, 1f, 0.26f), 0.9f), Vector3.zero, new Vector3(90f, 0f, 0f), 0.5f).transform;
            }
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (Fall f in (Fall[])r.Own)
            {
                // Shut, it waits up in its own spout. Open, its front comes down; open long enough, it only runs.
                float open = f.Valve ? Opens - t : 99f, down = Mathf.Clamp01(open / Drops);
                f.Sheet.gameObject.SetActive(open > 0f);
                f.Run.localPosition = new Vector3(0f, open < Drops ? 0f : Turn - Mathf.Repeat(Clock * 26f, Turn), 0f);
                f.Run.localScale = new Vector3(f.Wide, Mathf.Max(0.01f, down * down), 1f);
                if (f.Said == 0 && f.Valve && open > 0f) { f.Said = 1; AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.6f); }
                for (int i = 0; i < f.Drips.Length; i++)
                {
                    float u = Mathf.Repeat(Clock * 1.7f + i * 0.37f, 1f);
                    f.Drips[i].gameObject.SetActive(open <= 0f && z < 110f);
                    f.Drips[i].localPosition = new Vector3(f.X + f.Wide * ((i + 0.5f) / f.Drips.Length - 0.5f), Lip - 0.6f - 30f * u * u, 0f);
                }
                if (f.Said < 2 && z < 1f)
                {
                    // It has wetted the ring at both places where it goes through it.
                    f.Said = 2;
                    float x = Mathf.Clamp(f.X / Tunnel.RingRadius, -0.96f, 0.96f), a = Mathf.Acos(x), half = Mathf.Clamp(f.Wide * 0.11f + 0.3f, 0.4f, 1.1f);
                    slick.Lay(a, half, 3.4f, new Vector3(f.X, Lip, 0f));
                    slick.Lay(-a, half, 3.4f, new Vector3(f.X, Lip, 0f));
                }
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            foreach (Fall f in (Fall[])r.Own) if (Mathf.Abs(p.x - f.X) < f.Wide * 0.5f + Clear(hull) && p.y < Lip) return true;
            return false;
        }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            foreach (Fall f in (Fall[])r.Own) if (Mathf.Abs(p.x - f.X) < f.Wide * 0.5f && (!f.Valve || Opens - t > Drops)) return true;
            return false;
        }
    }

    /// <summary>The moment of stage 74: the pool lies under the ship with not a mark on it, black, and the captive star far below is in it, twice as near as it is.</summary>
    public sealed class StillPool : StageScene
    {
        const float Run = 12f, Level = -13.2f;
        Transform pool;
        MeshRenderer star, core, streak;

        public static void Create(Game g)
        {
            var s = Begin<StillPool>(g, "Still Pool");
            s.pool = Smith.Node(s.transform, "Pool");
            var k = new MeshKit();
            k.Quad(new Vector3(-70f, 0f, -20f), new Vector3(70f, 0f, -20f), new Vector3(70f, 0f, 150f), new Vector3(-70f, 0f, 150f), Vector3.up);
            MeshKit.Child(s.pool, "Surface", k.Build("still pool"), Look.Glow(new Color(0.007f, 0.007f, 0.004f), 1f), Vector3.zero, Vector3.zero);
            // Flat on the water, and drawn out toward you as a light in water is.
            s.star = Signals.Light(s.pool, "Star", Look.HaloCard, new Vector3(0f, 0.05f, 62f));
            s.core = Signals.Light(s.pool, "Star core", Look.HaloCard, new Vector3(0f, 0.07f, 62f));
            s.streak = Signals.Light(s.pool, "Streak", Look.HaloCard, new Vector3(0f, 0.06f, 40f));
            foreach (MeshRenderer r in new[] { s.star, s.core, s.streak }) r.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            if (Age > Run + 3f) { Destroy(gameObject); return; }
            float up = Tunnel.EaseInOut(Age / 3f) * (1f - Tunnel.EaseInOut((Age - Run) / 3f));
            pool.localPosition = new Vector3(0f, Mathf.Lerp(-34f, Level, up), 0f);
            // One slow breath goes over it, and it is still again.
            float stir = Mathf.Exp(-Mathf.Pow((Age - 7.5f) / 0.8f, 2f)), x = Bend(62f).x * 0.6f;
            float shake = 1f + 0.14f * stir * Mathf.Sin(Age * 11f);
            star.transform.localPosition = new Vector3(x, 0.05f, 62f); core.transform.localPosition = new Vector3(x, 0.07f, 62f); streak.transform.localPosition = new Vector3(x * 0.8f, 0.06f, 40f);
            star.transform.localScale = new Vector3(46f * shake, 86f / shake, 1f);
            core.transform.localScale = new Vector3(13f / shake, 34f * shake, 1f);
            streak.transform.localScale = new Vector3(5f * shake, 90f, 1f);
            Signals.Tint(star, new Color(1f, 0.52f, 0.16f) * (0.9f * up));
            Signals.Tint(core, new Color(1f, 0.86f, 0.6f) * (2f * up));
            Signals.Tint(streak, new Color(1f, 0.6f, 0.26f) * (0.5f * up));
        }
    }
}
