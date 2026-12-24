using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Shared IMGUI helpers: a 720-high virtual canvas and one quiet style (RSG-T182): a single family in four weights,
    /// white on dark, one accent, hairlines instead of boxes.
    /// </summary>
    public static class Ui
    {
        public const float RefHeight = 720f;
        public static float Scale => Screen.height / RefHeight;
        public static float Width => Screen.width / Scale;
        public static float Height => RefHeight;

        public static readonly Color Accent = new Color(0.45f, 0.93f, 1f), White = new Color(0.96f, 0.98f, 1f);
        public static readonly Color Dim = new Color(0.8f, 0.87f, 0.95f, 0.72f), Faint = new Color(0.8f, 0.87f, 0.95f, 0.36f), Line = new Color(0.8f, 0.9f, 1f, 0.16f);

        static Texture2D disc, ring, fade;
        static GUIStyle label, button;
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        const int TitleSize = 40;        // text this big or bigger is set in the light weight

        // Open licensed (SIL OFL); the licence ships beside it in Resources/Fonts.
        static Font Face(string weight)
        {
            if (!fonts.TryGetValue(weight, out Font f) || f == null) fonts[weight] = f = Resources.Load<Font>("Fonts/Rajdhani-" + weight);
            return f;
        }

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

        /// <summary>Darkness from the left edge of a rect, easing to nothing at its right (or the other way about).</summary>
        public static void Shade(Rect r, Color color, bool fromRight = false)
        {
            if (fade == null)
            {
                fade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int i = 0; i < 128; i++) fade.SetPixel(i, 0, new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, i / 127f)));
                fade.Apply();
            }
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(r, fade, fromRight ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f));
            GUI.color = old;
        }

        public static GUIStyle Label(int size, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            if (label == null) label = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true, padding = new RectOffset(), margin = new RectOffset() };
            label.font = Face(size >= TitleSize ? "Light" : style == FontStyle.Normal ? "Medium" : "SemiBold");
            label.fontSize = Mathf.RoundToInt(size * 1.18f);   // Rajdhani runs small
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
            GUI.color = new Color(0, 0, 0, 0.6f * color.a);
            GUI.Label(new Rect(r.x + 1f, r.y + 1.5f, r.width, r.height), text, st);
            GUI.color = color;
            GUI.Label(r, text, st);
            GUI.color = old;
        }

        /// <summary>Text set letter by letter with air between, for headings; returns its width. align 0 left, 0.5 centred, 1 right.</summary>
        public static float Spaced(float x, float y, string text, int size, Color color, float gap, float align = 0f)
        {
            GUIStyle st = Label(size, TextAnchor.UpperLeft, FontStyle.Normal);
            st.wordWrap = false;
            float width = -gap;
            foreach (char c in text) width += Advance(st, c) + gap;
            x -= width * align;
            Color old = GUI.color;
            foreach (char c in text)
            {
                string s = One(c);
                float w = Advance(st, c);
                var at = new Rect(x, y, w + 20f, size * 1.6f);
                GUI.color = new Color(0f, 0f, 0f, 0.5f * color.a);
                GUI.Label(new Rect(at.x + 1f, at.y + 1.5f, at.width, at.height), s, st);
                GUI.color = color;
                GUI.Label(at, s, st);
                x += w + gap;
            }
            GUI.color = old;
            st.wordWrap = true;
            return width;
        }

        static readonly string[] ones = new string[256];
        static string One(char c) => c < 256 ? ones[c] ??= c.ToString() : c.ToString();
        static readonly GUIContent measure = new GUIContent();
        static float Advance(GUIStyle st, char c)
        {
            if (c == ' ') return st.fontSize * 0.3f;
            measure.text = One(c);
            return st.CalcSize(measure).x;
        }

        public static float TextHeight(string text, int size, float width, FontStyle style = FontStyle.Normal)
        {
            measure.text = text;
            return Label(size, TextAnchor.UpperLeft, style).CalcHeight(measure, width);
        }

        public static bool Button(Rect r, string text, int size = 26, bool highlight = false)
        {
            if (button == null)
            {
                button = new GUIStyle(GUI.skin.button);
                var bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0.05f, 0.08f, 0.12f, 0.8f)); bg.Apply();
                var hv = new Texture2D(1, 1); hv.SetPixel(0, 0, new Color(0.12f, 0.2f, 0.28f, 0.95f)); hv.Apply();
                button.normal.background = bg;
                button.hover.background = hv;
                button.active.background = hv;
                button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
            }
            button.font = Face("SemiBold");
            button.fontStyle = FontStyle.Normal;
            button.fontSize = Mathf.RoundToInt(size * 1.1f);
            Color old = GUI.color;
            if (highlight) GUI.color = new Color(0.7f, 0.95f, 1f);
            bool hit = GUI.Button(r, text, button);
            GUI.color = old;
            if (hit) AudioHub.I.Play(Sfx.Select, 0.5f);
            return hit;
        }

        /// <summary>A hairline track with its filled part drawn over it.</summary>
        public static void Bar(Rect r, float fill, Color color)
        {
            Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0f, 0f, 0f, 0.4f));
            Fill(r, new Color(1f, 1f, 1f, 0.14f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), color);
        }

        public static void Fill(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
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
