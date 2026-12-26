using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Stage 64, MAST FOREST (RSG-T136), called from Act07A: what flies among the masts, the stay cables that cross in the lane, and what they all send at 0600.</summary>
    public static class RedMasts
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(64);
            // A word to a crossing: where the lamp is, x and y; which way the pair of cables lies, in degrees; and how far each is off that.
            HazardStep Stays(float delay, float every, float sway, string rows) => new HazardStep().Add(delay, g => CrossedStays.Create(g, every, sway, rows.Split(' ')));

            l.Add(new WaveStep(new WaveSpec { Pattern = "5M55M55M5", Also = "Jammer", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.6f, FormationSpin = 0.3f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Stay cables - the red lamp is where two of them cross", 2.4f));
            l.Add(Stays(0.1f, 1.5f, 0f, "0,-4,0,12 0,5,0,14 -5,0,90,14 4,3,40,16 -3,-4,130,16"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "M5MM5MM5M", Also = "Jammer NetCaster", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = -0.4f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 17f }));
            l.Add(new TogetherStep(
                Stays(0.3f, 1.4f, 0.22f, "5,0,90,15 -4,-3,40,16 0,6,0,18 -6,1,80,18 3,-5,150,16 0,-6,0,20 5,4,130,15"),
                new WaveStep(new WaveSpec { Pattern = "5555", Also = "Jammer", Streams = 2, SpinTurns = 1.3f, EnterTime = 2.6f, DiveEvery = 3.2f, FireEvery = 99f, ShotSpeed = 16f, TimeLimit = 12f })));
            // The moment: 0600.
            l.Add(new SceneStep(g => SixHundred.Create(g), 10f));
            StageKit.Breather(l, "Off the air - free points", 1.6f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "5M55M55M55M55M5", Also = "Jammer NetCaster Sniper", Streams = 3, SpinTurns = 1.9f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.45f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            l.Add(new BannerStep("", "The tallest masts yet, and swaying", 1.8f));
            l.Add(Stays(0.1f, 1.15f, 0.34f, "0,5,0,18 0,-5,0,18 5,1,80,20 -5,-1,100,20 4,4,135,16 -4,-4,135,16 0,0,30,24 6,-2,70,18 -3,5,20,18 0,-6,170,20"));
            StageKit.BossFight(l, 64, "Signal warship. It never sends anything just once");
            return l;
        }
    }

    /// <summary>
    /// Stage 64's own hazard: the stays of the masts, crossing in the lane two at a time in long flat Xs, with a red warning lamp clamped on where
    /// they meet. Later on the masts they hold are swaying, and the crossings go round with them.
    /// </summary>
    public sealed class CrossedStays : Works9
    {
        sealed class Pair { public Vector2 At; public float Lie, Open, Way; public Transform T; public MeshRenderer Halo, Core; }
        const float Thick = 0.26f, Reach = 34f;
        const float Cable = 0.34f;          // one passes behind the other by this much either way
        float sway;

        protected override float Deep => 1.2f;
        protected override float Long => 3f;

        public static CrossedStays Create(Game g, float every, float sway, string[] rows)
        {
            var d = Begin<CrossedStays>(g, "Crossed Stays");
            d.sway = sway;
            d.Lay(every, rows.Length, i =>
            {
                float[] n = Array.ConvertAll(rows[i].Split(','), float.Parse);
                return new Pair { At = new Vector2(n[0], n[1]), Lie = n[2] * Mathf.Deg2Rad, Open = n[3] * Mathf.Deg2Rad, Way = i % 2 == 0 ? 1f : -1f };
            });
            foreach (string s in new[] { "stay", "clamp" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material wire = Skins.Of(Surface.Plate, new Color(0.17f, 0.16f, 0.17f), 1.4f, 0.07f), red = Skins.Of(Surface.Plate, new Color(0.62f, 0.1f, 0.075f), 1.6f, 0.12f), white = Skins.Of(Surface.Plate, new Color(0.72f, 0.7f, 0.68f), 1.6f, 0.12f), steel = Skins.Of(Surface.Plate, new Color(0.44f, 0.44f, 0.46f), 1.4f, 0.08f);
            if (key == "stay")
            {
                // Three strands laid round one another; insulators on it, and red and white sleeves so that a pilot sees it.
                for (int k = 0; k < 3; k++)
                {
                    var p = new Vector3[121];
                    for (int i = 0; i < p.Length; i++) { float u = i / 120f, a = u * 60f + k * Tunnel.TwoPi / 3f; p[i] = new Vector3((u * 2f - 1f) * Reach, Mathf.Cos(a) * 0.12f, Mathf.Sin(a) * 0.12f); }
                    MeshKit.Child(t, "Strand", Foundry.Rod("stay strand" + k, 5, 0.13f, 0.13f, p), wire, Vector3.zero, Vector3.zero);
                }
                Mesh sleeve = Foundry.Lathe("stay sleeve", 10, new Vector2(-0.7f, 0f), new Vector2(-0.7f, 0.24f), new Vector2(-0.6f, 0.29f), new Vector2(0.6f, 0.29f), new Vector2(0.7f, 0.24f), new Vector2(0.7f, 0f));
                Mesh glass = Foundry.Lathe("stay insulator", 10, new Vector2(-0.6f, 0.2f), new Vector2(-0.5f, 0.4f), new Vector2(-0.4f, 0.22f), new Vector2(-0.2f, 0.22f), new Vector2(-0.1f, 0.42f), new Vector2(0f, 0.22f), new Vector2(0.2f, 0.22f), new Vector2(0.3f, 0.4f), new Vector2(0.5f, 0.2f));
                for (int k = -8; k <= 8; k++) if (k != 0) MeshKit.Child(t, "Sleeve", sleeve, k % 2 == 0 ? red : white, new Vector3(k * 2.1f, 0f, 0f), new Vector3(0f, 90f, 0f));
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(t, "Insulator", glass, steel, new Vector3(s * 19.5f, 0f, 0f), new Vector3(0f, 90f, 0f));
                return;
            }
            MeshKit.Child(t, "Block", Foundry.Hull("stay clamp", new Foundry.Rib(-0.56f, 0.7f, 0.7f, 0.2f), new Foundry.Rib(-0.3f, 0.96f, 0.96f, 0.24f), new Foundry.Rib(0.3f, 0.96f, 0.96f, 0.24f), new Foundry.Rib(0.56f, 0.7f, 0.7f, 0.2f)), steel, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Lamp seat", Foundry.Lathe("stay lamp", 14, new Vector2(-0.34f, 0f), new Vector2(-0.34f, 0.26f), new Vector2(-0.2f, 0.34f), new Vector2(0f, 0.34f), new Vector2(0f, 0f)), red, new Vector3(0f, 0f, -0.56f), Vector3.zero);
            for (int k = 0; k < 4; k++) MeshKit.Child(t, "Bolt", MeshKit.Box(new Vector3(0.14f, 0.14f, 1.3f)), wire, Quaternion.Euler(0f, 0f, 45f + k * 90f) * new Vector3(0.44f, 0f, 0f), Vector3.zero);
        });

        protected override void Build(Row r)
        {
            var p = (Pair)r.Own;
            p.T = Smith.Node(r.T, "Crossing", new Vector3(p.At.x, p.At.y, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Transform t = Part("stay", p.T);
                t.localPosition = new Vector3(0f, 0f, s * Cable);
                t.localRotation = Quaternion.Euler(0f, 0f, s * p.Open * Mathf.Rad2Deg);
            }
            Part("clamp", p.T);
            p.Halo = Signals.Light(p.T, "Halo", Look.HaloCard, new Vector3(0f, 0f, -1.1f), 5f);
            p.Core = Signals.Light(p.T, "Core", Look.HaloCard, new Vector3(0f, 0f, -1.15f), 1.6f);
        }

        /// <summary>Which way a pair lies when it is so many seconds off. Every one is where it was laid just as it gets to you, and turning.</summary>
        float Lie(Pair p, float t) => p.Lie - p.Way * sway * t;

        protected override void Pose(Row r, float z, float t, float dt)
        {
            var p = (Pair)r.Own;
            p.T.localRotation = Quaternion.Euler(0f, 0f, Lie(p, t) * Mathf.Rad2Deg);
            // All the lamps blink together, quick and then dark, the way mast lamps do.
            float u = Mathf.Repeat(Clock * 1.4f, 1f), on = u < 0.45f ? 1f : Mathf.Max(0.12f, 1f - (u - 0.45f) * 6f);
            Signals.Tint(p.Halo, new Color(1f, 0.16f, 0.1f) * (0.9f * on));
            Signals.Tint(p.Core, new Color(1f, 0.6f, 0.5f) * (1.8f * on));
        }

        protected override bool Hits(Row r, Vector2 at, float hull, float later)
        {
            var p = (Pair)r.Own;
            float lie = Lie(p, later > 0f ? 0f : (r.S - Flown) / Mathf.Max(1f, Brine.Rail)), clear = Clear(hull);
            Vector2 d = at - p.At;
            if (d.magnitude < 0.55f + clear) return true;
            for (int s = -1; s <= 1; s += 2)
            {
                float a = lie + s * p.Open;
                if (Mathf.Abs(d.y * Mathf.Cos(a) - d.x * Mathf.Sin(a)) < Thick + clear) return true;
            }
            return false;
        }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game) => false;       // there is nothing to them, to a shot
    }

    /// <summary>
    /// The moment of stage 64: 0600. Every mast there is sends at once, and what they send is somebody speaking: rings of red light run in from the masts
    /// and over you to the rhythm of five words, and stop.
    /// </summary>
    public sealed class SixHundred : StageScene
    {
        // "Abandon the mission. Come home." When each part of it starts, and how loud it is.
        static readonly Vector2[] Voice =
        {
            new Vector2(0f, 0.6f), new Vector2(0.2f, 1f), new Vector2(0.44f, 0.6f), new Vector2(0.66f, 0.45f), new Vector2(0.86f, 1f), new Vector2(1.08f, 0.6f),
            new Vector2(1.9f, 1f), new Vector2(2.3f, 1f)
        };
        const float First = 1.6f, Again = 4.3f, Speed = 95f, Far = 150f;
        const int Masts = 12, Parts = 16;
        readonly MeshRenderer[] mast = new MeshRenderer[Masts], foot = new MeshRenderer[Masts], ring = new MeshRenderer[Parts];
        int heard;

        public static void Create(Game g)
        {
            var s = Begin<SixHundred>(g, "Six Hundred");
            for (int i = 0; i < Masts; i++)
            {
                s.mast[i] = Signals.Light(s.transform, "Mast", Look.HaloCard);
                s.foot[i] = Signals.Light(s.transform, "Mast lamp", Look.HaloCard);
            }
            for (int i = 0; i < Parts; i++) s.ring[i] = MeshKit.Child(s.transform, "Word", MeshKit.Arc(0.985f, 1.015f, 0f, Tunnel.TwoPi, 64, 0.02f), Signals.Marking, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            s.Step(0f);
        }

        /// <summary>When a part of it is sent. It is all said twice.</summary>
        static float When(int i) => (i < 8 ? First : First + Again) + Voice[i % 8].x;

        /// <summary>How loud it is at a moment.</summary>
        static float Loud(float t)
        {
            float loud = 0f;
            for (int i = 0; i < Parts; i++) { float u = (t - When(i)) / 0.24f; if (u > 0f) loud = Mathf.Max(loud, Voice[i % 8].y * Mathf.Min(1f, u * 8f) * Mathf.Exp(-u * 1.7f)); }
            return loud;
        }

        protected override void Step(float dt)
        {
            if (Age > First + Again + 5f) { Destroy(gameObject); return; }
            for (; heard < Parts && Age >= When(heard); heard++) AudioHub.I.Play(Sfx.Ping, 0.45f * Voice[heard % 8].y, heard % 8 >= 6 ? 0.42f : 0.55f + 0.06f * (heard % 3));
            // Just before, every lamp in the forest comes on and stays on.
            float wake = Mathf.Clamp01((Age - 0.5f) / 0.5f) * Mathf.Clamp01((First + Again + 3.4f - Age) / 0.6f), loud = Loud(Age);
            for (int i = 0; i < Masts; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f, z = 34f + 10f * i;
                Vector3 at = Bend(z) + new Vector3(s * (21f + 5f * (i / 2 % 3)), 4f, z);
                mast[i].transform.localPosition = at;
                mast[i].transform.localScale = new Vector3(5f + 7f * loud, 52f, 1f);
                foot[i].transform.localPosition = at + new Vector3(0f, 21f, -1f);
                foot[i].transform.localScale = Vector3.one * (5f + 5f * loud);
                Signals.Tint(mast[i], new Color(1f, 0.2f, 0.14f) * (0.5f * loud + 0.05f * wake));
                Signals.Tint(foot[i], new Color(1f, 0.5f, 0.4f) * (0.7f * wake + 1.2f * loud));
            }
            for (int i = 0; i < Parts; i++)
            {
                // Each part of it goes by as a ring, wide of the lane.
                float z = Far - Speed * (Age - When(i)), seen = Mathf.Clamp01((Far - z) / 30f) * Mathf.Clamp01((z + 8f) / 20f);
                ring[i].enabled = seen > 0f && Age > When(i);
                if (!ring[i].enabled) continue;
                ring[i].transform.localPosition = Bend(z) + Vector3.forward * z;
                ring[i].transform.localScale = new Vector3(14f, 14f, 1f);
                Signals.Tint(ring[i], new Color(1f, 0.24f, 0.17f) * (0.9f * seen * Voice[i % 8].y));
            }
        }
    }
}
