using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 1 to 5, the first half of act 1, THE RIM (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act01A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 1  OUTER RELAY, boss RELAY WARDEN (hand-made already, in Levels; a case here would replace it)
                // 2  PENNY CANYON, boss TURNSTILE
                // 3  SHARD DRIFT, boss HOLLOW MAW (hand-made already, in Levels; a case here would replace it)
                // 4  THE LOW BRIDGES, boss THE SPANLAYER
                // 5  ROUND OLD BALDY, boss THE KNOCKER
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Turnstile>(2, "bar arms that ratchet round the ring in quarter turns");
            BossCatalog.Add<Spanlayer>(4, "girders laid until only a slot is left, then one across it");
        }
    }
}
