using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 41 to 45, the first half of act 5, FOUR WEATHERS (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act05A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 41  FROSTFALL, boss RIMECLAW (hand-made already, in Levels; a case here would replace it)
                // 42  THE CREVASSE, boss THE ICEBREAKER
                // 43  AVALANCHE, boss WHITEOUT
                // 44  THE GLASS DESERT, boss THE SANDGLASS
                // 45  RIVER OF STONE, boss THE SLUICEGATE
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Rimeclaw>(41, "glazes over white and shrugs off everything, then breathes out a ring of frost whose one gap is where it lifts a claw aside");
        }
    }
}
