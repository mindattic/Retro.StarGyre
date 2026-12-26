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
                case 66: return ScrapCanyonStage.Level();
                case 67: return SmelterStage.Level();
                case 68: return KillZoneStage.Level();
                case 69: return NoStopping.Level();
                // 70  IRON CITADEL, boss CITADEL CORE (hand-made already, in Levels; a case here would replace it)
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Enforcer>(66, "shuts the ring a slice at a time with red cables; shoot them through before they pull taut");
            BossCatalog.Add<Crucible>(67, "fills one of its two hanging vats so the ring tilts down to that side, and pours it there; the pin it balances on is bare as it swings past level");
            BossCatalog.Add<GridWalker>(68, "walks round the ring drawing a wall of laser behind it; when the coils run dry its emitter hub is bare");
            BossCatalog.Add<CitadelCore>(70, "a crown of eight armour petals that turns back on itself and twists each spiral the other way");
        }
    }
}
