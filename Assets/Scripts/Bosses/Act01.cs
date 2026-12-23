using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of act 1, THE RIM, built on the kit (RSG-T115). docs/BOSS_KIT.md walks through the first of them.

    /// <summary>Welded parts for this act's machines and set pieces: many plates and beams in one mesh, in one colour.</summary>
    static class Forge
    {
        /// <summary>One mesh of its own on this node; glow above 0 makes it light instead of metal.</summary>
        public static Transform Weld(Transform on, string name, Color color, float glow, Action<Sculpt> cut)
        {
            var s = new Sculpt();
            cut(s);
            return MeshKit.Child(on, name, s.Done(name), glow > 0f ? Look.Glow(color, glow) : Skins.Of(Surface.Plate, color * 1.15f, 3f, 0.08f), Vector3.zero, Vector3.zero).transform;
        }

        public static Quaternion Turn(float degrees) => Quaternion.Euler(0f, 0f, degrees);
        public static Vector3 Polar(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        /// <summary>A round, many-sided bar from a to b.</summary>
        public static Sculpt Rod(this Sculpt s, Vector3 a, Vector3 b, float radius, int sides = 7, float end = -1f) => s.Tube(new[] { a, b }, new[] { radius, end < 0f ? radius : end }, sides);

        /// <summary>A square girder of four rails and zigzag bracing from a to b, wide across the view and deep along it.</summary>
        public static Sculpt Truss(this Sculpt s, Vector2 a, Vector2 b, float z, float wide, float deep, float thick, int bays)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x) * (wide * 0.5f);
            Vector3 P(float u, int side, int back) { Vector2 p = Vector2.Lerp(a, b, u) + n * side; return new Vector3(p.x, p.y, z + back * deep * 0.5f); }
            for (int e = -1; e <= 1; e += 2)
            {
                for (int k = -1; k <= 1; k += 2) s.Beam(P(0f, e, k), P(1f, e, k), thick);
                for (int i = 0; i < bays; i++) s.Beam(P(i / (float)bays, i % 2 == 0 ? e : -e, -1), P((i + 1f) / bays, i % 2 == 0 ? -e : e, -1), thick * 0.7f);
            }
            return s;
        }
    }

    /// <summary>
    /// Stage 2, BULKHEAD: a fortress door that turns on an armoured column, with four gun arms. They reach down the tunnel to
    /// the ring and ratchet round it in quarter turns, always clockwise, drawing back a little before each lock-strike. After a
    /// full turn they fold, the signal light on its cap goes green and the lock plates slide off the hub.
    /// </summary>
    public sealed class Turnstile : KitBoss
    {
        static readonly Color Steel = new Color(0.27f, 0.3f, 0.36f), Plate = new Color(0.2f, 0.22f, 0.27f), Dark = new Color(0.18f, 0.19f, 0.24f), Amber = new Color(1f, 0.4f, 0.08f), Go = new Color(0.05f, 0.9f, 0.2f);
        const float Quarter = Mathf.PI * 0.5f, Short = 5.2f, Long = 19.6f, Reached = 64f;

        readonly Transform[] arms = new Transform[4], rods = new Transform[4], tips = new Transform[4];
        readonly List<MeshRenderer> muzzles = new List<MeshRenderer>();
        readonly List<Transform> loose = new List<Transform>();
        Transform gear, left, right, stop, wounds;
        Timed plate;
        RatchetArms turning;
        float at = Quarter * 0.5f, slid;

        protected override float Uptime => 0.3f;

        protected override void Build()
        {
            float h = R * 0.98f;
            // The column: a spine between two buttressed feet, sheathed in overlapping plates.
            Forge.Weld(Hull, "Spine", Dark, 0f, s =>
            {
                s.Box(new Vector3(0f, 0f, 1.3f), new Vector3(3.6f, h * 2f, 1.8f));
                for (int e = -1; e <= 1; e += 2)
                {
                    for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * 4.1f, e * h, 1.2f), new Vector3(k * 1.5f, e * (h - 3.4f), 1.2f), 0.85f);
                    for (int k = -1; k <= 1; k++) s.Rod(new Vector3(k * 0.7f, e * h * 0.5f, 0.2f), new Vector3(k * 0.7f, e * h, 0.2f), 0.2f);
                }
            });
            Forge.Weld(Hull, "Feet", Steel, 0f, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(0f, e * h, 0.8f), new Vector3(8.6f, 0.8f, 3.2f)).Box(new Vector3(0f, e * (h - 0.65f), 0.5f), new Vector3(5.6f, 0.6f, 2.8f));
                    for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * 4f, e * (h - 0.5f), 0.4f), new Vector3(1.3f, 1.3f, 2.4f), Forge.Turn(k * e * 22f));
                }
                for (int k = -1; k <= 1; k += 2) s.Beam(new Vector3(k * 1.5f, h, 0.4f), new Vector3(k * 1f, h + 2.1f, 0.4f), 0.34f);
                s.Box(new Vector3(0f, h + 2.1f, 0.7f), new Vector3(3f, 0.45f, 2.2f)).Box(new Vector3(0f, h + 1f, 2.6f), new Vector3(2.4f, 1.9f, 0.4f));
            });
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                {
                    int up = i < 2 ? -1 : 1;
                    float y = up * (h - 1.5f - (i % 2) * 1.35f);
                    Transform p = Forge.Weld(Hull, "Plating", (i + (s > 0 ? 1 : 0)) % 2 == 0 ? Steel : Plate, 0f, c => c.Box(new Vector3(0f, 0f, 0f), new Vector3(1.5f, 1.7f, 1.3f), Quaternion.Euler(0f, s * 24f, s * up * 12f)).Box(new Vector3(s * 0.35f, 0f, -0.75f), new Vector3(0.7f, 1.1f, 0.3f), Quaternion.Euler(0f, s * 24f, s * up * 12f)));
                    p.localPosition = new Vector3(s * 1.75f, y, 0.15f);
                    if ((i + (s > 0 ? 1 : 0)) % 2 == 1) loose.Add(p);
                }
            // What shows where the plates have gone.
            wounds = NewNode("Wounds");
            Forge.Weld(wounds, "Fire", Look.Danger, 1.9f, c =>
            {
                foreach (Transform p in loose) { Vector3 o = p.localPosition; for (int k = 0; k < 3; k++) c.Box(o + new Vector3(-Mathf.Sign(o.x) * 0.3f, (k - 1) * 0.42f, 0f), new Vector3(0.8f, 0.09f, 0.3f), Forge.Turn(k * 23f - 20f)); }
            });
            wounds.gameObject.SetActive(false);
            stop = Forge.Weld(Hull, "Stop Light", new Color(1f, 0.12f, 0.08f), 2.2f, c => c.Box(new Vector3(0f, h + 2.55f, 0.2f), new Vector3(1.7f, 0.3f, 0.5f)));

            // The door itself: eight armour wedges round a hub, turning with the arms.
            gear = NewNode("Door");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + 0.05f;
                MeshKit.Child(gear, "Wedge", MeshKit.Arc(R * 0.3f, R * (i % 2 == 0 ? 0.56f : 0.62f), a, Mathf.PI / 4f - 0.1f, 3, 0.8f), Look.Lit(i % 2 == 0 ? Steel : Plate, 0.07f), new Vector3(0f, 0f, -0.1f), Vector3.zero);
                MeshKit.Child(gear, "Rib", MeshKit.Arc(R * 0.4f, R * 0.5f, a + 0.1f, Mathf.PI / 4f - 0.3f, 3, 0.3f), Look.Lit(Dark, 0.05f), new Vector3(0f, 0f, -0.55f), Vector3.zero);
            }
            Drum(gear, 16, R * 0.33f, 1f, Plate, -0.5f);
            Band(gear, R * 0.27f, R * 0.29f, 0.2f, Amber, 1.5f, -1.05f);
            Forge.Weld(gear, "Lugs", Steel, 0f, s => { for (int i = 0; i < 16; i++) s.Box(Forge.Polar((i + 0.5f) * Mathf.PI / 8f, R * 0.32f, -1f), new Vector3(0.5f, 0.34f, 0.4f), Forge.Turn((i + 0.5f) * 22.5f)); });
            for (int i = 0; i < 4; i++)
            {
                Transform arm = arms[i] = new GameObject("Arm").transform;
                arm.SetParent(gear, false);
                float from = R * 0.3f;
                Forge.Weld(arm, "Housing", Plate, 0f, s =>
                {
                    s.Box(new Vector3(from + 1.5f, 0f, -0.15f), new Vector3(3f, 1.5f, 1.2f)).Box(new Vector3(from + 3.9f, 0f, -0.1f), new Vector3(2.6f, 1.05f, 0.95f));
                });
                Forge.Weld(arm, "Armour", Steel, 0f, s =>
                {
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(from + 1.6f, e * 0.72f, -0.3f), new Vector3(2.5f, 0.34f, 1.4f), Forge.Turn(-e * 5f)).Box(new Vector3(from + 4f, e * 0.5f, -0.3f), new Vector3(1.9f, 0.26f, 1.15f), Forge.Turn(-e * 3f));
                    s.Box(new Vector3(from + 2.95f, 0f, -0.45f), new Vector3(0.4f, 1.7f, 0.9f));
                });
                Forge.Weld(arm, "Feed Lights", Amber, 1.6f, s => { for (int k = 0; k < 3; k++) s.Box(new Vector3(from + 0.9f + k * 0.55f, 0f, -0.78f), new Vector3(0.28f, 0.12f, 0.06f), Forge.Turn(35f)); });
                rods[i] = Forge.Weld(arm, "Barrels", new Color(0.5f, 0.56f, 0.66f), 0f, s =>
                {
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(0f, e * 0.27f, 0f), new Vector3(1f, 0.26f, 0.45f));
                    s.Box(new Vector3(0f, 0f, 0.12f), new Vector3(1f, 0.3f, 0.25f));
                });
                // The breaching head: this and the barrels are what the ring meets.
                tips[i] = new GameObject("Head").transform;
                tips[i].SetParent(arm, false);
                Forge.Weld(tips[i], "Block", Steel, 0f, s =>
                {
                    s.Box(new Vector3(-0.1f, 0f, 0f), new Vector3(1.5f, 0.98f, 0.9f));
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(0.55f, e * 0.36f, -0.05f), new Vector3(1f, 0.36f, 0.75f), Forge.Turn(-e * 9f));
                });
                muzzles.Add(Forge.Weld(tips[i], "Hot Edge", Amber, 2f, s =>
                {
                    for (int e = -1; e <= 1; e += 2) s.Box(new Vector3(-0.1f, e * 0.5f, -0.44f), new Vector3(1.6f, 0.1f, 0.14f)).Box(new Vector3(0.75f, e * 0.32f, -0.44f), new Vector3(0.75f, 0.1f, 0.1f), Forge.Turn(-e * 9f));
                    s.Box(new Vector3(-0.6f, 0f, -0.46f), new Vector3(0.12f, 0.8f, 0.1f));
                }).GetComponent<MeshRenderer>());
            }

            Heart("Lock", 100, Go, R * 0.17f, -1.5f);
            Lamp(Core.T, MeshKit.Prism(6, 0.8f, 0.7f), new Vector3(0f, h + 1f, 1.5f));       // the signal light
            left = LockPlate(-1f);
            right = LockPlate(1f);
            Guard(plate = new Timed(4f), Core);
        }

        /// <summary>Half of the armour over the lock, with teeth that mesh with the other half's.</summary>
        Transform LockPlate(float s)
        {
            Transform t = new GameObject("Lock Plate").transform;
            t.SetParent(Hull, false);
            Forge.Weld(t, "Plate", Steel, 0f, c =>
            {
                c.Box(Vector3.zero, new Vector3(R * 0.21f, R * 0.44f, 0.4f)).Box(new Vector3(s * R * 0.06f, 0f, -0.25f), new Vector3(R * 0.1f, R * 0.3f, 0.3f));
                for (int k = 0; k < 3; k++) c.Box(new Vector3(-s * R * 0.09f, (k - 1 + (s > 0f ? 0.25f : -0.25f)) * R * 0.14f, -0.22f), new Vector3(R * 0.07f, R * 0.06f, 0.2f));
            });
            Forge.Weld(t, "Seam", Amber, 1.6f, c => c.Box(new Vector3(-s * R * 0.1f, 0f, -0.2f), new Vector3(0.07f, R * 0.42f, 0.06f)));
            return t;
        }

        protected override IEnumerator Round()
        {
            // Halved, the clicks come in pairs: half way round without stopping.
            float[] clicks = Halved ? new[] { 0.95f, 1.5f, 3.05f, 3.6f } : new[] { 0.95f, 2.4f, 3.85f, 5.3f };
            Warn();
            turning = RatchetArms.Create(G.HazardRoot, at, clicks, 1.3f, Amber);
            G.AddHazard(turning);
            yield return Until(turning);
            at = turning.First;     // a full turn brings them back where they were
            turning = null;
            plate.Show(4.2f);
            yield return Wait(0.7f);
            // The guns fire while it reloads.
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                yield return AimedBurst(() => CentrePos + new Vector3(0f, -R * 0.6f, -1f), Halved ? 4 : 3, 0.14f, 15f);
                yield return Wait(0.55f);
            }
            yield return Wait(Halved ? 1f : 1.8f);
        }

        protected override void OnLit(Part p, bool open) => AudioHub.I.Play(open ? Sfx.PowerUp : Sfx.Hit, 0.5f, open ? 0.7f : 0.5f);
        protected override void OnHalved()
        {
            foreach (MeshRenderer m in muzzles) m.sharedMaterial = Look.Glow(Look.Danger, 2f);
            foreach (Transform p in loose) { Effects.I.Debris(p.position, Steel, 5, 1.3f); p.gameObject.SetActive(false); }
            wounds.gameObject.SetActive(true);
        }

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

        /// <summary>The arms spin freely, faster and faster, and tear loose one by one; the column stands a moment, bare.</summary>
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
                        Effects.I.Burst(CentrePos, Amber, 1.8f, 14);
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
    /// The door's gun arms on the ring: solid, a quarter turn apart, stepping clockwise on each click. They cock back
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
        /// <summary>0 folded at the column, 1 down on the ring.</summary>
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
    /// Stage 4, SPANLAYER: a six-legged construction machine. It walls off the ring with girders, chord after chord, until all that is left
    /// is a slot from one side of the tunnel to the other; then it lays one across your end of the slot, and only a
    /// roll gets you to the other. Its hopper swings open each time it reaches for a beam; under it is the heart.
    /// </summary>
    public sealed class Spanlayer : KitBoss
    {
        static readonly Color Steel = new Color(0.66f, 0.68f, 0.74f), Plate = new Color(0.6f, 0.42f, 0.17f), Dark = new Color(0.2f, 0.2f, 0.25f), Beam = new Color(0.85f, 0.5f, 0.14f), Work = new Color(0.7f, 0.86f, 1f), Hot = new Color(1f, 0.16f, 0.06f);
        const float Side = Mathf.PI * 0.5f;

        readonly Transform[] thighs = new Transform[6], shins = new Transform[6];
        readonly List<Transform> loose = new List<Transform>();
        Transform lid, beam, workLamp, body, cover, wounds;
        Timed hopper;
        Part box;
        float walk, open, carry, beamTurn, pace;

        protected override float Uptime => 0.4f;

        protected override void Build()
        {
            Body.Radius = R * 0.55f;
            // The last span it laid, which it stands on, torn off at both ends.
            Forge.Weld(Hull, "Span", Plate, 0f, s =>
            {
                s.Truss(new Vector2(-R * 1.3f, -R * 1.02f), new Vector2(R * 1.3f, -R * 1.02f), 0.9f, 1.3f, 1.8f, 0.3f, 12);
                for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 3; i++) s.Beam(new Vector3(k * R * 1.28f, -R * (0.94f + 0.08f * i), 0.4f), new Vector3(k * R * (1.42f + 0.05f * i), -R * (0.9f + 0.17f * i), 0.2f), 0.18f);
            });
            Forge.Weld(Hull, "Fresh Welds", Hot, 1.5f, s => { for (int i = 0; i < 5; i++) s.Box(new Vector3((i - 2) * R * 0.44f, -R * 0.925f, -0.16f), new Vector3(0.5f, 0.07f, 0.08f)); });
            body = new GameObject("Carapace").transform;
            body.SetParent(Hull, false);
            Forge.Weld(body, "Frame", Dark, 0f, s =>
            {
                s.Box(new Vector3(0f, 0f, 0.2f), new Vector3(R * 1.02f, R * 0.26f, 2.4f)).Box(new Vector3(0f, -R * 0.17f, 0f), new Vector3(R * 0.66f, R * 0.16f, 2.2f));
                for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 3; i++) s.Rod(new Vector3(k * R * 0.2f, R * (0.05f - 0.07f * i), -1.2f), new Vector3(k * R * 0.5f, R * (0.1f - 0.09f * i), -0.9f), 0.13f);
            });
            // A low carapace, each plate lapping the next, swept back to a point at either side.
            for (int k = -1; k <= 1; k += 2)
                for (int i = 0; i < 3; i++)
                {
                    Transform p = Forge.Weld(body, "Plating", i % 2 == 0 ? Steel : Plate, 0f, s => s.Box(Vector3.zero, new Vector3(R * 0.25f, R * (0.36f - 0.07f * i), 0.5f), Quaternion.Euler(8f, k * (14f + 12f * i), -k * (5f + 8f * i))));
                    p.localPosition = new Vector3(k * R * (0.27f + 0.17f * i), R * (0.05f - 0.03f * i), -1.35f + 0.3f * i);
                    if (i == 1) loose.Add(p);
                }
            Forge.Weld(body, "Brow", Steel, 0f, s => s.Box(new Vector3(0f, R * 0.18f, -1.3f), new Vector3(R * 0.42f, R * 0.12f, 0.8f), Quaternion.Euler(25f, 0f, 0f)).Box(new Vector3(0f, -R * 0.33f, -1.1f), new Vector3(R * 0.4f, R * 0.08f, 0.9f), Quaternion.Euler(-20f, 0f, 0f)));
            wounds = Forge.Weld(body, "Wounds", Look.Danger, 1.8f, s => { for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 4; i++) s.Box(new Vector3(k * R * (0.36f + 0.05f * i), R * (0.07f - 0.05f * (i % 3)), -1.02f), new Vector3(R * 0.09f, 0.08f, 0.1f), Forge.Turn(i * 47f)); });
            wounds.gameObject.SetActive(false);
            workLamp = Forge.Weld(body, "Work Light", Work, 2.6f, s => s.Box(new Vector3(0f, -R * 0.25f, -1.5f), new Vector3(R * 0.34f, R * 0.07f, 0.3f)));
            Band(body, R * 0.17f, R * 0.22f, 0.9f, Steel, 0f, -1.6f);
            cover = Drum(body, 8, R * 0.18f, 0.4f, Plate, -2.4f);        // over the core, till the hopper goes
            Forge.Weld(cover, "Bolts", Dark, 0f, s => { s.Box(new Vector3(0f, 0f, -0.25f), new Vector3(R * 0.3f, R * 0.05f, 0.2f)).Box(new Vector3(0f, 0f, -0.25f), new Vector3(R * 0.05f, R * 0.3f, 0.2f)); });
            for (int i = 0; i < 6; i++)
            {
                thighs[i] = Leg(body, R * 0.62f, 1.05f, false);
                shins[i] = Leg(thighs[i], R * 0.98f, 0.8f, true);
                shins[i].localPosition = new Vector3(R * 0.62f, 0f, 0f);
            }
            beam = new GameObject("Beam").transform;
            beam.SetParent(NewNode("Carried").transform, false);
            Forge.Weld(beam, "Girder", Steel, 0f, s => s.Truss(new Vector2(0f, -R * 0.85f), new Vector2(0f, R * 0.85f), 0f, 0.7f, 0.6f, 0.18f, 9));
            Forge.Weld(beam, "Hot Edge", Beam, 1.6f, s => { for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * 0.4f, 0f, -0.35f), new Vector3(0.08f, R * 1.7f, 0.08f)); });

            // A weak point's own node is turned to face the centre: its +Y is inward, so the hopper is built downward.
            box = WeakPoint("Hopper", Side, 0.75f, 60, Hot, 0.5f, -0.4f);
            for (int s = -1; s <= 1; s += 2) Slab(box.T, new Vector3(0.35f, R * 0.44f, 2.2f), new Vector3(R * 0.3f * s, 0f, 0f), Steel, 9f * s);
            Slab(box.T, new Vector3(R * 0.56f, R * 0.4f, 0.3f), new Vector3(0f, 0f, 1f), Plate);
            Forge.Weld(box.T, "Stock", Steel, 0f, s => { for (int i = 0; i < 4; i++) { Vector2 at = new Vector2((i - 1.5f) * R * 0.13f, R * 0.2f), to = at + new Vector2((i - 1.5f) * 0.4f, -R * (0.62f + 0.07f * (i % 2))); s.Truss(at, to, 0.5f, 0.5f, 0.4f, 0.13f, 6); } });
            Lamp(box.T, MeshKit.Box(new Vector3(R * 0.46f, R * 0.3f, 0.5f)), new Vector3(0f, R * 0.03f, -0.3f));
            Forge.Weld(box.T, "Grate", Dark, 0f, s =>
            {
                for (int i = 0; i < 5; i++) s.Box(new Vector3((i - 2f) * R * 0.1f, R * 0.03f, -0.62f), new Vector3(0.2f, R * 0.32f, 0.16f));
                for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(0f, R * (0.03f + 0.16f * k), -0.6f), new Vector3(R * 0.52f, 0.3f, 0.3f));
            });
            lid = new GameObject("Lid").transform;
            lid.SetParent(box.T, false);
            lid.localPosition = new Vector3(0f, R * 0.2f, -1f);
            Forge.Weld(lid, "Hatch", Plate, 0f, s =>
            {
                s.Box(new Vector3(0f, -R * 0.2f, 0f), new Vector3(R * 0.58f, R * 0.4f, 0.25f));
                for (int i = 0; i < 3; i++) s.Box(new Vector3(0f, -R * (0.08f + 0.11f * i), -0.2f), new Vector3(R * (0.52f - 0.06f * i), R * 0.05f, 0.2f));
            });
            Forge.Weld(lid, "Hot Edge", Beam, 1.5f, s => { for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * R * 0.2f, -R * 0.36f, -0.16f), new Vector3(R * 0.1f, 0.13f, 0.1f), Forge.Turn(35f)); });

            Heart("Power Core", 55, Hot, R * 0.16f, -1.7f);
            Guard(hopper = new Timed(1f), box, Core);
        }

        /// <summary>One joint of a leg: a girder with an armoured sleeve and a ram beside it; a shin ends in a spike.</summary>
        static Transform Leg(Transform on, float length, float width, bool shin)
        {
            Transform t = new GameObject("Leg").transform;
            t.SetParent(on, false);
            Forge.Weld(t, "Girder", Dark, 0f, s =>
            {
                s.Truss(Vector2.zero, new Vector2(length * (shin ? 0.86f : 1f), 0f), 0f, width * 0.8f, width * 0.7f, width * 0.24f, 5);
                s.Rod(new Vector3(length * 0.1f, width * 0.6f, 0f), new Vector3(length * 0.7f, width * 0.35f, 0f), width * 0.13f, 6);
            });
            Forge.Weld(t, "Sleeve", shin ? Plate : Steel, 0f, s =>
            {
                s.Box(new Vector3(length * (shin ? 0.3f : 0.55f), 0f, -width * 0.25f), new Vector3(length * 0.46f, width, width * 0.7f), Forge.Turn(shin ? -3f : 3f));
                s.Rod(new Vector3(0f, 0f, -width * 0.7f), new Vector3(0f, 0f, width * 0.6f), width * 0.72f, 8);
                if (shin) s.Rod(new Vector3(length * 0.8f, 0f, 0f), new Vector3(length * 1.02f, 0f, 0f), width * 0.55f, 5, 0f);
            });
            Forge.Weld(t, "Joint Light", Work, 1.3f, s => s.Box(new Vector3(0f, 0f, -width * 0.75f), new Vector3(width * 0.5f, width * 0.12f, 0.06f)));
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
                LayChord(d > 0f ? side : side + Mathf.PI, Mathf.Abs(d), Beam, 1.2f, lifted - FightTime - 1.2f);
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
            // The wall is up: it reloads, and throws the wreckage at you.
            yield return FaceTo(G.Player.Angle, 0.7f);
            hopper.Show(3.4f);
            for (int i = 0; i < (Halved ? 3 : 2); i++) { Hurl(G.Player.Angle, Beam, 0.9f, 11f); yield return Wait(1f); }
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

        protected override void OnPartDestroyed(Part p) { CoreOpen = true; cover.gameObject.SetActive(false); Effects.I.Debris(PartPos(p), Beam, 14, 1.6f); }     // the core is bare now
        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Flick, 0.5f, 0.5f); }
        protected override void OnHalved()
        {
            workLamp.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Look.Danger, 2.6f);
            foreach (Transform p in loose) { Effects.I.Debris(p.position, Steel, 6, 1.4f); p.gameObject.SetActive(false); }
            wounds.gameObject.SetActive(true);
        }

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

        /// <summary>It steps back off the span, loses its footing, and goes down with its bridge.</summary>
        protected override IEnumerator Die()
        {
            pace = 0.6f;
            yield return Glide(1.3f, BodyAngle, 0f, Z + 7f);
            pace = 0f;
            yield return Wait(0.45f);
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
    /// Stage 8, THE PLOUGH: a lane-clearing engine behind one huge V-shaped blade. The blade opens out to fill the whole ring but for one
    /// worn notch and it comes straight through; the notch is somewhere new each pass. While the fire is up it glows
    /// behind the notch, and only a shot from in line with the notch gets in.
    /// </summary>
    public sealed class Plough : KitBoss
    {
        static readonly Color Plate = new Color(0.36f, 0.35f, 0.38f), Black = new Color(0.1f, 0.095f, 0.1f), Iron = new Color(0.27f, 0.24f, 0.25f), Scar = new Color(0.56f, 0.5f, 0.47f), Fire = new Color(1f, 0.3f, 0.04f), Worn = new Color(1f, 0.46f, 0.14f);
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
                panels[i] = MeshKit.Child(blade, "Panel", Panel(from, arc, 0f, 0.9f, 1f, 0.55f), Look.Lit(i % 2 == 0 ? Plate : Plate * 0.72f, 0.05f), Vector3.zero, Vector3.zero).transform;
                MeshKit.Child(panels[i], "Lip", Panel(from, arc, 0.965f, 0f, 1f, 0.7f), Look.Glow(Worn, 1.1f), new Vector3(0f, 0f, -0.1f), Vector3.zero);
                // An outer course of armour over each second panel, short of its edge, and never beside the notch.
                if (i > 0 && i < Panels - 1 && i % 2 == 1) MeshKit.Child(panels[i], "Armour", Panel(from + arc * 0.1f, arc * 0.8f, 0.56f, 0f, 0.86f, 0.4f), Look.Lit(Iron, 0.05f), new Vector3(0f, 0f, -0.3f), Vector3.zero);
            }
            // The notch: hot worn edges and broken teeth.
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
                for (int k = -2; k <= 2; k++) { Stripe(s, k * 4.6f, 1.15f, Black); Stripe(s, k * 4.6f + 1.9f, 0.24f, Scar); }
            Slab(blade, new Vector3(1f, Blade * 2.04f, 1f), new Vector3(0f, 0f, Fold(0f) + 0.1f), Iron).localRotation = Quaternion.Euler(0f, 45f, 0f);      // the cutting edge
            MeshKit.Child(blade, "Boss", MeshKit.Ico(1.5f, 1), Look.Lit(Iron, 0.05f), new Vector3(0f, 0f, Fold(0f) + 0.5f), Vector3.zero);

            engine = NewNode("Engine");
            Drum(engine, 12, R * 0.5f, 4f, Iron, 4.5f);
            for (int i = 0; i < 3; i++) Band(engine, R * 0.5f, R * 0.54f, 0.4f, Fire, 0.7f, 3f + i * 1.4f);
            for (int s = -1; s <= 1; s++)
            {
                float top = s == 0 ? R * 1.75f : R * 1.5f;
                Slab(engine, new Vector3(1.3f, top, 1.3f), new Vector3(s * 2.8f, top * 0.5f, 3.6f), Iron);
                Slab(engine, new Vector3(2f, 0.8f, 2f), new Vector3(s * 2.8f, top, 3.6f), Plate);
                Slab(engine, new Vector3(1.2f, 0.2f, 1.2f), new Vector3(s * 2.8f, top + 0.45f, 3.6f), Fire, 0f, 2.4f);
            }
            for (int s = -1; s <= 1; s += 2) Drum(engine, 10, R * 0.42f, 1f, Black, 4f).localPosition += new Vector3(s * R * 0.75f, -R * 0.62f, 0f);

            Heart("Furnace", 100, Fire, 1.2f, 1.4f);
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

        /// <summary>One course of black armour, or a bright score left by an impact, up a wing of the V, in pieces so it folds with the panels, and never across the notch.</summary>
        void Stripe(int wing, float up, float high, Color color)
        {
            const float Step = 0.9f;
            for (float x = 0.8f; x < Blade - 0.6f; x += Step)
            {
                float y = up + x * 0.8f + (up < 0f ? -2f : 0f), a = Mathf.Atan2(y, wing * x), r = new Vector2(x, y).magnitude;
                if (r > Edge(a) * 0.93f || (wing > 0 && Mathf.Abs(a) < NotchHalf + 0.12f)) continue;
                int i = Mathf.Clamp(Mathf.FloorToInt((Mathf.Repeat(a, Tunnel.TwoPi) - NotchHalf) / (Tunnel.TwoPi - NotchHalf * 2f) * Panels), 0, Panels - 1);
                Transform t = Slab(panels[i], new Vector3(Step * 1.5f, high, 0.12f), new Vector3(wing * x, y, Fold(x) - 0.03f), color);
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

        /// <summary>The blade buckles and folds round its own furnace, and it drives itself into the canyon wall.</summary>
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
