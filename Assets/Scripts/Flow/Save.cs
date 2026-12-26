using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Saved progress (RSG-T109): which stages were cleared and the best score made in each, kept in PlayerPrefs.
    /// Stages are saved under their number in the campaign script, not their place in <see cref="Levels"/>, so the
    /// marks stay on the right stage as new ones are added between the old. The hi score keeps the key it always had.
    /// </summary>
    public static class Save
    {
        [Serializable] sealed class Mark { public int stage, best; public bool cleared; }
        [Serializable] sealed class Data { public int version = 1; public long played; public bool begun; public List<Mark> stages = new List<Mark>(); public Holdings own = new Holdings(); }

        const string HiKey = "stargyre.hiscore", FirstKey = "stargyre.progress", SlotKey = "stargyre.slot";
        // The first slot is where the only save used to be, so a game from before there were slots is still there (RSG-T182).
        static string KeyOf(int slot) => slot == 0 ? FirstKey : FirstKey + "." + (slot + 1);
        static string Key => KeyOf(Slot);
        static string BackupKey => Key + ".unreadable";

        static Data data;
        static readonly Dictionary<int, Mark> marks = new Dictionary<int, Mark>();
        /// <summary>The self-test and the tour show progress but never write it over the player's own.</summary>
        static bool preview;

        // ---------------------------------------------------------------- the sectors as campaign stages

        public sealed class Sector { public int Index, Stage, Act; public string Name; public Color Accent; }
        public sealed class Page { public int Act; public string Title, Region; public readonly List<Sector> Sectors = new List<Sector>(); }

        static Sector[] sectors;
        static List<Page> pages;

        /// <summary>Every sector in the build, with the stage and act it is in the campaign script.</summary>
        public static Sector[] Sectors { get { Map(); return sectors; } }
        /// <summary>One page per act that has sectors, in flying order.</summary>
        public static List<Page> Pages { get { Map(); return pages; } }

        static void Map()
        {
            if (sectors != null && sectors.Length == Levels.Count) return;
            sectors = new Sector[Levels.Count];
            pages = new List<Page>();
            bool whole = Levels.Count == Campaign.Stages.Length;   // the full campaign is built: sector n is stage n
            for (int i = 0; i < sectors.Length; i++)
            {
                Campaign.Stage st;
                Color? accent = null;
                string name = null;
                if (whole) st = Campaign.StageAt(i + 1);
                else
                {
                    LevelDef l = Levels.Get(i);
                    name = l.Name;
                    accent = l.Theme.Accent;
                    st = Array.Find(Campaign.Stages, s => s.title == name);
                }
                int act = st != null ? st.act : i > 0 ? sectors[i - 1].Act : 1;
                sectors[i] = new Sector
                {
                    Index = i, Act = act,
                    Stage = st != null ? st.number : 1000 + i,   // not in the script: a number no stage has
                    Name = name ?? st?.title ?? "STAGE " + (i + 1),
                    Accent = accent ?? st?.palette?.Accent ?? Color.cyan,
                };
                Page page = pages.Find(p => p.Act == act);
                if (page == null)
                {
                    Campaign.Act a = Campaign.ActOf(act);
                    pages.Add(page = new Page { Act = act, Title = a != null ? a.title : "ACT " + act, Region = a != null ? a.region : "" });
                }
                page.Sectors.Add(sectors[i]);
            }
        }

        // ---------------------------------------------------------------- progress

        public const int Slots = 3;
        static int slot = -1;
        /// <summary>The save being played, 0 to 2.</summary>
        public static int Slot => slot >= 0 ? slot : (slot = Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 0), 0, Slots - 1));

        /// <summary>What a save holds, for the load screen; null when the slot is empty.</summary>
        public sealed class Summary { public int Cleared, Reached; public long Score; public DateTime? Played; }

        public static Summary Peek(int which)
        {
            Data d;
            if (which == Slot && (preview || data != null)) { Load(); d = data; }
            else
            {
                string json = PlayerPrefs.GetString(KeyOf(which), "");
                if (string.IsNullOrEmpty(json)) return null;
                try { d = JsonUtility.FromJson<Data>(json); } catch (Exception) { return null; }
            }
            if (d == null || (!d.begun && (d.stages == null || d.stages.Count == 0))) return null;
            var s = new Summary { Played = d.played > 0 ? new DateTime(d.played, DateTimeKind.Utc).ToLocalTime() : (DateTime?)null };
            var cleared = new HashSet<int>();
            if (d.stages != null) foreach (Mark m in d.stages) { s.Score += m.best; if (m.cleared) { s.Cleared++; cleared.Add(m.stage); } }
            // The stage it would go on from: the next one built after the last cleared.
            for (int i = Levels.Count - 1; i >= 0; i--)
                if (cleared.Contains(Sectors[i].Stage)) { int next = Route.After(i, d.own); s.Reached = next < 0 ? i : next; break; }
            return s;
        }

        /// <summary>Play from this save.</summary>
        public static void Use(int which)
        {
            Settle();
            slot = Mathf.Clamp(which, 0, Slots - 1);
            if (preview) return;
            data = null;
            if (SelfTest.Active) return;
            PlayerPrefs.SetInt(SlotKey, slot);
            PlayerPrefs.Save();
        }

        /// <summary>Start this save again from nothing.</summary>
        public static void Begin(int which)
        {
            Use(which);
            data = new Data { begun = true };
            owed = false;
            marks.Clear();
            Write();
        }

        static void Write()
        {
            if (SelfTest.Active || preview) return;
            data.played = DateTime.UtcNow.Ticks;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        static void Load()
        {
            if (data == null) Read(PlayerPrefs.GetString(Key, ""));
        }

        static void Read(string json)
        {
            data = null;
            try { data = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<Data>(json); }
            catch (Exception e)
            {
                Debug.LogWarning("[StarGyre] saved progress is unreadable, kept aside: " + e.Message);
                PlayerPrefs.SetString(BackupKey, json);
            }
            data ??= new Data();
            data.stages ??= new List<Mark>();
            data.own ??= new Holdings();
            data.own.Mend();
            marks.Clear();
            foreach (Mark m in data.stages) marks[m.stage] = m;
        }

        // ---------------------------------------------------------------- salvage, what it bought, and the lanes taken (RSG-T193)

        static bool owed;
        public static Holdings Own { get { Load(); return data.own; } }
        /// <summary>Salvage picked up: written with the stage's score, or by <see cref="Settle"/>.</summary>
        public static void Gain(int shards) { Own.shards += shards; owed = true; }
        /// <summary>Write what has just been changed.</summary>
        public static void Keep() { Load(); owed = false; Write(); }
        /// <summary>Write salvage that isn't in the save yet.</summary>
        public static void Settle() { if (owed) Keep(); }

        static Mark MarkOf(int index)
        {
            Load();
            return index >= 0 && index < Sectors.Length && marks.TryGetValue(Sectors[index].Stage, out Mark m) ? m : null;
        }

        public static bool Cleared(int index) => MarkOf(index)?.cleared ?? false;
        public static int Best(int index) => MarkOf(index)?.best ?? 0;

        /// <summary>The furthest sector reached: the next one built after the last cleared, or the last of all.</summary>
        public static int Furthest
        {
            get
            {
                for (int i = Levels.Count - 1; i >= 0; i--) if (Cleared(i)) { int next = Route.After(i, data.own); return next < 0 ? i : next; }
                return 0;
            }
        }

        /// <summary>There is a run to pick up: something is cleared, and the campaign isn't finished.</summary>
        public static bool CanContinue { get { Load(); return (Furthest > 0 || data.begun) && !Cleared(Furthest); } }

        /// <summary>Points made in one sector, on clearing it or on the run ending there. Best scores only go up.</summary>
        public static void Record(int index, int points, bool cleared)
        {
            if (index < 0 || index >= Sectors.Length || SelfTest.Active || preview) return;
            if (!cleared && points <= 0) return;
            Put(index, points, cleared);
            Write();
        }

        static void Put(int index, int points, bool cleared)
        {
            Mark m = MarkOf(index);
            if (m == null)
            {
                m = new Mark { stage = Sectors[index].Stage };
                data.stages.Add(m);
                marks[m.stage] = m;
            }
            m.best = Mathf.Max(m.best, points);
            m.cleared |= cleared;
        }

        /// <summary>Pretend the first so many sectors are cleared, for looking at the screens; nothing is saved.</summary>
        public static void Preview(int cleared)
        {
            preview = true;
            data = new Data();
            marks.Clear();
            for (int i = 0; i < Mathf.Min(cleared, Levels.Count); i++) if (Levels.Built(i)) Put(i, 8000 + i * 4370, true);
            Read(JsonUtility.ToJson(data));   // through the saved form, so a look at the screens checks that too
        }

        // ---------------------------------------------------------------- hi score

        public static int HiScore => PlayerPrefs.GetInt(HiKey, 0);

        /// <summary>Keep the hi score; one already saved is never lowered.</summary>
        public static void KeepHi(int score)
        {
            if (score > HiScore) PlayerPrefs.SetInt(HiKey, score);
            PlayerPrefs.Save();
        }
    }
}
