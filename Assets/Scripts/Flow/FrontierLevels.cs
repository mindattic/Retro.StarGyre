using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The five far stages (RSG-T91), once sectors 16 to 20: past the Citadel, out to the edge of the map. Each is built round one kind of
    /// obstacle - spinning doors, a street to race down, lightning, turning frames - and the last uses them all.
    /// Same arc as the others: a calm opener, the obstacle alone, then with enemies, a breather, the climax, the boss.
    /// </summary>
    public static partial class Levels
    {
        static readonly Color Brass = new Color(1f, 0.7f, 0.25f), NeonPink = new Color(1f, 0.15f, 0.6f), NeonCyan = new Color(0.2f, 0.95f, 1f),
                              StormBlue = new Color(0.55f, 0.85f, 1f), HoleViolet = new Color(0.65f, 0.35f, 1f);

        static BarGate SpinDoor(Game g, int vanes, float speed, float spin, Color trim) => BarGate.Door(g.HazardRoot, vanes, speed, spin, trim);
        static Bolt BoltAt(Game g, float off, float warn) => Bolt.Create(g.HazardRoot, (g.Player.Alive ? g.Player.Angle : 0f) + off, warn, StormBlue);

        /// <summary>Stage 80: inside a clock the size of a moon. Spinning doors, slow ones first; ends at the Clockmaker.</summary>
        static LevelDef Cogworks()
        {
            var l = new LevelDef
            {
                Name = "THE COGWORKS", Subtitle = "Stage 80",
                Theme = new Theme
                {
                    Background = new Color(0.035f, 0.022f, 0.012f), Fog = new Color(0.1f, 0.062f, 0.03f),
                    Tunnel = new Color(0.8f, 0.55f, 0.2f), Stars = new Color(1f, 0.85f, 0.6f), Accent = new Color(1f, 0.74f, 0.28f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 5, Scenery = Scenery.Clockwork, OrbitGuide = false,
                    RailSpeed = 24f, RailBend = 0.35f, FogStart = 30f, FogEnd = 165f
                }
            };
            l.Add(new BannerStep("STAGE 80", "THE COGWORKS", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "1111111111111111", Streams = 2, SpinTurns = 1.4f, FormationSpin = 0.35f, DiveEvery = 2.3f, FireEvery = 99f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Spinning doors - fly the gap as it comes round", 2.4f));
            l.Add(new HazardStep()
                .Add(0.3f, g => SpinDoor(g, 2, 22f, 0.35f, Brass))
                .Add(2.8f, g => SpinDoor(g, 2, 23f, -0.55f, Brass))
                .Add(2.6f, g => SpinDoor(g, 3, 23f, 0.45f, Brass))
                .Add(2.6f, g => SpinDoor(g, 3, 24f, -0.65f, Brass)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "2112112112112112", Streams = 3, SpinTurns = -1.5f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 1.95f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            // The movement: doors in step, each turning against the one before.
            l.Add(new BannerStep("", "Doors in step - each turns against the last", 1.8f));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.6f, g => SpinDoor(g, 2, 24f, 0.7f, Brass))
                    .Add(2.6f, g => SpinDoor(g, 2, 24f, -0.7f, Brass))
                    .Add(2.6f, g => SpinDoor(g, 2, 24f, 0.7f, Brass))
                    .Add(2.6f, g => SpinDoor(g, 2, 24f, -0.7f, Brass)),
                new WaveStep(new WaveSpec { Pattern = "11111111", Streams = 2, SpinTurns = 1.6f, HoldZ = 13f, DiveEvery = 3f, FireEvery = 99f, TimeLimit = 20f })));
            l.Add(new SatelliteStep());
            GoldRun(l, "Loose metal in the works - free points", 1.6f);
            l.Add(new BannerStep("", "Twelve strokes - every door turns", 1.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => SpinDoor(g, 3, 26f, 0.8f, Brass))
                .Add(2.0f, g => BarGate.Girders(g.HazardRoot, Rnd, 26f, 0.4f, -0.4f, 0.4f))
                .Add(1.9f, g => SpinDoor(g, 3, 27f, -0.9f, Brass))
                .Add(1.9f, g => BarGate.Girders(g.HazardRoot, Rnd, 27f, -0.5f, 0f))
                .Add(1.8f, g => SpinDoor(g, 4, 27f, 0.6f, Brass))
                .Add(1.9f, g => SpinDoor(g, 3, 28f, 1.1f, Brass)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "221111221111221111", Streams = 4, SpinTurns = 1.7f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.6f, FireEvery = 1.9f, ShotSpeed = 18.5f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The engine has registered you", 2.4f));
            l.Add(new BossStep(() => new GameObject("Clockmaker").AddComponent<Clockmaker>()));
            return l;
        }

        /// <summary>Stage 82: a race down a neon street that bends, splits and dead-ends; ends at the Highway King.</summary>
        static LevelDef NeonMile()
        {
            Color wall = new Color(0.17f, 0.12f, 0.36f);
            var l = new LevelDef
            {
                Name = "NEON MILE", Subtitle = "Stage 82",
                Theme = new Theme
                {
                    Background = new Color(0.03f, 0.008f, 0.055f), Fog = new Color(0.12f, 0.03f, 0.17f),
                    Tunnel = NeonPink, Stars = Color.white, Accent = NeonCyan,
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 6, Scenery = Scenery.City, OrbitGuide = false,
                    RailSpeed = 52f, RailBend = 0.5f, RailSwoop = 0.2f, FogStart = 35f, FogEnd = 190f
                }
            };
            l.Add(new BannerStep("STAGE 82", "NEON MILE", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "333333333333", Streams = 3, SpinTurns = 1.2f, EnterTime = 2.1f, FormationSpin = 0.4f, DiveEvery = 1.5f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Stay in the lane - the walls are solid", 2.4f));
            l.Add(new HazardStep().Add(0.2f, g => Corridor.Create(g.HazardRoot, g.Player.Angle, 30f, wall, NeonPink)
                .Lane(1.2f, 0f, 48).Lane(1.8f, 1.2f, 36).Lane(1.8f, -1.8f, 36).Lane(2f, 2.4f, 33).Lane(0.8f, 0f, 60)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "4333343333433334", Streams = 4, SpinTurns = -1.4f, TwoRings = true, EnterTime = 2.3f, DiveEvery = 1.7f, FireEvery = 2.1f, ShotSpeed = 18f, TimeLimit = 26f }));
            l.Add(new BannerStep("", "Dead ends ahead - ROLL to the other lane", 2.6f));
            l.Add(new HazardStep().Add(0.2f, g => Corridor.Create(g.HazardRoot, g.Player.Angle, 28f, wall, NeonCyan)
                .Lane(1.4f, 0f, 42).Twin(2.2f, 0.6f, 36).DeadEnd(2.4f, 0.6f, 36).Twin(2.4f, -0.8f, 36).DeadEnd(2.2f, -0.6f, 36).Lane(0.8f, 0f, 60)));
            l.Add(new SatelliteStep());
            GoldRun(l, "Clear road - free points", -1.8f);
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.8f, g => BarGate.Girders(g.HazardRoot, Rnd, 32f, 0f, 0f))
                    .Add(2.6f, g => BarGate.Girders(g.HazardRoot, Rnd, 32f, 0.4f, -0.45f, 0.45f))
                    .Add(2.6f, g => BarGate.Girders(g.HazardRoot, Rnd, 32f, -0.5f, 0f))
                    .Add(2.4f, g => BarGate.Girders(g.HazardRoot, Rnd, 32f, 0.5f, -0.45f, 0.45f)),
                new WaveStep(new WaveSpec { Pattern = "33333333", Streams = 2, SpinTurns = 1.5f, HoldZ = 13f, DiveEvery = 2.4f, FireEvery = 99f, TimeLimit = 20f })));
            l.Add(new BannerStep("", "Full speed - hold the lane", 1.5f));
            l.Add(new HazardStep().Add(0.2f, g => Corridor.Create(g.HazardRoot, g.Player.Angle, 38f, wall, NeonPink)
                .Lane(1f, 0f, 45).Lane(1.5f, 2f, 33).Lane(1.4f, -2.2f, 33).Twin(1.8f, 0.5f, 36).DeadEnd(1.8f, 0.8f, 33).Lane(1.5f, -2.4f, 30).Twin(1.8f, 0f, 36).DeadEnd(1.6f, 1f, 33).Lane(0.7f, 0f, 60)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "443333443333443333", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.2f, FormationSpin = 0.4f, DiveEvery = 1.45f, FireEvery = 1.85f, ShotSpeed = 19f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Police dreadnought - it fills the road", 2.4f));
            l.Add(new BossStep(() => new GameObject("Highway King").AddComponent<HighwayKing>()));
            return l;
        }

        /// <summary>Stage 88: down a hurricane's throat. Bolts mark their slice, then fall; the wind drags you round.</summary>
        static LevelDef Stormwall()
        {
            var l = new LevelDef
            {
                Name = "STORMWALL", Subtitle = "Stage 88",
                Theme = new Theme
                {
                    Background = new Color(0.03f, 0.04f, 0.075f), Fog = new Color(0.1f, 0.125f, 0.2f),
                    Tunnel = StormBlue, Stars = Color.white, Accent = new Color(0.45f, 0.85f, 1f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2, Scenery = Scenery.Storm, OrbitGuide = false,
                    RailSpeed = 34f, RailBend = 0.8f, RailSwoop = 0.7f, FogStart = 25f, FogEnd = 150f
                }
            };
            l.Add(new BannerStep("STAGE 88", "STORMWALL", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "5555555555555555", Streams = 2, SpinTurns = 1.8f, DiveEvery = 2.2f, FireEvery = 99f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Lightning - get off the slice that flickers", 2.4f));
            l.Add(new HazardStep()
                .Add(0.4f, g => BoltAt(g, 0f, 1.3f)).Add(1.6f, g => BoltAt(g, 0f, 1.2f)).Add(1.5f, g => BoltAt(g, 0f, 1.1f))
                .Add(0.15f, g => BoltAt(g, 0.6f, 1.1f)).Add(1.6f, g => BoltAt(g, 0f, 1f)).Add(0.15f, g => BoltAt(g, -0.6f, 1f)).Add(0.15f, g => BoltAt(g, 0.6f, 1f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "6555655565556555", Streams = 4, SpinTurns = -1.7f, TwoRings = true, DiveEvery = 1.85f, FireEvery = 2.1f, ShotSpeed = 17.5f, TimeLimit = 26f }));
            l.Add(new BannerStep("", "The wind has you - fly against it", 2f));
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.2f, g => Pull.Create(g.HazardRoot, 1.6f, 6.5f, StormBlue))
                    .Add(7f, g => Pull.Create(g.HazardRoot, -1.9f, 6.5f, StormBlue)),
                new HazardStep()
                    .Add(1.5f, g => Asteroid.Create(g.HazardRoot, g.Player.Angle, true, 34f)).Add(1.3f, g => Asteroid.Create(g.HazardRoot, g.Player.Angle + 0.5f, true, 34f))
                    .Add(1.2f, g => BoltAt(g, 0f, 1f)).Add(1.3f, g => BoltAt(g, 0.3f, 1f)).Add(1.6f, g => Asteroid.Create(g.HazardRoot, g.Player.Angle - 0.5f, true, 34f))
                    .Add(1.2f, g => BoltAt(g, -0.3f, 1f)).Add(1.2f, g => BoltAt(g, 0f, 0.95f)).Add(1.2f, g => BoltAt(g, 0f, 0.95f))));
            // What the storm has torn loose (RSG-T165): masts and plating, turning on the wind.
            ObstacleLook mast = ObstacleLook.Of(88), torn = ObstacleLook.Of(88, Skin.Slab);
            l.Add(new BannerStep("", "Wreckage on the wind - solid", 2f));
            l.Add(new HazardStep()
                .Add(0.2f, g => Obstacles.Crossed(g.HazardRoot, mast, 35f, g.Player.Angle, 0.7f, 0.07f, 0.5f))
                .Add(2.0f, g => Obstacles.Block(g.HazardRoot, torn, 35f, g.Player.Angle, 70f, 0.35f))
                .Add(2.3f, g => Obstacles.Arm(g.HazardRoot, mast, 35f, g.Player.Angle))
                .Add(2.3f, g => Obstacles.Wheel(g.HazardRoot, torn, 36f, 6, g.Player.Angle, 0.5f, 2, 3)));
            l.Add(new SatelliteStep());
            GoldRun(l, "Eye of the storm - free points", 2f);
            l.Add(new BannerStep("", "Second storm wall ahead", 1.6f));
            var barrage = new HazardStep();
            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 == 0 ? 0.55f : -0.55f, warn = 1.05f - i * 0.03f;
                barrage.Add(i == 0 ? 0.3f : 0.9f, g => BoltAt(g, 0f, warn)).Add(0.12f, g => BoltAt(g, side, warn));
            }
            l.Add(new TogetherStep(barrage,
                new WaveStep(new WaveSpec { Pattern = "55555555", Streams = 4, SpinTurns = 1.9f, HoldZ = 13f, DiveEvery = 2.6f, FireEvery = 99f, TimeLimit = 18f })));
            l.Add(new WaveStep(new WaveSpec { Pattern = "665555665555665555", Streams = 4, SpinTurns = 1.9f, TwoRings = true, DiveEvery = 1.5f, FireEvery = 1.85f, ShotSpeed = 19f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The storm opens its eye", 2.4f));
            l.Add(new BossStep(() => new GameObject("Thunderhead").AddComponent<Thunderhead>()));
            return l;
        }

        /// <summary>Stage 93: inside a kaleidoscope. Turning frames, and Mirrors that throw your shots back.</summary>
        static LevelDef PrismHalls()
        {
            var l = new LevelDef
            {
                Name = "PRISM HALLS", Subtitle = "Stage 93",
                Theme = new Theme
                {
                    Background = new Color(0.03f, 0.015f, 0.05f), Fog = new Color(0.09f, 0.05f, 0.14f),
                    Tunnel = new Color(1f, 0.6f, 0.95f), Stars = Color.white, Accent = new Color(0.8f, 0.85f, 1f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 3, Scenery = Scenery.Prisms, OrbitGuide = false,
                    RailSpeed = 26f, RailBend = 0.3f, FogStart = 30f, FogEnd = 160f
                }
            };
            l.Add(new BannerStep("STAGE 93", "PRISM HALLS", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "777777777777", Streams = 6, SpinTurns = 1.5f, FormationSpin = 0.4f, DiveEvery = 2.3f, FireEvery = 2.8f, ShotSpeed = 16f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Turning frames - pass outside a bar, never across it", 2.2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => BarGate.Frame(g.HazardRoot, 3, 0.55f, 23f, 0f))
                .Add(2.7f, g => BarGate.Frame(g.HazardRoot, 3, 0.55f, 24f, 0.4f))
                .Add(2.6f, g => BarGate.Frame(g.HazardRoot, 4, 0.68f, 24f, 0f))
                .Add(2.6f, g => BarGate.Frame(g.HazardRoot, 3, 0.6f, 25f, -0.6f)));
            l.Add(new BannerStep("", "Mirrors throw your shots back", 2f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "787878787878", Streams = 3, SpinTurns = -1.5f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 2.0f, FireEvery = 2.4f, ShotSpeed = 17f, TimeLimit = 28f }));
            // Reflections: the same hall twice, the second the other way round.
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.8f, g => BarGate.Frame(g.HazardRoot, 3, 0.58f, 24f, 0.5f)).Add(2.7f, g => BarGate.Frame(g.HazardRoot, 3, 0.58f, 24f, -0.5f))
                    .Add(2.7f, g => BarGate.Frame(g.HazardRoot, 3, 0.58f, 24f, 0.5f)).Add(2.7f, g => BarGate.Frame(g.HazardRoot, 3, 0.58f, 24f, -0.5f)),
                new WaveStep(new WaveSpec { Pattern = "777777", Streams = 3, SpinTurns = 1.5f, HoldZ = 13f, DiveEvery = 3f, FireEvery = 2.8f, ShotSpeed = 16f, TimeLimit = 20f })));
            l.Add(new SatelliteStep());
            GoldRun(l, "Reflections - free points", 1.7f, 18);
            l.Add(new BannerStep("", "The last ring - thread the girders, no count this time", 2.6f));
            l.Add(new HazardStep().Add(0f, g => LifeRing.Create(g, 3)));   // an extra ship (RSG-T97)
            l.Add(new BannerStep("", "The halls fold in", 1.6f));
            l.Add(new HazardStep()
                .Add(0.2f, g => BarGate.Frame(g.HazardRoot, 3, 0.6f, 27f, 0.7f))
                .Add(1.9f, g => SpinDoor(g, 3, 27f, -0.8f, Color.white))
                .Add(1.9f, g => BarGate.Frame(g.HazardRoot, 4, 0.7f, 27f, 0.5f))
                .Add(1.9f, g => BarGate.Girders(g.HazardRoot, Rnd, 28f, -0.6f, -0.42f, 0.42f))
                .Add(1.8f, g => BarGate.Frame(g.HazardRoot, 3, 0.6f, 28f, -0.9f))
                .Add(1.8f, g => SpinDoor(g, 4, 28f, 0.7f, Color.white)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "778877887788778877", Streams = 6, SpinTurns = 1.6f, TwoRings = true, FormationSpin = 0.45f, DiveEvery = 1.5f, FireEvery = 1.9f, ShotSpeed = 19f, FireWhileEntering = true, TimeLimit = 32f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Six prisms ahead, moving as one", 2.4f));
            l.Add(new BossStep(() => new GameObject("Kaleidoscope").AddComponent<Kaleidoscope>()));
            return l;
        }

        /// <summary>Stage 100: the fall into the black hole, with everything so far in the way; ends at the Stargyre.</summary>
        static LevelDef EventHorizon()
        {
            Color wall = new Color(0.2f, 0.14f, 0.32f), rock = new Color(0.4f, 0.3f, 0.5f);
            var l = new LevelDef
            {
                Name = "EVENT HORIZON", Subtitle = "Stage 100",
                Theme = new Theme
                {
                    Background = new Color(0.006f, 0.003f, 0.014f), Fog = new Color(0.03f, 0.014f, 0.05f),
                    Tunnel = HoleViolet, Stars = new Color(1f, 0.85f, 0.7f), Accent = new Color(1f, 0.66f, 0.3f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 7, Scenery = Scenery.BlackHole, OrbitGuide = false,
                    RailSpeed = 40f, RailBend = 0.35f, RailSwoop = 0.2f, FogStart = 60f, FogEnd = 260f
                }
            };
            l.Add(new BannerStep("STAGE 100", "EVENT HORIZON", 2.8f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "9999999999999999", Streams = 2, SpinTurns = 2f, DiveEvery = 1.9f, FireEvery = 2.6f, ShotSpeed = 16f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "It pulls - keep turning", 2f));
            l.Add(new TogetherStep(
                new HazardStep().Add(0.2f, g => Pull.Create(g.HazardRoot, 1.5f, 8f, HoleViolet)).Add(8.5f, g => Pull.Create(g.HazardRoot, -1.8f, 8f, HoleViolet)),
                new HazardStep()
                    .Add(1f, g => SpinDoor(g, 2, 24f, 0.5f, HoleViolet)).Add(3f, g => BarGate.Girders(g.HazardRoot, Rnd, 24f, -0.3f, 0f))
                    .Add(3f, g => SpinDoor(g, 2, 24f, -0.6f, HoleViolet)).Add(3f, g => BarGate.Frame(g.HazardRoot, 3, 0.58f, 25f, 0.4f))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "0999099909990999", Streams = 4, SpinTurns = -1.7f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 2.0f, ShotSpeed = 18f, TimeLimit = 28f }));
            l.Add(new BannerStep("", "The last corridor", 2f));
            l.Add(new HazardStep().Add(0.2f, g => Corridor.Create(g.HazardRoot, g.Player.Angle, 34f, wall, HoleViolet)
                .Lane(1.2f, 0f, 45).Lane(1.8f, 2.4f, 33).Twin(2f, -0.6f, 36).DeadEnd(2f, -0.8f, 33).Lane(1.6f, 2.6f, 30).Twin(2f, 0.4f, 33).DeadEnd(1.8f, 1.2f, 30).Lane(1.6f, -2.8f, 30).Lane(0.8f, 0f, 60)));
            l.Add(new SatelliteStep());
            GoldRun(l, "Trapped light - free points", 2.2f, 16);
            l.Add(new BannerStep("", "Everything falls in", 1.8f));
            l.Add(new TogetherStep(
                new ClusterStep().AtPlayer(0.3f, 130f, 6, 34f).AtPlayer(3.6f, 140f, 7, 36f).AtPlayer(3.6f, 140f, 7, 36f),
                new HazardStep()
                    .Add(1.9f, g => SpinDoor(g, 3, 27f, 0.8f, HoleViolet)).Add(3.6f, g => BarGate.Frame(g.HazardRoot, 3, 0.6f, 28f, -0.7f))
                    .Add(3.6f, g => SpinDoor(g, 3, 28f, -1f, HoleViolet)).Add(1.8f, g => Bolt.Create(g.HazardRoot, g.Player.Angle, 0.9f, Brass)).Add(0.7f, g => Bolt.Create(g.HazardRoot, g.Player.Angle, 0.9f, Brass))));
            l.Add(new WaveStep(new WaveSpec { Pattern = "00999900999900999900", Streams = 4, SpinTurns = 2f, TwoRings = true, FormationSpin = 0.4f, DiveEvery = 1.35f, FireEvery = 1.7f, ShotSpeed = 20f, FireWhileEntering = true, TimeLimit = 32f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The machine that turns the Gyre", 2.6f));
            l.Add(new BossStep(() => new GameObject("Stargyre").AddComponent<Stargyre>()));
            return l;
        }
    }
}
