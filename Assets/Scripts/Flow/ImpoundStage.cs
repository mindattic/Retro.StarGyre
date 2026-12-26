using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;

namespace StarGyre
{
    /// <summary>Stage 62, IMPOUND (RSG-T136): seized ships in cages on two rails across the lane, one slow and one fast, and you go through where a gap comes by.</summary>
    public static class ImpoundStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(62);
            l.Add(new WaveStep(new WaveSpec { Pattern = "NRRNRRNRRNRR", Also = "WallCrawler", Streams = 2, SpinTurns = 0.8f, EnterTime = 3f, FormationSpin = 0.15f, DiveEvery = 2.1f, FireEvery = 2.1f, ShotSpeed = 15f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Cages on the rails. Pass where the gap comes by.", 2f));
            l.Add(new HazardStep().Add(0.2f, g => CageRails.Cross(g, 5, 2.1f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "RNNRNNRNNRNNRNN", Also = "Tether Sniper", Streams = 2, SpinTurns = -1.1f, FormationSpin = -0.22f, DiveEvery = 2f, FireEvery = 2f, ShotSpeed = 15.5f, TimeLimit = 18f }));
            l.Add(new TogetherStep(
                new HazardStep().Add(0.6f, g => CageRails.Cross(g, 5, 2.5f)),
                new WaveStep(new WaveSpec { Pattern = "RRNRRN", Also = "Jammer", Streams = 2, SpinTurns = 1f, HoldZ = 13f, EnterTime = 2.9f, DiveEvery = 4f, FireEvery = 99f, TimeLimit = 13f })));
            // The moment: engines cold, between two dead ships.
            l.Add(new WaitStep(0.6f));
            l.Add(new SceneStep(g => ColdDrift.Pass(g), 10f));
            StageKit.Breather(l, "Patrol is past - free points", 1.1f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "NRTNRTNRTNRTNRTNRT", Also = "Sniper WallCrawler Burrower", Streams = 3, SpinTurns = 1.4f, TwoRings = true, FormationSpin = 0.28f, DiveEvery = 1.6f, FireEvery = 1.6f, ShotSpeed = 16.5f, FireWhileEntering = true, TimeLimit = 21f }));
            l.Add(new BannerStep("", "More cages, closer together", 1.8f));
            l.Add(new HazardStep().Add(0.2f, g => CageRails.Cross(g, 9, 1.4f)));
            StageKit.BossFight(l, 62, "Search gunship. It fires on what moves.");
            return l;
        }
    }

    /// <summary>
    /// Stage 62's rails (RSG-T136). Each crossing has two, on either side of the middle, with cages riding them end to end but for an inspection gap
    /// after every one: the slow rail one way and the fast rail the other. Each rail has one gap in the ring as it reaches you.
    /// </summary>
    public sealed class CageRails : Reach
    {
        // How far a rail's cages lie off the middle; half a cage up and along; from cage to cage; the rails' speeds; where the rails themselves are.
        const float Off = 4f, Tall = 3.3f, Long = 6.6f, Period = 19.4f, Slow = 4.5f, Fast = 11f, Mid = 0.45f, Outer = 7.35f;
        const int Cages = 5;
        static readonly string[] Families = { "ForceBadger", "MeteorMantis", "LightFox", "StarSparrow", "ProtonLegacy", "NightAye" };

        public static CageRails Cross(Game g, int crossings, float apart)
        {
            CageRails c = Begin<CageRails>(g, "Cage rails");
            float at = Random.Range(0, 4) * Mathf.PI * 0.5f;
            for (int i = 0; i < crossings; i++)
            {
                // Kind: 0 both gaps on one side, 1 across from each other.
                Row r = c.Add(i == 0 ? 0.1f : apart, i % 3 == 0 ? 0 : 1, at);
                r.Swing = i % 2 == 0 ? 1f : -1f;
                r.Phase = i % 4 < 2 ? 1f : -1f;
                at += new[] { 0f, 0.6f, Mathf.PI * 0.5f, -0.5f }[i % 4];
            }
            return c;
        }

        protected override float Deep => 1.2f;

        /// <summary>Where the gap that you may use stands along rail 0 or 1, with t seconds to go.</summary>
        static float Gap(Row r, int rail, float t)
        {
            float side = r.Swing * (rail == 1 && r.Kind == 1 ? -1f : 1f), way = r.Phase * (rail == 0 ? 1f : -1f);
            return side * 6f - way * (rail == 0 ? Slow : Fast) * t;
        }

        protected override void Build(Row r)
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.35f, 0.37f, 0.28f), 3f, 0.07f), dark = Skins.Of(Surface.Plate, new Color(0.11f, 0.12f, 0.1f), 2.6f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.52f, 0.54f, 0.46f), 2f, 0.09f), tag = Look.Glow(new Color(0.72f, 1f, 0.36f), 1.6f), warn = Look.Glow(new Color(1f, 0.55f, 0.15f), 1.8f);
            Transform g = Node(r.T, "Crossing", Vector3.zero, P(0f, 0f, r.At * Mathf.Rad2Deg)), f = Node(g, "Rails");
            const float wide = Cages * Period;
            // The rails: one between the two lines, and one along the outside of each. The slow line's lights are green, the fast one's amber.
            Bit(f, "Middle rail", MeshKit.Box(P(wide, Mid * 1.8f, 1.6f)), steel);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(f, "Outer rail", MeshKit.Box(P(wide, 0.7f, 1.8f)), steel, P(0f, s * (Outer + 0.4f), 0f));
                Bit(f, "Web", MeshKit.Box(P(wide, 1.3f, 0.5f)), dark, P(0f, s * (Outer + 1.4f), 0.3f));
                for (int k = -6; k <= 6; k++) Bit(f, "Chaser", MeshKit.Box(P(0.9f, 0.14f, 0.12f)), s > 0 ? tag : warn, P(k * 6.4f, s * (Outer + 0.4f), -0.95f));
            }
            Kitbash.Join(f);
            for (int rail = 0; rail < 2; rail++)
                for (int k = 0; k < Cages; k++)
                {
                    Transform c = Node(g, "Cage");
                    Cage(c, plate, dark, rail == 0 ? tag : warn, r.N * 7 + rail * 5 + k);
                    r.Moving.Add(c);
                }
        }

        /// <summary>A welded cage, heavy posts and close bars, with a tag plate on it and a dead ship strapped inside.</summary>
        static void Cage(Transform on, Material plate, Material dark, Material tag, int n)
        {
            Transform t = Node(on, "Frame");
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "Rail", MeshKit.Box(P(Long * 2f, 0.6f, 2f)), plate, P(0f, s * (Tall - 0.3f), 0f));
                Bit(t, "Post", MeshKit.Box(P(0.7f, Tall * 2f, 2f)), plate, P(s * (Long - 0.35f), 0f, 0f));
                Bit(t, "End light", MeshKit.Box(P(0.12f, Tall * 1.7f, 0.12f)), tag, P(s * (Long - 0.06f), 0f, -1.05f));
                Bit(t, "Brace", MeshKit.Box(P(Long * 2f, 0.34f, 0.3f)), dark, P(0f, 0f, 1f), P(0f, 0f, s * 24f));
                Bit(t, "Shoe", MeshKit.Box(P(2.2f, 0.4f, 2.4f)), dark, P(s * 4.2f, -Tall, 0f));
            }
            for (int k = -4; k <= 4; k++) Bit(t, "Bar", MeshKit.Box(P(0.2f, Tall * 2f - 0.8f, 0.2f)), dark, P(k * 1.35f, 0f, -0.95f));
            for (int k = -1; k <= 1; k += 2) Bit(t, "Cross bar", MeshKit.Box(P(Long * 2f - 1f, 0.2f, 0.2f)), dark, P(0f, k * 1.1f, -0.95f));
            Bit(t, "Tag", MeshKit.Box(P(2.2f, 1.1f, 0.12f)), plate, P(-3.6f, Tall - 1.4f, -1.1f));
            Bit(t, "Tag line", MeshKit.Box(P(1.6f, 0.14f, 0.05f)), tag, P(-3.6f, Tall - 1.2f, -1.18f));
            Kitbash.Join(t);
            Transform ship = Node(on, "Taken", P(0f, -0.2f, 0.4f), P(0f, 90f, 0f));
            if (!Kitbash.Real || Fleet.Make(ship, Families[n % Families.Length], n % 5, (Livery)(n % 3), 10.5f, 0f) == null)
                Bit(ship, "Hull", Foundry.Hull("taken hull", Rib(-5f, 2.6f, 2.4f, 0.6f), Rib(0f, 3f, 3f, 0.8f), Rib(5f, 0.5f, 0.5f, 0.1f)), dark);
        }

        protected override void Pose(Row r, float t, float dt)
        {
            const float all = Cages * Period;
            for (int rail = 0; rail < 2; rail++)
                for (int k = 0; k < Cages; k++)
                {
                    float u = Mathf.Repeat(Gap(r, rail, t) + Period * (k + 0.5f) + all * 0.5f, all) - all * 0.5f;
                    r.Moving[rail * Cages + k].localPosition = P(u, rail == 0 ? Off : -Off, 0f);
                }
            if (r.Told || t > 0f) return;
            r.Told = true;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.65f);
        }

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            float c = Mathf.Cos(r.At), s = Mathf.Sin(r.At), u = p.x * c + p.y * s, v = p.y * c - p.x * s, h = Mathf.Abs(v);
            if (h < Mid * 0.9f + hull || h > Outer + 0.05f - hull) return true;
            float off = Mathf.Repeat(u - Gap(r, v > 0f ? 0 : 1, t) + Period * 0.5f, Period) - Period * 0.5f;
            return Mathf.Abs(off) > Period * 0.5f - Long - hull;
        }
    }

    /// <summary>
    /// Stage 62's moment: the lane slows almost to a stop with a dead freighter close on each hand and both of them drifting with you, and a Cordon
    /// patrol comes the other way over your head, slowly, its lights going over the hulls, near enough to read its numbers. Harmless.
    /// </summary>
    public sealed class ColdDrift : StageScene
    {
        const float In = 2.4f, Leave = 8.2f, End = 10.6f;
        readonly Transform[] dead = new Transform[2], patrol = new Transform[3];
        readonly SoftBeam[] lamps = new SoftBeam[3];
        bool heard;

        public static void Pass(Game g) => Begin<ColdDrift>(g, "Cold drift").Raise();

        void Raise()
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.23f, 0.24f, 0.2f), 5f, 0.06f), dark = Skins.Of(Surface.Plate, new Color(0.09f, 0.095f, 0.085f), 3f, 0.04f), pale = Skins.Of(Surface.Plate, new Color(0.62f, 0.64f, 0.56f), 3f, 0.08f), ember = Look.Glow(new Color(1f, 0.62f, 0.3f), 1.2f), lime = Look.Glow(new Color(0.72f, 1f, 0.36f), 1.8f);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                Transform t = dead[i] = Node(transform, "Dead freighter");
                Bit(t, "Hull", Foundry.Hull("dead freighter", Rib(-34f, 7f, 12f, 2f), Rib(-28f, 11f, 18f, 3f), Rib(18f, 11f, 18f, 3f), Rib(30f, 7f, 11f, 2f), Rib(36f, 2f, 4f, 0.5f)), plate);
                Bit(t, "Bridge", Foundry.Hull("dead bridge", Rib(-27f, 6f, 6f, 1f), Rib(-17f, 6f, 6f, 1f), Rib(-15f, 5f, 3f, 0.8f)), dark, P(0f, 11f, 0f));
                for (int k = 0; k < 8; k++)
                {
                    float z = -24f + k * 5.4f;
                    Bit(t, "Frame", MeshKit.Box(P(0.5f, 12f, 0.8f)), dark, P(s * -5.5f, 0f, z));
                    Bit(t, "Hatch", MeshKit.Box(P(0.4f, 3.4f, 3f)), k % 3 == 1 ? dark : pale, P(s * -5.55f, k % 2 == 0 ? 2.6f : -3f, z + 2.7f));
                    // A few of the crew's lights, never put out.
                    if (k % 4 == 2) for (int w = 0; w < 3; w++) Bit(t, "Port", MeshKit.Box(P(0.12f, 0.35f, 0.5f)), ember, P(s * -5.8f, 5f, z + 1f + w));
                }
                // The Cordon's seal over her side.
                for (int e = -1; e <= 1; e += 2) Bit(t, "Seal", MeshKit.Box(P(0.14f, 0.8f, 14f)), lime, P(s * -5.8f, -0.4f, 6f), P(e * 34f, 0f, 0f));
                Kitbash.Join(t);
            }
            for (int i = 0; i < patrol.Length; i++)
            {
                Transform t = patrol[i] = Node(transform, "Patrol");
                float size = i == 0 ? 11f : 7f;
                if (!Kitbash.Real || Fleet.Make(t, "NightAye", 2 + i, Livery.Red, size, 1.8f) == null)
                    Bit(t, "Hull", Foundry.Hull("patrol hull" + size, Rib(-size * 0.5f, size * 0.4f, 1.2f, 0.4f), Rib(0f, size * 0.5f, 1.4f, 0.4f), Rib(size * 0.5f, 0.4f, 0.3f, 0.1f)), plate);
                // Its markings, underneath, where you are.
                for (int k = 0; k < 4; k++) Bit(t, "Marking", MeshKit.Box(P(0.34f, 0.05f, 1.3f)), pale, P(-1.1f + 0.7f * k, -size * 0.13f, 0.4f), P(0f, k == 2 ? 24f : 0f, 0f));
                Exhaust.Make(t, 0.3f, 2.6f, new Color(1f, 0.5f, 0.35f), P(0f, 0f, -size * 0.5f), Quaternion.identity);
                lamps[i] = new SoftBeam(transform, new Color(0.8f, 1f, 0.6f), 0);
            }
            Step(0f);
        }

        protected override void Step(float dt)
        {
            if (Age > End) { Destroy(gameObject); return; }
            float slow = Mathf.Clamp01((Age - 0.4f) / 1.6f) * (1f - Mathf.Clamp01((Age - Leave) / 0.9f));
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.1f, Tunnel.EaseInOut(slow));
            // They come up on either side and stay with you, then fall behind.
            float gone = Mathf.Max(0f, Age - Leave), z = Mathf.Lerp(215f, 14f, Tunnel.EaseOut(Mathf.Clamp01(Age / In))) - 2.2f * Mathf.Max(0f, Age - In) - 34f * gone * gone;
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                dead[i].localPosition = Bend(z) - Bend(0f) + new Vector3(s * 17.5f, -1.5f + 0.8f * s + 0.25f * Mathf.Sin(Age * 0.5f + i), z + i * 9f);
                dead[i].localRotation = Quaternion.Euler(0f, 0f, s * (3f + 0.8f * Mathf.Sin(Age * 0.4f + i * 2f)));
            }
            for (int i = 0; i < patrol.Length; i++)
            {
                float pz = 170f - 34f * Mathf.Max(0f, Age - 2f) + i * 17f;
                bool seen = Age > 2f && pz > -30f && pz < 200f;
                patrol[i].gameObject.SetActive(seen);
                Vector3 at = Bend(pz) - Bend(0f) + new Vector3(i == 0 ? 0f : (i * 2 - 3) * 6.5f, i == 0 ? 13.5f : 16f, pz);
                patrol[i].localPosition = at;
                patrol[i].localRotation = Quaternion.Euler(0f, 180f, 0f);
                // Its lamp goes over the two hulls, first one and then the other, and never over you.
                float over = Mathf.Sin(Age * 1.1f + i * 1.9f), on = seen ? Mathf.Clamp01(Mathf.Abs(over) * 4f) : 0f;
                Vector3 from = at + new Vector3(0f, -1.4f, -2f), to = Bend(pz - 16f) - Bend(0f) + new Vector3((over > 0f ? 1f : -1f) * 11.8f, 5f - 7f * Mathf.Abs(over), pz - 16f);
                lamps[i].Show(from, to, to, 0.5f * Mathf.Max(0.02f, on), 0.45f * on, 0.5f * on, 1f);
                if (seen && i == 0 && pz < 34f && !heard) { heard = true; AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.45f); Juice.I.Shake(0.12f); }
            }
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; base.OnDestroy(); }
    }
}
