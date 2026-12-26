using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Stage 63, HOLDING PATTERN (RSG-T136), called from Act07A: what flies among the held ships, the lanes they go round in, and the freighter that gives up hers.</summary>
    public static class HoldingLanes
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(63);
            // Six lanes round the ring: how fast each one's ships come, and then a place for each ship in the queue, x where there is one.
            // Every set was flown through offline from every place on the ring at well under the ship's own speed; change one, and do that again.
            HazardStep Held(float delay, float every, float drift, params string[] lanes) => new HazardStep().Add(delay, g => HeldTraffic.Create(g, every, drift, lanes));

            l.Add(new WaveStep(new WaveSpec { Pattern = "3N33N33N3", Also = "Tether", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Every lane keeps its own speed - match one, then cross", 2.4f));
            l.Add(Held(0.1f, 1.25f, 0.14f, "24 x-xxx--", "30 -x--x--", "24 -x--xx-", "30 xx-x--x", "24 -xx--xx", "30 -xxxx-x"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "NN3NN3NN3", Also = "Tether Decoy", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = -0.35f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 17f }));
            l.Add(Held(0.3f, 1.1f, -0.18f, "22 --xxx-x--", "32 x-x-x-xxx", "26 x-xx-xxxx", "38 x-x-xx-xx", "24 --x--x--x", "30 -x-x-x-x-"));
            // The moment: somebody gives up her place.
            l.Add(new SceneStep(g => Ardent.Create(g), 9.5f));
            StageKit.Breather(l, "Her lane is open - free points", 1.6f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "3N33N33N33N33N3", Also = "Tether Carrier", Streams = 3, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.4f, DiveEvery = 1.7f, FireEvery = 2.1f, ShotSpeed = 18f, TimeLimit = 20f }));
            l.Add(new BannerStep("", "The inner lanes. Nobody here has moved up in years.", 2f));
            l.Add(Held(0.1f, 1f, 0.22f, "24 xx--xx--x--x", "36 x-x--xx--xx-", "28 -xxx-x-xxxxx", "40 xx-x-x-x-xxx", "26 xxxx-xxxx-xx", "34 x-xxx-x--xxx"));
            StageKit.BossFight(l, 63, "Cordon tether ship. That line runs right down the middle");
            return l;
        }
    }

    /// <summary>
    /// Stage 63's own hazard: held ships in six lanes that are the ring itself, the whole of it going slowly round. Each lane comes at its own speed,
    /// so the gaps in one slide past the gaps in the next. They are ships, and as solid as they look.
    /// </summary>
    public sealed class HeldTraffic : Hazard
    {
        const float From = 150f, Long = 13f, Wide = 2.3f;        // where they come out of the haze; a hull from end to end, and the most it may be across, halved
        static readonly string[] Family = { "ForceBadger", "CosmicShark", "ProtonLegacy", "MeteorMantis", "StriderOx", "AstroEagle" };
        sealed class Held { public int Lane, N; public float At, Speed; public Transform T; public bool Gone; }
        readonly List<Held> ships = new List<Held>();
        float age, drift, from;

        public static HeldTraffic Create(Game g, float every, float drift, string[] lanes)
        {
            var go = new GameObject("Held Traffic");
            go.transform.SetParent(g.HazardRoot, false);
            var h = go.AddComponent<HeldTraffic>();
            h.drift = drift;
            float slowest = float.MaxValue;
            foreach (string lane in lanes) slowest = Mathf.Min(slowest, int.Parse(lane.Split(' ')[0]));
            float lead = From / slowest;
            h.from = g.Player.Angle - drift * lead;
            for (int k = 0; k < lanes.Length; k++)
            {
                string[] w = lanes[k].Split(' ');
                for (int i = 0; i < w[1].Length; i++)
                    if (w[1][i] == 'x') h.ships.Add(new Held { Lane = k, N = h.ships.Count, Speed = int.Parse(w[0]), At = lead + (i + 0.5f) * every });
            }
            return h;
        }

        float Angle(Held s, float when) => from + s.Lane * Tunnel.TwoPi / 6f + drift * when;

        public override void Tick(float dt, Game game)
        {
            age += dt;
            bool any = false;
            foreach (Held s in ships)
            {
                if (s.Gone) continue;
                any = true;
                float z = s.Speed * (s.At - age);
                if (z > From) continue;
                if (s.T == null) Build(s);
                if (z < -30f) { s.Gone = true; Destroy(s.T.gameObject); continue; }
                Brine.OnRail(s.T, z, Long * 0.5f);
                float a = Angle(s, age);
                Transform hull = s.T.GetChild(0);
                hull.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Tunnel.RingRadius;
                hull.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f + 3f * Mathf.Sin(age * 0.7f + s.N));
            }
            if (!any) Remove();
        }

        /// <summary>Whatever the hull, it is made to fill its lane and no more.</summary>
        void Build(Held s)
        {
            s.T = Smith.Node(transform, "Lane " + s.Lane);
            Transform t = Smith.Node(s.T, "Held ship"), ship = Fleet.Make(t, Family[(s.Lane + s.N) % Family.Length], s.N * 5 + s.Lane, s.N % 4 == 1 ? Livery.Blue : s.N % 7 == 3 ? Livery.Red : Livery.Grey, Long, 1.3f);
            if (ship == null)
            {
                Material plate = Skins.Of(Surface.Plate, new Color(0.3f, 0.32f, 0.35f), 3f, 0.07f);
                MeshKit.Child(t, "Hull", Foundry.Hull("held hull", new Foundry.Rib(-6.5f, 2.4f, 2f, 0.5f), new Foundry.Rib(-5f, 4.2f, 3.4f, 0.8f), new Foundry.Rib(3.5f, 3.8f, 3f, 0.8f), new Foundry.Rib(6.5f, 1.4f, 1.2f, 0.3f)), plate, Vector3.zero, Vector3.zero);
                return;
            }
            Bounds b = default;
            bool first = true;
            foreach (MeshFilter f in ship.GetComponentsInChildren<MeshFilter>())
                for (int i = 0; i < 8; i++)
                {
                    Bounds m = f.sharedMesh.bounds;
                    Vector3 p = t.InverseTransformPoint(f.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            ship.localScale = new Vector3(2f * Wide / Mathf.Max(0.1f, b.size.x), Mathf.Min(2f * Wide / Mathf.Max(0.1f, b.size.y), 1.4f), Long / Mathf.Max(0.1f, b.size.z));
            for (int k = -1; k <= 1; k += 2) Signals.Tint(Signals.Light(t, "Riding lamp", Look.HaloCard, new Vector3(k * Wide * 0.8f, 0.3f, -Long * 0.5f), 1.3f), new Color(1f, 0.66f, 0.26f) * 0.8f);
        }

        /// <summary>Is a ship here in the way of one of them at some time between these two?</summary>
        bool Blocked(float angle, float t0, float t1)
        {
            const float half = 0.49f;
            foreach (Held s in ships)
            {
                if (s.Gone) continue;
                float by = (Long * 0.5f + 1.7f) / s.Speed;
                if (s.At + by < t0 || s.At - by > t1) continue;
                float when = Mathf.Clamp(s.At, t0, t1);
                if (Mathf.Abs(Tunnel.Delta(Angle(s, when), angle)) < half) return true;
            }
            return false;
        }

        public override bool Threatens(float angle, float within) => Blocked(angle, age, age + within);

        /// <summary>The nearest place that stays open a while and can be got to before anything shuts the way.</summary>
        public override float LaneAt(float angle)
        {
            if (!Blocked(angle, age, age + 1.1f)) return float.NaN;
            float best = float.MaxValue, at = float.NaN;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 1; i <= 30; i++)
                {
                    float off = i * 0.1f, there = angle + side * off, t = age + off / 3.6f;
                    if (Blocked(there, t - 0.04f, t + 0.04f)) break;
                    if (Blocked(there, t, t + 0.9f)) continue;
                    if (off < best) { best = off; at = Tunnel.Wrap(there); }
                    break;
                }
            return at;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (Held s in ships)
            {
                if (s.Gone || s.T == null) continue;
                float near = s.Speed * (s.At - age) - Long * 0.5f;
                if (near > z || near + Long < prevZ || near + Long < 2f || Mathf.Abs(Tunnel.Delta(Angle(s, age), angle)) > Wide / Tunnel.RingRadius) continue;
                Effects.I.Sparks(b, new Color(0.8f, 0.86f, 1f), 2);
                return true;
            }
            return false;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// The moment of stage 63: the freighter ARDENT, one of a line of three over the lane. She shows her lamps twice, shuts her engines down, and
    /// lets herself drop out of the line, and the place she had is empty.
    /// </summary>
    public sealed class Ardent : StageScene
    {
        const float Up = 3.2f, Cut = 4.4f, Off = 5.2f, End = 9.4f, Line = 20f;
        readonly Transform[] ship = new Transform[3];
        readonly MeshRenderer[] burn = new MeshRenderer[6], lamp = new MeshRenderer[2];
        float side;
        bool said, went;

        public static void Create(Game g)
        {
            var s = Begin<Ardent>(g, "Ardent");
            s.side = Mathf.Cos(g.Player.Angle) >= 0f ? 1f : -1f;
            string[] kind = { "CosmicShark", "ForceBadger", "ProtonLegacy" };
            Material plate = Skins.Of(Surface.Plate, new Color(0.3f, 0.32f, 0.35f), 3f, 0.07f);
            for (int i = 0; i < 3; i++)
            {
                Transform t = s.ship[i] = Smith.Node(s.transform, i == 1 ? "Ardent" : "In line");
                if (Fleet.Make(t, kind[i], 4 + i, i == 1 ? Livery.Red : Livery.Grey, i == 1 ? 27f : 22f, 1.2f) == null)
                    MeshKit.Child(t, "Hull", Foundry.Hull("ardent hull", new Foundry.Rib(-13f, 5f, 4f, 1f), new Foundry.Rib(-9f, 8f, 6f, 1.6f), new Foundry.Rib(8f, 7f, 5f, 1.4f), new Foundry.Rib(13f, 2.4f, 2f, 0.5f)), plate, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 2; k++) s.burn[i * 2 + k] = Signals.Light(t, "Engine", Look.HaloCard, new Vector3(k * 4f - 2f, 0f, i == 1 ? -14f : -11.5f), 6f);
            }
            for (int k = 0; k < 2; k++) s.lamp[k] = Signals.Light(s.ship[1], "Lamp", Look.HaloCard, new Vector3(k * 9f - 4.5f, -2.5f, 8f - k * 16f), 5f);
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            if (Age > End) { Destroy(gameObject); return; }
            float near = Mathf.Lerp(150f, 34f, Tunnel.EaseOut(Age / Up)), gone = Mathf.Max(0f, Age - Off), lit = 1f - Tunnel.EaseInOut((Age - Cut) / 0.7f);
            var at = new Vector3(side * Line * 0.62f, Line * 0.78f, 0f);
            for (int i = 0; i < 3; i++)
            {
                // The line goes on ahead of her at the end. She does not.
                float z = near + (i - 1) * 36f + (i == 1 ? 0f : 26f * Mathf.Max(0f, Age - Off - 1f) * Mathf.Max(0f, Age - Off - 1f) * 0.5f);
                Vector3 p = Bend(z) + at + Vector3.forward * z + new Vector3(0f, 0.4f * Mathf.Sin(Age * 0.8f + i), 0f);
                if (i == 1) p += new Vector3(side * 2.2f * gone * gone, -0.5f * gone * gone, -5f * gone * gone);
                ship[i].localPosition = p;
                ship[i].localRotation = i == 1 ? Quaternion.Euler(3f * gone, side * 5f * gone, -side * 11f * gone) : Quaternion.identity;
                for (int k = 0; k < 2; k++) Signals.Tint(burn[i * 2 + k], new Color(0.62f, 0.8f, 1f) * (1.1f * (i == 1 ? lit : 1f) * (0.9f + 0.1f * Mathf.Sin(Age * 23f + k + i))));
            }
            // Twice, before she goes.
            float t = Age - Up, blink = (t > 0f && t < 0.35f) || (t > 0.65f && t < 1f) ? 1f : 0.12f * lit;
            for (int k = 0; k < 2; k++) Signals.Tint(lamp[k], new Color(1f, 0.84f, 0.56f) * (1.8f * blink));
            if (!said && Age > Cut) { said = true; AudioHub.I.Play(Sfx.Roll, 0.6f, 0.4f); }
            if (!went && Age > Off + 0.4f) { went = true; AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.4f); }
        }
    }
}
