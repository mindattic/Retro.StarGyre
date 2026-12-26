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
                case 51: return RadioSilence.Stage();
                case 52: return ArrayStage.Stage();
                // 53  BLACK LAB, boss THE WARDEN (hand-made already, in Levels; a case here would replace it)
                case 54: return ColdStorage.Stage();
                case 55: return LongAscent.Stage();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<Hush>(51, "the sound goes and a folded wing stabs where your last shot came from");
            BossCatalog.Add<Listener>(52, "lamps close round its dish, then a wide beam narrows as it follows you");
            BossCatalog.Add<SubjectNine>(54, "parts in two, and the halves race round the ring both ways to meet on you");
            BossCatalog.Add<Colossus>(55, "two giant hands come through the whole ring; only between the fingers is safe");
            BossCatalog.Add<FacilityBoss>(53, "a mech on a roof rail whose four arms each guard a quarter of the ring, then a beam from its open chest");
        }
    }
}
