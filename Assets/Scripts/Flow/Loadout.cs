using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What a save holds besides its stages (RSG-T193): salvage, what is fitted, the ships owned, the lanes taken.</summary>
    [Serializable]
    public sealed class Holdings
    {
        public int shards, ship;
        public int[] fitted = new int[Loadout.Kinds];
        public List<int> ships = new List<int>();
        /// <summary>One for each act: 0 nothing chosen, 1 the main lane, 2 the other.</summary>
        public int[] lanes = new int[10];

        /// <summary>A save from before any of this, or from when there was less of it.</summary>
        internal void Mend()
        {
            if (fitted == null || fitted.Length != Loadout.Kinds) Array.Resize(ref fitted, Loadout.Kinds);
            if (lanes == null || lanes.Length != 10) Array.Resize(ref lanes, 10);
            ships ??= new List<int>();
            for (int i = 0; i < fitted.Length; i++) fitted[i] = Mathf.Clamp(fitted[i], 0, Loadout.Upgrades[i].Prices.Length);
            shards = Mathf.Max(0, shards);
            if (ship < 0 || ship >= Loadout.Ships.Length || !Loadout.Owns(this, ship)) ship = 0;
        }
    }

    /// <summary>
    /// What KESTREL flies with (RSG-T193): the upgrades, the other ships, and what they cost in salvage. None of it saves her from a
    /// collision. With everything fitted she is about a fifth better off than with nothing.
    /// </summary>
    public static class Loadout
    {
        public const int Guns = 0, Battery = 1, Reach = 2, Thrusters = 3, Spare = 4, Kinds = 5;

        public sealed class Upgrade { public string Name; public int[] Prices; public string[] Says; }
        public sealed class Ship
        {
            public string Name, Says, Family;
            public int Pick, Price;
            public Livery Livery;
            /// <summary>How fast it turns round the ring, how long its roll takes to charge and how long between shots, against KESTREL's 1.</summary>
            public float Turn = 1f, Charge = 1f, Beat = 1f;
        }

        public static readonly Upgrade[] Upgrades =
        {
            new Upgrade { Name = "Guns", Prices = new[] { 60, 120 }, Says = new[] { "Every ship starts with the twin laser.", "A lost ship no longer costs you a gun." } },
            new Upgrade { Name = "Wing battery", Prices = new[] { 40, 80, 130 }, Says = new[] { "The roll charges a little faster.", "The roll charges faster again.", "The roll charges a fifth faster than standard." } },
            new Upgrade { Name = "Salvage reach", Prices = new[] { 30, 60 }, Says = new[] { "Salvage is drawn in from further off.", "Salvage is drawn in from twice as far." } },
            new Upgrade { Name = "Thrusters", Prices = new[] { 60, 120 }, Says = new[] { "She turns round the ring a little faster.", "She turns a tenth faster than standard." } },
            new Upgrade { Name = "Spare ship", Prices = new[] { 150 }, Says = new[] { "One more ship aboard at the start of every flight." } },
        };

        public static readonly Ship[] Ships =
        {
            new Ship { Name = "KESTREL", Says = "The survey interceptor. Even in everything." },
            new Ship { Name = "LANNER", Says = "A light courier. Quick round the ring, slow to charge.", Family = "LightFox", Pick = 1, Livery = Livery.Blue, Price = 220, Turn = 1.12f, Charge = 1.3f },
            new Ship { Name = "SAKER", Says = "A patrol boat with a big battery. Charges fast, turns slowly.", Family = "HyperFalcon", Pick = 2, Livery = Livery.Grey, Price = 260, Turn = 0.92f, Charge = 0.78f },
            new Ship { Name = "HARRIER", Says = "A gunboat. Fires faster, turns and charges a little slower.", Family = "GalaxyRaptor", Pick = 1, Livery = Livery.Red, Price = 300, Turn = 0.95f, Charge = 1.15f, Beat = 0.88f },
        };

        static readonly float[] charge = { 1f, 0.93f, 0.87f, 0.8f }, turn = { 1f, 1.05f, 1.1f }, reach = { 2.3f, 3.4f, 4.6f };

        /// <summary>Whether any of it counts: not in a boss fight by itself, nor under the autopilot unless it was asked for.</summary>
        public static bool Live => Game.I != null && Game.I.Voyage;

        static Holdings Own => Save.Own;
        static int Step(int kind) => Live ? Own.fitted[kind] : 0;
        static Ship Flown => Ships[Current];

        /// <summary>The ship being flown, by its place in <see cref="Ships"/>.</summary>
        public static int Current => Live ? Own.ship : 0;
        public static float RollCharge => Flown.Charge * charge[Step(Battery)];
        public static float Turn => Flown.Turn * turn[Step(Thrusters)];
        public static float Beat => Flown.Beat;
        public static float SalvageReach => reach[Step(Reach)];
        public static int SpareShips => Step(Spare);
        /// <summary>The gun a ship begins with, never less.</summary>
        public static int LeastGun => Step(Guns) > 0 ? 2 : 1;
        public static bool KeepsGun => Step(Guns) > 1;

        // ---------------------------------------------------------------- buying and selling, at the rendezvous

        static int Back(int price) => Mathf.RoundToInt(price * 0.7f);

        /// <summary>What the next step costs, or -1 with nothing left to fit.</summary>
        public static int NextPrice(int kind) => Own.fitted[kind] < Upgrades[kind].Prices.Length ? Upgrades[kind].Prices[Own.fitted[kind]] : -1;
        /// <summary>What the last step fetches, or 0.</summary>
        public static int StripPrice(int kind) => Own.fitted[kind] > 0 ? Back(Upgrades[kind].Prices[Own.fitted[kind] - 1]) : 0;
        public static bool CanFit(int kind) { int p = NextPrice(kind); return p >= 0 && p <= Own.shards; }

        public static bool Fit(int kind)
        {
            if (!CanFit(kind)) return false;
            Own.shards -= NextPrice(kind);
            Own.fitted[kind]++;
            Save.Keep();
            return true;
        }

        public static bool Strip(int kind)
        {
            if (Own.fitted[kind] <= 0) return false;
            Own.shards += StripPrice(kind);
            Own.fitted[kind]--;
            Save.Keep();
            return true;
        }

        internal static bool Owns(Holdings h, int ship) => ship == 0 || h.ships.Contains(ship);
        public static bool Owns(int ship) => Owns(Own, ship);
        public static int SalePrice(int ship) => Back(Ships[ship].Price);

        /// <summary>Take this ship, paying for it if it isn't yours.</summary>
        public static bool Take(int ship)
        {
            if (ship == Own.ship) return false;
            if (!Owns(ship))
            {
                if (Ships[ship].Price > Own.shards) return false;
                Own.shards -= Ships[ship].Price;
                Own.ships.Add(ship);
            }
            Own.ship = ship;
            Save.Keep();
            return true;
        }

        public static bool Sell(int ship)
        {
            if (ship == 0 || ship == Own.ship || !Own.ships.Remove(ship)) return false;
            Own.shards += SalePrice(ship);
            Save.Keep();
            return true;
        }
    }
}
