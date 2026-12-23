using System;
using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The kit's attacks (RSG-T113), for Round to throw. Each call puts one attack in play and hands it back; it warns, strikes and
    /// clears up by itself, so several can overlap. <see cref="Until"/> waits for one to be over. Solid attacks kill a ship even
    /// in a roll; the ones made of light, air or lightning miss it. Warnings, gaps and speeds are held to what a ship can
    /// answer, whatever is asked for. Angles are the tunnel's, in radians; half-widths too.
    /// </summary>
    public abstract partial class KitBoss
    {
        const float CrossTime = 0.95f;      // time to see it and fly half round the ring
        const float GlanceTime = 0.6f;      // time to see it and leave a slice
        const float MinGap = 0.3f;          // half the narrowest way through

        /// <summary>The least time between two attacks that each need a roll: the roll, its recharge, and a breath.</summary>
        protected static float RollGap => Tuning.D.rollDuration + Tuning.D.rollCooldown + 0.3f;

        T Put<T>(T hazard) where T : Hazard { G.AddHazard(hazard); return hazard; }
        float ThrowZ => Mathf.Max(6f, CurrentZ - 2f);
        float ThrowSpeed(float speed) => Mathf.Clamp(speed, 4f, ThrowZ / CrossTime);

        /// <summary>Wait until an attack is over.</summary>
        protected IEnumerator Until(Hazard attack) { while (attack != null && !attack.Dead) yield return null; }

        // ---------------------------------------------------------------- solid

        /// <summary>Solid: a girder laid straight across the ring and left there; angle is the side it is on, offset how far from the
        /// middle (0.3 to 0.9). While it stands, no roll into or out of the slice it cuts off.</summary>
        protected LaidChord LayChord(float angle, float offset, Color color, float warn = 1.1f, float hold = 3f)
            => Put(LaidChord.Create(G.HazardRoot, ThrowZ, angle, Mathf.Clamp(offset, 0.3f, 0.9f), Mathf.Max(warn, CrossTime), hold, color));

        /// <summary>Solid: girders laid one after another, each this much further round; keep says how many stand at once.</summary>
        protected IEnumerator LayChords(int count, float step, float offset, Color color, float every = 1.5f, int keep = 2)
        {
            float a = G.Player.Angle + Mathf.PI * 0.5f;
            every = Mathf.Max(every, CrossTime);
            for (int i = 0; i < count; i++, a += step)
            {
                LayChord(a, offset, color, 1.1f, every * keep - Mathf.Min(0.5f, every * 0.3f));
                yield return Wait(every);
            }
        }

        /// <summary>Solid: girders thrown down the tunnel together, each at its own offset from the middle (spin in radians a second).</summary>
        protected BarGate ThrowChords(float angle, float speed, float spin, params float[] offsets)
            => Put(BarGate.Girders(G.HazardRoot, angle, ThrowSpeed(speed), spin, offsets).From(ThrowZ));

        /// <summary>Solid: spokes standing on the ring, evenly spaced from first, turning together at rate; hp above 0 lets shots from
        /// close beside one break it.</summary>
        protected RingWalls Walls(int count, float first, Color color, float warn = 1.1f, float hold = 3f, float rate = 0f, float half = 0.05f, int hp = 0, float inner = 0.3f)
        {
            count = Mathf.Clamp(count, 1, 8);
            half = Mathf.Min(half, Mathf.PI / count - MinGap);
            RingWalls w = RingWalls.Create(G.HazardRoot, ThrowZ, inner, 1.3f, Mathf.Max(warn, CrossTime), hold, hold, false, color);
            for (int i = 0; i < count; i++) w.Add(first + i * Tunnel.TwoPi / count, half, Mathf.Clamp(rate, -2.2f, 2.2f), hp);
            return Put(w);
        }

        /// <summary>Solid: a wall either side of an angle (the ship's, say), and the cell between them marches round at rate; hp above 0
        /// lets you shoot your way out.</summary>
        protected RingWalls Cell(float centre, float halfRoom, float rate, Color color, float hold = 4f, float warn = 1.1f, int hp = 0)
        {
            halfRoom = Mathf.Max(halfRoom, MinGap + 0.1f);
            rate = Mathf.Clamp(rate, -2.2f, 2.2f);
            return Put(RingWalls.Create(G.HazardRoot, ThrowZ, 0.72f, 1.3f, Mathf.Max(warn, CrossTime), hold, hold, false, color)
                .Add(centre - halfRoom - 0.06f, 0.06f, rate, hp).Add(centre + halfRoom + 0.06f, 0.06f, rate, hp));
        }

        /// <summary>Solid: two jaws land on the far side and slide round both ways to shut on an angle; roll out before they meet. They
        /// take long enough that a spent roll is always back in time.</summary>
        protected RingWalls Clamp(float at, Color color, float halfJaw = 0.3f, float close = 2.6f, float warn = 1f, float hold = 0.5f)
        {
            close = Mathf.Max(close, RollGap - 0.5f);
            float start = halfJaw + 0.3f, rate = (Mathf.PI - start - halfJaw) / close;
            return Put(RingWalls.Create(G.HazardRoot, ThrowZ, 0.72f, 1.36f, Mathf.Max(warn, CrossTime), close + hold, close, false, color)
                .Add(at + Mathf.PI - start, halfJaw, -rate).Add(at + Mathf.PI + start, halfJaw, rate));
        }

        /// <summary>Solid: a stone iris shuts on the ring from outside all round, and only the grooves (half as wide as groove twice over)
        /// are deep enough to sit in.</summary>
        protected RingWalls Iris(float groove, Color color, float close = 1.8f, float hold = 0.8f, params float[] grooves)
        {
            groove = Mathf.Max(groove, MinGap);
            var at = grooves.Length == 0 ? new[] { UnityEngine.Random.value * Tunnel.TwoPi } : Sorted(grooves);
            RingWalls w = RingWalls.Create(G.HazardRoot, ThrowZ, 0.72f, 1.6f, Mathf.Max(close, 1.5f), hold, 0f, true, color);
            for (int i = 0; i < at.Length; i++)
            {
                float next = i + 1 < at.Length ? at[i + 1] : at[0] + Tunnel.TwoPi, half = (next - at[i]) * 0.5f - groove;
                if (half > 0.02f) w.Add((at[i] + next) * 0.5f, half);
            }
            return Put(w);
        }

        /// <summary>Solid: a steel blade filling the whole tunnel comes at you, but for a notch at each angle given.</summary>
        protected ThrownWall BladeWall(float notchHalf, float speed, Color color, float spin = 0f, params float[] notches)
            => Put(ThrownWall.Blade(G.HazardRoot, ThrowZ, ThrowSpeed(speed), Mathf.Clamp(spin, -2f, 2f), Mathf.Max(notchHalf, MinGap), color,
                notches.Length == 0 ? new[] { UnityEngine.Random.value * Tunnel.TwoPi } : Sorted(notches)));

        /// <summary>Solid: a net of rope and scrap thrown across the tunnel with one torn hole on the ring; hole is its radius, the ring's being 1.</summary>
        protected ThrownWall Net(float holeAngle, float hole, float speed, Color color, float spin = 0f)
            => Put(ThrownWall.Net(G.HazardRoot, ThrowZ, ThrowSpeed(speed), Mathf.Clamp(spin, -2f, 2f), holeAngle, Mathf.Clamp(hole, 0.36f, 0.8f), color));

        // ---------------------------------------------------------------- light, air and lightning: a roll goes through

        /// <summary>A roll dodges it: one broad cone of light from the boss, swept round the ring from an angle at rate for its hold.</summary>
        protected LightFan Cone(float from, float half, float rate, float hold, Color color, float warn = 1f)
            => Put(LightFan.Create(G.HazardRoot, CurrentZ, new[] { from }, Mathf.Min(half, 1.2f), Mathf.Clamp(rate, -3f, 3f), Mathf.Max(warn, CrossTime), hold, color));

        /// <summary>A roll dodges it: flat slices of the ring light up faintly, then all strike at once.</summary>
        protected LightFan Slices(float half, Color color, float warn = 1f, float hold = 0.4f, params float[] angles)
        {
            if (angles.Length == 0) angles = new[] { G.Player.Angle };
            return Put(LightFan.Create(G.HazardRoot, 0.3f, angles, Mathf.Min(half, Mathf.PI / angles.Length - MinGap * 0.5f), 0f, Mathf.Max(warn, angles.Length > 1 || half > 0.5f ? CrossTime : GlanceTime), hold, color));
        }

        /// <summary>A round column down one slice of the ring: a thread, then the whole width. A roll dodges it, unless solid.</summary>
        protected Downpour Column(float angle, float half, Color color, float warn = 0.8f, float hold = 0.8f, bool solid = false)
            => Put(Downpour.Create(G.HazardRoot, BodyPos, angle, Mathf.Clamp(half, 0.08f, 0.6f), Mathf.Max(warn, GlanceTime), hold, solid, color));

        /// <summary>A roll dodges it: lightning between two angles, both of which light first; along the ring (the short way round, deadly
        /// all along it) or straight across (deadly at its two ends).</summary>
        protected LiveWire Wire(float a, float b, bool alongRing, Color color, float warn = 0.9f, float hold = 0.6f)
        {
            if (!alongRing) return WireThrough(color, warn, hold, Unit(a), Unit(b));
            float turn = Tunnel.Delta(a, b);
            var points = new Vector2[Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(turn) / 0.16f) + 1)];
            for (int i = 0; i < points.Length; i++) points[i] = Unit(a + turn * i / (points.Length - 1));
            return Put(LiveWire.Create(G.HazardRoot, points, 2, Mathf.Max(warn, CrossTime), hold, color));
        }

        /// <summary>A roll dodges it: lightning through any string of places across the tunnel (the ring's radius is 1), a lit post at each.</summary>
        protected LiveWire WireThrough(Color color, float warn, float hold, params Vector2[] points)
            => Put(LiveWire.Create(G.HazardRoot, points, points.Length, Mathf.Max(warn, GlanceTime), hold, color));

        /// <summary>A roll dodges it: a crown of shards bursts from the boss and out through the ring. Give gaps to stand in, or none, and only
        /// a roll timed to it gets through.</summary>
        protected Shockwave Wave(Color color, float travel = 0.8f, float windUp = 0.7f, float gapHalf = 0.4f, params float[] gaps)
            => Put(Shockwave.Create(G.HazardRoot, CurrentZ, Mathf.Max(windUp, 0.4f), Mathf.Max(travel, 0.6f), gaps, Mathf.Max(gapHalf, MinGap), color));

        /// <summary>Waves in strict time. Without gaps each one costs a roll, so they come no faster than the roll recharges.</summary>
        protected IEnumerator Waves(int count, float every, Color color, Func<int, float> gapAt = null, float gapHalf = 0.4f)
        {
            every = Mathf.Max(every, gapAt == null ? RollGap : CrossTime);
            for (int i = 0; i < count; i++)
            {
                if (gapAt == null) Wave(color); else Wave(color, 0.8f, 0.7f, gapHalf, gapAt(i));
                yield return Wait(every);
            }
        }

        /// <summary>Harmless alone: drags the ship round the ring at rate, always slower than it can fly, into whatever else is there.</summary>
        protected Pull Drag(float rate, float seconds, Color color) => Put(Pull.Create(G.HazardRoot, Mathf.Clamp(rate, -2.4f, 2.4f), seconds, color));

        static Vector2 Unit(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        static float[] Sorted(float[] angles)
        {
            float[] s = Array.ConvertAll(angles, a => Mathf.Repeat(a, Tunnel.TwoPi));
            Array.Sort(s);
            return s;
        }
    }
}
