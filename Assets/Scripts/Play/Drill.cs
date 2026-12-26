using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What a wave does while it holds (RSG-T312). It used to sit in one turning ring, one gun in three firing and one ship at a time
    /// diving. Now it flies figures: every few seconds, and whenever it has been thinned, it closes up and goes into another. Between
    /// figures pairs peel off, cross in front of you low down with a shot to either side of you, and climb back. The fewer that are left the
    /// sooner they dive, two at a time later in the campaign, so a wave ends in a fight and not in a wait. Every place is on the cone of
    /// fire, or near enough to be hit, and none is nearer than MinZ.
    /// </summary>
    public sealed class Drill
    {
        // In the order a player meets them.
        enum Figure { Ring, Wave, Halves, Crescent, Cross, Corkscrew, Wedges, Pulse }

        const float MinZ = 6.5f, RunTime = 3.3f;

        Figure now;
        int stage = 1, count = -1, full;
        float clock, left = 3.5f, lead, nextRun = 2.6f, run, mark, way = 1f;
        bool led, spat;
        Enemy one, two;

        /// <summary>How much faster than its spec says the wave dives now.</summary>
        public float Urge { get; private set; } = 1f;

        public void Step(WaveRun wave, float dt, Game g)
        {
            stage = g.LevelIndex + 1;
            clock += dt;
            PlayerShip ship = g.Player;
            if (!led) { led = true; lead = ship.Angle; }
            if (ship.Alive) lead += Mathf.Clamp(Tunnel.Delta(lead, ship.Angle), -0.45f * dt, 0.45f * dt);

            int n = 0;
            foreach (Enemy e in wave.Members) if (Drills(e)) n++;
            if (n != count)
            {
                bool thin = count > 0 && n < count && (Past(n, 0.66f) || Past(n, 0.33f));
                count = n;
                full = Mathf.Max(full, n);
                int rank = 0;
                foreach (Enemy e in wave.Members) if (Drills(e)) e.Rank = rank++;
                if (thin) Change();
            }
            Urge = Mathf.Lerp(stage <= 5 ? 1.4f : 2.5f, 1f, full > 0 ? count / (float)full : 1f);
            if (count == 0) return;
            if ((left -= dt) <= 0f) Change();
            Runs(wave, dt, g);
        }

        static bool Drills(Enemy e) => e != null && !e.Dead && e.Style == null && e.State != Enemy.Phase.Leave;
        static bool Holds(Enemy e) => Drills(e) && e.State == Enemy.Phase.Hold;
        bool Past(int n, float share) => count > full * share && n <= full * share;

        void Change()
        {
            left = Mathf.Lerp(6.5f, 4f, stage / 60f) * Random.Range(0.85f, 1.2f);
            int known = stage <= 2 ? 2 : stage <= 5 ? 3 : stage <= 10 ? 5 : stage <= 20 ? 7 : 8;
            if (count < 4) known = Mathf.Min(known, 2);
            now = (Figure)(((int)now + Random.Range(1, known)) % known);
            // Too many for a bow or two arcs: they would fly through each other.
            if (count > 14 && (now == Figure.Halves || now == Figure.Crescent)) now = known > (int)Figure.Cross ? Figure.Cross : Figure.Wave;
        }

        // ---------------------------------------------------------------- pairs peeling off

        void Runs(WaveRun wave, float dt, Game g)
        {
            if (one != null || two != null)
            {
                run += dt;
                if (!Holds(one)) one = null;
                if (!Holds(two)) two = null;
                if (!spat && run > RunTime * 0.2f)
                {
                    spat = true;
                    if (stage >= 4 && wave.Spec.FireEvery < 20f && g.Player.Alive) { if (one != null) one.Spit(g); if (two != null) two.Spit(g); }
                }
                if (run >= RunTime) one = two = null;
                return;
            }
            if ((nextRun -= dt) > 0f || stage < 3 || !g.Player.Alive || RingClaim.Held) return;
            nextRun = Mathf.Lerp(5f, 2.2f, stage / 50f) * Random.Range(0.8f, 1.25f);
            one = Any(wave, null);
            two = one != null ? Beside(wave, one) : null;
            run = 0f; spat = false;
            way = Random.value < 0.5f ? 1f : -1f;
            mark = g.Player.Angle + Random.Range(-0.35f, 0.35f);
        }

        /// <summary>One of those holding, as likely as any other.</summary>
        Enemy Any(WaveRun wave, Enemy but)
        {
            Enemy pick = null;
            int seen = 0;
            foreach (Enemy e in wave.Members) if (Holds(e) && e != but && e != one && e != two && Random.Range(0, ++seen) == 0) pick = e;
            return pick;
        }

        Enemy Beside(WaveRun wave, Enemy of)
        {
            foreach (Enemy e in wave.Members) if (Holds(e) && e.Rank == (of.Rank + 1) % Mathf.Max(1, count) && e != of) return e;
            return null;
        }

        /// <summary>Send one down at the ship; from stage 9 often with a wingman who comes down beside it.</summary>
        public void Dive(WaveRun wave, Game g)
        {
            Enemy a = Any(wave, null);
            if (a == null) return;
            Enemy b = stage >= 9 && count >= 3 && Random.value < 0.5f ? Any(wave, a) : null;
            a.TryDive(g);
            if (b != null) b.TryDive(g, Random.value < 0.5f ? 0.75f : -0.75f);
        }

        // ---------------------------------------------------------------- where each one belongs

        /// <summary>Its place at this moment: angle, depth, and how wide of the line of fire.</summary>
        public void Place(Enemy e, float turned, out float a, out float z, out float s)
        {
            float home = e.SlotZ, t = clock;
            int n = Mathf.Max(1, count), i = e.Rank;
            float u = i / (float)n, round = u * Tunnel.TwoPi;
            s = e.SlotScale;
            if (e == one || e == two)
            {
                // Two that cross, one a little deeper and wider than the other.
                bool first = e == one;
                float k = Mathf.Clamp01(run / RunTime);
                a = mark + (first ? way : -way) * Mathf.Lerp(-1.7f, 1.7f, k);
                z = Mathf.Lerp(home, first ? MinZ : MinZ + 2.2f, Mathf.Sin(k * Mathf.PI));
                s = first ? 1.04f : 0.96f;
                return;
            }
            switch (now)
            {
                case Figure.Wave:           // a ring that ripples, two crests running round it
                    a = turned + round;
                    z = home + 2f + 2.8f * Mathf.Sin(round * 2f + t * 2.1f);
                    break;
                case Figure.Halves:         // two arcs across from each other that come forward in turn
                {
                    int half = i & 1;
                    float v = ((i >> 1) + 0.5f) / Mathf.Max(1, (n + 1) / 2) - 0.5f;
                    a = turned * 1.2f + half * Mathf.PI + v * 1.9f;
                    z = home + 2f + 2.6f * Mathf.Sin(t * 1.25f + half * Mathf.PI) + 5f * v * v;
                    break;
                }
                case Figure.Crescent:       // a bow bent round the side you are on, its tips held back
                {
                    float v = (i + 0.5f) / n * 2f - 1f;
                    a = lead + v * 1.9f + 0.25f * Mathf.Sin(t * 0.9f);
                    z = home + 0.5f + 5.5f * v * v + 0.9f * Mathf.Sin(t * 1.7f + v * 4f);
                    break;
                }
                case Figure.Cross:          // two rings one behind the other, turning against each other
                {
                    bool back = (i & 1) == 1;
                    a = round + t * (back ? -0.55f : 0.5f);
                    z = home + (back ? 5f : 0f) + Mathf.Sin(t * 1.3f);
                    break;
                }
                case Figure.Corkscrew:      // one long spiral, turning like a screw
                    a = turned * 1.8f + round * 1.6f;
                    z = home - 1f + 9.5f * u + Mathf.Sin(t * 1.1f);
                    break;
                case Figure.Wedges:         // three arrowheads
                {
                    int row = i / 3, wing = (row + 1) / 2;
                    a = turned + i % 3 * Tunnel.TwoPi / 3f + (row % 2 == 0 ? 1f : -1f) * wing * 0.24f;
                    z = home + wing * 1.9f + 1.4f * Mathf.Sin(t * 1.5f + i % 3 * 2.1f);
                    break;
                }
                case Figure.Pulse:          // all of them back, a beat, and all of them forward
                {
                    float beat = Mathf.Max(0f, Mathf.Sin(t * 1.5f));
                    a = turned + round;
                    z = home + 6f * beat * beat;
                    s *= 1f + 0.05f * Mathf.Sin(t * 3f + i);
                    break;
                }
                default:
                    a = turned + round;
                    z = home + 1.5f * Mathf.Sin(t * 1.3f);
                    s *= 1f + 0.05f * Mathf.Sin(t * 1.9f + round);
                    break;
            }
            z = Mathf.Max(MinZ, z);
        }
    }

    /// <summary>
    /// Attacks that go right round the ring hold it for as long as they last (RSG-T312): nothing else starts one, and no wave dives, until
    /// they are over, so that two things that each leave a way out can't shut each other's.
    /// </summary>
    public static class RingClaim
    {
        static float until;

        public static bool Held => until > Time.time && until - Time.time < 9f;
        public static void Take(float seconds) => until = Mathf.Max(Held ? until : 0f, Time.time + seconds);

        /// <summary>Is the place itself about to put something across the ring? Then this is no time to fill it.</summary>
        public static bool Crowded(Game g)
        {
            var all = g.HazardsView;
            for (int i = 0; i < all.Count; i++)
            {
                Hazard h = all[i];
                if (h == null || h.Dead || h.Thrown) continue;
                for (int k = 0; k < 8; k++) if (h.Threatens(k * Tunnel.TwoPi / 8f, 4.5f)) return true;
            }
            return false;
        }
    }

    public sealed partial class Enemy
    {
        /// <summary>Its number among those still flying in its wave (Drill).</summary>
        internal int Rank;

        float drillA, drillZ, drillS, drillTurn, diveAside;
        int drilledAt = -9;

        /// <summary>Fly towards its place in the figure at a speed a ship could: nothing jumps when the figure changes.</summary>
        Vector3 Drilled(float dt)
        {
            if (Wave == null || Wave.Spec.Bonus) return HoldPos();
            if (Time.frameCount - drilledAt > 1)
            {
                Vector3 p = transform.position;
                drillA = Tunnel.AngleOf(p); drillZ = p.z; drillTurn = 0f;
                drillS = new Vector2(p.x, p.y).magnitude / Mathf.Max(0.1f, Tunnel.ConeRadius(p.z));
            }
            drilledAt = Time.frameCount;
            Wave.Drill.Place(this, Wave.FormationRot, out float a, out float z, out float s);
            if (role == EnemyKind.Weaver) a += Mathf.Sin(holdT * 3.2f + SlotAngle * 3f) * 0.22f;
            drillTurn = Mathf.Lerp(drillTurn, Mathf.Clamp(Tunnel.Delta(drillA, a) * 3.4f, -2.2f, 2.2f), 1f - Mathf.Exp(-6f * dt));
            drillA = Tunnel.Wrap(drillA + drillTurn * dt);
            drillZ += Mathf.Clamp((z - drillZ) * 2.6f, -9f, 9f) * dt;
            drillS += (s - drillS) * (1f - Mathf.Exp(-3f * dt));
            return Tunnel.Point(drillA, drillZ, drillS);
        }

        /// <summary>One shot straight down its own lane, from far enough off to be seen coming.</summary>
        internal void Spit(Game game)
        {
            if (Dead || Pos.z < 8f) return;
            game.Shots.FireEnemy(Pos, Tunnel.AngleOf(Pos), (Wave != null ? Wave.Spec.ShotSpeed : 15f) * 0.85f, 0.9f);
        }

        /// <summary>How many have been destroyed by you since the game began: what the Avenger counts.</summary>
        internal static int Destroyed { get; private set; }

        /// <summary>It goes up by its own doing, for no points.</summary>
        internal void Burst() { if (!Dead) Die(Game.I, false); }
    }
}
