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
        public const int Count = 3;

        // Clock positions on the ring, in radians.
        const float Three = 0f, Twelve = Mathf.PI * 0.5f, Nine = Mathf.PI, Six = -Mathf.PI * 0.5f;

        public static LevelDef Get(int index)
        {
            switch (index)
            {
                case 0: return OuterRelay();
                case 1: return ShardDrift();
                default: return FurnaceGate();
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
