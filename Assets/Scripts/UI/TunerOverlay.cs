using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The live tuner (RSG-T10): shows the accelerometer's sudden-motion reading as a graph against the flick
    /// threshold, counts flicks, and lets every feel number be nudged with big +/- buttons that work with a
    /// thumb. Changes save at once. Open it from the title, from pause, with F1, Select, or a three-finger tap.
    /// </summary>
    public sealed class TunerOverlay : MonoBehaviour
    {
        public static bool Visible { get; private set; }
        static bool hadCapture;

        public static void Toggle()
        {
            Visible = !Visible;
            GameInput input = GameInput.I;
            // Opened mid-run (F1, Select, three fingers) it covers the screen and takes the touches, so pause first.
            Game g = Game.I;
            if (Visible && g != null && g.State == Game.Mode.Playing && !g.Paused) g.SetPaused(true);
            if (Visible) { hadCapture = input.UiCapturesTouch; input.UiCapturesTouch = true; }
            else input.UiCapturesTouch = hadCapture;
        }

        void OnGUI()
        {
            if (!Visible) return;
            Ui.Begin(-10);
            float w = Ui.Width, h = Ui.RefHeight;
            float pw = Mathf.Min(760, w - 40), x = (w - pw) * 0.5f, y = 20;
            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.92f);
            GUI.DrawTexture(new Rect(x, y, pw, h - 40), Texture2D.whiteTexture);
            GUI.color = Color.white;

            FlickDetector f = GameInput.I.Flick;
            TuningData t = Tuning.D;
            Ui.Text(new Rect(x + 20, y + 10, pw - 40, 34), "FLICK TUNER", 28, new Color(0.45f, 1f, 0.95f), TextAnchor.MiddleLeft);
            string status = f.Available
                ? $"sudden motion {f.Magnitude:0.00} g   peak {f.Peak:0.00} g   flicks {f.Count}   last roll: {GameInput.I.LastRollSource}"
                : "No accelerometer on this device - flick rolls only work on a phone. Other controls still tune here.";
            Ui.Text(new Rect(x + 20, y + 44, pw - 40, 26), status, 15, f.Available ? Color.white : new Color(1f, 0.8f, 0.5f), TextAnchor.MiddleLeft, FontStyle.Normal);

            // Graph: the reading over the last few seconds against the threshold line.
            Rect gr = new Rect(x + 20, y + 74, pw - 40, 110);
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(gr, Texture2D.whiteTexture);
            float maxG = Mathf.Max(2.5f, t.flickThreshold * 1.6f);
            float bw = gr.width / FlickDetector.HistoryLength;
            for (int i = 0; i < FlickDetector.HistoryLength; i++)
            {
                float v = f.History[(f.HistoryHead + i) % FlickDetector.HistoryLength];
                float bh = Mathf.Clamp01(v / maxG) * gr.height;
                GUI.color = v >= t.flickThreshold ? new Color(1f, 0.85f, 0.3f) : new Color(0.3f, 0.8f, 1f, 0.8f);
                GUI.DrawTexture(new Rect(gr.x + i * bw, gr.yMax - bh, Mathf.Max(1f, bw - 0.5f), bh), Texture2D.whiteTexture);
            }
            float ty = gr.yMax - t.flickThreshold / maxG * gr.height;
            GUI.color = new Color(1f, 0.3f, 0.3f, 0.9f);
            GUI.DrawTexture(new Rect(gr.x, ty, gr.width, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float ry = gr.yMax + 12;
            bool changed = false;
            float rowH = 44;
            float col = (pw - 60) * 0.5f;
            float cx1 = x + 20, cx2 = x + 40 + col;
            int row = 0;
            void Row(float cx, string label, ref float value, float step, float min, float max, string fmt)
            {
                float yy = ry + (row / 2) * (rowH + 6);
                Ui.Text(new Rect(cx, yy, col * 0.52f, rowH), label, 15, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
                if (Ui.Button(new Rect(cx + col * 0.52f, yy, rowH, rowH), "-", 24)) { value = Mathf.Max(min, value - step); changed = true; }
                Ui.Text(new Rect(cx + col * 0.52f + rowH, yy, col * 0.48f - rowH * 2, rowH), value.ToString(fmt), 18, new Color(0.45f, 1f, 0.95f));
                if (Ui.Button(new Rect(cx + col - rowH, yy, rowH, rowH), "+", 24)) { value = Mathf.Min(max, value + step); changed = true; }
                row++;
            }

            Row(cx1, "Flick threshold (g)", ref t.flickThreshold, 0.05f, 0.3f, 4f, "0.00");
            Row(cx2, "Flick cooldown (s)", ref t.flickCooldown, 0.05f, 0.1f, 1.5f, "0.00");
            Row(cx1, "Gravity settle (s)", ref t.flickGravityTime, 0.02f, 0.05f, 1f, "0.00");
            Row(cx2, "Slide sensitivity", ref t.slideSensitivity, 0.5f, 1f, 20f, "0.0");
            Row(cx1, "Orbit speed", ref t.orbitSpeed, 0.2f, 1.5f, 10f, "0.0");
            Row(cx2, "Roll cooldown (s)", ref t.rollCooldown, 0.05f, 0.1f, 2.5f, "0.00");
            Row(cx1, "Roll time (s)", ref t.rollDuration, 0.02f, 0.12f, 0.8f, "0.00");
            Row(cx2, "Fire interval (s)", ref t.fireInterval, 0.01f, 0.04f, 0.4f, "0.00");
            Row(cx1, "Screen shake", ref t.shakeScale, 0.1f, 0f, 2f, "0.0");
            if (Ui.Button(new Rect(cx2, ry + (row / 2) * (rowH + 6), col, rowH), "VSync: " + (t.vsync ? "ON" : "OFF"), 17, t.vsync)) { t.vsync = !t.vsync; Tuning.ApplyVSync(); changed = true; }

            float by = ry + ((row + 1) / 2) * (rowH + 6) + 6;
            string[] axes = { "Any direction", "Screen plane", "Toward / away" };
            if (Ui.Button(new Rect(cx1, by, col, rowH), "Flick axis: " + axes[Mathf.Clamp(t.flickAxis, 0, 2)], 17)) { t.flickAxis = (t.flickAxis + 1) % 3; changed = true; }
            if (Ui.Button(new Rect(cx2, by, col, rowH), "Flick roll: " + (t.flickEnabled ? "ON" : "OFF"), 17, t.flickEnabled)) { t.flickEnabled = !t.flickEnabled; changed = true; }
            by += rowH + 10;
            if (Ui.Button(new Rect(cx1, by, col, rowH), "Reset to defaults", 17)) { Tuning.ResetDefaults(); }
            if (Ui.Button(new Rect(cx2, by, col, rowH), "Close", 20, true)) Toggle();

            if (changed) Tuning.Save();
        }
    }
}
