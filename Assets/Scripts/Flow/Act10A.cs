using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 91 to 95, the first half of act 10, THE SLOW (RSG-T142). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Stage 93 is hand-made, in Levels. The obstacles and
    /// sights only these stages have are below: set honey, remembered shelves, calls, and a bridge that is part time.
    /// </summary>
    public static class Act10A
    {
        const float Pi = Mathf.PI;
        static float Me(Game g) => g.Player.Angle;

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 91: return AmberMile();
                case 92: return YesterdaysCanyon();
                // 93  PRISM HALLS, boss KALEIDOSCOPE (hand-made already, in Levels; a case here would replace it)
                case 94: return ElevenThousandCalls();
                case 95: return BridgeThatWasnt();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<FlyInAmber>(91, "bubbles of slow time that hold every shot, then let them all go at once");
            BossCatalog.Add<HaypennyEarlier>(92, "flies and fires exactly what you did ten seconds ago");
            BossCatalog.Add<AnsweringMachine>(94, "plays an attack, clicks, and plays it backwards from the far side");
            BossCatalog.Add<LastWinder>(95, "winds the distance in and out, so what was far is suddenly near");
        }

        // ---------------------------------------------------------------- 91

        /// <summary>
        /// Stage 91: slabs of honey cross the ring. Their skirts are only slow; their hearts have set hard, and creep round
        /// after you while you crawl. Halfway, a ship hangs alongside in the middle of blowing up.
        /// </summary>
        static LevelDef AmberMile()
        {
            Color honey = new Color(1f, 0.62f, 0.14f);
            LevelDef l = StageKit.Open(91);
            SetHoney Honey(Game g, float at, float rate, float hold, int count = 1, float core = 17f, float skirt = 48f)
                => SetHoney.Create(g.HazardRoot, honey, at, count, core, skirt, rate, hold);

            // Wasps, in no hurry at all.
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJJJBJJJJBJJJJBJ", Streams = 2, SpinTurns = 0.8f, EnterTime = 3.8f, FormationSpin = 0.12f, DiveEvery = 2.6f, DiveTime = 2.7f, FireEvery = 3.2f, ShotSpeed = 11f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "Slow at the edges. Solid in the middle.", 1.9f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Honey(g, Me(g) + 1.25f, 0f, 2.2f))
                .Add(3.4f, g => Honey(g, Me(g) - 0.75f, 0.45f, 3f))
                .Add(4.2f, g => Honey(g, Me(g) + Pi * 0.5f, -0.5f, 3.4f, 2)));
            // Then with company: the honey herds you, the enemies don't.
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1.4f, g => Honey(g, Me(g) + 1f, -0.7f, 4.4f))
                    .Add(5.6f, g => Honey(g, Me(g) - 1f, 0.7f, 4.4f)),
                new WaveStep(new WaveSpec { Pattern = "JJWJBJWJJWJBJWJJW", Streams = 3, SpinTurns = -1.3f, FormationSpin = -0.3f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 14f, TimeLimit = 17f })));
            // The moment.
            l.Add(new BannerStep("", "He hasn't noticed yet", 2.2f));
            l.Add(new HazardStep()
                .Add(0f, g => MidExplosion.Hang(g.HazardRoot))
                .Add(1.6f, g => FrozenBlast(g, 0.4f))
                .Add(4.7f, g => FrozenBlast(g, 1.5f)));
            StageKit.Breather(l, "Loose change, set in amber", 1.2f);
            l.Add(new BannerStep("", "It's running!", 1.5f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Honey(g, Me(g) + Pi * 0.5f, 0.85f, 4f, 2, 15f, 42f))
                .Add(5.2f, g => Honey(g, Me(g) + Pi / 3f, -0.75f, 4.2f, 3, 12f, 30f))
                .Add(5.4f, g => Honey(g, Me(g) + Pi, 1.15f, 4f, 1, 38f, 60f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJBJJWJJBJJWJJBJJWJJ", Streams = 4, SpinTurns = 1.5f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 1.6f, FireEvery = 2.1f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 91, "Something has been about to land for years");
            return l;
        }

        /// <summary>The plates blown off the ship, stopped dead across the lane: solid, with one wide way between them.</summary>
        static Obstacle FrozenBlast(Game g, float turn)
        {
            var look = new ObstacleLook { Skin = Skin.Slab, Body = new Color(0.5f, 0.5f, 0.55f), Trim = new Color(0.8f, 0.3f, 0.12f) };
            Obstacle o = Obstacle.Create(g.HazardRoot, "Frozen Blast", look, 34f, 0.14f, 350);
            Obstacle.Motion creep = t => new Obstacle.Pose { Turn = -0.05f * t, Warn = Mathf.Clamp01(1.4f - t) };
            for (int i = 0; i < 6; i++)
            {
                float a = Me(g) + turn + 0.62f + i * 0.78f, r = 0.86f + 0.2f * (i % 2);
                Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                float lean = a + (i % 3 - 1) * 0.6f;
                Vector2 d = new Vector2(Mathf.Cos(lean), Mathf.Sin(lean)) * (0.3f + 0.08f * (i % 3));
                o.Bar(at - d, at + d, 0.11f + 0.03f * (i % 2), creep);
            }
            return o.Stay(1.6f);
        }

        // ---------------------------------------------------------------- 92

        /// <summary>
        /// Stage 92: the first canyon as it is remembered. Each shelf is in two places, swapping; the one with edges is the
        /// one that's there, and the last swap comes just over a second before it reaches you.
        /// </summary>
        static LevelDef YesterdaysCanyon()
        {
            LevelDef l = StageKit.Open(92);
            ObstacleLook rock = ObstacleLook.Of(92, Skin.Stone);
            Hazard Shelf(Game g, float speed, float away, params float[] angleHalf) => Remembered.Shelf(g, rock, speed, away, angleHalf);

            l.Add(new WaveStep(new WaveSpec { Pattern = "DDDGDDDGDDDGDDDG", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.4f, FormationSpin = 0.4f, DiveEvery = 1.9f, FireEvery = 3f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Trust the ones with edges", 1.9f));
            // Left, then right, then breathe in.
            l.Add(new HazardStep()
                .Add(0.2f, g => Shelf(g, 34f, Pi, Pi, 78f))
                .Add(3f, g => Shelf(g, 34f, Pi, 0f, 78f))
                .Add(3f, g => Shelf(g, 34f, Pi * 0.5f, Pi, 58f, 0f, 58f)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1.5f, g => Shelf(g, 36f, Pi, Me(g), 70f))
                    .Add(3.2f, g => Shelf(g, 36f, 1.7f, Me(g) + 1.2f, 60f))
                    .Add(3.2f, g => Shelf(g, 36f, -1.7f, Me(g) - 1.2f, 60f))
                    .Add(3.2f, g => Shelf(g, 36f, Pi * 0.5f, Me(g), 52f, Me(g) + Pi, 52f)),
                new WaveStep(new WaveSpec { Pattern = "DWGDWDWGDWDWGDWD", Streams = 3, SpinTurns = -1.7f, FormationSpin = -0.45f, DiveEvery = 1.7f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 18f })));
            // The moment: nothing else in the sky.
            l.Add(new WaitStep(0.6f));
            l.Add(new HazardStep().Add(0.2f, g => Oncoming.Fly(g.HazardRoot)));
            StageKit.Breather(l, "Penny Canyon, and the pennies are still in it", -1.9f);
            l.Add(new BannerStep("", "I know this bend!", 1.5f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Shelf(g, 40f, Pi, Pi * 0.5f, 78f))
                .Add(2.1f, g => Shelf(g, 40f, Pi, -Pi * 0.5f, 78f))
                .Add(2.1f, g => Shelf(g, 40f, Pi / 3f, 0f, 36f, Pi * 2f / 3f, 36f, -Pi * 2f / 3f, 36f))
                .Add(2.3f, g => Shelf(g, 40f, Pi, Me(g), 88f))
                .Add(2.6f, g => Shelf(g, 42f, Pi * 0.5f, Pi * 0.25f, 60f, -Pi * 0.75f, 60f))
                .Add(2.2f, g => Shelf(g, 42f, Pi, Me(g) + 0.6f, 82f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GWWBGWWGWWBGWWGWWBG", Streams = 3, SpinTurns = 1.9f, TwoRings = true, FormationSpin = 0.5f, DiveEvery = 1.4f, FireEvery = 1.8f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 92, "Who's that? She flies like me");
            return l;
        }

        // ---------------------------------------------------------------- 94

        // The calls that kill are broad red bands across the ring itself; the scenery's are thin, far outside it, and are
        // turned down here so the two can't be taken for each other.
        static readonly Color CallRed = new Color(1f, 0.1f, 0.2f);

        /// <summary>
        /// Stage 94: calls strung nose to tail, each a solid red band with a break where she drew breath. The breaks wander
        /// from call to call and the string is a tunnel you thread; the last string is thirty-one years long.
        /// </summary>
        static LevelDef ElevenThousandCalls()
        {
            LevelDef l = StageKit.Open(94);
            l.Theme.Accent = new Color(0.2f, 0.5f, 0.5f);
            l.Theme.Rock = new Color(0.38f, 0.36f, 0.4f);
            var look = new ObstacleLook { Skin = Skin.Slab, Body = new Color(1f, 0.16f, 0.24f), Trim = new Color(1f, 0.5f, 0.45f), Edge = CallRed, Calm = new Color(1f, 0.85f, 0.8f), Alarm = new Color(1f, 0.3f, 0.08f) };

            l.Add(new WaveStep(new WaveSpec { Pattern = "5585558555855585", Streams = 3, SpinTurns = 1f, FormationSpin = 0.25f, DiveEvery = 2.3f, FireEvery = 2.6f, ShotSpeed = 15f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "She stops for breath. Go through there.", 1.9f));
            l.Add(Strings(new HazardStep(), look, 5, 0.9f, 32f, 38f, 0.45f, 0.5f, 0f));
            l.Add(Strings(new HazardStep(), look, 11, 0.52f, 32f, 36f, 0.9f, 0.55f, 0.25f));
            // Two callers at once: the second string follows on with its breaks going the other way.
            l.Add(new TogetherStep(
                Strings(Strings(new HazardStep(), look, 7, 0.55f, 32f, 38f, 0.9f, 0.6f, 0.2f), look, 7, 0.55f, 32f, 38f, -0.9f, 0.6f, 0.2f, 2.6f),
                new WaveStep(new WaveSpec { Pattern = "559855985598559", Streams = 2, SpinTurns = -1.4f, FormationSpin = -0.35f, DiveEvery = 2.4f, FireEvery = 2.7f, ShotSpeed = 15f, TimeLimit = 18f })));
            StageKit.Breather(l, "Ten a second, and every one of them free", 1.5f, 14);
            // The moment: a call for each of thirty-one years.
            l.Add(new BannerStep("", "Listen. She's thirty-two in that one.", 2f));
            l.Add(Years(look));
            l.Add(new WaveStep(new WaveSpec { Pattern = "5985598559855985598", Streams = 3, SpinTurns = 1.8f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.5f, FireEvery = 1.9f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 94, "You have eleven thousand new messages");
            return l;
        }

        /// <summary>A string of calls every so many seconds; from call to call the break wanders by up to sway either way,
        /// step along its path at a time, and each one's break still drifts by drift as it comes.</summary>
        static HazardStep Strings(HazardStep h, ObstacleLook look, int count, float every, float speed, float halfDeg, float sway, float step, float drift, float after = 0.2f)
        {
            float from = 0f;
            for (int i = 0; i < count; i++)
            {
                int k = i;
                h.Add(k == 0 ? after : every, g =>
                {
                    if (k == 0) from = Me(g);
                    return Call(g, look, speed, from + sway * Mathf.Sin(k * step), halfDeg, k % 2 == 0 ? drift : -drift, k, 1f);
                });
            }
            return h;
        }

        /// <summary>One call: a broad solid band of light with a break in it, and her voice standing up all round its rim.</summary>
        static Obstacle Call(Game g, ObstacleLook look, float speed, float breakAt, float halfDeg, float drift, int seed, float strength)
        {
            Material voice = Look.Glow(Color.Lerp(look.Edge, look.Body, 0.4f), 1.3f);
            float half = Pi - halfDeg * Mathf.Deg2Rad;
            return Obstacle.Create(g.HazardRoot, "Call", look, speed, 0.12f, 120)
                .Slice(breakAt + Pi, half, t => new Obstacle.Pose { Turn = -drift * Mathf.Sin(Mathf.Max(0f, t) * 1.8f), Warn = Mathf.Clamp01(1.2f - t) }, 0.8f, 1.2f)
                .Dress((on, _) =>
                {
                    const int n = 26;
                    for (int i = 0; i < n; i++)
                    {
                        float a = Mathf.Lerp(-half, half, (i + 0.5f) / n);
                        float loud = strength * Mathf.Abs(Mathf.Sin(i * 0.9f + seed * 1.7f) * Mathf.Sin(i * 0.37f + seed));
                        MeshKit.Child(on, "Voice", MeshKit.Pyramid(4, 0.5f, 1f), voice, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 1.2f, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f)).transform.localScale = new Vector3(0.06f, 0.04f + 0.26f * loud, 0.06f);
                    }
                });
        }

        /// <summary>Thirty-one calls, one a year: they begin quick, loud and bright, and get slower, deeper in colour and
        /// fainter of voice, until the last is hardly more than a breath.</summary>
        static HazardStep Years(ObstacleLook young)
        {
            const int years = 31;
            var h = new HazardStep();
            float at = 0f;
            for (int i = 0; i < years; i++)
            {
                int year = i;
                float age = i / (years - 1f);
                ObstacleLook look = young.Lit(Color.Lerp(new Color(1f, 0.2f, 0.42f), new Color(0.72f, 0.05f, 0.1f), age));
                look.Body = Color.Lerp(new Color(1f, 0.38f, 0.5f), new Color(0.46f, 0.2f, 0.24f), age);
                look.Trim = Color.Lerp(new Color(1f, 0.85f, 0.7f), new Color(0.75f, 0.75f, 0.8f), age);     // it goes silver
                h.Add(i == 0 ? 0.2f : Mathf.Lerp(0.36f, 0.62f, age), g =>
                {
                    if (year == 0) at = Me(g);
                    if (year == 14) g.ShowBanner("", "She's fifty in that", 1.8f);
                    if (year == 28) g.ShowBanner("", "Sixty-four", 2.2f);
                    return Call(g, look, 32f, at + 1.5f * Mathf.Sin(year * Mathf.Lerp(0.34f, 0.24f, age)), Mathf.Lerp(38f, 44f, age), 0f, year, Mathf.Lerp(1.5f, 0.15f, age));
                });
            }
            return h;
        }

        // ---------------------------------------------------------------- 95

        /// <summary>
        /// Stage 95: decks of light that exist one beat in two, neighbours in turn, their outlines glowing before they are
        /// there. Halfway over are two empty chairs, facing the star.
        /// </summary>
        static LevelDef BridgeThatWasnt()
        {
            LevelDef l = StageKit.Open(95);
            ObstacleLook light = ObstacleLook.Of(95, Skin.Slab);
            light.Body = new Color(0.72f, 0.8f, 1f);
            light.Edge = new Color(1f, 0.36f, 0.06f);

            l.Add(new WaveStep(new WaveSpec { Pattern = "00000000000000", Streams = 2, SpinTurns = 1.2f, FormationSpin = 0.3f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 17f }));
            l.Add(new BannerStep("", "There. Not there. There. Not there.", 2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Decks(g, light, 30f, Me(g) + Pi * 0.5f, 0f, true, 2))
                .Add(2.4f, g => Decks(g, light, 30f, Me(g) + Pi * 0.5f, 0f, false, 2))
                .Add(2.4f, g => Decks(g, light, 32f, Me(g), 0f, true, 3))
                .Add(2.4f, g => Decks(g, light, 32f, Me(g) + Pi * 0.5f, 0.3f, false, 3)));
            // Quarters that stand in the ring and take it in turns: step across on the beat.
            l.Add(new HazardStep()
                .Add(0.2f, g => Quarters(g, light, Me(g) + Pi / 4f, 4, 3.2f, 6.4f)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(1.6f, g => Decks(g, light, 34f, Me(g), 0.4f, false, 3))
                    .Add(2.2f, g => Decks(g, light, 34f, Me(g) + 1f, -0.4f, true, 3))
                    .Add(2.2f, g => Decks(g, light, 34f, Me(g), 0f, true, 4))
                    .Add(2.2f, g => Decks(g, light, 34f, Me(g) + Pi * 0.5f, 0.4f, false, 4)),
                new WaveStep(new WaveSpec { Pattern = "0D0G0D0G0D0G0D0G", Streams = 3, SpinTurns = -1.5f, FormationSpin = -0.4f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 18f })));
            // The moment: nothing to dodge, nothing to shoot.
            l.Add(new WaitStep(0.8f));
            l.Add(new HazardStep().Add(0.2f, g => TwoChairs.Stand(g.HazardRoot)));
            StageKit.Breather(l, "Somebody left the lights on for you", 1.6f);
            l.Add(new BannerStep("", "Mind the gap!", 1.5f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Decks(g, light, 38f, Me(g) + Pi * 0.5f, 0.5f, true, 4))
                .Add(1.9f, g => Decks(g, light, 38f, Me(g), -0.5f, false, 4))
                .Add(1.9f, g => Decks(g, light, 38f, Me(g) + 1f, 0.6f, true, 3))
                .Add(2.6f, g => Quarters(g, light, Me(g) + Pi / 6f, 6, 3f, 6f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "0G00G00G00G00G0", Streams = 4, SpinTurns = 1.6f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.4f, FireEvery = 1.8f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 22f }));
            StageKit.BossFight(l, 95, "Someone is still on watch");
            return l;
        }

        /// <summary>There or not, one beat in two; ghosts brighten just before they are back.</summary>
        static Obstacle.Pose PartTime(float t, float period, float phase, float share, float turn = 0f)
        {
            float u = Mathf.Repeat(phase - t / period, 1f);      // solid while u is under share
            bool there = u < share;
            return new Obstacle.Pose { Turn = turn, Ghost = !there, Warn = there ? 0.6f : Mathf.Clamp01(1f - (1f - u) * period / 0.6f) };
        }

        /// <summary>Parallel decks across the tunnel, every other one real as they arrive: the outer ones, or the inner.</summary>
        static Obstacle Decks(Game g, ObstacleLook look, float speed, float angle, float spin, bool firstIsReal, int count)
        {
            const float period = 1.5f;
            Obstacle o = Obstacle.Create(g.HazardRoot, "Part-time Decks", look, speed, 0.16f, 350);
            Vector2 d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), n = new Vector2(-d.y, d.x);
            float width = 2.3f / count;
            for (int i = 0; i < count; i++)
            {
                float off = (i - (count - 1) * 0.5f) * width, len = Mathf.Sqrt(Mathf.Max(0.2f, 1.9f - off * off)), phase = (i % 2 == 0) == firstIsReal ? 0.25f : 0.75f;
                o.Bar(n * off - d * len, n * off + d * len, width * 0.5f - 0.05f, t => PartTime(t, period, phase, 0.5f, -spin * t));
            }
            return o;
        }

        /// <summary>The ring cut in slices that stand there for some seconds, odd ones and even ones existing in turn.</summary>
        static Obstacle Quarters(Game g, ObstacleLook look, float first, int count, float period, float stay)
        {
            Obstacle o = Obstacle.Create(g.HazardRoot, "Part-time Quarters", look, 34f, 0.16f, 500);
            float slot = Tunnel.TwoPi / count;
            for (int i = 0; i < count; i++)
            {
                float phase = i % 2 == 0 ? 0.62f : 0.12f;
                o.Slice(first + i * slot, slot * 0.5f - 0.06f, t => PartTime(t, period, phase, 0.38f), 0.5f, 1.3f);
            }
            return o.Stay(stay);
        }
    }

    // -------------------------------------------------------------------- what only these stages have

    /// <summary>Something to look at on its way past, harmless and never on the ring (RSG-T142).</summary>
    public abstract class SlowSight : Hazard
    {
        protected float Age, Life;

        protected static T New<T>(Transform parent, string name, float life) where T : SlowSight
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            T s = go.AddComponent<T>();
            s.Life = life;
            s.Build();
            s.Show(0f);
            return s;
        }

        protected abstract void Build();
        protected abstract void Show(float dt);

        public override void Tick(float dt, Game game)
        {
            Age += dt;
            if (Age >= Life) { Remove(); return; }
            Show(dt);
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);

        protected static Transform Node(Transform on, Vector3 at, Vector3 euler = default)
        {
            Transform t = new GameObject("Node").transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.localEulerAngles = euler;
            return t;
        }

        protected static Transform Put(Transform on, Mesh mesh, Material mat, Vector3 at, Vector3 size, Vector3 euler = default)
        {
            Transform t = MeshKit.Child(on, "Bit", mesh, mat, at, euler).transform;
            t.localScale = size;
            return t;
        }

        /// <summary>From behind the veil to a place, a long look at it, and on past the camera.</summary>
        protected static float Visit(float age, float inTime, float hold, float at, float creep)
        {
            if (age < inTime) return Mathf.Lerp(150f, at, Tunnel.EaseOut(age / inTime));
            float z = at - creep * (age - inTime);
            float gone = age - inTime - hold;
            return gone > 0f ? z - 26f * gone * gone : z;
        }
    }

    /// <summary>
    /// Stage 91's slab of honey: it settles on the ring and creeps round it. In its skirts, flat and soft, the ship crawls;
    /// its middle has set hard, dark, with red edges, and kills. The slow part never does.
    /// </summary>
    public sealed class SetHoney : Standing
    {
        const float Share = 0.42f;
        float first, core, skirt, rate, was;
        int count;
        bool known;
        Transform model;

        public static SetHoney Create(Transform parent, Color honey, float at, int count, float coreDeg, float skirtDeg, float rate, float hold)
        {
            SetHoney h = New<SetHoney>(parent, "Set Honey", 2.6f, hold, true);
            h.first = at; h.count = count; h.rate = rate;
            h.core = coreDeg * Mathf.Deg2Rad; h.skirt = skirtDeg * Mathf.Deg2Rad;
            h.model = new GameObject("Model").transform;
            h.model.SetParent(h.transform, false);
            for (int i = 0; i < count; i++) h.Pour(i * Tunnel.TwoPi / count, honey, i);
            h.Draw(0f);
            return h;
        }

        void Pour(float at, Color honey, int seed)
        {
            Transform on = new GameObject("Slab").transform;
            on.SetParent(model, false);
            on.localRotation = Quaternion.Euler(0f, 0f, at * Mathf.Rad2Deg);
            float whole = core + skirt;
            // The skirt: flat, sagging in four long runs that thin out to points, with bubbles in it.
            MeshKit.Child(on, "Bed", MeshKit.Arc(0.78f, 1.24f, -whole, whole * 2f, 26, 0.02f), Look.Lit(honey * 0.42f, 0.3f), new Vector3(0f, 0f, 0.1f), Vector3.zero);
            for (int i = 0; i < 4; i++)
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 3; k++)
                    {
                        float r = 0.84f + 0.11f * i, from = core + skirt * k / 3f, wide = 0.036f * (1f - k * 0.3f), sweep = skirt * (k == 2 ? 0.2f + 0.05f * ((i + seed) % 3) : 0.34f);
                        MeshKit.Child(on, "Run", MeshKit.Arc(r - wide, r + wide, s > 0 ? from : -from - sweep, sweep, 6, 0.03f), Look.Glow(honey, 0.95f - 0.18f * k), new Vector3(0f, 0f, 0.05f), Vector3.zero);
                    }
            for (int i = 0; i < 10; i++)
            {
                float a = (core + skirt * (0.1f + 0.08f * i)) * (i % 2 == 0 ? 1f : -1f), r = 0.86f + 0.31f * Mathf.Repeat(i * 0.618f + seed * 0.3f, 1f);
                MeshKit.Child(on, "Bubble", MeshKit.Ico(1f, 1), Look.Glow(Color.Lerp(honey, Color.white, 0.5f), 0.9f), new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f), Vector3.zero, 0.018f + 0.012f * (i % 3));
            }
            // The heart of it: deep, dark, hard, with something still in it.
            SlowArt.HotSlice(on, 0.6f, 1.36f, core, 0.36f, Look.Lit(new Color(0.34f, 0.14f, 0.03f), 0.35f), new Color(1f, 0.14f, 0.06f));
            for (int i = 0; i < 5; i++)
            {
                float a = core * (i - 2f) * 0.34f, r = 0.72f + 0.5f * Mathf.Repeat(i * 0.618f, 1f);
                MeshKit.Child(on, "Caught", i % 2 == 0 ? MeshKit.Octa(0.1f, 0.03f, 0.05f) : MeshKit.Box(new Vector3(0.12f, 0.05f, 0.05f)), Look.Lit(new Color(0.85f, 0.8f, 0.7f), 0.3f), new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.2f), new Vector3(0f, 0f, 40f * i));
            }
        }

        float AngleAt(float at) => first + rate * Mathf.Clamp(at - WarnTime, 0f, Hold);

        float Off(float angle, float at)
        {
            float best = Mathf.PI;
            for (int i = 0; i < count; i++) best = Mathf.Min(best, Mathf.Abs(Tunnel.Delta(AngleAt(at) + i * Tunnel.TwoPi / count, angle)));
            return best;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            return r > 0.6f - hull && r < 1.36f + hull && Off(Mathf.Atan2(p.y, p.x), at) < core + Mathf.Atan(hull / Mathf.Max(0.1f, r));
        }

        public override void Tick(float dt, Game game)
        {
            base.Tick(dt, game);
            PlayerShip ship = game.Player;
            if (dt <= 0f) return;
            if (!ship.Alive || ship.Rolling) { known = false; return; }
            if (known && Live && Off(ship.Angle, Age) < core + skirt) ship.Drift(-(1f - Share) * Tunnel.Delta(was, ship.Angle) / dt, dt);
            was = ship.Angle;
            known = true;
        }

        protected override void Draw(float dt)
        {
            float k = 1f - Warned01, z = Left01 > 0f ? -14f * Left01 * Left01 : SpawnZ * k * k;
            model.localPosition = new Vector3(0f, 0f, z);
            model.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            model.localRotation = Quaternion.Euler(0f, 0f, AngleAt(Age) * Mathf.Rad2Deg);
        }
    }

    static class SlowArt
    {
        /// <summary>A slice of the ring about +X, with the hot edges that mean it kills.</summary>
        public static void HotSlice(Transform on, float inner, float outer, float half, float depth, Material body, Color edge)
        {
            int segs = Mathf.Max(2, Mathf.CeilToInt(half * 14f));
            float front = -depth * 0.5f;
            Material hot = Look.Glow(edge, 2.4f);
            MeshKit.Child(on, "Slice", MeshKit.Arc(inner, outer, -half, half * 2f, segs, depth), body, Vector3.zero, Vector3.zero);
            foreach (float r in new[] { inner, outer })
                MeshKit.Child(on, "Rim", MeshKit.Arc(r - 0.014f, r + 0.014f, -half, half * 2f, segs, 0.05f), hot, new Vector3(0f, 0f, front), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = half * s, mid = (inner + outer) * 0.5f;
                MeshKit.Child(on, "Edge", MeshKit.Box(Vector3.one), hot, new Vector3(Mathf.Cos(a) * mid, Mathf.Sin(a) * mid, front), new Vector3(0f, 0f, a * Mathf.Rad2Deg)).transform.localScale = new Vector3(outer - inner, 0.03f, 0.06f);
            }
        }
    }

    /// <summary>Stage 91's moment: a ship alongside, in two halves with the fire standing between them, its pilot lifting his
    /// tea. It all moves about as much as a clock hand, until it is behind you and time lets go of it.</summary>
    public sealed class MidExplosion : SlowSight
    {
        const float In = 2.4f, Hang_ = 6.4f;
        Transform nose, tail, fire, bits, arm;
        bool gone;

        public static MidExplosion Hang(Transform parent) => New<MidExplosion>(parent, "Mid Explosion", In + Hang_ + 1.5f);

        protected override void Build()
        {
            Material hull = Look.Lit(new Color(0.78f, 0.82f, 0.9f), 0.25f), red = Look.Lit(new Color(0.85f, 0.2f, 0.1f), 0.25f), dark = Look.Lit(new Color(0.12f, 0.08f, 0.07f), 0.1f);
            Material hot = Look.Glow(new Color(1f, 0.85f, 0.4f), 1.7f), flame = Look.Glow(new Color(1f, 0.34f, 0.03f), 1.3f), glass = Look.Glow(new Color(0.55f, 0.9f, 1f), 0.8f);
            Mesh box = MeshKit.Box(Vector3.one), ball = MeshKit.Ico(1f, 1);
            nose = Node(transform, new Vector3(0f, 0f, -3.1f));
            tail = Node(transform, new Vector3(0f, 0f, 3.1f));
            fire = Node(transform, Vector3.zero);
            bits = Node(transform, Vector3.zero);
            // The front half, still going to work.
            Put(nose, MeshKit.Prism(8, 1.5f, 3f), hull, Vector3.zero, Vector3.one);
            Put(nose, MeshKit.Pyramid(8, 1.5f, 2.6f), hull, new Vector3(0f, 0f, -1.5f), Vector3.one, new Vector3(-90f, 0f, 0f));
            Put(nose, MeshKit.Prism(8, 1.56f, 0.4f), red, new Vector3(0f, 0f, -0.9f), Vector3.one);
            Put(nose, box, dark, new Vector3(0f, 1.4f, 0.1f), new Vector3(1.7f, 0.5f, 2f));
            for (int s = -1; s <= 1; s += 2) Put(nose, box, glass, new Vector3(0.85f * s, 1.95f, -0.5f), new Vector3(0.08f, 0.9f, 0.08f), new Vector3(-20f, 0f, 0f));
            Put(nose, box, glass, new Vector3(0f, 2.36f, -0.35f), new Vector3(1.75f, 0.08f, 0.08f));
            Put(nose, ball, red, new Vector3(0f, 1.9f, 0.2f), new Vector3(0.5f, 0.6f, 0.4f));
            Put(nose, ball, hull, new Vector3(0f, 2.75f, 0.2f), Vector3.one * 0.52f);
            Put(nose, ball, dark, new Vector3(0f, 2.75f, -0.05f), new Vector3(0.42f, 0.3f, 0.4f));
            for (int s = -1; s <= 1; s += 2) Put(nose, ball, glass, new Vector3(0.15f * s, 2.8f, -0.46f), Vector3.one * 0.07f);
            arm = Node(nose, new Vector3(0.5f, 2.05f, 0f));
            Put(arm, box, red, new Vector3(0f, 0f, -0.45f), new Vector3(0.22f, 0.22f, 0.95f));
            Put(arm, box, Look.Glow(Color.white, 1.1f), new Vector3(-0.1f, 0.22f, -0.95f), new Vector3(0.3f, 0.36f, 0.3f));
            // The back half, which has found out.
            Put(tail, MeshKit.Prism(8, 1.5f, 3.2f), hull, Vector3.zero, Vector3.one);
            Put(tail, MeshKit.Prism(8, 1.15f, 0.8f), dark, new Vector3(0f, 0f, 1.9f), Vector3.one);
            for (int s = -1; s <= 1; s += 2)
            {
                Put(tail, box, hull, new Vector3(2.5f * s, 0f, 0.5f), new Vector3(3f, 0.2f, 1.7f), new Vector3(0f, 24f * s, 9f * s));
                Put(tail, box, red, new Vector3(4f * s, 0.4f, 1f), new Vector3(0.22f, 1.3f, 1.7f));
            }
            Put(tail, box, red, new Vector3(0f, 2f, 0.9f), new Vector3(0.2f, 1.9f, 1.4f), new Vector3(24f, 0f, 0f));
            // The fire, stopped: a white-hot middle, petals of flame drawn to points, plates hung on their way out.
            Put(fire, MeshKit.Ico(1.5f, 1, 0.2f, 3), hot, Vector3.zero, Vector3.one);
            for (int i = 0; i < 36; i++)
            {
                float y = 1f - (i + 0.5f) / 18f, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                Vector3 d = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, y * 0.5f).normalized;
                float len = 1.8f + 2f * Mathf.Repeat(i * 0.618f, 1f);
                Put(fire, MeshKit.Pyramid(5, 1f, 1f), i % 3 == 0 ? hot : flame, d * 0.7f, new Vector3(0.5f, len, 0.5f)).localRotation = Quaternion.FromToRotation(Vector3.up, d);
                Transform b = Put(bits, i % 4 == 0 ? MeshKit.Octa(1f, 1f, 1f) : box, i % 4 == 0 ? hot : i % 3 == 0 ? red : hull, d * (3.2f + 2.2f * Mathf.Repeat(i * 0.37f, 1f)),
                    i % 4 == 0 ? new Vector3(0.08f, 0.08f, 0.6f) : new Vector3(0.7f, 0.1f, 0.45f));
                b.localRotation = i % 4 == 0 ? Quaternion.LookRotation(d) : Quaternion.Euler(i * 47f, i * 91f, i * 23f);
            }
            transform.localRotation = Quaternion.Euler(-4f, 24f, -6f);
        }

        protected override void Show(float dt)
        {
            float z = Visit(Age, In, Hang_, 9f, 0.35f), t = Mathf.Clamp01((Age - In) / Hang_);
            Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) : Vector3.zero;
            transform.localPosition = new Vector3(15.5f + bend.x, 1.5f + bend.y, z);
            arm.localRotation = Quaternion.Euler(Mathf.Lerp(28f, -22f, t), 0f, 0f);        // eight seconds from saucer to lip
            float boom = Mathf.Max(0f, Age - In - Hang_ - 0.1f);
            fire.localScale = Vector3.one * (0.9f + 0.12f * t + 5f * boom);
            bits.localScale = Vector3.one * (0.96f + 0.1f * t + 7f * boom);
            nose.localPosition = new Vector3(0f, 0f, -3.1f - 0.25f * t - 9f * boom);
            tail.localPosition = new Vector3(0f, 0f, 3.1f + 0.25f * t + 9f * boom);
            if (boom <= 0f || gone) return;
            gone = true;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.8f);
            Effects.I.Burst(transform.position, new Color(1f, 0.5f, 0.1f), 4f, 26, false);
            Juice.I.Shake(0.35f);
        }
    }

    /// <summary>
    /// Stage 92's shelves. The solid one is an <see cref="Obstacle"/> whose place swaps with this, its memory: the same
    /// shelf in thin blue lines with no edges, which is not there and never kills.
    /// </summary>
    public sealed class Remembered : Hazard
    {
        const float Settle = 1.2f, Swap = 0.42f;
        float left, speed, away;
        bool swapped;
        Transform model;

        /// <summary>Is the real one, with so long to go, standing in its other place?</summary>
        static bool Elsewhere(float t) => t > Settle && (Mathf.FloorToInt((t - Settle) / Swap) & 1) == 0;

        /// <summary>Shelves of rock, angle and half-width in degrees for each, that keep swapping with their memory, away radians
        /// round. Adds the memory to the game itself and hands back the solid one.</summary>
        public static Obstacle Shelf(Game g, ObstacleLook rock, float speed, float away, float[] angleHalf)
        {
            var go = new GameObject("Remembered Shelf");
            go.transform.SetParent(g.HazardRoot, false);
            Remembered m = go.AddComponent<Remembered>();
            m.speed = speed; m.away = away; m.left = SpawnZ / speed;
            m.model = new GameObject("Model").transform;
            m.model.SetParent(go.transform, false);
            Obstacle o = Obstacle.Create(g.HazardRoot, "Shelf", rock, speed, 0.24f, 350);
            for (int i = 0; i + 1 < angleHalf.Length; i += 2)
            {
                float a = angleHalf[i], half = angleHalf[i + 1] * Mathf.Deg2Rad;
                o.Slice(a, half, t => new Obstacle.Pose { Turn = Elsewhere(t) ? away : 0f, Warn = Mathf.Clamp01(Settle + 0.2f - t) });
                for (int k = 0; k < 9; k++)
                {
                    float r = 0.3f + 0.125f * k, h = half * (0.9f + 0.08f * Mathf.Sin(k * 2.1f));
                    MeshKit.Child(m.model, "Line", MeshKit.Arc(r - 0.009f, r + 0.009f, a - h, h * 2f, Mathf.Max(4, Mathf.CeilToInt(h * 9f)), 0.02f), Look.Glow(new Color(0.12f, 0.42f, 0.7f), 0.8f), Vector3.zero, Vector3.zero);
                }
            }
            g.AddHazard(m);
            m.Draw();
            return o;
        }

        void Draw()
        {
            float z = speed * left;
            bool now = Elsewhere(left);
            if (now != swapped && z < 95f) AudioHub.I.Play(Sfx.Flick, now ? 0.18f : 0.3f, now ? 1.3f : 0.9f);
            swapped = now;
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            model.localRotation = Quaternion.Euler(0f, 0f, (now ? 0f : away) * Mathf.Rad2Deg);
            bool thin = left < Settle && Mathf.Repeat(left * 9f, 1f) < 0.35f;       // it goes as you reach it
            if (model.gameObject.activeSelf == thin) model.gameObject.SetActive(!thin);
        }

        public override void Tick(float dt, Game game)
        {
            left -= dt;
            Draw();
            if (speed * left < -3f) Remove();
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>The Haypenny in blue light, with her pilot, for stage 92's moment and its boss. Nose up +Y, canopy at -Z, as the
    /// ship's own model is; two units across.</summary>
    static class BlueShip
    {
        public static readonly Color Light = new Color(0.1f, 0.45f, 1f), Bright = new Color(0.4f, 0.85f, 1f), Pilot = new Color(1f, 0.9f, 0.62f);

        /// <summary>Builds it on a node and hands back the arm she waves.</summary>
        public static Transform Build(Transform on, out MeshRenderer hull)
        {
            hull = MeshKit.Child(on, "Hull", MeshKit.Ship(), Look.Lit(Light, 0.5f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Material line = Look.Glow(Bright, 1.5f);
            Vector3 nose = new Vector3(0f, 1.05f, 0.05f), top = new Vector3(0f, -0.15f, -0.32f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 wing = new Vector3(0.95f * s, -0.45f, 0f), tail = new Vector3(0.35f * s, -0.55f, 0f);
                Edge(on, line, nose, wing, 0.022f);
                Edge(on, line, wing, tail, 0.022f);
                Edge(on, line, wing, top, 0.012f);
                MeshKit.Child(on, "Engine", MeshKit.Octa(0.09f, 0.3f, 0.09f), Look.Glow(Bright, 2f), new Vector3(0.28f * s, -0.7f, 0f), Vector3.zero);
            }
            Edge(on, line, nose, top, 0.014f);
            // The canopy, and who's in it.
            for (int i = 0; i < 3; i++) MeshKit.Child(on, "Canopy", MeshKit.Arc(0.17f, 0.185f, 0f, Mathf.PI, 10, 0.012f), Look.Glow(Bright, 1f), new Vector3(0f, 0.05f - 0.13f * i, -0.26f), new Vector3(-90f, 0f, 0f));
            Material skin = Look.Glow(Pilot, 1.25f);
            MeshKit.Child(on, "Head", MeshKit.Ico(0.075f, 1), skin, new Vector3(0f, -0.06f, -0.46f), Vector3.zero);
            MeshKit.Child(on, "Body", MeshKit.Octa(0.09f, 0.08f, 0.13f), skin, new Vector3(0f, -0.08f, -0.33f), Vector3.zero);
            Transform arm = new GameObject("Arm").transform;
            arm.SetParent(on, false);
            arm.localPosition = new Vector3(0.07f, -0.06f, -0.37f);
            MeshKit.Child(arm, "Hand", MeshKit.Box(new Vector3(0.035f, 0.035f, 0.2f)), skin, new Vector3(0f, 0f, -0.1f), Vector3.zero);
            return arm;
        }

        static void Edge(Transform on, Material mat, Vector3 a, Vector3 b, float wide)
            => MeshKit.Child(on, "Line", MeshKit.Octa(1f, 1f, 1f), mat, (a + b) * 0.5f, Quaternion.LookRotation(b - a).eulerAngles).transform.localScale = new Vector3(wide, wide, (b - a).magnitude * 0.52f);
    }

    /// <summary>Stage 92's moment: she comes round the bend toward you, slows for a look, rolls for the fun of it and goes by up
    /// the middle, off to have her first day.</summary>
    public sealed class Oncoming : SlowSight
    {
        Transform ship, arm;
        Transform[] wake;

        public static Oncoming Fly(Transform parent) => New<Oncoming>(parent, "Small Blue Ship", 9f);

        protected override void Build()
        {
            ship = Node(transform, Vector3.zero);
            ship.localScale = Vector3.one * 3.4f;
            arm = BlueShip.Build(ship, out _);
            wake = new Transform[14];
            for (int i = 0; i < wake.Length; i++) wake[i] = Put(transform, MeshKit.Octa(1f, 1f, 1f), Look.Glow(BlueShip.Bright, 1.2f), Vector3.zero, Vector3.zero);
        }

        static float Depth(float t) => t < 3.4f ? Mathf.Lerp(165f, 12f, Tunnel.EaseOut(t / 3.4f)) : t < 6.4f ? 12f - (t - 3.4f) * 1.1f : 8.7f - 30f * (t - 6.4f) * (t - 6.4f);

        static Vector3 At(float t)
        {
            float z = Depth(t), far = Mathf.Clamp01((z - 9f) / 90f);
            Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) : Vector3.zero;
            // Wide round the bend, then a wobble in the middle: she is new at this.
            return new Vector3(bend.x + 34f * far * (1f - far) * 4f * 0.6f + Mathf.Sin(t * 1.9f) * 1.2f, bend.y + 9f * far + Mathf.Sin(t * 2.6f) * 0.7f, z);
        }

        protected override void Show(float dt)
        {
            Vector3 at = At(Age), ahead = At(Age + 0.12f) - at;
            transform.localPosition = Vector3.zero;
            ship.localPosition = at;
            float roll = 360f * Tunnel.EaseInOut((Age - 5.3f) / 1f) + Mathf.Clamp(-ahead.x * 26f, -50f, 50f);
            // Nose toward you, canopy up.
            ship.localRotation = Quaternion.Euler(0f, 0f, roll) * Quaternion.LookRotation(Vector3.down, Vector3.back) * Quaternion.Euler(24f * Mathf.Clamp01((Age - 2.6f) * 1.2f), 0f, 0f);
            arm.localRotation = Quaternion.Euler(0f, Mathf.Sin(Age * 11f) * 32f * Mathf.Clamp01(Age - 3.4f), 0f);
            for (int i = 0; i < wake.Length; i++)
            {
                float back = (i + 1) * 0.045f;
                Vector3 p = At(Age - back), d = At(Age - back - 0.04f) - p;
                wake[i].localPosition = p + new Vector3(i % 2 == 0 ? 0.95f : -0.95f, 0f, 1.6f + i * 0.35f);
                wake[i].localScale = new Vector3(0.12f, 0.12f, 0.8f) * (1f - i / (float)wake.Length);
                if (d.sqrMagnitude > 0.0001f) wake[i].localRotation = Quaternion.LookRotation(d);
            }
        }
    }

    /// <summary>Stage 95's moment: a length of the bridge that is really there, two folding chairs on it, a flask between them and
    /// a rug over one, facing a star. Nobody has sat down. It goes by below.</summary>
    public sealed class TwoChairs : SlowSight
    {
        const float In = 3f, Hold = 6f;
        Transform star;
        Material[] glow;

        public static TwoChairs Stand(Transform parent) => New<TwoChairs>(parent, "Two Chairs", In + Hold + 1.6f);

        protected override void Build()
        {
            Material stone = Look.Lit(new Color(0.5f, 0.58f, 0.78f), 0.2f), rail = Look.Glow(new Color(0.75f, 0.85f, 1f), 1f), wood = Look.Lit(new Color(0.62f, 0.36f, 0.18f), 0.35f);
            Mesh box = MeshKit.Box(Vector3.one);
            Transform deck = Node(transform, Vector3.zero);
            // Planks across, rails either side with lamps on them, and nothing under it.
            for (int i = 0; i < 9; i++) Put(deck, box, stone, new Vector3(0f, -2.6f, -5f + i * 1.25f), new Vector3(11f, 0.3f, 1.05f));
            for (int s = -1; s <= 1; s += 2)
            {
                Put(deck, box, rail, new Vector3(5.3f * s, -1.1f, 0f), new Vector3(0.12f, 0.12f, 11f));
                for (int i = 0; i < 4; i++) Put(deck, box, stone, new Vector3(5.3f * s, -1.8f, -4.6f + i * 3f), new Vector3(0.22f, 1.7f, 0.22f));
                for (int i = 0; i < 2; i++) Put(deck, MeshKit.Ico(1f, 1), Look.Glow(new Color(1f, 0.8f, 0.42f), 1.6f), new Vector3(5.3f * s, -0.75f, -4.6f + i * 9f), Vector3.one * 0.28f);
            }
            for (int s = -1; s <= 1; s += 2) Chair(deck, new Vector3(1.75f * s, -2.45f, 0.4f), -7f * s, wood, Look.Lit(s < 0 ? new Color(0.95f, 0.32f, 0.2f) : new Color(0.2f, 0.62f, 0.72f), 0.4f));
            Put(deck, MeshKit.Prism(8, 0.2f, 0.9f), Look.Lit(new Color(0.85f, 0.2f, 0.16f), 0.4f), new Vector3(0f, -2f, 0f), Vector3.one, new Vector3(90f, 0f, 0f));      // the flask, and two cups
            for (int s = -1; s <= 1; s += 2) Put(deck, MeshKit.Prism(8, 0.13f, 0.24f), Look.Lit(new Color(0.95f, 0.95f, 0.9f), 0.4f), new Vector3(0.42f * s, -2.32f, -0.2f), Vector3.one, new Vector3(90f, 0f, 0f));
            Put(deck, box, Look.Lit(new Color(0.9f, 0.72f, 0.3f), 0.35f), new Vector3(2.75f, -0.75f, 0.5f), new Vector3(0.2f, 1.5f, 1.3f), new Vector3(0f, -7f, 6f));       // the rug
            // The star, made of light alone so it can come up out of nothing.
            star = Node(transform, Vector3.zero);
            glow = new[] { Look.Halo(new Color(1f, 0.93f, 0.7f), 0f), Look.Halo(new Color(1f, 0.6f, 0.24f), 0f), Look.Halo(new Color(0.5f, 0.6f, 1f), 0f) };
            float[] size = { 15f, 34f, 74f };
            for (int i = 0; i < 3; i++) MeshKit.Child(star, "Light", Look.HaloCard, glow[i], new Vector3(0f, 0f, i), Vector3.zero, size[i]);
        }

        static void Chair(Transform deck, Vector3 at, float turn, Material wood, Material cloth)
        {
            Mesh box = MeshKit.Box(Vector3.one);
            Transform c = Node(deck, at, new Vector3(0f, turn, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                // Crossed legs and arms, the folding sort; the back is toward us.
                Put(c, box, wood, new Vector3(0.95f * s, 0.95f, 0f), new Vector3(0.14f, 0.14f, 2.5f), new Vector3(48f, 0f, 0f));
                Put(c, box, wood, new Vector3(0.95f * s, 0.95f, 0f), new Vector3(0.14f, 0.14f, 2.5f), new Vector3(-48f, 0f, 0f));
                Put(c, box, wood, new Vector3(0.95f * s, 2.5f, -1.05f), new Vector3(0.14f, 2.1f, 0.14f), new Vector3(-12f, 0f, 0f));
                Put(c, box, wood, new Vector3(0.95f * s, 1.95f, 0f), new Vector3(0.2f, 0.12f, 1.9f));
            }
            Put(c, box, cloth, new Vector3(0f, 1.2f, 0.1f), new Vector3(1.8f, 0.1f, 1.7f));
            for (int i = 0; i < 3; i++) Put(c, box, cloth, new Vector3(0f, 2.15f + 0.5f * i, -1.02f - 0.1f * i), new Vector3(1.8f, 0.4f, 0.08f), new Vector3(-12f, 0f, 0f));
        }

        protected override void Show(float dt)
        {
            float z = Visit(Age, In, Hold, 13f, 0.5f), leaving = Mathf.Max(0f, Age - In - Hold);
            Vector3 bend = Railscape.I != null ? Railscape.I.Bend(Mathf.Max(0f, z)) : Vector3.zero;
            transform.localPosition = new Vector3(bend.x, bend.y - 0.6f - 22f * leaving * leaving, z);
            star.position = new Vector3(bend.x, 3.4f, 64f);
            float up = Tunnel.EaseInOut((Age - 1.2f) / 2.4f) * (1f - Tunnel.EaseInOut(leaving / 1.3f)), breath = 1f + 0.05f * Mathf.Sin(Age * 1.3f);
            glow[0].SetColor("_BaseColor", new Color(1f, 0.93f, 0.7f, 1f) * (2.2f * up));
            glow[1].SetColor("_BaseColor", new Color(1f, 0.6f, 0.24f, 1f) * (0.8f * up * breath));
            glow[2].SetColor("_BaseColor", new Color(0.4f, 0.5f, 1f, 1f) * (0.35f * up));
        }
    }
}
