using System.IO;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// An unattended run for checking a build (RSG-T32): command-line switches start a level with an autopilot
    /// that orbits toward targets, fires, and rolls out of walls; optional invincibility, periodic screenshots and
    /// a timed quit.
    ///   -autoplay N      start at level N (1..6) with the autopilot
    ///   -god             the player can't die
    ///   -shots DIR       a screenshot every -shotEvery seconds (default 5) into DIR
    ///   -quitAfter S     quit after S seconds
    ///   -timeScale X     run faster
    /// </summary>
    public sealed class SelfTest : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static bool God { get; private set; }

        string shotDir;
        float shotEvery = 5f, nextShot, quitAfter = -1f, timeScale = 1f;
        int shotIndex;
        bool started;
        int level;

        public static void Install(GameObject root)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            bool any = false;
            foreach (string a in args) if (a == "-autoplay" || a == "-shots") any = true;
            if (!any) return;
            var t = root.AddComponent<SelfTest>();
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : "";
                switch (args[i])
                {
                    case "-autoplay": Active = true; int.TryParse(next, out t.level); t.level = Mathf.Clamp(t.level, 1, Levels.Count); break;
                    case "-god": God = true; break;
                    case "-shots": t.shotDir = next; break;
                    case "-shotEvery": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.shotEvery); break;
                    case "-quitAfter": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.quitAfter); break;
                    case "-timeScale": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t.timeScale); break;
                }
            }
            if (!string.IsNullOrEmpty(t.shotDir)) Directory.CreateDirectory(t.shotDir);
            Debug.Log($"[StarGyre] self-test: level {t.level} god {God} shots {t.shotDir} quitAfter {t.quitAfter}");
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (Active && !started && now > 1.5f)
            {
                started = true;
                Game.I.StartCampaign(level - 1);
            }
            if (Active && started && Game.I.State == Game.Mode.Playing && !Game.I.Paused && timeScale != 1f && Time.timeScale > 0.5f)
                Time.timeScale = timeScale;
            if (!string.IsNullOrEmpty(shotDir) && now >= nextShot)
            {
                nextShot = now + shotEvery;
                string path = Path.Combine(shotDir, $"shot-{shotIndex++:000}.png");
                ScreenCapture.CaptureScreenshot(path);
            }
            if (quitAfter > 0f && now >= quitAfter)
            {
                Debug.Log($"[StarGyre] self-test done: state {Game.I.State} level {Game.I.LevelIndex + 1} score {Game.I.Score} lives {Game.I.Lives} boss {(Game.I.Boss != null ? Game.I.Boss.Title + " " + Game.I.Boss.Health01.ToString("0.00") : "none")}");
                Application.Quit();
            }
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
            if (g.Boss != null && best == float.MaxValue) target = me + Mathf.Sin(Time.time * 0.7f) * 2f;
            foreach (Hazard h in g.HazardsView)
            {
                if (h is ArcWall w && !w.Dead && w.Z < 14f && w.Z > 0.5f && w.Covers(me)) roll = true;
            }
            float delta = Tunnel.Delta(me, target);
            axis = Mathf.Clamp(delta * 3f, -1f, 1f);
        }
    }
}
