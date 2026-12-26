using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>Stage 55, THE LONG ASCENT (RSG-T134), called from Act06A: barges that will not turn aside, and a thousand people who are glad of you.</summary>
    public static class LongAscent
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(55);
            // A word to a barge: the side it comes from, and where the middle of it is as it is level with you, across and up.
            HazardStep Barges(float delay, float every, params string[] rows) => new HazardStep().Add(delay, g => PilgrimBarges.Create(g, every, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "NDNDNDNDN", Also = "PackLeader", Streams = 2, SpinTurns = 1f, EnterTime = 2.9f, FormationSpin = 0.2f, DiveEvery = 2.5f, FireEvery = 2.8f, ShotSpeed = 15.5f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Barges crossing - people aboard", 2.4f));
            l.Add(Barges(0.1f, 2.9f, "L,0,-7.5", "R,0,5.5", "L,-5,-1"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "NNDNNDNND", Also = "Phalanx", Streams = 3, SpinTurns = 1.3f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.2f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 17f }));
            l.Add(new TogetherStep(
                Barges(0.3f, 2.6f, "R,5,-1", "L,0,-7.5 R,0,5.5", "L,-5,-1", "R,0,-7", "L,0,5.5"),
                new WaveStep(new WaveSpec { Pattern = "DDDDDD", Also = "Mortar", Streams = 2, SpinTurns = -1.2f, EnterTime = 2.7f, DiveEvery = 3.2f, FireEvery = 99f, ShotSpeed = 16f, TimeLimit = 14f })));
            // The moment: their lamps.
            l.Add(new SceneStep(g => ThousandLamps.Create(g), 7.5f));
            StageKit.Breather(l, "They are cheering you on - free points", 1.5f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "NBDNBDNBDNBD", Also = "PackLeader Mortar Phalanx", Streams = 3, SpinTurns = 1.5f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.32f, DiveEvery = 1.9f, FireEvery = 2.1f, ShotSpeed = 16.5f, TimeLimit = 20f }));
            l.Add(new BannerStep("", "A whole convoy", 1.8f));
            l.Add(Barges(0.1f, 2.2f, "L,-5,-1", "R,0,-7.5 L,0,5.5", "R,5,-1", "L,0,-7", "R,0,5.5", "L,-5,-1", "R,5,0", "L,0,-7.5 R,0,5.5"));
            StageKit.BossFight(l, 55, "One of the figures is moving");
            return l;
        }
    }

    /// <summary>The people of the Called, and what they carry.</summary>
    static class Pilgrims
    {
        public static readonly Color Lamp = new Color(1f, 0.86f, 0.5f);
        public static Material Gilt(float k) => Skins.Of(Surface.Plate, new Color(0.46f * k, 0.36f * k, 0.22f * k), 2.2f, 0.1f);
        public static Material Cloth => Skins.Of(Surface.Hide, new Color(0.34f, 0.3f, 0.26f), 1.2f, 0.12f);

        /// <summary>One of them, hooded, two units tall, standing at the origin.</summary>
        static Mesh One => Turned("pilgrim", 7, 0f, 0f, 0f, 0.42f, 0.7f, 0.3f, 1.25f, 0.34f, 1.42f, 0.2f, 1.52f, 0.23f, 1.75f, 0.2f, 1.95f, 0.04f, 1.97f, 0f);

        public static Mesh Crowd(string key, List<Vector3> feet) => Foundry.Merge(key, feet.ConvertAll(p =>
        {
            float h = Forms.Hash((int)(p.x * 31f + p.z * 17f), 7);
            return (One, Matrix4x4.TRS(p, Quaternion.Euler(0f, 360f * h, 0f) * Quaternion.Euler(-90f, 0f, 0f), Vector3.one * (0.86f + 0.24f * h)));
        }).ToArray());

        /// <summary>A lamp for each of them on the end of a raised arm, at hand height.</summary>
        public static Mesh Lights(string key, List<Vector3> feet, bool arms) => Foundry.Merge(key, feet.ConvertAll(p => arms
            ? (MeshKit.Box(P(0.1f, 1.1f, 0.1f)), Matrix4x4.Translate(p + P(0.3f, 0.75f, -0.2f)))
            : (MeshKit.Box(P(0.24f, 0.32f, 0.24f)), Matrix4x4.Translate(p + P(0.3f, 1.4f, -0.2f)))).ToArray());
    }

    /// <summary>
    /// Stage 55's own hazard: barges as long as the lane is wide, canopied, crowded and lit, going across at a walking pace. They hold their line whatever you do.
    /// A shot stops on one's side and does it no harm, and there is always room over it, under it or behind it.
    /// </summary>
    public sealed class PilgrimBarges : Works9
    {
        sealed class Barge { public float Side, X, Y, Bob; public Transform T; }

        const float Half = 8.4f, Under = 2f, Over = 3.9f, Walk = 4.6f;

        protected override float Deep => 2.9f;
        protected override float Long => 5f;
        protected override float Early => 0.9f;

        public static PilgrimBarges Create(Game g, float every, string[] rows)
        {
            var d = Begin<PilgrimBarges>(g, "Pilgrim Barges");
            float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), s =>
            {
                string[] w = s.Split(',');
                return new Barge { Side = w[0] == "L" ? -1f : 1f, X = F(w[1]), Y = F(w[2]), Bob = i * 1.3f };
            }));
            Destroy(d.Part("barge", d.transform).gameObject);
            return d;
        }

        /// <summary>Its bow is to +x. The origin is on its deck, amidships.</summary>
        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material gilt = Pilgrims.Gilt(1f), dark = Pilgrims.Gilt(0.45f), cloth = Skins.Of(Surface.Hide, new Color(0.4f, 0.2f, 0.12f), 2.4f, 0.14f), glow = Look.Glow(Pilgrims.Lamp, 1.6f);
            Bit(t, "Hull", Foundry.Hull("barge hull", Rib(-Half, 2.4f, 0.7f, 0.2f, -0.3f), Rib(-Half + 1.2f, 4.2f, 1.5f, 0.6f, -0.75f), Rib(0f, 5f, 1.9f, 0.8f, -0.95f), Rib(Half - 2.4f, 4f, 1.6f, 0.6f, -0.8f), Rib(Half, 0.8f, 0.8f, 0.2f, -0.3f)), dark, default, P(0f, 90f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "Wale", Foundry.Rod("barge wale" + s, 6, 0.16f, 0.12f, P(-Half + 0.2f, 0.05f, s * 1.2f), P(-4f, -0.05f, s * 2.4f), P(3.5f, -0.05f, s * 2.4f), P(Half - 0.1f, 0.2f, s * 0.3f)), gilt);
                Bit(t, "Rail", Foundry.Rod("barge rail" + s, 5, 0.07f, 0.07f, P(-Half + 0.8f, 0.8f, s * 1.5f), P(-4f, 0.75f, s * 2.3f), P(3.5f, 0.75f, s * 2.3f), P(Half - 1.2f, 0.9f, s * 0.8f)), gilt);
                for (int k = 0; k < 6; k++)
                {
                    float x = -5.6f + k * 2.1f;
                    Bit(t, "Post", MeshKit.Box(P(0.16f, 3.1f, 0.16f)), gilt, P(x, 1.55f, s * 2.1f));
                    Bit(t, "Lantern", MeshKit.Box(P(0.26f, 0.36f, 0.26f)), glow, P(x + 1.05f, 2.55f, s * 2.25f));
                }
                Bit(t, "Port", MeshKit.Box(P(9f, 0.12f, 0.06f)), glow, P(-0.4f, -0.85f, s * 2.5f));
            }
            // A canopy that sags between its posts, with a hem.
            Bit(t, "Canopy", Foundry.Sheet("barge canopy", 20, 6, (u, v) => P(Mathf.Lerp(-6.2f, 5.6f, u), 3.75f - 1.05f * Mathf.Pow(Mathf.Abs(v * 2f - 1f), 2f) - 0.16f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 5.6f)), Mathf.Lerp(-2.5f, 2.5f, v)), (u, v) => 0.08f), cloth);
            Bit(t, "Stem", Foundry.Rod("barge stem", 7, 0.28f, 0.1f, P(Half - 1f, -0.4f, 0f), P(Half - 0.1f, 1f, 0f), P(Half - 0.3f, 2.4f, 0f), P(Half - 0.9f, 3f, 0f)), gilt);
            Bit(t, "Stern house", Foundry.Hull("barge house", Rib(-1f, 2.4f, 1.6f, 0.2f), Rib(0.8f, 2.8f, 1.8f, 0.3f)), dark, P(-Half + 1.6f, 0.9f, 0f), P(0f, 90f, 0f));
            for (int s = -1; s <= 1; s += 2) Bit(t, "Thruster", Turned("barge thruster", 10, -0.6f, 0f, -0.6f, 0.34f, 0.2f, 0.42f, 0.5f, 0.3f, 0.5f, 0f), gilt, P(-Half + 0.7f, -1.1f, s * 1.1f), P(0f, 90f, 0f));
            var feet = new List<Vector3>();
            for (int i = 0; i < 26; i++) feet.Add(P(-5.4f + 11f * (i % 13) / 12f + 0.3f * Forms.Hash(i, 3), 0f, (i < 13 ? -1.5f : 1.2f) + 0.5f * Forms.Hash(i, 5)));
            Bit(t, "Pilgrims", Pilgrims.Crowd("barge crowd", feet), Pilgrims.Cloth);
        });

        protected override void Build(Row r)
        {
            foreach (Barge b in (Barge[])r.Own)
            {
                b.T = Part("barge", r.T);
                if (b.Side > 0f) b.T.localRotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (float x in new[] { -4f, 3f }) Signals.Tint(Signals.Light(b.T, "Lamplight", Look.HaloCard, P(x, 2f, b.Side > 0f ? 2.9f : -2.9f), 3.2f), Pilgrims.Lamp * 0.3f);
            }
        }

        static float Across(Barge b, float t) => b.X + b.Side * Walk * t;

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (Barge b in (Barge[])r.Own) b.T.localPosition = P(Across(b, t), b.Y + 0.12f * Mathf.Sin(Clock * 0.9f + b.Bob), 0f);
        }

        protected override bool Hits(Row r, Vector2 at, float hull, float later)
        {
            float t = later > 0f ? 0f : (r.S - Flown) / Mathf.Max(1f, Brine.Rail), c = Clear(hull);
            foreach (Barge b in (Barge[])r.Own)
            {
                float x = Across(b, t);
                if (Lastlight.InBox(at, x - Half, x + Half, b.Y - Under, b.Y + Over, c)) return true;
            }
            return false;
        }
    }

    /// <summary>The moment of stage 55: galleries down both walls of the canyon, close enough to see the hoods, and a thousand lamps going up one length after another as you come to them.</summary>
    public sealed class ThousandLamps : StageScene
    {
        const int Lengths = 12, Steps = 3, Each = 14;            // two walls: 1008 of them
        const float Long = 13f, From = 140f;
        sealed class Stand { public Transform T, Lamps, Arms; public float Up; }
        readonly Stand[] all = new Stand[Lengths * 2];
        float gone;

        public static void Create(Game g)
        {
            var s = Begin<ThousandLamps>(g, "A Thousand Lamps");
            Material stone = Skins.Of(Surface.Sand, new Color(0.4f, 0.33f, 0.22f), 4f, 0.12f), dark = Skins.Of(Surface.Sand, new Color(0.25f, 0.2f, 0.14f), 4f, 0.08f), glow = Look.Glow(Pilgrims.Lamp, 1.9f);
            for (int i = 0; i < s.all.Length; i++)
            {
                int side = i % 2, kind = i / 2 % 3;
                var a = s.all[i] = new Stand { T = Smith.Node(s.transform, "Gallery") };
                Transform t = Joint(a.T, "Side", default, P(0f, side == 0 ? 180f : 0f, 0f));       // built for the right wall
                Transform w = Joint(t, "Stone", default);
                for (int k = 0; k < Steps; k++)
                {
                    float x = 13.4f + 1.7f * k, y = -8.5f + 1.5f * k;
                    Bit(w, "Step", MeshKit.Box(P(1.9f, 1.5f, Long - 0.12f)), k % 2 == 0 ? stone : dark, P(x + 0.1f, y - 0.75f, 0f));
                    Bit(w, "Nosing", MeshKit.Box(P(0.24f, 0.22f, Long)), dark, P(x - 0.86f, y - 0.05f, 0f));
                }
                Bit(w, "Shelf", MeshKit.Box(P(6f, 1.2f, Long - 0.12f)), dark, P(16f, -10.4f, 0f));
                for (int k = 0; k < 2; k++) Bit(w, "Corbel", Foundry.Hull("gallery corbel", Rib(-1.1f, 0.8f, 0.8f, 0.2f), Rib(2.4f, 1.6f, 3.8f, 0.3f, -1.5f), Rib(4.4f, 1.8f, 6f, 0.3f, -2.6f)), stone, P(14.6f, -11.4f, (k - 0.5f) * Long * 0.5f), P(0f, 90f, 0f));
                Kitbash.Join(w);
                var feet = new List<Vector3>();
                for (int k = 0; k < Steps; k++)
                    for (int n = 0; n < Each; n++) feet.Add(P(13.4f + 1.7f * k + 0.5f * (Forms.Hash(n + kind * 40, k) - 0.5f), -8.5f + 1.5f * k, (n + 0.2f + 0.6f * Forms.Hash(n, k + kind * 7)) * Long / Each - Long * 0.5f));
                Bit(t, "Pilgrims", Pilgrims.Crowd("gallery crowd " + kind, feet), Pilgrims.Cloth);
                a.Lamps = Bit(t, "Lamps", Pilgrims.Lights("gallery lamps " + kind, feet, false), glow);
                a.Arms = Bit(t, "Arms", Pilgrims.Lights("gallery arms " + kind, feet, true), Pilgrims.Cloth);
            }
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            gone += Rail * dt;
            bool any = false;
            for (int i = 0; i < all.Length; i++)
            {
                Stand a = all[i];
                if (a == null) continue;
                float z = From + i / 2 * Long - gone;
                if (z < -24f) { Destroy(a.T.gameObject); all[i] = null; continue; }
                any = true;
                Brine.OnRail(a.T, z, Long);
                if (z < 62f)
                {
                    if (a.Up <= 0f && i % 4 == 0) AudioHub.I.Play(Sfx.Ping, 0.16f, 1.1f + 0.05f * (i / 4));
                    a.Up += dt;
                }
                // From under the chin to as high as they can reach, a little past it, and down.
                float u = Mathf.Clamp01(a.Up / 0.8f), up = 1.15f * Tunnel.EaseOut(u) + 0.12f * Mathf.Sin(u * Mathf.PI);
                a.Lamps.localPosition = P(0f, up - 0.35f, 0f);
                a.Arms.localPosition = P(0f, up - 0.35f, 0f);
            }
            if (!any) Destroy(gameObject);
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
