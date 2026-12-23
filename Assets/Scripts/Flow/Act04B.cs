using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 36 to 40, the second half of act 4, SEVEN TIMES EIGHT (RSG-T120, RSG-T131). Everything about them is
    /// wired from here, bosses included, so building one edits no shared file. Each is built round one thing the Dreaming
    /// does with sound or light: an echo, threads, a tune, voices.
    /// </summary>
    public static class Act04B
    {
        const float Six = -Mathf.PI * 0.5f, Nine = Mathf.PI, Twelve = Mathf.PI * 0.5f, Three = 0f;

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 36: return TuningCut();
                case 37: return GlowwormFalls();
                // 38  DEEP HOLLOW, boss THE PITBOSS (hand-made already, in Levels; a case here would replace it)
                case 39: return OrganPipes();
                case 40: return Lull();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Tuner>(36, "a hum that shakes all the ring but four still places");
            BossCatalog.Add<Lacemaker>(37, "a web tied knot by knot, then drawn tight through the ring");
            BossCatalog.Add<HurdyGurdy>(39, "twelve pipes blasting a scale round the ring");
            BossCatalog.Add<Lullaby>(40, "a voice that says which way to go, and sometimes lies");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);

        // ---------------------------------------------------------------- 36

        static LevelDef TuningCut()
        {
            LevelDef l = StageKit.Open(36);
            l.Theme.Background = new Color(0.085f, 0.04f, 0.13f);
            l.Theme.Fog = new Color(0.22f, 0.11f, 0.34f);
            l.Theme.Rock = new Color(0.6f, 0.42f, 0.7f);
            l.Theme.FogEnd = 175f;
            ObstacleLook steel = ObstacleLook.Of(36), stone = ObstacleLook.Of(36, Skin.Stone);
            Hazard Say(Game g, float seconds, float every, float delay) => Echo.Create(g.HazardRoot, seconds, every, delay, stone);

            l.Add(new WaveStep(new WaveSpec { Pattern = "555555555555", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.3f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "The canyon answers - rock falls where you were", 2.2f));
            l.Add(Do(0.1f, g => Say(g, 6.5f, 0.95f, 3f)));
            // The same, with something to shoot: each place you stop to aim is a place to leave.
            l.Add(new TogetherStep(
                Do(0.6f, g => Say(g, 12f, 0.8f, 3f)),
                new WaveStep(new WaveSpec { Pattern = "5W5W5W5W5W5W", Streams = 3, SpinTurns = -1.4f, FormationSpin = 0.35f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 16f })));
            // Gates send you back across your own trail.
            l.Add(new BannerStep("", "Don't go behind you", 1.6f));
            l.Add(new TogetherStep(
                Do(0.1f, g => Say(g, 8f, 0.7f, 2.8f)),
                new HazardStep()
                    .Add(0.4f, g => Obstacles.Gate(g.HazardRoot, stone, 32f, g.Player.Angle + 1.9f, 46f))
                    .Add(2.6f, g => Obstacles.Gate(g.HazardRoot, stone, 32f, g.Player.Angle - 2.1f, 44f))
                    .Add(2.6f, g => Obstacles.Gate(g.HazardRoot, stone, 32f, g.Player.Angle + 2.3f, 44f, 0.3f))));
            // The moment: a call goes down the canyon, and the canyon opens its mouth.
            l.Add(new BannerStep("", "Bight calls - and the canyon answers", 1.8f));
            l.Add(CanyonSpeaks(steel, stone));
            StageKit.Breather(l, "It's only an echo - free points", 1.8f);
            l.Add(new BannerStep("", "All the echoes at once!", 1.6f));
            l.Add(new TogetherStep(
                Do(0.1f, g => Say(g, 11f, 0.52f, 2.4f)),
                new HazardStep()
                    .Add(1.2f, g => Obstacles.Block(g.HazardRoot, stone, 34f, g.Player.Angle, 85f))
                    .Add(3f, g => Obstacles.Span(g.HazardRoot, steel, 34f, g.Player.Angle + Twelve, -0.72f, 0.12f))
                    .Add(2.4f, g => Obstacles.Block(g.HazardRoot, stone, 35f, g.Player.Angle + 0.4f, 85f))
                    .Add(3f, g => Obstacles.Crossed(g.HazardRoot, steel, 35f, g.Player.Angle, 0.9f, 0.06f, 0.35f))));
            l.Add(new TogetherStep(
                Do(1.5f, g => Say(g, 12f, 0.8f, 2.6f)),
                new WaveStep(new WaveSpec { Pattern = "6W556W556W556W55", Streams = 4, SpinTurns = 1.7f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 1.7f, FireEvery = 2.1f, ShotSpeed = 17.5f, TimeLimit = 20f })));
            StageKit.BossFight(l, 36, "One note, over and over");
            return l;
        }

        /// <summary>
        /// A face of rock comes up the canyon, its lips moving. Rings of sound come off it in the rhythm of the call, each
        /// broken a little further round; the last one's break slides upward, as a question does. Then it opens wide and you
        /// go through, at the corners of its mouth.
        /// </summary>
        static HazardStep CanyonSpeaks(ObstacleLook steel, ObstacleLook stone)
        {
            const float pace = 13f;
            float asked = 0f;
            var step = new HazardStep();
            step.Add(0.2f, g => { asked = g.Player.Angle; return StoneFace(g.HazardRoot, stone, pace); });
            float at = 0f;
            // Three words, a breath, and the answer: the same places back again, then one more.
            float[] when = { 1.5f, 2.35f, 3.2f, 4.5f, 5.3f, 6.1f }, round = { 0.9f, 1.75f, 2.6f, 1.75f, 0.9f, 0f };
            for (int i = 0; i < when.Length; i++)
            {
                float z = Hazard.SpawnZ - pace * when[i], turn = round[i];
                bool question = i == when.Length - 1, answer = i >= 3;
                step.Add(when[i] - at, g =>
                {
                    AudioHub.I.Play(Sfx.Boom, 0.6f, question ? 1.5f : 1.1f - 0.12f * turn);
                    return Obstacles.Pulse(g.HazardRoot, answer ? stone : steel, 34f, asked + turn, question ? 34f : 40f, question ? 0.7f : 0f).From(z);
                });
                at = when[i];
            }
            return step;
        }

        static Obstacle StoneFace(Transform parent, ObstacleLook look, float speed)
        {
            // Lips together between words, wide open from a second before it arrives.
            Obstacle.Motion Lip(float side) => t =>
            {
                float word = Mathf.Abs(Mathf.Sin(t * 3.7f)) * (0.6f + 0.4f * Mathf.Sin(t * 1.3f));
                float open = t < 1.7f ? Mathf.Lerp(1f, word, Mathf.Clamp01(t - 0.7f)) : word;
                return new Obstacle.Pose { Shift = new Vector2(0f, side * -0.42f * (1f - open)), Warn = Mathf.Clamp01(2f - t) };
            };
            Obstacle o = Obstacle.Create(parent, "Canyon Mouth", look, speed, 0.5f, 800);
            o.Bar(new Vector2(-1.35f, 0.98f), new Vector2(1.35f, 0.98f), 0.36f, Lip(1f));
            o.Bar(new Vector2(-1.35f, -0.98f), new Vector2(1.35f, -0.98f), 0.36f, Lip(-1f));
            Color rock = Color.Lerp(look.Body, Color.white, 0.12f), pale = Color.Lerp(look.Body, new Color(1f, 0.86f, 0.9f), 0.45f), eye = look.Trim;
            return o.Dress((on, i) =>
            {
                float s = i == 0 ? 1f : -1f;
                // Of the plain slab's hot edges only the lip's own is wanted.
                foreach (Transform c in on) if (c.name == "End" || (c.name == "Edge" && c.localPosition.y * s > 0f)) c.localScale = Vector3.zero;
                // The lip, bowed and full; behind it the head, a great boulder with a brow, or a chin.
                for (int k = -5; k <= 5; k++)
                {
                    float bow = 1f - k * k / 30f;
                    Transform l = MeshKit.Child(on, "Lip", MeshKit.Ico(0.27f, 1, 0.12f, k + 5), Look.Lit(k % 2 == 0 ? pale : Color.Lerp(pale, rock, 0.3f), 0.2f), new Vector3(k * 0.255f, s * (-0.2f + 0.14f * bow), -0.16f), Vector3.zero).transform;
                    l.localScale = new Vector3(1f, 0.55f + 0.35f * bow, 1f);
                    if (k > -5 && k < 5) MeshKit.Child(on, "Tooth", MeshKit.Pyramid(4, 0.1f, 0.26f), Look.Lit(new Color(0.95f, 0.92f, 1f), 0.35f), new Vector3((k + 0.5f) * 0.255f, s * -0.28f, 0.02f), new Vector3(0f, 0f, i == 0 ? 180f : 0f));
                }
                Transform head = MeshKit.Child(on, i == 0 ? "Head" : "Chin", MeshKit.Ico(1.3f, 1, 0.16f, 3 + i), Look.Lit(rock, 0.12f), new Vector3(0f, s * (i == 0 ? 0.85f : 0.45f), 0.55f), Vector3.zero).transform;
                head.localScale = new Vector3(1.2f, i == 0 ? 0.85f : 0.5f, 0.4f);
                if (i != 0) return;
                MeshKit.Child(on, "Nose", MeshKit.Pyramid(4, 0.27f, 0.8f), Look.Lit(pale, 0.15f), new Vector3(0f, 0.3f, -0.2f), Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    MeshKit.Child(on, "Socket", MeshKit.Octa(0.42f, 0.27f, 0.2f), Look.Lit(rock * 0.2f), new Vector3(e * 0.64f, 0.82f, -0.1f), new Vector3(0f, 0f, e * 14f));
                    MeshKit.Child(on, "Eye", MeshKit.Octa(0.2f, 0.17f, 0.15f), Look.Glow(eye, 1.9f), new Vector3(e * 0.6f, 0.82f, -0.26f), Vector3.zero);
                    MeshKit.Child(on, "Brow", MeshKit.Box(new Vector3(0.95f, 0.17f, 0.4f)), Look.Lit(pale, 0.12f), new Vector3(e * 0.64f, 1.14f, -0.16f), new Vector3(0f, 0f, e * -16f));
                }
            });
        }

        // ---------------------------------------------------------------- 37

        static LevelDef GlowwormFalls()
        {
            LevelDef l = StageKit.Open(37);
            l.Theme.Background = new Color(0.02f, 0.05f, 0.08f);
            l.Theme.Fog = new Color(0.05f, 0.13f, 0.19f);
            l.Theme.Dust = new Color(0.5f, 0.95f, 1f);
            l.Theme.Rock = new Color(0.58f, 0.78f, 0.9f);
            l.Theme.FogEnd = 170f;
            ObstacleLook bone = ObstacleLook.Of(37, Skin.Slab);
            Obstacle Cords(Game g, float speed, float from, float to, Func<float, float> foot, Obstacle.Motion move = null) => GlowCords(g.HazardRoot, bone, speed, from, to, foot, move);
            Hazard Loose(Game g, float speed, params float[] xs) => StickyThreads.Create(g.HazardRoot, speed, xs);
            // How far down the cords hang, across the curtain.
            Func<float, float> floor = x => -1.5f, half = x => 0.12f, arch = x => -1.35f + 1.3f * (1f - Mathf.Abs(x));

            l.Add(new WaveStep(new WaveSpec { Pattern = "OOOOOOOOOO", Streams = 2, SpinTurns = 1.2f, EnterTime = 3.1f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Pale threads stick - a roll shakes them off", 2.2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Loose(g, 28f, -0.75f, -0.3f, 0.1f, 0.5f))
                .Add(1.5f, g => Loose(g, 28f, -0.55f, -0.05f, 0.45f, 0.8f)));
            l.Add(new BannerStep("", "Where the lights hang thick, they cut", 2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Cords(g, 28f, -1.3f, -0.12f, floor)).Add(0f, g => Loose(g, 28f, 0.35f))
                .Add(2.3f, g => Cords(g, 28f, 0.12f, 1.3f, floor)).Add(0f, g => Loose(g, 28f, -0.4f))
                .Add(2.3f, g => Cords(g, 29f, -0.5f, 0.5f, floor)).Add(0f, g => Loose(g, 29f, -0.85f))
                .Add(2.3f, g => Cords(g, 29f, -1.3f, 1.3f, half)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1f, g => Loose(g, 27f, -0.6f, 0f, 0.6f)).Add(3f, g => Cords(g, 28f, 0.05f, 1.3f, floor)).Add(3f, g => Loose(g, 27f, -0.8f, -0.25f, 0.3f)).Add(3f, g => Cords(g, 28f, -1.3f, -0.05f, floor)),
                new WaveStep(new WaveSpec { Pattern = "OLOOLOOLOOLO", Streams = 3, SpinTurns = -1.3f, EnterTime = 3f, FormationSpin = 0.25f, DiveEvery = 2.3f, FireEvery = 2.8f, ShotSpeed = 15f, TimeLimit = 17f })));
            // The moment: the lights along the wall go out, one after the next. Something is walking there.
            l.Add(new BannerStep("", "The lights are going out", 1.8f));
            l.Add(Do(0.1f, g => WalkingDark.Create(g.HazardRoot, bone)));
            StageKit.Breather(l, "Lights that come loose - free points", 1.3f, 14);
            // The falls: curtains that drop, part and sway.
            l.Add(new BannerStep("", "Down the falls!", 1.6f));
            Obstacle.Motion Drop(float land) => t => new Obstacle.Pose { Shift = new Vector2(0f, 2.4f * (1f - Tunnel.EaseOut((land + 0.5f - t) / 0.5f))), Warn = Mathf.Clamp01((land + 1.2f - t) * 3f) };
            Obstacle.Motion Sway(float by) => t => new Obstacle.Pose { Shift = new Vector2(by * Mathf.Sin(t * 1.9f), 0f), Warn = Mathf.Clamp01(1.6f - t) };
            l.Add(new HazardStep()
                .Add(0.1f, g => Cords(g, 31f, -1.3f, 0f, floor, Drop(0.9f)))
                .Add(1.7f, g => Cords(g, 31f, 0f, 1.3f, floor, Drop(0.9f)))
                .Add(1.7f, g => Cords(g, 31f, -1.2f, 1.2f, arch)).Add(0f, g => Loose(g, 31f, -0.2f, 0.2f))
                .Add(1.9f, g => Cords(g, 32f, -0.45f, 0.45f, floor, Sway(0.3f)))
                .Add(1.7f, g => Cords(g, 32f, -1.4f, 1.4f, half, Sway(0.1f))).Add(0f, g => Loose(g, 32f, 0.55f))
                .Add(1.7f, g => Cords(g, 32f, -1.3f, -0.1f, floor, Drop(0.8f)))
                .Add(1.6f, g => Cords(g, 33f, 0.1f, 1.3f, floor, Drop(0.8f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "LOOOALOOOALOOO", Streams = 4, SpinTurns = 1.5f, TwoRings = true, EnterTime = 2.9f, FormationSpin = 0.3f, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 16.5f, TimeLimit = 19f }));
            StageKit.BossFight(l, 37, "Every hole is deliberate");
            return l;
        }

        /// <summary>A curtain of cut-glass cords hung side by side, too close to fly between: solid from out of sight above to
        /// wherever foot says each one ends.</summary>
        static Obstacle GlowCords(Transform parent, ObstacleLook look, float speed, float from, float to, Func<float, float> foot, Obstacle.Motion move)
        {
            ObstacleLook hot = look.Lit(new Color(1f, 0.12f, 0.3f));
            Obstacle o = Obstacle.Create(parent, "Glow Cords", hot, speed, 0.2f, 300);
            int n = Mathf.Max(2, Mathf.CeilToInt((to - from) / 0.19f));
            var lengths = new List<float>();
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(from, to, (float)i / n), y = foot(x) + 0.05f * Mathf.Sin(i * 2.4f);
                o.Bar(new Vector2(x, 1.5f), new Vector2(x, y), 0.032f, move);
                lengths.Add(1.5f - y);
            }
            return o.Dress((on, i) =>
            {
                float len = lengths[i], low = len * 0.5f;       // x runs down the cord
                foreach (Transform c in on)
                {
                    if (c.name == "Edge") c.localScale = new Vector3(c.localScale.x, 0.007f, 0.03f);     // a hair of red down each side
                    if (c.name == "End") c.localScale = Vector3.zero;
                }
                Color rose = new Color(1f, 0.35f, 0.5f), glass = new Color(0.75f, 0.9f, 1f);
                MeshKit.Child(on, "Cord", MeshKit.Box(new Vector3(1f, 0.02f, 0.02f)), Look.Lit(glass, 0.35f), new Vector3(-0.9f, 0f, 0f), Vector3.zero).transform.localScale = new Vector3(len + 1.8f, 1f, 1f);
                for (float x = -low + 0.1f + 0.07f * (i % 3); x < low; x += 0.23f)
                    MeshKit.Child(on, "Bead", MeshKit.Octa(0.075f, 0.05f, 0.05f), Look.Glow(rose, 1.8f), new Vector3(x, 0f, -0.05f), Vector3.zero);
                MeshKit.Child(on, "Drop", MeshKit.Octa(0.12f, 0.055f, 0.055f), Look.Glow(rose, 2.2f), new Vector3(low, 0f, -0.05f), Vector3.zero);
            }, true);
        }

        // ---------------------------------------------------------------- 39

        /// <summary>The tune Tolly hums, as steps of the scale; -1 is a rest. The bottom of the ring is note 2. Its last three
        /// notes are left for you.</summary>
        public static readonly int[] Tune = { 2, 2, 5, -1, 3, 3, 6, -1, 5, 4, 3, 2, 1, -1, 2, 4, 6, -1, 2, 1, 0 };
        /// <summary>Low notes on the left, then round by the bottom and the right to the top.</summary>
        public static float NoteAngle(int note) => Mathf.PI + note * Mathf.PI * 0.25f;
        static readonly float[] Scale = { 1f, 1.122f, 1.26f, 1.335f, 1.498f, 1.682f, 1.888f, 2f };
        public static float NotePitch(int note) => 0.6f * Scale[((note % 8) + 8) % 8] * (note >= 8 ? 2f : 1f);

        static LevelDef OrganPipes()
        {
            LevelDef l = StageKit.Open(39);
            l.Theme.Background = new Color(0.08f, 0.05f, 0.14f);
            l.Theme.Fog = new Color(0.2f, 0.13f, 0.32f);
            l.Theme.RailBend = 1.15f;
            l.Theme.Rock = new Color(0.62f, 0.55f, 0.8f);
            l.Theme.FogEnd = 180f;
            ObstacleLook basalt = ObstacleLook.Of(39, Skin.Slab);
            int[] bim = { 2, 2, 5 }, twice = { 2, 2, 5, -1, 3, 3, 6 };
            Hazard Play(Game g, int[] tune, float beat, float speed, bool ranks = false, int second = 0) => Organ.Create(g.HazardRoot, basalt, tune, beat, speed, ranks, second);

            l.Add(new WaveStep(new WaveSpec { Pattern = "1111111111111", Streams = 2, SpinTurns = 1.6f, DiveEvery = 2.2f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Bom, bom, BIM", 1.6f));
            l.Add(new HazardStep().Add(0.1f, g => Play(g, bim, 0.95f, 32f)).Add(3.6f, g => Play(g, bim, 0.8f, 33f)));
            l.Add(new BannerStep("", "Low on the left, high at the top", 1.8f));
            l.Add(Do(0.1f, g => Play(g, twice, 0.75f, 34f)));
            l.Add(new TogetherStep(
                Do(1.2f, g => Play(g, new[] { 2, -1, 5, -1, 2, -1, 6, -1, 2, -1, 3, -1, 1 }, 0.75f, 34f)),
                new WaveStep(new WaveSpec { Pattern = "1G11G11G11G1", Streams = 3, SpinTurns = -1.5f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 2f, FireEvery = 2.3f, ShotSpeed = 16.5f, TimeLimit = 17f })));
            // The moment: round the long bend the whole canyon is playing it.
            l.Add(new BannerStep("", "Listen", 1.5f));
            l.Add(Do(0.1f, g => Play(g, Tune, 0.62f, 36f, true)));
            StageKit.Breather(l, "Half its takings - free points", -1.8f, 14);
            l.Add(new BannerStep("", "Once more, with both hands!", 1.7f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Play(g, new[] { 2, 3, 5, 2, 1, 6, 2 }, 0.62f, 38f, false, 3))
                .Add(5.4f, g => Obstacles.Columns(g.HazardRoot, basalt, 36f, 0.16f, 0.7f, 0.5f, 0.24f, NoteAngle(0), NoteAngle(1), NoteAngle(2), NoteAngle(3), NoteAngle(4)))
                .Add(2.3f, g => Obstacles.Columns(g.HazardRoot, basalt, 36f, 0.16f, 0.7f, 0.5f, 0.24f, NoteAngle(7), NoteAngle(6), NoteAngle(5), NoteAngle(4), NoteAngle(3)))
                .Add(2.2f, g => Play(g, new[] { 2, 2, 5, 3, 3, 6, 5, 4, 3, 2 }, 0.55f, 38f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "2G112G112G112G11", Streams = 4, SpinTurns = 1.8f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 20f }));
            StageKit.BossFight(l, 39, "It takes requests");
            return l;
        }

        // ---------------------------------------------------------------- 40

        static LevelDef Lull()
        {
            LevelDef l = StageKit.Open(40);
            l.Theme.Background = new Color(0.055f, 0.045f, 0.11f);
            l.Theme.Fog = new Color(0.16f, 0.12f, 0.26f);
            l.Theme.FogEnd = 165f;
            Color warm = new Color(1f, 0.8f, 0.42f);
            // S speaks and is solid, . is only light; the first is where you are, the rest go round from there.
            Hazard Say(Game g, string who, float speed, float spin = 0f) => Voices.Create(g.HazardRoot, g.Player.Angle, who, speed, spin, warm);

            l.Add(new WaveStep(new WaveSpec { Pattern = "9999999999", Streams = 2, SpinTurns = 1f, EnterTime = 3.3f, DiveEvery = 2.8f, FireEvery = 99f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "The lights that speak are solid - the silent ones are only light", 2.6f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Say(g, "S  .  .  ", 24f))
                .Add(2.4f, g => Say(g, "S . . S . . ", 24f))
                .Add(2.6f, g => Say(g, "SS.SS.SS.", 24f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.5f, g => Say(g, "SS.S.S.S", 24f)).Add(4f, g => Say(g, "S.SSS.SS", 24f, 0.25f)).Add(4f, g => Say(g, "SS.SSS.S", 25f, -0.25f)),
                new WaveStep(new WaveSpec { Pattern = "959959959959", Streams = 3, SpinTurns = -1.1f, EnterTime = 3.2f, FormationSpin = 0.2f, DiveEvery = 2.5f, FireEvery = 2.9f, ShotSpeed = 14.5f, TimeLimit = 18f })));
            // The moment: the fog clears.
            l.Add(new BannerStep("", "The fog clears", 1.8f));
            l.Add(new TogetherStep(
                Do(0.1f, g => FarthingMirage.Create(g.HazardRoot)),
                new HazardStep().Add(7f, g => Say(g, "S...S...", 22f)).Add(4.2f, g => Say(g, "SSSS.SSSS.", 24f))));
            StageKit.Breather(l, "Supper's on the table - free points", 1.2f, 14);
            l.Add(new BannerStep("", "They all say your name", 1.8f));
            l.Add(new TogetherStep(
                new HazardStep().Add(0.2f, g => Pull.Create(g.HazardRoot, 0.8f, 6.5f, warm)).Add(7f, g => Pull.Create(g.HazardRoot, -0.9f, 6.5f, warm)),
                new HazardStep()
                    .Add(0.6f, g => Say(g, "SSS.SSSS.S", 26f, 0.35f))
                    .Add(2.5f, g => Say(g, "SS.SSSS.SS", 26f, -0.35f))
                    .Add(2.5f, g => Say(g, "SSSS.SSSSS", 26f))
                    .Add(2.5f, g => Say(g, "S.SSSSS.SS", 27f, 0.45f))
                    .Add(2.4f, g => Say(g, "SSS.SSSSSS", 27f, -0.45f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "09959995999599", Streams = 4, SpinTurns = 1.3f, TwoRings = true, EnterTime = 3f, FormationSpin = 0.25f, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 20f }));
            StageKit.BossFight(l, 40, "It has a lovely voice. It isn't its own");
            return l;
        }
    }

    // ================================================================ what only these stages have

    /// <summary>The Tuning Cut's echo: it notes where you are, and so many seconds later a slab off the wall has come down
    /// just there. Keep moving, and not back the way you came.</summary>
    public sealed class Echo : Hazard
    {
        float seconds, every, delay, age, next = 0.1f;
        ObstacleLook look;
        int said;

        public static Echo Create(Transform parent, float seconds, float every, float delay, ObstacleLook look)
        {
            var go = new GameObject("Echo");
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<Echo>();
            e.seconds = seconds; e.every = every; e.delay = delay; e.look = look;
            return e;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            if (age > seconds + delay) { Remove(); return; }
            next -= dt;
            if (next > 0f || age > seconds || !game.Player.Alive) return;
            next += every;
            game.AddHazard(EchoRock.Create(transform.parent, game.Player.Angle, delay, look, said));
            AudioHub.I.Play(Sfx.Hit, 0.45f, Mathf.Max(0.45f, 1.1f - 0.09f * (said++ % 7)));       // a little lower each time
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>One slab the echo knocked loose: it leaves the canyon wall behind the veil and swings in onto the ring.</summary>
    public sealed class EchoRock : Hazard
    {
        const float Radius = 0.25f;
        float angle, left, speed;
        Transform model;
        MeshRenderer[] hot;
        MeshRenderer ember;
        Color edge;
        Vector3 spin;
        bool cracked;

        public static EchoRock Create(Transform parent, float angle, float delay, ObstacleLook look, int seed)
        {
            var go = new GameObject("Echo Rock");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<EchoRock>();
            r.angle = angle; r.left = delay; r.speed = 124f / delay;     // so it always sets out behind the veil
            r.edge = look.Edge; r.spin = new Vector3(50f + seed % 3 * 30f, 80f, 40f);
            r.model = new GameObject("Slab").transform;
            r.model.SetParent(go.transform, false);
            MeshKit.Child(r.model, "Rock", MeshKit.Ico(2.1f, 1, 0.3f, seed % 6), Look.Lit(Color.Lerp(look.Body, new Color(1f, 0.85f, 0.8f), 0.5f), 0.22f), Vector3.zero, new Vector3(seed * 50f, seed * 70f, 0f)).transform.localScale = new Vector3(1.1f, 0.8f, 0.9f);
            r.hot = new MeshRenderer[9];
            for (int i = 0; i < r.hot.Length; i++)
            {
                // Cracks lying in its skin, all the way round, white hot at the edges.
                float up = 1f - 2f * (i + 0.5f) / r.hot.Length, round = i * 2.4f, flat = Mathf.Sqrt(1f - up * up);
                var way = new Vector3(Mathf.Cos(round) * flat, up, Mathf.Sin(round) * flat);
                Transform c = MeshKit.Child(r.model, "Crack", MeshKit.Octa(0.16f, 1.25f, 0.5f), Look.Glow(look.Edge, 2.4f), Vector3.Scale(way, new Vector3(1.95f, 1.45f, 1.6f)), Vector3.zero).transform;
                c.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, i * 55f);
                r.hot[i] = c.GetComponent<MeshRenderer>();
            }
            r.ember = MeshKit.Child(go.transform, "Ember", Look.HaloCard, Look.Halo(look.Edge, 0.5f), new Vector3(0f, 0f, 1.5f), Vector3.zero, 9f).GetComponent<MeshRenderer>();
            for (int i = 0; i < 3; i++)
                MeshKit.Child(go.transform, "Chip", MeshKit.Ico(0.45f, 0, 0.3f, i), Look.Lit(look.Body, 0.1f), new Vector3(Mathf.Cos(i * 2.1f) * 2.7f, Mathf.Sin(i * 2.1f) * 2.7f, 2f + i), Vector3.zero);
            r.Place();
            return r;
        }

        float Z => left * speed;

        void Place()
        {
            // Out on the wall while it is far off; over your old place well before it lands.
            float z = Z, wall = Tunnel.EaseInOut((z - 22f) / 60f);
            var d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Vector3 p = d * Mathf.Lerp(Tunnel.ConeRadius(Mathf.Clamp(z, 0f, 60f)), 17f, wall);
            if (Railscape.I != null) p += Railscape.I.Bend(Mathf.Max(0f, z)) * wall;
            transform.position = new Vector3(p.x, p.y, z);
        }

        public override void Tick(float dt, Game game)
        {
            left -= dt;
            Place();
            model.Rotate(spin * dt, Space.Self);
            float dim = PassDim(Z) * (left < 0.8f ? 0.75f + 0.35f * Mathf.Sin(left * 30f) : 0.9f);
            foreach (MeshRenderer m in hot) Look.Fade(m, edge * 2.4f * dim, Color.black, 0.999f);
            Look.Fade(ember, edge * 0.55f * dim, Color.black, Mathf.Min(Mathf.Clamp01((90f - Z) / 40f), 0.999f));
            if (!cracked && left < 1.9f) { cracked = true; Effects.I.Debris(transform.position, new Color(0.6f, 0.5f, 0.7f), 5); AudioHub.I.Play(Sfx.Boom, 0.35f, 0.6f); }
            if (Cross(game, Z, 1.7f) == Pass.Cleared) game.AddScore(100, game.Player.Position);
            if (Z < -14f) Remove();
        }

        protected override bool Touches(Vector2 p, float hull) => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Radius + hull;
        public override bool Threatens(float a, float within) => left < within && left > -0.1f && Mathf.Abs(Tunnel.Delta(angle, a)) < Radius + 0.12f;

        public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (Z > 24f || prevZ > Z || z < Z || Mathf.Abs(Tunnel.Delta(angle, a)) > Radius) return false;
            Effects.I.Sparks(transform.position, edge, 2);
            return true;
        }
    }

    /// <summary>
    /// Glowworm threads hung across the tunnel here and there. They don't kill: one that brushes the ship comes away with it
    /// and drags, for a second and a half or until a roll shakes it off.
    /// </summary>
    public sealed class StickyThreads : Hazard
    {
        const float Held = 1.6f, Share = 0.42f, Reach = 0.1f;
        static StickyThreads holding;       // one lot at a time
        static readonly Color Pale = new Color(0.35f, 0.9f, 1f);

        float[] xs;
        float z, speed, stuck, was, clock;
        Transform curtain, tangle;
        Transform[] cords;

        public static StickyThreads Create(Transform parent, float speed, float[] xs)
        {
            var go = new GameObject("Sticky Threads");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<StickyThreads>();
            s.xs = xs; s.speed = speed; s.z = SpawnZ;
            s.curtain = new GameObject("Curtain").transform;
            s.curtain.SetParent(go.transform, false);
            s.cords = new Transform[xs.Length];
            for (int i = 0; i < xs.Length; i++)
            {
                Transform c = s.cords[i] = new GameObject("Thread").transform;
                c.SetParent(s.curtain, false);
                c.localPosition = new Vector3(xs[i], 0f, 0f);
                MeshKit.Child(c, "Silk", MeshKit.Box(new Vector3(0.012f, 4.4f, 0.012f)), Look.Glow(Pale, 0.8f), new Vector3(0f, 0.9f, 0f), Vector3.zero);
                for (int k = 0; k < 11; k++)
                    MeshKit.Child(c, "Light", MeshKit.Octa(0.026f, 0.045f, 0.026f), Look.Glow(Pale, k % 3 == 0 ? 2.6f : 1.5f), new Vector3(0f, -1.2f + k * 0.26f + 0.06f * Mathf.Sin(k * 5f + i), 0f), Vector3.zero);
            }
            s.tangle = new GameObject("Tangle").transform;
            s.tangle.SetParent(go.transform, false);
            for (int k = 0; k < 3; k++)
            {
                Transform t = new GameObject("Strand").transform;
                t.SetParent(s.tangle, false);
                t.localRotation = Quaternion.Euler(0f, 0f, (k - 1) * 16f);
                MeshKit.Child(t, "Silk", MeshKit.Pyramid(4, 0.09f, 7f), Look.Glow(Pale, 1.4f), new Vector3((k - 1) * 0.5f, 0f, 0.2f), Vector3.zero);     // runs to a point
                for (int b = 1; b < 5; b++) MeshKit.Child(t, "Light", MeshKit.Octa(0.13f, 0.2f, 0.13f), Look.Glow(Pale, 2.4f), new Vector3((k - 1) * 0.5f, b * 1.1f, 0.1f), Vector3.zero);
            }
            s.tangle.gameObject.SetActive(false);
            s.Draw();
            return s;
        }

        void Draw()
        {
            curtain.localPosition = new Vector3(0f, 0f, z);
            curtain.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            for (int i = 0; i < cords.Length; i++) cords[i].localRotation = Quaternion.Euler(0f, 0f, 1.6f * Mathf.Sin(clock * 1.4f + i));
        }

        public override void Tick(float dt, Game game)
        {
            float before = z;
            z -= speed * dt;
            clock += dt;
            Draw();
            PlayerShip ship = game.Player;
            if (before > 0f && z <= 0f && ship.Alive && !ship.Rolling)
                foreach (float x in xs)
                    if (Mathf.Abs(ship.Position.x / Tunnel.RingRadius - x) < Reach)
                    {
                        holding = this; stuck = Held; was = ship.Angle;
                        AudioHub.I.Play(Sfx.Flick, 0.8f, 0.5f);
                        Effects.I.Sparkle(ship.Position, Pale, 10);
                        break;
                    }
            if (stuck > 0f) Hold(dt, ship);
            if (z < -12f && curtain.gameObject.activeSelf) curtain.gameObject.SetActive(false);
            if (z < -12f && stuck <= 0f) Remove();
        }

        void Hold(float dt, PlayerShip ship)
        {
            stuck -= dt;
            if (holding != this || !ship.Alive || ship.Rolling)
            {
                if (ship.Rolling) { Effects.I.Sparkle(ship.Position, Pale, 14); AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.6f); }
                stuck = 0f;
            }
            else if (dt > 0f)
            {
                float turned = Tunnel.Delta(was, ship.Angle) / dt;
                ship.Drift(Mathf.Clamp(turned * (Share - 1f), -6f, 6f), dt);
                was = ship.Angle;
            }
            tangle.gameObject.SetActive(stuck > 0f);
            tangle.position = ship.Position;
            tangle.localRotation = Quaternion.Euler(0f, 0f, 9f * Mathf.Sin(clock * 9f));
            tangle.localScale = new Vector3(1f, Mathf.Clamp01(stuck * 2f), 1f);
        }

        /// <summary>Better missed, but never at the cost of hitting something.</summary>
        public override bool Threatens(float angle, float within)
        {
            if (z < 0f || z > speed * within) return false;
            foreach (Hazard h in Game.I.HazardsView) if (h is Obstacle o && !o.Dead && o.Near(within + 0.5f)) return false;
            foreach (float x in xs) if (Mathf.Abs(Mathf.Cos(angle) - x) < Reach + 0.02f) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// The falls' set piece: the cavern wall comes up covered in blue lights, and along it they go out, from far off toward
    /// you, in the path of something with long thin legs. Where the wall goes dark is where the next leg comes down.
    /// </summary>
    public sealed class WalkingDark : Hazard
    {
        const int Rows = 11, Round = 20;
        const float Gap = 13f, Speed = 28f, First = 5f, Between = 0.85f, LegSpeed = 38f;
        const int Steps = 11;
        static readonly Color Blue = new Color(0.25f, 0.8f, 1f);

        sealed class Light { public Transform T; public MeshRenderer R; public float Angle, Radius, Z, On = 1f; }
        readonly List<Light> lights = new List<Light>();
        readonly List<(float angle, float born)> legs = new List<(float, float)>();
        ObstacleLook look;
        float age;
        int steps;

        public static WalkingDark Create(Transform parent, ObstacleLook look)
        {
            var go = new GameObject("Walking Dark");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WalkingDark>();
            w.look = look;
            for (int i = 0; i < Rows; i++)
                for (int k = 0; k < Round; k++)
                {
                    var l = new Light { Angle = (k + 0.5f * (i % 2)) * Tunnel.TwoPi / Round + Random.Range(-0.05f, 0.05f), Radius = Random.Range(12.5f, 16.5f), Z = 142f + i * Gap + Random.Range(-4f, 4f) };
                    l.T = new GameObject("Glowworm").transform;
                    l.T.SetParent(go.transform, false);
                    l.R = MeshKit.Child(l.T, "Light", MeshKit.Octa(0.42f, 0.7f, 0.42f), Look.Glow(Blue, 2f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                    MeshKit.Child(l.T, "Thread", MeshKit.Pyramid(4, 0.06f, 3.4f), Look.Lit(Blue * 0.5f, 0.3f), new Vector3(0f, 0.4f, 0f), Vector3.zero);
                    w.lights.Add(l);
                }
            return w;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            float last = First + Steps * Between;
            if (steps < Steps && age >= First + steps * Between)
            {
                // Left leg, right leg: one of each pair feels for you, the other goes where it means to.
                float a = steps % 2 == 0 ? game.Player.Angle : game.Player.Angle + (steps % 4 == 1 ? 1.1f : -1.1f);
                legs.Add((a, age));
                game.AddHazard(Leg(a));
                if (steps >= 6) { legs.Add((a + Mathf.PI, age)); game.AddHazard(Leg(a + Mathf.PI)); }
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.45f + 0.04f * steps);
                steps++;
            }
            bool any = false;
            foreach (Light l in lights)
            {
                l.Z -= Speed * dt;
                if (l.Z < Tunnel.CameraZ - 6f)
                {
                    if (age < last - 1.5f) l.Z += Rows * Gap + 20f;      // round again, behind the veil
                    else { if (l.T.gameObject.activeSelf) l.T.gameObject.SetActive(false); continue; }
                    l.On = 1f;
                }
                any = true;
                foreach ((float angle, float born) in legs)
                {
                    float at = SpawnZ - (age - born) * LegSpeed;
                    if (at > -30f && l.Z > at - 12f && Mathf.Abs(Tunnel.Delta(angle, l.Angle)) < 0.62f) l.On = Mathf.Min(l.On, 0.99f);
                }
                if (l.On < 1f) l.On = Mathf.Max(0f, l.On - dt * 7f);
                Vector3 p = new Vector3(Mathf.Cos(l.Angle) * l.Radius, Mathf.Sin(l.Angle) * l.Radius, l.Z);
                l.T.localPosition = p + (Railscape.I != null ? Railscape.I.Bend(l.Z) : Vector3.zero);
                Look.Fade(l.R, Blue * (0.06f + 2f * l.On * (0.8f + 0.2f * Mathf.Sin(age * 3f + l.Angle * 7f))), Color.black, 0.999f);
            }
            if (!any && steps >= Steps) Remove();
        }

        /// <summary>A needle leg, lifted out of the ring until just before it arrives, then stabbed down through it.</summary>
        Obstacle Leg(float a)
        {
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Obstacle o = Obstacle.Create(transform.parent, "Needle Leg", look, LegSpeed, 0.24f, 300);
            o.Bar(d * 0.45f, d * 2.7f, 0.12f, t => new Obstacle.Pose { Shift = d * (1.1f * (1f - Tunnel.EaseOut((0.95f - t) / 0.25f))), Warn = Mathf.Clamp01((1.6f - t) * 2f) });
            Color silver = new Color(0.72f, 0.8f, 0.9f), dark = new Color(0.34f, 0.4f, 0.5f);
            return o.Dress((on, i) =>
            {
                foreach (Transform c in on) if (c.name == "End") c.localScale = Vector3.zero;
                MeshKit.Child(on, "Needle", MeshKit.Pyramid(5, 0.13f, 1.2f), Look.Lit(silver, 0.25f), new Vector3(-0.35f, 0f, 0f), new Vector3(0f, 0f, 90f));
                MeshKit.Child(on, "Knee", MeshKit.Ico(0.2f, 1), Look.Lit(dark, 0.1f), new Vector3(-0.2f, 0f, 0f), Vector3.zero);
                MeshKit.Child(on, "Thigh", MeshKit.Box(new Vector3(2.4f, 0.2f, 0.2f)), Look.Lit(silver, 0.15f), new Vector3(1f, 0f, 0.05f), Vector3.zero);
                for (int k = 0; k < 4; k++) MeshKit.Child(on, "Band", MeshKit.Box(new Vector3(0.05f, 0.23f, 0.23f)), Look.Lit(dark, 0.1f), new Vector3(0.1f + k * 0.3f, 0f, 0.05f), Vector3.zero);
            }, true);
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// The Organ Pipes' tune: a basalt column for every note, thrust out of the wall at that note's place and sounding as it
    /// goes; the high ones, BIM, come right across, and for you. With ranks, pillars stand along both walls of the canyon and
    /// jump and light to the same notes.
    /// </summary>
    public sealed class Organ : Hazard
    {
        const float Lands = 0.8f, Gap = 12f;
        const int Pillars = 15;
        sealed class Pillar { public Transform T; public MeshRenderer Crown; public float X, Z, Jump; public int Note; }

        readonly List<Pillar> pillars = new List<Pillar>();
        ObstacleLook look;
        int[] tune;
        float beat, speed, age;
        int sent, sounded, second;

        /// <summary>second: a second hand, playing this many notes higher at the same time.</summary>
        public static Organ Create(Transform parent, ObstacleLook look, int[] tune, float beat, float speed, bool ranks, int second)
        {
            var go = new GameObject("Organ");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<Organ>();
            o.look = look; o.tune = tune; o.beat = beat; o.speed = speed; o.second = second;
            if (ranks)
                for (int i = 0; i < Pillars; i++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var p = new Pillar { X = s * (14.5f + 2.5f * (i % 3)), Z = 145f + i * Gap + (s > 0 ? Gap * 0.5f : 0f), Note = s < 0 ? i % 4 : 4 + i % 4 };
                        p.T = new GameObject("Pillar").transform;
                        p.T.SetParent(go.transform, false);
                        for (int k = 0; k < 3; k++)
                            MeshKit.Child(p.T, "Basalt", Hex, Look.Lit(new Color(0.62f, 0.52f, 0.8f) * (0.85f + 0.12f * k), 0.12f), new Vector3((k - 1) * 3.6f, -22f - Mathf.Abs(k - 1) * 3f - k, (k % 2) * 2.4f), new Vector3(90f, 0f, 0f)).transform.localScale = new Vector3(2.3f, 2.3f, 44f);
                        p.Crown = MeshKit.Child(p.T, "Crown", Hex, Look.Glow(NoteColor(p.Note), 1f), new Vector3(0f, -0.4f, 2.4f), new Vector3(90f, 0f, 0f)).GetComponent<MeshRenderer>();
                        p.Crown.transform.localScale = new Vector3(2.45f, 2.45f, 1.6f);
                        o.pillars.Add(p);
                    }
            return o;
        }

        static Color NoteColor(int note) => Color.HSVToRGB(Mathf.Repeat(0.88f - note * 0.09f, 1f), 0.75f, 1f);

        static Mesh hex;
        /// <summary>A six-sided column along z, flat at both ends.</summary>
        static Mesh Hex => hex != null ? hex : hex = MeshKit.Arc(0.01f, 1f, 0f, Tunnel.TwoPi, 6, 1f);

        float ArrivesAfter => SpawnZ / speed;

        public override void Tick(float dt, Game game)
        {
            age += dt;
            while (sent < tune.Length && age >= sent * beat)
            {
                int n = tune[sent];
                if (n >= 0)
                {
                    // Low notes keep to their places. BIM comes for wherever you were when it set off, and right across.
                    game.AddHazard(n >= 5 ? Pipe(n, true, game.Player.Angle) : Pipe(n, false, Act04B.NoteAngle(n)));
                    if (second > 0) game.AddHazard(Pipe((n + second) % 8, false, Act04B.NoteAngle(n + second)));
                }
                sent++;
            }
            while (sounded < tune.Length && age >= sounded * beat + ArrivesAfter - Lands)
            {
                int n = tune[sounded++];
                if (n < 0) continue;
                AudioHub.I.Play(Sfx.Ping, 1f, Act04B.NotePitch(n));
                AudioHub.I.Play(Sfx.Boom, n >= 5 ? 0.55f : 0.3f, 0.6f + 0.08f * n);
                foreach (Pillar p in pillars) if (p.Note == n) p.Jump = 1f;
            }
            float ends = tune.Length * beat + ArrivesAfter;
            bool any = false;
            foreach (Pillar p in pillars)
            {
                p.Z -= speed * dt;
                if (p.Z < Tunnel.CameraZ - 8f)
                {
                    if (age < ends - 3.5f) p.Z += Pillars * Gap;
                    else { if (p.T.gameObject.activeSelf) p.T.gameObject.SetActive(false); continue; }
                }
                any = true;
                p.Jump = Mathf.MoveTowards(p.Jump, 0f, dt * 1.6f);
                float up = Tunnel.EaseInOut(p.Jump);
                Vector3 bend = Railscape.I != null ? Railscape.I.Bend(p.Z) : Vector3.zero;
                p.T.localPosition = new Vector3(p.X, -8f + p.Note % 4 * 2.6f + 6.5f * up, p.Z) + bend;
                Look.Fade(p.Crown, NoteColor(p.Note) * (0.75f + 2f * up), Color.black, 0.999f);
            }
            if (age > ends && !any) Remove();
        }

        Obstacle Pipe(int note, bool across, float a)
        {
            float tip = across ? -1.5f : 0.42f, half = across ? 0.2f : 0.25f;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Obstacle o = Obstacle.Create(transform.parent, across ? "Bim" : "Pipe", look, speed, 0.4f, 200);
            o.Bar(d * tip, d * 2.5f, half, t => new Obstacle.Pose
            {
                Shift = d * ((1.6f - tip) * (1f - Tunnel.EaseOut((Lands + 0.12f - t) / 0.22f))), Warn = Mathf.Clamp01((Lands + 0.7f - t) * 3f)
            });
            float len = 2.5f - tip;
            return o.Dress((on, i) =>
            {
                Color c = NoteColor(note);
                for (int k = 0; k < 3; k++)       // three columns grown together, the middle one longest
                {
                    float thin = half * (k == 1 ? 1f : 0.72f), cut = k == 1 ? 0f : 0.22f;
                    Transform col = MeshKit.Child(on, "Basalt", Hex, Look.Lit(Color.Lerp(look.Body, Color.white, 0.08f * k), 0.1f), new Vector3(cut * 0.5f, (k - 1) * half * 0.55f, k == 1 ? -0.02f : 0.12f), new Vector3(0f, 90f, 0f)).transform;
                    col.localScale = new Vector3(thin * 0.75f, thin, len - cut);
                }
                Transform cap = MeshKit.Child(on, "Mouth", Hex, Look.Glow(c, 2.2f), new Vector3(-len * 0.5f, 0f, -0.02f), new Vector3(0f, 90f, 0f)).transform;
                cap.localScale = new Vector3(half * 0.8f, half * 1.05f, 0.12f);
                for (int k = 0; k < 3; k++) MeshKit.Child(on, "Stop", MeshKit.Box(new Vector3(0.05f, half * 1.2f, 0.05f)), Look.Glow(c, 1.6f), new Vector3(-len * 0.5f + 0.35f + k * 0.3f, 0f, -half * 0.8f), Vector3.zero);
            }, true);
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// The Lull's lights, coming in a ring: warm, soft and all alike, except that some are speaking. A speaking one opens and
    /// shuts its mouth, says something, and is as solid as rock; a silent one is only light, and you fly through it.
    /// </summary>
    public sealed class Voices : Hazard
    {
        const float Size = 0.23f;
        static readonly string[] Words = { "Sixpence", "come home", "Tolly", "courier", "come in", "it's late", "supper", "this way" };
        static readonly Color Mouth = new Color(1f, 0.2f, 0.1f);

        sealed class One { public float Angle, Beat; public bool Speaks; public Transform T, Up, Glow; public MeshRenderer Tongue, Halo; }
        readonly List<One> all = new List<One>();
        float left, speed, spin, age, next = 0.4f;
        int word;
        Color warm;

        public static Voices Create(Transform parent, float first, string who, float speed, float spin, Color warm)
        {
            var go = new GameObject("Voices");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<Voices>();
            v.speed = speed; v.spin = spin; v.warm = warm; v.left = SpawnZ / speed; v.word = Random.Range(0, Words.Length);
            for (int i = 0; i < who.Length; i++)
                if (who[i] != ' ') v.all.Add(v.Make(first + i * Tunnel.TwoPi / who.Length, who[i] == 'S', i));
            v.Draw();
            return v;
        }

        One Make(float angle, bool speaks, int i)
        {
            var o = new One { Angle = angle, Speaks = speaks, Beat = 6f + 1.3f * (i % 4) };
            o.T = new GameObject(speaks ? "Speaker" : "Silent").transform;
            o.T.SetParent(transform, false);
            o.Glow = MeshKit.Child(o.T, "Soft", Look.HaloCard, Look.Halo(warm, 1f), new Vector3(0f, 0f, -0.05f), Vector3.zero, speaks ? 0.95f : 1.15f).transform;
            o.Halo = o.Glow.GetComponent<MeshRenderer>();
            if (!speaks)
            {
                MeshKit.Child(o.T, "Wick", MeshKit.Ico(0.045f, 1), Look.Glow(warm, 1.6f), Vector3.zero, Vector3.zero);
                return o;
            }
            // A round warm face, eyes shut, singing; the red round it is what tells you it is there to be hit.
            o.Up = MeshKit.Child(o.T, "Face", MeshKit.Ico(Size, 2), Look.Lit(new Color(1f, 0.78f, 0.42f), 0.75f), Vector3.zero, Vector3.zero).transform;
            if (rim == null) rim = MeshKit.Arc(Size * 0.97f, Size * 1.07f, 0f, Tunnel.TwoPi, 26, 0.03f);
            MeshKit.Child(o.T, "Rim", rim, Look.Glow(Mouth, 2.2f), new Vector3(0f, 0f, -0.03f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                if (lash == null) lash = MeshKit.Arc(0.04f, 0.056f, Mathf.PI * 1.1f, Mathf.PI * 0.8f, 7, 0.02f);
                MeshKit.Child(o.T, "Lash", lash, Look.Lit(new Color(0.32f, 0.14f, 0.16f)), new Vector3(s * 0.082f, 0.065f, -0.215f), Vector3.zero);
            }
            o.Tongue = MeshKit.Child(o.T, "Mouth", MeshKit.Ico(0.062f, 1), Look.Glow(new Color(0.75f, 0.06f, 0.05f), 1.2f), new Vector3(0f, -0.075f, -0.2f), Vector3.zero).GetComponent<MeshRenderer>();
            return o;
        }
        static Mesh rim, lash;

        float Z => left * speed;
        float AngleOf(One o, float at) => o.Angle - spin * at;

        void Draw()
        {
            float z = Z, scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z))), near = Mathf.Clamp01((95f - z) / 40f), dim = PassDim(z);
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * scale;
            foreach (One o in all)
            {
                float a = AngleOf(o, left), talk = o.Speaks ? Mathf.Abs(Mathf.Sin(age * o.Beat)) * (0.55f + 0.45f * Mathf.Sin(age * 2.3f + o.Beat)) : 0f;
                o.T.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a) + (o.Speaks ? 0.02f * talk : 0.03f * Mathf.Sin(age * 1.2f + o.Angle)), 0f);
                Look.Fade(o.Halo, warm * ((o.Speaks ? 0.35f + 0.5f * talk : 0.75f) * dim), Color.black, Mathf.Min(near, 0.999f));
                if (!o.Speaks) continue;
                o.Up.localScale = new Vector3(1f - 0.03f * talk, 1f + 0.05f * talk, 1f);
                o.Tongue.transform.localScale = new Vector3(1.1f - 0.35f * talk, 0.18f + 1.25f * talk, 0.6f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            left -= dt;
            age += dt;
            Draw();
            next -= dt;
            if (next <= 0f && Z < 75f && Z > 4f)
            {
                next = 0.38f;
                List<One> talkers = all.FindAll(o => o.Speaks);
                if (talkers.Count > 0)
                {
                    game.Popups.Add((talkers[word % talkers.Count].T.position, Words[word % Words.Length], 0.8f));
                    AudioHub.I.Play(Sfx.Flick, 0.3f, 0.5f + 0.13f * (word % 5));
                    word += 3;
                }
            }
            if (Cross(game, Z, Size * Tunnel.RingRadius * 0.8f) == Pass.Cleared) { game.AddScore(250, game.Player.Position); AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.2f); }
            if (Z < -12f) Remove();
        }

        bool Meets(Vector2 p, float hull, float at)
        {
            foreach (One o in all)
            {
                float a = AngleOf(o, at);
                if (o.Speaks && (p - new Vector2(Mathf.Cos(a), Mathf.Sin(a))).magnitude < Size + hull) return true;
            }
            return false;
        }

        protected override bool Touches(Vector2 p, float hull) => Meets(p, hull, left);
        public override bool Threatens(float angle, float within) => left < within && left > -0.12f && Meets(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), HullHalf / Tunnel.RingRadius + 0.01f, 0f);

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (prevZ > Z || z < Z || !Meets(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.01f, left)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, Z), Mouth, 2);
            return true;
        }
    }

    /// <summary>
    /// The Lull's set piece: Farthing Relay out of the fog, its wheel turning and every window warm, where it cannot be. It
    /// comes close enough to see in; then the windows go out one by one, and what goes by is a dark shape in the fog.
    /// </summary>
    public sealed class FarthingMirage : Hazard
    {
        const float From = 172f, Seconds = 17f;
        readonly List<MeshRenderer> windows = new List<MeshRenderer>(), hull = new List<MeshRenderer>();
        readonly List<Color> tint = new List<Color>();
        static readonly Color Warm = new Color(1f, 0.66f, 0.26f), Shell = new Color(0.86f, 0.8f, 0.82f), Trim = new Color(0.62f, 0.46f, 0.5f);
        Transform wheel, dish;
        float age;
        int dark;

        public static FarthingMirage Create(Transform parent)
        {
            var go = new GameObject("Farthing Relay");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<FarthingMirage>();
            f.Build();
            f.Place();
            return f;
        }

        Transform Put(Transform on, string name, Mesh mesh, Color c, Vector3 at, Vector3 turn = default)
        {
            MeshRenderer r = MeshKit.Child(on, name, mesh, Look.Lit(c, 0.5f), at, turn).GetComponent<MeshRenderer>();
            hull.Add(r); tint.Add(c);
            return r.transform;
        }
        void Window(Transform on, Vector3 at, float degrees = 0f, float size = 0.8f) =>
            windows.Add(MeshKit.Child(on, "Window", MeshKit.Box(new Vector3(size * 1.3f, size * 1.6f, 0.3f)), Look.Glow(Warm, 2.2f), at, new Vector3(0f, 0f, degrees)).GetComponent<MeshRenderer>());

        void Build()
        {
            // The house: a stubby tower with a lit porch, a chimney and rows of windows.
            Put(transform, "Tower", MeshKit.Prism(8, 5.5f, 9f, 0.39f), Shell, Vector3.zero);
            Put(transform, "Collar", MeshKit.Prism(8, 6.4f, 2f, 0.39f), Trim, new Vector3(0f, 0f, 1.5f));
            Put(transform, "Upper", MeshKit.Box(new Vector3(6.5f, 7f, 6f)), Shell, new Vector3(0f, 7.5f, 0f));
            Put(transform, "Roof", MeshKit.Pyramid(4, 5.8f, 4f), Trim, new Vector3(0f, 11f, 0f), new Vector3(0f, 45f, 0f));
            Put(transform, "Chimney", MeshKit.Box(new Vector3(1.1f, 4f, 1.1f)), Shell, new Vector3(2.4f, 13f, 0f));
            Put(transform, "Mast", MeshKit.Box(new Vector3(0.35f, 14f, 0.35f)), Trim, new Vector3(-2.6f, 17f, 0f));
            for (int x = -1; x <= 1; x++) for (int y = 0; y < 2; y++) Window(transform, new Vector3(x * 1.9f, 6f + y * 2.8f, -3.1f), 0f, 1f);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; Window(transform, new Vector3(Mathf.Cos(a) * 3.4f, Mathf.Sin(a) * 3.4f, -5.2f), 0f, 1.1f); }
            // The wheel it turns in, windows all round.
            wheel = new GameObject("Wheel").transform;
            wheel.SetParent(transform, false);
            Put(wheel, "Rim", MeshKit.Arc(15.5f, 18.5f, 0f, Tunnel.TwoPi, 32, 3.4f), Shell, new Vector3(0f, 0f, 3f));
            Put(wheel, "Rail", MeshKit.Arc(18.5f, 19.3f, 0f, Tunnel.TwoPi, 32, 1.4f), Trim, new Vector3(0f, 0f, 3f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Put(wheel, "Spoke", MeshKit.Box(new Vector3(11f, 1f, 1f)), Trim, new Vector3(Mathf.Cos(a) * 10.5f, Mathf.Sin(a) * 10.5f, 3f), new Vector3(0f, 0f, a * Mathf.Rad2Deg));
            }
            for (int i = 0; i < 28; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 28f;
                if (i % 7 != 6) Window(wheel, new Vector3(Mathf.Cos(a) * 17f, Mathf.Sin(a) * 17f, 1.2f), a * Mathf.Rad2Deg);
            }
            dish = new GameObject("Dish").transform;
            dish.SetParent(transform, false);
            dish.localPosition = new Vector3(-2.6f, 24f, 0f);
            Put(dish, "Bowl", MeshKit.Prism(12, 3.4f, 0.7f), Shell, Vector3.zero, new Vector3(-20f, 25f, 0f));
            Put(dish, "Horn", MeshKit.Pyramid(4, 0.4f, 2.6f), Trim, new Vector3(0f, 0f, -0.6f), new Vector3(-90f, 0f, 0f));
        }

        float K => age / Seconds;

        void Place()
        {
            // Slowly up out of the fog, a long look at it, then past on the left, well outside the ring.
            float z = Mathf.Lerp(From, 48f, Tunnel.EaseOut(K / 0.62f)) - 96f * Mathf.Pow(Mathf.Clamp01((K - 0.55f) / 0.45f), 2f);
            Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) * 0.5f : Vector3.zero;
            transform.position = new Vector3(Mathf.Lerp(-7f, -39f, Tunnel.EaseInOut((K - 0.45f) / 0.5f)), 3f, z) + bend;
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            Place();
            wheel.localRotation = Quaternion.Euler(0f, 0f, age * 9f);
            dish.localRotation = Quaternion.Euler(0f, 40f * Mathf.Sin(age * 0.5f), 0f);
            int off = Mathf.FloorToInt(windows.Count * Mathf.Clamp01((K - 0.5f) / 0.32f));
            while (dark < off)
            {
                windows[dark].sharedMaterial = Look.Lit(new Color(0.05f, 0.05f, 0.09f));
                if (dark++ % 3 == 0) AudioHub.I.Play(Sfx.Ping, 0.35f, 0.5f);
            }
            float left = 1f - 0.75f * Mathf.Clamp01((K - 0.55f) / 0.3f);
            if (left < 1f) for (int i = 0; i < hull.Count; i++) Look.Fade(hull[i], tint[i], tint[i] * 0.5f, left);
            if (K >= 1f) Remove();
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
