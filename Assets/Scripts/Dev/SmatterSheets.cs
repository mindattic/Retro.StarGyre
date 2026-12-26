using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Pictures of every worn thing, to be looked at before any of it goes into the game (RSG-T299):
    ///   -smatterSheets DIR   flies each stage's place, district by district, to see what is there and what of it moves; draws up the
    ///                        review list; photographs each key, and quits
    ///   -sheetStages 38,48   only these stages (what is on the list already is kept)
    ///   -keepList            photograph the list as it is, without adding to it
    /// DIR gets sheet-01.png and so on, six things to a sheet: the original on the left and the worn one on the right, from two
    /// sides, the key under them; index.txt with what was done to each; and approvals.json, with everything new marked as not reviewed.
    /// </summary>
    public sealed class SmatterSheets : MonoBehaviour
    {
        const int Wide = 1920, High = 1080, Across = 3, Down = 2;
        const float Unit = 100f;       // pixels to a metre of the wall they hang on
        const float Flown = 2.6f, Watched = 1.2f;

        string dir;
        bool keep;
        readonly HashSet<int> only = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-smatterSheets");
            if (i < 0 || i + 1 >= args.Length) return;
            var s = new GameObject("SmatterSheets").AddComponent<SmatterSheets>();
            s.dir = args[i + 1];
            Smatter.Watchful = true;        // before the first place is built
            s.keep = System.Array.IndexOf(args, "-keepList") >= 0;
            int k = System.Array.IndexOf(args, "-sheetStages");
            if (k >= 0 && k + 1 < args.Length) foreach (string n in args[k + 1].Split(',')) if (int.TryParse(n, out int stage)) s.only.Add(stage);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            Smatter.On = false;         // nothing worn is shown in the places while they are watched
            yield return null;
            yield return new WaitForSeconds(1f);
            foreach (Campaign.Stage s in Campaign.Stages)
            {
                if (only.Count > 0 && !only.Contains(s.number)) continue;
                Theme look = Levels.Get(s.number - 1)?.Theme ?? StageKit.ThemeOf(s);
                int count = 1;
                for (int d = 0; d < count; d++)
                {
                    District.Asked = d;
                    Game.I.StartPlace(new LevelDef { Name = s.title, Subtitle = "Stage " + s.number, Theme = look }, s.number - 1);
                    Scenic place = Railscape.I.View;
                    if (place == null) break;
                    count = place.Stretches != null ? Mathf.Max(1, place.Stretches.Count) : 1;
                    for (float t = 0f; t < Flown && Game.I.State == Game.Mode.Playing; t += Time.deltaTime) yield return null;
                }
            }
            District.Asked = -1;
            Smatter.Watchful = false;
            if (!keep) Smatter.DrawUp(Watched);
            Debug.Log("[StarGyre] smatter sheets: " + Smatter.Tally());
            yield return Photograph();
            Application.Quit();
        }

        IEnumerator Photograph()
        {
            List<Smatter.Entry> keys = Smatter.Keys();
            var wall = new GameObject("Sheet").transform;
            wall.position = new Vector3(0f, 5000f, 0f);
            var cam = new GameObject("Sheet Camera").AddComponent<Camera>();
            cam.transform.position = wall.position + Vector3.back * 12f;
            cam.orthographic = true;
            cam.orthographicSize = High * 0.5f / Unit;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 24f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.33f, 0.34f, 0.35f);
            var film = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = film;
            var paper = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            Font font = Resources.Load<Font>("Fonts/Rajdhani-SemiBold") ?? Resources.Load<Font>("Fonts/Rajdhani-Bold");
            Material ground = Look.Lit(new Color(0.3f, 0.3f, 0.3f), 0.02f);
            var index = new StringBuilder("key\tsheet\tplace\tverdict\tsupport\ttriangles before\tafter\tcut or added\n");
            int each = Across * Down;
            for (int from = 0, sheet = 1; from < keys.Count; from += each, sheet++)
            {
                foreach (Transform t in wall) Destroy(t.gameObject);
                yield return null;
                for (int i = 0; i < each && from + i < keys.Count; i++)
                {
                    Smatter.Entry e = keys[from + i];
                    Smatter.Pair p = Smatter.Look(e.key);
                    var middle = new Vector3((i % Across - (Across - 1) * 0.5f) * Wide / Unit / Across, ((Down - 1) * 0.5f - i / Across) * High / Unit / Down, 0f);
                    string said = Smatter.Of(e.key) == Smatter.Verdict.None ? "not reviewed" : Smatter.Of(e.key).ToString().ToLowerInvariant();
                    Write(wall, font, middle + new Vector3(0f, -2.42f, -9f), e.key, 0.62f);
                    if (p == null) Write(wall, font, middle + Vector3.back * 9f, "not seen in any place", 0.8f);
                    else
                        for (int k = 0; k < 4; k++)
                            Stand(wall, ground, p, k % 2 == 1, middle + new Vector3((k % 2 - 0.5f) * 3f, 0.25f + (0.5f - k / 2) * 2.4f, 0f), k < 2 ? 35f : 215f);
                    index.Append(e.key).Append('\t').Append(sheet).Append('\t').Append(e.stage).Append(' ').Append(e.place).Append('\t').Append(said).Append('\t').Append(p == null ? "not seen" : p.Support)
                         .Append('\t').Append(p?.TrianglesWas ?? 0).Append('\t').Append(p?.TrianglesNow ?? 0).Append('\t').Append(p?.TrianglesCut ?? 0).Append('\n');
                }
                yield return null;
                yield return new WaitForEndOfFrame();
                RenderTexture was = RenderTexture.active;
                RenderTexture.active = film;
                paper.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
                paper.Apply();
                RenderTexture.active = was;
                File.WriteAllBytes(Path.Combine(dir, string.Format(CultureInfo.InvariantCulture, "sheet-{0:00}.png", sheet)), paper.EncodeToPNG());
            }
            File.WriteAllText(Path.Combine(dir, "index.txt"), index.ToString());
            Smatter.Save(Path.Combine(dir, "approvals.json"));
            Debug.Log($"[StarGyre] smatter sheets: {keys.Count} keys in {dir}");
        }

        /// <summary>One of them on its bit of ground, the way up it stands in the game, brought to the size of its square.</summary>
        static void Stand(Transform wall, Material ground, Smatter.Pair p, bool worn, Vector3 at, float turn)
        {
            if (worn && p.Worn == null) return;
            var root = new GameObject("Stand").transform;
            root.SetParent(wall, false);
            root.SetLocalPositionAndRotation(at, Quaternion.Euler(-18f, 0f, 0f) * Quaternion.Euler(0f, turn, 0f));
            Quaternion up = Quaternion.FromToRotation(p.Up, Vector3.up);
            Vector3 size = Vector3.Scale(p.Whole, p.Size), stood = up * size;
            stood = new Vector3(Mathf.Abs(stood.x), Mathf.Abs(stood.y), Mathf.Abs(stood.z));
            float fit = 2f / Mathf.Max(stood.magnitude, 0.01f);
            Hang(worn ? p.Worn : p.Original, p.Material);
            foreach (var (was, now, of) in p.More) Hang(worn ? now : was, of);
            MeshKit.Child(root, "Ground", MeshKit.Box(Vector3.one), ground, new Vector3(0f, -stood.y * fit * 0.5f - 0.03f, 0f), Vector3.zero).transform.localScale = new Vector3(stood.x * fit + 0.5f, 0.05f, stood.z * fit + 0.5f);

            void Hang(Mesh m, Material of)
            {
                Transform t = MeshKit.Child(root, "Thing", m, of, Vector3.zero, Vector3.zero).transform;
                t.localRotation = up;
                t.localScale = p.Size * fit;
                t.localPosition = up * Vector3.Scale(p.Middle, p.Size) * -fit;
                // The pattern is laid on by the metre: brought down in the same measure.
                if (!of.HasProperty("_Tile")) return;
                var block = new MaterialPropertyBlock();
                block.SetFloat("_Tile", of.GetFloat("_Tile") * fit);
                t.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            }
        }

        static void Write(Transform wall, Font font, Vector3 at, string text, float size)
        {
            var t = new GameObject("Words").AddComponent<TextMesh>();
            t.transform.SetParent(wall, false);
            t.transform.localPosition = at;
            t.font = font;
            t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            t.fontSize = 40;
            t.characterSize = 0.06f * size;
            t.anchor = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.text = text.Length > 58 ? text.Insert(text.IndexOf('.') + 1, "\n") : text;
        }
    }
}
