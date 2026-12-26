using System;
using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>Stage 52, THE ARRAY (RSG-T134), called from Act06A: a plain of dishes that burn what they look at, and then all look at you.</summary>
    public static class ArrayStage
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(52);
            // A word to a dish: which side it stands on and how steeply its beam lies as it is level with you, in degrees. 21 is through the middle of the lane.
            HazardStep Beams(float delay, float every, params string[] rows) => new HazardStep().Add(delay, g => DishShears.Create(g, every, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "TWTWTWTWT", Also = "Spinner", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.35f, DiveEvery = 2.5f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Dish beams - they stop where they will burn", 2.4f));
            l.Add(Beams(0.1f, 2.5f, "L8", "R35", "L21"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GTGGTGGTG", Also = "Jammer Spinner", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.6f, FormationSpin = -0.35f, DiveEvery = 2.2f, FireEvery = 2.3f, ShotSpeed = 16.5f, TimeLimit = 17f }));
            l.Add(new TogetherStep(
                Beams(0.3f, 2.2f, "L21 R21", "R8", "L35 R35", "L21", "L8 R21", "R35"),
                new WaveStep(new WaveSpec { Pattern = "WWWWWW", Also = "Strafer", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.6f, DiveEvery = 3f, FireEvery = 99f, ShotSpeed = 16f, TimeLimit = 13f })));
            // The moment: they all turn.
            l.Add(new SceneStep(g => EveryEar.Create(g), 7.5f));
            StageKit.Breather(l, "They are only listening - free points", 1.5f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "GTWGTWGTWGTW", Also = "RepairTender Jammer Strafer", Streams = 3, SpinTurns = 1.9f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 1.8f, FireEvery = 2f, ShotSpeed = 17f, TimeLimit = 20f }));
            l.Add(new BannerStep("", "Both ranks burning", 1.8f));
            l.Add(Beams(0.1f, 1.8f, "L21 R21", "L8 R8", "L35 R21", "R21", "L21 R35", "L35 R35", "L8 R21", "L21 R8", "L21 R21"));
            StageKit.BossFight(l, 52, "Range lamps ahead. It has a fix on you");
            return l;
        }
    }

    /// <summary>One of the array's dishes, big enough to fly close by: a reflector on a yoke, that looks along +z, and the post it turns on.</summary>
    static class ArrayDish
    {
        public static Transform Head(Transform on, float r)
        {
            Material white = Skins.Of(Surface.Plate, new Color(0.46f, 0.48f, 0.5f), 3f, 0.14f), dark = Skins.Of(Surface.Plate, new Color(0.15f, 0.17f, 0.2f), 2f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.33f, 0.37f), 2f, 0.08f);
            Transform t = Joint(on, "Reflector", default);
            float D(float f) => 0.3f * r * f * f;
            var line = new List<float>();
            for (int i = 0; i <= 7; i++) { line.Add(D(i / 7f) - 0.22f); line.Add(r * i / 7f); }
            for (int i = 7; i >= 0; i--) { line.Add(D(i / 7f)); line.Add(r * i / 7f * 0.985f); }
            Bit(t, "Bowl", Turned("array bowl " + r, 28, line.ToArray()), white);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Tunnel.TwoPi / 8f + 0.2f;
                Vector3 A(float f, float back) => P(Mathf.Cos(a) * f * r, Mathf.Sin(a) * f * r, D(f) + back);
                Bit(t, "Back rib", Foundry.Rod($"array rib {r} {k}", 5, 0.17f, 0.09f, A(0.1f, -1f), A(0.5f, -0.6f), A(0.96f, -0.3f)), dark);
                if (k % 2 == 0) Bit(t, "Leg", Foundry.Rod($"array leg {r} {k}", 5, 0.12f, 0.1f, A(0.7f, 0f), P(0f, 0f, 0.8f * r)), steel);
            }
            Bit(t, "Feed", Turned("array feed " + r, 12, 0.66f * r, 0f, 0.66f * r, 0.16f * r, 0.72f * r, 0.18f * r, 0.84f * r, 0.12f * r, 0.95f * r, 0.12f * r, 0.95f * r, 0f), steel);
            Bit(t, "Cabin", Foundry.Hull("array cabin " + r, Rib(-0.42f * r, 0.4f * r, 0.4f * r, 0.08f * r), Rib(-0.3f * r, 0.5f * r, 0.5f * r, 0.08f * r), Rib(0f, 0.5f * r, 0.5f * r, 0.08f * r)), dark);
            Bit(t, "Axle", Turned("array axle " + r, 12, -0.42f * r, 0f, -0.42f * r, 0.11f * r, 0.42f * r, 0.11f * r, 0.42f * r, 0f), steel, P(0f, 0f, -0.18f * r), P(0f, 90f, 0f));
            return t;
        }

        /// <summary>The post under it, this tall, with its foot on the plain.</summary>
        public static void Post(Transform on, float r, float tall)
        {
            Material stone = Skins.Of(Surface.Rock, new Color(0.3f, 0.32f, 0.36f), 3f, 0.08f), steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.33f, 0.37f), 2f, 0.08f);
            Bit(on, "Post", Turned($"array post {r} {tall}", 12, 0f, 0f, 0f, 0.5f * r, 0.8f, 0.48f * r, 1.2f, 0.3f * r, tall - 0.62f * r, 0.2f * r, tall - 0.56f * r, 0.36f * r, tall - 0.44f * r, 0.36f * r, tall - 0.44f * r, 0f), stone, P(0f, -tall, 0f), P(-90f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2) Bit(on, "Yoke", Foundry.Rod($"array yoke {r}{s}", 6, 0.11f * r, 0.09f * r, P(s * 0.2f * r, -0.48f * r, 0f), P(s * 0.46f * r, -0.3f * r, 0f), P(s * 0.46f * r, 0.05f * r, 0f)), steel);
        }
    }

    /// <summary>
    /// Stage 52's own hazard: dishes standing either side of the lane, each throwing one burning beam across it. They swing over together and slow as they
    /// come, so that a pair crosses and uncrosses like shears and lies still for the moment in which you go through it.
    /// </summary>
    public sealed class DishShears : Works9
    {
        sealed class Dish { public float Side, Lie, Swing; public Transform Head; public SoftBeam Beam; }

        const float Out = 24f, Up = -9f, Size = 6f, Land = -20f, Half = 0.75f;
        static readonly Color Burning = new Color(1f, 0.66f, 0.3f);

        protected override float Deep => 1.4f;
        protected override float Long => 6f;
        protected override float Early => 0.7f;

        public static DishShears Create(Game g, float every, string[] rows)
        {
            var d = Begin<DishShears>(g, "Dish Shears");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), s => new Dish { Side = s[0] == 'L' ? -1f : 1f, Lie = float.Parse(s.Substring(1)), Swing = i % 3 == 1 ? 16f : 30f }));
            foreach (string s in new[] { "head", "post" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            if (key == "post") ArrayDish.Post(t, Size, Up - Land);
            else ArrayDish.Head(t, Size);
        });

        protected override void Build(Row r)
        {
            foreach (Dish d in (Dish[])r.Own)
            {
                Part("post", r.T).localPosition = P(d.Side * Out, Up, 0f);
                d.Head = Part("head", r.T);
                d.Head.localPosition = P(d.Side * Out, Up, 0f);
                d.Beam = new SoftBeam(r.T, Burning, 3);
            }
        }

        /// <summary>How steeply its beam lies, so many seconds before it is level: it opens and shuts, and is at the still end of a swing as you pass.</summary>
        static float Lean(Dish d, float t) => d.Lie + d.Swing * (1f - Mathf.Cos(1.7f * Mathf.Max(0f, t)));

        static Vector2 Along(Dish d, float t)
        {
            float a = Lean(d, t) * Mathf.Deg2Rad;
            return new Vector2(-d.Side * Mathf.Cos(a), Mathf.Sin(a));
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (Dish d in (Dish[])r.Own)
            {
                Vector2 way = Along(d, t);
                d.Head.localRotation = Quaternion.LookRotation(P(way.x, way.y, 0f), Vector3.forward);
                Vector3 from = P(d.Side * Out, Up, 0f) + (Vector3)way * Size * 0.8f, end = from + (Vector3)way * 62f;
                float shown = Mathf.Clamp01((First - z) / 25f);
                d.Beam.Show(r.T.TransformPoint(from), r.T.TransformPoint(end), r.T.TransformPoint(end), Half, shown, 0.8f * shown, 1f);
            }
        }

        /// <summary>It is light, not metal: a roll goes through it, and so do shots.</summary>
        protected override bool Hits(Row r, Vector2 at, float hull, float later)
        {
            if (hull <= HullHalf && Game.I != null && Game.I.Player.Rolling) return false;
            float t = later > 0f ? 0f : (r.S - Flown) / Mathf.Max(1f, Brine.Rail), wide = Half + Clear(hull);
            foreach (Dish d in (Dish[])r.Own)
            {
                Vector2 way = Along(d, t), to = at - new Vector2(d.Side * Out, Up);
                if (Mathf.Abs(to.x * way.y - to.y * way.x) < wide) return true;
            }
            return false;
        }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game) => false;
    }

    /// <summary>The moment of stage 52: a double rank of dishes, close by on both sides, all looking out over the plain; and then, all together, at you.</summary>
    public sealed class EveryEar : StageScene
    {
        const int Ranks = 11;
        const float Size = 5.2f, Beside = 18.5f, Apart = 13.5f, From = 145f;
        readonly Transform[] rows = new Transform[Ranks * 2], heads = new Transform[Ranks * 2];
        float gone, turned;
        bool heard;

        public static void Create(Game g)
        {
            var s = Begin<EveryEar>(g, "Every Ear");
            for (int i = 0; i < Ranks * 2; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Transform row = s.rows[i] = Smith.Node(s.transform, "Rank " + i), at = Joint(row, "Dish", P(side * (Beside + i / 2 % 2 * 2.5f), i / 2 % 2 == 0 ? -7f : -2f, 0f));
                Transform post = Joint(at, "Post", default);
                ArrayDish.Post(post, Size, at.localPosition.y + 20f);
                Kitbash.Join(post);
                s.heads[i] = ArrayDish.Head(at, Size);
                Kitbash.Join(s.heads[i]);
            }
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            gone += Rail * dt;
            if (Age > 2.7f) turned += dt;
            if (turned > 0f && !heard)
            {
                heard = true;
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.4f);
                AudioHub.I.Play(Sfx.Ping, 0.4f, 0.5f);
            }
            bool any = false;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                float z = From + i / 2 * Apart - gone;
                if (z < -22f) { Destroy(rows[i].gameObject); rows[i] = null; continue; }
                any = true;
                Brine.OnRail(rows[i], z, 6f);
                float side = i % 2 == 0 ? -1f : 1f;
                // Out over the plain first. They all let go in the one instant, and end on you and stay on you.
                Quaternion off = Quaternion.LookRotation(P(side, 0.75f, 0.35f));
                Vector3 to = heads[i].parent.InverseTransformPoint(G.Player.Alive ? G.Player.Position : Vector3.zero);
                heads[i].localRotation = Quaternion.Slerp(off, Quaternion.LookRotation(to), Tunnel.EaseInOut(turned / 1.15f));
            }
            if (!any) Destroy(gameObject);
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
