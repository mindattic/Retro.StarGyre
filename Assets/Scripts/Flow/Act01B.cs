using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 6 to 10, the second half of act 1, THE RIM (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act01B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 6: return Act01A.Stage(6);      // built with the first half (RSG-T124)
                // 7  SKIMMER'S GAP, boss THE SECOND HELPING
                // 8  SNAKE CUT, boss THE PLOUGH
                // 9  THE LAST LIGHTHOUSE, boss THE LAMPLIGHTER
                // 10  FURNACE GATE, boss GATE ENGINE (hand-made already, in Levels; a case here would replace it)
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Plough>(8, "comes through as a blade filling the ring but for one notch");
        }
    }
}
