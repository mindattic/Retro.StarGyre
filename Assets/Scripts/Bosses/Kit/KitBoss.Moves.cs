using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// How a kit boss gets about and how it ends (RSG-T111). Every move is a coroutine for Round to yield on, or to start
    /// beside an attack. The ones that bring it through the ring warn first, and whatever touches the ship kills it.
    /// </summary>
    public abstract partial class KitBoss
    {
        // The coroutine drives these; the danger the ram poses is worked out from them.
        float ramIn = -1f, ramRate;     // seconds until it is level with the ring, and how fast it circles there

        /// <summary>Slide to an angle, distance and depth.</summary>
        protected IEnumerator Glide(float seconds, float angle, float outward, float depth)
        {
            float a0 = BodyOut < 0.02f ? angle : BodyAngle, o0 = BodyOut, z0 = CurrentZ, turn = Tunnel.Delta(a0, angle);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, seconds);
                float e = Tunnel.EaseInOut(t);
                BodyAngle = Tunnel.Wrap(a0 + turn * e);
                BodyOut = Mathf.Lerp(o0, outward, e);
                CurrentZ = Mathf.Lerp(z0, depth, e);
                yield return null;
            }
        }

        /// <summary>Back to the middle, where it started.</summary>
        protected IEnumerator Home(float seconds = 1.2f) => Glide(seconds, BodyAngle, 0f, Z);

        /// <summary>Circle the tunnel at its own depth: only the side of the tunnel it is on can reach it.</summary>
        protected IEnumerator OrbitRim(float radiansPerSecond, float seconds, float outward = 0.75f)
        {
            float from = BodyOut, ease = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                ease = Mathf.Min(1f, ease + Time.deltaTime);
                BodyOut = Mathf.Lerp(from, outward, Tunnel.EaseInOut(ease));
                BodyAngle = Tunnel.Wrap(BodyAngle + radiansPerSecond * ease * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>Fall back down the tunnel, further from your guns, and wait there; Home brings it back.</summary>
        protected IEnumerator Retreat(float depth, float seconds, float hold = 0f)
        {
            yield return Glide(seconds, BodyAngle, 0f, depth);
            yield return Wait(hold);
        }

        /// <summary>
        /// Line up on an angle, draw back, then come straight through the ring and past you, and fly in again from the deep.
        /// With outward 0 it comes through the middle: the ring is safe and a roll is death. With outward 1 it takes a side.
        /// </summary>
        protected IEnumerator Charge(float angle, float outward, float warn = 1f, float seconds = 1.1f)
        {
            Warn();
            float drawn = Z + 5f;
            ramIn = warn + seconds;
            Ram();
            StartCoroutine(CountRam());
            yield return Glide(warn, angle, outward, drawn);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.6f);
            const float past = -11f;
            float level = drawn / seconds;      // steady, so the moment it is level is the moment that was warned of
            while (CurrentZ > past) { CurrentZ -= level * Time.deltaTime; yield return null; }
            ramIn = -1f;
            Juice.I.Shake(0.5f);
            // It is behind the camera now; bring it round through the far dark, as it first came.
            BodyOut = 0f;
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / 2f;
                CurrentZ = Mathf.Lerp(Tunnel.FarZ - 5f, Z, Tunnel.EaseOut(t));
                yield return null;
            }
        }

        /// <summary>
        /// Come down to the ring on the far side from you and roll round it like a wheel; stay ahead of it, or barrel roll
        /// across once it has gone by. Slower than you by design. Only what is at depth can be shot, so nothing hurts it there.
        /// </summary>
        protected IEnumerator RollRound(float direction, float turns, float seconds, float warn = 1.6f)
        {
            Warn();
            float rate = Mathf.Min(3.2f, turns * Tunnel.TwoPi / seconds) * Mathf.Sign(direction);
            float side = Tunnel.Wrap(G.Player.Angle + Mathf.PI), spinWas = SpinSpeed;
            ramIn = warn;
            Ram();
            StartCoroutine(CountRam());
            yield return Glide(warn, side, 1f, 0f);
            SpinSpeed = -rate * Tunnel.RingRadius / Mathf.Max(1f, Body.Radius);     // it grips the ring as it goes
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                ramRate = rate * Mathf.Clamp01(t * 2f);
                BodyAngle = Tunnel.Wrap(BodyAngle + ramRate * Time.deltaTime);
                if (Random.value < 0.4f) Effects.I.Sparks(Tunnel.Point(BodyAngle, 0f, 1.1f), new Color(1f, 0.7f, 0.35f), 1);
                yield return null;
            }
            ramIn = -1f; ramRate = 0f;
            SpinSpeed = spinWas;
            yield return Home(1.4f);
        }

        /// <summary>Its pieces come apart to this distance; stagger sends every other one that much nearer (at different depths,
        /// so a shot past one can meet the next). Weak points mounted on a piece go with it.</summary>
        protected IEnumerator Split(float outward, float seconds, float stagger = 0f, float swirl = 0f)
        {
            var from = pieces.ConvertAll(c => (c.Angle, c.Out, c.Z));
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, seconds);
                float e = Tunnel.EaseInOut(t);
                for (int i = 0; i < pieces.Count; i++)
                {
                    Piece c = pieces[i];
                    if (c == body) continue;
                    c.Angle = from[i].Angle + swirl * e;
                    c.Out = Mathf.Lerp(from[i].Out, outward, e);
                    c.Z = Mathf.Lerp(from[i].Z, i % 2 == 0 ? -stagger : 0f, e);
                }
                yield return null;
            }
        }

        /// <summary>The pieces come back together.</summary>
        protected IEnumerator Join(float seconds)
        {
            var from = pieces.ConvertAll(c => (c.Angle, c.Out, c.Z));
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, seconds);
                float e = Tunnel.EaseInOut(t);
                for (int i = 0; i < pieces.Count; i++)
                {
                    Piece c = pieces[i];
                    if (c == body) continue;
                    c.Angle = from[i].Angle + Tunnel.Delta(from[i].Angle, c.RestAngle) * e;
                    c.Out = Mathf.Lerp(from[i].Out, c.RestOut, e);
                    c.Z = Mathf.Lerp(from[i].Z, 0f, e);
                }
                yield return null;
            }
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f);
        }

        protected void Warn() => AudioHub.I.Play(Sfx.Warning, 0.6f, 1.3f);

        // ---------------------------------------------------------------- running into it

        IEnumerator CountRam()
        {
            while (ramIn > 0f) { ramIn = Mathf.Max(0f, ramIn - Time.deltaTime); yield return null; }
        }

        void Ram() => G.AddHazard(BossRam.Create(G.HazardRoot, this));

        internal bool Ramming => ramIn >= 0f && State == St.Fight;
        internal float RamDepth => BodyDepth;

        /// <summary>Is this point across the tunnel (world units) inside the boss? Override for a body that isn't round, such as
        /// arms with room between them.</summary>
        protected internal virtual bool Touches(Vector2 at, float hull)
        {
            foreach (Piece c in pieces)
            {
                Vector3 p = PiecePos(c);
                if (c.Solid && Vector2.Distance(new Vector2(p.x, p.y), at) < c.Radius + hull) return true;
            }
            return false;
        }

        /// <summary>Will a ship on the ring at this angle be hit within so many seconds? For the autopilot, and safe respawns.</summary>
        internal bool WillRam(float angle, float within)
        {
            if (!Ramming || ramIn > within) return false;
            // Try the body where it will be: on the ring's plane, and a little further round if it is circling.
            float z = CurrentZ, a = BodyAngle;
            bool hit = false;
            CurrentZ = 0f;
            Vector3 ship = Tunnel.Ring(angle);
            for (int i = 0; i < (ramRate == 0f ? 1 : 5) && !hit; i++)
            {
                BodyAngle = a + ramRate * 0.12f * i;
                hit = Touches(ship, Hazard.HullHalf + 0.2f);
            }
            CurrentZ = z; BodyAngle = a;
            return hit;
        }

        // ---------------------------------------------------------------- endings

        /// <summary>How it ends: one of the endings below, or its own. The kit clears the shots before and calls time after.</summary>
        protected abstract IEnumerator Die();

        protected sealed override IEnumerator DeathSequence()
        {
            MarkDying();
            ramIn = -1f; ramRate = 0f;
            G.Shots.ClearEnemyShots();
            yield return Die();
            // Whatever an ending leaves standing blows apart; nothing just stops being there (RSG-T177).
            BlowApart(1.8f);
            HideAll();
            yield return Wait(2f);
            Finish();
        }

        protected void HideAll() { foreach (Transform c in transform) c.gameObject.SetActive(false); }

        MeshRenderer[] Meshes()
        {
            MeshRenderer[] all = GetComponentsInChildren<MeshRenderer>();
            // Outermost first.
            System.Array.Sort(all, (x, y) => (y.transform.position - CentrePos).sqrMagnitude.CompareTo((x.transform.position - CentrePos).sqrMagnitude));
            return all;
        }

        /// <summary>The last flash and bang, sized to the fight.</summary>
        protected void Blast(float size = 6f)
        {
            Vfx.I.Fireball(CentrePos, size * 0.75f, Core != null ? Core.Color : Color.white);
            Effects.I.Burst(CentrePos, Core != null ? Core.Color : Color.white, size * 0.75f, 24, false);
            BlowApart(1.6f + size * 0.08f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(1f);
            Juice.I.Flash(Color.white, 0.7f);
            Juice.I.HitStop(0.12f);
        }

        /// <summary>Its lights go out from the rim inward, one by one, and it hangs there dark; then it goes up.</summary>
        protected IEnumerator GoDark(float seconds = 2.4f)
        {
            SpinSpeed *= 0.3f;
            MeshRenderer[] all = Meshes();
            Material dead = Look.Lit(new Color(0.05f, 0.05f, 0.06f));
            int gone = 0;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                int upTo = Mathf.Min(all.Length, Mathf.CeilToInt(all.Length * t / seconds));
                for (; gone < upTo; gone++)
                {
                    if (all[gone] == null) continue;
                    all[gone].sharedMaterial = dead;
                    if (gone % 4 == 0) AudioHub.I.Play(Sfx.Ping, 0.35f, 0.5f);
                }
                yield return null;
            }
            yield return Wait(0.5f);
            Blast();
        }

        /// <summary>Everything on it is drawn into the middle, faster and faster, until there is nothing but the flash.</summary>
        protected IEnumerator Implode(float seconds = 1.8f)
        {
            Vector3 size = transform.localScale;
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / seconds;
                float e = Mathf.Clamp01(t);
                SpinSpeed = Mathf.Lerp(1f, 14f, e);
                transform.localScale = size * Mathf.Max(0.02f, 1f - e * e * e);
                if (Random.value < 0.5f) Effects.I.Sparks(CentrePos + (Vector3)(Random.insideUnitCircle.normalized * R * (1f - e)), Core != null ? Core.Color : Color.white, 1);
                Juice.I.Shake(0.05f);
                yield return null;
            }
            transform.localScale = size;
            HideAll();
            Blast(5f);
        }

        /// <summary>It lets go: tips over and drops away below, small blasts following it down.</summary>
        protected IEnumerator FallAway(float seconds = 2.6f)
        {
            SpinSpeed = 0f;
            float next = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                fallen = new Vector3(0f, -4f * t * t, 3f * t * t);      // moves the body, and with it everything on it
                transform.rotation = Quaternion.Euler(24f * t, 0f, 9f * t * t);
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = 0.22f;
                    Vfx.I.Fireball(CentrePos + Random.insideUnitSphere * R * 0.6f, 1.3f, new Color(1f, 0.6f, 0.25f));
                    AudioHub.I.Play(Sfx.Boom, 0.5f, Random.Range(0.6f, 0.9f));
                }
                yield return null;
            }
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
            Juice.I.Shake(0.7f);
        }

        /// <summary>Spins up until its parts tear loose and are flung off, outermost first.</summary>
        protected IEnumerator FlyApart(float seconds = 2.4f)
        {
            MeshRenderer[] all = Meshes();
            var fling = new Vector3[all.Length];
            int loose = 0;
            for (float t = 0f; t < seconds + 0.6f; t += Time.deltaTime)
            {
                float e = Mathf.Clamp01(t / seconds), dt = Time.deltaTime;
                SpinSpeed = Mathf.Lerp(0.7f, 15f, e * e);
                int upTo = Mathf.CeilToInt(all.Length * e * e);
                for (; loose < upTo; loose++)
                {
                    Transform c = all[loose] != null ? all[loose].transform : null;
                    if (c == null) continue;
                    c.SetParent(transform, true);       // off whatever was turning it
                    Vector3 r = c.position - CentrePos;
                    fling[loose] = new Vector3(-r.y, r.x, 0f) * 3f + r * 2f + new Vector3(0f, 0f, Random.Range(-14f, 4f));
                    if (loose % 3 == 0) { Effects.I.Sparks(c.position, Color.white, 3); AudioHub.I.Play(Sfx.Hit, 0.5f, Random.Range(0.6f, 1.2f)); }
                }
                for (int i = 0; i < loose; i++)
                {
                    if (all[i] == null) continue;
                    all[i].transform.position += fling[i] * dt;
                    all[i].transform.Rotate(300f * dt, 200f * dt, 0f, Space.World);
                }
                yield return null;
            }
            Blast(4.5f);
        }

        /// <summary>It freezes white, cracks, and goes to pieces all at once, with no fire in it.</summary>
        protected IEnumerator Shatter(float seconds = 1.2f)
        {
            SpinSpeed = 0f;
            MeshRenderer[] all = Meshes();
            Material pale = Look.Glow(new Color(0.8f, 0.92f, 1f), 1.1f);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null) all[i].sharedMaterial = pale;
                if (i % 4 == 0) { AudioHub.I.Play(Sfx.Ping, 0.4f, 1.6f); yield return Wait(seconds * 4f / Mathf.Max(4, all.Length)); }
            }
            yield return Wait(0.35f);
            for (int i = 0; i < all.Length; i += Mathf.Max(1, all.Length / 24))
                if (all[i] != null) Effects.I.Debris(all[i].transform.position, new Color(0.8f, 0.92f, 1f), 3, 1.2f);
            Breakup.I.Wreck(transform, CentrePos, Vector3.zero, 1.5f, 1.9f, 0f, 130, 0f);       // cold: no fire
            HideAll();
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 1.7f);
            Juice.I.Flash(Color.white, 0.5f);
            Juice.I.Shake(0.6f);
        }

        Vector3 fallen;
    }
}
