using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 56 to 60, the second half of act 6, THE CALLED (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act06B
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 56: return BellShaft.Level();
                case 57: return StainedVoidStage.Level();
                case 58: return CatacombsStage.Level();
                case 59: return ConfessionStage.Level();
                case 60: return ChoirStage.Level();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Firebrand>(56, "swings the shaft on a cable, lighting burners one by one until they all flare but the one you shot out");
            BossCatalog.Add<Sunlance>(57, "twelve lance wings in four colours, and the colour its lens settles on turns as hard as stone");
            BossCatalog.Add<Charon>(58, "opens a casemate a stroke and never stops firing it, until the first runs dry straight across from you");
            BossCatalog.Add<Shepherd>(59, "shapes the plates of its horn to the wall of sound it is about to speak, open at every node");
            BossCatalog.Add<TheChoir>(60, "eight gunships in canon, each repeating the leader's phrase one place further on");
        }
    }
}
