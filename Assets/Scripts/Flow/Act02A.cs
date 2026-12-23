using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 11 to 15, the first half of act 2, DOWNHILL WAR (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act02A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 11  GLASS FRONT, boss THE GLASS MARSHAL (hand-made already, in Levels; a case here would replace it)
                // 12  NO MAN'S CANYON, boss THE HEDGEHOG
                // 13  BROKEN ARCH, boss THE SAPPER
                // 14  THE PRISON HULKS, boss THE TURNKEY
                // 15  THE FLAK GARDEN, boss THE LAST WORD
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
