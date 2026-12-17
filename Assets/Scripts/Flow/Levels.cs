using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>One beat of a level: a wave, a hazard run, the boss... (RSG-T15). Steps run in order.</summary>
    public abstract class Step
    {
        public abstract IEnumerator Run(Game g);
    }

    public sealed class LevelDef
    {
        public string Name, Subtitle;
        public Theme Theme;
        /// <summary>Runs straight into the next sector: no clear banner, no bonus run (RSG-T58..T60).</summary>
        public bool FlowsOn;
        public readonly List<Step> Steps = new List<Step>();
        public LevelDef Add(Step s) { Steps.Add(s); return this; }
    }

    // ---------------------------------------------------------------- steps

    public sealed class BannerStep : Step
    {
        readonly string title, sub; readonly float seconds;
        public BannerStep(string title, string sub, float seconds = 2.2f) { this.title = title; this.sub = sub; this.seconds = seconds; }
        public override IEnumerator Run(Game g)
        {
            g.ShowBanner(title, sub, seconds);
            yield return g.Wait(seconds * 0.8f);
        }
    }

    public sealed class WaitStep : Step
    {
        readonly float seconds;
        public WaitStep(float s) { seconds = s; }
        public override IEnumerator Run(Game g) { yield return g.Wait(seconds); }
    }

    public sealed class WaveStep : Step
    {
        readonly WaveSpec spec;
        public WaveStep(WaveSpec spec) { this.spec = spec; }
        public override IEnumerator Run(Game g) { yield return g.RunWave(spec); }
    }

    /// <summary>The satellite trio (RSG-T16): shoot the glowing centre one for a gun upgrade.</summary>
    public sealed class SatelliteStep : Step
    {
        public override IEnumerator Run(Game g)
        {
            float a = g.Player.Alive ? g.Player.Angle + UnityEngine.Random.Range(-0.6f, 0.6f) : UnityEngine.Random.value * Tunnel.TwoPi;
            g.ShowBanner("", "Shoot the centre satellite to upgrade", 2f);
            g.SpawnSatellite(EnemyKind.Satellite, a - 0.32f, 9f);
            g.SpawnSatellite(EnemyKind.SatelliteCore, a, 9.5f);
            g.SpawnSatellite(EnemyKind.Satellite, a + 0.32f, 9f);
            yield return g.Wait(1.2f);
            float t = 0f;
            while (t < 8f && g.SatellitesAlive > 0 && !g.ConsumeSkip()) { t += Time.deltaTime; yield return null; }
        }
    }

    /// <summary>An asteroid run (RSG-T24).</summary>
    public sealed class AsteroidStep : Step
    {
        readonly float seconds, every, bigChance, speed; readonly bool aimAtPlayer;
        public AsteroidStep(float seconds, float every, float bigChance, float speed, bool aimAtPlayer = true)
        { this.seconds = seconds; this.every = every; this.bigChance = bigChance; this.speed = speed; this.aimAtPlayer = aimAtPlayer; }
        public override IEnumerator Run(Game g)
        {
            float t = 0f, next = 0f;
            while (t < seconds)
            {
                if (g.ConsumeSkip()) yield break;
                t += Time.deltaTime;
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = every * UnityEngine.Random.Range(0.6f, 1.4f);
                    float a = aimAtPlayer && g.Player.Alive && UnityEngine.Random.value < 0.45f
                        ? g.Player.Angle + UnityEngine.Random.Range(-0.3f, 0.3f)
                        : UnityEngine.Random.value * Tunnel.TwoPi;
                    g.SpawnAsteroid(a, UnityEngine.Random.value < bigChance, speed * UnityEngine.Random.Range(0.85f, 1.2f));
                }
                yield return null;
            }
            yield return g.Wait(1.5f);
        }
    }

    /// <summary>
    /// Rock clusters (RSG-T52): a spread of big rocks loosed together across part of the orbit, the rail sectors'
    /// stand-in for a ring-shaped wall. Roll clear to the open side, or shoot a hole through one rock.
    /// </summary>
    public sealed class ClusterStep : Step
    {
        sealed class Cluster { public float Delay, Centre, SpreadDeg, Speed; public int Rocks; public bool AtPlayer; }

        readonly List<Cluster> clusters = new List<Cluster>();

        /// <summary>A cluster centred on the player as it is loosed.</summary>
        public ClusterStep AtPlayer(float delay, float spreadDeg, int rocks, float speed = 30f)
        {
            clusters.Add(new Cluster { Delay = delay, AtPlayer = true, SpreadDeg = spreadDeg, Rocks = rocks, Speed = speed });
            return this;
        }

        /// <summary>A cluster at a fixed clock position: a cavern's roof or floor coming down.</summary>
        public ClusterStep At(float delay, float centre, float spreadDeg, int rocks, float speed = 30f)
        {
            clusters.Add(new Cluster { Delay = delay, Centre = centre, SpreadDeg = spreadDeg, Rocks = rocks, Speed = speed });
            return this;
        }

        public override IEnumerator Run(Game g)
        {
            foreach (Cluster c in clusters)
            {
                yield return g.Wait(c.Delay);
                if (g.ConsumeSkip()) yield break;
                float centre = c.AtPlayer && g.Player.Alive ? g.Player.Angle : c.Centre;
                float spread = c.SpreadDeg * Mathf.Deg2Rad;
                for (int i = 0; i < c.Rocks; i++)
                {
                    float t = c.Rocks == 1 ? 0.5f : i / (c.Rocks - 1f);
                    float a = centre + (t - 0.5f) * spread + UnityEngine.Random.Range(-0.04f, 0.04f);
                    g.SpawnAsteroid(a, true, c.Speed * UnityEngine.Random.Range(0.97f, 1.03f));
                }
            }
            yield return g.Wait(3f);
        }
    }

    /// <summary>A run of crystal asteroids that break apart as they come (RSG-T56).</summary>
    public sealed class CrystalStep : Step
    {
        readonly float seconds, every, bigChance, speed; readonly Color color;
        public CrystalStep(float seconds, float every, float bigChance, float speed, Color color)
        { this.seconds = seconds; this.every = every; this.bigChance = bigChance; this.speed = speed; this.color = color; }
        public override IEnumerator Run(Game g)
        {
            float t = 0f, next = 0f;
            while (t < seconds)
            {
                if (g.ConsumeSkip()) yield break;
                t += Time.deltaTime;
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = every * UnityEngine.Random.Range(0.6f, 1.4f);
                    // Big ones come at you, so their pieces fan out around where you are.
                    float a = g.Player.Alive && UnityEngine.Random.value < 0.55f
                        ? g.Player.Angle + UnityEngine.Random.Range(-0.35f, 0.35f)
                        : UnityEngine.Random.value * Tunnel.TwoPi;
                    int tier = UnityEngine.Random.value < bigChance ? 2 : 1;
                    g.SpawnCrystal(a, Hazard.SpawnZ, tier, speed * UnityEngine.Random.Range(0.9f, 1.15f), 0f, color);
                }
                yield return null;
            }
            yield return g.Wait(2.5f);
        }
    }

    /// <summary>Moves the ocean sector's ride on to its next stage (RSG-T57), then waits a moment.</summary>
    public sealed class OceanCueStep : Step
    {
        readonly OceanPhase phase; readonly float wait;
        public OceanCueStep(OceanPhase phase, float wait = 0f) { this.phase = phase; this.wait = wait; }
        public override IEnumerator Run(Game g)
        {
            if (Railscape.I != null) Railscape.I.SetOceanPhase(phase);
            if (wait > 0f) yield return g.Wait(wait);
        }
    }

    /// <summary>A run of fatty blockages (RSG-T59): the ring filled with fat but for one or two openings to reach.</summary>
    public sealed class BlockageStep : Step
    {
        readonly List<(float delay, int gaps, float drift)> items = new List<(float, int, float)>();
        readonly float speed;
        public BlockageStep(float speed = 28f) { this.speed = speed; }

        /// <summary>One blockage after delay seconds, with gaps openings, creeping round at drift radians/s.</summary>
        public BlockageStep Add(float delay, int gaps, float drift) { items.Add((delay, gaps, drift)); return this; }

        public override IEnumerator Run(Game g)
        {
            foreach (var it in items)
            {
                yield return g.Wait(it.delay);
                if (g.ConsumeSkip()) yield break;
                float centre = UnityEngine.Random.value * Tunnel.TwoPi;
                g.AddHazard(Blockage.Create(g.HazardRoot, centre, Mathf.PI, it.gaps, speed, it.drift));
            }
            // Wait for the last one to pass.
            while (true)
            {
                bool any = false;
                foreach (Hazard h in g.HazardsView) if (h is Blockage && h != null && !h.Dead) { any = true; break; }
                if (!any) break;
                yield return null;
            }
            yield return g.Wait(0.6f);
        }
    }

    /// <summary>
    /// The expulsion (RSG-T60): the parasite dead, the eel throws you out. The gut rushes past backwards as you
    /// tumble, then the deep sea, then you burst up through the surface, spin round to face forward and fly on.
    /// The ship is out of your hands (and can't be hurt) until you're back over the water.
    /// </summary>
    public sealed class ExpelStep : Step
    {
        readonly Theme sea;
        public ExpelStep(Theme sea) { this.sea = sea; }

        public override IEnumerator Run(Game g)
        {
            Railscape rail = Railscape.I;
            if (rail == null) yield break;
            g.Shots.ClearEnemyShots();
            g.Player.Controllable = false;
            g.ShowBanner("", "Blasted out!", 2.2f);
            Juice.I.Shake(0.6f);
            Juice.I.Flash(new Color(1f, 0.85f, 0.7f), 0.6f);
            AudioHub.I.Play(Sfx.Boom, 0.9f, 0.6f);

            // Backwards through the gut, tumbling.
            float t = 0f;
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                rail.SpeedScale = Mathf.Lerp(1f, -4f, Tunnel.EaseOut(t / 0.6f));
                rail.SpinDeg = 360f * Tunnel.EaseInOut(t / 2.6f);
                yield return null;
            }

            // Out through the mouth into the deep (a flash covers the cut), still going backwards.
            Juice.I.Flash(Color.white, 0.9f);
            g.SwitchTheme(sea);   // resets SpeedScale and the spin
            rail.SetOceanPhase(OceanPhase.Under);
            t = 0f;
            while (t < 2f)
            {
                t += Time.deltaTime;
                rail.SpeedScale = -3f;
                rail.SpinDeg = 360f * Tunnel.EaseInOut(t / 2f);
                yield return null;
            }
            Juice.I.ShiftRoll(rail.SpinDeg);
            rail.SpinDeg = 0f;

            // Up through the surface, coming about to face forward again.
            rail.SetOceanPhase(OceanPhase.Surface);
            Juice.I.Shake(0.4f);
            t = 0f;
            while (t < 2.8f)
            {
                t += Time.deltaTime;
                float u = Tunnel.EaseInOut(t / 2.8f);
                rail.SpeedScale = Mathf.Lerp(-3f, 1f, u);
                rail.SpinDeg = 180f * Mathf.Sin(u * Mathf.PI);   // a half roll out and back as you level off
                yield return null;
            }
            rail.SpinDeg = 0f;
            rail.SpeedScale = 1f;
            g.Player.Controllable = true;
            yield return g.Wait(0.5f);
        }
    }

    /// <summary>
    /// The ascent (RSG-T62): the tanker sunk, you rocket up through its black smoke, the sea falling away below,
    /// the air thinning from soot to blue to black, and out into space over the graveyard of the Glass Front war.
    /// The ship is out of your hands (and can't be hurt) for the climb.
    /// </summary>
    public sealed class AscentStep : Step
    {
        readonly Theme space;
        public AscentStep(Theme space) { this.space = space; }

        public override IEnumerator Run(Game g)
        {
            Railscape rail = Railscape.I;
            if (rail == null) yield break;
            g.Shots.ClearEnemyShots();
            g.Player.Controllable = false;
            g.ShowBanner("", "Punch through the smoke!", 2.2f);
            AudioHub.I.Play(Sfx.Roll, 1f, 0.5f);
            Color soot = new Color(0.02f, 0.018f, 0.016f);
            rail.OverrideColor = soot;
            rail.OverrideStart = 1f;
            rail.OverrideEnd = 22f;

            // Into the smoke: the sea drops away below as you climb, soot closing in.
            float t = 0f, puff = 0f;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 2.2f);
                rail.OverrideWeight = Tunnel.EaseInOut(u);
                rail.Lift = 60f * u * u;
                rail.SpeedScale = Mathf.Lerp(1f, 2.6f, u);
                Juice.I.Shake(0.06f);
                puff -= Time.deltaTime;
                if (puff <= 0f)
                {
                    puff = 0.05f;
                    float a = UnityEngine.Random.value * Tunnel.TwoPi;
                    Effects.I.Burst(new Vector3(Mathf.Cos(a) * UnityEngine.Random.Range(9f, 16f), Mathf.Sin(a) * UnityEngine.Random.Range(9f, 16f), UnityEngine.Random.Range(2f, 30f)),
                                    new Color(0.12f, 0.11f, 0.1f), UnityEngine.Random.Range(2f, 4f), 6, false);
                }
                yield return null;
            }

            // Hidden in the soot, the world below gives way to space.
            g.SwitchTheme(space);
            rail.SpeedScale = 2.6f;
            Color sky = new Color(0.12f, 0.28f, 0.6f);
            t = 0f;
            while (t < 3.4f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 3.4f);
                // Soot thins to high blue sky, then to black.
                rail.OverrideColor = u < 0.45f ? Color.Lerp(soot, sky, u / 0.45f) : Color.Lerp(sky, space.Background, (u - 0.45f) / 0.55f);
                rail.OverrideEnd = Mathf.Lerp(22f, 160f, u);
                rail.OverrideWeight = 1f - Tunnel.EaseInOut(Mathf.Clamp01((u - 0.55f) / 0.45f));
                rail.SpeedScale = Mathf.Lerp(2.6f, 1f, u);
                yield return null;
            }
            rail.OverrideWeight = 0f;
            rail.SpeedScale = 1f;
            g.Player.Controllable = true;
            g.ShowBanner("", "The graveyard of the Glass Front", 2.4f);
            yield return g.Wait(1f);
        }
    }

    /// <summary>The endless worm's dives (RSG-T65): runs until its time is up and its last dive has passed.</summary>
    public sealed class WormStep : Step
    {
        readonly float seconds; readonly int difficulty;
        public WormStep(float seconds, int difficulty) { this.seconds = seconds; this.difficulty = difficulty; }

        public override IEnumerator Run(Game g)
        {
            g.AddHazard(SpaceWorm.Create(g.HazardRoot, seconds, difficulty));
            yield return null;
            while (true)
            {
                if (g.ConsumeSkip()) { foreach (Hazard h in g.HazardsView) if (h is SpaceWorm && h != null && !h.Dead) h.Remove(); break; }
                bool any = false;
                foreach (Hazard h in g.HazardsView) if (h is SpaceWorm && h != null && !h.Dead) { any = true; break; }
                if (!any) break;
                yield return null;
            }
            yield return g.Wait(0.8f);
        }
    }

    /// <summary>
    /// Any hazard on a schedule (RSG-T70..T74): each entry waits its delay, then makes its hazard; the step ends
    /// once every hazard it made has passed. The planet and station sectors build their own obstacles with it.
    /// </summary>
    public sealed class HazardStep : Step
    {
        readonly List<(float delay, Func<Game, Hazard> make)> items = new List<(float, Func<Game, Hazard>)>();
        readonly List<Hazard> made = new List<Hazard>();

        public HazardStep Add(float delay, Func<Game, Hazard> make) { items.Add((delay, make)); return this; }

        public override IEnumerator Run(Game g)
        {
            made.Clear();
            foreach (var it in items)
            {
                yield return g.Wait(it.delay);
                if (g.ConsumeSkip()) yield break;
                Hazard h = it.make(g);
                if (h == null) continue;
                g.AddHazard(h);
                made.Add(h);
            }
            while (true)
            {
                bool any = false;
                foreach (Hazard h in made) if (h != null && !h.Dead) { any = true; break; }
                if (!any || g.ConsumeSkip()) break;
                yield return null;
            }
            yield return g.Wait(0.6f);
        }
    }

    /// <summary>Wreckage jams with one narrow way through (RSG-T63).</summary>
    public sealed class WreckageStep : Step
    {
        readonly List<(float delay, float gapDeg, float drift, bool scissor)> items = new List<(float, float, float, bool)>();
        readonly float speed;
        public WreckageStep(float speed = 26f) { this.speed = speed; }

        public WreckageStep Add(float delay, float gapHalfDeg, float drift = 0f, bool scissor = false)
        { items.Add((delay, gapHalfDeg, drift, scissor)); return this; }

        public override IEnumerator Run(Game g)
        {
            foreach (var it in items)
            {
                yield return g.Wait(it.delay);
                if (g.ConsumeSkip()) yield break;
                // The way through is somewhere you have to travel to, never right where you sit.
                float from = g.Player.Alive ? g.Player.Angle : 0f;
                float gap = from + (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(0.9f, 2.4f);
                g.AddHazard(Wreckage.Create(g.HazardRoot, gap, it.gapDeg, speed, it.drift, it.scissor));
            }
            while (true)
            {
                bool any = false;
                foreach (Hazard h in g.HazardsView) if (h is Wreckage && h != null && !h.Dead) { any = true; break; }
                if (!any) break;
                yield return null;
            }
            yield return g.Wait(0.6f);
        }
    }

    /// <summary>A sequence of walls (RSG-T24 half-ring barriers, RSG-T25 bulkheads).</summary>
    public sealed class WallStep : Step
    {
        public sealed class Wall
        {
            public float Delay;
            public float Centre;            // solid-part centre (radians), unless AtPlayer
            public bool AtPlayer;           // centre the solid part on the player when it spawns
            public float HalfStart, HalfEnd;
            public float Speed = 34f;
            public float Rot;
        }

        readonly List<Wall> walls = new List<Wall>();
        readonly Color color;
        public WallStep(Color color) { this.color = color; }

        /// <summary>A 180-degree barrier centred on the player: roll across to the open half.</summary>
        public WallStep Barrier(float delay, float speed = 34f, float rot = 0f)
        {
            walls.Add(new Wall { Delay = delay, AtPlayer = true, HalfStart = Mathf.PI * 0.5f, HalfEnd = Mathf.PI * 0.5f, Speed = speed, Rot = rot });
            return this;
        }

        /// <summary>A bulkhead with a window at clock position windowAngle that closes from windowStart to windowEnd (half-widths, degrees).</summary>
        public WallStep Bulkhead(float delay, float windowAngle, float windowStartDeg, float windowEndDeg, float speed = 30f, float rot = 0f)
        {
            float ws = windowStartDeg * Mathf.Deg2Rad, we = windowEndDeg * Mathf.Deg2Rad;
            walls.Add(new Wall { Delay = delay, Centre = windowAngle + Mathf.PI, HalfStart = Mathf.PI - ws, HalfEnd = Mathf.PI - we, Speed = speed, Rot = rot });
            return this;
        }

        public override IEnumerator Run(Game g)
        {
            foreach (Wall w in walls)
            {
                yield return g.Wait(w.Delay);
                if (g.ConsumeSkip()) yield break;
                float centre = w.AtPlayer && g.Player.Alive ? g.Player.Angle : w.Centre;
                g.SpawnWall(centre, w.HalfStart, w.HalfEnd, w.Speed, w.Rot, color);
            }
            while (g.WallsAlive > 0) yield return null;
            yield return g.Wait(0.8f);
        }
    }

    public sealed class BossStep : Step
    {
        readonly Func<Boss> make;
        public BossStep(Func<Boss> make) { this.make = make; }
        public override IEnumerator Run(Game g) { yield return g.RunBoss(make); }
    }

    // ---------------------------------------------------------------- the three levels (RSG-T23, RSG-T24, RSG-T25)

    public static class Levels
    {
        public const int Count = 15;

        // Clock positions on the ring, in radians.
        const float Three = 0f, Twelve = Mathf.PI * 0.5f, Nine = Mathf.PI, Six = -Mathf.PI * 0.5f;

        public static LevelDef Get(int index)
        {
            switch (index)
            {
                case 0: return OuterRelay();
                case 1: return ShardDrift();
                case 2: return FurnaceGate();
                case 3: return GlassFront();
                case 4: return Tidefall();
                case 5: return LongGut();
                case 6: return RigField();
                case 7: return Graveyard();
                case 8: return Nebula();
                case 9: return DeepHollow();
                case 10: return Frostfall();
                case 11: return Caldera();
                case 12: return Verdance();
                case 13: return BlackLab();
                default: return IronCitadel();
            }
        }

        /// <summary>Level 1: open space. Teaches orbiting, shooting and the roll; ends at the Relay Warden.</summary>
        static LevelDef OuterRelay()
        {
            var l = new LevelDef
            {
                Name = "OUTER RELAY",
                Subtitle = "Sector 1",
                Theme = new Theme
                {
                    Background = new Color(0.01f, 0.015f, 0.04f), Fog = new Color(0.02f, 0.03f, 0.08f),
                    Tunnel = new Color(0.2f, 0.45f, 1f), Stars = new Color(0.7f, 0.85f, 1f), Accent = new Color(0.3f, 1f, 0.95f),
                    StarSpeed = 55f, TunnelSpeed = 20f, Music = 0
                }
            };
            l.Add(new BannerStep("SECTOR 1", "OUTER RELAY", 2.6f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDDDDDDDDDDD", Streams = 2, SpinTurns = 1.0f, DiveEvery = 3.4f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDWWDDWWDDWWDDWW", Streams = 2, SpinTurns = 1.3f, DiveEvery = 2.8f, TimeLimit = 24f }));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "GDDGDDGDDGDDGDDG", Streams = 2, SpinTurns = -1.2f, DiveEvery = 2.5f, FireEvery = 3.0f, TimeLimit = 24f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWGWWGWWGWWGWWGWWG", Streams = 3, SpinTurns = 1.5f, TwoRings = true, DiveEvery = 2.1f, FireEvery = 2.7f, TimeLimit = 26f }));
            l.Add(new BannerStep("", "Barrel roll: flick, LT or Space - across the tunnel", 2.6f));
            l.Add(new WallStep(new Color(0.35f, 0.45f, 0.65f)).Barrier(0.5f, 30f).Barrier(2.6f, 32f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BDDDBDDDBDDDBDDD", Streams = 4, SpinTurns = -1.1f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.6f, TimeLimit = 26f }));
            l.Add(new BossStep(() => new GameObject("Relay Warden").AddComponent<RelayWarden>()));
            return l;
        }

        /// <summary>Level 2: an asteroid drift with half-ring barriers you must roll across; ends at the Hollow Maw.</summary>
        static LevelDef ShardDrift()
        {
            Color rock = new Color(0.45f, 0.38f, 0.34f);
            var l = new LevelDef
            {
                Name = "SHARD DRIFT",
                Subtitle = "Sector 2",
                Theme = new Theme
                {
                    Background = new Color(0.025f, 0.02f, 0.02f), Fog = new Color(0.06f, 0.045f, 0.035f),
                    Tunnel = new Color(0.55f, 0.35f, 0.2f), Stars = new Color(1f, 0.85f, 0.65f), Accent = new Color(0.5f, 1f, 0.45f),
                    StarSpeed = 48f, TunnelSpeed = 18f, Music = 1
                }
            };
            l.Add(new BannerStep("SECTOR 2", "SHARD DRIFT", 2.6f));
            l.Add(new AsteroidStep(9f, 0.55f, 0.15f, 30f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DWDWDWDWDWDWDWDW", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.4f, FireEvery = 2.8f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "The drift closes - roll to the open side", 2.2f));
            l.Add(new WallStep(rock).Barrier(0.4f, 32f).Barrier(2.2f, 34f).Barrier(1.8f, 36f).Barrier(1.4f, 36f));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "GGWWGGWWGGWWGGWW", Streams = 2, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.4f, TimeLimit = 26f }));
            l.Add(new AsteroidStep(10f, 0.42f, 0.3f, 34f));
            l.Add(new WallStep(rock).Barrier(0.2f, 36f).Barrier(1.3f, 38f, 0.25f).Barrier(1.3f, 38f, -0.25f).Barrier(1.1f, 40f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BWWBWWBWWBWWBWWBWW", Streams = 3, SpinTurns = 1.2f, TwoRings = true, DiveEvery = 1.8f, FireEvery = 2.3f, FireWhileEntering = true, TimeLimit = 28f }));
            l.Add(new BossStep(() => new GameObject("Hollow Maw").AddComponent<HollowMaw>()));
            return l;
        }

        /// <summary>Level 3: closing bulkheads with moving windows (3 o'clock, then 9, then 12); ends at the Gate Engine.</summary>
        static LevelDef FurnaceGate()
        {
            Color metal = new Color(0.55f, 0.3f, 0.15f);
            var l = new LevelDef
            {
                Name = "FURNACE GATE",
                Subtitle = "Sector 3",
                Theme = new Theme
                {
                    Background = new Color(0.04f, 0.012f, 0.008f), Fog = new Color(0.1f, 0.035f, 0.015f),
                    Tunnel = new Color(1f, 0.4f, 0.12f), Stars = new Color(1f, 0.7f, 0.4f), Accent = new Color(1f, 0.75f, 0.3f),
                    StarSpeed = 70f, TunnelSpeed = 28f, Music = 2
                }
            };
            l.Add(new BannerStep("SECTOR 3", "FURNACE GATE", 2.6f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "GWGWGWGWGWGWGWGW", Streams = 2, SpinTurns = 1.6f, DiveEvery = 2.2f, FireEvery = 2.3f, ShotSpeed = 17f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Bulkheads - make the window", 2f));
            l.Add(new WallStep(metal).Bulkhead(0.4f, Three, 70f, 32f, 28f).Bulkhead(2.4f, Nine, 70f, 32f, 30f).Bulkhead(2.4f, Twelve, 70f, 30f, 30f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BDDBDDBDDBDDBDDB", Streams = 4, SpinTurns = -1.3f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.2f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new WallStep(metal).Bulkhead(0.4f, Six, 65f, 28f, 32f, 0.5f).Bulkhead(2.2f, Three, 65f, 28f, 32f, -0.6f)
                                     .Bulkhead(1.8f, Nine, 60f, 26f, 34f, 0.8f).Bulkhead(1.8f, Twelve, 60f, 26f, 34f, -0.8f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWWWGGGGBBBBWWWWGGGG", Streams = 4, SpinTurns = 1.8f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 2.0f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new BossStep(() => new GameObject("Gate Engine").AddComponent<GateEngine>()));
            return l;
        }

        // ---------------------------------------------------------------- the rail sectors (RSG-T52)
        // No rings and no ring-shaped walls: each flies a bending rail through dust and rock (Railscape), and its
        // obstacles are rocks - single ones, runs, and clusters you roll clear of.

        /// <summary>
        /// Level 4 (RSG-T56): a roller-coaster rail through a field of crystal asteroids that break apart as they
        /// come, while two rival empires fight a battle all around you; ends at the Relay Warden.
        /// </summary>
        static LevelDef GlassFront()
        {
            Color glass = new Color(0.7f, 0.5f, 1f);
            var l = new LevelDef
            {
                Name = "GLASS FRONT",
                Subtitle = "Sector 4",
                Theme = new Theme
                {
                    Background = new Color(0.015f, 0.01f, 0.04f), Fog = new Color(0.04f, 0.025f, 0.08f),
                    Tunnel = new Color(0.6f, 0.45f, 1f), Stars = new Color(0.8f, 0.75f, 1f), Accent = new Color(0.4f, 0.9f, 1f),
                    StarSpeed = 40f, TunnelSpeed = 0f, Music = 0,
                    Scenery = Scenery.Battle, OrbitGuide = false,
                    Rock = new Color(0.65f, 0.45f, 0.95f), Dust = new Color(0.75f, 0.7f, 0.95f),
                    RailSpeed = 34f, RailBend = 1.1f, RailSwoop = 1f, FogStart = 50f, FogEnd = 170f
                }
            };
            l.Add(new BannerStep("SECTOR 4", "GLASS FRONT", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new BannerStep("", "Two empires at war - you're just passing through", 2.4f));
            l.Add(new CrystalStep(9f, 0.9f, 0.6f, 28f, glass));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDWWDDWWDDWWDDWW", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.4f, FireEvery = 2.6f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "The crystals break apart - steer through the pieces", 2.2f));
            l.Add(new CrystalStep(12f, 0.7f, 0.75f, 30f, glass));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "GWGWGWGWGWGWGWGW", Streams = 3, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.1f, FireEvery = 2.4f, TimeLimit = 26f }));
            l.Add(new CrystalStep(12f, 0.55f, 0.8f, 32f, glass));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BDDDBDDDBDDDBDDDBDDD", Streams = 4, SpinTurns = 1.2f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.3f, FireWhileEntering = true, TimeLimit = 28f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BossStep(() => new GameObject("Relay Warden").AddComponent<RelayWarden>()));
            return l;
        }

        /// <summary>
        /// Level 5 (RSG-T57): down to an ocean planet - the descent, skimming the sea, a plunge into a tube, then
        /// on under the water fighting alien whales and angler fish; ends at the Giant Mouth, which swallows you
        /// (RSG-T58) and runs straight into sector 6.
        /// </summary>
        static LevelDef Tidefall()
        {
            Color coral = new Color(1f, 0.45f, 0.6f);
            var l = new LevelDef { Name = "TIDEFALL", Subtitle = "Sector 5", Theme = TidefallTheme(), FlowsOn = true };
            l.Add(new OceanCueStep(OceanPhase.Descent));
            l.Add(new BannerStep("SECTOR 5", "TIDEFALL", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "WGWGWGWGWGWGWGWG", Streams = 2, SpinTurns = 1.6f, DiveEvery = 2.1f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 24f }));
            l.Add(new OceanCueStep(OceanPhase.Skim));
            l.Add(new BannerStep("", "Down to the sea", 2f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DDGGDDGGDDGGDDGG", Streams = 3, SpinTurns = -1.4f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.3f, ShotSpeed = 16f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "BWWBWWBWWBWWBWWB", Streams = 3, SpinTurns = 1.3f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new BannerStep("", "Dive!", 1.6f));
            l.Add(new OceanCueStep(OceanPhase.Plunge, 3.5f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "AAHAAHAAHAAH", Streams = 3, SpinTurns = -1.4f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.2f, ShotSpeed = 15f, TimeLimit = 28f }));
            l.Add(new CrystalStep(10f, 0.6f, 0.6f, 26f, coral));
            l.Add(new WaveStep(new WaveSpec { Pattern = "HHAAAAHHAAAAHHAAAA", Streams = 4, SpinTurns = 1.6f, TwoRings = true, DiveEvery = 1.8f, FireEvery = 2.0f, ShotSpeed = 15f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Something huge rises from the deep", 2.4f));
            l.Add(new BossStep(() => new GameObject("Giant Mouth").AddComponent<GiantMouth>()));
            return l;
        }

        static Theme TidefallTheme() => new Theme
        {
            Background = new Color(0.01f, 0.015f, 0.04f), Fog = new Color(0.03f, 0.05f, 0.1f),
            Tunnel = new Color(0.3f, 0.7f, 1f), Stars = new Color(0.8f, 0.9f, 1f), Accent = new Color(0.35f, 1f, 0.85f),
            StarSpeed = 45f, TunnelSpeed = 0f, Music = 1,
            Scenery = Scenery.Ocean, OrbitGuide = false,
            Rock = new Color(0.3f, 0.35f, 0.4f), Dust = new Color(0.85f, 0.95f, 1f),
            RailSpeed = 32f, RailBend = 0.6f, RailSwoop = 0.35f, FogStart = 60f, FogEnd = 300f
        };

        /// <summary>
        /// Level 6 (RSG-T59, RSG-T60): inside the sea eel that swallowed you - germs, bugs and leeches, fatty
        /// blockages to steer through, and at the back the leg parasite. Beating it gets you thrown out backwards,
        /// all the way up out of the sea.
        /// </summary>
        static LevelDef LongGut()
        {
            Theme gut = new Theme
            {
                Background = new Color(0.05f, 0.01f, 0.012f), Fog = new Color(0.12f, 0.025f, 0.03f),
                Tunnel = new Color(1f, 0.4f, 0.45f), Stars = new Color(1f, 0.7f, 0.7f), Accent = new Color(1f, 0.95f, 0.5f),
                StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                Scenery = Scenery.Gut, OrbitGuide = false,
                Rock = new Color(0.6f, 0.25f, 0.28f), Dust = new Color(1f, 0.85f, 0.7f),
                RailSpeed = 24f, RailBend = 0.45f, RailSwoop = 0.2f, FogStart = 18f, FogEnd = 95f
            };
            var l = new LevelDef { Name = "LONG GUT", Subtitle = "Sector 6", Theme = gut, FlowsOn = true };
            l.Add(new BannerStep("SECTOR 6", "LONG GUT", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "EEEEEEEEEEEEEEEE", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.2f, FireEvery = 99f, TimeLimit = 22f }));
            l.Add(new BannerStep("", "Fat blockages - find the way through", 2.2f));
            l.Add(new BlockageStep().Add(0.3f, 1, 0f).Add(2.4f, 1, 0.25f).Add(2.2f, 2, 0f).Add(2.2f, 1, -0.35f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "UEUEUEUEUEUEUEUE", Streams = 3, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.4f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "LUULUULUULUULUUL", Streams = 4, SpinTurns = 1.6f, TwoRings = true, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 16f, FireWhileEntering = true, TimeLimit = 28f }));
            l.Add(new BlockageStep().Add(0.2f, 1, 0.4f).Add(1.9f, 2, -0.4f).Add(1.9f, 1, 0.5f).Add(1.7f, 2, -0.5f).Add(1.7f, 1, 0f));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Something crawls along the walls", 2.4f));
            l.Add(new BossStep(() => new GameObject("Leg Parasite").AddComponent<LegParasite>()));
            l.Add(new ExpelStep(TidefallTheme()));
            return l;
        }

        /// <summary>
        /// Level 7 (RSG-T61, RSG-T62): back over the sea, into a vast field of oil platforms and its construction
        /// crews; ends at the burning oil tanker, then the climb up through its smoke into space.
        /// </summary>
        static LevelDef RigField()
        {
            var l = new LevelDef
            {
                FlowsOn = true,
                Name = "RIG FIELD",
                Subtitle = "Sector 7",
                Theme = new Theme
                {
                    Background = new Color(0.05f, 0.04f, 0.06f), Fog = new Color(0.25f, 0.16f, 0.12f),
                    Tunnel = new Color(1f, 0.75f, 0.2f), Stars = new Color(1f, 0.85f, 0.6f), Accent = new Color(1f, 0.8f, 0.15f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                    Scenery = Scenery.Rig, OrbitGuide = false,
                    Rock = new Color(0.4f, 0.38f, 0.36f), Dust = new Color(0.9f, 0.9f, 0.85f),
                    RailSpeed = 34f, RailBend = 0.55f, RailSwoop = 0.3f, FogStart = 60f, FogEnd = 260f
                }
            };
            l.Add(new BannerStep("SECTOR 7", "RIG FIELD", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "PPPPPPPPPPPPPPPP", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.2f, FireEvery = 2.6f, TimeLimit = 24f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "RPRPRPRPRPRPRPRP", Streams = 3, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "CPPCPPCPPCPPCPPC", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.8f, FireEvery = 2.0f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 28f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "CCRRPPCCRRPPCCRRPP", Streams = 4, SpinTurns = -1.8f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 1.9f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "A supertanker, burning", 2.4f));
            l.Add(new BossStep(() => new GameObject("Oil Tanker").AddComponent<OilTanker>()));
            l.Add(new AscentStep(GraveyardTheme()));
            return l;
        }

        static Theme GraveyardTheme() => new Theme
        {
            Background = new Color(0.008f, 0.01f, 0.025f), Fog = new Color(0.02f, 0.025f, 0.05f),
            Tunnel = new Color(0.5f, 0.6f, 0.8f), Stars = new Color(0.8f, 0.85f, 1f), Accent = new Color(1f, 0.55f, 0.25f),
            StarSpeed = 30f, TunnelSpeed = 0f, Music = 0,
            Scenery = Scenery.Graveyard, OrbitGuide = false,
            Rock = new Color(0.35f, 0.33f, 0.35f), Dust = new Color(0.8f, 0.75f, 0.7f),
            RailSpeed = 26f, RailBend = 0.6f, RailSwoop = 0.25f, FogStart = 45f, FogEnd = 160f
        };

        /// <summary>
        /// Level 8 (RSG-T63): back in space, through the graveyard of the Glass Front war - both empires' wrecks,
        /// automated turrets still firing, debris colliding, and jams with one narrow way through.
        /// </summary>
        static LevelDef Graveyard()
        {
            var l = new LevelDef { Name = "SHIP GRAVEYARD", Subtitle = "Sector 8", Theme = GraveyardTheme() };
            l.Add(new BannerStep("SECTOR 8", "SHIP GRAVEYARD", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "SSSSSSSSSSSSSSSS", Streams = 2, SpinTurns = 1.4f, DiveEvery = 2.2f, FireEvery = 2.6f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Wreckage ahead - squeeze through the gap", 2.2f));
            l.Add(new WreckageStep().Add(0.3f, 22f).Add(2.6f, 20f, 0.2f).Add(2.4f, 18f, 0f, true).Add(2.4f, 18f, -0.3f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TSSTSSTSSTSSTSST", Streams = 3, SpinTurns = -1.5f, TwoRings = true, DiveEvery = 2.0f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new WreckageStep(28f).Add(0.2f, 16f, 0.35f).Add(2.1f, 16f, -0.35f, true).Add(2f, 14f, 0.4f).Add(1.9f, 14f, 0f, true).Add(1.9f, 15f, -0.45f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "TTSSTTSSTTSSTTSSTT", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.8f, FireEvery = 2.0f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Something is salvaging the wrecks", 2.4f));
            l.Add(new BossStep(() => new GameObject("Wrecker").AddComponent<Wrecker>()));
            return l;
        }

        /// <summary>
        /// Level 9 (RSG-T65, RSG-T66): a psychedelic nebula - lights flashing unseen in the fog, ribbons of light
        /// that come to look at you - and an endless space worm diving across your path; its mosquito-faced head is
        /// the boss.
        /// </summary>
        static LevelDef Nebula()
        {
            var l = new LevelDef
            {
                Name = "DREAMING NEBULA",
                Subtitle = "Sector 10",
                Theme = new Theme
                {
                    Background = new Color(0.04f, 0.01f, 0.06f), Fog = new Color(0.2f, 0.05f, 0.25f),
                    Tunnel = new Color(1f, 0.4f, 1f), Stars = new Color(1f, 0.8f, 1f), Accent = new Color(0.5f, 1f, 0.9f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 3,
                    Scenery = Scenery.Nebula, OrbitGuide = false,
                    Rock = new Color(0.5f, 0.3f, 0.6f), Dust = new Color(1f, 0.85f, 1f),
                    RailSpeed = 24f, RailBend = 0.7f, RailSwoop = 0.3f, FogStart = 25f, FogEnd = 130f
                }
            };
            l.Add(new BannerStep("SECTOR 9", "DREAMING NEBULA", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaitStep(4f));
            l.Add(new BannerStep("", "Something is watching", 2.2f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWWWWWWWWWWWWWWW", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.2f, FireEvery = 2.6f, TimeLimit = 24f }));
            l.Add(new BannerStep("WARNING", "It has no end", 2.2f));
            l.Add(new WormStep(30f, 1));
            l.Add(new SatelliteStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "GWWGWWGWWGWWGWWG", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new WormStep(36f, 2));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Its head comes looking for you", 2.4f));
            l.Add(new BossStep(() => new GameObject("Worm Head").AddComponent<WormHead>()));
            return l;
        }

        /// <summary>Level 10: down a winding cavern lit by crystals, its roof and floor closing in; ends at the Hollow Maw.</summary>
        static LevelDef DeepHollow()
        {
            var l = new LevelDef
            {
                Name = "DEEP HOLLOW",
                Subtitle = "Sector 9",
                Theme = new Theme
                {
                    Background = new Color(0.012f, 0.008f, 0.01f), Fog = new Color(0.03f, 0.02f, 0.025f),
                    Tunnel = new Color(0.6f, 0.3f, 0.8f), Stars = new Color(0.9f, 0.7f, 1f), Accent = new Color(0.35f, 1f, 0.7f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                    Scenery = Scenery.Cavern, OrbitGuide = false,
                    Rock = new Color(0.36f, 0.3f, 0.32f), Dust = new Color(0.85f, 0.75f, 0.65f),
                    RailSpeed = 30f, RailBend = 0.5f, FogStart = 22f, FogEnd = 105f
                }
            };
            l.Add(new BannerStep("SECTOR 10", "DEEP HOLLOW", 2.6f));
            l.Add(new PowerUpStep());   // shoot it for twin laser, then plasma (RSG-T68)
            l.Add(new WaveStep(new WaveSpec { Pattern = "GDDGDDGDDGDDGDDG", Streams = 2, SpinTurns = -1.5f, DiveEvery = 2.1f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "The roof is coming down", 1.8f));
            l.Add(new ClusterStep().At(0.3f, Twelve, 150f, 7, 30f).At(2.4f, Six, 150f, 7, 30f).At(2.2f, Twelve, 160f, 8, 32f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "BWWBWWBWWBWWBWWB", Streams = 4, SpinTurns = 1.5f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.1f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new AsteroidStep(9f, 0.38f, 0.3f, 34f));
            l.Add(new ClusterStep().At(0.2f, Three, 150f, 7, 32f).At(1.9f, Nine, 150f, 7, 34f).AtPlayer(1.9f, 140f, 7, 34f).At(1.7f, Twelve, 160f, 8, 36f));
            l.Add(new WaveStep(new WaveSpec { Pattern = "WWWWGGGGBBBBWWWWGGGG", Streams = 4, SpinTurns = -1.8f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 1.9f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BossStep(() => new GameObject("Hollow Maw").AddComponent<HollowMaw>()));
            return l;
        }

        // ---------------------------------------------------------------- planets and stations (RSG-T70..T74)

        static float Rnd => UnityEngine.Random.value * Tunnel.TwoPi;
        static float Away(Game g, float min, float max)
            => (g.Player.Alive ? g.Player.Angle : 0f) + (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(min, max);

        /// <summary>Level 11 (RSG-T70): low over an ice planet - frozen sea, spires, blizzard, aurora; ends at the Rime Bloom.</summary>
        static LevelDef Frostfall()
        {
            Color ice = new Color(0.72f, 0.84f, 0.95f);
            var l = new LevelDef
            {
                Name = "FROSTFALL", Subtitle = "Sector 11",
                Theme = new Theme
                {
                    Background = new Color(0.14f, 0.2f, 0.33f), Fog = new Color(0.3f, 0.4f, 0.54f),
                    Tunnel = ice, Stars = Color.white, Accent = new Color(0.35f, 0.95f, 1f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 3,
                    Scenery = Scenery.Ice, OrbitGuide = false,
                    RailSpeed = 26f, RailBend = 0.6f, RailSwoop = 0.2f, FogStart = 30f, FogEnd = 170f
                }
            };
            l.Add(new BannerStep("SECTOR 11", "FROSTFALL", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "FFFFFFFFFFFFFFFF", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.1f, FireEvery = 2.5f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Ice shards - break them or slip between", 2f));
            l.Add(new CrystalStep(11f, 0.6f, 0.7f, 30f, ice));
            l.Add(new WaveStep(new WaveSpec { Pattern = "FFIFFIFFIFFIFFIF", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new CrystalStep(10f, 0.45f, 0.8f, 33f, ice));
            l.Add(new WaveStep(new WaveSpec { Pattern = "IIFFFFIIFFFFIIFFFF", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 2.0f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The ice is blooming", 2.4f));
            l.Add(new BossStep(() => new GameObject("Rime Bloom").AddComponent<IceBoss>()));
            return l;
        }

        /// <summary>Level 12 (RSG-T71): over a lava sea under erupting volcanoes that rain bombs; ends at the Caldera.</summary>
        static LevelDef Caldera()
        {
            var l = new LevelDef
            {
                Name = "CALDERA", Subtitle = "Sector 12",
                Theme = new Theme
                {
                    Background = new Color(0.08f, 0.02f, 0.01f), Fog = new Color(0.28f, 0.07f, 0.03f),
                    Tunnel = new Color(1f, 0.45f, 0.1f), Stars = new Color(1f, 0.7f, 0.4f), Accent = new Color(1f, 0.6f, 0.15f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                    Scenery = Scenery.Lava, OrbitGuide = false,
                    RailSpeed = 30f, RailBend = 0.6f, RailSwoop = 0.4f, FogStart = 25f, FogEnd = 150f
                }
            };
            l.Add(new BannerStep("SECTOR 12", "CALDERA", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "MMMMMMMMMMMMMMMM", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.1f, FireEvery = 2.4f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Eruption! Watch where the bombs fall", 2.2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(-30f, 25f, 60f), g.Player.Angle, 2.2f))
                .Add(0.6f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(30f, 25f, 60f), Away(g, 0.6f, 1.2f), 2.2f))
                .Add(0.9f, g => LavaBomb.Create(g.HazardRoot, Rnd, 30f, true))
                .Add(0.8f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(0f, 35f, 70f), g.Player.Angle, 2f, true))
                .Add(0.7f, g => LavaBomb.Create(g.HazardRoot, Away(g, 0.3f, 0.9f), 32f))
                .Add(0.7f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(-25f, 30f, 55f), g.Player.Angle, 1.9f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "MMVMMVMMVMMVMMVM", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new HazardStep()
                .Add(0.2f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(-30f, 25f, 60f), g.Player.Angle, 1.8f, true))
                .Add(0.5f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(30f, 25f, 60f), g.Player.Angle + 0.5f, 1.8f))
                .Add(0.5f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(30f, 25f, 60f), g.Player.Angle - 0.5f, 1.8f))
                .Add(0.7f, g => LavaBomb.Create(g.HazardRoot, Rnd, 34f, true))
                .Add(0.5f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(0f, 35f, 70f), g.Player.Angle, 1.7f))
                .Add(0.5f, g => LavaBomb.Lob(g.HazardRoot, new Vector3(-30f, 25f, 60f), Away(g, 0.5f, 1f), 1.7f, true)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "VVMMMMVVMMMMVVMMMM", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 2.0f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The mountain wakes", 2.4f));
            l.Add(new BossStep(() => new GameObject("The Caldera").AddComponent<LavaBoss>()));
            return l;
        }

        /// <summary>Level 13 (RSG-T72): down a river gorge through an alien jungle; ends at its monstrous bloom.</summary>
        static LevelDef Verdance()
        {
            var l = new LevelDef
            {
                Name = "VERDANCE", Subtitle = "Sector 13",
                Theme = new Theme
                {
                    Background = new Color(0.02f, 0.06f, 0.05f), Fog = new Color(0.08f, 0.2f, 0.15f),
                    Tunnel = new Color(0.4f, 1f, 0.5f), Stars = new Color(0.8f, 1f, 0.7f), Accent = new Color(1f, 0.4f, 0.9f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 1,
                    Scenery = Scenery.Jungle, OrbitGuide = false,
                    RailSpeed = 26f, RailBend = 0.7f, RailSwoop = 0.35f, FogStart = 20f, FogEnd = 130f
                }
            };
            l.Add(new BannerStep("SECTOR 13", "VERDANCE", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "JJJJJJJJJJJJJJJJ", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.0f, FireEvery = 2.5f, TimeLimit = 24f }));
            l.Add(new WaveStep(new WaveSpec { Pattern = "JOJJOJJOJJOJJOJJ", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.2f, ShotSpeed = 16f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new BannerStep("", "Thorn walls - fly the gap", 2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 2, 26f, 0.2f))
                .Add(2.4f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 1, 26f, -0.3f))
                .Add(2.3f, g => ThornWall.Create(g.HazardRoot, Rnd, Mathf.PI, 1, 28f, 0.35f, 18f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "OOJJJJOOJJJJOOJJJJ", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 2.0f, ShotSpeed = 17f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Something in the canopy is hungry", 2.4f));
            l.Add(new BossStep(() => new GameObject("Thornmother").AddComponent<Thornmother>()));
            return l;
        }

        /// <summary>Level 14 (RSG-T73): through a secret research facility's halls and laser gates; ends at the Warden.</summary>
        static LevelDef BlackLab()
        {
            var l = new LevelDef
            {
                Name = "BLACK LAB", Subtitle = "Sector 14",
                Theme = new Theme
                {
                    Background = new Color(0.025f, 0.035f, 0.055f), Fog = new Color(0.07f, 0.1f, 0.15f),
                    Tunnel = new Color(0.62f, 0.68f, 0.76f), Stars = Color.white, Accent = new Color(0.35f, 1f, 0.4f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 4,
                    Scenery = Scenery.Facility, OrbitGuide = false,
                    RailSpeed = 28f, RailBend = 0.4f, RailSwoop = 0.15f, FogStart = 15f, FogEnd = 118f
                }
            };
            l.Add(new BannerStep("SECTOR 14", "BLACK LAB", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "NNNNNNNNNNNNNNNN", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.0f, FireEvery = 2.4f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Security lasers - time it", 2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => LaserGate.Create(g.HazardRoot, Rnd, 2, 22f))
                .Add(2.4f, g => LaserGate.Create(g.HazardRoot, Rnd, 3, 22f, 0.3f))
                .Add(2.4f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 24f, -0.4f, 1.4f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "NNKNNKNNKNNKNNKN", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.2f, ShotSpeed = 17f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new HazardStep()
                .Add(0.2f, g => LaserGate.Create(g.HazardRoot, Rnd, 4, 24f, 0.5f, 1.4f))
                .Add(2.1f, g => LaserGate.Create(g.HazardRoot, Rnd, 5, 24f, -0.5f, 1.3f, 0.55f))
                .Add(2.1f, g => LaserGate.Create(g.HazardRoot, Rnd, 6, 26f, 0.6f, 1.2f, 0.55f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "KKNNNNKKNNNNKKNNNN", Streams = 4, SpinTurns = 1.7f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 2.0f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "Intruder alert", 2.4f));
            l.Add(new BossStep(() => new GameObject("The Warden").AddComponent<FacilityBoss>()));
            return l;
        }

        /// <summary>Level 15 (RSG-T74): the labyrinth inside the Iron Citadel battle station; ends at its reactor core.</summary>
        static LevelDef IronCitadel()
        {
            var l = new LevelDef
            {
                Name = "IRON CITADEL", Subtitle = "Sector 15",
                Theme = new Theme
                {
                    Background = new Color(0.008f, 0.008f, 0.012f), Fog = new Color(0.035f, 0.036f, 0.045f),
                    Tunnel = new Color(0.28f, 0.3f, 0.34f), Stars = Color.white, Accent = new Color(1f, 0.12f, 0.1f),
                    StarSpeed = 0f, TunnelSpeed = 0f, Music = 2,
                    Scenery = Scenery.Labyrinth, OrbitGuide = false,
                    RailSpeed = 28f, RailBend = 0.4f, RailSwoop = 0.2f, FogStart = 18f, FogEnd = 125f
                }
            };
            l.Add(new BannerStep("SECTOR 15", "IRON CITADEL", 2.6f));
            l.Add(new PowerUpStep());
            l.Add(new WaveStep(new WaveSpec { Pattern = "QQQQQQQQQQQQQQQQ", Streams = 2, SpinTurns = 1.5f, DiveEvery = 2.0f, FireEvery = 2.3f, TimeLimit = 24f }));
            l.Add(new BannerStep("", "Bulkheads - find the open door", 2f));
            l.Add(new HazardStep()
                .Add(0.3f, g => { float a = Away(g, 1.2f, 2.4f); return MazeWall.Create(g.HazardRoot, new[] { a, a + 2.6f }, 22f, 26f, 0f); })
                .Add(2.5f, g => { float a = Away(g, 1.4f, 2.6f); return MazeWall.Create(g.HazardRoot, new[] { a, a + 2.6f }, 22f, 26f, 0.2f, 0); })
                .Add(2.5f, g => MazeWall.Create(g.HazardRoot, new[] { Away(g, 1.6f, 2.8f) }, 22f, 26f, -0.2f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "QQXQQXQQXQQXQQXQ", Streams = 3, SpinTurns = -1.6f, TwoRings = true, DiveEvery = 1.9f, FireEvery = 2.1f, ShotSpeed = 18f, TimeLimit = 26f }));
            l.Add(new SatelliteStep());
            l.Add(new HazardStep()
                .Add(0.2f, g => { float a = Away(g, 1.4f, 2.8f); return MazeWall.Create(g.HazardRoot, new[] { a, a + 2.6f }, 20f, 28f, 0.25f, 0); })
                .Add(2.2f, g => MazeWall.Create(g.HazardRoot, new[] { Away(g, 1.8f, 3f) }, 20f, 28f, -0.25f))
                .Add(2.2f, g => { float a = Away(g, 1.4f, 2.8f); return MazeWall.Create(g.HazardRoot, new[] { a, a + 2.4f }, 18f, 30f, 0.3f, 0); })
                .Add(2.1f, g => MazeWall.Create(g.HazardRoot, new[] { Away(g, 2f, 3.1f) }, 18f, 30f, 0f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "XXQQQQXXQQQQXXQQQQ", Streams = 4, SpinTurns = 1.8f, TwoRings = true, DiveEvery = 1.7f, FireEvery = 1.9f, ShotSpeed = 18f, FireWhileEntering = true, TimeLimit = 30f }));
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", "The core is waking", 2.4f));
            l.Add(new BossStep(() => new GameObject("Citadel Core").AddComponent<CitadelCore>()));
            return l;
        }

        public static Theme BonusTheme => new Theme
        {
            Background = new Color(0.02f, 0.01f, 0.05f), Fog = new Color(0.05f, 0.02f, 0.1f),
            Tunnel = new Color(0.9f, 0.6f, 1f), Stars = new Color(1f, 0.9f, 0.6f), Accent = Look.Gold,
            StarSpeed = 90f, TunnelSpeed = 34f, Music = 3
        };

        public static Theme TitleTheme => new Theme
        {
            Background = new Color(0.01f, 0.01f, 0.03f), Fog = new Color(0.02f, 0.02f, 0.06f),
            Tunnel = new Color(0.35f, 0.3f, 1f), Stars = new Color(0.8f, 0.85f, 1f), Accent = new Color(0.3f, 1f, 0.95f),
            StarSpeed = 40f, TunnelSpeed = 14f, Music = 4
        };
    }
}
