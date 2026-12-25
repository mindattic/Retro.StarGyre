using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 51 to 55, the first half of act 6, THE CALLED (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act06A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                // 51  RADIO SILENCE, boss THE HUSH
                // 52  THE ARRAY, boss THE BIG EAR
                // 53  BLACK LAB, boss THE WARDEN (hand-made already, in Levels; a case here would replace it)
                // 54  COLD STORAGE, boss SUBJECT NINE
                // 55  THE PILGRIM STAIR, boss THE OPEN HANDS
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<FacilityBoss>(53, "a mech on a roof rail whose four arms each guard a quarter of the ring, then a beam from its open chest");
        }
    }
}
