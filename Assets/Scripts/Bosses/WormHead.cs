using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The nebula's boss (RSG-T66): the head of the endless worm - a gross mosquito face, all compound eyes,
    /// twitching mandibles and feelers and a long piercing proboscis, its body trailing behind it off into the fog
    /// with no end in sight. It shoots across the view, hovers off into the distance until it's lost in the haze,
    /// then pokes its head in near the ring at a new angle, spits, and stabs its proboscis down a lane (the lane
    /// blinks first). Its four eyes are the weak spots, open to fire only while the head is poked in. Blind, it
    /// comes straight down the middle, mandibles wide, and its mouth (the core) can be shot until it dies.
    /// Parts are placed by the base class at their angles; Animate then puts each eye exactly on the head, and
    /// keeps the eyes' angles in step with where the head is, so a shot along that angle hits what you see.
    /// </summary>
    public sealed class WormHead : Boss
    {
        public override string Title => "THE ENDLESS WORM";
        public override string Subtitle => "Shoot its eyes when it pokes in";
        public override float Z => 16f;

        const int BodySegments = 26;

        enum Mode { Intro, Across, Away, Poke, Blind, Dying }

        Transform head, proboscis, mandibleL, mandibleR, feelerL, feelerR, mouth;
        Transform[] eyeNodes;
        Part[] eyes;
        readonly float[] eyeOffset = { -0.16f, 0.16f, -0.07f, 0.07f };     // angle from the head's centre
        readonly float[] eyeLift = { 0.06f, 0.06f, 0.16f, 0.16f };        // radius scale above the head's centre
        WormKit.Segment[] body;
        readonly WormPath trail = new WormPath();
        Transform laneMark;
        MeshRenderer laneMarkR;
        Material markOn, markOff, stabGlow, stabCold;
        MeshRenderer proboscisR;

        Mode mode = Mode.Intro;
        Vector3 headPos, headTarget, anchor;
        float headAngle, headRadius, stabLane, stab, stabTarget, mandible, dieT, wiggle;
        bool laneShown;

        readonly Color skin = new Color(0.36f, 0.3f, 0.22f);
        readonly Color eyeColor = new Color(1f, 0.35f, 0.15f);
        readonly Color ichor = new Color(0.65f, 1f, 0.3f);

        protected override void Build()
        {
            // The body first, so the head draws over its neck.
            body = new WormKit.Segment[BodySegments];
            for (int i = 0; i < BodySegments; i++) body[i] = WormKit.Build(transform, "Body" + i, i);

            head = NewNode("Head");
            Material hide = Look.Lit(skin, 0.06f);
            GameObject skull = MeshKit.Child(head, "Skull", MeshKit.Ico(2.4f, 1, 0.18f, 3), hide, Vector3.zero, Vector3.zero);
            skull.transform.localScale = new Vector3(1.15f, 0.95f, 1.2f);
            MeshKit.Child(head, "Brow", MeshKit.Box(new Vector3(3.6f, 0.5f, 1.2f)), Look.Lit(WormKit.Chitin, 0.12f), new Vector3(0f, 1.3f, -1.3f), new Vector3(15f, 0f, 0f));
            // Bristles.
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Tunnel.TwoPi;
                MeshKit.Child(head, "Bristle" + i, MeshKit.Pyramid(3, 0.12f, 1.4f), Look.Lit(new Color(0.15f, 0.12f, 0.1f)),
                    new Vector3(Mathf.Cos(a) * 2.2f, Mathf.Sin(a) * 2f, 0.4f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            }
            // Mandibles either side of the mouth, and feelers above.
            mandibleL = new GameObject("MandibleL").transform; mandibleL.SetParent(head, false); mandibleL.localPosition = new Vector3(-0.9f, -0.9f, -2f);
            mandibleR = new GameObject("MandibleR").transform; mandibleR.SetParent(head, false); mandibleR.localPosition = new Vector3(0.9f, -0.9f, -2f);
            MeshKit.Child(mandibleL, "Hook", MeshKit.Pyramid(4, 0.3f, 1.6f), Look.Lit(new Color(0.5f, 0.42f, 0.3f), 0.1f), Vector3.zero, new Vector3(-90f, 0f, -25f));
            MeshKit.Child(mandibleR, "Hook", MeshKit.Pyramid(4, 0.3f, 1.6f), Look.Lit(new Color(0.5f, 0.42f, 0.3f), 0.1f), Vector3.zero, new Vector3(-90f, 0f, 25f));
            feelerL = new GameObject("FeelerL").transform; feelerL.SetParent(head, false); feelerL.localPosition = new Vector3(-0.7f, 1.8f, -1.2f);
            feelerR = new GameObject("FeelerR").transform; feelerR.SetParent(head, false); feelerR.localPosition = new Vector3(0.7f, 1.8f, -1.2f);
            MeshKit.Child(feelerL, "Stalk", MeshKit.Box(new Vector3(0.1f, 3.2f, 0.1f)), Look.Lit(skin), new Vector3(0f, 1.6f, 0f), Vector3.zero);
            MeshKit.Child(feelerR, "Stalk", MeshKit.Box(new Vector3(0.1f, 3.2f, 0.1f)), Look.Lit(skin), new Vector3(0f, 1.6f, 0f), Vector3.zero);
            MeshKit.Child(feelerL, "Tip", MeshKit.Octa(0.2f, 0.2f, 0.2f), Look.Glow(WormKit.Seam, 2f), new Vector3(0f, 3.2f, 0f), Vector3.zero);
            MeshKit.Child(feelerR, "Tip", MeshKit.Octa(0.2f, 0.2f, 0.2f), Look.Glow(WormKit.Seam, 2f), new Vector3(0f, 3.2f, 0f), Vector3.zero);

            // The mouth: the core, glowing wet in the middle of the face.
            mouth = new GameObject("Mouth").transform; mouth.SetParent(head, false); mouth.localPosition = new Vector3(0f, -0.4f, -2.2f);
            MeshKit.Child(mouth, "Maw", MeshKit.Ico(0.75f, 1, 0.15f, 4), Look.Glow(new Color(1f, 0.45f, 0.55f), 2.2f), Vector3.zero, Vector3.zero);
            Core = new Part { Name = "Mouth", T = mouth, Hp = 120, Max = 120, Color = ichor, Size = 2.4f };

            // The proboscis: a long needle that stretches from the mouth down a lane when it stabs.
            proboscis = NewNode("Proboscis");
            GameObject needle = MeshKit.Make("Needle", MeshKit.Box(new Vector3(0.22f, 0.22f, 1f)), Look.Lit(new Color(0.55f, 0.4f, 0.32f), 0.1f), proboscis);
            needle.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            proboscisR = needle.GetComponent<MeshRenderer>();
            stabGlow = Look.Glow(Look.Danger, 2.8f);
            stabCold = Look.Lit(new Color(0.55f, 0.4f, 0.32f), 0.1f);

            // Compound eyes: the weak spots (Parts). Their nodes are placed on the head each frame in Animate.
            eyeNodes = new Transform[4];
            eyes = new Part[4];
            for (int i = 0; i < 4; i++)
            {
                Transform n = NewNode("Eye" + i);
                float size = i < 2 ? 1.05f : 0.6f;
                MeshKit.Child(n, "Facets", MeshKit.Ico(size, 1, 0.08f, i + 1), Look.Glow(eyeColor, 2f), Vector3.zero, Vector3.zero);
                MeshKit.Child(n, "Pupil", MeshKit.Octa(size * 0.35f, size * 0.35f, size * 0.2f), Look.Glow(new Color(1f, 0.9f, 0.4f), 3f), new Vector3(0f, 0f, -size * 0.85f), Vector3.zero);
                eyeNodes[i] = n;
                eyes[i] = AddPart(i < 2 ? "Eye" : "Ocellus", n, 0f, i < 2 ? 0.12f : 0.08f, i < 2 ? 24 : 14, eyeColor, i < 2 ? 1.4f : 0.9f, 1f);
                eyes[i].Targetable = false;
            }

            laneMark = MeshKit.Make("Lane", MeshKit.Box(new Vector3(0.9f, 0.9f, 0.3f)), Look.Glow(Look.Danger, 0.5f), transform).transform;
            laneMarkR = laneMark.GetComponent<MeshRenderer>();
            markOn = Look.Glow(Look.Danger, 3f);
            markOff = Look.Glow(Look.Danger, 0.5f);
            laneMark.gameObject.SetActive(false);

            SpinSpeed = 0f;
            headAngle = -Mathf.PI * 0.5f;
            headPos = new Vector3(0f, 0f, Tunnel.FarZ);
            anchor = new Vector3(-70f, 30f, 175f);
        }

        // ---------------------------------------------------------------- the fight

        float Hurt => 1f - Health01;   // 0 fresh .. ~1 nearly dead

        protected override IEnumerator Fight()
        {
            yield return Wait(0.4f);
            while (true)
            {
                if (AllEyesGone()) { yield return Blind(); continue; }
                yield return Across();
                yield return Away(Mathf.Lerp(1.6f, 0.9f, Hurt));
                int pokes = Hurt > 0.45f ? 2 : 1;
                for (int i = 0; i < pokes && !AllEyesGone(); i++) yield return Poke();
            }
        }

        bool AllEyesGone()
        {
            foreach (Part p in eyes) if (p.Alive) return false;
            return true;
        }

        /// <summary>It shoots across the view at mid-depth, body streaming behind, spitting as it goes.</summary>
        IEnumerator Across()
        {
            mode = Mode.Across;
            float side = Random.value < 0.5f ? -1f : 1f;
            float y = Random.Range(-6f, 6f);
            Vector3 from = new Vector3(-side * 38f, y, 36f), to = new Vector3(side * 38f, -y * 0.5f, 30f);
            anchor = new Vector3(-side * 80f, y * 3f, 175f);
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.4f);
            float dur = Mathf.Lerp(1.8f, 1.2f, Hurt), t = 0f, spit = 0.3f;
            while (t < dur)
            {
                t += Time.deltaTime;
                headTarget = Vector3.Lerp(from, to, Tunnel.EaseInOut(t / dur));
                headPos = headTarget;
                spit -= Time.deltaTime;
                if (spit <= 0f && PlayerReady) { spit = 0.35f; G.Shots.FireEnemy(MouthPos, G.Player.Angle, 15f, 1.1f); }
                yield return null;
            }
        }

        /// <summary>It hovers off into the haze, smaller and smaller, until it's hard to tell where it is.</summary>
        IEnumerator Away(float dur)
        {
            mode = Mode.Away;
            float t = 0f;
            Vector3 from = headPos;
            float a = Random.value * Tunnel.TwoPi;
            Vector3 far = new Vector3(Mathf.Cos(a) * 20f, Mathf.Sin(a) * 14f, 150f);
            while (t < dur)
            {
                t += Time.deltaTime;
                headPos = Vector3.Lerp(from, far, Tunnel.EaseInOut(t / dur)) + new Vector3(Mathf.Sin(t * 3f), Mathf.Cos(t * 2.3f), 0f) * 2f;
                yield return null;
            }
        }

        /// <summary>It pokes its head in by the ring, spits, and stabs a lane; its eyes are open to fire meanwhile.</summary>
        IEnumerator Poke()
        {
            mode = Mode.Poke;
            float player = PlayerReady ? G.Player.Angle : -Mathf.PI * 0.5f;
            headAngle = Tunnel.Wrap(player + (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.5f, 1.2f));
            headRadius = 0.78f;
            Vector3 from = headPos;
            Vector3 at = Tunnel.Point(headAngle, CurrentZ, headRadius);
            anchor = new Vector3(Mathf.Cos(headAngle) * 70f, Mathf.Sin(headAngle) * 70f, 175f);
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
            float t = 0f;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                headPos = Vector3.Lerp(from, at, Tunnel.EaseOut(t / 0.8f));
                yield return null;
            }
            headPos = at;
            SetEyesTargetable(true);
            yield return AimedBurst(() => MouthPos, Hurt > 0.5f ? 4 : 3, 0.22f, 15f);
            int stabs = Hurt > 0.6f ? 2 : 1;
            for (int i = 0; i < stabs; i++)
            {
                float lane = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
                yield return Stab(lane, Mathf.Lerp(0.85f, 0.6f, Hurt));
            }
            yield return Wait(Mathf.Lerp(0.9f, 0.5f, Hurt));
            SetEyesTargetable(false);
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.5f);
        }

        /// <summary>Blinded: it comes down the middle, mandibles wide, mouth open to fire, stabbing and spitting.</summary>
        IEnumerator Blind()
        {
            mode = Mode.Blind;
            CoreOpen = true;
            headRadius = 0f;
            Vector3 from = headPos;
            Vector3 centre = new Vector3(0f, 0f, CurrentZ);
            anchor = new Vector3(0f, 60f, 175f);
            G.ShowBanner("", "Blind and furious - shoot its mouth", 2f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime;
                headPos = Vector3.Lerp(from, centre, Tunnel.EaseOut(t));
                yield return null;
            }
            while (true)
            {
                yield return RingVolley(14, 60f, 14f, PlayerReady ? G.Player.Angle + Random.Range(-0.4f, 0.4f) : (float?)null);
                yield return Wait(0.5f);
                float lane = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
                yield return Stab(lane, 0.6f);
                yield return SpiralStream(16, 0.3f, 0.08f, 13f, () => MouthPos);
                yield return Wait(0.6f);
            }
        }

        /// <summary>The lane blinks on the ring, then the proboscis drives down it to the ring and back.</summary>
        IEnumerator Stab(float lane, float telegraph)
        {
            stabLane = lane;
            laneShown = true;
            AudioHub.I.Play(Sfx.Warning, 0.45f, 1.5f);
            yield return Wait(telegraph);
            laneShown = false;
            stabTarget = 1f;
            float t = 0f;
            bool struck = false;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                if (!struck && stab > 0.92f)
                {
                    struck = true;
                    Juice.I.Shake(0.25f);
                    AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f);
                    Effects.I.Sparks(Tunnel.Ring(stabLane), ichor, 4);
                    PlayerShip ship = G.Player;
                    if (ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(stabLane, ship.Angle)) < 0.17f) G.PlayerHit();
                }
                yield return null;
            }
            stabTarget = 0f;
            yield return Wait(0.3f);
        }

        void SetEyesTargetable(bool on)
        {
            foreach (Part p in eyes) p.Targetable = on && p.Alive;
        }

        Vector3 MouthPos => mouth != null ? mouth.position : CentrePos;

        // ---------------------------------------------------------------- animation

        protected override void Animate(float dt)
        {
            wiggle += dt;
            if (State == St.Intro)
            {
                // It arrives down the middle out of the deep, as the warning sounds.
                headPos = new Vector3(Mathf.Sin(wiggle * 1.3f) * 6f, Mathf.Cos(wiggle) * 3f, CurrentZ + 30f);
            }
            if (State == St.Dying) Die(dt);

            // Face the camera and the ring, tilted toward where it is.
            head.localPosition = headPos;
            Vector3 lookAt = new Vector3(0f, 0f, Tunnel.CameraZ);
            head.localRotation = Quaternion.LookRotation((headPos - lookAt).normalized, Vector3.up)
                                 * Quaternion.Euler(Mathf.Sin(wiggle * 4f) * 4f, 0f, Mathf.Sin(wiggle * 2.6f) * 6f);

            // Mandibles snap, feelers twitch; wide open when blind.
            float wide = mode == Mode.Blind ? 1f : 0.3f + 0.3f * Mathf.Sin(wiggle * 9f);
            mandible = Mathf.MoveTowards(mandible, wide, dt * 4f);
            mandibleL.localRotation = Quaternion.Euler(0f, 0f, -mandible * 35f);
            mandibleR.localRotation = Quaternion.Euler(0f, 0f, mandible * 35f);
            feelerL.localRotation = Quaternion.Euler(Mathf.Sin(wiggle * 7f) * 20f, 0f, 20f + Mathf.Sin(wiggle * 5f) * 15f);
            feelerR.localRotation = Quaternion.Euler(Mathf.Sin(wiggle * 6f + 1f) * 20f, 0f, -20f - Mathf.Sin(wiggle * 5.5f) * 15f);
            mouth.localScale = Vector3.one * (CoreOpen ? 1.1f + Mathf.Sin(wiggle * 10f) * 0.12f : 0.8f);

            PlaceEyes();
            PlaceProboscis(dt);
            PlaceLaneMark();
            PlaceBody();
        }

        /// <summary>
        /// Puts the eyes on the face and sets their Part angles from where they are, so the base class's shot test
        /// (by angle at the boss's depth) agrees with what's on screen.
        /// </summary>
        void PlaceEyes()
        {
            float centreAngle = headRadius > 0.01f ? headAngle : Tunnel.AngleOf(headPos);
            for (int i = 0; i < 4; i++)
            {
                if (!eyes[i].Alive) continue;
                Vector3 local = new Vector3(eyeOffset[i] * 9f, 0.9f + eyeLift[i] * 8f, -1.9f);
                Vector3 world = head.TransformPoint(local);
                eyeNodes[i].position = world;
                eyeNodes[i].rotation = head.rotation;
                float a = new Vector2(world.x, world.y).sqrMagnitude > 0.25f ? Mathf.Atan2(world.y, world.x) : centreAngle + eyeOffset[i];
                eyes[i].Angle = a;
                eyes[i].RadiusScale = Mathf.Clamp(new Vector2(world.x, world.y).magnitude / Mathf.Max(0.1f, Tunnel.ConeRadius(CurrentZ)), 0f, 1.5f);
                eyes[i].ZOffset = world.z - CurrentZ;
            }
        }

        void PlaceProboscis(float dt)
        {
            stab = Mathf.MoveTowards(stab, stabTarget, dt * (stabTarget > stab ? 4.5f : 2.5f));
            Vector3 from = MouthPos;
            // Resting, it hangs a little way out; stabbing, it reaches the ring at the lane.
            Vector3 rest = from + (new Vector3(0f, 0f, Tunnel.CameraZ) - from).normalized * 2.5f;
            Vector3 hit = Tunnel.Ring(stabLane);
            Vector3 tip = Vector3.Lerp(rest, hit, stab);
            Vector3 d = tip - from;
            float len = Mathf.Max(0.5f, d.magnitude);
            proboscis.position = from;
            proboscis.rotation = Quaternion.LookRotation(d / len, Vector3.up);
            proboscis.localScale = new Vector3(1f, 1f, len);
            proboscisR.sharedMaterial = laneShown && Mathf.Repeat(wiggle * 8f, 1f) < 0.5f ? stabGlow : stabCold;
        }

        void PlaceLaneMark()
        {
            if (laneMark.gameObject.activeSelf != laneShown) laneMark.gameObject.SetActive(laneShown);
            if (!laneShown) return;
            laneMark.position = Tunnel.Ring(stabLane) * 1.06f;
            laneMark.rotation = Tunnel.FaceCentre(stabLane);
            laneMarkR.sharedMaterial = Mathf.Repeat(wiggle * 7f, 1f) < 0.5f ? markOn : markOff;
        }

        /// <summary>The body trails from the back of the head off to a point deep in the fog: it never ends.</summary>
        void PlaceBody()
        {
            Vector3 neck = head.TransformPoint(new Vector3(0f, 0f, 2.6f));
            Vector3 mid = Vector3.Lerp(neck, anchor, 0.5f) + new Vector3(Mathf.Sin(wiggle * 0.9f) * 12f, Mathf.Cos(wiggle * 0.7f) * 8f, 0f);
            trail.Set(neck, mid, anchor);
            float step = trail.Length / BodySegments;
            for (int i = 0; i < BodySegments; i++)
            {
                float along = (i + 0.6f) * Mathf.Min(WormKit.Spacing * 1.1f, step);
                Vector3 p = trail.At(along, out Vector3 dir);
                p += new Vector3(Mathf.Sin(wiggle * 3f - i * 0.5f), Mathf.Cos(wiggle * 2.4f - i * 0.45f), 0f) * 0.4f;
                Transform t = body[i].T;
                t.localPosition = p;
                t.localRotation = Quaternion.LookRotation(-dir.normalized, Vector3.up);
            }
        }

        // ---------------------------------------------------------------- the end

        /// <summary>Ichor bursts from it, it shudders, and the whole thing sags away into the fog.</summary>
        protected override IEnumerator DeathSequence()
        {
            MarkDying();
            mode = Mode.Dying;
            CoreOpen = false;
            laneShown = false;
            stabTarget = 0f;
            G.Shots.ClearEnemyShots();
            float t = 0f;
            while (t < 2.4f)
            {
                Vector3 at = head.position + Random.insideUnitSphere * 2.5f;
                Effects.I.Burst(at, Random.value < 0.6f ? ichor : WormKit.Flesh, Random.Range(1.4f, 2.8f), 14, Random.value < 0.3f);
                AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.5f, 0.8f));
                Juice.I.Shake(0.2f);
                float s = Random.Range(0.1f, 0.2f);
                t += s;
                yield return new WaitForSeconds(s);
            }
            Vfx.I.Fireball(head.position, 4f, ichor);
            Effects.I.Burst(head.position, ichor, 5f, 30, false);
            Breakup.I.Wreck(head, head.position, Vector3.zero, 1.7f, 1.9f, 0.4f, 40);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Flash(ichor, 0.5f);
            Juice.I.Shake(0.8f);
            yield return new WaitForSeconds(1.6f);
            Finish();
        }

        void Die(float dt)
        {
            dieT += dt;
            // Shudder, then sag down and away, the body slumping after it.
            float sag = Tunnel.EaseInOut(Mathf.Clamp01((dieT - 0.6f) / 3f));
            headPos += new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * 0.25f * (1f - sag);
            headPos = Vector3.Lerp(headPos, new Vector3(headPos.x * 0.5f, -45f, 140f), sag * dt * 1.5f);
            anchor = Vector3.Lerp(anchor, new Vector3(anchor.x, -90f, 180f), dt * 0.5f);
        }
    }
}
