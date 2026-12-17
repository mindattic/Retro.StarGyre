using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Every screen (RSG-T27): title with level select and the controls for each medium, the in-play HUD (score,
    /// lives, gun level, roll readiness, boss health), banners, score pop-ups, the on-screen fire and roll buttons
    /// on touch screens, pause, game over and victory.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly Color Cyan = new Color(0.45f, 1f, 0.95f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.7f);

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null) return;
            Ui.Begin(0);
            float w = Ui.Width, h = Ui.Height;

            switch (g.State)
            {
                case Game.Mode.Title: Title(g, w, h); break;
                case Game.Mode.Playing:
                    Play(g, w, h);
                    if (g.Paused && !TunerOverlay.Visible) Pause(g, w, h);
                    break;
                case Game.Mode.GameOver:
                case Game.Mode.Victory:
                    Play(g, w, h);
                    Ui.Text(new Rect(0, h * 0.62f, w, 40), GameInput.I.TouchUi ? "Tap to continue" : "Press Enter / A to continue", 24, Dim);
                    break;
            }
            Banner(g, w, h);
        }

        void Title(Game g, float w, float h)
        {
            float pulse = 0.85f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.15f;
            Ui.Text(new Rect(0, h * 0.1f, w, 110), "STARGYRE", 96, new Color(Cyan.r, Cyan.g, Cyan.b, pulse));
            Ui.Text(new Rect(0, h * 0.1f + 100, w, 36), "orbit the ring  -  fire into the tunnel  -  roll across it", 22, Dim, TextAnchor.MiddleCenter, FontStyle.Normal);
            Ui.Text(new Rect(0, h * 0.1f + 136, w, 30), "HI " + g.HiScore.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 22, Look.Gold);

            float bw = 300, bh = 56, x = (w - bw) * 0.5f, y = h * 0.44f;
            if (Ui.Button(new Rect(x, y, bw, bh), "START", 30, true)) g.StartCampaign(0);
            if (Ui.Button(new Rect(x, y + bh + 10, bw * 0.48f, bh * 0.8f), "SECTOR 2", 20)) g.StartCampaign(1);
            if (Ui.Button(new Rect(x + bw * 0.52f, y + bh + 10, bw * 0.48f, bh * 0.8f), "SECTOR 3", 20)) g.StartCampaign(2);
            // The rail sectors (RSG-T52 onward): a row of numbered buttons under the first two.
            float ry = y + bh * 1.8f + 20, rw = bw / (Levels.Count - 3) * 0.88f;
            for (int i = 0; i < Levels.Count - 3; i++)
                if (Ui.Button(new Rect(x + i * (bw - rw) / (Levels.Count - 4), ry, rw, bh * 0.75f), (4 + i).ToString(), 20)) g.StartCampaign(3 + i);
            if (Ui.Button(new Rect(x, ry + bh * 0.75f + 10, bw, bh * 0.75f), "FLICK TUNER", 20)) TunerOverlay.Toggle();

            string controls =
                "<b>PHONE</b>  hold the left or right side to orbit  ·  swipe across the ring to barrel roll  ·  the gun fires by itself\n" +
                "<b>CONTROLLER</b>  stick / d-pad to orbit  ·  RT fire  ·  LT barrel roll        " +
                "<b>KEYBOARD</b>  A / D orbit  ·  Enter fire  ·  Space barrel roll";
            Ui.Text(new Rect(30, h - 110, w - 60, 90), controls, 17, Dim, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        void Play(Game g, float w, float h)
        {
            PlayerShip p = g.Player;
            Ui.Text(new Rect(24, 12, 400, 46), g.Score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 32, Color.white, TextAnchor.UpperLeft);
            if (g.Level != null)
                Ui.Text(new Rect(24, 50, 400, 24), g.InBonus ? "BONUS RUN" : g.Level.Subtitle.ToUpper() + "  " + g.Level.Name, 16, Dim, TextAnchor.UpperLeft);
            Ui.Text(new Rect(0, 14, w, 30), "HI " + g.HiScore.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 20, Look.Gold, TextAnchor.UpperCenter);

            // Lives as little ship marks, gun level as pips.
            float rx = w - 24;
            for (int i = 0; i < Mathf.Min(g.Lives, 8); i++) Ui.Circle(new Vector2(rx - 14 - i * 26, 28), 9, Cyan);
            for (int i = 0; i < 3; i++) Ui.Circle(new Vector2(rx - 10 - i * 20, 56), 6, i < p.Power ? Look.Gold : new Color(1, 1, 1, 0.2f));
            // The gun's name beside its pips (RSG-T68).
            Ui.Text(new Rect(rx - 220, 46, 150, 22), p.WeaponName, 14, p.Power >= 3 ? new Color(0.55f, 0.8f, 1f) : p.Power == 2 ? new Color(0.45f, 1f, 0.55f) : Dim, TextAnchor.MiddleRight);

            // Roll readiness.
            float ready = p.Rolling ? 0f : p.RollReady01;
            Ui.Bar(new Rect(24, 78, 140, 12), ready, ready >= 1f ? Cyan : new Color(0.4f, 0.6f, 0.7f));
            Ui.Text(new Rect(170, 72, 120, 24), ready >= 1f ? "ROLL READY" : "ROLL", 13, ready >= 1f ? Cyan : Dim, TextAnchor.MiddleLeft);

            // Boss health.
            Boss b = g.Boss;
            if (b != null && b.State != Boss.St.Done)
            {
                float bw = Mathf.Min(560, w * 0.5f);
                Ui.Text(new Rect((w - bw) * 0.5f, 44, bw, 24), b.Title + (b.CoreOpen ? "  -  CORE EXPOSED" : ""), 16, b.CoreOpen ? Look.Danger : Dim);
                Ui.Bar(new Rect((w - bw) * 0.5f, 68, bw, 14), b.Health01, b.CoreOpen ? Look.Danger : new Color(1f, 0.6f, 0.25f));
            }

            // Score pop-ups.
            Camera cam = Juice.I.Cam;
            float s = Ui.Scale;
            foreach (var pop in g.Popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(pop.pos);
                if (sp.z <= 0f) continue;
                float y = (Screen.height - sp.y) / s - (0.8f - pop.life) * 40f;
                Ui.Text(new Rect(sp.x / s - 60, y - 14, 120, 28), pop.text, 16, new Color(1f, 0.95f, 0.7f, Mathf.Clamp01(pop.life * 2f)));
            }

            if (GameInput.I.TouchUi && g.State == Game.Mode.Playing && !g.Paused) TouchControls(p, w, h, s);
        }

        void TouchControls(PlayerShip p, float w, float h, float s)
        {
            // Phone controls (RSG-T53): the halves steer, a swipe across rolls, the gun fires itself. Faint hints
            // for the halves, and the roll's readiness where the old button stood.
            Color hint = new Color(1, 1, 1, 0.22f);
            Ui.Text(new Rect(20, h - 44, w * 0.3f, 30), "<  hold to orbit", 16, hint, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(w * 0.7f - 20, h - 44, w * 0.3f, 30), "hold to orbit  >", 16, hint, TextAnchor.MiddleRight);
            float ready = p.Rolling ? 0f : p.RollReady01;
            Ui.Text(new Rect(0, h - 84, w, 26), ready >= 1f ? "swipe across to roll" : "", 15, new Color(0.5f, 1f, 1f, 0.35f));

            // Pause.
            Rect pr = new Rect(w * 0.5f - 28, h - 64, 56, 48);
            if (Ui.Button(pr, "II", 22)) Game.I.SetPaused(true);
        }

        void Pause(Game g, float w, float h)
        {
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
            Ui.Text(new Rect(0, h * 0.22f, w, 70), "PAUSED", 56, Cyan);
            float bw = 300, bh = 54, x = (w - bw) * 0.5f, y = h * 0.42f;
            if (Ui.Button(new Rect(x, y, bw, bh), "RESUME", 26, true)) g.SetPaused(false);
            if (Ui.Button(new Rect(x, y + bh + 12, bw, bh), "FLICK TUNER", 22)) TunerOverlay.Toggle();
            if (Ui.Button(new Rect(x, y + (bh + 12) * 2, bw, bh), "QUIT TO TITLE", 22)) g.ToTitle();
        }

        void Banner(Game g, float w, float h)
        {
            if (g.BannerLeft <= 0f) return;
            float t = g.BannerLength >= 900f ? 1f : Mathf.Clamp01(Mathf.Min(g.BannerLeft, g.BannerLength - g.BannerLeft) * 4f);
            bool warning = g.BannerTitle == "WARNING";
            Color c = warning ? new Color(1f, 0.25f, 0.25f, t * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f)))) : new Color(Cyan.r, Cyan.g, Cyan.b, t);
            if (!string.IsNullOrEmpty(g.BannerTitle))
                Ui.Text(new Rect(0, h * 0.3f, w, 80), g.BannerTitle, 64, c);
            if (!string.IsNullOrEmpty(g.BannerSub))
                Ui.Text(new Rect(40, h * 0.3f + (string.IsNullOrEmpty(g.BannerTitle) ? 20 : 76), w - 80, 40), g.BannerSub, 26, new Color(1, 1, 1, t));
        }
    }
}
