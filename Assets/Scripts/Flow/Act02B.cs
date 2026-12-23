using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 16 to 20, the second half of act 2, DOWNHILL WAR (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act02B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 16  THE MILL MOON, boss THE MILLSTONES
                // 17  THE NINE-FIFTEEN, boss THE NINE-FIFTEEN
                // 18  CRYSTAL NARROWS, boss THE GEODE
                // 19  THE WHITE FLAG, boss THE DRUMMER
                // 20  THE ARMISTICE, boss THE ARMISTICE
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
