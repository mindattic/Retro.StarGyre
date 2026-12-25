using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace StarGyre
{
    /// <summary>
    /// One kind of enemy attacking on its own (RSG-T249), the kinds registered in Foes:
    ///   -foeView Lancer (or Lancer,Homer or all, or Jammer+Lancer together)   with -god, and -shots DIR -shotEvery 9999 for pictures; then it quits by itself
    ///   -viewEvery S      seconds between pictures (default 0.4)
    ///   -viewFor S        how long to watch each one (default 14)
    ///   -viewFar M        how far off the close camera is (default 9)
    ///   -viewStage N      the stage it is shown in (default 21)
    ///   -viewStill        the ship stays where it is; it swings to and fro otherwise
    ///   -plainParts       as it is on a machine without the licensed parts
    /// Without -shots it is played as usual, over and over. Each picture, DIR/Lancer-00.jpg, is the game's view on the left and a
    /// close one of the enemy on the right.
    /// </summary>
    public sealed class FoeViewer : MonoBehaviour
    {
        const int Wide = 1440, Tall = 720;

        readonly List<string> names = new List<string>();
        string dir = "";
        float every = 0.4f, watch = 14f, far = 9f;
        int stage = 21;
        bool still;
        Camera play, close;
        RenderTexture film;
        Texture2D page;
        Enemy shown;
        Vector3 at;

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
            string which = After("-foeView");
            if (which == "") return;
            var v = new GameObject("FoeViewer").AddComponent<FoeViewer>();
            v.names.AddRange(which == "all" ? Foes.Names : which.Split(','));
            v.every = Mathf.Max(0.05f, F("-viewEvery", v.every)); v.watch = F("-viewFor", v.watch); v.far = F("-viewFar", v.far);
            v.stage = (int)F("-viewStage", v.stage);
            v.still = System.Array.IndexOf(args, "-viewStill") >= 0;
            v.dir = After("-shots");
        }

        IEnumerator Start()
        {
            bool filming = dir != "";
            if (filming) Time.captureDeltaTime = 1f / 30f;       // as fast as it can, every frame the same length
            yield return null;
            yield return new WaitForSeconds(1f);
            if (filming)
            {
                Directory.CreateDirectory(dir);
                film = new RenderTexture(Wide, Tall, 24, RenderTextureFormat.DefaultHDR) { antiAliasing = 4 };
                page = new Texture2D(Wide, Tall, TextureFormat.RGB24, false);
                play = Eye("Play", new Rect(0f, 0f, 0.5f, 1f));
                close = Eye("Close", new Rect(0.5f, 0f, 0.5f, 1f));
                close.fieldOfView = 45f;
            }
            Campaign.Stage s = Campaign.StageAt(stage);
            Theme look = Levels.Get(stage - 1)?.Theme ?? StageKit.ThemeOf(s);
            do
            {
                foreach (string name in names)
                {
                    if (Foes.Of(name.Split('+')[0]) == null) continue;
                    Game.I.StartPlace(new LevelDef { Name = name, Subtitle = "", Theme = look }, stage - 1);
                    yield return View(name);
                    if (Game.I.State != Game.Mode.Playing) yield break;
                }
            } while (!filming);
            Application.Quit();
        }

        Camera Eye(string name, Rect part)
        {
            Camera c = new GameObject(name + " camera").AddComponent<Camera>();
            c.CopyFrom(Juice.I.Cam);
            c.targetTexture = film;
            c.rect = part;
            c.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            return c;
        }

        IEnumerator View(string name)
        {
            Game g = Game.I;
            Coroutine wave = g.StartCoroutine(g.RunWave(new WaveSpec { Pattern = "", Also = name.Replace('+', ' '), TimeLimit = watch, FireEvery = 2.8f, From = EntryFrom.Behind }));
            float next = 0f;
            int taken = 0, pieces = 0;
            for (float t = 0f; t < watch + 2.5f && g.State == Game.Mode.Playing; t += Time.deltaTime)
            {
                if (shown == null || shown.Dead) { shown = null; foreach (Enemy e in g.EnemiesView) if (e != null && !e.Dead) { shown = e; break; } }
                if (shown != null && pieces == 0)
                {
                    pieces = shown.GetComponentsInChildren<MeshRenderer>().Length;
                    Debug.Log($"[StarGyre] foe viewer: {name}, {pieces} pieces");
                }
                if (!still && dir != "" && g.Player.Alive) g.Player.Drift(0.9f * Mathf.Sin(t * 0.8f), Time.deltaTime);
                if (dir != "" && t >= next)
                {
                    next += every;
                    yield return new WaitForEndOfFrame();
                    RenderTexture was = RenderTexture.active;
                    RenderTexture flat = RenderTexture.GetTemporary(Wide, Tall, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(film, flat);
                    RenderTexture.active = flat;
                    page.ReadPixels(new Rect(0, 0, Wide, Tall), 0, 0);
                    RenderTexture.active = was;
                    RenderTexture.ReleaseTemporary(flat);
                    File.WriteAllBytes(Path.Combine(dir, $"{name}-{taken++:00}.jpg"), page.EncodeToJPG(88));
                }
                yield return null;
            }
            g.StopCoroutine(wave);
        }

        void LateUpdate()
        {
            if (play == null) return;
            Transform eye = Juice.I.Cam.transform;
            play.transform.SetPositionAndRotation(eye.position, eye.rotation);
            play.fieldOfView = Juice.I.Cam.fieldOfView;
            if (shown == null) return;
            at = shown.Pos;
            Vector3 side = Quaternion.Euler(0f, 0f, 90f) * new Vector3(at.x, at.y, 0f).normalized;
            close.transform.position = at + (Vector3.back * 0.8f + side * 0.45f - new Vector3(at.x, at.y, 0f).normalized * 0.4f).normalized * far * Mathf.Max(1f, shown.Radius);
            close.transform.rotation = Quaternion.LookRotation(at - close.transform.position, -new Vector3(at.x, at.y, 0f));
        }
    }
}
