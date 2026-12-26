using System.Collections;
using UnityEngine;

namespace StarGyre
{
    // What a flight through the campaign has and a boss fight, the tour and the self-test do without (RSG-T193).
    public sealed partial class Game
    {
        /// <summary>Whether salvage, the rendezvous and the forks count in what is being flown.</summary>
        public bool Voyage => SelfTest.Voyage || (!bossOnly && !SelfTest.Active);

        /// <summary>The crossing about to begin has the rendezvous in it.</summary>
        bool meeting;

        // ---------------------------------------------------------------- where the lane splits

        const float SplitLeast = 2f, SplitMost = 15f, SplitHold = 1.2f, SplitLinger = 3f;

        /// <summary>
        /// The radio puts the choice; the ship settles it by keeping to one side of the ring. Left alone, the main lane is taken. Nothing
        /// is asked if it was chosen on the map, or has been flown already.
        /// </summary>
        IEnumerator Split(int index)
        {
            Route.Fork f = Route.At(index + 1);
            if (f == null || Route.Chosen(f) != Route.None) yield break;
            while (!Player.Alive) yield return null;
            Radio.I.Say("fork");
            Route.Offer = f;
            int picked = Route.None;
            float t = 0f, quiet = 0f, from = Player.Angle;
            bool steered = false;
            while (picked == Route.None && t < SplitMost && quiet < SplitLinger)
            {
                yield return null;
                float dt = Time.deltaTime;
                t += dt;
                quiet = Radio.I.Speaking ? 0f : quiet + dt;
                Route.Shown = Mathf.MoveTowards(Route.Shown, 1f, dt * 2.5f);
                // Where the ship happened to be is no answer: it has to have been flown there.
                if (Player.Rolling || Mathf.Abs(Tunnel.Delta(from, Player.Angle)) > 0.25f) steered = true;
                float x = Mathf.Cos(Player.Angle);
                int side = !steered || Player.Rolling || Mathf.Abs(x) < 0.45f ? Route.None : x < 0f ? Route.Main : Route.Other;
                if (side != Route.Leaning) { Route.Leaning = side; Route.Settled = 0f; }
                if (side == Route.None || t < SplitLeast) continue;
                Route.Settled = Mathf.Min(1f, Route.Settled + dt / SplitHold);
                quiet = 0f;
                if (Route.Settled >= 1f) picked = side;
            }
            if (picked == Route.None) picked = Route.Main;
            else AudioHub.I.Play(Sfx.Select, 0.4f);
            Route.Leaning = picked;
            Route.Settled = 1f;
            Route.Choose(f, picked);
            Radio.I.Say(picked == Route.Main ? "forkA" : "forkB");
            for (float left = 0.9f; left > 0f; left -= Time.deltaTime) { Route.Shown = Mathf.Clamp01(left * 2.5f); yield return null; }
            Route.Withdraw();
        }

        // ---------------------------------------------------------------- the rendezvous

        /// <summary>The menu of the rendezvous is up: she flies on, but nothing is steered.</summary>
        public bool Docked => Rendezvous.I != null && Rendezvous.I.Docked;

        IEnumerator Meet(int next) => Rendezvous.I.Run(Crossing.I, next / 5);

        /// <summary>One more ship, or one fewer, as the spare is fitted or taken off in the middle of a run.</summary>
        internal void Spare(int by) => Lives = Mathf.Max(1, Lives + by);

        /// <summary>Straight to the rendezvous after this stage, and on into the next (-rendezvous). Kept out of the save.</summary>
        internal void StartRendezvous(int stage)
        {
            NewRun(true);
            campaign = StartCoroutine(OneRendezvous(stage));
        }

        IEnumerator OneRendezvous(int stage)
        {
            Save.Own.shards = Mathf.Max(Save.Own.shards, 400);      // never written: see Save.Write
            LevelIndex = stage - 1;
            Level = Levels.Get(LevelIndex);
            Progress01 = 1f;
            ApplyTheme(Level.Theme);
            yield return Wait(2f);
            int next = Route.After(LevelIndex);
            if (next >= 0)
            {
                meeting = true;
                yield return Cross(Levels.Get(next), next, false);
                LevelIndex = next;
                Level = Levels.Get(next);
                Progress01 = 0f;
                yield return Wait(6f);
            }
            campaign = null;
            ToTitle();
        }
    }
}
