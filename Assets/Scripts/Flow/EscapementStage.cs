using System.Collections.Generic;
using UnityEngine;
using static StarGyre.Machining;

namespace StarGyre
{
    /// <summary>Stage 78, THE ESCAPEMENT (RSG-T139): everything is still, and then it all jumps one step, on the beat.</summary>
    public static class EscapementStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(78);
            l.Steps.Insert(0, new SceneStep(EscapeClock.Wind));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TTPTTPTTPTTP", Also = "Minelayer", Streams = 2, SpinTurns = 0.75f, EnterTime = 3f, FormationSpin = 0.16f, DiveEvery = 2f, FireEvery = 2f, ShotSpeed = 15f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "One step on every beat. Cross between beats.", 2f));
            l.Add(new HazardStep().Add(0.2f, g => BeatWorks.Come(g, "WWAW", 2, 1)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "PCCPCCPCCPCCPCC", Also = "Lancer Lancer", Streams = 2, SpinTurns = -1.2f, FormationSpin = -0.25f, DiveEvery = 2f, FireEvery = 2f, ShotSpeed = 16f, TimeLimit = 18f }));
            l.Add(new TogetherStep(
                new HazardStep().Add(0.6f, g => BeatWorks.Come(g, "AHAH", 2, -1)),
                new WaveStep(new WaveSpec { Pattern = "TCTCTCTC", Also = "Burrower", Streams = 2, SpinTurns = 1f, HoldZ = 13f, EnterTime = 2.8f, DiveEvery = 4f, FireEvery = 99f, TimeLimit = 13f })));
            // The moment: the beat misses.
            l.Add(new WaitStep(0.6f));
            l.Add(new SceneStep(g => MissedBeat.Fall(g), 8.4f));
            StageKit.Breather(l, "Running again - free points", 1.2f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "PTCPTCPTCPTCPTCPTC", Also = "WallCrawler Ambusher Lancer", Streams = 3, SpinTurns = 1.5f, TwoRings = true, FormationSpin = 0.3f, DiveEvery = 1.5f, FireEvery = 1.5f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 21f }));
            l.Add(new BannerStep("", "One on every beat now", 1.8f));
            l.Add(new HazardStep().Add(0.2f, g => BeatWorks.Come(g, "WAHWAWHAWH", 1, 1)));
            StageKit.BossFight(l, 78, "Two ships on one boom. Blue strikes, then red.");
            return l;
        }
    }

    /// <summary>
    /// The time this stage keeps (RSG-T139), in beats from its start, for its obstacles and its boss. It can be held, and then nothing that goes
    /// by it moves. The place asks it too, through <see cref="Shown"/>, so that the wheels round you step when the gates do.
    /// </summary>
    public sealed class EscapeClock : StageScene
    {
        /// <summary>Seconds from one beat to the next.</summary>
        public const float Beat = EscapementDistricts.Beat;
        const float Strike = 0.17f;
        static EscapeClock live;
        float at, held;

        public static void Wind(Game g) => live = Begin<EscapeClock>(g, "Escape clock");

        /// <summary>Beats gone by. Without a clock (the boss flown on its own) the time will do.</summary>
        public static float Now => live != null ? live.at : Time.time / Beat;
        public static bool Holding => live != null && live.held > 0f;
        /// <summary>The place's own clock, in seconds, or this one's where there is one.</summary>
        public static float Shown(float clock) => live != null ? live.at * Beat : clock;
        /// <summary>The beat misses: nothing goes on for so many seconds.</summary>
        public static void Hold(float seconds) { if (live != null) live.held = seconds; }

        /// <summary>How many steps have been made at this time: whole ones, but for the moment of the jump, which goes a hair too far and back.</summary>
        public static float Steps(float at)
        {
            float whole = Mathf.Floor(at), u = at - whole, k = Mathf.Clamp01(u / Strike);
            return whole + Mathf.SmoothStep(0f, 1f, k) - 1f + (u < Strike ? 0f : 0.05f * Mathf.Exp(-(u - Strike) * 22f) * Mathf.Sin((u - Strike) * 60f));
        }

        protected override void Step(float dt)
        {
            held -= dt;
            if (held > 0f) return;
            float was = Mathf.Floor(at);
            at += dt / Beat;
            if (Mathf.Floor(at) != was && !Ending) AudioHub.I.Play(Sfx.Flick, 0.3f, was % 2f == 0f ? 0.55f : 0.7f);
        }

        protected override void OnDestroy() { if (live == this) live = null; base.OnDestroy(); }
    }

    /// <summary>
    /// Stage 78's works (RSG-T139), each fixed across the lane and stepping round as one with the beat: W an escape wheel with one gap in it, A the
    /// two pallets of an anchor, rocking over to one side and back, H three hands on one arbor. They reach you well after one beat and well
    /// before the next, so where the way through stands then is where it has just stopped.
    /// </summary>
    public sealed class BeatWorks : Reach
    {
        const float Inner = 3.3f, Outer = 12.6f, Gap = 0.5f, Pallet = 0.72f, Hand = 0.85f, Lands = 0.62f;
        int way;

        /// <summary>One letter each, so many beats apart, all turning the same way, 1 or -1.</summary>
        public static BeatWorks Come(Game g, string works, int beats, int way)
        {
            BeatWorks b = Begin<BeatWorks>(g, "Beat works");
            b.way = way;
            float me = g.Player.Alive ? g.Player.Angle : -Mathf.PI * 0.5f;
            for (int i = 0; i < works.Length; i++) b.Add(i == 0 ? 0.1f : beats * EscapeClock.Beat, works[i], 0f);
            // All slid on together to come through at the same part of the beat.
            float first = EscapeClock.Now + b.Rows[0].S / b.Speed / EscapeClock.Beat, late = Mathf.Repeat(Lands - first, 1f) * EscapeClock.Beat * b.Speed;
            foreach (Row r in b.Rows)
            {
                r.S += late;
                // Set so that the way through ends a step or two round from the last one, one side and then the other.
                float whole = Mathf.Floor(EscapeClock.Now + r.S / b.Speed / EscapeClock.Beat);
                me += (r.N % 2 == 0 ? 1f : -1f) * (0.7f + 0.55f * (r.N * 2 % 3));
                r.Phase = me - Round(r.Kind, whole, b.way);
            }
            return b;
        }

        protected override float Deep => 1.1f;

        /// <summary>How far round it stands after so many steps.</summary>
        static float Round(int kind, float steps, int way)
        {
            if (kind == 'W') return way * steps * Mathf.PI * 0.25f;
            if (kind == 'H') return way * steps * Mathf.PI * 2f / 9f;
            // Over and back.
            float two = Mathf.Repeat(steps, 2f);
            return way * (two < 1f ? two : 2f - two) * Mathf.PI * 0.5f;
        }

        /// <summary>Where the way through stands with t seconds to go, by the beat there will be then.</summary>
        float Way(Row r, float t) => r.Phase + Round(r.Kind, EscapeClock.Steps(EscapeClock.Now + ((r.S - Flown) / Speed - t) / EscapeClock.Beat), way);

        protected override void Build(Row r)
        {
            Material brass = Skins.Of(Surface.Plate, new Color(0.46f, 0.32f, 0.14f), 3.4f, 0.09f), pale = Skins.Of(Surface.Plate, new Color(0.58f, 0.48f, 0.3f), 2.6f, 0.1f), blued = Skins.Of(Surface.Plate, new Color(0.07f, 0.13f, 0.34f), 2.6f, 0.12f), dark = Skins.Of(Surface.Plate, new Color(0.12f, 0.095f, 0.07f), 2.4f, 0.05f), ruby = Look.Glow(new Color(0.95f, 0.05f, 0.12f), 1.5f), edge = Look.Glow(new Color(0.85f, 0.93f, 1f), 1.9f);
            Transform t = Node(r.T, "Works");
            void Side(float a, float from, float to)
            {
                // The edges you have to clear, lit.
                Transform e = Node(t, "Edge", Forge.Polar(a, (from + to) * 0.5f, -0.75f), P(0f, 0f, a * Mathf.Rad2Deg));
                Bit(e, "Light", MeshKit.Box(P(to - from, 0.1f, 0.1f)), edge);
            }
            if (r.Kind == 'W')
            {
                const int teeth = 15;
                Bit(t, "Rim", Slab("rim", 6.4f, 10.4f, Gap, Tunnel.TwoPi - Gap, 44, 1.4f), brass);
                Bit(t, "Bevel", Slab("bevel", 6f, 6.6f, Gap, Tunnel.TwoPi - Gap, 44, 1.1f), pale);
                Bit(t, "Web", Slab("web", Inner, 6.1f, Gap, Tunnel.TwoPi - Gap, 40, 0.5f), dark);
                for (int k = 0; k < teeth; k++)
                {
                    float a = Gap + 0.1f + (Tunnel.TwoPi - 2f * Gap - 0.2f) * (k + 0.5f) / teeth;
                    // Raked teeth, as an escape wheel's are.
                    Bit(t, "Tooth", MeshKit.Extrude("escape tooth", new[] { new Vector2(-0.95f, 0f), new Vector2(0.95f, 0f), new Vector2(1.5f, 2.3f), new Vector2(1.05f, 2.3f) }, 1.2f), pale, Forge.Polar(a, 10.2f, 0f), P(0f, 0f, a * Mathf.Rad2Deg - 90f));
                    if (k % 3 == 1) Bit(t, "Spoke", MeshKit.Box(P(3f, 0.5f, 0.8f)), brass, Forge.Polar(a, 4.9f, -0.2f), P(0f, 0f, a * Mathf.Rad2Deg));
                }
                for (int s = -1; s <= 1; s += 2) { Side(s * Gap, Inner, 10.4f); Bit(t, "Stone", Turned("escape stone", 14, -0.95f, 0f, -0.95f, 0.36f, -0.6f, 0.44f), ruby, Forge.Polar(s * (Gap + 0.09f), 8.4f, 0f)); }
            }
            else if (r.Kind == 'A')
                for (int h = 0; h < 2; h++)
                {
                    float a = Mathf.PI * (h + 0.5f);        // either side of the way through
                    Transform f = Node(t, "Pallet arm", Vector3.zero, P(0f, 0f, a * Mathf.Rad2Deg));
                    Bit(f, "Arm", Slab("pallet", 5.4f, Outer, -Pallet, Pallet, 14, 1.5f), blued);
                    Bit(f, "Back", Slab("pallet back", 6.4f, 11.4f, -Pallet * 0.72f, Pallet * 0.72f, 10, 1.9f), brass);
                    Bit(f, "Stalk", MeshKit.Extrude("pallet stalk", new[] { new Vector2(0.6f, -0.5f), new Vector2(5.8f, -2f), new Vector2(5.8f, 2f), new Vector2(0.6f, 0.5f) }, 0.9f), blued);
                    for (int k = -1; k <= 1; k += 2) Bit(f, "Stone", MeshKit.Box(P(2.6f, 0.5f, 1.7f)), ruby, Forge.Polar(k * (Pallet - 0.05f), 7.4f, 0f), P(0f, 0f, k * (Pallet - 0.05f) * Mathf.Rad2Deg));
                    for (int k = -1; k <= 1; k++) Bit(f, "Screw", Turned("pallet screw", 14, -1.15f, 0f, -1.15f, 0.42f, -0.9f, 0.46f), pale, Forge.Polar(k * 0.34f, 9f, 0f));
                    Side(a + Pallet, 5.4f, Outer); Side(a - Pallet, 5.4f, Outer);
                }
            else
                for (int k = 0; k < 3; k++)
                {
                    // Three hands a third apart, the way through halfway between two.
                    float a = Mathf.PI / 3f + k * Tunnel.TwoPi / 3f;
                    Transform f = Node(t, "Hand", Vector3.zero, P(0f, 0f, a * Mathf.Rad2Deg));
                    Bit(f, "Blade", MeshKit.Extrude("clock hand", new[] { new Vector2(0f, -0.45f), new Vector2(4.4f, -Hand), new Vector2(11.6f, -Hand), new Vector2(13.8f, 0f), new Vector2(11.6f, Hand), new Vector2(4.4f, Hand), new Vector2(0f, 0.45f) }, 1.1f), k == 0 ? pale : blued);
                    Bit(f, "Rib", MeshKit.Box(P(9f, 0.34f, 0.5f)), brass, P(7.2f, 0f, -0.7f));
                    for (int s = -1; s <= 1; s += 2) Bit(f, "Light", MeshKit.Box(P(7.2f, 0.1f, 0.1f)), edge, P(8f, s * (Hand - 0.06f), -0.6f));
                }
            Bit(t, "Arbor", Turned("beat arbor", 24, -1.5f, 0f, -1.5f, 0.7f, -1f, 1.1f, 1.2f, 1.1f), pale);
            Bit(t, "Jewel", Turned("beat jewel", 18, -1.66f, 0f, -1.62f, 0.3f, -1.5f, 0.46f), ruby);
            Kitbash.Join(t);
            r.Moving.Add(t);
        }

        static Mesh Slab(string key, float inner, float outer, float from, float to, int segments, float depth) => MeshKit.Keep("beat " + key, () => MeshKit.Arc(inner, outer, from, to - from, segments, depth));

        protected override void Pose(Row r, float t, float dt) => r.Moving[0].localRotation = Quaternion.Euler(0f, 0f, Way(r, t) * Mathf.Rad2Deg);

        protected override bool Solid(Row r, Vector2 p, float hull, float t)
        {
            float d = p.magnitude, at = Mathf.Atan2(p.y, p.x) - Way(r, t), wide = hull / Mathf.Max(1f, d);
            if (d < 1.1f + hull) return true;
            if (d > 13f + hull) return false;
            if (r.Kind == 'W') return d > Inner - hull && Mathf.Abs(Tunnel.Delta(0f, at)) > Gap - wide;
            if (r.Kind == 'A')
                // The stalk is far slimmer than the pallet at its end.
                return Mathf.Min(Mathf.Abs(Tunnel.Delta(Mathf.PI * 0.5f, at)), Mathf.Abs(Tunnel.Delta(-Mathf.PI * 0.5f, at))) < (d > 5.4f - hull ? Pallet : 0.34f) + wide;
            for (int k = 0; k < 3; k++)
            {
                float off = Tunnel.Delta(Mathf.PI / 3f + k * Tunnel.TwoPi / 3f, at);
                if (Mathf.Abs(off) < Mathf.PI * 0.5f && Mathf.Abs(Mathf.Sin(off)) * d < Hand + hull) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Stage 78's moment: filings struck off the works by every beat fall through the lane; then the beat misses. The filings hang where they
    /// were, the lane stands still, there is no sound, and only you go on. Then it catches, all at once. Harmless.
    /// </summary>
    public sealed class MissedBeat : StageScene
    {
        const int Count = 90;
        const float Still = 3.2f, Long = 2.6f, End = 7.8f;
        sealed class Fleck { public Transform T; public Vector3 At, Go, Turn; }
        readonly Fleck[] flecks = new Fleck[Count];
        Transform hammer, bell;
        bool missed;
        float swing;

        public static void Fall(Game g) => Begin<MissedBeat>(g, "Missed beat").Raise();

        void Raise()
        {
            Material brass = Skins.Of(Surface.Plate, new Color(0.7f, 0.5f, 0.2f), 0.8f, 0.5f), hot = Look.Glow(new Color(1f, 0.72f, 0.35f), 1.8f), blued = Skins.Of(Surface.Plate, new Color(0.08f, 0.14f, 0.34f), 3f, 0.12f), pale = Skins.Of(Surface.Plate, new Color(0.56f, 0.46f, 0.28f), 3f, 0.1f);
            for (int i = 0; i < Count; i++)
            {
                Fleck f = flecks[i] = new Fleck { T = Node(transform, "Filing") };
                // Curled turnings and square chips.
                if (i % 3 == 0) Bit(f.T, "Curl", Foundry.Rod("filing curl", 4, 0.03f, 0.01f, P(0f, 0f, 0f), P(0.12f, 0.08f, 0.05f), P(0.14f, 0.2f, 0.12f), P(0.02f, 0.26f, 0.2f), P(-0.08f, 0.18f, 0.28f), P(-0.02f, 0.06f, 0.34f)), i % 6 == 0 ? hot : brass);
                else Bit(f.T, "Chip", MeshKit.Box(P(0.1f, 0.05f, 0.16f)), i % 5 == 0 ? hot : brass);
                Throw(f, true);
            }
            // The hammer of the striking work, up beside the lane, that goes over on every beat.
            hammer = Node(transform, "Hammer");
            Bit(hammer, "Shaft", MeshKit.Box(P(0.9f, 13f, 0.9f)), blued, P(0f, -6.5f, 0f));
            Bit(hammer, "Head", Turned("missed hammer", 22, -3.4f, 0f, -3.4f, 1.5f, -2.9f, 1.9f, 2.9f, 1.9f, 3.4f, 1.5f, 3.4f, 0f), pale, P(0f, 0.4f, 0f), P(0f, 90f, 0f));
            for (int s = -1; s <= 1; s += 2) Bit(hammer, "Band", Turned("missed band", 22, -0.3f, 1.9f, -0.3f, 2.1f, 0.3f, 2.1f, 0.3f, 1.9f), blued, P(s * 1.7f, 0.4f, 0f), P(0f, 90f, 0f));
            Kitbash.Join(hammer);
            bell = Node(transform, "Bell");
            Bit(bell, "Bell", Turned("missed bell", 32, -5f, 0f, -4.9f, 1.4f, -4f, 3f, -1.4f, 3.9f, 0.6f, 5f, 1f, 5.6f, 1f, 5.2f, -1f, 3.7f), pale, Vector3.zero, P(90f, 0f, 0f));
            Kitbash.Join(bell);
            Step(0f);
        }

        void Throw(Fleck f, bool anywhere)
        {
            f.At = new Vector3(Random.Range(-10f, 10f), anywhere ? Random.Range(-11f, 13f) : Random.Range(9f, 14f), Random.Range(-6f, 34f));
            f.Go = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(-7f, -3.5f), Random.Range(-9f, -4f));
            f.Turn = Random.insideUnitSphere * 420f;
        }

        protected override void Step(float dt)
        {
            // It is the middle of a beat that lasts.
            if (!missed && Age > Still && Mathf.Repeat(EscapeClock.Now, 1f) > 0.45f) { missed = true; swing = Age; EscapeClock.Hold(Long); }
            bool held = missed && Age < swing + Long;
            if (Railscape.I != null) Railscape.I.SpeedScale = held ? Mathf.Lerp(1f, 0.02f, Mathf.Clamp01((Age - swing) * 9f)) : Mathf.Lerp(0.02f, 1f, missed ? Mathf.Clamp01((Age - swing - Long) * 4f) : 1f);
            if (Age > End + 1.6f) { Destroy(gameObject); return; }
            float z = Mathf.Lerp(150f, 26f, Tunnel.EaseOut(Mathf.Clamp01(Age / 2.4f))) - 60f * Mathf.Max(0f, Age - End) * Mathf.Max(0f, Age - End), beat = EscapeClock.Steps(EscapeClock.Now), two = Mathf.Repeat(beat, 2f);
            Vector3 lane = Bend(z) - Bend(0f);
            float over = two < 1f ? two : 2f - two;
            hammer.localPosition = lane + new Vector3(-21f, 9f, z) + P(Mathf.Lerp(-3.5f, 3.2f, over), 0f, 0f);
            hammer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(24f, -14f, over));
            bell.localPosition = lane + new Vector3(-9.5f, 14.5f, z + 2f);
            bell.localRotation = Quaternion.Euler(0f, 0f, held ? 0f : 2.5f * Mathf.Exp(-Mathf.Repeat(EscapeClock.Now, 1f) * 4f) * Mathf.Sin(EscapeClock.Now * 40f));
            foreach (Fleck f in flecks)
            {
                if (!held) { f.At += f.Go * dt; f.T.Rotate(f.Turn * dt); }
                if (f.At.y < -13f || f.At.z < -14f) { if (Age < End) Throw(f, false); else f.T.gameObject.SetActive(false); }
                f.T.localPosition = f.At;
            }
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; base.OnDestroy(); }
    }
}
