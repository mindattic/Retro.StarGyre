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
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.7f), Faint = new Color(1f, 1f, 1f, 0.3f);

        // ---------------------------------------------------------------- sector select (RSG-T69, RSG-T109)

        /// <summary>The sector-select screen is open on the title (Game leaves Enter to it then).</summary>
        public static bool SelectOpen { get; private set; }
        /// <summary>The sector Enter starts from the title: where you got to, unless NEW RUN is highlighted.</summary>
        public static int TitleSector => Save.CanContinue && !newRun ? Save.Furthest : 0;
        static bool newRun;

        int cursor;                  // the highlighted sector; the page shown is the one it is on
        const int SelectColumns = 5;

        static string Num(int n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        int PageIndex => Mathf.Max(0, Save.Pages.FindIndex(p => p.Act == Save.Sectors[cursor].Act));

        /// <summary>Open the screen on the act you have got to, or on the page asked for.</summary>
        public void OpenSelect(int page = -1)
        {
            SelectOpen = true;
            cursor = page >= 0 ? Nearest(Save.Pages[Mathf.Min(page, Save.Pages.Count - 1)].Sectors, 0) : Save.Furthest;
        }

        /// <summary>The built sector on a page nearest a place on it (RSG-T120): the highlight never rests on one still to be made.</summary>
        static int Nearest(System.Collections.Generic.List<Save.Sector> on, int place)
        {
            for (int d = 0; d < on.Count; d++)
            {
                if (place + d < on.Count && Levels.Built(on[place + d].Index)) return on[place + d].Index;
                if (place - d >= 0 && Levels.Built(on[place - d].Index)) return on[place - d].Index;
            }
            return on[place].Index;
        }

        void TurnTo(int page, int place = 0)
        {
            page = Mathf.Clamp(page, 0, Save.Pages.Count - 1);
            if (page == PageIndex) return;
            var to = Save.Pages[page].Sectors;
            cursor = Nearest(to, Mathf.Clamp(place, 0, to.Count - 1));
            AudioHub.I.Play(Sfx.MenuMove, 0.4f);
        }

        /// <summary>Left and right run on from page to page; up and down stay on the page.</summary>
        void MoveCursor(int dx, int dy)
        {
            int moved = cursor + dx;
            while (dx != 0 && moved >= 0 && moved < Levels.Count && !Levels.Built(moved)) moved += dx;
            if (moved < 0 || moved >= Levels.Count) moved = cursor;
            var on = Save.Pages[PageIndex].Sectors;
            int place = cursor - on[0].Index;
            int row = place / SelectColumns + dy, last = on.Count - 1;
            if (dy != 0 && row >= 0 && row <= last / SelectColumns)
            {
                // The nearest built one along the row above or below, if it has any.
                int want = Mathf.Min(place + dy * SelectColumns, last), first = row * SelectColumns;
                moved = Nearest(on.GetRange(first, Mathf.Min(SelectColumns, last + 1 - first)), want - first);
                if (!Levels.Built(moved)) moved = cursor;
            }
            if (moved != cursor) AudioHub.I.Play(Sfx.MenuMove, 0.4f);
            cursor = moved;
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Title) { SelectOpen = false; newRun = false; leftTitle = true; return; }
            // The press that left game over or victory must not also click the title's buttons (RSG-T75).
            if (leftTitle) { holdTitle = true; leftTitle = false; }
            if (holdTitle && !PointerDown()) holdTitle = false;
            if (TunerOverlay.Visible) return;
            if (!SelectOpen)
            {
                // Tab or a pad's Y opens the grid from the title.
                if ((Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame)) { OpenSelect(); AudioHub.I.Play(Sfx.Select, 0.5f); return; }
                // Up and down choose between CONTINUE and NEW RUN.
                if (Save.CanContinue && (newRun ? UpPressed() : DownPressed())) { newRun = !newRun; AudioHub.I.Play(Sfx.MenuMove, 0.4f); }
                return;
            }
            // Arrow keys / d-pad / stick move the highlight; Page Up / Down, the shoulders or the wheel turn the page;
            // Enter or A starts it; Esc or B goes back.
            int dx = 0, dy = 0, turn = 0;
            bool go = false, back = false;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) dx--;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) dx++;
                if (kb.pageUpKey.wasPressedThisFrame) turn--;
                if (kb.pageDownKey.wasPressedThisFrame) turn++;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) go = true;
                if (kb.escapeKey.wasPressedThisFrame) back = true;
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) dx--;
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) dx++;
                if (pad.leftShoulder.wasPressedThisFrame) turn--;
                if (pad.rightShoulder.wasPressedThisFrame) turn++;
                if (pad.buttonSouth.wasPressedThisFrame) go = true;   // not Start: it would also pause the new run (RSG-T75)
                if (pad.buttonEast.wasPressedThisFrame) back = true;
            }
            if (UpPressed()) dy--;
            if (DownPressed()) dy++;
            if (Mouse.current != null)
            {
                float wheel = Mouse.current.scroll.ReadValue().y;
                if (wheel != 0f && Time.unscaledTime > nextWheel) { turn += wheel < 0f ? 1 : -1; nextWheel = Time.unscaledTime + 0.18f; }
            }
            if (turn != 0) TurnTo(PageIndex + turn, cursor - Save.Pages[PageIndex].Sectors[0].Index);
            else if (dx != 0 || dy != 0) MoveCursor(dx, dy);
            if (back) { SelectOpen = false; AudioHub.I.Play(Sfx.Back, 0.45f); }
            else if (go) { SelectOpen = false; g.StartCampaign(cursor); }
        }

        bool leftTitle, holdTitle;
        float nextWheel;

        static bool UpPressed()
            => (Keyboard.current != null && (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame))
               || (Gamepad.current != null && (Gamepad.current.dpad.up.wasPressedThisFrame || Gamepad.current.leftStick.up.wasPressedThisFrame));

        static bool DownPressed()
            => (Keyboard.current != null && (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame))
               || (Gamepad.current != null && (Gamepad.current.dpad.down.wasPressedThisFrame || Gamepad.current.leftStick.down.wasPressedThisFrame));

        static bool PointerDown()
            => (Mouse.current != null && Mouse.current.leftButton.isPressed)
               || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);

        void SectorSelect(Game g, float w, float h)
        {
            var pages = Save.Pages;
            int at = PageIndex, furthest = Save.Furthest;
            Save.Page page = pages[at];
            Ui.Text(new Rect(0, 22, w, 28), "SECTOR SELECT", 18, Dim);
            Ui.Text(new Rect(0, 48, w, 66), page.Title, 50, Cyan);
            Ui.Text(new Rect(0, 112, w, 32), "ACT " + page.Act + "  ·  " + page.Region, 22, Color.white);

            // One tab per act, with how much of it is cleared.
            const float tw = 58f, th = 42f, tgap = 8f;
            float tx = (w - (tw * pages.Count + tgap * (pages.Count - 1))) * 0.5f, ty = 160f;
            for (int p = 0; p < pages.Count; p++)
            {
                Rect tab = new Rect(tx + p * (tw + tgap), ty, tw, th);
                if (Ui.Button(tab, "", 18, p == at) && p != at) TurnTo(p);
                Ui.Text(new Rect(tab.x, tab.y, tw, th - 4), pages[p].Act.ToString(), 20, p == at ? Cyan : Dim);
                int done = 0;
                foreach (Save.Sector s in pages[p].Sectors) if (Save.Cleared(s.Index)) done++;
                Ui.Fill(new Rect(tab.x, tab.yMax - 4, tw, 4), new Color(1f, 1f, 1f, 0.12f));
                Ui.Fill(new Rect(tab.x, tab.yMax - 4, tw * done / pages[p].Sectors.Count, 4), Look.Gold);
            }

            const float gap = 14f, ch = 148f, top = 230f, side = 58f;
            float gy = page.Sectors.Count > SelectColumns ? top : top + (ch + gap) * 0.5f;   // a lone row sits in the middle
            float cw = Mathf.Min(200f, (w - (side + 34f) * 2f - gap * (SelectColumns - 1)) / SelectColumns);
            for (int i = 0; i < page.Sectors.Count; i++)
            {
                Save.Sector s = page.Sectors[i];
                int c = i % SelectColumns, r = i / SelectColumns;
                int inRow = Mathf.Min(SelectColumns, page.Sectors.Count - r * SelectColumns);
                float gx = (w - (cw * inRow + gap * (inRow - 1))) * 0.5f;
                Rect card = new Rect(gx + c * (cw + gap), gy + r * (ch + gap), cw, ch);
                bool built = Levels.Built(s.Index), sel = s.Index == cursor, done = Save.Cleared(s.Index), next = Save.CanContinue && s.Index == furthest;
                if (built && Ui.Button(card, "", 18, sel)) { SelectOpen = false; g.StartCampaign(s.Index); }
                if (sel) Outline(card, Cyan);
                // A strip of the sector's colour, its number and name, then how you have done there.
                Ui.Fill(new Rect(card.x, card.y, card.width, 6f), new Color(s.Accent.r, s.Accent.g, s.Accent.b, sel ? 0.95f : built ? 0.6f : 0.2f));
                Ui.Text(new Rect(card.x, card.y + 10, cw, 40), (s.Index + 1).ToString(), 30, sel ? Cyan : built ? Color.white : Faint);
                Ui.Text(new Rect(card.x + 6, card.y + 50, cw - 12, 46), s.Name, 16, sel ? Color.white : built ? Dim : Faint);
                if (!built) Ui.Text(new Rect(card.x, card.y + 96, cw, 22), "STILL TO COME", 14, Faint);
                if (done) Ui.Text(new Rect(card.x, card.y + 96, cw, 22), "CLEARED", 14, Look.Gold);
                else if (next) Ui.Text(new Rect(card.x, card.y + 96, cw, 22), "UP NEXT", 14, Cyan);
                int best = Save.Best(s.Index);
                if (best > 0) Ui.Text(new Rect(card.x, card.y + 116, cw, 24), "BEST " + Num(best), 15, Color.white);
            }

            float arrowY = top + ch + gap * 0.5f - 60f;
            if (at > 0 && Ui.Button(new Rect(20, arrowY, side, 120), "<", 34)) TurnTo(at - 1);
            if (at < pages.Count - 1 && Ui.Button(new Rect(w - 20 - side, arrowY, side, 120), ">", 34)) TurnTo(at + 1);

            if (Ui.Button(new Rect((w - 220) * 0.5f, 566, 220, 48), "BACK", 22)) SelectOpen = false;
            Ui.Text(new Rect(0, 628, w, 28), GameInput.I.TouchUi ? "Tap a sector to start there  ·  arrows or act numbers turn the page"
                : "Arrows / stick to choose  ·  Page Up, Page Down / LB, RB to change act  ·  Enter / A to start  ·  Esc / B to go back", 16, Dim, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        static void Outline(Rect r, Color c)
        {
            Ui.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, 2), c);
            Ui.Fill(new Rect(r.x - 2, r.yMax, r.width + 4, 2), c);
            Ui.Fill(new Rect(r.x - 2, r.y, 2, r.height), c);
            Ui.Fill(new Rect(r.xMax, r.y, 2, r.height), c);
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

            float bw = 340, bh = 56, x = (w - bw) * 0.5f, y = h * 0.44f;
            // With progress saved, CONTINUE goes on from the furthest sector and is what Enter does (RSG-T109).
            if (Save.CanContinue)
            {
                int to = Save.Furthest;
                Rect cont = new Rect(x, y - 30, bw, bh + 14);
                if (Ui.Button(cont, "", 30, !newRun)) g.StartCampaign(to);
                Ui.Text(new Rect(x, cont.y + 4, bw, 38), "CONTINUE", 28, Color.white);
                Ui.Text(new Rect(x, cont.y + 41, bw, 24), "Sector " + (to + 1) + "  ·  " + Save.Sectors[to].Name, 15, Look.Gold);
                y = cont.yMax + 10;
                if (Ui.Button(new Rect(x, y, bw, bh * 0.85f), "NEW RUN", 22, newRun)) g.StartCampaign(0);
                y -= bh * 0.15f;
                Outline(newRun ? new Rect(x, cont.yMax + 10, bw, bh * 0.85f) : cont, Cyan);
            }
            else if (Ui.Button(new Rect(x, y, bw, bh), "START", 30, true)) g.StartCampaign(0);
            // Every sector is a card on the select screen (RSG-T69).
            if (Ui.Button(new Rect(x, y + bh + 10, bw, bh * 0.85f), GameInput.I.TouchUi ? "SECTOR SELECT" : "SECTOR SELECT  (Tab / Y)", 22)) OpenSelect();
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
