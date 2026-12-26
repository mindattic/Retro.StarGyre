using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>Stage 73, THE GOVERNOR (RSG-T138), called from Act08A: what flies in the hall, the arms that go by how fast you circle, and the breath it holds.</summary>
    public static class GovernorHall
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(73);
            // A word to a governor, a hanger to each part of it: which way it comes in from, in degrees, and how wide it is.
            HazardStep Hung(float delay, float every, float rate, string rows) => new HazardStep().Add(delay, g => FlyGovernors.Create(g, every, rate, rows.Split(' ')));

            l.Add(new WaveStep(new WaveSpec { Pattern = "KWKWKWKW", Also = "Sniper", Streams = 2, SpinTurns = 1.3f, EnterTime = 2.7f, FormationSpin = 0.25f, DiveEvery = 2.3f, FireEvery = 2.7f, ShotSpeed = 16f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Fly fast and the arms swing out - ease off and they drop", 2.6f));
            l.Add(Hung(0.1f, 2f, 1f, "90:3 60:4 130:4 200:5 250:4"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "W7W7W7W7W7", Also = "Phalanx Splitter", Streams = 2, SpinTurns = -1.4f, EnterTime = 2.6f, FormationSpin = -0.3f, DiveEvery = 2.1f, FireEvery = 2.5f, ShotSpeed = 16.5f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Two hangers now - set off early, go slowly", 2f));
            l.Add(Hung(0.1f, 1.85f, 1.25f, "90:4/270:4 45:4/225:4 0:5/180:5 60:5/180:4 110:5/290:5 20:6"));
            // The moment: all of it stops.
            l.Add(new SceneStep(g => HeldBreath.Create(g), 8.5f));
            StageKit.Breather(l, "Running again - free points", 1.4f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "KW7KW7KW7KW7", Also = "Phalanx Sniper Flanker", Streams = 3, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.35f, DiveEvery = 1.8f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 20f }));
            l.Add(new BannerStep("", "They're set to a finer limit in here", 1.8f));
            l.Add(Hung(0.1f, 1.7f, 1.6f, "270:5/90:5 300:5/120:5 0:6/150:5 30:5/210:5 90:7 60:5/180:5/300:5 0:5/120:5/240:5 270:7"));
            StageKit.BossFight(l, 73, "Speed exceeds limit. Correcting");
            return l;
        }
    }

    /// <summary>
    /// How fast the pilot has been going round lately, 0 to 1, and how far out that swings anything that goes by it. A step to one side is
    /// nothing; a run of a third of the ring is where it begins to tell.
    /// </summary>
    public struct FlyRate
    {
        const float Top = 4.6f;             // what the ship does flat out, radians a second
        const float Slow = 2.2f;            // how quickly it is noticed, and forgotten, by the second
        float last, at;
        bool seen;

        public void Tick(float dt, PlayerShip ship)
        {
            if (dt <= 0f) return;
            float moved = seen && ship.Alive && !ship.Rolling ? Mathf.Abs(Tunnel.Delta(last, ship.Angle)) : 0f;
            if (moved > 0.5f) moved = 0f;       // carried, not flown
            seen = ship.Alive;
            last = ship.Angle;
            at = Mathf.Lerp(at, Mathf.Clamp01(moved / dt / Top), 1f - Mathf.Exp(-dt * Slow));
        }

        /// <summary>From where it hangs out to the ring.</summary>
        public float Out(float hung) => Mathf.Lerp(hung, Tunnel.RingRadius, Tunnel.EaseInOut((at - 0.32f) / 0.46f));
    }

    /// <summary>
    /// Stage 73's own hazard: governors hung in the middle of the lane on iron hangers, three weights turning about each. The weights swing out by
    /// how fast you are circling: flat out they are on the ring, and slowly they hang in by the shaft and trail behind it. The hangers do not move.
    /// </summary>
    public sealed class FlyGovernors : Works9
    {
        sealed class Set { public Vector2[] Hangers; public Transform[] Arms = new Transform[3]; public Transform Head, Collar; public float From; }
        const float Hung = 4.1f, Pin = 0.8f, Bone = 7.8f, Ball = 1.1f;     // how far out a weight hangs; where its arm is pinned, how long that is, how big the weight
        const float Head = -3f, Strut = -4.2f;                             // where the pins and the hanger are, against where a weight crosses the ring
        float rate, turned;
        FlyRate pilot;
        Skeleton.Spring swing;

        protected override float Deep => 6.4f;
        protected override float Long => 6f;

        public static FlyGovernors Create(Game g, float every, float rate, string[] rows)
        {
            var d = Begin<FlyGovernors>(g, "Fly Governors");
            d.rate = rate;
            d.swing.At = Hung;
            d.Lay(every, rows.Length, i => new Set
            {
                Hangers = Array.ConvertAll(rows[i].Split('/'), one => { string[] w = one.Split(':'); return new Vector2(int.Parse(w[0]) * Mathf.Deg2Rad, int.Parse(w[1])); }),
                From = i * 2.4f
            });
            foreach (string s in new[] { "shaft", "hanger", "arm", "collar" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        public override void Tick(float dt, Game game)
        {
            pilot.Tick(dt, game.Player);
            swing.Tick(pilot.Out(Hung), 1.5f, 0.85f, dt);
            turned += rate * dt;
            base.Tick(dt, game);
        }

        /// <summary>A hanger runs out along +x and is one across; an arm runs back along +z from its pin to its weight.</summary>
        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material brass = Skins.Of(Surface.Plate, new Color(0.5f, 0.36f, 0.17f), 2f, 0.08f), iron = Skins.Of(Surface.Plate, new Color(0.16f, 0.15f, 0.15f), 2.4f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.45f, 0.47f, 0.5f), 1.6f, 0.07f);
            Vector2 V(float z, float r) => new Vector2(z, r);
            if (key == "shaft")
            {
                MeshKit.Child(t, "Shaft", Foundry.Lathe("fly shaft", 16, V(-5.6f, 0f), V(-5.3f, 0.3f), V(-5f, 0.5f), V(-4.9f, 0.9f), V(-3.6f, 0.9f), V(-3.5f, 0.42f), V(5f, 0.42f), V(5.05f, 0.62f), V(5.5f, 0.62f), V(5.9f, 0f)), steel, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 8; k++) MeshKit.Child(t, "Bolt", Foundry.Lathe("fly bolt", 6, V(-0.1f, 0f), V(-0.1f, 0.1f), V(0.06f, 0.1f), V(0.06f, 0f)), iron, Quaternion.Euler(0f, 0f, k * 45f) * new Vector3(0f, 0.7f, -4.96f), Vector3.zero);
            }
            else if (key == "hanger")
            {
                // A plate girder, from the bearing right out into the wall: a web between two flanges, stiffened across.
                MeshKit.Child(t, "Web", MeshKit.Box(new Vector3(29f, 0.92f, 0.3f)), iron, new Vector3(15.3f, 0f, Strut), Vector3.zero);
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(t, "Flange", MeshKit.Box(new Vector3(29f, 0.08f, 1f)), brass, new Vector3(15.3f, s * 0.46f, Strut), Vector3.zero);
                for (int k = 0; k < 10; k++) MeshKit.Child(t, "Stiffener", MeshKit.Box(new Vector3(0.16f, 0.88f, 0.8f)), k % 2 == 0 ? steel : iron, new Vector3(2.2f + k * 2f, 0f, Strut), Vector3.zero);
                MeshKit.Child(t, "Knee", Foundry.Hull("fly knee", new Foundry.Rib(0.5f, 1.3f, 0.6f, 0.16f), new Foundry.Rib(2.2f, 1.02f, 0.4f, 0.1f)), brass, new Vector3(0f, 0f, Strut), new Vector3(0f, 90f, 90f));
            }
            else if (key == "arm")
            {
                MeshKit.Child(t, "Pin", Foundry.Lathe("fly pin", 10, V(-0.4f, 0f), V(-0.4f, 0.2f), V(0.4f, 0.2f), V(0.4f, 0f)), steel, Vector3.zero, new Vector3(90f, 0f, 0f));
                MeshKit.Child(t, "Bar", Foundry.Hull("fly bar", new Foundry.Rib(0f, 0.24f, 0.4f, 0.07f), new Foundry.Rib(3f, 0.3f, 0.46f, 0.08f), new Foundry.Rib(Bone - 0.8f, 0.2f, 0.3f, 0.06f)), brass, Vector3.zero, Vector3.zero);
                Kitbash.Of("Bridge_TurretLock").Coat(steel).Fill(0.5f, 0.5f, 0.6f).Put(t, new Vector3(0f, 0.1f, 2.6f));
                // The weight: cast, belted, with a cap bolted on at either end.
                MeshKit.Child(t, "Weight", Foundry.Lathe("fly weight", 20, V(-1.1f, 0f), V(-1.1f, 0.4f), V(-0.86f, 0.44f), V(-0.8f, 0.66f), V(-0.5f, 0.94f), V(-0.2f, Ball), V(0.2f, Ball), V(0.5f, 0.94f), V(0.8f, 0.66f), V(0.86f, 0.44f), V(1.1f, 0.4f), V(1.1f, 0f)), iron, new Vector3(0f, 0f, Bone), Vector3.zero);
                MeshKit.Child(t, "Belt", Foundry.Lathe("fly belt", 20, V(-0.14f, 1f), V(-0.12f, Ball + 0.05f), V(0.12f, Ball + 0.05f), V(0.14f, 1f)), brass, new Vector3(0f, 0f, Bone), Vector3.zero);
            }
            else
            {
                MeshKit.Child(t, "Collar", Foundry.Lathe("fly collar", 16, V(-0.5f, 0.42f), V(-0.5f, 0.8f), V(-0.2f, 0.66f), V(0.2f, 0.66f), V(0.5f, 0.8f), V(0.5f, 0.42f)), brass, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 3; k++) MeshKit.Child(t, "Lug", MeshKit.Box(new Vector3(0.3f, 0.34f, 0.4f)), steel, Quaternion.Euler(0f, 0f, k * 120f) * new Vector3(0.8f, 0f, 0f), new Vector3(0f, 0f, k * 120f));
            }
        });

        protected override void Build(Row r)
        {
            var s = (Set)r.Own;
            Part("shaft", r.T);
            foreach (Vector2 h in s.Hangers)
            {
                Transform t = Part("hanger", r.T);
                t.localRotation = Quaternion.Euler(0f, 0f, h.x * Mathf.Rad2Deg);
                t.localScale = new Vector3(1f, h.y, 1f);
            }
            s.Head = Smith.Node(r.T, "Head");
            s.Collar = Part("collar", s.Head);
            for (int i = 0; i < 3; i++) s.Arms[i] = Part("arm", s.Head);
        }

        float Lean => Mathf.Asin(Mathf.Clamp01((swing.At - Pin) / Bone));

        protected override void Pose(Row r, float z, float t, float dt)
        {
            var s = (Set)r.Own;
            s.Head.localRotation = Quaternion.Euler(0f, 0f, (turned + s.From) * Mathf.Rad2Deg);
            for (int i = 0; i < 3; i++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, i * 120f);
                s.Arms[i].localPosition = q * new Vector3(Pin, 0f, 0f) + Vector3.forward * Head;
                s.Arms[i].localRotation = q * Quaternion.Euler(0f, Lean * Mathf.Rad2Deg, 0f);
            }
            s.Collar.localPosition = new Vector3(0f, 0f, 3.6f - 3.2f * Mathf.InverseLerp(Hung, Tunnel.RingRadius, swing.At));
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later) => Meets(r, p, Clear(hull), later, later > 0f ? float.NaN : r.S - Flown);

        /// <summary>z: how far off the row is, when only what is level with the ship counts; NaN for any of it.</summary>
        bool Meets(Row r, Vector2 p, float clear, float later, float z)
        {
            var s = (Set)r.Own;
            if (float.IsNaN(z) || Mathf.Abs(z + Strut) < 1.9f)
                foreach (Vector2 h in s.Hangers)
                {
                    Vector2 q = Lastlight.Turned(p, -h.x);
                    if (q.x > 0f && Mathf.Abs(q.y) < h.y * 0.5f + clear) return true;
                }
            if (swing.At + Ball + clear < Tunnel.RingRadius) return false;
            if (!float.IsNaN(z) && Mathf.Abs(z + Head + Bone * Mathf.Cos(Lean)) > Ball + 1.4f) return false;
            for (int i = 0; i < 3; i++)
            {
                float a = turned + rate * later + s.From + i * Tunnel.TwoPi / 3f;
                if ((p - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * swing.At).sqrMagnitude < (Ball + clear) * (Ball + clear)) return true;
            }
            return false;
        }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game) => Meets(r, p, 0.05f, 0f, float.NaN);
    }

    /// <summary>The moment of stage 73: the whole hall stops, and a lamp somewhere up ahead turns on you and looks. Then it goes on as it was.</summary>
    public sealed class HeldBreath : StageScene
    {
        const float Stop = 1f, Held = 2.2f, Go = 5.6f;
        SoftBeam lamp;
        Vector3 on;
        int said;

        public static void Create(Game g)
        {
            var s = Begin<HeldBreath>(g, "Held Breath");
            s.lamp = new SoftBeam(s.transform, new Color(1f, 0.78f, 0.45f), 0);
            s.on = new Vector3(0f, -14f, 30f);
            s.Step(0f);
        }

        protected override void Step(float dt)
        {
            if (Age > Go + 2.6f) { Destroy(gameObject); return; }
            float still = Tunnel.EaseInOut((Age - Stop) / (Held - Stop)) * (1f - Tunnel.EaseInOut((Age - Go) / 1.8f));
            if (Railscape.I != null) Railscape.I.SpeedScale = 1f - still;
            if (said == 0 && Age > Stop) { said = 1; AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.35f); }
            if (said == 1 && Age > Held) { said = 2; AudioHub.I.Play(Sfx.Hit, 0.6f, 0.35f); Juice.I.Shake(0.12f); }
            if (said == 2 && Age > Go) { said = 3; AudioHub.I.Play(Sfx.Boom, 0.6f, 0.4f); Juice.I.Shake(0.2f); }
            // It comes round to you slowly, and rests there.
            float look = Mathf.Clamp01((Age - Held - 0.3f) / 0.4f) * Mathf.Clamp01((Go - 0.2f - Age) / 0.4f);
            on = Vector3.Lerp(on, G.Player.Position, 1f - Mathf.Exp(-dt * (Age > Held + 0.6f ? 2.6f : 0f)));
            lamp.Show(Bend(86f) + new Vector3(0f, 9f, 86f), on, on, look > 0f ? 0.5f : 0.001f, 0.22f * look, 0.7f * look, 1f);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; base.OnDestroy(); }
    }
}
