using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;

namespace StarGyre
{
    /// <summary>Stage 61, CHECKPOINT (RSG-T136): the first line of the Cordon. Barrier after barrier comes down across the lane, each a moment after its light turns amber.</summary>
    public static class CheckpointStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(61);
            l.Add(new WaveStep(new WaveSpec { Pattern = "4T44T44T44T4", Also = "Strafer", Streams = 2, SpinTurns = 1f, EnterTime = 2.7f, FormationSpin = 0.2f, DiveEvery = 2f, FireEvery = 2.1f, ShotSpeed = 15f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Amber light, then the barrier drops", 2f));
            l.Add(new HazardStep().Add(0.2f, g => BarrierLine.Come(g, "SSXSP", 1.7f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "G44G44G44G44G44", Also = "ShieldBearer Homer", Streams = 2, SpinTurns = -1.4f, FormationSpin = -0.3f, DiveEvery = 1.9f, FireEvery = 2f, ShotSpeed = 16f, TimeLimit = 18f }));
            l.Add(new TogetherStep(
                new HazardStep().Add(0.6f, g => BarrierLine.Come(g, "XSPS", 2.4f)),
                new WaveStep(new WaveSpec { Pattern = "G4G4G4G4", Also = "NetCaster", Streams = 2, SpinTurns = 1.2f, HoldZ = 13f, EnterTime = 2.7f, DiveEvery = 3.8f, FireEvery = 99f, TimeLimit = 13f })));
            // The moment: the line opens for one of their own.
            l.Add(new WaitStep(0.6f));
            l.Add(new SceneStep(g => CommandCutter.Pass(g), 9f));
            StageKit.Breather(l, "In his wake - free points", 1.3f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "4GT4GT4GT4GT4GT4GT", Also = "Strafer Lancer ShieldBearer", Streams = 3, SpinTurns = 1.6f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 1.5f, FireEvery = 1.6f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 21f }));
            l.Add(new BannerStep("", "They are closing every gate", 1.8f));
            l.Add(new HazardStep().Add(0.2f, g => BarrierLine.Come(g, "SXPSXSPXPS", 1.05f)));
            StageKit.BossFight(l, 61, "Blockade monitor. It means to shut the lane.");
            return l;
        }
    }

    /// <summary>
    /// Stage 61's barriers (RSG-T136), a gate to each, their arms up and their lights red. A little over a second before a gate reaches you its
    /// light goes amber; then its arms come down: S one broad arm to one side of the middle, X two crossed, P two side by side with a slot between.
    /// </summary>
    public sealed class BarrierLine : Reach
    {
        const float Post = 12.6f, Long = 25.4f, Up = 82f, Amber = 1.5f, Drop = 1.05f, Fall = 0.5f;
        readonly Dictionary<Row, Transform[]> lamps = new Dictionary<Row, Transform[]>();

        public static BarrierLine Come(Game g, string gates, float apart)
        {
            BarrierLine b = Begin<BarrierLine>(g, "Barrier line");
            float at = Random.value * Tunnel.TwoPi;
            for (int i = 0; i < gates.Length; i++) { b.Add(i == 0 ? 0.1f : apart, gates[i], at); at += 1.15f + 0.7f * (i % 3); }
            return b;
        }

        protected override float Deep => 0.9f;

        /// <summary>The arms of a gate: how far off the middle each lies, half how wide, how it slants, and which end it hangs from.</summary>
        static Vector4[] Arms(int kind) => kind == 'S' ? new[] { new Vector4(2.6f, 2.3f, 0f, -1f) }
            : kind == 'X' ? new[] { new Vector4(0f, 1.15f, 32f, -1f), new Vector4(0f, 1.15f, -32f, 1f) }
            : new[] { new Vector4(5.3f, 3f, 0f, -1f), new Vector4(-5.3f, 3f, 0f, 1f) };

        /// <summary>1 standing up, 0 down: it falls faster and faster, and bounces once on its cradle.</summary>
        static float Raised(float t)
        {
            float u = Mathf.Clamp01((Drop - t) / Fall), after = Mathf.Max(0f, Drop - Fall - t);
            return 1f - u * u + (after > 0f && after < 0.24f ? 0.045f * Mathf.Sin(after / 0.24f * Mathf.PI) : 0f);
        }

        /// <summary>Its pivot, and the way along it, in the gate's own plane.</summary>
        static void Lie(Vector4 a, float raised, out Vector2 pivot, out float degrees)
        {
            float slant = a.z * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Cos(slant), Mathf.Sin(slant)) * -a.w;
            pivot = along * -Post + new Vector2(-Mathf.Sin(slant), Mathf.Cos(slant)) * a.x;
            // Up is away from the middle, on its own side.
            float up = a.x != 0f ? Mathf.Sign(a.x) * -a.w : -a.w;
            degrees = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg + up * Up * raised;
        }

        protected override void Build(Row r)
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.36f, 0.33f, 0.3f), 3f, 0.07f), dark = Skins.Of(Surface.Plate, new Color(0.12f, 0.115f, 0.11f), 2.6f, 0.05f), steel = Skins.Of(Surface.Plate, new Color(0.54f, 0.52f, 0.5f), 2f, 0.09f);
            Transform g = Node(r.T, "Gate", Vector3.zero, P(0f, 0f, r.At * Mathf.Rad2Deg));
            Transform f = Node(g, "Frame");
            Vector4[] arms = Arms(r.Kind);
            foreach (Vector4 a in arms)
            {
                Lie(a, 0f, out Vector2 pivot, out float degrees);
                var turn = P(0f, 0f, degrees);
                // The housing it hangs in, and across the lane the cradle that catches it.
                Bit(f, "Housing", MeshKit.Box(P(4.6f, a.y * 2f + 2f, 3.4f)), plate, (Vector3)pivot + Quaternion.Euler(turn) * P(-1.9f, 0f, 0.4f), turn);
                Bit(f, "Drum", Turned("barrier drum", 20, -2f, 0f, -2f, 0.9f, -1.7f, 1.3f, 1.7f, 1.3f), steel, pivot);
                Bit(f, "Cradle", MeshKit.Box(P(1.8f, a.y * 2f + 1.6f, 2.6f)), dark, (Vector3)pivot + Quaternion.Euler(turn) * P(Long + 0.9f, 0f, 0.9f), turn);
                Bit(f, "Buffer", MeshKit.Box(P(1.2f, a.y * 2f + 1f, 0.4f)), steel, (Vector3)pivot + Quaternion.Euler(turn) * P(Long + 0.4f, 0f, -0.5f), turn);
            }
            Kitbash.Join(f);
            // Its lights, on every housing: red, and amber.
            var two = new Transform[2];
            for (int c = 0; c < 2; c++)
            {
                two[c] = Node(g, c == 0 ? "Red" : "Amber");
                Material glow = Look.Glow(c == 0 ? new Color(1f, 0.12f, 0.07f) : new Color(1f, 0.6f, 0.1f), c == 0 ? 2f : 3f);
                foreach (Vector4 a in arms)
                {
                    Lie(a, 0f, out Vector2 pivot, out float degrees);
                    for (int s = -1; s <= 1; s += 2) Bit(two[c], "Light", MeshKit.Box(P(2.6f, 0.45f, 0.2f)), glow, (Vector3)pivot + Quaternion.Euler(0f, 0f, degrees) * P(-1.6f, s * (a.y + 0.5f), -1.4f), P(0f, 0f, degrees));
                    if (c == 1) for (int k = 1; k < 9; k++) Bit(two[c], "Chaser", MeshKit.Box(P(1.1f, 0.2f, 0.12f)), glow, (Vector3)pivot + Quaternion.Euler(0f, 0f, degrees) * P(Long + 0.9f, (k - 4.5f) * a.y * 0.24f, -0.55f), P(0f, 0f, degrees));
                }
                Kitbash.Join(two[c]);
            }
            lamps[r] = two;
            foreach (Vector4 a in arms) r.Moving.Add(ArmOf(g, a.y));
        }

        /// <summary>A barrier arm along +x from its hinge: an armoured box beam in lapped lengths, banded, with a rail of lights.</summary>
        public static Transform ArmOf(Transform on, float half)
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.44f, 0.41f, 0.38f), 2.6f, 0.08f), dark = Skins.Of(Surface.Plate, new Color(0.12f, 0.115f, 0.11f), 2.6f, 0.05f), band = Skins.Of(Surface.Plate, new Color(0.64f, 0.42f, 0.07f), 2.4f, 0.09f), red = Look.Glow(new Color(1f, 0.2f, 0.1f), 1.7f);
            Transform t = Node(on, "Arm");
            const int n = 7;
            for (int k = 0; k < n; k++)
            {
                float w = Long / n, x = (k + 0.5f) * w;
                Bit(t, "Length", Foundry.Hull("barrier length" + half, Rib(-0.75f, w - 0.7f, half * 2f - 0.7f, 0.3f), Rib(-0.45f, w + 0.06f, half * 2f, 0.4f), Rib(0.6f, w + 0.06f, half * 2f, 0.4f)), k % 2 == 0 ? plate : band, P(x, 0f, 0f));
                Bit(t, "Panel", MeshKit.Box(P(w - 1.3f, half * 0.9f, 0.16f)), dark, P(x, 0f, -0.8f));
                Bit(t, "Stud", Turned("barrier stud", 6, -0.95f, 0f, -0.95f, 0.16f, -0.6f, 0.2f), dark, P(k * w + 0.25f, 0f, 0f));
            }
            for (int s = -1; s <= 1; s += 2) Bit(t, "Rail light", MeshKit.Box(P(Long - 0.6f, 0.12f, 0.12f)), red, P(Long * 0.5f, s * (half - 0.08f), -0.62f));
            Kitbash.Join(t);
            return t;
        }

        protected override void Pose(Row r, float t, float dt)
        {
            Vector4[] arms = Arms(r.Kind);
            for (int i = 0; i < arms.Length; i++)
            {
                Lie(arms[i], Raised(t), out Vector2 pivot, out float degrees);
                r.Moving[i].localPosition = (Vector3)pivot + Vector3.forward * (r.Kind == 'X' ? 0.9f * i : 0f);
                r.Moving[i].localRotation = Quaternion.Euler(0f, 0f, degrees);
            }
            bool amber = t < Amber;
            lamps[r][0].gameObject.SetActive(!amber);
            lamps[r][1].gameObject.SetActive(amber && (t < Drop || Mathf.Repeat(t * 9f, 1f) < 0.6f));
            if (amber && r.Phase == 0f) { r.Phase = 1f; AudioHub.I.Play(Sfx.Warning, 0.45f, 1.5f); }
            if (t < Drop - Fall && !r.Told) { r.Told = true; AudioHub.I.Play(Sfx.Boom, 0.55f, 0.6f); Juice.I.Shake(0.12f); }
        }

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            float c = Mathf.Cos(r.At), s = Mathf.Sin(r.At);
            var q = new Vector2(p.x * c + p.y * s, p.y * c - p.x * s);
            foreach (Vector4 a in Arms(r.Kind))
            {
                Lie(a, Raised(t), out Vector2 pivot, out float degrees);
                var along = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
                Vector2 d = q - pivot;
                float u = Vector2.Dot(d, along);
                if (u > -hull && u < Long + hull && Mathf.Abs(d.x * along.y - d.y * along.x) < a.y + hull) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Stage 61's moment: a black command cutter comes past you from behind, and gate after gate the line lifts for it, every light going white.
    /// You go through in its wake. The arms are up and out of the lane long before you are there. Harmless.
    /// </summary>
    public sealed class CommandCutter : StageScene
    {
        const int Gates = 5;
        const float Apart = 42f, Lifts = 118f, Leaves = 6.6f, End = 8.8f;
        sealed class Gate { public Transform T, Red, White; public readonly Transform[] Arms = new Transform[2]; public float Z, Open; public bool Told; }
        readonly Gate[] gates = new Gate[Gates];
        Transform cutter, plume;

        public static void Pass(Game g) => Begin<CommandCutter>(g, "Command cutter").Raise();

        void Raise()
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.36f, 0.33f, 0.3f), 3f, 0.07f), dark = Skins.Of(Surface.Plate, new Color(0.12f, 0.115f, 0.11f), 2.6f, 0.05f), black = Skins.Of(Surface.Plate, new Color(0.03f, 0.03f, 0.035f), 2f, 0.14f);
            Material stop = Look.Glow(new Color(1f, 0.12f, 0.07f), 2f), pass = Look.Glow(new Color(0.85f, 0.95f, 1f), 2.2f);
            for (int i = 0; i < Gates; i++)
            {
                Gate g = gates[i] = new Gate { T = Node(transform, "Gate"), Z = 180f + i * Apart };
                Transform f = Node(g.T, "Frame");
                g.Red = Node(g.T, "Red"); g.White = Node(g.T, "White");
                for (int s = -1; s <= 1; s += 2)
                {
                    Bit(f, "Pier", MeshKit.Box(P(4.4f, 34f, 4.4f)), plate, P(s * 15.6f, 0f, 0.6f));
                    Bit(f, "Shoulder", MeshKit.Box(P(6f, 5f, 5.6f)), dark, P(s * 15.8f, 12.5f, 0.4f));
                    Bit(f, "Drum", Turned("barrier drum", 20, -2f, 0f, -2f, 0.9f, -1.7f, 1.3f, 1.7f, 1.3f), dark, P(s * 12.8f, s * 3.4f, 0f));
                    for (int c = 0; c < 2; c++) Bit(c == 0 ? g.Red : g.White, "Light", MeshKit.Box(P(0.7f, 9f, 0.2f)), c == 0 ? stop : pass, P(s * 15f, -3f, -1.75f));
                    // One from each side, the one over the other: shut, they leave no way by.
                    g.Arms[(s + 1) / 2] = BarrierLine.ArmOf(g.T, 3f);
                    g.Arms[(s + 1) / 2].localPosition = P(s * 12.6f, s * 3.4f, 0f);
                }
                Kitbash.Join(f);
            }
            cutter = Node(transform, "Cutter");
            // Unlit but for its engines.
            if (!Kitbash.Real || !(Fleet.Make(cutter, "CosmicShark", 4, Livery.Grey, 9f, 0f) is Transform t))
                Bit(cutter, "Hull", Foundry.Hull("cutter hull", Rib(-4f, 2.4f, 1.2f, 0.4f), Rib(0f, 3f, 1.3f, 0.4f), Rib(5f, 0.3f, 0.2f, 0.05f)), black);
            else foreach (MeshRenderer m in t.GetComponentsInChildren<MeshRenderer>()) m.sharedMaterial = black;
            Bit(cutter, "Pennant", MeshKit.Box(P(0.05f, 0.5f, 1.4f)), stop, P(0f, 1.6f, -2f));
            plume = Node(cutter, "Plume");
            for (int s = -1; s <= 1; s += 2) Exhaust.Make(plume, 0.5f, 5f, new Color(0.7f, 0.9f, 1f), P(s * 0.8f, 0f, -4.4f), Quaternion.identity);
            Step(0f);
        }

        protected override void Step(float dt)
        {
            if (Age > End && gates[Gates - 1].Z < -24f) { Destroy(gameObject); return; }
            // Over your shoulder, down onto the line ahead of you; and at the end away.
            float come = Tunnel.EaseInOut(Mathf.Clamp01((Age - 0.3f) / 2.2f)), go = Mathf.Max(0f, Age - Leaves), z = Mathf.Lerp(-26f, 30f, come) + 46f * go * go;
            Vector3 at = Bend(z) - Bend(0f) + new Vector3(Mathf.Lerp(7f, 0f, come), Mathf.Lerp(11f, 0.4f, come), z), ahead = Bend(z + 6f) - Bend(0f) + new Vector3(0f, 0.4f, z + 6f);
            cutter.localPosition = at;
            cutter.localRotation = Quaternion.LookRotation(Vector3.Lerp(new Vector3(-0.4f, -0.45f, 1f), ahead - at, come)) * Quaternion.Euler(0f, 0f, 24f * Mathf.Sin(Mathf.PI * come));
            plume.localScale = new Vector3(1f, 1f, 1f + 1.6f * Mathf.Clamp01(go * 2f));
            cutter.gameObject.SetActive(z < 190f);
            foreach (Gate g in gates)
            {
                g.Z -= Rail * dt;
                bool seen = g.Z > -24f && g.Z < 190f;
                g.T.gameObject.SetActive(seen);
                if (!seen) continue;
                g.T.localPosition = Bend(g.Z) - Bend(0f) + Vector3.forward * g.Z;
                // By where it is and not by the clock, so that it can never be late.
                g.Open = Tunnel.EaseInOut(Mathf.Clamp01((Lifts - g.Z) / 34f));
                if (g.Open > 0f && !g.Told) { g.Told = true; AudioHub.I.Play(Sfx.Flick, 0.6f, 0.5f); }
                g.Red.gameObject.SetActive(g.Open <= 0f); g.White.gameObject.SetActive(g.Open > 0f);
                for (int i = 0; i < 2; i++) g.Arms[i].localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -86f * g.Open : 180f - 86f * g.Open);
            }
        }
    }
}
