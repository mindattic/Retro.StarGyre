using UnityEngine;

namespace StarGyre
{
    /// <summary>Shared IMGUI helpers: a 720-high virtual canvas, scaled fonts and generated circle textures.</summary>
    public static class Ui
    {
        public const float RefHeight = 720f;
        public static float Scale => Screen.height / RefHeight;
        public static float Width => Screen.width / Scale;
        public static float Height => RefHeight;

        static Texture2D disc, ring;
        static GUIStyle label, button;
        static Font title, body;
        const int TitleSize = 40;        // text this big or bigger is set in the display face

        // Both faces are open licensed (SIL OFL); their licences ship beside them in Resources/Fonts.
        static Font TitleFont => title != null ? title : (title = Resources.Load<Font>("Fonts/Audiowide-Regular"));
        static Font BodyFont => body != null ? body : (body = Resources.Load<Font>("Fonts/Rajdhani-Bold"));

        public static void Begin(int depth)
        {
            GUI.depth = depth;
            float s = Scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
        }

        public static Texture2D Disc => disc != null ? disc : (disc = MakeCircle(128, 0f));
        public static Texture2D Ring => ring != null ? ring : (ring = MakeCircle(128, 0.84f));

        static Texture2D MakeCircle(int size, float innerFrac)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float r = size * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01((1f - d) * size * 0.5f);
                if (innerFrac > 0f) a *= Mathf.Clamp01((d - innerFrac) * size * 0.5f);
                px[y * size + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        public static GUIStyle Label(int size, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            if (label == null) label = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            bool big = size >= TitleSize;
            label.font = big ? TitleFont : BodyFont;
            label.fontSize = big ? Mathf.RoundToInt(size * 0.92f) : Mathf.RoundToInt(size * 1.18f);   // Rajdhani runs small
            label.alignment = anchor;
            label.fontStyle = FontStyle.Normal;      // the faces carry their own weight
            label.normal.textColor = Color.white;
            return label;
        }

        /// <summary>Text with a soft dark shadow so it reads over the bright tunnel.</summary>
        public static void Text(Rect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            GUIStyle st = Label(size, anchor, style);
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.75f * color.a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, st);
            GUI.color = color;
            GUI.Label(r, text, st);
            GUI.color = old;
        }

        public static bool Button(Rect r, string text, int size = 26, bool highlight = false)
        {
            if (button == null)
            {
                button = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
                var bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0.06f, 0.12f, 0.2f, 0.85f)); bg.Apply();
                var hv = new Texture2D(1, 1); hv.SetPixel(0, 0, new Color(0.1f, 0.3f, 0.45f, 0.95f)); hv.Apply();
                button.normal.background = bg;
                button.hover.background = hv;
                button.active.background = hv;
                button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
            }
            button.font = BodyFont;
            button.fontStyle = FontStyle.Normal;
            button.fontSize = Mathf.RoundToInt(size * 1.15f);
            Color old = GUI.color;
            if (highlight) GUI.color = new Color(0.6f, 1f, 1f);
            bool hit = GUI.Button(r, text, button);
            GUI.color = old;
            if (hit) AudioHub.I.Play(Sfx.Select, 0.5f);
            return hit;
        }

        public static void Bar(Rect r, float fill, Color color)
        {
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(fill), r.height - 4), Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Fill(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>A bar in cells: full ones lit, the one being filled growing, the rest dark.</summary>
        public static void Cells(Rect r, float fill, int count, Color color, Color frame)
        {
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), frame);
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0.02f, 0.03f, 0.07f, 0.95f));
            float gap = 3f, w = (r.width - gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                Rect c = new Rect(r.x + i * (w + gap), r.y, w, r.height);
                Fill(c, new Color(color.r, color.g, color.b, 0.13f));
                float k = Mathf.Clamp01(fill * count - i);
                if (k > 0f) Fill(new Rect(c.x, c.y, c.width * k, c.height), k >= 1f ? color : new Color(color.r, color.g, color.b, color.a * 0.65f));
            }
        }

        public static void Circle(Vector2 centre, float radius, Color color, bool filled = true)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(centre.x - radius, centre.y - radius, radius * 2, radius * 2), filled ? Disc : Ring);
            GUI.color = old;
        }
    }
}
