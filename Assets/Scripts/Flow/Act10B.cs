using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 96 to 100, the second half of act 10, THE SLOW (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act10B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 96  WHAT FELL FIRST, boss THE EEL'S MOTHER
                // 97  THE THROAT, boss THE LONG BOAT
                // 98  THE LAST RING, boss THE CALIPER
                // 99  OUTSTANDING BALANCE, boss THE COMPTROLLER
                // 100  EVENT HORIZON, boss THE STARGYRE (hand-made already, in Levels; a case here would replace it)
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
