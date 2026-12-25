using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 66 to 70, the second half of act 7, THE TOLL (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act07B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 66  DEBTORS' CANYON, boss THE BAILIFF
                // 67  THE MINT, boss THE ASSAYER
                // 68  WRONG WINDOW, boss RED TAPE
                // 69  NO STOPPING, boss COMPOUND INTEREST
                // 70  IRON CITADEL, boss CITADEL CORE (hand-made already, in Levels; a case here would replace it)
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<CitadelCore>(70, "a crown of eight armour petals that turns back on itself and twists each spiral the other way");
        }
    }
}
