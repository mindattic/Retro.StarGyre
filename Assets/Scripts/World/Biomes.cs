using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What the rest of the game has to know about a biome: its sky, its air, what lies about in it and what lies round it.</summary>
    public sealed class Biome
    {
        /// <summary>Whether the star streaks show: not inside rock, under a roof or in thick weather.</summary>
        public bool Stars;
        public float FogStart = 32f, FogEnd = 155f;         // under an open sky 45 and 175 are usual
        /// <summary>What a stage's walls are made of here: what falls and piles up by itself, and what was built.</summary>
        public Kin Natural = Kin.Rock, Beams = Kin.Truss;
        /// <summary>Nothing stands near the rail, so a wall is a drifting mass and not a spur of something larger.</summary>
        public bool Open;
        /// <summary>How far from the middle a wave has clear space to come in: 34 in the open, 12 between walls.</summary>
        public float Room = 12f;
        /// <summary>The land, the roof and the banks of fog outside the course.</summary>
        public Surrounds.Place Round = new Surrounds.Place { Banks = 32, Thick = 0.3f, Size = 32f };
    }

    /// <summary>
    /// The biomes (RSG-T223): sceneries that each live wholly in their own World file. Nothing here is edited to add one. The
    /// name is already in <see cref="Scenery"/> and in the campaign script; the biome registers itself from its own file:
    /// <code>
    /// public sealed class StoneRiver : Winding
    /// {
    ///     [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    ///     static void Register() => Biomes.Add&lt;StoneRiver&gt;(Scenery.StoneRiver, new Biome
    ///     {
    ///         FogStart = 30f, FogEnd = 150f, Natural = Kin.Rock, Beams = Kin.Truss, Room = 12f,
    ///         Round = new Surrounds.Place { Ground = Surface.Rock, Y = -31f, Rise = 52f, Banks = 40, Thick = 0.34f, From = 195f, To = 345f }
    ///     });
    ///
    ///     protected override void Build() { ... }
    ///     protected override void Dress(Theme t) { base.Dress(t); ... }       // t.Stage says which stage it is dressed for
    /// }
    /// </code>
    /// A biome that is another place altogether in one of its stages gives that stage its own traits after the common ones:
    /// <code>Biomes.Add&lt;Underpass&gt;(Scenery.Underpass, shut, (83, open));</code>
    /// Until a biome registers, its stages keep the scenery they had before (<see cref="Shown"/>). To see it: -placeView 45.
    /// </summary>
    public static class Biomes
    {
        sealed class Entry
        {
            public Type Class;
            public Func<GameObject, Scenic> Make;
            public Biome Traits;
            public (int stage, Biome traits)[] Moods;
        }

        static readonly Dictionary<Scenery, Entry> entries = new Dictionary<Scenery, Entry>();

        public static void Add<T>(Scenery kind, Biome traits, params (int stage, Biome traits)[] moods) where T : Scenic
        {
            if (entries.TryGetValue(kind, out Entry was) && was.Class != typeof(T))
                Debug.LogError($"[StarGyre] two biomes are called {kind}: {was.Class.Name} and {typeof(T).Name}");
            entries[kind] = new Entry { Class = typeof(T), Make = on => on.AddComponent<T>(), Traits = traits, Moods = moods };
        }

        /// <summary>A biome's traits in a stage, or null for a scenery that isn't one.</summary>
        public static Biome Of(Scenery kind, int stage)
        {
            if (!entries.TryGetValue(kind, out Entry e)) return null;
            foreach (var m in e.Moods) if (m.stage == stage) return m.traits;
            return e.Traits;
        }
        public static Biome Of(Theme t) => Of(t.Scenery, t.Stage);

        /// <summary>The biome's scenery, put on the object given; null when nobody has registered it.</summary>
        public static Scenic Make(Scenery kind, GameObject on) => entries.TryGetValue(kind, out Entry e) ? e.Make(on) : null;

        // ---------------------------------------------------------------- one stage's own place (RSG-T253)

        static readonly Dictionary<int, Func<GameObject, Scenic>> own = new Dictionary<int, Func<GameObject, Scenic>>();

        /// <summary>
        /// Give one stage a place of its own instead of the scenery it shares with others. Its scenery keeps its name, so what
        /// goes by that (walls, waves, stars, the land outside) stays as it is.
        /// </summary>
        public static void Own<T>(int stage) where T : Scenic => own[stage] = on => on.AddComponent<T>();
        public static bool Owned(int stage) => own.ContainsKey(stage);
        public static Scenic MakeOwn(int stage, GameObject on) => own[stage](on);

        // What each stage flew through before its biome was planned (RSG-T217).
        static readonly Dictionary<int, Scenery> before = new Dictionary<int, Scenery>
        {
            { 8, Scenery.Canyon }, { 12, Scenery.Canyon }, { 36, Scenery.Canyon }, { 39, Scenery.Canyon }, { 45, Scenery.Canyon }, { 47, Scenery.Lava },
            { 49, Scenery.Bridges }, { 50, Scenery.Asteroids }, { 51, Scenery.Canyon }, { 54, Scenery.Facility }, { 59, Scenery.Antennas }, { 60, Scenery.Cathedral },
            { 65, Scenery.Bridges }, { 66, Scenery.Canyon }, { 67, Scenery.Clockwork }, { 68, Scenery.Labyrinth }, { 69, Scenery.Canyon }, { 72, Scenery.Canyon },
            { 73, Scenery.Clockwork }, { 75, Scenery.Spindle }, { 77, Scenery.Bridges }, { 83, Scenery.Bridges }, { 89, Scenery.Asteroids }, { 99, Scenery.Antennas }
        };

        /// <summary>The scenery to show a stage in: the one asked for, or what it had before while that is a biome still to be made.</summary>
        public static Scenery Shown(Scenery asked, int stage) =>
            asked >= Scenery.WarTrench && !entries.ContainsKey(asked) && before.TryGetValue(stage, out Scenery old) ? old : asked;

        // Stages with a place of their own, whatever kind of place the script or their act's file calls it (RSG-T253).
        static readonly Dictionary<int, Scenery> placed = new Dictionary<int, Scenery> { { 11, Scenery.GlassFront }, { 15, Scenery.FlakCorridor }, { 16, Scenery.ShatteredMoon }, { 19, Scenery.TruceLine }, { 20, Scenery.FallenLine }, { 95, Scenery.LightBridge } };

        /// <summary>Give a stage's look the place that is that stage's alone, if it has one.</summary>
        internal static void Settle(Theme t, int stage)
        {
            if (own.ContainsKey(stage)) t.Stage = stage;
            if (!placed.TryGetValue(stage, out Scenery kind) || !entries.ContainsKey(kind)) return;
            t.Scenery = kind;
            t.Stage = stage;
        }
    }
}
