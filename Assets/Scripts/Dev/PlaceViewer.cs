using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A stage's place by itself, with no waves, walls or boss, whether the stage is built or not (RSG-T223):
    ///   -placeView 45 (or 45,51 or all)   fly each in turn, then quit; nothing can kill you
    ///   -viewFor S        how long to fly each one (default 24)
    ///   -district 2       start in this one of its districts, counted from 1 (RSG-T252)
    ///   -districts S      fly on through every district from there, S seconds in each once its gate has gone by
    ///   -shots DIR        pictures of it: DIR/045-00.png and so on
    ///   -shotEvery S      seconds between them (default 3)
    ///   -timeScale X      run faster
    ///   -seams            log what flickers: see <see cref="SeamCheck"/>
    /// The ship is carried twice round the ring, and the log says "place 45: ring clear" or what it touched. After that it is
    /// yours to fly for as long as -viewFor has left. Pause works; going back to the title ends it.
    /// </summary>
    public sealed class PlaceViewer : MonoBehaviour
    {
        const float Carry = 20f, Turns = 2f;

        readonly List<int> stages = new List<int>();
        string dir = "";
        float every = 3f, watch = 24f, scale = 1f, each;
        int first;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string After(string flag)
            {
                int i = System.Array.IndexOf(args, flag);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
            }
            float F(string flag, float was) => float.TryParse(After(flag), NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : was;
            string which = After("-placeView");
            if (which == "") return;
            var v = new GameObject("PlaceViewer").AddComponent<PlaceViewer>();
            if (which == "all") foreach (Campaign.Stage s in Campaign.Stages) v.stages.Add(s.number);
            else foreach (string s in which.Split(',')) if (int.TryParse(s, out int n)) v.stages.Add(n);
            v.every = Mathf.Max(0.1f, F("-shotEvery", v.every)); v.watch = F("-viewFor", v.watch); v.scale = F("-timeScale", v.scale);
            v.dir = After("-shots");
            v.first = Mathf.Max(0, (int)F("-district", 1f) - 1); v.each = F("-districts", 0f);
        }

        IEnumerator Start()
        {
            yield return null;
            yield return new WaitForSeconds(1f);
            if (dir != "") Directory.CreateDirectory(dir);
            foreach (int n in stages)
            {
                yield return View(n);
                if (Game.I.State != Game.Mode.Playing) break;
            }
            Application.Quit();
        }

        IEnumerator View(int stage)
        {
            Campaign.Stage s = Campaign.StageAt(stage);
            if (s == null) { Debug.LogWarning("[StarGyre] place viewer: there is no stage " + stage); yield break; }
            Theme look = Levels.Get(stage - 1)?.Theme ?? StageKit.ThemeOf(s);
            string shown = look.Scenery.ToString();
            string meant = shown == s.scenery ? "" : " (the script says " + s.scenery + ")";
            Debug.Log($"[StarGyre] place {stage}: {s.title}, {shown}{meant}");
            District.Asked = first;
            Game.I.StartPlace(new LevelDef { Name = s.title, Subtitle = "Stage " + stage, Theme = look }, stage - 1);
            var touched = new SortedSet<string>();
            Scenic place = Railscape.I.View;
            int count = place != null && place.Stretches != null ? place.Stretches.Count : 1;
            bool through = each > 0f && count > 1;
            float flown = 0f, carried = 0f, next = 0f, stayed = 0f, round = through ? float.MaxValue : Mathf.Min(Carry, watch * 0.8f), turning = Turns * Tunnel.TwoPi / Mathf.Min(Carry, round);
            if (count > 1) Debug.Log($"[StarGyre] place {stage}: district {place.Here.Name}, of {count}");
            int taken = 0;
            while (through || flown < watch)
            {
                yield return null;
                Game g = Game.I;
                if (g.State != Game.Mode.Playing) break;
                if (g.Paused) continue;
                if (Time.timeScale > 0.5f) Time.timeScale = scale;
                float dt = Time.deltaTime;
                flown += dt;
                if (through && !place.AtGate && (stayed += dt) >= each)
                {
                    stayed = 0f;
                    if (++District.Asked >= count) break;
                }
                if (flown >= next && dir != "")
                {
                    next += every;
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{stage:000}-{taken++:00}.png"));
                }
                if (g.Player.Shielded) continue;        // just launched: nothing is tested yet
                if (Solid.Touched != null) touched.Add(count > 1 ? $"{Solid.Touched} ({place.Here.Name}{(place.AtGate ? ", at the gate" : "")})" : Solid.Touched);
                if (carried >= round) continue;
                g.Player.Drift(turning, Mathf.Min(dt, round - carried));
                carried += dt;
            }
            District.Asked = -1;
            if (!through && carried < round) Debug.LogWarning($"[StarGyre] place {stage}: left before the ring was flown");
            Debug.Log($"[StarGyre] place {stage}: {(touched.Count == 0 ? "ring clear" : "touches " + string.Join(", ", touched))}");
        }
    }
}
