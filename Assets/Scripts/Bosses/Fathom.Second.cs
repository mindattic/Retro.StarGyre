using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Fathom without her hull (RSG-T313). She floods and the plating peels off her; the pressure sphere is still tight, on the end of her keel,
    /// and down both sides of it her torpedo racks swing out like ribs. She puts out every light and moves without a sound. The only thing that
    /// shows her is her own sonar: each ping lights her for a moment as it goes over her, and to ping she has to open the guard on it.
    /// A rack can be hit while it is armed, and blows its ribs off.
    /// </summary>
    public sealed partial class Fathom
    {
        const int Ribs = 8, Racks = 4, Guards = 6;
        static readonly Color Warhead = new Color(1f, 0.42f, 0.1f);

        /// <summary>A rack can be set off from when its torpedo is armed until it is away.</summary>
        sealed class Armed : Lock { public Fathom Of; public override bool Open(Part p) { int i = System.Array.IndexOf(Of.racks, p); return i >= 0 && Of.armed[i] > 0f; } }
        sealed class Pinging : Lock { public Fathom Of; public override bool Open(Part p) => Of.pinging > 0f; }

        /// <summary>A torpedo: on its rib, on its way, or being run forward to it again.</summary>
        sealed class Fish
        {
            public Transform T, Fan;
            public LimbFall Run;
            public Vector3 From, Was;
            public Quaternion Turn;
            public float Clock, Due, Load = 1f;
            public bool Away, Chasing, Lost;
        }

        readonly Skeleton.Hinge[] ribs = new Skeleton.Hinge[Ribs], guards = new Skeleton.Hinge[Guards];
        readonly Transform[] berths = new Transform[Ribs], guardRoots = new Transform[Guards];
        readonly Part[] racks = new Part[Racks];
        readonly float[] armed = new float[Racks], spread = new float[Ribs];
        readonly Fish[] fish = new Fish[Ribs];
        readonly List<MeshRenderer> seenParts = new List<MeshRenderer>();
        readonly List<Material> plain = new List<Material>();
        readonly List<float> seenFor = new List<float>();
        Transform plating, tower, carcass, sphere;
        Material unseen, ringing;
        float pinging, front = 99f, silent, fall, gape;
        bool cloaked, bared;

        public override bool HasSecond => true;
        protected override int SecondCore => 72;
        protected override float SecondUptime => 0.42f;

        // ---------------------------------------------------------------- what was inside

        void BuildCarcass()
        {
            carcass = Smith.Node(sub, "Carcass");
            Transform keel = Smith.Node(carcass, "Keel");
            MeshKit.Child(keel, "Girder", Foundry.Hull("fathom keel girder", new Foundry.Rib(-18.4f, 0.7f, 0.9f, 0.14f), new Foundry.Rib(-13f, 1f, 1.5f, 0.2f), new Foundry.Rib(-5f, 1.2f, 1.7f, 0.24f), new Foundry.Rib(-3.6f, 1f, 1.2f, 0.2f)), dark, Vector3.zero, Vector3.zero);
            Sculpt iron = new Sculpt(), pipes = new Sculpt();
            for (int k = 0; k < 13; k++)
            {
                // Vertebrae: what the frames of the hull were bolted to, each with the stub of its frame standing up from it.
                float z = -4.2f - 1.08f * k;
                iron.Box(V(0f, 0f, z), V(1.5f - 0.04f * k, 1.9f - 0.05f * k, 0.34f));
                iron.Thorn(V(0f, 0.8f, z), V(0f, 1.5f - 0.07f * k + 0.5f * Forms.Hash(k, 2), -0.35f), V(0.12f * (Forms.Hash(k, 5) - 0.5f), 0.1f, -0.2f), 0.2f);
            }
            for (int e = -1; e <= 1; e += 2) pipes.Tube(new[] { V(e * 0.75f, -0.5f, -3.4f), V(e * 0.95f, -0.7f, -7f), V(e * 0.8f, -0.55f, -12f), V(e * 0.4f, -0.3f, -17f) }, new[] { 0.17f, 0.17f, 0.14f, 0.1f }, 7);
            Forms.Put(keel, "Vertebrae", iron, rust); Forms.Put(keel, "Mains", pipes, bare);
            Kitbash.Join(keel);

            sphere = Smith.Node(carcass, "Pressure Sphere", V(0f, 0f, -2.75f));
            MeshKit.Child(sphere, "Shell", Foundry.Lathe("fathom sphere", 24, V2(-2f, 0f), V2(-1.85f, 0.76f), V2(-1.41f, 1.41f), V2(-0.76f, 1.85f), V2(0f, 2f), V2(0.76f, 1.85f), V2(1.41f, 1.41f), V2(1.62f, 1.15f), V2(1.42f, 1f), V2(1.2f, 0f)), bronze, Vector3.zero, Vector3.zero);
            var bands = new Sculpt();
            bands.Hoop(Vector3.zero, Vector3.right, Vector3.up, 2.04f, 0.13f, 28).Hoop(Vector3.zero, Vector3.right, Vector3.forward, 2.04f, 0.1f, 28).Hoop(Vector3.zero, Vector3.up, Vector3.forward, 2.04f, 0.1f, 28).Hoop(V(0f, 0f, 1.5f), Vector3.right, Vector3.up, 1.24f, 0.16f, 20);
            for (int k = 0; k < 16; k++) { float a = k * Tunnel.TwoPi / 16f; bands.Lump(V(Mathf.Cos(a) * 1.72f, Mathf.Sin(a) * 1.72f, 1.05f), Vector3.one * 0.12f, Quaternion.identity, 0f, 5, 3); }
            Forms.Put(sphere, "Bands", bands, rust);
            for (int e = -1; e <= 1; e += 2) Of("VoidWhale_Parts_Buffer", 0.6f).Fill(0.7f, 0.9f, 1.9f).Put(sphere, V(e * 2f, -0.5f, -0.3f));
            Kitbash.Join(sphere);
            for (int k = 0; k < Guards; k++)
            {
                // The guard over the sonar: six bent fingers round the mouth of the sphere.
                Transform s = Smith.Node(sub, "Guard Root", V(0f, 0f, -1.1f));
                s.localRotation = Forge.Turn(k * 60f);
                Transform g = Smith.Node(s, "Guard", V(0f, 1.75f, 0f));
                MeshKit.Child(g, "Finger", Foundry.Rod("fathom guard", 6, 0.24f, 0.07f, V(0f, 0f, -0.2f), V(0f, 0.25f, 0.9f), V(0f, -0.1f, 2f), V(0f, -0.95f, 2.75f)), k % 2 == 0 ? dark : rust, Vector3.zero, Vector3.zero);
                guards[k] = Bones.Bend(g, Vector3.left, -4f, 78f, 2.6f, 0.5f);
                s.gameObject.SetActive(false);
                guardRoots[k] = s;
            }
            for (int i = 0; i < Ribs; i++) Rib(i);
            for (int i = 0; i < Racks; i++)
            {
                Part p = racks[i] = WeakPoint("Rack " + (i + 1), 0f, 0.34f, 14, Warhead, 1f, 0f, 1.2f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, berths[i]);
                // Two lit cuffs round the torpedo.
                var cuff = new Sculpt();
                for (int e = -1; e <= 1; e += 2) cuff.Hoop(V(0f, 0f, e * 0.7f), Vector3.right, Vector3.up, 0.56f, 0.15f, 14, 5);
                Lamp(p.T, cuff.Done("fathom rack cuffs"), Vector3.zero);
                p.T.gameObject.SetActive(false);
            }
            Guard(new Armed { Of = this }, racks);
            carcass.gameObject.SetActive(false);
            unseen = Look.Lit(new Color(0.012f, 0.017f, 0.02f));
            ringing = Skins.Of(Surface.Plate, Sonar * 0.6f, 3f, 0.75f);
        }

        /// <summary>A rib: a bent girder on a pin at the keel, a clamp two thirds of the way along it, and a torpedo in the clamp.</summary>
        void Rib(int i)
        {
            float e = i % 2 == 0 ? 1f : -1f, size = 1f - 0.07f * (i / 2);
            Transform t = Smith.Node(carcass, "Rib", V(e * 0.5f, 0.25f, -4.6f - 2.7f * (i / 2)));
            Vector3[] along = { V(0f, 0f, 0f), V(e * 1.5f, 1f, 0f), V(e * 3.3f, 0.9f, 0.1f), V(e * 4.7f, -0.3f, 0.2f), V(e * 5.3f, -2.1f, 0.3f) };
            for (int k = 0; k < along.Length; k++) along[k] *= size;
            MeshKit.Child(t, "Girder", Foundry.Rod("fathom rib" + i, 6, 0.36f, 0.08f, along), i % 4 < 2 ? rust : dark, Vector3.zero, Vector3.zero);
            var iron = new Sculpt();
            for (int k = 0; k < 6; k++) { Vector3 p = Vector3.Lerp(along[k / 2], along[k / 2 + 1], (k % 2) * 0.5f + 0.25f); iron.Box(p, V(0.3f, 0.8f - 0.07f * k, 0.42f), Forge.Turn(e * (30f - 14f * k))); }
            iron.Rod(V(0f, 0f, -0.6f), V(0f, 0f, 0.6f), 0.42f, 9);
            Vector3 clamp = Vector3.Lerp(along[2], along[3], 0.25f);
            iron.Rod(clamp + V(0f, 0.1f, -0.7f), clamp + V(0f, 0.75f, -0.7f), 0.13f, 6).Rod(clamp + V(0f, 0.1f, 0.7f), clamp + V(0f, 0.75f, 0.7f), 0.13f, 6).Hoop(clamp + V(0f, 0.95f, -0.7f), Vector3.right, Vector3.up, 0.42f, 0.09f, 12, 5).Hoop(clamp + V(0f, 0.95f, 0.7f), Vector3.right, Vector3.up, 0.42f, 0.09f, 12, 5);
            Forms.Put(t, "Clamp", iron, bare);
            Kitbash.Join(t);
            berths[i] = Smith.Node(t, "Berth", clamp + V(0f, 0.95f, 0f));
            // Folded it stands straight up inside the hull; spread it hangs out to the side.
            ribs[i] = Bones.Bend(t, Vector3.forward * e, -20f, 74f, 1.1f, 0.45f);
            ribs[i].Snap(68f);

            var f = fish[i] = new Fish { T = NewNode("Torpedo") };
            Of("SpaceExcalibur_Missile", 0.9f).Fill(0.7f, 0.7f, 4.2f).Put(f.T);
            MeshKit.Child(f.T, "Nose", Foundry.Lathe("fathom warhead", 10, V2(1.75f, 0.37f), V2(2.1f, 0.33f), V2(2.4f, 0.17f), V2(2.5f, 0f)), Look.Glow(Warhead, 0.9f), Vector3.zero, Vector3.zero);
            Kitbash.Join(f.T);
            f.T.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            Guard(new Pinging { Of = this }, Core);
            open.Out = false; wantReach = 0f; wantYaw = 0f; wantRise = 0f; wantOpen = 0.6f; turn = 0.3f; capsOpen = 0f;
            silent = 0f;
            for (int i = 0; i < cracks.Count; i++)
            {
                cracks[i].gameObject.SetActive(true);
                if (i % 3 != 0) continue;
                Effects.I.Sparkle(cracks[i].bounds.center, Brine.Foam, 8, 1.6f);
                boat.Kick(V(0f, -0.8f, 0f), Random.insideUnitSphere * 18f);
                AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f + 0.03f * i);
                Juice.I.Shake(0.1f);
                yield return Wait(0.12f);
            }
            // The bow plates go, one after another, and she is open to the sea.
            for (int i = 0; i < 4; i++)
            {
                Become.Give(petals[i].T.position, new Color(0.5f, 0.9f, 0.7f), 1.3f);
                Vector3 way = (petals[i].T.position - CentrePos).normalized;
                Bones.Shed(petals[i].T, (Vector3)(Vector2)way * 6f + V(0f, 0f, 8f), 3f);
                yield return Wait(0.1f);
            }
            bared = true;
            carcass.gameObject.SetActive(true);
            for (int k = 0; k < Guards; k++) guardRoots[k].gameObject.SetActive(true);
            // Then the tower with its planes, and the plating off the whole length of her.
            foreach (Skeleton.Hinge p in planes) if (p.T != null && p.T.IsChildOf(sub)) Bones.Shed(p.T, V(p.T.position.x, 2f, 9f), 3f);
            Bones.Shed(tower, V(2f, 5f, 9f), 3f);
            search.gameObject.SetActive(false);
            Vfx.I.Fireball(CentrePos, 3f, new Color(0.4f, 0.9f, 0.75f));
            Effects.I.Shock(CentrePos, Brine.Foam, 12f, 0.7f);
            Breakup.I.Wreck(plating, CentrePos + Vector3.forward * 4f, V(0f, -2f, 5f), 1.6f, 2.2f, 0f, 70, 0f);
            plating.gameObject.SetActive(false);
            foreach (Transform c in sub) if (c.name == "Port" || c.name == "Rim" || c.name == "Crack" || c.name == "Bow Frame" || c.name == "Torpedo Tube") c.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Shake(0.7f);
            for (int i = 0; i < Ribs; i++) { fish[i].T.gameObject.SetActive(true); fish[i].Load = 1f; }
            for (int i = 0; i < Racks; i++) racks[i].T.gameObject.SetActive(true);
            // What is left falls a little way, catches itself, and opens rib by rib.
            boat.Kick(V(0f, -7f, 3f), V(30f, 0f, 50f));
            yield return Wait(0.25f);
            yield return Become.Over(1.3f, t =>
            {
                fall = Become.Heavy(t, 0f, 0.7f);
                for (int i = 0; i < Ribs; i++) spread[i] = Become.Part(t, 0.11f * (i / 2), 0.55f + 0.11f * (i / 2));
            });
            for (int i = 0; i < 4; i++) AudioHub.I.Play(Sfx.Hit, 0.5f, 0.35f + 0.05f * i);
            Juice.I.Shake(0.2f);
            // And she puts herself out.
            CollectSkin();
            yield return Wait(0.2f);
            Cloak(true);
            AudioHub.I.Play(Sfx.Flick, 1f, 0.4f);
            yield return Wait(0.6f);
            Ping();
            yield return Wait(0.75f);
            foreach (Part p in racks) p.Targetable = true;
            // The racks stand well aft of her middle: with no hull round it, a shot that misses the sphere goes on to them.
            Body.Solid = false;
        }

        void CollectSkin()
        {
            void Take(Transform on)
            {
                foreach (MeshRenderer r in on.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name == "Nose" || seenParts.Contains(r)) continue;
                    seenParts.Add(r); plain.Add(r.sharedMaterial); seenFor.Add(0f);
                }
            }
            Take(carcass);
            foreach (Fish f in fish) Take(f.T);
            foreach (Transform g in guardRoots) if (g != null) Take(g);
            foreach (Skeleton.Hinge f in fins) Take(f.T.parent);
            Take(screw); Take(yoke);
        }

        // ---------------------------------------------------------------- dark, and its own sonar

        void Cloak(bool on) { cloaked = on; }

        /// <summary>The guard opens, she calls, and the call goes over her from the bow aft: whatever it is passing rings green, then shows plain, then is gone.</summary>
        void Ping()
        {
            pinging = 1.6f;
            pulse = 1f;
            front = 0f;
            foreach (Skeleton.Hinge g in guards) g.Kick(200f);
            boat.Kick(V(0f, 0f, 2.5f), V(-6f, 0f, 0f));
            AudioHub.I.Play(Sfx.Ping, 1f, 0.42f); AudioHub.I.Play(Sfx.Ping, 0.6f, 0.84f);
            Effects.I.Shock(head.position, Sonar, 9f, 0.7f);
        }

        void Shade(float dt)
        {
            float was = front;
            front += dt * 21f;
            for (int i = seenParts.Count - 1; i >= 0; i--)
            {
                MeshRenderer r = seenParts[i];
                if (r == null) { seenParts.RemoveAt(i); plain.RemoveAt(i); seenFor.RemoveAt(i); continue; }
                float far = (r.bounds.center - head.position).magnitude, left = seenFor[i] = Mathf.Max(0f, seenFor[i] - dt);
                if (far >= was && far < front) left = seenFor[i] = 1.15f;
                Material want = left > 0.85f ? ringing : !cloaked || left > 0f ? plain[i] : unseen;
                if (r.sharedMaterial != want) r.sharedMaterial = want;
            }
        }

        // ---------------------------------------------------------------- how she moves

        void PoseSilent(float dt, float t)
        {
            pinging = Mathf.Max(0f, pinging - dt);
            silent = Mathf.MoveTowards(silent, cloaked ? 1f : 0f, dt * 2f);
            for (int i = 0; i < Racks; i++) armed[i] = Mathf.Max(0f, armed[i] - dt);
            if (State == St.Fight) CoreOpen = !Turning && pinging > 0f;
            Body.Radius = Mathf.Lerp(R * 0.84f, 2.5f, fall);
            backlight.localScale = Vector3.one * (R * 4.4f * (1f - 0.62f * silent));
            weed.Clear(); weed.Done();
            float heel = Mathf.Clamp(Mathf.Sin(BodyAngle) * 8f, -8f, 8f) * Mathf.Clamp01(BodyOut * 2f);
            // Bow on and level now, trailing her keel: it swings out behind her so that the ribs are seen down the length of it.
            boat.Shift = V(0f, 0.3f * Mathf.Sin(t * 0.7f) + 0.8f * fall, 1.5f * fall);
            boat.Lean = V(-10f * fall + heel + 2f * Mathf.Sin(t * 0.6f), (15f * Mathf.Sin(t * 0.33f) + 9f) * fall, 10f * Mathf.Sin(t * 0.41f) * fall);
            for (int i = 0; i < 4; i++) { if (!bared) petals[i].Aim = 60f + 30f * Mathf.Sin(t * 11f + i); fins[i].Aim = 20f * Mathf.Sin(t * 0.9f - i * 0.6f); if (!bared) planes[i].Aim = 20f * Mathf.Sin(t * 7f + i); }
            for (int i = 0; i < Tubes; i++) caps[i].Aim = 0f;
            for (int i = 0; i < Ribs; i++)
            {
                if (ribs[i].Limp) continue;
                // They breathe in turn from the bow aft, and spread wide to let one go.
                float ready = i < Racks && armed[i] > 0f ? -11f : 0f;
                ribs[i].Aim = Mathf.Lerp(68f, 7f * Mathf.Sin(t * 1.3f - (i / 2) * 0.7f) + ready, spread[i]);
            }
            float g = gape = Mathf.MoveTowards(gape, pinging > 0f || !bared || dying ? 1f : 0f, dt * 7f);
            foreach (Skeleton.Hinge f in guards) f.Aim = 62f * g + 3f * Mathf.Sin(t * 2f);
            screw.Rotate(0f, 0f, dt * (cloaked ? 40f : 190f));

            // The sonar sits in its rings at the mouth of the sphere, on what is left of the mast.
            float k = reach.Tick(0f, 46f, 8.5f, dt), length = Mathf.Lerp(1.5f, 0.55f, fall) + k;
            aim = Vector3.Slerp(aim, Vector3.forward, 1f - Mathf.Exp(-5f * dt)).normalized;
            boom.localRotation = Quaternion.LookRotation(aim);
            for (int i = 0; i < Stages; i++) stages[i].localPosition = V(0f, 0f, length * (i + 1f) / Stages - Stage);
            yoke.localPosition = V(0f, 0f, length);
            yoke.localScale = Vector3.one * Mathf.Lerp(1f, 0.82f, fall);
            swayX.Tick(16f * Mathf.Sin(t * 1.7f), 38f, 3.6f, dt);
            swayY.Tick(14f * Mathf.Sin(t * 1.3f + 1f), 32f, 3.2f, dt);
            ring.localRotation = Quaternion.Euler(swayY.X, 0f, 0f);
            cradle.localRotation = Quaternion.Euler(0f, swayX.X + t * 70f, 0f);
            bright = Mathf.MoveTowards(bright, pinging > 0f ? 1f : 0f, dt * 3f);
            glow.localPosition = Hull.InverseTransformPoint(cradle.position) + Vector3.back * 1.6f;
            glow.localScale = Vector3.one * (0.02f + 3.4f * bright + 7f * pulse);
            inner.rotation = Quaternion.identity;
            inner.localScale = Vector3.one * (0.02f + 4f * pulse + (dying ? 12f * crackle : 0f));
            if (seenParts.Count > 0) Shade(dt);
            foreach (Fish f in fish) Swim(f, dt);
        }

        // ---------------------------------------------------------------- the torpedoes

        void Swim(Fish f, float dt)
        {
            int i = System.Array.IndexOf(fish, f);
            if (f.Lost || !f.T.gameObject.activeSelf && !f.Away && f.Load >= 1f) return;
            Transform berth = berths[i];
            if (!f.Away)
            {
                // Run up along the keel from aft, and out into its clamp.
                f.Load = Mathf.MoveTowards(f.Load, 1f, dt / 1.6f);
                float u = Tunnel.EaseInOut(f.Load);
                Vector3 aft = carcass.TransformPoint(V(0f, 0.8f, -15f));
                if (!f.T.gameObject.activeSelf) f.T.gameObject.SetActive(true);
                f.T.SetPositionAndRotation(Vector3.Lerp(aft, berth.position, u), berth.rotation);
                f.T.localScale = Vector3.one * Mathf.Clamp01(f.Load * 6f);
                return;
            }
            f.Clock += dt;
            f.Was = f.T.position;
            float left = f.Due - f.Clock, a = f.Run != null && !f.Run.Dead ? f.Run.At() : Tunnel.AngleOf(f.T.position);
            if (left > 0f)
            {
                // Out sideways from the rib, a breath while its motor lights, and then down the lane, faster and faster.
                float u = Mathf.Clamp01(f.Clock / f.Due), out_ = Mathf.Clamp01(f.Clock / 0.4f), go = Mathf.Clamp01((f.Clock - 0.3f) / Mathf.Max(0.1f, f.Due - 0.3f));
                Vector3 clear = f.From + ((Vector3)(Vector2)(f.From - CentrePos)).normalized * (1.4f * Tunnel.EaseOut(out_)), end = Forge.Polar(a, Tunnel.RingRadius);
                float e = go * go * (2f - go);
                Vector3 at = Vector3.Lerp(clear, end, e);
                Vector2 line = Forge.Polar(a, Tunnel.RingRadius);
                at = new Vector3(Mathf.Lerp(clear.x, line.x, Tunnel.EaseOut(go * 1.6f)), Mathf.Lerp(clear.y, line.y, Tunnel.EaseOut(go * 1.6f)), at.z);
                f.T.position = at;
                Vector3 way = f.Chasing && u > 0.86f ? Round(f, a) : Vector3.back + (Vector3)(Vector2)(at - f.Was) * (0.4f / Mathf.Max(dt, 0.004f)) * 0.03f;
                f.T.rotation = Quaternion.Slerp(f.T.rotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-9f * dt));
                if (go > 0f) Vfx.I.Wake(f.T.TransformPoint(V(0f, 0f, -2.2f)), new Color(0.45f, 1f, 0.8f), 0.5f);
                return;
            }
            if (f.Chasing && f.Run != null && !f.Run.Over)
            {
                f.T.position = Forge.Polar(f.Run.At(), Tunnel.RingRadius + 0.15f * Mathf.Sin(f.Clock * 9f));
                f.T.rotation = Quaternion.Slerp(f.T.rotation, Quaternion.LookRotation(Round(f, f.Run.At())), 1f - Mathf.Exp(-14f * dt));
                Vfx.I.Wake(f.T.TransformPoint(V(0f, 0f, -2.2f)), new Color(0.45f, 1f, 0.8f), 0.6f);
                return;
            }
            if (f.Chasing) { Burst(f); return; }
            f.T.position += Vector3.back * (34f * dt);
            if (f.T.position.z < -13f) Reload(f);
        }

        Vector3 Round(Fish f, float a) => (Vector3)Forge.Polar(a + Mathf.PI * 0.5f * Mathf.Sign(Tunnel.Delta(f.Run.At(), f.Run.At(0.1f)) + 0.0001f), 1f);

        void Burst(Fish f)
        {
            Vfx.I.Fireball(f.T.position, 1.4f, Warhead);
            Effects.I.Sparks(f.T.position, Warhead, 8);
            AudioHub.I.Play(Sfx.Boom, 0.7f, 0.8f);
            Juice.I.Shake(0.2f);
            Reload(f);
        }

        void Reload(Fish f)
        {
            f.Away = false; f.Load = 0f; f.Run = null;
            f.T.gameObject.SetActive(false);
            int i = System.Array.IndexOf(fish, f);
            if (ribs[i].Limp) f.Lost = true;
        }

        /// <summary>The next torpedo that is home in its clamp, those in the racks that can be hit first.</summary>
        Fish Ready(int skip)
        {
            for (int k = 0; k < Ribs; k++) { Fish f = fish[(k + skip) % Ribs]; if (!f.Away && !f.Lost && f.Load >= 1f) return f; }
            return null;
        }

        /// <summary>chase 0: straight through the ring at this angle. Otherwise it turns there and runs that far round it, and goes off.</summary>
        bool Launch(Fish f, float angle, float warn, float chase = 0f)
        {
            if (f == null) return false;
            float hold = chase == 0f ? 0.16f : Mathf.Abs(chase) / 2.5f;
            f.Away = true; f.Clock = 0f; f.Due = warn; f.From = f.T.position; f.Was = f.From; f.Chasing = chase != 0f;
            f.Run = LimbFall.Create(G.HazardRoot, warn, hold, 7f, 9.2f, chase == 0f ? 0.65f : 1.3f, t => angle + chase * Mathf.Clamp01(t / hold));
            G.AddHazard(f.Run);
            int i = System.Array.IndexOf(fish, f);
            ribs[i].Kick(-160f);
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 1.2f);
            return true;
        }

        IEnumerator Arm(float seconds)
        {
            for (int i = 0; i < Racks; i++) if (racks[i].Alive && fish[i].Load >= 1f && !fish[i].Away) armed[i] = seconds;
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.6f);
            yield return Wait(seconds * 0.6f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator SecondRound()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            for (int n = 0; n < (Halved ? 4 : 3); n++)
            {
                // Somewhere else, without a light or a sound. Only what is armed shows.
                Cloak(true);
                float to = G.Player.Angle + way * (n % 2 == 0 ? 0.7f : -1.1f);
                yield return Glide(1f, to, 0.44f, Z - 1f + 2f * (n % 2));
                yield return Arm(1.9f);
                Ping();
                yield return Wait(0.35f);
                float you = G.Player.Angle;
                int many = Halved ? 4 : 3;
                for (int k = 0; k < many; k++) { Launch(Ready(k), you + (k - (many - 1) * 0.5f) * 0.4f, 1.2f + 0.06f * k); yield return Wait(0.05f); }
                yield return Wait(1.05f);
            }
            yield return Pack(way);
            yield return Sounding(-way);
        }

        /// <summary>Two torpedoes, or three, come down onto the ring as far apart as they can be, and run round it the same way.</summary>
        IEnumerator Pack(float way)
        {
            Warn();
            int many = Halved ? 3 : 2;
            float apart = Tunnel.TwoPi / many, from = G.Player.Angle + apart * 0.5f;
            Fish last = null;
            yield return Arm(1.2f);
            for (int k = 0; k < many; k++) { Fish f = Ready(k); if (Launch(f, from + k * apart, 1.35f, way * 5.2f)) last = f; }
            yield return Wait(1.35f);
            Ping();
            while (last != null && last.Away) yield return null;
        }

        /// <summary>She comes back to the middle and sounds for you in earnest: one narrow beam of it, turned round the ring after you.</summary>
        IEnumerator Sounding(float way)
        {
            Cloak(false);
            yield return Glide(0.9f, BodyAngle, 0f, Z);
            Ping();
            float hold = Halved ? 3.3f : 2.7f;
            LightFan beam = Cone(G.Player.Angle - way * 1.15f, 0.42f, way * (Halved ? 2.2f : 1.8f), hold, Sonar, 1.1f);
            for (float t = 0f; beam != null && !beam.Dead; t += Time.deltaTime)
            {
                pinging = Mathf.Max(pinging, 0.3f);
                bright = 1f;
                yield return null;
            }
            yield return Wait(0.4f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = System.Array.IndexOf(racks, p);
            if (i < 0) return;
            // Its torpedo goes off in the clamp and takes that rib, and the one two behind it.
            Become.Give(berths[i].position, Warhead, 2.6f);
            foreach (int r in new[] { i, i + Racks })
            {
                Fish f = fish[r];
                if (!f.Away) { f.T.gameObject.SetActive(false); f.Lost = true; }
                ribs[r].Limp = true;
                Vector3 at = ribs[r].T.position;
                Bones.Shed(ribs[r].T, V(at.x < CentrePos.x ? -6f : 6f, 1f, 8f), 3f);
            }
            boat.Kick(V(p.T.position.x < CentrePos.x ? 3f : -3f, 0f, 2f), V(0f, 0f, p.T.position.x < CentrePos.x ? 60f : -60f));
        }

        protected override void OnSecondHalved()
        {
            Effects.I.Sparkle(sphere.position, new Color(0.6f, 1f, 0.85f), 16, 2f);
            boat.Kick(V(0f, -4f, 2f), V(20f, 0f, 40f));
        }

        // ---------------------------------------------------------------- the end

        /// <summary>She calls three times, each fainter, and nothing answers. Then the sphere can't hold the depth.</summary>
        IEnumerator DieSilent()
        {
            dying = true;
            Cloak(false);
            foreach (Fish f in fish) if (f.Away) { Vfx.I.Fireball(f.T.position, 0.9f, Warhead); f.Away = false; f.Lost = true; f.T.gameObject.SetActive(false); }
            for (int k = 0; k < 3; k++)
            {
                pulse = 0.9f - 0.25f * k;
                front = 0f;
                crackle = 0.25f * (k + 1);
                AudioHub.I.Play(Sfx.Ping, 0.9f - 0.25f * k, 0.42f - 0.05f * k);
                boat.Kick(Random.insideUnitSphere * 2f, Random.insideUnitSphere * 30f);
                for (int r = k; r < Ribs; r += 3) if (!ribs[r].Limp) { ribs[r].Droop = -16f; ribs[r].Limp = true; }
                AudioHub.I.Play(Sfx.Hit, 0.8f, 0.35f);
                Juice.I.Shake(0.15f);
                yield return Wait(0.55f);
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                float e = t * t;
                sphere.localScale = V(1f - 0.8f * e, 1f - 0.6f * e, 1f - 0.75f * e);
                yoke.localScale = Vector3.one * (0.82f * (1f - 0.7f * e));
                Juice.I.Shake(0.2f);
                yield return null;
            }
            sphere.gameObject.SetActive(false);
            yoke.gameObject.SetActive(false);
            Core.T.gameObject.SetActive(false);
            Vfx.I.Fireball(CentrePos, 4.4f, new Color(0.5f, 1f, 0.85f));
            Effects.I.Shock(CentrePos, Brine.Foam, 12f, 0.7f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Flash(new Color(0.7f, 1f, 0.9f), 0.5f);
            Juice.I.Shake(0.9f);
            foreach (Fish f in fish) f.T.gameObject.SetActive(false);
            // The keel is left, and goes on down, stern first.
            float z = CurrentZ;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                CurrentZ = z + 5f * t * t;
                sub.position += Vector3.down * (9f * t * t);
                carcass.localRotation = Quaternion.Euler(-34f * t, 0f, 18f * t);
                yield return null;
            }
        }
    }
}
