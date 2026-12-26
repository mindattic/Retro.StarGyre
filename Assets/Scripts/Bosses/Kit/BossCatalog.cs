using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Which boss waits at the end of each of the hundred stages (RSG-T111). Nothing here is edited to add one: a boss is
    /// registered from its own act's file, so many hands can build bosses at once:
    /// <code>
    /// static class Act01Bosses
    /// {
    ///     [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    ///     static void Register() => BossCatalog.Add&lt;Turnstile&gt;(2, "quarter-turn bar arms");
    /// }
    /// </code>
    /// The signature is a few plain words for the one thing only this boss does; <see cref="Check"/> (-bossCheck) reports
    /// two bosses that claim the same one. A stage nobody has registered falls back to the boss its old sector ends with.
    /// </summary>
    public static class BossCatalog
    {
        public sealed class Entry
        {
            public int Stage;
            public Type Class;
            public string Signature;
            public Func<Boss> Make;
        }

        static readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>();

        public static void Add<T>(int stage, string signature) where T : KitBoss
        {
            if (entries.TryGetValue(stage, out Entry was) && was.Class != typeof(T))
                Debug.LogError($"[StarGyre] stage {stage} has two bosses: {was.Class.Name} and {typeof(T).Name}");
            entries[stage] = new Entry
            {
                Stage = stage, Class = typeof(T), Signature = signature,
                Make = () =>
                {
                    T boss = new GameObject(typeof(T).Name).AddComponent<T>();
                    boss.Stage = stage;
                    return boss;
                }
            };
        }

        /// <summary>What it is, without making it; null for the older ones (RSG-T295).</summary>
        internal static Type ClassOf(int stage) => entries.TryGetValue(stage, out Entry e) ? e.Class : null;

        /// <summary>Makes stage N's boss (1-based), or null when it has none yet.</summary>
        public static Func<Boss> For(int stage)
        {
            if (entries.TryGetValue(stage, out Entry e)) return e.Make;
            Campaign.Stage s = Campaign.StageAt(stage);
            return s == null || s.existing <= 0 ? null : OfSector(s.existing);
        }

        static Func<Boss> OfSector(int sector)
        {
            foreach (Step step in Levels.Sector(sector).Steps) if (step is BossStep b) return b.Make;
            return null;
        }

        /// <summary>Log the stages with no boss, and every class or signature that more than one stage uses.</summary>
        public static void Check()
        {
            var missing = new List<string>();
            var classes = new SortedDictionary<string, List<int>>();
            var signatures = new SortedDictionary<string, List<int>>();
            foreach (Campaign.Stage s in Campaign.Stages)
            {
                string type, signature = null;
                if (entries.TryGetValue(s.number, out Entry e)) { type = e.Class.Name; signature = e.Signature; }
                else
                {
                    Func<Boss> make = For(s.number);
                    if (make == null) { missing.Add(s.number.ToString()); continue; }
                    Boss b = make();        // the older bosses declare nothing: their class speaks for them
                    type = b.GetType().Name;
                    UnityEngine.Object.Destroy(b.gameObject);
                }
                Note(classes, type, s.number);
                if (signature == null) continue;
                string key = Key(signature);
                if (key.Length == 0) Debug.LogWarning($"[StarGyre] boss check: stage {s.number} ({type}) declares no signature");
                else Note(signatures, key, s.number);
            }
            int twice = Report("class", classes) + Report("signature", signatures);
            foreach (int stage in entries.Keys)
                if (Campaign.StageAt(stage) == null) Debug.LogWarning($"[StarGyre] boss check: {entries[stage].Class.Name} is for stage {stage}, which is not in the campaign");
            Debug.Log($"[StarGyre] boss check: {Campaign.Stages.Length - missing.Count} of {Campaign.Stages.Length} stages have a boss, {twice} used twice; none yet at: {(missing.Count == 0 ? "-" : string.Join(" ", missing))}");
        }

        static void Note(SortedDictionary<string, List<int>> into, string key, int stage)
        {
            if (!into.TryGetValue(key, out List<int> at)) into[key] = at = new List<int>();
            at.Add(stage);
        }

        static int Report(string what, SortedDictionary<string, List<int>> of)
        {
            int n = 0;
            foreach (var kv in of)
            {
                if (kv.Value.Count < 2) continue;
                n++;
                Debug.LogWarning($"[StarGyre] boss check: {what} \"{kv.Key}\" used at stages {string.Join(", ", kv.Value)}");
            }
            return n;
        }

        /// <summary>Same words, whatever the case, spacing or order.</summary>
        static string Key(string signature)
        {
            string[] words = signature.ToLowerInvariant().Split(new[] { ' ', '-', ',', '.', '_', '\'' }, StringSplitOptions.RemoveEmptyEntries);
            Array.Sort(words, StringComparer.Ordinal);
            return string.Join(" ", words);
        }
    }
}
