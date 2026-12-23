using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 91 to 95, the first half of act 10, THE SLOW (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act10A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 91  THE AMBER MILE, boss THE FLY IN AMBER
                // 92  YESTERDAY'S CANYON, boss THE HAYPENNY, EARLIER
                // 93  PRISM HALLS, boss KALEIDOSCOPE (hand-made already, in Levels; a case here would replace it)
                // 94  ELEVEN THOUSAND CALLS, boss THE ANSWERING MACHINE
                // 95  THE BRIDGE THAT WASN'T, boss THE LAST WINDER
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
