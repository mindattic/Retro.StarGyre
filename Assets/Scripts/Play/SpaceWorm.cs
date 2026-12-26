using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The endless worm's body as it dives past (RSG-T65, RSG-T66): the very rings and head of the boss at the end of the stage
    /// (WormHead.Likeness, RSG-T255). Some rings are pods: the plates of the back hinge apart over a nest of tentacles and a
    /// flashing weak spot.
    /// </summary>
    public static class WormKit
    {
        public static readonly Color Sheen = new Color(0.62f, 0.55f, 0.5f);
        public static readonly Color Flesh = new Color(0.62f, 0.2f, 0.26f);
        public static readonly Color Spot = new Color(0.72f, 1f, 0.32f);
        public const float Radius = 2.1f;      // a segment's body radius
        public const float Spacing = 3.4f;     // distance between segment centres along the body
        const float Size = 1.6f;

        public sealed class Segment
        {
            public Transform T, Left, Right, Nest, WeakSpot;
            public readonly Transform[] Arms = new Transform[6], Legs = new Transform[2];
            public MeshRenderer SpotR;
            public bool Pod;
        }

        static Transform Copy(string part, Transform on, float size)
        {
            Transform t = Object.Instantiate(WormHead.Likeness().Find(part), on);
            t.name = part;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one * size;
            return t;
        }

        public static Transform Head(Transform parent) => Copy("Head", parent, 1.55f);

        /// <summary>Build one segment under parent, local +Z the way it swims. A pod's back opens.</summary>
        public static Segment Build(Transform parent, string name, int variant, bool pod)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var s = new Segment { T = root, Pod = pod };
            Transform ring = Copy(pod ? "Pod" : "Ring" + (1 + (variant * 5 + variant / 4) % 3), root, Size * (1f + 0.06f * Mathf.Sin(variant * 2.3f)));
            if (!pod)
            {
                int n = 0;
                foreach (Transform c in ring) if (c.name == "Leg" && n < 2) s.Legs[n++] = c;
                return s;
            }
            s.Left = ring.Find("Left");
            s.Right = ring.Find("Right");
            s.Nest = new GameObject("Nest").transform;
            s.Nest.SetParent(ring, false);
            s.Nest.localPosition = new Vector3(0f, 0.72f, 0f);
            Material flesh = Skins.Of(Surface.Hide, Flesh * 0.7f, 0.6f, 0.08f), claw = Skins.Of(Surface.Rock, new Color(0.58f, 0.5f, 0.4f), 3f, 0.05f);
            Mesh arm = Foundry.Rod("pod arm", 6, 0.13f, 0.045f, new Vector3(0f, -0.1f, 0f), new Vector3(0.05f, 0.4f, 0.06f), new Vector3(0.2f, 0.8f, 0f), new Vector3(0.16f, 1.2f, -0.14f));
            Mesh hook = Foundry.Rod("pod hook", 5, 0.05f, 0f, new Vector3(0.16f, 1.18f, -0.13f), new Vector3(0.1f, 1.4f, -0.2f), new Vector3(-0.08f, 1.5f, -0.16f));
            for (int i = 0; i < s.Arms.Length; i++)
            {
                Transform t = s.Arms[i] = new GameObject("Arm").transform;
                t.SetParent(s.Nest, false);
                float a = i * 60f + 30f;
                t.localRotation = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(0f, 0f, -34f);
                t.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0.36f, 0f, 0f);
                MeshKit.Child(t, "Flesh", arm, flesh, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Hook", hook, claw, Vector3.zero, Vector3.zero);
            }
            // The weak spot: a gland held in a ring of horn.
            MeshKit.Child(s.Nest, "Socket", Foundry.Lathe("pod socket", 12, new Vector2(-0.3f, 0.42f), new Vector2(0.1f, 0.5f), new Vector2(0.22f, 0.42f), new Vector2(0.05f, 0.32f)), claw, Vector3.zero, new Vector3(-90f, 0f, 0f));
            s.WeakSpot = MeshKit.Child(s.Nest, "Gland", Foundry.Lathe("pod gland", 12, new Vector2(-0.2f, 0.3f), new Vector2(0.08f, 0.38f), new Vector2(0.3f, 0.3f), new Vector2(0.45f, 0.12f), new Vector2(0.48f, 0.001f)), Look.Glow(Spot, 3f), Vector3.zero, new Vector3(-90f, 0f, 0f)).transform;
            s.SpotR = s.WeakSpot.GetComponent<MeshRenderer>();
            SetOpen(s, 0f);
            return s;
        }

        /// <summary>0 shut .. 1 fully open: the back parts, tentacles rise, the gland shows.</summary>
        public static void SetOpen(Segment s, float open)
        {
            if (!s.Pod) return;
            float e = Tunnel.EaseInOut(open);
            s.Left.localRotation = Quaternion.Euler(0f, 0f, e * 82f);
            s.Right.localRotation = Quaternion.Euler(0f, 0f, -e * 82f);
            bool show = open > 0.05f;
            if (s.Nest.gameObject.activeSelf != show) s.Nest.gameObject.SetActive(show);
            s.Nest.localScale = Vector3.one * Mathf.Max(0.01f, e);
        }

        /// <summary>The legs row, each pair a little after the one before it.</summary>
        public static void Row(Segment s, float clock, long id)
        {
            for (int i = 0; i < 2; i++)
                if (s.Legs[i] != null) s.Legs[i].localRotation = Quaternion.Euler(0f, 0f, 0f) * Quaternion.AngleAxis(24f * Mathf.Sin(clock * 5f + id * 0.55f + i * 0.5f), i == 0 ? new Vector3(0f, -1f, -0.5f) : new Vector3(0f, 1f, 0.5f));
        }
    }

    /// <summary>
    /// A curve the worm's body flows along (RSG-T65): a quadratic Bezier from a far start, through a chosen point,
    /// to an end, kept as an arc-length table so segments can be spaced evenly. Rebuilt in place, no allocation.
    /// </summary>
    public sealed class WormPath
    {
        const int Samples = 48;
        readonly Vector3[] pts = new Vector3[Samples + 1];
        readonly float[] len = new float[Samples + 1];
        public float Length { get; private set; }

        /// <summary>A curve from start to end that passes through mid at its halfway point.</summary>
        public void Set(Vector3 start, Vector3 mid, Vector3 end)
        {
            Vector3 q = mid * 2f - (start + end) * 0.5f;
            float acc = 0f;
            for (int i = 0; i <= Samples; i++)
            {
                float t = i / (float)Samples, u = 1f - t;
                pts[i] = u * u * start + 2f * u * t * q + t * t * end;
                if (i > 0) acc += Vector3.Distance(pts[i - 1], pts[i]);
                len[i] = acc;
            }
            Length = acc;
        }

        /// <summary>Point and direction at distance s from the start (clamped).</summary>
        public Vector3 At(float s, out Vector3 dir)
        {
            s = Mathf.Clamp(s, 0f, Length);
            int lo = 0, hi = Samples;
            while (hi - lo > 1)
            {
                int m = (lo + hi) >> 1;
                if (len[m] < s) lo = m; else hi = m;
            }
            float span = Mathf.Max(1e-4f, len[hi] - len[lo]);
            float f = (s - len[lo]) / span;
            dir = pts[hi] - pts[lo];
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
            return Vector3.Lerp(pts[lo], pts[hi], f);
        }
    }

    /// <summary>
    /// The endless space worm (RSG-T65). For a set time it dives again and again: its body sweeps in out of the
    /// deep nebula, plunges across the player's ring at one band of angles (a blinking warning on the ring shows
    /// where, before it gets there) and curls away past the edge of the view - and it keeps coming, segment after
    /// segment, so you never see a tail; then the whole body pulls back into the fog and it dives somewhere else.
    /// Any segment crossing the ring kills a ship it touches. Some segments split their carapace open: tentacles
    /// reach out and shoot, and a flashing weak spot shows - shoot it and that segment tears loose and falls away,
    /// leaving a harmless gap in the body. The body's armour stops other shots. All segments are pooled.
    /// </summary>
    public sealed class SpaceWorm : Hazard
    {
        const int Slots = 84;         // three and four both go into it: a pod's slot is always a pod's
        const float CullZ = 138f;      // beyond this the fog has it: not drawn
        const float DeepZ = 150f;

        enum Phase { Enter, Hold, Exit, Pause }

        sealed class Slot
        {
            public WormKit.Segment Seg;
            public long Id = -1;
            public bool Pod, Dropped;
            public float Open, FireIn, Flash;
            public Vector3 Pos;
            public bool Live;
            // falling away after being shot loose
            public bool Falling;
            public float FallT;
            public Vector3 FallVel, FallSpin;
        }

        readonly Slot[] slots = new Slot[Slots];
        readonly WormPath path = new WormPath();
        readonly Transform[] markers = new Transform[7];
        readonly MeshRenderer[] markerR = new MeshRenderer[7];
        Material spotBright, spotDim, markOn, markOff;

        float seconds, elapsed, phaseT, flow, crossAngle, drift, holdTime, speed;
        int difficulty, dives;
        Phase phase;
        Vector3 start, end, mid;
        float rumbleIn;
        Transform head;
        long lead;                    // the first ring behind the head
        Vector3 headUp = Vector3.up;

        /// <summary>
        /// A worm that dives for about <paramref name="seconds"/> (it finishes the dive it's in). difficulty 0..2
        /// makes it faster, longer in each crossing, more apt to sweep its crossing round the ring, and more open
        /// segments.
        /// </summary>
        public static SpaceWorm Create(Transform parent, float seconds, int difficulty)
        {
            var go = new GameObject("Space Worm");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<SpaceWorm>();
            w.seconds = seconds;
            w.difficulty = Mathf.Clamp(difficulty, 0, 2);
            w.speed = 30f + w.difficulty * 4f;
            w.spotBright = Look.Glow(WormKit.Spot, 3.5f);
            w.spotDim = Look.Glow(WormKit.Spot * 0.6f, 1.2f);
            w.markOn = Look.Glow(Look.Danger, 2.6f);
            w.markOff = Look.Glow(Look.Danger, 0.5f);
            for (int i = 0; i < Slots; i++)
            {
                var s = new Slot { Seg = WormKit.Build(go.transform, "Segment" + i, i, i % w.Every == 0) };
                s.Seg.T.gameObject.SetActive(false);
                w.slots[i] = s;
            }
            for (int i = 0; i < w.markers.Length; i++)
            {
                w.markers[i] = MeshKit.Make("Warn" + i, MeshKit.Box(new Vector3(0.5f, 0.5f, 0.3f)), w.markOff, go.transform).transform;
                w.markerR[i] = w.markers[i].GetComponent<MeshRenderer>();
                w.markers[i].gameObject.SetActive(false);
            }
            w.head = WormKit.Head(go.transform);
            w.head.gameObject.SetActive(false);
            w.BeginDive();
            return w;
        }

        int Every => difficulty >= 2 ? 3 : 4;

        void BeginDive()
        {
            dives++;
            phase = Phase.Enter;
            phaseT = 0f;
            Game g = Game.I;
            float player = g != null && g.Player.Alive ? g.Player.Angle : -Mathf.PI * 0.5f;
            // It crosses near you, but not always right on you: sometimes you have to move, sometimes stay put.
            crossAngle = Tunnel.Wrap(player + Random.Range(-0.5f, 0.5f));
            drift = (difficulty > 0 && Random.value < 0.35f + difficulty * 0.2f) ? (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.2f, 0.32f) : 0f;
            holdTime = Random.Range(2.8f, 3.6f) + difficulty * 0.6f;
            // A new stretch of body for every dive: ids carry on, so slots re-dress for the fresh segments.
            flow = Mathf.Ceil((flow + 400f) / WormKit.Spacing) * WormKit.Spacing;
            ShapePath(0f);
            lead = (long)Mathf.Round((flow - path.Length * HeadFrom) / WormKit.Spacing);
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.55f);
            Juice.I.Shake(0.15f);
        }

        const float HeadFrom = 0.3f, EnterTime = 1.7f;

        /// <summary>Where the body comes from, where it crosses, where it leaves, for this moment of the dive.</summary>
        void ShapePath(float reach)
        {
            // reach 0: the whole body coils deep in the fog; 1: it plunges through the ring at crossAngle.
            float far = crossAngle + Mathf.PI;
            start = new Vector3(Mathf.Cos(far) * 42f, Mathf.Sin(far) * 42f, DeepZ + 20f);
            Vector3 cross = Tunnel.Ring(crossAngle);
            Vector3 deepCross = new Vector3(Mathf.Cos(crossAngle) * 30f, Mathf.Sin(crossAngle) * 30f, DeepZ);
            mid = Vector3.Lerp(deepCross, cross, Tunnel.EaseInOut(reach));
            // Out past the edge of the view, just in front of the ring, so it leaves the screen rather than the camera.
            Vector3 outEnd = new Vector3(Mathf.Cos(crossAngle) * 42f, Mathf.Sin(crossAngle) * 42f, -3f);
            Vector3 deepEnd = new Vector3(Mathf.Cos(crossAngle) * 70f, Mathf.Sin(crossAngle) * 70f, DeepZ);
            end = Vector3.Lerp(deepEnd, outEnd, Tunnel.EaseInOut(reach));
            path.Set(start, mid, end);
        }

        public override void Tick(float dt, Game game)
        {
            elapsed += dt;
            phaseT += dt;
            float reach;
            switch (phase)
            {
                case Phase.Enter:
                    reach = Mathf.Clamp01(phaseT / EnterTime);
                    if (phaseT >= EnterTime) { phase = Phase.Hold; phaseT = 0f; Juice.I.Shake(0.35f); AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.45f); }
                    break;
                case Phase.Hold:
                    reach = 1f;
                    crossAngle = Tunnel.Wrap(crossAngle + drift * dt);
                    rumbleIn -= dt;
                    if (rumbleIn <= 0f) { rumbleIn = 0.4f; Juice.I.Shake(0.07f); }
                    if (phaseT >= holdTime) { phase = Phase.Exit; phaseT = 0f; }
                    break;
                case Phase.Exit:
                    reach = 1f - Mathf.Clamp01(phaseT / 1.4f);
                    if (phaseT >= 1.4f) { phase = Phase.Pause; phaseT = 0f; AudioHub.I.Play(Sfx.Boom, 0.35f, 0.4f); }
                    break;
                default:
                    reach = 0f;
                    if (phaseT >= 1.3f)
                    {
                        if (elapsed >= seconds) { Remove(); return; }
                        BeginDive();
                    }
                    break;
            }

            ShapePath(reach);
            // It strikes head first: the head is through the ring and past the edge of the view by the time the body has settled.
            flow += phase == Phase.Enter ? Mathf.Max(speed, path.Length * (1.02f - HeadFrom) / EnterTime) * dt : speed * dt;
            bool showBody = phase != Phase.Pause;
            LayOutBody(dt, game, showBody);
            ShowWarning(phase == Phase.Enter);
            TickFalling(dt);
        }

        void LayOutBody(float dt, Game game, bool show)
        {
            for (int i = 0; i < Slots; i++) slots[i].Live = false;
            if (show)
            {
                // Segment id k sits at distance flow - k*spacing along the path; only those on the path are drawn.
                float L = path.Length;
                long kMin = (long)Mathf.Ceil((flow - L) / WormKit.Spacing);
                long kMax = (long)Mathf.Floor(flow / WormKit.Spacing);
                if (kMax - kMin >= Slots) kMin = kMax - Slots + 1;   // never two segments in one slot
                kMin = System.Math.Max(kMin, lead + 1);
                PlayerShip ship = game.Player;
                LayHead(ship, game);
                for (long k = kMin; k <= kMax; k++)
                {
                    Slot s = slots[(int)(((k % Slots) + Slots) % Slots)];
                    if (s.Falling) continue;               // its slot is still tumbling away: a gap here
                    if (s.Id != k) Dress(s, k);
                    if (s.Dropped) continue;
                    float along = flow - k * WormKit.Spacing;
                    Vector3 pos = path.At(along, out Vector3 dir);
                    // A slow undulation along the body.
                    pos += new Vector3(Mathf.Sin(k * 0.6f + elapsed * 2.2f), Mathf.Cos(k * 0.5f + elapsed * 1.7f), 0f) * 0.35f;
                    s.Pos = pos;
                    if (pos.z > CullZ) continue;
                    s.Live = true;
                    Transform t = s.Seg.T;
                    if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                    t.localPosition = pos;
                    t.localRotation = Quaternion.LookRotation(dir.normalized, new Vector3(-pos.x, -pos.y, 0f).sqrMagnitude > 0.01f ? -new Vector3(pos.x, pos.y, 0f) : Vector3.up);

                    if (s.Pod) TickPod(s, dt, game);
                    else if (pos.z < 80f) WormKit.Row(s.Seg, elapsed, k);

                    // Crossing the ring: deadly to a ship it touches.
                    if (ship.Alive && Vector3.Distance(pos, ship.Position) < WormKit.Radius * 0.85f + 0.45f)
                        game.PlayerCrash();
                }
            }
            else if (head.gameObject.activeSelf) head.gameObject.SetActive(false);
            for (int i = 0; i < Slots; i++)
            {
                Slot s = slots[i];
                if (!s.Live && !s.Falling && s.Seg.T.gameObject.activeSelf) s.Seg.T.gameObject.SetActive(false);
            }
        }

        /// <summary>The head runs before the first ring, until it is off the end of the path.</summary>
        void LayHead(PlayerShip ship, Game game)
        {
            float along = flow - lead * WormKit.Spacing + 1.2f;
            Vector3 pos = path.At(along, out Vector3 dir);
            bool on = along < path.Length && pos.z < CullZ;
            if (head.gameObject.activeSelf != on) head.gameObject.SetActive(on);
            if (!on) return;
            var flat = new Vector3(pos.x, pos.y, 0f);
            if (flat.sqrMagnitude > 0.01f) headUp = flat;
            head.localPosition = pos;
            head.localRotation = Quaternion.LookRotation(dir.normalized, headUp);
            if (ship.Alive && Vector3.Distance(pos, ship.Position) < WormKit.Radius + 0.45f) game.PlayerCrash();
        }

        void Dress(Slot s, long id)
        {
            s.Id = id;
            s.Dropped = false;
            s.Open = 0f;
            // Every fourth or so segment is one that opens; more of them as it gets harder.
            s.Pod = s.Seg.Pod && Random.value < 0.75f;
            s.FireIn = Random.Range(0.4f, 1.2f);
            s.Flash = 0f;
            WormKit.SetOpen(s.Seg, 0f);
        }

        void TickPod(Slot s, float dt, Game game)
        {
            // It opens only while it is in reach and in view, so a weak spot is never out of range of your gun.
            float z = s.Pos.z;
            bool inReach = z > 6f && z < 70f;
            s.Open = Mathf.MoveTowards(s.Open, inReach ? 1f : 0f, dt * 1.6f);
            WormKit.SetOpen(s.Seg, s.Open);
            if (s.Open < 0.6f) return;
            // The weak spot flashes.
            s.Flash += dt;
            bool on = Mathf.Repeat(s.Flash * 5f, 1f) < 0.5f;
            s.Seg.SpotR.sharedMaterial = on ? spotBright : spotDim;
            // Tentacles reach and twitch, and fire.
            for (int i = 0; i < s.Seg.Arms.Length; i++)
                s.Seg.Arms[i].localRotation = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Quaternion.Euler(9f * Mathf.Sin(elapsed * 2.6f + i * 2.1f), 0f, -34f + 16f * Mathf.Sin(elapsed * 3.1f + i * 1.7f + s.Id));
            s.FireIn -= dt;
            if (s.FireIn <= 0f && z > 10f && z < 55f && game.Player.Alive)
            {
                s.FireIn = Random.Range(1.4f, 2.2f) - difficulty * 0.25f;
                game.Shots.FireEnemy(s.Seg.WeakSpot.position, game.Player.Angle + Random.Range(-0.12f, 0.12f), 14f + difficulty, 1f);
            }
        }

        // Half the band it fills where it crosses, open plates and the ship's wing included: what the warning marks (RSG-T212).
        const float Band = (WormKit.Radius * 1.6f + 1.2f) / Tunnel.RingRadius;

        public override bool Threatens(float angle, float within) =>
            (phase == Phase.Hold || (phase == Phase.Enter && EnterTime - phaseT < within + 0.6f) || (phase == Phase.Exit && phaseT < 0.7f)) && Mathf.Abs(Tunnel.Delta(crossAngle, angle)) < Band;

        void ShowWarning(bool on)
        {
            const float half = Band;
            bool blink = Mathf.Repeat(phaseT * 6f, 1f) < 0.5f;
            for (int i = 0; i < markers.Length; i++)
            {
                Transform m = markers[i];
                if (m.gameObject.activeSelf != on) m.gameObject.SetActive(on);
                if (!on) continue;
                float a = crossAngle + (i / (markers.Length - 1f) * 2f - 1f) * half;
                m.localPosition = Tunnel.Ring(a) * 1.05f;
                m.localRotation = Tunnel.FaceCentre(a);
                markerR[i].sharedMaterial = blink ? markOn : markOff;
            }
        }

        void TickFalling(float dt)
        {
            for (int i = 0; i < Slots; i++)
            {
                Slot s = slots[i];
                if (!s.Falling) continue;
                s.FallT += dt;
                s.FallVel += new Vector3(-s.Pos.x, -s.Pos.y, 0f).normalized * -6f * dt + Vector3.forward * 10f * dt;
                s.Pos += s.FallVel * dt;
                s.Seg.T.localPosition = s.Pos;
                s.Seg.T.Rotate(s.FallSpin * dt, Space.Self);
                if (s.FallT > 2.2f)
                {
                    s.Falling = false;
                    s.Seg.T.gameObject.SetActive(false);
                }
            }
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (phase == Phase.Pause) return false;
            float zLo = Mathf.Min(prevZ, z) - WormKit.Radius - 0.5f, zHi = Mathf.Max(prevZ, z) + WormKit.Radius + 0.5f;
            for (int i = 0; i < Slots; i++)
            {
                Slot s = slots[i];
                if (!s.Live || s.Pos.z < zLo || s.Pos.z > zHi) continue;
                // The weak spot of an open segment tears it loose.
                if (s.Pod && s.Open > 0.6f && Tunnel.SegmentDistance(a, b, s.Seg.WeakSpot.position) < 1.1f)
                {
                    Vector3 at = s.Seg.WeakSpot.position;
                    Effects.I.Burst(at, WormKit.Flesh, 2.4f, 18);
                    Effects.I.Burst(at, WormKit.Spot, 1.4f, 8, false);
                    AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.3f);
                    Juice.I.Shake(0.2f);
                    game.AddScore(800, at);
                    s.Dropped = true;
                    s.Live = false;
                    s.Falling = true;
                    s.FallT = 0f;
                    Vector3 outward = new Vector3(s.Pos.x, s.Pos.y, 0f);
                    s.FallVel = (outward.sqrMagnitude > 0.01f ? outward.normalized : Vector3.down) * 6f + Vector3.forward * 4f;
                    s.FallSpin = Random.insideUnitSphere * 120f;
                    WormKit.SetOpen(s.Seg, 0.3f);
                    return true;
                }
                // Anything else glances off the armour.
                if (Tunnel.SegmentDistance(a, b, s.Pos) < WormKit.Radius)
                {
                    Effects.I.Sparks(Vector3.Lerp(a, b, 0.5f), WormKit.Sheen, 2);
                    AudioHub.I.Play(Sfx.Ping, 0.2f, 0.8f);
                    return true;
                }
            }
            return false;
        }
    }
}
