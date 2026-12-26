using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Kinds that are worth more together, and which stage sends which (RSG-T312). This is the one place that says so. Stages are still
    /// written in their Act files; when Levels makes one, Fit adds what the table gives it to its waves, and takes out about as many of
    /// the plain ships as it puts in, so a wave is no more to draw than it was.
    /// </summary>
    public static class Squads
    {
        public sealed class Squad
        {
            public string Name, Also, Idea;
            /// <summary>1 to 5: how much there is to keep in mind at once.</summary>
            public int Grade;
        }

        static readonly Dictionary<string, Squad> all = new Dictionary<string, Squad>();
        public static IEnumerable<Squad> All => all.Values;

        static void Add(string name, int grade, string also, string idea) => all.Add(name, new Squad { Name = name, Grade = grade, Also = also, Idea = idea });

        static Squads()
        {
            Add("PowderRun", 1, "FuelBarge FuelBarge", "Two barges drift in through the formation: let the ships close up round one, then shoot it.");
            Add("Convoy", 2, "Train FuelBarge", "A barge under escort. Its blast breaks the train in two or three, and every piece fights on.");
            Add("Overwatch", 2, "ShieldBearer Sniper", "The bearer keeps its plates between you and the rifle. Go round, or hit it as it opens to fire.");
            Add("HallOfMirrors", 2, "Reflector Antipode", "One is always across the ring from you, the other sends your fire back: roll, look, then shoot.");
            Add("FenceRun", 2, "Tether Charger", "The cable tells you where not to be and the charger comes down where you went.");
            Add("Baton", 2, "Conductor ShieldBearer", "Every gun fires on one beat from behind the plates. Kill the conductor and they lose the time.");
            Add("Undertow", 3, "Tractor Homer", "Slow missiles, while something pulls you off the line you chose.");
            Add("RimWatch", 3, "RimRunner Searcher", "Keep moving with the runners and out of the light.");
            Add("Doubles", 3, "Revenant Slinger", "One flies where you have been and the disc comes round the other way: don't double back.");
            Add("Reckoning", 3, "Avenger Swarm", "Every drone you kill loads the Avenger. Kill it first, or have a gap ready.");
            Add("Whiteout", 3, "Jammer Swarm", "A swarm you can't see until it is on its way.");
            Add("IronTrain", 3, "Train RepairTender", "It is welded up again behind you. Cut the tender out first.");
            Add("Crossfire", 4, "Ricochet Lancer", "Five points on the ring in turn, and a line that follows you between them.");
            Add("Dragnet", 4, "Searcher NetCaster", "The light herds you, the net waits.");
            Add("SiegeLine", 4, "Seeder Reflector", "Follow the charges round as they go off, with nothing in the way but your own fire.");
            Add("Hospital", 4, "Carrier RepairTender", "What the carrier sends out, the tender armours.");
            Add("Ransom", 5, "Carrier FuelBarge ShieldBearer", "A capital ship behind plates, with its own fuel beside it. Get to the fuel.");
            Add("Vanguard", 5, "Conductor Reflector RepairTender", "The beat, the mirror and the mender, each covering for the others.");
            Add("Masterwork", 5, "Revenant Antipode Avenger", "Where you were, where you aren't, and all you have done to them.");
        }

        // Stage: which of its waves, counted from 0 in the order the stage is written, gets which squad or kinds ("+" joins two). It is
        // added to what the stage itself sends. One new idea at a time to stage 5; to 30 each kind is met alone first and then in company;
        // after that by what suits the place. A new kind's first stage is where its name first stands here.
        static readonly string[] Table =
        {
            "1 3:FuelBarge", "2 2:Antipode", "3 1:Train", "4 2:Searcher", "5 2:Revenant",
            "6 1:Conductor 2:Train", "7 1:PowderRun 2:Slinger", "8 1:Antipode 2:Convoy", "9 1:Searcher 2:Reflector", "10 0:Conductor 1:RimRunner 2:Overwatch",
            "11 1:HallOfMirrors 3:Tractor", "12 0:Seeder", "13 2:Baton", "14 0:Revenant", "16 1:Ricochet 2:Convoy", "17 1:Convoy 2:FenceRun", "18 1:Reflector 2:HallOfMirrors",
            "19 0:Conductor 1:Baton", "20 0:Overwatch 1:Avenger 2:FenceRun",
            "21 1:Tractor", "22 0:ShieldBearer", "23 0:Tractor", "24 1:Charger", "25 1:Revenant", "26 1:Tether",
            "27 1:Tractor 3:Undertow 4:Searcher 6:Whiteout", "28 1:Burrower 2:Revenant 3:Doubles", "29 1:PowderRun 3:Convoy 4:Slinger 6:IronTrain", "30 1:Avenger 3:Reckoning",
            "31 0:Searcher", "32 2:Ricochet", "33 1:Revenant 3:Whiteout", "34 2:Reckoning", "35 2:Antipode", "36 0:Revenant", "37 1:Ricochet", "38 1:Ricochet 2:Revenant 3:Crossfire", "40 0:Antipode",
            "41 1:Slinger 2:Doubles 4:Hospital", "42 0:Reflector 2:Antipode", "43 0:Slinger 2:Tractor", "44 0:RimRunner 2:Ricochet", "45 0:Revenant 2:Seeder", "46 1:Seeder 2:PowderRun 3:SiegeLine",
            "47 0:Ricochet 2:Revenant", "48 1:Swarm 2:Slinger 4:Dragnet 5:Antipode", "49 0:Antipode", "50 0:Conductor",
            "51 2:Revenant", "52 2:Searcher", "53 0:Searcher 1:Baton 2:Reflector 3:Vanguard", "54 2:Tractor", "55 2:RepairTender", "56 0:Ricochet 2:Revenant", "57 0:Reflector 2:HallOfMirrors",
            "58 0:Revenant 2:Avenger", "59 0:Conductor 2:Baton", "60 0:Conductor 2:Masterwork",
            "61 2:Searcher", "62 2:Swarm", "63 0:Charger", "64 0:Conductor 2:Searcher", "65 0:Convoy 2:FuelBarge", "66 0:Slinger 2:Tractor", "67 0:PowderRun", "68 0:Reflector", "69 1:FuelBarge",
            "70 0:Overwatch 1:Baton 2:RimWatch 3:Vanguard",
            "71 0:RimRunner 2:Seeder", "72 0:Slinger 2:Ricochet", "73 0:RimRunner", "74 0:Tractor 2:Undertow", "75 2:RimRunner", "76 2:Searcher", "77 0:Avenger", "78 2:Revenant", "79 2:Train",
            "80 0:RimRunner 1:SiegeLine 2:Revenant 3:Vanguard",
            "81 0:Train 2:Convoy", "82 0:RimRunner 1:IronTrain 2:Searcher 3:RimWatch", "83 0:Avenger 1:Crossfire 2:Doubles", "84 0:PowderRun 2:SiegeLine", "85 0:Antipode 1:Baton 2:Revenant",
            "86 0:RimRunner", "87 1:RepairTender", "88 0:Conductor 1:Whiteout 2:Tractor 3:Hospital", "89 0:Reflector", "90 0:Conductor",
            "91 0:Revenant", "92 1:Revenant", "93 0:Reflector 1:HallOfMirrors 2:Revenant 3:Masterwork", "94 0:Revenant", "95 0:Crossfire", "96 1:Avenger", "97 0:Ricochet",
            "98 2:FuelBarge+ShieldBearer", "99 0:Conductor", "100 0:RimWatch 1:Masterwork 2:Vanguard"
        };

        /// <summary>The kinds a squad's or a kind's name stands for, and the squad's grade (1 for one kind on its own).</summary>
        public static string Kinds(string name, out int grade)
        {
            grade = 1;
            string made = "";
            foreach (string part in name.Split('+'))
            {
                bool squad = all.TryGetValue(part, out Squad s);
                made += (made == "" ? "" : " ") + (squad ? s.Also : part);
                if (squad) grade = Mathf.Max(grade, s.Grade);
            }
            return made;
        }

        // ---------------------------------------------------------------- putting them in the stages

        // The waves of the stage being made, in the order it is written, those flown among its walls (TogetherStep) too.
        static readonly List<WaveSpec> made = new List<WaveSpec>();

        internal static void Begin() => made.Clear();
        internal static void Note(WaveSpec spec) => made.Add(spec);

        internal static void Fit(int stage)
        {
            string start = stage + " ";
            foreach (string row in Table)
            {
                if (!row.StartsWith(start, StringComparison.Ordinal)) continue;
                foreach (string item in row.Substring(start.Length).Split(' '))
                {
                    int colon = item.IndexOf(':'), wave = int.Parse(item.Substring(0, colon));
                    if (wave < made.Count) Join(made[wave], item.Substring(colon + 1));
                    else Debug.LogWarning($"[StarGyre] stage {stage} has no wave {wave} for {item}");
                }
            }
            made.Clear();
        }

        static void Join(WaveSpec spec, string name)
        {
            string also = Kinds(name, out int grade);
            int crafts = 0;
            foreach (string kind in also.Split(' ')) { Foe f = Foes.Of(kind); if (f != null) crafts += Mathf.Min(f.Count, 4); }
            int n = spec.Pattern.Length, keep = Mathf.Min(n, Mathf.Clamp(n - 2 * crafts, 4, 12));
            spec.Pattern = spec.Pattern.Substring(0, keep);
            spec.Also = string.IsNullOrEmpty(spec.Also) ? also : spec.Also + " " + also;
            spec.TimeLimit = Mathf.Max(spec.TimeLimit, 16f + 3f * grade);
        }
    }
}
