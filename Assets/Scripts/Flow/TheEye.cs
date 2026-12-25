using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 89, THE EYE (RSG-T219): dead calm in the middle of the storm, with a city's streets hanging in it. Pieces of the city turn slowly
    /// across the lane and are gone round, over or under; a tower's glass front hangs where it burst, not yet fallen. ARGUS keeps it all there.
    /// </summary>
    public static class TheEye
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(89);
            // Streets: seconds after the last; what hangs there (R a roadway across the middle, X two of them crossed, B a block hanging in
            // from one side, D a block from both, G burst glass with one gap); how far round from you it stands; how fast it turns, in degrees a second.
            HazardStep Streets(params (float after, char kind, float round, float turn)[] list) => new HazardStep().Add(0.1f, g => HungStreets.Create(g, list));

            l.Add(new WaveStep(new WaveSpec { Pattern = "SS4SS4SS4SS4", Streams = 2, SpinTurns = 1.1f, EnterTime = 3f, FormationSpin = 0.2f, DiveEvery = 2.3f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Streets in the air, turning - go round them", 2.3f));
            l.Add(Streets((0f, 'R', 90f, 9f), (2.6f, 'B', 0f, -8f), (2.5f, 'R', 20f, -11f), (2.5f, 'D', 60f, 8f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "4S44S44S44S4", Also = "Sniper Decoy", Streams = 3, SpinTurns = -1.3f, EnterTime = 2.8f, FormationSpin = 0.26f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 17f }));
            // The moment: a cafe table, just as it was left, and a glass coming off it that has not landed yet.
            l.Add(new SceneStep(DroppedGlass.Create, 13f));
            l.Add(new BannerStep("", "Burst glass, still hanging - one way through", 2.1f));
            l.Add(Streets((0f, 'G', 70f, 0f), (2.7f, 'G', -80f, 0f), (2.7f, 'X', 45f, 7f)));
            StageKit.Breather(l, "Nothing moves here - free points", 1.4f);
            l.Add(new BannerStep("", "The middle of the city - all of it, all at once", 1.9f));
            l.Add(Streets((0.4f, 'X', 45f, 10f), (2.4f, 'B', 0f, 9f), (2.3f, 'G', 95f, 0f), (2.6f, 'D', 80f, -10f), (2.4f, 'X', 45f, -12f), (2.4f, 'G', -60f, 0f), (2.6f, 'R', 0f, 14f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "4S6S4S6S4S6S4S6S", Also = "Phalanx Jammer", Streams = 4, SpinTurns = 1.5f, TwoRings = true, EnterTime = 2.7f, FormationSpin = 0.32f, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 17.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 89, "Battle station ahead - whatever it looks at, stops");
            return l;
        }
    }

    /// <summary>
    /// Pieces of a city hung in still air across the lane, each turning slowly about it: whole roadways with their kerbs, railings and cars, the
    /// tops of buildings, and glass fronts caught as they burst.
    /// </summary>
    public sealed class HungStreets : Reach
    {
        const float RoadThick = 0.95f, BlockFrom = 4.9f, BlockWide = 3.7f, Gap = 0.74f, GlassFrom = 4.4f, GlassTo = 12f, Half = 2.4f;
        static readonly Color Slab = new Color(0.36f, 0.4f, 0.5f), Tar = new Color(0.12f, 0.13f, 0.17f), Front = new Color(0.3f, 0.35f, 0.46f), Steel = new Color(0.2f, 0.22f, 0.28f),
            Pane = new Color(0.62f, 0.76f, 0.9f), Line = new Color(0.75f, 0.76f, 0.7f), Lamp = new Color(1f, 0.82f, 0.5f);

        public static HungStreets Create(Game g, (float after, char kind, float round, float turn)[] list)
        {
            var c = Begin<HungStreets>(g, "Hung Streets");
            foreach ((float after, char kind, float round, float turn) in list) c.Add(after, kind, g.Player.Angle + round * Mathf.Deg2Rad).Swing = turn * Mathf.Deg2Rad;
            return c;
        }

        protected override float Deep => Half;

        /// <summary>Which way it lies with so many seconds to go: at 0 it lies where it was put.</summary>
        static float Lies(Row r, float t) => r.At - r.Swing * t;

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            // Asked where to fly, it allows for the whole wing.
            if (hull > 0.6f) hull += 0.6f;
            Vector2 q = Forge.Turn(-Lies(r, t) * Mathf.Rad2Deg) * p;
            switch (r.Kind)
            {
                case 'R': return Mathf.Abs(q.y) < RoadThick + hull;
                case 'X': return Mathf.Abs(q.y) < RoadThick + hull || Mathf.Abs(q.x) < RoadThick + hull;
                case 'B': return q.x > BlockFrom - hull && Mathf.Abs(q.y) < BlockWide + hull;
                case 'D': return Mathf.Abs(q.x) > BlockFrom - hull && Mathf.Abs(q.y) < BlockWide + hull;
                default:
                    float far = q.magnitude;
                    return far > GlassFrom - hull && far < GlassTo + hull && Mathf.Abs(Mathf.Atan2(q.y, q.x)) > Gap - hull / Mathf.Max(1f, far);
            }
        }

        protected override void Build(Row r)
        {
            switch (r.Kind)
            {
                case 'R': Road(r.T, 0f, r.N, 0f); break;
                case 'X': Road(r.T, 0f, r.N, 0f); Road(r.T, 90f, r.N + 1, 0.12f); break;
                case 'B': Block(r.T, 0f, r.N); break;
                case 'D': Block(r.T, 0f, r.N); Block(r.T, 180f, r.N + 1); break;
                default: Glass(r.T); break;
            }
        }

        protected override void Pose(Row r, float t, float dt) => r.T.localRotation = Forge.Turn(Lies(r, t) * Mathf.Rad2Deg);

        static Transform Turned(Transform on, string name, float degrees)
        {
            Transform t = Smith.Node(on, name);
            t.localRotation = Forge.Turn(degrees);
            return t;
        }

        /// <summary>A length of roadway through the middle of the lane: deck, kerbs, a line down it, broken ends, girders under it, a railing and
        /// two cars still parked. All of it stays inside the slab that Solid knows.</summary>
        static void Road(Transform on, float degrees, int seed, float shrink)
        {
            Transform t = Turned(on, "Roadway", degrees);
            float d = Half - 0.1f - shrink;
            Act01A.Weld(t, "hung street deck " + shrink, Skins.Of(Surface.Plate, Slab, 9f, 0.12f), s =>
            {
                for (int i = 0; i < 6; i++) s.Box(new Vector3((i - 2.5f) * 4.1f, -0.12f, 0f), new Vector3(4.04f, 0.5f, d * 2f - 0.18f * (i % 2)));
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(0f, 0.24f, e * (d - 0.36f)), new Vector3(24.4f, 0.26f, 0.7f));
                    for (int k = 0; k < 4; k++) s.Lump(new Vector3(e * (12.4f + 0.2f * (k % 2)), -0.1f, (k - 1.5f) * 1.05f), new Vector3(0.7f, 0.42f, 0.7f), Quaternion.Euler(0f, 50f * k, 0f), 0.2f, 7, 4);
                }
            });
            Act01A.Weld(t, "hung street tar " + shrink, Look.Lit(Tar, 0.1f), s => s.Box(new Vector3(0f, 0.16f, 0f), new Vector3(24.2f, 0.08f, d * 2f - 1.5f)));
            Act01A.Weld(t, "hung street lines", Look.Lit(Line, 0.2f), s => { for (int i = 0; i < 9; i++) s.Box(new Vector3((i - 4f) * 2.6f, 0.22f, 0f), new Vector3(1.4f, 0.03f, 0.16f)); });
            Act01A.Weld(t, "hung street girders " + shrink, Skins.Of(Surface.Plate, Steel, 6f, 0.08f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(0f, -0.58f, e * d * 0.62f), new Vector3(24f, 0.5f, 0.24f)).Box(new Vector3(0f, -0.84f, e * d * 0.62f), new Vector3(24f, 0.1f, 0.6f));
                    // Bars standing out of the broken end.
                    for (int k = 0; k < 5; k++) s.Rod(new Vector3(e * 12f, -0.1f, (k - 2f) * 0.8f), new Vector3(e * (12.9f + 0.3f * (k % 3)), -0.3f + 0.2f * (k % 2), (k - 2f) * 0.85f), 0.04f, 5);
                }
                for (int i = 0; i < 11; i++) s.Box(new Vector3((i - 5f) * 2.3f, -0.58f, 0f), new Vector3(0.18f, 0.36f, d * 1.2f));
                for (int i = 0; i < 12; i++) s.Box(new Vector3((i - 5.5f) * 2f, 0.6f, d - 0.12f), new Vector3(0.08f, 0.56f, 0.08f));
                s.Box(new Vector3(0f, 0.86f, d - 0.12f), new Vector3(22.6f, 0.07f, 0.1f));
            });
            Color paint = seed % 2 == 0 ? new Color(0.42f, 0.14f, 0.12f) : new Color(0.16f, 0.3f, 0.4f);
            float at = 5.2f + 1.6f * (seed % 3);
            Act01A.Weld(t, "hung street cars " + seed % 3, Skins.Of(Surface.Plate, paint, 7f, 0.1f), s =>
            {
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(e * at, 0.44f, e * 0.8f), new Vector3(2.9f, 0.3f, 1.2f)).Box(new Vector3(e * at - 0.1f, 0.68f, e * 0.8f), new Vector3(1.6f, 0.22f, 1.02f));
            });
            Act01A.Weld(t, "hung street tyres " + seed % 3, Look.Lit(Tar * 0.5f, 0.05f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                    for (int k = 0; k < 4; k++) s.Box(new Vector3(e * at + (k % 2 == 0 ? -0.95f : 0.95f), 0.34f, e * 0.8f + (k < 2 ? -0.56f : 0.56f)), new Vector3(0.5f, 0.3f, 0.2f));
            });
        }

        /// <summary>The top of a building, hanging in from outside with its roof toward the middle of the lane: floors of windows, a parapet, a stair
        /// head, tanks and plant on the roof, and torn floors where the rest of it was.</summary>
        static void Block(Transform on, float degrees, int seed)
        {
            Transform t = Turned(on, "Block", degrees);
            const float roof = BlockFrom + 1.1f, w = BlockWide - 0.15f, d = Half - 0.15f;
            float side = seed % 2 == 0 ? 1f : -1f;
            Act01A.Weld(t, "hung street rooms", Skins.Of(Surface.Windows, Front, 8f, 0.14f, Lamp * 0.5f), s => s.Box(new Vector3((roof + 12.4f) * 0.5f, 0f, 0f), new Vector3(12.4f - roof, w * 2f - 0.5f, d * 2f - 0.4f)));
            Act01A.Weld(t, "hung street floors", Skins.Of(Surface.Plate, Slab, 9f, 0.12f), s =>
            {
                for (int i = 0; i < 5; i++) s.Box(new Vector3(roof + 0.1f + i * 1.45f, 0f, 0f), new Vector3(0.2f, w * 2f, d * 2f));
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(roof - 0.24f, e * (w - 0.12f), 0f), new Vector3(0.6f, 0.24f, d * 2f)).Box(new Vector3(roof - 0.24f, 0f, e * (d - 0.12f)), new Vector3(0.6f, w * 2f, 0.24f));
                    for (int k = -1; k <= 1; k += 2) s.Box(new Vector3((roof + 12.6f) * 0.5f, e * (w - 0.15f), k * (d - 0.18f)), new Vector3(12.6f - roof, 0.3f, 0.36f));
                }
                for (int k = 0; k < 6; k++) s.Lump(new Vector3(12.7f, (k - 2.5f) * 1.2f, 0.7f * (k % 2 * 2 - 1)), new Vector3(0.7f, 0.8f, 1f), Quaternion.Euler(k * 40f, 0f, k * 70f), 0.2f, 7, 4);
            });
            Act01A.Weld(t, "hung street plant " + side, Skins.Of(Surface.Plate, Steel * 1.5f, 6f, 0.1f), s =>
            {
                s.Box(new Vector3(roof - 0.5f, side * w * 0.45f, 0.3f), new Vector3(1f, 1.7f, 1.9f));
                for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(roof - 0.32f, -side * w * 0.12f, e * 0.85f), new Vector3(0.6f, 1.1f, 1f));
                s.Lathe(new[] { new Vector2(0f, -0.45f), new Vector2(0.72f, -0.45f), new Vector2(0.72f, 0.35f), new Vector2(0f, 0.5f) }, 14, new Vector3(roof - 0.5f, -side * w * 0.68f, 0.4f), Quaternion.Euler(0f, 0f, 90f));
                for (int k = 0; k < 3; k++) s.Rod(new Vector3(roof, side * w * (0.1f + 0.1f * k), -1.4f), new Vector3(BlockFrom + 0.1f, side * w * (0.1f + 0.1f * k), -1.4f), 0.05f, 5);
            });
        }

        /// <summary>A glass front caught as it burst: shards standing in the air all round, and one way through where the frame was.</summary>
        static void Glass(Transform on)
        {
            Transform t = Smith.Node(on, "Burst front");
            Act01A.Weld(t, "hung street shards", Look.Lit(Pane, 0.32f), s =>
            {
                for (int i = 0; i < 120; i++)
                {
                    float round = (i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(Gap + 0.17f, Mathf.PI, Forms.Hash(i, 7)), r = Mathf.Lerp(GlassFrom + 0.7f, GlassTo - 0.8f, Forms.Hash(i, 3)), big = 0.35f + 0.75f * Forms.Hash(i, 5) * Forms.Hash(i, 6);
                    Quaternion q = Quaternion.Euler(360f * Forms.Hash(i, 11), 360f * Forms.Hash(i, 12), 360f * Forms.Hash(i, 13));
                    Vector3 c = Forge.Polar(round, r, (Forms.Hash(i, 4) - 0.5f) * Half * 1.5f), u = q * Vector3.right * big, v = q * Vector3.up * (big * (0.5f + 0.5f * Forms.Hash(i, 9))), n = q * Vector3.forward * 0.03f;
                    // A long shard, its four corners uneven, to be seen from both sides.
                    s.Face(c - u + n, c - v * 0.7f + n, c + u * 0.8f + n, c + v + n, n).Face(c - u - n, c - v * 0.7f - n, c + u * 0.8f - n, c + v - n, -n);
                }
            });
            // What is left of its frame, either side of the gap: this is the way in.
            Act01A.Weld(t, "hung street frame", Skins.Of(Surface.Plate, Steel * 1.6f, 6f, 0.12f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    float a = e * (Gap + 0.1f);
                    s.Beam(Forge.Polar(a, GlassFrom + 0.1f), Forge.Polar(a, GlassTo), 0.26f);
                    for (int k = 0; k < 4; k++) s.Beam(Forge.Polar(a, GlassFrom + 0.6f + 2f * k), Forge.Polar(a + e * (0.16f + 0.07f * (k % 2)), GlassFrom + 0.7f + 2f * k), 0.16f);
                }
            });
            Act01A.Weld(t, "hung street frame lamps", Look.Glow(Lamp, 1.7f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                    for (int k = 0; k < 4; k++) s.Box(Forge.Polar(e * (Gap + 0.1f), GlassFrom + 1f + 2f * k, -0.2f), new Vector3(0.5f, 0.12f, 0.1f), Forge.Turn(e * (Gap + 0.1f) * Mathf.Rad2Deg));
            });
        }
    }

    /// <summary>
    /// The stage's set piece: a cafe table with its chairs, its papers in the air, and a glass that has just gone over the edge. It has been falling
    /// all this time. You fly up to it, it hangs there in front of you with the water half out of it, and you leave it behind, still falling.
    /// </summary>
    public sealed class DroppedGlass : StageScene
    {
        Transform set, glass;
        readonly List<Transform> papers = new List<Transform>();

        public static void Create(Game g)
        {
            var d = Begin<DroppedGlass>(g, "Dropped Glass");
            d.Build();
            d.Step(0f);
        }

        static Material Plate(float r, float g, float b, float tile = 6f) => Skins.Of(Surface.Plate, new Color(r, g, b), tile, 0.12f);

        /// <summary>Turned about the upright: x of the line is the height, y how wide.</summary>
        static void Turned(Transform on, string key, Material m, Vector3 at, params Vector2[] line) => Smith.Bit(on, key, Foundry.Lathe(key, 28, line), m, at, new Vector3(-90f, 0f, 0f));

        void Build()
        {
            set = Smith.Node(transform, "Table");
            set.localScale = Vector3.one * 1.5f;
            Material iron = Plate(0.24f, 0.26f, 0.32f), top = Plate(0.62f, 0.64f, 0.68f, 8f), cloth = Look.Lit(new Color(0.5f, 0.2f, 0.17f), 0.12f), paper = Look.Lit(new Color(0.86f, 0.87f, 0.84f), 0.25f), pane = Look.Lit(new Color(0.7f, 0.86f, 0.96f), 0.45f);
            Transform table = Smith.Node(set, "Top", new Vector3(-0.7f, -0.5f, 0f));
            table.localRotation = Quaternion.Euler(4f, 0f, -7f);
            Turned(table, "eye table top", top, Vector3.zero, new Vector2(-0.06f, 0f), new Vector2(-0.06f, 1.25f), new Vector2(0f, 1.32f), new Vector2(0.05f, 1.28f), new Vector2(0.05f, 0f));
            Turned(table, "eye table leg", iron, Vector3.zero, new Vector2(-1.9f, 0f), new Vector2(-1.9f, 0.7f), new Vector2(-1.82f, 0.66f), new Vector2(-1.7f, 0.13f), new Vector2(-0.3f, 0.09f), new Vector2(-0.06f, 0.4f));
            Turned(table, "eye saucer", paper, new Vector3(-0.45f, 0.06f, -0.3f), new Vector2(0f, 0f), new Vector2(0f, 0.24f), new Vector2(0.05f, 0.4f), new Vector2(0.03f, 0.25f), new Vector2(0.02f, 0f));
            for (int i = 0; i < 2; i++)
            {
                Transform chair = Smith.Node(set, "Chair", i == 0 ? new Vector3(-2.9f, -1.4f, 0.4f) : new Vector3(1.9f, -1.9f, 1f));
                chair.localRotation = i == 0 ? Quaternion.Euler(8f, 70f, 6f) : Quaternion.Euler(-14f, -110f, 34f);
                Smith.Bit(chair, "Seat", Foundry.Hull("eye seat", Smith.Rib(-0.5f, 0.95f, 0.1f, 0.04f), Smith.Rib(0.5f, 1.05f, 0.1f, 0.04f)), cloth);
                for (int s = -1; s <= 1; s += 2)
                {
                    Smith.Bit(chair, "Back leg", Foundry.Rod("eye chair back", 6, 0.05f, 0.04f, new Vector3(0f, -0.95f, -0.6f), new Vector3(0f, 0f, -0.48f), new Vector3(0f, 0.7f, -0.6f), new Vector3(0f, 1.1f, -0.7f)), iron, new Vector3(s * 0.44f, 0f, 0f));
                    Smith.Bit(chair, "Leg", Foundry.Rod("eye chair leg", 6, 0.05f, 0.04f, new Vector3(0f, 0f, 0.44f), new Vector3(0f, -0.5f, 0.47f), new Vector3(0f, -0.95f, 0.54f)), iron, new Vector3(s * 0.46f, 0f, 0f));
                }
                for (int k = 0; k < 3; k++) Smith.Bit(chair, "Slat", MeshKit.Box(new Vector3(0.9f, 0.13f, 0.04f)), cloth, new Vector3(0f, 0.5f + 0.24f * k, -0.58f - 0.045f * k), new Vector3(-10f, 0f, 0f));
            }
            for (int i = 0; i < 9; i++)
            {
                int bent = i % 3;
                Mesh sheet = Foundry.Sheet("eye paper" + bent, 5, 4, (u, v) => new Vector3((u - 0.5f) * 0.6f, (v - 0.5f) * 0.42f, 0.1f * Mathf.Sin(u * 3f + bent) * (v + 0.3f)), (u, v) => 0.008f);
                papers.Add(Smith.Bit(set, "Paper", sheet, paper, new Vector3(-3.4f + 6.8f * Forms.Hash(i, 1), 0.3f + 2.4f * Forms.Hash(i, 2), 1.6f * (Forms.Hash(i, 3) - 0.5f)), new Vector3(360f * Forms.Hash(i, 4), 360f * Forms.Hash(i, 5), 40f)));
            }
            // The glass, tipped over the edge, and the water that has begun to leave it.
            glass = Smith.Node(set, "Glass");
            Turned(glass, "eye glass", pane, Vector3.zero, new Vector2(-0.42f, 0f), new Vector2(-0.42f, 0.24f), new Vector2(0.42f, 0.31f), new Vector2(0.42f, 0.28f), new Vector2(-0.34f, 0.21f), new Vector2(-0.34f, 0f));
            Smith.Bit(glass, "Water", Foundry.Rod("eye water", 12, 0.2f, 0.03f, new Vector3(0f, -0.25f, 0f), new Vector3(0.02f, 0.25f, 0f), new Vector3(0.2f, 0.7f, 0.03f), new Vector3(0.62f, 0.95f, 0.1f), new Vector3(1.12f, 0.92f, 0.05f)), Look.Lit(new Color(0.36f, 0.62f, 0.86f), 0.4f));
            for (int i = 0; i < 9; i++) Smith.Bit(glass, "Drop", MeshKit.Ico(0.035f + 0.01f * (i % 5), 1), Look.Lit(new Color(0.5f, 0.74f, 0.95f), 0.5f), new Vector3(0.9f + 0.9f * Forms.Hash(i, 22), 0.75f + 0.4f * Forms.Hash(i, 23), 0.3f * (Forms.Hash(i, 24) - 0.5f)));
        }

        protected override void Step(float dt)
        {
            // Up to it out of the haze, a long slow look, and then it goes by over your shoulder, wide of the ring.
            float near = Tunnel.EaseOut(Mathf.Clamp01(Age / 4.2f)), by = Mathf.Clamp01((Age - 9.2f) / 3.4f);
            by *= by;
            set.localPosition = new Vector3(20f * by, 0.4f + 13f * by, Mathf.Lerp(120f, 15f, near) - 0.8f * Mathf.Clamp(Age - 4.2f, 0f, 5f) - 40f * by * by);
            set.localRotation = Quaternion.Euler(6f, -14f + 1.6f * Age, 2f);
            // A second here is most of a day out there: it turns, and it falls, by a hair.
            glass.localRotation = Quaternion.Euler(0f, 0f, -48f - 1.5f * Age);
            glass.localPosition = new Vector3(1.05f + 0.006f * Age, -0.75f - 0.018f * Age, -0.9f);
            foreach (Transform p in papers) p.Rotate(0.5f * dt, 0.8f * dt, 0f);
            if (Age > 13f) Destroy(gameObject);
        }
    }
}
