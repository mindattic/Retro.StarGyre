using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 61 to 65, the first half of act 7, THE TOLL (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act07A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 61  EXACT CHANGE, boss EXACT CHANGE
                // 62  THE CUSTOMS SHED, boss THE INSPECTOR
                // 63  THE HOLDING PATTERN, boss THE ANCHOR
                // 64  MAST FOREST, boss THE REPEATER
                // 65  THE UNDERPASS, boss OVERSIZE LOAD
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
