using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 71 to 75, the first half of act 8, ORDER THREE (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act08A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 71  THE SPRING, boss MAINSPRING
                // 72  CABLE CANYON, boss THE SPLICER
                // 73  THE GOVERNOR, boss THE GOVERNOR
                // 74  THE GREASE PITS, boss THE OILER
                // 75  THE BEARING RACE, boss THE LOOSE ONE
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
