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
                case 47: return ObsidianShaft.Level();
                // 48  VERDANCE, boss THORNMOTHER (hand-made already, in Levels; a case here would replace it)
                case 49: return CanopyRoad.Level();
                case 50: return StormMast.Level();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Typhon>(50, "swings a boom to a quarter of the ring, lights it, fills it with lightning and leaves it burning, iced over or dark");
            BossCatalog.Add<Strangler>(49, "sets barbed limbs over the ring and drives them through as bars; shot young they come off, left to harden they stay for good");
            BossCatalog.Add<BlackDwarf>(47, "draws every ember in to its caged core, then blows them out as a ring of fire with one cool slice behind a seam in its ribs");
            BossCatalog.Add<Thornmother>(48, "a jaw on a limb as long as the tunnel gapes, picks your lane, and lunges out to snap shut on it");
            BossCatalog.Add<Pyroclast>(46, "a vent on its shell swells white and lobs arcing bombs that leave burning pools on the ring");
        }
    }
}
