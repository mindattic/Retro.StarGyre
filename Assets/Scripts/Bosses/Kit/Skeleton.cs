using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The joints of a boss, and the weight in them (RSG-T196). A boss says each frame where its joints ought to be (Aim, Lean,
    /// Reach); the skeleton moves them there on springs, so they start late, run past and settle, and what hangs on them is
    /// dragged behind. It breathes when nothing else happens, jolts when it is hit, and stiffens, shudders and drops limbs as
    /// it is damaged. <see cref="KitBoss.Bones"/> makes one and ticks it after Pose.
    /// Bones and barrels run along their node's +z, as <see cref="Kitbash"/> parts do. Angles are degrees.
    /// </summary>
    public sealed class Skeleton
    {
        // ---------------------------------------------------------------- springs

        /// <summary>A value on a spring. Hz is how fast it answers (0.6 a crane, 2 an arm, 6 a latch); Damp under 1 lets it run past
        /// and settle (0.35 loose, 0.6 heavy metal, 1 never past).</summary>
        public struct Spring
        {
            public float At, Speed;
            public void Tick(float to, float hz, float damp, float dt)
            {
                float w = hz * Tunnel.TwoPi;
                for (int n = Mathf.Clamp(Mathf.CeilToInt(dt * Mathf.Max(60f, hz * 40f)), 1, 12), i = 0; i < n; i++)
                {
                    float h = dt / n;
                    Speed += (w * w * (to - At) - 2f * damp * w * Speed) * h;
                    At += Speed * h;
                }
            }
        }

        public struct Spring3
        {
            Spring x, y, z;
            public Vector3 At => new Vector3(x.At, y.At, z.At);
            public void Set(Vector3 v) { x = new Spring { At = v.x }; y = new Spring { At = v.y }; z = new Spring { At = v.z }; }
            public void Kick(Vector3 v) { x.Speed += v.x; y.Speed += v.y; z.Speed += v.z; }
            public void Tick(Vector3 to, float hz, float damp, float dt) { x.Tick(to.x, hz, damp, dt); y.Tick(to.y, hz, damp, dt); z.Tick(to.z, hz, damp, dt); }
        }

        // ---------------------------------------------------------------- timing

        /// <summary>
        /// One blow, told as an animator would: it draws back slowly the wrong way (Draw), goes in a fraction of the time (Blow, which
        /// runs past 1 and settles), holds, and comes back. Start it with Go, then pose from Mix each frame.
        /// </summary>
        public sealed class Beat
        {
            readonly float wind, hit, hold, back;
            float t = float.MaxValue;
            public Beat(float windUp, float strike, float held, float recover) { wind = windUp; hit = strike; hold = held; back = recover; }
            public void Go() => t = 0f;
            public void Tick(float dt) { if (t < float.MaxValue) t += dt; }
            public bool Busy => t < wind + hit + hold + back;
            /// <summary>True from the instant it lands until it starts back.</summary>
            public bool Landed => t >= wind + hit && t < wind + hit + hold;
            public float Draw => t >= wind + hit ? 0f : t < wind ? Tunnel.EaseInOut(t / wind) : 1f - Tunnel.EaseOut((t - wind) / hit);
            public float Blow
            {
                get
                {
                    if (t < wind || !Busy) return 0f;
                    float u = t - wind;
                    if (u < hit) return u / hit * (u / hit) * 1.12f;
                    u -= hit;
                    if (u < hold) return 1f + 0.12f * Mathf.Exp(-u * 9f) * Mathf.Cos(u * 22f);
                    return 1f - Tunnel.EaseInOut((u - hold) / back);
                }
            }
            /// <summary>The pose now, from what it is at rest, fully drawn back, and struck.</summary>
            public float Mix(float rest, float drawn, float struck) => rest + (drawn - rest) * Draw + (struck - rest) * Blow;
            public Vector3 Mix(Vector3 rest, Vector3 drawn, Vector3 struck) => rest + (drawn - rest) * Draw + (struck - rest) * Blow;
        }

        // ---------------------------------------------------------------- joints

        public abstract class Joint
        {
            public Transform T { get; internal set; }
            internal readonly float Seed = Random.value * 40f;
            /// <summary>Nothing drives it any more: it swings where it is thrown. What shot-out joints do.</summary>
            public bool Limp;
            internal abstract void Tick(float dt, Skeleton s);
            internal abstract void Jolt(float power);
        }

        /// <summary>Turns about one axis of its node, between stops: lids, jaws, flaps, elbows, blades.</summary>
        public sealed class Hinge : Joint
        {
            internal Quaternion Rest;
            internal Vector3 Axis;
            internal float Min, Max, Hz, Damp;
            Spring s;
            /// <summary>Where it should be, from how it was built.</summary>
            public float Aim;
            public float Angle => s.At;
            /// <summary>Where it hangs once limp.</summary>
            public float Droop;
            public void Kick(float degreesPerSecond) => s.Speed += degreesPerSecond;
            /// <summary>There now, with no swing: for setting a scene.</summary>
            public void Snap(float to) { Aim = to; s = new Spring { At = to }; T.localRotation = Rest * Quaternion.AngleAxis(to, Axis); }
            internal override void Jolt(float power) => Kick(Random.Range(-1f, 1f) * power * 60f);
            internal override void Tick(float dt, Skeleton k)
            {
                if (Limp) s.Tick(Droop, 0.55f, 0.12f, dt);
                else s.Tick(Mathf.Clamp(Aim + k.Judder(Seed) * 2.5f, Min, Max), Hz * k.Vigour, Damp, dt);
                if (s.At < Min - 4f || s.At > Max + 4f) { s.At = Mathf.Clamp(s.At, Min - 4f, Max + 4f); s.Speed *= -0.35f; }       // it bangs against the stop
                T.localRotation = Rest * Quaternion.AngleAxis(s.At, Axis);
            }
        }

        /// <summary>A whole body on springs: Shift and Lean are where it should be off its rest; it wallows there under its weight.</summary>
        public sealed class Float : Joint
        {
            internal Vector3 RestAt;
            internal Quaternion Rest;
            internal float Hz, Damp;
            Spring3 at, turn;
            public Vector3 Shift, Lean;
            /// <summary>How much it breathes when idle, in metres and in degrees.</summary>
            public float Breath = 0.12f, Roll = 1.2f;
            float seed = Random.value * 50f;
            public void Kick(Vector3 metresPerSecond, Vector3 degreesPerSecond) { at.Kick(metresPerSecond); turn.Kick(degreesPerSecond); }
            internal override void Jolt(float power)
            {
                at.Kick(new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.3f, 0.3f), 2f) * power);       // away from you, who hit it
                turn.Kick(new Vector3(-1f, Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * power * 26f);
            }
            internal override void Tick(float dt, Skeleton k)
            {
                float t = k.Clock;
                var idle = new Vector3(Mathf.PerlinNoise(seed, t * 0.5f) - 0.5f, Mathf.Sin(t * 1.5f + seed) * 0.5f, 0f) * Breath;
                var roll = new Vector3(Mathf.Sin(t * 1.1f + seed), Mathf.PerlinNoise(t * 0.4f, seed) * 2f - 1f, Mathf.Sin(t * 0.8f + seed * 2f)) * Roll;
                float j = k.Judder(Seed);
                at.Tick(Limp ? Shift : Shift + idle + Vector3.up * (j * 0.05f), Hz * k.Vigour, Damp, dt);
                turn.Tick(Limp ? Lean : Lean + roll + new Vector3(0f, 0f, j * 0.8f), Hz * k.Vigour, Damp, dt);
                T.localPosition = RestAt + at.At;
                T.localRotation = Rest * Quaternion.Euler(turn.At);
            }
        }

        /// <summary>
        /// Links each hung on the last: necks, tails, tentacles, hoses. Bend sets how the whole curls; Swim sends a wave down it. Every link
        /// answers a little later than the one before and is dragged by it, so a turn at the root cracks at the tip.
        /// </summary>
        public sealed class Chain : Joint
        {
            internal Transform[] Links;
            internal Quaternion[] Rests, Was;
            internal Spring3[] S;
            internal float Hz, Damp, Drag;
            /// <summary>Degrees of curl over the whole length: x nods, y turns, z twists.</summary>
            public Vector3 Bend;
            /// <summary>A travelling wave: how far each link swings, how often, and how many waves fit along it.</summary>
            public Vector3 Swim;
            public float Beats = 0.6f, Waves = 0.8f;
            Vector3 goal;
            float pull;
            public int Count => Links.Length;
            public Transform this[int i] => Links[i];
            /// <summary>Curl until the tip points at a place: 0 not at all, 1 as nearly as it can.</summary>
            public void Reach(Vector3 world, float how) { goal = world; pull = how; }
            public void Crack(Vector3 degreesPerSecond) => S[0].Kick(degreesPerSecond);
            internal override void Jolt(float power) { for (int i = 0; i < S.Length; i++) S[i].Kick(Random.insideUnitSphere * power * 45f); }
            internal override void Tick(float dt, Skeleton k)
            {
                int n = Links.Length;
                Transform tip = Links[n - 1];
                for (int i = 0; i < n; i++)
                {
                    Transform t = Links[i];
                    float down = i / (float)n;
                    Quaternion above = t.parent.rotation;
                    // The parent has turned since last frame; the link's own weight would have stayed behind.
                    if (dt > 0f && Drag > 0f)
                    {
                        Vector3 lag = Signed((Quaternion.Inverse(above) * Was[i]).eulerAngles);
                        S[i].Kick(Vector3.ClampMagnitude(Quaternion.Inverse(Rests[i]) * lag * Drag / dt, 260f) * 0.5f);
                    }
                    Was[i] = above;
                    Vector3 to = Limp ? Vector3.zero : Bend / n + Swim * Mathf.Sin((k.Clock * Beats - down * Waves) * Tunnel.TwoPi) * (0.35f + 0.65f * down) + Vector3.right * (k.Judder(Seed + i * 3f) * 2f);
                    if (pull > 0f && !Limp && i < n - 1)
                    {
                        Vector3 have = tip.position - t.position, want = goal - t.position;
                        Quaternion turn = Quaternion.Inverse(t.rotation) * Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(have, want), 0.5f) * t.rotation;
                        to = Vector3.Lerp(to, S[i].At + Signed(turn.eulerAngles), pull);
                    }
                    S[i].Tick(to, Hz * k.Vigour * Mathf.Lerp(1f, 0.55f, down) * (Limp ? 0.3f : 1f), Limp ? 0.15f : Damp, dt);
                    t.localRotation = Rests[i] * Quaternion.Euler(S[i].At);
                }
                pull = 0f;
            }
        }

        /// <summary>
        /// An arm or leg of two bones: say where the hand should be and it finds its shoulder and elbow. The hand travels on a spring, so a
        /// throw carries through. Beyond its reach it stretches out straight at the place.
        /// </summary>
        public sealed class Limb : Joint
        {
            internal Transform Lower, Hand;
            internal float A, B, Hz, Damp;
            internal Spring3 At;
            /// <summary>Which way the elbow points, in the space of the node the arm hangs on.</summary>
            public Vector3 Elbow = Vector3.up;
            /// <summary>Where the hand should be, in that same space.</summary>
            public Vector3 Reach;
            /// <summary>How the hand is held against the forearm.</summary>
            public Vector3 Wrist;
            public Transform Grip => Hand;
            public void Kick(Vector3 metresPerSecond) => At.Kick(metresPerSecond);
            internal override void Jolt(float power) => At.Kick(Random.insideUnitSphere * power * 3f);
            internal override void Tick(float dt, Skeleton k)
            {
                Vector3 root = T.localPosition;
                Vector3 to = Limp ? root + new Vector3(0f, -(A + B) * 0.92f, 0.6f) : Reach + new Vector3(0f, k.Judder(Seed) * 0.12f, 0f);
                At.Tick(to, Limp ? 0.6f : Hz * k.Vigour, Limp ? 0.16f : Damp, dt);
                Vector3 line = At.At - root;
                float d = Mathf.Clamp(line.magnitude, Mathf.Abs(A - B) + 0.02f, A + B - 0.005f);
                line = line.sqrMagnitude < 0.0001f ? Vector3.forward : line.normalized;
                float cos = Mathf.Clamp((A * A + d * d - B * B) / (2f * A * d), -1f, 1f);
                Vector3 side = Vector3.ProjectOnPlane(Elbow, line);
                side = side.sqrMagnitude < 0.0001f ? Vector3.ProjectOnPlane(Vector3.up, line).normalized : side.normalized;
                Vector3 elbow = line * (cos * A) + side * (Mathf.Sqrt(1f - cos * cos) * A);
                T.localRotation = Quaternion.LookRotation(elbow, side);
                Vector3 fore = Quaternion.Inverse(T.localRotation) * (line * d - elbow);
                Lower.localRotation = Quaternion.LookRotation(fore, Vector3.up);
                Hand.localRotation = Quaternion.Euler(Wrist);
            }
        }

        /// <summary>A gun or lamp on a mount: turns about its node's y, tips about the barrel's x, no faster than it can and no further than its
        /// stops, and kicks back when it fires. At rest it looks along its mount's +z.</summary>
        public sealed class Turret : Joint
        {
            internal Transform Barrel;
            internal Vector3 BarrelAt;
            internal float Yaw, Up, Down, Rate;
            Spring yaw, pitch, kick;
            float yawTo, pitchTo;
            Vector3 mark;
            bool marked;
            public void Track(Vector3 world) { mark = world; marked = true; }
            public void Rest() => marked = false;
            /// <summary>How nearly it is on its mark: 1 dead on, 0 a right angle off or worse.</summary>
            public float OnMark => marked ? Mathf.Clamp01(Vector3.Dot(Barrel.forward, (mark - Barrel.position).normalized)) : 0f;
            public void Fire(float metres = 0.5f) { kick.Speed -= metres * 14f; pitch.Speed -= 40f; }
            internal override void Jolt(float power) { yaw.Speed += Random.Range(-60f, 60f) * power; pitch.Speed += Random.Range(-40f, 40f) * power; }
            internal override void Tick(float dt, Skeleton k)
            {
                float y = 0f, p = 0f;
                if (Limp) { y = yaw.At; p = Down; }
                else if (marked)
                {
                    Vector3 d = Quaternion.Inverse(T.parent.rotation) * (mark - T.position);
                    y = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Yaw, Yaw);
                    p = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -Up, Down);
                }
                else { y = Mathf.Sin(k.Clock * 0.6f + Seed) * Yaw * 0.25f; }
                float most = Rate * k.Vigour * dt;
                yawTo = Mathf.MoveTowards(yawTo, y, most);
                pitchTo = Mathf.MoveTowards(pitchTo, p, most);
                yaw.Tick(yawTo + k.Judder(Seed) * 4f, 3f, 0.55f, dt);
                pitch.Tick(pitchTo, Limp ? 0.8f : 3f, Limp ? 0.2f : 0.55f, dt);
                kick.Tick(0f, 3.2f, 0.8f, dt);
                T.localRotation = Quaternion.Euler(0f, yaw.At, 0f);
                Barrel.localRotation = Quaternion.Euler(pitch.At, 0f, 0f);
                Barrel.localPosition = BarrelAt + Quaternion.Euler(pitch.At, 0f, 0f) * Vector3.forward * kick.At;
            }
        }

        /// <summary>A hydraulic ram: a barrel on one body and a rod on another, always pointing at each other whatever the two do.</summary>
        public sealed class Ram : Joint
        {
            internal Transform Rod;
            internal override void Jolt(float power) { }
            internal override void Tick(float dt, Skeleton k)
            {
                Vector3 d = Rod.position - T.position;
                if (d.sqrMagnitude < 0.0001f) return;
                T.rotation = Quaternion.LookRotation(d, T.parent.up);
                Rod.rotation = Quaternion.LookRotation(-d, Rod.parent.up);
            }
        }

        // ---------------------------------------------------------------- the whole

        readonly List<Joint> joints = new List<Joint>();
        sealed class Shorn { public Transform T; public Vector3 At, Go, Spin; public Quaternion Turn; public float Left; }
        readonly Transform root;
        public Skeleton(Transform boss) { root = boss; }
        readonly List<Shorn> shorn = new List<Shorn>();
        internal float Clock;

        /// <summary>0 whole to 1 wrecked: joints answer slower and start to shudder. The kit sets it from the boss's health.</summary>
        public float Harm;
        /// <summary>Speeds up or slows down everything it does: under 1 is tired, over 1 is angry.</summary>
        public float Pace = 1f;
        internal float Vigour => Pace * (1f - 0.3f * Harm);

        /// <summary>A damaged joint misses a beat now and then, each at its own time.</summary>
        internal float Judder(float s)
        {
            if (Harm < 0.4f) return 0f;
            float n = Mathf.PerlinNoise(Clock * 1.7f, s);
            return n < 0.62f ? 0f : (Harm - 0.4f) * 1.6f * Mathf.Sin(Clock * 38f + s) * (n - 0.62f) * 4f;
        }

        T Add<T>(T j, Transform on) where T : Joint { j.T = on; joints.Add(j); return j; }

        /// <summary>A joint about an axis of the node as it stands now; 0 is how it was built.</summary>
        public Hinge Bend(Transform on, Vector3 axis, float min, float max, float hz = 2f, float damp = 0.5f)
            => Add(new Hinge { Rest = on.localRotation, Axis = axis.normalized, Min = min, Max = max, Hz = hz, Damp = damp }, on);

        public Float Hang(Transform on, float hz = 0.8f, float damp = 0.45f)
            => Add(new Float { RestAt = on.localPosition, Rest = on.localRotation, Hz = hz, Damp = damp }, on);

        /// <summary>Each link must already be a child of the one before.</summary>
        public Chain String(Transform[] links, float hz = 2.2f, float damp = 0.8f, float drag = 0.1f)
        {
            var c = new Chain { Links = links, Rests = new Quaternion[links.Length], Was = new Quaternion[links.Length], S = new Spring3[links.Length], Hz = hz, Damp = damp, Drag = drag };
            for (int i = 0; i < links.Length; i++) { c.Rests[i] = links[i].localRotation; c.Was[i] = links[i].parent.rotation; }
            return Add(c, links[0]);
        }

        /// <summary>upper carries lower, lower carries hand, each set along the last one's +z by the length of the bone.</summary>
        public Limb Arm(Transform upper, Transform lower, Transform hand, float hz = 1.6f, float damp = 0.5f)
        {
            var l = new Limb { Lower = lower, Hand = hand, A = lower.localPosition.magnitude, B = hand.localPosition.magnitude, Hz = hz, Damp = damp };
            l.Reach = upper.localPosition + Vector3.forward * (l.A + l.B) * 0.7f;
            l.At.Set(l.Reach);
            return Add(l, upper);
        }

        /// <summary>barrel is a child of mount.</summary>
        public Turret Gun(Transform mount, Transform barrel, float yaw = 70f, float up = 60f, float down = 20f, float degreesPerSecond = 120f)
            => Add(new Turret { Barrel = barrel, BarrelAt = barrel.localPosition, Yaw = yaw, Up = up, Down = down, Rate = degreesPerSecond }, mount);

        /// <summary>Add rams after the joints they span: they are aimed in the order they were made.</summary>
        public Ram Push(Transform barrel, Transform rod) => Add(new Ram { Rod = rod }, barrel);

        /// <summary>Everything jumps: 0.15 a plasma bolt, 1 a blow that counts, 3 the last one.</summary>
        public void Jolt(float power) { foreach (Joint j in joints) j.Jolt(power); }

        /// <summary>Tear something off, with all that hangs on it: it tumbles about its own middle, falls away and is gone.</summary>
        public void Shed(Transform t, Vector3 velocity, float seconds = 2.5f)
        {
            MeshRenderer[] seen = t.GetComponentsInChildren<MeshRenderer>();
            Bounds b = seen.Length > 0 ? seen[0].bounds : new Bounds(t.position, Vector3.zero);
            foreach (MeshRenderer r in seen) b.Encapsulate(r.bounds);
            Transform loose = new GameObject("Shed").transform;
            loose.SetParent(root, false);
            loose.position = b.center;
            t.SetParent(loose, true);
            joints.RemoveAll(j => j.T == null || j.T.IsChildOf(t));
            shorn.Add(new Shorn { T = loose, At = b.center, Turn = loose.rotation, Go = velocity, Spin = Random.onUnitSphere * Random.Range(90f, 260f), Left = seconds });
        }

        public void Tick(float dt)
        {
            Clock += dt * Pace;
            foreach (Joint j in joints) if (j.T != null) j.Tick(dt, this);
            for (int i = shorn.Count - 1; i >= 0; i--)
            {
                Shorn s = shorn[i];
                s.Left -= dt;
                if (s.T == null || s.Left <= 0f) { if (s.T != null) s.T.gameObject.SetActive(false); shorn.RemoveAt(i); continue; }
                s.Go += Vector3.down * (6f * dt);
                s.At += s.Go * dt;
                s.Turn = Quaternion.Euler(s.Spin * dt) * s.Turn;
                s.T.SetPositionAndRotation(s.At, s.Turn);      // whatever the rest of it does
            }
        }

        static Vector3 Signed(Vector3 e) => new Vector3(Mathf.DeltaAngle(0f, e.x), Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.z));
    }
}
