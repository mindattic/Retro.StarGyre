using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 46 to 50, the second half of act 5, FOUR WEATHERS (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act05B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 46  CALDERA, boss PYROCLAST (hand-made already, in Levels; a case here would replace it)
                // 47  THE OBSIDIAN STAIR, boss THE BELLOWS
                // 48  VERDANCE, boss THORNMOTHER (hand-made already, in Levels; a case here would replace it)
                // 49  CANOPY ROAD, boss THE STRANGLER
                // 50  THE WEATHERCOCK, boss THE WEATHERCOCK
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Thornmother>(48, "a jaw on a limb as long as the tunnel gapes, picks your lane, and lunges out to snap shut on it");
            BossCatalog.Add<Pyroclast>(46, "a vent on its shell swells white and lobs arcing bombs that leave burning pools on the ring");
        }
    }
}
