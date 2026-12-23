using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The radio (RSG-T105): the campaign script's lines, spoken in flight by a small panel with a portrait, a name and
    /// typed text. It watches the game for its cues (sector start, hazard, ring, mid, boss, half health, boss down, a
    /// ship lost) rather than being told, says one line at a time, and drops whatever is no longer about what is
    /// happening. It never pauses play, and sits in the corner between the ship's orbit and the lives.
    /// </summary>
    public sealed class Radio : MonoBehaviour
    {
        public static Radio I { get; private set; }

        /// <summary>Whose lines are being spoken: the stage the sector being flown is in the script.</summary>
        static Campaign.Stage StageOf(Game g) => Campaign.StageAt(g.LevelIndex + 1);

        sealed class Said
        {
            public string Cue, Text;
            public Campaign.Speaker Who;
            public float From, Until;       // it may start no sooner, and is stale after
            public bool Urgent;
            public float TypeTime => Text.Length / LettersPerSecond;
            public float Length => TypeTime + (1.3f + Text.Length * 0.022f) * (Urgent ? 0.6f : 1f);
        }

        const float LettersPerSecond = 44f, Gap = 0.25f, Fade = 0.15f;

        readonly List<Said> queue = new List<Said>();
        readonly HashSet<string> done = new HashSet<string>();
        Said now;
        float clock, age, length;           // clock stands still while paused, like everything else
        int typed;
        LevelDef level;
        Campaign.Stage stage;
        bool wasAlive, hurtDue;

        bool Quiet => now == null && queue.Count == 0;

        void Awake()
        {
            I = this;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            blip = MakeBlip();
        }

        /// <summary>Stop talking and forget what was coming: a death, a skip, the title.</summary>
        public void Clear()
        {
            queue.Clear();
            now = null;
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.State == Game.Mode.Title || g.State == Game.Mode.GameOver) { Clear(); level = null; return; }
            if (g.Paused) return;
            clock += Time.deltaTime;
            Watch(g);
            Speak(Time.deltaTime);
        }

        // ---------------------------------------------------------------- cues

        void Watch(Game g)
        {
            if (g.Level != level)
            {
                level = g.Level;
                stage = StageOf(g);
                done.Clear();
                hurtDue = false;
                wasAlive = g.Player.Alive;
                // Where one sector runs into the next, the last one's closing words are still worth hearing.
                queue.RemoveAll(s => s.Cue != "bossDown");
                if (stage != null) foreach (Campaign.Line l in stage.lines) Portrait.Of(Campaign.SpeakerOf(l.speaker), false);   // drawn now, not mid-fight
                Cue("start", 1.2f, 16f);
            }
            if (stage == null) return;

            bool alive = g.Player.Alive;
            if (wasAlive && !alive) { Clear(); hurtDue = g.Lives > 0 && g.Lives <= 2 && !done.Contains("hurt"); }
            wasAlive = alive;
            if (!alive) return;
            if (hurtDue) { hurtDue = false; Cue("hurt", 0.3f, 4f); }

            Boss b = g.Boss;
            if (b != null)
            {
                if (b.State == Boss.St.Dying) { if (!done.Contains("bossDown")) { Supersede(); Cue("bossDown", 1f, 12f); } }
                else if (!done.Contains("boss")) { Supersede(); Cue("boss", 0.9f, 7f); }
                else if (b.State == Boss.St.Fight && b.Health01 < 0.5f && !done.Contains("bossHalf")) { Supersede(); Cue("bossHalf", 0f, 6f); }
                return;
            }
            if (g.InBonus || done.Contains("boss")) return;

            // A named hazard is what its line is about; loose rocks only stand in for one once the sector is under way.
            bool ring = false, hazard = false;
            foreach (Hazard h in g.HazardsView)
            {
                if (h == null || h.Dead || h is PowerUp) continue;
                if (h is LifeRing) ring = true;
                else if (!(h is Asteroid || h is Crystal) || g.Progress01 > 0.3f) hazard = true;
            }
            if (ring && !done.Contains("ring") && Has("ring"))
            {
                Supersede();
                Cue("ring", 0f, 3f, true);
            }
            if (!Quiet) return;     // these two can wait for a lull
            if (hazard && !done.Contains("hazard")) Cue("hazard", 0f, 4f);
            else if (g.Progress01 > 0.45f && !done.Contains("mid")) Cue("mid", 0.5f, 6f);
        }

        bool Has(string cue) => System.Array.Exists(stage.lines, l => l.cue == cue);

        /// <summary>The moment has moved on: nothing still waiting is said, and the line being said doesn't linger.</summary>
        void Supersede()
        {
            queue.Clear();
            if (now != null) length = Mathf.Min(length, Mathf.Max(age, now.TypeTime) + 0.5f);
        }

        /// <summary>Queue every line the stage has for this cue, once a sector, to start within the given seconds.</summary>
        void Cue(string cue, float delay, float life, bool urgent = false)
        {
            done.Add(cue);
            if (stage == null) return;
            float at = clock + delay;
            foreach (Campaign.Line l in stage.lines)
            {
                if (l.cue != cue || string.IsNullOrEmpty(l.text)) continue;
                Campaign.Speaker who = Campaign.SpeakerOf(l.speaker);
                if (who == null) continue;
                var s = new Said { Cue = cue, Text = l.text, Who = who, From = clock + delay, Until = at + life, Urgent = urgent };
                at += s.Length + Gap;       // the later lines of an exchange wait their turn before they are stale
                queue.Add(s);
            }
        }

        void Speak(float dt)
        {
            if (now != null)
            {
                age += dt;
                int was = typed;
                typed = Mathf.Min(now.Text.Length, Mathf.FloorToInt(age * LettersPerSecond));
                // A blip about every third letter, none on spaces.
                if (typed / 3 != was / 3 && typed > 0 && char.IsLetterOrDigit(now.Text[typed - 1])) Blip(now.Who.id);
                if (age < length + Gap) return;
                now = null;
            }
            queue.RemoveAll(s => clock > s.Until);
            if (queue.Count == 0 || clock < queue[0].From) return;
            now = queue[0];
            queue.RemoveAt(0);
            age = 0f;
            typed = 0;
            length = now.Length;
            height = 0f;
            if (SelfTest.Active) Debug.Log($"[StarGyre] radio {now.Cue}: {now.Who.name}: {now.Text}");
        }

        // ---------------------------------------------------------------- voices

        AudioSource voice;
        AudioClip blip;

        static float PitchOf(string id)
        {
            switch (id)
            {
                case "tolly": return 1.12f;
                case "wick": return 1.3f;
                case "ide": return 1.08f;
                case "lullaby": return 1f;
                case "bight": return 0.92f;
                case "lull": return 0.82f;
                case "roon": return 0.76f;
                case "voice": return 0.7f;
                case "jory": return 0.68f;
                case "krill": return 0.6f;
                case "osk": return 0.52f;
                case "works": return 0.4f;
                default: return 1f;
            }
        }

        void Blip(string id)
        {
            // Machines speak on one note; people waver.
            voice.pitch = PitchOf(id) * (id == "works" ? 1f : Random.Range(0.94f, 1.07f));
            voice.PlayOneShot(blip, 0.3f);
        }

        static AudioClip MakeBlip()
        {
            const int rate = 22050;
            var d = new float[(int)(rate * 0.05f)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)d.Length, ph = i * 520f / rate * Tunnel.TwoPi;
                d[i] = (Mathf.Sin(ph) + 0.25f * Mathf.Sin(ph * 2f)) * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)) * 0.45f;   // eased both ends: no click
            }
            AudioClip c = AudioClip.Create("radio", d.Length, 1, rate, false);
            c.SetData(d, 0);
            return c;
        }

        // ---------------------------------------------------------------- the panel

        const float Top = 82f, Face = 64f, Pad = 8f, Right = 24f;
        const int TextSize = 15;
        float height, heightAt;

        void OnGUI()
        {
            if (now == null || Event.current.type != EventType.Repaint) return;
            float alpha = Mathf.Clamp01(Mathf.Min(age, length - age) / Fade);
            if (alpha <= 0f) return;
            Ui.Begin(1);        // behind the HUD, its banners and the pause screen

            // As wide as there is room for between the ship's orbit and the edge, at the panel's lowest line.
            float w = Ui.Width, orbit = 350f, low = Ui.Height * 0.5f - (Top + 124f);
            float clear = w * 0.5f + Mathf.Sqrt(orbit * orbit - low * low);
            float pw = Mathf.Clamp(w - Right - clear, Mathf.Min(260f, w - Right * 2f), 420f);
            float tw = pw - Face - Pad * 3f;
            if (height <= 0f || heightAt != tw)
            {
                heightAt = tw;
                height = Ui.Label(TextSize, TextAnchor.UpperLeft).CalcHeight(new GUIContent(now.Text), tw);
            }
            float ph = Mathf.Max(Face, 21f + height) + Pad * 2f;
            var panel = new Rect(w - Right - pw, Top, pw, ph);
            Color tint = now.Who.Color;
            Color A(Color c, float a) => new Color(c.r, c.g, c.b, a * alpha);

            Ui.Fill(panel, A(new Color(0.02f, 0.03f, 0.07f), 0.72f));
            Ui.Fill(new Rect(panel.xMax - 2f, panel.y, 2f, ph), A(tint, 0.9f));

            var face = new Rect(panel.x + Pad, panel.y + Pad, Face, Face);
            bool talking = typed < now.Text.Length && Mathf.Repeat(age * 7f, 1f) < 0.5f;
            GUI.color = A(Color.white, 1f);
            GUI.DrawTexture(face, Portrait.Of(now.Who, talking));
            // The picture tears for a moment as the signal comes in.
            if (age < 0.3f)
                for (int i = 0; i < 4; i++)
                    Ui.Fill(new Rect(face.x, face.y + Mathf.Repeat(i * 0.29f + age * 3f, 1f) * (Face - 5f), Face, 5f), A(tint, 0.6f));
            GUI.color = Color.white;

            float x = face.xMax + Pad;
            Ui.Text(new Rect(x, panel.y + Pad - 5f, tw, 24f), now.Who.name, 15, A(tint, 1f), TextAnchor.UpperLeft);
            // The words still to come are laid out unseen, so none jumps to the next line as it is typed.
            string text = typed >= now.Text.Length ? now.Text : now.Text.Substring(0, typed) + "<color=#00000000>" + now.Text.Substring(typed) + "</color>";
            Ui.Text(new Rect(x, panel.y + Pad + 16f, tw, height + 6f), text, TextSize, A(Color.white, 0.95f), TextAnchor.UpperLeft);
        }

        // ---------------------------------------------------------------- portraits

        /// <summary>Every speaker's face, painted from a few soft-edged shapes in their own colour, mouth shut and open.</summary>
        static class Portrait
        {
            const int Size = 128;
            static readonly Dictionary<string, Texture2D[]> made = new Dictionary<string, Texture2D[]>();
            static Color[] px;

            public static Texture2D Of(Campaign.Speaker who, bool open)
            {
                if (who == null) return null;
                if (!made.TryGetValue(who.id, out Texture2D[] t) || t[0] == null)
                    made[who.id] = t = new[] { Paint(who, false), Paint(who, true) };
                return t[open ? 1 : 0];
            }

            // Shapes in a 0..1 square, y up.
            static void Fill(float x0, float y0, float x1, float y1, Color c, System.Func<float, float, float> inside)
            {
                int ax = Mathf.Max(0, (int)(x0 * Size) - 1), bx = Mathf.Min(Size - 1, (int)(x1 * Size) + 1);
                int ay = Mathf.Max(0, (int)(y0 * Size) - 1), by = Mathf.Min(Size - 1, (int)(y1 * Size) + 1);
                for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                {
                    float a = Mathf.Clamp01(0.5f + inside((x + 0.5f) / Size, (y + 0.5f) / Size) * Size) * c.a;
                    if (a > 0f) px[y * Size + x] = Color.Lerp(px[y * Size + x], new Color(c.r, c.g, c.b, 1f), a);
                }
            }

            static void Oval(float cx, float cy, float rx, float ry, Color c)
                => Fill(cx - rx, cy - ry, cx + rx, cy + ry, c, (x, y) =>
                { float dx = (x - cx) / rx, dy = (y - cy) / ry; return (1f - Mathf.Sqrt(dx * dx + dy * dy)) * Mathf.Min(rx, ry); });

            static void Hoop(float cx, float cy, float r, float thick, Color c, float above = -1f, float below = 2f)
                => Fill(cx - r - thick, cy - r - thick, cx + r + thick, cy + r + thick, c, (x, y) =>
                { float d = thick * 0.5f - Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r); return Mathf.Min(d, Mathf.Min(y - above, below - y)); });

            static void Box(float x0, float y0, float x1, float y1, Color c)
                => Fill(x0, y0, x1, y1, c, (x, y) => Mathf.Min(Mathf.Min(x - x0, x1 - x), Mathf.Min(y - y0, y1 - y)));

            static void Line(float x0, float y0, float x1, float y1, float thick, Color c)
                => Fill(Mathf.Min(x0, x1) - thick, Mathf.Min(y0, y1) - thick, Mathf.Max(x0, x1) + thick, Mathf.Max(y0, y1) + thick, c, (x, y) =>
                    thick * 0.5f - Tunnel.SegmentDistance(new Vector3(x0, y0), new Vector3(x1, y1), new Vector3(x, y)));

            /// <summary>A convex shape, its corners clockwise.</summary>
            static void Poly(Color c, params float[] p)
            {
                float x0 = 1f, y0 = 1f, x1 = 0f, y1 = 0f;
                for (int i = 0; i < p.Length; i += 2) { x0 = Mathf.Min(x0, p[i]); x1 = Mathf.Max(x1, p[i]); y0 = Mathf.Min(y0, p[i + 1]); y1 = Mathf.Max(y1, p[i + 1]); }
                Fill(x0, y0, x1, y1, c, (x, y) =>
                {
                    float d = 1f;
                    for (int i = 0; i < p.Length; i += 2)
                    {
                        int j = (i + 2) % p.Length;
                        float ex = p[j] - p[i], ey = p[j + 1] - p[i + 1];
                        d = Mathf.Min(d, ((x - p[i]) * ey - (y - p[i + 1]) * ex) / Mathf.Sqrt(ex * ex + ey * ey));
                    }
                    return d;
                });
            }

            static void Eyes(float y, float apart, float r, Color c) { Oval(0.5f - apart, y, r, r, c); Oval(0.5f + apart, y, r, r, c); }
            static void Mouth(float y, float half, bool open, Color c) { if (open) Oval(0.5f, y, half * 0.8f, 0.04f, c); else Line(0.5f - half, y, 0.5f + half, y, 0.02f, c); }
            static void Shoulders(Color c, float half = 0.42f) { Oval(0.5f, 0f, half, 0.24f, c); }

            static Texture2D Paint(Campaign.Speaker who, bool open)
            {
                px = new Color[Size * Size];
                Color tint = who.Color;
                Color Tone(float k) => new Color(tint.r * k, tint.g * k, tint.b * k, 1f);
                Color Toward(Color c, float k) => Color.Lerp(c, tint, k);
                Color ink = Tone(0.12f), dark = Tone(0.32f), mid = Tone(0.6f), pale = Toward(Color.white, 0.25f);
                Color skin = Toward(new Color(0.95f, 0.76f, 0.62f), 0.18f), brown = Toward(new Color(0.62f, 0.4f, 0.28f), 0.18f);
                Color grey = Toward(new Color(0.8f, 0.8f, 0.84f), 0.2f);
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++) px[y * Size + x] = Tone(0.1f + 0.16f * y / Size);

                switch (who.id)
                {
                    case "tolly":       // Captain Varga: flight helmet, visor up, breathing mask off to one side
                        Shoulders(dark, 0.46f);
                        Poly(mid, 0.3f, 0.1f, 0.34f, 0.26f, 0.66f, 0.26f, 0.7f, 0.1f);
                        Oval(0.5f, 0.55f, 0.31f, 0.36f, mid);
                        Oval(0.5f, 0.55f, 0.27f, 0.32f, dark);
                        Oval(0.5f, 0.48f, 0.185f, 0.245f, skin);
                        Poly(ink, 0.24f, 0.62f, 0.27f, 0.76f, 0.73f, 0.76f, 0.76f, 0.62f, 0.5f, 0.655f);
                        Line(0.29f, 0.735f, 0.71f, 0.735f, 0.018f, tint);
                        Eyes(0.51f, 0.085f, 0.022f, ink);
                        Line(0.36f, 0.575f, 0.46f, 0.56f, 0.02f, ink); Line(0.54f, 0.56f, 0.64f, 0.575f, 0.02f, ink);
                        Line(0.5f, 0.5f, 0.49f, 0.41f, 0.012f, Color.Lerp(skin, ink, 0.35f));
                        Mouth(0.345f, 0.05f, open, ink);
                        Box(0.19f, 0.42f, 0.27f, 0.6f, ink); Box(0.73f, 0.42f, 0.81f, 0.6f, ink); Oval(0.23f, 0.51f, 0.02f, 0.02f, tint); Oval(0.77f, 0.51f, 0.02f, 0.02f, tint);
                        Line(0.75f, 0.42f, 0.6f, 0.29f, 0.022f, ink); Oval(0.595f, 0.29f, 0.028f, 0.022f, tint);
                        break;
                    case "bight":       // Commander Holt: grey hair cropped close, uniform collar, headset
                    case "lullaby":     // the same, but the eyes are lights and the mouth is too wide
                        bool mimic = who.id == "lullaby";
                        Shoulders(ink, 0.46f);
                        Box(0.42f, 0.14f, 0.58f, 0.32f, Color.Lerp(skin, ink, 0.3f));
                        Poly(dark, 0.3f, 0.06f, 0.36f, 0.27f, 0.5f, 0.15f, 0.5f, 0.02f); Poly(dark, 0.5f, 0.02f, 0.5f, 0.15f, 0.64f, 0.27f, 0.7f, 0.06f);
                        Line(0.36f, 0.27f, 0.5f, 0.15f, 0.016f, tint); Line(0.64f, 0.27f, 0.5f, 0.15f, 0.016f, tint);
                        Oval(0.5f, 0.58f, 0.225f, 0.27f, grey);
                        Oval(0.5f, 0.49f, 0.19f, 0.265f, skin);
                        Poly(grey, 0.29f, 0.58f, 0.36f, 0.76f, 0.62f, 0.77f, 0.56f, 0.69f);
                        Poly(grey, 0.56f, 0.69f, 0.6f, 0.76f, 0.69f, 0.64f, 0.67f, 0.57f);
                        if (mimic) { Eyes(0.52f, 0.085f, 0.04f, Color.white); Line(0.35f, 0.35f, 0.65f, 0.35f, open ? 0.06f : 0.02f, ink); }
                        else
                        {
                            Eyes(0.52f, 0.085f, 0.021f, ink);
                            Line(0.36f, 0.58f, 0.46f, 0.57f, 0.018f, dark); Line(0.54f, 0.57f, 0.64f, 0.58f, 0.018f, dark);
                            Line(0.36f, 0.475f, 0.44f, 0.465f, 0.009f, Color.Lerp(skin, ink, 0.35f)); Line(0.56f, 0.465f, 0.64f, 0.475f, 0.009f, Color.Lerp(skin, ink, 0.35f));
                            Mouth(0.355f, 0.05f, open, ink);
                        }
                        Oval(0.29f, 0.5f, 0.035f, 0.065f, ink); Oval(0.29f, 0.5f, 0.018f, 0.035f, tint);
                        Line(0.3f, 0.44f, 0.42f, 0.31f, 0.016f, ink); Oval(0.43f, 0.31f, 0.024f, 0.018f, tint);
                        break;
                    case "krill":       // Dray: salvage captain, short beard, a scar, one eye a lens
                        Shoulders(dark, 0.48f);
                        Poly(mid, 0.26f, 0.06f, 0.32f, 0.28f, 0.68f, 0.28f, 0.74f, 0.06f);
                        Oval(0.5f, 0.56f, 0.24f, 0.29f, new Color(0.2f, 0.13f, 0.09f));
                        Oval(0.5f, 0.48f, 0.215f, 0.27f, Color.Lerp(skin, brown, 0.35f));
                        Oval(0.5f, 0.33f, 0.19f, 0.135f, new Color(0.24f, 0.15f, 0.1f));
                        Oval(0.5f, 0.42f, 0.14f, 0.07f, Color.Lerp(skin, brown, 0.35f));
                        Oval(0.415f, 0.54f, 0.024f, 0.022f, ink);
                        Oval(0.59f, 0.54f, 0.062f, 0.062f, ink); Oval(0.59f, 0.54f, 0.034f, 0.034f, tint);
                        Line(0.34f, 0.61f, 0.47f, 0.59f, 0.03f, new Color(0.2f, 0.13f, 0.09f));
                        Line(0.62f, 0.7f, 0.66f, 0.38f, 0.012f, Color.Lerp(skin, ink, 0.45f));
                        Mouth(0.345f, 0.06f, open, ink);
                        break;
                    case "voice":       // nobody yet: a shape in the static
                        Oval(0.5f, 0f, 0.4f, 0.26f, dark); Oval(0.5f, 0.52f, 0.2f, 0.26f, dark);
                        for (int i = 0; i < 24; i++)
                        {
                            float tx = 0.08f + i * 0.0365f, amp = (open ? 0.17f : 0.07f) * Mathf.Abs(Mathf.Sin(i * 1.7f) * Mathf.Cos(i * 0.6f)) + 0.012f;
                            Line(tx, 0.46f - amp, tx, 0.46f + amp, 0.016f, tint);
                        }
                        break;
                    case "jory":        // Aren Holt, found: gaunt, bearded, the collar of an old flight suit
                        Shoulders(mid);
                        Oval(0.5f, 0.6f, 0.235f, 0.27f, brown);
                        Oval(0.5f, 0.48f, 0.19f, 0.27f, skin);
                        Oval(0.5f, 0.32f, 0.165f, 0.12f, Color.Lerp(skin, brown, 0.7f));
                        Oval(0.5f, 0.41f, 0.12f, 0.06f, skin);
                        Poly(brown, 0.29f, 0.6f, 0.35f, 0.78f, 0.65f, 0.78f, 0.71f, 0.6f, 0.5f, 0.68f);
                        Eyes(0.52f, 0.085f, 0.021f, ink);
                        Line(0.36f, 0.58f, 0.46f, 0.575f, 0.02f, brown); Line(0.54f, 0.575f, 0.64f, 0.58f, 0.02f, brown);
                        Line(0.36f, 0.46f, 0.43f, 0.44f, 0.012f, Color.Lerp(skin, ink, 0.35f)); Line(0.57f, 0.44f, 0.64f, 0.46f, 0.012f, Color.Lerp(skin, ink, 0.35f));
                        Mouth(0.345f, 0.05f, open, ink);
                        Poly(dark, 0.3f, 0.06f, 0.35f, 0.25f, 0.5f, 0.14f, 0.5f, 0.02f); Poly(dark, 0.5f, 0.02f, 0.5f, 0.14f, 0.65f, 0.25f, 0.7f, 0.06f);
                        break;
                    case "works":       // the Gyre's machines: a lamp and a grille
                        Box(0.12f, 0.08f, 0.88f, 0.9f, dark); Box(0.17f, 0.13f, 0.83f, 0.85f, Tone(0.2f));
                        Oval(0.5f, 0.62f, 0.17f, 0.17f, ink); Oval(0.5f, 0.62f, 0.13f, 0.13f, open ? pale : tint); Oval(0.5f, 0.62f, 0.05f, 0.05f, ink);
                        for (int i = 0; i < 5; i++) Box(0.26f, 0.2f + i * 0.045f, 0.74f, 0.22f + i * 0.045f, open && i % 2 == 0 ? tint : mid);
                        Oval(0.22f, 0.8f, 0.02f, 0.02f, mid); Oval(0.78f, 0.8f, 0.02f, 0.02f, mid); Oval(0.22f, 0.18f, 0.02f, 0.02f, mid); Oval(0.78f, 0.18f, 0.02f, 0.02f, mid);
                        break;
                    case "osk":         // Director Osk: shaven, high dark collar, an implant along one temple
                        Shoulders(ink, 0.46f);
                        Oval(0.5f, 0.55f, 0.2f, 0.31f, Color.Lerp(skin, grey, 0.4f));
                        Poly(dark, 0.22f, 0.08f, 0.24f, 0.42f, 0.36f, 0.3f, 0.5f, 0.12f); Poly(dark, 0.5f, 0.12f, 0.64f, 0.3f, 0.76f, 0.42f, 0.78f, 0.08f);
                        Line(0.24f, 0.41f, 0.5f, 0.12f, 0.014f, tint); Line(0.76f, 0.41f, 0.5f, 0.12f, 0.014f, tint);
                        Eyes(0.55f, 0.08f, 0.021f, ink); Oval(0.58f, 0.55f, 0.009f, 0.009f, tint);
                        Line(0.36f, 0.61f, 0.46f, 0.595f, 0.018f, ink); Line(0.54f, 0.595f, 0.64f, 0.61f, 0.018f, ink);
                        Line(0.665f, 0.52f, 0.66f, 0.74f, 0.022f, ink); Line(0.665f, 0.55f, 0.66f, 0.72f, 0.01f, tint);
                        Line(0.5f, 0.53f, 0.485f, 0.43f, 0.014f, Color.Lerp(skin, ink, 0.4f));
                        Mouth(0.365f, 0.05f, open, ink);
                        break;
                    case "lull":        // the Shepherd: hood, closed eyes, a ring of light
                        Hoop(0.5f, 0.6f, 0.36f, 0.03f, tint);
                        Shoulders(mid, 0.46f);
                        Oval(0.5f, 0.52f, 0.29f, 0.37f, mid); Oval(0.5f, 0.5f, 0.23f, 0.3f, dark); Oval(0.5f, 0.47f, 0.18f, 0.24f, brown);
                        Hoop(0.42f, 0.53f, 0.04f, 0.018f, ink, 0.53f); Hoop(0.58f, 0.53f, 0.04f, 0.018f, ink, 0.53f);
                        Mouth(0.35f, 0.05f, open, ink);
                        break;
                    case "ide":         // marshal of the Hask: faceted helm, one bright slit
                        Poly(mid, 0.1f, 0f, 0.22f, 0.24f, 0.78f, 0.24f, 0.9f, 0f);
                        Poly(tint, 0.44f, 0.8f, 0.5f, 1f, 0.56f, 0.8f); Poly(mid, 0.24f, 0.7f, 0.2f, 0.94f, 0.36f, 0.82f); Poly(mid, 0.64f, 0.82f, 0.8f, 0.94f, 0.76f, 0.7f);
                        Poly(mid, 0.3f, 0.26f, 0.22f, 0.6f, 0.34f, 0.84f, 0.5f, 0.88f, 0.5f, 0.18f);
                        Poly(dark, 0.5f, 0.88f, 0.66f, 0.84f, 0.78f, 0.6f, 0.7f, 0.26f, 0.5f, 0.18f);
                        Poly(ink, 0.27f, 0.6f, 0.73f, 0.6f, 0.68f, 0.48f, 0.5f, 0.44f, 0.32f, 0.48f);
                        Line(0.34f, 0.54f, 0.66f, 0.54f, 0.03f, open ? Color.white : tint);
                        for (int i = 0; i < 3; i++) Line(0.42f, 0.36f - i * 0.05f, 0.58f, 0.36f - i * 0.05f, 0.016f, open ? tint : ink);
                        break;
                    case "roon":        // Admiral Roon of the Concord: peaked cap, iron-grey beard, a tired face
                        Color navy = new Color(0.12f, 0.15f, 0.32f);
                        Shoulders(navy, 0.47f);
                        Box(0.12f, 0.13f, 0.26f, 0.165f, tint); Box(0.74f, 0.13f, 0.88f, 0.165f, tint);
                        Oval(0.5f, 0.52f, 0.215f, 0.25f, grey);
                        Oval(0.5f, 0.47f, 0.195f, 0.265f, skin);
                        Oval(0.5f, 0.32f, 0.17f, 0.115f, grey); Oval(0.5f, 0.41f, 0.12f, 0.055f, skin);
                        Poly(navy, 0.24f, 0.7f, 0.2f, 0.86f, 0.5f, 0.93f, 0.8f, 0.86f, 0.76f, 0.7f);
                        Box(0.26f, 0.66f, 0.74f, 0.71f, tint); Poly(ink, 0.27f, 0.6f, 0.26f, 0.665f, 0.74f, 0.665f, 0.73f, 0.6f, 0.5f, 0.575f);
                        Oval(0.5f, 0.79f, 0.04f, 0.045f, tint);
                        Eyes(0.525f, 0.085f, 0.021f, ink);
                        Line(0.36f, 0.475f, 0.44f, 0.46f, 0.01f, Color.Lerp(skin, ink, 0.4f)); Line(0.56f, 0.46f, 0.64f, 0.475f, 0.01f, Color.Lerp(skin, ink, 0.4f));
                        Mouth(0.345f, 0.05f, open, ink);
                        break;
                    case "wick":        // Dray's signals officer: young, cropped hair, a full headset and boom
                        Shoulders(mid, 0.4f);
                        Oval(0.5f, 0.59f, 0.22f, 0.24f, new Color(0.15f, 0.1f, 0.08f));
                        Oval(0.5f, 0.48f, 0.185f, 0.25f, brown);
                        Eyes(0.51f, 0.082f, 0.024f, ink);
                        Line(0.37f, 0.575f, 0.46f, 0.58f, 0.017f, ink); Line(0.54f, 0.58f, 0.63f, 0.575f, 0.017f, ink);
                        Mouth(0.355f, 0.045f, open, ink);
                        Hoop(0.5f, 0.54f, 0.265f, 0.035f, dark, 0.54f);
                        Oval(0.265f, 0.5f, 0.05f, 0.09f, dark); Oval(0.735f, 0.5f, 0.05f, 0.09f, dark); Oval(0.265f, 0.5f, 0.022f, 0.045f, tint); Oval(0.735f, 0.5f, 0.022f, 0.045f, tint);
                        Line(0.27f, 0.42f, 0.41f, 0.31f, 0.018f, dark); Oval(0.42f, 0.31f, 0.026f, 0.02f, tint);
                        break;
                    default:            // someone new to the script
                        Shoulders(mid);
                        Oval(0.5f, 0.52f, 0.21f, 0.28f, mid);
                        Eyes(0.55f, 0.09f, 0.025f, ink);
                        Mouth(0.38f, 0.06f, open, ink);
                        break;
                }

                // An old screen: faint lines, and a frame in the speaker's colour.
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        Color c = px[y * Size + x] * (y % 6 < 2 ? 0.84f : 1f);
                        if (x < 3 || y < 3 || x >= Size - 3 || y >= Size - 3) c = tint;
                        c.a = 1f;
                        px[y * Size + x] = c;
                    }
                var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "Portrait " + who.id, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                t.SetPixels(px);
                t.Apply();
                px = null;
                return t;
            }
        }
    }
}
