using UnityEngine;
using UnityEngine.InputSystem;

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

        // ---------------------------------------------------------------- sector select (RSG-T69)

        /// <summary>The sector-select grid is open on the title (Game leaves Enter to it then).</summary>
        public static bool SelectOpen { get; private set; }
        int cursor;
        string[] sectorNames;
        Color[] sectorColors;
        const int SelectColumns = 5;

        void EnsureSectors()
        {
            if (sectorNames != null && sectorNames.Length == Levels.Count) return;
            sectorNames = new string[Levels.Count];
            sectorColors = new Color[Levels.Count];
            for (int i = 0; i < Levels.Count; i++)
            {
                LevelDef l = Levels.Get(i);
                sectorNames[i] = l.Name;
                sectorColors[i] = l.Theme.Accent;
            }
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Title) { SelectOpen = false; leftTitle = true; return; }
            // The press that left game over or victory must not also click the title's buttons (RSG-T75).
            if (leftTitle) { holdTitle = true; leftTitle = false; }
            if (holdTitle && !PointerDown()) holdTitle = false;
            if (TunerOverlay.Visible) return;
            if (!SelectOpen)
            {
                // Tab or a pad's Y opens the grid from the title.
                if ((Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame)) { SelectOpen = true; cursor = 0; AudioHub.I.Play(Sfx.Select, 0.5f); }
                return;
            }
            // Arrow keys / d-pad move the highlight round the grid; Enter or A starts it; Esc or B goes back.
            int dx = 0, dy = 0;
            bool go = false, back = false;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) dx--;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) dx++;
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) dy--;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) dy++;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) go = true;
                if (kb.escapeKey.wasPressedThisFrame) back = true;
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame) dx--;
                if (pad.dpad.right.wasPressedThisFrame) dx++;
                if (pad.dpad.up.wasPressedThisFrame) dy--;
                if (pad.dpad.down.wasPressedThisFrame) dy++;
                if (pad.buttonSouth.wasPressedThisFrame) go = true;   // not Start: it would also pause the new run (RSG-T75)
                if (pad.buttonEast.wasPressedThisFrame) back = true;
            }
            int moved = Mathf.Clamp(cursor + dx + dy * SelectColumns, 0, Levels.Count - 1);
            if (moved != cursor) AudioHub.I.Play(Sfx.MenuMove, 0.4f);
            cursor = moved;
            if (back) { SelectOpen = false; AudioHub.I.Play(Sfx.Back, 0.45f); }
            else if (go) { SelectOpen = false; g.StartCampaign(cursor); }
        }

        bool leftTitle, holdTitle;

        static bool PointerDown()
            => (Mouse.current != null && Mouse.current.leftButton.isPressed)
               || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);

        void SectorSelect(Game g, float w, float h)
        {
            EnsureSectors();
            Ui.Text(new Rect(0, h * 0.07f, w, 70), "SECTOR SELECT", 52, Cyan);
            int n = Levels.Count, rows = (n + SelectColumns - 1) / SelectColumns;
            float gap = 14f, cw = Mathf.Min(230f, (w - 80f - gap * (SelectColumns - 1)) / SelectColumns), ch = 96f;
            float gx = (w - (cw * SelectColumns + gap * (SelectColumns - 1))) * 0.5f, gy = h * 0.2f;
            for (int i = 0; i < n; i++)
            {
                int c = i % SelectColumns, r = i / SelectColumns;
                Rect card = new Rect(gx + c * (cw + gap), gy + r * (ch + gap), cw, ch);
                bool sel = i == cursor;
                if (Ui.Button(card, "", 18, sel)) { SelectOpen = false; g.StartCampaign(i); }
                Color accent = sectorColors[i];
                // A strip of the sector's colour, its number and its name.
                GUI.color = new Color(accent.r, accent.g, accent.b, sel ? 0.95f : 0.6f);
                GUI.DrawTexture(new Rect(card.x, card.y, card.width, 6f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                Ui.Text(new Rect(card.x, card.y + 10, card.width, 40), (i + 1).ToString(), 30, sel ? Cyan : Color.white);
                Ui.Text(new Rect(card.x + 6, card.y + 52, card.width - 12, 34), sectorNames[i], 16, sel ? Color.white : Dim);
            }
            float by = gy + rows * (ch + gap) + 16;
            if (Ui.Button(new Rect((w - 220) * 0.5f, by, 220, 48), "BACK", 22)) SelectOpen = false;
            Ui.Text(new Rect(0, by + 58, w, 28), GameInput.I.TouchUi ? "Tap a sector to start there" : "Arrows / d-pad to choose  ·  Enter / A to start  ·  Esc / B to go back", 16, Dim, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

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
            // Buttons sleep under the tuner and until the press that came here from game over lets go (RSG-T75).
            GUI.enabled = !TunerOverlay.Visible && !holdTitle;
            TitleScreen(g, w, h);
            GUI.enabled = true;
        }

        void TitleScreen(Game g, float w, float h)
        {
            if (SelectOpen) { SectorSelect(g, w, h); return; }
            float pulse = 0.85f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.15f;
            Ui.Text(new Rect(0, h * 0.1f, w, 110), "STARGYRE", 96, new Color(Cyan.r, Cyan.g, Cyan.b, pulse));
            Ui.Text(new Rect(0, h * 0.1f + 100, w, 36), "Orbit the ring. Fire into the tunnel. Roll for your life.", 22, Dim, TextAnchor.MiddleCenter, FontStyle.Normal);
            Ui.Text(new Rect(0, h * 0.1f + 136, w, 30), "HI " + g.HiScore.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 22, Look.Gold);

            float bw = 300, bh = 56, x = (w - bw) * 0.5f, y = h * 0.44f;
            if (Ui.Button(new Rect(x, y, bw, bh), "START", 30, true)) g.StartCampaign(0);
            // Every sector is a card on the select screen (RSG-T69).
            if (Ui.Button(new Rect(x, y + bh + 10, bw, bh * 0.85f), GameInput.I.TouchUi ? "SECTOR SELECT" : "SECTOR SELECT  (Tab / Y)", 22)) { SelectOpen = true; cursor = 0; }
            float ry = y + bh * 1.85f + 20;
            if (Ui.Button(new Rect(x, ry, bw, bh * 0.75f), "FLICK TUNER", 20)) TunerOverlay.Toggle();

            string controls =
                "<b>PHONE</b>  hold the left or right side to orbit  ·  swipe across the ring to barrel roll  ·  the gun fires by itself\n" +
                "<b>CONTROLLER</b>  stick / d-pad to orbit  ·  RT fire  ·  LT barrel roll  ·  Y coin        " +
                "<b>KEYBOARD</b>  A / D orbit  ·  Enter fire  ·  Space barrel roll  ·  Q coin";
            Ui.Text(new Rect(30, h - 110, w - 60, 90), controls, 17, Dim, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        void Play(Game g, float w, float h)
        {
            PlayerShip p = g.Player;
            Ui.Text(new Rect(24, 12, 400, 46), g.Score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 32, Color.white, TextAnchor.UpperLeft);
            if (g.Level != null)
                Ui.Text(new Rect(24, 50, 400, 24), g.InBonus ? "BONUS RUN" : g.Level.Subtitle.ToUpper() + "  " + g.Level.Name, 16, Dim, TextAnchor.UpperLeft);
            Ui.Text(new Rect(24, 72, 400, 24), "HI " + g.HiScore.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 16, Look.Gold, TextAnchor.UpperLeft);

            // Spare ships, gun level as pips.
            float rx = w - 24;
            for (int i = 0; i < Mathf.Min(g.Lives, 8); i++) Ui.Circle(new Vector2(rx - 14 - i * 26, 28), 9, Cyan);
            for (int i = 0; i < 3; i++) Ui.Circle(new Vector2(rx - 10 - i * 20, 56), 6, i < p.Power ? Look.Gold : new Color(1, 1, 1, 0.2f));
            // The gun's name beside its pips (RSG-T68).
            Ui.Text(new Rect(rx - 220, 46, 150, 22), p.WeaponName, 14, p.Power >= 3 ? new Color(0.55f, 0.8f, 1f) : p.Power == 2 ? new Color(0.45f, 1f, 0.55f) : Dim, TextAnchor.MiddleRight);

            RollBar(p, h);

            // Boss health.
            Boss b = g.Boss;
            if (b != null && b.State != Boss.St.Done)
            {
                float bw = Mathf.Min(560, w * 0.5f);
                Ui.Text(new Rect((w - bw) * 0.5f, 10, bw, 24), b.Title + (b.CoreOpen ? "  -  CORE EXPOSED" : ""), 18, b.CoreOpen ? Look.Danger : Color.white);
                Ui.Bar(new Rect((w - bw) * 0.5f, 36, bw, 12), b.Health01, b.CoreOpen ? Look.Danger : new Color(1f, 0.6f, 0.25f));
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

        /// <summary>
        /// The barrel roll's recharge (RSG-T87), bottom left: empty as the roll fires, filling cell by cell, then lit
        /// and labelled ready. Asked for too soon, it shakes red.
        /// </summary>
        void RollBar(PlayerShip p, float h)
        {
            float ready = !p.Alive ? 0f : p.Rolling ? 0f : p.RollReady01;
            float flash = p.RollReadyFlash01, denied = p.RollDenied01;
            bool full = ready >= 1f;
            float shake = denied > 0f ? Mathf.Sin(Time.unscaledTime * 70f) * 5f * denied : 0f;
            float y = h - (GameInput.I.TouchUi ? 118f : 62f);
            Color c = full ? Color.Lerp(Cyan, Color.white, flash) : Color.Lerp(new Color(1f, 0.62f, 0.2f), new Color(1f, 0.9f, 0.35f), ready);
            c = Color.Lerp(c, Look.Danger, denied);
            Rect bar = new Rect(27 + shake, y, 240, 20);
            Ui.Cells(bar, ready, 12, c, new Color(c.r, c.g, c.b, full ? 0.75f + 0.25f * flash : 0.35f));
            Ui.Text(new Rect(24 + shake, y - 30, 160, 24), "BARREL ROLL", 16, full ? Color.white : Dim, TextAnchor.LowerLeft);
            string state = p.Rolling ? "ROLLING" : full ? "READY" : denied > 0f ? "NOT YET" : "CHARGING";
            Ui.Text(new Rect(150 + shake, y - 30, 118, 24), state, 16, c, TextAnchor.LowerRight);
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
