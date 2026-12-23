using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 86 to 90, the second half of act 9, NINE DAYS (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act09B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 86  THE LONG LAP, boss THE FAVOURITE
                // 87  THE DROWNED QUARTER, boss THE BURST MAIN
                // 88  STORMWALL, boss THUNDERHEAD (hand-made already, in Levels; a case here would replace it)
                // 89  THE EYE, boss THE EYE
                // 90  FARTHING FALLS, boss FINAL DEMAND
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
