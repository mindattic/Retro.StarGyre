using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The way down (RSG-T193). After the third stage of every act the lane splits in two, and the two are one again before the seventh:
    /// each branch misses one of the middle stages. What is taken is kept in the save, and some of it is remembered in what is said later.
    /// A save with nothing chosen flies every stage, as before there was a choice.
    /// </summary>
    public static class Route
    {
        public const int None = 0, Main = 1, Other = 2;

        public sealed class Fork
        {
            public int Act;
            /// <summary>Stage numbers: the last one before the split, the one only the main lane passes, the one only the other does.</summary>
            public int After, OnMain, OnOther;
            public string Main, Other, Says;
            /// <summary>How the end of the campaign puts it; null where it is not brought up again.</summary>
            public string MainEnd, OtherEnd;
            public int Missed(int choice) => choice == Route.Main ? OnOther : choice == Route.Other ? OnMain : 0;
            public int Taken(int choice) => choice == Route.Main ? OnMain : choice == Route.Other ? OnOther : 0;
        }

        public static readonly Fork[] Forks =
        {
            new Fork { Act = 1, After = 3, OnMain = 4, OnOther = 5, Main = "Keep to the schedule", Other = "Answer the call",
                Says = "The viaducts are on schedule. A mining colony is calling from the other branch.",
                MainEnd = "You kept to the schedule, and the colony's call went unanswered.", OtherEnd = "You answered the colony's call, and its people came out." },
            new Fork { Act = 2, After = 13, OnMain = 16, OnOther = 15, Main = "Follow the marks", Other = "Go to the hulks",
                Says = "The pilot's marks go by the broken moon. The other branch has the prison hulks.",
                MainEnd = "You followed the marks, and left the prison hulks to their fleets.", OtherEnd = "You opened the prison hulks, and both fleets got their people back." },
            new Fork { Act = 3, After = 23, OnMain = 24, OnOther = 25, Main = "Take the short way", Other = "See why it turned",
                Says = "The kelp shaft is shorter. A dead leviathan lies in the other branch." },
            new Fork { Act = 4, After = 33, OnMain = 34, OnOther = 35, Main = "Go by the dust", Other = "Look for the team",
                Says = "The dust is quicker. A survey team was lost in the caves." },
            new Fork { Act = 5, After = 43, OnMain = 44, OnOther = 46, Main = "The river arches", Other = "The caldera harbour",
                Says = "Dray can lift people from the arches or the harbour, not from both.",
                MainEnd = "You cleared the river arches. The harbour was lost.", OtherEnd = "You cleared the caldera harbour. The arches were lost." },
            new Fork { Act = 6, After = 53, OnMain = 54, OnOther = 56, Main = "Search the lab", Other = "Follow the bells",
                Says = "There is one more level under the lab. Someone is ringing bells below it." },
            new Fork { Act = 7, After = 63, OnMain = 66, OnOther = 65, Main = "The scrap canyon", Other = "The freight road",
                Says = "Something is alive in the scrap canyon. Refugee ships wait at the freight road.",
                MainEnd = "You found the people living in the scrap canyon.", OtherEnd = "You took the refugee ships under the Cordon line." },
            new Fork { Act = 8, After = 73, OnMain = 75, OnOther = 76, Main = "Go as a pilot would", Other = "See its memory",
                Says = "A pilot would take the bearing race. The other way holds the machine's memory." },
            new Fork { Act = 9, After = 83, OnMain = 86, OnOther = 85, Main = "Take the circuit", Other = "Go where they see you",
                Says = "The circuit is shorter. From the wires, the Relay can see you." },
            new Fork { Act = 10, After = 93, OnMain = 94, OnOther = 96, Main = "Through the calls", Other = "The quiet way",
                Says = "One way is full of Holt's calls. The other is quiet.",
                MainEnd = "You heard every call she sent.", OtherEnd = "You took the quiet way down to him." },
        };

        public static Fork Of(int act) => System.Array.Find(Forks, f => f.Act == act);
        /// <summary>The split at the end of this stage (its number), or null.</summary>
        public static Fork At(int stage) => System.Array.Find(Forks, f => f.After == stage);

        public static int Chosen(Fork f) => Save.Own.lanes[f.Act - 1];

        /// <summary>Whether a lane can be picked now: the split has been reached, and neither branch flown on from it.</summary>
        public static bool Open(Fork f) => Save.Cleared(f.After - 1) && !Fixed(f) && !(Save.Cleared(f.OnMain - 1) && Save.Cleared(f.OnOther - 1));
        /// <summary>What was chosen has been flown, so it stands.</summary>
        public static bool Fixed(Fork f) { int c = Chosen(f); return c != None && Save.Cleared(f.Taken(c) - 1); }

        public static void Choose(Fork f, int lane)
        {
            if (Chosen(f) == lane) return;
            Save.Own.lanes[f.Act - 1] = lane;
            Save.Keep();
        }

        /// <summary>A run begun past a split that was never answered: the lane is the one the stage begun is on, or the main one. The map can still change it.</summary>
        internal static void Assume(int start)
        {
            foreach (Fork f in Forks)
                if (start >= f.After && start < Mathf.Max(f.OnMain, f.OnOther) && Chosen(f) == None && Save.Cleared(f.After - 1) && !Save.Cleared(f.OnMain - 1) && !Save.Cleared(f.OnOther - 1))
                    Choose(f, start + 1 == f.OnOther ? Other : Main);
        }

        // ---------------------------------------------------------------- the order the stages are flown in

        /// <summary>The stage flown after this one, by index, or -1 after the last.</summary>
        public static int After(int index) => After(index, Loadout.Live || Game.I == null || Game.I.State != Game.Mode.Playing ? Save.Own : null);

        internal static int After(int index, Holdings own)
        {
            int next = Levels.After(index);
            if (own == null || own.lanes == null) return next;
            foreach (Fork f in Forks)
            {
                if (f.Act > own.lanes.Length) break;
                // Not from the missed stage itself, nor for someone who has gone back to fly it.
                if (next >= 0 && next + 1 == f.Missed(own.lanes[f.Act - 1])) return Levels.After(next);
            }
            return next;
        }

        /// <summary>Whether the rendezvous comes between these two stages, by index: after every fifth, whichever lane passes it.</summary>
        public static bool Meets(int index, int next) => next > index && next / 5 > index / 5;

        // ---------------------------------------------------------------- what is remembered

        /// <summary>Whether a line with this condition is said: "1B" only if act 1's other lane was taken, "1A" the main one, "!1B" unless it was.</summary>
        public static bool Holds(string when)
        {
            if (string.IsNullOrEmpty(when)) return true;
            bool not = when[0] == '!';
            string s = not ? when.Substring(1) : when;
            if (s.Length < 2 || !int.TryParse(s.Substring(0, s.Length - 1), out int act)) return true;
            Fork f = Of(act);
            bool so = f != null && Loadout.Live && Chosen(f) == (s[s.Length - 1] == 'B' ? Other : Main);
            return so != not;
        }

        // ---------------------------------------------------------------- the split in flight

        /// <summary>The fork being offered now, for the HUD; null at any other time.</summary>
        public static Fork Offer { get; internal set; }
        /// <summary>Which side the ship is holding to, and how nearly that is chosen, 0 to 1.</summary>
        public static int Leaning { get; internal set; }
        public static float Settled { get; internal set; }
        /// <summary>How much of the offer shows, 0 to 1, as it comes and goes.</summary>
        public static float Shown { get; internal set; }
        internal static void Withdraw() { Offer = null; Leaning = None; Settled = Shown = 0f; }
    }
}
