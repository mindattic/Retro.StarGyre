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
                case 76: return PatternStage.Level();
                case 77: return FlywheelStage.Level();
                case 78: return EscapementStage.Level();
                case 79: return AssemblyStage.Level();
                // 80  THE COGWORKS, boss THE RECKONER (hand-made already, in Levels; a case here would replace it)
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Fabricator>(79, "builds itself new weapons for every attack: rams, then cutting beams, then cannon");
            BossCatalog.Add<Duellists>(78, "two ships on one boom: what the blue one starts, the red one finishes from the far side a beat later");
            BossCatalog.Add<Maelstrom>(77, "throws a warhead off its rim, and the whole ring swings off centre until it settles");
            BossCatalog.Add<Cipher>(76, "shows small pierced plates in order, then throws the same holes at you full size as walls of light");
            BossCatalog.Add<Reckoner>(80, "its cannon arm calls twelve gun bays one after another round the ring, and three stay shut");
        }
    }
}
