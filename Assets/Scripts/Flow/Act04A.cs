using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 31 to 35, the first half of act 4, SEVEN TIMES EIGHT (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act04A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 31  THE PALE SHALLOWS, boss THE MOTHLIGHT
                // 32  THE HANGING STONES, boss THE SLEEPWALKER
                // 33  DREAMING NEBULA, boss THE ENDLESS WORM (hand-made already, in Levels; a case here would replace it)
                // 34  DEAD LETTERS, boss THE DEAD LETTER OFFICE
                // 35  MUSHROOM DARK, boss THE SOFT KING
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
