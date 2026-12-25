using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 76 to 80, the second half of act 8, ORDER THREE (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act08B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 76  PUNCHCARD, boss THE LOOM
                // 77  FLYWHEEL BRIDGE, boss THE FLYWHEEL
                // 78  THE ESCAPEMENT, boss TICK AND TOCK
                // 79  THE LAST FOREMAN, boss THE FOREMAN
                // 80  THE COGWORKS, boss THE RECKONER (hand-made already, in Levels; a case here would replace it)
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Reckoner>(80, "its cannon arm calls twelve gun bays one after another round the ring, and three stay shut");
        }
    }
}
