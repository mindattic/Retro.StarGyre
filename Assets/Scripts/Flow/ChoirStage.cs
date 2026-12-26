using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 60, THE CHOIR (RSG-T135): the great round chamber at the bottom of the halls. Iron banners and crowns of lamps hang across the way and
    /// change places on the beat of the chant, twice, and then hold still for the rest that follows; you go through in the rests. Then the voice speaks, and all
    /// of it stops.
    /// </summary>
    static class ChoirStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(60);
            // A letter to a gantry, by what it covers in the rest you pass it in: a banner on the left or right, a crown of lamps up or down.
            HazardStep Chant(float delay, float phrase, string rows) => new HazardStep().Add(delay, g => ChantGantries.Create(g, phrase, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "QDDQDDQDD", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.6f, DiveEvery = 2.1f, FireEvery = 2.5f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "They move twice, then rest - go through in the rests", 2.4f));
            l.Add(Chant(0.1f, 2.1f, "LRUD"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WQWWQWWQWWQW", Also = "Carrier ShieldBearer", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "The chant is getting faster", 2f));
            l.Add(new TogetherStep(
                Chant(0.4f, 1.8f, "RULDRLU"),
                new WaveStep(new WaveSpec { Pattern = "DDQDDQDD", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: ten thousand people stop singing.
            l.Add(new SceneStep(g => Silence.Create(g), 11.5f));
            StageKit.Breather(l, "Nobody is singing - free points", 1.7f);
            l.Add(new BannerStep("", "Some of them have started again", 1.8f));
            l.Add(Chant(0.1f, 1.55f, "LURDLRUDRL"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "QKDQKDQKDQKDQKDQ", Also = "PackLeader NetCaster", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.42f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 60, "Eight ships, standing in a ring, and one of them is leading");
            return l;
        }
    }

    /// <summary>The iron that hangs in the chamber (RSG-T135): the gantry, the banner on its trolley, and the crown of lamps.</summary>
    static class ChamberIron
    {
        internal const float Rail = 20f, BannerWide = 13f, BannerLong = 31f;
        static readonly Color Candle = new Color(1f, 0.8f, 0.48f);

        static Material Iron => Skins.Of(Surface.Plate, new Color(0.1f, 0.092f, 0.085f), 2.4f, 0.05f);
        static Material Gilt => Skins.Of(Surface.Plate, new Color(0.5f, 0.36f, 0.14f), 2.2f, 0.09f);
        static Material Enamel => Skins.Of(Surface.Plate, new Color(0.34f, 0.31f, 0.25f), 3f, 0.08f);

        internal static void Gantry(Transform t)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(t, "Truss", Lastlight.Lattice(72f, 1.8f, 0.36f, 24), Iron, new Vector3(-36f, Rail + 1.6f, s * 1.5f), Vector3.zero);
                MeshKit.Child(t, "Leg", Foundry.Hull("chamber leg", new Foundry.Rib(0f, 3.2f, 3.2f, 0.7f), new Foundry.Rib(30f, 3.8f, 3.8f, 0.8f), new Foundry.Rib(80f, 5f, 5f, 1f)), Iron, new Vector3(s * 31f, Rail + 3f, 0f), new Vector3(90f, 0f, 0f));
            }
            for (int k = -8; k <= 8; k++) MeshKit.Child(t, "Tie", MeshKit.Box(new Vector3(0.36f, 0.36f, 3.2f)), Iron, new Vector3(k * 3.6f, Rail + 0.7f, 0f), Vector3.zero);
        }

        /// <summary>A banner of iron leaves on two chains, gilt at the edges, the sign of the Called set in it: a ring, and the signal through it.</summary>
        internal static void Banner(Transform t)
        {
            float w = BannerWide * 0.5f;
            MeshKit.Child(t, "Trolley", Foundry.Hull("banner trolley", new Foundry.Rib(-3.4f, 1.2f, 1f, 0.3f), new Foundry.Rib(0f, 2.2f, 1.7f, 0.4f), new Foundry.Rib(3.4f, 1.2f, 1f, 0.3f)), Iron, Vector3.zero, new Vector3(0f, 90f, 0f));
            MeshKit.Child(t, "Pole", Foundry.Rod("banner pole", 9, 0.42f, 0.42f, new Vector3(-w - 0.5f, -2.1f, 0f), new Vector3(w + 0.5f, -2.1f, 0f)), Gilt, Vector3.zero, Vector3.zero);
            for (int e = -1; e <= 1; e += 2)
            {
                MeshKit.Child(t, "Hanger", Foundry.Rod("banner hanger" + e, 6, 0.24f, 0.24f, new Vector3(e * 2.4f, -0.4f, 0f), new Vector3(e * w * 0.75f, -2.1f, 0f)), Iron, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Knob", Foundry.Lathe("banner knob", 10, new Vector2(-0.2f, 0.4f), new Vector2(0.2f, 0.75f), new Vector2(0.8f, 0.5f), new Vector2(1.2f, 0f)), Gilt, new Vector3(e * (w + 0.5f), -2.1f, 0f), new Vector3(0f, e * 90f, 0f));
                MeshKit.Child(t, "Edge", Foundry.Rod("banner edge" + e, 6, 0.26f, 0.2f, new Vector3(e * w, -2.1f, -0.1f), new Vector3(e * w, -BannerLong * 0.6f, -0.1f), new Vector3(e * w * 0.96f, -BannerLong, -0.1f)), Gilt, Vector3.zero, Vector3.zero);
            }
            // Leaves, lapped like slates, the lowest course cut to a point.
            Mesh leaf = Foundry.Hull("banner leaf", new Foundry.Rib(-0.12f, 2.5f, 3.4f, 0.3f), new Foundry.Rib(0.12f, 2.6f, 3.5f, 0.3f)), last = MeshKit.Keep("banner point", () => new Sculpt().Face(new Vector3(-1.25f, 1.5f, -0.1f), new Vector3(1.25f, 1.5f, -0.1f), new Vector3(0f, -2f, -0.1f), new Vector3(-0.6f, -0.25f, -0.1f), Vector3.back).Beam(new Vector3(-1.25f, 1.5f, 0f), new Vector3(0f, -2f, 0f), 0.24f).Beam(new Vector3(1.25f, 1.5f, 0f), new Vector3(0f, -2f, 0f), 0.24f).Done("point"));
            for (int row = 0; row < 9; row++)
                for (int k = -2; k <= 2; k++)
                    MeshKit.Child(t, "Leaf", row == 8 ? last : leaf, (row * 3 + k + 9) % 4 == 0 ? Enamel : Iron, new Vector3(k * 2.55f, -3.8f - row * 3.12f, (row + k + 2) % 2 * 0.14f), new Vector3(3f, 0f, 0f));
            MeshKit.Child(t, "Sign", Foundry.Lathe("banner sign", 40, new Vector2(-0.5f, 3.5f), new Vector2(-0.6f, 4f), new Vector2(-0.5f, 4.4f), new Vector2(-0.2f, 4.4f), new Vector2(-0.2f, 3.5f), new Vector2(-0.5f, 3.5f)), Gilt, new Vector3(0f, -14f, 0f), Vector3.zero);
            for (int k = -3; k <= 3; k++) { float h = k % 2 == 0 ? 2.2f - 0.4f * Mathf.Abs(k) : 4.4f - 0.7f * Mathf.Abs(k); MeshKit.Child(t, "Signal", MeshKit.Box(new Vector3(0.36f, h, 0.24f)), Gilt, new Vector3(k * 0.86f, -14f, -0.45f), Vector3.zero); }
        }

        /// <summary>A crown of lamps: three iron hoops one over another, spoked and gilt, a yoke at either end for its chains.</summary>
        internal static void Crown(Transform t)
        {
            float[] size = { 9.6f, 10.6f, 9.2f }, up = { 3.8f, 0f, -3.8f };
            for (int k = 0; k < 3; k++)
            {
                MeshKit.Child(t, "Hoop", Flat("crown hoop" + k, size[k]), k == 1 ? Gilt : Iron, new Vector3(0f, up[k], 0f), Vector3.zero);
                for (int n = 0; n < 14; n++)
                {
                    float a = n * Tunnel.TwoPi / 14f + k * 0.2f, x = Mathf.Cos(a) * size[k], z = Mathf.Sin(a) * 2.3f;
                    MeshKit.Child(t, "Cup", Foundry.Lathe("crown cup", 9, new Vector2(-0.4f, 0f), new Vector2(-0.3f, 0.24f), new Vector2(0.1f, 0.34f), new Vector2(0.35f, 0.5f), new Vector2(0.35f, 0f)), Gilt, new Vector3(x, up[k] + 0.5f, z), new Vector3(-90f, 0f, 0f));
                    if (k < 2) MeshKit.Child(t, "Bar", Foundry.Rod("crown bar" + k + n, 5, 0.13f, 0.13f, new Vector3(x, up[k], z), new Vector3(Mathf.Cos(a) * size[k + 1], up[k + 1], z)), Iron, Vector3.zero, Vector3.zero);
                }
                for (int n = -3; n <= 3; n++) MeshKit.Child(t, "Spoke", MeshKit.Box(new Vector3(0.2f, 0.2f, 4.4f)), Iron, new Vector3(n * 2.7f, up[k], 0f), Vector3.zero);
            }
            for (int e = -1; e <= 1; e += 2)
            {
                MeshKit.Child(t, "Yoke", Foundry.Rod("crown yoke" + e, 7, 0.32f, 0.32f, new Vector3(e * 9.6f, 3.8f, 0f), new Vector3(e * 12.4f, 2.4f, 0f), new Vector3(e * 12.4f, -2.4f, 0f), new Vector3(e * 9.2f, -3.8f, 0f)), Iron, Vector3.zero, Vector3.zero);
                // Its chains, long enough to run up over the gantry and away.
                GlassWheels.Chain(t, new Vector3(e * 12.4f, 3.6f, 0f), 42f, Iron);
            }
        }

        static Mesh Flat(string key, float r) => MeshKit.Keep(key, () =>
        {
            var p = new Vector3[33]; var w = new float[33];
            for (int i = 0; i <= 32; i++) { float a = i * Tunnel.TwoPi / 32f; p[i] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * 2.3f); w[i] = 0.42f; }
            return new Sculpt().Tube(p, w, 7).Done("hoop");
        });

        internal static void Flames(Transform t)
        {
            for (int k = 0; k < 9; k++) Signals.Tint(Signals.Light(t, "Flame", Look.HaloCard, new Vector3((k - 4) * 2.3f, (k % 3 - 1) * 3.8f + 1.1f, -2.4f), 2.6f), Candle * 0.75f);
        }

        /// <summary>A lamp on the trolley that burns while its banner may move and goes out while it rests.</summary>
        internal static MeshRenderer Telltale(Transform t) => Signals.Light(t, "Telltale", Look.HaloCard, new Vector3(0f, -0.4f, -1.4f), 4f);
    }

    /// <summary>
    /// Gantries across the chamber, each with a banner on a trolley or a crown of lamps on a winch, all keeping the one chant: across, back, and a rest. You
    /// come level with every one of them in a rest, a full second after it has moved for the last time.
    /// </summary>
    public sealed class ChantGantries : Works9
    {
        sealed class Hanging { public bool Crown; public float Goes; public int Left = -1; public Transform T; public Skeleton.Spring At; public MeshRenderer Lamp; }

        const float Last = 1.02f, Between = 0.42f;          // the second move is this long before you arrive, the first this long before that
        const float Side = 7.6f, Up = 7.7f;
        float phrase;
        protected override float Deep => 2.6f;
        protected override float Early => 1.1f;

        public static ChantGantries Create(Game g, float phrase, string rows)
        {
            var c = Begin<ChantGantries>(g, "Chant Gantries");
            c.phrase = phrase;
            c.Lay(phrase, rows.Length, i => new Hanging { Crown = rows[i] == 'U' || rows[i] == 'D', Goes = rows[i] == 'R' || rows[i] == 'U' ? 1f : -1f });
            Destroy(c.Copy("gantry", c.transform, ChamberIron.Gantry).gameObject);
            Destroy(c.Copy("banner", c.transform, ChamberIron.Banner).gameObject);
            Destroy(c.Copy("crown", c.transform, ChamberIron.Crown).gameObject);
            return c;
        }

        /// <summary>How many times it will still change places, so long before you are level with it.</summary>
        int Moves(float t)
        {
            if (t < Last) return 0;
            float u = t - Last;
            return Mathf.FloorToInt(u / phrase) * 2 + (Mathf.Repeat(u, phrase) >= Between ? 2 : 1);
        }

        float Aim(Hanging h, float t) => Moves(t) % 2 == 0 ? h.Goes : -h.Goes;

        protected override void Build(Row r)
        {
            var h = (Hanging)r.Own;
            Copy("gantry", r.T, ChamberIron.Gantry);
            h.T = Copy(h.Crown ? "crown" : "banner", r.T, h.Crown ? ChamberIron.Crown : (System.Action<Transform>)ChamberIron.Banner);
            if (h.Crown) ChamberIron.Flames(h.T);
            else Lastlight.Glow(h.T, new Vector3(0f, -14f, -1f), new Color(1f, 0.8f, 0.5f), 13f, 0.28f);
            h.Lamp = ChamberIron.Telltale(h.Crown ? r.T : h.T);
            if (h.Crown) h.Lamp.transform.localPosition = new Vector3(0f, ChamberIron.Rail + 1f, -2.6f);
            float t = First / Mathf.Max(1f, Brine.Rail);
            h.At.At = Aim(h, t);
            Pose(r, First, t, 0f);
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            var h = (Hanging)r.Own;
            h.At.Tick(Aim(h, t), 1.75f, 0.78f, dt);
            float at = h.At.At, sway = Mathf.Clamp(h.At.Speed, -9f, 9f);
            if (h.Crown)
            {
                h.T.localPosition = new Vector3(0f, at * Up, 0f);
                h.T.localRotation = Quaternion.Euler(0f, 0f, 0.5f * Mathf.Sin(Clock * 1.7f + r.N));
            }
            else
            {
                // Hung from its trolley, it trails behind the move.
                h.T.localPosition = new Vector3(at * Side, ChamberIron.Rail, 0f);
                h.T.localRotation = Quaternion.Euler(0f, 0f, -sway * 0.9f);
            }
            int left = Moves(t);
            if (left != h.Left)
            {
                if (h.Left >= 0 && z < 110f) AudioHub.I.Play(Sfx.Boom, 0.42f * Mathf.Clamp01(1.15f - z / 110f), left % 2 == 0 ? 0.5f : 0.62f);
                h.Left = left;
            }
            bool rest = t < Last || Mathf.Repeat(t - Last, phrase) > Between;
            Signals.Tint(h.Lamp, (rest ? new Color(1f, 0.8f, 0.46f) * 0.35f : new Color(1f, 0.42f, 0.16f) * 1.3f));
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            var h = (Hanging)r.Own;
            float at = later <= 0f ? h.At.At : Aim(h, r.Rise - later);
            if (h.Crown) return Mathf.Abs(p.x) < 11f + hull && Mathf.Abs(p.y - at * Up) < 4.5f + hull;
            return Mathf.Abs(p.x - at * Side) < ChamberIron.BannerWide * 0.5f + 0.3f + hull && p.y > ChamberIron.Rail - ChamberIron.BannerLong - hull;
        }

        protected override float Lane(Row r, float t, float from)
        {
            var h = (Hanging)r.Own;
            return h.Crown ? -h.Goes * Mathf.PI * 0.5f : h.Goes > 0f ? Mathf.PI : 0f;
        }
    }

    /// <summary>
    /// The moment of stage 60. Gantry behind gantry, two banners on each, all of them in time; and then the voice they follow speaks to them, and they draw
    /// aside to the walls and hang there, and there is nothing to hear.
    /// </summary>
    public sealed class Silence : StageScene
    {
        const int Count = 15;
        const float Start = 185f, Apart = 21f, Stops = 3.9f, Ends = 8.6f, Beat = 0.62f;
        readonly Transform[] rows = new Transform[Count], left = new Transform[Count], right = new Transform[Count];
        readonly MeshRenderer[] lamps = new MeshRenderer[Count * 2];
        readonly Skeleton.Spring[] at = new Skeleton.Spring[Count];
        float gone;
        int beats = -1;
        bool ducked;

        public static void Create(Game g) { Silence s = Begin<Silence>(g, "Silence"); s.Build(); }

        void Build()
        {
            Transform gantry = Smith.Node(transform, "Gantry"), banner = Smith.Node(transform, "Banner");
            ChamberIron.Gantry(gantry); Kitbash.Join(gantry);
            ChamberIron.Banner(banner); Kitbash.Join(banner);
            for (int i = 0; i < Count; i++)
            {
                rows[i] = Smith.Node(transform, "Row");
                Instantiate(gantry, rows[i], false);
                left[i] = Instantiate(banner, rows[i], false);
                right[i] = Instantiate(banner, rows[i], false);
                lamps[i * 2] = ChamberIron.Telltale(left[i]);
                lamps[i * 2 + 1] = ChamberIron.Telltale(right[i]);
                at[i].At = 13f;
            }
            gantry.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            Step(0f);
        }

        protected override void Step(float dt)
        {
            gone += Rail * dt;
            bool still = Age > Stops;
            int beat = still ? -2 : Mathf.FloorToInt(Age / Beat);
            if (beat != beats) { beats = beat; AudioHub.I.Play(Sfx.Boom, still ? 0.7f : 0.36f, still ? 0.3f : beat % 4 == 3 ? 0.62f : 0.5f); }
            bool quiet = still && Age < Ends;
            if (quiet != ducked) { ducked = quiet; AudioHub.I.DuckMusic(quiet); }
            bool any = false;
            for (int i = 0; i < Count; i++)
            {
                if (rows[i] == null) continue;
                float z = Start + i * Apart - gone;
                if (z < -20f) { Destroy(rows[i].gameObject); rows[i] = null; continue; }
                any = true;
                rows[i].gameObject.SetActive(z < 195f);
                Brine.OnRail(rows[i], z, 4f);
                // Together and apart with the chant; then right back to the walls. None that comes level with you is ever nearer than that.
                float want = still ? 21.5f : beat % 4 == 3 || beat % 2 == 0 ? 15f : 8.4f;
                at[i].Tick(want, still ? 0.8f : 1.7f, 0.85f, dt);
                float lean = Mathf.Clamp(at[i].Speed, -20f, 20f) * 0.35f;
                left[i].localPosition = new Vector3(-at[i].At, ChamberIron.Rail, 0f);
                right[i].localPosition = new Vector3(at[i].At, ChamberIron.Rail, 0f);
                left[i].localRotation = Quaternion.Euler(0f, 0f, lean);
                right[i].localRotation = Quaternion.Euler(0f, 0f, -lean);
                Color c = still ? new Color(1f, 0.93f, 0.8f) * 0.5f : new Color(1f, 0.5f, 0.2f);
                Signals.Tint(lamps[i * 2], c); Signals.Tint(lamps[i * 2 + 1], c);
            }
            if (!any) Destroy(gameObject);
        }

        protected override void OnDestroy()
        {
            if (ducked) AudioHub.I.DuckMusic(false);
            Brine.Release(gameObject);
        }
    }
}
