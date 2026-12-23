using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What a rail sector flies through (RSG-T52). None keeps the open-space look of sectors 1-3. Battle is the
    /// crystal field with a war going on around it (RSG-T56), Ocean the dive to an ocean planet (RSG-T57), Gut the
    /// inside of the sea eel that swallows you (RSG-T59), Rig the sea of oil platforms (RSG-T61, Ocean's surface
    /// with the platforms on it), Graveyard the wreck-strewn aftermath of the Glass Front battle (RSG-T63), Nebula the
    /// psychedelic cloud the endless worm lives in (RSG-T65); Ice, Lava, Jungle, Facility and Labyrinth
    /// the planet and station sectors (RSG-T70..T74); Clockwork, City, Storm, Prisms and BlackHole the far frontier's
    /// (RSG-T91), which share the <see cref="Scenic"/> base and are built the first time they are flown.
    /// </summary>
    public enum Scenery { None, Battle, Ocean, Cavern, Gut, Rig, Graveyard, Nebula, Ice, Lava, Jungle, Facility, Labyrinth, Clockwork, City, Storm, Prisms, BlackHole }

    /// <summary>
    /// The ride on a rail (RSG-T52): instead of concentric rings, space itself streams past - drifting dust, rocks
    /// sliding by outside the orbit, or the broken walls of a cavern. The rail bends: everything ahead is pushed
    /// sideways by an amount that grows with the square of its distance (the old road-racer curve), so distant
    /// scenery swings in toward the centre as it nears and the view reads as a turning flight. The camera banks
    /// into the turn. None of it collides or blocks shots; the hazards stay on the cone of fire, where they were.
    /// Backdrop owns it and ticks it before laying out its stars, so both use the same bend.
    /// </summary>
    public sealed class Railscape : MonoBehaviour
    {
        const int DustCount = 420;
        const int PropCount = 230;
        const float NearZ = Tunnel.CameraZ - 2f;
        const float FarSpawnMin = 110f, FarSpawnMax = 135f;

        sealed class Prop
        {
            public Transform T;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public float Angle, Radius, Z, SpeedMul;
            public Vector3 Spin;
            public bool Fixed;          // cavern wall: no tumbling, it's rock face
        }

        Theme theme = new Theme();
        Vector3[] dustPos;
        float[] dustMul, dustSize;
        Vector3[] dustVerts;
        Mesh dustMesh;
        MeshRenderer dustRenderer;
        Prop[] props;
        int livePropCount;
        float bendX, bendY, clock;
        bool banking;
        Battle battle;
        Ocean ocean;
        Gut gut;
        Rig rig;
        Graveyard graveyard;
        Nebula nebula;
        Ice ice;
        Lava lava;
        Jungle jungle;
        Facility facility;
        Labyrinth labyrinth;
        float scenicBreakIn;
        Scenic scenic;
        readonly System.Collections.Generic.Dictionary<Scenery, Scenic> scenics = new System.Collections.Generic.Dictionary<Scenery, Scenic>();

        /// <summary>Whether the backdrop's star streaks belong in this view (not inside rock or under water).</summary>
        public bool StarsVisible => theme.Scenery == Scenery.None || theme.Scenery == Scenery.Battle || theme.Scenery == Scenery.Graveyard
                                    || theme.Scenery == Scenery.BlackHole
                                    || (theme.Scenery == Scenery.Ocean && ocean.StarsVisible);

        /// <summary>Multiplies the rail's speed; negative flies backwards (the expulsion, RSG-T60).</summary>
        public float SpeedScale { get; set; } = 1f;

        /// <summary>
        /// The climb out of the atmosphere (RSG-T62): the whole scene sinks by this much, more the further away it
        /// is, so the world falls away below as you rocket upward.
        /// </summary>
        public float Lift { get; set; }

        /// <summary>
        /// A fog and sky laid over whatever the scenery sets, weighted 0..1 (the ascent's black smoke and thinning
        /// air, RSG-T62). Applied after the scenery ticks, so it wins; a theme change clears the weight (RSG-T75), so
        /// whoever drives it must set it again after switching theme.
        /// </summary>
        public Color OverrideColor { get; set; }
        public float OverrideStart { get; set; } = 2f;
        public float OverrideEnd { get; set; } = 30f;
        public float OverrideWeight { get; set; }

        /// <summary>Degrees added to the camera's bank: the expulsion tumbles you (RSG-T60).</summary>
        public float SpinDeg { get; set; }

        public Ocean OceanView => ocean;
        public Theme CurrentTheme => theme;

        /// <summary>The ocean sector's stage, set by its level steps (RSG-T57).</summary>
        public void SetOceanPhase(OceanPhase p) { if (theme.Scenery == Scenery.Ocean) ocean.SetPhase(p); }

        public static Railscape I { get; private set; }
        public bool Active => theme.Scenery != Scenery.None;

        /// <summary>Sideways offset of the rail at depth z: zero at the camera, growing with distance squared.</summary>
        public Vector3 Bend(float z)
        {
            if (!Active) return Vector3.zero;
            float d = Mathf.Max(0f, z - Tunnel.CameraZ);
            float k = d * d * 0.0016f;
            return new Vector3(bendX * k, bendY * k - Lift * (0.3f + d * 0.02f), 0f);
        }

        void Awake()
        {
            I = this;
            dustPos = new Vector3[DustCount];
            dustMul = new float[DustCount];
            dustSize = new float[DustCount];
            for (int i = 0; i < DustCount; i++) SpawnDust(i, Random.Range(NearZ + 1f, FarSpawnMax));
            dustVerts = new Vector3[DustCount * 4];
            var idx = new int[DustCount * 6];
            for (int i = 0; i < DustCount; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            dustMesh = new Mesh { name = "dust" };
            dustMesh.MarkDynamic();
            dustMesh.vertices = dustVerts;
            dustMesh.triangles = idx;
            dustMesh.bounds = new Bounds(new Vector3(0, 0, 60), new Vector3(240, 240, 240));
            dustRenderer = MeshKit.Make("Dust", dustMesh, Look.Glow(theme.Dust, 0.8f), transform).GetComponent<MeshRenderer>();
            dustRenderer.enabled = false;

            props = new Prop[PropCount];
            for (int i = 0; i < PropCount; i++)
            {
                GameObject go = MeshKit.Make("Prop" + i, MeshKit.Ico(1f, 1, 0.3f, i % 6), Look.Lit(theme.Rock), transform);
                props[i] = new Prop { T = go.transform, Filter = go.GetComponent<MeshFilter>(), Renderer = go.GetComponent<MeshRenderer>() };
                go.SetActive(false);
            }

            battle = new GameObject("Battle").AddComponent<Battle>();
            battle.transform.SetParent(transform, false);
            battle.Init(this);
            battle.Show(false);
            ocean = new GameObject("Ocean").AddComponent<Ocean>();
            ocean.transform.SetParent(transform, false);
            ocean.Init(this);
            ocean.Show(false);
            gut = new GameObject("Gut").AddComponent<Gut>();
            gut.transform.SetParent(transform, false);
            gut.Init(this);
            gut.Show(false);
            rig = new GameObject("Rig").AddComponent<Rig>();
            rig.transform.SetParent(transform, false);
            rig.Init(this);
            rig.Show(false);
            graveyard = new GameObject("Graveyard").AddComponent<Graveyard>();
            graveyard.transform.SetParent(transform, false);
            graveyard.Init(this);
            graveyard.Show(false);
            nebula = new GameObject("Nebula").AddComponent<Nebula>();
            nebula.transform.SetParent(transform, false);
            nebula.Init(this);
            nebula.Show(false);
            ice = new GameObject("Ice").AddComponent<Ice>();
            ice.transform.SetParent(transform, false);
            ice.Init(this);
            ice.Show(false);
            lava = new GameObject("Lava").AddComponent<Lava>();
            lava.transform.SetParent(transform, false);
            lava.Init(this);
            lava.Show(false);
            jungle = new GameObject("Jungle").AddComponent<Jungle>();
            jungle.transform.SetParent(transform, false);
            jungle.Init(this);
            jungle.Show(false);
            facility = new GameObject("Facility").AddComponent<Facility>();
            facility.transform.SetParent(transform, false);
            facility.Init(this);
            facility.Show(false);
            labyrinth = new GameObject("Labyrinth").AddComponent<Labyrinth>();
            labyrinth.transform.SetParent(transform, false);
            labyrinth.Init(this);
            labyrinth.Show(false);
        }

        public void SetTheme(Theme t)
        {
            theme = t;
            dustRenderer.enabled = Active && (t.Scenery == Scenery.Battle || t.Scenery == Scenery.Cavern);   // the ocean brings its own spray and bubbles
            dustRenderer.sharedMaterial = Look.Glow(t.Dust, 0.85f);
            switch (t.Scenery)
            {
                case Scenery.Battle: livePropCount = 70; break;
                case Scenery.Cavern: livePropCount = 170; break;
                default: livePropCount = 0; break;
            }
            for (int i = 0; i < PropCount; i++)
            {
                Prop p = props[i];
                bool live = i < livePropCount;
                p.T.gameObject.SetActive(live);
                if (live) Dress(p, i, Random.Range(NearZ + 4f, FarSpawnMax));
            }
            battle.Show(t.Scenery == Scenery.Battle);
            ocean.Show(t.Scenery == Scenery.Ocean || t.Scenery == Scenery.Rig);
            // The rig sector rides the sea already in place: a second Skim skips the levelling-out and the planet.
            if (t.Scenery == Scenery.Rig) { ocean.SetPhase(OceanPhase.Skim); ocean.SetPhase(OceanPhase.Skim); }
            gut.Show(t.Scenery == Scenery.Gut);
            rig.Show(t.Scenery == Scenery.Rig);
            graveyard.Show(t.Scenery == Scenery.Graveyard);
            nebula.Show(t.Scenery == Scenery.Nebula);
            ice.Show(t.Scenery == Scenery.Ice);
            lava.Show(t.Scenery == Scenery.Lava);
            jungle.Show(t.Scenery == Scenery.Jungle);
            facility.Show(t.Scenery == Scenery.Facility);
            labyrinth.Show(t.Scenery == Scenery.Labyrinth);
            if (scenic != null) scenic.Show(false);
            scenic = ScenicFor(t.Scenery);
            if (scenic != null) scenic.Show(true);
            Lift = 0f;
            // RSG-T75: quitting mid-ascent left the soot fog on for every later sector. The ascent's own loop sets the
            // weight again in the same step it switches theme, so clearing it here costs it nothing.
            OverrideWeight = 0f;
            SpeedScale = 1f;
            if (SpinDeg != 0f && Juice.I != null) { Juice.I.ShiftRoll(SpinDeg); SpinDeg = 0f; }
            if (!Active)
            {
                bendX = bendY = 0f;
                if (Juice.I != null) Juice.I.Sway = Vector3.zero;
                if (banking && Juice.I != null) Juice.I.Bank = 0f;
                banking = false;
            }
        }

        /// <summary>The frontier sectors' scenery, built on first use (RSG-T91); null for every other kind.</summary>
        Scenic ScenicFor(Scenery kind)
        {
            if (scenics.TryGetValue(kind, out Scenic s)) return s;
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(transform, false);
            switch (kind)
            {
                case Scenery.Clockwork: s = go.AddComponent<Clockwork>(); break;
                case Scenery.City: s = go.AddComponent<City>(); break;
                case Scenery.Storm: s = go.AddComponent<Storm>(); break;
                case Scenery.Prisms: s = go.AddComponent<Prisms>(); break;
                case Scenery.BlackHole: s = go.AddComponent<BlackHole>(); break;
                default: Destroy(go); return null;
            }
            s.Init(this);
            scenics[kind] = s;
            return s;
        }

        void SpawnDust(int i, float z)
        {
            // Dust fills the whole view, the middle of the tunnel included: it is what tells you you're moving.
            float a = Random.value * Tunnel.TwoPi;
            float r = Mathf.Sqrt(Random.value) * 26f + 0.5f;
            dustPos[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            dustMul[i] = Random.Range(0.8f, 1.25f);
            dustSize[i] = Random.Range(0.035f, 0.11f);
        }

        /// <summary>Give a prop its shape, place and spin for the current scenery.</summary>
        void Dress(Prop p, int i, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.SpeedMul = 1f;
            p.Fixed = false;
            Vector3 scale;
            Mesh mesh;
            Material mat;
            switch (theme.Scenery)
            {
                case Scenery.Battle:
                {
                    // Crystalline asteroids drifting through the war: glowing spike clusters of every size, well
                    // outside the ring. Scenery only - the ones you can hit are the hazards (Crystal).
                    p.Radius = Random.Range(16f, 48f);
                    float f = Random.value;
                    float sz = f < 0.55f ? Random.Range(0.8f, 2f) : f < 0.9f ? Random.Range(2f, 4.5f) : Random.Range(4.5f, 9f);
                    scale = new Vector3(sz * 0.7f, sz * Random.Range(1.1f, 1.9f), sz * 0.7f);
                    bool spike = Random.value < 0.6f;
                    mesh = spike ? MeshKit.Pyramid(4, 1f, 1f) : MeshKit.Octa(1f, 1f, 1f);
                    Color c = Random.value < 0.5f ? theme.Rock : theme.Accent;
                    mat = Look.Lit(Shade(c, 0.15f), Random.Range(0.25f, 0.6f));
                    p.SpeedMul = Random.Range(0.8f, 1.1f);
                    p.Spin = Random.insideUnitSphere * Mathf.Lerp(50f, 8f, sz / 9f);
                    break;
                }
                default: // Cavern
                {
                    // An uneven rock tube: lumps, spikes reaching in from the walls, and the odd glowing crystal.
                    p.Fixed = true;
                    p.Spin = Vector3.zero;
                    float wobble = Mathf.PerlinNoise(p.Angle * 0.8f, z * 0.03f + i * 0.01f);
                    p.Radius = 16.5f + wobble * 6f;
                    float roll = Random.value;
                    if (roll < 0.62f)
                    {
                        float c = Random.Range(2.8f, 5f);
                        scale = new Vector3(c * Random.Range(0.8f, 1.3f), c * Random.Range(0.5f, 0.8f), c * Random.Range(0.9f, 1.6f));
                        mesh = MeshKit.Ico(1f, 1, 0.38f, i % 6);
                        mat = Look.Lit(Shade(theme.Rock, 0.22f));
                    }
                    else if (roll < 0.9f)
                    {
                        // Tips stop short of the orbit so nothing scenic ever sits over the ship.
                        float h = Mathf.Min(Random.Range(3f, 7f), p.Radius - 11f);
                        scale = new Vector3(Random.Range(0.9f, 1.6f), h, Random.Range(0.9f, 1.6f));
                        mesh = MeshKit.Pyramid(5, 1f, 1f);
                        mat = Look.Lit(Shade(theme.Rock, 0.18f));
                        p.Radius += 1.5f;   // its base sits in the wall, its tip reaches toward you
                    }
                    else
                    {
                        float c = Random.Range(0.6f, 1.4f);
                        scale = new Vector3(c * 0.6f, c * 1.8f, c * 0.6f);
                        mesh = MeshKit.Octa(1f, 1f, 1f);
                        mat = Look.Glow(theme.Accent, Random.Range(1.2f, 2.2f));
                        p.Radius -= 1f;
                    }
                    break;
                }
            }
            p.Filter.sharedMesh = mesh;
            p.Renderer.sharedMaterial = mat;
            p.T.localScale = scale;
            if (p.Fixed)
            {
                // Point +Y (a spike's tip) at the rail's axis, with a little lean.
                p.T.localRotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(-25f, 25f), p.Angle * Mathf.Rad2Deg + 90f + Random.Range(-18f, 18f));
            }
            else p.T.localRotation = Random.rotation;
        }

        static Color Shade(Color c, float spread)
        {
            float k = 1f + Random.Range(-spread, spread);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k));
        }

        /// <summary>Advance the rail: the bend, the dust and the props. speedBoost is the backdrop's (a roll surges it).</summary>
        public void Tick(float dt, float speedBoost)
        {
            if (!Active) return;
            clock += dt;

            // The rail's turn wanders slowly; caverns turn gentler so the far end never closes over the centre.
            float amp = theme.RailBend;
            float tx = (Mathf.PerlinNoise(clock * 0.07f, 3.1f) - 0.5f) * 2.4f * amp;
            float ty = (Mathf.PerlinNoise(8.7f, clock * 0.055f) - 0.5f) * 1.6f * amp;
            float surge = 1f;
            if (theme.RailSwoop > 0f)
            {
                // A roller coaster (RSG-T56): big sweeping turns, climbs and drops on top of the wander, and the
                // ride speeding into each drop.
                float w = theme.RailSwoop;
                tx += (Mathf.Sin(clock * 0.31f) + 0.5f * Mathf.Sin(clock * 0.73f + 1.3f)) * 0.9f * w;
                float dip = Mathf.Sin(clock * 0.43f + 0.7f) + 0.4f * Mathf.Sin(clock * 1.07f);
                ty += dip * 0.8f * w;
                surge = 1f + 0.3f * w * Mathf.Clamp(-dip, -0.6f, 1.2f);
            }
            float ease = 1f - Mathf.Exp(-dt * (theme.RailSwoop > 0f ? 1.6f : 0.8f));
            bendX = Mathf.Lerp(bendX, tx, ease);
            bendY = Mathf.Lerp(bendY, ty, ease);
            if (Juice.I != null)
            {
                Juice.I.Bank = -bendX * (9f + 7f * theme.RailSwoop) + SpinDeg;
                // The car you ride heaves with the track: up into a climb, dropping into a dive.
                Juice.I.Sway = new Vector3(-bendX * 0.35f, bendY * 0.45f, 0f) * theme.RailSwoop;
                banking = true;
            }

            float speed = theme.RailSpeed * speedBoost * surge * SpeedScale;
            if (theme.Scenery == Scenery.Battle) battle.Tick(dt, speed);
            if (theme.Scenery == Scenery.Ocean || theme.Scenery == Scenery.Rig) ocean.Tick(dt, speed);
            if (theme.Scenery == Scenery.Gut) gut.Tick(dt, speed);
            if (theme.Scenery == Scenery.Rig) rig.Tick(dt, speed);
            if (theme.Scenery == Scenery.Graveyard) graveyard.Tick(dt, speed);
            if (theme.Scenery == Scenery.Nebula) nebula.Tick(dt, speed);
            if (theme.Scenery == Scenery.Ice) ice.Tick(dt, speed);
            if (theme.Scenery == Scenery.Lava) lava.Tick(dt, speed);
            if (theme.Scenery == Scenery.Jungle) jungle.Tick(dt, speed);
            if (theme.Scenery == Scenery.Facility) facility.Tick(dt, speed);
            if (theme.Scenery == Scenery.Labyrinth) labyrinth.Tick(dt, speed);
            if (scenic != null) scenic.Tick(dt, speed);
            if (OverrideWeight > 0f)
            {
                float w = Mathf.Clamp01(OverrideWeight);
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, OverrideColor, w);
                RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, OverrideStart, w);
                RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, OverrideEnd, w);
                if (Juice.I != null) Juice.I.Cam.backgroundColor = Color.Lerp(Juice.I.Cam.backgroundColor, OverrideColor, w);
            }

            for (int i = 0; i < DustCount && dustRenderer.enabled; i++)
            {
                Vector3 p = dustPos[i];
                p.z -= speed * dustMul[i] * dt;
                if (p.z < NearZ) { SpawnDust(i, Random.Range(FarSpawnMin, FarSpawnMax)); p = dustPos[i]; }
                dustPos[i] = p;
                Vector3 at = p + Bend(p.z);
                // A short streak along the flight line: longer the faster the rail runs.
                float len = Mathf.Clamp(speed * dustMul[i] * 0.012f, 0.08f, 2.2f);
                Vector3 tail = at + new Vector3(0f, 0f, len) + (Bend(p.z + len) - Bend(p.z));
                Vector3 radial = new Vector3(at.x, at.y, 0f);
                radial = radial.sqrMagnitude > 1e-4f ? radial.normalized : Vector3.right;
                Vector3 side = new Vector3(-radial.y, radial.x, 0f) * dustSize[i];
                Vector3 up = radial * dustSize[i];
                int v = i * 4;
                dustVerts[v] = at - side - up; dustVerts[v + 1] = at + side - up; dustVerts[v + 2] = tail + side + up; dustVerts[v + 3] = tail - side + up;
            }
            dustMesh.vertices = dustVerts;

            for (int i = 0; i < livePropCount; i++)
            {
                Prop p = props[i];
                p.Z -= speed * p.SpeedMul * dt;
                if (p.Z < NearZ - 6f) Dress(p, i, Random.Range(FarSpawnMin, FarSpawnMax));
                Vector3 basePos = new Vector3(Mathf.Cos(p.Angle) * p.Radius, Mathf.Sin(p.Angle) * p.Radius, p.Z);
                p.T.localPosition = basePos + Bend(p.Z);
                if (!p.Fixed) p.T.Rotate(p.Spin * dt, Space.Self);
            }

            // Now and then a crystal near the rail bursts apart in a stray shot (scenery, RSG-T56).
            if (theme.Scenery == Scenery.Battle)
            {
                scenicBreakIn -= dt;
                if (scenicBreakIn <= 0f && livePropCount > 0)
                {
                    scenicBreakIn = Random.Range(0.9f, 2.5f);
                    Prop p = props[Random.Range(0, livePropCount)];
                    if (p.Z > 15f && p.Z < 80f)
                    {
                        Effects.I.Burst(p.T.localPosition, theme.Accent, Mathf.Clamp(p.T.localScale.y, 2f, 6f), 14, false);
                        AudioHub.I.Play(Sfx.Boom, 0.1f, 1.4f);
                        Dress(p, System.Array.IndexOf(props, p), Random.Range(FarSpawnMin, FarSpawnMax));
                    }
                }
            }
        }
    }
}
