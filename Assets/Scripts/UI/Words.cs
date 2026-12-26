using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The game's words in the player's language (RSG-T318). The English in the code and the script is the key; the other languages are
    /// flat tables in Resources/Words, and what a table lacks is shown in English. Text is looked up where it is drawn, so the language
    /// changes at once. A key in capitals is a title: its translation is written as a sentence would have it, and set in capitals here.
    /// A key can say what it is about before a bar, "Frame rate|Screen", where one English word has two meanings. tools/words.py lists
    /// every key and checks the tables.
    /// </summary>
    public static class Words
    {
        public const int Auto = -1, English = 0, Spanish = 1, French = 2, Korean = 3;
        const int Stretched = 4;        // not a language: English with accents and a third longer, to see what a screen does with it
        static readonly string[] files = { "en", "es", "fr", "ko", "long" };
        static readonly string[] own = { "English", "Español", "Français", "한국어", "Stretched" };

        static int asked = int.MinValue, now;
        static readonly Dictionary<string, string> table = new Dictionary<string, string>(), shown = new Dictionary<string, string>();

        /// <summary>The language on screen: the player's, or with Auto the system's when there is a table for it.</summary>
        public static int Language
        {
            get
            {
                Flags();
                int want = forced ?? Tuning.D.language;
                if (want == asked) return now;
                asked = want;
                now = want < 0 || want >= files.Length ? Systems() : want;
                shown.Clear();
                table.Clear();
                if (now != English && now != Stretched)
                {
                    var text = Resources.Load<TextAsset>("Words/" + files[now]);
                    if (text == null) Debug.LogWarning("[StarGyre] no words for " + files[now]);
                    else Read(text.text, table);
                }
                return now;
            }
        }

        static int Systems()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Spanish: return Spanish;
                case SystemLanguage.French: return French;
                case SystemLanguage.Korean: return Korean;
                default: return English;
            }
        }

        /// <summary>The choice as the Options page shows it: each language by its own name.</summary>
        public static string Choice
        {
            get
            {
                int at = Language, d = Tuning.D.language;
                return forced == null && (d < 0 || d > Korean) ? Of("Auto") + " (" + own[at] + ")" : own[at];
            }
        }

        public static void Nudge(int way)
        {
            const int all = Korean + 2;
            forced = null;
            Tuning.D.language = (Mathf.Clamp(Tuning.D.language, Auto, Korean) + 1 + way + all) % all - 1;
        }

        /// <summary>How fast text can be read beside English, letter for letter: a Korean one is a whole syllable.</summary>
        public static float Pace => Language == Korean ? 0.5f : 1f;

        // ---------------------------------------------------------------- looking up

        /// <summary>What to show for this English. Numbers in it need no key of their own: "STAGE 14" is looked up as "STAGE {0}".</summary>
        public static string Of(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            int lang = Language;
            if (lang == English && missing == null && english.IndexOf('|') < 0) return english;
            if (shown.TryGetValue(english, out string s)) return s;
            if (!Worded(english)) return english.IndexOf(',') < 0 ? english : Refill(english);
            if (shown.Count > 3000) shown.Clear();
            return shown[english] = Make(english);
        }

        /// <summary>The same with values put in for {0}, {1}. A translation may give one form for one and another for more, with || between.</summary>
        public static string Of(string english, params object[] values) => Fill(Of(english), Plain(english), values);

        /// <summary>A line of speech or a paragraph: only ever itself, whatever numbers are in it.</summary>
        public static string Line(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            if (Language == English && missing == null) return english;
            if (Find(english, out string v)) return v;
            Miss(english);
            return english;
        }

        /// <summary>A title out of capitals; null when there is no translation of it.</summary>
        public static string Title(string english)
        {
            if (string.IsNullOrEmpty(english) || Language == English && missing == null) return null;
            if (Find(english, out string v)) return v;
            Miss(english);
            return null;
        }

        static string Make(string english)
        {
            if (Find(english, out string v)) return Cased(english, v);
            if (english.IndexOf('{') < 0 && Digit(english))
            {
                string key = Bare(english, numbers);
                if (Find(key, out v)) return Fill(Cased(key, v), Plain(key), numbers.ToArray());
                Miss(key);
                return Plain(english);
            }
            Miss(english);
            return Plain(english);
        }

        static bool Find(string key, out string v)
        {
            if (now == Stretched) { v = Stretch(Plain(key)); return true; }
            return table.TryGetValue(key, out v) && !string.IsNullOrEmpty(v);
        }

        static string Plain(string key) { int at = key.IndexOf('|'); return at < 0 ? key : key.Substring(at + 1); }

        static string Cased(string key, string v)
        {
            foreach (char c in key) if (char.IsLower(c)) return v;
            return v.ToUpperInvariant();
        }

        static string Fill(string text, string english, object[] values)
        {
            int cut = text.IndexOf("||", StringComparison.Ordinal);
            if (cut >= 0)
            {
                long n = 0;
                foreach (object o in values) if (long.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out n)) break;
                bool one = now == French ? n < 2 : n == 1;
                text = one ? text.Substring(0, cut) : text.Substring(cut + 2);
            }
            try { return string.Format(CultureInfo.InvariantCulture, text, values); }
            catch (FormatException) { return string.Format(CultureInfo.InvariantCulture, english, values); }
        }

        // ---------------------------------------------------------------- numbers in the text

        static readonly List<object> numbers = new List<object>();

        /// <summary>Two letters or more: "x4", "+250" and a key's own name are nobody's to translate.</summary>
        static bool Worded(string s) { int n = 0; foreach (char c in s) if (char.IsLetter(c) && ++n > 1) return true; return false; }
        static bool Digit(string s) { foreach (char c in s) if (c >= '0' && c <= '9') return true; return false; }

        /// <summary>The text with {0}, {1} where its numbers were. tools/words.py does the same.</summary>
        static string Bare(string s, List<object> found)
        {
            found.Clear();
            var b = new StringBuilder();
            for (int i = 0; i < s.Length;)
            {
                if (s[i] < '0' || s[i] > '9') { b.Append(s[i++]); continue; }
                int from = i;
                while (i < s.Length && (s[i] >= '0' && s[i] <= '9' || s[i] == ',' && i + 1 < s.Length && s[i + 1] >= '0' && s[i + 1] <= '9')) i++;
                b.Append('{').Append(found.Count).Append('}');
                found.Add(Regroup(s.Substring(from, i - from)));
            }
            return b.ToString();
        }

        static string Regroup(string n) => n.IndexOf(',') >= 0 && long.TryParse(n.Replace(",", ""), out long v) ? Number(v) : n;

        static string Refill(string s) { string bare = Bare(s, numbers); return string.Format(CultureInfo.InvariantCulture, bare, numbers.ToArray()); }

        /// <summary>12,345 in English and Korean; 12 345 in French and in Spanish, where four figures stand together.</summary>
        public static string Number(long n)
        {
            int lang = Language;
            if (lang == Spanish && n > -10000 && n < 10000) return n.ToString(CultureInfo.InvariantCulture);
            string s = n.ToString("N0", CultureInfo.InvariantCulture);
            return lang == Spanish || lang == French ? s.Replace(',', '\u00a0') : s;
        }

        static readonly string[] mois = { "janv.", "févr.", "mars", "avr.", "mai", "juin", "juill.", "août", "sept.", "oct.", "nov.", "déc." };
        static readonly string[] meses = { "ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sept", "oct", "nov", "dic" };

        public static string Date(DateTime d)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            switch (Language)
            {
                case Spanish: return d.Day + " " + meses[d.Month - 1] + " " + d.Year + ", " + d.ToString("HH:mm", c);
                case French: return (d.Day == 1 ? "1er" : d.Day.ToString(c)) + " " + mois[d.Month - 1] + " " + d.Year + ", " + d.ToString("HH:mm", c);
                case Korean: return d.Year + "년 " + d.Month + "월 " + d.Day + "일 " + d.ToString("HH:mm", c);
                default: return d.ToString("d MMM yyyy, HH:mm", c);
            }
        }

        // ---------------------------------------------------------------- for the makers

        static bool flagged;
        static int? forced;             // -language es: this run only
        static string missing;          // -wordsMissing FILE: every key asked for and not in the table (in English, every key), one a line
        static readonly HashSet<string> missed = new HashSet<string>();

        static void Flags()
        {
            if (flagged) return;
            flagged = true;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-language") { int at = Array.IndexOf(files, args[i + 1]); if (at >= 0) forced = at; }
                if (args[i] != "-wordsMissing") continue;
                missing = args[i + 1];
                try { File.WriteAllText(missing, ""); }
                catch (Exception e) { Debug.LogWarning("[StarGyre] can't write " + missing + ": " + e.Message); missing = null; }
            }
        }

        static void Miss(string key)
        {
            if (missing == null || !missed.Add(key)) return;
            try { File.AppendAllText(missing, key.Replace("\n", "\\n") + "\n"); }
            catch (IOException) { }
        }

        static string Stretch(string s)
        {
            var b = new StringBuilder(s.Length * 2);
            foreach (char c in s) b.Append(c == 'e' ? 'é' : c == 'n' ? 'ñ' : c == 'a' ? 'à' : c == 'E' ? 'É' : c);
            for (int i = 0, more = Mathf.CeilToInt(s.Length * 0.33f); i < more; i++) b.Append(i % 7 == 0 ? ' ' : 'o');
            return b.ToString();
        }

        /// <summary>A flat JSON object of strings.</summary>
        static void Read(string json, Dictionary<string, string> into)
        {
            int i = 0;
            string key = null;
            while (i < json.Length)
            {
                if (json[i] != '"') { i++; continue; }
                var b = new StringBuilder();
                for (i++; i < json.Length && json[i] != '"'; i++)
                {
                    if (json[i] != '\\' || i + 1 >= json.Length) { b.Append(json[i]); continue; }
                    char c = json[++i];
                    if (c == 'n') b.Append('\n');
                    else if (c == 't') b.Append('\t');
                    else if (c == 'u' && i + 4 < json.Length && int.TryParse(json.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code)) { b.Append((char)code); i += 4; }
                    else b.Append(c);
                }
                i++;
                if (key == null) key = b.ToString();
                else { into[key] = b.ToString(); key = null; }
            }
        }
    }
}
