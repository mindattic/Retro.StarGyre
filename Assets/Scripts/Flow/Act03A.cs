using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 21 to 25, the first half of act 3, HIGH WATER (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act03A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 21  THE SPILL, boss THE DROWNED BELL
                // 22  REEF RUN, boss OLD PUFFER
                // 23  THE KELP STAIR, boss THE MANTLE
                // 24  THE SUNKEN CAUSEWAY, boss THE FERRYMAN
                // 25  WHALEFALL, boss THE PALLBEARER
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
        }
    }
}
