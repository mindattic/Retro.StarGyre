using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The rendezvous (RSG-T193): after every fifth stage, in the dark of the crossing, the tender ISOBEL comes back out of the way ahead,
    /// the ship is taken into her bay, and the menu offers what she can do. The place to come is built meanwhile, as in any crossing; the
    /// dark lasts until the ship is launched. Launched before she is alongside, there is no docking at all.
    /// </summary>
    public sealed class Rendezvous : MonoBehaviour
    {
        public static Rendezvous I { get; private set; }

        // Where the mouth of her bay lies when she is alongside: a ship's breadth clear of the ring.
        static readonly Vector3 Alongside = new Vector3(9.8f, -1f, 4f);
        const float Speed = 50f, Gap = 26f, Offered = 2.9f, In = 1.5f, Out = 0.65f;

        /// <summary>The menu is up: she is alongside, or nearly.</summary>
        public bool Docked { get; private set; }

        /// <summary>She is about, coming or going.</summary>
        public bool Near => ship != null;

        Tender ship;
        Crossing way;
        bool launched, changing;
        float off, speed, age, held, left;

        public static void Create(Transform parent)
        {
            var go = new GameObject("Rendezvous");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<Rendezvous>();
        }

        /// <summary>From the crossing's beginning until the launch; what is left of her falls behind by itself.</summary>
        public IEnumerator Run(Crossing through, int visits)
        {
            Clear();
            PlayerShip player = Game.I.Player;
            way = through;
            way.Waiting = true;
            off = way.Ends + Gap + Tender.Astern;
            speed = age = held = 0f;
            launched = false;
            ship = Tender.Create(transform);
            Place();
            // Hidden by the dark while she is put together.
            IEnumerator build = ship.Build(visits);
            while (build.MoveNext()) yield return null;
            while (!launched && way != null && way.Busy)
            {
                if (!Docked && age > Offered && player.Alive && !player.Rolling)
                {
                    Docked = true;
                    player.Controllable = false;
                    GameInput.I.UiCapturesTouch = true;
                }
                // Nobody at the menu under the autopilot.
                if (Docked && SelfTest.Active && !SelfTest.Keyed && age > 16f) Launch();
                yield return null;
            }
            if (!launched) { Docked = true; Launch(); }       // the crossing was broken off
            // A ship just bought is seen in its place before it goes.
            while (changing) yield return null;
            if (way != null) way.Waiting = false;
        }

        /// <summary>Chosen in the menu.</summary>
        public void Launch()
        {
            if (!Docked || launched) return;
            launched = true;
            Docked = false;
            left = 0f;
            GameInput.I.UiCapturesTouch = false;
            Save.Settle();
            AudioHub.I.Play(Sfx.WallPass, 0.45f, 0.7f);
        }

        /// <summary>Something was fitted or taken off.</summary>
        public void Work()
        {
            if (ship != null) ship.Busy();
            AudioHub.I.Play(Sfx.Hit, 0.35f, 0.55f);
        }

        /// <summary>Another ship was taken: the shutter comes down, and when it lifts that one is in the cradle.</summary>
        public void Change() { if (ship != null && !changing) StartCoroutine(Changing()); }

        IEnumerator Changing()
        {
            changing = true;
            while (ship != null && held < 1f) yield return null;
            if (ship != null && held >= 1f)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.4f, 0.6f);
                while (ship != null && ship.Shut < 1f) { ship.Shut = Mathf.MoveTowards(ship.Shut, 1f, Time.deltaTime / 0.5f); yield return null; }
                Game.I.Player.Refit();
                yield return null;
                while (ship != null && ship.Shut > 0f) { ship.Shut = Mathf.MoveTowards(ship.Shut, 0f, Time.deltaTime / 0.5f); yield return null; }
            }
            changing = false;
        }

        /// <summary>The run has ended, or another begins: put everything back.</summary>
        public void Clear()
        {
            StopAllCoroutines();
            if (way != null) way.Waiting = false;
            if (Docked) GameInput.I.UiCapturesTouch = false;
            Docked = launched = changing = false;
            held = 0f;
            way = null;
            PlayerShip player = Game.I != null ? Game.I.Player : null;
            if (player != null) { player.Held = 0f; player.Refit(); }
            if (ship != null) Destroy(ship.gameObject);
            ship = null;
        }

        void Place()
        {
            Vector3 at = Alongside + new Vector3(0f, 0f, off);
            if (Railscape.I != null && off > 0f) at += Railscape.I.Bend(at.z) - Railscape.I.Bend(Alongside.z);
            ship.transform.localPosition = at;
        }

        void Update()
        {
            if (ship == null || Game.I == null || Game.I.Paused) return;
            float dt = Time.deltaTime;
            PlayerShip player = Game.I.Player;
            age += dt;
            bool going = launched && !changing;
            if (!going)
            {
                // She follows the torn edge of the old world in, and slows to lie alongside once that has gone by.
                float least = way != null && way.Busy ? way.Ends + Gap + Tender.Astern : 0f, was = off;
                off = Mathf.SmoothDamp(off, 0f, ref speed, 0.85f, 90f, dt);
                if (off < least) { off = least; speed = dt > 0f ? Mathf.Max(-Speed * 1.4f, (off - was) / dt) : speed; }
                bool take = Docked || launched;
                held = Mathf.MoveTowards(held, take && off < 2.5f ? 1f : 0f, dt / In);
                ship.Grip = Mathf.MoveTowards(ship.Grip, held >= 1f && off < 0.2f ? 1f : 0f, dt / 0.5f);
            }
            else
            {
                left += dt;
                ship.Grip = Mathf.MoveTowards(ship.Grip, 0f, dt / 0.22f);
                bool was = held > 0f;
                if (left > 0.14f) held = Mathf.MoveTowards(held, 0f, dt / Out);
                if (held < 0.2f && !player.Controllable) player.Controllable = true;
                // The ship has to be out of the bay before she drops back past it.
                if (!was || held < 0.35f) speed = Mathf.Max(speed - 60f * dt, way != null && way.Busy && way.Ends > -40f ? -Speed : -75f);
                off += speed * dt;
                if (off < -(Tender.Ahead + Alongside.z - Tunnel.CameraZ + 6f))
                {
                    player.Held = 0f;
                    Destroy(ship.gameObject);
                    ship = null;
                    way = null;
                    return;
                }
            }
            Place();
            player.HeldAt = ship.transform.position + Tender.Cradle;
            player.Held = Mathf.SmoothStep(0f, 1f, held);
        }
    }
}
