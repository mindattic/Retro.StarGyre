using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What is on screen in flight (RSG-T27, RSG-T182): score, the boss's health, the ships left when one is lost,
    /// banners, score pop-ups and the hints on touch screens. Kept to hairlines and small type at the edges, so the
    /// tunnel is what you look at. Every other screen is <see cref="Menu"/>'s.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        const float Edge = 32f;

        public static string Num(long n) => Words.Number(n);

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
                Ui.Text(new Rect(Edge, 56, 460, 20), g.InBonus ? Words.Of("BONUS RUN") : (g.LevelIndex + 1) + "   " + Words.Of(g.Level.Name), 13, Ui.Dim, TextAnchor.UpperLeft);

            Ships(g.Lives, w);

            Boss b = g.Boss;
            if (b != null && b.State != Boss.St.Done)
            {
                float bw = Mathf.Min(460f, w * 0.42f), bx = (w - bw) * 0.5f;
                Color c = b.CoreOpen ? Look.Danger : Ui.White;
                Ui.Spaced(w * 0.5f, 20f, Words.Of(b.Title), 14, c, 2.5f, 0.5f, w * 0.5f);
                Ui.Bar(new Rect(bx, 46f, bw, 3f), b.Health01, c);
                if (b.CoreOpen) Ui.Text(new Rect(bx, 52f, bw, 18f), Words.Of("CORE EXPOSED"), 11, c);
            }

            Camera cam = Juice.I.Cam;
            foreach (var pop in g.Popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(pop.pos);
                if (sp.z <= 0f) continue;
                Vector2 on = Ui.FromScreen(sp);
                float y = on.y - (0.8f - pop.life) * 40f;
                Ui.Text(new Rect(on.x - 60, y - 14, 120, 28), Words.Of(pop.text), 13, new Color(1f, 0.96f, 0.82f, Mathf.Clamp01(pop.life * 2f) * 0.85f));
            }

            if (GameInput.I.TouchUi) TouchControls(p, w, h);
        }

        const float ShipsTime = 3.2f;
        int ships = -1;
        float shipsLeft;

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Playing) { ships = -1; shipsLeft = 0f; return; }
            if (ships >= 0 && g.Lives < ships) shipsLeft = ShipsTime;
            ships = g.Lives;
            if (!g.Paused) shipsLeft -= Time.unscaledDeltaTime;
        }

        /// <summary>The ships left, shown only when one has just been lost: they flash, then go (RSG-T306). Past four, one and a count.</summary>
        void Ships(int left, float w)
        {
            if (shipsLeft <= 0f || left <= 0) return;
            float flash = 0.5f + 0.5f * Mathf.Cos((ShipsTime - shipsLeft) * 11f), a = Mathf.Clamp01(shipsLeft * 2f);
            Color c = Color.Lerp(Look.Danger, Ui.White, flash);
            c.a = a * (0.35f + 0.65f * flash);
            bool many = left > 4;
            float x = w - Edge - 12f;
            if (many)
            {
                Ui.Text(new Rect(x - 48f, 20f, 60f, 32f), "x" + left, 22, c, TextAnchor.MiddleRight, FontStyle.Normal);
                x -= 56f;
            }
            for (int i = 0; i < (many ? 1 : left); i++) Dart(new Vector2(x - i * 32f, 36f), c);
        }

        static void Dart(Vector2 at, Color c)
        {
            // A stack of widening lines: a swept wing seen from above.
            for (int i = 0; i < 10; i++) Ui.Fill(new Rect(at.x - (i + 1) * 1.1f, at.y - 10f + i * 2f, (i + 1) * 2.2f, 2f), c);
        }

        void TouchControls(PlayerShip p, float w, float h)
        {
            // The halves steer, a swipe across rolls, the gun fires itself (RSG-T53).
            Ui.Text(new Rect(Edge, h - 44, w * 0.3f, 30), Words.Of("Hold to orbit"), 13, Ui.Faint, TextAnchor.MiddleLeft, FontStyle.Normal);
            Ui.Text(new Rect(w * 0.7f - Edge, h - 44, w * 0.3f, 30), Words.Of("Hold to orbit"), 13, Ui.Faint, TextAnchor.MiddleRight, FontStyle.Normal);
            if (!p.Rolling && p.RollReady01 >= 1f) Ui.Text(new Rect(0, h - 88, w, 22), Words.Of("Swipe across to roll"), 13, Ui.Faint, TextAnchor.MiddleCenter, FontStyle.Normal);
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
                float half = Ui.Spaced(w * 0.5f, y, Words.Of(g.BannerTitle), warning ? 26 : 42, c, warning ? 12f : 9f, 0.5f, w - (warning ? 280f : 120f)) * 0.5f + 24f;
                if (warning)
                    for (int s = -1; s <= 1; s += 2) Ui.Fill(new Rect(w * 0.5f + s * half - (s < 0 ? 90f * t : 0f), y + 18f, 90f * t, 1f), new Color(c.r, c.g, c.b, c.a * 0.7f));
                y += warning ? 40f : 62f;
            }
            if (!string.IsNullOrEmpty(g.BannerSub))
                Ui.Text(new Rect(60, y, w - 120, 36), Words.Of(g.BannerSub), titled ? 20 : 19, new Color(0.96f, 0.98f, 1f, t * 0.95f), TextAnchor.UpperCenter, FontStyle.Normal);
        }
    }
}
