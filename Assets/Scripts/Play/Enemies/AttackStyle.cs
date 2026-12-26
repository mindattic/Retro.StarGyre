using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// How one kind of enemy fights (RSG-T249), one of these to each enemy. It says where the enemy is by setting A (angle), Z (depth) and
    /// S (1 on the cone of fire, more is wide of it), from Attack, which runs like a coroutine but in the enemy's own turn.
    /// Foes.cs tells how to add a kind.
    /// </summary>
    public abstract class AttackStyle
    {
        protected Enemy E { get; private set; }
        protected Game G => Game.I;
        protected PlayerShip Ship => Game.I.Player;
        protected float Dt { get; private set; }
        /// <summary>Seconds since it was made.</summary>
        protected float Life { get; private set; }

        /// <summary>The others of its pair or pack, itself included, and which of them it is.</summary>
        protected AttackStyle[] Mates { get; private set; }
        protected int Index { get; private set; }
        /// <summary>The enemy that launched it, if one did.</summary>
        protected Enemy Mother { get; private set; }

        protected float A, Z, S = 1f;
        /// <summary>From the wave: how much faster than usual it goes about it (0.8 to 1.35), and how fast its shots fly.</summary>
        protected float Haste { get; private set; } = 1f;
        protected float ShotSpeed { get; private set; } = 15f;

        /// <summary>The way it points; zero for at the ring where it is. Nose down by Tilt, so that the player sees the top of it.</summary>
        protected Vector3 Heading;
        protected float Tilt = 16f, Agility = 7f, Lean = 14f;
        /// <summary>How hard its engines burn, 0 to 2.</summary>
        protected float Throttle = 0.6f;
        /// <summary>It is in the middle of something it can't break off: the end of its wave waits for it.</summary>
        protected bool Busy;

        readonly Stack<IEnumerator> doing = new Stack<IEnumerator>();
        readonly List<LiveLine> lines = new List<LiveLine>();
        readonly List<Transform> jets = new List<Transform>();
        Transform model;
        float startDelay, swing, lastAngle;
        bool leaving, posed;

        // ---------------------------------------------------------------- what a kind writes

        /// <summary>Its model, nose at +z and up at +y, called once for the whole kind. Name what moves.</summary>
        protected abstract void Build(Transform root);
        /// <summary>Find what moves in this one's copy.</summary>
        protected virtual void Rig() { }
        protected abstract IEnumerator Attack();
        protected virtual void Pose() { }
        /// <summary>Does it stop a shot at this angle between these depths, and how deep? For shields; asked before anything behind it is hit.</summary>
        public virtual bool Covers(float angle, float prevZ, float z, out float at) { at = 0f; return false; }
        /// <summary>Something it covers with was hit.</summary>
        public virtual void Stopped(float angle) { }
        /// <summary>It is dead, gone or leaving. Its lines are already out.</summary>
        protected virtual void Ended() { }

        // ---------------------------------------------------------------- what it can use

        protected Transform Find(string name)
        {
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            Debug.LogError($"[StarGyre] {E.name} has no {name}");
            return model;
        }

        /// <summary>A line or curve of light that warns and then kills. It goes out with the enemy.</summary>
        protected LiveLine Line(Color color, int points = 2)
        {
            LiveLine l = LiveLine.Create(G, E, color, points);
            lines.Add(l);
            return l;
        }

        protected IEnumerator Wait(float seconds) { for (float t = 0f; t < seconds; t += Dt) yield return null; }

        /// <summary>each(k), k from 0 to 1, over so many seconds.</summary>
        protected IEnumerator Over(float seconds, Action<float> each)
        {
            for (float t = 0f; t < seconds; t += Dt) { each(t / seconds); yield return null; }
            each(1f);
        }

        static float lastTurn;

        /// <summary>Wait to attack: until there is a ship to attack that has finished respawning, and a moment after anyone else's attack began.</summary>
        protected IEnumerator Turn(float gap = 0.9f)
        {
            for (float t = 0f; t < startDelay; t += Dt) yield return null;
            startDelay = 0f;
            while (!Ship.Alive || Ship.Shielded || RingClaim.Held || (Time.time >= lastTurn && Time.time < lastTurn + gap)) yield return null;
            lastTurn = Time.time;
        }

        /// <summary>Swing round towards an angle at so many radians a second.</summary>
        protected void Track(float angle, float rate) => A += Mathf.Clamp(Tunnel.Delta(A, angle), -rate * Dt, rate * Dt);

        /// <summary>Straight through somewhere, at the ring where angle is, and on past the ship.</summary>
        protected static Vector3 Beyond(Vector3 from, float angle, float past = 14f)
        {
            Vector3 at = Tunnel.Ring(angle);
            return at + (at - from).normalized * past;
        }

        // ---------------------------------------------------------------- run by Enemy

        internal Transform Dress(Enemy e, Foe foe)
        {
            E = e;
            Mates = new[] { this };
            model = Foes.Copy("foe " + foe.Name, e.transform, Build);
            foreach (Transform t in model.GetComponentsInChildren<Transform>()) if (t.name == FoeArt.JetName) jets.Add(t);
            Rig();
            return model;
        }

        internal void Join(WaveSpec spec, AttackStyle[] mates, int index, int place)
        {
            Mates = mates;
            Index = index;
            startDelay = 0.4f + place * 0.7f;
            A = E.SlotAngle;
            Z = E.SlotZ;
            Haste = Mathf.Clamp(2.8f / spec.FireEvery, 0.8f, 1.35f);
            ShotSpeed = spec.ShotSpeed;
        }

        internal void Launched(Enemy mother, Vector3 at)
        {
            Mother = mother;
            A = Tunnel.AngleOf(at);
            Z = at.z;
            S = new Vector2(at.x, at.y).magnitude / Mathf.Max(0.1f, Tunnel.ConeRadius(at.z));
            if (mother != null && mother.Style != null) { Haste = mother.Style.Haste; ShotSpeed = mother.Style.ShotSpeed; }
        }

        internal Vector3 Station() => Tunnel.Point(A, Z, S);

        internal void Step(float dt)
        {
            Dt = dt;
            if (leaving && !Busy) { E.Leave(); return; }
            if (doing.Count == 0) doing.Push(Attack());
            while (doing.Count > 0)
            {
                IEnumerator top = doing.Peek();
                if (!top.MoveNext()) { doing.Pop(); if (doing.Count == 0) break; continue; }
                if (top.Current is IEnumerator inner) { doing.Push(inner); continue; }
                break;
            }
            if (!E.Dead) E.transform.position = Station();
        }

        /// <summary>The wave is over: may it go now? If not it goes as soon as it can.</summary>
        internal bool LetGo()
        {
            leaving = true;
            if (Busy) return false;
            End();
            return true;
        }

        internal void End()
        {
            foreach (LiveLine l in lines) if (l != null && !l.Dead) l.Remove();
            lines.Clear();
            Ended();
        }

        internal void Carry(float dt)
        {
            Dt = dt;
            Life += dt;
            Vector3 at = E.transform.position;
            float angle = Tunnel.AngleOf(at);
            Vector3 way = Heading == Vector3.zero ? Tunnel.Ring(angle) + Vector3.back * 6f - at : Heading;
            float turning = posed && dt > 0f ? Mathf.Clamp(Tunnel.Delta(lastAngle, angle) / dt, -3f, 3f) : 0f;
            lastAngle = angle;
            swing = Mathf.Lerp(swing, turning, 1f - Mathf.Exp(-dt * 6f));
            Quaternion look = Quaternion.LookRotation(way, -new Vector3(at.x, at.y, 0f)) * Quaternion.Euler(Heading == Vector3.zero ? Tilt : 0f, 0f, swing * Lean);
            model.rotation = posed ? Quaternion.Slerp(model.rotation, look, 1f - Mathf.Exp(-dt * Agility)) : look;
            posed = true;
            for (int i = 0; i < jets.Count; i++)
                jets[i].localScale = new Vector3(1f, 1f, Throttle * (0.75f + 0.5f * Mathf.PerlinNoise(Life * 9f, i * 3.7f + Index)));
            Pose();
        }
    }

    /// <summary>
    /// Two that attack as one: the first of them still alive calls it and both start together, with the same Mark (the ship's angle then)
    /// and Way (1 or -1). Side is 1 for one of them and -1 for the other.
    /// </summary>
    public abstract class PairStyle : AttackStyle
    {
        protected float Mark { get; private set; }
        protected float Way { get; private set; } = 1f;
        protected float Side => Index == 0 ? 1f : -1f;
        /// <summary>The other one, or null once it is dead.</summary>
        protected PairStyle Mate
        {
            get
            {
                if (Mates.Length < 2) return null;
                var m = (PairStyle)Mates[1 - Index];
                return m == null || m.E == null || m.E.Dead || m.E.State == Enemy.Phase.Leave ? null : m;
            }
        }

        bool waiting, called;

        protected IEnumerator Cue()
        {
            waiting = true;
            called = false;
            while (!called)
            {
                PairStyle mate = Mate;
                if (mate == null || (Index == 0 && mate.waiting))
                {
                    yield return Turn(1.3f);
                    mate = Mate;
                    Call(Ship.Angle, UnityEngine.Random.value < 0.5f ? 1f : -1f);
                    mate?.Call(Mark, Way);
                    yield break;
                }
                yield return null;
            }
        }

        void Call(float mark, float way) { Mark = mark; Way = way; called = true; waiting = false; }
    }
}
