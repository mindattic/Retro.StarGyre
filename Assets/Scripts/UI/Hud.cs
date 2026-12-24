using System.Globalization;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What is on screen in flight (RSG-T27, RSG-T182): score, ships, gun, the shield, dodge and energy bars (RSG-T192), the boss's health,
    /// banners, score pop-ups and the hints on touch screens. Kept to hairlines and small type at the edges, so the
    /// tunnel is what you look at. Every other screen is <see cref="Menu"/>'s.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        const float Edge = 32f;
        static readonly Color Ready = new Color(0.45f, 0.93f, 1f), Charging = new Color(1f, 0.72f, 0.32f), ShieldFull = new Color(0.55f, 0.72f, 1f);

        public static string Num(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Playing || g.Paused) return;
            Ui.Begin(0);
            float w = Ui.Width, h = Ui.Height;
            Play(g, w, h);
            Banner(g, w, h);
        }

        void Play(Game g, float w, float h)
        {
            PlayerShip p = g.Player;
            Ui.Text(new Rect(Edge, 20, 400, 38), Num(g.Score), 28, Ui.White, TextAnchor.UpperLeft, FontStyle.Normal);
            if (g.Level != null)
                Ui.Text(new Rect(Edge, 56, 460, 20), g.InBonus ? "BONUS RUN" : (g.LevelIndex + 1) + "   " + g.Level.Name, 13, Ui.Dim, TextAnchor.UpperLeft);

            // Spare ships as small darts, the gun as three ticks and its name.
            float rx = w - Edge;
            int ships = Mathf.Min(g.Lives, 8);
            for (int i = 0; i < ships; i++) Dart(new Vector2(rx - 6f - i * 19f, 34f), Ui.White);
            for (int i = 0; i < 3; i++) Ui.Fill(new Rect(rx - 16f - i * 20f, 62f, 16f, 3f), 2 - i < p.Power ? Ui.Accent : Ui.Line);
            Ui.Text(new Rect(rx - 240f, 54f, 172f, 18f), p.WeaponName, 12, Ui.Dim, TextAnchor.MiddleRight);

            Bars(p, h);

            Boss b = g.Boss;
            if (b != null && b.State != Boss.St.Done)
            {
                float bw = Mathf.Min(460f, w * 0.42f), bx = (w - bw) * 0.5f;
                Color c = b.CoreOpen ? Look.Danger : Ui.White;
                Ui.Spaced(w * 0.5f, 20f, b.Title, 14, c, 2.5f, 0.5f);
                Ui.Bar(new Rect(bx, 46f, bw, 3f), b.Health01, c);
                if (b.CoreOpen) Ui.Text(new Rect(bx, 52f, bw, 18f), "CORE EXPOSED", 11, c);
            }

            Camera cam = Juice.I.Cam;
            float s = Ui.Scale;
            foreach (var pop in g.Popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(pop.pos);
                if (sp.z <= 0f) continue;
                float y = (Screen.height - sp.y) / s - (0.8f - pop.life) * 40f;
                Ui.Text(new Rect(sp.x / s - 60, y - 14, 120, 28), pop.text, 13, new Color(1f, 0.96f, 0.82f, Mathf.Clamp01(pop.life * 2f) * 0.85f));
            }

            if (GameInput.I.TouchUi) TouchControls(p, w, h);
        }

        static void Dart(Vector2 at, Color c)
        {
            // A stack of narrowing lines: a swept wing seen from above.
            for (int i = 0; i < 6; i++) Ui.Fill(new Rect(at.x - (i + 1) * 1.1f, at.y - 6f + i * 2f, (i + 1) * 2.2f, 2f), c);
        }

        /// <summary>
        /// Shield, dodge and energy, bottom left (RSG-T87, RSG-T192). Each is one thin line that empties and fills; it says
        /// something only when there is something to say.
        /// </summary>
        void Bars(PlayerShip p, float h)
        {
            float y = h - (GameInput.I.TouchUi ? 100f : 42f);
            float beat = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f));

            float shield = p.Shield01;
            bool down = p.Alive && shield <= 0f;
            Color s = down || shield < 0.3f ? Color.Lerp(Ui.Line, Look.Danger, beat) : Color.Lerp(ShieldFull, Color.white, p.ShieldHit01);
            Row("SHIELD" + (p.ShieldLevel > 0 ? " " + (p.ShieldLevel + 1) : ""), down ? "DOWN" : "", shield, s, shield >= 1f, y - 56f, Shiver(p.ShieldHit01));

            float ready = !p.Alive || p.Rolling ? 0f : p.RollReady01, denied = p.RollDenied01;
            bool full = ready >= 1f;
            Color d = Color.Lerp(full ? Color.Lerp(Ready, Color.white, p.RollReadyFlash01) : Charging, Look.Danger, denied);
            Row("DODGE", denied > 0f ? "NOT YET" : "", ready, d, full, y - 28f, Shiver(denied));

            float energy = p.Alive ? p.Energy01 : 0f;
            Color e = p.Overheated ? Color.Lerp(Charging, Look.Danger, beat) : energy < 0.25f ? Charging : Ready;
            Row("ENERGY", p.Overheated ? "COOLING" : "", energy, e, energy >= 1f, y, 0f);
        }

        static float Shiver(float k) => k > 0f ? Mathf.Sin(Time.unscaledTime * 70f) * 4f * k : 0f;

        static void Row(string name, string state, float fill, Color c, bool full, float y, float shift)
        {
            float x = Edge + shift;
            Ui.Text(new Rect(x, y - 22f, 130f, 18f), name, 11, full ? Ui.White : Ui.Dim, TextAnchor.LowerLeft);
            if (state.Length > 0) Ui.Text(new Rect(x + 80f, y - 22f, 100f, 18f), state, 11, c, TextAnchor.LowerRight);
            Ui.Bar(new Rect(x, y, 180f, 4f), fill, c);
        }

        void TouchControls(PlayerShip p, float w, float h)
        {
            // The halves steer, a swipe across rolls, the gun fires itself (RSG-T53).
            Ui.Text(new Rect(Edge, h - 44, w * 0.3f, 30), "Hold to orbit", 13, Ui.Faint, TextAnchor.MiddleLeft, FontStyle.Normal);
            Ui.Text(new Rect(w * 0.7f - Edge, h - 44, w * 0.3f, 30), "Hold to orbit", 13, Ui.Faint, TextAnchor.MiddleRight, FontStyle.Normal);
            if (!p.Rolling && p.RollReady01 >= 1f) Ui.Text(new Rect(0, h - 88, w, 22), "Swipe across to roll", 13, Ui.Faint, TextAnchor.MiddleCenter, FontStyle.Normal);
            if (Ui.Button(new Rect(w * 0.5f - 26, h - 60, 52, 44), "II", 18)) Game.I.SetPaused(true);
        }

        void Banner(Game g, float w, float h)
        {
            if (g.BannerLeft <= 0f) return;
            float t = g.BannerLength >= 900f ? 1f : Mathf.Clamp01(Mathf.Min(g.BannerLeft, g.BannerLength - g.BannerLeft) * 4f);
            bool titled = !string.IsNullOrEmpty(g.BannerTitle), warning = g.BannerTitle == "WARNING";
            float y = h * 0.3f;
            if (titled)
            {
                Color c = warning ? new Color(1f, 0.32f, 0.28f, t * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)))) : new Color(1f, 1f, 1f, t);
                float half = Ui.Spaced(w * 0.5f, y, g.BannerTitle, warning ? 26 : 42, c, warning ? 12f : 9f, 0.5f) * 0.5f + 24f;
                if (warning)
                    for (int s = -1; s <= 1; s += 2) Ui.Fill(new Rect(w * 0.5f + s * half - (s < 0 ? 90f * t : 0f), y + 18f, 90f * t, 1f), new Color(c.r, c.g, c.b, c.a * 0.7f));
                y += warning ? 40f : 62f;
            }
            if (!string.IsNullOrEmpty(g.BannerSub))
                Ui.Text(new Rect(60, y, w - 120, 36), g.BannerSub, titled ? 20 : 19, new Color(0.96f, 0.98f, 1f, t * 0.95f), TextAnchor.UpperCenter, FontStyle.Normal);
        }
    }
}
