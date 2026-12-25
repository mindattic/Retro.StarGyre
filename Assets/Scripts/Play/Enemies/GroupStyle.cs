using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A kind that comes as a group and attacks as one (RSG-T251). The head, the first of them still alive, calls each attack and all of
    /// them start it together with the same Mark, Way and Luck. If the head dies the next one is the head.
    /// </summary>
    public abstract class GroupStyle : AttackStyle
    {
        /// <summary>The ship's angle when the attack was called, which way round it goes (1 or -1), and a number from 0 to 1.</summary>
        protected float Mark, Way = 1f, Luck;

        bool waiting, called, placed;

        /// <summary>Still in the fight: not dead, and not on its way out.</summary>
        protected static bool Here(AttackStyle mate) => mate is GroupStyle m && m.E != null && !m.E.Dead && m.E.State != Enemy.Phase.Leave;

        protected bool Head
        {
            get
            {
                foreach (AttackStyle m in Mates) { if (m == this) return true; if (Here(m)) return false; }
                return true;
            }
        }

        protected int Living { get { int n = 0; foreach (AttackStyle m in Mates) if (Here(m)) n++; return n; } }

        /// <summary>Called once, when it knows which of them it is.</summary>
        protected virtual void Placed() { }
        /// <summary>Every frame, on the way in and out too: keep its place and turn its joints.</summary>
        protected virtual void Joints() { }

        protected sealed override void Pose()
        {
            if (!placed) { placed = true; Placed(); }
            Joints();
        }

        /// <summary>Wait for the head to call the attack. The head waits for the others to be ready, but not for long.</summary>
        protected IEnumerator Cue(float gap = 1.3f)
        {
            waiting = true;
            called = false;
            for (float t = 0f; !called; t += Dt)
            {
                if (Head && (Ready() || t > 5f))
                {
                    yield return Turn(gap);
                    if (called) break;
                    float mark = Ship.Angle, way = Random.value < 0.5f ? 1f : -1f, luck = Random.value;
                    foreach (AttackStyle a in Mates) if (Here(a)) ((GroupStyle)a).Call(mark, way, luck);
                    break;
                }
                yield return null;
            }
            waiting = false;
        }

        bool Ready()
        {
            foreach (AttackStyle a in Mates) if (Here(a) && !((GroupStyle)a).waiting) return false;
            return true;
        }

        void Call(float mark, float way, float luck)
        {
            if (!waiting) return;
            Mark = mark; Way = way; Luck = luck;
            called = true;
        }
    }

    public sealed partial class Enemy
    {
        /// <summary>One of a group that is more than the rest of them (RSG-T251).</summary>
        public void Promote(int hp, int points, float radius)
        {
            Hp = hp; Points = points; Radius = radius;
            role = EnemyKind.Bruiser;
        }

        /// <summary>Put this much strength back in it, or take it down to that; never the end of it.</summary>
        public void Mend(int hp) { if (!Dead) Hp = Mathf.Max(1, hp); }

        /// <summary>Everything it is drawn with.</summary>
        public MeshRenderer[] Drawn => model.GetComponentsInChildren<MeshRenderer>(true);
    }
}
