using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 81 to 85, the first half of act 9, NINE DAYS (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act09A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 81  ARRIVALS, boss THE HARBOURMASTER
                // 82  NEON MILE, boss HIGHWAY KING (hand-made already, in Levels; a case here would replace it)
                // 83  THE UNDERCITY, boss THE LANDLORD
                // 84  THE FALLEN MARKET, boss THE AUCTIONEER
                // 85  THE HIGH WIRES, boss THE BILLBOARD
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
