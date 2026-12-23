using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of stages 91, 92, 94 and 95, the first half of act 10 (RSG-T142), built on the kit. Each does something to
    // time: holds it, repeats it, runs it backwards, or winds it in and out.

    /// <summary>
    /// Stage 91: a golden wasp laid out like a specimen, six wings each stopped at a different moment. It blows bubbles of slow
    /// time; what goes into one hangs there, your shots and its stings alike, until it bursts and they all go on at once:
    /// yours into the bead in its chest, its own across the ring underneath. Halved, it blows two, and lands on you.
    /// </summary>
    public sealed class FlyInAmber : KitBoss
    {
        static readonly Color Honey = new Color(1f, 0.6f, 0.12f), Brown = new Color(0.36f, 0.16f, 0.05f), Pale = new Color(1f, 0.82f, 0.42f), Bead = new Color(0.55f, 0.12f, 1f), Sting = new Color(1f, 0.16f, 0.1f);
        // Where each wing was when time stopped for it: how far it had beaten, up or down.
        static readonly float[] Caught = { 0.9f, -0.5f, 0.2f, -0.8f, 0.55f, -0.15f };
        readonly Transform[] wings = new Transform[6];
        readonly float[] beat = new float[6];
        readonly List<SlowBubble> bubbles = new List<SlowBubble>();
        Transform tail, head;
        Bubbled bead;
        float together, sync, curl;

        /// <summary>The bead opens only when a bubble bursts; until then the place to be is under one that still has room.</summary>
        sealed class Bubbled : Lock
        {
            public float Left;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left > 0f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (Left > 0f) return Game.I.Player.Angle;
                foreach (SlowBubble b in ((FlyInAmber)boss).bubbles) if (b != null && !b.Dead && b.Filling) return b.Angle;
                return float.NaN;
            }
        }

        protected override float Uptime => 0.52f;

        protected override void Build()
        {
            // Pinned out flat: head up, tail down, wings and legs to the sides.
            tail = new GameObject("Tail").transform;
            tail.SetParent(Hull, false);
            tail.localPosition = new Vector3(0f, -R * 0.2f, 0.3f);
            float[] fat = { 0.19f, 0.27f, 0.3f, 0.27f, 0.21f, 0.14f };
            for (int i = 0; i < fat.Length; i++)
            {
                Transform s = Ball(tail, R * fat[i], new Vector3(0f, -R * (0.1f + 0.15f * i), 0f), i % 2 == 0 ? Brown : Honey, 0f);
                s.localScale = new Vector3(1f, 0.55f, 0.85f);
                if (i % 2 == 1) s.GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(Honey, 0.5f);
            }
            MeshKit.Child(tail, "Sting", MeshKit.Pyramid(5, R * 0.05f, R * 0.32f), Look.Glow(Sting, 1.8f), new Vector3(0f, -R * 0.9f, 0f), new Vector3(0f, 0f, 180f));
            Ball(Hull, R * 0.27f, new Vector3(0f, 0f, 0.2f), Honey).GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(Honey, 0.4f);
            Band(Hull, R * 0.17f, R * 0.22f, 0.5f, Brown, 0f, -R * 0.24f);
            head = new GameObject("Head").transform;
            head.SetParent(Hull, false);
            head.localPosition = new Vector3(0f, R * 0.4f, -0.2f);
            Ball(head, R * 0.18f, Vector3.zero, Honey).localScale = new Vector3(1.25f, 0.9f, 0.9f);
            for (int s = -1; s <= 1; s += 2)
            {
                Ball(head, R * 0.11f, new Vector3(R * 0.17f * s, R * 0.03f, -R * 0.07f), Brown, 0f).GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(new Color(0.5f, 0.1f, 0.03f), 0.5f);
                Ball(head, R * 0.03f, new Vector3(R * 0.19f * s, R * 0.07f, -R * 0.17f), Pale, 1.6f);
                Slab(head, new Vector3(R * 0.34f, 0.16f, 0.16f), new Vector3(R * 0.18f * s, R * 0.26f, -0.3f), Brown, 62f * s);
                Slab(head, new Vector3(R * 0.26f, 0.13f, 0.13f), new Vector3(R * 0.36f * s, R * 0.4f, -0.5f), Brown, 12f * s);
                MeshKit.Child(head, "Jaw", MeshKit.Pyramid(4, R * 0.05f, R * 0.2f), Look.Lit(Brown, 0.1f), new Vector3(R * 0.06f * s, -R * 0.1f, -R * 0.14f), new Vector3(-70f, 0f, 150f * s));
                // Three legs a side, held out for the ground.
                for (int i = 0; i < 3; i++)
                {
                    float a = (-14f - 32f * i) * s, rad = a * Mathf.Deg2Rad;
                    Vector3 knee = new Vector3(Mathf.Cos(rad) * s, Mathf.Sin(rad) * s, 0f) * R * 0.5f + new Vector3(0f, 0f, -0.9f);
                    if (s < 0) knee.y = -knee.y;
                    knee.y = -Mathf.Abs(knee.y);
                    Limb(Hull, new Vector3(R * 0.18f * s, -R * 0.06f * i, -0.5f), knee, 0.24f, Brown);
                    Limb(Hull, knee, knee + new Vector3(R * 0.1f * s, -R * 0.3f, -1f), 0.16f, Honey);
                }
            }
            Mesh leaf = MeshKit.Extrude("wasp wing", new[] { new Vector2(0f, -0.03f), new Vector2(0.3f, -0.1f), new Vector2(0.7f, -0.17f), new Vector2(0.95f, -0.12f), new Vector2(1.04f, 0f), new Vector2(0.95f, 0.08f), new Vector2(0.6f, 0.1f), new Vector2(0.25f, 0.06f), new Vector2(0f, 0.03f) }, 0.012f);
            for (int i = 0; i < 6; i++)
            {
                int s = i < 3 ? 1 : -1, k = i % 3;
                wings[i] = new GameObject("Wing").transform;
                wings[i].SetParent(Hull, false);
                wings[i].localPosition = new Vector3(R * 0.13f * s, R * (0.13f - 0.08f * k), 0.5f + 0.35f * k);
                float len = R * (1.18f - 0.17f * k);
                Transform skin = MeshKit.Child(wings[i], "Skin", leaf, Look.Lit(new Color(0.9f, 0.5f, 0.12f), 0.28f + 0.1f * k), Vector3.zero, Vector3.zero).transform;
                skin.localScale = Vector3.one * len;
                for (int v = 0; v < 4; v++)
                {
                    Vector3 from = new Vector3(len * 0.05f, 0f, -0.12f), to = new Vector3(len * (0.98f - 0.06f * v), len * (0.05f - 0.06f * v), -0.12f);
                    Limb(wings[i], from, to, v == 0 ? 0.12f : 0.06f, Pale, 1.3f);
                }
            }
            Heart("Bead", 100, Bead, R * 0.15f, -R * 0.3f - 0.3f);
            Guard(bead = new Bubbled(), Core);
            PoseWings();
        }

        static Transform Limb(Transform on, Vector3 a, Vector3 b, float wide, Color color, float glow = 0f)
        {
            Transform t = MeshKit.Child(on, "Limb", MeshKit.Octa(1f, 1f, 1f), glow > 0f ? Look.Glow(color, glow) : Look.Lit(color, 0.12f), (a + b) * 0.5f, Quaternion.LookRotation(b - a).eulerAngles).transform;
            t.localScale = new Vector3(wide, wide, (b - a).magnitude * 0.54f);
            return t;
        }

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            bubbles.RemoveAll(b => b == null || b.Dead);
            int n = Halved ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                float at = G.Player.Angle + (i == 0 ? 0.35f * way : -1.9f * way);
                bubbles.Add(Put(SlowBubble.Blow(this, at, i == 0 ? 4.2f : 6.4f, () => head.position + new Vector3(0f, 0f, -1.5f), Burst)));
                AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f);
                yield return Wait(0.35f);
            }
            // It stings its own bubbles: those hang there too.
            for (float t = 0f, next = 0.5f; bubbles.Exists(b => b != null && !b.Dead); t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next = t + (Halved ? 0.75f : 1f);
                    curl = 1f;
                    if (PlayerReady) G.Shots.FireEnemy(tail.position + new Vector3(0f, -R * 0.5f, -1.5f), G.Player.Angle + Random.Range(-0.25f, 0.25f), 13f, 1.1f);
                }
                yield return null;
            }
            yield return Wait(1.5f);
            if (Halved)
            {
                // All its wings agree for once, and it comes down at last.
                sync = 1f;
                yield return Charge(G.Player.Angle, 1f, 1.25f, 1.1f);
                sync = 0f;
            }
            else
            {
                float gap = G.Player.Angle + 1.2f * way;
                Wave(Sting, 0.95f, 1f, 0.5f, gap, gap + Mathf.PI);
                yield return Wait(2.2f);
            }
        }

        T Put<T>(T h) where T : Hazard { G.AddHazard(h); return h; }

        /// <summary>A bubble has let go: your shots land on the bead all at once, and it is cracked open for a moment after.</summary>
        void Burst(float full)
        {
            if (full > 0.05f) Strike(Core, 0.08f * full);
            if (full > 0.4f) bead.Left = 1.7f;
        }

        protected override void OnHalved() { foreach (Transform w in wings) w.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(new Color(1f, 0.32f, 0.08f), 0.55f); }

        protected override void Pose(float dt)
        {
            if (State != St.Dying) CoreOpen = bead.Open(Core);
            together = Mathf.MoveTowards(together, sync, dt * 1.6f);
            curl = Mathf.MoveTowards(curl, 0f, dt * 1.6f);
            tail.localRotation = Quaternion.Euler(-38f * curl, 0f, 5f * Mathf.Sin(Time.time * 0.8f));
            head.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(Time.time * 0.55f));
            PoseWings();
        }

        void PoseWings()
        {
            for (int i = 0; i < 6; i++)
            {
                int s = i < 3 ? 1 : -1, k = i % 3;
                // Stopped, each somewhere else in the beat, but for a twitch now and then; or all beating together.
                float tick = Mathf.Repeat(Time.time * 0.31f + i * 0.37f, 1f) < 0.07f ? 0.35f * Mathf.Sin(Time.time * 70f) : 0f;
                beat[i] = Mathf.Lerp(Caught[i] + tick, Mathf.Sin(Time.time * 34f), together);
                float up = 40f - 34f * k + 15f * beat[i];
                wings[i].localRotation = Quaternion.Euler(0f, 0f, s > 0 ? up : 180f - up) * Quaternion.Euler(s * 48f * beat[i], 0f, 0f);
            }
        }

        /// <summary>Its wings catch up with each other, one after the next; it shakes itself, turns about and flies off as though
        /// nothing had happened.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            for (int i = 0; i < 6; i++)
            {
                AudioHub.I.Play(Sfx.Ping, 0.7f, 0.7f + 0.12f * i);
                Effects.I.Sparkle(wings[i].position + wings[i].right * R * 0.6f, Pale, 10, 1.4f);
                together = (i + 1) / 6f;
                sync = together;
                yield return Wait(0.24f);
            }
            sync = 1f;
            Core.T.gameObject.SetActive(false);
            Effects.I.Sparkle(CentrePos, Pale, 30, 2f);
            AudioHub.I.Play(Sfx.ExtraLife, 0.8f, 0.7f);
            yield return Wait(0.7f);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 1.5f);
            float from = Spin;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                // A lazy loop to one side, then away down the lane till the dark has it.
                float e = t / 2.6f;
                BodyAngle = 0.5f + 1.7f * e;
                BodyOut = 1.5f * Mathf.Sin(Mathf.Min(1f, e * 1.5f) * Mathf.PI * 0.5f) * (1f + 1.2f * e);
                CurrentZ = Z - 3f * Mathf.Sin(Mathf.Min(1f, e * 2.5f) * Mathf.PI) + 112f * e * e * e;
                Spin = from + 0.6f * Mathf.Sin(t * 2.4f);
                if (Random.value < 0.4f) Effects.I.Sparkle(CentrePos, Honey, 1, 0.8f);
                yield return null;
            }
        }
    }

    /// <summary>
    /// The wasp's bubble of slow time. It takes every shot that flies into it and holds it there. Full, or out of time, it
    /// shudders over the slice of ring under it, then lets everything go: yours on to the bead, its stings down on that slice.
    /// </summary>
    public sealed class SlowBubble : Standing
    {
        const float Shudder = 1f, Flight = 0.3f, Depth = 8.5f, Size = 2.1f, Room = 42f, Spread = 0.62f;
        KitBoss boss;
        Func<Vector3> mouth;
        Action<float> burst;
        readonly List<Transform> yours = new List<Transform>(), stings = new List<Transform>();
        readonly List<Vector3> yourAt = new List<Vector3>(), stingAt = new List<Vector3>();
        Transform skin, glow;
        MeshRenderer mark, film;
        float life, held;
        bool ending;
        public float Angle { get; private set; }
        public bool Filling => !ending && Age > 0.3f;
        float Full => Mathf.Clamp01(held / Room);
        Vector3 Middle => Tunnel.Point(Angle, Depth);

        public static SlowBubble Blow(KitBoss boss, float angle, float life, Func<Vector3> mouth, Action<float> burst)
        {
            SlowBubble b = New<SlowBubble>(Game.I.HazardRoot, "Slow Bubble", life + Shudder + Flight, 0.3f, false);
            b.boss = boss; b.Angle = Tunnel.Wrap(angle); b.life = life; b.mouth = mouth; b.burst = burst;
            Color honey = new Color(1f, 0.6f, 0.14f), light = new Color(1f, 0.86f, 0.5f);
            b.skin = new GameObject("Skin").transform;
            b.skin.SetParent(b.transform, false);
            b.film = MeshKit.Child(b.skin, "Film", MeshKit.Arc(0.93f, 1f, 0f, Tunnel.TwoPi, 32, 0.05f), Look.Glow(honey, 1.7f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            for (int i = 0; i < 2; i++) MeshKit.Child(b.skin, "Hoop", MeshKit.Arc(0.95f, 0.985f, 0f, Tunnel.TwoPi, 28, 0.03f), Look.Glow(honey, 0.7f), Vector3.zero, i == 0 ? new Vector3(74f, 0f, 20f) : new Vector3(68f, 0f, -50f));
            MeshKit.Child(b.skin, "Shine", MeshKit.Arc(0.7f, 0.8f, 1.9f, 0.8f, 8, 0.03f), Look.Glow(light, 1.7f), new Vector3(0f, 0f, -0.4f), Vector3.zero);
            b.glow = MeshKit.Child(b.skin, "Glow", Look.HaloCard, Look.Halo(honey, 0.75f), new Vector3(0f, 0f, 0.3f), Vector3.zero, 2.9f).transform;
            for (int i = 0; i < 6; i++)
            {
                b.stings.Add(MeshKit.Child(b.transform, "Sting", MeshKit.Octa(0.16f, 0.16f, 0.75f), Look.Glow(new Color(1f, 0.16f, 0.1f), 2f), Vector3.zero, Vector3.zero).transform);
                b.stingAt.Add(new Vector3(Mathf.Cos(i * 1.05f), Mathf.Sin(i * 1.05f), 0f) * Size * (0.35f + 0.1f * (i % 3)));
            }
            b.mark = Mark(b.transform, b.Angle, Spread);
            b.Draw(0f);
            return b;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.75f && Mathf.Abs(Tunnel.Delta(Angle, Mathf.Atan2(p.y, p.x))) < Spread + hull;

        /// <summary>While it has room, the place to be is under it.</summary>
        public override float LaneAt(float angle) => Filling && held < Room ? angle + Mathf.Clamp(Tunnel.Delta(angle, Angle), -1.3f, 1.3f) : float.NaN;

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Filling || prevZ > Depth || z < Depth || Mathf.Abs(Tunnel.Delta(Angle, angle)) > Size / Tunnel.ConeRadius(Depth)) return false;
            held += damage;
            if (yours.Count < 14)
            {
                yours.Add(MeshKit.Child(transform, "Held", MeshKit.Octa(0.14f, 0.14f, 0.8f), Look.Glow(new Color(0.15f, 0.55f, 1f), 2f), Vector3.zero, Vector3.zero).transform);
                Vector2 at = Random.insideUnitCircle * Size * 0.7f;
                yourAt.Add(new Vector3(at.x, at.y, Random.Range(-0.6f, 0.6f)));
            }
            AudioHub.I.Play(Sfx.Flick, 0.35f, 0.6f + Full);
            if (held >= Room) End();
            return true;
        }

        void End()
        {
            ending = true;
            WarnTime = Age + Shudder + Flight;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 1.5f);
        }

        protected override void Draw(float dt)
        {
            if (boss == null || boss.State != Boss.St.Fight) { Remove(); return; }
            if (!ending && Age >= life) End();
            float left = WarnTime - Age;                                // until the stings are at the ring
            float grown = Tunnel.EaseOut(Age / 0.7f), off = ending ? Mathf.Clamp01(1f - (left - Flight) / Shudder) : 0f;
            Vector3 mid = Vector3.Lerp(mouth(), Middle, Tunnel.EaseInOut(Age / 0.7f));
            bool gone = ending && left <= Flight;
            float shake = off * 0.22f;
            mid += new Vector3(Mathf.Sin(Age * 61f), Mathf.Cos(Age * 53f), 0f) * shake;
            skin.position = mid;
            skin.localScale = Vector3.one * Mathf.Max(0.01f, gone ? 0.01f : Size * grown * (1f + 0.12f * off + 0.03f * Mathf.Sin(Age * 3f)));
            skin.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(Age * 0.9f));
            if (gone && film.enabled)
            {
                film.enabled = false;
                Effects.I.Burst(Middle, new Color(1f, 0.7f, 0.25f), 1.8f, 16, false);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 1.5f);
            }
            float fly = gone ? Mathf.Clamp01(1f - left / Flight) : 0f;
            for (int i = 0; i < stings.Count; i++)
            {
                Vector3 at = mid + stingAt[i] * grown, to = Tunnel.Ring(Angle + Spread * (i / 2.5f - 1f)) * 1.03f;
                if (Age >= WarnTime) at = to + (to - Middle).normalized * (Age - WarnTime) * 40f; else at = Vector3.Lerp(at, to, fly * fly);
                stings[i].position = at;
                stings[i].rotation = Quaternion.LookRotation(to - Middle);
            }
            for (int i = 0; i < yours.Count; i++)
            {
                Vector3 to = boss.transform.position + new Vector3(0f, 0f, -2f);
                yours[i].position = Vector3.Lerp(mid + yourAt[i], to, fly * fly);
                yours[i].rotation = Quaternion.LookRotation(gone ? to - Middle : Vector3.forward);
                if (Age >= WarnTime && yours[i].gameObject.activeSelf) yours[i].gameObject.SetActive(false);
            }
            mark.enabled = ending && Age < LiveTo && (gone || Mathf.Repeat(Age * Mathf.Lerp(5f, 13f, off), 1f) < 0.6f);
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.6f);
            Juice.I.Shake(0.2f);
            burst(Full);
        }
    }

    // ================================================================ 92

    /// <summary>
    /// Stage 92: your own ship in blue light, forty times the size. She flies what you flew ten seconds ago and fires where you
    /// fired, down lanes you have already used. Only from straight across the ring, just after she rolls, can she be hurt; and
    /// she rolls when you did. Halved, there is another of her, five seconds old.
    /// </summary>
    public sealed class HaypennyEarlier : KitBoss
    {
        struct Moment { public float T; public Vector2 P; public bool Fire, Roll; }

        static readonly Color Lamp0 = new Color(1f, 0.5f, 0.06f);
        const float Out = 0.52f, Ago = 10f, Window = 2.7f;
        readonly List<Moment> log = new List<Moment>();
        Transform ship, arm, second, secondShip;
        MeshRenderer hull;
        Blind blind;
        EchoFire guns;
        float clock, lastRoll, rollLeft, spun, big;
        Vector2 at = new Vector2(0f, 1f), at2 = new Vector2(0f, 1f);
        bool flying = true, wasRolling, told;

        /// <summary>For a moment after she rolls she can't see straight across the ring.</summary>
        sealed class Blind : Lock
        {
            public float Left;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left > 0f;
            static float Across(KitBoss boss) => Tunnel.Wrap(((HaypennyEarlier)boss).BodyAngle + Mathf.PI);
            public override bool Accepts(Part p, float angle, KitBoss boss) => Left > 0f && Mathf.Abs(Tunnel.Delta(Across(boss), angle)) < 0.95f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (Left <= 0f) return float.NaN;
                float to = Across(boss);
                roll = Mathf.Abs(Tunnel.Delta(Game.I.Player.Angle, to)) > 2.1f && Game.I.Player.RollReady01 >= 1f;
                return to;
            }
        }

        protected override float Uptime => 0.105f;
        protected override float BodyDepth => 1.8f;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;        // reaches past the middle, so she can be shot from across it
            big = R * 0.68f;
            ship = new GameObject("Haypenny").transform;
            ship.SetParent(Hull, false);
            ship.localScale = Vector3.one * big;
            arm = BlueShip.Build(ship, out hull);
            // The pilot big enough to know at this distance.
            foreach (Transform c in ship)
                if (c.name == "Head" || c.name == "Body" || c.name == "Canopy" || c == arm) { c.localScale *= 1.8f; c.localPosition += new Vector3(c == arm ? 0.06f : 0f, 0.05f, c.name == "Head" ? -0.16f : -0.06f); }
            // Ribs of light down the wings, so the size of her reads.
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                    MeshKit.Child(ship, "Rib", MeshKit.Box(new Vector3(0.012f, 0.62f - 0.13f * i, 0.012f)), Look.Glow(BlueShip.Bright, 0.9f), new Vector3((0.2f + 0.17f * i) * s, -0.2f - 0.055f * i, -0.2f + 0.045f * i), new Vector3(0f, 0f, 24f * s));
            Heart("Blind spot", 100, Lamp0, R * 0.12f, -1.9f);
            Guard(blind = new Blind(), Core);
            G.AddHazard(guns = EchoFire.Create(G.HazardRoot, this));
        }

        // ---------------------------------------------------------------- remembering

        void Remember()
        {
            PlayerShip p = G.Player;
            Vector2 where = p.Alive ? (Vector2)p.Position / Tunnel.RingRadius : log.Count > 0 ? log[log.Count - 1].P : Vector2.down;
            log.Add(new Moment { T = clock, P = where, Fire = p.Alive && !p.Rolling && GameInput.I.FireHeld, Roll = p.Alive && p.Rolling });
            if (log.Count > 2400) log.RemoveRange(0, 600);
        }

        /// <summary>What you were doing then; false when that is before she met you.</summary>
        bool Then(float ago, out Moment m)
        {
            m = default;
            float t = clock - ago;
            if (log.Count == 0 || t < log[0].T) return false;
            int lo = 0, hi = log.Count - 1;
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (log[mid].T <= t) lo = mid; else hi = mid - 1; }
            m = log[lo];
            return true;
        }

        /// <summary>The guns ask this: did you fire so long ago, and down which lane?</summary>
        internal bool Fired(float ago, out float angle)
        {
            angle = 0f;
            if (State != St.Fight || !flying || !Then(ago, out Moment m) || !m.Fire) return false;
            angle = Mathf.Atan2(m.P.y, m.P.x);
            return true;
        }
        internal bool Twice => Halved && second != null;
        internal Vector3 Nose => ship.position - new Vector3(0f, 0f, 1.5f);
        internal Vector3 SecondNose => second != null ? second.position : CentrePos;

        void Roll()
        {
            lastRoll = clock;
            rollLeft = Tuning.D.rollDuration;
            blind.Left = Window + rollLeft;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.55f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            if (!told) { told = true; G.ShowBanner("", "She flies where you flew - ten seconds late", 2.4f); }
            yield return Wait(2f);
            yield return AimedBurst(() => Nose, Halved ? 5 : 3, 0.17f, 15f);
            yield return Wait(1f);
            Shove();
            yield return Wait(2.2f);
            if (clock - lastRoll > 5f) { Roll(); yield return Wait(Window + 0.4f); }      // you haven't rolled, so she does it for fun
            yield return AimedBurst(() => Nose, Halved ? 6 : 4, 0.15f, 16f);
            yield return Wait(1f);
            if (clock - lastRoll > 5f) { Roll(); yield return Wait(Window + 0.4f); }
            // Down the middle, the way you do: whoever sits tight is safe.
            flying = false;
            yield return Charge(BodyAngle, 0f, 1.3f, 1f);
            flying = true;
            yield return Wait(0.6f);
        }

        /// <summary>A crown off her engines, open where you are not.</summary>
        void Shove()
        {
            float gap = G.Player.Angle + (Random.value < 0.5f ? 1.3f : -1.3f);
            Wave(BlueShip.Bright, 0.9f, 0.9f, 0.45f, gap, gap + Mathf.PI);
        }

        protected override IEnumerator HalfTime()
        {
            // She comes apart into who she was ten seconds ago and who she was five.
            Warn();
            G.ShowBanner("", "Two of her!", 1.6f);
            second = NewNode("Five Seconds Ago");
            secondShip = new GameObject("Haypenny").transform;
            secondShip.SetParent(second, false);
            BlueShip.Build(secondShip, out MeshRenderer skin);
            skin.sharedMaterial = Look.Lit(new Color(0.42f, 0.16f, 1f), 0.6f);
            at2 = at;
            for (float t = 0f; t < 1f; t += Time.deltaTime) { secondShip.localScale = Vector3.one * (big * 0.46f * Tunnel.EaseOut(t)); yield return null; }
            secondShip.localScale = Vector3.one * (big * 0.46f);
        }

        protected override void Pose(float dt)
        {
            if (State == St.Dying) return;
            clock += dt;
            Remember();
            CoreOpen = blind.Open(Core);
            rollLeft -= dt;
            Vector2 to;
            bool rolling = false;
            if (Then(Ago, out Moment m)) { to = m.P; rolling = m.Roll; }
            else to = Around(clock * 0.8f + 1.4f);       // nothing to remember yet: she looks you over
            if (State == St.Fight && flying)
            {
                if (rolling && !wasRolling) Roll();
                wasRolling = rolling;
            }
            if (flying && State == St.Fight)
            {
                at = Vector2.MoveTowards(at, to, dt * 5.5f);
                Place(at);
            }
            // Nose to the middle, as yours is.
            Spin = Tunnel.Wrap(Mathf.LerpAngle(Spin * Mathf.Rad2Deg, BodyAngle * Mathf.Rad2Deg + 90f, 1f - Mathf.Exp(-dt * 12f)) * Mathf.Deg2Rad);
            float r = Mathf.Clamp01(1f - rollLeft / Mathf.Max(0.1f, Tuning.D.rollDuration));
            spun = rollLeft > 0f ? 720f * Tunnel.EaseInOut(r) : 0f;
            ship.localRotation = Quaternion.Euler(0f, spun, 0f);
            Vector3 lampAt = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg) * new Vector3(0f, -0.4f * big, 0f);
            Core.T.localPosition = new Vector3(lampAt.x, lampAt.y, -0.36f * big);
            arm.localRotation = Quaternion.Euler(0f, 14f * Mathf.Sin(clock * 3f), 0f);
            if (second == null) return;
            if (Then(Ago * 0.5f, out Moment n)) at2 = Vector2.MoveTowards(at2, n.P, dt * 5.5f);
            second.position = new Vector3(at2.x, at2.y, 0f) * (Tunnel.ConeRadius(Z - 4f) * 0.86f) + new Vector3(0f, 0f, Z - 4f);
            second.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(at2.y, at2.x) * Mathf.Rad2Deg + 90f);
        }

        static Vector2 Around(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        void Place(Vector2 p)
        {
            float far = p.magnitude;
            if (far > 0.08f) BodyAngle = Mathf.Atan2(p.y, p.x);
            BodyOut = Out * Mathf.Min(1f, far);
        }

        /// <summary>She stops, comes level with you and sees you. She waves. Then she rolls once for the fun of it and goes off up the
        /// lane to do it all for the first time.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Core.T.gameObject.SetActive(false);
            if (second != null) { Effects.I.Sparkle(second.position, BlueShip.Bright, 24, 1.6f); second.gameObject.SetActive(false); }
            hull.sharedMaterial = Look.Lit(new Color(0.1f, 0.4f, 1f), 0.35f);
            float a0 = BodyAngle, o0 = BodyOut, z0 = CurrentZ, spin0 = Spin;
            ship.localRotation = Quaternion.identity;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 1.1f);
                BodyOut = Mathf.Lerp(o0, 0f, e); BodyAngle = a0;
                CurrentZ = Mathf.Lerp(z0, 13f, e);
                Spin = spin0 + Tunnel.Delta(spin0, 0f) * e;
                yield return null;
            }
            AudioHub.I.Play(Sfx.ExtraLife, 0.7f, 1.2f);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                // Leaning back so the canopy, and who is in it, is toward you.
                float up = Tunnel.EaseInOut(t * 2f) * (1f - Tunnel.EaseInOut((t - 1.8f) / 0.4f));
                ship.localRotation = Quaternion.Euler(28f * up, 0f, 0f);
                arm.localRotation = Quaternion.Euler(-35f * up, 42f * Mathf.Sin(t * 12f) * up, 0f);
                arm.localScale = Vector3.one * (1.8f + 1.4f * up);
                if (Random.value < 0.25f) Effects.I.Sparkle(CentrePos + (Vector3)Random.insideUnitCircle * R * 0.6f, BlueShip.Bright, 1, 0.8f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.8f);
            for (float t = 0f; t < 2.1f; t += Time.deltaTime)
            {
                float e = t / 2.1f;
                CurrentZ = 13f - 3f * Mathf.Sin(Mathf.Min(1f, e * 3f) * Mathf.PI) + 114f * e * e;
                BodyAngle = 1.2f; BodyOut = 1.6f * e;
                // Tips her nose down the lane as she goes.
                ship.localRotation = Quaternion.Euler(80f * Tunnel.EaseInOut(e * 2.5f), 0f, 0f) * Quaternion.Euler(0f, 360f * Tunnel.EaseInOut(e * 1.8f), 0f);
                if (Random.value < 0.5f) Effects.I.Sparkle(CentrePos, BlueShip.Bright, 1, 1f);
                yield return null;
            }
        }
    }

    /// <summary>What the earlier Haypenny fires: a lance of light down each lane you fired from, as long ago as she is late.</summary>
    public sealed class EchoFire : Hazard
    {
        sealed class Lance { public float Angle, Z; public Transform T; public Vector3 From; }
        const float Speed = 19f, Every = 0.24f, Half = 0.12f;
        HaypennyEarlier boss;
        readonly List<Lance> lances = new List<Lance>();
        readonly Stack<Transform> spare = new Stack<Transform>();
        float next, next2;

        public static EchoFire Create(Transform parent, HaypennyEarlier boss)
        {
            var go = new GameObject("Echo Fire");
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<EchoFire>();
            e.boss = boss;
            return e;
        }

        public override void Tick(float dt, Game game)
        {
            if (boss == null || boss.State == Boss.St.Dying || boss.State == Boss.St.Done) { Remove(); return; }
            next -= dt; next2 -= dt;
            if (next <= 0f && boss.Fired(10f, out float a)) { next = Every; Fire(a, boss.Nose, 1f); }
            if (boss.Twice && next2 <= 0f && boss.Fired(5f, out float b)) { next2 = Every * 1.6f; Fire(b, boss.SecondNose, 0.7f); }
            PlayerShip ship = game.Player;
            for (int i = lances.Count - 1; i >= 0; i--)
            {
                Lance l = lances[i];
                float was = l.Z;
                l.Z -= Speed * dt;
                Set(l);
                if (ship.Alive && was > -0.6f && l.Z < 0.6f && Mathf.Abs(Tunnel.Delta(l.Angle, ship.Angle)) < Half) game.PlayerHit();
                if (l.Z > -14f) continue;
                l.T.gameObject.SetActive(false);
                spare.Push(l.T);
                lances.RemoveAt(i);
            }
        }

        void Fire(float angle, Vector3 from, float size)
        {
            Transform t = spare.Count > 0 ? spare.Pop() : MeshKit.Child(transform, "Lance", MeshKit.Octa(0.26f, 0.26f, 1.7f), Look.Glow(new Color(0.12f, 0.5f, 1f), 2f), Vector3.zero, Vector3.zero).transform;
            if (t.childCount == 0) MeshKit.Child(t, "Heart", MeshKit.Octa(0.12f, 0.12f, 1.75f), Look.Glow(new Color(0.8f, 0.95f, 1f), 2f), new Vector3(0f, 0f, -0.05f), Vector3.zero);
            t.gameObject.SetActive(true);
            t.localScale = Vector3.one * size;
            var l = new Lance { Angle = angle, Z = from.z, T = t, From = from };
            lances.Add(l);
            Set(l);
            AudioHub.I.Play(Sfx.Shot, 0.22f, 0.4f);
        }

        void Set(Lance l)
        {
            // Out of her guns, on to the lane by half way, then straight down it.
            Vector3 lane = l.Z >= 0f ? Tunnel.Point(l.Angle, l.Z) : new Vector3(Mathf.Cos(l.Angle), Mathf.Sin(l.Angle), 0f) * (Tunnel.RingRadius - l.Z * 0.12f) + new Vector3(0f, 0f, l.Z);
            float k = Mathf.Clamp01((l.From.z - l.Z) / (l.From.z * 0.5f));
            Vector3 p = Vector3.Lerp(new Vector3(l.From.x, l.From.y, l.Z), lane, Tunnel.EaseInOut(k)), d = p - l.T.position;
            l.T.position = p;
            l.T.rotation = Quaternion.LookRotation(k > 0.02f && d.sqrMagnitude > 0.0001f ? d : Vector3.back);
        }

        public override bool Threatens(float angle, float within)
        {
            foreach (Lance l in lances) if (l.Z > -0.6f && l.Z / Speed < within && Mathf.Abs(Tunnel.Delta(l.Angle, angle)) < Half + 0.06f) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    // ================================================================ 94

    /// <summary>
    /// Stage 94: a tape machine as wide as the lane, its reels for eyes. It plays an attack: a sweep of stiff tape round the ring,
    /// or five heads stamping a tune. Click. Then it plays the same thing back, last to first, from the other side. The red
    /// button is up only in the click. Halved, it rewinds faster than it plays, with two tapes at once.
    /// </summary>
    public sealed class AnsweringMachine : KitBoss
    {
        static readonly Color Case = new Color(0.52f, 0.5f, 0.56f), Face = new Color(0.82f, 0.76f, 0.62f), Dark = new Color(0.13f, 0.12f, 0.16f), Tape = new Color(0.42f, 0.2f, 0.09f), Steel = new Color(0.78f, 0.82f, 0.92f), Button = new Color(1f, 0.05f, 0.08f), Teal = new Color(0.1f, 0.9f, 0.75f);
        readonly Transform[] reels = new Transform[2], spools = new Transform[2], lids = new Transform[2], ribbon = new Transform[3], bars = new Transform[9];
        readonly List<Transform> digits = new List<Transform>();
        Timed click;
        float wind, windTo, up, wound = 0.5f, angry;     // reel speed; how far up the button is; how much tape is on the left reel
        bool notes;

        protected override float Uptime => 0.18f;

        protected override void Build()
        {
            Slab(Hull, new Vector3(R * 1.9f, R * 1.16f, 1.6f), new Vector3(0f, 0f, 0.9f), Case);
            Slab(Hull, new Vector3(R * 1.8f, R * 1.06f, 0.3f), new Vector3(0f, 0f, 0f), Face);
            Slab(Hull, new Vector3(R * 1.72f, R * 0.62f, 0.2f), new Vector3(0f, R * 0.18f, -0.15f), Dark);
            for (int s = -1; s <= 1; s += 2)
            {
                Slab(Hull, new Vector3(R * 0.12f, R * 1.3f, 2f), new Vector3(R * 0.98f * s, 0f, 0.8f), Dark);
                Slab(Hull, new Vector3(R * 0.3f, R * 0.12f, 1.2f), new Vector3(R * 0.7f * s, -R * 0.63f, 0.9f), Dark);      // its feet
            }
            for (int i = 0; i < 2; i++)
            {
                float x = R * 0.46f * (i == 0 ? -1f : 1f);
                spools[i] = MeshKit.Child(Hull, "Spool", MeshKit.Prism(24, 1f, 0.5f), Look.Lit(Tape, 0.35f), new Vector3(x, R * 0.2f, -0.6f), Vector3.zero).transform;
                reels[i] = new GameObject("Reel").transform;
                reels[i].SetParent(Hull, false);
                reels[i].localPosition = new Vector3(x, R * 0.2f, -1f);
                Band(reels[i], R * 0.33f, R * 0.37f, 0.35f, Steel);
                for (int k = 0; k < 3; k++) Slab(reels[i], new Vector3(R * 0.27f, R * 0.1f, 0.25f), Quaternion.Euler(0f, 0f, k * 120f) * new Vector3(R * 0.21f, 0f, 0f), Steel, k * 120f);
                Drum(reels[i], 12, R * 0.1f, 0.5f, Steel, -0.1f);
                Drum(reels[i], 6, R * 0.055f, 0.6f, Dark, -0.25f);
                Studs(reels[i], 3, R * 0.35f, 0.28f, Teal, -0.2f, 1.3f);
                lids[i] = Slab(Hull, new Vector3(R * 0.78f, R * 0.13f, 0.5f), new Vector3(x, R * 0.63f, -1.3f), Case);
                ribbon[i] = Slab(Hull, Vector3.one, Vector3.zero, Tape, 0f);
            }
            ribbon[2] = Slab(Hull, new Vector3(1f, 1f, 1f), Vector3.zero, Tape, 0f);
            foreach (Transform t in ribbon) t.GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(new Color(0.6f, 0.28f, 0.12f), 0.5f);
            // The heads the tape runs over, the row of keys, the counter, the slats she talks through.
            for (int s = -1; s <= 1; s += 2) Slab(Hull, new Vector3(R * 0.1f, R * 0.12f, 0.8f), new Vector3(R * 0.2f * s, -R * 0.16f, -0.6f), Steel);
            for (int i = 0; i < 5; i++) if (i != 2) Slab(Hull, new Vector3(R * 0.16f, R * 0.12f, 0.6f), new Vector3(R * 0.2f * (i - 2), -R * 0.4f, -0.4f), i % 2 == 0 ? Dark : Steel);
            for (int i = 0; i < bars.Length; i++) bars[i] = Slab(Hull, new Vector3(R * 0.018f, R * 0.18f, 0.2f), new Vector3(R * (0.52f + 0.035f * i), -R * 0.36f, -0.3f), Teal, 0f, 1.3f);
            for (int i = 0; i < 5; i++) digits.Add(Slab(Hull, new Vector3(R * 0.05f, R * 0.1f, 0.2f), new Vector3(-R * (0.8f - 0.075f * i), -R * 0.36f, -0.3f), Button, 0f, 1.2f));
            Band(Hull, R * 0.13f, R * 0.17f, 0.5f, Steel, 0f, -0.3f).localPosition = new Vector3(0f, -R * 0.4f, -0.3f);
            Transform b = NewNode("Record");
            Lamp(b, MeshKit.Prism(16, R * 0.125f, 1.1f), Vector3.zero);
            Lamp(b, MeshKit.Ico(R * 0.09f, 1), new Vector3(0f, 0f, -0.5f));
            Core = new Part { Name = "Record", T = b, Hp = 100, Max = 100, Color = Button, Size = 2.2f };
            Guard(click = new Timed(2.7f), Core);
        }

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? 1f : -1f, pace = Halved ? 1.5f : 1f;
            notes = !notes;
            if (notes)
            {
                // Record: a sweep, a check, back a little, and on round.
                float[] turns = Halved ? new[] { 2.2f * way, -1.3f * way, 3.4f * way } : new[] { 2.4f * way, -1.5f * way, 2.9f * way };
                float first = G.Player.Angle - 1.2f * way;
                windTo = 5f * way;
                TapeSweep play = Put(TapeSweep.Create(G.HazardRoot, CurrentZ - 2f, first, turns, 1.7f, false, 1));
                yield return Until(play);
                yield return Click();
                windTo = -9f * way;
                yield return Until(Put(TapeSweep.Create(G.HazardRoot, CurrentZ - 2f, first + Mathf.PI, turns, 1.7f * pace, true, Halved ? 2 : 1)));
            }
            else
            {
                float from = G.Player.Angle, step = 0.72f * way;
                float[] tune = { 0f, 1f, 2f, 1f, 3f, 4f };
                windTo = 5f * way;
                for (int i = 0; i < tune.Length; i++) { Stamp(from + step * tune[i], i); yield return Wait(0.62f); }
                yield return Wait(1.1f);
                yield return Click();
                windTo = -9f * way;
                for (int i = tune.Length - 1; i >= 0; i--) { Stamp(from + Mathf.PI + step * tune[i], i); if (Halved) Stamp(from + step * tune[i] + Mathf.PI * 1.55f, i); yield return Wait(0.62f / Mathf.Min(1.25f, pace)); }
                yield return Wait(1.1f);
            }
            windTo = 0f;
            yield return AimedBurst(() => reels[Random.Range(0, 2)].position, Halved ? 6 : 4, 0.14f, 15f);
            yield return Wait(0.8f);
        }

        T Put<T>(T h) where T : Hazard { G.AddHazard(h); return h; }

        void Stamp(float angle, int note)
        {
            Column(angle, 0.3f, new Color(1f, 0.34f, 0.1f), 0.95f, 0.4f, true);
            AudioHub.I.Play(Sfx.Ping, 0.6f, 0.6f + 0.13f * note);
        }

        /// <summary>Everything stops. The button comes up.</summary>
        IEnumerator Click()
        {
            wind = windTo = 0f;
            AudioHub.I.Play(Sfx.Flick, 1f, 0.5f);
            AudioHub.I.Play(Sfx.Hit, 0.7f, 1.4f);
            Juice.I.Shake(0.08f);
            float open = Halved ? 2.5f : 2.8f;
            click.Show(open);
            yield return Wait(open + 0.15f);
            AudioHub.I.Play(Sfx.Flick, 1f, 0.8f);
        }

        protected override void OnHalved() => angry = 1f;

        protected override IEnumerator HalfTime()
        {
            // It chatters both ways at once: the lids come down over its eyes.
            Warn();
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { windTo = 14f * Mathf.Sign(Mathf.Sin(t * 16f)); wind = windTo; Juice.I.Shake(0.03f); yield return null; }
            windTo = 0f;
        }

        protected override void Pose(float dt)
        {
            if (State == St.Dying) { Thread(dt); return; }
            CoreOpen = click.Open(Core);
            up = Mathf.MoveTowards(up, CoreOpen ? 1f : 0f, dt * 7f);
            Core.T.localPosition = new Vector3(0f, -R * 0.4f, Mathf.Lerp(-0.3f, -1.7f, up));
            Core.T.localScale = Vector3.one * (1f + 0.35f * up);
            wind = Mathf.MoveTowards(wind, windTo, dt * 22f);
            wound = Mathf.Clamp(wound + wind * 0.012f * dt, 0.15f, 0.85f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                lids[i].localRotation = Quaternion.Euler(0f, 0f, -s * Mathf.Lerp(-7f, 17f, angry));
                lids[i].localPosition = Vector3.MoveTowards(lids[i].localPosition, new Vector3(lids[i].localPosition.x, R * (0.63f - 0.13f * angry), -1.3f), dt * 3f);
            }
            for (int i = 0; i < bars.Length; i++)
            {
                float loud = Mathf.Abs(wind) * 0.1f * (0.3f + Mathf.Abs(Mathf.Sin(Time.time * (9f + i * 2.3f) + i)));
                bars[i].localScale = new Vector3(1f, Mathf.Clamp(0.15f + loud, 0.15f, 1.3f), 1f);
            }
            for (int i = 0; i < digits.Count; i++) digits[i].localScale = new Vector3(1f, Mathf.Abs(wind) > 1f && Mathf.Repeat(Time.time * (3f + i * 2f), 1f) < 0.4f ? 0.5f : 1f, 1f);
            Thread(dt);
        }

        /// <summary>Reels turned, the tape on each as deep as is wound there, and the ribbon drawn between them.</summary>
        void Thread(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                reels[i].Rotate(0f, 0f, -wind * 60f * dt);
                float r = R * Mathf.Lerp(0.12f, 0.32f, i == 0 ? wound : 1f - wound);
                spools[i].localScale = new Vector3(r, r, 1f);
                float s = i == 0 ? -1f : 1f;
                Lay(ribbon[i], new Vector3(R * 0.46f * s - r * s * 0.7f, R * 0.2f - r * 0.7f, -0.7f), new Vector3(R * 0.2f * s, -R * 0.1f, -1f));
            }
            Lay(ribbon[2], new Vector3(-R * 0.2f, -R * 0.1f, -1f), new Vector3(R * 0.2f, -R * 0.1f + 0.1f * Mathf.Sin(Time.time * 30f) * Mathf.Clamp01(Mathf.Abs(wind)), -1f));
        }

        static void Lay(Transform t, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            t.localPosition = (a + b) * 0.5f;
            t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            t.localScale = new Vector3(d.magnitude, 0.42f, 0.12f);
        }

        /// <summary>The tape runs off its reel and away in loops. The empty reels flap round, slower; there is hiss, and the lamps go
        /// one by one; then not even hiss, and it sinks back into the dark with its eyes shut.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Core.T.gameObject.SetActive(false);
            const int n = 46;
            var loose = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                loose[i] = Slab(transform, new Vector3(1.05f, 0.4f, 0.1f), Vector3.zero, Tape);
                loose[i].GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(new Color(0.6f, 0.28f, 0.12f), 0.5f);
                loose[i].gameObject.SetActive(false);
            }
            float w0 = wound;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                float e = t / 3.4f;
                wind = Mathf.Lerp(16f, 0f, e * e);
                wound = Mathf.Lerp(w0, 0f, Mathf.Clamp01(e * 1.5f));
                // One long ribbon, thrown off the left reel, curling as it goes and drifting up and away.
                for (int i = 0; i < n; i++)
                {
                    float s = t * 11f - i * 0.5f;
                    if (s < 0f) continue;
                    if (!loose[i].gameObject.activeSelf) loose[i].gameObject.SetActive(true);
                    Vector3 p = Curl(s), q = Curl(s + 0.6f);
                    loose[i].localPosition = p;
                    loose[i].localRotation = Quaternion.LookRotation(q - p) * Quaternion.Euler(0f, 90f, 0f);
                    float thin = Mathf.Clamp01((Mathf.Min(i, n - 1 - i) + 0.3f) / 5f);        // to a point at both ends
                    loose[i].localScale = new Vector3(1f, thin, 1f) * Mathf.Clamp01((26f - s) / 5f);
                }
                if (Mathf.Repeat(t * Mathf.Lerp(13f, 3f, e), 1f) < Time.deltaTime * 8f) AudioHub.I.Play(Sfx.Flick, 0.5f * (1f - e), 0.5f);
                if (Random.value < 0.6f * (1f - e)) Effects.I.Sparks(CentrePos + new Vector3(R * 0.65f + Random.Range(-1f, 1f), -R * 0.36f, -1.6f), new Color(0.7f, 0.7f, 0.75f), 1);
                foreach (Transform b in bars) b.localScale = new Vector3(1f, (1f - e) * Random.Range(0.1f, 0.5f), 1f);
                yield return null;
            }
            wind = 0f;
            foreach (Transform l in loose) l.gameObject.SetActive(false);
            Material off = Look.Lit(new Color(0.1f, 0.09f, 0.1f));
            foreach (Transform d in digits) { d.GetComponent<MeshRenderer>().sharedMaterial = off; AudioHub.I.Play(Sfx.Ping, 0.3f, 0.4f); yield return Wait(0.16f); }
            foreach (Transform b in bars) b.GetComponent<MeshRenderer>().sharedMaterial = off;
            Vector3[] lid = { lids[0].localPosition, lids[1].localPosition };
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t);
                for (int i = 0; i < 2; i++)
                {
                    lids[i].localPosition = lid[i] + new Vector3(0f, -R * 0.3f * e, -0.3f);
                    lids[i].localRotation = Quaternion.identity;
                    lids[i].localScale = new Vector3(1f, 1f + 4.4f * e, 1f);
                }
                yield return null;
            }
            for (float t = 0f; t < 2f; t += Time.deltaTime) { CurrentZ = Z + 104f * Mathf.Pow(t / 2f, 2.4f); yield return null; }
        }

        Vector3 Curl(float s) => new Vector3(-R * 0.46f + s * 0.42f - 2.4f * (1f - Mathf.Cos(s * 0.75f)) * Mathf.Min(1f, s * 0.12f), R * 0.5f + s * 0.26f + 2.4f * Mathf.Sin(s * 0.75f) * Mathf.Min(1f, s * 0.12f), -1.4f - s * 0.22f);
    }

    /// <summary>
    /// A stiff length of tape from the middle out through the ring, swept round it by turns, with a stop between. Rewound, it
    /// makes the same moves last to first, each the other way. Solid.
    /// </summary>
    public sealed class TapeSweep : Standing
    {
        const float Half = 0.085f, Rest = 0.45f, Other = 2.2f;
        float first, rate, fromZ, total;
        float[] turns;
        bool rewound;
        int arms, said = -1;
        Transform model;

        public static TapeSweep Create(Transform parent, float fromZ, float first, float[] turns, float rate, bool rewound, int arms)
        {
            float total = 0f;
            foreach (float t in turns) total += Mathf.Abs(t) / rate + Rest;
            TapeSweep s = New<TapeSweep>(parent, rewound ? "Tape Rewound" : "Tape Played", 1.25f, total, true);
            s.first = first; s.turns = turns; s.rate = rate; s.fromZ = fromZ; s.total = total; s.rewound = rewound; s.arms = arms;
            s.model = new GameObject("Model").transform;
            s.model.SetParent(s.transform, false);
            Material tape = Look.Lit(new Color(0.62f, 0.3f, 0.13f), 0.5f), hot = Look.Glow(new Color(1f, 0.14f, 0.08f), 2.3f), line = Look.Lit(new Color(0.25f, 0.1f, 0.05f), 0.2f);
            for (int k = 0; k < arms; k++)
            {
                Transform on = new GameObject("Tape").transform;
                on.SetParent(s.model, false);
                on.localRotation = Quaternion.Euler(0f, 0f, k * Other * Mathf.Rad2Deg);
                // A ribbon that ripples: slats, each tipped a little against the next, and a notch cut in its end.
                for (int i = 0; i < 9; i++)
                    MeshKit.Child(on, "Slat", MeshKit.Box(new Vector3(0.128f, 0.15f, 0.03f)), i % 2 == 0 ? tape : line, new Vector3(0.24f + 0.125f * i, 0f, 0.02f * Mathf.Sin(i * 1.4f)), new Vector3(0f, 14f * Mathf.Sin(i * 1.4f), 0f));
                for (int e = -1; e <= 1; e += 2)
                {
                    MeshKit.Child(on, "Edge", MeshKit.Box(new Vector3(1.12f, 0.022f, 0.05f)), hot, new Vector3(0.74f, 0.082f * e, -0.02f), Vector3.zero);
                    MeshKit.Child(on, "End", MeshKit.Pyramid(4, 0.05f, 0.14f), hot, new Vector3(1.3f, 0.05f * e, 0f), new Vector3(0f, 0f, -90f));
                }
            }
            s.Draw(0f);
            return s;
        }

        float AngleAt(float at)
        {
            float u = Mathf.Clamp(at - WarnTime, 0f, total);
            if (rewound) u = total - u;
            float a = first;
            for (int i = 0; i < turns.Length; i++)
            {
                float t = Mathf.Abs(turns[i]) / rate;
                // The stop comes before the move played forwards, and after it played back.
                a += turns[i] * Tunnel.EaseInOut((u - Rest) / t);
                u -= t + Rest;
                if (u <= 0f) break;
            }
            return a;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), w = Half + Mathf.Atan(hull / Mathf.Max(0.1f, r));
            if (r < 0.2f) return true;
            for (int k = 0; k < arms; k++) if (Mathf.Abs(Tunnel.Delta(AngleAt(at) + k * Other, a)) < w) return true;
            return false;
        }

        // It sweeps nearly all the ring in turn: the answer is to keep opposite it, not to find a still place.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.3f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float safe = AngleAt(Mathf.Max(Age, WarnTime) + 0.2f) + (arms == 1 ? Mathf.PI : Other + (Tunnel.TwoPi - Other) * 0.5f);
            return angle + Mathf.Clamp(Tunnel.Delta(angle, safe), -1.3f, 1.3f);
        }

        protected override void Draw(float dt)
        {
            Carry(model, fromZ);
            float a = AngleAt(Age);
            model.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            int beat = Mathf.FloorToInt(Mathf.Max(0f, Age - WarnTime) / 0.3f);
            if (!Live || beat == said) return;
            said = beat;
            AudioHub.I.Play(Sfx.Flick, 0.3f, rewound ? 1.7f - 0.05f * beat : 0.6f + 0.05f * beat);
        }
    }

    // ================================================================ 95

    /// <summary>
    /// Stage 95: a tall thin figure of pale light with no face, a cloak of falling sparks, and one long arm on a crank. He winds
    /// the distance: a file of measuring gates comes in by one, goes out by one, comes in by two, through the ring each time.
    /// He lets go only to look over his shoulder for whoever is late, and then the light in his chest shows.
    /// </summary>
    public sealed class LastWinder : KitBoss
    {
        static readonly Color Skin0 = new Color(0.66f, 0.78f, 1f), Robe = new Color(0.3f, 0.38f, 0.66f), Brass = new Color(1f, 0.74f, 0.28f), Star = new Color(1f, 0.62f, 0.06f), Hot = new Color(1f, 0.22f, 0.06f);
        const int Sparks = 54;
        Transform figure, head, upper, fore, hand, wheel, knob, crank, idle;
        readonly Transform[] sparks = new Transform[Sparks];
        Timed away;
        WoundGates gates;
        float turn, look, grip = 1f, loose;
        Vector3 Hub => new Vector3(R * 0.62f, -R * 0.12f, -1.2f);

        protected override float Uptime => 0.24f;

        protected override void Build()
        {
            Body.Radius = R * 0.6f;
            figure = new GameObject("Figure").transform;
            figure.SetParent(Hull, false);
            // Robe: one long spike of cloth, hung from the shoulders and never quite reaching a floor.
            MeshKit.Child(figure, "Robe", MeshKit.Pyramid(7, R * 0.34f, R * 1.95f), Look.Lit(Robe, 0.45f), new Vector3(0f, -R * 1.15f, 0.4f), Vector3.zero).transform.localScale = new Vector3(1f, 1f, 0.6f);
            for (int i = -2; i <= 2; i++) Rod(figure, new Vector3(0.05f * R * i, R * 0.55f, -0.35f), new Vector3(0.125f * R * i, -R * 1.18f, -0.75f + 0.12f * i * i), 0.09f, Skin0, 0.9f);
            Rod(figure, new Vector3(-R * 0.3f, R * 0.56f, 0f), new Vector3(R * 0.3f, R * 0.6f, 0f), 0.42f, Skin0);
            Rod(figure, new Vector3(0f, R * 0.5f, 0f), new Vector3(0f, R * 0.95f, 0f), 0.2f, Skin0);
            idle = new GameObject("Idle Arm").transform;
            idle.SetParent(figure, false);
            idle.localPosition = new Vector3(-R * 0.27f, R * 0.56f, 0f);
            Rod(idle, Vector3.zero, new Vector3(-R * 0.12f, -R * 0.55f, -0.2f), 0.2f, Skin0);
            Rod(idle, new Vector3(-R * 0.12f, -R * 0.55f, -0.2f), new Vector3(-R * 0.07f, -R * 1.02f, -0.5f), 0.15f, Skin0);
            for (int i = 0; i < 3; i++) Rod(idle, new Vector3(-R * 0.07f, -R * 1f, -0.5f), new Vector3(-R * (0.1f - 0.03f * i), -R * 1.18f, -0.6f), 0.06f, Skin0);
            head = new GameObject("Head").transform;
            head.SetParent(figure, false);
            head.localPosition = new Vector3(0f, R * 1.06f, 0f);
            MeshKit.Child(head, "Face", MeshKit.Ico(1f, 1), Look.Lit(new Color(0.85f, 0.92f, 1f), 0.75f), Vector3.zero, Vector3.zero).transform.localScale = new Vector3(R * 0.12f, R * 0.19f, R * 0.12f);
            MeshKit.Child(head, "Light", Look.HaloCard, Look.Halo(Skin0, 0.55f), new Vector3(0f, 0f, 0.9f), Vector3.zero, R * 0.9f);
            // The crank: a brass wheel with nothing behind it.
            crank = new GameObject("Crank").transform;
            crank.SetParent(Hull, false);
            crank.localPosition = Hub;
            wheel = new GameObject("Wheel").transform;
            wheel.SetParent(crank, false);
            Band(wheel, R * 0.24f, R * 0.29f, 0.5f, Brass);
            Spokes(wheel, 5, R * 0.05f, R * 0.25f, 0.24f, Brass);
            Drum(wheel, 8, R * 0.075f, 0.7f, Brass, -0.1f);
            Studs(wheel, 10, R * 0.265f, 0.22f, Star, -0.3f, 1.2f);
            knob = Rod(wheel, new Vector3(R * 0.26f, 0f, -0.2f), new Vector3(R * 0.26f, 0f, -1.5f), 0.26f, new Color(0.6f, 0.32f, 0.16f));
            upper = Rod(Hull, Vector3.zero, Vector3.forward, 0.24f, Skin0);
            fore = Rod(Hull, Vector3.zero, Vector3.forward, 0.18f, Skin0);
            hand = MeshKit.Child(Hull, "Hand", MeshKit.Octa(0.42f, 0.3f, 0.3f), Look.Lit(Skin0, 0.6f), Vector3.zero, Vector3.zero).transform;
            for (int i = 0; i < Sparks; i++) sparks[i] = MeshKit.Child(Hull, "Spark", MeshKit.Octa(0.055f, 0.42f, 0.055f), Look.Glow(i % 3 == 0 ? Brass : Skin0, 1.5f), Vector3.zero, Vector3.zero).transform;
            Heart("Light", 100, Star, R * 0.13f, -1.4f);
            Guard(away = new Timed(3.3f), Core);
            Pose(0f);
        }

        static Transform Rod(Transform on, Vector3 a, Vector3 b, float wide, Color color, float glow = 0f)
        {
            Transform t = MeshKit.Child(on, "Rod", MeshKit.Octa(1f, 1f, 1f), glow > 0f ? Look.Glow(color, glow) : Look.Lit(color, 0.45f), Vector3.zero, Vector3.zero).transform;
            Span(t, a, b, wide);
            return t;
        }

        static void Span(Transform t, Vector3 a, Vector3 b, float wide)
        {
            t.localPosition = (a + b) * 0.5f;
            if ((b - a).sqrMagnitude > 0.0001f) t.localRotation = Quaternion.LookRotation(b - a);
            t.localScale = new Vector3(wide, wide, (b - a).magnitude * 0.55f);
        }

        // In, out, in by two: +1 brings the next gate through the ring, -1 takes the last one back out again.
        static readonly int[][] Windings = { new[] { 1, -1, 1, 1 }, new[] { 1, 1, -1, 1, 1 }, new[] { 1, -1, 1, 1, -1, 1 } };

        protected override IEnumerator Round()
        {
            int[] moves = Windings[Halved ? Random.Range(1, 3) : Random.Range(0, 2)];
            gates = WoundGates.Create(G.HazardRoot, G.Player.Angle, moves, Halved ? 1.15f : 1.35f, Halved ? 0.42f : 0f, Skin0, Hot);
            G.AddHazard(gates);
            yield return Until(gates);
            gates = null;
            // He lets go, and looks over his shoulder.
            away.Show(3.4f);
            AudioHub.I.Play(Sfx.Ping, 0.6f, 0.5f);
            yield return Wait(1.3f);
            if (Halved) StartCoroutine(Bunched(9));
            yield return Wait(2.4f);
            yield return Bunched(Halved ? 9 : 7);
            yield return Wait(1.2f);
        }

        /// <summary>Shots let go one after another that crowd together on the way, and all arrive at once.</summary>
        IEnumerator Bunched(int count)
        {
            float at = G.Player.Angle, all = 2.3f, every = 0.15f, step = 0.21f, side = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                Vector3 from = CentrePos + new Vector3(R * 0.6f, 0f, -2f);
                float left = all - i * every;
                G.Shots.FireEnemy(from, at + side * step * (i - (count - 1) * 0.5f), (from.magnitude + 2f) / left, 1.2f);
                AudioHub.I.Play(Sfx.Flick, 0.4f, 0.7f + 0.08f * i);
                yield return Wait(every);
            }
        }

        protected override void OnHalved() { foreach (Transform s in sparks) s.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Hot, 1.6f); }

        protected override IEnumerator HalfTime()
        {
            // He winds himself: out to where you can hardly see him, and then he is right there.
            Warn();
            loose = 9f;
            yield return Glide(0.9f, 0f, 0f, 62f);
            yield return Wait(0.45f);
            loose = -30f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.3f);
            yield return Glide(0.28f, 0f, 0f, 9f);
            Juice.I.Shake(0.5f);
            loose = 0f;
            yield return Wait(0.5f);
            yield return Home(0.9f);
        }

        protected override void Pose(float dt)
        {
            if (State == St.Dying) { Cloak(dt, 1f); return; }
            CoreOpen = away.Open(Core);
            look = Mathf.MoveTowards(look, CoreOpen ? 1f : 0f, dt * 3f);
            grip = 1f - Tunnel.EaseInOut(look);
            float winding = gates != null ? gates.Winding : 0f;
            turn -= (winding * 9f + loose + (gates == null ? 0.4f * grip : 0f)) * dt;
            if (gates != null && State == St.Fight) CurrentZ = Z - 1.4f * winding;        // even he is a little nearer, or further
            float e = Tunnel.EaseInOut(look);
            figure.localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(Time.time * 0.7f) + 5f * winding - 6f * e);
            head.localRotation = Quaternion.Euler(-12f * e, 105f * e, 16f * e);
            head.localPosition = new Vector3(-R * 0.09f * e, R * 1.06f, 0.2f * e);
            idle.localRotation = Quaternion.Euler(0f, 0f, -42f * e + 3f * Mathf.Sin(Time.time));
            wheel.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
            Core.T.localPosition = new Vector3(0f, R * 0.34f, -1.3f);
            Arm();
            Cloak(dt, 1f);
        }

        void Arm()
        {
            Vector3 shoulder = figure.localRotation * new Vector3(R * 0.27f, R * 0.58f, 0f);
            Vector3 on = Hub + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f) * R * 0.26f + new Vector3(0f, 0f, -1.3f);
            Vector3 off = shoulder + new Vector3(R * 0.42f, R * 0.18f, -1f);
            Vector3 to = Vector3.Lerp(off, on, grip), mid = (shoulder + to) * 0.5f;
            Vector3 elbow = mid + new Vector3(R * 0.2f, R * 0.2f, -0.3f);
            Span(upper, shoulder, elbow, 0.24f);
            Span(fore, elbow, to, 0.18f);
            hand.localPosition = to;
        }

        float fell;
        /// <summary>The cloak: sparks that run off his shoulders and down, drawn in and out as he winds.</summary>
        void Cloak(float dt, float full)
        {
            fell += dt * (0.32f + (gates != null ? 0.9f * gates.Winding : 0f));
            for (int i = 0; i < Sparks; i++)
            {
                float u = Mathf.Repeat(fell + i * 0.618f, 1f), x = Mathf.Repeat(i * 0.3819f, 1f) * 2f - 1f;
                float wide = R * Mathf.Lerp(0.3f, 0.62f, u);
                sparks[i].localPosition = new Vector3(x * wide + 0.25f * Mathf.Sin(u * 9f + i), R * Mathf.Lerp(0.62f, -1.35f, u * u * 0.4f + u * 0.6f), 1f + 0.5f * Mathf.Cos(x * 3f));
                sparks[i].localRotation = Quaternion.Euler(0f, 0f, x * 14f * u);
                sparks[i].localScale = Vector3.one * (full * Mathf.Sin(Mathf.Clamp01(u * 1.02f) * Mathf.PI));
            }
        }

        /// <summary>He takes the handle off the crank and holds it out. It comes up the lane to you, and there is nothing on the end of
        /// it. He goes, from the feet up, and he isn't sad.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Core.T.gameObject.SetActive(false);
            foreach (Transform s in sparks) s.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Brass, 1.5f);
            float look0 = look, turn0 = turn;
            // The hand finds the handle again, and the wheel comes to rest.
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 0.9f);
                look = Mathf.Lerp(look0, 0f, e); grip = 1f - look;
                head.localRotation = Quaternion.Euler(-12f * look + 10f * e, 105f * look, 16f * look);
                turn = Mathf.Lerp(turn0, turn0 - 0.6f, e);
                wheel.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
                Arm();
                yield return null;
            }
            AudioHub.I.Play(Sfx.Flick, 1f, 0.6f);
            Transform gift = new GameObject("Handle").transform;
            gift.SetParent(transform, true);
            gift.position = knob.position;
            Rod(gift, new Vector3(0f, 0f, -0.75f), new Vector3(0f, 0f, 0.75f), 0.3f, new Color(0.7f, 0.38f, 0.18f));
            Drum(gift, 8, 0.3f, 0.22f, Brass, 0.75f);
            MeshKit.Child(gift, "Shank", MeshKit.Prism(8, 0.13f, 0.7f), Look.Lit(Brass, 0.4f), new Vector3(0f, 0f, 1.15f), Vector3.zero);
            knob.gameObject.SetActive(false);
            Vector3 from = gift.position, mid = new Vector3(0f, -1.6f, -4f);
            Vector3 shoulder = figure.localRotation * new Vector3(R * 0.27f, R * 0.58f, 0f), hand0 = hand.localPosition;
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 1.8f);
                Vector3 to = Vector3.Lerp(hand0, new Vector3(R * 0.12f, R * 0.05f, -4.5f), Tunnel.EaseInOut(t / 0.9f)), elbow = (shoulder + to) * 0.5f + new Vector3(R * 0.12f, -R * 0.05f, 0f);
                Span(upper, shoulder, elbow, 0.24f); Span(fore, elbow, to, 0.18f);
                hand.localPosition = to;
                Vector3 held = Hull.TransformPoint(to + new Vector3(0f, 0f, -0.6f));
                gift.position = t < 0.9f ? Vector3.Lerp(from, held, Tunnel.EaseInOut(t / 0.9f)) : Vector3.Lerp(held, mid, Tunnel.EaseInOut((t - 0.9f) / 0.9f));
                gift.rotation = Quaternion.Euler(0f, 90f * e, 25f * e);
                yield return null;
            }
            AudioHub.I.Play(Sfx.ExtraLife, 0.7f, 0.8f);
            // From the feet up; the head last.
            var all = new List<MeshRenderer>(Hull.GetComponentsInChildren<MeshRenderer>());
            all.RemoveAll(r => Array.IndexOf(sparks, r.transform) >= 0);
            all.Sort((x, y) => x.bounds.center.y.CompareTo(y.bounds.center.y));
            Transform robe = figure.GetChild(0);
            Vector3 robeAt = robe.localPosition, robeSize = robe.localScale;
            all.Remove(robe.GetComponent<MeshRenderer>());
            int gone = 0;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                float e = Mathf.Clamp01(t / 2.2f);
                robe.localScale = new Vector3(robeSize.x * (1f - e), robeSize.y * (1f - e), robeSize.z);
                robe.localPosition = robeAt + new Vector3(0f, R * 1.7f * e, 0f);
                Effects.I.Sparkle(CentrePos + new Vector3(Random.Range(-0.3f, 0.3f) * R, Mathf.Lerp(-R * 1.1f, R * 1.1f, e), -1f), Random.value < 0.5f ? Brass : Skin0, 1, 1.1f);
                for (; gone < Mathf.FloorToInt(all.Count * e); gone++)
                {
                    Effects.I.Sparkle(all[gone].transform.position, Skin0, 3, 1f);
                    all[gone].enabled = false;
                    if (gone % 5 == 0) AudioHub.I.Play(Sfx.Ping, 0.4f, 0.8f + 0.8f * e);
                }
                gift.position = mid + new Vector3(0f, 0.15f * Mathf.Sin(t * 2f), 0f);
                gift.rotation = Quaternion.Euler(0f, 90f + 50f * t, 25f);
                foreach (Transform s in sparks) s.gameObject.SetActive(s.localPosition.y > Mathf.Lerp(-R * 1.4f, R, e));
                yield return null;
            }
            foreach (Transform s in sparks) s.gameObject.SetActive(false);
            yield return Wait(0.7f);
            Effects.I.Sparkle(gift.position, Brass, 24, 1.4f);
            AudioHub.I.Play(Sfx.Ping, 0.8f, 1.2f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { gift.localScale = Vector3.one * (1f - t / 0.4f); yield return null; }
            gift.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// The Last Winder's gates: solid rings marked off like a rule, each with one way through, hung one behind another down the
    /// lane. They don't fly; he winds the lane, and one comes in through the ring, or the last one goes back out. The next to
    /// move burns before it does. Where everything will be is settled from the start.
    /// </summary>
    public sealed class WoundGates : Hazard
    {
        sealed class Ring { public Transform T; public float Gap; public MeshRenderer[] Edges; public MeshRenderer Rule; }
        const float Apart = 11f, Arrive = 1.7f, Inner = 0.6f, Outer = 1.28f, GapHalf = 0.5f, Swing = 0.42f, Leave = 1.3f, Deep = 0.75f;
        readonly List<Ring> rings = new List<Ring>();
        int[] moves;
        float every, drift, age, end;
        int moved;
        Color hot;

        /// <summary>-1 to 1: how hard he is winding now, out or in; it swings the other way a little first.</summary>
        public float Winding { get; private set; }

        public static WoundGates Create(Transform parent, float ship, int[] moves, float every, float drift, Color pale, Color hot)
        {
            var go = new GameObject("Wound Gates");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<WoundGates>();
            g.moves = moves; g.every = every; g.drift = drift; g.hot = hot;
            g.end = Arrive + moves.Length * every + 0.35f;
            int most = 0, at = 0;
            foreach (int m in moves) { at += m; most = Mathf.Max(most, at); }
            float gap = ship, way = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i <= most; i++)
            {
                gap += way * (1.35f + 0.5f * (i % 2));
                if (i % 2 == 1) way = -way;
                g.rings.Add(Build(go.transform, gap, i, pale, hot));
            }
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.7f);
            g.Draw();
            return g;
        }

        static readonly Color Slate = new Color(0.3f, 0.38f, 0.66f);

        static Ring Build(Transform on, float gap, int number, Color pale, Color hot)
        {
            Transform t = new GameObject("Gate").transform;
            t.SetParent(on, false);
            var edges = new List<MeshRenderer>();
            float from = GapHalf, sweep = Tunnel.TwoPi - GapHalf * 2f;
            Material mark = Look.Lit(pale, 0.7f), edge = Look.Glow(hot, 2.4f);
            MeshRenderer rule = MeshKit.Child(t, "Rule", MeshKit.Arc(Inner, Outer, from, sweep, 40, 0.12f), Look.Lit(Slate, 0.12f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            // Marked off like a rule: a long stroke every fifth.
            for (int i = 1; i < 40; i++)
            {
                float a = from + sweep * i / 40f, len = i % 5 == 0 ? 0.34f : 0.17f, r = Outer - 0.05f - len * 0.5f;
                MeshKit.Child(t, "Mark", MeshKit.Box(new Vector3(len, 0.02f, 0.03f)), mark, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.07f), new Vector3(0f, 0f, a * Mathf.Rad2Deg));
            }
            foreach (float r in new[] { Inner, Outer }) edges.Add(MeshKit.Child(t, "Rim", MeshKit.Arc(r - 0.018f, r + 0.018f, from, sweep, 40, 0.06f), edge, new Vector3(0f, 0f, -0.06f), Vector3.zero).GetComponent<MeshRenderer>());
            for (int s = -1; s <= 1; s += 2)
            {
                float a = GapHalf * s, r = (Inner + Outer) * 0.5f;
                edges.Add(MeshKit.Child(t, "Post", MeshKit.Box(new Vector3(Outer - Inner, 0.05f, 0.16f)), edge, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.03f), new Vector3(0f, 0f, a * Mathf.Rad2Deg)).GetComponent<MeshRenderer>());
            }
            return new Ring { T = t, Gap = gap, Edges = edges.ToArray(), Rule = rule };
        }

        /// <summary>How many gates have been wound in by then.</summary>
        float Wound(float at)
        {
            float w = 0f;
            for (int i = 0; i < moves.Length; i++) w += moves[i] * Tunnel.EaseInOut((at - (Arrive + (i + 1) * every - Swing)) / Swing);
            return w;
        }

        float ZAt(int i, float at)
        {
            float z = (i + 0.5f - Wound(at)) * Apart, inFrom = 1f - Tunnel.EaseOut(at / Arrive), gone = Mathf.Max(0f, at - end) / Leave;
            z += 135f * inFrom * inFrom;
            // Done with: those that are through go on past, the rest are wound right out.
            return at <= end ? z : z < 0f ? z - 26f * gone : z + 140f * gone * gone;
        }

        float GapAt(int i, float at) => rings[i].Gap + drift * (i % 2 == 0 ? 1f : -1f) * Mathf.Sin(at * 0.9f);

        bool Blocks(int i, float at, Vector2 p, float hull)
        {
            float r = p.magnitude;
            if (r < Inner - hull || r > Outer + hull) return false;
            return Mathf.Abs(Tunnel.Delta(GapAt(i, at), Mathf.Atan2(p.y, p.x))) > GapHalf - Mathf.Atan(hull * 0.8f / Mathf.Max(0.1f, r));
        }

        public override void Tick(float dt, Game game)
        {
            float was = age;
            age += dt;
            PlayerShip ship = game.Player;
            if (ship.Alive)
                for (int i = 0; i < rings.Count; i++)
                {
                    float a = ZAt(i, was) - ship.Position.z, b = ZAt(i, age) - ship.Position.z;
                    if (Mathf.Min(a, b) > Deep || Mathf.Max(a, b) < -Deep) continue;
                    if (Blocks(i, age, (Vector2)ship.Position / Tunnel.RingRadius, HullHalf / Tunnel.RingRadius)) { game.PlayerCrash(); break; }
                }
            // His arm: a draw back, then the pull.
            Winding = 0f;
            for (int i = 0; i < moves.Length; i++)
            {
                float t = age - (Arrive + (i + 1) * every - Swing);
                if (t > -0.35f && t < 0f) Winding = -0.25f * moves[i] * Mathf.Sin((t + 0.35f) / 0.35f * Mathf.PI);
                else if (t >= 0f && t < Swing) Winding = moves[i] * Mathf.Sin(t / Swing * Mathf.PI);
                if (t >= 0f && moved == i)
                {
                    moved++;
                    AudioHub.I.Play(Sfx.WallPass, 0.9f, moves[i] > 0 ? 0.8f : 1.25f);
                    Juice.I.Kick(moves[i] > 0 ? 7f : -7f);
                    Juice.I.Shake(0.12f);
                }
            }
            Draw();
            if (age > end + Leave) Remove();
        }

        /// <summary>The gate that the next winding will take through the ring; -1 when he is done.</summary>
        int Next(float at)
        {
            int k = Mathf.Clamp(Mathf.FloorToInt((at - Arrive) / every), 0, moves.Length);
            if (k >= moves.Length) return -1;
            int w = 0;
            for (int i = 0; i < k; i++) w += moves[i];
            return moves[k] > 0 ? w : w - 1;
        }

        void Draw()
        {
            int next = Next(age);
            float beat = Mathf.Repeat(Mathf.Max(0f, age - Arrive) / every, 1f), flash = 0.65f + 0.35f * Mathf.Sin(beat * beat * 40f);
            for (int i = 0; i < rings.Count; i++)
            {
                float z = ZAt(i, age);
                Ring r = rings[i];
                r.T.position = new Vector3(0f, 0f, z);
                r.T.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
                r.T.localRotation = Quaternion.Euler(0f, 0f, GapAt(i, age) * Mathf.Rad2Deg);
                float bright = (i == next ? 2.6f * flash : 0.55f) * PassDim(z);
                // One that has gone through hangs dim behind you, so it doesn't fill the view.
                float near = Mathf.Lerp(0.28f, 1f, Mathf.Clamp01((z + 5f) / 5f));
                Look.Fade(r.Rule, Slate * near, Slate * (0.12f * near), 0.999f);
                foreach (MeshRenderer m in r.Edges) Look.Fade(m, hot * bright, Color.black, 0.999f);
            }
        }

        public override bool Threatens(float angle, float within)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float t = age; t <= age + within; t += 0.035f)
                for (int i = 0; i < rings.Count; i++)
                    if (Mathf.Abs(ZAt(i, t)) < Deep + 0.4f && Blocks(i, t, p, HullHalf / Tunnel.RingRadius + 0.02f)) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (int i = 0; i < rings.Count; i++)
            {
                float at = ZAt(i, age);
                if (prevZ > at || z < at || !Blocks(i, age, p, 0.01f)) continue;
                Effects.I.Sparks(Tunnel.Point(angle, at), hot, 2);
                return true;
            }
            return false;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
