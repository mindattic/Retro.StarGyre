using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Stalker on all its legs (RSG-T313). It never needed to stand. With the searchlight dead it bursts out of its own shell, and two more
    /// pairs of legs that were folded down the tower open out of it; the tower swings back to trail behind, the third leg comes over the
    /// top as a sting, and it drops to the wall of the lane and runs. It stabs at the ring over its own head and it pounces on it.
    /// The new legs can be shot off at the ankle. The lamp is behind its doors until it has pounced: then it has to have them open.
    /// </summary>
    public sealed partial class Stalker
    {
        const int All = 7, Sting = 6;
        const float Wall = 10f, Low = 0.62f, Near = 15f;
        static readonly int[] Kind = { 0, 1, 0, 1, 0, 1, 2 };
        static readonly float[] Size = { 0.82f, 0.82f, 0.74f, 0.74f, 0.7f, 0.7f, 0.96f };
        // Round the wall from the body, and along the lane from it: the old pair reaches forward, the last pair back.
        static readonly float[] Round01 = { 1.32f, -1.32f, 1.02f, -1.02f, 0.68f, -0.68f }, Fore = { -0.72f, -0.72f, 0.06f, 0.06f, 0.85f, 0.85f };
        static readonly Vector3[] HipLow = { new Vector3(-0.27f, -0.14f, 0.06f), new Vector3(0.27f, -0.14f, 0.06f), new Vector3(-0.29f, -0.12f, 0.3f), new Vector3(0.29f, -0.12f, 0.3f), new Vector3(-0.23f, -0.1f, 0.52f), new Vector3(0.23f, -0.1f, 0.52f), new Vector3(0f, 0.17f, 0.42f) };
        static readonly Color Bare = new Color(1f, 0.3f, 0.12f);

        readonly Transform[] thigh = new Transform[All], shin = new Transform[All], shank = new Transform[All];
        readonly Part[] joints = new Part[4];
        readonly float[] planted = new float[Sting], liftFrom = new float[Sting], liftTo = new float[Sting], lift = new float[Sting], opened = new float[All];
        readonly bool[] broken = new bool[All];
        readonly Vector3[] stoodAt = new Vector3[All], hipFrom = new Vector3[All];
        Transform lampBowl;
        LimbFall blow;
        float down01, swing01, run, runTo, tuck, crouch, doorsOpen, eye, curl;
        Vector3 stingAt, stingSpeed, hullFrom;
        Skeleton.Spring3 weight;
        bool lowReady;

        public override bool HasSecond => true;
        protected override int SecondCore => 70;
        protected override float SecondUptime => 0.5f;

        void BuildLow(Transform bowl)
        {
            lampBowl = bowl;
            thigh[0] = hips[0]; shin[0] = knees[0]; shank[0] = ankles[0];
            thigh[1] = hips[1]; shin[1] = knees[1]; shank[1] = ankles[1];
            thigh[Sting] = hips[2]; shin[Sting] = knees[2]; shank[Sting] = ankles[2];
            for (int i = 2; i < Sting; i++)
            {
                Leg(Hull, R, Kind[i], out thigh[i], out shin[i], out shank[i]);
                Fold(Kind[i], thigh[i], shin[i], shank[i]);
                thigh[i].gameObject.SetActive(false);
                Part p = joints[i - 2] = WeakPoint("Ankle " + (i - 1), 0f, 0.3f, 13, Seam, 1f, 0f, 1f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, shank[i]);
                // A lit ring about the pin of the joint, between two dark cheeks.
                Lamp(p.T, Foundry.Lathe("stalker ankle lamp", 12, new Vector2(-0.5f, 0.3f), new Vector2(-0.3f, 0.62f), new Vector2(0f, 0.74f), new Vector2(0.3f, 0.62f), new Vector2(0.5f, 0.3f)), Vector3.zero);
                for (int k = -1; k <= 1; k += 2)
                    MeshKit.Child(p.T, "Cheek", Foundry.Lathe("stalker ankle cheek", 8, new Vector2(-0.14f, 0f), new Vector2(-0.14f, 0.5f), new Vector2(0.02f, 0.66f), new Vector2(0.16f, 0.4f), new Vector2(0.16f, 0f)), Plated(Slate, R), new Vector3(0f, 0f, k * 0.6f), Vector3.zero);
                p.T.gameObject.SetActive(false);
            }
        }

        // ---------------------------------------------------------------- the change

        /// <summary>The shell cracks from top to bottom and is thrown off; the legs in it open; it drops to the wall and stands there.</summary>
        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            wantGlow = 0f;
            stride = 0f;
            back.Lit = false;
            Unguard(Core);
            float z0 = CurrentZ, out0 = BodyOut, a0 = BodyAngle;
            const float floor = -Mathf.PI * 0.5f;
            hullFrom = Hull.localPosition;
            for (int i = 0; i < All; i++) { hipFrom[i] = thigh[i].localPosition; stoodAt[i] = Kind[i] == 2 || i < 2 ? Hull.localPosition + Hull.localRotation * Hull.InverseTransformPoint(shank[i].TransformPoint(new Vector3(Shank * R, 0f, 0f))) : Vector3.zero; }
            stingAt = stoodAt[Sting];
            for (int i = 0; i < Sting; i++) { planted[i] = floor + Round01[i]; lift[i] = 1f; }
            // It shudders where it stands, and the seams of its shell light one below the other.
            for (int k = 0; k < 4; k++)
            {
                Vector3 at = tower.TransformPoint(new Vector3(Mathf.Sin(k * 2.3f) * 0.2f, -0.35f - 0.25f * k, -0.2f) * R);
                Effects.I.Sparks(at, Seam, 8);
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f + 0.08f * k);
                weight.Kick(new Vector3(k % 2 == 0 ? 7f : -7f, 0f, 0f));
                Juice.I.Shake(0.12f);
                yield return Wait(0.2f);
            }
            // The hood, the brow, what is left of the collar and the scales of the tower go together.
            Become.Give(tower.TransformPoint(new Vector3(0f, -0.6f, -0.15f) * R), Seam, 2.4f);
            Become.Give(CentrePos + Vector3.back * 2f, Burnt, 1.6f);
            Throw(tower.Find("Blades"), new Vector3(0f, -2f, 5f));
            Throw(lampBowl.Find("Hood"), new Vector3(0f, 3f, 5f));
            Throw(lampBowl.Find("Brow"), new Vector3(0f, 4f, 4f));
            Throw(head.Find("Shutter Box"), new Vector3(0f, 0f, 6f));
            foreach (Transform s in slats) Throw(s, new Vector3(0f, 0f, 5f));
            foreach (Transform c in collar) if (c.gameObject.activeSelf) Throw(c, new Vector3(0f, -1f, 5f));
            foreach (Transform c in cracks) c.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.6f); Juice.I.HitStop(0.08f);
            for (int i = 2; i < Sting; i++) thigh[i].gameObject.SetActive(true);
            for (int i = 0; i < joints.Length; i++) joints[i].T.gameObject.SetActive(true);
            opened[0] = opened[1] = opened[Sting] = 1f;
            lowReady = true;
            yield return Wait(0.3f);
            // Pair after pair they feel their way out, and it comes down between them.
            StartCoroutine(Become.Over(1.7f, t =>
            {
                for (int i = 2; i < Sting; i++) opened[i] = Become.Part(t, 0.1f * (i - 2), 0.62f + 0.1f * (i - 2));
                swing01 = Become.Heavy(t, 0.15f, 1f);
            }));
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.4f);
            yield return Wait(0.5f);
            BodyAngle = out0 < 0.05f ? floor : a0;
            float turn = Tunnel.Delta(BodyAngle, floor), from = BodyAngle;
            yield return Become.Over(0.95f, t =>
            {
                float k = t * t;        // it falls
                down01 = k;
                BodyAngle = Tunnel.Wrap(from + turn * k);
                BodyOut = Mathf.Lerp(out0, Low, k);
                CurrentZ = Mathf.Lerp(z0, Near, k);
            });
            weight.Kick(Vector3.down * 11f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            Effects.I.Shock(Tunnel.Point(floor, CurrentZ, 1.3f), Burnt, 12f, 0.5f);
            for (int i = 0; i < Sting; i++) Effects.I.Sparks(FootAt2(i), new Color(1f, 0.7f, 0.35f), 5);
            Juice.I.Shake(0.55f);
            yield return Wait(0.55f);
            // It looks at you.
            doorsOpen = 1f;
            AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.4f);
            yield return Wait(0.6f);
            doorsOpen = 0f;
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.6f);
            yield return Wait(0.2f);
            foreach (Part p in joints) p.Targetable = true;
        }

        void Throw(Transform t, Vector3 way)
        {
            if (t == null) return;
            Breakup.I.Wreck(t, CentrePos, way, 1.7f, 1.6f, 0.3f, 14);
            t.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- how it runs

        float Lands => 1f - Mathf.Clamp01((CurrentZ - 3f) / (Near - 3f));

        /// <summary>Where a foot is now, in the world: planted on the wall, on its way to its next place, or drawn in for the jump.</summary>
        Vector3 FootAt2(int i)
        {
            float u = Mathf.Clamp01(lift[i]), up = Mathf.Sin(u * Mathf.PI), a = Tunnel.Wrap(liftTo[i] + Tunnel.Delta(liftTo[i], liftFrom[i]) * (1f - Tunnel.EaseInOut(u)));
            if (lift[i] >= 1f) a = planted[i];
            float z = CurrentZ + Fore[i] * R * (1f - 0.45f * tuck);
            Vector3 held = Forge.Polar(a, Wall - 1.9f * up, z);
            // In the air it is all gathered under the body, so that it comes down on one side of the ring only.
            Vector3 drawn = Forge.Polar(BodyAngle + Round01[i] * 0.36f, Mathf.Lerp(7.4f, 9f, Lands), z);
            Vector3 at = Vector3.Lerp(held, drawn, tuck);
            return broken[i] ? at + (Vector3)Forge.Polar(BodyAngle, -3f) + Vector3.forward * 2f : at;
        }

        void PoseLow(float dt)
        {
            glow = Mathf.MoveTowards(glow, 0f, dt * 2f);
            beam.gameObject.SetActive(false);
            eye = Mathf.MoveTowards(eye, doorsOpen, dt * 5f);
            Color c = Bare * (0.25f + 0.9f * eye + 0.12f * Mathf.Sin(clock * 9f) * eye);
            Look.Fade(glass, c, c * 0.8f, 0.999f);
            Look.Fade(halo, Bare * (0.34f * eye), Color.black, 0.999f);
            CoreOpen = State == St.Fight && !Turning && (eye > 0.5f || AllBroken);
            if (AllBroken && State == St.Fight && !Turning) doorsOpen = 1f;
            for (int i = 0; i < 2; i++) doors[i].Aim = Mathf.Lerp(88f, -10f, eye);
            for (int i = 0; i < collar.Length; i++) ruff[i].At = 0f;

            if (State == St.Fight && !Turning)
            {
                run = Mathf.MoveTowards(run, blow != null && !blow.Over ? 0f : runTo, dt * 5f);
                BodyAngle = Tunnel.Wrap(BodyAngle + run * dt);
            }
            if (lowReady && State == St.Fight) Gait(dt);

            transform.position = BodyPos;
            weight.Tick(new Vector3(0f, -1.1f * crouch + 0.18f * Mathf.Sin(clock * 11f) * Mathf.Clamp01(Mathf.Abs(run)), 0f), 1.9f, 0.55f, dt);
            float roll = BodyAngle * Mathf.Rad2Deg + 90f;
            Quaternion lies = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0f, 0f, roll), down01);
            Hull.localRotation = lies * Quaternion.Euler(-10f * crouch, 0f, Mathf.Clamp(-run * 5f, -12f, 12f));
            Hull.localPosition = Vector3.Lerp(hullFrom, Vector3.zero, down01) + lies * weight.At;
            // The lamp comes round from whichever way it was looking to look at you; the tower swings back to trail behind.
            head.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, facing * Mathf.Rad2Deg), Quaternion.identity, Mathf.Clamp01(swing01));
            lampBowl.localRotation = Quaternion.SlerpUnclamped(Quaternion.Euler(0f, Tilt, 0f), Quaternion.Euler(0f, 90f, 0f), swing01);
            tower.localRotation = Quaternion.Euler(-(80f + 6f * Mathf.Sin(clock * 1.7f) - 26f * crouch) * swing01, 0f, (Mathf.Clamp(-run * 11f, -26f, 26f) + 5f * Mathf.Sin(clock * 2.3f)) * swing01);
            halo.transform.position = lampBowl.position + Vector3.back * R * 0.5f;
            Core.T.SetPositionAndRotation(lampBowl.TransformPoint(new Vector3(0.27f * R, 0f, 0f)), lampBowl.rotation);

            for (int i = 0; i < Sting; i++) PoseLeg(i, dt);
            PoseSting(dt);
        }

        bool AllBroken => broken[2] && broken[3] && broken[4] && broken[5];

        void PoseLeg(int i, float dt)
        {
            if (!thigh[i].gameObject.activeSelf) return;
            float grown = i < 2 ? 1f : Mathf.Lerp(0.5f, 1f, opened[i]), size = Mathf.Lerp(i < 2 ? 1f : 0.74f, Size[i], down01) * grown;
            thigh[i].localPosition = Vector3.Lerp(i < 2 ? hipFrom[i] : new Vector3(HipLow[i].x * 0.4f, -0.5f, 0.1f) * R, HipLow[i] * R, swing01);
            Vector3 to = FootAt2(i), side = Forge.Polar(planted[i], 1f);
            Vector3 tip = i < 2 ? Vector3.Lerp(transform.position + stoodAt[i], to, down01) : to;
            // The shank stands on the wall, leaning away from the body.
            Vector3 lean = side * 0.8f + (Vector3)(Vector2)(to - Hull.position).normalized * 0.75f;
            Vector3 plant = Vector3.Lerp(i < 2 ? new Vector3(-0.22f * Mathf.Sign(HipAt(Kind[i]).x), -1f, 0f) : Hull.InverseTransformDirection(lean), Hull.InverseTransformDirection(lean), down01);
            if (curl > 0f) { tip = Vector3.Lerp(tip, Hull.TransformPoint(new Vector3(Mathf.Sign(HipLow[i].x) * 0.35f, -0.55f, HipLow[i].z - 0.1f) * R), curl); plant = Vector3.Lerp(plant, new Vector3(-Mathf.Sign(HipLow[i].x), 0.2f, 0f), curl); }
            Stand(Kind[i], thigh[i], shin[i], shank[i], R * size, Hull.InverseTransformPoint(tip), i < 2 ? 1f : opened[i], plant);
            Shrink(i, size);
        }

        /// <summary>Stand works in a leg's own size; the leg was built at the full one.</summary>
        void Shrink(int i, float size) => thigh[i].localScale = Vector3.Scale(thigh[i].localScale, Vector3.one * size);

        /// <summary>The third leg: carried over the back like a sting, drawn back to strike, and driven through the ring where the blow lands.</summary>
        void PoseSting(float dt)
        {
            Vector3 rest = Hull.TransformPoint(new Vector3(0.12f * Mathf.Sin(clock * 1.9f), 0.95f + 0.05f * Mathf.Sin(clock * 2.7f), Mathf.Lerp(-0.25f, 0.6f, Mathf.Max(tuck, crouch))) * R);
            Vector3 to = rest, aim = Vector3.Lerp(Vector3.back, Vector3.down, 0.3f);
            float quick = 0.16f;
            bool stabbing = blow != null && !blow.Over && tuck < 0.01f && pouncing == false;
            if (stabbing)
            {
                float a = blow.At(0.03f), left = blow.Until;
                Vector3 mark = Forge.Polar(a, 8.6f, -0.3f);
                bool gone = left < 0.16f;
                to = gone ? mark : Vector3.Lerp(rest, Forge.Polar(a, 4.5f, CurrentZ - 3.5f), Mathf.Clamp01(1f - left));
                quick = gone ? 0.035f : 0.12f;
                aim = Vector3.Lerp(Vector3.back, (Vector3)Forge.Polar(a, 1f), 0.45f);
            }
            stingAt = Vector3.SmoothDamp(stingAt, lowReady ? to : transform.position + stoodAt[Sting], ref stingSpeed, quick, 400f, Mathf.Max(dt, 0.0001f));
            thigh[Sting].localPosition = Vector3.Lerp(hipFrom[Sting], HipLow[Sting] * R, swing01);
            Vector3 tip = curl > 0f ? Vector3.Lerp(stingAt, Hull.TransformPoint(new Vector3(0.2f, 0.3f, 0.9f) * R), curl) : stingAt;
            float size = Mathf.Lerp(1f, Size[Sting], down01);
            Stand(2, thigh[Sting], shin[Sting], shank[Sting], R * size, Hull.InverseTransformPoint(tip), 1f, Vector3.Lerp(new Vector3(-0.22f, -1f, -0.2f), Hull.InverseTransformDirection(aim), swing01));
            Shrink(Sting, size);
        }

        /// <summary>Two threes of legs, turn about: a foot stays put until the body has gone too far past it, and then catches up quickly.</summary>
        void Gait(float dt)
        {
            for (int i = 0; i < Sting; i++)
            {
                float want = BodyAngle + Round01[i] + Mathf.Clamp(run * 0.11f, -0.3f, 0.3f);
                if (tuck > 0.5f) { planted[i] = Tunnel.Wrap(BodyAngle + Round01[i]); lift[i] = 1f; continue; }
                if (lift[i] < 1f)
                {
                    lift[i] += dt / Mathf.Lerp(0.26f, 0.12f, Mathf.Abs(run) / 2.4f);
                    liftTo[i] = Tunnel.Wrap(want);
                    if (lift[i] < 1f) continue;
                    planted[i] = liftTo[i];
                    if (i % 3 == 0) AudioHub.I.Play(Sfx.Hit, 0.22f, 0.7f + 0.05f * i);
                    if (!broken[i]) Effects.I.Sparks(Forge.Polar(planted[i], Wall, CurrentZ + Fore[i] * R), new Color(1f, 0.7f, 0.35f), 1);
                    continue;
                }
                bool others = false;
                for (int k = 0; k < Sting; k++) if (Set(k) != Set(i) && lift[k] < 0.7f) others = true;
                if (others || Mathf.Abs(Tunnel.Delta(planted[i], want)) < 0.16f) continue;
                liftFrom[i] = planted[i]; liftTo[i] = Tunnel.Wrap(want); lift[i] = 0f;
            }
        }

        static int Set(int i) => (i / 2 + i % 2) % 2;

        // ---------------------------------------------------------------- what it does

        bool pouncing;

        protected override IEnumerator SecondRound()
        {
            yield return Scuttle(Halved ? 2.6f : 3.4f);
            yield return Stab(Halved ? 4 : 3);
            yield return Scuttle(1.3f);
            yield return Pounce();
            if (Halved) { yield return Scuttle(0.9f); yield return Pounce(); }
        }

        /// <summary>Round the wall at a run, turning back on itself, spitting from under the lamp.</summary>
        IEnumerator Scuttle(float seconds)
        {
            float way = Random.value < 0.5f ? 1f : -1f, turn = seconds * Random.Range(0.4f, 0.6f), shot = 0.7f, slow = AllBroken ? 0.6f : 1f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                runTo = (t < turn ? way : -way) * (Halved ? 2.3f : 1.8f) * slow;
                shot -= Time.deltaTime;
                if (shot <= 0f) { shot = 1.25f; StartCoroutine(AimedBurst(() => lampBowl.position + Vector3.back * 2f, Halved ? 4 : 3, 0.11f, 14f)); }
                yield return null;
            }
            runTo = 0f;
        }

        /// <summary>It leans down the lane and the long leg comes over its head, again and again, each time where you are.</summary>
        IEnumerator Stab(int count)
        {
            yield return Glide(0.7f, BodyAngle, 0.5f, 10.5f);
            for (int i = 0; i < count; i++)
            {
                float a = G.Player.Angle, way = i % 2 == 0 ? 1f : -1f;
                // The first ones only pierce; the last one is dragged along the ring.
                bool drag = i == count - 1;
                float hold = drag ? 0.9f : 0.32f;
                if (drag) Warn(); else AudioHub.I.Play(Sfx.Flick, 0.8f, 0.6f);
                blow = LimbFall.Create(G.HazardRoot, 0.95f, hold, 5.5f, 11f, 1.1f, t => a + (drag ? way * 1.1f * Tunnel.EaseInOut(t / hold) : 0f));
                G.AddHazard(blow);
                yield return Until(blow);
                yield return Wait(0.12f);
            }
            yield return Glide(0.7f, BodyAngle, Low, Near);
        }

        /// <summary>It gathers itself across from the place it means to take, springs, comes down on that whole side of the ring, and is away
        /// again; and then the lamp is so hot that it has to open its doors.</summary>
        IEnumerator Pounce()
        {
            runTo = 0f;
            doorsOpen = AllBroken ? 1f : 0f;
            pouncing = true;
            float to = G.Player.Angle;
            Warn();
            blow = LimbFall.Create(G.HazardRoot, 1.35f, 0.5f, 1f, 14f, 5.3f, t => to);
            G.AddHazard(blow);
            float a0 = BodyAngle, turn = Tunnel.Delta(a0, to), z0 = CurrentZ;
            const float gather = 0.95f;
            for (float t = 0f; t < gather; t += Time.deltaTime)
            {
                float k = Tunnel.EaseInOut(t / gather);
                BodyAngle = Tunnel.Wrap(a0 + turn * k);
                CurrentZ = Mathf.Lerp(z0, Near + 3f, k);
                crouch = k;
                yield return null;
            }
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.6f);
            float from = CurrentZ;
            while (blow.Until > 0f && !blow.Dead)
            {
                float k = Mathf.Clamp01(1f - blow.Until / 0.4f);
                tuck = Mathf.Clamp01(k * 2.5f);
                crouch = 1f - k;
                CurrentZ = Mathf.Lerp(from, 3f, k * k);
                yield return null;
            }
            CurrentZ = 3f;
            weight.Kick(Vector3.down * 9f);
            Effects.I.Shock(Tunnel.Ring(to), Burnt, 9f, 0.4f);
            Juice.I.Shake(0.4f);
            yield return Until(blow);
            yield return Become.Over(0.75f, t => { CurrentZ = Mathf.Lerp(3f, Near, Tunnel.EaseOut(t)); tuck = 1f - Become.Part(t, 0.45f, 1f); });
            weight.Kick(Vector3.down * 7f);
            pouncing = false;
            blow = null;
            // Spent.
            doorsOpen = 1f;
            runTo = (Random.value < 0.5f ? 1f : -1f) * 0.45f;
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.7f);
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                if (Random.value < Time.deltaTime * 7f) Vfx.I.Burn(lampBowl.position + Vector3.back * 2f, 1.1f, 0.5f);
                yield return null;
            }
            doorsOpen = AllBroken ? 1f : 0f;
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = System.Array.IndexOf(joints, p);
            if (i < 0) return;
            i += 2;
            broken[i] = true;
            Become.Give(shank[i].position, Seam, 1.2f);
            Transform stump = Node(shin[i], "Stump", shank[i].localPosition);
            Bones.Shed(shank[i], (Vector3)Forge.Polar(BodyAngle, 3f) + new Vector3(0f, 1f, 9f));
            shank[i] = stump;
            weight.Kick(new Vector3(HipLow[i].x > 0f ? -6f : 6f, -5f, 0f));
            if (AllBroken) { doorsOpen = 1f; AudioHub.I.Play(Sfx.Warning, 0.8f, 0.6f); }
        }

        protected override void OnSecondHalved() { weight.Kick(new Vector3(0f, -8f, 0f)); Become.Give(tower.TransformPoint(new Vector3(0f, -0.7f, 0f) * R), Burnt, 1.6f); }

        // ---------------------------------------------------------------- the end

        /// <summary>The lamp bursts. It runs two steps blind, its legs draw in under it one after another, and it comes off the wall on its back.</summary>
        IEnumerator DieLow()
        {
            if (blow != null && !blow.Dead) blow.LetGo();
            doorsOpen = 1f;
            Core.T.gameObject.SetActive(false);
            Become.Give(lampBowl.position + Vector3.back * 2f, Bare, 2.6f);
            Juice.I.Flash(Bare, 0.3f);
            glass.gameObject.SetActive(false); halo.gameObject.SetActive(false);
            foreach (Skeleton.Hinge d in doors) { d.Limp = true; d.Droop = 40f; }
            float z0 = CurrentZ, tuck0 = tuck, crouch0 = crouch, a = BodyAngle;
            yield return Become.Over(0.9f, t =>
            {
                CurrentZ = Mathf.Lerp(z0, Mathf.Max(z0, Near), t); tuck = Mathf.Lerp(tuck0, 0f, t);
                BodyAngle = Tunnel.Wrap(a + 0.35f * Mathf.Sin(t * 9f) * (1f - t));
                crouch = Mathf.Max(crouch0 * (1f - t), 0.6f * t);
            });
            float bang = 0f, out0 = BodyOut;
            Vector3 fall = Vector3.zero;
            Vector3 hang = hullFrom;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                curl = Tunnel.EaseInOut(t / 1.1f);
                swing01 = 1f - 0.4f * curl;
                float late = Mathf.Max(0f, t - 0.7f);
                BodyOut = Mathf.Lerp(out0, 0f, Tunnel.EaseInOut(late / 1.3f));      // off the wall, wherever it was, and down
                down01 = 1f;
                fall.y -= 26f * late * Time.deltaTime;
                hang += fall * Time.deltaTime;
                CurrentZ += 5f * late * Time.deltaTime;
                weight.Set(Quaternion.Inverse(Quaternion.Euler(0f, 0f, BodyAngle * Mathf.Rad2Deg + 90f)) * (hang - hullFrom));
                BodyAngle = Tunnel.Wrap(BodyAngle + 1.1f * late * Time.deltaTime);
                if ((bang -= Time.deltaTime) <= 0f) { bang = 0.26f; Become.Give(shin[Random.Range(0, All)].position, Burnt, Random.Range(0.8f, 1.4f)); }
                yield return null;
            }
        }
    }
}
