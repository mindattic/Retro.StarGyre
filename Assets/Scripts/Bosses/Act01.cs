using System.Collections;
using UnityEngine;

namespace StarGyre
{
    // The bosses of act 1, THE RIM, built on the kit (RSG-T115). docs/BOSS_KIT.md walks through the first of them.

    /// <summary>
    /// Stage 2: an iron post with four bar arms. They reach down the tunnel to the ring and ratchet round it in quarter
    /// turns, always clockwise, cocking back a little before each click. After a full turn they fold, the lantern on its
    /// cap goes green and the lock plate slides off the hub.
    /// </summary>
    public sealed class Turnstile : KitBoss
    {
        static readonly Color Iron = new Color(0.46f, 0.54f, 0.68f), Rust = new Color(0.78f, 0.36f, 0.2f), Copper = new Color(1f, 0.42f, 0.12f), Go = new Color(0.05f, 0.9f, 0.2f);
        const float Quarter = Mathf.PI * 0.5f, Short = 5.2f, Long = 19.6f, Reached = 64f;

        readonly Transform[] arms = new Transform[4], rods = new Transform[4], tips = new Transform[4];
        Transform gear, left, right, stop;
        Timed plate;
        RatchetArms turning;
        float at = Quarter * 0.5f, slid;

        protected override float Uptime => 0.3f;

        protected override void Build()
        {
            float h = R * 0.98f;
            Slab(Hull, new Vector3(2.1f, h * 2f, 1.5f), new Vector3(0f, 0f, 0.6f), Iron);
            for (int s = -1; s <= 1; s += 2) Slab(Hull, new Vector3(0.35f, h * 2f, 1.9f), new Vector3(1.15f * s, 0f, 0.6f), Rust);
            for (int i = 0; i < 3; i++) Slab(Hull, new Vector3(6.2f - i * 1.3f, 0.6f, 3f - i * 0.4f), new Vector3(0f, -h + i * 0.6f, 0.6f), i == 1 ? Rust : Iron);
            for (int i = 0; i < 5; i++) Slab(Hull, Vector3.one * 0.2f, new Vector3(0f, -h * 0.72f + i * 0.5f, -0.2f), Copper, 45f, 1.4f);     // the penny slot's lights
            Slab(Hull, new Vector3(3.4f, 0.5f, 2.4f), new Vector3(0f, h, 0.6f), Rust);
            for (int s = -1; s <= 1; s += 2) Slab(Hull, new Vector3(0.18f, 1.7f, 0.18f), new Vector3(0.85f * s, h + 1f, 0.2f), Iron);
            Slab(Hull, new Vector3(2.3f, 0.35f, 1.8f), new Vector3(0f, h + 2f, 0.6f), Rust);
            stop = Ball(Hull, 0.34f, new Vector3(0f, h + 2.5f, 0.3f), new Color(1f, 0.2f, 0.15f), 2.2f);

            gear = NewNode("Gear");
            Drum(gear, 16, R * 0.34f, 1f, Iron, -0.4f);
            Band(gear, R * 0.27f, R * 0.32f, 0.2f, Copper, 1.6f, -1f);
            Spikes(gear, 16, R * 0.34f, 0.6f, 0.3f, Rust, -0.4f);       // the ratchet
            for (int i = 0; i < 4; i++)
            {
                Transform arm = arms[i] = new GameObject("Arm").transform;
                arm.SetParent(gear, false);
                Slab(arm, new Vector3(Short, 0.95f, 0.8f), new Vector3(R * 0.3f + Short * 0.5f, 0f, 0f), Rust);
                for (int k = 0; k < 6; k++) Slab(arm, new Vector3(0.09f, k % 2 == 0 ? 0.8f : 0.45f, 0.06f), new Vector3(R * 0.3f + 0.6f + k * 0.8f, 0f, -0.43f), Copper, 0f, 1.8f);     // marked off like a ruler
                rods[i] = Slab(arm, new Vector3(1f, 0.6f, 0.5f), Vector3.zero, new Color(0.8f, 0.86f, 0.95f));
                tips[i] = Slab(arm, new Vector3(1.5f, 1.05f, 0.9f), Vector3.zero, Copper, 0f, 1.5f);
            }

            Heart("Lock", 100, Go, R * 0.17f, -1.5f);
            Lamp(Core.T, MeshKit.Ico(0.75f, 1), new Vector3(0f, h + 1f, 1.7f));       // the lantern
            left = Slab(Hull, new Vector3(R * 0.21f, R * 0.44f, 0.4f), Vector3.zero, Iron);
            right = Slab(Hull, new Vector3(R * 0.21f, R * 0.44f, 0.4f), Vector3.zero, Iron);
            foreach (Transform half in new[] { left, right }) Slab(half, new Vector3(0.12f, R * 0.4f, 0.1f), new Vector3(half == left ? R * 0.09f : -R * 0.09f, 0f, -0.22f), Copper, 0f, 2f);
            Guard(plate = new Timed(4f), Core);
        }

