using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;

namespace StarGyre
{
    /// <summary>Stage 77, FLYWHEEL (RSG-T139): the spokes of one great wheel after another swinging through the lane, quicker towards the rim.</summary>
    public static class FlywheelStage
    {
        const float Down = -Mathf.PI * 0.5f;

        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(77);
            l.Add(new WaveStep(new WaveSpec { Pattern = "1121121121121121", Also = "Flanker", Streams = 2, SpinTurns = 1.7f, EnterTime = 2.5f, FormationSpin = 0.5f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Spokes ahead. They come quicker towards the rim.", 2f));
            l.Add(new HazardStep().Add(0.2f, g => WheelSpokes.Turn(g, 8, 1.7f, 0.95f, Down, 1f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "R11R11R11R11R11", Also = "Tether Homer", Streams = 3, SpinTurns = -1.9f, FormationSpin = -0.5f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 18f }));
            // The next wheel hangs from above and turns the other way.
            l.Add(new TogetherStep(
                new HazardStep().Add(0.6f, g => WheelSpokes.Turn(g, 7, 1.9f, 1.25f, -Down, -1f)),
                new WaveStep(new WaveSpec { Pattern = "1R1R1R1R", Also = "BomberWing", Streams = 2, SpinTurns = 1.5f, HoldZ = 13f, EnterTime = 2.5f, DiveEvery = 3.4f, FireEvery = 99f, TimeLimit = 13f })));
            // The moment: out of the spokes, and nothing turns.
            l.Add(new WaitStep(0.5f));
            l.Add(new SceneStep(g => SafetyLine.Pass(g), 9f));
            StageKit.Breather(l, "Slack water - free points", 1.4f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "1R21R21R21R21R21R2", Also = "Charger Tether Mortar", Streams = 4, SpinTurns = 2.1f, TwoRings = true, FormationSpin = 0.6f, DiveEvery = 1.5f, FireEvery = 1.9f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 21f }));
            l.Add(new BannerStep("", "Two wheels, meshed. Out at the rim.", 1.8f));
            l.Add(new HazardStep().Add(0.2f, g => WheelSpokes.Turn(g, 14, 1.2f, 0.72f, Down, 1f, true)));
            StageKit.BossFight(l, 77, "Pinwheel dreadnought. Nothing has ever stopped it.");
            return l;
        }
    }

    /// <summary>
    /// Stage 77's spokes (RSG-T139): each is a girder from a hub far off to one side of the lane to a rim as far off on the other, and it swings
    /// through as the wheel turns. All in one run turn on the same hub, and the time between them runs down as you near the rim.
    /// </summary>
    public sealed class WheelSpokes : Reach
    {
        const float Far = 44f, Half = 0.95f, Turns = 0.24f;     // how far off the hub is; half a spoke's width; radians a second
        float hub, way;
        bool meshed;
        readonly Dictionary<Row, float> last = new Dictionary<Row, float>();

        /// <summary>So many spokes, the gaps between them running from first to last seconds; hub is the way to the hub from the lane. meshed: every second one is from another wheel across from it.</summary>
        public static WheelSpokes Turn(Game g, int count, float first, float last, float hub, float way, bool meshed = false)
        {
            WheelSpokes w = Begin<WheelSpokes>(g, "Wheel spokes");
            w.hub = hub; w.way = way; w.meshed = meshed;
            for (int i = 0; i < count; i++)
            {
                Row r = w.Add(i == 0 ? 0.1f : Mathf.Lerp(first, last, (i - 1f) / Mathf.Max(1f, count - 2f)), 0, 0f);
                // Where it lies across the lane as it reaches you: to one side, then the other, never twice alike, and sometimes right out at the edge: nowhere on the ring is safe from all of them.
                r.Swing = (i % 2 == 0 ? 1f : -1f) * (1.6f + 6.8f * Mathf.Repeat(0.55f + i * 0.618f, 1f));
            }
            return w;
        }

        protected override float Deep => 1.25f;

        /// <summary>The hub, and the way from it along the spoke, with t seconds to go.</summary>
        void Spoke(Row r, float t, out Vector2 from, out Vector2 along)
        {
            bool other = meshed && r.N % 2 == 1;
            float a = other ? hub + Mathf.PI : hub, turn = other ? -way : way;
            from = Yard.At(a, Far);
            float at = a + Mathf.PI + Mathf.Asin(r.Swing / Far) - turn * Turns * t;
            along = new Vector2(Mathf.Cos(at), Mathf.Sin(at));
        }

