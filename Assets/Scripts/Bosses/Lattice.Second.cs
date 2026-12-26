using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// The Lattice coupled up (RSG-T313). The formation is dead, but the lead drone still has power: it hauls its burnt-out drones in on their
    /// own cables and makes them fast behind it, nose to tail, and they put down legs. One long armoured crawler walks the rim of the lane.
    /// Only the rearmost coupling is live: shoot it and the cars behind it drop off, until the lead drone has nothing left to pull. It
    /// drops mines from its cars, earths itself through the ring under it, and runs right round the ring with its whole length.
    /// </summary>
    public sealed partial class Lattice
    {
        const int Couplings = 4;
        const float Car = 0.82f, Pitch = 2.2f, First = 3.1f;     // the size of a car, and how far apart they are; the first behind the lead drone
        static readonly int[] Joints = { 8, 6, 4, 2 };           // the car behind each coupling, last first

        sealed class Legs { public readonly Skeleton.Limb[] L = new Skeleton.Limb[2]; public readonly Transform[] Root = new Transform[2]; public float Down; }

        readonly Craft[] burnt = new Craft[Rim];
        readonly Legs[] legs = new Legs[Rim];
        readonly Legs[] leadLegs = new Legs[2];
        readonly Part[] couplings = new Part[Couplings];
        readonly Transform[] seats = new Transform[Couplings];
        readonly Vector3[] fromAt = new Vector3[Rim];
        readonly Quaternion[] fromTurn = new Quaternion[Rim];
        readonly float[] joined = new float[Rim];
        readonly Piece[] hulls = new Piece[Rim];

        // Where the head has been: a point every Step of the way, the newest at last.
        const float Step = 0.2f;
        readonly Vector3[] been = new Vector3[240];
        int newest;
        Vector3 lastPoint, ahead = Vector3.up;

        int cars = Rim;
        float headAt, headOut, headZ, heading = 1f, pace, walked, haul, quiver;
        bool walking, stopped, limp;
        CrawlerRun run;

        public override bool HasSecond => true;
        protected override int SecondCore => 60;
        protected override float SecondUptime => 0.55f;

        // ---------------------------------------------------------------- legs and couplings

        void BuildCrawler()
        {
            for (int i = 0; i < Rim; i++)
            {
                legs[i] = PutLegs(burnt[i].T, 1f, 0f);
                hulls[i] = AddPiece("Car", 0f, 0f, 0.8f);       // stops shots once it is part of the train
                hulls[i].Solid = false;
                Ride(hulls[i], burnt[i].T);
            }
            leadLegs[0] = PutLegs(lead.T, 1f, 0.65f);
            leadLegs[1] = PutLegs(lead.T, 1f, -0.7f);
            Material iron = Drydock.Paint(new Color(0.3f, 0.32f, 0.38f), 0.1f), mark = Drydock.Paint(new Color(0.9f, 0.34f, 0.1f), 0.3f);
            for (int c = 0; c < Couplings; c++)
            {
                seats[c] = NewNode("Coupling seat");
                Part p = couplings[c] = WeakPoint("Coupling " + (c + 1), 0f, 0.36f, 22, Spark, 1f, 0f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, seats[c]);
                // Two collars about a live bus bar, and four claws across it.
                for (int k = -1; k <= 1; k += 2)
                    MeshKit.Child(p.T, "Collar", Foundry.Lathe("lattice collar", 12, new Vector2(-0.16f, 0.3f), new Vector2(-0.16f, 0.62f), new Vector2(-0.06f, 0.74f), new Vector2(0.1f, 0.74f), new Vector2(0.16f, 0.6f), new Vector2(0.16f, 0.3f)), iron, new Vector3(0f, 0f, k * 0.62f), new Vector3(0f, k < 0 ? 180f : 0f, 0f));
                for (int k = 0; k < 4; k++)
                    MeshKit.Child(p.T, "Claw", Foundry.Rod("lattice claw", 5, 0.11f, 0.07f, new Vector3(0f, 0.66f, -0.8f), new Vector3(0f, 0.86f, -0.3f), new Vector3(0f, 0.86f, 0.3f), new Vector3(0f, 0.66f, 0.8f)), mark, Vector3.zero, new Vector3(0f, 0f, 45f + k * 90f));
                Lamp(p.T, Foundry.Lathe("lattice bus bar", 10, new Vector2(-0.55f, 0.2f), new Vector2(-0.4f, 0.44f), new Vector2(-0.12f, 0.36f), new Vector2(0f, 0.52f), new Vector2(0.12f, 0.36f), new Vector2(0.4f, 0.44f), new Vector2(0.55f, 0.2f)), Vector3.zero);
                p.T.gameObject.SetActive(false);
            }
            Guard(new Sequence(() => { }), couplings);
        }

        /// <summary>A pair of two-boned legs under a drone's cheeks, folded away inside it until they are put down.</summary>
        Legs PutLegs(Transform on, float size, float z)
        {
            var made = new Legs();
            Material shin = Drydock.Paint(new Color(0.2f, 0.21f, 0.25f), 0.08f), joint = Drydock.Paint(new Color(0.46f, 0.2f, 0.08f), 0.12f);
            for (int s = 0; s < 2; s++)
            {
                float k = s == 0 ? -1f : 1f;
                Transform hip = made.Root[s] = Drydock.Node(on, "Leg", new Vector3(k * 0.62f, -0.05f, z)), knee = Drydock.Node(hip, "Shin", new Vector3(0f, 0f, 1.05f * size)), foot = Drydock.Node(knee, "Foot", new Vector3(0f, 0f, 1.35f * size));
                Drydock.Hull(hip, "Thigh", shin, Vector3.zero, Vector3.zero, Drydock.Rib(-0.15f, 0.34f, 0.34f, 0.09f), Drydock.Rib(0.5f, 0.26f, 0.4f, 0.09f), Drydock.Rib(1.05f, 0.18f, 0.22f, 0.06f));
                Drydock.Hull(hip, "Guard", joint, new Vector3(0f, 0.2f, 0.45f), Vector3.zero, Drydock.Rib(-0.35f, 0.24f, 0.08f, 0.02f), Drydock.Rib(0.45f, 0.14f, 0.06f, 0.02f));
                Drydock.Hull(knee, "Shank", shin, Vector3.zero, Vector3.zero, Drydock.Rib(-0.12f, 0.24f, 0.26f, 0.07f), Drydock.Rib(0.45f, 0.2f, 0.3f, 0.07f), Drydock.Rib(1.3f, 0.1f, 0.12f, 0.03f));
                for (int c = -1; c <= 1; c += 2)
                    MeshKit.Child(foot, "Claw", Foundry.Rod("lattice foot claw " + c, 5, 0.09f, 0f, new Vector3(0f, 0f, -0.1f), new Vector3(0f, c * 0.2f, 0.12f), new Vector3(0f, c * 0.18f, 0.36f), new Vector3(0f, c * 0.05f, 0.52f)), joint, Vector3.zero, Vector3.zero);
                Kitbash.Join(foot); Kitbash.Join(knee, foot); Kitbash.Join(hip, knee);
                made.L[s] = Bones.Arm(hip, knee, foot, 3.2f, 0.75f);
                made.L[s].Elbow = new Vector3(k * 0.35f, 1f, 0f);
                hip.gameObject.SetActive(false);
            }
            return made;
        }

        /// <summary>Its feet stay where they are put while the body goes by, then come up, swing and are put down again.</summary>
        void Walk(Legs g, float z, float phase, float dt)
        {
            for (int s = 0; s < 2; s++)
            {
                bool there = g.Down > 0.01f;
                if (g.Root[s].gameObject.activeSelf != there) g.Root[s].gameObject.SetActive(there);
                if (!there) continue;
                g.Root[s].localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, g.Down);
                const float Stride = 1.5f;
                float k = s == 0 ? -1f : 1f, u = Mathf.Repeat(walked / (Stride * 1.6f) + phase + 0.5f * s, 1f);
                bool planted = u < 0.62f;
                float along = planted ? Mathf.Lerp(0.5f, -0.5f, u / 0.62f) : Mathf.Lerp(-0.5f, 0.5f, Tunnel.EaseInOut((u - 0.62f) / 0.38f)), up = planted ? 0f : Mathf.Sin((u - 0.62f) / 0.38f * Mathf.PI);
                float brace = stopped ? 1f : 0f;
                g.L[s].Reach = new Vector3(k * Mathf.Lerp(0.9f, 1.95f + 0.25f * brace, g.Down), Mathf.Lerp(0f, -1.15f, g.Down) + 0.75f * up * (1f - brace), z + along * Stride * (1f - 0.6f * brace));
            }
        }

        // ---------------------------------------------------------------- the change

        /// <summary>The current stops, the lead drone finds its feet, and hauls the dead in behind it one after another.</summary>
        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            charged = 0f;
            turning = rate = 0f;
            CoreOpen = false;
            Unguard(Core);      // from here on its train is what covers it
            for (int i = 0; i < Rim; i++)
            {
                // Any drone still flying burns out with the rest.
                if (drones[i].T.gameObject.activeSelf) { drones[i].T.gameObject.SetActive(false); husks[i].gameObject.SetActive(true); Effects.I.Sparks(husks[i].position, Spark, 12); }
                fromAt[i] = husks[i].position;
                fromTurn[i] = husks[i].rotation;
            }
            Vector3 at = CentrePos;
            headAt = Mathf.PI * 0.5f; headOut = 0f; headZ = CurrentZ;
            for (int i = 0; i < been.Length; i++) been[(newest - i + been.Length) % been.Length] = at + Vector3.forward * (i * Step);
            lastPoint = at;
            AudioHub.I.Play(Sfx.Flick, 1f, 0.4f);
            leadBody.Kick(new Vector3(0f, -3f, 0f), new Vector3(40f, 0f, 60f));
            for (float t = 0f; t < 0.55f; t += Time.deltaTime) { quiver = 0.12f; if (Random.value < 0.3f) Effects.I.Sparks(cable[Random.Range(0, cable.Count)].transform.position, Spark, 2); yield return null; }

            // Its own legs first, and a pull at the cables that takes up every bit of slack.
            Become.Give(CentrePos + Vector3.back, Core.Color, 1.2f);
            walking = true;
            foreach (Legs g in leadLegs) StartCoroutine(Become.Over(0.7f, t => g.Down = Become.Heavy(t, 0f, 1f)));
            StartCoroutine(Become.Over(2.6f, t => haul = Tunnel.EaseInOut(t)));
            yield return Wait(0.35f);
            for (int i = 0; i < Rim; i++) { StartCoroutine(Couple(i)); yield return Wait(0.21f); }
            yield return Wait(0.95f);
            // It stops, takes the strain in every leg at once, and the current goes down it from end to end.
            stopped = true;
            charged = 0.5f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.55f);
            Juice.I.Shake(0.45f);
            Bones.Jolt(0.8f);
            for (int c = 0; c < Couplings; c++)
            {
                couplings[c].T.gameObject.SetActive(true);
                Effects.I.Sparks(seats[c].position, Spark, 9);
                yield return Wait(0.1f);
            }
            yield return Wait(0.25f);
            stopped = false;
            foreach (Part p in couplings) p.Targetable = true;
        }

        IEnumerator Couple(int i)
        {
            yield return Become.Over(0.85f, t => joined[i] = t * t * (3f - 2f * t));
            hulls[i].Solid = true;
            Effects.I.Sparks(husks[i].position, Spark, 8);
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.42f + 0.03f * i);
            Juice.I.Shake(0.1f);
            yield return Become.Over(0.5f, t => legs[i].Down = Become.Heavy(t, 0f, 1f));
        }

        // ---------------------------------------------------------------- how it goes

        Vector3 Behind(float far)
        {
            float rest = (transform.position - lastPoint).magnitude;
            if (far <= rest) return Vector3.Lerp(transform.position, lastPoint, far / Mathf.Max(0.001f, rest));
            float k = Mathf.Min((far - rest) / Step, been.Length - 2.01f);
            int n = (int)k, m = been.Length;
            return Vector3.Lerp(been[((newest - n) % m + m) % m], been[((newest - n - 1) % m + m) % m], k - n);
        }

        float Slot(int i) => First + i * Pitch;

        /// <summary>Nose along the way it goes, deck out and toward you.</summary>
        static Quaternion Lie(Vector3 at, Vector3 way)
        {
            Vector3 deck = ((Vector3)(Vector2)at).normalized * 0.35f + Vector3.back;
            return way.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.LookRotation(way, deck);
        }

        void PoseCrawler(float dt)
        {
            charged = Mathf.Max(0f, charged - dt);
            quiver = Mathf.MoveTowards(quiver, 0f, dt * 0.4f);
            if (State != St.Dying && walking) Steer(dt);
            if (!limp) CoreOpen = !Turning && cars <= 2;
            lead.Spread(charged > 0f ? 1f : 0.25f);
            leadBody.Lean = new Vector3(0f, 0f, 5f * Mathf.Sin(walked * 1.3f));

            transform.position = BodyPos;
            backlight.parent.position = new Vector3(0f, 0f, Mathf.Max(CurrentZ, 12f));
            Vector3 here = transform.position;
            while ((here - lastPoint).sqrMagnitude > Step * Step)
            {
                lastPoint = Vector3.MoveTowards(lastPoint, here, Step);
                newest = (newest + 1) % been.Length;
                been[newest] = lastPoint;
            }
            if (!limp)
            {
                Vector3 way = here - Behind(1.4f);
                if (way.sqrMagnitude > 0.01f && walking) ahead = Vector3.Slerp(ahead, way.normalized, 1f - Mathf.Exp(-9f * dt));
                Quaternion lie = Lie(here, ahead) * Quaternion.Inverse(leadBody.Rest);
                Core.T.rotation = Quaternion.Slerp(Core.T.rotation, lie, haul);
                Core.T.localPosition = Vector3.back * (1.6f * (1f - haul));
                Walk(leadLegs[0], 0.65f, 0f, dt); Walk(leadLegs[1], -0.7f, 0.5f, dt);
                for (int i = 0; i < cars; i++)
                {
                    float s = Slot(i);
                    Vector3 at = Behind(s), next = Behind(s - 1f);
                    // Each rolls a little on its coupling, one after another, as the weight goes from leg to leg.
                    Quaternion turn = Lie(at, next - Behind(s + 1f)) * Quaternion.Euler(3f * Mathf.Sin(walked * 1.6f - i), 0f, 5f * Mathf.Sin(walked * 1.3f - i * 0.9f)) * Quaternion.Inverse(burnt[i].T.localRotation);
                    float k = joined[i];
                    Vector3 shaken = Random.insideUnitSphere * (quiver * (1f - k));
                    husks[i].localScale = Vector3.one * Mathf.Lerp(1f, Car, k);
                    husks[i].rotation = Quaternion.Slerp(fromTurn[i], turn, k);
                    husks[i].position = Vector3.Lerp(fromAt[i], at - husks[i].rotation * burnt[i].T.localPosition * Car, k) + ((Vector3)(Vector2)(fromAt[i] - at)).normalized * (2f * k * (1f - k)) + shaken;
                    Walk(legs[i], 0f, i * 0.37f, dt);
                }
                for (int c = 0; c < Couplings; c++)
                {
                    if (!couplings[c].Alive || Joints[c] >= cars) continue;
                    float s = Slot(Joints[c]) - Pitch * 0.5f;
                    seats[c].SetPositionAndRotation(Behind(s) + Vector3.back * 0.5f, Lie(Behind(s), Behind(s - 0.6f) - Behind(s + 0.6f)));
                }
            }
            LayCables();
        }

        /// <summary>The first cables join the cars, and the rest lie beside them: hauled in from wherever they hung in the formation.</summary>
        void LayCables()
        {
            int m = 0;
            for (int n = 0; n < ropes.Count; n++)
            {
                (int a, int b) = ropes[n];
                int to = n % Rim, side = n < Rim ? 0 : 1;
                bool there = to < cars && !limp;
                Vector3 p = End(a), q = End(b);
                if (there)
                {
                    Transform front = to == 0 ? lead.Tail : burnt[to - 1].Tail, back = burnt[to].Nose;
                    Vector3 across = back.right * (side == 0 ? -0.22f : 0.22f);
                    p = Vector3.Lerp(p, front.position + across, joined[to]);
                    q = Vector3.Lerp(q, back.position + across, joined[to]);
                }
                bool live = there && charged > 0f && State != St.Dying && Mathf.Repeat(charged * 9f - to * 0.35f, 1f) < 0.6f;
                float sag = 0.35f * (1f - 0.8f * joined[to]);
                for (int k = 0; k < Sag; k++)
                {
                    MeshRenderer r = cable[m++];
                    if (r.enabled != there) r.enabled = there;
                    if (!there) continue;
                    float u = k / (float)Sag, v = (k + 1f) / Sag;
                    Vector3 c = Vector3.Lerp(p, q, u) + Vector3.down * (sag * 4f * u * (1f - u)), d = Vector3.Lerp(p, q, v) + Vector3.down * (sag * 4f * v * (1f - v));
                    Material want = live ? hot : cold;
                    if (r.sharedMaterial != want) r.sharedMaterial = want;
                    r.transform.position = (c + d) * 0.5f;
                    if ((d - c).sqrMagnitude > 1e-4f) r.transform.rotation = Quaternion.LookRotation(d - c);
                    r.transform.localScale = new Vector3(1f, 1f, (d - c).magnitude);
                }
            }
        }

        /// <summary>Round the rim of the lane at its own depth; or down onto the ring, along it and up again, where and when its run says.</summary>
        void Steer(float dt)
        {
            float z, to = stopped ? 0f : Mathf.Lerp(1f, 1.45f, 1f - cars / (float)Rim) * (Halved ? 1.15f : 1f);
            if (run != null && !run.Dead)
            {
                headAt = Tunnel.Wrap(run.HeadAt);
                z = Mathf.Lerp(15f, 0f, run.Down);
                pace = run.Rate * run.Way;
                headZ = Mathf.Lerp(headZ, z, 1f - Mathf.Exp(-14f * dt));
                if (run.Down > 0.97f && Random.value < 0.6f) Effects.I.Sparks(transform.position + (Vector3)Random.insideUnitCircle, Spark, 2);
                walked += Mathf.Abs(pace) * 8f * dt;
            }
            else
            {
                pace = Mathf.MoveTowards(pace, to * heading, dt * (stopped ? 3.4f : 1.8f));
                headAt = Tunnel.Wrap(headAt + pace * Mathf.Clamp01(headOut * 1.4f) * dt);
                headZ = Mathf.MoveTowards(headZ, 15.2f + 1.5f * Mathf.Sin(headAt * 2f), dt * 9f);
                walked += Mathf.Abs(pace) * 6.6f * dt;
            }
            headOut = Mathf.MoveTowards(headOut, 1f, dt * 0.8f);
            CurrentZ = headZ;
            BodyAngle = headAt;
            BodyOut = headOut * (1f + 0.05f * Mathf.Sin(headAt * 3f) * Mathf.Clamp01(headZ / 6f));
        }

        void Uncouple(Part p)
        {
            int c = Array.IndexOf(couplings, p);
            if (c < 0) return;
            for (int i = Joints[c]; i < cars; i++)
            {
                Vector3 away = ((Vector3)(Vector2)husks[i].position).normalized;
                Vfx.I.Fireball(husks[i].position, 1.1f, Spark);
                hulls[i].Solid = false;
                Bones.Shed(husks[i], away * Random.Range(4f, 8f) + new Vector3(0f, 1f, 9f), 3f);
            }
            cars = Mathf.Min(cars, Joints[c]);
            charged = 0f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.6f);
            leadBody.Kick(new Vector3(0f, 0f, 3f), new Vector3(-40f, 0f, 30f));
            if (cars <= 2) { AudioHub.I.Play(Sfx.Warning, 0.7f, 0.6f); Effects.I.Shock(CentrePos, Core.Color, 10f, 0.5f); }
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Ripple();
            yield return Mines();
            yield return Wait(0.6f);
            yield return RunTheRing();
            yield return Wait(0.8f);
            yield return Earth();
            if (Halved) yield return Ripple();
            yield return Wait(0.5f);
        }

        /// <summary>Every car fires straight down the lane in its turn, from the tail to the head.</summary>
        IEnumerator Ripple()
        {
            for (int i = cars - 1; i >= -1; i--)
            {
                Vector3 from = i < 0 ? lead.Nose.position : husks[Mathf.Min(i, cars - 1)].position;
                Effects.I.Muzzle(from, Spark, 0.7f);
                G.Shots.FireEnemy(from, Tunnel.AngleOf(from), 14f, 1.1f);
                if (i % 3 == 0) AudioHub.I.Play(Sfx.Flick, 0.45f, 0.6f);
                yield return Wait(0.13f);
            }
            yield return Wait(0.5f);
        }

        /// <summary>It drops a charge on the ring from every other car as it goes over.</summary>
        IEnumerator Mines()
        {
            var at = new List<float>();
            for (int i = cars - 1; i >= 0 && at.Count < 5; i -= 2) at.Add(Tunnel.AngleOf(husks[i].position));
            at.Add(headAt + heading * 0.35f);
            if (cars <= 4) { at.Add(headAt + heading * 0.9f); at.Add(headAt + heading * 1.45f); }
            PlantCharges(0.25f, Spark, 1.5f, 0.35f, at.ToArray());
            yield return Wait(1.5f + 0.35f * at.Count);
        }

        /// <summary>It stands still, every leg braced, and earths itself: the ring under its whole length goes live.</summary>
        IEnumerator Earth()
        {
            stopped = true;
            const float warn = 1.3f;
            yield return Wait(0.35f);
            charged = warn + 0.55f;
            float body = Mathf.Clamp(Slot(cars - 1) / Tunnel.ConeRadius(CurrentZ), 1.1f, 2.8f), a = headAt + heading * 0.3f;
            for (int k = 0; k < 5; k++) AudioHub.I.Play(Sfx.Ping, 0.3f, 0.42f + 0.04f * k);
            Wire(a - heading * body, a, true, Spark, warn, 0.55f);
            yield return Wait(warn + 0.6f);
            Bones.Jolt(0.6f);
            yield return Wait(0.4f);
            stopped = false;
        }

        /// <summary>Down off the rim onto the ring, on the far side from you, and round it with all its length: keep ahead of the head.</summary>
        IEnumerator RunTheRing()
        {
            const float Rate = 2.25f, Lead = 1.5f;
            // It goes on along the rim until coming down would put it across the ring from you.
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                float lands = headAt + heading * Rate * Lead;
                if (Mathf.Abs(Tunnel.Delta(lands, G.Player.Angle)) > 2.5f) break;
                yield return null;
            }
            Warn();
            run = CrawlerRun.Create(G.HazardRoot, headAt, heading, Rate, Lead, Halved ? 3.4f : 2.7f, () => Slot(Mathf.Max(0, cars - 1)) / Tunnel.RingRadius);
            G.AddHazard(run);
            yield return Until(run);
            headZ = CurrentZ;
        }

        protected override void OnSecondHalved() { cold = Drydock.Paint(new Color(0.42f, 0.12f, 0.05f), 0.35f); Bones.Jolt(1.2f); }

        // ---------------------------------------------------------------- the end

        /// <summary>The lead drone stops. What is left of the train runs up into it, car on car, and it comes off the rim.</summary>
        IEnumerator DieCrawling()
        {
            if (run != null && !run.Dead) run.LetGo();
            limp = true;
            CoreOpen = false;
            foreach (Legs g in leadLegs) foreach (Skeleton.Limb l in g.L) l.Limp = true;
            Vector3 fall = ((Vector3)(Vector2)CentrePos).normalized * 3f;
            for (int i = 0; i < cars; i++)
            {
                Become.Give(husks[i].position, Spark, 1.2f);
                hulls[i].Solid = false;
                Bones.Shed(husks[i], ahead * 5f + fall + new Vector3(0f, 1f, 7f), 3f);
                yield return Wait(0.22f);
            }
            cars = 0;
            float z = CurrentZ;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                CurrentZ = Mathf.Max(CurrentZ, Mathf.Lerp(z, Z, t));
                Core.T.Rotate(70f * t * Time.deltaTime, 0f, 150f * t * Time.deltaTime);
                Core.T.localPosition += (fall * 0.8f + Vector3.down * (6f * t)) * Time.deltaTime;
                if (Random.value < 0.25f) Effects.I.Sparks(Core.T.position, Core.Color, 3);
                yield return null;
            }
        }
    }

    /// <summary>The crawler's run round the ring (RSG-T313): its head comes down at one place and leaves by another, and everything between is under
    /// its body until the last car has gone by. The boss walks where this says; the cars themselves are solid as drawn.</summary>
    public sealed class CrawlerRun : Standing
    {
        const float Rise = 1.2f, Ahead = 0.16f;
        float from, run;
        Func<float> body;
        readonly MeshRenderer[] marks = new MeshRenderer[4];
        public float Way { get; private set; }
        public float Rate { get; private set; }
        bool off;

        /// <summary>at: where the head is now; body: how much of the ring lies under the cars behind it.</summary>
        public static CrawlerRun Create(Transform parent, float at, float way, float rate, float warn, float seconds, Func<float> body)
        {
            CrawlerRun h = New<CrawlerRun>(parent, "Crawler Run", warn, seconds + Mathf.Max(Rise, body() / rate), true);
            h.Way = way; h.Rate = rate; h.run = rate * seconds; h.body = body;
            h.from = at + way * rate * warn;
            // The place it lands, and three more in front of it, smaller and smaller, to show which way it will go.
            for (int i = 0; i < h.marks.Length; i++) h.marks[i] = Mark(h.transform, h.from + way * 0.34f * i, 0.2f - 0.045f * i);
            return h;
        }

        public float HeadAt => from + Way * Rate * (Age - WarnTime);
        /// <summary>1 on the ring, 0 up at its own depth.</summary>
        public float Down
        {
            get
            {
                if (Age < WarnTime) { float k = Mathf.Clamp01(Age / WarnTime); return k * k * k; }
                float over = Age - WarnTime - run / Rate;
                return over <= 0f ? 1f : 1f - Tunnel.EaseInOut(over / Rise);
            }
        }
        public void LetGo() => off = true;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (off || r < 0.72f || r > 1.4f) return false;
            float head = Rate * (at - WarnTime), wide = 0.05f + hull / r, front = Mathf.Min(head + Ahead, run + Ahead), back = Mathf.Max(0f, head - body());
            float s = Mathf.Repeat(Way * (Mathf.Atan2(p.y, p.x) - from) + wide, Tunnel.TwoPi) - wide;
            for (; s < front + wide; s += Tunnel.TwoPi) if (s > back - wide) return true;
            return false;
        }

        protected override void Draw(float dt) { for (int i = 0; i < marks.Length; i++) marks[i].enabled = !off && Age < WarnTime && Mathf.Repeat(Age * 4f - i * 0.22f, 1f) < 0.55f; }
        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.7f); Juice.I.Shake(0.3f); }
    }
}
