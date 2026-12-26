using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The second form (RSG-T313). A boss that has one says so with <see cref="HasSecond"/>, builds what it will need in Build
    /// with Form = 2 on the weak points that belong to it, and writes two things more: Metamorphosis (the transformation, to be
    /// watched: nothing can be hurt, and nothing it does may kill) and SecondRound (its new pattern). When the core falls the
    /// first time the kit stops the fight, hides the first form's weak points, fills the core again and plays Metamorphosis.
    /// </summary>
    public abstract partial class KitBoss
    {
        public virtual bool HasSecond => false;
        /// <summary>True while it changes: every shot rings off, and it leaves the ship alone.</summary>
        public bool Turning { get; private set; }

        /// <summary>The core's share of the second form's health, against the Form 2 weak points' own shares.</summary>
        protected virtual int SecondCore => 100;
        /// <summary>As Uptime, for the second form.</summary>
        protected virtual float SecondUptime => Uptime;
        float secondCore;

        /// <summary>The transformation, three to five seconds.</summary>
        protected virtual IEnumerator Metamorphosis() { yield break; }
        /// <summary>One turn of the second form's pattern. Look at <see cref="Halved"/>, which starts afresh, for what changes.</summary>
        protected virtual IEnumerator SecondRound() => Round();
        /// <summary>Per-frame posing after the kit's own: called in both forms for one with a second, so look at Form.</summary>
        protected virtual void PoseSecond(float dt) { }

        internal sealed override bool Becoming => Turning;
        private protected sealed override bool Rises()
        {
            if (!HasSecond || Form == 2) return false;
            if (SelfTest.Active) Debug.Log($"[StarGyre] boss changes: {Title} in {FightTime:0.0}s, gun {G.Player.WeaponName}");
            Turning = true;
            Hush();
            G.Shots.ClearEnemyShots();
            Become.Clear(G);
            for (int i = 0; i < Core.R.Length; i++) if (Core.R[i] != null) Core.R[i].sharedMaterial = Core.M[i];
            Core.Flash = 0f;
            CoreOpen = false;
            foreach (Part p in Parts)
            {
                if (p.Form != 1) continue;
                p.Alive = p.Targetable = false;
                p.Burns = false;
            }
            Vfx.I.Fireball(CentrePos, 3.2f, Core.Color);
            Effects.I.Burst(CentrePos, Core.Color, 3.4f, 20, false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f);
            Juice.I.Flash(Core.Color, 0.35f);
            Juice.I.HitStop(0.12f);
            G.AddScore(5000, CentrePos);
            Form = 2;
            Halved = false;
            foreach (Part p in Parts) if (p.Form == 2) { p.Alive = true; p.Hp = p.Max; }
            // The gun is allowed for as it was in Init: the core's old health has it in already.
            int gun = G.Player != null ? G.Player.Power : 1;
            Core.Max = Mathf.Max(1, Mathf.RoundToInt(secondCore * (1f + (Toughness - 1f) * (gun >= 3 ? 1f : gun == 2 ? 0.35f : 0f))));
            Core.Hp = 1;
            Core.Alive = true;
            StartCoroutine(Second());
            return true;
        }

        IEnumerator Second()
        {
            StartCoroutine(Fill());
            yield return Metamorphosis();
            Core.Hp = Core.Max;
            Turning = false;
            bool turned = false;
            while (true)
            {
                while (Held) yield return null;
                yield return SecondRound();
                if (Halved && !turned) { turned = true; yield return SecondHalfTime(); }
                yield return null;
            }
        }

        /// <summary>Once, on the hit that takes the second form to half.</summary>
        protected virtual void OnSecondHalved() { }
        /// <summary>Once, when the round the second form was halved in is over.</summary>
        protected virtual IEnumerator SecondHalfTime() { yield break; }

        /// <summary>Its bar fills again while it changes, to be read as: not over.</summary>
        IEnumerator Fill()
        {
            for (float t = 0f; Turning && t < 3f; t += Time.deltaTime)
            {
                Core.Hp = Mathf.Max(1, Mathf.RoundToInt(Core.Max * Tunnel.EaseOut(t / 3f)));
                yield return null;
            }
        }
    }
}
