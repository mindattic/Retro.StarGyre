using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The gut's boss (RSG-T60): a parasite curled right round the wall of the eel's gut, a long chitin body with
    /// a dozen segmented legs reaching forward to the player's ring. A planted foot is a wall: touch its angle and
    /// you die, so you live in the gaps between the feet. It crawls round the tunnel in a two-group gait - half
    /// its feet step forward together (a marker shows where each will land), then the other half - so the gaps
    /// drift with it and you have to move with the crawl. Every so often its legs glow and rise (the telegraph),
    /// it lifts them all off the ring and stabs a stinger at you (a blinking line shows where), and while the legs
    /// are up the glowing sacs under its body are open to fire. Burst every sac and its head is laid open: kill
    /// the head to kill it.
    /// </summary>
    public sealed class LegParasite : Boss
    {
        public override string Title => "GUT LOUSE";
        public override string Subtitle => "Stay between its legs - shoot the sacs when it rears up";
        public override float Z => 20f;

        const int LegCount = 12;
        const float LegStep = Tunnel.TwoPi / LegCount;     // angle between neighbouring legs
        const float LegHalf = 0.085f;                      // a planted foot kills within this angle of it
        const float Stride = 0.24f;                        // how far a foot moves in one step
        const float StepTime = 0.42f;
        const int SacCount = 6;

        static readonly Color Chitin = new Color(0.78f, 0.74f, 0.6f);
        static readonly Color ChitinDark = new Color(0.5f, 0.46f, 0.36f);
        static readonly Color Sick = new Color(0.75f, 1f, 0.25f);
        static readonly Color Bile = new Color(0.55f, 0.9f, 0.2f);

        sealed class Leg
        {
            public float Offset;                 // rest angle relative to the body (Spin)
            public float Foot;                   // world angle of the foot on the ring
            public float From, To, StepT = -1f;  // a step in progress when StepT >= 0
            public int Group;
            public Transform Thigh, Shin, Claw, KneeBall, AnkleBall, Marker;
            public MeshRenderer[] R;
            public MeshRenderer MarkerR;
            public bool Stepping => StepT >= 0f;
        }

        readonly Leg[] legs = new Leg[LegCount];
        Transform[] segments;
        Transform head;
        Transform[] stingers, stingLines;
        MeshRenderer[] stingLineR;
        float[] stingAngle, stingExtend, stingLine;
        readonly Part[] sacs = new Part[SacCount];
        Transform[] sacModels;

        float lift = 1f, liftTarget = 1f;        // 0: every foot on the ring; 1: all raised
        float crawlDir = 1f, crawlSpeed;
        bool crawling, legsGlow, markersOn;
        float headOffset;
        Material legMat, legGlowMat, markerMat, markerHotMat, lineMat, lineHotMat;

        // ---------------------------------------------------------------- build

        protected override void Build()
        {
            legMat = Look.Lit(Chitin, 0.05f);
            legGlowMat = Look.Lit(Sick, 1.3f);
            markerMat = Look.Glow(Look.Danger, 0.8f);
            markerHotMat = Look.Glow(Look.Danger, 3f);
            lineMat = Look.Glow(Bile, 0.6f);
            lineHotMat = Look.Glow(Bile, 3f);

            // The body: one segment per leg, laid round the wall, a little offset so the legs hang between.
            segments = new Transform[LegCount];
            for (int i = 0; i < LegCount; i++)
            {
                Transform seg = NewNode("Segment" + i);
                float s = 1.05f + 0.15f * Mathf.Sin(i * 1.7f);
                MeshKit.Child(seg, "Shell", MeshKit.Ico(1.25f * s, 1, 0.12f, i % 6), Look.Lit(Color.Lerp(Chitin, ChitinDark, (i % 3) * 0.3f), 0.03f), Vector3.zero, Vector3.zero);
                MeshKit.Child(seg, "Plate", MeshKit.Prism(5, 0.9f * s, 0.5f, i * 0.3f), Look.Lit(ChitinDark), new Vector3(0, 0.2f, 0.9f), Vector3.zero);
                MeshKit.Child(seg, "Spine", MeshKit.Pyramid(4, 0.3f, 1.1f), Look.Lit(Chitin), new Vector3(0, 0.9f * s, 0.3f), Vector3.zero);
                segments[i] = seg;
            }

            // The head closes the curl: mandibles and a cluster of eyes; it is the core.
            headOffset = (LegCount * 0.5f - 0.1f) * LegStep;
            head = NewNode("Head");
            MeshKit.Child(head, "Skull", MeshKit.Octa(1.6f, 1.3f, 1.4f), Look.Lit(Chitin, 0.04f), Vector3.zero, Vector3.zero);
            MeshKit.Child(head, "Mandible L", MeshKit.Pyramid(4, 0.35f, 1.8f), Look.Lit(ChitinDark), new Vector3(-0.7f, -0.9f, -0.6f), new Vector3(-30f, 0f, 160f));
            MeshKit.Child(head, "Mandible R", MeshKit.Pyramid(4, 0.35f, 1.8f), Look.Lit(ChitinDark), new Vector3(0.7f, -0.9f, -0.6f), new Vector3(-30f, 0f, -160f));
            for (int e = 0; e < 4; e++)
                MeshKit.Child(head, "Eye" + e, MeshKit.Ico(0.22f, 0), Look.Glow(Sick, 2.6f), new Vector3((e - 1.5f) * 0.45f, 0.25f + (e % 2) * 0.25f, -1.25f), Vector3.zero);
            Core = new Part { Name = "Head", T = head, Hp = 45, Max = 45, Color = Sick, Size = 2f };

            // The legs: thigh up and out from the body, shin down to a claw on the ring.
            Mesh bone = MeshKit.Box(Vector3.one);
            for (int i = 0; i < LegCount; i++)
            {
                var l = new Leg { Offset = (i - (LegCount - 1) * 0.5f) * LegStep, Group = i % 2 };
                Transform root = NewNode("Leg" + i);
                l.Thigh = MeshKit.Make("Thigh", bone, legMat, root).transform;
                l.Shin = MeshKit.Make("Shin", bone, legMat, root).transform;
                l.Claw = MeshKit.Make("Claw", MeshKit.Pyramid(4, 1f, 1f), legMat, root).transform;
                l.KneeBall = MeshKit.Make("Knee", MeshKit.Ico(0.38f, 0), legMat, root).transform;
                l.AnkleBall = MeshKit.Make("Ankle", MeshKit.Ico(0.26f, 0), legMat, root).transform;
                l.R = new[]
                {
                    l.Thigh.GetComponent<MeshRenderer>(), l.Shin.GetComponent<MeshRenderer>(), l.Claw.GetComponent<MeshRenderer>(),
                    l.KneeBall.GetComponent<MeshRenderer>(), l.AnkleBall.GetComponent<MeshRenderer>()
                };
                // Where the foot will land: a red tick on the ring.
                l.Marker = MeshKit.Make("Marker", MeshKit.Box(new Vector3(0.22f, 1.3f, 0.1f)), markerMat, root).transform;
                l.MarkerR = l.Marker.GetComponent<MeshRenderer>();
                l.Marker.gameObject.SetActive(false);
                l.Foot = l.Offset;
                legs[i] = l;
            }

            // The sacs: soft glowing bladders under alternate segments, shut while the legs are down.
            sacModels = new Transform[SacCount];
            for (int k = 0; k < SacCount; k++)
            {
                int seg = 1 + k * 2;
                Transform node = NewNode("Sac" + k);
                sacModels[k] = MeshKit.Child(node, "Bladder", MeshKit.Ico(0.75f, 1, 0.1f, k), Look.Glow(Sick, 2.2f), Vector3.zero, Vector3.zero).transform;
                MeshKit.Child(sacModels[k], "Vein", MeshKit.Octa(0.35f, 0.9f, 0.35f), Look.Lit(Bile, 0.6f), new Vector3(0, 0, -0.35f), Vector3.zero);
                Part p = AddPart("Sac" + k, node, legs[seg].Offset + LegStep * 0.5f, 0.2f, 16, Sick, 1.2f, 0.8f);
                p.ZOffset = -1.6f;
                p.Targetable = false;
                sacs[k] = p;
            }

            // Two stingers, each with the blinking line that shows where it will strike.
            stingers = new Transform[2];
            stingLines = new Transform[2];
            stingLineR = new MeshRenderer[2];
            stingAngle = new float[2];
            stingExtend = new float[2];
            stingLine = new float[2];
            for (int s = 0; s < 2; s++)
            {
                stingers[s] = MeshKit.Make("Stinger" + s, MeshKit.Pyramid(5, 1f, 1f), Look.Lit(new Color(0.9f, 0.85f, 0.7f), 0.15f), transform).transform;
                stingers[s].gameObject.SetActive(false);
                stingLines[s] = MeshKit.Make("StingLine" + s, bone, lineMat, transform).transform;
                stingLineR[s] = stingLines[s].GetComponent<MeshRenderer>();
                stingLines[s].gameObject.SetActive(false);
            }

            SpinSpeed = 0f;
            Spin = Random.value * Tunnel.TwoPi;
        }

        // ---------------------------------------------------------------- per frame

        Vector3 Hip(Leg l) => Tunnel.Point(Spin + l.Offset, CurrentZ - 0.6f, 0.92f);

        static void PlaceBone(Transform t, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            t.position = (a + b) * 0.5f;
            if (len > 1e-4f) t.rotation = Quaternion.LookRotation(d / len, Vector3.forward);
            t.localScale = new Vector3(thick, thick, Mathf.Max(0.01f, len));
        }

        protected override void Animate(float dt)
        {
            lift = Mathf.MoveTowards(lift, liftTarget, dt * (liftTarget > lift ? 2.2f : 4f));
            bool fighting = State == St.Fight;

            // The gait: a group of feet steps when the body has crawled half a stride past them.
            if (fighting && crawling && lift <= 0.001f)
            {
                for (int g = 0; g < 2; g++)
                {
                    bool groupBusy = false, due = false;
                    for (int i = g; i < LegCount; i += 2)
                    {
                        Leg l = legs[i];
                        if (l.Stepping) groupBusy = true;
                        float lag = Tunnel.Delta(Spin + l.Offset, l.Foot) * crawlDir;   // negative: behind the body
                        if (lag < -Stride * 0.5f) due = true;
                    }
                    if (groupBusy || !due) continue;
                    // The other group must be standing, so there is always a floor of feet under the body.
                    bool otherStepping = false;
                    for (int i = 1 - g; i < LegCount; i += 2) if (legs[i].Stepping) otherStepping = true;
                    if (otherStepping) continue;
                    for (int i = g; i < LegCount; i += 2)
                    {
                        Leg l = legs[i];
                        l.From = l.Foot;
                        l.To = Tunnel.Wrap(Spin + l.Offset + crawlDir * (Stride * 0.5f + crawlSpeed * StepTime));
                        l.StepT = 0f;
                    }
                }
            }

            for (int i = 0; i < LegCount; i++)
            {
                Leg l = legs[i];
                float arc = 0f;
                if (l.Stepping)
                {
                    l.StepT += dt / StepTime;
                    float u = Mathf.Clamp01(l.StepT);
                    l.Foot = Tunnel.Wrap(l.From + Tunnel.Delta(l.From, l.To) * Tunnel.EaseInOut(u));
                    arc = Mathf.Sin(u * Mathf.PI) * 0.4f;
                    if (l.StepT >= 1f) { l.StepT = -1f; l.Foot = l.To; AudioHub.I.Play(Sfx.Ping, 0.12f, 0.45f); }
                }
                // Reared up (and not about to land), raised feet drift back over their rest angles as the body turns.
                if (!l.Stepping && !markersOn && liftTarget >= 1f)
                    l.Foot = Tunnel.Wrap(l.Foot + Tunnel.Delta(l.Foot, Spin + l.Offset) * Mathf.Min(1f, dt * 3f));
                float raise = Mathf.Max(lift, arc);

                Vector3 hip = Hip(l);
                Vector3 planted = Tunnel.Ring(l.Foot) * 1.04f + new Vector3(0, 0, 0.3f);
                Vector3 raised = Tunnel.Point(l.Foot, CurrentZ * 0.45f, 1.35f);
                Vector3 foot = Vector3.Lerp(planted, raised, raise);
                // The knee bows out from the tunnel wall and toward the camera; the ankle sits just above the claw.
                Vector3 mid = (hip + foot) * 0.5f;
                Vector3 outward = new Vector3(mid.x, mid.y, 0f).normalized;
                Vector3 knee = mid + outward * (2.6f - raise * 0.8f) + new Vector3(0, 0, -1.5f);
                Vector3 ankle = Vector3.Lerp(knee, foot, 0.78f) + outward * 0.35f;
                PlaceBone(l.Thigh, hip, knee, 0.42f);
                PlaceBone(l.Shin, knee, ankle, 0.3f);
                l.KneeBall.position = knee;
                l.AnkleBall.position = ankle;
                Vector3 clawDir = foot - ankle;
                l.Claw.position = ankle;
                if (clawDir.sqrMagnitude > 1e-4f) l.Claw.rotation = Quaternion.FromToRotation(Vector3.up, clawDir.normalized);
                l.Claw.localScale = new Vector3(0.24f, Mathf.Max(0.05f, clawDir.magnitude), 0.24f);

                Material m = legsGlow ? (Mathf.Repeat(FightTime * 6f, 1f) < 0.5f ? legGlowMat : legMat) : legMat;
                for (int r = 0; r < l.R.Length; r++) l.R[r].sharedMaterial = m;

                // Landing marker while a foot is in the air on its way down to a known spot.
                bool showMarker = fighting && (l.Stepping || markersOn);
                l.Marker.gameObject.SetActive(showMarker);
                if (showMarker)
                {
                    float at = l.Stepping ? l.To : l.Foot;
                    l.Marker.position = Tunnel.Ring(at) * 1.02f + new Vector3(0, 0, -0.2f);
                    l.Marker.rotation = Tunnel.FaceCentre(at);
                    l.MarkerR.sharedMaterial = Mathf.Repeat(FightTime * 8f, 1f) < 0.5f ? markerHotMat : markerMat;
                }
            }

            // Body segments ride the wall between the hips, rippling as it walks.
            for (int i = 0; i < LegCount; i++)
            {
                float a = Spin + legs[i].Offset;
                float ripple = Mathf.Sin(FightTime * 4f + i * 0.9f) * 0.25f;
                segments[i].position = Tunnel.Point(a, CurrentZ + ripple, 0.95f);
                segments[i].rotation = Tunnel.FaceCentre(a) * Quaternion.Euler(-70f, 0f, 0f);
            }
            float ha = Spin + headOffset;
            head.position = Tunnel.Point(ha, CurrentZ - 0.8f, 0.82f);
            head.rotation = Tunnel.FaceCentre(ha) * Quaternion.Euler(-35f + Mathf.Sin(FightTime * 3f) * 8f, 0f, 0f);
            head.localScale = Vector3.one * (CoreOpen ? 1f + Mathf.Sin(FightTime * 10f) * 0.07f : 1f);

            // Sacs swell open as the legs go up; they can be hit only when properly open.
            bool open = lift > 0.6f;
            for (int k = 0; k < SacCount; k++)
            {
                Part p = sacs[k];
                if (!p.Alive) continue;
                p.Targetable = open && fighting;
                float swell = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01((lift - 0.3f) / 0.5f)) * (1f + Mathf.Sin(FightTime * 7f + k) * 0.06f);
                sacModels[k].localScale = Vector3.one * swell;
            }

            // Stingers and their warning lines.
            for (int s = 0; s < 2; s++)
            {
                float a = stingAngle[s];
                Vector3 from = Tunnel.Point(a, CurrentZ - 1.2f, 0.75f);
                Vector3 to = Tunnel.Ring(a) * 1.02f;
                bool line = stingLine[s] > 0f;
                stingLines[s].gameObject.SetActive(line);
                if (line)
                {
                    PlaceBone(stingLines[s], from, to, 0.09f);
                    stingLineR[s].sharedMaterial = Mathf.Repeat(FightTime * 10f, 1f) < 0.5f ? lineHotMat : lineMat;
                }
                float e = stingExtend[s];
                stingers[s].gameObject.SetActive(e > 0.01f);
                if (e > 0.01f)
                {
                    Vector3 d = to - from;
                    stingers[s].position = from;
                    stingers[s].rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
                    stingers[s].localScale = new Vector3(0.45f, d.magnitude * e, 0.45f);
                }
            }

            // A planted foot is a wall.
            if (fighting && lift < 0.05f)
            {
                PlayerShip ship = G.Player;
                if (ship.Alive && !ship.Invulnerable)
                {
                    for (int i = 0; i < LegCount; i++)
                    {
                        Leg l = legs[i];
                        if (l.Stepping) continue;
                        if (Mathf.Abs(Tunnel.Delta(l.Foot, ship.Angle)) < LegHalf)
                        {
                            Effects.I.Sparks(Tunnel.Ring(l.Foot), Sick, 4);
                            G.PlayerHit();
                            break;
                        }
                    }
                }
            }
        }

        protected override void OnPartDestroyed(Part p)
        {
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.7f);
            Effects.I.Burst(PartPos(p), Bile, 2.2f, 16);
            if (!AnyPartAlive && !CoreOpen)
            {
                // Every sac burst: the head splits open (RSG-T60).
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.7f, 0.8f);
                Juice.I.Shake(0.6f);
                Juice.I.Flash(Sick, 0.3f);
            }
        }

        // ---------------------------------------------------------------- the fight

        int SacsBurst
        {
            get { int n = 0; for (int k = 0; k < SacCount; k++) if (!sacs[k].Alive) n++; return n; }
        }

        protected override IEnumerator DeathSequence()
        {
            // A stab cut short by the kill must not leave its stinger out or its warning line blinking (RSG-T75).
            for (int s = 0; s < stingLine.Length; s++) { stingLine[s] = 0f; stingExtend[s] = 0f; }
            legsGlow = false;
            yield return base.DeathSequence();
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.3f);
            yield return PlantLegs();
            while (true)
            {
                if (CoreOpen)
                {
                    // Head open: it stays reared up and stabs and spits until the head dies.
                    liftTarget = 1f;
                    crawling = false;
                    SpinSpeed = 0.35f * crawlDir;
                    yield return Stab(2, 0.6f);
                    yield return Wait(0.4f);
                    yield return AimedBurst(() => head.position, 5, 0.13f, 19f);
                    yield return Wait(0.4f);
                    yield return RingVolley(14, 60f, 14f);
                    yield return Wait(0.6f);
                    continue;
                }

                // Crawl: the gaps drift and you go with them; it spits at you now and then.
                int burst = SacsBurst;
                crawling = true;
                crawlSpeed = 0.17f + 0.035f * burst;
                SpinSpeed = crawlSpeed * crawlDir;
                float crawlFor = Mathf.Max(4f, 7f - 0.45f * burst);
                float t = 0f, spitIn = 1.8f;
                while (t < crawlFor)
                {
                    t += Time.deltaTime;
                    spitIn -= Time.deltaTime;
                    if (spitIn <= 0f && PlayerReady)
                    {
                        spitIn = Mathf.Max(1.2f, 2.6f - 0.2f * burst);
                        StartCoroutine(AimedBurst(() => head.position, 2 + burst / 3, 0.2f, 15f));
                    }
                    yield return null;
                }
                // Let any step in progress land before rearing.
                while (AnyStepping) yield return null;
                crawling = false;
                SpinSpeed = 0f;

                // Telegraph: legs flash and creak, then up they go.
                legsGlow = true;
                AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
                Juice.I.Shake(0.15f);
                yield return Wait(1.1f);
                legsGlow = false;
                liftTarget = 1f;
                AudioHub.I.Play(Sfx.Roll, 0.6f, 0.5f);
                yield return Wait(0.5f);

                // Reared: the sacs are open, and it stabs.
                int stabs = 2 + burst / 2;
                for (int s = 0; s < stabs; s++)
                {
                    yield return Stab(burst >= 4 && s == stabs - 1 ? 2 : 1, Mathf.Max(0.5f, 0.75f - 0.04f * burst));
                    yield return Wait(0.3f);
                }
                yield return Wait(1.2f);
                if (CoreOpen) continue;

                if (Random.value < 0.5f) crawlDir = -crawlDir;
                yield return PlantLegs();
            }
        }

        bool AnyStepping
        {
            get { for (int i = 0; i < LegCount; i++) if (legs[i].Stepping) return true; return false; }
        }

        /// <summary>
        /// Bring every foot down, one group half a stride ahead of the other, with the player in the middle of a
        /// gap: the body slides round while the legs are up so the feet land either side of the ship, never on it.
        /// Markers show where for a moment first.
        /// </summary>
        IEnumerator PlantLegs()
        {
            liftTarget = 1f;
            float playerAngle = PlayerReady ? G.Player.Angle : -Mathf.PI * 0.5f;
            // Plan with the body where it is, then shift it so the player sits midway between two feet.
            float best = float.MaxValue, shift = 0f;
            for (int i = 0; i < LegCount; i++)
            {
                float a = Planned(i, Spin);
                float b = Planned((i + 1) % LegCount, Spin);
                float gapMid = Tunnel.Wrap(a + Tunnel.Delta(a, b) * 0.5f);
                float d = Tunnel.Delta(gapMid, playerAngle);
                if (Mathf.Abs(d) < best) { best = Mathf.Abs(d); shift = d; }
            }
            float startSpin = Spin, endSpin = Spin + shift;
            markersOn = true;
            float t = 0f;
            const float Show = 0.85f;
            while (t < Show)
            {
                t += Time.deltaTime;
                Spin = Tunnel.Wrap(Mathf.LerpAngle(startSpin * Mathf.Rad2Deg, endSpin * Mathf.Rad2Deg, Tunnel.EaseInOut(t / 0.5f)) * Mathf.Deg2Rad);
                for (int i = 0; i < LegCount; i++) legs[i].Foot = Planned(i, Spin);
                yield return null;
            }
            markersOn = false;
            liftTarget = 0f;
            yield return Wait(0.28f);
            AudioHub.I.Play(Sfx.Boom, 0.5f, 0.55f);
            Juice.I.Shake(0.3f);
        }

        float Planned(int i, float spin)
        {
            // Group 0 a half stride ahead in the crawl direction, group 1 level with its rest angle.
            float lead = legs[i].Group == 0 ? Stride * 0.5f * crawlDir : 0f;
            return Tunnel.Wrap(spin + legs[i].Offset + lead);
        }

        /// <summary>One or two stingers: a blinking line at the player's angle, then the strike down it.</summary>
        IEnumerator Stab(int count, float telegraph)
        {
            float aim = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
            stingAngle[0] = aim;
            stingAngle[1] = Tunnel.Wrap(aim + (Random.value < 0.5f ? 0.55f : -0.55f));
            for (int s = 0; s < count; s++) stingLine[s] = 1f;
            AudioHub.I.Play(Sfx.Warning, 0.35f, 1.5f);
            yield return Wait(telegraph);
            float t = 0f;
            while (t < 0.1f)
            {
                t += Time.deltaTime;
                for (int s = 0; s < count; s++) stingExtend[s] = Mathf.Clamp01(t / 0.1f);
                yield return null;
            }
            for (int s = 0; s < count; s++)
            {
                stingExtend[s] = 1f;
                stingLine[s] = 0f;
                Effects.I.Sparks(Tunnel.Ring(stingAngle[s]), Sick, 5);
                PlayerShip ship = G.Player;
                if (ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(stingAngle[s], ship.Angle)) < 0.17f) G.PlayerHit();
            }
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f);
            Juice.I.Shake(0.25f);
            yield return Wait(0.25f);
            t = 0f;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                for (int s = 0; s < count; s++) stingExtend[s] = 1f - Mathf.Clamp01(t / 0.3f);
                yield return null;
            }
            for (int s = 0; s < 2; s++) { stingExtend[s] = 0f; stingLine[s] = 0f; }
        }
    }
}
