using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 56 to 60, the second half of act 6, THE CALLED (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act06B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 56  BELL ALLEY, boss THE CANDLEMAN
                // 57  THE COLOURED DARK, boss THE ROSE WINDOW
                // 58  CATACOMB TURN, boss THE RELIQUARY
                // 59  THE LONG CONFESSION, boss THE PULPIT
                // 60  THE CHOIR, boss THE CHOIR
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
