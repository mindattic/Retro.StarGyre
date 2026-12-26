using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The air of every stage (RSG-T291): specks of whatever the place throws up, thin streamers of mist, shafts of light coming down
    /// beside the way and the pools they fall in. Each scenery has a mood of its own and some stages another. Colour and strength
    /// follow the stage's fog and accent as they are at the moment. All of it is one mesh and one draw; none of it is ever in front of
    /// the ring's middle, none is solid, and shots and warnings draw over it. It also gives the clouds their hues (RSG-T289).
    /// </summary>
    public sealed class Atmosphere : MonoBehaviour
    {
        /// <summary>How much hangs in the air, 0 to 1. It may change at any time.</summary>
        public static float Density { get; set; } = 1f;
        /// <summary>How strong the shafts of light are, 0 (none) to 1. It may change at any time.</summary>
        public static float Rays { get; set; } = 1f;

        static Atmosphere me;
        /// <summary>Someone has said something that matters: the light swells once and settles.</summary>
        public static void Swell(string cue) { if (me != null && (cue == "mid" || cue == "boss" || cue == "bossDown")) me.swell = 1f; }

        // ---------------------------------------------------------------- what each place gets

        enum Fleck { Dust, Ash, Snow, Spray, Ember, Spore, Silt, Glint, Rain }

        sealed class Mood
        {
            public Fleck Kind = Fleck.Dust, With = Fleck.Dust;
            public float Many = 0.6f, Mixed;                    // how full of specks the air is; how many of them are of the second kind
            public float Mist = 0.5f, Light = 0.5f, Lean = 22f; // streamers; shafts, and how far they lean from upright, in degrees
            public float Flicker, Storm;
            public Color? Lamp;                                 // the light's own colour, where it isn't the sky's
        }

        static readonly Color Fire = new Color(1f, 0.46f, 0.16f), Sun = new Color(1f, 0.84f, 0.6f), Cold = new Color(0.72f, 0.88f, 1f), Works = new Color(1f, 0.72f, 0.42f);

        static Mood Usual(Scenery s)
        {
            switch (s)
            {
                case Scenery.None: return new Mood { Kind = Fleck.Glint, With = Fleck.Dust, Mixed = 0.5f, Many = 0.35f, Mist = 0.25f, Light = 0.2f, Lean = 58f };
                case Scenery.Battle: case Scenery.GlassFront: case Scenery.FlakCorridor: case Scenery.TruceLine: case Scenery.FallenLine:
                    return new Mood { Kind = Fleck.Ash, With = Fleck.Ember, Mixed = 0.22f, Many = 0.55f, Mist = 0.5f, Light = 0.3f, Lean = 52f, Flicker = 0.2f };
                case Scenery.Graveyard: case Scenery.Asteroids: case Scenery.AsteroidCanyon: case Scenery.ShatteredMoon: case Scenery.RingPlane: case Scenery.LightBridge:
                    return new Mood { Kind = Fleck.Dust, With = Fleck.Glint, Mixed = 0.3f, Many = 0.5f, Mist = 0.35f, Light = 0.35f, Lean = 50f };
                case Scenery.BlackHole: case Scenery.CaptiveStar: return new Mood { Kind = Fleck.Dust, With = Fleck.Ember, Mixed = 0.4f, Many = 0.55f, Mist = 0.4f, Light = 0.35f, Lean = 62f, Flicker = 0.12f };
                case Scenery.Nebula: return new Mood { Kind = Fleck.Glint, With = Fleck.Dust, Mixed = 0.55f, Many = 0.6f, Mist = 0.8f, Light = 0.6f, Lean = 34f, Storm = 0.35f };
                case Scenery.Ocean: case Scenery.Rig: return new Mood { Kind = Fleck.Spray, Many = 0.55f, Mist = 0.6f, Light = 0.4f, Lean = 30f };
                case Scenery.StormSea: return new Mood { Kind = Fleck.Rain, With = Fleck.Spray, Mixed = 0.35f, Many = 0.8f, Mist = 0.7f, Light = 0.12f, Lean = 26f, Storm = 0.8f };
                case Scenery.Storm: return new Mood { Kind = Fleck.Rain, With = Fleck.Dust, Mixed = 0.3f, Many = 0.7f, Mist = 0.9f, Light = 0.2f, Lean = 30f, Storm = 1f };
                case Scenery.Reef: case Scenery.Bones: return new Mood { Kind = Fleck.Silt, With = Fleck.Spore, Mixed = 0.15f, Many = 0.75f, Mist = 0.5f, Light = 0.95f, Lean = 14f };
                case Scenery.Ice: case Scenery.Crevasse: return new Mood { Kind = Fleck.Snow, With = Fleck.Glint, Mixed = 0.2f, Many = 0.85f, Mist = 0.6f, Light = 0.55f, Lean = 26f, Lamp = Cold };
                case Scenery.ColdStore: return new Mood { Kind = Fleck.Snow, With = Fleck.Glint, Mixed = 0.4f, Many = 0.35f, Mist = 0.7f, Light = 0.45f, Lean = 6f, Lamp = Cold, Flicker = 0.12f };
                case Scenery.Lava: case Scenery.Basalt: return new Mood { Kind = Fleck.Ember, With = Fleck.Ash, Mixed = 0.55f, Many = 0.7f, Mist = 0.6f, Light = 0.4f, Lean = 18f, Lamp = Fire, Flicker = 0.35f };
                case Scenery.Foundry: return new Mood { Kind = Fleck.Ember, With = Fleck.Dust, Mixed = 0.5f, Many = 0.6f, Mist = 0.6f, Light = 0.65f, Lean = 10f, Lamp = Fire, Flicker = 0.35f };
                case Scenery.Jungle: case Scenery.Canopy: return new Mood { Kind = Fleck.Spore, With = Fleck.Dust, Mixed = 0.4f, Many = 0.65f, Mist = 0.55f, Light = 1f, Lean = 24f, Lamp = new Color(0.94f, 1f, 0.7f) };
                case Scenery.Cavern: case Scenery.Geode: case Scenery.Ossuary: return new Mood { Kind = Fleck.Dust, With = Fleck.Glint, Mixed = 0.25f, Many = 0.55f, Mist = 0.55f, Light = 0.8f, Lean = 12f };
                case Scenery.Gut: case Scenery.Throat: return new Mood { Kind = Fleck.Spore, With = Fleck.Silt, Mixed = 0.6f, Many = 0.5f, Mist = 0.7f, Light = 0.35f, Lean = 8f, Flicker = 0.15f };
                case Scenery.Sump: return new Mood { Kind = Fleck.Spray, With = Fleck.Dust, Mixed = 0.5f, Many = 0.5f, Mist = 0.75f, Light = 0.6f, Lean = 8f, Flicker = 0.2f };
                case Scenery.Dunes: case Scenery.Canyon: case Scenery.SlotCanyon: case Scenery.StoneRiver: case Scenery.Bridges:
                    return new Mood { Kind = Fleck.Dust, Many = 0.75f, Mist = 0.6f, Light = 0.75f, Lean = 32f, Lamp = Sun };
                case Scenery.SaltCliffs: case Scenery.SignalPlain: case Scenery.Antennas: return new Mood { Kind = Fleck.Dust, With = Fleck.Glint, Mixed = 0.2f, Many = 0.6f, Mist = 0.5f, Light = 0.45f, Lean = 36f };
                case Scenery.Amber: return new Mood { Kind = Fleck.Dust, With = Fleck.Glint, Mixed = 0.4f, Many = 0.6f, Mist = 0.5f, Light = 0.85f, Lean = 28f, Lamp = Sun };
                case Scenery.Cathedral: case Scenery.TransmitterNave: case Scenery.Spindle: return new Mood { Kind = Fleck.Dust, Many = 0.6f, Mist = 0.45f, Light = 1f, Lean = 26f };
                case Scenery.Prisms: return new Mood { Kind = Fleck.Glint, With = Fleck.Dust, Mixed = 0.3f, Many = 0.55f, Mist = 0.35f, Light = 0.8f, Lean = 30f };
                case Scenery.City: case Scenery.Underpass: case Scenery.Tollway: return new Mood { Kind = Fleck.Rain, With = Fleck.Dust, Mixed = 0.6f, Many = 0.4f, Mist = 0.6f, Light = 0.55f, Lean = 7f, Flicker = 0.25f };
                case Scenery.WarTrench: case Scenery.ScrapGorge: case Scenery.CableGorge: return new Mood { Kind = Fleck.Dust, With = Fleck.Ember, Mixed = 0.2f, Many = 0.65f, Mist = 0.6f, Light = 0.55f, Lean = 24f, Lamp = Works, Flicker = 0.12f };
                case Scenery.Facility: case Scenery.Labyrinth: case Scenery.Clockwork: case Scenery.Flywheel: case Scenery.BearingRace: case Scenery.PatternHall: case Scenery.AssemblyHall:
                    return new Mood { Kind = Fleck.Dust, With = Fleck.Ember, Mixed = 0.12f, Many = 0.45f, Mist = 0.45f, Light = 0.7f, Lean = 6f, Flicker = 0.2f };
                default: return new Mood();
            }
        }

        /// <summary>Stages that are not like the rest of their scenery.</summary>
        static readonly Dictionary<int, Mood> own = new Dictionary<int, Mood>
        {
            { 10, new Mood { Kind = Fleck.Ember, With = Fleck.Ash, Mixed = 0.4f, Many = 0.65f, Mist = 0.55f, Light = 0.55f, Lean = 14f, Lamp = Fire, Flicker = 0.35f } },
            { 19, new Mood { Kind = Fleck.Ash, Many = 0.4f, Mist = 0.6f, Light = 0.35f, Lean = 48f } },                                                                 // the guns are quiet
            { 23, new Mood { Kind = Fleck.Silt, With = Fleck.Spore, Mixed = 0.2f, Many = 0.8f, Mist = 0.45f, Light = 1f, Lean = 9f, Lamp = new Color(0.7f, 1f, 0.8f) } },
            { 24, new Mood { Kind = Fleck.Silt, Many = 0.7f, Mist = 0.55f, Light = 0.8f, Lean = 16f } },
            { 26, new Mood { Kind = Fleck.Spray, Many = 0.6f, Mist = 0.6f, Light = 0.5f, Lean = 28f } },
            { 34, new Mood { Kind = Fleck.Dust, With = Fleck.Ember, Mixed = 0.3f, Many = 0.65f, Mist = 0.8f, Light = 0.45f, Lean = 30f, Storm = 0.3f, Flicker = 0.1f } },
            { 35, new Mood { Kind = Fleck.Spore, Many = 0.9f, Mist = 0.7f, Light = 0.6f, Lean = 14f } },
            { 37, new Mood { Kind = Fleck.Spray, With = Fleck.Spore, Mixed = 0.4f, Many = 0.7f, Mist = 0.7f, Light = 0.9f, Lean = 12f } },
            { 40, new Mood { Kind = Fleck.Dust, Many = 0.25f, Mist = 0.5f, Light = 0.45f, Lean = 40f } },                                                              // nothing stirs in the Lull
            { 44, new Mood { Kind = Fleck.Dust, With = Fleck.Glint, Mixed = 0.6f, Many = 0.8f, Mist = 0.5f, Light = 0.7f, Lean = 30f, Lamp = Sun } },
            { 46, new Mood { Kind = Fleck.Ember, With = Fleck.Ash, Mixed = 0.5f, Many = 0.9f, Mist = 0.7f, Light = 0.4f, Lean = 20f, Lamp = Fire, Flicker = 0.4f } },
            { 55, new Mood { Kind = Fleck.Dust, With = Fleck.Glint, Mixed = 0.3f, Many = 0.6f, Mist = 0.4f, Light = 1f, Lean = 18f, Lamp = Sun } },
            { 85, new Mood { Kind = Fleck.Rain, Many = 0.55f, Mist = 0.7f, Light = 0.4f, Lean = 10f, Flicker = 0.2f, Storm = 0.4f } },
            { 87, new Mood { Kind = Fleck.Silt, Many = 0.7f, Mist = 0.55f, Light = 0.75f, Lean = 12f } },
            { 96, new Mood { Kind = Fleck.Ash, With = Fleck.Dust, Mixed = 0.5f, Many = 0.6f, Mist = 0.6f, Light = 0.6f, Lean = 24f } },
        };

        // ---------------------------------------------------------------- the one mesh

        const int Specks = 300, Mists = 12, Shafts = 9, Quads = Specks + Mists + Shafts * 2;
        const float NearZ = Tunnel.CameraZ + 1f, SpeckFar = 74f, Far = 124f;        // 124 is 140 from the camera: past the end of the fade

        struct Speck { public Vector3 At, Go; public float Size, Beat, Mul; public Fleck Kind; }
        struct Streamer { public Vector3 At; public float Half, Turn, Mul, Seen; }
        struct Shaft { public float Z, Side, R, Wide, Lean, Seen, Beat; }
        readonly Speck[] specks = new Speck[Specks];
        readonly Streamer[] mists = new Streamer[Mists];
        readonly Shaft[] shafts = new Shaft[Shafts];
        readonly Vector3[] verts = new Vector3[Quads * 4];
        readonly Color[] colours = new Color[Quads * 4];
        const UnityEngine.Rendering.MeshUpdateFlags Quiet = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;

        Railscape rail;
        Mesh mesh;
        MeshRenderer shown;
        Mood mood = new Mood();
        float clock, swell, lit;
        bool linear;

        public void Init(Railscape rail)
        {
            me = this;
            this.rail = rail;
            linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Shader shader = Churn.Of("Air");
            if (shader == null) return;
            var m = new Material(shader) { name = "air" };
            SkyDome.Hazed(m, x => x.SetVector("_Fade", new Vector4(SkyDome.VeilStart, SkyDome.VeilEnd, 0f, 0f)));
            var uv = new Vector2[Quads * 4];
            var what = new List<Vector4>(Quads * 4);
            var idx = new int[Quads * 6];
            for (int i = 0; i < Quads; i++)
            {
                int v = i * 4, t = i * 6;
                uv[v] = new Vector2(-1f, -1f); uv[v + 1] = new Vector2(1f, -1f); uv[v + 2] = new Vector2(1f, 1f); uv[v + 3] = new Vector2(-1f, 1f);
                // The great soft things first in the mesh, so that the specks lie over them.
                Vector4 w = i < Shafts ? new Vector4(2f, i, 6f, 16f) : i < Shafts * 2 ? new Vector4(3f, i, 3f, 14f) : i < Shafts * 2 + Mists ? new Vector4(1f, i, 5f, 15f) : new Vector4(0f, i, 0.4f, 5f);
                for (int k = 0; k < 4; k++) what.Add(w);
                idx[t] = v; idx[t + 1] = v + 2; idx[t + 2] = v + 1; idx[t + 3] = v; idx[t + 4] = v + 3; idx[t + 5] = v + 2;
            }
            mesh = new Mesh { name = "air" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.colors = colours;
            mesh.uv = uv;
            mesh.SetUVs(1, what);
            mesh.triangles = idx;
            mesh.bounds = new Bounds(new Vector3(0f, 0f, 60f), Vector3.one * 700f);
            shown = MeshKit.Make("Air", mesh, m, transform).GetComponent<MeshRenderer>();
        }

        public void SetTheme(Theme t)
        {
            mood = own.TryGetValue(t.Stage, out Mood m) ? m : Usual(t.Scenery);
            swell = 0f;
            lit = 1f;
            if (Railscape.I != null && Railscape.I.Changing) return;        // what is in the air stays, and the new comes as it goes round (RSG-T295)
            for (int i = 0; i < Specks; i++) Fresh(i, Random.Range(NearZ, SpeckFar));
            for (int i = 0; i < Mists; i++) Stream(i, Random.Range(NearZ, Far));
            for (int i = 0; i < Shafts; i++) Fall(i, Mathf.Lerp(NearZ, Far, (i + Random.value) / Shafts));
        }

        // ---------------------------------------------------------------- new ones

        void Fresh(int i, float z)
        {
            // Out from the middle, where the way ahead must stay clear.
            float a = Random.value * Tunnel.TwoPi, r = 4.5f + 25f * Mathf.Sqrt(Random.value);
            var s = new Speck { At = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z), Beat = Random.value * 10f, Mul = Random.Range(0.8f, 1.15f) };
            s.Kind = i * 0.618034f % 1f < mood.Mixed ? mood.With : mood.Kind;
            float x = Random.Range(-1f, 1f), y = Random.Range(-1f, 1f);
            switch (s.Kind)
            {
                case Fleck.Ash: s.Size = Random.Range(0.045f, 0.11f); s.Go = new Vector3(0.8f * x + 0.5f, -0.9f + 0.4f * y, 0f); break;
                case Fleck.Snow: s.Size = Random.Range(0.035f, 0.085f); s.Go = new Vector3(0.7f * x - 0.9f, -2.6f + 0.8f * y, 0f); break;
                case Fleck.Spray: s.Size = Random.Range(0.025f, 0.065f); s.Go = new Vector3(2.2f * x, -3.4f + 2.6f * y, 0f); break;
                case Fleck.Ember: s.Size = Random.Range(0.03f, 0.07f); s.Go = new Vector3(0.9f * x, 1.9f + 0.9f * y, 0f); break;
                case Fleck.Spore: s.Size = Random.Range(0.06f, 0.15f); s.Go = new Vector3(0.4f * x, 0.25f + 0.3f * y, 0f); break;
                case Fleck.Silt: s.Size = Random.Range(0.035f, 0.09f); s.Go = new Vector3(0.35f * x, -0.18f + 0.2f * y, 0f); break;
                case Fleck.Glint: s.Size = Random.Range(0.025f, 0.055f); s.Go = new Vector3(0.2f * x, 0.2f * y, 0f); break;
                case Fleck.Rain: s.Size = Random.Range(0.016f, 0.026f); s.Go = new Vector3(-4f + x, -31f + 4f * y, 0f); break;
                default: s.Size = Random.Range(0.03f, 0.08f); s.Go = new Vector3(0.6f * x + 0.4f, 0.3f * y, 0f); break;
            }
            specks[i] = s;
        }

        void Stream(int i, float z)
        {
            float half = Random.Range(9f, 17f), a = Random.value * Tunnel.TwoPi, r = 12f + half * 0.35f + 13f * Random.value;
            // It lies along the ring's own curve, so that its length never reaches in over the fight.
            mists[i] = new Streamer { At = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z), Half = half, Turn = a + Mathf.PI * 0.5f + Random.Range(-0.22f, 0.22f), Mul = Random.Range(0.85f, 1f), Seen = Random.Range(0.55f, 1f) };
        }

        void Fall(int i, float z)
        {
            float wide = Random.Range(2.6f, 6.5f);
            shafts[i] = new Shaft
            {
                Z = z, Side = i % 2 * 2f - 1f, Wide = wide, R = 12.5f + wide + 20f * Random.value * Random.value,        // its near edge passes clear of the ring
                Lean = Random.Range(-3f, 3f), Seen = Random.Range(0.6f, 1f), Beat = Random.value * 20f
            };
        }

        // ---------------------------------------------------------------- frame

        /// <summary>Runs after the scenery and the banks, which set the fog this takes its colour from.</summary>
        public void Tick(float dt, float speed)
        {
            Theme t = rail.CurrentTheme;
            Color fog = RenderSettings.fogColor;
            clock += dt;
            Hues(t, fog);
            if (mesh == null) return;
            bool on = Density > 0.001f || Rays > 0.001f;
            if (shown.enabled != on) shown.enabled = on;
            if (!on) return;

            swell = Mathf.MoveTowards(swell, 0f, dt / 3.2f);
            // An unsteady lamp dips now and then and comes back; it never strobes.
            float dip = Mathf.PerlinNoise(clock * 1.7f, 3f) * 0.7f + Mathf.PerlinNoise(clock * 4.3f, 9f) * 0.3f;
            lit = Mathf.Lerp(lit, 1f - mood.Flicker * Mathf.Clamp01((dip - 0.42f) * 3f), 1f - Mathf.Exp(-14f * dt));
            float light = lit * (1f + 0.8f * swell * swell * (3f - 2f * swell)), high = fog.maxColorComponent;

            // The light here: its own colour where the place has one, or the sky's, with a little of the accent.
            Color own = mood.Lamp ?? Color.Lerp(fog / Mathf.Max(0.04f, high), Color.white, 0.4f);
            Color beam = Color.Lerp(own, t.Accent, mood.Lamp.HasValue ? 0.12f : 0.25f) * (0.11f + 0.3f * Mathf.Min(high, 0.5f));
            Color haze = fog * 1.7f + new Color(0.02f, 0.021f, 0.026f);
            if (linear) { beam = beam.linear * 3.6f; haze = haze.linear; }

            int at = 0;
            Beams(ref at, dt, speed, beam * (light * mood.Light * Mathf.Clamp01(Rays)));
            Streams(ref at, dt, speed, haze, beam * (0.25f * light));
            Flecks(ref at, dt, speed, t, fog, light);
            mesh.SetVertices(verts, 0, verts.Length, Quiet);
            mesh.SetColors(colours, 0, colours.Length, Quiet);
        }

        void Hues(Theme t, Color fog)
        {
            Color.RGBToHSV(fog, out float h, out float s, out _);
            // One hue a little round from the fog's, moving slowly to either side; the other towards the accent.
            Color near = Color.HSVToRGB(Mathf.Repeat(h + 0.09f * Mathf.Sin(clock * 0.07f) + 0.05f, 1f), Mathf.Clamp01(s * 1.1f), 0.8f);
            Color.RGBToHSV(t.Accent, out float ah, out float asat, out _);
            Color far = Color.HSVToRGB(Mathf.Repeat(ah + 0.04f * Mathf.Sin(clock * 0.05f + 2f), 1f), asat * 0.75f, 0.8f);
            Churn.Tint(far, near, mood.Storm);
        }

        void Beams(ref int q, float dt, float speed, Color c)
        {
            bool any = c.maxColorComponent > 0.0005f;
            for (int i = 0; i < Shafts; i++)
            {
                Shaft s = shafts[i];
                s.Z -= speed * dt;
                shafts[i] = s;
                if (s.Z < NearZ || s.Z > Far + 8f) { Fall(i, speed >= 0f ? Far : NearZ); s = shafts[i]; }
                int pool = Shafts + i;
                if (!any) { None(i); None(pool); continue; }
                // All of them lean one way, as light from one source does; which side of the ring one falls on is its own affair.
                float a = (mood.Lean + s.Lean) * Mathf.Deg2Rad;
                Vector3 up = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f), across = new Vector3(up.y, -up.x, 0f), mid = rail.Bend(s.Z) + across * (s.Side * s.R) + new Vector3(0f, 0f, s.Z);
                float breath = 0.82f + 0.18f * Mathf.Sin(clock * 0.5f + s.Beat);
                Card(i, mid, across * s.Wide, up * 32f, Tinted(c * (s.Seen * breath), 0f));
                // Where it falls, the air is brighter: a low soft pool, lying flat.
                Card(pool, mid - up * 17f, Vector3.right * (s.Wide * 1.9f), Vector3.up * (s.Wide * 0.65f), Tinted(c * (0.45f * s.Seen * breath), 0f));
            }
            q = Shafts * 2;
        }

        void Streams(ref int q, float dt, float speed, Color haze, Color glow)
        {
            float much = mood.Mist * Mathf.Clamp01(Density);
            for (int i = 0; i < Mists; i++, q++)
            {
                Streamer m = mists[i];
                m.At.z -= speed * m.Mul * dt;
                mists[i] = m;
                if (m.At.z < NearZ || m.At.z > Far + 8f) { Stream(i, speed >= 0f ? Far : NearZ); m = mists[i]; }
                if (much <= 0.001f) { None(q); continue; }
                Vector3 c = m.At + rail.Bend(m.At.z), x = new Vector3(Mathf.Cos(m.Turn), Mathf.Sin(m.Turn), 0f), y = new Vector3(-x.y, x.x, 0f);
                float a = 0.34f * much * m.Seen;
                Card(q, c, x * m.Half, y * (m.Half * 0.28f), Tinted(haze * a + glow * m.Seen, a));
            }
        }

        void Flecks(ref int q, float dt, float speed, Theme t, Color fog, float light)
        {
            int live = Mathf.RoundToInt(Specks * mood.Many * Mathf.Clamp01(Density));
            Vector3 gust = new Vector3(Mathf.Sin(clock * 0.31f) + 0.5f * Mathf.Sin(clock * 0.83f + 1f), 0.4f * Mathf.Sin(clock * 0.47f + 2f), 0f);
            Color pale = Color.Lerp(fog * 2.6f + new Color(0.06f, 0.06f, 0.07f), t.Dust, 0.35f), accent = t.Accent;
            Color snow = Color.Lerp(pale, new Color(0.86f, 0.92f, 1f), 0.6f), ash = Color.Lerp(fog, new Color(0.16f, 0.15f, 0.15f), 0.7f), wet = Color.Lerp(pale, new Color(0.7f, 0.84f, 0.95f), 0.5f);
            if (linear) { pale = pale.linear; accent = accent.linear; snow = snow.linear; ash = ash.linear; wet = wet.linear; }
            Color fire = new Color(1.1f, 0.3f, 0.05f);
            for (int i = 0; i < Specks; i++, q++)
            {
                if (i >= live) { None(q); continue; }
                Speck s = specks[i];
                float beat = clock + s.Beat, wave = Mathf.Sin(beat * 1.3f);
                bool heavy = s.Kind == Fleck.Rain || s.Kind == Fleck.Spray;
                Vector3 go = s.Go + gust * (heavy ? 0.4f : 0.8f) + (heavy ? Vector3.zero : new Vector3(0.5f * wave, 0.3f * Mathf.Cos(beat * 0.9f), 0f));
                go.z = -speed * s.Mul;
                s.At += go * dt;
                specks[i] = s;
                if (s.At.z < NearZ || s.At.z > SpeckFar + 6f) { Fresh(i, speed >= 0f ? SpeckFar + Random.Range(0f, 4f) : NearZ + 1f); s = specks[i]; }
                // Rain and snow come in again at the top of the same stretch.
                if (s.At.y < -28f) { s.At.y += 56f; specks[i].At.y = s.At.y; } else if (s.At.y > 30f) { s.At.y -= 58f; specks[i].At.y = s.At.y; }

                Vector3 p = s.At + rail.Bend(s.At.z);
                float d = s.At.z - Tunnel.CameraZ, r2 = s.At.x * s.At.x + s.At.y * s.At.y;
                if (d < 1f) { None(q); continue; }
                float size = Mathf.Max(s.Size, d * 0.0012f);
                // Drawn out the way it crosses the view while the shutter is open.
                const float open = 0.014f;
                float back = Mathf.Max(1f, d - go.z * open);
                float lx = (p.x - go.x * open) * d / back - p.x, ly = (p.y - go.y * open) * d / back - p.y, len = Mathf.Sqrt(lx * lx + ly * ly);
                Vector3 along = len > 0.0001f ? new Vector3(lx / len, ly / len, 0f) : Vector3.right, side = new Vector3(-along.y, along.x, 0f);
                len = Mathf.Min(len, 1.6f);
                float half = size + len * 0.5f;
                // Out of the haze and gone near the edge of its stretch; thin over the ring, so that shots stand out.
                float a = Mathf.Clamp01((SpeckFar - s.At.z) / 22f) * Mathf.Max(0.3f, size / half) * (s.Size / size) * (r2 < 81f ? 0.45f : 1f), hide = 0f;
                Color c;
                switch (s.Kind)
                {
                    case Fleck.Ash: a *= 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(beat * 2.3f)); hide = 0.85f * a; c = ash * hide; break;
                    case Fleck.Snow: hide = 0.6f * a; c = snow * (0.75f * a); break;
                    case Fleck.Spray: hide = 0.2f * a; c = wet * (0.6f * a); break;
                    case Fleck.Ember: c = fire * (a * (0.65f + 0.35f * Mathf.Sin(beat * 7f + wave * 2f))); break;
                    case Fleck.Spore: c = Color.LerpUnclamped(pale, accent, 0.6f) * (a * (0.42f + 0.2f * wave)); break;
                    case Fleck.Silt: hide = 0.2f * a; c = pale * (0.45f * a); break;
                    case Fleck.Glint: { float g = Mathf.Max(0f, Mathf.Sin(beat * 2.1f)); g *= g; c = Color.LerpUnclamped(snow, accent, 0.4f) * (a * (0.15f + 0.75f * g * g)); break; }
                    case Fleck.Rain: c = wet * (0.55f * a); break;
                    default: hide = 0.3f * a; c = pale * (0.5f * a); break;
                }
                Card(q, p + along * (len * 0.5f), along * half, side * size, Tinted(c * (0.8f + 0.2f * light), hide));
            }
        }

        static Color Tinted(Color c, float hide) { c.a = hide; return c; }

        void Card(int i, Vector3 at, Vector3 x, Vector3 y, Color c)
        {
            int v = i * 4;
            verts[v] = at - x - y; verts[v + 1] = at + x - y; verts[v + 2] = at + x + y; verts[v + 3] = at - x + y;
            colours[v] = colours[v + 1] = colours[v + 2] = colours[v + 3] = c;
        }

        void None(int i)
        {
            int v = i * 4;
            verts[v] = verts[v + 1] = verts[v + 2] = verts[v + 3] = new Vector3(0f, 0f, -60f);
        }
    }
}
