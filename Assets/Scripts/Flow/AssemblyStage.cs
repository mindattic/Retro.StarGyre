using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;

namespace StarGyre
{
    /// <summary>Stage 79, ASSEMBLY LINE (RSG-T139): beds of turning shafts right across the lane, half of each cut away, and a way through only where two flats meet.</summary>
    public static class AssemblyStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(79);
            l.Add(new WaveStep(new WaveSpec { Pattern = "2QQ2QQ2QQ2QQ", Also = "RepairTender", Streams = 2, SpinTurns = 0.9f, EnterTime = 2.8f, FormationSpin = 0.2f, DiveEvery = 2f, FireEvery = 2f, ShotSpeed = 16f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Shafts turning. Pass where the lit flats meet.", 2f));
            l.Add(new HazardStep().Add(0.2f, g => ShaftBed.Roll(g, 5, 2f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "B22B22B22B22B22", Also = "Carrier Swarm", Streams = 2, SpinTurns = -1.3f, FormationSpin = -0.3f, DiveEvery = 1.9f, FireEvery = 1.9f, ShotSpeed = 17f, TimeLimit = 18f }));
            l.Add(new TogetherStep(
                new HazardStep().Add(0.6f, g => ShaftBed.Roll(g, 5, 2.3f)),
                new WaveStep(new WaveSpec { Pattern = "2B2B2B2B", Also = "ShieldBearer", Streams = 2, SpinTurns = 1.1f, HoldZ = 13f, EnterTime = 2.7f, DiveEvery = 3.8f, FireEvery = 99f, TimeLimit = 13f })));
            // The moment: the lights come on.
            l.Add(new WaitStep(0.6f));
            l.Add(new SceneStep(g => LineLights.Wake(g), 9.6f));
            StageKit.Breather(l, "Finished stock - free points", 1.3f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "Q2BQ2BQ2BQ2BQ2BQ2B", Also = "RepairTender Mortar ShieldBearer", Streams = 3, SpinTurns = 1.6f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 1.4f, FireEvery = 1.5f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 21f }));
            l.Add(new BannerStep("", "The line runs faster from here", 1.8f));
            l.Add(new HazardStep().Add(0.2f, g => ShaftBed.Roll(g, 9, 1.35f)));
            StageKit.BossFight(l, 79, "Yard ship, armed. It builds what it needs.");
            return l;
        }
    }

    /// <summary>
    /// Stage 79's beds (RSG-T139): five shafts side by side across the lane, too close to pass between, each turning on its own axis with half of
    /// it cut away. The flats of one pair of neighbours are lit, and come round to face each other just as the bed reaches you.
    /// </summary>
    public sealed class ShaftBed : Reach
    {
        const int Shafts = 5;
        const float Pitch = 4f, R = 1.9f, Long = 13.5f, Turn = 2.3f;     // apart, thick, long to either side, radians a second

        public static ShaftBed Roll(Game g, int beds, float apart)
        {
            ShaftBed b = Begin<ShaftBed>(g, "Shaft bed");
            float at = Random.value * Tunnel.TwoPi;
            for (int i = 0; i < beds; i++)
            {
                // Which pair: the middle ones and the outer ones by turns, on one side and then the other.
                b.Add(i == 0 ? 0.1f : apart, new[] { 1, 3, 2, 0 }[i % 4], at);
                at += 0.75f + 0.5f * (i % 3);
            }
            return b;
        }

        protected override float Deep => 1f;

        /// <summary>How far round shaft k stands with t seconds to go: 0 has its solid half up the bed, away from the shaft before it.</summary>
        static float Angle(Row r, int k, float t)
        {
            float home = k == r.Kind ? Mathf.PI : k == r.Kind + 1 ? 0f : (k % 2 == 0 ? 0.5f : -0.5f) * Mathf.PI;
            return home + (k % 2 == 0 ? Turn : -Turn) * t;
        }

        static float Place(int k) => (k - (Shafts - 1) * 0.5f) * Pitch;

        protected override void Build(Row r)
        {
            Material cut = Skins.Of(Surface.Plate, new Color(0.62f, 0.62f, 0.6f), 1.5f, 0.16f), skin = Skins.Of(Surface.Plate, new Color(0.27f, 0.25f, 0.23f), 3f, 0.06f), enamel = Skins.Of(Surface.Plate, new Color(0.58f, 0.35f, 0.08f), 2.6f, 0.08f), dark = Skins.Of(Surface.Plate, new Color(0.11f, 0.105f, 0.1f), 2.6f, 0.05f), lit = Look.Glow(new Color(1f, 0.93f, 0.6f), 2f), swarf = Look.Glow(new Color(1f, 0.5f, 0.16f), 1.3f);
            Transform bed = Node(r.T, "Bed", Vector3.zero, P(0f, 0f, r.At * Mathf.Rad2Deg));
            var along = Quaternion.LookRotation(Vector3.right, Vector3.forward).eulerAngles;
            for (int s = -1; s <= 1; s += 2)
            {
                // The housings the shafts run in, out past the lane.
                Bit(bed, "Housing", MeshKit.Box(P(2.2f, Pitch * Shafts + 1.6f, 3f)), enamel, P(s * (Long + 0.9f), 0f, 0f));
                Bit(bed, "Cheek", MeshKit.Box(P(0.5f, Pitch * Shafts + 0.6f, 4f)), dark, P(s * (Long - 0.2f), 0f, 0f));
                for (int k = 0; k < Shafts; k++) Bit(bed, "Bearing", Turned("bed bearing", 20, -2.3f, 0f, -2.3f, 0.8f, -2f, 1.25f, -1.4f, 1.3f), cut, P(s * (Long + 0.8f), Place(k), 0f));
            }
            Kitbash.Join(bed);
            for (int k = 0; k < Shafts; k++)
            {
                bool open = k == r.Kind || k == r.Kind + 1;
                Transform t = Node(bed, "Shaft", P(0f, Place(k), 0f));
                Bit(t, "Core", MeshKit.Keep("bed shaft", () => MeshKit.Extrude("bed shaft", Section(R), Long * 2f, 1f)), skin, Vector3.zero, along);
                // Journals already turned, bright, standing a hair proud; the rest still in its black scale.
                for (int j = -2; j <= 2; j++) Bit(t, "Journal", MeshKit.Keep("bed journal", () => MeshKit.Extrude("bed journal", Section(R + 0.04f), 1.7f, 1f)), cut, P(j * 4.6f + (k % 2 == 0 ? 0.9f : -0.9f), 0f, 0f), along);
                Bit(t, "Flat", MeshKit.Box(P(Long * 2f - 1f, 0.06f, R * 1.7f)), cut, P(0f, -0.01f, 0f));
                for (int s = -1; s <= 1; s += 2) Bit(t, "Edge", MeshKit.Box(P(Long * 2f - 1f, 0.12f, 0.12f)), open ? lit : dark, P(0f, 0.02f, s * (R - 0.05f)));
                if (open) for (int j = -4; j <= 4; j++) Bit(t, "Flat mark", MeshKit.Box(P(1.1f, 0.04f, 0.34f)), lit, P(j * 2.7f, -0.05f, 0f));
                else Bit(t, "Cut", MeshKit.Box(P(0.9f, 0.06f, 0.5f)), swarf, P(-5f + 2.6f * k, -0.05f, R - 0.5f));
                Kitbash.Join(t);
                r.Moving.Add(t);
            }
        }

        /// <summary>Half a round bar, its solid half towards +x.</summary>
        static Vector2[] Section(float r)
        {
            const int n = 14;
            var p = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) { float a = Mathf.PI * (i / (float)n - 0.5f); p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            return p;
        }

        protected override void Pose(Row r, float t, float dt)
        {
            for (int k = 0; k < Shafts; k++) r.Moving[k].localRotation = Quaternion.AngleAxis(Angle(r, k, t) * Mathf.Rad2Deg, Vector3.right);
            if (r.Told || t > 0f) return;
            r.Told = true;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.6f);
        }

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            float v = p.y * Mathf.Cos(r.At) - p.x * Mathf.Sin(r.At);
            for (int k = 0; k < Shafts; k++)
            {
                // How far a half bar reaches to either side of its axis.
                float a = Angle(r, k, t), c = Mathf.Cos(a), edge = R * Mathf.Abs(Mathf.Sin(a)), off = v - Place(k);
                if (off < (c >= 0f ? R : edge) + hull && off > -(c <= 0f ? R : edge) - hull) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Stage 79's moment: the lane slows in a dark part of the hall, and the lamps over the line come on, one row after another. On the line
    /// stands a hull, framed and half plated: long, low in the bow, a tower aft. It is the MERIDIAN's outline. Harmless; you fly out under it.
    /// </summary>
    public sealed class LineLights : StageScene
    {
        const int Parts = 7, Around = 14;
        const float First = 1.9f, Every = 0.62f, Go = 7.4f, End = 10.4f, Half = 25f;
        readonly MeshRenderer[] bones = new MeshRenderer[Parts], skin = new MeshRenderer[Parts], lamps = new MeshRenderer[Parts];
        Material bone, plating, on;
        Transform line;
        int lit;

        public static void Wake(Game g) => Begin<LineLights>(g, "Line lights").Raise();

        /// <summary>Her side: how far above and below the waterline she stands, 0 at the stern and 1 at the bow.</summary>
        static float Top(float u) => u < 0.2f ? 2.6f : u < 0.42f ? 7.4f - 8f * Mathf.Abs(u - 0.31f) : Mathf.Lerp(3.2f, 0.4f, Mathf.InverseLerp(0.42f, 1f, u));
        static float Keel(float u) => Mathf.Lerp(-3.6f, -0.6f, u * u);

        /// <summary>A place on her side: k goes round from the keel.</summary>
        static Vector3 Side(float u, int k)
        {
            float a = -Mathf.PI * 0.5f + k * Tunnel.TwoPi / Around, up = Mathf.Sin(a);
            // The tower is narrow; the hull under it is not.
            float wide = 3.6f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * (0.14f + 0.83f * u))), 0.6f) * (up > 0.5f && u > 0.2f && u < 0.42f ? 0.5f : 1f);
            return new Vector3(Mathf.Lerp(-Half, Half, u), up > 0f ? up * Top(u) * 1.25f : -up * Keel(u) * 1.25f, Mathf.Cos(a) * wide);
        }

        void Raise()
        {
            Material dim = Skins.Of(Surface.Plate, new Color(0.035f, 0.034f, 0.033f), 4f, 0.02f), off = Skins.Of(Surface.Plate, new Color(0.08f, 0.075f, 0.07f), 2f, 0.03f), enamel = Skins.Of(Surface.Plate, new Color(0.2f, 0.13f, 0.05f), 4f, 0.05f);
            bone = Skins.Of(Surface.Plate, new Color(0.5f, 0.2f, 0.11f), 3f, 0.09f);
            plating = Skins.Of(Surface.Plate, new Color(0.62f, 0.61f, 0.56f), 6f, 0.12f);
            on = Look.Glow(new Color(1f, 0.93f, 0.66f), 2.4f);
            line = Node(transform, "Line");
            const int frames = 5;
            for (int i = 0; i < Parts; i++)
            {
                Sculpt b = new Sculpt(), s = new Sculpt();
                for (int f = 0; f < frames; f++)
                {
                    float u0 = (i + f / (float)frames) / Parts, u1 = (i + (f + 1f) / frames) / Parts;
                    for (int k = 0; k < Around; k++)
                    {
                        b.Beam(Side(u0, k), Side(u0, k + 1), 0.34f);
                        if (k % 2 == 0) b.Beam(Side(u0, k), Side(u1, k), 0.26f);
                        // Plated from the keel up and from the stern forward, and stopped, a strake here and there further on than the rest.
                        int high = Mathf.Min(k, Around - 1 - k);
                        if (high > 4.4f - 3.6f * u0 + 1.1f * Forms.Hash(k, 79)) continue;
                        Vector3 mid = (Side(u0, k) + Side(u1, k + 1)) * 0.5f, core = new Vector3(mid.x, 0f, 0f);
                        Vector3 Out(Vector3 p) => p + (p - new Vector3(p.x, 0f, 0f)).normalized * 0.2f;
                        s.Face(Out(Side(u0, k)), Out(Side(u0, k + 1)), Out(Side(u1, k + 1)), Out(Side(u1, k)), mid - core);
                    }
                }
                bones[i] = Forms.Put(line, "Frames", b, dim).GetComponent<MeshRenderer>();
                skin[i] = Forms.Put(line, "Plating", s, dim).GetComponent<MeshRenderer>();
                // Its row of lamps, on a gantry over it, with the two legs of the gantry down either side.
                float x = Mathf.Lerp(-Half, Half, (i + 0.5f) / Parts);
                Transform g = Node(line, "Gantry", P(x, 14f, 0f));
                Bit(g, "Beam", MeshKit.Box(P(0.9f, 1.1f, 17f)), enamel);
                for (int e = -1; e <= 1; e += 2) Bit(g, "Leg", MeshKit.Box(P(0.8f, 20f, 0.8f)), enamel, P(0f, -9.8f, e * 8.2f));
                for (int k = -2; k <= 2; k++) Bit(g, "Shade", Turned("line shade", 14, -0.5f, 0f, -0.5f, 0.3f, 0.3f, 0.95f, 0.3f, 0.85f), enamel, P(0f, -1f, k * 3f), P(90f, 0f, 0f));
                Kitbash.Join(g);
                var lens = new Sculpt();
                for (int k = -2; k <= 2; k++) lens.Box(new Vector3(x, 12.7f, k * 3f), new Vector3(1.1f, 0.16f, 1.1f));
                lens.Box(new Vector3(x, 13.35f, -8.6f), new Vector3(1.5f, 0.3f, 0.12f));
                lamps[i] = Forms.Put(line, "Lamps", lens, off).GetComponent<MeshRenderer>();
                // The cradle she stands in.
                if (i % 2 == 0) Forms.Put(line, "Cradle", new Sculpt().Beam(new Vector3(x, -5.6f, -4f), new Vector3(x, Keel((i + 0.5f) / Parts) * 1.25f - 0.2f, 0f), 0.6f).Beam(new Vector3(x, -5.6f, 4f), new Vector3(x, Keel((i + 0.5f) / Parts) * 1.25f - 0.2f, 0f), 0.6f), enamel);
            }
            Forms.Put(line, "Slip", new Sculpt().Box(new Vector3(0f, -5.9f, -4.2f), new Vector3(Half * 2f + 4f, 0.7f, 0.9f)).Box(new Vector3(0f, -5.9f, 4.2f), new Vector3(Half * 2f + 4f, 0.7f, 0.9f)), enamel);
            line.localScale = Vector3.one * 0.72f;      // under the roof trusses, and clear over the lane
            Step(0f);
        }

        protected override void Step(float dt)
        {
            if (Age > End) { Destroy(gameObject); return; }
            float slow = Mathf.Clamp01((Age - 0.6f) * 0.9f) * (1f - Mathf.Clamp01((Age - Go) * 1.2f));
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.14f, slow);
            float gone = Mathf.Max(0f, Age - Go), z = Mathf.Lerp(170f, 50f, Tunnel.EaseOut(Mathf.Clamp01(Age / 1.9f))) - 1.2f * Mathf.Max(0f, Age - 1.9f) - 22f * gone * gone;
            // Across the lane and over it, her bow to your right.
            line.localPosition = Bend(z) - Bend(0f) + new Vector3(0f, 13.7f, z);
            line.localRotation = Quaternion.Euler(0f, 14f, 0f);
            while (lit < Parts && Age > First + lit * Every)
            {
                lamps[lit].sharedMaterial = on;
                bones[lit].sharedMaterial = bone;
                skin[lit].sharedMaterial = plating;
                AudioHub.I.Play(Sfx.Flick, 0.7f, 0.45f + 0.03f * lit);
                AudioHub.I.Play(Sfx.Hit, 0.2f, 0.5f);
                lit++;
            }
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; base.OnDestroy(); }
    }
}
