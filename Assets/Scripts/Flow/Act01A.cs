using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 1 to 5, the first half of act 1, THE RIM, and stage 6 (RSG-T120, RSG-T124). Everything about them is
    /// wired from here, bosses included, so building one edits no shared file. They come right after the first stage, so
    /// each teaches one thing: shelves that swap sides, bridges to go over or under, lines to slip between, fences to time.
    /// </summary>
    public static class Act01A
    {
        const float Six = -Mathf.PI * 0.5f, Nine = Mathf.PI, Twelve = Mathf.PI * 0.5f, Three = 0f;

        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 1  OUTER RELAY, boss RELAY WARDEN (hand-made already, in Levels; a case here would replace it)
                case 2: return PennyCanyon();
                // 3  SHARD DRIFT, boss HOLLOW MAW (hand-made already, in Levels; a case here would replace it)
                case 4: return LowBridges();
                case 5: return RoundOldBaldy();
                case 6: return DeadAir();       // asked for by Act01B, whose number it is
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Turnstile>(2, "bar arms that ratchet round the ring in quarter turns");
            BossCatalog.Add<Spanlayer>(4, "girders laid until only a slot is left, then one across it");
            BossCatalog.Add<Knocker>(5, "a wrecking ball that laps the ring faster and faster until its chain wraps the mast");
            BossCatalog.Add<PartyLine>(6, "lightning between any two buoys of a knot, both glowing first");
        }

        static HazardStep Do(float delay, Func<Game, Hazard> make) => new HazardStep().Add(delay, make);
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        static Vector2 Across(float a) => new Vector2(-Mathf.Sin(a), Mathf.Cos(a));

        /// <summary>Something done at once, that nothing waits for.</summary>
        sealed class DoStep : Step
        {
            readonly Action<Game> what;
            public DoStep(Action<Game> what) { this.what = what; }
            public override IEnumerator Run(Game g) { what(g); yield break; }
        }

        // ---------------------------------------------------------------- 2

        static LevelDef PennyCanyon()
        {
            LevelDef l = StageKit.Open(2);
            l.Theme.Background = new Color(0.05f, 0.07f, 0.14f);
            l.Theme.Fog = new Color(0.12f, 0.17f, 0.27f);
            l.Theme.Rock = new Color(0.66f, 0.44f, 0.33f);
            l.Theme.FogEnd = 175f;
            ObstacleLook rock = ObstacleLook.Of(2, Skin.Stone);
            rock.Body = new Color(0.72f, 0.46f, 0.33f);
            Theme canyon = l.Theme, stars = StageKit.ThemeOf(Campaign.StageAt(2));
            stars.Scenery = Scenery.None; stars.StarSpeed = 62f; stars.FogStart = 120f; stars.FogEnd = 600f;
            stars.Background = new Color(0.03f, 0.045f, 0.12f); stars.Fog = new Color(0.07f, 0.11f, 0.24f); stars.Stars = new Color(0.9f, 0.95f, 1f);
            // Ledges 3 is a shelf to go round, 6 shuts its whole side.
            Obstacle Shelf(Game g, float side, int ledges, float speed, float jut = 0f, float reach = -0.08f) => RockShelf(g.HazardRoot, rock, speed, side, ledges, reach, jut);

            l.Add(new WaveStep(new WaveSpec { Pattern = "DDDDDDDDDD", Streams = 2, SpinTurns = 1.1f, EnterTime = 3f, DiveEvery = 3.2f, FireEvery = 99f, TimeLimit = 14f }));
            l.Add(new BannerStep("", "Rock shelves - the clear side swaps", 2.2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Shelf(g, Nine, 4, 26f))
                .Add(2.3f, g => Shelf(g, Three, 4, 26f))
                .Add(2.3f, g => Shelf(g, Nine, 5, 27f))
                .Add(2.1f, g => Shelf(g, Three, 5, 27f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.5f, g => Shelf(g, Nine, 5, 27f)).Add(3.4f, g => Shelf(g, Three, 5, 27f)).Add(3.4f, g => Shelf(g, Nine, 5, 28f)),
                new WaveStep(new WaveSpec { Pattern = "DDWDDWDDWDDW", Streams = 2, SpinTurns = -1.3f, EnterTime = 2.9f, DiveEvery = 2.7f, FireEvery = 3.2f, ShotSpeed = 14f, TimeLimit = 17f })));
            l.Add(new BannerStep("", "Some slide out late - fly round, or roll across", 2.1f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Shelf(g, Nine, 7, 28f, 1.1f))
                .Add(2.5f, g => Shelf(g, Three, 7, 28f, 1.1f))
                .Add(2.4f, g => Shelf(g, Nine, 7, 29f, 1f))
                .Add(2.4f, g => Shelf(g, Three, 7, 29f, 1f)));
            // The moment: the walls pinch until your engines light them both, then open on a mile of stars.
            l.Add(new BannerStep("", "Left, then right, then breathe in", 2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Shelf(g, Nine, 7, 30f)).Add(1.6f, g => Shelf(g, Three, 7, 30f))
                .Add(0.4f, g => Pinch.Create(g.HazardRoot, 292f, 0.2f, 30f, 96f, canyon.Rock, () => { g.SwitchTheme(stars); MileOfStars.Create(g.HazardRoot); })));
            StageKit.Breather(l, "A mile of stars - free points", 1.5f);
            l.Add(new BannerStep("", "Back into the crack", 1.6f));
            l.Add(Do(0.1f, g => Pinch.Create(g.HazardRoot, 210f, 0.27f, 32f, 84f, canyon.Rock, () => { g.SwitchTheme(canyon); MileOfStars.Gone(); }, true)));
            // Zigzag: shelves off every wall, then both at once with only the slot between.
            l.Add(new TogetherStep(
                new HazardStep()
                    .Add(0.1f, g => Shelf(g, Nine + 0.5f, 6, 31f, 0.9f))
                    .Add(1.8f, g => Shelf(g, Three + 0.5f, 6, 31f, 0.9f))
                    .Add(1.8f, g => Shelf(g, Twelve, 6, 31f, 0.9f))
                    .Add(1.8f, g => Shelf(g, Six, 6, 32f, 0.9f))
                    .Add(2.2f, g => Shelf(g, Nine, 7, 32f, 1f, 0.24f)).Add(0f, g => Shelf(g, Three, 7, 32f, 1f, 0.24f))
                    .Add(2.4f, g => Shelf(g, Twelve, 7, 32f, 1f, 0.24f)).Add(0f, g => Shelf(g, Six, 7, 32f, 1f, 0.24f)),
                new WaveStep(new WaveSpec { Pattern = "DDWGDDWGDDWG", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.8f, DiveEvery = 2.6f, FireEvery = 2.9f, ShotSpeed = 15f, TimeLimit = 19f })));
            StageKit.BossFight(l, 2, "One ship at a time, please");
            return l;
        }

        /// <summary>
        /// A shelf of layered rock jutting in from the wall at side, each ledge a little longer or shorter than the last, with
        /// copper pennies in its seams. The chart's duck is painted on it, looking the way that is clear. With jut above 0 it
        /// stands back in the wall and grinds out that many seconds before it arrives.
        /// </summary>
        static Obstacle RockShelf(Transform parent, ObstacleLook look, float speed, float side, int ledges, float reach, float jut)
        {
            const float thick = 0.32f;
            Vector2 d = Dir(side), n = Across(side);
            Obstacle o = Obstacle.Create(parent, "Rock Shelf", look, speed, 0.5f, 250);
            Obstacle.Motion move = null;
            if (jut > 0f)
            {
                o.gameObject.AddComponent<Rumble>().In = Hazard.SpawnZ / speed - jut - 0.45f;
                move = t => new Obstacle.Pose { Shift = d * (1.25f * (1f - Tunnel.EaseOut((jut + 0.45f - t) / 0.45f))), Warn = Mathf.Clamp01((jut + 1.3f - t) * 2.5f) };
            }
            for (int i = 0; i < ledges; i++)
            {
                float y = (i - (ledges - 1) * 0.5f) * thick, tip = reach + 0.09f * ((i * 5 + 1) % 3);
                o.Bar(n * y + d * 2.4f, n * y + d * tip, thick * 0.5f, move);
            }
            return o.Dress((on, i) =>
            {
                float tip = reach + 0.09f * ((i * 5 + 1) % 3), len = 2.4f - tip, end = len * 0.5f;
                foreach (Transform c in on)
                {
                    // Hot only where it can be hit: the tip, and the outer face of the first and last ledge.
                    bool outer = (i == 0 && c.localPosition.y > 0f) || (i == ledges - 1 && c.localPosition.y < 0f);
                    if ((c.name == "Edge" && !outer) || (c.name == "End" && c.localPosition.x < 0f)) c.localScale = Vector3.zero;
                    if (c.name == "Lamp" || c.name == "Lamp Glow") c.localScale *= i == ledges / 2 ? 1f : 0f;
                }
                Color body = Color.Lerp(look.Body, i % 2 == 0 ? new Color(0.42f, 0.24f, 0.2f) : new Color(0.95f, 0.72f, 0.52f), 0.35f);
                for (int k = 0; k < 7; k++)
                {
                    Transform b = MeshKit.Child(on, "Layer", MeshKit.Ico(0.24f, 1, 0.16f, (i * 3 + k) % 7), Look.Lit(k % 2 == 0 ? body : Color.Lerp(body, look.Body, 0.5f), 0.1f), new Vector3(end - 0.16f - k * 0.33f, 0f, -0.08f), new Vector3(0f, 0f, (k * 37 + i * 50) % 20 - 10f)).transform;
                    b.localScale = new Vector3(1f, 0.72f, 1.15f);
                }
                for (int k = 0; k < 4; k++)
                    MeshKit.Child(on, "Penny", MeshKit.Prism(10, 0.045f, 0.03f), Look.Lit(new Color(1f, 0.52f, 0.2f), 0.8f), new Vector3(end - 0.22f - k * 0.31f - 0.05f * i, (k % 2 - 0.5f) * 0.12f, -0.35f), new Vector3(0f, (k * 40 + i * 25) % 50 - 25f, 0f));
                if (i == ledges / 2) Duck(on, new Vector3(end - 0.72f, 0f, -0.42f), Mathf.Cos(side) > 0.5f);
            });
        }

        /// <summary>The duck off the chart, in green ink: it looks along +x, the way the shelf points.</summary>
        static void Duck(Transform on, Vector3 at, bool upsideDown)
        {
            var d = new GameObject("Duck").transform;
            d.SetParent(on, false);
            d.localPosition = at;
            d.localScale = new Vector3(1f, upsideDown ? -1f : 1f, 1f) * 1.15f;
            Material ink = Look.Glow(new Color(0.12f, 0.95f, 0.35f), 1.3f);
            Transform body = MeshKit.Child(d, "Body", MeshKit.Prism(12, 0.13f, 0.02f), ink, Vector3.zero, Vector3.zero).transform;
            body.localScale = new Vector3(1.25f, 0.72f, 1f);
            MeshKit.Child(d, "Head", MeshKit.Prism(12, 0.075f, 0.02f), ink, new Vector3(0.13f, 0.14f, 0f), Vector3.zero);
            MeshKit.Child(d, "Bill", MeshKit.Octa(0.09f, 0.03f, 0.02f), Look.Glow(new Color(1f, 0.6f, 0.1f), 1.5f), new Vector3(0.24f, 0.13f, -0.01f), Vector3.zero);
            MeshKit.Child(d, "Tail", MeshKit.Octa(0.09f, 0.05f, 0.02f), ink, new Vector3(-0.17f, 0.07f, 0f), new Vector3(0f, 0f, -35f));
            MeshKit.Child(d, "Eye", MeshKit.Octa(0.02f, 0.02f, 0.02f), Look.Lit(Color.black), new Vector3(0.15f, 0.16f, -0.02f), Vector3.zero);
        }

        // ---------------------------------------------------------------- 4

        static LevelDef LowBridges()
        {
            LevelDef l = StageKit.Open(4);
            l.Theme.Background = new Color(0.055f, 0.06f, 0.13f);
            l.Theme.Fog = new Color(0.14f, 0.15f, 0.26f);
            l.Theme.Rock = new Color(0.55f, 0.52f, 0.62f);
            l.Theme.FogEnd = 175f;
            ObstacleLook stone = ObstacleLook.Of(4, Skin.Slab);
            stone.Body = new Color(0.86f, 0.56f, 0.34f);       // red sandstone: the ones in your way are not the grey ones you pass through
            stone.Trim = new Color(0.5f, 0.3f, 0.2f);
            Obstacle Deck(Game g, float speed, float y, float tilt = 0f, bool wagon = false) => LowBridge(g.HazardRoot, stone, speed, tilt, y, 0f, wagon);
            // The half you are in is walled up under the deck, or over it.
            Obstacle Yours(Game g, float speed, float tilt = 0f, float drop = 0f)
            {
                float s = Mathf.Sign(Vector2.Dot(Dir(g.Player.Angle), Across(tilt)));
                return LowBridge(g.HazardRoot, stone, speed, tilt, 0.1f * s, s, false, drop);
            }

            l.Add(new WaveStep(new WaveSpec { Pattern = "D2DDD2DDD2DD", Streams = 2, SpinTurns = -1.2f, EnterTime = 2.9f, DiveEvery = 2.8f, FireEvery = 99f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Bridges - over or under, never through", 2.2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Deck(g, 27f, -0.45f))
                .Add(2.2f, g => Deck(g, 27f, 0.45f))
                .Add(2.2f, g => Deck(g, 28f, 0f)));
            l.Add(new BannerStep("", "When one takes your half - roll", 1.9f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Yours(g, 28f))
                .Add(2.8f, g => Yours(g, 28f))
                .Add(2.8f, g => Yours(g, 29f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.2f, g => Deck(g, 28f, 0.1f, 0f, true)).Add(3.4f, g => Deck(g, 28f, -0.2f, 0.4f, true)).Add(3.4f, g => Yours(g, 29f)),
                new WaveStep(new WaveSpec { Pattern = "DW2DDW2DDW2D", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.8f, FormationSpin = 0.3f, DiveEvery = 2.5f, FireEvery = 2.9f, ShotSpeed = 15f, TimeLimit = 17f })));
            // The moment: the one you have just flown under lets go behind you.
            l.Add(new BannerStep("", "Mind the big one", 1.7f));
            l.Add(Do(0.1f, g => BridgeFalls.Create(g.HazardRoot, stone)));
            StageKit.Breather(l, "Lamps still lit by habit - free points", -1.6f);
            l.Add(new BannerStep("", "Arch after arch!", 1.6f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Deck(g, 31f, 0.4f, 0.6f)).Add(1.3f, g => Deck(g, 31f, 0.2f, -0.6f))
                .Add(1.6f, g => Yours(g, 31f, 0.35f))
                .Add(2.7f, g => Yours(g, 32f, -0.35f, 0.9f))
                .Add(1.4f, g => Deck(g, 32f, 0f, Twelve, true))
                .Add(1.7f, g => Yours(g, 32f, Twelve, 0.9f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "2WDW2WDW2WDW2WDW", Streams = 4, SpinTurns = -1.5f, TwoRings = true, FormationSpin = 0.3f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 15.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 4, "Still under contract");
            return l;
        }

        /// <summary>
        /// A haulage bridge right across the tunnel, tilted by tilt, its deck offset from the middle. mass walls up everything
        /// beyond the deck, below it (-1) or above (1), with blind arches; wagon puts an ore wagon on it, rolling across; with
        /// drop above 0 it hangs clear and is let down that many seconds before it arrives.
        /// </summary>
        public static Obstacle LowBridge(Transform parent, ObstacleLook look, float speed, float tilt, float offset, float mass, bool wagon = false, float drop = 0f, bool grand = false)
        {
            const float deck = 0.085f, back = 1.7f;
            Vector2 d = Dir(tilt), n = Across(tilt);
            float wide = grand ? 5f : 2.3f;
            Obstacle o = Obstacle.Create(parent, "Low Bridge", look, speed, grand ? 0.55f : 0.34f, 250);
            Vector2 away = n * (mass != 0f ? mass : 1f) * 1.5f;
            Obstacle.Motion move = t =>
            {
                Vector2 shift = drop > 0f ? away * (1f - Tunnel.EaseInOut((drop + 0.5f - t) / 0.5f)) : Vector2.zero;
                if (grand && t < 1.6f) shift += new Vector2(0f, 0.012f * Mathf.Sin(t * 60f));      // it is shaking already
                return new Obstacle.Pose { Shift = shift, Warn = Mathf.Clamp01((drop > 0f ? drop + 1.2f : 1.1f) - t) };
            };
            o.Bar(n * offset - d * wide, n * offset + d * wide, deck, move);
            if (mass != 0f)
            {
                float a = offset + mass * deck, b = mass * back;
                o.Bar(n * (a + b) * 0.5f - d * wide, n * (a + b) * 0.5f + d * wide, Mathf.Abs(b - a) * 0.5f, move);
            }
            if (wagon)
                for (int i = 0; i < 2; i++)
                {
                    float x = i * 0.62f - 0.1f;
                    o.Bar(n * (offset + deck + 0.14f) + d * (x - 0.24f), n * (offset + deck + 0.14f) + d * (x + 0.24f), 0.13f, t => new Obstacle.Pose { Shift = d * (-t * 0.42f), Warn = Mathf.Clamp01(1.1f - t) });
                }
            Color lampLit = new Color(1f, 0.66f, 0.24f), pale = Color.Lerp(look.Body, Color.white, 0.3f), dark = look.Body * 0.35f, iron = new Color(0.34f, 0.34f, 0.44f);
            return o.Dress((on, i) =>
            {
                float front = grand ? -0.3f : -0.19f;
                foreach (Transform c in on) if (c.name == "Edge") { c.localPosition += new Vector3(0f, Mathf.Sign(c.localPosition.y) * 0.012f, front - 0.06f - c.localPosition.z); c.localScale = new Vector3(c.localScale.x, 0.03f, 0.05f); }
                if (i == 0)
                {
                    // Parapet, corbels under it, and the lamps on their posts.
                    for (float s = -1f; s <= 1f; s += 2f) MeshKit.Child(on, "Kerb", MeshKit.Box(new Vector3(wide * 2f, 0.045f, 0.1f)), Look.Lit(pale, 0.12f), new Vector3(0f, s * (deck - 0.01f), front), Vector3.zero);
                    for (float x = -wide + 0.1f; x < wide; x += 0.2f) MeshKit.Child(on, "Corbel", MeshKit.Box(new Vector3(0.07f, 0.09f, 0.08f)), Look.Lit(dark, 0.05f), new Vector3(x, 0f, front - 0.01f), Vector3.zero);
                    float up = mass > 0f ? -1f : 1f;
                    for (float x = -wide + 0.35f; x < wide; x += grand ? 0.62f : 0.5f)
                    {
                        MeshKit.Child(on, "Post", MeshKit.Box(new Vector3(0.022f, 0.13f, 0.022f)), Look.Lit(iron, 0.1f), new Vector3(x, up * (deck + 0.065f), front), Vector3.zero);
                        MeshKit.Child(on, "Lantern", MeshKit.Octa(0.045f, 0.065f, 0.045f), Look.Glow(lampLit, 2.6f), new Vector3(x, up * (deck + 0.15f), front), Vector3.zero);
                    }
                    return;
                }
                if (mass != 0f && i == 1)
                {
                    // Blind arches: each a dark round-headed niche in a pale ring of stones, away from the deck.
                    foreach (Transform c in on) if (c.name == "End" || (c.name == "Edge" && c.localPosition.y * mass > 0f)) c.localScale = Vector3.zero;
                    float high = (back - Mathf.Abs(offset + mass * deck)) * 0.5f;
                    // Their heads are up either way: close under the deck, or standing on it.
                    float y = mass < 0f ? high - 0.36f : 0.72f - high, foot = mass < 0f ? 1.2f : 0.62f;
                    for (float x = -wide + 0.31f; x < wide; x += 0.62f)
                    {
                        MeshKit.Child(on, "Arch", MeshKit.Prism(18, 0.27f, 0.05f), Look.Lit(pale, 0.1f), new Vector3(x, y, front), Vector3.zero);
                        MeshKit.Child(on, "Niche", MeshKit.Prism(18, 0.215f, 0.05f), Look.Lit(dark, 0.02f), new Vector3(x, y, front - 0.015f), Vector3.zero);
                        MeshKit.Child(on, "Niche", MeshKit.Box(new Vector3(0.43f, foot, 0.05f)), Look.Lit(dark, 0.02f), new Vector3(x, y - foot * 0.5f, front - 0.015f), Vector3.zero);
                        MeshKit.Child(on, "Keystone", MeshKit.Box(new Vector3(0.09f, 0.11f, 0.1f)), Look.Lit(pale, 0.15f), new Vector3(x, y + 0.25f, front), Vector3.zero);
                        MeshKit.Child(on, "Pier", MeshKit.Box(new Vector3(0.12f, high * 2f - 0.3f, 0.12f)), Look.Lit(Color.Lerp(look.Body, pale, 0.4f), 0.08f), new Vector3(x + 0.31f, 0f, front), Vector3.zero);
                        MeshKit.Child(on, "Window", MeshKit.Octa(0.05f, 0.08f, 0.03f), Look.Glow(lampLit, 1.5f), new Vector3(x, y, front - 0.05f), Vector3.zero);
                    }
                    return;
                }
                // A wagon heaped with ore, on lit wheels.
                for (int k = 0; k < 4; k++) MeshKit.Child(on, "Ore", MeshKit.Ico(0.1f, 0, 0.25f, k), Look.Lit(new Color(1f, 0.6f, 0.25f), 0.35f), new Vector3((k - 1.5f) * 0.12f, 0.12f, -0.05f), new Vector3(k * 50f, 0f, 0f));
                for (int k = -1; k <= 1; k += 2) MeshKit.Child(on, "Wheel", MeshKit.Prism(10, 0.065f, 0.05f), Look.Lit(iron, 0.2f), new Vector3(k * 0.14f, -0.12f, -0.19f), Vector3.zero);
            });
        }

        // ---------------------------------------------------------------- 5

        static LevelDef RoundOldBaldy()
        {
            LevelDef l = StageKit.Open(5);
            l.Theme.Background = new Color(0.035f, 0.05f, 0.1f);
            l.Theme.Fog = new Color(0.08f, 0.13f, 0.22f);
            l.Theme.FogEnd = 190f;
            ObstacleLook rope = ObstacleLook.Of(5);
            rope.Body = new Color(0.95f, 0.8f, 0.55f);
            rope.Trim = new Color(0.4f, 1f, 0.68f);
            // lines at once, from the rock, passing this far (in radians at their anchor) off the middle.
            Obstacle Lines(Game g, float speed, int count, float at, float sweep, float turn = 0f) => MooringLines(g.HazardRoot, rope, speed, Baldy.Toward + turn, count, at, sweep);

            l.Add(new DoStep(g => Baldy.Create(g.HazardRoot)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "SDDSDDSDDSDD", Streams = 2, SpinTurns = 1.6f, EnterTime = 2.8f, DiveEvery = 2.7f, FireEvery = 99f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Mooring lines - slip between them", 2f));
            var first = new HazardStep();
            for (int i = 0; i < 6; i++) { float at = -0.18f + 0.075f * i; first.Add(i == 0 ? 0.1f : 0.65f, g => Lines(g, 30f, 1, at, 0.12f)); }
            for (int i = 0; i < 6; i++) { float at = 0.2f - 0.075f * i; first.Add(i == 0 ? 1.6f : 0.6f, g => Lines(g, 31f, 2, at, -0.12f)); }
            l.Add(first);
            var spokes = new HazardStep();
            for (int i = 0; i < 9; i++) { float at = 0.1f * Mathf.Sin(i * 0.8f); spokes.Add(i == 0 ? 1.2f : 1.05f, g => Lines(g, 31f, 2, at, 0.15f)); }
            l.Add(new TogetherStep(spokes,
                new WaveStep(new WaveSpec { Pattern = "SWDSWDSWDSWD", Streams = 3, SpinTurns = -1.7f, EnterTime = 2.7f, FormationSpin = 0.4f, DiveEvery = 2.4f, FireEvery = 2.8f, ShotSpeed = 15.5f, TimeLimit = 17f })));
            // The moment: over the crown, at rooftop height.
            l.Add(new BannerStep("", "Over the crown - mind the chimneys", 2f));
            l.Add(Do(0.1f, g => Rooftops.Create(g.HazardRoot)));
            StageKit.Breather(l, "Somebody waved - free points", 1.8f, 14);
            l.Add(new BannerStep("", "They've tied it down twice!", 1.6f));
            var web = new HazardStep();
            for (int i = 0; i < 8; i++)
            {
                float at = -0.14f + 0.04f * i;
                web.Add(i == 0 ? 0.1f : 0.95f, g => Lines(g, 34f, 3, at, 0.16f));
                if (i % 2 == 1) web.Add(0.5f, g => Lines(g, 34f, 2, -at, -0.16f, Twelve));
            }
            l.Add(web);
            l.Add(new WaveStep(new WaveSpec { Pattern = "BSWSBSWSBSWSBSWS", Streams = 4, SpinTurns = 1.8f, TwoRings = true, FormationSpin = 0.45f, DiveEvery = 2.1f, FireEvery = 2.5f, ShotSpeed = 16f, TimeLimit = 21f }));
            StageKit.BossFight(l, 5, "They've left the machinery on");
            return l;
        }

        /// <summary>
        /// The town's mooring lines, count of them fanned from one anchor away on the rock at toward, right across the tunnel
        /// and out the other side, sweeping round it like spokes. at is how far off the middle the fan is as it arrives.
        /// </summary>
        static Obstacle MooringLines(Transform parent, ObstacleLook look, float speed, float toward, int count, float at, float sweep)
        {
            const float far = 3.4f, apart = 0.2f;
            Vector2 d = Dir(toward), hinge = d * far;
            Obstacle o = Obstacle.Create(parent, "Mooring Line", look, speed, 0.12f, 150);
            for (int i = 0; i < count; i++)
            {
                float lean = at + (i - (count - 1) * 0.5f) * apart;
                Vector2 way = -Dir(toward + lean);
                o.Bar(hinge, hinge + way * 7f, 0.034f, t => new Obstacle.Pose { Swing = -sweep * t, Warn = Mathf.Clamp01(1.1f - t) }, hinge);
            }
            return o.Dress((on, i) =>
            {
                // Laid rope, with a pennant and a lamp every so often; x runs away from the anchor.
                foreach (Transform c in on) { if (c.name == "Brace" || c.name == "End") c.localScale = Vector3.zero; if (c.name == "Edge") c.localScale = new Vector3(c.localScale.x, 0.016f, 0.03f); }
                MeshKit.Child(on, "Rope", Rope(), Look.Lit(new Color(1f, 0.86f, 0.6f), 0.35f), new Vector3(0f, 0f, -0.05f), Vector3.zero);
                for (int k = 0; k < 2; k++) MeshKit.Child(on, "Pennants", Pennants(k), Look.Lit(k == 0 ? new Color(1f, 0.35f, 0.28f) : new Color(0.4f, 1f, 0.68f), 0.6f), Vector3.zero, Vector3.zero);
            });
        }

        static Mesh rope;
        static readonly Mesh[] pennants = new Mesh[2];

        static Mesh Rope()
        {
            if (rope != null) return rope;
            var s = new Sculpt();
            for (float x = -2.4f; x < 2.4f; x += 0.12f) s.Box(new Vector3(x, 0f, 0f), new Vector3(0.15f, 0.05f, 0.06f), Quaternion.Euler(0f, 0f, 26f));
            return rope = s.Done("mooring-rope");
        }

        static Mesh Pennants(int odd)
        {
            if (pennants[odd] != null) return pennants[odd];
            var s = new Sculpt();
            for (int k = odd; k < 9; k += 2)
            {
                var at = new Vector3(-2f + k * 0.48f, -0.02f, -0.03f);
                s.Tube(new[] { at, at + new Vector3(0f, -0.26f, 0f) }, new[] { 0.075f, 0f }, 4, 0.3f);
            }
            return pennants[odd] = s.Done("pennants");
        }

        // ---------------------------------------------------------------- 6

        static LevelDef DeadAir()
        {
            LevelDef l = StageKit.Open(6);
            l.Theme.Background = new Color(0.03f, 0.045f, 0.09f);
            l.Theme.Fog = new Color(0.08f, 0.13f, 0.21f);
            l.Theme.Rock = new Color(0.42f, 0.5f, 0.62f);
            l.Theme.FogEnd = 185f;
            ObstacleLook buoy = ObstacleLook.Of(6);
            buoy.Body = new Color(0.56f, 0.63f, 0.76f);
            Obstacle Fence(Game g, float speed, int count, float at, float halfDeg, float beat = 0f, float phase = 0f, float spin = 0f) => SignalFence(g.HazardRoot, buoy, speed, count, at, halfDeg, beat, phase, spin);

            l.Add(new WaveStep(new WaveSpec { Pattern = "NDDDNDDDNDDD", Streams = 2, SpinTurns = 1f, EnterTime = 3f, DiveEvery = 2.7f, FireEvery = 3.2f, ShotSpeed = 14.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Buoys in pairs - the fence between them bites", 2.2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Fence(g, 27f, 1, g.Player.Angle, 50f))
                .Add(2.5f, g => Fence(g, 27f, 1, g.Player.Angle, 60f))
                .Add(2.5f, g => Fence(g, 28f, 2, g.Player.Angle, 50f)));
            l.Add(new TogetherStep(
                new HazardStep().Add(1.5f, g => Fence(g, 28f, 2, g.Player.Angle, 52f)).Add(3.6f, g => Fence(g, 28f, 3, g.Player.Angle, 36f, 0f, 0f, 0.3f)).Add(3.6f, g => Fence(g, 28f, 2, g.Player.Angle, 60f)),
                new WaveStep(new WaveSpec { Pattern = "NWDDNWDDNWDD", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.8f, FormationSpin = 0.3f, DiveEvery = 2.4f, FireEvery = 2.7f, ShotSpeed = 15.5f, TimeLimit = 17f })));
            l.Add(new BannerStep("", "They switch in turn - follow the quiet one round", 2.2f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Fence(g, 27f, 3, Six, 57f, 1.5f).Stay(5.4f)).Add(0f, g => QuietLane.Create(g.HazardRoot, 27f, 3, Six, 1.5f, 5.4f))
                .Add(7.4f, g => Fence(g, 28f, 3, Twelve, 57f, -1.4f).Stay(5.4f)).Add(0f, g => QuietLane.Create(g.HazardRoot, 28f, 3, Twelve, -1.4f, 5.4f)));
            // The moment: every buoy goes silent together, and one voice comes out of all of them.
            l.Add(new BannerStep("", "Dead air", 1.6f));
            l.Add(Do(0.1f, g => DeadAirVoice.Create(g.HazardRoot, buoy)));
            StageKit.Breather(l, "Nobody on the line - free points", 1.5f);
            l.Add(new BannerStep("", "All talking at once!", 1.6f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Fence(g, 31f, 2, g.Player.Angle, 62f))
                .Add(2.4f, g => Fence(g, 31f, 3, g.Player.Angle, 42f, 0f, 0f, 0.5f))
                .Add(2.4f, g => Fence(g, 31f, 3, Six, 57f, 1.3f).Stay(4.4f)).Add(0f, g => QuietLane.Create(g.HazardRoot, 31f, 3, Six, 1.3f, 4.4f))
                .Add(6.4f, g => Fence(g, 32f, 2, g.Player.Angle, 62f))
                .Add(2.4f, g => Fence(g, 32f, 3, g.Player.Angle, 42f, 0f, 0f, -0.5f)));
            l.Add(new WaveStep(new WaveSpec { Pattern = "NWNDNWNDNWNDNWND", Streams = 4, SpinTurns = 1.5f, TwoRings = true, FormationSpin = 0.35f, DiveEvery = 2.1f, FireEvery = 2.4f, ShotSpeed = 16f, TimeLimit = 20f }));
            StageKit.BossFight(l, 6, "Everyone talking at once");
            return l;
        }

        /// <summary>
        /// Fences of signal, count of them evenly round the ring from at, each a slice halfDeg wide each side strung between a
        /// pair of buoys. beat 0: always on. Otherwise they go quiet one at a time for a little over a beat each, in order
        /// round the ring (the other way round for a beat below 0), the first of them quiet as it arrives at phase 0.
        /// </summary>
        public static Obstacle SignalFence(Transform parent, ObstacleLook look, float speed, int count, float at, float halfDeg, float beat, float phase, float spin, Func<float, bool> on = null)
        {
            Obstacle o = Obstacle.Create(parent, "Signal Fence", look, speed, 0.16f, 300);
            float half = halfDeg * Mathf.Deg2Rad, step = Tunnel.TwoPi / count, long_ = Mathf.Abs(beat) * count;
            for (int i = 0; i < count; i++)
            {
                float turn = (beat < 0f ? -i : i) / (float)count, quiet = 1.5f / count;
                o.Slice(at + i * step, half - 0.05f, t =>
                {
                    var p = new Obstacle.Pose { Turn = -spin * t, Warn = 1f };
                    if (on != null) { p.Ghost = !on(t); p.Warn = !p.Ghost || on(t - 0.5f) ? 1f : 0f; return p; }
                    if (beat == 0f) { p.Warn = Mathf.Clamp01(1.2f - t); return p; }
                    float u = Mathf.Repeat(-t / long_ + phase - turn + 0.2f / count, 1f);
                    p.Ghost = u < quiet;
                    p.Warn = p.Ghost ? Mathf.Clamp01(1f - (quiet - u) * long_ / 0.5f) : 1f;
                    return p;
                }, 0.5f, 1.3f);
            }
            for (int i = 0; i < count; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = at + i * step + s * half;
                    Obstacle.Motion ride = t => new Obstacle.Pose { Turn = -spin * t, Warn = Mathf.Clamp01(1.2f - t) };
                    o.Ball(Dir(a) * 1.42f, 0.13f, ride);
                    o.Ball(Dir(a) * 0.4f, 0.09f, ride);
                }
            Color light = new Color(1f, 0.5f, 0.2f), white = new Color(1f, 0.86f, 0.7f);
            return o.Dress((part, i) =>
            {
                if (i < count)
                {
                    foreach (MeshRenderer r in part.GetComponentsInChildren<MeshRenderer>())
                        if (r.name != "Edge" && r.name != "Lamp" && r.name != "Lamp Glow") UnityEngine.Object.DestroyImmediate(r.gameObject);
                    foreach (Transform c in part) if (c.name == "Edge") c.localScale = new Vector3(c.localScale.x, 0.02f, 0.03f);
                    part.gameObject.AddComponent<Crackle>().String(half - 0.05f, light, white);
                    return;
                }
                float size = (i - count) % 2 == 0 ? 0.13f : 0.09f;
                MeshKit.Child(part, "Mast", MeshKit.Box(new Vector3(0.03f, 0.03f, 0.5f)), Look.Lit(look.Body, 0.1f), new Vector3(0f, 0f, 0.2f), Vector3.zero);
                MeshKit.Child(part, "Aerial", MeshKit.Pyramid(4, 0.02f, size * 2.2f), Look.Lit(Color.white, 0.3f), new Vector3(0f, size, 0f), Vector3.zero);
                MeshKit.Child(part, "Cap", MeshKit.Octa(size * 0.5f, size * 0.5f, size * 0.5f), Look.Glow(light, 2.2f), new Vector3(0f, 0f, -size * 0.8f), Vector3.zero);
            });
        }
    }

    // ================================================================ what only these stages have

    /// <summary>Rock on rock, once, as a shelf starts out of its wall.</summary>
    public sealed class Rumble : MonoBehaviour
    {
        public float In;

        void Update()
        {
            In -= Time.deltaTime;
            if (In > 0f) return;
            enabled = false;
            AudioHub.I.Play(Sfx.Boom, 0.5f, 0.45f);
            Juice.I.Shake(0.12f);
        }
    }

    /// <summary>The way through fences that switch in turn while they stand in the ring, for the autopilot: from each quiet one to
    /// the next while both are quiet. Nothing is drawn, and nothing is hit.</summary>
    public sealed class QuietLane : Hazard
    {
        int count;
        float left, stay, at, beat;

        public static QuietLane Create(Transform parent, float speed, int count, float at, float beat, float stay)
        {
            var go = new GameObject("Quiet Lane");
            go.transform.SetParent(parent, false);
            var q = go.AddComponent<QuietLane>();
            q.count = count; q.at = at; q.beat = beat; q.stay = stay; q.left = SpawnZ / speed + 0.3f;
            return q;
        }

        public override void Tick(float dt, Game game) { left -= dt; if (left < -stay - 0.3f) Remove(); }

        public override float LaneAt(float angle)
        {
            if (left > 1.1f) return float.NaN;
            float x = -left / Mathf.Abs(beat) + 0.2f, i = Mathf.Floor(x);
            return at + Mathf.Sign(beat) * (i - 1f + Mathf.Clamp01((x - i - 0.03f) / 0.4f)) * Tunnel.TwoPi / count;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>Jagged light strung along a slice of the ring, thrown afresh many times a second.</summary>
    public sealed class Crackle : MonoBehaviour
    {
        const int Strands = 5;
        Transform[,] links;
        float half, next;

        public void String(float half, Color light, Color white)
        {
            this.half = half;
            int n = Mathf.Max(3, Mathf.CeilToInt(half * 2f / 0.17f));
            links = new Transform[Strands, n];
            for (int s = 0; s < Strands; s++)
                for (int i = 0; i < n; i++)
                    links[s, i] = MeshKit.Child(transform, "Spark", MeshKit.Octa(0.5f, 0.5f, 0.5f), Look.Glow(s % 2 == 0 ? light : white, s % 2 == 0 ? 2.6f : 2f), Vector3.zero, Vector3.zero).transform;
            Throw();
        }

        void Update()
        {
            next -= Time.deltaTime;
            if (next > 0f) return;
            next = 0.05f;
            Throw();
        }

        void Throw()
        {
            int n = links.GetLength(1);
            for (int s = 0; s < Strands; s++)
            {
                float r = 0.58f + s * 0.165f;
                Vector3 from = Vector3.zero;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(-half, half, i / (float)n), loose = i == 0 || i == n ? 0f : 0.055f, d = r + Random.Range(-loose, loose);
                    a += Random.Range(-loose, loose) * 0.6f;
                    var to = new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, Random.Range(-loose, loose));
                    if (i > 0)
                    {
                        Transform l = links[s, i - 1];
                        l.localPosition = (from + to) * 0.5f;
                        l.localRotation = Quaternion.LookRotation(to - from, Vector3.back);
                        float w = Random.Range(0.012f, 0.034f);
                        l.localScale = new Vector3(w, w, (to - from).magnitude * 1.4f);
                    }
                    from = to;
                }
            }
        }
    }

    /// <summary>
    /// Penny Canyon's set piece: the two walls of the canyon close until there is only a slot, wandering from side to side,
    /// just wider than the ship and lit by its engines; then they fall away. Fly it at the bottom or the top. While nothing
    /// but wall can be seen, what lies beyond is changed.
    /// </summary>
    public sealed class Pinch : Hazard
    {
        const float Step = 6f, From = 150f;
        sealed class Row { public Transform[] T = new Transform[2]; public MeshRenderer[] Lit = new MeshRenderer[4]; public float S; }

        readonly List<Row> rows = new List<Row>();
        readonly List<Mesh> made = new List<Mesh>();
        float length, tight, speed, swapAt, run;
        Color rock, pale;
        Action swap;
        bool out_, fromStars;

        /// <summary>length of track; the slot's half width at its tightest, in ring radii; swap is called when the ship is swapAt in.</summary>
        public static Pinch Create(Transform parent, float length, float tight, float speed, float swapAt, Color rock, Action swap, bool fromStars = false)
        {
            var go = new GameObject("Pinch");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Pinch>();
            p.length = length; p.tight = tight; p.speed = speed; p.swapAt = swapAt; p.swap = swap; p.fromStars = fromStars;
            p.rock = rock; p.pale = Color.Lerp(rock, new Color(1f, 0.8f, 0.62f), 0.4f);
            p.Build();
            return p;
        }

        void Build()
        {
            var mesh = new Mesh[2, 4, 3];
            for (int s = 0; s < 2; s++)
                for (int k = 0; k < 4; k++)
                {
                    // Layers of rock from far below to far above, each its own distance back; two shades, and copper in the seams.
                    var a = new Sculpt(); var b = new Sculpt(); var c = new Sculpt();
                    float side = s == 0 ? -1f : 1f, y = -70f;
                    for (int i = 0; y < 70f; i++)
                    {
                        bool level = Mathf.Abs(y) < 14f;
                        float h = level ? Random.Range(2.2f, 4f) : Random.Range(6f, 11f), back = level ? Random.Range(0.45f, 1.1f) : Random.Range(0f, 3f);
                        (i % 2 == 0 ? a : b).Box(new Vector3(side * (back + 13f), y + h * 0.5f, 0f), new Vector3(26f, h * 1.02f, Step * 1.12f), Quaternion.Euler(0f, Random.Range(-8f, 8f), Random.Range(-2.5f, 2.5f)));
                        if (level && Random.value < 0.55f) c.Box(new Vector3(side * (back + 0.1f), y + h * Random.Range(0.3f, 0.7f), Random.Range(-1f, 1f)), new Vector3(0.5f, 0.16f, Random.Range(1.6f, 3.6f)), Quaternion.Euler(Random.Range(-14f, 14f), 0f, 0f));
                        y += h;
                    }
                    mesh[s, k, 0] = a.Done("pinch-a"); mesh[s, k, 1] = b.Done("pinch-b"); mesh[s, k, 2] = c.Done("pinch-c");
                    for (int m = 0; m < 3; m++) made.Add(mesh[s, k, m]);
                }
            int n = Mathf.CeilToInt(length / Step);
            for (int i = 0; i < n; i++)
            {
                var r = new Row { S = i * Step };
                for (int s = 0; s < 2; s++)
                {
                    r.T[s] = new GameObject("Wall").transform;
                    r.T[s].SetParent(transform, false);
                    int k = (i * 7 + s * 2) % 4;
                    r.Lit[s * 2] = MeshKit.Child(r.T[s], "Rock", mesh[s, k, 0], Look.Lit(rock, 0.12f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                    r.Lit[s * 2 + 1] = MeshKit.Child(r.T[s], "Rock", mesh[s, k, 1], Look.Lit(pale, 0.1f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
                    MeshKit.Child(r.T[s], "Copper", mesh[s, k, 2], Look.Glow(new Color(1f, 0.42f, 0.12f), 1.4f), Vector3.zero, Vector3.zero);
                }
                rows.Add(r);
            }
            Place(null);
        }

        /// <summary>Half the way through at s along it: wide at its mouth, a breath more than the ship at the narrowest, wide again.</summary>
        float Half(float s)
        {
            float shut = Tunnel.EaseInOut(s / 78f) * 0.72f + Tunnel.EaseInOut((s - 80f) / (length - 80f - 75f)) * 0.28f;
            return Mathf.Lerp(Mathf.Lerp(1.75f, tight, shut), 3f, Tunnel.EaseInOut((s - (length - 26f)) / 26f));
        }

        // Never so far over that the middle of the tunnel, where the camera is, is inside the rock.
        float Middle(float s) => Mathf.Min(0.5f, Half(s) * 0.7f) * Mathf.Sin(s * 0.043f) * Tunnel.EaseInOut((s - 40f) / 60f) * Tunnel.EaseInOut((length - 14f - s) / 40f);

        void Place(PlayerShip ship)
        {
            Vector3 here = Railscape.I != null ? Railscape.I.Bend(0f) : Vector3.zero;
            // Against open sky they come in from either side of it, or they would blot out stars all at once.
            float aside = fromStars ? 24f * (1f - Tunnel.EaseInOut(run / 52f)) : 0f;
            foreach (Row r in rows)
            {
                float z = From + r.S - run;
                bool seen = z < From + 1f && z > Tunnel.CameraZ - 6f;
                if (r.T[0].gameObject.activeSelf != seen) foreach (Transform t in r.T) t.gameObject.SetActive(seen);
                if (!seen) continue;
                Vector3 bend = Railscape.I != null && z > 0f ? Railscape.I.Bend(z) - here : Vector3.zero;
                float h = Half(r.S), m = Middle(r.S), clear = 0.45f * Mathf.Clamp01((-z - 1f) / 7f);     // behind the ship they draw back from the camera
                for (int s = 0; s < 2; s++) r.T[s].localPosition = new Vector3((m + (s == 0 ? -h - clear - aside : h + clear + aside)) * Tunnel.RingRadius, 0f, z) + bend;
                // Its own engines light both walls beside it.
                float glow = Mathf.Clamp01(1f - Mathf.Abs(z + 1f) / 13f) * Mathf.Clamp01((0.75f - h) / 0.45f) * (0.85f + 0.15f * Mathf.Sin(run * 1.7f + r.S));
                Color warm = new Color(1f, 0.5f, 0.16f) * (0.75f * glow);
                for (int i = 0; i < 4; i++) Look.Fade(r.Lit[i], i % 2 == 0 ? rock : pale, (i % 2 == 0 ? rock : pale) * 0.12f + warm, 0.999f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            float was = run - From;
            run += speed * dt;
            float s = run - From;
            Place(game.Player);
            if (was < swapAt && s >= swapAt) swap?.Invoke();
            if (was < length - 60f && s >= length - 60f) AudioHub.I.Play(Sfx.Roll, 0.9f, 0.6f);
            if (s > 60f && s < length - 26f && Mathf.Repeat(s, 9f) < speed * dt) Juice.I.Shake(0.05f);
            if (s > 0f && s < length && game.Player.Alive && Bad(game.Player.Position.x / Tunnel.RingRadius, s, HullHalf / Tunnel.RingRadius)) game.PlayerCrash();
            if (!out_ && s > length) { out_ = true; if (game.Player.Alive) { game.AddScore(1000, game.Player.Position); AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.8f); Juice.I.Flash(new Color(0.6f, 0.8f, 1f), 0.25f); } }
            if (s > length + 24f) Remove();
        }

        bool Bad(float x, float s, float hull) => s > 0f && s < length && Mathf.Abs(x - Middle(s)) > Half(s) - hull;

        public override bool Threatens(float angle, float within)
        {
            float s = run - From, x = Mathf.Cos(angle);
            within = Mathf.Min(within, 0.7f);       // the slot moves: it is followed, not sat in
            for (int i = 0; i <= 8; i++) if (Bad(x, s + speed * within * i / 8f, HullHalf / Tunnel.RingRadius + 0.01f)) return true;
            return false;
        }

        public override float LaneAt(float angle)
        {
            float s = run - From + speed * 0.12f;
            if (s < -speed || s > length - 20f || Half(Mathf.Max(0f, s)) > 0.95f) return float.NaN;
            return Mathf.Acos(Mathf.Clamp(Middle(s), -0.95f, 0.95f)) * (Mathf.Sin(angle) < 0f ? -1f : 1f);
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            float s = z + run - From;
            if (!Bad(Mathf.Cos(angle) * Tunnel.ConeRadius(z) / Tunnel.RingRadius, s, 0f) || z > 70f) return false;
            Effects.I.Sparks(a, new Color(1f, 0.7f, 0.4f), 1);
            return true;
        }

        void OnDestroy() { foreach (Mesh m in made) if (m != null) Destroy(m); }
    }

    /// <summary>What the pinch opens on: thousands of stars, near and far, drifting by, and a pale river of them across the sky.</summary>
    public sealed class MileOfStars : MonoBehaviour
    {
        const float Deep = 190f, Speed = 9f;
        static MileOfStars now;
        readonly List<Mesh> made = new List<Mesh>();
        readonly List<Transform> layers = new List<Transform>();
        Transform river;
        int level;

        public static void Gone() { if (now != null) Destroy(now.gameObject); now = null; }

        public static void Create(Transform parent)
        {
            Gone();
            var go = new GameObject("Mile Of Stars");
            go.transform.SetParent(parent, false);
            now = go.AddComponent<MileOfStars>();
            now.level = Game.I.LevelIndex;
            now.Build();
        }

        void Build()
        {
            Color[] colors = { Color.white, new Color(0.55f, 0.8f, 1f), new Color(1f, 0.82f, 0.5f), new Color(0.75f, 0.6f, 1f) };
            for (int c = 0; c < 8; c++)
            {
                // Two lengths of each colour, one after the other, so there is always one behind the last.
                var s = new Sculpt();
                for (int i = 0; i < 420; i++)
                {
                    float a = Random.value * Tunnel.TwoPi, z = Random.value * Deep, d = Random.Range(15f, 40f) + z * Random.Range(0f, 0.8f), size = 0.12f + 0.5f * Mathf.Pow(Random.value, 4f);
                    Star(s, new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, z), size);
                }
                layers.Add(Layer(s, "stars", colors[c % 4], 2.2f, new Vector3(0f, 0f, c / 4 * Deep)));
            }
            river = new GameObject("River").transform;
            river.SetParent(transform, false);
            for (int c = 0; c < 3; c++)
            {
                var s = new Sculpt();
                for (int i = 0; i < 900; i++)
                {
                    float x = Random.Range(-230f, 230f), off = (Random.value + Random.value + Random.value - 1.5f) * 34f;
                    Star(s, new Vector3(x, off + 12f * Mathf.Sin(x * 0.018f), 150f + Random.value * 30f), 0.16f + 0.55f * Mathf.Pow(Random.value, 3f));
                }
                Layer(s, "river", colors[c], 1.7f, Vector3.zero).SetParent(river, false);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4f) * 42f;
                MeshKit.Child(river, "Haze", Look.HaloCard, Look.Halo(i % 2 == 0 ? new Color(0.25f, 0.45f, 1f) : new Color(0.65f, 0.35f, 0.95f), 0.22f), new Vector3(x, 12f * Mathf.Sin(x * 0.018f), 165f), Vector3.zero, 105f);
            }
            river.localRotation = Quaternion.Euler(0f, 0f, 24f);
        }

        static void Star(Sculpt s, Vector3 at, float r)
        {
            // A four-pointed glint facing the ship.
            Vector3 u = Vector3.up * r * 1.7f, v = Vector3.right * r * 1.7f, a = (Vector3.up + Vector3.right) * r * 0.35f, b = (Vector3.up - Vector3.right) * r * 0.35f;
            s.Face(at + u, at + a, at - u, at - a, Vector3.back).Face(at + v, at - b, at - v, at + b, Vector3.back);
        }

        Transform Layer(Sculpt s, string name, Color c, float glow, Vector3 at)
        {
            Mesh m = s.Done(name);
            made.Add(m);
            return MeshKit.Child(transform, name, m, SkyDome.Landmark(Look.Glow(c, glow)), at, Vector3.zero).transform;
        }

        void Update()
        {
            if (Game.I == null || Game.I.State == Game.Mode.Title || Game.I.LevelIndex != level) { Destroy(gameObject); return; }
            foreach (Transform t in layers)
            {
                t.localPosition += Vector3.back * (Speed * Time.deltaTime);
                if (t.localPosition.z < -Deep) t.localPosition += Vector3.forward * (Deep * 2f);
            }
            river.Rotate(0f, 0f, 0.8f * Time.deltaTime);
        }

        void OnDestroy() { foreach (Mesh m in made) if (m != null) Destroy(m); }
    }

    /// <summary>
    /// The Low Bridges' set piece: the biggest bridge of them all, already shaking. You go under; then it lets go behind you, its
    /// lamps falling past like sparks, and pieces of its deck come down through the ring, each place flickering first.
    /// </summary>
    public sealed class BridgeFalls : Hazard
    {
        const float Speed = 25f, Every = 1.05f;
        const int Slabs = 7, Lamps = 70;
        sealed class Lamp { public Transform T, Trail; public Vector3 V; public float Wait; }

        readonly List<Lamp> lamps = new List<Lamp>();
        ObstacleLook look;
        float age, fell = -1f;
        int sent;
        bool rumbled;

        public static BridgeFalls Create(Transform parent, ObstacleLook look)
        {
            var go = new GameObject("Bridge Falls");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<BridgeFalls>();
            b.look = look;
            for (int i = 0; i < Lamps; i++)
            {
                var l = new Lamp { Wait = 0.05f + 0.045f * i + Random.Range(0f, 0.1f), V = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(-2f, 3f), Random.Range(20f, 40f)) };
                l.T = new GameObject("Lamp").transform;
                l.T.SetParent(go.transform, false);
                // They fall in from over your shoulders, clear of the ring.
                float x = Random.Range(-20f, 20f);
                l.T.localPosition = new Vector3(x, Random.Range(9f, 14f) + (Mathf.Abs(x) < 9f ? 2f : -5f * Random.value), Random.Range(-15f, -9f));
                Color c = i % 5 == 0 ? new Color(1f, 0.85f, 0.5f) : new Color(1f, 0.55f, 0.16f);
                MeshKit.Child(l.T, "Lantern", MeshKit.Octa(0.26f, 0.36f, 0.26f), Look.Glow(c, 2.8f), Vector3.zero, Vector3.zero);
                MeshKit.Child(l.T, "Glow", Look.HaloCard, Look.Halo(c, 0.7f), Vector3.zero, Vector3.zero, 2.6f);
                l.Trail = MeshKit.Child(l.T, "Trail", MeshKit.Pyramid(4, 0.13f, 2.5f + i % 4), Look.Glow(c, 1.4f), Vector3.zero, Vector3.zero).transform;
                l.T.gameObject.SetActive(false);
                b.lamps.Add(l);
            }
            return b;
        }

        public override void Tick(float dt, Game game)
        {
            if (age == 0f) game.AddHazard(Act01A.LowBridge(transform.parent, look, Speed, 0f, 0.42f, 1f, false, 0f, true));
            age += dt;
            float passes = SpawnZ / Speed;
            if (!rumbled && age > passes - 1.5f) { rumbled = true; AudioHub.I.Play(Sfx.Boom, 0.7f, 0.4f); }
            if (age > passes - 1.5f && age < passes) Juice.I.Shake(0.03f);
            if (fell < 0f && age > passes + 0.3f)
            {
                fell = 0f;
                AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
                Juice.I.Shake(0.9f);
                Juice.I.Flash(new Color(1f, 0.7f, 0.35f), 0.3f);
            }
            if (fell < 0f) return;
            fell += dt;
            bool any = false;
            foreach (Lamp l in lamps)
            {
                l.Wait -= dt;
                if (l.Wait > 0f) { any = true; continue; }
                if (l.T == null) continue;
                if (!l.T.gameObject.activeSelf) l.T.gameObject.SetActive(true);
                l.V.y -= 13f * dt;
                l.T.localPosition += l.V * dt;
                l.Trail.localRotation = Quaternion.FromToRotation(Vector3.up, -l.V);
                if (l.T.localPosition.y < -46f) { Destroy(l.T.gameObject); l.T = null; } else any = true;
            }
            while (sent < Slabs && fell > 0.35f + sent * Every)
            {
                // Every other one feels for you; the rest go to either side.
                float a = game.Player.Angle + (sent % 2 == 0 ? 0f : sent % 4 == 1 ? 1f : -1f);
                game.AddHazard(FallingDeck.Create(transform.parent, a, look, sent));
                if (sent >= 3) game.AddHazard(FallingDeck.Create(transform.parent, a + 2.2f, look, sent + 3));
                sent++;
            }
            if (sent == Slabs) { sent++; game.AddHazard(Act01A.LowBridge(transform.parent, look, 36f, 0f, 0f, Mathf.Sign(game.Player.Position.y), false, 0.9f)); }
            if (!any && sent > Slabs && fell > Slabs * Every + 1.5f) Remove();
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>A piece of the bridge behind you, on its way down through one place on the ring.</summary>
    public sealed class FallingDeck : Standing
    {
        const float Radius = 0.25f;
        float angle;
        Transform slab;
        MeshRenderer mark;

        public static FallingDeck Create(Transform parent, float angle, ObstacleLook look, int seed)
        {
            FallingDeck f = New<FallingDeck>(parent, "Falling Deck", 1.15f, 0.12f, true);
            f.angle = Tunnel.Wrap(angle);
            f.slab = new GameObject("Deck").transform;
            f.slab.SetParent(f.transform, false);
            Color pale = Color.Lerp(look.Body, Color.white, 0.25f), hot = new Color(1f, 0.22f, 0.12f);
            MeshKit.Child(f.slab, "Stone", MeshKit.Box(new Vector3(3.8f, 1.1f, 2.8f)), Look.Lit(look.Body, 0.15f), Vector3.zero, Vector3.zero);
            MeshKit.Child(f.slab, "Broken", MeshKit.Ico(1.15f, 1, 0.3f, seed % 6), Look.Lit(pale, 0.12f), new Vector3(1.7f, 0.1f, 0f), Vector3.zero);
            MeshKit.Child(f.slab, "Broken", MeshKit.Ico(1f, 1, 0.3f, (seed + 2) % 6), Look.Lit(look.Body, 0.12f), new Vector3(-1.7f, 0f, 0.4f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(f.slab, "Kerb", MeshKit.Box(new Vector3(3.9f, 0.4f, 0.35f)), Look.Lit(pale, 0.15f), new Vector3(0f, 0.6f, s * 1.35f), Vector3.zero);
                MeshKit.Child(f.slab, "Edge", MeshKit.Box(new Vector3(3.9f, 0.13f, 0.13f)), Look.Glow(hot, 2.4f), new Vector3(0f, -0.56f, s * 1.4f), Vector3.zero);
            }
            f.mark = Mark(f.transform, angle, Radius);
            f.Draw(0f);
            return f;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => (p - new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))).magnitude < Radius + hull;

        protected override void Draw(float dt)
        {
            // In over your head from behind the camera, through the ring as it strikes, and away down ahead.
            float t = Age - WarnTime, z = t * 34f;
            Vector3 at = Tunnel.Ring(angle);
            slab.localPosition = new Vector3(at.x, at.y + (t < 0f ? -t * 9f : -t * 12f - 16f * t * t), z);
            slab.gameObject.SetActive(z > -13f);
            slab.localRotation = Quaternion.Euler(Age * 130f, Age * 80f, angle * Mathf.Rad2Deg + 90f);
            slab.localScale = Vector3.one * (1f - 0.9f * Left01);
            mark.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.7f);
            Effects.I.Debris(Tunnel.Ring(angle), new Color(0.6f, 0.55f, 0.65f), 7);
            Juice.I.Shake(0.25f);
        }
    }

    /// <summary>
    /// Old Baldy (stage 5): one enormous bald asteroid the lane goes round, so near that its horizon is close. Its ground
    /// slides by for the whole stage while it swings slowly round the lane; the mining town is bolted to its crown. For the
    /// set piece the lane drops until you go over the crown at rooftop height.
    /// </summary>
    public sealed class Baldy : MonoBehaviour
    {
        public const float R = 90f, Low = 10.6f;
        const float High = 25f;
        public static Baldy I { get; private set; }
        /// <summary>Which way it lies from the lane; below when there isn't one.</summary>
        public static float Toward => I != null ? I.bearing : -Mathf.PI * 0.5f;

        /// <summary>Something tall enough to reach the ring: where it stands, how wide, and how high it goes.</summary>
        public struct Tall { public float Along, X, Half, Height, Foot; }
        public readonly List<Tall> Talls = new List<Tall>();

        Transform town, arm;
        float age, bearing = -2.6f, gap = High, far = 330f, ground, crown = 1.9f, wander;
        int level;
        bool crossing;

        public static void Create(Transform parent)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("Old Baldy");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<Baldy>();
            I.level = Game.I.LevelIndex;
            I.Build();
            I.Place();
        }

        public bool Crossing => crossing;
        /// <summary>The crown's angle ahead of the point nearest the ship, in radians.</summary>
        public float Crown => crown;

        /// <summary>Come down to the roofs: the lane sinks while the town is still under the horizon, then over it goes.</summary>
        public void Cross() { crossing = true; crown = 1.75f; }

        void Update()
        {
            if (Game.I == null || Game.I.State == Game.Mode.Title || Game.I.LevelIndex != level) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            age += dt;
            far = Mathf.MoveTowards(far, 6f, dt * Mathf.Lerp(12f, 52f, (far - 6f) / 90f));      // up out of the haze ahead, and alongside
            // Over the roofs the ground goes by at the lane's own speed; higher up it looks slower.
            float rate = crossing ? 34f / (R + gap) : 0.24f;
            crown -= rate * dt;
            ground -= rate * dt;
            if (crossing)
            {
                bearing = Tunnel.Wrap(bearing + Mathf.Clamp(Tunnel.Delta(bearing, -Mathf.PI * 0.5f), -1.6f * dt, 1.6f * dt));
                gap = Mathf.MoveTowards(gap, Low, dt * Mathf.Max(0.8f, (gap - Low) * 1.6f));
                if (crown < -1f) { crossing = false; wander = 0f; }
            }
            else
            {
                wander += dt;
                bearing = Tunnel.Wrap(bearing + 0.13f * Mathf.Min(1f, wander * 0.3f) * dt);
                gap = Mathf.MoveTowards(gap, High, dt * 3f);
                if (crown < -2.2f) crown = -2.2f;        // once by is enough: the far side has no town to see
            }
            Place();
        }

        void Place()
        {
            var up = new Vector3(-Mathf.Cos(bearing), -Mathf.Sin(bearing), 0f);
            transform.localPosition = -up * (R + gap) + new Vector3(0f, 0f, far);
            Quaternion stand = Quaternion.LookRotation(Vector3.forward, up);
            transform.localRotation = stand * Quaternion.Euler(ground * Mathf.Rad2Deg, 0f, 0f);
            town.localRotation = Quaternion.Euler((crown - ground) * Mathf.Rad2Deg, 0f, 0f);
            town.gameObject.SetActive(crown > -1.1f && crown < 1.8f);
            if (arm != null) arm.localRotation = Quaternion.Euler(0f, 0f, 20f + 38f * Mathf.Sin(age * 7f));
        }

        /// <summary>A node standing on the ground, along radians from the crown toward where it is seen last, x to the side.</summary>
        Transform On(Transform of, float along, float x, float up = 0f)
        {
            var t = new GameObject("Plot").transform;
            t.SetParent(of, false);
            Quaternion q = Quaternion.Euler(along * Mathf.Rad2Deg, 0f, 0f) * Quaternion.Euler(0f, 0f, -x / R * Mathf.Rad2Deg);
            t.localRotation = q;
            t.localPosition = q * new Vector3(0f, R + up, 0f);
            return t;
        }

        void Build()
        {
            Random.State keep = Random.state;
            Random.InitState(5);
            Color rock = new Color(0.68f, 0.53f, 0.42f), pale = new Color(0.82f, 0.68f, 0.54f), dark = new Color(0.46f, 0.35f, 0.3f);
            MeshKit.Child(transform, "Rock", MeshKit.Ico(R, 4, 0.0035f, 3), Look.Lit(rock, 0.1f), Vector3.zero, Vector3.zero);
            // Bald, but not quite smooth: craters with pale rims, and low swells.
            for (int i = 0; i < 110; i++)
            {
                float along = i * Tunnel.TwoPi / 110f, x = Random.Range(-34f, 34f), r = Random.Range(1.6f, 6.5f);
                Transform c = On(transform, along, x);
                if (i % 3 == 0) { Transform s = MeshKit.Child(c, "Swell", MeshKit.Ico(1f, 1, 0.12f, i % 6), Look.Lit(i % 2 == 0 ? rock : pale, 0.08f), new Vector3(0f, -0.4f, 0f), new Vector3(0f, i * 40f, 0f)).transform; s.localScale = new Vector3(r * 1.5f, r * 0.24f, r); continue; }
                MeshKit.Child(c, "Rim", MeshKit.Prism(14, r * 1.22f, 0.5f), Look.Lit(pale, 0.12f), new Vector3(0f, 0.1f, 0f), new Vector3(90f, 0f, 0f));
                MeshKit.Child(c, "Floor", MeshKit.Prism(14, r, 0.5f), Look.Lit(dark, 0.05f), new Vector3(0f, 0.16f, 0f), new Vector3(90f, 0f, 0f));
            }
            town = new GameObject("Town").transform;
            town.SetParent(transform, false);
            BuildTown();
            Random.state = keep;
        }

        void Bit(Transform on, Vector3 size, Vector3 at, Color c, float glow = 0f, float turn = 0f, bool light = false)
            => MeshKit.Child(on, "Bit", MeshKit.Box(size), light ? Look.Glow(c, glow) : Look.Lit(c, 0.1f + glow), at, new Vector3(0f, turn, 0f));

        void House(float along, float x, float wide, float high, int k)
        {
            Transform h = On(town, along, x, -0.3f);
            Color[] walls = { new Color(0.72f, 0.5f, 0.42f), new Color(0.55f, 0.6f, 0.68f), new Color(0.8f, 0.72f, 0.56f), new Color(0.5f, 0.66f, 0.6f) };
            Color wall = walls[k % 4], roof = k % 3 == 0 ? new Color(0.6f, 0.26f, 0.22f) : new Color(0.32f, 0.33f, 0.42f), lit = new Color(1f, 0.75f, 0.35f);
            Bit(h, new Vector3(wide, high, wide * 1.2f), new Vector3(0f, high * 0.5f, 0f), wall);
            for (int s = -1; s <= 1; s += 2)
                MeshKit.Child(h, "Roof", MeshKit.Box(new Vector3(wide * 0.72f, 0.22f, wide * 1.35f)), Look.Lit(roof, 0.12f), new Vector3(s * wide * 0.27f, high + wide * 0.2f, 0f), new Vector3(0f, 0f, -s * 38f));
            Bit(h, new Vector3(0.5f, 1.1f, 0.5f), new Vector3(wide * 0.28f, high + wide * 0.45f, wide * 0.3f), dark);
            for (int i = 0; i < 3; i++) Bit(h, new Vector3(0.42f, 0.55f, 0.1f), new Vector3((i - 1) * wide * 0.29f, high * 0.55f, -wide * 0.62f), lit, i == k % 3 ? 0.3f : 1.7f, 0f, true);
        }
        static readonly Color dark = new Color(0.3f, 0.26f, 0.3f);

        void BuildTown()
        {
            Color iron = new Color(0.5f, 0.55f, 0.66f), rust = new Color(0.8f, 0.42f, 0.24f), hot = new Color(1f, 0.2f, 0.14f), lamp = new Color(0.45f, 1f, 0.7f);
            // Low streets under the lane, taller ones to either side: the ring curves up out of their way.
            for (int i = 0; i < 46; i++)
            {
                float along = -0.52f + i / 45f * 1.0f, x = ((i * 5) % 9 - 4f) * 4.3f + Random.Range(-0.7f, 0.7f), off = Mathf.Abs(x);
                House(along, x, Random.Range(2.3f, 3.1f), off < 9f ? 0.8f : Random.Range(1.6f, 3.6f + (off - 9f) * 0.12f), i);
            }
            // Street lamps down the middle, and the bolts that hold the town on.
            for (int i = 0; i < 16; i++)
            {
                Transform t = On(town, -0.5f + i * 0.065f, i % 2 == 0 ? -2.2f : 2.2f);
                Bit(t, new Vector3(0.12f, 1.5f, 0.12f), new Vector3(0f, 0.7f, 0f), iron);
                MeshKit.Child(t, "Light", MeshKit.Octa(0.24f, 0.3f, 0.24f), Look.Glow(lamp, 2.2f), new Vector3(0f, 1.6f, 0f), Vector3.zero);
            }
            // Four that reach the ring, edged in red: go round them.
            void Stack(float along, float x, float half, float high)
            {
                Transform t = On(town, along, x);
                Color brick = new Color(0.75f, 0.38f, 0.3f);
                MeshKit.Child(t, "Stack", MeshKit.Prism(10, half, high), Look.Lit(brick, 0.15f), new Vector3(0f, high * 0.5f, 0f), new Vector3(90f, 0f, 0f));
                for (int k = 1; k < 5; k++) MeshKit.Child(t, "Hoop", MeshKit.Prism(10, half * 1.08f, 0.35f), Look.Lit(new Color(0.95f, 0.85f, 0.7f), 0.2f), new Vector3(0f, high * k / 5f, 0f), new Vector3(90f, 0f, 0f));
                MeshKit.Child(t, "Lip", MeshKit.Prism(10, half * 1.2f, 0.4f), Look.Glow(hot, 2.3f), new Vector3(0f, high, 0f), new Vector3(90f, 0f, 0f));
                for (int k = 0; k < 3; k++) MeshKit.Child(t, "Smoke", MeshKit.Ico(0.8f + k * 0.35f, 1, 0.2f, k), Look.Lit(new Color(0.55f, 0.55f, 0.66f), 0.15f), new Vector3(k * 0.5f, high + 1.2f + k * 1.5f, k * 0.9f), Vector3.zero);
                Talls.Add(new Tall { Along = along, X = x, Half = half * 1.15f, Height = high + (high > 6f ? 1.5f : 0f) });
            }
            Stack(-0.36f, 1.6f, 1.05f, 7.5f);
            Stack(-0.05f, -4.4f, 1.05f, 8.5f);
            Stack(0.21f, 4.6f, 1.2f, 9.5f);
            // The pit head: a frame with its wheel, to one side.
            Transform pit = On(town, 0.36f, -2.2f);
            for (int s = -1; s <= 1; s += 2) for (int e = -1; e <= 1; e += 2)
                MeshKit.Child(pit, "Leg", MeshKit.Box(new Vector3(0.34f, 8f, 0.34f)), Look.Lit(rust, 0.2f), new Vector3(s * 1.2f, 3.8f, e * 1.1f), new Vector3(e * 8f, 0f, s * 10f));
            MeshKit.Child(pit, "Wheel", MeshKit.Arc(1.35f, 1.7f, 0f, Tunnel.TwoPi, 16, 0.4f), Look.Glow(hot, 2f), new Vector3(0f, 8.2f, 0f), Vector3.zero);
            for (int k = 0; k < 4; k++) MeshKit.Child(pit, "Spoke", MeshKit.Box(new Vector3(3f, 0.16f, 0.2f)), Look.Lit(iron, 0.2f), new Vector3(0f, 8.2f, 0f), new Vector3(0f, 0f, k * 45f));
            Talls.Add(new Tall { Along = 0.36f, X = -2.2f, Half = 1.8f, Height = 9.9f });
            // Washing on a line, right across the lane at the height of the lowest roofs.
            foreach ((float along, float from, float to) in new[] { (-0.2f, -6.2f, -0.4f), (0.09f, -0.6f, 5f) })
            {
                const float high = 4.1f;
                for (int s = 0; s < 2; s++) { Transform p = On(town, along, s == 0 ? from : to); Bit(p, new Vector3(0.22f, high + 0.3f, 0.22f), new Vector3(0f, high * 0.5f, 0f), rust); MeshKit.Child(p, "Knob", MeshKit.Octa(0.25f, 0.25f, 0.25f), Look.Glow(hot, 2f), new Vector3(0f, high + 0.4f, 0f), Vector3.zero); }
                Transform line = On(town, along, (from + to) * 0.5f);
                Bit(line, new Vector3(to - from, 0.09f, 0.09f), new Vector3(0f, high, 0f), hot, 2f, 0f, true);
                Color[] cloth = { new Color(0.95f, 0.95f, 1f), new Color(1f, 0.45f, 0.5f), new Color(0.5f, 0.75f, 1f), new Color(1f, 0.85f, 0.45f) };
                for (int k = 0; k < 6; k++)
                {
                    float x = (k - 2.5f) * (to - from) / 6.4f;
                    if (k % 3 == 1)
                    {
                        // Long johns.
                        Bit(line, new Vector3(0.66f, 0.7f, 0.1f), new Vector3(x, high - 0.4f, 0f), cloth[k % 4], 0.25f);
                        for (int s = -1; s <= 1; s += 2) Bit(line, new Vector3(0.26f, 0.85f, 0.1f), new Vector3(x + s * 0.2f, high - 1.1f, 0f), cloth[k % 4], 0.25f);
                    }
                    else Bit(line, new Vector3(0.74f, k % 2 == 0 ? 1.15f : 0.7f, 0.08f), new Vector3(x, high - (k % 2 == 0 ? 0.6f : 0.38f), 0f), cloth[k % 4], 0.25f);
                }
                Talls.Add(new Tall { Along = along, X = (from + to) * 0.5f, Half = (to - from) * 0.5f + 0.1f, Height = high + 0.2f, Foot = high - 1.6f });
            }
            Man(0.02f, 9.6f);
        }

        /// <summary>One man on a flat roof beside the lane, waving his hat.</summary>
        void Man(float along, float x)
        {
            Transform h = On(town, along, x);
            Bit(h, new Vector3(3.6f, 5.4f, 3.4f), new Vector3(0f, 2.7f, 0f), new Color(0.78f, 0.6f, 0.48f));
            Bit(h, new Vector3(4f, 0.3f, 3.8f), new Vector3(0f, 5.4f, 0f), new Color(0.92f, 0.82f, 0.66f), 0.1f);
            for (int i = 0; i < 2; i++) Bit(h, new Vector3(0.7f, 0.9f, 0.1f), new Vector3((i - 0.5f) * 1.6f, 3.6f, -1.75f), new Color(1f, 0.75f, 0.35f), 1.8f, 0f, true);
            var m = new GameObject("Man").transform;
            m.SetParent(h, false);
            m.localPosition = new Vector3(-0.8f, 5.55f, -0.9f);
            m.localScale = Vector3.one * 1.35f;
            Color skin = new Color(0.95f, 0.72f, 0.58f), shirt = new Color(0.96f, 0.94f, 0.9f), braces = new Color(0.25f, 0.35f, 0.6f);
            for (int s = -1; s <= 1; s += 2) Bit(m, new Vector3(0.24f, 0.9f, 0.26f), new Vector3(s * 0.16f, 0.45f, 0f), braces, 0.15f);
            Bit(m, new Vector3(0.62f, 0.8f, 0.36f), new Vector3(0f, 1.25f, 0f), shirt, 0.35f);
            MeshKit.Child(m, "Head", MeshKit.Ico(0.25f, 1), Look.Lit(skin, 0.3f), new Vector3(0f, 1.9f, 0f), Vector3.zero);
            Bit(m, new Vector3(0.34f, 0.12f, 0.12f), new Vector3(0f, 1.82f, -0.22f), new Color(0.85f, 0.85f, 0.88f), 0.2f);      // moustache
            Bit(m, new Vector3(0.16f, 0.7f, 0.2f), new Vector3(0.42f, 1.2f, 0f), shirt, 0.3f);
            arm = new GameObject("Arm").transform;
            arm.SetParent(m, false);
            arm.localPosition = new Vector3(-0.34f, 1.55f, 0f);
            Bit(arm, new Vector3(0.18f, 0.95f, 0.2f), new Vector3(0f, 0.45f, 0f), shirt, 0.35f);
            Bit(arm, new Vector3(0.62f, 0.09f, 0.6f), new Vector3(0f, 1f, 0f), new Color(0.95f, 0.7f, 0.25f), 0.5f);
            Bit(arm, new Vector3(0.36f, 0.32f, 0.36f), new Vector3(0f, 1.18f, 0f), new Color(0.95f, 0.7f, 0.25f), 0.5f);
            MeshKit.Child(h, "Lamplight", Look.HaloCard, Look.Halo(new Color(1f, 0.8f, 0.45f), 0.5f), new Vector3(-0.8f, 7f, 0f), Vector3.zero, 6f);
        }

        void OnDestroy() { if (I == this) I = null; }
    }

    /// <summary>Over Baldy's crown: takes the lane down to the roofs, and kills on whatever stands up into the ring.</summary>
    public sealed class Rooftops : Hazard
    {
        bool begun;

        public static Rooftops Create(Transform parent)
        {
            var go = new GameObject("Rooftops");
            go.transform.SetParent(parent, false);
            if (Baldy.I == null) Baldy.Create(parent);
            return go.AddComponent<Rooftops>();
        }

        public override void Tick(float dt, Game game)
        {
            Baldy b = Baldy.I;
            if (b == null) { Remove(); return; }
            if (!begun) { begun = true; b.Cross(); AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f); }
            if (game.Player.Alive && Hits((Vector2)game.Player.Position, HullHalf, 0f)) game.PlayerCrash();
            if (!b.Crossing || b.Crown < -0.62f) { if (game.Player.Alive) game.AddScore(1000, game.Player.Position); Remove(); }
        }

        /// <summary>Is a hull here in something that is at the ring, this many seconds from now?</summary>
        static bool Hits(Vector2 p, float hull, float later)
        {
            Baldy b = Baldy.I;
            if (b == null || !b.Crossing) return false;
            float crown = b.Crown - later * 34f / (Baldy.R + Baldy.Low);
            foreach (Baldy.Tall t in b.Talls)
            {
                float a = crown + t.Along, top = Baldy.R + t.Height;
                if (Mathf.Abs(a * top) > 1.3f) continue;
                float y = p.y + Baldy.R + Baldy.Low;        // height above the middle of the rock
                if (Mathf.Abs(p.x - t.X) < t.Half + hull && y < top + hull * 0.5f && y > Baldy.R + t.Foot - hull) return true;
            }
            return false;
        }

        public override bool Threatens(float angle, float within)
        {
            Vector2 p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Tunnel.RingRadius;
            for (float t = 0f; t <= within; t += 0.06f) if (Hits(p, HullHalf + 0.15f, t)) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }

    /// <summary>
    /// Dead Air's set piece: ranks of old buoys go by, every lamp chattering in its own colour. All at once they go out. Then
    /// one voice speaks, and they all light together to it, a fence for every word; and at the last everyone talks at once.
    /// </summary>
    public sealed class DeadAirVoice : Hazard
    {
        const int Rows = 9, Round = 9;
        const float Gap = 17f, Speed = 26f, FenceSpeed = 32f, Hush = 5.6f, Ends = 14.8f;
        static readonly float[] Words = { 7.8f, 9.1f, 10.4f, 11.5f, 12.6f };
        static readonly float[] Places = { 0f, 2.1f, -2.1f, 0f, 2.1f };
        const float AllAtOnce = 14.1f;
        static readonly Color[] Colors = { new Color(1f, 0.42f, 0.2f), new Color(0.3f, 0.9f, 1f), new Color(0.5f, 1f, 0.45f), new Color(1f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.75f) };
        static readonly Color Voice = new Color(1f, 0.93f, 0.75f);

        sealed class Buoy { public Transform T; public MeshRenderer Lamp, Halo; public float A, Rad, Z, Beat; public Color C; }
        readonly List<Buoy> buoys = new List<Buoy>();
        ObstacleLook look;
        float age, asked;
        int sent, said;
        bool hushed, spoke;

        public static DeadAirVoice Create(Transform parent, ObstacleLook look)
        {
            var go = new GameObject("Dead Air");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<DeadAirVoice>();
            v.look = look;
            for (int i = 0; i < Rows * Round; i++)
            {
                int row = i / Round;
                var b = new Buoy { A = (i % Round + 0.5f * (row % 2)) * Tunnel.TwoPi / Round, Rad = 12.6f + 2.8f * (i * 7 % 5) / 4f, Z = 145f + row * Gap + i * 5 % 7, C = Colors[i * 3 % 5], Beat = 3f + i * 11 % 7 };
                b.T = new GameObject("Buoy").transform;
                b.T.SetParent(go.transform, false);
                MeshKit.Child(b.T, "Hull", MeshKit.Ico(1.05f, 1), Look.Lit(look.Body, 0.12f), Vector3.zero, Vector3.zero);
                MeshKit.Child(b.T, "Belt", MeshKit.Prism(14, 1.14f, 0.3f), Look.Lit(new Color(0.8f, 0.4f, 0.28f), 0.2f), Vector3.zero, new Vector3(90f, 0f, 0f));
                MeshKit.Child(b.T, "Mast", MeshKit.Pyramid(4, 0.28f, 9f), Look.Lit(look.Body * 0.7f, 0.08f), new Vector3(0f, -0.6f, 0f), new Vector3(180f, 0f, 0f));       // leaning in, its foot away outside
                MeshKit.Child(b.T, "Aerial", MeshKit.Pyramid(4, 0.1f, 1.7f), Look.Lit(Color.white, 0.2f), new Vector3(0f, 0.9f, 0f), Vector3.zero);
                b.Lamp = MeshKit.Child(b.T, "Lamp", MeshKit.Octa(0.62f, 0.62f, 0.5f), Look.Glow(b.C, 2.4f), new Vector3(0f, 0f, -0.95f), Vector3.zero).GetComponent<MeshRenderer>();
                b.Halo = MeshKit.Child(b.T, "Glow", Look.HaloCard, Look.Halo(Color.white, 1f), new Vector3(0f, 0f, -1.2f), Vector3.zero, 5f).GetComponent<MeshRenderer>();
                v.buoys.Add(b);
            }
            return v;
        }

        /// <summary>How loud the voice is now: a swell on every word, and all of it at the last.</summary>
        float Loud()
        {
            float loud = 0f;
            foreach (float w in Words) { float t = age - w + 0.45f; if (t > 0f && t < 1f) loud = Mathf.Max(loud, Mathf.Sin(t * Mathf.PI) * (0.75f + 0.25f * Mathf.Sin(age * 38f))); }
            return loud;
        }

        public override void Tick(float dt, Game game)
        {
            if (age == 0f) asked = game.Player.Angle;
            age += dt;
            float travel = SpawnZ / FenceSpeed;
            while (sent < Words.Length && age >= Words[sent] - travel)
            {
                // Dark until its word is spoken, a moment before it reaches you.
                game.AddHazard(Act01A.SignalFence(transform.parent, look, FenceSpeed, 1, asked + Places[sent], 62f, 0f, 0f, 0f, t => t < 0.75f));
                sent++;
            }
            if (sent == Words.Length && age >= AllAtOnce - travel)
            {
                sent++;
                float open = asked - 1.4f;
                game.AddHazard(Act01A.SignalFence(transform.parent, look, FenceSpeed, 1, open + Mathf.PI, 142f, 0f, 0f, 0f, t => t < 0.95f));
            }
            if (!hushed && age > Hush)
            {
                hushed = true;
                AudioHub.I.DuckMusic(true);
                AudioHub.I.Play(Sfx.Flick, 1f, 0.4f);
                AudioHub.I.Play(Sfx.Hit, 0.8f, 0.3f);
            }
            while (said < Words.Length && age > Words[said] - 0.45f)
            {
                AudioHub.I.Play(Sfx.Ping, 0.9f, 0.42f + 0.05f * (said % 3));
                AudioHub.I.Play(Sfx.Warning, 0.35f, 0.5f);
                said++;
            }
            if (!spoke && age > AllAtOnce - 0.5f) { spoke = true; AudioHub.I.DuckMusic(false); AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.6f); Juice.I.Shake(0.5f); Juice.I.Flash(new Color(1f, 0.6f, 0.3f), 0.25f); }

            if (Railscape.I != null)
            {
                Railscape.I.OverrideColor = new Color(0.008f, 0.01f, 0.02f);
                Railscape.I.OverrideStart = 25f; Railscape.I.OverrideEnd = 120f;
                Railscape.I.OverrideWeight = 0.8f * Tunnel.EaseInOut((age - Hush) / 0.25f) * (1f - Tunnel.EaseInOut((age - AllAtOnce + 0.5f) / 0.4f));
            }
            float loud = Loud();
            bool any = false;
            foreach (Buoy b in buoys)
            {
                b.Z -= Speed * dt;
                if (b.Z < Tunnel.CameraZ - 4f)
                {
                    if (age < Ends - 6f) b.Z += Rows * Gap + 4f;
                    else { if (b.T.gameObject.activeSelf) b.T.gameObject.SetActive(false); continue; }
                }
                any = true;
                Vector3 bend = Railscape.I != null && b.Z > 0f ? Railscape.I.Bend(b.Z) - Railscape.I.Bend(0f) : Vector3.zero;
                b.T.localPosition = new Vector3(Mathf.Cos(b.A) * b.Rad, Mathf.Sin(b.A) * b.Rad, b.Z) + bend;
                b.T.localRotation = Quaternion.Euler(0f, 0f, b.A * Mathf.Rad2Deg + 90f + 6f * Mathf.Sin(age + b.Beat));
                bool chatter = age < Hush || age > AllAtOnce - 0.5f;
                float on = chatter ? (Mathf.Repeat(age * b.Beat * (age > Hush ? 2.4f : 1f), 1f) < 0.55f ? 1f : 0.15f) : loud;
                Color c = chatter ? b.C : Voice;
                float near = Mathf.Clamp01((105f - b.Z) / 40f);
                Look.Fade(b.Lamp, c * (0.05f + 2.7f * on), Color.black, 0.999f);
                Look.Fade(b.Halo, c * (0.9f * on * near), Color.black, 0.999f);
                b.Lamp.transform.localScale = Vector3.one * (chatter ? 1f : 0.8f + 0.9f * loud);
            }
            if (age > Ends && !any) Remove();
        }

        void OnDestroy()
        {
            if (AudioHub.I != null && hushed && !spoke) AudioHub.I.DuckMusic(false);
            if (Railscape.I != null) Railscape.I.OverrideWeight = 0f;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
