using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Campaign stages 61 to 65, the first half of act 7, THE TOLL (RSG-T120). Everything about them is wired from
    /// here, bosses included, so building one edits no shared file. Build a stage with <see cref="StageKit"/>; until it
    /// has a case below, the campaign flies on to the next stage that is built.
    /// </summary>
    public static class Act07A
    {
        /// <summary>The stage by its campaign number, or null while it isn't built.</summary>
        public static LevelDef Stage(int number)
        {
            switch (number)
            {
                case 61: return CheckpointStage.Level();
                case 62: return ImpoundStage.Level();
                case 63: return HoldingLanes.Stage();
                case 64: return RedMasts.Stage();
                case 65: return UnderpassStage.Level();
                default: return null;
            }
        }

        /// <summary>One BossCatalog.Add&lt;TheBoss&gt;(stage, "its signature in a few words") for each boss.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBosses()
        {
            BossCatalog.Add<SignalShip>(64, "sends the same ring volley three times, and each time the gap is half as wide");
            BossCatalog.Add<Inquisitor>(62, "sweeps a searching beam round the ring and fires on whoever moves while it is on them");
            BossCatalog.Add<Juggernaut>(65, "brakes, folds at its coupling and swings its gun hull right round the ring like a gate");
            BossCatalog.Add<TetherShip>(63, "runs its anchor down the middle of the lane, so nobody can roll across, and puts four flukes out across the ring that turn");
            BossCatalog.Add<Barricade>(61, "hurls one huge armour plate that unfolds as it tumbles and slams down flat across half the ring");
        }
    }
}
