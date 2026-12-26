using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Stage 72, CABLE CANYON (RSG-T138), called from Act08A: what flies in it, the cables that part, and the one that is carrying something.</summary>
    public static class CableCanyon
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(72);
            // A word to a row, a cable to each part of it: where it is made fast, in degrees, and how far off the middle it comes to lie.
            HazardStep Cables(float delay, float every, string rows) => new HazardStep().Add(delay, g => SnappingCables.Create(g, every, rows.Split(' ')));

            l.Add(new WaveStep(new WaveSpec { Pattern = "RR2RR2RR2", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "A cable sings before it goes - see which side it hangs, and move", 2.4f));
            l.Add(Cables(0.1f, 1.5f, "90,5 200,-4 -60,0 20,5"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "2R2R2R2R2R", Also = "Strafer Tether", Streams = 2, SpinTurns = 1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "They are going in pairs", 1.8f));
            l.Add(new TogetherStep(
                Cables(0.4f, 1.3f, "60,5/240,5 100,-4 0,0 150,5/-30,5 80,3 200,-5/20,-5 -90,0"),
                new WaveStep(new WaveSpec { Pattern = "RR2RR2RR", Streams = 2, SpinTurns = -1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: a mile beside one cable, and something being sent along it.
            l.Add(new SceneStep(g => SignalCable.Create(g), 12f));
            StageKit.Breather(l, "Slack lines - free points", -1.7f);
            l.Add(new BannerStep("", "The whole wall is letting go", 1.8f));
            l.Add(Cables(0.1f, 1.05f, "90,4/210,4 -30,0 45,5/225,5 100,-3 180,0 135,-5/-45,-5 70,4 -90,3/90,5 10,0 150,5/-30,5/60,0"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "2R3R2R3R2R3R2R3R", Also = "NetCaster Lancer", Streams = 4, SpinTurns = -1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.42f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 72, "Something is hauling on the lines ahead");
            return l;
        }
    }

    /// <summary>
    /// Stage 72's own hazard: cables along the walls, under load. One that is about to part shivers and sings, with the light running
    /// out of its socket; then it goes, and its broken end comes round across the lane on the socket it is still held by.
    /// </summary>
    public sealed class SnappingCables : Works9
    {
        sealed class Line { public float At, Side, Swing; public Transform T; public readonly Transform[] Links = new Transform[Count]; public MeshRenderer Lamp; public int Said; }
        const int Count = 17;
        const float Fast = 19.5f, Piece = 2f, Thick = 0.6f;         // where it is made fast, a link's length, half its width
        const float Sings = 2.9f, Goes = 1.05f, Lies = 0.1f;        // seconds before it is level with you
        const float Hung = 64f * Mathf.Deg2Rad;                     // how far to the side it hangs before that: along the wall
        static readonly Color Live = new Color(0.56f, 0.88f, 1f);

        protected override float Deep => 1.3f;
        protected override float Long => 3f;

        public static SnappingCables Create(Game g, float every, string[] rows)
        {
            var d = Begin<SnappingCables>(g, "Snapping Cables");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split('/'), one =>
            {
                string[] w = one.Split(',');
                float off = int.Parse(w[1]);
                return new Line { At = int.Parse(w[0]) * Mathf.Deg2Rad, Side = off != 0f ? Mathf.Sign(off) : i % 2 == 0 ? 1f : -1f, Swing = Mathf.Asin(off / Fast) };
            }));
            foreach (string s in new[] { "link", "end", "socket" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        /// <summary>A length of cable runs along +z from its joint: seven strands laid round one another.</summary>
        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material wire = Skins.Of(Surface.Plate, new Color(0.3f, 0.245f, 0.15f), 1.4f, 0.06f), bright = Skins.Of(Surface.Plate, new Color(0.46f, 0.4f, 0.29f), 1.2f, 0.07f), iron = Skins.Of(Surface.Plate, new Color(0.13f, 0.12f, 0.11f), 2.4f, 0.05f);
            if (key == "socket")
            {
                MeshKit.Child(t, "Cone", Foundry.Lathe("cable socket", 14, new Vector2(-2.4f, 0f), new Vector2(-2.4f, 1.5f), new Vector2(-1.8f, 1.7f), new Vector2(-1.2f, 1.5f), new Vector2(0.8f, 0.95f), new Vector2(1f, 0.8f), new Vector2(1f, 0f)), iron, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 3; k++) MeshKit.Child(t, "Band", Foundry.Lathe("cable band" + k, 14, new Vector2(-0.16f, 0.9f), new Vector2(-0.1f, 1.62f - 0.22f * k), new Vector2(0.1f, 1.6f - 0.22f * k), new Vector2(0.16f, 0.9f)), bright, new Vector3(0f, 0f, -1f + k * 0.7f), Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    MeshKit.Child(t, "Lug", Foundry.Hull("cable lug", new Foundry.Rib(-9f, 1.6f, 2.4f, 0.4f), new Foundry.Rib(-3f, 0.9f, 1.8f, 0.3f), new Foundry.Rib(-1f, 0.6f, 1.2f, 0.2f)), iron, new Vector3(e * 1.6f, 0f, 0f), Vector3.zero);
                    Kitbash.Of("Bridge_TurretLock").Coat(bright).Fill(0.8f, 1f, 1.2f).Put(t, new Vector3(e * 1.7f, 0f, -1.6f));
                }
                return;
            }
            bool end = key == "end";
            MeshKit.Child(t, "Core", Foundry.Rod("cable core" + end, 6, 0.3f, end ? 0.12f : 0.3f, Vector3.zero, Vector3.forward * Piece * (end ? 0.6f : 1.03f)), wire, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 6; k++)
            {
                var p = new Vector3[7];
                for (int i = 0; i < p.Length; i++)
                {
                    float u = i / 6f, a = (k + u) * Mathf.PI / 3f, r = 0.36f + (end ? 1.5f * u * u * (0.6f + 0.13f * (k * 5 % 6)) : 0f);
                    p[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, u * Piece * (end ? 0.7f + 0.12f * (k * 3 % 5) : 1.02f));
                }
                MeshKit.Child(t, "Strand", Foundry.Rod("cable strand" + k + end, 5, 0.2f, end ? 0.03f : 0.2f, p), k % 3 == 0 ? bright : wire, Vector3.zero, Vector3.zero);
            }
        });

        protected override void Build(Row r)
        {
            foreach (Line c in (Line[])r.Own)
            {
                c.T = Smith.Node(r.T, "Cable", new Vector3(Mathf.Cos(c.At) * Fast, Mathf.Sin(c.At) * Fast, 0f));
                Transform s = Part("socket", c.T);
                s.localRotation = Quaternion.LookRotation(-c.T.localPosition.normalized, Vector3.forward);
                c.Lamp = Signals.Light(c.T, "Live", Look.HaloCard, Vector3.back * 2f, 7f);
                for (int i = 0; i < Count; i++) c.Links[i] = Part(i == Count - 1 ? "end" : "link", c.T);
            }
        }

        /// <summary>How far round it is, in radians off the line to the middle: along the wall, then quicker and quicker, and there before you are.</summary>
        static float Swung(Line c, float t)
        {
            float u = Mathf.Clamp01((Goes - t) / (Goes - Lies));
            return Mathf.Lerp(c.Side * Hung, c.Swing, u * u * (2.4f - 1.4f * u));
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (Line c in (Line[])r.Own)
            {
                bool sings = t < Sings && t > Goes;
                if (sings && c.Said == 0) { c.Said = 1; AudioHub.I.Play(Sfx.Ping, 0.8f, 1.9f); }
                if (sings && c.Said == 1 && t < (Sings + Goes) * 0.5f) { c.Said = 2; AudioHub.I.Play(Sfx.Ping, 0.9f, 2.3f); }
                if (t <= Goes && c.Said < 3)
                {
                    c.Said = 3;
                    AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.8f);
                    Effects.I.Burst(c.T.position, Live, 2.4f, 14, false);
                }
                float load = Mathf.Clamp01((Sings - t) / (Sings - Goes)), a = Swung(c, t), trail = t > Lies ? Swung(c, t + 0.16f) - a : 0f;
                Signals.Tint(c.Lamp, Live * (t < Goes ? 0.25f : sings ? load * (0.6f + 0.4f * Mathf.Sin(Clock * 47f)) : 0f));
                Vector3 inward = -c.T.localPosition.normalized, at = Vector3.zero;
                for (int i = 0; i < Count; i++)
                {
                    // Its end hangs back while it swings and is straight by the time it is there. Singing, it stands in waves.
                    float k = (i + 0.5f) / Count, shake = sings ? 0.055f * load * Mathf.Cos(k * Mathf.PI * 4f) * Mathf.Sin(Clock * 61f) : 0f;
                    Vector3 way = Quaternion.Euler(0f, 0f, (a + trail * k * k * 1.5f + shake) * Mathf.Rad2Deg) * inward;
                    c.Links[i].localPosition = at;
                    c.Links[i].localRotation = Quaternion.LookRotation(way, Vector3.forward);
                    at += way * Piece;
                }
            }
        }

        static bool On(Line c, float swing, Vector2 p, float hull)
        {
            var out_ = new Vector2(Mathf.Cos(c.At), Mathf.Sin(c.At));
            Vector2 from = out_ * Fast, way = Lastlight.Turned(-out_, swing);
            return (p - from - way * Mathf.Clamp(Vector2.Dot(p - from, way), 0f, Count * Piece)).magnitude < Thick + hull;
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            foreach (Line c in (Line[])r.Own) if (On(c, c.Swing, p, Clear(hull))) return true;
            return false;
        }

        /// <summary>Only where it is by now.</summary>
        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game)
        {
            foreach (Line c in (Line[])r.Own) if (On(c, Swung(c, t), p, 0f)) return true;
            return false;
        }
    }

    /// <summary>The moment of stage 72: one cable swings in under the ship and runs beside it for a mile, and light goes along it in short and long.</summary>
    public sealed class SignalCable : StageScene
    {
        const int Lengths = 34, Beads = 11;
        const float Piece = 6f, Run = 11f, Low = 11.6f;
        static readonly float[] Code = { 1f, 1f, 1f, 2.6f, 2.6f, 2.6f, 1f, 1f, 1f, 0f, 0f };        // short, long, short, and again
        readonly Transform[] lengths = new Transform[Lengths];
        readonly MeshRenderer[] beads = new MeshRenderer[Beads];
        float flown;

        public static void Create(Game g)
        {
            var s = Begin<SignalCable>(g, "Signal Cable");
            Material wire = Skins.Of(Surface.Plate, new Color(0.3f, 0.245f, 0.15f), 2f, 0.06f), bright = Skins.Of(Surface.Plate, new Color(0.46f, 0.4f, 0.29f), 1.8f, 0.07f);
            for (int i = 0; i < Lengths; i++)
            {
                if (i > 1) { s.lengths[i] = Instantiate(s.lengths[i % 4 == 0 ? 0 : 1], s.transform, false); continue; }
                Transform t = s.lengths[i] = Smith.Node(s.transform, "Length");
                for (int k = 0; k < 7; k++)
                {
                    var p = new Vector3[9];
                    for (int j = 0; j < p.Length; j++) { float u = j / 8f, a = (k / 7f + u * 3f / 7f) * Tunnel.TwoPi; p[j] = new Vector3(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 0.72f, u * Piece * 1.02f); }
                    MeshKit.Child(t, "Strand", Foundry.Rod("signal strand" + k, 6, 0.36f, 0.36f, p), k == 0 || k == 3 ? bright : wire, Vector3.zero, Vector3.zero);
                }
                if (i == 0) MeshKit.Child(t, "Clamp", Foundry.Lathe("signal clamp", 16, new Vector2(-0.7f, 0.8f), new Vector2(-0.6f, 1.2f), new Vector2(0.6f, 1.2f), new Vector2(0.7f, 0.8f)), bright, Vector3.zero, Vector3.zero);
                Kitbash.Join(t);
            }
            for (int i = 0; i < Beads; i++) s.beads[i] = Signals.Light(s.transform, "Signal", Look.HaloCard);
            s.Step(0f);
        }

        /// <summary>Well under the lane at first, up beside it, and down again at the end.</summary>
        Vector3 At(float z)
        {
            float up = Tunnel.EaseInOut(Age / 3f) * (1f - Tunnel.EaseInOut((Age - Run) / 3f));
            return Bend(z) * Tunnel.EaseInOut(z / 24f) + new Vector3(2.5f + 1.2f * Mathf.Sin((z + flown) * 0.02f), -Mathf.Lerp(27f, Low, up) - 0.00035f * z * z, z);
        }

        protected override void Step(float dt)
        {
            if (Age > Run + 3.2f) { Destroy(gameObject); return; }
            flown += Rail * dt;
            float first = -26f - Mathf.Repeat(flown, Piece * 4f);
            for (int i = 0; i < Lengths; i++)
            {
                Vector3 a = At(first + i * Piece), b = At(first + (i + 1) * Piece);
                lengths[i].SetPositionAndRotation(a, Quaternion.LookRotation(b - a));
            }
            for (int i = 0; i < Beads; i++)
            {
                float z = Mathf.Repeat(i * 13f - Age * 62f, Beads * 13f) - 10f;
                beads[i].gameObject.SetActive(Code[i] > 0f);
                beads[i].transform.localPosition = At(z) + Vector3.up * 0.9f + Vector3.back * 0.4f;
                beads[i].transform.localScale = new Vector3(2.6f * Mathf.Sqrt(Code[i]), 1.7f, 1f) * (1f + 0.2f * Mathf.Sin(Age * 20f + i));
                Signals.Tint(beads[i], new Color(0.5f, 0.85f, 1f) * (1.5f * Mathf.Clamp01((120f - z) / 40f)));
            }
        }
    }
}
