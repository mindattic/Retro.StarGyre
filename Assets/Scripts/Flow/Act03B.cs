using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 26 to 30, the second half of act 3, HIGH WATER (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act03B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 26  THE NARROW SEA, boss THE JACKDAW
                // 27  TIDEFALL, boss THE GREAT MOUTH (hand-made already, in Levels; a case here would replace it)
                // 28  LONG GUT, boss GUT LOUSE (hand-made already, in Levels; a case here would replace it)
                // 29  RIG FIELD, boss THE BLACK TIDE (hand-made already, in Levels; a case here would replace it)
                // 30  SHIP GRAVEYARD, boss THE WRECKER (hand-made already, in Levels; a case here would replace it)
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
