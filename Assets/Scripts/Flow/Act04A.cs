using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 31 to 35, the first half of act 4, SEVEN TIMES EIGHT (RSG-T120, RSG-T130). Each is built round one obstacle
    /// of its own, below, and one scene nobody else has: a street in the fog, stones that notice you, a letter on the
    /// canopy, and snow that falls upward. Stage 33 is hand-made already, in Levels.
    /// </summary>
    public static class Act04A
    {
        const float Up = Mathf.PI * 0.5f, Down = -Mathf.PI * 0.5f;
        static readonly Color Ember = new Color(1f, 0.24f, 0.08f);

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 31: return PaleShallows();
                case 32: return HangingStones();
                // 33  DREAMING NEBULA, boss THE ENDLESS WORM (hand-made already, in Levels; a case here would replace it)
                case 34: return DeadLetters();
                case 35: return MushroomDark();
                default: return null;
            }
        }

        static float Me(Game g) => g.Player.Alive ? g.Player.Angle : Down;

        /// <summary>Shapes in the fog, each rock or cloud, and nothing to tell them apart until the last moment. In the middle, a street.</summary>
        static LevelDef PaleShallows()
        {
            LevelDef l = StageKit.Open(31);
            l.Theme.Background = new Color(0.16f, 0.07f, 0.13f);
            l.Theme.Fog = Haze.Rose;
            l.Steps.Insert(0, new SceneStep(g => Haze.Over(g, Haze.Rose, 18f, 128f, 0.8f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "5555555555", Streams = 2, SpinTurns = 1.3f, EnterTime = 3.5f, DiveEvery = 2.8f, FireEvery = 99f, TimeLimit = 19f }));
            l.Add(new BannerStep("", "Shapes in the fog - stay clear if their edges light", 2.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Loom.Create(g, "C", Me(g), 28f))                       // a cloud, right on you
                .Add(2.0f, g => Loom.Create(g, "R", Me(g), 28f))                       // and this one isn't
                .Add(2.0f, g => Loom.Create(g, "C.R.", Me(g), 28f))
                .Add(2.2f, g => Loom.Create(g, "RC.RC.", Me(g), 28f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "9559559559", Streams = 2, SpinTurns = -1.6f, EnterTime = 3.2f, DiveEvery = 2.3f, FireEvery = 2.7f, ShotSpeed = 14f, TimeLimit = 20f }));
            l.Add(new SceneStep(g => Street.Lay(g), 1.6f));
            l.Add(new HazardStep()                                                         // the neighbours' washing, right across the road
                .Add(0.4f, g => Washing(g, 0.12f, -0.5f)).Add(1.9f, g => Washing(g, -0.16f, 0.42f)));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.6f, g => Loom.Create(g, "CRC.C.", Me(g), 29f)).Add(2.4f, g => Loom.Create(g, "RCCRC.", Me(g), 29f)).Add(2.4f, g => Loom.Create(g, "CCRCRC", Me(g) + 0.5f, 29f, 0.3f)),
                new WaveStep(new WaveSpec { Pattern = "99559955", Streams = 2, SpinTurns = 1.4f, HoldZ = 13f, EnterTime = 3.2f, DiveEvery = 3.2f, FireEvery = 99f, TimeLimit = 13f })));
            StageKit.Breather(l, "Lamps, or something like them", 1.3f);
            l.Add(new BannerStep("", "It closes in - look for the one that is only cloud", 2f));
            l.Add(new HazardStep()                                                         // a wall of them, and one is only cloud
                .Add(0.2f, g => Loom.Create(g, "RRCRRC", Me(g), 30f))
                .Add(2.6f, g => Loom.Create(g, "RRRCRR", Me(g) + 0.5f, 30f))
                .Add(2.7f, g => Loom.Create(g, "CRCRCR", Me(g), 31f, 0.45f))
                .Add(2.7f, g => Loom.Create(g, "RRCRRR", Me(g), 31f, -0.4f)));
            StageKit.BossFight(l, 31, "Something has seen your engine burning");
            return l;
        }

        static Hazard Washing(Game g, float lean, float offset)
        {
            ObstacleLook line = ObstacleLook.Of(31).Lit(Ember);
            Color[] wash = { new Color(0.95f, 0.9f, 0.86f), new Color(0.5f, 0.66f, 0.95f), new Color(0.95f, 0.55f, 0.6f), new Color(0.95f, 0.85f, 0.5f) };
            return Obstacles.Span(g.HazardRoot, line, 40f, lean, offset, 0.05f).Dress((t, i) =>
            {
                for (int k = 0; k < 11; k++)
                    MeshKit.Child(t, "Wash", MeshKit.Box(new Vector3(0.13f + 0.03f * (k % 3), 0.2f + 0.07f * (k * 5 % 3), 0.02f)), Look.Lit(wash[k * 3 % 4], 0.25f), new Vector3((k - 5) * 0.23f, -0.1f, -0.06f), new Vector3(0f, 0f, (k * 7 % 5 - 2) * 3f));
            });
        }

        /// <summary>Pairs of standing stones turning like revolving doors. Halfway, every one of them stops dead, and looks.</summary>
        static LevelDef HangingStones()
        {
            LevelDef l = StageKit.Open(32);
            l.Theme.Background = new Color(0.075f, 0.045f, 0.12f);
            l.Theme.Fog = new Color(0.2f, 0.13f, 0.29f);
            l.Theme.Rock = new Color(0.52f, 0.45f, 0.58f);
            l.Steps.Insert(0, new SceneStep(g => { DoorStones.Reset(); Hills.Raise(g); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "SSSSSSSSSSSS", Streams = 3, SpinTurns = 1.5f, DiveEvery = 2.1f, FireEvery = 99f, TimeLimit = 19f }));
            l.Add(new BannerStep("", "Revolving stones - pass where one turns edge-on", 2.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => DoorStones.Create(g, Up, true, false, 30f))
                .Add(2.8f, g => DoorStones.Create(g, Up, false, true, 30f))
                .Add(2.7f, g => DoorStones.Create(g, 0f, true, false, 31f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "6SS6SS6SS6SS", Streams = 2, SpinTurns = -1.4f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 22f }));
            l.Add(new SceneStep(g => DoorStones.Notice(g, 5.4f, 4.2f)));                   // the moment: they all stop
            l.Add(new HazardStep()
                .Add(0.1f, g => DoorStones.Create(g, Up, false, true, 32f))
                .Add(2.1f, g => DoorStones.Create(g, 0.4f, true, false, 32f))              // these two arrive while everything is still
                .Add(2.2f, g => DoorStones.Create(g, 2.2f, false, true, 32f))
                .Add(2.6f, g => DoorStones.Create(g, Up, true, false, 32f)));
            StageKit.Breather(l, "Quietly now", -1.8f);
            l.Add(new BannerStep("", "They are turning faster", 1.6f));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.4f, g => DoorStones.Create(g, Up, true, false, 34f))
                    .Add(2.4f, g => DoorStones.Create(g, 0.8f, false, true, 34f))
                    .Add(2.4f, g => DoorStones.Create(g, -0.6f, true, false, 35f))
                    .Add(2.4f, g => DoorStones.Create(g, 0f, false, true, 35f)),
                new WaveStep(new WaveSpec { Pattern = "SSSSSSSS", Streams = 2, SpinTurns = 1.6f, HoldZ = 13f, DiveEvery = 3.4f, FireEvery = 99f, TimeLimit = 15f })));
            StageKit.BossFight(l, 32, "Do not wake it");
            return l;
        }

        /// <summary>Flocks of undelivered post: a slab where they bunch, nothing where they thin. One letter is for you.</summary>
        static LevelDef DeadLetters()
        {
            LevelDef l = StageKit.Open(34);
            l.Theme.Background = Haze.Ink;
            l.Theme.Fog = Haze.Ink;
            l.Steps.Insert(0, new SceneStep(g => { Haze.Over(g, Haze.Ink, 24f, 150f, 0.85f); PostDrift.Loose(g); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJJJJJJJJJJJ", Streams = 3, SpinTurns = 1.9f, EnterTime = 2.3f, DiveEvery = 1.8f, FireEvery = 99f, TimeLimit = 18f }));
            l.Add(new BannerStep("", "Letters - solid where they bunch", 2.4f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Letters(g, 36f, 2.6f).Bunch(Me(g), 0.5f, 0f, 0f, 2.2f))
                .Add(3.6f, g => Letters(g, 36f, 4.2f).Bunch(Me(g) + 2f, 0.55f, 1.1f, 0f, 3.9f)));     // it wheels
            l.Add(new WaveStep(new WaveSpec { Pattern = "8JJ8JJ8JJ8JJ", Streams = 4, SpinTurns = -1.7f, TwoRings = true, EnterTime = 2.4f, DiveEvery = 1.7f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 21f }));
            l.Add(new SceneStep(g => Envelope.Deliver(g), 3.6f));                          // the moment
            l.Add(new HazardStep()                                                         // and all the rest come after it
                .Add(0f, g => Letters(g, 38f, 6.4f)
                    .Bunch(Me(g) + 0.9f, 0.42f, 1.15f, 0f, 2.6f).Bunch(Me(g) + 0.9f + Mathf.PI, 0.42f, 1.15f, 0f, 2.6f)
                    .Bunch(Me(g), 0.5f, -1.2f, 3.8f, 6.1f).Bunch(Me(g) + Mathf.PI, 0.5f, -1.2f, 3.8f, 6.1f)));
            StageKit.Breather(l, "Postage due - free points", 2.1f, 14);
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.3f, g => Letters(g, 38f, 5.4f).Bunch(Me(g), 0.62f, 1.3f, 0f, 2.3f).Bunch(Me(g) + 2.6f, 0.62f, -1.3f, 3.2f, 5.2f))
                    .Add(6.4f, g => Letters(g, 40f, 3.4f).Bunch(Me(g), 0.4f, 0.9f, 0f, 3.2f).Bunch(Me(g) + 2.09f, 0.4f, 0.9f, 0f, 3.2f).Bunch(Me(g) + 4.19f, 0.4f, 0.9f, 0f, 3.2f)),
                new WaveStep(new WaveSpec { Pattern = "JJJJJJJJ", Streams = 2, SpinTurns = 1.6f, HoldZ = 13f, DiveEvery = 3.6f, FireEvery = 99f, TimeLimit = 16f })));
            StageKit.BossFight(l, 34, "This item could not be delivered");
            return l;
        }

        static LetterFlock Letters(Game g, float speed, float stay) => LetterFlock.Create(g.HazardRoot, speed, stay);

        /// <summary>Caps that swell shut across the way and sag open, out of step - until, once, they all breathe out together.</summary>
        static LevelDef MushroomDark()
        {
            LevelDef l = StageKit.Open(35);
            l.Theme.Background = new Color(0.03f, 0.045f, 0.06f);
            l.Theme.Fog = new Color(0.08f, 0.15f, 0.14f);
            l.Theme.Rock = new Color(0.5f, 0.38f, 0.45f);
            l.Steps.Insert(0, new SceneStep(g => { Caps.Reset(); Steeples.Grow(g); }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "EEEEEEEEEEEEEE", Streams = 2, SpinTurns = 1.2f, FormationSpin = 0.4f, DiveEvery = 1.9f, FireEvery = 99f, TimeLimit = 19f }));
            l.Add(new BannerStep("", "Breathing caps - through where one sags", 2.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Caps.Create(g, Me(g), 30f, "oOoOO"))
                .Add(2.5f, g => Caps.Create(g, Me(g), 30f, "OoOOo"))
                .Add(2.5f, g => Caps.Create(g, Me(g) + 0.6f, 30f, "OOoOO")));
            l.Add(new WaveStep(new WaveSpec { Pattern = "OEEEOEEEOEEE", Streams = 3, SpinTurns = -1.3f, TwoRings = true, DiveEvery = 2f, FireEvery = 2.4f, ShotSpeed = 15f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Stay with the open one", 1.8f));
            l.Add(new HazardStep().Add(0.1f, g => Caps.Create(g, Me(g), 30f, "oOOOO").Stay(6.5f, 5.2f)));      // the breath goes round, and you with it
            l.Add(new SceneStep(g => Caps.PuffAll(g, 3.4f)));                             // the moment
            l.Add(new HazardStep()
                .Add(0.1f, g => Caps.Create(g, Me(g), 30f, "OoOoO")).Add(0.8f, g => Caps.Create(g, Me(g) + 0.4f, 30f, "OOoOo")).Add(4.6f, g => null));
            StageKit.Breather(l, "Glow-worms - free points", 1.5f);
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.4f, g => Caps.Create(g, Me(g) + 0.4f, 32f, "OoOOO"))
                    .Add(2.4f, g => Stalk(g, 0.5f, -0.35f))
                    .Add(2.2f, g => Caps.Create(g, Me(g), 32f, "OOoOo"))
                    .Add(2.4f, g => Stalk(g, -0.7f, 0.3f))
                    .Add(2.2f, g => Caps.Create(g, Me(g) + 0.9f, 33f, "OOOoO")),
                new WaveStep(new WaveSpec { Pattern = "EEEEEEEE", Streams = 2, SpinTurns = 1.5f, HoldZ = 13f, DiveEvery = 3.4f, FireEvery = 99f, TimeLimit = 16f })));
            StageKit.BossFight(l, 35, "You are in the presence of royalty");
            return l;
        }

        /// <summary>A fallen toadstool lying right across the way.</summary>
        static Hazard Stalk(Game g, float angle, float offset)
        {
            ObstacleLook pale = ObstacleLook.Of(35, Skin.Stone).Lit(Ember);
            pale.Body = new Color(0.8f, 0.74f, 0.68f);
            return Obstacles.Span(g.HazardRoot, pale, 32f, angle, offset, 0.13f, 0.25f).Dress((t, i) =>
            {
                for (int s = -1; s <= 1; s += 2)
                    MeshKit.Child(t, "Cap", MeshKit.Ico(0.3f, 2), Look.Lit(new Color(0.66f, 0.3f, 0.42f), 0.2f), new Vector3(1.28f * s, 0f, -0.02f), Vector3.zero).transform.localScale = new Vector3(0.45f, 1.2f, 1f);
            });
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Mothlight>(31, "powders the path you fly, and the path burns after you");
            BossCatalog.Add<Sleepwalker>(32, "turns over and rolls the whole tunnel, and its boulders, to a new down");
            BossCatalog.Add<DeadLetterOffice>(34, "refolds from heron to dart to blade, each with its own attack");
            BossCatalog.Add<SoftKing>(35, "a bead curtain all round the ring with one bald patch walking through it");
        }
    }

    // ==================================================================== steps and scenes

    /// <summary>Starts something that runs beside the stage, and waits a moment if asked.</summary>
    sealed class SceneStep : Step
    {
        readonly Action<Game> begin; readonly float wait;
        public SceneStep(Action<Game> begin, float wait = 0f) { this.begin = begin; this.wait = wait; }
        public override IEnumerator Run(Game g)
        {
            begin(g);
            for (float t = 0f; t < wait && !g.ConsumeSkip(); t += Time.deltaTime) yield return null;
        }
    }

    /// <summary>Scenery that belongs to one act 4 stage (RSG-T130): it lives beside the hazards, touches nothing, and goes when the stage does.</summary>
    public abstract class StageScene : MonoBehaviour
    {
        protected Game G;
        protected float Age;
        int level;

        protected static T Begin<T>(Game g, string name) where T : StageScene
        {
            var go = new GameObject(name);
            go.transform.SetParent(g.HazardRoot, false);
            T s = go.AddComponent<T>();
            s.G = g; s.level = g.LevelIndex;
            return s;
        }

        /// <summary>Its boss is up: stop sending more, and let what is here fly by.</summary>
        protected bool Ending => G.Boss != null;
        protected static float Rail => Railscape.I != null ? Railscape.I.CurrentTheme.RailSpeed * Railscape.I.SpeedScale : 30f;
        protected static Vector3 Bend(float z) => Railscape.I != null ? Railscape.I.Bend(Mathf.Min(z, 200f)) : Vector3.zero;
        protected abstract void Step(float dt);

        void Update()
        {
            if (G == null || G.State != Game.Mode.Playing || G.LevelIndex != level) { Destroy(gameObject); return; }
            Age += Time.deltaTime;
            Step(Time.deltaTime);
        }

        protected virtual void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>A stage's own fog, laid over the nebula's changing colours for as long as the stage and its boss last.</summary>
    public sealed class Haze : StageScene
    {
        public static readonly Color Rose = new Color(0.4f, 0.22f, 0.31f), Ink = new Color(0.045f, 0.075f, 0.2f);
        static Haze live;
        public static bool On => live != null;
        Color own, now, want;
        Vector3 look, ownLook, wantLook;       // start, end, weight
        float until, ease = 1f;

        public static void Over(Game g, Color color, float start, float end, float weight)
        {
            if (live != null) Destroy(live.gameObject);
            live = Begin<Haze>(g, "Haze");
            live.own = live.now = live.want = color;
            live.ownLook = live.look = live.wantLook = new Vector3(start, end, weight);
        }

        /// <summary>For a while the fog is something else.</summary>
        public static void Shift(Color color, float start, float end, float weight, float seconds, float ease = 2f)
        {
            if (live == null) return;
            live.want = color; live.wantLook = new Vector3(start, end, weight); live.until = live.Age + seconds; live.ease = ease;
        }

        protected override void Step(float dt)
        {
            if (Age > until) { want = own; wantLook = ownLook; }
            float k = 1f - Mathf.Exp(-dt * ease);
            now = Color.Lerp(now, want, k);
            look = Vector3.Lerp(look, wantLook, k);
            Railscape rail = Railscape.I;
            if (rail == null) return;
            rail.OverrideColor = now; rail.OverrideStart = look.x; rail.OverrideEnd = look.y; rail.OverrideWeight = look.z;
        }

        protected override void OnDestroy() { if (live == this) { live = null; if (Railscape.I != null) Railscape.I.OverrideWeight = 0f; } base.OnDestroy(); }
    }

    /// <summary>
    /// Stage 31's moment: the fog thins, and it is a street. Terraces either side with their doors, lamps and steps, cobbles
    /// below; at the end of it a house with a green door comes straight at you, and then there is only fog.
    /// </summary>
    public sealed class Street : StageScene
    {
        const float Speed = 40f, Gap = 17f, First = 150f;
        const int Rows = 11;
        readonly List<Transform> rows = new List<Transform>();
        readonly List<float> at = new List<float>();
        bool gone;

        public static void Lay(Game g)
        {
            Street s = Begin<Street>(g, "Street");
            Color[] doors = { new Color(0.8f, 0.16f, 0.14f), new Color(0.16f, 0.36f, 0.8f), new Color(0.85f, 0.65f, 0.12f), new Color(0.5f, 0.2f, 0.6f), new Color(0.1f, 0.55f, 0.5f) };
            for (int i = 0; i < Rows; i++)
            {
                Transform row = new GameObject("Row").transform;
                row.SetParent(s.transform, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    House(row, new Vector3(side * 15.5f, -10f, 0f), side * 38f, doors[(i * 2 + (side > 0 ? 1 : 0)) % 5], i * 2 + side);
                    Transform post = MeshKit.Child(row, "Post", MeshKit.Box(new Vector3(0.3f, 9f, 0.3f)), Look.Lit(new Color(0.12f, 0.12f, 0.16f)), new Vector3(side * 10.8f, -5.5f, -8f), Vector3.zero).transform;
                    MeshKit.Child(post, "Lantern", MeshKit.Prism(6, 0.55f, 1.1f), Look.Glow(new Color(1f, 0.72f, 0.3f), 2.4f), new Vector3(0f, 4.9f, 0f), new Vector3(90f, 0f, 0f));
                    MeshKit.Child(row, "Kerb", MeshKit.Box(new Vector3(1f, 0.5f, Gap)), Look.Lit(new Color(0.5f, 0.44f, 0.5f)), new Vector3(side * 10.2f, -10f, 0f), Vector3.zero);
                }
                for (int k = 0; k < 18; k++)
                    MeshKit.Child(row, "Cobble", MeshKit.Box(new Vector3(3f, 0.4f, 2.6f)), Look.Lit(k * 7 % 3 == 0 ? new Color(0.36f, 0.3f, 0.36f) : new Color(0.28f, 0.24f, 0.3f)), new Vector3((k % 6 - 2.5f) * 3.3f + (k / 6 % 2) * 1.2f, -10.6f, (k / 6 - 1) * 5.6f), Vector3.zero);
                s.rows.Add(row); s.at.Add(First + i * Gap);
            }
            // The end of the road: her nan's door.
            Transform end = new GameObject("Nan's").transform;
            end.SetParent(s.transform, false);
            House(end, new Vector3(0f, -10f, 0f), 0f, new Color(0.08f, 0.62f, 0.24f), 7, 1.7f);
            House(end, new Vector3(-17f, -10f, 2f), 0f, doors[0], 3, 1.6f);
            House(end, new Vector3(17f, -10f, 2f), 0f, doors[1], 5, 1.6f);
            s.rows.Add(end); s.at.Add(First + Rows * Gap + 4f);
            Haze.Shift(new Color(0.42f, 0.29f, 0.3f), 60f, 230f, 0.95f, (s.at[Rows] - 40f) / Speed, 1.2f);
            AudioHub.I.Play(Sfx.Coin, 0.5f, 0.5f);
        }

        static void House(Transform on, Vector3 at, float turn, Color door, int n, float size = 1f)
        {
            Transform h = new GameObject("House").transform;
            h.SetParent(on, false);
            h.localPosition = at;
            h.localRotation = Quaternion.Euler(0f, turn, 0f);      // each bay stands a little toward you, so its door is seen
            h.localScale = Vector3.one * size;
            int k = Mathf.Abs(n);
            Color brick = k % 3 == 0 ? new Color(0.56f, 0.32f, 0.32f) : k % 3 == 1 ? new Color(0.5f, 0.38f, 0.42f) : new Color(0.62f, 0.46f, 0.42f);
            Color warm = new Color(1f, 0.74f, 0.36f), trim = new Color(0.9f, 0.84f, 0.8f);
            void Box(Vector3 size_, Vector3 p, Material m, float deg = 0f) => MeshKit.Child(h, "Part", MeshKit.Box(size_), m, p, new Vector3(0f, 0f, deg));
            Box(new Vector3(11f, 14f, 8f), new Vector3(0f, 7f, 4f), Look.Lit(brick, 0.12f));
            for (int s = -1; s <= 1; s += 2) Box(new Vector3(7.2f, 0.7f, 9f), new Vector3(2.9f * s, 15.6f, 4f), Look.Lit(new Color(0.26f, 0.24f, 0.34f), 0.1f), -32f * s);
            Box(new Vector3(1.4f, 4f, 1.4f), new Vector3(3.6f, 17f, 4f), Look.Lit(brick * 0.8f, 0.1f));
            Box(new Vector3(3.2f, 5.6f, 0.3f), new Vector3(-2.4f, 3.3f, -0.1f), Look.Lit(trim, 0.2f));
            Box(new Vector3(2.4f, 4.6f, 0.4f), new Vector3(-2.4f, 2.8f, -0.2f), Look.Lit(door, 0.6f));
            Box(new Vector3(2.4f, 0.6f, 0.4f), new Vector3(-2.4f, 5.5f, -0.2f), Look.Glow(warm, 1.7f));
            Box(new Vector3(0.24f, 0.24f, 0.3f), new Vector3(-1.6f, 2.8f, -0.5f), Look.Glow(Look.Gold, 1.6f));
            Box(new Vector3(3.6f, 0.5f, 1.8f), new Vector3(-2.4f, 0.25f, -0.9f), Look.Lit(trim * 0.8f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 w = i == 0 ? new Vector3(2.6f, 3.6f, -0.1f) : new Vector3(i == 1 ? -2.6f : 2.6f, 10f, -0.1f);
                bool lit = (k + i) % 3 != 0;
                Box(new Vector3(3f, 3.4f, 0.3f), w, Look.Lit(trim, 0.2f));
                Box(new Vector3(2.4f, 2.8f, 0.4f), w + Vector3.back * 0.1f, lit ? Look.Glow(warm, 1.3f) : Look.Lit(new Color(0.16f, 0.18f, 0.3f)));
                Box(new Vector3(0.2f, 2.8f, 0.5f), w + Vector3.back * 0.15f, Look.Lit(trim, 0.2f));
            }
        }

        protected override void Step(float dt)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] == null) continue;
                float z = at[i] -= Speed * dt;
                if (z < -34f) { Destroy(rows[i].gameObject); rows[i] = null; continue; }
                rows[i].localPosition = Bend(z) + new Vector3(0f, 0f, z);
            }
            float left = at[rows.Count - 1];
            if (left < 46f && !gone)
            {
                gone = true;
                Haze.Shift(new Color(0.62f, 0.4f, 0.5f), 6f, 30f, 1f, 0.55f, 9f);      // the fog shuts
                AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.4f);
                for (int i = 0; i < 14; i++) Effects.I.Sparkle(new Vector3(Random.Range(-16f, 16f), Random.Range(-9f, 12f), left - 8f), new Color(1f, 0.8f, 0.92f), 6, 2f);
            }
            if (left < 26f) Destroy(gameObject);        // and it was never there
        }
    }

    // ==================================================================== what flies at you

    /// <summary>A stage's own solid thing on its way through the ring: a subclass answers one question, does it touch a hull there, then (RSG-T130).</summary>
    public abstract class Passer : Hazard
    {
        protected const float Hull = HullHalf / Tunnel.RingRadius;
        /// <summary>Seconds until it is in the ring; below 0 it has been.</summary>
        protected float Left;
        protected float Speed, StayFor;
        /// <summary>Half its depth along the tunnel, in world units.</summary>
        protected virtual float HalfDepth => 1.2f;
        /// <summary>p in cone radii; depth is how far the hull is past its middle, likewise.</summary>
        protected abstract bool Hits(Vector2 p, float hull, float depth, float t);
        protected abstract void Draw(float dt);

        protected static T New<T>(Game g, string name, float speed) where T : Passer
        {
            var go = new GameObject(name);
            go.transform.SetParent(g.HazardRoot, false);
            go.transform.position = new Vector3(0f, 0f, SpawnZ);
            T p = go.AddComponent<T>();
            p.Speed = speed; p.Left = SpawnZ / speed;
            return p;
        }

        protected float ZAt(float t)
        {
            if (StayFor <= 0f) return Speed * t;
            if (t > 0f) return Speed * t * t / (t + 0.5f);          // eases to a halt in the ring
            float past = -t - StayFor;
            return past <= 0f ? 0f : -Speed * past * past / (past + 0.5f);
        }

        static float Scale(float z) => Tunnel.ConeRadius(Mathf.Max(0f, z));

        public override void Tick(float dt, Game game)
        {
            Left -= dt;
            float z = ZAt(Left);
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = Vector3.one * Scale(z);
            Draw(dt);
            shipZ = game.Player.Position.z;
            bool standing = StayFor > 0f && Left < 0f && Left > -StayFor;
            if (Cross(game, z, standing ? Mathf.Max(3.4f, HalfDepth) : HalfDepth) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.95f);
                game.AddScore(350, game.Player.Position);
                Juice.I.Shake(0.1f);
            }
            if (z < -14f) Remove();
        }

        float shipZ;
        protected override bool Touches(Vector2 p, float hull)
        {
            float z = ZAt(Left);
            return Hits(p, hull, StayFor > 0f ? 0f : (shipZ - z) / Scale(z), Left);
        }

        public override bool Threatens(float angle, float within)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float w = 0f; w <= within; w += 0.05f)
            {
                float t = Left - w, z = ZAt(t);
                if (Mathf.Abs(z) < HalfDepth && Hits(p, Hull + 0.02f, StayFor > 0f ? 0f : -z / Scale(z), t)) return true;
            }
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            float z = ZAt(Left);
            if (!(prevZ <= z && zz >= z) || !Hits(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 0.01f, 0f, Left)) return false;
            Effects.I.Sparks(Tunnel.Point(angle, z), Color.white, 2);
            return true;
        }

        protected virtual void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    /// <summary>
    /// Stage 31's obstacle: shapes loom out of the fog round the ring, all alike. A second and a half out the rocks light at
    /// their edges and the clouds come to bits. The pattern has a letter a slot: R rock, C cloud, a dot for nothing.
    /// </summary>
    public sealed class Loom : Passer
    {
        const float Tell = 1.5f, Turned = 0.3f, Inner = 0.34f, Outer = 1.3f;
        sealed class Shape { public float At, Half; public bool Rock; public Transform T, Slab; public Transform[] Lumps; public Vector3[] Rest; public Quaternion[] Lie; }
        readonly List<Shape> shapes = new List<Shape>();
        float spin;
        bool told;

        public static Loom Create(Game g, string pattern, float angle, float speed, float spin = 0f)
        {
            Loom o = New<Loom>(g, "Loom", speed);
            o.spin = spin;
            Color mist = new Color(0.86f, 0.62f, 0.76f);
            ObstacleLook stone = ObstacleLook.Of(31, Skin.Stone).Lit(new Color(1f, 0.22f, 0.06f));
            var made = new List<Mesh>();
            for (int i = 0; i < pattern.Length; i++)
            {
                if (pattern[i] == '.') continue;
                var s = new Shape { At = angle + i * Tunnel.TwoPi / pattern.Length, Half = pattern.Length >= 6 ? 0.42f : 0.5f, Rock = pattern[i] == 'R' };
                s.T = new GameObject(s.Rock ? "Rock" : "Cloud").transform;
                s.T.SetParent(o.transform, false);
                s.Slab = new GameObject("Slab").transform;
                s.Slab.SetParent(s.T, false);
                if (s.Rock)
                {
                    var edges = new List<MeshRenderer>();
                    ObstacleArt.Slice(s.Slab, stone, Inner, Outer, s.Half, 0.3f, made, edges);
                    // The rim and the cracks light too: its whole outline.
                    foreach (float r in new[] { Inner, Outer }) MeshKit.Child(s.Slab, "Rim", MeshKit.Arc(r - 0.018f, r + 0.018f, -s.Half, s.Half * 2f, 8, 0.06f), Look.Glow(stone.Edge, 2.8f), new Vector3(0f, 0f, -0.16f), Vector3.zero);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = (k - 2) * s.Half * 0.36f, r = 0.62f + 0.24f * (k * 2 % 3);
                        MeshKit.Child(s.Slab, "Crack", MeshKit.Octa(0.17f, 0.02f, 0.03f), Look.Glow(stone.Edge, 2.2f), new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.27f), new Vector3(0f, 0f, a * Mathf.Rad2Deg + 35f * (k % 2 * 2 - 1)));
                    }
                }
                s.Slab.gameObject.SetActive(false);
                s.Lumps = new Transform[8]; s.Rest = new Vector3[8]; s.Lie = new Quaternion[8];
                for (int k = 0; k < 8; k++)
                {
                    float r = k < 2 ? 0.52f : k < 5 ? 0.82f : 1.1f, a = k < 2 ? (k - 0.5f) * s.Half : ((k - 2) % 3 - 1) * s.Half * 0.66f;
                    s.Rest[k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(-0.05f, 0.05f));
                    s.Lie[k] = Random.rotation;
                    s.Lumps[k] = MeshKit.Child(s.T, "Lump", MeshKit.Ico(k < 2 ? 0.2f : 0.28f, 1, 0.16f, (i + k) % 6), Look.Lit(Color.Lerp(mist, Color.white, 0.12f * (k % 3)), 0.3f), s.Rest[k], Vector3.zero).transform;
                }
                o.shapes.Add(s);
            }
            o.Draw(0f);
            return o;
        }

        protected override void Draw(float dt)
        {
            float r = Tunnel.EaseInOut((Tell - Left) / Turned);
            if (r > 0f && !told)
            {
                told = true;
                bool rock = shapes.Exists(s => s.Rock);
                AudioHub.I.Play(rock ? Sfx.Warning : Sfx.WallPass, rock ? 0.55f : 0.4f, rock ? 0.7f : 1.6f);
            }
            foreach (Shape s in shapes)
            {
                s.T.localRotation = Quaternion.Euler(0f, 0f, (s.At - spin * Left) * Mathf.Rad2Deg);
                if (s.Rock)
                {
                    if (r > 0f && !s.Slab.gameObject.activeSelf) s.Slab.gameObject.SetActive(true);
                    s.Slab.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, r);
                }
                else if (r > 0f && Random.value < 0.25f) Effects.I.Sparkle(s.T.TransformPoint(s.Rest[Random.Range(0, 8)]), new Color(1f, 0.82f, 0.94f), 1, 1.2f);
                float gone = s.Rock ? 0f : Mathf.Clamp01((Tell - Left) / 0.9f);
                for (int k = 0; k < 8; k++)
                {
                    Vector3 drift = s.Rest[k] - new Vector3(0.82f, 0f, 0f);
                    s.Lumps[k].localPosition = s.Rest[k] + drift * (0.7f * gone) + new Vector3(0f, 0f, 0.1f * r);
                    s.Lumps[k].localRotation = s.Lie[k] * Quaternion.Euler(Left * 14f, 0f, 0f);
                    s.Lumps[k].localScale = Vector3.one * (s.Rock ? Mathf.Lerp(1f, 0.8f, r) : (1f + 0.35f * gone) * Mathf.Sqrt(1f - gone));
                }
            }
        }

        protected override bool Hits(Vector2 p, float hull, float depth, float t)
        {
            float r = p.magnitude;
            if (r < Inner - hull || r > Outer + hull) return false;
            float a = Mathf.Atan2(p.y, p.x);
            foreach (Shape s in shapes)
                if (s.Rock && Mathf.Abs(Tunnel.Delta(s.At - spin * t, a)) < s.Half + Mathf.Atan(hull / Mathf.Max(0.1f, r))) return true;
            return false;
        }
    }

    /// <summary>
    /// Stage 32's obstacle: two hanging stones side by side, each turning on its own long axis like a revolving door. As they
    /// reach the ring one is edge-on, and that side is the way through; the other is broad, and isn't. All of them turn by
    /// one clock, so all of them can stop at once.
    /// </summary>
    public sealed class DoorStones : Passer
    {
        const float Broad = 0.6f, Thick = 0.1f, Pivot = 0.69f, Rate = 1.75f;
        const float Edge = Mathf.PI * 0.5f;
        static float clock, stillFrom = float.MaxValue, stillFor;

        readonly Transform[] stones = new Transform[2];
        readonly float[] arrive = new float[2];
        readonly List<Transform> lids = new List<Transform>();
        float lean, made;
        static readonly Color Moss = new Color(0.63f, 1f, 0.85f);

        /// <summary>Every stone alive turns by this.</summary>
        static float TurnAt(float when) => Rate * (when - Mathf.Clamp(when - stillFrom, 0f, stillFor));
        /// <summary>1 while they have noticed.</summary>
        public static float Noticed => Mathf.Clamp01((clock - stillFrom) / 0.5f) * Mathf.Clamp01((stillFrom + stillFor - clock) / 0.3f);
        public static float TurnNow => TurnAt(clock);
        public static void Reset() { clock = 0f; stillFrom = float.MaxValue; stillFor = 0f; }

        /// <summary>In so many seconds they will all stop dead, for this long, and open their eyes.</summary>
        public static void Notice(Game g, float after, float seconds) { stillFrom = clock + after; stillFor = seconds; }

        /// <summary>Called by the hills, which are there all stage.</summary>
        public static void Clock(float dt)
        {
            float was = clock;
            clock += dt;
            if (was < stillFrom && clock >= stillFrom) { AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.35f); Juice.I.Shake(0.35f); }
            if (was < stillFrom + stillFor && clock >= stillFrom + stillFor) AudioHub.I.Play(Sfx.Boom, 0.6f, 0.4f);
        }

        /// <summary>lean: which way the stones stand, as an angle. nearOpen, farOpen: which stone is edge-on as they arrive (near is on the lean's right).</summary>
        public static DoorStones Create(Game g, float lean, bool nearOpen, bool farOpen, float speed)
        {
            DoorStones o = New<DoorStones>(g, "Door Stones", speed);
            o.lean = lean;
            o.made = clock + o.Left;
            o.arrive[0] = nearOpen ? Edge : 0f; o.arrive[1] = farOpen ? Edge : 0f;
            for (int i = 0; i < 2; i++)
            {
                var hang = new GameObject("Hang").transform;
                hang.SetParent(o.transform, false);
                hang.localRotation = Quaternion.Euler(0f, 0f, lean * Mathf.Rad2Deg);
                o.stones[i] = Menhir(hang, 1.36f, Broad, Thick, o.lids, i);
                o.stones[i].localPosition = new Vector3(0f, i == 0 ? -Pivot : Pivot, 0f);
            }
            o.Draw(0f);
            return o;
        }

        /// <summary>One standing stone lying along its x: rough, mossed at the top, with a pair of shut eyes on each face.</summary>
        public static Transform Menhir(Transform on, float half, float broad, float thick, List<Transform> lids, int seed, bool kills = true)
        {
            Transform t = new GameObject("Stone").transform;
            t.SetParent(on, false);
            ObstacleLook look = ObstacleLook.Of(32, Skin.Stone).Lit(new Color(1f, 0.3f, 0.1f));
            look.Body = kills ? new Color(0.78f, 0.7f, 0.84f) : new Color(0.56f, 0.5f, 0.64f);
            Material hot = Look.Glow(look.Edge, 2.4f);
            var meshes = new List<Mesh>();
            for (int f = 0; f < 2; f++)
            {
                Transform face = new GameObject("Face").transform;
                face.SetParent(t, false);
                face.localRotation = Quaternion.Euler(f * 180f, 0f, 0f);
                ObstacleArt.Bar(face, look, half * 2f, broad, thick * 2f, meshes, new List<MeshRenderer>());
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform lid = new GameObject("Eye").transform;
                    lid.SetParent(face, false);
                    lid.localPosition = new Vector3(half * 0.3f, broad * 0.36f * s, -thick - 0.08f);
                    lids.Add(lid);
                    MeshKit.Child(lid, "Glow", MeshKit.Octa(0.07f, 0.17f, 0.05f), Look.Glow(Moss, 2.6f), Vector3.zero, Vector3.zero);
                }
                for (int k = 0; k < 4; k++)      // a line of worn carving
                    MeshKit.Child(face, "Rune", MeshKit.Box(new Vector3(0.05f, broad * (0.5f + 0.25f * (k % 2)), 0.03f)), Look.Glow(Moss, 0.7f), new Vector3(-half * (0.1f + 0.2f * k), 0f, -thick - 0.05f), new Vector3(0f, 0f, 14f * (k % 3 - 1)));
            }
            for (int s = -1; s <= 1 && kills; s += 2)      // a hot line down each of its corners
                for (int f = -1; f <= 1; f += 2) MeshKit.Child(t, "Edge", MeshKit.Box(new Vector3(half * 2f, 0.03f, 0.03f)), hot, new Vector3(0f, broad * s, thick * f), Vector3.zero);
            for (int k = 0; k < 5; k++)
                MeshKit.Child(t, "Moss", MeshKit.Ico(broad * 0.3f, 1, 0.3f, (seed + k) % 6), Look.Lit(new Color(0.3f, 0.66f, 0.5f), 0.15f), new Vector3(half * 0.98f, (k - 2) * broad * 0.42f, 0f), Vector3.zero).transform.localScale = new Vector3(0.7f, 1f, 0.9f);
            return t;
        }

        float AngleOf(int i, float t) => arrive[i] + (i == 0 ? 1f : -1f) * (TurnAt(made - t) - TurnAt(made));

        protected override float HalfDepth => (Broad + 0.1f) * Tunnel.RingRadius;

        protected override void Draw(float dt)
        {
            for (int i = 0; i < 2; i++) stones[i].localRotation = Quaternion.AngleAxis(AngleOf(i, Left) * Mathf.Rad2Deg, Vector3.right);
            Open(lids, Noticed);
        }

        public static void Open(List<Transform> lids, float wide) { foreach (Transform e in lids) e.localScale = new Vector3(Mathf.Lerp(0.12f, 1.25f, wide), 1f, Mathf.Lerp(0.3f, 1f, wide)); }

        protected override bool Hits(Vector2 p, float hull, float depth, float t)
        {
            float off = -Mathf.Sin(lean) * p.x + Mathf.Cos(lean) * p.y;
            for (int i = 0; i < 2; i++)
            {
                float a = AngleOf(i, t), c = Mathf.Cos(a), s = Mathf.Sin(a), y = off - (i == 0 ? -Pivot : Pivot);
                float u = Mathf.Max(0f, Mathf.Abs(y * c + depth * s) - Broad), v = Mathf.Max(0f, Mathf.Abs(depth * c - y * s) - Thick);
                if (u * u + v * v < hull * hull) return true;
            }
            return false;
        }
    }

    /// <summary>Stage 32's hills: hanging stones the size of them, in pairs either side of the lane, turning and stopping with the rest.</summary>
    public sealed class Hills : StageScene
    {
        const int Count = 12;
        const float Space = 38f;
        readonly Transform[] hills = new Transform[Count];
        readonly Vector3[] at = new Vector3[Count];
        readonly List<Transform> lids = new List<Transform>();

        public static void Raise(Game g)
        {
            Hills h = Begin<Hills>(g, "Hills");
            for (int i = 0; i < Count; i++)
            {
                h.hills[i] = new GameObject("Hill").transform;
                h.hills[i].SetParent(h.transform, false);
                DoorStones.Menhir(h.hills[i], 1.36f, 0.6f, 0.16f, h.lids, i, false);
                h.hills[i].localScale = Vector3.one * Random.Range(12f, 17f);
                h.Set(i, 160f + i / 2 * Space);
            }
        }

        void Set(int i, float z) => at[i] = new Vector3((i % 2 == 0 ? -1f : 1f) * Random.Range(27f, 38f), Random.Range(-7f, 9f), z);

        protected override void Step(float dt)
        {
            DoorStones.Clock(dt);
            Railscape rail = Railscape.I;
            if (rail != null && !Ending) rail.SpeedScale = Mathf.Lerp(1f, 0.35f, DoorStones.Noticed);     // you hold your breath too
            for (int i = 0; i < Count; i++)
            {
                at[i].z -= Rail * dt;
                if (at[i].z < -44f) { if (Ending) { hills[i].gameObject.SetActive(false); continue; } Set(i, at[i].z + Space * Count / 2); }
                hills[i].localPosition = at[i] + Bend(at[i].z);
                float turn = DoorStones.TurnNow * 0.4f * (i % 2 == 0 ? 1f : -1f) + i;
                // Noticing, they have all come round to face you.
                hills[i].localRotation = Quaternion.Euler(0f, 0f, 90f + (i * 37 % 5 - 2) * 5f) * Quaternion.AngleAxis(Mathf.LerpAngle(turn * Mathf.Rad2Deg, at[i].x > 0f ? 30f : -30f, DoorStones.Noticed), Vector3.right);
            }
            DoorStones.Open(lids, DoorStones.Noticed);
        }

        protected override void OnDestroy() { if (Railscape.I != null) Railscape.I.SpeedScale = 1f; base.OnDestroy(); }
    }

    /// <summary>A letter, sealed: shared by stage 34's flocks, its moment and its boss.</summary>
    static class Post
    {
        public static readonly Color Paper = new Color(1f, 0.95f, 0.78f), Slate = new Color(0.3f, 0.36f, 0.52f), Hot = new Color(1f, 0.2f, 0.06f), Wax = new Color(1f, 0.05f, 0.05f);
        static Mesh fold;

        /// <summary>An envelope one unit wide: its body, and the V of its flap.</summary>
        public static (Transform t, MeshRenderer body, MeshRenderer flap) Make(Transform on)
        {
            Transform t = new GameObject("Letter").transform;
            t.SetParent(on, false);
            var body = MeshKit.Child(t, "Paper", MeshKit.Box(new Vector3(1f, 0.64f, 0.05f)), Look.Lit(Paper, 0.35f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            if (fold == null)
            {
                var k = new MeshKit();
                const float w = 0.045f;
                for (int s = -1; s <= 1; s += 2)
                    for (int face = -1; face <= 1; face += 2)
                    {
                        Vector3 a = new Vector3(0.5f * s, 0.32f, 0.032f * face), b = new Vector3(0f, -0.06f, 0.032f * face), up = new Vector3(0f, w * 1.6f, 0f);
                        k.Quad(a - up, a, b, b - up, Vector3.forward * face);
                    }
                fold = k.Build("letter flap");
                fold.hideFlags = HideFlags.HideAndDontSave;
            }
            var flap = MeshKit.Child(t, "Flap", UnityEngine.Object.Instantiate(fold), Look.Glow(new Color(1f, 0.75f, 0.35f), 1.1f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            return (t, body, flap);
        }

        public static void Harden(MeshRenderer body, MeshRenderer flap, bool hard)
        {
            body.sharedMaterial = hard ? Look.Lit(Slate, 0.25f) : Look.Lit(Paper, 0.35f);
            flap.sharedMaterial = hard ? Look.Glow(Hot, 2.4f) : Look.Glow(new Color(1f, 0.75f, 0.35f), 1.1f);
        }
    }

    /// <summary>
    /// Stage 34's obstacle: a flock of letters that comes up out of the fog and wheels round the ring. Where it bunches the
    /// letters lock edge to edge, go dark as slate and light at the edges, and nothing gets through; the rest only flutter,
    /// inside the ring and out, never on it.
    /// </summary>
    public sealed class LetterFlock : Standing
    {
        const float Gather = 1.1f, Inner = 0.7f, Outer = 1.3f;
        const int Each = 27;
        sealed class Clump { public float At, Half, Rate, On, Off; public Transform Bars; public bool Hard; }
        sealed class Leaf { public Transform T; public MeshRenderer Body, Flap; public Clump In; public float SlotA, SlotR, A, R, Drift, Tumble, Phase, Late; }

        readonly List<Clump> clumps = new List<Clump>();
        readonly List<Leaf> leaves = new List<Leaf>();
        Transform model;
        float fromZ;

        public static LetterFlock Create(Transform parent, float speed, float stay)
        {
            LetterFlock f = New<LetterFlock>(parent, "Letter Flock", SpawnZ / speed, stay, true);
            f.fromZ = SpawnZ;
            f.model = new GameObject("Model").transform;
            f.model.SetParent(f.transform, false);
            for (int i = 0; i < 26; i++) f.Leaf_(null, 0f, 0f);
            f.Carry(f.model, SpawnZ);
            return f;
        }

        /// <summary>A solid clump about this angle from on to off (seconds after the flock lands), wheeling at rate. It gathers for a second first.</summary>
        public LetterFlock Bunch(float at, float half, float rate, float on, float off)
        {
            var c = new Clump { At = at, Half = half, Rate = rate, On = on, Off = off };
            c.Bars = new GameObject("Edges").transform;
            c.Bars.SetParent(model, false);
            for (int s = -1; s <= 1; s += 2)
                MeshKit.Child(c.Bars, "Edge", MeshKit.Box(new Vector3(Outer - Inner, 0.03f, 0.12f)), Look.Glow(Post.Hot, 2.8f), new Vector3(Mathf.Cos(half * s), Mathf.Sin(half * s), 0f) * (Inner + Outer) * 0.5f + Vector3.back * 0.06f, new Vector3(0f, 0f, half * s * Mathf.Rad2Deg));
            c.Bars.gameObject.SetActive(false);
            clumps.Add(c);
            for (int i = 0; i < Each; i++) Leaf_(c, ((i / 3 + 0.5f) / (Each / 3) * 2f - 1f) * half * 0.94f, Mathf.Lerp(Inner + 0.09f, Outer - 0.09f, i % 3 / 2f));
            return this;
        }

        void Leaf_(Clump c, float a, float r)
        {
            var (t, body, flap) = Post.Make(model);
            bool outside = Random.value < 0.6f;
            leaves.Add(new Leaf { T = t, Body = body, Flap = flap, In = c, SlotA = a, SlotR = r, A = Random.value * Tunnel.TwoPi, R = outside ? Random.Range(1.5f, 2.1f) : Random.Range(0.15f, 0.55f),
                Drift = Random.Range(0.5f, 1.1f), Tumble = Random.Range(60f, 170f), Phase = Random.value * 9f, Late = Random.Range(0f, 0.35f) });
        }

        float AngleOf(Clump c, float at) => c.At + c.Rate * Mathf.Clamp(at - WarnTime - c.On, 0f, c.Off - c.On);

        // Three or more leave only the gaps between them: go round in one.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, clumps.Count > 2 ? Mathf.Min(within, 0.6f) : within);
        public override float LaneAt(float angle)
        {
            if (clumps.Count != 3 || clumps[0].On != clumps[2].On || Age > WarnTime + clumps[0].Off || Age < WarnTime + clumps[0].On - Gather) return float.NaN;
            float best = float.NaN;
            foreach (Clump c in clumps)
            {
                float gap = AngleOf(c, Age + 0.15f) + Mathf.PI / 3f;
                if (float.IsNaN(best) || Mathf.Abs(Tunnel.Delta(angle, gap)) < Mathf.Abs(Tunnel.Delta(angle, best))) best = gap;
            }
            return best;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, t = at - WarnTime;
            if (r < Inner - hull || r > Outer + hull) return false;
            foreach (Clump c in clumps)
                if (t >= c.On && t < c.Off && Mathf.Abs(Tunnel.Delta(AngleOf(c, at), Mathf.Atan2(p.y, p.x))) < c.Half + Mathf.Atan(hull / Mathf.Max(0.1f, r))) return true;
            return false;
        }

        // It flies up at full speed and stops, rather than hanging far off for most of its time.
        public override void Tick(float dt, Game game)
        {
            base.Tick(dt, game);
            if (Dead) return;
            float z = Left01 > 0f ? -16f * Left01 * Left01 : fromZ * Mathf.Clamp01(1f - Warned01);
            model.localPosition = new Vector3(0f, 0f, z);
            model.localScale = Vector3.one * Tunnel.ConeRadius(Mathf.Max(0f, z));
        }

        protected override void Draw(float dt)
        {
            float t = Age - WarnTime;
            foreach (Clump c in clumps)
            {
                bool hard = t >= c.On && t < c.Off;
                if (hard != c.Hard)
                {
                    c.Hard = hard;
                    AudioHub.I.Play(hard ? Sfx.Hit : Sfx.WallPass, 0.7f, hard ? 0.5f : 1.3f);
                    foreach (Leaf l in leaves) if (l.In == c) Post.Harden(l.Body, l.Flap, hard);
                }
                bool warn = t > c.On - Gather && t < c.On && Mathf.Repeat(Age * 9f, 1f) < 0.55f;
                if (c.Bars.gameObject.activeSelf != (hard || warn)) c.Bars.gameObject.SetActive(hard || warn);
                c.Bars.localRotation = Quaternion.Euler(0f, 0f, AngleOf(c, Age) * Mathf.Rad2Deg);
            }
            foreach (Leaf l in leaves)
            {
                l.A += l.Drift * dt;
                float a = l.A, r = l.R + 0.06f * Mathf.Sin(Age * 2f + l.Phase), g = 0f, lie = l.Tumble * Age + l.Phase * 40f;
                Quaternion loose = Quaternion.Euler(lie * 0.7f, lie, lie * 0.4f);
                if (l.In != null)
                {
                    float on = l.In.On;
                    g = t < on ? Tunnel.EaseInOut((t - on + Gather - l.Late * 0.5f) / (Gather - l.Late * 0.5f - 0.05f)) : 1f - Tunnel.EaseInOut((t - l.In.Off - l.Late * 0.4f) / 0.6f);
                    float slot = AngleOf(l.In, Age) + l.SlotA;
                    a += Tunnel.Delta(a, slot) * g; r = Mathf.Lerp(r, l.SlotR, g);
                    if (t > l.In.Off && l.R < 1f && g > 0f) r = Mathf.Lerp(l.R, l.SlotR, g);
                }
                l.T.localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, l.In != null && l.In.Hard ? 0f : 0.12f * Mathf.Sin(l.Phase));
                l.T.localRotation = Quaternion.Slerp(loose, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f), g);
                float wide = l.In != null ? Mathf.Lerp(0.17f, l.In.Half * 2.15f * l.SlotR / (Each / 3), g) : 0.17f;
                l.T.localScale = new Vector3(wide, Mathf.Lerp(0.17f, 0.33f, g), 0.17f);
            }
        }
    }

    /// <summary>Stage 34's place: post adrift either side of the lane, in slow glowing drifts.</summary>
    public sealed class PostDrift : StageScene
    {
        const int Count = 130;
        readonly Transform[] letters = new Transform[Count];
        readonly Vector3[] at = new Vector3[Count];

        public static void Loose(Game g)
        {
            PostDrift d = Begin<PostDrift>(g, "Post Drift");
            for (int i = 0; i < Count; i++) { d.letters[i] = Post.Make(d.transform).t; d.letters[i].localScale = Vector3.one * Random.Range(1f, 2.4f); d.Set(i, Random.Range(145f, 330f)); }
        }

        void Set(int i, float z)
        {
            int drift = i % 9;           // in drifts: nine of them, each a band wound round the lane
            float a = drift * 0.7f + Random.Range(-0.35f, 0.35f), r = 16f + drift % 3 * 7f + Random.Range(-2.5f, 2.5f);
            at[i] = new Vector3(a, r, z);
        }

        protected override void Step(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                at[i].z -= Rail * (0.75f + 0.05f * (i % 9)) * dt;
                if (at[i].z < -20f) { if (Ending) { letters[i].gameObject.SetActive(false); continue; } Set(i, at[i].z + 190f); }
                float z = at[i].z, a = at[i].x + z * 0.018f + Age * 0.05f;
                letters[i].localPosition = Bend(z) + new Vector3(Mathf.Cos(a) * at[i].y, Mathf.Sin(a) * at[i].y + Mathf.Sin(Age + i) * 0.6f, z);
                letters[i].localRotation = Quaternion.Euler(Age * 40f + i * 50f, Age * (30f + i % 7 * 9f), i * 23f);
            }
        }
    }

    /// <summary>
    /// Stage 34's moment: one envelope comes tumbling out of the rest and slaps against the canopy. It is addressed to you. It
    /// shivers there for two seconds and is off, turning over as it goes, so that who it is from is only a scribble.
    /// </summary>
    public sealed class Envelope : StageScene
    {
        const float Flight = 1.5f, Held = 1.9f, Off = 0.7f;
        static readonly Color Ink = new Color(0.1f, 0.09f, 0.24f);
        static readonly Dictionary<char, float[]> Strokes = new Dictionary<char, float[]>       // x, y, x, y a stroke, in a box 0.7 by 1
        {
            ['T'] = new[] { 0f, 1f, 0.7f, 1f, 0.35f, 1f, 0.3f, 0f },
            ['.'] = new[] { 0.1f, 0f, 0.17f, 0.08f },
            ['S'] = new[] { 0.6f, 0.92f, 0.2f, 1f, 0.2f, 1f, 0.06f, 0.72f, 0.06f, 0.72f, 0.56f, 0.36f, 0.56f, 0.36f, 0.4f, 0f, 0.4f, 0f, 0f, 0.1f },
            ['P'] = new[] { 0.1f, 0f, 0.14f, 1f, 0.14f, 1f, 0.6f, 0.86f, 0.6f, 0.86f, 0.56f, 0.56f, 0.56f, 0.56f, 0.12f, 0.46f },
            ['R'] = new[] { 0.1f, 0f, 0.14f, 1f, 0.14f, 1f, 0.6f, 0.86f, 0.6f, 0.86f, 0.54f, 0.58f, 0.54f, 0.58f, 0.12f, 0.48f, 0.26f, 0.5f, 0.66f, 0f },
            ['A'] = new[] { 0f, 0f, 0.36f, 1f, 0.36f, 1f, 0.66f, 0f, 0.14f, 0.38f, 0.56f, 0.38f },
            ['G'] = new[] { 0.62f, 0.86f, 0.34f, 1f, 0.34f, 1f, 0.05f, 0.62f, 0.05f, 0.62f, 0.12f, 0.16f, 0.12f, 0.16f, 0.4f, 0f, 0.4f, 0f, 0.62f, 0.2f, 0.62f, 0.2f, 0.62f, 0.46f, 0.62f, 0.46f, 0.36f, 0.46f }
        };
        Transform paper;
        bool landed, left;

        public static void Deliver(Game g)
        {
            Envelope e = Begin<Envelope>(g, "Envelope");
            Transform p = e.paper = new GameObject("Paper").transform;
            p.SetParent(e.transform, false);
            void Slab(Vector3 size, Vector3 at, Color c, float deg = 0f, float glow = 0.3f) => MeshKit.Child(p, "Part", MeshKit.Box(size), Look.Lit(c, glow), at, new Vector3(0f, 0f, deg));
            Slab(new Vector3(8.6f, 5.2f, 0.12f), Vector3.zero, new Color(0.96f, 0.88f, 0.7f), 0f, 0.42f);
            for (int s = -1; s <= 1; s += 2) { Slab(new Vector3(8.6f, 0.09f, 0.14f), new Vector3(0f, 2.56f * s, 0f), new Color(0.7f, 0.55f, 0.4f)); Slab(new Vector3(0.09f, 5.2f, 0.14f), new Vector3(4.26f * s, 0f, 0f), new Color(0.7f, 0.55f, 0.4f)); }
            Slab(new Vector3(1.3f, 1.5f, 0.1f), new Vector3(3.2f, 1.4f, -0.06f), new Color(0.75f, 0.2f, 0.22f));           // the stamp, and its postmark
            Slab(new Vector3(0.9f, 1.1f, 0.1f), new Vector3(3.2f, 1.4f, -0.08f), new Color(0.95f, 0.75f, 0.6f));
            for (int i = 0; i < 4; i++) Slab(new Vector3(2.2f, 0.07f, 0.04f), new Vector3(1.7f, 1.05f + i * 0.26f, -0.13f), Ink, 5f * Mathf.Sin(i * 2f), 0f);
            Write(p, "T. SPRAGG", new Vector3(-3.3f, -0.4f, -0.1f), 1.05f);
            for (int line = 0; line < 2; line++)          // somewhere, in a hurry
                for (int i = 0; i < 13; i++) Slab(new Vector3(0.36f, 0.09f, 0.04f), new Vector3(-2.4f + i * 0.3f, -1.15f - line * 0.62f, -0.09f), Ink, i * 5 % 3 == 0 ? 58f : -42f, 0f);
            // The back: the flap, a blot of wax, and a name too smeared to read.
            for (int s = -1; s <= 1; s += 2) Slab(new Vector3(4.9f, 0.1f, 0.04f), new Vector3(2.12f * s, 1.3f, 0.09f), new Color(0.6f, 0.45f, 0.35f), 30f * s);
            MeshKit.Child(p, "Wax", MeshKit.Prism(9, 0.6f, 0.2f), Look.Lit(Post.Wax, 0.5f), new Vector3(0f, 0.1f, 0.1f), Vector3.zero);
            for (int i = 0; i < 9; i++) Slab(new Vector3(0.5f, 0.14f, 0.03f), new Vector3(-1.6f + i * 0.4f, -1.5f, 0.08f), new Color(0.35f, 0.3f, 0.4f), i * 7 % 4 * 25f - 40f, 0f);
            e.Step(0f);
        }

        static void Write(Transform on, string text, Vector3 at, float size)
        {
            foreach (char c in text)
            {
                if (Strokes.TryGetValue(c, out float[] s))
                    for (int i = 0; i + 3 < s.Length; i += 4)
                    {
                        Vector2 a = new Vector2(s[i] + s[i + 1] * 0.18f, s[i + 1]) * size, b = new Vector2(s[i + 2] + s[i + 3] * 0.18f, s[i + 3]) * size, d = b - a;      // slanted, as people do
                        MeshKit.Child(on, "Ink", MeshKit.Box(Vector3.one), Look.Lit(Ink), at + (Vector3)((a + b) * 0.5f), new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg)).transform.localScale = new Vector3(d.magnitude + 0.09f, 0.13f, 0.05f);
                    }
                at.x += size * (c == '.' ? 0.36f : c == ' ' ? 0.4f : 0.86f);
            }
        }

        protected override void Step(float dt)
        {
            Vector3 rest = new Vector3(0.4f, 1.9f, -6.2f);
            float t = Age;
            if (t < Flight)
            {
                float u = t / Flight;
                paper.localPosition = Vector3.Lerp(new Vector3(22f, 14f, 170f), rest, Mathf.Pow(u, 0.75f)) + new Vector3(Mathf.Sin(u * 9f), Mathf.Cos(u * 7f), 0f) * 6f * (1f - u);
                paper.localRotation = Quaternion.Euler(720f * (1f - u), 360f * (1f - u), -7f + 200f * (1f - u));
                return;
            }
            if (!landed) { landed = true; AudioHub.I.Play(Sfx.Hit, 0.9f, 0.45f); AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.5f); Juice.I.Shake(0.4f); }
            t -= Flight;
            if (t < Held)
            {
                float shiver = 0.5f + 0.5f * t / Held;          // the wind is getting under it
                paper.localPosition = rest + new Vector3(0f, -0.12f * t, 0f);
                paper.localRotation = Quaternion.Euler(Mathf.Sin(t * 47f) * 2.2f * shiver, Mathf.Sin(t * 39f) * 2.6f * shiver, -7f + Mathf.Sin(t * 5f) * 1.2f);
                return;
            }
            if (!left) { left = true; AudioHub.I.Play(Sfx.WallPass, 0.9f, 1.1f); }
            float o = (t - Held) / Off;
            paper.localPosition = rest + new Vector3(15f * o * o, 9f * o * o, -3f * o);
            paper.localRotation = Quaternion.Euler(0f, 190f * o, -7f - 60f * o);
            if (o > 1.2f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Stage 35's obstacle: five toadstools grown in from the wall, their caps swelling until they jam shut and sagging open
    /// again, each on its own breath. The pattern says how each will be as it reaches the ring: O swollen, o sagged.
    /// </summary>
    public sealed class Caps : Passer
    {
        const float Stand = 1.3f, Small = 0.17f, Big = 0.8f, Emptied = 3.2f;
        static readonly Color Gill = new Color(0.49f, 1f, 0.6f);
        static float puffAt = float.MinValue;

        sealed class Cap { public float At, Phase, Period; public Transform T, Dome; }
        readonly List<Cap> caps = new List<Cap>();
        float round;        // above 0, one sag goes round the five of them in this long
        bool puffed;

        public static void Reset() => puffAt = float.MinValue;
        /// <summary>In so many seconds every cap there is lets go at once.</summary>
        public static void PuffAll(Game g, float after) => puffAt = Time.time + after;
        public static float PuffedFor => puffAt == float.MinValue ? -1f : Time.time - puffAt;

        public static Caps Create(Game g, float angle, float speed, string pattern)
        {
            Caps o = New<Caps>(g, "Caps", speed);
            int n = pattern.Length;
            for (int i = 0; i < n; i++)
            {
                // The first in the pattern is on you.
                var c = new Cap { At = angle + i * Tunnel.TwoPi / n, Phase = pattern[i] == 'o' ? 0f : 0.5f, Period = 2.1f + 0.35f * (i * 2 % n) };
                c.T = Toadstool(o.transform, i, out c.Dome, true);
                c.T.localRotation = Quaternion.Euler(0f, 0f, c.At * Mathf.Rad2Deg);
                o.caps.Add(c);
            }
            o.Draw(0f);
            return o;
        }

        /// <summary>It halts in the ring for this long, and the sag goes round once every so many seconds: go with it.</summary>
        public Caps Stay(float seconds, float roundIn) { StayFor = seconds; round = roundIn; Left += 0.4f; return this; }

        /// <summary>A toadstool growing in along -x from far out on +x; its dome is one unit across its half.</summary>
        static Transform Toadstool(Transform on, int seed, out Transform dome, bool hot)
        {
            Transform t = new GameObject("Toadstool").transform;
            t.SetParent(on, false);
            dome = new GameObject("Dome").transform;
            dome.SetParent(t, false);
            dome.localPosition = new Vector3(Stand, 0f, 0f);
            Color flesh = seed % 2 == 0 ? new Color(0.78f, 0.36f, 0.5f) : new Color(0.62f, 0.36f, 0.62f), pale = new Color(0.9f, 0.84f, 0.76f);
            MeshKit.Child(t, "Stalk", MeshKit.Box(new Vector3(1f, 0.16f, 0.16f)), Look.Lit(pale, 0.15f), new Vector3(Stand + 0.5f, 0f, 0.05f), Vector3.zero);
            MeshKit.Child(dome, "Cap", MeshKit.Ico(0.97f, 2), Look.Lit(flesh, 0.16f), Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1f, 1f, 0.7f);
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.PI + (k - 4) * 0.36f, r = k % 2 == 0 ? 0.74f : 0.45f;
                MeshKit.Child(dome, "Spot", MeshKit.Ico(k % 3 == 0 ? 0.13f : 0.08f, 1), Look.Glow(Gill, 1.3f), new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.7f * Mathf.Sqrt(1f - r * r)), Vector3.zero).transform.localScale = new Vector3(1f, 1f, 0.5f);
            }
            if (hot) MeshKit.Child(dome, "Rim", MeshKit.Arc(0.95f, 1f, 0f, Tunnel.TwoPi, 30, 0.06f), Look.Glow(new Color(1f, 0.26f, 0.08f), 2.4f), new Vector3(0f, 0f, -0.12f), Vector3.zero);
            return t;
        }

        /// <summary>How swollen, 0 to 1, with t seconds to go.</summary>
        float Swell(Cap c, float t)
        {
            float u = round > 0f ? Tunnel.Delta(0f, (c.At - caps[0].At) + Tunnel.TwoPi * Mathf.Min(0f, t) / round) / Tunnel.TwoPi : 0f;
            float s = round > 0f ? Tunnel.EaseInOut((Mathf.Abs(u) - 0.13f) / 0.1f)
                                 : Tunnel.EaseInOut(0.5f - 1.15f * Mathf.Cos((c.Phase - t / c.Period) * Tunnel.TwoPi));
            float puff = Time.time + (Left - t) - puffAt;
            return puffAt == float.MinValue || puff < 0f || puff > Emptied ? s : s * (1f - Mathf.Clamp01(puff / 0.15f) * Mathf.Clamp01((Emptied - puff) / 0.6f));
        }

        float SizeOf(Cap c, float t) => Mathf.Lerp(Small, Big, Swell(c, t));

        protected override void Draw(float dt)
        {
            foreach (Cap c in caps)
            {
                float s = SizeOf(c, Left), wobble = 1f + 0.05f * Mathf.Sin(Left * 17f + c.At);
                c.Dome.localScale = new Vector3(s, s, Mathf.Min(s, 0.45f) * wobble);
            }
            if (puffed || PuffedFor < 0f || PuffedFor > 0.5f) return;
            puffed = true;
            foreach (Cap c in caps) { Effects.I.Burst(c.Dome.position, Gill, 2.2f, 16, false); Effects.I.Sparkle(c.Dome.position, Gill, 10, 1.6f); }
        }

        protected override bool Hits(Vector2 p, float hull, float depth, float t)
        {
            foreach (Cap c in caps)
                if (Vector2.Distance(p, new Vector2(Mathf.Cos(c.At), Mathf.Sin(c.At)) * Stand) < SizeOf(c, t) + hull) return true;
            return false;
        }

        public override float LaneAt(float angle)
        {
            if (round <= 0f || Left > 1f || Left < -StayFor) return float.NaN;
            return caps[0].At - Tunnel.TwoPi * Mathf.Min(0f, Left - 0.15f) / round;
        }
    }

    /// <summary>
    /// Stage 35's place and its moment: pale toadstools tall as steeples, lit from beneath, both sides of the lane. When the
    /// caps all puff together these do too, and for a few seconds it snows upward, in green.
    /// </summary>
    public sealed class Steeples : StageScene
    {
        const int Count = 18;
        const float Space = 22f;
        static readonly Color Green = new Color(0.3f, 1f, 0.45f);
        readonly Transform[] grown = new Transform[Count], domes = new Transform[Count];
        readonly Vector3[] at = new Vector3[Count];
        readonly float[] tall = new float[Count];
        ParticleSystem snow;
        float due;
        bool puffed;

        public static void Grow(Game g)
        {
            Steeples s = Begin<Steeples>(g, "Steeples");
            for (int i = 0; i < Count; i++)
            {
                Transform t = s.grown[i] = new GameObject("Steeple").transform;
                t.SetParent(s.transform, false);
                float h = s.tall[i] = Random.Range(17f, 31f), w = h * 0.28f;
                Color pale = new Color(0.86f, 0.82f, 0.76f), flesh = i % 3 == 0 ? new Color(0.74f, 0.42f, 0.52f) : new Color(0.7f, 0.64f, 0.7f);
                MeshKit.Child(t, "Stalk", MeshKit.Prism(9, 1f, 1f), Look.Lit(pale, 0.12f), new Vector3(0f, h * 0.5f, 0f), new Vector3(90f, 0f, 0f)).transform.localScale = new Vector3(w * 0.17f, w * 0.17f, h);
                MeshKit.Child(t, "Foot", MeshKit.Ico(w * 0.34f, 1, 0.15f, i % 6), Look.Glow(Green, 0.9f), Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Gills", MeshKit.Prism(18, 1f, 1f), Look.Glow(Green, 0.8f), new Vector3(0f, h - w * 0.06f, 0f), new Vector3(90f, 0f, 0f)).transform.localScale = new Vector3(w * 0.86f, w * 0.86f, w * 0.12f);
                s.domes[i] = new GameObject("Dome").transform;
                s.domes[i].SetParent(t, false);
                s.domes[i].localPosition = new Vector3(0f, h, 0f);
                MeshKit.Child(s.domes[i], "Cap", MeshKit.Ico(1f, 2), Look.Lit(flesh, 0.12f), Vector3.zero, Vector3.zero).transform.localScale = new Vector3(w, w * 0.62f, w);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 1.047f + i;
                    MeshKit.Child(s.domes[i], "Spot", MeshKit.Ico(w * 0.1f, 1), Look.Glow(Green, 1.1f), new Vector3(Mathf.Cos(a) * w * 0.72f, w * 0.42f, Mathf.Sin(a) * w * 0.72f), Vector3.zero);
                }
                s.Set(i, 150f + i / 2 * Space);
            }
            s.snow = Snow(s.transform);
        }

        static ParticleSystem Snow(Transform on)
        {
            var go = new GameObject("Spores");
            go.transform.SetParent(on, false);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true; main.playOnAwake = false; main.maxParticles = 2600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission; emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape; shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true; noise.strength = 1.4f; noise.frequency = 0.25f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = Look.Particle(1.5f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        void Set(int i, float z) => at[i] = new Vector3((i % 2 == 0 ? -1f : 1f) * (15f + tall[i] * 0.28f + Random.Range(0f, 13f)), -15f - Random.Range(0f, 5f), z);

        void Spore(Vector3 p, float rise)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = new Vector3(Random.Range(-0.8f, 0.8f), rise, -Rail * 0.25f), startColor = Color.Lerp(Green, new Color(0.8f, 1f, 0.7f), Random.value * 0.6f), startSize = Random.Range(0.35f, 0.95f), startLifetime = Random.Range(3f, 4.6f) };
            snow.Emit(e, 1);
        }

        protected override void Step(float dt)
        {
            float puff = Caps.PuffedFor;
            for (int i = 0; i < Count; i++)
            {
                at[i].z -= Rail * dt;
                if (at[i].z < -32f) { if (Ending) { grown[i].gameObject.SetActive(false); continue; } Set(i, at[i].z + Space * Count / 2); }
                grown[i].localPosition = at[i] + Bend(at[i].z);
                float breath = puff > -0.7f && puff < 0f ? 1f + 0.35f * (puff + 0.7f) : puff >= 0f && puff < 1.2f ? Mathf.Lerp(0.62f, 1f, Tunnel.EaseOut(puff / 1.2f)) : 1f + 0.05f * Mathf.Sin(Age * 1.7f + i * 1.3f);
                domes[i].localScale = new Vector3(2f - breath, breath, 2f - breath);
            }
            if (puff < 0f || puff > 5f) return;
            if (!puffed)
            {
                puffed = true;
                AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.5f); AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.4f);
                Juice.I.Shake(0.3f); Juice.I.Flash(new Color(0.4f, 1f, 0.55f), 0.22f);
                for (int i = 0; i < Count; i++) for (int k = 0; k < 40 && at[i].z < 110f; k++) Spore(domes[i].position + Random.insideUnitSphere * tall[i] * 0.25f, Random.Range(3f, 13f));
            }
            for (due += dt * 380f * Mathf.Clamp01((4.2f - puff) * 2f); due > 1f; due--) Spore(new Vector3(Random.Range(-34f, 34f), Random.Range(-20f, 6f), Random.Range(-6f, 75f)), Random.Range(4f, 9f));
        }
    }
}