        protected override IEnumerator Round()
        {
            // Halved, the clicks come in pairs: half way round without stopping.
            float[] clicks = Halved ? new[] { 0.95f, 1.5f, 3.05f, 3.6f } : new[] { 0.95f, 2.4f, 3.85f, 5.3f };
            Warn();
            turning = RatchetArms.Create(G.HazardRoot, at, clicks, 1.3f, Copper);
            G.AddHazard(turning);
            yield return Until(turning);
            at = turning.First;     // a full turn brings them back where they were
            turning = null;
            plate.Show(4.2f);
            yield return Wait(0.7f);
            // Your change, thrown at you.
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                yield return AimedBurst(() => CentrePos + new Vector3(0f, -R * 0.6f, -1f), Halved ? 4 : 3, 0.14f, 15f);
                yield return Wait(0.55f);
            }
            yield return Wait(Halved ? 1f : 1.8f);
        }

        protected override void OnLit(Part p, bool open) => AudioHub.I.Play(open ? Sfx.PowerUp : Sfx.Hit, 0.5f, open ? 0.7f : 0.5f);
        protected override void OnHalved() { foreach (Transform t in tips) t.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Look.Danger, 1.8f); }

        protected override void Pose(float dt)
        {
            if (State == St.Dying) return;
            CoreOpen = plate.Open(Core);        // so the health bar says "core exposed" only while it is
            float reach = turning != null ? turning.Reach : 0f;
            gear.localRotation = Quaternion.Euler(0f, 0f, (turning != null ? turning.Angle : at) * Mathf.Rad2Deg);
            for (int i = 0; i < 4; i++) PoseArm(i, reach);
            slid = Mathf.MoveTowards(slid, plate.Open(Core) ? 1f : 0f, dt * 4f);
            left.localPosition = new Vector3(-R * (0.105f + 0.24f * slid), 0f, -2.7f);
            right.localPosition = new Vector3(R * (0.105f + 0.24f * slid), 0f, -2.7f);
            stop.gameObject.SetActive(slid < 0.5f);
        }

        void PoseArm(int i, float reach)
        {
            float from = R * 0.3f + 1f, to = Mathf.Lerp(R * 0.3f + Short, Long, reach);
            arms[i].localRotation = Quaternion.Euler(0f, 0f, 90f * i) * Quaternion.Euler(0f, Reached * reach, 0f);
            rods[i].localPosition = new Vector3((from + to) * 0.5f, 0f, 0f);
            rods[i].localScale = new Vector3(to - from, 1f, 1f);
            tips[i].localPosition = new Vector3(to, 0f, 0f);
        }

        /// <summary>The arms spin freely, faster and faster, and fly off one by one like thrown rulers; the post stands a moment, bare.</summary>
        protected override IEnumerator Die()
        {
            float turned = at * Mathf.Rad2Deg, click = 0f;
            var fling = new Vector3[4];
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime, rate = Mathf.Lerp(120f, 1500f, t * t / 6f);
                turned -= rate * dt;
                gear.localRotation = Quaternion.Euler(0f, 0f, turned);
                if ((click += rate * dt) > 90f && t < 2.6f) { click = 0f; AudioHub.I.Play(Sfx.Flick, 0.6f, 0.7f + t * 0.4f); }
                for (int i = 0; i < 4; i++)
                {
                    if (t < 1.5f + i * 0.35f) continue;
                    if (fling[i] == Vector3.zero)
                    {
                        Vector3 r = arms[i].right;
                        fling[i] = new Vector3(r.y, -r.x, 0f) * 17f + r * 5f + Vector3.back * (4f + 5f * i);
                        arms[i].SetParent(transform, true);
                        Effects.I.Burst(CentrePos, Copper, 1.8f, 14);
                        AudioHub.I.Play(Sfx.Boom, 0.7f, 1.2f);
                        Juice.I.Shake(0.3f);
                    }
                    arms[i].position += fling[i] * dt;
                    arms[i].Rotate(0f, 0f, -620f * dt, Space.World);
                }
                yield return null;
            }
            yield return Wait(0.4f);
            Blast(5f);
        }
    }

    /// <summary>
    /// The Turnstile's arms on the ring: solid, a quarter turn apart, stepping clockwise on each click. They cock back
    /// before a click, which is the time to get ready; keep in your quarter and go round with it.
    /// </summary>
    public sealed class RatchetArms : Standing
    {
        const float Half = 0.07f, TurnTime = 0.5f, Cock = 0.4f, Quarter = Mathf.PI * 0.5f;
        float[] clicks;
        MeshRenderer[] marks;
        int clicked;

        /// <summary>The angle of the first arm when they came down.</summary>
        public float First { get; private set; }
        public float Angle => AngleAt(Age);
        /// <summary>0 folded at the post, 1 down on the ring.</summary>
        public float Reach => Tunnel.EaseInOut(Warned01) * (1f - Left01);

        public static RatchetArms Create(Transform parent, float first, float[] clicks, float warn, Color color)
        {
            RatchetArms a = New<RatchetArms>(parent, "Ratchet Arms", warn, clicks[clicks.Length - 1] + TurnTime + 0.35f, true);
            a.First = first; a.clicks = clicks;
            a.marks = new MeshRenderer[4];
            for (int i = 0; i < 4; i++) a.marks[i] = Mark(a.transform, first + i * Quarter, Half);
            return a;
        }

        float AngleAt(float at)
        {
            float a = First, t = at - WarnTime;
            foreach (float c in clicks)
            {
                if (t >= c) a -= Quarter * Mathf.Clamp01((t - c) / TurnTime);
                else if (t > c - Cock) a += 0.09f * Mathf.Sin((t - c + Cock) / Cock * Mathf.PI);
            }
            return a;
        }

        /// <summary>How far past an arm, 0 to a quarter, going anticlockwise.</summary>
        float Past(float angle, float at) => Mathf.Repeat(angle - AngleAt(at), Quarter);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, past = Past(Mathf.Atan2(p.y, p.x), at);
            return r > 0.8f - hull && Mathf.Min(past, Quarter - past) < Half + Mathf.Atan(hull / Mathf.Max(0.1f, r));
        }

        // Every place on the ring is swept at each click, so there is no angle to wait at: the answer is a lane that moves.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.25f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float now = Mathf.Max(Age, WarnTime);
            return angle - Past(angle, now) + Quarter * 0.5f + AngleAt(now + 0.15f) - AngleAt(now);
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
            if (clicked >= clicks.Length || Age < WarnTime + clicks[clicked]) return;
            clicked++;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.7f);
            AudioHub.I.Play(Sfx.Flick, 1f, 0.6f);
            Juice.I.Shake(0.22f);
        }

        protected override void OnStrike() => AudioHub.I.Play(Sfx.Boom, 0.5f, 0.6f);
    }

    /// <summary>
    /// Stage 4: a six-legged bridge builder. It walls off the ring with girders, chord after chord, until all that is left
    /// is a slot from one side of the tunnel to the other; then it lays one across your end of the slot, and only a
    /// roll gets you to the other. Its hopper swings open each time it reaches for a beam; under it is the heart.
    /// </summary>
    public sealed class Spanlayer : KitBoss
    {
        static readonly Color Steel = new Color(0.36f, 0.35f, 0.42f), Paint = new Color(0.85f, 0.5f, 0.14f), LampLight = new Color(1f, 0.77f, 0.42f), Hot = new Color(1f, 0.16f, 0.06f);
        const float Side = Mathf.PI * 0.5f;

        readonly Transform[] thighs = new Transform[6], shins = new Transform[6];
        Transform lid, beam, workLamp, body, cover;
        Timed hopper;
        Part box;
        float walk, open, carry, beamTurn, pace;

        protected override float Uptime => 0.4f;

        protected override void Build()
        {
            Body.Radius = R * 0.55f;
            // The last span it laid, which it stands on.
            Slab(Hull, new Vector3(R * 2.5f, 0.7f, 1.8f), new Vector3(0f, -R * 0.93f, 1f), Steel);
            for (int i = 0; i < 9; i++)
            {
                Slab(Hull, new Vector3(1.9f, 0.18f, 0.2f), new Vector3((i - 4) * R * 0.27f, -R * 1.06f, 0.1f), Paint, i % 2 == 0 ? 42f : -42f);
                if (i % 2 == 0) Slab(Hull, Vector3.one * 0.26f, new Vector3((i - 4) * R * 0.27f, -R * 0.84f, 0f), LampLight, 45f, 2.2f);
            }
            body = new GameObject("Box").transform;
            body.SetParent(Hull, false);
            Slab(body, new Vector3(R * 0.95f, R * 0.36f, 2.6f), Vector3.zero, Paint);
            Slab(body, new Vector3(R * 1.02f, R * 0.1f, 2.8f), new Vector3(0f, -R * 0.16f, 0f), Steel);
            for (int i = 0; i < 6; i++) Slab(body, new Vector3(0.22f, R * 0.3f, 0.1f), new Vector3((i - 2.5f) * R * 0.15f, 0.1f, -1.34f), new Color(0.09f, 0.09f, 0.1f), 28f);
            workLamp = Ball(body, R * 0.09f, new Vector3(0f, -R * 0.25f, -1.6f), LampLight, 3f);
            Band(body, R * 0.17f, R * 0.22f, 0.9f, Steel, 0f, -1.6f);
            cover = Drum(body, 8, R * 0.18f, 0.4f, Steel, -2.4f);        // over the winch, till the hopper goes
            for (int i = 0; i < 6; i++)
            {
                thighs[i] = Leg(body, R * 0.62f, 0.62f, Paint);
                shins[i] = Leg(thighs[i], R * 0.98f, 0.42f, Steel);
                shins[i].localPosition = new Vector3(R * 0.62f, 0f, 0f);
                Ball(shins[i], 0.42f, Vector3.zero, LampLight, 1.2f);
            }
            beam = Slab(NewNode("Carried").transform, new Vector3(0.7f, R * 1.7f, 0.7f), new Vector3(0f, 0f, -2.8f), Paint, 0f, 1.2f);

            // A weak point's own node is turned to face the centre: its +Y is inward, so the hopper is built downward.
            box = WeakPoint("Hopper", Side, 0.75f, 60, Hot, 0.5f, -0.4f);
            for (int s = -1; s <= 1; s += 2) Slab(box.T, new Vector3(0.35f, R * 0.44f, 2.2f), new Vector3(R * 0.3f * s, 0f, 0f), Steel, 9f * s);
            Slab(box.T, new Vector3(R * 0.56f, R * 0.4f, 0.3f), new Vector3(0f, 0f, 1f), Steel);
            for (int i = 0; i < 4; i++) Slab(box.T, new Vector3(0.42f, R * 0.7f, 0.42f), new Vector3((i - 1.5f) * R * 0.12f, -R * (0.12f + 0.05f * (i % 2)), 0.5f), i % 2 == 0 ? Paint : Steel, (i - 1.5f) * 5f);
            Lamp(box.T, MeshKit.Box(new Vector3(R * 0.46f, R * 0.3f, 0.5f)), new Vector3(0f, R * 0.03f, -0.3f));
            lid = new GameObject("Lid").transform;
            lid.SetParent(box.T, false);
            lid.localPosition = new Vector3(0f, R * 0.2f, -1f);
            Slab(lid, new Vector3(R * 0.58f, R * 0.4f, 0.25f), new Vector3(0f, -R * 0.2f, 0f), Steel);
            Slab(lid, new Vector3(R * 0.5f, 0.2f, 0.1f), new Vector3(0f, -R * 0.33f, -0.16f), Paint, 0f, 1.6f);

            Heart("Winch", 55, Hot, R * 0.16f, -1.7f);
            Guard(hopper = new Timed(1f), box, Core);
        }

        static Transform Leg(Transform on, float length, float width, Color color)
        {
            Transform t = new GameObject("Leg").transform;
            t.SetParent(on, false);
            Slab(t, new Vector3(length, width, width), new Vector3(length * 0.5f, 0f, 0f), color);
            Slab(t, new Vector3(length * 0.8f, 0.1f, 0.05f), new Vector3(length * 0.5f, 0f, -width * 0.5f), LampLight, 0f, 0.9f);
            return t;
        }

        protected override IEnumerator Round()
        {
            float slot = G.Player.Angle, side = slot + Side, step = Halved ? 0.7f : 0.85f, beat = RollGap + 0.55f;
            int caps = Halved ? 3 : 2;
            yield return FaceTo(slot, 1f);
            // Two girders a side cover all the ring but the two ends of the slot. You are standing in one already.
            float lifted = FightTime + step * 4f + beat * caps + 0.6f;
            foreach (float d in new[] { 0.9f, -0.9f, 0.64f, -0.64f })
            {
                yield return Reach(step, side);
                LayChord(d > 0f ? side : side + Mathf.PI, Mathf.Abs(d), Paint, 1.2f, lifted - FightTime - 1.2f);
            }
            for (int i = 0; i < caps; i++)
            {
                float end = Mathf.Cos(Tunnel.Delta(slot, G.Player.Angle)) > 0f ? slot : slot + Mathf.PI;
                yield return FaceTo(end, 0.6f);
                yield return Reach(0.9f, end);
                // Off again in time to roll back before the next.
                LayChord(end, 0.9f, Hot, 1.3f, 1.5f);
                yield return Wait(beat - 1.5f);
            }
            // The job is done: it stocks up, and tosses the offcuts at you.
            yield return FaceTo(G.Player.Angle, 0.7f);
            hopper.Show(3.4f);
            for (int i = 0; i < (Halved ? 3 : 2); i++) { Hurl(G.Player.Angle, Paint, 0.9f, 11f); yield return Wait(1f); }
            yield return Wait(Halved ? 0.4f : 1.2f);
        }

        /// <summary>Walk round on its six feet until its back, and the hopper, is over this angle.</summary>
        IEnumerator FaceTo(float angle, float seconds)
        {
            float from = Spin, turn = Tunnel.Delta(Spin, angle - Side);
            pace = Mathf.Abs(turn) > 0.1f ? 1f : 0.3f;
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / seconds;
                Spin = Tunnel.Wrap(from + turn * Tunnel.EaseInOut(t));
                yield return null;
            }
            pace = 0f;
        }

        /// <summary>The hopper swings open, a beam comes out and is swung round the way it will lie.</summary>
        IEnumerator Reach(float seconds, float lie)
        {
            hopper.Show(seconds + 0.35f);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / seconds;
                carry = t;
                beamTurn = Mathf.LerpAngle(Spin * Mathf.Rad2Deg + 90f, lie * Mathf.Rad2Deg, Tunnel.EaseInOut(t));
                yield return null;
            }
            carry = 0f;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.7f);
        }

        protected override void OnPartDestroyed(Part p) { CoreOpen = true; cover.gameObject.SetActive(false); Effects.I.Debris(PartPos(p), Paint, 14, 1.6f); }     // the winch is bare now
        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Flick, 0.5f, 0.5f); }
        protected override void OnHalved() => workLamp.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Look.Danger, 3.4f);

        protected override void Pose(float dt)
        {
            walk += dt * (pace > 0f ? 13f * pace : 1.6f);
            float lift = pace > 0f ? 13f : 2f;
            for (int i = 0; i < 6; i++)
            {
                int pair = i % 3;
                bool right = i < 3;
                float s = Mathf.Sin(walk + i * Mathf.PI), up = 38f - pair * 26f + s * lift;      // knees up, feet down on the span
                thighs[i].localPosition = new Vector3(R * (right ? 0.42f : -0.42f), 0f, 0.9f - pair * 0.9f);
                thighs[i].localRotation = Quaternion.Euler(0f, 0f, right ? up : 180f - up);
                shins[i].localRotation = Quaternion.Euler(0f, 0f, right ? -98f - s * lift : 98f + s * lift);
            }
            body.localPosition = new Vector3(0f, Mathf.Sin(walk * 2f) * (pace > 0f ? 0.18f : 0.07f), 0f);
            open = Mathf.MoveTowards(open, State == St.Fight && hopper.Open(box) ? 1f : 0f, dt * 5f);
            lid.localRotation = Quaternion.Euler(118f * open, 0f, 0f);
            beam.gameObject.SetActive(carry > 0.05f);
            beam.localPosition = new Vector3(0f, 0f, Mathf.Lerp(-0.6f, -4.5f, carry));
            beam.localRotation = Quaternion.Euler(0f, 0f, beamTurn);
        }

        /// <summary>It steps back to admire the job, puts a leg on nothing, and goes down with its bridge.</summary>
        protected override IEnumerator Die()
        {
            pace = 0.6f;
            yield return Glide(1.3f, BodyAngle, 0f, Z + 7f);
            pace = 0f;
            yield return Wait(0.45f);       // it is a good bridge
            AudioHub.I.Play(Sfx.Hit, 1f, 0.4f);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 16f) * 7f * t - 5f * t);
                pace = 1.6f;
                yield return null;
            }
            yield return FallAway(2.4f);
        }
    }

    /// <summary>
    /// Stage 8: a canal engine behind one huge V-shaped blade. The blade opens out to fill the whole ring but for one
    /// worn notch and it comes straight through; the notch is somewhere new each pass. While the fire is up it glows
    /// behind the notch, and only a shot from in line with the notch gets in.
    /// </summary>
    public sealed class Plough : KitBoss
    {
        static readonly Color Yellow = new Color(1f, 0.68f, 0.08f), Black = new Color(0.09f, 0.085f, 0.09f), Iron = new Color(0.46f, 0.36f, 0.34f), Fire = new Color(1f, 0.3f, 0.04f), Worn = new Color(1f, 0.88f, 0.54f);
        const int Panels = 20;
        const float NotchHalf = 0.4f, Blade = 10.6f, Folded = 0.6f;

        /// <summary>Lit while the fire is up; it feels only what comes in through the notch.</summary>
        sealed class ThroughNotch : Lock
        {
            public bool Hot;
            public override bool Open(Part p) => Hot;
            public override bool Accepts(Part p, float angle, KitBoss boss) => Hot && Mathf.Abs(Tunnel.Delta(boss is Plough b ? b.Spin : 0f, angle)) < NotchHalf;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Hot && boss is Plough b ? b.Spin : float.NaN;
        }

        readonly Transform[] panels = new Transform[Panels];
        readonly float[] panelAt = new float[Panels];
        Transform blade, engine;
        ThroughNotch fire;
        float spread = Folded, wide = Folded, level, smoke;     // level: seconds until the blade is level with the ring

        protected override float Uptime => 0.2f;
        protected override float BodyDepth => 1.9f;

        protected override void Build()
        {
            Body.Radius = R * 0.95f;
            blade = new GameObject("Blade").transform;
            blade.SetParent(Hull, false);
            float arc = (Tunnel.TwoPi - NotchHalf * 2f) / Panels;
            for (int i = 0; i < Panels; i++)
            {
                float from = NotchHalf + i * arc;
                panelAt[i] = from + arc * 0.5f;
                panels[i] = MeshKit.Child(blade, "Panel", Panel(from, arc, 0f, 0.9f, 1f, 0.55f), Look.Lit(i % 2 == 0 ? Yellow : Yellow * 0.86f, 0.05f), Vector3.zero, Vector3.zero).transform;
                MeshKit.Child(panels[i], "Lip", Panel(from, arc, 0.965f, 0f, 1f, 0.7f), Look.Glow(Worn, 0.9f), new Vector3(0f, 0f, -0.1f), Vector3.zero);
            }
            // The notch: bright worn edges and broken teeth.
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(panels[s > 0 ? 0 : Panels - 1], "Worn", Panel(s > 0 ? NotchHalf : -NotchHalf - 0.03f, 0.03f, 0f, 0.9f, 1f, 0.8f), Look.Glow(Worn, 2.4f), new Vector3(0f, 0f, -0.12f), Vector3.zero);
                for (int k = 0; k < 4; k++)
                {
                    float r = 3.4f + k * 1.9f, a = s * (NotchHalf + 0.02f);
                    MeshKit.Child(panels[s > 0 ? 0 : Panels - 1], "Tooth", MeshKit.Pyramid(4, 0.3f, 0.45f), Look.Lit(Iron, 0.1f), new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Fold(Mathf.Cos(a) * r)), new Vector3(0f, 0f, a * Mathf.Rad2Deg + (s > 0 ? 180f : 0f)));
                }
            }
            for (int s = -1; s <= 1; s += 2)
                for (int k = -2; k <= 2; k++) Stripe(s, k * 4.6f);
            Slab(blade, new Vector3(1f, Blade * 2.04f, 1f), new Vector3(0f, 0f, Fold(0f) + 0.1f), Iron).localRotation = Quaternion.Euler(0f, 45f, 0f);      // the cutting edge
            MeshKit.Child(blade, "Boss", MeshKit.Ico(1.5f, 1), Look.Lit(Iron, 0.05f), new Vector3(0f, 0f, Fold(0f) + 0.5f), Vector3.zero);

            engine = NewNode("Engine");
            Drum(engine, 12, R * 0.5f, 4f, Iron, 4.5f);
            for (int i = 0; i < 3; i++) Band(engine, R * 0.5f, R * 0.54f, 0.4f, Yellow, 0.7f, 3f + i * 1.4f);
            for (int s = -1; s <= 1; s++)
            {
                float top = s == 0 ? R * 1.75f : R * 1.5f;
                Slab(engine, new Vector3(1.3f, top, 1.3f), new Vector3(s * 2.8f, top * 0.5f, 3.6f), Iron);
                Slab(engine, new Vector3(2f, 0.8f, 2f), new Vector3(s * 2.8f, top, 3.6f), Yellow);
                Slab(engine, new Vector3(1.2f, 0.2f, 1.2f), new Vector3(s * 2.8f, top + 0.45f, 3.6f), Fire, 0f, 2.4f);
            }
            for (int s = -1; s <= 1; s += 2) Drum(engine, 10, R * 0.42f, 1f, Black, 4f).localPosition += new Vector3(s * R * 0.75f, -R * 0.62f, 0f);

            Heart("Boiler", 100, Fire, 1.2f, 1.4f);
            Lamp(Core.T, MeshKit.Arc(1.2f, R * 1.02f, -NotchHalf - 0.1f, NotchHalf * 2f + 0.2f, 8, 0.6f), Vector3.zero);     // the fire that shows through the notch
            Guard(fire = new ThroughNotch(), Core);
        }

        /// <summary>The V: how far back the blade is at this distance from its middle line.</summary>
        static float Fold(float x) => -2.6f + Mathf.Abs(x) * 0.5f;
        /// <summary>How far it reaches at this angle: a square blade, its corners cut.</summary>
        static float Edge(float a) => Mathf.Min(Blade / Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))), Blade * 1.25f);

        /// <summary>A slice of the blade: from part of the way out (plus a hub) to another part, 1 being its edge.</summary>
        static Mesh Panel(float from, float sweep, float inner, float hub, float outer, float thick)
        {
            var k = new MeshKit();
            Vector3 P(float a, float r, float back) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Fold(Mathf.Cos(a) * r) + back);
            float to = from + sweep, mid = from + sweep * 0.5f, i0 = Edge(from) * inner + hub, i1 = Edge(to) * inner + hub, o0 = Edge(from) * outer, o1 = Edge(to) * outer;
            Vector3 a0 = P(from, i0, 0f), b0 = P(from, o0, 0f), c0 = P(to, o1, 0f), d0 = P(to, i1, 0f);
            Vector3 a1 = P(from, i0, thick), b1 = P(from, o0, thick), c1 = P(to, o1, thick), d1 = P(to, i1, thick);
            Vector3 outward = new Vector3(Mathf.Cos(mid), Mathf.Sin(mid), 0f), along = new Vector3(-outward.y, outward.x, 0f);
            k.Quad(a0, b0, c0, d0, Vector3.back);
            k.Quad(a1, b1, c1, d1, Vector3.forward);
            k.Quad(b0, c0, c1, b1, outward);
            k.Quad(a0, d0, d1, a1, -outward);
            k.Quad(a0, b0, b1, a1, -along);
            k.Quad(d0, c0, c1, d1, along);
            return k.Build("panel");
        }

        /// <summary>One black hazard stripe up a wing of the V, in pieces so it folds with the panels, and never across the notch.</summary>
        void Stripe(int wing, float up)
        {
            const float Step = 0.9f;
            for (float x = 0.8f; x < Blade - 0.6f; x += Step)
            {
                float y = up + x * 0.8f + (up < 0f ? -2f : 0f), a = Mathf.Atan2(y, wing * x), r = new Vector2(x, y).magnitude;
                if (r > Edge(a) * 0.93f || (wing > 0 && Mathf.Abs(a) < NotchHalf + 0.12f)) continue;
                int i = Mathf.Clamp(Mathf.FloorToInt((Mathf.Repeat(a, Tunnel.TwoPi) - NotchHalf) / (Tunnel.TwoPi - NotchHalf * 2f) * Panels), 0, Panels - 1);
                Transform t = Slab(panels[i], new Vector3(Step * 1.5f, 1.15f, 0.12f), new Vector3(wing * x, y, Fold(x) - 0.03f), Black);
                t.localRotation = Quaternion.LookRotation(new Vector3(-0.5f * wing, 0f, 1f), Vector3.up) * Quaternion.Euler(0f, 0f, 35f * wing);
            }
        }

        protected override IEnumerator Round()
        {
            // The first pass of each set is a cold one, quick and with nothing to shoot; then it stokes up.
            yield return Pass(false);
            for (int i = 0; i < 2; i++)
            {
                for (int k = 0; k < (Halved ? 3 : 2); k++) { Hurl(G.Player.Angle, new Color(0.55f, 0.3f, 0.2f), 1f, 12f); yield return Wait(0.45f); }
                yield return Pass(true);
            }
        }

        IEnumerator Pass(bool hot)
        {
            // Roll the blade over until the notch is well away from the ship.
            float from = Spin, turn = Tunnel.Delta(Spin, G.Player.Angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(1.3f, 2.6f));
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.4f);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / 0.8f;
                Spin = Tunnel.Wrap(from + turn * Tunnel.EaseInOut(t));
                yield return null;
            }
            float warn = hot ? 1.3f : 1f, run = hot ? 2.1f : 1.35f;
            fire.Hot = hot;
            wide = 1f;
            level = warn + run;
            if (Halved) SpinSpeed = Random.value < 0.5f ? -0.55f : 0.55f;      // now the notch wanders as it comes
            StartCoroutine(AfterPass(level, run * 0.5f));
            yield return Charge(Spin, 0f, warn, run);
        }

        IEnumerator AfterPass(float until, float gone)
        {
            yield return Wait(until + 0.15f);
            SpinSpeed = 0f;
            fire.Hot = false;
            yield return Wait(gone);        // behind the camera by now: fold the blade for the way back
            wide = spread = Folded;
        }

        /// <summary>Solid from the middle to past the ring, but for the notch: where it will be when it gets here.</summary>
        protected internal override bool Touches(Vector2 at, float hull)
        {
            float r = at.magnitude;
            if (r > Blade + hull) return false;
            float notch = Spin + SpinSpeed * Mathf.Max(0f, level);
            return Mathf.Abs(Tunnel.Delta(notch, Mathf.Atan2(at.y, at.x))) > NotchHalf - Mathf.Atan(hull / Mathf.Max(0.1f, r));
        }

        protected override void Pose(float dt)
        {
            level -= dt;
            CoreOpen = fire.Hot;
            spread = Mathf.MoveTowards(spread, wide, dt * 0.6f);
            blade.localScale = new Vector3(spread, spread, 1f);
            Core.T.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            engine.localPosition = new Vector3(0f, Mathf.Sin(FightTime * 23f) * 0.05f, 0f);
            if ((smoke -= dt) > 0f || CurrentZ < 4f || State == St.Dying) return;
            smoke = 0.16f;
            float x = 2.8f * Random.Range(-1, 2);
            Effects.I.Burst(BodyPos + new Vector3(x, R * (x == 0f ? 1.85f : 1.6f), 3f), fire.Hot ? Fire : new Color(0.3f, 0.26f, 0.25f), 0.7f, 3, false);
        }

        protected override void OnHalved() { foreach (Transform p in panels) p.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Look.Danger, 1.8f); }

        /// <summary>The blade buckles and folds round its own boiler, and it ploughs itself into the ground.</summary>
        protected override IEnumerator Die()
        {
            wide = 0.8f;
            StartCoroutine(Glide(0.9f, -Mathf.PI * 0.5f, 0f, Z));
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                for (int i = 0; i < Panels; i++)
                {
                    float e = Tunnel.EaseInOut((t - 0.04f * ((i * 7) % Panels)) / 0.8f);      // not all at once: it crumples
                    Vector3 out_ = new Vector3(Mathf.Cos(panelAt[i]), Mathf.Sin(panelAt[i]), 0f);
                    panels[i].localRotation = Quaternion.AngleAxis(52f * e, Vector3.Cross(out_, Vector3.forward));
                }
                if (Random.value < 0.12f) { Effects.I.Sparks(CentrePos + (Vector3)(Random.insideUnitCircle * R), Worn, 5); AudioHub.I.Play(Sfx.Hit, 0.7f, Random.Range(0.35f, 0.6f)); Juice.I.Shake(0.2f); }
                yield return null;
            }
            float dig = 0f;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                BodyAngle = -Mathf.PI * 0.5f;
                BodyOut = 1.7f * t * t / 3.6f;
                transform.rotation = Quaternion.Euler(-38f * Tunnel.EaseOut(t), 0f, Mathf.Sin(t * 40f) * 2f);
                if ((dig -= Time.deltaTime) <= 0f)
                {
                    dig = 0.09f;
                    Vector3 at = CentrePos + new Vector3(Random.Range(-1f, 1f) * R * 0.7f, -R * 0.5f, -2f);
                    Effects.I.Debris(at, new Color(0.55f, 0.29f, 0.2f), 5, 1.5f);
                    Effects.I.Burst(at, Fire, 0.9f, 6, false);
                    Juice.I.Shake(0.15f);
                }
                yield return null;
            }
            Blast(6f);
        }
    }
}
