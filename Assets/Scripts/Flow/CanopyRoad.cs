using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 49, THE CANOPY (RSG-T133): down through a jungle people live in. Their roads are the living boughs, and the boughs swing under
    /// them: each has to be timed. At the end the last road breaks, with people on it.
    /// </summary>
    static class CanopyRoad
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(49);
            // A letter to a row: A from the left, B from the right, H one from either side, high and low, X two that cross.
            HazardStep Boughs(float delay, float every, int place, string rows) => new HazardStep().Add(delay, g => SwayingBoughs.Create(g, every, place, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "JJOJJOJJ", Streams = 2, SpinTurns = 1.3f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.1f, FireEvery = 2.7f, ShotSpeed = 15.5f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "People on the branches - time each crossing", 2.4f));
            l.Add(Boughs(0.1f, 2.5f, 0, "ABAH"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "OJJOJJOJJOJJ", Also = "Ambusher Swarm", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Two roads at a time", 1.8f));
            l.Add(new TogetherStep(
                Boughs(0.4f, 2.6f, 1, "AXBHX"),
                new WaveStep(new WaveSpec { Pattern = "JOJJOJ", Also = "Tether", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.8f, FormationSpin = 0.28f, DiveEvery = 2.8f, FireEvery = 3f, ShotSpeed = 15f, TimeLimit = 15f })));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("LRL", 2.6f));      // RSG-T301
            StageKit.Breather(l, "Clear air under the leaves - free points", 1.6f);
            l.Add(new BannerStep("", "These are the burnt ones", 1.8f));
            l.Add(Boughs(0.1f, 2.3f, 2, "HAXBHXAX"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJOJJOJJOJJOJJO", Also = "NetCaster PackLeader", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 1.7f, FireEvery = 2.1f, ShotSpeed = 16.5f, TimeLimit = 20f }));
            // The moment: the last road gives way, and there is a deck under it.
            l.Add(new SceneStep(g => LastBranch.Create(g), 11.5f));
            StageKit.BossFight(l, 49, "Something is wound round that wreck, and it is tightening");
            return l;
        }
    }

    /// <summary>What the canopy's roads are made of, for the ones you fly between and the one that falls.</summary>
    static class Bough
    {
        public const float Long = 37f, Out = 18.5f;         // its length; how far out it is rooted
        public static readonly Color Lantern = new Color(1f, 0.66f, 0.26f);

        /// <summary>The middle of the wood this far along, and how thick it is there.</summary>
        public static float Rise(float x) => 1.2f * Mathf.Sin(Mathf.Clamp01(x / Long) * Mathf.PI);
        public static float Thick(float x) => 1.62f - 0.024f * x;

        static float Hash(int a, int b) { float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return s - Mathf.Floor(s); }

        /// <summary>From x0 to x1 of a bough along +x, its road on top. place: 0 in leaf, 1 in the dark below, 2 burnt.</summary>
        public static void Build(Transform on, int place, int kind, float x0, float x1)
        {
            bool burnt = place == 2;
            Material bark = burnt ? Skins.Of(Surface.Rock, new Color(0.085f, 0.075f, 0.07f), 5f, 0.05f) : Skins.Of(Surface.Rock, place == 1 ? new Color(0.21f, 0.2f, 0.22f) : new Color(0.34f, 0.26f, 0.17f), 5f, 0.1f);
            Material skin = burnt ? Skins.Of(Surface.Molten, new Color(0.13f, 0.09f, 0.075f), 3f, 0.1f, new Color(1f, 0.34f, 0.08f) * 0.9f) : Skins.Of(Surface.Hide, place == 1 ? new Color(0.13f, 0.3f, 0.29f) : new Color(0.24f, 0.36f, 0.12f), 3f, 0.14f);
            Material plank = Skins.Of(Surface.Rock, burnt ? new Color(0.16f, 0.13f, 0.11f) : new Color(0.46f, 0.36f, 0.24f), 1.5f, 0.12f), rope = Look.Lit(new Color(0.42f, 0.36f, 0.26f), 0.15f);
            Material leaf = Look.Lit(place == 1 ? new Color(0.09f, 0.26f, 0.24f) : new Color(0.25f, 0.42f, 0.1f), 0.18f), bright = Look.Lit(place == 1 ? new Color(0.2f, 0.62f, 0.54f) : new Color(0.52f, 0.66f, 0.17f), 0.4f);

            // The wood: a main stem, two lesser ones grown round it, and a pelt of moss (or char, still alight in its cracks) along the top.
            int n = Mathf.Max(4, Mathf.CeilToInt((x1 - x0) / 1.3f));
            for (int s = 0; s < 3; s++)
            {
                var path = new Vector3[n + 1]; var thick = new float[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(x0, x1, i / (float)n), r = Thick(x), a = x * 0.33f + s * 3.1f + kind;
                    float end = Mathf.Min(1f, Mathf.Min((x - x0) / 0.8f + (x0 > 0f ? 0.35f : 1f), (x1 - x) / 0.8f + (x1 < Long ? 0.35f : 0.1f)));
                    path[i] = new Vector3(x, Rise(x), 0f) + (s == 0 ? Vector3.zero : new Vector3(0f, Mathf.Sin(a) * 0.62f * r, Mathf.Cos(a) * 0.72f * r));
                    thick[i] = (s == 0 ? 0.86f * r * (0.93f + 0.14f * Hash(i, kind)) : 0.36f * r) * end;
                }
                MeshKit.Child(on, "Wood", new Sculpt().Tube(path, thick, s == 0 ? 10 : 7).Done("bough wood"), s == 2 ? skin : bark, Vector3.zero, Vector3.zero);
            }
            // Splinters where it is broken off.
            foreach (float end in new[] { x0, x1 })
            {
                if (end <= 0f || end >= Long) continue;
                float way = end == x0 ? -1f : 1f, r = Thick(end);
                var sp = new Sculpt();
                for (int i = 0; i < 9; i++) { Vector3 at = new Vector3(end - way * 0.6f, Rise(end), 0f) + new Vector3(0f, Mathf.Cos(i * 0.7f), Mathf.Sin(i * 0.7f)) * r * (i % 3 == 0 ? 0.2f : 0.6f); sp.Thorn(at, new Vector3(way * (1.4f + 1.5f * Hash(i, 5)), 0.2f, 0f), new Vector3(0f, 0.3f * (Hash(i, 8) - 0.5f), 0f), 0.26f); }
                MeshKit.Child(on, "Splinters", sp.Done("bough splinters"), plank, Vector3.zero, Vector3.zero);
            }
            // The road: boards laid across the top, posts and a hand rope each side.
            var boards = new Sculpt(); var ropes = new Sculpt();
            Vector3 Top(float x, float z) => new Vector3(x, Rise(x) + Thick(x) * 0.88f, z);
            for (float x = x0 + 0.4f; x < Mathf.Min(x1, 33f) - 0.3f; x += 0.5f)
                if (!burnt || Hash((int)(x * 2f), 3) > 0.35f) boards.Box(Top(x, 0f), new Vector3(0.38f, 0.1f, 1.5f), Quaternion.Euler(0f, 5f * (Hash((int)(x * 2f), kind) - 0.5f), 0f));
            for (float x = x0 + 0.5f; x + 2.6f < Mathf.Min(x1, 33f); x += 2.6f)
                for (int e = -1; e <= 1; e += 2)
                {
                    if (burnt && Hash((int)x, e + 4) > 0.6f) continue;
                    Vector3 a = Top(x, e * 0.75f), b = Top(x + 2.6f, e * 0.75f), up = new Vector3(0f, 0.6f, 0f);
                    boards.Beam(a, a + up * 1.1f, 0.09f);
                    ropes.Tube(new[] { a + up, (a + b) * 0.5f + up * 0.72f, b + up }, new[] { 0.035f, 0.035f, 0.035f }, 4);
                }
            MeshKit.Child(on, "Boards", boards.Done("bough boards"), plank, Vector3.zero, Vector3.zero);
            MeshKit.Child(on, "Ropes", ropes.Done("bough ropes"), rope, Vector3.zero, Vector3.zero);
            if (burnt) return;
            // Leaves, only where it is out of your way: at the wall, and at its far tip.
            Mesh spray = MeshKit.Keep("bough leaf", () =>
            {
                var k = new Sculpt();
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.72f, up = 0.3f + 0.5f * Hash(i, 2);
                    Vector3 d = new Vector3(Mathf.Cos(a), up, Mathf.Sin(a)).normalized, side = Vector3.Cross(d, Vector3.up).normalized * 0.34f, tip = d * 1.9f - Vector3.up * 0.5f;
                    k.Sheet(Vector3.zero, d * 0.9f + side, tip, d * 0.9f - side).Sheet(Vector3.zero, d * 0.9f - side, tip, d * 0.9f + side);
                }
                return k.Done("bough leaf");
            });
            for (int i = 0; i < 26; i++)
            {
                float x = i % 2 == 0 ? Mathf.Lerp(0.5f, 7f, Hash(i, 11 + kind)) : Mathf.Lerp(30f, 36.6f, Hash(i, 12 + kind)), a = Hash(i, 13) * 6.28f;
                if (x < x0 || x > x1) continue;
                float size = 1f + 1.1f * Hash(i, 14);
                MeshKit.Child(on, "Leaves", spray, i % 4 == 0 ? bright : leaf, new Vector3(x, Rise(x) + Mathf.Sin(a) * Thick(x) * 0.8f, Mathf.Cos(a) * Thick(x) * 0.8f), new Vector3(Mathf.Cos(a) * 60f, Hash(i, 15) * 360f, 0f), size);
            }
        }

        /// <summary>Somebody on the road, in a long coat with a pack, a lantern in one hand. Feet at the node; facing +x.</summary>
        public static Transform Person(Transform on, int kind)
        {
            Transform p = Smith.Node(on, "Person");
            Color coat = kind % 3 == 0 ? new Color(0.46f, 0.24f, 0.13f) : kind % 3 == 1 ? new Color(0.2f, 0.27f, 0.32f) : new Color(0.4f, 0.36f, 0.27f);
            Smith.Bit(p, "Coat", Foundry.Lathe("canopy coat", 7, new Vector2(-0.02f, 0.16f), new Vector2(0.28f, 0.1f), new Vector2(0.44f, 0.12f), new Vector2(0.52f, 0.04f), new Vector2(0.55f, 0.055f), new Vector2(0.64f, 0.06f), new Vector2(0.69f, 0f)), Look.Lit(coat, 0.2f), Vector3.zero, new Vector3(-90f, 0f, 0f));
            Smith.Bit(p, "Pack", MeshKit.Box(new Vector3(0.12f, 0.2f, 0.17f)), Look.Lit(coat * 0.5f, 0.1f), new Vector3(-0.13f, 0.38f, 0f));
            Smith.Bit(p, "Light", MeshKit.Ico(0.05f, 0), Look.Glow(Lantern, 2.4f), new Vector3(0.2f, 0.26f, -0.12f));
            Lastlight.Glow(p, new Vector3(0.2f, 0.26f, -0.2f), Lantern, 1.5f, 0.7f);
            return p;
        }
    }

    /// <summary>
    /// The jungle's roads: great living boughs right across the way, rooted at one wall and swinging about it under the weight of the people
    /// crossing. Wood, road and people are all solid; where the bough will be when you reach it is what matters, not where it is.
    /// </summary>
    public sealed class SwayingBoughs : Works9
    {
        sealed class One { public float Side = 1f, Y, Lean, Swing = 8f, Rate = 1.7f, Beat; public Transform T; public readonly List<Transform> Folk = new List<Transform>(); }

        const float Head = 0.78f;       // how far the people on it stand up out of the wood
        int place;
        protected override float Deep => 2.4f;
        protected override float Early => 1.15f;
        protected override float Long => 6f;

        public static SwayingBoughs Create(Game g, float every, int place, string rows)
        {
            var b = Begin<SwayingBoughs>(g, "Swaying Boughs");
            b.place = place;
            b.Lay(every, rows.Length, i =>
            {
                float s = i % 2 == 0 ? 1f : -1f, beat = i * 2.4f;
                switch (rows[i])
                {
                    case 'A': return new[] { new One { Y = -0.6f, Beat = beat } };
                    case 'B': return new[] { new One { Side = -1f, Y = -0.6f, Beat = beat } };
                    // One over the other, swinging against each other: the way between them opens and shuts.
                    case 'H': return new[] { new One { Side = s, Y = 3.6f, Swing = 6f, Beat = beat }, new One { Side = -s, Y = -5.4f, Swing = 6f, Beat = beat + Mathf.PI * 0.8f } };
                    default: return new[] { new One { Side = s, Y = -9.2f, Lean = 25f, Swing = 6f, Rate = 1.5f, Beat = beat }, new One { Side = -s, Y = -9.2f, Lean = 25f, Swing = 6f, Rate = 1.5f, Beat = beat + 1.9f } };
                }
            });
            for (int k = 0; k < 2; k++) Destroy(b.Wood(k, b.transform).gameObject);
            return b;
        }

        Transform Wood(int kind, Transform on) => Copy("bough" + kind, on, t => Bough.Build(t, place, kind, 0f, Bough.Long));

        protected override void Build(Row r)
        {
            var all = (One[])r.Own;
            for (int i = 0; i < all.Length; i++)
            {
                One o = all[i];
                o.T = Smith.Node(r.T, "Bough", new Vector3(-o.Side * Bough.Out, o.Y, i * 0.2f));
                Wood((r.N + i) % 2, o.T);
                for (int k = 0; k < (place == 2 ? 2 : 5); k++) o.Folk.Add(Bough.Person(o.T, k + r.N));
                for (int k = 0; k < 3; k++)
                {
                    float x = 6f + k * 11.5f;
                    Smith.Bit(o.T, "Lantern", MeshKit.Ico(0.13f, 1), Look.Glow(Bough.Lantern, 2.6f), new Vector3(x, Bough.Rise(x) + Bough.Thick(x) + 0.55f, -0.75f));
                    Lastlight.Glow(o.T, new Vector3(x, Bough.Rise(x) + Bough.Thick(x) + 0.55f, -0.9f), Bough.Lantern, 5f, 0.7f);
                }
            }
            Pose(r, First, 5f, 0f);
        }

        /// <summary>How far it is swung up from its root, in radians, at a moment of the clock.</summary>
        static float Angle(One o, float clock) => (o.Lean + o.Swing * Mathf.Sin(clock * o.Rate + o.Beat)) * Mathf.Deg2Rad;

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (One o in (One[])r.Own)
            {
                float a = Angle(o, Clock);
                o.T.localRotation = Quaternion.Euler(0f, 0f, o.Side * a * Mathf.Rad2Deg);
                o.T.localScale = new Vector3(o.Side, 1f, 1f);
                for (int i = 0; i < o.Folk.Count; i++)
                {
                    // They walk, and stop and hold on when the swing is at its fastest.
                    float way = i % 2 == 0 ? 1f : -1f, x = Mathf.PingPong(4f + i * 6.1f + Clock * 0.9f * way + 60f, 27f) + 3f;
                    float sway = Mathf.Cos(Clock * o.Rate + o.Beat);
                    o.Folk[i].localPosition = new Vector3(x, Bough.Rise(x) + Bough.Thick(x) * 0.93f, (i % 3 - 1) * 0.35f);
                    o.Folk[i].localRotation = Quaternion.Euler(0f, 0f, 9f * sway - Mathf.Rad2Deg * a * 0.6f);
                }
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            foreach (One o in (One[])r.Own)
            {
                Vector2 q = Lastlight.Turned(new Vector2((p.x + o.Side * Bough.Out) * o.Side, p.y - o.Y), -Angle(o, Clock + later));
                float off = q.y - Bough.Rise(q.x), thick = Bough.Thick(q.x);
                if (q.x < Bough.Long + hull && off > -thick - hull && off < thick + Head + hull) return true;
            }
            return false;
        }

        /// <summary>The nearest place that will be clear when it gets here.</summary>
        protected override float Lane(Row r, float t, float from)
        {
            for (int i = 0; i <= 36; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = from + s * i * Mathf.PI / 36f;
                    if (!Hits(r, Brine.At(a, Tunnel.RingRadius), HullHalf + 0.1f, t)) return Tunnel.Wrap(a);
                }
            return float.NaN;
        }
    }

    /// <summary>
    /// The moment of stage 49. The last bough of the road is ahead with people crossing it; it cracks, sags and breaks, and what comes up out
    /// of the leaves under it is the Cormorant, holds shut and her deck clear. They land on it, and she takes them away down the dark.
    /// </summary>
    public sealed class LastBranch : StageScene
    {
        const float Middle = 18.5f, Break = 4.1f, Land = 5.4f, Go = 7f;
        const int Folk = 9;
        static readonly Vector3 Deck = new Vector3(0f, -17.5f, 0f);
        readonly Transform[] folk = new Transform[Folk];
        readonly Transform[] halves = new Transform[2], drives = new Transform[2];
        Transform ship;
        float z = 150f, ahead, away;
        bool cracked, broke, landed;

        public static void Create(Game g) { LastBranch s = Begin<LastBranch>(g, "Last Branch"); s.Build(); }

        void Build()
        {
            for (int i = 0; i < 2; i++)
            {
                // Two halves of one bough, each hung from its own wall.
                halves[i] = Smith.Node(transform, "Half");
                Bough.Build(halves[i], 2, i, 0f, Middle);
                Kitbash.Join(halves[i]);
            }
            for (int i = 0; i < Folk; i++) { folk[i] = Bough.Person(transform, i); folk[i].localScale = Vector3.one * 1.5f; }
            Salvager();
            Step(0f);
        }

        /// <summary>The Cormorant from above and astern: her hooked prow, her offset bridge, and the long flat of her hold with its doors shut.</summary>
        void Salvager()
        {
            ship = Smith.Node(transform, "Cormorant");
            Material gun = Smith.Plate(new Color(0.3f, 0.32f, 0.34f), 3f), navy = Smith.Plate(new Color(0.12f, 0.17f, 0.27f), 3f), rust = Smith.Plate(new Color(0.42f, 0.2f, 0.11f), 2.4f), bone = Smith.Plate(new Color(0.55f, 0.51f, 0.42f), 2.6f), dark = Smith.Plate(new Color(0.12f, 0.12f, 0.13f), 1.6f);
            Smith.Bit(ship, "Hull", Foundry.Hull("rescue hull", Smith.Rib(-13f, 9f, 3f, 0.8f, -1.9f), Smith.Rib(-10f, 11f, 4f, 1f, -2.1f), Smith.Rib(5f, 11f, 4f, 1f, -2.1f), Smith.Rib(9f, 8f, 3.4f, 1f, -1.9f), Smith.Rib(13f, 4f, 2.6f, 0.7f, -1.6f)), gun);
            Smith.Bit(ship, "Hook", Foundry.Hull("rescue hook", Smith.Rib(0f, 4f, 2.6f, 0.7f), Smith.Rib(3f, 2.6f, 2.2f, 0.6f, 0.2f), Smith.Rib(5.4f, 1.5f, 2.2f, 0.4f, -0.5f), Smith.Rib(6.8f, 0.6f, 1.6f, 0.2f, -1.9f), Smith.Rib(7.1f, 0.15f, 0.3f, 0.05f, -3.2f)), navy, new Vector3(0f, -1.6f, 12.6f));
            for (int s = -1; s <= 1; s += 2)
            {
                // Two hold doors, shut, with a kerb and a row of lamps down each side: a place to stand.
                Smith.Bit(ship, "Hold Door", MeshKit.Box(new Vector3(4.1f, 0.3f, 16f)), s < 0 ? bone : navy, new Vector3(s * 2.1f, 0f, -3f));
                for (int k = 0; k < 6; k++) Smith.Bit(ship, "Door Rib", MeshKit.Box(new Vector3(3.8f, 0.16f, 0.3f)), dark, new Vector3(s * 2.1f, 0.18f, -10f + k * 2.8f));
                Smith.Bit(ship, "Kerb", MeshKit.Box(new Vector3(0.35f, 0.7f, 17f)), rust, new Vector3(s * 4.6f, 0.2f, -3f));
                for (int k = 0; k < 7; k++) { var at = new Vector3(s * 4.6f, 0.75f, -10.6f + k * 2.5f); Smith.Bit(ship, "Deck Lamp", MeshKit.Ico(0.16f, 1), Look.Glow(Bough.Lantern, 2.6f), at); Lastlight.Glow(ship, at, Bough.Lantern, 3.4f, 0.55f); }
                Smith.Of("SpaceExcalibur_Armor_01", s < 0 ? rust : gun).Fill(1f, 2.6f, 7f).Mirror(s < 0).Put(ship, new Vector3(s * 6f, -1.6f, 1f));
                Smith.Of("StriderOx_Arm", dark).Fill(1.2f, 1.2f, 6f).Put(ship, new Vector3(s * 5.6f, -0.6f, 9f), new Vector3(0f, s * -16f, 0f));
                Transform pod = Smith.Node(ship, "Drive", new Vector3(s * 5.4f, -1.9f, -10.5f));
                if (!Smith.Ship(pod, "StriderOx", 3, Livery.Grey, 8f, 1f, 1f)) Smith.Bit(pod, "Pod", Foundry.Lathe("rescue pod", 12, new Vector2(-3.6f, 1f), new Vector2(-2.6f, 1.5f), new Vector2(2f, 1.3f), new Vector2(3.6f, 0.4f)), dark);
                drives[(s + 1) / 2] = Exhaust.Make(ship, 0.9f, 7f, new Color(0.45f, 0.85f, 0.95f), new Vector3(s * 5.4f, -1.9f, -14.4f), Quaternion.identity);
            }
            Smith.Of("CraizanStar_Bridge", navy).Fill(2.6f, 2.6f, 4.2f).Put(ship, new Vector3(3.4f, 1.6f, 7.6f));
            for (int k = 0; k < 5; k++) Smith.Bit(ship, "Window", MeshKit.Box(new Vector3(0.3f, 0.28f, 0.06f)), Look.Glow(new Color(0.85f, 0.95f, 1f), 1.6f), new Vector3(2.5f + 0.45f * k, 2.2f, 5.4f));
            Smith.Bit(ship, "Mast", Foundry.Rod("rescue mast", 6, 0.16f, 0.06f, new Vector3(3.4f, 2.6f, 8f), new Vector3(3.4f, 5.6f, 7.4f)), dark);
            Lastlight.Glow(ship, new Vector3(0f, 2.4f, -3f), Bough.Lantern, 20f, 0.28f);
        }

        /// <summary>How far open the bough is: a sag, a jerk as it cracks, then all the way down.</summary>
        float Drop() => Age < Break ? 3f * Mathf.Clamp01(Age / Break) + (cracked ? 5f * Tunnel.EaseOut((Age - Break + 1.1f) / 0.35f) : 0f) : 8f + 74f * Fallen(Age - Break);
        static float Fallen(float t) { float k = Mathf.Clamp01(t / 1.5f); return k < 1f ? k * k : 1f - 0.12f * Mathf.Exp(-(t - 1.5f) * 2.2f) * Mathf.Sin((t - 1.5f) * 6f); }

        static Vector3 OnBough(float x, float drop)
        {
            float s = x < 0f ? -1f : 1f, along = Bough.Out - Mathf.Abs(x);
            Vector3 p = Quaternion.Euler(0f, 0f, -drop) * new Vector3(along, Bough.Rise(along) + Bough.Thick(along) * 0.9f, 0f);
            return new Vector3(s * (Bough.Out - p.x), p.y + 1f, 0f);
        }

        protected override void Step(float dt)
        {
            // The rail slows to a crawl for it.
            float slow = Mathf.Clamp01(Age / 1.2f) * (1f - Mathf.Clamp01((Age - Go) / 1.6f));
            if (Railscape.I != null && !Ending) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.32f, slow);
            z -= Rail * dt;
            if (!cracked && Age > Break - 1.1f) { cracked = true; AudioHub.I.Play(Sfx.Hit, 1f, 0.5f); Juice.I.Shake(0.25f); Effects.I.Debris(transform.TransformPoint(Bend(z) + new Vector3(0f, 1f, z)), new Color(0.4f, 0.3f, 0.2f), 10, 1.2f); }
            if (!broke && Age > Break) { broke = true; AudioHub.I.Play(Sfx.Boom, 1f, 0.55f); Juice.I.Shake(0.45f); Effects.I.Debris(transform.TransformPoint(Bend(z) + new Vector3(0f, 0f, z)), new Color(0.4f, 0.3f, 0.2f), 18, 2f); }
            if (!landed && Age > Land) { landed = true; AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.8f); G.AddScore(1000, null); }

            float drop = Drop();
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                halves[i].localPosition = Bend(z) + new Vector3(s * Bough.Out, 1f, z);
                halves[i].localRotation = Quaternion.Euler(0f, 0f, s * drop);
                halves[i].localScale = new Vector3(-s, 1f, 1f);
                halves[i].gameObject.SetActive(z > -26f);
            }
            // She comes up under it, holds there while they come down, and then goes on ahead and over to one side.
            float up = Tunnel.EaseOut((Age - 1.6f) / 2.6f), leave = Mathf.Max(0f, Age - Go);
            ahead = Age < Go ? z : ahead + (10f + 34f * leave) * dt;
            away = 5f * leave * leave;
            float shipZ = Mathf.Max(ahead, 30f);
            Vector3 deck = Bend(shipZ) + Deck + new Vector3(away, -26f * (1f - up) - 1.1f * leave * leave - (landed ? 0.7f * Mathf.Exp(-(Age - Land) * 2.4f) * Mathf.Sin((Age - Land) * 5f) : 0f), shipZ);
            ship.localPosition = deck;
            ship.localRotation = Quaternion.Euler(leave * 2f, Mathf.Min(24f, leave * 9f), -Mathf.Min(26f, leave * 11f));
            foreach (Transform d in drives) d.localScale = new Vector3(1f, 1f, 0.5f + 0.5f * Mathf.Clamp01(leave));

            for (int i = 0; i < Folk; i++)
            {
                // Out on the bough, running for the middle once it cracks; off its end, and down; then standing on her.
                float x = (i - 4f) * 1.9f * (cracked ? Mathf.Lerp(1f, 0.55f, Age - Break + 1.1f) : 1f), late = Break + 0.12f * (i * 5 % Folk) * 0.6f;
                Vector3 on = Bend(z) + new Vector3(0f, 0f, z) + OnBough(x, Mathf.Min(drop, 14f));
                Vector3 seat = ship.localPosition + ship.localRotation * new Vector3((i % 3 - 1) * 2.2f, 0.25f, -7f + i * 1.15f);
                float k = Mathf.Clamp01((Age - late) / (Land - Break));
                folk[i].localPosition = k <= 0f ? on : Vector3.Lerp(on, seat, k) + Vector3.up * (4f * k * (1f - k) * 1.6f);
                folk[i].localRotation = Quaternion.Euler(0f, 0f, k > 0f && k < 1f ? 40f * Mathf.Sin(k * 3.1f + i) : 0f) * (k >= 1f ? ship.localRotation : Quaternion.identity);
            }
            if (Age > 14f || z < -30f && ahead > 185f) Destroy(gameObject);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; Brine.Release(gameObject); }
    }
}
