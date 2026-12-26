using System;
using System.Globalization;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>Stage 54, COLD STORAGE (RSG-T134), called from Act06A: specimen tanks run out of the racks in the order of their numbers, and one is empty.</summary>
    public static class ColdStorage
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(54);
            // A word to a tank: the side it runs out from, and where the middle of it stops, across and up. The arm it rides on lies under it.
            HazardStep Tanks(float delay, float every, int first, params string[] rows) => new HazardStep().Add(delay, g => TankRun.Create(g, every, first, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "FFOFFOFFO", Also = "Burrower", Streams = 2, SpinTurns = 1.1f, EnterTime = 2.8f, FormationSpin = 0.25f, DiveEvery = 2.4f, FireEvery = 2.7f, ShotSpeed = 15.5f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Tanks running out - they stop level with you", 2.4f));
            l.Add(Tanks(0.1f, 2.6f, 1, "L,-6,0", "R,6,0", "L,-1,6"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "OFOOFOOFO", Also = "Splitter Burrower", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.7f, FormationSpin = -0.3f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 17f }));
            l.Add(new TogetherStep(
                Tanks(0.3f, 2.3f, 4, "R,1,-6", "L,-6,0 R,6,0", "L,-1,6", "R,6,1", "L,1,-6"),
                new WaveStep(new WaveSpec { Pattern = "FFFFFF", Also = "WallCrawler", Streams = 2, SpinTurns = 1.2f, EnterTime = 2.7f, DiveEvery = 3f, FireEvery = 99f, ShotSpeed = 16f, TimeLimit = 13f })));
            // The moment: the ninth.
            l.Add(new SceneStep(g => TankNine.Create(g), 7.5f));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("RLR", 2.6f));      // RSG-T301
            StageKit.Breather(l, "Every other tank is still full - free points", 1.5f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "FOIFOIFOIFOI", Also = "NetCaster Splitter WallCrawler", Streams = 3, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.36f, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 17f, TimeLimit = 20f }));
            l.Add(new BannerStep("", "The whole store is running out", 1.8f));
            l.Add(Tanks(0.1f, 1.95f, 10, "L,-6,0", "R,1,-6", "L,-6,0 R,6,0", "R,1,6", "L,-6,-1", "L,1,-6", "R,6,0", "L,-6,0 R,6,0", "L,-1,6"));
            StageKit.BossFight(l, 54, "Something is loose between the racks");
            return l;
        }
    }

    /// <summary>One of the store's tanks: heavy caps, a lit column of fluid, the bars that hold the glass, and what is in it.</summary>
    static class Specimen
    {
        public const float R = 2.25f, Tall = 5.2f;       // half its width and half its height
        public static readonly Color Fluid = new Color(0.3f, 0.72f, 0.74f), Violet = new Color(0.72f, 0.5f, 1f);

        public static Material Plate(float k) => Skins.Of(Surface.Plate, new Color(0.42f * k, 0.48f * k, 0.54f * k), 2.4f, 0.09f);

        public static void Caps(Transform t)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "Cap", Turned("tank cap", 20, 0f, 0f, 0f, R, 0.5f, R * 1.02f, 0.62f, R * 0.9f, 1f, R * 0.86f, 1.12f, R * 0.5f, 1.12f, 0f), Plate(0.62f), P(0f, s * (Tall - 1.12f), 0f), P(-90f * s, 0f, 0f));
                for (int k = 0; k < 8; k++) Bit(t, "Bolt", MeshKit.Box(P(0.34f, 0.3f, 0.34f)), Plate(1f), Quaternion.Euler(0f, k * 45f, 0f) * P(0f, s * (Tall - 0.42f), R * 0.86f), P(0f, k * 45f, 0f));
                Bit(t, "Frost", Turned("tank frost", 16, -0.16f, 0f, -0.1f, R * 1.05f, 0.14f, R * 1.06f, 0.2f, 0f), Skins.Of(Surface.Ice, new Color(0.46f, 0.52f, 0.56f), 2f, 0.16f), P(0f, s * (Tall - 1.2f), 0f), P(-90f, 0f, 0f));
            }
            for (int k = 0; k < 6; k++) Bit(t, "Bar", Foundry.Rod("tank bar", 6, 0.13f, 0.13f, P(0f, -Tall + 1f, 0f), P(0f, Tall - 1f, 0f)), Plate(0.9f), Quaternion.Euler(0f, k * 60f + 30f, 0f) * P(0f, 0f, R * 0.97f));
        }

        /// <summary>Something long, folded and dead, close behind the glass on both sides of the column. Which shape it has goes by its number.</summary>
        public static void Contents(Transform t, int kind)
        {
            Bit(t, "Fluid", Turned("tank fluid", 20, -Tall + 1.1f, 0f, -Tall + 1.1f, R * 0.86f, Tall - 1.1f, R * 0.86f, Tall - 1.1f, 0f), Look.Lit(Fluid * 0.34f, 0.62f), default, P(-90f, 0f, 0f));
            Material dead = Look.Lit(new Color(0.03f, 0.075f, 0.09f), 0.02f);
            float z = -R * 0.82f;
            var spine = new Vector3[7];
            for (int i = 0; i < 7; i++) spine[i] = P(0.55f * Mathf.Sin(i * (0.7f + 0.2f * kind) + kind), 2.7f - i * 0.86f, z - 0.02f);
            Bit(t, "Spine", new Sculpt().Tube(spine, new[] { 0.3f, 0.52f, 0.62f, 0.56f, 0.4f, 0.24f, 0.05f }, 8).Done("specimen"), dead);
            for (int k = 0; k < 4; k++)
            {
                float s = k % 2 == 0 ? -1f : 1f, y = 1.6f - k * 0.75f;
                Bit(t, "Limb", new Sculpt().Tube(new[] { P(s * 0.3f, y, z), P(s * (1f + 0.1f * kind), y - 0.5f, z + 0.35f), P(s * 0.7f, y - 1.7f, z), P(s * 0.86f, y - 2.3f, z + 0.1f) }, new[] { 0.16f, 0.13f, 0.09f, 0.02f }, 6).Done("specimen limb"), dead);
            }
        }

        public static void Number(Transform t, int n, Color c)
        {
            string text = n.ToString("00", CultureInfo.InvariantCulture);
            MeshKit.Child(t, "Plate", MeshKit.Box(P(3.3f, 2.1f, 0.16f)), Look.Lit(new Color(0.03f, 0.04f, 0.05f)), P(0f, Tall - 1.5f, -R - 0.12f), Vector3.zero);
            MeshKit.Child(t, "Number", Lastlight.Words(text, 0.24f), Look.Glow(c, 1.3f), P(-1.25f, Tall - 1.5f, -R - 0.22f), Vector3.zero);
        }
    }

    /// <summary>
    /// Stage 54's own hazard: the store's own machinery working through its numbers. A tank as big as your ship runs out of its rack on an arm, stops with a
    /// clank across part of the lane, and runs back in once you are by. Its number is lit before it moves.
    /// </summary>
    public sealed class TankRun : Works9
    {
        sealed class Tank { public float Side, X, Y; public int Number; public Transform T; public MeshRenderer Lamp; public bool Clanked; }

        const float Home = 23f, Lip = 16f, Under = Specimen.Tall + 0.5f, Thick = 0.45f;
        static readonly Color Amber = new Color(1f, 0.66f, 0.28f);
        int first;

        protected override float Deep => Specimen.R + 0.3f;
        protected override float Long => 5f;
        protected override float Early => 0.9f;

        public static TankRun Create(Game g, float every, int first, string[] rows)
        {
            var d = Begin<TankRun>(g, "Tank Run");
            d.first = first;
            float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            int next = first;
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), s =>
            {
                string[] w = s.Split(',');
                return new Tank { Side = w[0] == "L" ? -1f : 1f, X = F(w[1]), Y = F(w[2]), Number = next++ };
            }));
            foreach (string s in new[] { "tank 0", "tank 1", "tank 2", "arm" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            if (key != "arm")
            {
                Specimen.Caps(t);
                Specimen.Contents(t, key[5] - '0');
                return;
            }
            // The arm: two rails on a box beam, laced, from the tank's foot back into the rack; the carriage at its end.
            Material dark = Specimen.Plate(0.4f), steel = Specimen.Plate(0.95f);
            const float length = 44f;
            Bit(t, "Beam", MeshKit.Box(P(length, Thick * 1.5f, 1.5f)), dark, P(length * 0.5f - 1.6f, -Under, 0f));
            for (int s = -1; s <= 1; s += 2) Bit(t, "Rail", MeshKit.Box(P(length, 0.22f, 0.26f)), steel, P(length * 0.5f - 1.6f, -Under + 0.42f, s * 0.8f));
            for (int k = 0; k < 14; k++) Bit(t, "Clip", MeshKit.Box(P(0.4f, 0.8f, 1.9f)), k % 2 == 0 ? steel : dark, P(3f + k * 2.9f, -Under, 0f));
            Bit(t, "Carriage", Foundry.Hull("tank carriage", Rib(-2.2f, 3.4f, 0.7f, 0.2f), Rib(-1.8f, 4.2f, 0.9f, 0.25f), Rib(1.8f, 4.2f, 0.9f, 0.25f), Rib(2.2f, 3.4f, 0.7f, 0.2f)), steel, P(0f, -Under + 0.3f, 0f));
        });

        protected override void Build(Row r)
        {
            foreach (Tank k in (Tank[])r.Own)
            {
                k.T = Smith.Node(r.T, "Tank " + k.Number);
                Part("tank " + k.Number % 3, k.T);
                if (k.Side < 0f) Part("arm", k.T).localRotation = Quaternion.Euler(0f, 180f, 0f); else Part("arm", k.T);
                Specimen.Number(k.T, k.Number, Amber);
                k.Lamp = Signals.Light(k.T, "Running lamp", Look.HaloCard, P(0f, -Under + 0.2f, -2.8f), 2.4f);
            }
        }

        /// <summary>How far out it is, 0 to 1. It is still, and has been for a while, by the time you are level with it.</summary>
        static float OutAt(float t) => t > 0f ? Tunnel.EaseInOut((2.75f - t) / 1.45f) : 1f - Tunnel.EaseInOut((-0.12f - t) / 0.9f);
        static float Across(Tank k, float t) => Mathf.Lerp(k.Side * Home, k.X, OutAt(t));

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (Tank k in (Tank[])r.Own)
            {
                k.T.localPosition = P(Across(k, t), k.Y, 0f);
                // It swings a little on its arm as it stops.
                float since = 1.3f - t;
                k.T.localRotation = Quaternion.Euler(0f, 0f, since > 0f && t > 0.05f ? 2.2f * k.Side * Mathf.Sin(since * 11f) * Mathf.Exp(-since * 4.5f) : 0f);
                Signals.Tint(k.Lamp, Amber * (t < 3.6f && Mathf.Repeat(Clock * 3.4f, 1f) < 0.55f ? 1.1f : 0.15f));
                if (k.Clanked || t > 1.35f) continue;
                k.Clanked = true;
                AudioHub.I.Play(Sfx.Ping, 0.3f, 0.35f);
                Effects.I.Sparks(k.T.TransformPoint(P(k.Side * 2.4f, -Under, -1f)), Amber, 5);
            }
        }

        protected override bool Hits(Row r, Vector2 at, float hull, float later)
        {
            float t = later > 0f ? 0f : (r.S - Flown) / Mathf.Max(1f, Brine.Rail), c = Clear(hull);
            foreach (Tank k in (Tank[])r.Own)
            {
                float x = Across(k, t);
                if (Lastlight.InBox(at, x - Specimen.R, x + Specimen.R, k.Y - Under - 0.2f, k.Y + Specimen.Tall, c)) return true;
                float foot = k.Y - Under;
                if (Lastlight.InBox(at, k.Side < 0f ? -60f : x - 2f, k.Side < 0f ? x + 2f : 60f, foot - Thick, foot + Thick + 0.1f, c)) return true;
            }
            return false;
        }
    }

    /// <summary>The moment of stage 54: the ninth tank, run out by itself close beside the lane, dark, its glass gone outwards. The way slows as it goes by.</summary>
    public sealed class TankNine : StageScene
    {
        const float From = 135f;
        Transform tank;
        Transform[] straps, bits;
        Vector3[] at, turn;
        MeshRenderer lamp;
        float gone;
        bool rung;

        public static void Create(Game g)
        {
            var s = Begin<TankNine>(g, "Tank Nine");
            s.Build();
            s.Step(0f);
        }

        void Build()
        {
            tank = Smith.Node(transform, "Tank");
            Transform t = Joint(tank, "Nine", P(13.2f, 0.4f, 0f), P(0f, 24f, -5f));
            t.localScale = Vector3.one * 1.35f;
            Transform b = Joint(t, "Body", default);
            Specimen.Caps(b);
            Material glass = Skins.Of(Surface.Ice, new Color(0.24f, 0.38f, 0.42f), 1.6f, 0.3f), dark = Specimen.Plate(0.4f), steel = Specimen.Plate(0.95f);
            // What is left of the glass: teeth round both rims, leaning outwards.
            for (int i = 0; i < 22; i++)
            {
                float a = i * 360f / 11f + 9f * Forms.Hash(i, 3), tall = 0.7f + 1.9f * Forms.Hash(i, 5), s = i < 11 ? -1f : 1f;
                Bit(b, "Tooth", new Sculpt().Tube(new[] { P(0f, 0f, 0f), P(0.1f, tall * 0.5f, 0.12f), P(0.04f, tall, 0.4f) }, new[] { 0.42f, 0.26f, 0.01f }, 3).Done("glass tooth"), glass, Quaternion.Euler(0f, a, 0f) * P(0f, s * (Specimen.Tall - 1.2f), Specimen.R * 0.88f), P(s > 0f ? 180f : 0f, a, 0f));
            }
            // Two bars bent out from inside, and the couch it was held to.
            for (int s = -1; s <= 1; s += 2) Bit(b, "Bent bar", Foundry.Rod("bent bar" + s, 6, 0.15f, 0.13f, P(s * 0.5f, 3.9f, -2.1f), P(s * 1.5f, 1.8f, -3.1f), P(s * 2.1f, 0.6f, -4.1f), P(s * 1.7f, -0.3f, -4.5f)), steel);
            Bit(b, "Couch", Foundry.Hull("nine couch", Rib(-3.6f, 1.2f, 0.5f, 0.15f), Rib(-1f, 1.7f, 0.7f, 0.2f), Rib(2f, 1.5f, 0.7f, 0.2f), Rib(3.4f, 0.8f, 0.5f, 0.15f)), dark, P(0f, 0f, 1.1f), P(-90f, 0f, 0f));
            Bit(b, "Arm", MeshKit.Box(P(24f, 0.8f, 1.6f)), dark, P(11f, -Specimen.Tall - 0.5f, 0f));
            Kitbash.Join(b);
            Specimen.Number(t, 9, Specimen.Violet);
            // Restraints that were pulled out by their roots, still swinging.
            straps = new Transform[4];
            for (int i = 0; i < straps.Length; i++)
            {
                Transform k = straps[i] = Joint(t, "Strap", P((i - 1.5f) * 0.8f, 3.6f - 0.3f * (i % 2), -0.6f));
                float len = 2.4f + 1.1f * Forms.Hash(i, 9);
                Bit(k, "Cable", Foundry.Rod("nine strap" + i, 5, 0.08f, 0.07f, P(0f, 0f, 0f), P(0.1f, -len * 0.5f, -0.1f), P(0f, -len, 0f)), dark);
                Bit(k, "Cuff", MeshKit.Arc(0.32f, 0.46f, 0.4f, 4.4f, 12, 0.3f), steel, P(0f, -len - 0.4f, 0f));
                Kitbash.Join(k);
            }
            lamp = Signals.Light(t, "Fault lamp", Look.HaloCard, P(0f, -4.2f, -2.4f), 3.4f);
            // The glass itself, hanging in the cold where it was thrown, all of it on this side of the lane.
            bits = new Transform[26]; at = new Vector3[bits.Length]; turn = new Vector3[bits.Length];
            for (int i = 0; i < bits.Length; i++)
            {
                float k = Forms.Hash(i, 13);
                at[i] = P(16.5f - 3f * Forms.Hash(i, 15), -6f + 14f * Forms.Hash(i, 17), -5f - 16f * k);
                turn[i] = P(Forms.Hash(i, 19) - 0.5f, Forms.Hash(i, 21) - 0.5f, Forms.Hash(i, 23) - 0.5f) * 70f;
                bits[i] = Bit(tank, "Glass", new Sculpt().Tube(new[] { P(0f, 0f, 0f), P(0.1f, 0.5f, 0f), P(0f, 1f, 0.1f) }, new[] { 0.3f, 0.22f, 0.01f }, 3).Done("glass bit"), glass, at[i], turn[i] * 4f);
                bits[i].localScale = Vector3.one * (0.4f + 0.7f * Forms.Hash(i, 25));
            }
        }

        protected override void Step(float dt)
        {
            gone += Rail * dt;
            float z = From - gone;
            if (z < -26f) { Destroy(gameObject); return; }
            Railscape rail = Railscape.I;
            if (rail != null) rail.SpeedScale = Mathf.Lerp(1f, 0.42f, Tunnel.EaseInOut((72f - z) / 34f) * Tunnel.EaseInOut((z + 10f) / 22f));
            Brine.OnRail(tank, z, 5f);
            for (int i = 0; i < straps.Length; i++) straps[i].localRotation = Quaternion.Euler(4f * Mathf.Sin(Age * 1.5f + i), 0f, 5f + 7f * Mathf.Sin(Age * 1.15f + i * 1.3f));
            for (int i = 0; i < bits.Length; i++) bits[i].localRotation = Quaternion.Euler(turn[i] * (4f + Age * 0.5f));
            Signals.Tint(lamp, Specimen.Violet * (Mathf.PerlinNoise(Age * 7f, 3f) > 0.45f ? 0.8f : 0.1f));
            if (rung || z > 60f) return;
            rung = true;
            AudioHub.I.Play(Sfx.Ping, 0.4f, 0.25f);
        }

        protected override void OnDestroy()
        {
            if (Railscape.I != null) Railscape.I.SpeedScale = 1f;
            Brine.Release(gameObject);
        }
    }
}
