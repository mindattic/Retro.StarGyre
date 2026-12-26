using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace StarGyre
{
    /// <summary>
    /// A boss close up, without its stage, put through what it can do and photographed on the way (RSG-T196):
    ///   -bossView 8 (or 2,4,8 or all)   with -shots DIR -shotEvery 9999 -god, then it quits by itself
    ///   -viewEvery S      seconds between pictures of its attack (default 0.4)
    ///   -viewFor S        how long to watch it attack (default 8)
    ///   -viewTurn D       degrees to swing the camera from side to side (default 24; 0 stays in front)
    ///   -viewFar M        how far off the camera is (default 25)
    ///   -plainParts       as it is on a machine without the licensed parts
    /// Pictures are DIR/008-1-idle-00.jpg and so on: idle, attack, hit, half, death. It works on every boss, old or new; only
    /// the kit's can be held still for the idle.
    /// </summary>
    public sealed class BossViewer : MonoBehaviour
    {
        const int Wide = 960, Tall = 720, Hidden = 30;
        const float Step = 1f / 30f;

        readonly List<int> stages = new List<int>();
        string dir = "";
        float every = 0.4f, watch = 8f, turn = 24f, far = 25f, clock;
        Camera cam;
        RenderTexture film;
        Texture2D page;
        Boss boss;
        int stage, taken;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-bossView");
            if (at < 0 || at + 1 >= args.Length) return;
            var v = new GameObject("BossViewer").AddComponent<BossViewer>();
            foreach (string s in args[at + 1].Split(',')) if (int.TryParse(s, out int n)) v.stages.Add(n);
            if (args[at + 1] == "all") for (int n = 1; n <= 100; n++) if (BossCatalog.For(n) != null) v.stages.Add(n);
            float F(string flag, float was)
            {
                int i = System.Array.IndexOf(args, flag);
                return i >= 0 && i + 1 < args.Length && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : was;
            }
            v.every = F("-viewEvery", v.every); v.watch = F("-viewFor", v.watch); v.turn = F("-viewTurn", v.turn); v.far = F("-viewFar", v.far);
            int d = System.Array.IndexOf(args, "-shots");
            v.dir = d >= 0 && d + 1 < args.Length ? args[d + 1] : "";
        }

        IEnumerator Start()
        {
            Time.captureDeltaTime = Step;       // as fast as it can, every frame the same length
            yield return null;
            yield return new WaitForSeconds(1f);
            if (dir != "") Directory.CreateDirectory(dir);
            film = new RenderTexture(Wide, Tall, 24, RenderTextureFormat.DefaultHDR) { antiAliasing = 4 };
            page = new Texture2D(Wide, Tall, TextureFormat.RGB24, false);
            cam = new GameObject("Viewer camera").AddComponent<Camera>();
            cam.CopyFrom(Juice.I.Cam);
            cam.targetTexture = film;
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.075f, 0.085f, 0.11f);
            cam.cullingMask &= ~(1 << Hidden);
            var extra = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            extra.renderPostProcessing = true;
            foreach (int n in stages) { stage = n; yield return View(); }
            Application.Quit();
        }

        IEnumerator View()
        {
            Campaign.Stage s = Campaign.StageAt(stage);
            System.Func<Boss> make = BossCatalog.For(stage);
            if (s == null || make == null) { Debug.LogWarning("[StarGyre] viewer: no boss at stage " + stage); yield break; }
            KitBoss.Held = true;
            boss = null;
            clock = 0f;
            Game.I.StartBossFight(new LevelDef { Name = s.title, Subtitle = "", Theme = Levels.Get(stage - 1)?.Theme ?? StageKit.ThemeOf(s) }, stage - 1, make);
            for (float t = 0f; t < 20f && (Game.I.Boss == null || Game.I.Boss.State == Boss.St.Intro); t += Step) yield return null;
            boss = Game.I.Boss;
            if (boss == null) { Debug.LogWarning("[StarGyre] viewer: stage " + stage + " never started"); yield break; }
            Debug.Log($"[StarGyre] viewer: stage {stage} {boss.Title}, {boss.GetType().Name}, {boss.GetComponentsInChildren<MeshRenderer>().Length} pieces");
            HideStage();
            yield return Wait(1f);
            yield return Film("1-idle", 1.8f, 0.45f);
            KitBoss.Held = false;
            yield return Film("2-attack", watch, every);
            boss.BringTo(boss.Health01 - 0.12f);
            yield return Film("3-hit", 0.55f, 0.09f);
            boss.BringTo(0.47f);
            yield return Film("4-half", 5f, Mathf.Max(0.4f, every));
            boss.BringTo(0f);
            if (boss is KitBoss k && k.HasSecond)      // it isn't over (RSG-T313)
            {
                yield return Film("5-change", 1f, 0.33f);
                for (int i = 0; i < 12 && k.Turning; i++) yield return Film("5-change" + (char)('b' + i), 1f, 0.33f);
                yield return Film("6-second", watch * 1.5f, every);
                boss.BringTo(0.47f);
                yield return Film("7-late", 5f, Mathf.Max(0.4f, every));
                boss.BringTo(0f);
            }
            yield return Film("9-death", 5.5f, 0.33f);
        }

        IEnumerator Wait(float seconds) { for (float t = 0f; t < seconds; t += Step) yield return null; }

        /// <summary>A picture every gap seconds; stops early if the boss is gone.</summary>
        IEnumerator Film(string name, float seconds, float gap)
        {
            float next = 0f;
            taken = 0;
            for (float t = 0f; t < seconds; t += Step)
            {
                if (t >= next && dir != "")
                {
                    next += gap;
                    yield return new WaitForEndOfFrame();
                    RenderTexture was = RenderTexture.active;
                    RenderTexture flat = RenderTexture.GetTemporary(Wide, Tall, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(film, flat);
                    RenderTexture.active = flat;
                    page.ReadPixels(new Rect(0, 0, Wide, Tall), 0, 0);
                    RenderTexture.active = was;
                    RenderTexture.ReleaseTemporary(flat);
                    File.WriteAllBytes(Path.Combine(dir, $"{stage:000}-{name}-{taken++:00}.jpg"), page.EncodeToJPG(90));
                }
                yield return null;
                if (boss == null) yield break;
            }
        }

        /// <summary>The scenery, the sky and the player's ship still run, but this camera doesn't see them.</summary>
        void HideStage()
        {
            foreach (Transform t in Game.I.transform)
                if (t.name != "Boss" && t.name != "Hazards" && t.name != "Shots" && t.name != "Enemies" && t.GetComponentInChildren<Vfx>() == null && t.GetComponentInChildren<Breakup>() == null)
                    foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true))
                        if (t.name == "Backdrop" || r.GetComponentInParent<PlayerShip>() != null || r.bounds.size.magnitude > 150f) r.gameObject.layer = Hidden;
        }

        void LateUpdate()
        {
            if (cam == null || boss == null) return;
            if (Time.frameCount % 15 == 0) HideStage();
            clock += Time.deltaTime;
            float yaw = Mathf.Sin(clock * 0.55f) * turn, pitch = 7f + 4f * Mathf.Sin(clock * 0.37f);
            if (turn == 0f) pitch = 3f;
            Vector3 at = boss.transform.position;
            at.x *= 0.7f; at.y *= 0.7f;
            Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.SetPositionAndRotation(at + q * Vector3.back * far, q);
        }
    }
}
