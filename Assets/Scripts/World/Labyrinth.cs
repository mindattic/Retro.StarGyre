using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Iron Citadel's labyrinth (RSG-T74): the run through the inside of a vast battle station. A tight,
    /// claustrophobic corridor of gunmetal wall panels laid along the flight line in staggered lanes (no hoops -
    /// the walls are long plates at varied radius and tilt, with dark gaps where side passages branch off),
    /// greebled blocks, white strip lights running with you, red warning beacons, cross-corridors flashing past
    /// above and below, deep shafts dropping away under the floor, cables hanging and sparking, and wall turrets
    /// swivelling. The corridor turns hard now and then: a kink ahead swings everything beyond it aside and
    /// straightens as you reach it. Station alerts flush the fog red. Scenery only - nothing collides, nothing
    /// can be shot, and it stays out of the middle of the view. Positions are kept straight and drawn through the
    /// rail's bend plus the corridor's own turn; the rail may run backwards, so everything wraps at whichever end
    /// it leaves. While shown it owns the fog and the camera background.
    /// </summary>
    public sealed class Labyrinth : MonoBehaviour
    {
        const float Back = Tunnel.CameraZ - 14f, Front = 180f, Span = Front - Back;
        const int Lanes = 10, PanelsPerLane = 6, GreebleCount = 36, StripLanes = 6, StripsPerLane = 4;
        const int BeaconCount = 16, CrossCount = 4, ShaftCount = 3, CableCount = 6, TurretCount = 6;
        const float WallRadius = 14.5f;     // the corridor's inner face; the play field stays inside it

        static readonly Color Gunmetal = new Color(0.22f, 0.23f, 0.26f);
        static readonly Color DarkMetal = new Color(0.12f, 0.125f, 0.14f);
        static readonly Color StripWhite = new Color(0.85f, 0.92f, 1f);
        static readonly Color Warning = new Color(1f, 0.12f, 0.1f);
        static readonly Color SparkColor = new Color(1f, 0.85f, 0.55f);
        static readonly Color FogBase = new Color(0.035f, 0.036f, 0.045f);
        static readonly Color FogAlert = new Color(0.17f, 0.02f, 0.025f);
        static readonly Color Background = new Color(0.008f, 0.008f, 0.012f);

        sealed class Item
        {
            public Transform T, Head;
            public MeshRenderer R;
            public Vector3 Pos, Tip;
            public float Phase, Next;
        }

        Railscape rail;
        Transform root;
        Item[] panels, greebles, strips, beacons, crosses, shafts, cables, turrets;
        float clock, alert, alertIn;
        // The corridor's next hard turn: where it is (scrolling toward you), which way, and how hard.
        float turnZ = 999f, turnIn, turnAmount;
        Vector2 turnDir;

        public void Init(Railscape rail)
        {
            this.rail = rail;
            root = new GameObject("Labyrinth Root").transform;
            root.SetParent(transform, false);
            Mesh box = MeshKit.Box(Vector3.one);
            Material[] wall = { Skins.Of(Surface.Plate, Gunmetal, 10f, 0.04f, new Color(1.6f, 0.5f, 0.3f)), Skins.Of(Surface.Plate, DarkMetal, 8f), Skins.Of(Surface.Plate, Gunmetal * 1.15f, 12f, 0.04f, new Color(0.4f, 1.2f, 1.6f)) };

            // Wall panels: long plates in lanes round the corridor, staggered along z with dark gaps between.
            panels = new Item[Lanes * PanelsPerLane];
            for (int lane = 0; lane < Lanes; lane++)
            {
                float laneAngle = lane * Tunnel.TwoPi / Lanes;
                bool recessed = lane % 4 == 2;          // a deeper lane: an alcove or side passage
                float z = Back + Random.Range(0f, 10f);
                for (int k = 0; k < PanelsPerLane; k++)
                {
                    float len = Random.Range(16f, 26f);
                    float a = laneAngle + Random.Range(-0.05f, 0.05f);
                    float r = (recessed ? Random.Range(17.5f, 20f) : Random.Range(WallRadius, 16.5f)) + 0.25f;
                    float width = 2f * r * Mathf.Tan(Mathf.PI / Lanes) * 1.08f;
                    var it = new Item { T = MeshKit.Make("Panel", box, wall[(lane + k) % wall.Length], root).transform };
                    it.T.localScale = new Vector3(width, 0.5f, len);
                    it.T.localRotation = Quaternion.Euler(Random.Range(-1.5f, 1.5f), Random.Range(-1.5f, 1.5f), a * Mathf.Rad2Deg + 90f + Random.Range(-6f, 6f));
                    it.Pos = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z + len * 0.5f);
                    panels[lane * PanelsPerLane + k] = it;
                    z += len + Random.Range(0.5f, 6f);
                }
            }

            // Greebles: blocks and housings bolted to the walls.
            greebles = new Item[GreebleCount];
            for (int i = 0; i < GreebleCount; i++)
            {
                float a = Random.value * Tunnel.TwoPi;
                float r = Random.Range(WallRadius - 0.1f, 15.6f);
                var it = new Item { T = MeshKit.Make("Greeble", box, wall[i % wall.Length], root).transform };
                it.T.localScale = new Vector3(Random.Range(1f, 2.8f), Random.Range(0.4f, 1f), Random.Range(1f, 4.5f));
                it.T.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                it.Pos = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Back + Random.value * Span);
                greebles[i] = it;
            }

            // Strip lights running along z between the panel lanes.
            strips = new Item[StripLanes * StripsPerLane];
            Material strip = Look.Glow(new Color(0.4f, 0.46f, 0.55f), 0.8f);   // scenery stays dim (RSG-T88)
            for (int lane = 0; lane < StripLanes; lane++)
            {
                float a = (lane + 0.5f) * Tunnel.TwoPi / StripLanes + Mathf.PI / Lanes;
                for (int k = 0; k < StripsPerLane; k++)
                {
                    var it = new Item { T = MeshKit.Make("Strip", box, strip, root).transform };
                    it.R = it.T.GetComponent<MeshRenderer>();
                    it.T.localScale = new Vector3(0.18f, 0.18f, Random.Range(7f, 12f));
                    it.T.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    it.Pos = new Vector3(Mathf.Cos(a) * (WallRadius - 0.2f), Mathf.Sin(a) * (WallRadius - 0.2f), Back + (k + Random.Range(0f, 0.6f)) * Span / StripsPerLane);
                    it.Phase = Random.value * 10f;
                    strips[lane * StripsPerLane + k] = it;
                }
            }

            // Red warning beacons.
            beacons = new Item[BeaconCount];
            Material red = Look.Glow(Warning, 3f);
            for (int i = 0; i < BeaconCount; i++)
            {
                float a = Random.value * Tunnel.TwoPi;
                var it = new Item { T = MeshKit.Make("Beacon", box, red, root).transform, Phase = Random.value * Tunnel.TwoPi };
                it.R = it.T.GetComponent<MeshRenderer>();
                it.T.localScale = new Vector3(0.5f, 0.35f, 0.8f);
                it.T.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                it.Pos = new Vector3(Mathf.Cos(a) * (WallRadius - 0.15f), Mathf.Sin(a) * (WallRadius - 0.15f), Back + Random.value * Span);
                beacons[i] = it;
            }

            // Cross-corridors: lit slots in the ceiling and floor, a passage crossing ours, flashing past.
            crosses = new Item[CrossCount];
            // Dim, and set well back in the wall (RSG-T88): bright and full width they read as bars across the ring,
            // and nothing happened when you flew through them. What can kill you is edged in red.
            Material slot = Look.Glow(new Color(0.3f, 0.36f, 0.46f), 0.5f);
            for (int i = 0; i < CrossCount; i++)
            {
                var it = new Item { T = new GameObject("Cross").transform };
                it.T.SetParent(root, false);
                for (int s = -1; s <= 1; s += 2)
                {
                    MeshKit.Child(it.T, "Slot", box, slot, new Vector3(0f, s * (WallRadius + 3.2f), 0f), Vector3.zero).transform.localScale = new Vector3(16f, 0.3f, 1.4f);
                    MeshKit.Child(it.T, "Lip", box, wall[1], new Vector3(0f, s * (WallRadius + 2.6f), 1.1f), Vector3.zero).transform.localScale = new Vector3(16f, 0.6f, 0.5f);
                    MeshKit.Child(it.T, "Lamp", box, red, new Vector3(Random.Range(-10f, 10f), s * (WallRadius + 0.3f), -0.9f), Vector3.zero).transform.localScale = new Vector3(0.6f, 0.3f, 0.3f);
                }
                it.Pos = new Vector3(0f, 0f, Back + (i + 0.5f) * Span / CrossCount);
                crosses[i] = it;
            }

            // Shafts dropping away beneath the floor: ledges of light getting fainter the deeper they go.
            shafts = new Item[ShaftCount];
            for (int i = 0; i < ShaftCount; i++)
            {
                var it = new Item { T = new GameObject("Shaft").transform };
                it.T.SetParent(root, false);
                // RSG-T75: centred so the 36-tall walls stop at the floor; at -22 they poked up through it into the ring.
                for (int s = -1; s <= 1; s += 2)
                    MeshKit.Child(it.T, "Wall", box, wall[1], new Vector3(s * 4.5f, -WallRadius - 18f, 0f), Vector3.zero).transform.localScale = new Vector3(0.6f, 36f, 9f);
                for (int k = 0; k < 4; k++)
                    MeshKit.Child(it.T, "Ledge", box, Look.Glow(StripWhite, 1.8f - k * 0.4f), new Vector3(0f, -WallRadius - 2f - k * 9f, 4f), Vector3.zero).transform.localScale = new Vector3(8.4f, 0.25f, 0.5f);
                it.Pos = new Vector3(Random.Range(-5f, 5f), 0f, Back + (i + 0.3f) * Span / ShaftCount);
                shafts[i] = it;
            }

            // Cables hanging from the ceiling, swaying; their ends spark.
            cables = new Item[CableCount];
            Material cableMat = Look.Lit(new Color(0.08f, 0.08f, 0.09f));
            for (int i = 0; i < CableCount; i++)
            {
                float len = Random.Range(3.5f, 6.5f);
                var it = new Item { T = new GameObject("Cable").transform, Phase = Random.value * 10f, Next = Random.Range(0.3f, 2f) };
                it.T.SetParent(root, false);
                MeshKit.Child(it.T, "Line", box, cableMat, new Vector3(0f, -len * 0.5f, 0f), Vector3.zero).transform.localScale = new Vector3(0.12f, len, 0.12f);
                it.Tip = new Vector3(0f, -len, 0f);
                // Hung from the upper wall, kept to the sides so they never dangle into the middle.
                float x = (Random.value < 0.5f ? -1f : 1f) * Random.Range(10.5f, 12.5f);
                it.Pos = new Vector3(x, Mathf.Sqrt(Mathf.Max(0f, (WallRadius + 0.5f) * (WallRadius + 0.5f) - x * x)), Back + Random.value * Span);
                cables[i] = it;
            }

            // Wall turrets: a housing and a swivelling twin barrel with a muzzle that flashes.
            turrets = new Item[TurretCount];
            for (int i = 0; i < TurretCount; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / TurretCount + Random.Range(-0.2f, 0.2f);
                var it = new Item { T = new GameObject("Turret").transform, Phase = Random.value * 10f, Next = Random.Range(0.5f, 2f) };
                it.T.SetParent(root, false);
                it.T.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                MeshKit.Child(it.T, "Housing", box, wall[0], Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1.4f, 0.7f, 1.4f);
                it.Head = new GameObject("Head").transform;
                it.Head.SetParent(it.T, false);
                it.Head.localPosition = new Vector3(0f, -0.5f, 0f);
                for (int s = -1; s <= 1; s += 2)
                    MeshKit.Child(it.Head, "Barrel", box, wall[1], new Vector3(s * 0.18f, 0f, -0.8f), Vector3.zero).transform.localScale = new Vector3(0.14f, 0.14f, 1.6f);
                it.R = MeshKit.Child(it.Head, "Muzzle", MeshKit.Octa(0.3f, 0.3f, 0.3f), Look.Glow(Warning, 3.5f), new Vector3(0f, 0f, -1.7f), Vector3.zero).GetComponent<MeshRenderer>();
                it.R.enabled = false;
                it.Pos = new Vector3(Mathf.Cos(a) * (WallRadius + 0.1f), Mathf.Sin(a) * (WallRadius + 0.1f), Back + Random.value * Span);
                turrets[i] = it;
            }

            Show(false);
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (!on) return;
            clock = 0f;
            alert = 0f;
            alertIn = Random.Range(5f, 9f);
            turnZ = 999f;
            turnIn = Random.Range(2f, 4f);
        }

        /// <summary>The corridor's turn: beyond the kink everything swings aside, less as the kink comes close.</summary>
        Vector3 Kink(float z)
        {
            if (turnZ > Front + 50f) return Vector3.zero;
            float d = z - turnZ;
            if (d <= 0f) return Vector3.zero;
            float w = Mathf.Clamp01((turnZ - Tunnel.CameraZ) / 45f);
            float off = Mathf.Min(d * turnAmount, 32f) * w;
            return new Vector3(turnDir.x * off, turnDir.y * off, 0f);
        }

        Vector3 Drawn(Vector3 p) => p + rail.Bend(Mathf.Min(p.z, 200f)) + Kink(p.z);

        static void Wrap(ref Vector3 p)
        {
            if (p.z < Back) p.z += Span;
            else if (p.z > Front) p.z -= Span;
        }

        public void Tick(float dt, float railSpeed)
        {
            if (!gameObject.activeSelf) return;
            clock += dt;
            float move = railSpeed * dt;

            // Turns: one at a time, met head-on; none while the rail runs backwards.
            if (turnZ <= Front + 50f)
            {
                turnZ -= move;
                if (turnZ < Tunnel.CameraZ - 4f || turnZ > Front + 40f) { turnZ = 999f; turnIn = Random.Range(3f, 6.5f); }
            }
            else if (railSpeed > 0f)
            {
                turnIn -= dt;
                if (turnIn <= 0f)
                {
                    turnZ = Front + 5f;
                    float a = Random.value * Tunnel.TwoPi;
                    turnDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    turnAmount = Random.Range(0.18f, 0.32f);
                }
            }

            // Station alerts: the fog flushes red and the beacons race.
            alertIn -= dt;
            if (alertIn <= 0f) { alertIn = Random.Range(7f, 13f); alert = 1f; }
            alert = Mathf.Max(0f, alert - dt * 0.55f);
            float pulse = alert * (0.5f + 0.5f * Mathf.Sin(clock * 14f));
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(FogBase, FogAlert, pulse);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 125f;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = Color.Lerp(Background, FogAlert * 0.4f, pulse);

            for (int i = 0; i < panels.Length; i++) Step(panels[i], move);
            for (int i = 0; i < greebles.Length; i++) Step(greebles[i], move);

            for (int i = 0; i < strips.Length; i++)
            {
                Item s = strips[i];
                Step(s, move);
                // Now and then a strip stutters.
                s.R.enabled = Mathf.PerlinNoise(clock * 3f, s.Phase) > 0.18f;
            }

            float blinkRate = alert > 0.05f ? 16f : 5f;
            for (int i = 0; i < beacons.Length; i++)
            {
                Item b = beacons[i];
                Step(b, move);
                b.R.enabled = Mathf.Sin(clock * blinkRate + b.Phase) > 0f;
            }

            for (int i = 0; i < crosses.Length; i++) Step(crosses[i], move);
            for (int i = 0; i < shafts.Length; i++) Step(shafts[i], move);

            for (int i = 0; i < cables.Length; i++)
            {
                Item c = cables[i];
                Step(c, move);
                c.T.localRotation = Quaternion.Euler(Mathf.Sin(clock * 1.3f + c.Phase) * 10f, 0f, Mathf.Sin(clock * 0.9f + c.Phase * 2f) * 14f);
                c.Next -= dt;
                if (c.Next <= 0f)
                {
                    c.Next = Random.Range(0.4f, 2.2f);
                    if (c.Pos.z > 4f && c.Pos.z < 90f) Effects.I.Sparks(c.T.TransformPoint(c.Tip), SparkColor, 3);
                }
            }

            for (int i = 0; i < turrets.Length; i++)
            {
                Item t = turrets[i];
                Step(t, move);
                t.Head.localRotation = Quaternion.Euler(Mathf.Sin(clock * 0.8f + t.Phase) * 35f, Mathf.Sin(clock * 0.6f + t.Phase * 1.7f) * 40f, 0f);
                t.Next -= dt;
                if (t.Next <= 0f) { t.Next = Random.Range(0.6f, 2.2f); t.R.enabled = true; }
                else if (t.R.enabled && t.Next < 1.9f) t.R.enabled = false;   // a muzzle flash lasts a moment
            }
        }

        void Step(Item it, float move)
        {
            it.Pos.z -= move;
            Wrap(ref it.Pos);
            it.T.localPosition = Drawn(it.Pos);
        }
    }
}
