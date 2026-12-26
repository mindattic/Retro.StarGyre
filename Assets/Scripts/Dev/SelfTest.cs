using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StarGyre
{
    /// <summary>
    /// An unattended run for checking a build (RSG-T32): command-line switches start a level with an autopilot
    /// that orbits toward targets, fires, and rolls out of walls; optional invincibility, periodic screenshots and
    /// a timed quit.
    ///   -autoplay N      start at stage N (1 to 100), or the next one built, with the autopilot
    ///   -placeView N     stage N's place with nothing in it: see <see cref="PlaceViewer"/>
    ///   -seams           log what flickers, with any of these: see <see cref="SeamCheck"/>
    ///   -god             the player can't die; every death it is spared is logged with what would have done it
    ///   -bossOf N        fight stage N's boss (1 to 100) and nothing else, in its stage's colours, then quit (RSG-T111)
    ///   -crossing A,B    fly the crossing from stage A's world into stage B's and quit; more numbers go on from there (RSG-T295)
    ///   -rendezvous N    the rendezvous after stage N (default 5) and quit; the menu launches itself unless -keys presses it (RSG-T193)
    ///   -routeMap        the map of the way down on the title; with -autoplay, salvage, forks and rendezvous as in a real run
    ///   -straight        no crossings: every stage begins at once
    ///   -bossCheck       log the stages with no boss, and any boss class or signature used twice; alone, then quit
    ///   -walls           fly only the parts of a stage with things to dodge, the same way each time (RSG-T184)
    ///   -shots DIR       a screenshot every -shotEvery seconds (default 5) into DIR
    ///   -quitAfter S     quit after S seconds
    ///   -timeScale X     run faster
    ///   -progress N      show the title and sector select as if the built stages up to N were cleared; saves nothing
    ///   -select          show every menu, the next one with every screenshot (RSG-T182)
    ///   --tour           a filmable showcase: the autopilot plays every sector's opening, skips ahead to its boss,
    ///                    then moves on, looping; unkillable, its scores never reach the hi score. Esc quits, any
    ///                    other key, click or button hands over to the title.
    ///   -tourMinutes M   one pass over all sectors (default 3.5)
    ///   -tourPart N      the long tour (RSG-T194), part N of about 12 minutes: a stretch of every stage and its whole boss fight, from entrance
    ///                    to wreck, each campaign's card before its first stage, and the menus before stage 1; quits at the end of the part
    ///   -tourFrom A, -tourTo B   the long tour of those stages; -tourStretch S seconds of each stage before its boss (default 26)
    /// </summary>
    public sealed class SelfTest : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static bool Keyed => me != null && me.keys != null;
        public static bool God { get; private set; }
        public static bool Tour { get; private set; }
        public static bool WallsOnly { get; private set; }
        /// <summary>-rendezvous or -routeMap: salvage, forks and the rendezvous count here too (RSG-T193).</summary>
        public static bool Voyage { get; private set; }

        static SelfTest me;

        string shotDir;
        float shotEvery = 5f, nextShot, quitAfter = -1f, timeScale = 1f;
        int shotIndex;
        bool started;
        int level;
        float tourMinutes = 3.5f, sectorStart, nextSkip;
        int tourSector = -1;

        public static void Install(GameObject root)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            bool any = false, place = false;
            foreach (string a in args) if (a == "-autoplay" || a == "-shots" || a == "--tour" || a == "-bossOf" || a == "-bossCheck" || a == "-crossing" || a == "-placeView" || a == "-rendezvous" || a == "-routeMap" || a.StartsWith("-tour")) any = true;
            if (!any) return;
            var t = root.AddComponent<SelfTest>();
            me = t;
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : "";
                switch (args[i])
                {
                    case "-autoplay": Active = true; int.TryParse(next, out t.level); t.level = Mathf.Clamp(t.level, 1, Levels.Count); break;
                    case "-god": God = true; break;
                    case "-straight": Straight = true; break;
                    case "-crossing":
                        Active = true;
                        t.level = Mathf.Max(t.level, 1);
                        foreach (string s in next.Split(',')) if (int.TryParse(s, out int stage) && Levels.Built(stage - 1)) t.crossings.Add(stage);
                        break;
                    case "-rendezvous": Active = Voyage = true; t.level = Mathf.Max(t.level, 1); t.meetAfter = int.TryParse(next, out int five) ? Mathf.Clamp(five, 1, 99) : 5; break;
                    case "-routeMap": Voyage = t.mapDue = true; break;
                    case "-placeView": God = place = true; break;
                    case "-bossOf": Active = true; int.TryParse(next, out t.bossOf); t.level = Mathf.Max(t.level, 1); break;
                    case "-bossCheck": t.bossCheck = true; break;
                    case "-walls": WallsOnly = true; break;
                    case "-progress": if (int.TryParse(next, out int cleared)) Save.Preview(cleared); break;
                    case "-select": t.selectPages = true; break;
                    case "-keys": t.keys = next; break;     // press these in the menus, one every half second: u d l r, E enter, X escape, . wait
                    case "-pauseAt": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.pauseAt); break;   // to see the pause screen
                    case "-boss": t.toBoss = true; break;        // skip straight to the sector's boss
                    case "-power": int.TryParse(next, out t.power); break;   // start with this gun, 1 to 3
                    case "-ring": t.toRing = true; break;        // skip to the sector's extra-life ring (RSG-T97)
                    case "-blind": t.blind = true; break;        // don't dodge: does running into things kill?
                    case "-rollEvery": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.rollEvery); break;
                    case "--tour": Active = true; God = true; Tour = true; t.level = Mathf.Max(t.level, 1); break;
                    case "-tourPart": if (int.TryParse(next, out int part)) t.LongTour((Mathf.Max(1, part) - 1) * PartStages + 1, Mathf.Max(1, part) * PartStages); break;
                    case "-tourFrom": if (int.TryParse(next, out int first)) t.LongTour(first, Mathf.Max(first, t.tourLast)); break;
                    case "-tourTo": if (int.TryParse(next, out int last)) t.LongTour(Mathf.Max(1, t.longTour ? t.level : 1), last); break;
                    case "-tourStretch": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.stretch); break;
                    case "-tourMinutes": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.tourMinutes); break;
                    case "-shots": t.shotDir = next; break;
                    case "-shotEvery": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.shotEvery); break;
                    case "-quitAfter": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.quitAfter); break;
                    case "-noVSync": t.freeRun = true; break;       // as fast as it can, to time a frame
                    case "-timeScale": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.timeScale); break;
                }
            }
            if (place) t.shotDir = null;        // the viewer takes its own pictures
            if (!string.IsNullOrEmpty(t.shotDir)) Directory.CreateDirectory(t.shotDir);
            Debug.Log($"[StarGyre] self-test: level {t.level} god {God} tour {Tour} shots {t.shotDir} quitAfter {t.quitAfter}");
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (Active && !started && now > 1.5f)
            {
                started = true;
                if (bossOf != 0) StartBossOf();
                else if (crossings.Count > 1) Game.I.StartCrossings(crossings);
                else if (meetAfter > 0) Game.I.StartRendezvous(meetAfter);
                else if (longTour) OpenLongTour();
                else if (Tour) StartTourSector(level - 1);
                else Game.I.StartCampaign(level - 1);
            }
            if (!string.IsNullOrEmpty(keys) && now > 3f) PressKeys(now);
            if (pauseAt > 0f && now >= pauseAt && started) { pauseAt = 0f; Game.I.SetPaused(true); }
            if (bossCheck && now > 1.5f)
            {
                bossCheck = false;
                BossCatalog.Check();
                if (!Active && string.IsNullOrEmpty(shotDir)) Application.Quit();
            }
            if (bossOf != 0 && started && Game.I.State == Game.Mode.Title) { bossOf = 0; Application.Quit(); }
            if (crossings.Count > 1 && started && Game.I.State == Game.Mode.Title) { crossings.Clear(); Application.Quit(); }
            if (meetAfter > 0 && started && Game.I.State == Game.Mode.Title) { meetAfter = 0; Application.Quit(); }
            if (mapDue && !Active && now > 1.5f) { mapDue = false; Menu.I.ShowRoute(); }
            if (Tour && started) { if (longTour) TickLongTour(); else TickTour(); }
            if (toBoss && started && Game.I.State == Game.Mode.Playing && Game.I.Boss == null && now > nextSkip) { nextSkip = now + 0.3f; skipNow = true; }
            if (toRing && started && Game.I.State == Game.Mode.Playing)
            {
                foreach (Hazard h in Game.I.HazardsView) if (h is LifeRing) toRing = skipNow = false;
                if (toRing && now > nextSkip) { nextSkip = now + 0.3f; skipNow = true; }
            }
            if (started && Game.I.State == Game.Mode.Playing) while (Game.I.Player.Power < Mathf.Min(power, 3)) Game.I.Player.PowerUp();
            if (toBoss && Game.I.Boss != null) toBoss = skipNow = false;
            if (Active && started && Game.I.State == Game.Mode.Playing && !Game.I.Paused && timeScale != 1f && Time.timeScale > 0.5f)
                Time.timeScale = timeScale;
            if (!string.IsNullOrEmpty(shotDir) && now >= nextShot)
            {
                nextShot = now + shotEvery;
                if (selectPages && shotIndex > 0) Menu.I.Tour(shotIndex - 1);   // every menu in turn
                string path = Path.Combine(shotDir, $"shot-{shotIndex++:000}.png");
                ScreenCapture.CaptureScreenshot(path);
            }
            if (freeRun) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
            frames++;
            worst = Mathf.Max(worst, frames > 60 ? Time.unscaledDeltaTime : 0f);
            if (quitAfter > 0f && now >= quitAfter)
            {
                Debug.Log($"[StarGyre] frames {frames} in {now:0.0}s, average {1000f * now / frames:0.0} ms, worst {1000f * worst:0} ms, vsync {QualitySettings.vSyncCount}");
                Debug.Log($"[StarGyre] self-test done: state {Game.I.State} level {Game.I.LevelIndex + 1} score {Game.I.Score} lives {Game.I.Lives} boss {(Game.I.Boss != null ? Game.I.Boss.Title + " " + Game.I.Boss.Health01.ToString("0.00") : "none")}");
                Application.Quit();
            }
        }

        // ---------------------------------------------------------------- one boss (RSG-T111)

        /// <summary>-straight: no crossings (RSG-T295).</summary>
        public static bool Straight { get; private set; }
        readonly System.Collections.Generic.List<int> crossings = new System.Collections.Generic.List<int>();

        int bossOf, meetAfter;
        bool mapDue;
        bool bossCheck;

        void StartBossOf()
        {
            Campaign.Stage stage = Campaign.StageAt(bossOf);
            System.Func<Boss> make = BossCatalog.For(bossOf);
            if (stage == null || make == null)
            {
                Debug.LogError($"[StarGyre] -bossOf {bossOf}: that stage has no boss yet");
                Application.Quit();
                return;
            }
            Debug.Log($"[StarGyre] boss of stage {stage.number}, {stage.title}: a plasma fight should last about {KitBoss.PlasmaSeconds(stage.number, 0f):0} to {KitBoss.PlasmaSeconds(stage.number, 1f):0} s");
            var arena = new LevelDef { Name = stage.title, Subtitle = "Stage " + stage.number, Theme = Levels.Get(stage.number - 1)?.Theme ?? StageKit.ThemeOf(stage) };
            Game.I.StartBossFight(arena, stage.number - 1, make);
        }

        static float sparedUntil;
        static string sparedBy;

        /// <summary>Under -god, says so when something would have killed the player, once for each touch.</summary>
        public static bool Spared(string how)
        {
            if (!God) return false;
            if (Tour && !me.longTour) return true;
            string by = "?";
            foreach (System.Diagnostics.StackFrame f in new System.Diagnostics.StackTrace(1, false).GetFrames())
            {
                System.Reflection.MethodBase m = f.GetMethod();
                System.Type type = m?.DeclaringType;
                if (type == null || type == typeof(Game) || type == typeof(Hazard)) continue;
                by = (type.DeclaringType != null ? type.DeclaringType.Name + "." : "") + type.Name + "." + m.Name;
                break;
            }
            if (by != sparedBy || Time.time > sparedUntil)
            {
                PlayerShip ship = Game.I.Player;
                Boss b = Game.I.Boss;
                Debug.Log($"[StarGyre] would have died: {how} from {by} at angle {ship.Angle:0.00}{(ship.Rolling ? ", rolling" : "")}{(b != null ? $", {b.Title} at {b.Health01:0%}" : "")}");
            }
            sparedBy = by;
            sparedUntil = Time.time + 0.4f;
            return true;
        }

        void StartTourSector(int sector)
        {
            tourSector = Levels.Next(sector);
            if (tourSector < 0) tourSector = Levels.Next(0);    // past the last: round again
            sectorStart = Time.unscaledTime;
            Game.I.StartCampaign(tourSector);
        }

        void TickTour()
        {
            if (RealInput(out bool quit))
            {
                Tour = false; Active = false; God = false;
                if (quit) Application.Quit();
                else Game.I.ToTitle();
                return;
            }
            Game g = Game.I;
            float perSector = Mathf.Max(8f, tourMinutes * 60f / Levels.BuiltCount);
            float age = Time.unscaledTime - sectorStart;
            if (g.State != Game.Mode.Playing) { if (age > 3f) StartTourSector(tourSector + 1); return; }
            if (g.Paused) return;
            bool bossUp = g.Boss != null;
            if (!bossUp && age > perSector * 0.5f && Time.unscaledTime >= nextSkip)
            {
                nextSkip = Time.unscaledTime + 0.6f;
                skipNow = true;
            }
            if (bossUp && bossSince < 0f) bossSince = Time.unscaledTime;
            if ((bossSince >= 0f && Time.unscaledTime - bossSince > perSector * 0.5f) || age > perSector + 20f)
            {
                bossSince = -1f;
                StartTourSector(tourSector + 1);
            }
        }

        // ---------------------------------------------------------------- the long tour (RSG-T194)

        const int PartStages = 9;           // about 12 minutes of them
        const float Wreck = 5.5f, LongestFight = 110f;
        bool longTour;
        int tourLast, page, pages, tourAct;
        float stretch = 26f, pageUntil, downAt = -1f;
        string fought;

        void LongTour(int from, int to)
        {
            Active = God = Tour = longTour = true;
            level = Mathf.Clamp(from, 1, 100);
            tourLast = Mathf.Clamp(to, level, 100);
            power = Mathf.Max(power, 2);
            if (rollEvery <= 0f) rollEvery = 11f;
        }

        void OpenLongTour()
        {
            tourSector = level - 1;
            pages = level == 1 ? Menu.TourPages : 0;
            page = -1;
            tourAct = 0;
            pageUntil = 0f;
        }

        /// <summary>The menus, then stage by stage: the campaign's card where one begins, a stretch of the stage, its boss until the wreck is gone.</summary>
        void TickLongTour()
        {
            float now = Time.unscaledTime;
            if (RealInput(out bool quit))
            {
                Tour = longTour = Active = God = false;
                if (quit) Application.Quit();
                else Game.I.ToTitle();
                return;
            }
            Game g = Game.I;
            if (g.State == Game.Mode.Title)
            {
                if (now < pageUntil) return;
                if (++page < pages) { Menu.I.Tour(page); pageUntil = now + 3.2f; return; }
                int next = Levels.Next(tourSector);
                if (next < 0 || next >= tourLast) { Debug.Log("[StarGyre] long tour done"); Tour = longTour = false; Application.Quit(); return; }
                tourSector = next;
                int act = Campaign.StageAt(next + 1)?.act ?? 0;
                if (act != tourAct) { tourAct = act; pages = page = 0; Menu.I.TourAct(act); pageUntil = now + 4.5f; return; }
                sectorStart = now; bossSince = downAt = -1f; fought = null;
                g.StartCampaign(tourSector);
                return;
            }
            if (g.State != Game.Mode.Playing) { Leave(now); return; }
            if (g.Paused) return;
            float age = now - sectorStart;
            if (g.Boss != null)
            {
                if (bossSince < 0f) { bossSince = now; fought = g.Boss.Title; }
                if (now - bossSince > LongestFight) Leave(now);
            }
            else if (bossSince >= 0f)
            {
                if (downAt < 0f) downAt = now;
                if (now - downAt > Wreck) Leave(now);
            }
            else if (age > stretch && now >= nextSkip) { nextSkip = now + 0.6f; skipNow = true; }
            if (bossSince < 0f && age > stretch + 60f) Leave(now);
        }

        void Leave(float now)
        {
            Debug.Log($"[StarGyre] tour stage {tourSector + 1}: {(fought == null ? "no boss came" : downAt < 0f ? fought + " still up after " + (now - bossSince).ToString("0") + " s" : fought + " down in " + (downAt - bossSince).ToString("0.0") + " s")}");
            tourSector++;
            page = pages = 0;
            pageUntil = now + 0.4f;
            Game.I.ToTitle();
        }

        int power;
        bool skipNow, toBoss, toRing, blind, selectPages, freeRun;
        float pauseAt, nextKey;
        string keys;
        bool keyDown;

        void PressKeys(float now)
        {
            if (now < nextKey) return;
            nextKey = now + 0.25f;
            var board = UnityEngine.InputSystem.Keyboard.current;
            if (board == null) return;
            var state = new UnityEngine.InputSystem.LowLevel.KeyboardState();
            if (keyDown) { UnityEngine.InputSystem.InputSystem.QueueStateEvent(board, state); keyDown = false; keys = keys.Substring(1); return; }
            keyDown = true;
            switch (keys[0])
            {
                case 'u': state.Press(UnityEngine.InputSystem.Key.UpArrow); break;
                case 'd': state.Press(UnityEngine.InputSystem.Key.DownArrow); break;
                case 'l': state.Press(UnityEngine.InputSystem.Key.LeftArrow); break;
                case 'r': state.Press(UnityEngine.InputSystem.Key.RightArrow); break;
                case 'E': state.Press(UnityEngine.InputSystem.Key.Enter); break;
                case 'X': state.Press(UnityEngine.InputSystem.Key.Escape); break;
            }
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(board, state);
            Debug.Log("[StarGyre] key " + keys[0] + " at " + Menu.I.Where + ", game " + Game.I.State + (Game.I.Paused ? " paused" : "") + " stage " + (Game.I.LevelIndex + 1));
        }
        int frames;
        float worst;
        float rollEvery, nextRoll;
        float bossSince = -1f;

        /// <summary>The tour's request to skip ahead to the boss this frame, through the same skip a tester presses.</summary>
        public static bool TourSkip()
        {
            if (me == null || !me.skipNow) return false;
            me.skipNow = false;
            return Tour || Game.I.Boss == null;   // never past the boss it was looking for
        }

        static bool RealInput(out bool quit)
        {
            quit = false;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { quit = true; return true; }
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            Mouse m = Mouse.current;
            if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)) return true;
            Gamepad pad = Gamepad.current;
            if (pad != null)
                foreach (var c in pad.allControls)
                    if (c is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame) return true;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
            return false;
        }

        static bool Threatened(Game g, float angle, float within)
        {
            foreach (Hazard h in g.HazardsView)
            {
                if (h == null || h.Dead) continue;
                if (h.Threatens(angle, within) || h.Threatens(angle - 0.1f, within) || h.Threatens(angle + 0.1f, within)) return true;
            }
            foreach (Enemy e in g.EnemiesView)
                if (e != null && !e.Dead && e.State == Enemy.Phase.Dive && e.Pos.z < 14f && e.Pos.z > -1f
                    && Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(e.Pos), angle)) < 0.3f) return true;
            return false;
        }

        /// <summary>The autopilot's controls for this frame: rotate axis, fire, roll.</summary>
        public static void Drive(out float axis, out bool fire, out bool roll)
        {
            axis = 0f; fire = true; roll = false;
            Game g = Game.I;
            if (g == null || !g.Player.Alive) return;
            float me = g.Player.Angle;
            float target = me;
            float best = float.MaxValue;
            foreach (Enemy e in g.EnemiesView)
            {
                if (e == null || e.Dead) continue;
                float d = Mathf.Abs(Tunnel.Delta(me, Tunnel.AngleOf(e.Pos))) + e.Pos.z * 0.01f;
                if (d < best) { best = d; target = Tunnel.AngleOf(e.Pos); }
            }
            if (g.Boss != null && best == float.MaxValue)
            {
                if (g.Boss is KitBoss kit && kit.Aim(me, out float stand, out bool cross)) { target = stand; roll = cross; }
                else target = me + Mathf.Sin(Time.time * 0.7f) * 2f;
            }
            if (SelfTest.me.rollEvery > 0f && Time.time > SelfTest.me.nextRoll) { SelfTest.me.nextRoll = Time.time + SelfTest.me.rollEvery; roll = true; }
            // Keep out of whatever is coming (RSG-T88): the nearest clear angle, or a roll when that is far.
            const float look = 1.25f;
            if (!SelfTest.me.blind && (Threatened(g, me, look) || Threatened(g, Tunnel.Wrap(me + Mathf.Clamp(Tunnel.Delta(me, target), -0.35f, 0.35f)), look)))
            {
                target = me;
                for (int i = 1; i <= 18 && Threatened(g, target, look); i++)
                {
                    float off = i * Mathf.PI / 18f;
                    if (!Threatened(g, Tunnel.Wrap(me + off), look)) target = Tunnel.Wrap(me + off);
                    else if (!Threatened(g, Tunnel.Wrap(me - off), look)) target = Tunnel.Wrap(me - off);
                }
                if (Mathf.Abs(Tunnel.Delta(me, target)) > 1.4f && g.Player.RollReady01 >= 1f
                    && !Threatened(g, Tunnel.Wrap(me + Mathf.PI), look)) roll = true;
            }
            if (!SelfTest.me.blind)
                foreach (Hazard h in g.HazardsView)
                {
                    // In a corridor, hold the middle of the lane a moment ahead, as a player would.
                    float lane = h == null || h.Dead ? float.NaN : h.LaneAt(me);
                    if (!float.IsNaN(lane) && Mathf.Abs(Tunnel.Delta(me, lane)) < 1.4f) target = lane;
                }
            if (!SelfTest.me.blind)
                foreach (Hazard h in g.HazardsView)
                    if (h is LifeRing ring && !ring.Dead && ring.Guide(me, out float line, out bool now)) { target = line; roll = now; }
            float delta = Tunnel.Delta(me, target);
            axis = Mathf.Clamp(delta * 3f, -1f, 1f);
        }
    }
}
