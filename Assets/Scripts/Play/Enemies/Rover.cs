using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What the kinds of RSG-T312 share.</summary>
    public abstract class RoverStyle : LairStyle
    {
        /// <summary>Could it have the ring to itself? Set by Room.</summary>
        protected bool Clear { get; private set; }

        /// <summary>Wait a while for the walls to be past before an attack that fills the ring; Clear says if they were.</summary>
        protected IEnumerator Room()
        {
            for (float t = 0f; t < 6f; t += 0.3f)
            {
                Clear = !RingClaim.Crowded(G);
                if (Clear) yield break;
                yield return Wait(0.3f);
            }
        }

        protected void Shoot(Vector3 from, float angle, Color flash, float pace = 1f, float size = 1f)
        {
            if (!Ship.Alive) return;
            G.Shots.FireEnemy(from, angle, ShotSpeed * pace, size);
            Effects.I.Muzzle(from, flash, 0.7f);
        }

        /// <summary>What it does when there is no room for its own attack: a few plain shots with a pause to move in between.</summary>
        protected IEnumerator Plain(Transform muzzle, Color flash, int shots = 2)
        {
            for (int i = 0; i < shots; i++)
            {
                Shoot(muzzle.position, Ship.Angle, flash, 0.9f);
                yield return Wait(0.55f / Haste);
            }
        }

        /// <summary>Along the ring at an angle, the way it is being followed (1 or -1).</summary>
        internal static Vector3 Along(float angle, float way) => new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle), 0f) * way;

        /// <summary>Does the ship stand within half radians of an angle, a little of its own width counted in?</summary>
        protected bool ShipIn(float angle, float half) => Ship.Alive && Mathf.Abs(Tunnel.Delta(angle, Ship.Angle)) < half + 0.05f;
    }

    /// <summary>Who a shield ship stands in front of: the nearest round the ring of those that work from the back.</summary>
    public static class Escort
    {
        public static float Ward(Game g, Enemy me)
        {
            float best = float.MaxValue, at = float.NaN;
            var all = g.EnemiesView;
            for (int i = 0; i < all.Count; i++)
            {
                Enemy e = all[i];
                if (e == null || e.Dead || !(e.Style is Sniper || e.Style is Carrier || e.Style is Conductor || e.Style is RepairTender || e.Style is Homer || e.Style is Jammer)) continue;
                float a = Tunnel.AngleOf(e.Pos), d = Mathf.Abs(Tunnel.Delta(Tunnel.AngleOf(me.Pos), a));
                if (d < best) { best = d; at = a; }
            }
            return at;
        }
    }
}
