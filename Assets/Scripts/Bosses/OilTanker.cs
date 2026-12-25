using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Rig Field's boss (RSG-T62): a rusting supertanker riding the sea bow-on, its smokestacks pouring toxic
    /// black smoke into the sky. Five deck cannons along the bow (the parts, sat along the low arc of the ring so
    /// the player shoots them from the bottom half) lob cannonballs and flaming oil drums that arc in and land on
    /// the ring: a cannonball smashes the slice it lands on, a drum bursts into a patch of burning oil that holds
    /// its slice for a moment. Every landing spot is marked while the shot is in the air, and a drum can be shot
    /// out of the sky. With the cannons gone the bridge's blast shutters fall and it is open to fire, while the
    /// ship throws everything it has, a burning slick sweeping the ring included. It dies in a fire and a black
    /// eruption that fills the sky - the climb out through that smoke is the level's next step.
    /// </summary>
    public sealed class OilTanker : Boss
    {
        public override string Title => "THE BLACK TIDE";
        public override string Subtitle => "Oil tanker";
        public override float Z => 24f;

        static readonly Color Rust = new Color(0.42f, 0.22f, 0.14f);
        static readonly Color RustDark = new Color(0.26f, 0.15f, 0.11f);
        static readonly Color Steel = new Color(0.3f, 0.31f, 0.33f);
        static readonly Color HullRed = new Color(0.45f, 0.1f, 0.08f);
        static readonly Color Caution = new Color(1f, 0.75f, 0.1f);
        static readonly Color Fire = new Color(1f, 0.5f, 0.12f);
        static readonly Color WindowLit = new Color(1f, 0.85f, 0.5f);

        // Cannons sit on the deck's front edge: angles along the low arc, pushed out so each sits at deck height.
        static readonly float[] CannonAngles = { -145f, -118f, -90f, -62f, -35f };
        const float DeckY = -5.6f;

        Transform hull, bridge, shutter, bridgeWindows;
        Transform[] cannonBodies;
        float shutterDrop, bob;

        readonly List<TankerLob> lobs = new List<TankerLob>(16);

        // ---------------------------------------------------------------- smoke (scenery)

        sealed class Puff { public Transform T; public Vector3 Vel; public float Age, Life, Size; public bool Live; }
        const int PuffCount = 64;
        readonly Puff[] puffs = new Puff[PuffCount];
        static readonly Vector3[] StackTops = { new Vector3(-4.5f, 9.5f, 48f), new Vector3(4.5f, 9.5f, 48f) };
        float smokeIn, smokeRate = 1f, puffGrow = 1f;
        int nextStack;

        protected override void Build()
        {
            // The hull: everything under one node so it can roll on the swell.
            hull = NewNode("Hull");
            MeshKit.Child(hull, "Hull", MeshKit.Box(new Vector3(22f, 8f, 64f)), Look.Lit(Rust), new Vector3(0f, -10f, 30f), Vector3.zero);
            MeshKit.Child(hull, "Boot Top", MeshKit.Box(new Vector3(22.2f, 1.2f, 64.2f)), Look.Lit(HullRed), new Vector3(0f, -12.6f, 30f), Vector3.zero);
            // The bow: a stretched diamond pointing at you.
            GameObject bow = MeshKit.Child(hull, "Bow", MeshKit.Pyramid(4, 1f, 1f), Look.Lit(Rust), new Vector3(0f, -10f, -2f), new Vector3(-90f, 0f, 0f));
            bow.transform.localScale = new Vector3(11.5f, 9f, 5.5f);
            // Deck clutter: pipe runs, hatches, rust streaks, a hazard-striped bow edge.
            for (int i = 0; i < 3; i++)
                MeshKit.Child(hull, "Pipe", MeshKit.Box(new Vector3(0.6f, 0.6f, 56f)), Look.Lit(Steel), new Vector3(-6f + i * 6f, -5.6f, 32f), Vector3.zero);
            for (int i = 0; i < 6; i++)
                MeshKit.Child(hull, "Hatch", MeshKit.Box(new Vector3(5f, 0.5f, 3.4f)), Look.Lit(RustDark), new Vector3(i % 2 == 0 ? -3f : 3f, -5.9f, 6f + i * 5.5f), Vector3.zero);
            for (int i = 0; i < 5; i++)
                MeshKit.Child(hull, "Streak", MeshKit.Box(new Vector3(1.2f, 5f, 0.2f)), Look.Lit(RustDark), new Vector3(-8f + i * 4f, -10f, -1.95f), Vector3.zero);
            for (int i = 0; i < 6; i++)
                MeshKit.Child(hull, "Stripe", MeshKit.Box(new Vector3(1.6f, 0.3f, 0.6f)), Look.Lit(i % 2 == 0 ? Caution : new Color(0.08f, 0.08f, 0.08f)), new Vector3(-9f + i * 3.6f, -5.9f, 0.2f), Vector3.zero);

            // Smokestacks at the stern.
            foreach (Vector3 top in StackTops)
            {
                MeshKit.Child(hull, "Stack", MeshKit.Box(new Vector3(2.8f, 13f, 2.8f)), Look.Lit(RustDark), top - new Vector3(0f, 6.5f, 0f), Vector3.zero);
                MeshKit.Child(hull, "Band", MeshKit.Box(new Vector3(3f, 1.1f, 3f)), Look.Lit(HullRed), top - new Vector3(0f, 1.6f, 0f), Vector3.zero);
                MeshKit.Child(hull, "Glow", MeshKit.Box(new Vector3(2.2f, 0.3f, 2.2f)), Look.Glow(Fire, 2.2f), top, Vector3.zero);
            }

            // The bridge (the core): a tall block of windows behind blast shutters.
            bridge = NewNode("Bridge");
            bridge.localPosition = new Vector3(0f, -1f, 38f);
            MeshKit.Child(bridge, "Block", MeshKit.Box(new Vector3(13f, 10f, 8f)), Look.Lit(new Color(0.55f, 0.5f, 0.45f)), Vector3.zero, Vector3.zero);
            MeshKit.Child(bridge, "Wings", MeshKit.Box(new Vector3(19f, 1.2f, 4f)), Look.Lit(Steel), new Vector3(0f, 3.4f, -1.5f), Vector3.zero);
            MeshKit.Child(bridge, "Mast", MeshKit.Box(new Vector3(0.5f, 6f, 0.5f)), Look.Lit(Steel), new Vector3(0f, 8f, 1f), Vector3.zero);
            MeshKit.Child(bridge, "Beacon", MeshKit.Octa(0.4f, 0.4f, 0.4f), Look.Glow(Look.Danger, 3f), new Vector3(0f, 11.2f, 1f), Vector3.zero);
            bridgeWindows = MeshKit.Child(bridge, "Windows", MeshKit.Box(new Vector3(11f, 1.6f, 0.3f)), Look.Glow(WindowLit, 2f), new Vector3(0f, 2.2f, -4.05f), Vector3.zero).transform;
            shutter = MeshKit.Child(bridge, "Shutter", MeshKit.Box(new Vector3(12f, 2.4f, 0.5f)), Look.Lit(RustDark), new Vector3(0f, 2.2f, -4.4f), Vector3.zero).transform;
            Core = new Part { Name = "Bridge", T = bridge, Hp = 170, Max = 170, Color = WindowLit, Size = 2.4f };

            // The deck cannons (the parts).
            cannonBodies = new Transform[CannonAngles.Length];
            float coneR = Tunnel.ConeRadius(Z);
            for (int i = 0; i < CannonAngles.Length; i++)
            {
                float a = CannonAngles[i] * Mathf.Deg2Rad;
                float rs = Mathf.Abs(DeckY / (coneR * Mathf.Sin(a)));
                Transform node = NewNode("Cannon" + i);
                // The base turns the node to face the centre; the body under it is kept upright in Animate.
                Transform body = new GameObject("Body").transform;
                body.SetParent(node, false);
                MeshKit.Child(body, "Base", MeshKit.Box(new Vector3(1.8f, 0.7f, 1.8f)), Look.Lit(Steel), Vector3.zero, Vector3.zero);
                MeshKit.Child(body, "Dome", MeshKit.Ico(0.85f, 0, 0f), Look.Lit(Rust), new Vector3(0f, 0.6f, 0f), Vector3.zero);
                MeshKit.Child(body, "Barrel", MeshKit.Box(new Vector3(0.42f, 0.42f, 2.4f)), Look.Lit(new Color(0.16f, 0.16f, 0.17f)), new Vector3(0f, 1.1f, -1.2f), new Vector3(-22f, 0f, 0f));
                MeshKit.Child(body, "Muzzle", MeshKit.Box(new Vector3(0.5f, 0.5f, 0.3f)), Look.Glow(Fire, 2.4f), new Vector3(0f, 1.55f, -2.3f), new Vector3(-22f, 0f, 0f));
                MeshKit.Child(body, "Lamp", MeshKit.Octa(0.2f, 0.2f, 0.2f), Look.Glow(Caution, 3f), new Vector3(0f, 1.5f, 0.3f), Vector3.zero);
                cannonBodies[i] = body;
                AddPart("Cannon" + i, node, a, 0.2f, 30, Fire, 1.4f, rs).ZOffset = -2f;
            }
            SpinSpeed = 0f;

            // The smoke pool.
            Transform smoke = NewNode("Smoke");
            for (int i = 0; i < PuffCount; i++)
            {
                Color c = Color.Lerp(new Color(0.05f, 0.045f, 0.045f), new Color(0.16f, 0.13f, 0.11f), (i % 4) / 3f);
                GameObject go = MeshKit.Make("Puff", MeshKit.Ico(1f, 1, 0.25f, i % 6), Look.Lit(c), smoke);
                go.SetActive(false);
                puffs[i] = new Puff { T = go.transform };
            }
            // Let the columns already be standing when it arrives.
            for (int i = 0; i < 40; i++) EmitPuff(Random.Range(0f, 4f));
        }

        // ---------------------------------------------------------------- per frame

        protected override void Animate(float dt)
        {
            // The swell: a slow roll and heave.
            bob += dt;
            hull.localRotation = Quaternion.Euler(Mathf.Sin(bob * 0.5f) * 0.8f, 0f, Mathf.Sin(bob * 0.7f) * 1.6f);
            hull.localPosition = new Vector3(0f, Mathf.Sin(bob * 0.9f) * 0.25f, 0f);
            bridge.localPosition = new Vector3(0f, -1f + hull.localPosition.y, 38f);
            bridge.localRotation = hull.localRotation;

            // Cannons stand upright on the deck whatever angle the base gives their node.
            for (int i = 0; i < cannonBodies.Length; i++) cannonBodies[i].rotation = Quaternion.identity;

            // Shutters drop once the cannons are gone; the windows burn brighter when open.
            shutterDrop = Mathf.MoveTowards(shutterDrop, CoreOpen ? 1f : 0f, dt * 0.8f);
            shutter.localPosition = new Vector3(0f, 2.2f - shutterDrop * 6f, -4.4f);
            float pulse = CoreOpen ? 0.75f + 0.25f * Mathf.Sin(bob * 7f) : 0.5f;
            bridgeWindows.localScale = new Vector3(1f, 0.8f + 0.4f * pulse, 1f);

            // Bow wash.
            if (Random.value < dt * 6f)
                Effects.I.Sparks(transform.position + new Vector3(Random.Range(-6f, 6f), -11f, -3f), new Color(0.85f, 0.9f, 0.95f), 1);

            TickSmoke(dt);
        }

        void TickSmoke(float dt)
        {
            smokeIn -= dt * smokeRate;
            while (smokeIn <= 0f) { smokeIn += 0.11f; EmitPuff(0f); }
            for (int i = 0; i < PuffCount; i++)
            {
                Puff p = puffs[i];
                if (!p.Live) continue;
                p.Age += dt;
                if (p.Age >= p.Life) { p.Live = false; p.T.gameObject.SetActive(false); continue; }
                float u = p.Age / p.Life;
                // Rising, slowing, spreading and bending off with the wind.
                p.T.localPosition += p.Vel * dt;
                p.Vel.y = Mathf.Max(1.5f, p.Vel.y - dt * 0.8f);
                p.T.localScale = Vector3.one * p.Size * (0.6f + u * 2.4f * puffGrow);
                p.T.Rotate(8f * dt, 13f * dt, 0f, Space.Self);
            }
        }

        void EmitPuff(float preAge)
        {
            for (int i = 0; i < PuffCount; i++)
            {
                Puff p = puffs[i];
                if (p.Live) continue;
                Vector3 top = StackTops[nextStack];
                nextStack = (nextStack + 1) % StackTops.Length;
                p.Live = true;
                p.Age = 0f;
                p.Life = Random.Range(4.5f, 6.5f);
                p.Size = Random.Range(1.2f, 2f);
                p.Vel = new Vector3(Random.Range(0.6f, 2.2f) * (top.x < 0f ? -1f : 1f), Random.Range(5.5f, 7.5f), Random.Range(0.5f, 2f));
                p.T.localPosition = top + hull.localPosition;
                p.T.localRotation = Random.rotation;
                p.T.gameObject.SetActive(true);
                // Fast-forward (for the columns already standing at arrival).
                if (preAge > 0f)
                {
                    float steps = Mathf.Min(preAge, p.Life * 0.9f);
                    p.Age = steps;
                    p.T.localPosition += p.Vel * steps;
                    p.T.localScale = Vector3.one * p.Size * (0.6f + steps / p.Life * 2.4f);
                }
                return;
            }
        }

        // ---------------------------------------------------------------- attacks

        protected override IEnumerator Fight()
        {
            yield return Wait(0.8f);
            int cycle = 0;
            while (true)
            {
                cycle++;
                bool armed = AnyPartAlive;
                yield return CannonVolley(armed ? 4 : 6);
                yield return Wait(armed ? 0.8f : 0.5f);
                yield return DrumBarrage(armed ? 2 : 3);
                yield return Wait(armed ? 1.1f : 0.7f);
                if (!armed || cycle % 3 == 0)
                {
                    // A burning slick sweeps the ring.
                    float start = PlayerReady ? G.Player.Angle + Mathf.PI : Random.value * Tunnel.TwoPi;
                    yield return SweepBeam(start, (Random.value < 0.5f ? 1f : -1f) * (armed ? 0.8f : 1.05f), 1.1f, armed ? 2.4f : 3f, 0.14f);
                }
                else
                {
                    Part p = RandomLivePart();
                    if (p != null) yield return AimedBurst(() => PartPos(p), 3, 0.2f, 15f, () => !p.Alive);
                }
                if (!armed) yield return RingVolley(16, 62f, 14f);
                yield return Wait(armed ? 0.9f : 0.55f);
            }
        }

        Vector3 MuzzleFrom()
        {
            Part p = RandomLivePart();
            if (p != null) return PartPos(p) + new Vector3(0f, 1.6f, -2f);
            // No cannons left: the bridge throws them.
            return transform.position + new Vector3(Random.Range(-4f, 4f), 3f, 8f);
        }

        /// <summary>Cannonballs: the first at the player, the rest stepped out either side; a roll gets you clear.</summary>
        IEnumerator CannonVolley(int count)
        {
            float centre = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
            for (int i = 0; i < count; i++)
            {
                int k = (i + 1) / 2;
                float side = i % 2 == 0 ? 1f : -1f;
                float a = centre + side * k * 0.58f + Random.Range(-0.06f, 0.06f);
                Vector3 from = MuzzleFrom();
                Launch(TankerLob.Kind.Cannonball, from, a, 1.3f);
                Effects.I.Sparks(from, Fire, 3);
                AudioHub.I.Play(Sfx.Boom, 0.5f, 0.75f);
                Juice.I.Shake(0.08f);
                yield return Wait(0.2f);
            }
        }

        /// <summary>Flaming drums: they burst into burning oil where they land - near you, not on top of each other.</summary>
        IEnumerator DrumBarrage(int count)
        {
            float centre = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
            float dir = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                float a = centre + dir * (i == 0 ? 0f : (i * 0.75f)) * (i % 2 == 0 ? 1f : -1f) + Random.Range(-0.08f, 0.08f);
                Launch(TankerLob.Kind.Drum, MuzzleFrom(), a, 1.7f);
                AudioHub.I.Play(Sfx.Roll, 0.45f, 0.5f);
                yield return Wait(0.35f);
            }
        }

        void Launch(TankerLob.Kind kind, Vector3 from, float angle, float flight)
        {
            for (int i = lobs.Count - 1; i >= 0; i--) if (lobs[i] == null || lobs[i].Dead) lobs.RemoveAt(i);
            TankerLob lob = TankerLob.Create(G.HazardRoot, kind, from, Tunnel.Wrap(angle), flight);
            G.AddHazard(lob);
            lobs.Add(lob);
        }

        protected override void OnPartDestroyed(Part p)
        {
            Effects.I.Burst(PartPos(p), new Color(0.15f, 0.12f, 0.1f), 2.4f, 16, false);
            Juice.I.Shake(0.3f);
            smokeRate += 0.15f;
            if (!AnyPartAlive)
            {
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
                G.ShowBanner("", "The bridge is open", 1.8f);
            }
        }

        // ---------------------------------------------------------------- death

        /// <summary>It goes up: fire along the hull, then a black eruption out of the stacks that fills the sky.</summary>
        protected override IEnumerator DeathSequence()
        {
            MarkDying();
            G.Shots.ClearEnemyShots();
            foreach (TankerLob l in lobs) if (l != null && !l.Dead) l.Remove();
            lobs.Clear();
            smokeRate = 3.5f;
            puffGrow = 2.2f;
            float t = 0f;
            while (t < 2.6f)
            {
                Vector3 at = transform.position + new Vector3(Random.Range(-10f, 10f), Random.Range(-6f, 3f), Random.Range(-2f, 40f));
                Effects.I.Burst(at, Random.value < 0.6f ? Fire : new Color(1f, 0.85f, 0.4f), Random.Range(2f, 4f), 14, false);
                if (Random.value < 0.5f) Effects.I.Burst(at + Vector3.up * 2f, new Color(0.1f, 0.08f, 0.07f), Random.Range(2.5f, 4.5f), 10, false);
                AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.5f, 0.8f));
                Juice.I.Shake(0.3f);
                float step = Random.Range(0.1f, 0.2f);
                t += step;
                yield return new WaitForSeconds(step);
            }
            // The tanks go: one huge fireball and the sky turns black.
            Effects.I.Burst(transform.position + new Vector3(0f, -2f, 20f), Fire, 9f, 48, false);
            Effects.I.Burst(transform.position + new Vector3(0f, 2f, 30f), new Color(0.08f, 0.06f, 0.05f), 10f, 40, false);
            for (int i = 0; i < 24; i++) EmitPuff(Random.Range(0f, 2f));
            Vfx.I.Fireball(transform.position + new Vector3(0f, -2f, 14f), 5f, Fire);
            BlowApart(2.4f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(1f);
            Juice.I.Flash(new Color(1f, 0.55f, 0.2f), 0.7f);
            Juice.I.HitStop(0.12f);
            yield return new WaitForSeconds(0.6f);
            Juice.I.Flash(new Color(0.04f, 0.03f, 0.03f), 0.9f);
            yield return new WaitForSeconds(1.5f);
            Finish();
        }
    }

    /// <summary>
    /// Something the tanker lobs (RSG-T62): a cannonball or a flaming oil drum flying an arc from the deck to a
    /// spot on the ring, marked by a blinking warning there the whole flight. A cannonball smashes the slice it
    /// lands on; a drum bursts into a patch of burning oil that holds its slice for a couple of seconds. A drum
    /// can be shot down on the way in (it pops harmlessly); a cannonball can't.
    /// </summary>
    public sealed class TankerLob : Hazard
    {
        public enum Kind { Cannonball, Drum }

        const float BallHalf = 0.17f, FireHalf = 0.24f, BurnTime = 2.3f;

        Kind kind;
        Vector3 from, to;
        float angle, flight, t, burnLeft, arc;
        bool landed;
        Transform model, marker;
        MeshRenderer markerR;
        Transform[] flames;
        Vector3 tumble;

        public static TankerLob Create(Transform parent, Kind kind, Vector3 from, float angle, float flight)
        {
            var go = new GameObject(kind == Kind.Drum ? "Oil Drum" : "Cannonball");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<TankerLob>();
            l.kind = kind;
            l.from = from;
            l.angle = angle;
            l.to = Tunnel.Ring(angle);
            l.to.z = -0.3f;
            l.flight = flight;
            l.arc = kind == Kind.Drum ? 7f : 5f;
            l.tumble = Random.insideUnitSphere * (kind == Kind.Drum ? 300f : 90f);
            l.Build();
            go.transform.position = from;
            return l;
        }

        void Build()
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            if (kind == Kind.Cannonball)
            {
                MeshKit.Child(model, "Ball", MeshKit.Ico(0.55f, 1, 0f), Look.Lit(new Color(0.1f, 0.1f, 0.11f)), Vector3.zero, Vector3.zero);
                MeshKit.Child(model, "Fuse", MeshKit.Octa(0.16f, 0.16f, 0.16f), Look.Glow(new Color(1f, 0.6f, 0.2f), 3f), new Vector3(0f, 0.55f, 0f), Vector3.zero);
            }
            else
            {
                MeshKit.Child(model, "Drum", MeshKit.Box(new Vector3(0.75f, 1.05f, 0.75f)), Look.Lit(new Color(0.65f, 0.1f, 0.06f)), Vector3.zero, Vector3.zero);
                MeshKit.Child(model, "Rib", MeshKit.Box(new Vector3(0.8f, 0.1f, 0.8f)), Look.Lit(new Color(0.85f, 0.65f, 0.1f)), new Vector3(0f, 0.25f, 0f), Vector3.zero);
                MeshKit.Child(model, "Rib", MeshKit.Box(new Vector3(0.8f, 0.1f, 0.8f)), Look.Lit(new Color(0.85f, 0.65f, 0.1f)), new Vector3(0f, -0.25f, 0f), Vector3.zero);
                MeshKit.Child(model, "Flame", MeshKit.Pyramid(4, 0.35f, 0.8f), Look.Glow(new Color(1f, 0.55f, 0.15f), 3f), new Vector3(0f, 0.5f, 0f), Vector3.zero);
            }
            // The landing mark, on the ring where it comes down.
            marker = MeshKit.Make("Mark", MeshKit.Octa(0.32f, 0.32f, 0.08f), Look.Glow(Look.Danger, 2.5f), transform.parent).transform;
            marker.position = Tunnel.Ring(angle) * 1.0f + new Vector3(0f, 0f, -0.2f);
            marker.rotation = Tunnel.FaceCentre(angle);
            markerR = marker.GetComponent<MeshRenderer>();
        }

        public override void Tick(float dt, Game game)
        {
            if (!landed)
            {
                t += dt;
                float u = Mathf.Clamp01(t / flight);
                // Lobbed high and early, so that it comes the last of the way straight down its own slice.
                float left = 1f - u, across = 1f - left * left;
                transform.position = new Vector3(Mathf.Lerp(from.x, to.x, across), Mathf.Lerp(from.y, to.y, across) + arc * 6.75f * u * left * left, Mathf.Lerp(from.z, to.z, u));
                model.Rotate(tumble * dt, Space.Self);
                // The mark blinks faster as it comes down.
                bool on = Mathf.Repeat(t * Mathf.Lerp(4f, 14f, u), 1f) < 0.55f;
                markerR.enabled = on;
                if (u >= 1f) Land(game);
                return;
            }

            // Burning oil.
            burnLeft -= dt;
            for (int i = 0; i < flames.Length; i++)
            {
                float f = 0.75f + 0.35f * Mathf.PerlinNoise(Time.time * 6f, i * 1.7f);
                flames[i].localScale = new Vector3(1f, f * Mathf.Clamp01(burnLeft * 2f), 1f);
            }
            PlayerShip ship = game.Player;
            if (burnLeft > 0.25f && ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < FireHalf)
                game.PlayerHit();
            if (burnLeft <= 0f) Remove();
        }

        public override bool Threatens(float at, float within)
        {
            float off = Mathf.Abs(Tunnel.Delta(angle, at));
            return landed ? burnLeft > 0f && off < FireHalf + 0.06f : flight - t < within && off < (kind == Kind.Drum ? FireHalf : BallHalf) + 0.1f;
        }

        void Land(Game game)
        {
            landed = true;
            markerR.enabled = false;
            PlayerShip ship = game.Player;
            if (kind == Kind.Cannonball)
            {
                if (ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(angle, ship.Angle)) < BallHalf) game.PlayerHit();
                Effects.I.Burst(to, new Color(0.35f, 0.3f, 0.28f), 1.2f, 10, false);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.5f);
                Juice.I.Shake(0.12f);
                Remove();
                return;
            }
            // The drum bursts: a patch of burning oil along its slice of the ring.
            model.gameObject.SetActive(false);
            Effects.I.Burst(to, new Color(1f, 0.55f, 0.15f), 1.6f, 14, false);
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.9f);
            Juice.I.Shake(0.15f);
            burnLeft = BurnTime;
            transform.position = Vector3.zero;
            flames = new Transform[5];
            Material hot = Look.Glow(new Color(1f, 0.5f, 0.12f), 3f), white = Look.Glow(new Color(1f, 0.85f, 0.4f), 3f);
            for (int i = 0; i < flames.Length; i++)
            {
                float a = angle + (i / (flames.Length - 1f) * 2f - 1f) * FireHalf * 0.85f;
                Transform pivot = new GameObject("Flame").transform;
                pivot.SetParent(transform, false);
                pivot.position = Tunnel.Ring(a) * 1.02f + new Vector3(0f, 0f, -0.1f);
                // Flames lick inward, toward the centre.
                pivot.rotation = Tunnel.FaceCentre(a);
                MeshKit.Child(pivot, "Fire", MeshKit.Pyramid(4, 0.32f, 1.3f), i % 2 == 0 ? hot : white, Vector3.zero, Vector3.zero);
                flames[i] = pivot;
            }
        }

        public override bool ShotHits(float a, float prevZ, float z, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (landed || kind != Kind.Drum) return false;
            if (Tunnel.SegmentDistance(p0, p1, transform.position) > 0.85f) return false;
            Effects.I.Burst(transform.position, new Color(1f, 0.55f, 0.15f), 1.2f, 10, false);
            AudioHub.I.Play(Sfx.Boom, 0.4f, 1.3f);
            game.AddScore(200, transform.position);
            Remove();
            return true;
        }

        void OnDestroy()
        {
            if (marker != null) Destroy(marker.gameObject);
        }
    }
}