        protected override void Build(Row r)
        {
            Color metal = new Color(0.36f, 0.29f, 0.25f);
            Material plate = Skins.Of(Surface.Plate, metal, 4f, 0.07f), pale = Skins.Of(Surface.Plate, new Color(0.5f, 0.44f, 0.38f), 3f, 0.08f), iron = Skins.Of(Surface.Plate, new Color(0.1f, 0.09f, 0.085f), 2.4f, 0.04f);
            // Built along +y from its hub: only the length near the lane is ever seen.
            Transform t = Node(r.T, "Spoke");
            const float a = Far - 26f, b = Far + 26f;
            const int bays = 13;
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "Flange", MeshKit.Box(P(0.36f, b - a, 2f)), plate, P(s * (Half - 0.18f), Far, 0f));
                Bit(t, "Lip", MeshKit.Box(P(0.16f, b - a, 0.4f)), pale, P(s * (Half - 0.1f), Far, -1.05f));
                Bit(t, "Light", MeshKit.Box(P(0.07f, b - a, 0.07f)), Look.Glow(new Color(1f, 0.6f, 0.24f), 1.9f), P(s * (Half - 0.1f), Far, -1.27f));
            }
            Bit(t, "Web", MeshKit.Box(P(1.4f, b - a, 0.3f)), iron, P(0f, Far, 0.35f));
            for (int i = 0; i < bays; i++)
            {
                float y = a + (i + 0.5f) * (b - a) / bays;
                Bit(t, "Lattice", MeshKit.Box(P(0.22f, 4.1f, 0.24f)), pale, P(0f, y, -0.6f), P(0f, 0f, i % 2 == 0 ? 21f : -21f));
                Bit(t, "Gusset", MeshKit.Box(P(1.5f, 0.7f, 0.5f)), plate, P(0f, y + 2f, -0.4f));
                if (i % 3 != r.N % 3) continue;
                Of("VoidWhale_Parts_Box", iron).Fill(1.3f, 1.8f, 1f).Put(t, P(0f, y, 1f));
            }
            Kitbash.Join(t);
            r.Moving.Add(t);
        }

        protected override void Pose(Row r, float t, float dt)
        {
            Spoke(r, t, out Vector2 from, out Vector2 along);
            r.Moving[0].localPosition = from;
            r.Moving[0].localRotation = Quaternion.LookRotation(Vector3.forward, along);
            last.TryGetValue(r, out float was);
            last[r] = t;
            if (was > 0f && t <= 0f) AudioHub.I.Play(Sfx.WallPass, 0.45f, 0.55f + 0.03f * r.N);
        }

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            Spoke(r, t, out Vector2 from, out Vector2 along);
            Vector2 d = p - from;
            return Mathf.Abs(d.x * along.y - d.y * along.x) < Half + hull;
        }
    }

    /// <summary>
    /// Stage 77's moment: the hub. The lane slows almost to nothing beside the end of the great axle, and made fast round a stanchion there is
    /// a ship's safety line, orange, its splices neat, a MERIDIAN tag on it and the loose end hanging out into the still air. Harmless.
    /// </summary>
    public sealed class SafetyLine : StageScene
    {
        const float In = 2.8f, Out = 7.6f;
        const int Links = 26;
        Transform hub, label;
        readonly Transform[] line = new Transform[Links];
        Vector3 cleat;

        public static void Pass(Game g) => Begin<SafetyLine>(g, "Safety line").Raise();

        void Raise()
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.34f, 0.28f, 0.24f), 5f, 0.08f), pale = Skins.Of(Surface.Plate, new Color(0.5f, 0.45f, 0.4f), 3f, 0.08f), iron = Skins.Of(Surface.Plate, new Color(0.11f, 0.1f, 0.095f), 2.6f, 0.05f), rope = Skins.Of(Surface.Plate, new Color(0.86f, 0.3f, 0.07f), 0.5f, 0.24f);
            hub = Node(transform, "Hub");
            // The axle's end, its face toward you: a cap ring, a bolt circle, the oil gallery, and a rail round it for whoever tended it.
            Transform h = Node(hub, "Axle end");
            Bit(h, "Cap", Turned("flywheel cap", 48, -1.2f, 0f, -1.2f, 9.4f, 6f, 9.4f, 6f, 0f), plate);
            Bit(h, "Step", Turned("flywheel step", 48, -1.4f, 0f, -1.4f, 6.2f, -1f, 6.6f, 0.4f, 6.6f, 0.4f, 0f), pale);
            Bit(h, "Boss", Turned("flywheel boss", 40, -2.5f, 0f, -2.5f, 2.2f, -2.2f, 2.6f, -1.2f, 2.6f), plate);
            for (int k = 0; k < 18; k++) Bit(h, "Bolt", Turned("flywheel bolt", 6, -0.7f, 0f, -0.7f, 0.42f, 0f, 0.46f), iron, Forge.Polar(k * Tunnel.TwoPi / 18f, 7.8f, -1.2f));
            for (int k = 0; k < 9; k++) Bit(h, "Rib", MeshKit.Box(P(0.5f, 3.2f, 0.7f)), iron, Forge.Polar(k * Tunnel.TwoPi / 9f, 4.4f, -1.6f), P(0f, 0f, k * 40f - 90f));
            for (int k = 0; k < 14; k++)
            {
                float a = Mathf.PI * (0.62f + 0.76f * k / 13f);
                Bit(h, "Stanchion", MeshKit.Box(P(0.16f, 0.16f, 1.9f)), pale, Forge.Polar(a, 9f, -2f));
                if (k == 13) continue;
                float b = Mathf.PI * (0.62f + 0.76f * (k + 1f) / 13f);
                for (int r = 0; r < 2; r++) Bit(h, "Hand rail", Foundry.Rod($"flywheel rail{k} {r}", 6, 0.07f, 0.07f, Forge.Polar(a, 9f, -2.9f + r * 0.8f), Forge.Polar(b, 9f, -2.9f + r * 0.8f)), pale);
            }
            Kitbash.Join(h);
            // Made fast: turns round one stanchion, crossed and hitched, each a little out of line with the last.
            cleat = Forge.Polar(Mathf.PI * (0.62f + 0.76f * 7f / 13f), 9f, -2.4f);
            var coil = new Vector3[66];
            for (int i = 0; i < coil.Length; i++) { float a = i * 0.62f; coil[i] = cleat + P(Mathf.Cos(a) * (0.26f + 0.03f * Mathf.Sin(i * 1.7f)), Mathf.Sin(a) * 0.26f, -0.42f + 0.8f * i / coil.Length + 0.05f * Mathf.Sin(i * 0.9f)); }
            Bit(hub, "Hitch", Foundry.Rod("safety hitch", 7, 0.1f, 0.1f, coil), rope);
            for (int i = 0; i < Links; i++)
            {
                line[i] = Node(hub, "Line");
                Bit(line[i], "Strand", Turned("safety strand", 7, 0f, 0f, 0f, 0.1f, 1f, 0.1f, 1f, 0f), i % 5 == 4 ? pale : rope);
            }
            label = Node(hub, "Tag");
            Bit(label, "Plate", MeshKit.Box(P(1.9f, 0.62f, 0.06f)), Skins.Of(Surface.Plate, new Color(0.7f, 0.72f, 0.74f), 1.4f, 0.22f), P(0f, -0.6f, 0f));
            Bit(label, "Ring", Turned("safety ring", 12, -0.04f, 0.1f, -0.04f, 0.16f, 0.04f, 0.16f, 0.04f, 0.1f), iron, P(0f, -0.18f, 0f));
            for (int i = 0; i < 8; i++) Bit(label, "Mark", MeshKit.Box(P(i == 4 ? 0.05f : 0.13f, 0.26f, 0.03f)), iron, P(-0.72f + i * 0.205f, -0.6f, -0.04f));
            Step(0f);
        }

        protected override void Step(float dt)
        {
            float z = Age < In ? Mathf.Lerp(165f, 20f, Tunnel.EaseOut(Age / In)) : Age < Out ? 20f - (Age - In) * 0.8f : 16.2f - 22f * (Age - Out) * (Age - Out);
            if (z < -45f) { Destroy(gameObject); return; }
            float still = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Age - 1.6f) / 1.4f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Out + 0.6f - Age) / 1.2f));
            if (Railscape.I != null) Railscape.I.SpeedScale = Mathf.Lerp(1f, 0.16f, still);
            hub.localPosition = Bend(z) - Bend(0f) + new Vector3(20f, -0.5f, z);
            hub.localRotation = Quaternion.Euler(0f, 20f, 0f);
            // The loose end lies on the air: long slow bends that never come to anything.
            Vector3 at = cleat + P(-0.3f, 0f, -0.3f);
            for (int i = 0; i < Links; i++)
            {
                float u = i / (float)Links;
                Vector3 way = P(-0.62f + 0.5f * u, 0.34f * Mathf.Sin(u * 5f - Age * 0.5f) - 0.3f, -0.45f + 0.5f * Mathf.Sin(u * 3.4f + Age * 0.35f)).normalized * 0.36f;
                line[i].localPosition = at;
                line[i].localRotation = Quaternion.LookRotation(way);
                line[i].localScale = new Vector3(1f, 1f, way.magnitude * 1.08f);
                at += way;
                if (i == 7) { label.localPosition = at; label.localRotation = Quaternion.Euler(4f * Mathf.Sin(Age * 0.7f), -18f + 6f * Mathf.Sin(Age * 0.5f), 5f * Mathf.Sin(Age * 0.9f)); }
            }
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; base.OnDestroy(); }
    }
}
