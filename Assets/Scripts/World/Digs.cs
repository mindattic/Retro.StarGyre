using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ready-made things to dig through (RSG-T309), each of what its place is made of and joined to it: a fall that jams a gorge or a
    /// gallery, a choke of ice between two walls, a drift lying across the ground. The thickest line through any of them takes six
    /// shots of the plain laser, under a second; an opening or a thin place is quicker. Angles are round the ring, in radians.
    /// </summary>
    public static class Digs
    {
        const float Room = 0.36f;           // half an opening: the ship fills 0.16
        const float Thin = 1.1f;

        /// <summary>A capsule buried at this angle, or crystals.</summary>
        public static Dig.Buried Capsule(float angle) => new Dig.Buried { What = Dig.Prize.Capsule, Angle = Tunnel.Wrap(angle) };
        public static Dig.Buried Crystals(float angle) => new Dig.Buried { What = Dig.Prize.Crystals, Angle = Tunnel.Wrap(angle) };
        /// <summary>A way through that stands open, and one behind a crust.</summary>
        public static (float, float, float) Open(float angle) => (Tunnel.Wrap(angle), Room, 0f);
        public static (float, float, float) Weak(float angle) => (Tunnel.Wrap(angle), Room, Thin);

        static int seed = 3;
        static readonly (float, float, float)[] None = new (float, float, float)[0];

        static Material[] Rock(Color c) => new[]
        {
            Skins.Of(Surface.Rock, c, 11f, 0.08f), Skins.Of(Surface.Rock, c * 0.5f, 7f, 0.05f),
            Skins.Of(Surface.Rock, Color.Lerp(c * 0.7f, new Color(0.13f, 0.15f, 0.19f), 0.6f), 4.5f, 0.06f),
            Skins.Of(Surface.Molten, c * 0.35f, 5f, 0.05f, new Color(1.3f, 0.42f, 0.1f))
        };

        static Material[] Ice(Color c) => new[]
        {
            Skins.Of(Surface.Ice, c * 0.9f, 10f, 0.1f, new Color(0.12f, 0.33f, 0.39f)), Skins.Of(Surface.Ice, c * new Color(0.42f, 0.5f, 0.62f), 7f, 0.08f),
            Skins.Of(Surface.Ice, new Color(0.08f, 0.17f, 0.34f), 6f, 0.1f, new Color(0.05f, 0.2f, 0.34f)),
            Skins.Of(Surface.Ice, new Color(0.07f, 0.12f, 0.16f), 9f, 0.05f, new Color(0.15f, 0.5f, 0.6f))
        };

        static Material[] Sand(Color c) => new[]
        {
            Skins.Of(Surface.Sand, c, 12f, 0.07f), Skins.Of(Surface.Sand, c * 0.56f, 8f, 0.05f), Skins.Of(Surface.Rock, c * 0.5f, 6f, 0.05f),
            Skins.Of(Surface.Ice, new Color(0.12f, 0.17f, 0.14f), 6f, 0.06f, new Color(0.5f, 0.26f, 0.08f))       // fused to glass
        };

        static Color Solid(Color c) { c.a = 1f; return c; }

        /// <summary>A fall that has filled a gorge from its bed to over your head, wedged between its walls.</summary>
        public static Hazard Fall(Game g, float speed, (float, float, float)[] ways = null, params Dig.Buried[] buried)
        {
            Color c = Solid(Place.Tint(Kin.Rock));
            var s = new DigShape { Of = DigShape.Grain.Rock, Thick = 5.4f, Crest = 12f, Foot = -20.5f, Hard = 0.35f, Seed = seed += 7, Holes = ways ?? None };
            return Dig.Create(g, "Rock Fall", s, Rock(c), Solid(c * 1.5f), speed, buried);
        }

        /// <summary>A gallery whose roof has come down: rock on every side of you, a good deal of it ore.</summary>
        public static Hazard CaveIn(Game g, float speed, (float, float, float)[] ways = null, params Dig.Buried[] buried)
        {
            Color c = Solid(Place.Tint(Kin.Rock));
            var s = new DigShape { Of = DigShape.Grain.Rock, Thick = 5.4f, Choke = true, Hard = 0.6f, Seed = seed += 7, Holes = ways ?? None };
            return Dig.Create(g, "Cave-in", s, Rock(c), Solid(c * 1.5f), speed, buried);
        }

        /// <summary>Broken ice jammed in a crack, blue where it is oldest and hardest.</summary>
        public static Hazard IceJam(Game g, float speed, (float, float, float)[] ways = null, params Dig.Buried[] buried)
        {
            var s = new DigShape { Of = DigShape.Grain.Ice, Thick = 6.2f, Choke = true, Hard = 0.3f, Seed = seed += 7, Holes = ways ?? None };
            return Dig.Create(g, "Ice Jam", s, Ice(Place.Tint(Kin.Ice)), new Color(0.6f, 0.72f, 0.84f), speed, buried);
        }

        /// <summary>A bank of loose stuff lying across open ground: soft, thinnest along its crest, and open over the top.</summary>
        public static Hazard Drift(Game g, float speed, Color c, float ground, float high, params Dig.Buried[] buried)
        {
            c = Solid(c);
            var s = new DigShape { Of = DigShape.Grain.Sand, Thick = 7.4f, Crest = high, Fall = (high - ground - 1f) / 5360f, Foot = ground, Seed = seed += 7 };
            return Dig.Create(g, "Drift", s, Sand(c), Solid(c * 1.5f), speed, buried);
        }

        /// <summary>The ways through one of them, as many as you like: each Open or Weak.</summary>
        public static (float, float, float)[] Ways(params (float, float, float)[] ways) => ways;
    }
}
