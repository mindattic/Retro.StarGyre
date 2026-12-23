using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 36 to 40, the second half of act 4, SEVEN TIMES EIGHT (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act04B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 36  THE TUNING CUT, boss THE TUNER
                // 37  GLOWWORM FALLS, boss THE LACEMAKER
                // 38  DEEP HOLLOW, boss THE PITBOSS (hand-made already, in Levels; a case here would replace it)
                // 39  THE ORGAN PIPES, boss THE HURDY-GURDY
                // 40  THE LULL, boss THE LULLABY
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
