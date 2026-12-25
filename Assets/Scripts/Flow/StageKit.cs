using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What every campaign stage is built from (RSG-T120): its look taken from the script, and the beats all stages
    /// share. A stage is Open, then its own waves and hazard, a Breather, the climax, and BossFight.
    /// </summary>
    public static class StageKit
    {
        // The song for each act; a stage may set its theme's Music to another.
        static readonly int[] ActMusic = { 0, 2, 1, 3, 1, 4, 2, 5, 6, 7 };

        /// <summary>A stage begun: named, numbered and coloured from the script, with its title banner and a capsule.</summary>
        public static LevelDef Open(int number, bool powerUp = true)
        {
            Campaign.Stage s = Campaign.StageAt(number);
            var l = new LevelDef { Name = s.title, Subtitle = "Stage " + number, Theme = ThemeOf(s) };
            l.Add(new BannerStep("STAGE " + number, s.title, 2.6f));
            if (powerUp) l.Add(new PowerUpStep());
            return l;
        }

        /// <summary>The look the script gives a stage: palette, speed, how much the rail winds, and scenery.</summary>
        public static Theme ThemeOf(Campaign.Stage s)
        {
            if (!Enum.TryParse(s.scenery, out Scenery scenery)) Debug.LogError($"[StarGyre] stage {s.number}: no scenery is called {s.scenery}");
            scenery = Biomes.Shown(scenery, s.number);
            Biome biome = Biomes.Of(scenery, s.number);
            bool open = biome?.Stars ?? OpenSky(scenery);
            Color accent = s.palette.Accent;
            return new Theme
            {
                Background = s.palette.Sky, Fog = s.palette.Fog, Rock = s.palette.Rock, Accent = accent,
                Tunnel = Color.Lerp(s.palette.Rock, accent, 0.5f), Stars = Color.Lerp(Color.white, accent, 0.25f),
                Dust = Color.Lerp(s.palette.Rock, Color.white, 0.35f),
                StarSpeed = open ? 50f : 0f, TunnelSpeed = 0f, OrbitGuide = false,
                Stage = s.number, Scenery = scenery, Music = ActMusic[Mathf.Clamp(s.act, 1, ActMusic.Length) - 1],
                RailSpeed = s.speed, RailBend = Mathf.Lerp(0.2f, 1.2f, s.twist), RailSwoop = 0.7f * s.twist * s.twist,
                FogStart = biome?.FogStart ?? (open ? 45f : 32f), FogEnd = biome?.FogEnd ?? (open ? 175f : 155f)
            };
        }

        static bool OpenSky(Scenery s) => s == Scenery.None || s == Scenery.Asteroids || s == Scenery.AsteroidCanyon || s == Scenery.Battle
                                          || s == Scenery.Graveyard || s == Scenery.BlackHole || s == Scenery.RingPlane || s == Scenery.Antennas;

        /// <summary>The breather before the climax: the satellites' gun upgrade, then a string of free gold.</summary>
        public static void Breather(LevelDef l, string line, float spin = 1.7f, int stars = 12)
        {
            l.Add(new SatelliteStep());
            Levels.GoldRun(l, line, spin, stars);
        }

        /// <summary>The end of a stage: a last capsule, a line of warning, and the boss registered for it.</summary>
        public static void BossFight(LevelDef l, int number, string warning)
        {
            l.Add(new PowerUpStep(22f, 3f));
            l.Add(new BannerStep("WARNING", warning, 2.4f));
            Func<Boss> boss = BossCatalog.For(number);
            if (boss != null) l.Add(new BossStep(boss));
            else Debug.LogError($"[StarGyre] stage {number} has no boss registered");
        }
    }
}
