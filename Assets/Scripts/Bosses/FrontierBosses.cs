using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Clockmaker (sector 16, RSG-T91): a great clock movement with four winding drums on its rim. It throws
    /// spinning doors at you, ticks its shots out one hour at a time, and sweeps its hand round the dial.
    /// </summary>
    public sealed class Clockmaker : Boss
    {
        public override string Title => "THE CLOCKMAKER";
        public override string Subtitle => "Stop the four drums, then the heart";
        protected override float Toughness => 1.4f;
        public override float Z => 19f;
        static readonly Color Brass = new Color(0.6f, 0.42f, 0.18f), Amber = new Color(1f, 0.7f, 0.25f);
        Transform dial, inner, heart, shutter;
        float tick;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            dial = NewNode("Dial");
            MeshKit.Child(dial, "Wheel", MeshKit.Arc(R * 0.66f, R * 0.86f, 0f, Tunnel.TwoPi, 40, 1.4f), Look.Lit(Brass, 0.15f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Tunnel.TwoPi / 24f;
                MeshKit.Child(dial, "Tooth", MeshKit.Box(new Vector3(0.7f, 0.62f, 1.2f)), Look.Lit(Brass, 0.15f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.92f, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                if (i % 2 == 0) MeshKit.Child(dial, "Hour", MeshKit.Box(new Vector3(0.6f, 0.14f, 0.1f)), Look.Glow(Amber, 1.8f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.76f + new Vector3(0f, 0f, -0.8f), new Vector3(0f, 0f, a * Mathf.Rad2Deg));
            }
            inner = NewNode("Movement");
            for (int i = 0; i < 3; i++)
            {
                float a = i * Tunnel.TwoPi / 3f;
                Transform g = MeshKit.Child(inner, "Gear", MeshKit.Star(10, R * 0.24f, R * 0.18f, 0.5f), Look.Lit(new Color(0.75f, 0.55f, 0.28f), 0.2f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.42f, Vector3.zero).transform;
                MeshKit.Child(g, "Pin", MeshKit.Octa(0.25f, 0.25f, 0.4f), Look.Glow(Amber, 1.6f), new Vector3(0f, 0f, -0.3f), Vector3.zero);
            }
            heart = NewNode("Heart");
            heart.localPosition = new Vector3(0f, 0f, -0.8f);
            MeshKit.Child(heart, "Ruby", MeshKit.Ico(R * 0.24f, 0), Look.Glow(new Color(1f, 0.2f, 0.25f), 2.4f), Vector3.zero, Vector3.zero);
            Core = new Part { Name = "Heart", T = heart, Hp = 210, Max = 210, Color = new Color(1f, 0.35f, 0.3f), Size = 2.2f };
            shutter = NewNode("Shutter");
            MeshKit.Child(shutter, "Cover", MeshKit.Prism(12, R * 0.3f, 0.5f), Look.Lit(new Color(0.35f, 0.25f, 0.14f), 0.1f), new Vector3(0f, 0f, -2.2f), Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Transform d = NewNode("Drum" + i);
                MeshKit.Child(d, "Barrel", MeshKit.Prism(12, 0.95f, 1.8f), Look.Lit(new Color(0.8f, 0.6f, 0.3f), 0.25f), Vector3.zero, Vector3.zero);
                MeshKit.Child(d, "Spring", MeshKit.Star(8, 0.62f, 0.42f, 0.3f), Look.Glow(Amber, 2.4f), new Vector3(0f, 0f, -1.1f), Vector3.zero);
                AddPart("Drum" + i, d, i * Mathf.PI * 0.5f + 0.4f, 0.36f, 44, Amber, 1.2f, 1f).ZOffset = -1.4f;
            }
            SpinSpeed = 0.35f;
        }

        protected override void Animate(float dt)
        {
            // It moves in ticks: still, then a snap round.
            tick += dt * (CoreOpen ? 2.4f : 1.4f);
            float step = Mathf.Floor(tick), k = Tunnel.EaseOut(Mathf.Min(1f, (tick - step) * 5f));
            dial.localRotation = Quaternion.Euler(0f, 0f, -(step + k) * 15f);
            for (int i = 0; i < inner.childCount; i++) inner.GetChild(i).localRotation = Quaternion.Euler(0f, 0f, (step + k) * (i % 2 == 0 ? 36f : -36f));
            heart.localRotation = Quaternion.Euler(FightTime * 30f, FightTime * 47f, 0f);
            heart.localScale = Vector3.one * (1f + 0.12f * (1f - k));
            shutter.gameObject.SetActive(!CoreOpen);
        }

        protected override void OnPartDestroyed(Part p)
        {
            SpinSpeed = -SpinSpeed * 1.15f;
            if (AnyPartAlive) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.9f);
            Juice.I.Shake(0.5f);
        }

        /// <summary>Shots struck out hour by hour round the dial, leaving three hours silent.</summary>
        IEnumerator Strike(float gap)
        {
            int from = Random.Range(0, 12), quiet = Random.Range(3, 9);
            for (int i = 0; i < 12; i++)
            {
                if (i < quiet || i > quiet + 2)
                {
                    float a = -(from + i) * Tunnel.TwoPi / 12f;
                    G.Shots.FireEnemy(CentrePos + Tunnel.Point(a, 0f, 0.3f), a, 17f, 1.3f);
                    AudioHub.I.Play(Sfx.Ping, 0.35f, 0.6f + i * 0.04f);
                }
                yield return Wait(gap);
            }
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                yield return Strike(CoreOpen ? 0.07f : 0.11f);
                yield return Wait(0.7f);
                G.AddHazard(BarGate.Door(G.HazardRoot, CoreOpen ? 3 : 2, 11f, Random.value < 0.5f ? 0.9f : -0.9f, Amber).From(Z - 2f));
                yield return Wait(1.7f);
                Part drum = RandomLivePart();
                if (drum != null) yield return AimedBurst(() => PartPos(drum), 4, 0.16f, 19f, () => !drum.Alive);
                else yield return SweepBeam(PlayerReady ? G.Player.Angle + 2.2f : 0f, (Random.value < 0.5f ? 1f : -1f) * 1.15f, 0.9f, 3f, 0.14f);
                yield return Wait(0.8f);
            }
        }
    }

    /// <summary>
    /// The Highway King (sector 17, RSG-T91): a police dreadnought across every lane, sirens turning. It sends
    /// racers down at you, throws up barricades, and rakes the ring from both guns.
    /// </summary>
    public sealed class HighwayKing : Boss
    {
        public override string Title => "HIGHWAY KING";
        public override string Subtitle => "Put out its lights, then its engine";
        public override float Z => 18f;
        static readonly Color Red = new Color(1f, 0.15f, 0.3f), Blue = new Color(0.25f, 0.45f, 1f), Cyan = new Color(0.2f, 0.95f, 1f);
        Transform hull, engine, grille;
        MeshRenderer[] bars;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            Color plate = new Color(0.16f, 0.17f, 0.32f);
            hull = NewNode("Hull");
            MeshKit.Child(hull, "Body", MeshKit.Prism(6, R * 0.72f, 2.6f), Look.Lit(plate, 0.15f), Vector3.zero, Vector3.zero);
            MeshKit.Child(hull, "Deck", MeshKit.Prism(6, R * 0.5f, 1f, Mathf.PI / 6f), Look.Lit(plate * 1.6f, 0.15f), new Vector3(0f, 0f, -1.6f), Vector3.zero);
            bars = new MeshRenderer[12];
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tunnel.TwoPi / 12f;
                bars[i] = MeshKit.Child(hull, "Light Bar", MeshKit.Box(new Vector3(0.3f, 1.5f, 0.3f)), Look.Glow(Red, 2.4f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.66f + new Vector3(0f, 0f, -1.5f), new Vector3(0f, 0f, a * Mathf.Rad2Deg)).GetComponent<MeshRenderer>();
            }
            engine = NewNode("Engine");
            engine.localPosition = new Vector3(0f, 0f, -2.2f);
            MeshKit.Child(engine, "Block", MeshKit.Star(6, R * 0.3f, R * 0.2f, 0.8f), Look.Glow(Cyan, 2.2f), Vector3.zero, Vector3.zero);
            Core = new Part { Name = "Engine", T = engine, Hp = 220, Max = 220, Color = Cyan, Size = 2.2f };
            grille = NewNode("Grille");
            for (int i = -2; i <= 2; i++) MeshKit.Child(grille, "Slat", MeshKit.Box(new Vector3(R * 0.72f, 0.42f, 0.4f)), Look.Lit(new Color(0.4f, 0.43f, 0.6f), 0.15f), new Vector3(0f, i * 0.7f, -3f), Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Transform t = NewNode("Siren" + i);
                Color c = i % 2 == 0 ? Red : Blue;
                MeshKit.Child(t, "Housing", MeshKit.Box(new Vector3(1.7f, 1f, 1.4f)), Look.Lit(plate * 2f, 0.2f), Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Lamp", MeshKit.Octa(0.62f, 0.5f, 0.5f), Look.Glow(c, 3f), new Vector3(0f, 0.1f, -0.8f), Vector3.zero);
                AddPart("Siren" + i, t, i * Mathf.PI * 0.5f + Mathf.PI * 0.25f, 0.37f, 48, c, 1.2f, 1f).ZOffset = -1.6f;
            }
            SpinSpeed = 0.42f;
        }

        protected override void Animate(float dt)
        {
            hull.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(FightTime * 0.6f) * 14f);
            int lit = Mathf.FloorToInt(FightTime * 9f);
            for (int i = 0; i < bars.Length; i++) bars[i].sharedMaterial = (i + lit) % 3 == 0 ? Look.Glow((i + lit / 3) % 2 == 0 ? Red : Blue, 3f) : Look.Lit(new Color(0.1f, 0.1f, 0.2f));
            engine.localRotation = Quaternion.Euler(0f, 0f, FightTime * (CoreOpen ? 240f : 60f));
            grille.gameObject.SetActive(!CoreOpen);
        }

        protected override void OnPartDestroyed(Part p)
        {
            SpinSpeed = -SpinSpeed * 1.1f;
            if (AnyPartAlive) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 1.2f);
            Juice.I.Shake(0.5f);
        }

        IEnumerator Pursuit(int cars, float gap)
        {
            for (int i = 0; i < cars; i++)
            {
                if (PlayerReady) G.SpawnDiver(EnemyKind.Racer, Tunnel.Point(Random.value * Tunnel.TwoPi, Z + 3f, 0.7f), G.Player.Angle + Random.Range(-0.5f, 0.5f));
                yield return Wait(gap);
            }
        }

        /// <summary>Two streams crossing over each other round the ring.</summary>
        IEnumerator Crossfire(int shots, float gap)
        {
            float a = PlayerReady ? G.Player.Angle + Mathf.PI * 0.5f : 0f;
            for (int i = 0; i < shots; i++)
            {
                G.Shots.FireEnemy(CentrePos, a + i * 0.24f, 17f, 1.1f);
                G.Shots.FireEnemy(CentrePos, a - i * 0.24f, 17f, 1.1f);
                yield return Wait(gap);
            }
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                yield return Pursuit(CoreOpen ? 4 : 3, CoreOpen ? 0.45f : 0.6f);
                yield return Wait(0.8f);
                yield return Crossfire(CoreOpen ? 18 : 13, 0.085f);
                yield return Wait(0.6f);
                float a = Random.value * Mathf.PI;
                G.AddHazard((CoreOpen ? BarGate.Girders(G.HazardRoot, a, 12f, 0.5f, -0.45f, 0.45f) : BarGate.Girders(G.HazardRoot, a, 11f, 0.35f, 0f)).From(Z - 2f));
                yield return Wait(1.6f);
                Part siren = RandomLivePart();
                yield return AimedBurst(() => siren != null ? PartPos(siren) : CentrePos, 5, 0.13f, 21f, () => siren != null && !siren.Alive);
                yield return Wait(0.8f);
            }
        }
    }

    /// <summary>
    /// The Thunderhead (sector 18, RSG-T91): the storm's own heart, five charged rods in a boiling cloud. Bolts fall
    /// where you are, then in fans with room between them, while its wind drags you round the ring.
    /// </summary>
    public sealed class Thunderhead : Boss
    {
        public override string Title => "THUNDERHEAD";
        public override string Subtitle => "Ground its five rods, then strike the eye";
        protected override float Toughness => 1.4f;
        static readonly Color Spark = new Color(0.55f, 0.85f, 1f);
        Transform cloud, eye, lid;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            cloud = NewNode("Cloud");
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.399f, r = R * (0.3f + 0.42f * (i % 4) / 3f), s = R * Random.Range(0.18f, 0.3f);
                MeshKit.Child(cloud, "Billow", MeshKit.Ico(1f, 1, 0.25f, i % 6), Look.Lit(new Color(0.2f, 0.23f, 0.36f) * (0.8f + 0.05f * (i % 5)), 0.15f), new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(-0.4f, 1.2f)), Random.insideUnitSphere * 180f, s);
            }
            eye = NewNode("Eye");
            eye.localPosition = new Vector3(0f, 0f, -2f);
            MeshKit.Child(eye, "White", MeshKit.Ico(R * 0.25f, 1), Look.Glow(new Color(0.7f, 0.92f, 1f), 1.6f), Vector3.zero, Vector3.zero);
            MeshKit.Child(eye, "Pupil", MeshKit.Octa(R * 0.07f, R * 0.17f, R * 0.1f), Look.Glow(new Color(0.1f, 0.05f, 0.35f), 1f), new Vector3(0f, 0f, -R * 0.24f), Vector3.zero);
            Core = new Part { Name = "Eye", T = eye, Hp = 240, Max = 240, Color = Spark, Size = 2.2f };
            lid = NewNode("Lid");
            MeshKit.Child(lid, "Cover", MeshKit.Ico(R * 0.32f, 1, 0.2f, 2), Look.Lit(new Color(0.24f, 0.27f, 0.42f), 0.12f), new Vector3(0f, 0f, -2.2f), Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                Transform t = NewNode("Rod" + i);
                MeshKit.Child(t, "Mast", MeshKit.Prism(6, 0.3f, 2.4f), Look.Lit(new Color(0.5f, 0.55f, 0.65f), 0.2f), Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Coil", MeshKit.Star(6, 0.85f, 0.5f, 0.3f), Look.Lit(new Color(0.3f, 0.35f, 0.5f), 0.4f), Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Tip", MeshKit.Octa(0.45f, 0.45f, 0.6f), Look.Glow(Spark, 3f), new Vector3(0f, 0f, -1.3f), Vector3.zero);
                AddPart("Rod" + i, t, i * Tunnel.TwoPi / 5f, 0.36f, 40, Spark, 1.1f, 1f).ZOffset = -1.2f;
            }
            SpinSpeed = 0.5f;
        }

        protected override void Animate(float dt)
        {
            for (int i = 0; i < cloud.childCount; i++) cloud.GetChild(i).Rotate(0f, 0f, (i % 2 == 0 ? 20f : -26f) * dt, Space.Self);
            cloud.localRotation = Quaternion.Euler(0f, 0f, FightTime * 12f);
            if (PlayerReady) eye.localRotation = Quaternion.Slerp(eye.localRotation, Quaternion.LookRotation(eye.position - G.Player.Position), dt * 3f);
            lid.gameObject.SetActive(!CoreOpen);
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (AnyPartAlive) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.5f);
            Juice.I.Flash(Spark, 0.4f);
        }

        void Drop(float angle, float warn) => G.AddHazard(Bolt.Create(G.HazardRoot, angle, warn, Spark));

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                // Bolts that follow you round.
                for (int i = 0; i < (CoreOpen ? 7 : 5); i++)
                {
                    if (PlayerReady) Drop(G.Player.Angle, CoreOpen ? 0.6f : 0.75f);
                    yield return Wait(CoreOpen ? 0.36f : 0.5f);
                }
                yield return Wait(0.8f);
                if (Random.value < 0.6f) G.AddHazard(Pull.Create(G.HazardRoot, Random.value < 0.5f ? 1.5f : -1.5f, 4f, Spark));
                yield return RingVolley(12, 70f, 13f);
                yield return Wait(0.9f);
                // A star of bolts: stand between them.
                float a = Random.value * Tunnel.TwoPi;
                for (int i = 0; i < 5; i++) Drop(a + i * Tunnel.TwoPi / 5f, 1.1f);
                yield return Wait(CoreOpen ? 0.7f : 1.3f);
                if (CoreOpen) for (int i = 0; i < 5; i++) Drop(a + (i + 0.5f) * Tunnel.TwoPi / 5f, 1.1f);
                yield return Wait(1.3f);
                yield return SpiralStream(CoreOpen ? 22 : 14, 0.33f, 0.07f, 15f);
                yield return Wait(0.7f);
            }
        }
    }

    /// <summary>
    /// The Kaleidoscope (sector 19, RSG-T91): six mirrored prisms about a lens. Everything it does, it does six times
    /// round: read one sixth of the ring and you have read it all.
    /// </summary>
    public sealed class Kaleidoscope : Boss
    {
        public override string Title => "KALEIDOSCOPE";
        public override string Subtitle => "Shatter the six prisms, then the lens";
        protected override float Toughness => 1.6f;
        public override float Z => 18f;
        Transform wheelA, wheelB, lens, cover;
        MeshRenderer lensR;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            wheelA = NewNode("Wheel A");
            wheelB = NewNode("Wheel B");
            for (int i = 0; i < 6; i++)
            {
                float a = i * Tunnel.TwoPi / 6f;
                Color c = Color.HSVToRGB(i / 6f, 0.65f, 0.9f);
                MeshKit.Child(wheelA, "Pane", MeshKit.Prism(3, R * 0.3f, 0.5f), Look.Lit(c, 0.5f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.6f, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                MeshKit.Child(wheelB, "Shard", MeshKit.Octa(R * 0.1f, R * 0.26f, 0.5f), Look.Lit(Color.HSVToRGB(Mathf.Repeat(i / 6f + 0.5f, 1f), 0.6f, 0.9f), 0.5f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 0.42f + new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            }
            lens = NewNode("Lens");
            lens.localPosition = new Vector3(0f, 0f, -1.6f);
            lensR = MeshKit.Child(lens, "Glass", MeshKit.Ico(R * 0.24f, 0), Look.Glow(Color.white, 2f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Core = new Part { Name = "Lens", T = lens, Hp = 250, Max = 250, Color = Color.white, Size = 2.2f };
            cover = NewNode("Iris");
            for (int i = 0; i < 6; i++) MeshKit.Child(cover, "Blade", MeshKit.Prism(3, R * 0.2f, 0.25f), Look.Lit(new Color(0.55f, 0.6f, 0.75f), 0.2f), new Vector3(Mathf.Cos(i * 1.0472f), Mathf.Sin(i * 1.0472f), 0f) * R * 0.15f + new Vector3(0f, 0f, -3f), new Vector3(0f, 0f, i * 60f));
            for (int i = 0; i < 6; i++)
            {
                Color c = Color.HSVToRGB(i / 6f, 0.6f, 1f);
                Transform t = NewNode("Prism" + i);
                MeshKit.Child(t, "Glass", MeshKit.Prism(3, 0.95f, 1.2f, Mathf.PI * 0.5f), Look.Lit(c, 0.8f), Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Light", MeshKit.Octa(0.3f, 0.3f, 0.3f), Look.Glow(c, 3f), new Vector3(0f, 0f, -0.9f), Vector3.zero);
                AddPart("Prism" + i, t, i * Tunnel.TwoPi / 6f, 0.34f, 36, c, 1.1f, 1f).ZOffset = -1.2f;
            }
            SpinSpeed = 0.4f;
        }

        protected override void Animate(float dt)
        {
            wheelA.localRotation = Quaternion.Euler(0f, 0f, FightTime * 34f);
            wheelB.localRotation = Quaternion.Euler(0f, 0f, FightTime * -52f);
            lens.localRotation = Quaternion.Euler(FightTime * 60f, FightTime * 80f, 0f);
            if (Core.Flash <= 0f) { Color c = Color.HSVToRGB(Mathf.Repeat(FightTime * 0.25f, 1f), 0.45f, 1f); Look.Fade(lensR, c * 2.2f, Color.black, 0.999f); }
            cover.gameObject.SetActive(!CoreOpen);
            cover.localRotation = Quaternion.Euler(0f, 0f, FightTime * 20f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            SpinSpeed = -SpinSpeed * 1.12f;
            if (AnyPartAlive) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 1.4f);
            Juice.I.Flash(Color.white, 0.4f);
        }

        /// <summary>Six arms of shots, turning: orbit with them. bend 0 is a straight pulse.</summary>
        IEnumerator Arms(int pulses, float bend, float gap, float speed)
        {
            float a = Random.value * Tunnel.TwoPi;
            for (int i = 0; i < pulses; i++)
            {
                for (int k = 0; k < 6; k++) G.Shots.FireEnemy(CentrePos, a + k * Tunnel.TwoPi / 6f, speed, 1f);
                a += bend;
                yield return Wait(gap);
            }
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                yield return Arms(CoreOpen ? 12 : 8, 0.11f, 0.17f, 14f);
                yield return Wait(0.8f);
                G.AddHazard(BarGate.Frame(G.HazardRoot, 3, 0.6f, 11f, Random.value < 0.5f ? 0.6f : -0.6f).From(Z - 2f));
                yield return Wait(1.7f);
                // Pulses that swap places: where it was safe, it won't be.
                float a = Random.value * Tunnel.TwoPi;
                for (int n = 0; n < (CoreOpen ? 5 : 3); n++)
                {
                    for (int k = 0; k < 6; k++)
                        for (int s = -1; s <= 1; s++) G.Shots.FireEnemy(CentrePos, a + (k + (n % 2) * 0.5f) * Tunnel.TwoPi / 6f + s * 0.12f, 13f, 1f);
                    AudioHub.I.Play(Sfx.Ping, 0.5f, 0.8f + n * 0.12f);
                    yield return Wait(0.75f);
                }
                yield return Wait(0.6f);
                if (CoreOpen) yield return SweepBeam(PlayerReady ? G.Player.Angle + 2.4f : 0f, (Random.value < 0.5f ? 1f : -1f) * 1.3f, 0.8f, 3f, 0.14f);
                else yield return Arms(8, -0.13f, 0.16f, 15f);
                yield return Wait(0.8f);
            }
        }
    }

    /// <summary>
    /// The Stargyre (sector 20, RSG-T91): the last one. Three great rings turning about a captive star at the edge of
    /// a black hole, six anchors holding them. It uses everything the other nineteen sectors taught you, and as each
    /// pair of anchors goes a ring falls away and it gets faster.
    /// </summary>
    public sealed class Stargyre : Boss
    {
        public override string Title => "THE STARGYRE";
        public override string Subtitle => "Break the six anchors and free the star";
        protected override float Toughness => 1.6f;
        public override float Z => 20f;
        static readonly Color Violet = new Color(0.65f, 0.35f, 1f), Gold = new Color(1f, 0.75f, 0.3f);
        readonly Transform[] rings = new Transform[3];
        Transform star;
        int lost;

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            for (int i = 0; i < 3; i++)
            {
                rings[i] = NewNode("Ring" + i);
                float r = R * (0.86f - i * 0.17f);
                MeshKit.Child(rings[i], "Band", MeshKit.Arc(r - 0.42f, r, 0f, Tunnel.TwoPi, 48, 0.7f), Look.Lit(new Color(0.3f, 0.24f, 0.45f), 0.25f), Vector3.zero, Vector3.zero);
                MeshKit.Child(rings[i], "Inlay", MeshKit.Arc(r - 0.27f, r - 0.15f, 0f, Tunnel.TwoPi, 48, 0.8f), Look.Glow(i == 1 ? Gold : Violet, 2f), Vector3.zero, Vector3.zero);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Tunnel.TwoPi / 8f;
                    MeshKit.Child(rings[i], "Stud", MeshKit.Octa(0.3f, 0.3f, 0.6f), Look.Glow(Gold, 1.5f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (r - 0.2f), Vector3.zero);
                }
            }
            star = NewNode("Star");
            MeshKit.Child(star, "Body", MeshKit.Ico(R * 0.23f, 1), Look.Glow(new Color(1f, 0.9f, 0.6f), 2.8f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++) MeshKit.Child(star, "Flare", MeshKit.Star(4, R * 0.42f, R * 0.06f, 0.1f), Look.Glow(Gold, 1.8f), Vector3.zero, new Vector3(i * 60f, i * 60f, i * 30f));
            Core = new Part { Name = "Star", T = star, Hp = 320, Max = 320, Color = Gold, Size = 3f };
            for (int i = 0; i < 6; i++)
            {
                Transform t = NewNode("Anchor" + i);
                MeshKit.Child(t, "Claw", MeshKit.Pyramid(4, 0.9f, 1.8f), Look.Lit(new Color(0.45f, 0.35f, 0.65f), 0.35f), new Vector3(0f, -0.8f, 0f), Vector3.zero);
                MeshKit.Child(t, "Light", MeshKit.Ico(0.5f, 0), Look.Glow(i % 2 == 0 ? Violet : Gold, 2.8f), new Vector3(0f, 0.1f, -0.8f), Vector3.zero);
                AddPart("Anchor" + i, t, i * Tunnel.TwoPi / 6f, 0.35f, 46, i % 2 == 0 ? Violet : Gold, 1.3f, 1f).ZOffset = -1.6f;
            }
            SpinSpeed = 0.4f;
        }

        protected override void Animate(float dt)
        {
            float w = 1f + lost * 0.25f;
            rings[0].localRotation = Quaternion.Euler(Mathf.Sin(FightTime * 0.7f * w) * 22f, FightTime * 14f * w % 360f * 0.12f, FightTime * 30f * w);
            rings[1].localRotation = Quaternion.Euler(FightTime * 47f * w, 0f, FightTime * -22f);
            rings[2].localRotation = Quaternion.Euler(0f, FightTime * 66f * w, FightTime * 35f);
            star.localRotation = Quaternion.Euler(FightTime * 25f, FightTime * 35f, FightTime * 15f);
            star.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(FightTime * (CoreOpen ? 11f : 4f)));
        }

        protected override void OnPartDestroyed(Part p)
        {
            lost++;
            SpinSpeed = -SpinSpeed * 1.12f;
            if (lost % 2 == 0)
            {
                Transform r = rings[lost / 2 - 1];
                r.gameObject.SetActive(false);
                Effects.I.Burst(CentrePos, Violet, 4f, 40);
                Effects.I.Debris(CentrePos, new Color(0.4f, 0.32f, 0.6f), 12, 2f);
                AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.8f);
                Juice.I.Shake(0.7f);
            }
            if (AnyPartAlive) return;
            CoreOpen = true;
            AudioHub.I.Play(Sfx.Warning, 0.8f, 0.8f);
            Juice.I.Flash(Gold, 0.5f);
        }

        float Either(float v) => Random.value < 0.5f ? v : -v;

        protected override IEnumerator Fight()
        {
            yield return Wait(0.6f);
            int n = 0;
            while (true)
            {
                int stage = CoreOpen ? 3 : lost / 2;
                switch (n++ % 5)
                {
                    case 0:
                        yield return RingVolley(12 + stage * 2, 66f - stage * 4f, 13f + stage);
                        yield return Wait(0.5f);
                        yield return RingVolley(12 + stage * 2, 66f - stage * 4f, 13f + stage);
                        break;
                    case 1:
                        G.AddHazard(BarGate.Door(G.HazardRoot, stage >= 2 ? 3 : 2, 11f, Either(0.8f + stage * 0.1f), Violet).From(Z - 2f));
                        yield return Wait(1.7f);
                        if (stage >= 1) { G.AddHazard(BarGate.Frame(G.HazardRoot, 3, 0.6f, 12f, Either(0.5f)).From(Z - 2f)); yield return Wait(1.5f); }
                        break;
                    case 2:
                        G.AddHazard(Pull.Create(G.HazardRoot, Either(1.3f + stage * 0.2f), 4.5f, Violet));
                        yield return SpiralStream(16 + stage * 4, 0.34f, 0.075f, 15f);
                        break;
                    case 3:
                        for (int i = 0; i < 4 + stage; i++)
                        {
                            if (PlayerReady) G.AddHazard(Bolt.Create(G.HazardRoot, G.Player.Angle, 0.75f - stage * 0.05f, Gold));
                            yield return Wait(0.46f - stage * 0.03f);
                        }
                        break;
                    default:
                        yield return SweepBeam(PlayerReady ? G.Player.Angle + 2.3f : 0f, Either(1f + stage * 0.12f), 0.9f, 3f, 0.14f);
                        break;
                }
                yield return Wait(1f - stage * 0.13f);
            }
        }
    }
}
