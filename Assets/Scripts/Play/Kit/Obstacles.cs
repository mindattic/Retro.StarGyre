using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Ready-made obstacles for the campaign's stages (RSG-T121); docs/OBSTACLE_KIT.md shows how to use them. Common to
    /// all: parent is g.HazardRoot, speed is depth a second (26 slow, 34 usual, 42 fast), angles are radians round the ring
    /// from 3 o'clock, distances across the tunnel are in ring radii (the ship flies at 1), and phase, 0 to 1, is where in
    /// its beat a moving one is as it reaches the ring - so a stage decides exactly what the player meets.
    /// </summary>
    public static class Obstacles
    {
        const float Reach = 1.36f;          // solid things run out past the ring to here
        static float Chord(float offset) => Mathf.Sqrt(Mathf.Max(0.1f, Reach * Reach - offset * offset));

        // ---------------------------------------------------------------- joined to the place (RSG-T184)

        /// <summary>Beams across the ring: fixed at both ends while they stand still; turning, they drift with what they broke
        /// off, or run in a track when they are machinery.</summary>
        static Obstacle Beams(Obstacle o, ObstacleLook look, float spin)
        {
            bool machine = Obstacle.Machine(look), track = machine && spin != 0f;
            if (track) o.Joint(w => w.Track(Place.Far, UnityEngine.Random.value));
            else if (!machine || Place.Open) Litter(o);
            return o.Formed(!track, spin != 0f);
        }

        /// <summary>Slices of the ring: a mass grown in from the side, or drifting if it turns; machinery sits in its frame.</summary>
        static Obstacle Mass(Obstacle o, ObstacleLook look, float spin, bool machine = false)
        {
            if (machine || Obstacle.Machine(look)) return o.Joint(w => w.Frame(Place.Reach, Place.Open)).Formed(true, false, machine);
            return Litter(o).Formed(true, spin != 0f || Place.Open);
        }

        /// <summary>A thing hung or thrust from the side at this angle.</summary>
        static Obstacle Hung(Obstacle o, float angle, bool rooted)
        {
            if (Place.Open) Litter(o);
            return o.Joint(w => w.Shoulder(angle, 0.34f, Place.Reach + 0.1f)).Formed(rooted);
        }

        static Obstacle Doors(Obstacle o, ObstacleLook look, float angle)
        {
            if (Obstacle.Machine(look)) o.Joint(w => w.Guides(angle, Place.Reach)); else Litter(o);
            return o.Formed();
        }

        static Obstacle Litter(Obstacle o) => o.Joint(w => w.Strays(20));

        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        static Vector2 Side(float a) => new Vector2(-Mathf.Sin(a), Mathf.Cos(a));

        // ---------------------------------------------------------------- motions

        /// <summary>The lamp's alarm in the last moments before something reaches the ring.</summary>
        static float Nearing(float t) => Mathf.Clamp01(1.6f - t);

        /// <summary>Doesn't move; its lamp turns as it nears.</summary>
        public static Obstacle.Pose Still(float t) => new Obstacle.Pose { Warn = Nearing(t) };

        /// <summary>Turns steadily about the tunnel, by nothing at the moment it arrives.</summary>
        public static Obstacle.Motion Turning(float spin) => t => new Obstacle.Pose { Turn = -spin * t, Warn = Nearing(t) };

        /// <summary>The kit's beat: 0 open for the first half, shuts in a tenth, 1 shut for three, opens in a tenth. Two of
        /// them half a beat apart are never both in the way.</summary>
        public static float Shut(float u)
        {
            u = Mathf.Repeat(u, 1f);
            return u < 0.5f ? 0f : u < 0.6f ? Tunnel.EaseInOut((u - 0.5f) * 10f) : u < 0.9f ? 1f : 1f - Tunnel.EaseInOut((u - 0.9f) * 10f);
        }

        /// <summary>The alarm that goes before <see cref="Shut"/>: it starts a quarter of a beat ahead.</summary>
        static float ShutSoon(float u)
        {
            u = Mathf.Repeat(u, 1f);
            return u < 0.25f ? 0f : u < 0.9f ? Mathf.Clamp01((u - 0.25f) * 8f) : 0f;
        }

        /// <summary>Slides from out by away, to its built place and back, on the beat.</summary>
        static Obstacle.Motion Beating(Vector2 away, float period, float phase)
        {
            period = Mathf.Max(0.4f, period);
            return t =>
            {
                float u = phase - t / period;
                return new Obstacle.Pose { Shift = away * (1f - Shut(u)), Warn = ShutSoon(u) };
            };
        }

        // ---------------------------------------------------------------- across the tunnel

        /// <summary>A straight span across the tunnel, offset from its centre; laneWidth above 0 leaves a lane missing at laneAt along it.</summary>
        public static Obstacle Span(Transform parent, ObstacleLook look, float speed, float angle, float offset, float half = 0.09f, float spin = 0f, float laneWidth = 0f, float laneAt = 0f)
        {
            Obstacle o = Beams(Obstacle.Create(parent, "Span", look, speed, 0.18f), look, spin);
            Vector2 n = Side(angle) * offset, d = Dir(angle);
            float c = Chord(offset);
            Obstacle.Motion move = Turning(spin);
            if (laneWidth <= 0f) return o.Bar(n - d * c, n + d * c, half, move);
            float a = laneAt - laneWidth * 0.5f, b = laneAt + laneWidth * 0.5f;
            if (a > -c + 0.1f) o.Bar(n - d * c, n + d * a, half, move);
            if (b < c - 0.1f) o.Bar(n + d * b, n + d * c, half, move);
            return o;
        }

        /// <summary>Two long wires or beams crossing in a shallow X, spread radians apart, turning by spin.</summary>
        public static Obstacle Crossed(Transform parent, ObstacleLook look, float speed, float angle, float spread = 0.7f, float half = 0.05f, float spin = 0f)
        {
            Obstacle o = Beams(Obstacle.Create(parent, "Crossed", look, speed, 0.14f, 300), look, spin);
            for (int s = -1; s <= 1; s += 2) { Vector2 d = Dir(angle + s * spread * 0.5f) * Reach; o.Bar(-d, d, half, Turning(spin)); }
            return o;
        }

        // ---------------------------------------------------------------- swinging

        /// <summary>A beam hung from the wall at angle, swinging swing radians each way with a weight on its end. phase 0.25 or 0.75: at the top of its swing as it arrives; 0 or 0.5: straight across.</summary>
        public static Obstacle Pendulum(Transform parent, ObstacleLook look, float speed, float angle, float swing = 0.8f, float period = 2.4f, float phase = 0f, float length = 1.7f, float weight = 0.24f)
        {
            Obstacle o = Hung(Obstacle.Create(parent, "Pendulum", look, speed, 0.18f, 300), angle, false);
            Vector2 hinge = Dir(angle) * 1.5f, end = hinge - Dir(angle) * length;
            Obstacle.Motion move = t => new Obstacle.Pose { Swing = swing * Mathf.Sin((phase - t / period) * Tunnel.TwoPi), Warn = Nearing(t) };
            o.Bar(hinge, end, 0.055f, move, hinge);
            Vector2 w = Side(angle) * weight;
            return weight <= 0f ? o : o.Bar(end - w, end + w, weight * 0.55f, move, hinge);
        }

        /// <summary>An arm hinged at the wall at angle that stands clear, then falls across the ring: barriers, masts, pillars, cables. from and to are its lean off straight-across, in radians; it is down landsBefore seconds before it arrives.</summary>
        public static Obstacle Arm(Transform parent, ObstacleLook look, float speed, float angle, float from = 1.5f, float to = 0f, float landsBefore = 0.7f, float fall = 0.35f, float length = 2.4f, float half = 0.08f)
        {
            Obstacle o = Hung(Obstacle.Create(parent, "Arm", look, speed, 0.18f, 300), angle, false);
            Vector2 hinge = Dir(angle) * 1.4f;
            return o.Bar(hinge, hinge - Dir(angle) * length, half, t =>
            {
                float down = Mathf.Clamp01((landsBefore + fall - t) / fall);
                return new Obstacle.Pose { Swing = Mathf.Lerp(from, to, down * down), Warn = Mathf.Clamp01((landsBefore + fall + 0.8f - t) * 4f) };
            }, hinge);
        }

        // ---------------------------------------------------------------- opening and shutting

        /// <summary>Two faces that close on each other along angle and part again, on a beat. Even shut they leave a groove gap wide, grooveAt off centre. phase 0.75: shut as it arrives; 0.25: open.</summary>
        public static Obstacle Jaws(Transform parent, ObstacleLook look, float speed, float angle, float gap = 0.5f, float grooveAt = 0f, float period = 2.2f, float phase = 0.75f)
        {
            Obstacle o = Doors(Obstacle.Create(parent, "Jaws", look, speed, 0.24f, 350), look, angle);
            Vector2 n = Side(angle), d = Dir(angle) * Reach;
            for (int s = -1; s <= 1; s += 2)
            {
                float face = grooveAt + s * gap * 0.5f, back = s * 1.45f, mid = (face + back) * 0.5f;
                o.Bar(n * mid - d, n * mid + d, Mathf.Abs(back - face) * 0.5f, Beating(n * s * 0.8f, period, phase));
            }
            return o;
        }

        /// <summary>Two presses that stamp shut over half the tunnel each, in turn: one side is always open. phase under 0.5: the side at angle is open as it arrives; over: the far one is.</summary>
        public static Obstacle Press(Transform parent, ObstacleLook look, float speed, float angle, float period = 2f, float phase = 0.25f, float gap = 0.2f)
        {
            Obstacle o = Doors(Obstacle.Create(parent, "Press", look, speed, 0.24f, 350), look, angle + Mathf.PI * 0.5f);
            Vector2 d = Dir(angle), n = Side(angle) * Reach;
            float half = (1.45f - gap * 0.5f) * 0.5f, mid = gap * 0.5f + half;
            for (int s = 0; s < 2; s++)
            {
                Vector2 way = s == 0 ? d : -d;
                o.Bar(way * mid - n, way * mid + n, half, Beating(way * 1.3f, period, phase + s * 0.5f));
            }
            return o;
        }

        /// <summary>A ring of doors that open and shut like fists: odd ones and even ones in turn, so half are always open. count must be even.</summary>
        public static Obstacle Shutters(Transform parent, ObstacleLook look, float speed, int count = 6, float turn = 0f, float period = 2.4f, float phase = 0.25f)
        {
            count = Mathf.Max(2, count + (count & 1));
            Obstacle o = Mass(Obstacle.Create(parent, "Shutters", look, speed, 0.2f, 350), look, 0f, true);
            float slot = Tunnel.TwoPi / count;
            for (int i = 0; i < count; i++) o.Slice(turn + i * slot, slot * 0.5f - 0.03f, Beating(Dir(turn + i * slot) * 1.15f, period, phase + (i & 1) * 0.5f), 0.34f, 1.32f);
            return o;
        }

        // ---------------------------------------------------------------- gates and wheels

        /// <summary>A wall across the whole tunnel with one gap at gapAt. It turns by spin a second; with tick above 0 it stands still and jumps spin radians every tick instead, and arrives between jumps.</summary>
        public static Obstacle Gate(Transform parent, ObstacleLook look, float speed, float gapAt, float gapHalfDeg = 28f, float spin = 0f, float tick = 0f)
        {
            Obstacle o = Mass(Obstacle.Create(parent, "Gate", look, speed, 0.2f, 350), look, spin);
            return o.Slice(gapAt + Mathf.PI, Mathf.PI - Mathf.Max(8f, gapHalfDeg) * Mathf.Deg2Rad, tick > 0f ? Ticking(spin, tick) : Turning(spin));
        }

        static Obstacle.Motion Ticking(float step, float tick) => t =>
        {
            float u = 0.5f - t / tick, whole = Mathf.Floor(u), part = u - whole;
            return new Obstacle.Pose { Turn = step * (whole + Tunnel.EaseInOut(part / 0.16f) - 1f), Warn = Mathf.Max(Nearing(t), part > 0.7f || part < 0.16f ? 1f : 0f) };
        };

        /// <summary>A great wheel of panes with a spoke between each and some missing (numbered from startAt, counter-clockwise): fly through a missing one.</summary>
        public static Obstacle Wheel(Transform parent, ObstacleLook look, float speed, int panes, float startAt, float spin, params int[] missing)
        {
            Obstacle o = Mass(Obstacle.Create(parent, "Wheel", look, speed, 0.14f, 350), look, spin, true);
            float slot = Tunnel.TwoPi / Mathf.Max(3, panes);
            for (int i = 0; i < panes; i++)
                if (Array.IndexOf(missing, i) < 0) o.Slice(startAt + i * slot, slot * 0.5f - 0.02f, Turning(spin), 0.24f, 1.32f);
            return o.Ball(Vector2.zero, 0.2f, Turning(spin));
        }

        /// <summary>A solid ring that swells out from the middle and reaches the ship's distance as it arrives, with one break at breakAt that wanders by drift.</summary>
        public static Obstacle Pulse(Transform parent, ObstacleLook look, float speed, float breakAt, float breakHalfDeg = 26f, float drift = 0f)
        {
            Obstacle o = Obstacle.Create(parent, "Pulse", look, speed, 0.12f, 300);
            return o.Slice(breakAt + Mathf.PI, Mathf.PI - Mathf.Max(8f, breakHalfDeg) * Mathf.Deg2Rad,
                t => new Obstacle.Pose { Turn = -drift * t, Grow = -0.75f * Tunnel.EaseInOut(Mathf.Max(0f, t) / 2.4f), Warn = Nearing(t) }, 0.86f, 1.14f);
        }

        // ---------------------------------------------------------------- bodies

        /// <summary>A file of blocks, or balls when round, crossing the tunnel along angle at pace radii a second, offset from the centre: wagons, crates, barges, trams, moons. phase slides the file along by that share of a space as it arrives: 0 puts one dead centre.</summary>
        public static Obstacle Crossing(Transform parent, ObstacleLook look, float speed, float angle, float offset, float pace = 0.6f, int count = 5, float space = 0.9f, float size = 0.24f, float phase = 0f, bool round = false)
        {
            Obstacle o = Obstacle.Create(parent, "Crossing", look, speed, 0.26f, 300);
            Vector2 d = Dir(angle), n = Side(angle) * offset;
            for (int i = 0; i < count; i++)
            {
                Vector2 at = n + d * ((i - (count - 1) / 2 + phase) * space);
                Obstacle.Motion move = t => new Obstacle.Pose { Shift = d * (-t * pace), Warn = Nearing(t) };
                if (round) o.Ball(at, size, move); else o.Bar(at - d * size * 1.35f, at + d * size * 1.35f, size, move);
            }
            return o;
        }

        /// <summary>Bodies spaced round the ring and circling it at spin, with one slot left empty at emptyAt as they arrive. Add Stay(seconds) and the ship must circle with them.</summary>
        public static Obstacle Circling(Transform parent, ObstacleLook look, float speed, int count, float emptyAt, float spin = 0.7f, float size = 0.2f, bool round = true)
        {
            Obstacle o = Obstacle.Create(parent, "Circling", look, speed, 0.26f, 350);
            float slot = Tunnel.TwoPi / Mathf.Max(2, count + 1);
            for (int i = 1; i <= count; i++)
            {
                float a = emptyAt + i * slot;
                if (round) o.Ball(Dir(a), size, Turning(spin));
                else o.Bar(Dir(a) - Side(a) * size * 1.3f, Dir(a) + Side(a) * size * 1.3f, size, Turning(spin));
            }
            return o;
        }

        // ---------------------------------------------------------------- blocks

        /// <summary>Columns that thrust out of the wall at these angles, one each beat in the order given, the last landsBefore seconds before they arrive. tip is how far in they reach (1 is the ship's line).</summary>
        public static Obstacle Columns(Transform parent, ObstacleLook look, float speed, float beat, float landsBefore, float tip, float half, params float[] angles)
        {
            Obstacle o = Obstacle.Create(parent, "Columns", look, speed, 0.24f, 350).Formed();
            if (!Obstacle.Machine(look)) Litter(o);
            for (int i = 0; i < angles.Length; i++)
            {
                Vector2 d = Dir(angles[i]);
                float at = landsBefore + (angles.Length - 1 - i) * beat;
                o.Bar(d * tip, d * 1.7f, half, t => new Obstacle.Pose
                {
                    Shift = d * (1.6f - tip) * (1f - Tunnel.EaseOut((at + 0.22f - t) / 0.22f)),
                    Warn = Mathf.Clamp01((at + 0.8f - t) * 4f)
                });
            }
            return o;
        }

        /// <summary>A block over part of the ring about angle: 90 degrees each way is a half ring, 25 a slice. It turns by spin.</summary>
        public static Obstacle Block(Transform parent, ObstacleLook look, float speed, float angle, float halfDeg = 90f, float spin = 0f)
        {
            Obstacle o = Mass(Obstacle.Create(parent, halfDeg > 60f ? "Half Block" : "Slice Block", look, speed, 0.26f), look, spin);
            return o.Slice(angle, Mathf.Min(165f, halfDeg) * Mathf.Deg2Rad, Turning(spin));
        }
    }
}
