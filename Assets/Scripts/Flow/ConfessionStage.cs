using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 59, CONFESSION (RSG-T135): a nave hung with transmitters, all of them playing what the Called follow. The sound comes down it as solid walls,
    /// each broken where one transmitter in its hoop has failed. For two seconds, once, they all fall into step.
    /// </summary>
    static class ConfessionStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(59);
            // A hoop is the place of its dead transmitter, 0 to 9 round from the right by way of the top.
            HazardStep Pulses(float delay, float every, string dead) => new HazardStep().Add(delay, g => SoundHoops.Create(g, every, dead));

            l.Add(new WaveStep(new WaveSpec { Pattern = "GG0GG0GG0", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.6f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Sound, and it's solid - go through where a transmitter is dark", 2.4f));
            l.Add(Pulses(0.1f, 1.9f, "8250"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "DGDDGDDGDDGD", Also = "Jammer PackLeader", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "The pulses are coming quicker", 2f));
            l.Add(new TogetherStep(
                Pulses(0.4f, 1.6f, "3716904"),
                new WaveStep(new WaveSpec { Pattern = "0DD0DD0D", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: all of them in step, and a voice.
            l.Add(new SceneStep(g => InStep.Create(g), 11.5f));
            StageKit.Breather(l, "It has gone quiet between them - free points", 1.6f);
            l.Add(new BannerStep("", "Every transmitter that still works", 1.8f));
            l.Add(Pulses(0.1f, 1.25f, "1594827306"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "G0QG0QG0QG0QG0QG", Also = "Spinner Minelayer", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.42f, DiveEvery = 1.7f, FireEvery = 2.1f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 59, "He has come down himself, and he has brought the sound with him");
            return l;
        }
    }

    /// <summary>What solid sound is made of (RSG-T135): a rippled wall across the tunnel, bright along its crests, open at its nodes.</summary>
    static class SoundWall
    {
        /// <summary>From lo to hi, open for half either side of each of so many evenly spaced gaps, the first at angle 0. One unit is one unit.</summary>
        public static Mesh Ripple(int gaps, float half, float lo, float hi, float crests, float deep) => MeshKit.Keep($"sound ripple {gaps} {half} {lo} {hi} {crests}", () =>
        {
            const int Out = 40;
            int round = Mathf.CeilToInt(72f / gaps);
            float span = Tunnel.TwoPi / gaps;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (int g = 0; g < gaps; g++)
                for (int i = 0; i <= round; i++)
                {
                    float u = i / (float)round, a = g * span + half + (span - half * 2f) * u, edge = Mathf.Min(u, 1f - u) * (span - half * 2f), swell = 0.45f + 0.55f * Mathf.Sin(u * Mathf.PI);
                    for (int k = 0; k <= Out; k++)
                    {
                        float w = k / (float)Out, r = Mathf.Lerp(lo, hi, w), s = Mathf.Sin(w * crests * Tunnel.TwoPi), crest = Mathf.Clamp01(s);
                        v.Add(Brine.At(a, r, -deep * swell * s));
                        uv.Add(new Vector2(0.5f, 0.5f));
                        // The rim of a gap burns brightest: that is where you have to be sure of it.
                        float lit = 0.2f + 0.75f * crest * crest * crest * swell + 0.9f * Mathf.Clamp01(1f - edge / 0.05f);
                        lit *= Mathf.Clamp01(w * 8f) * Mathf.Clamp01((1f - w) * 6f);
                        c.Add(new Color(lit, lit, lit, 1f));
                        if (i == round || k == Out) continue;
                        int n = v.Count - 1, m = n + Out + 1;
                        t.AddRange(new[] { n, n + 1, m + 1, n, m + 1, m });
                        t.AddRange(new[] { n, m + 1, n + 1, n, m, m + 1 });
                    }
                }
            var mesh = new Mesh { name = "sound", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        });
    }

    /// <summary>
    /// Hoops of ten transmitters hung on chains across the nave, one of them dead in each. The pulse that belongs to a hoop comes from further
    /// down and faster, and meets it just as you do: you have had the hoop in sight all along, and the dark horn says where the break will be.
    /// </summary>
    public sealed class SoundHoops : Works9
    {
        sealed class Hoop { public int Dead; public Transform Pulse; public MeshRenderer Wall; public MeshRenderer[] Lamps; public bool Struck; }

        internal const int Horns = 10;
        internal const float Around = 13.6f, Apart = Tunnel.TwoPi / Horns;
        const float Half = 0.5f, Faster = 1.7f;
        static readonly Color Voice = new Color(1f, 0.86f, 0.62f);
        Transform guide;
        protected override float Deep => 1f;
        protected override float Early => 1.1f;

        public static SoundHoops Create(Game g, float every, string dead)
        {
            var s = Begin<SoundHoops>(g, "Sound Hoops");
            s.guide = Smith.Node(s.transform, "Guide");
            s.Lay(every, dead.Length, i => new Hoop { Dead = dead[i] - '0' });
            Destroy(s.Copy("hoop", s.transform, Hang).gameObject);
            return s;
        }

        /// <summary>The iron of a hoop with its ten horns, and the chains it hangs by.</summary>
        internal static void Hang(Transform t)
        {
            Material iron = Skins.Of(Surface.Plate, new Color(0.12f, 0.115f, 0.14f), 2.4f, 0.05f), horn = Skins.Of(Surface.Plate, new Color(0.36f, 0.25f, 0.13f), 2.6f, 0.08f), dark = Look.Lit(new Color(0.03f, 0.028f, 0.035f), 0.02f);
            MeshKit.Child(t, "Hoop", Foundry.Lathe("transmitter hoop", 50, new Vector2(1.5f, Around - 0.35f), new Vector2(1.5f, Around + 0.5f), new Vector2(2.3f, Around + 0.5f), new Vector2(2.3f, Around - 0.35f), new Vector2(1.5f, Around - 0.35f)), iron, Vector3.zero, Vector3.zero);
            for (int k = 0; k < Horns; k++)
            {
                Transform h = Smith.Node(t, "Horn");
                float a = k * Apart;
                h.localPosition = Brine.At(a, Around);
                h.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                // A flared mouth with ribs down it, a throat, the driver behind that, and the bracket that holds it.
                MeshKit.Child(h, "Bell", Foundry.Lathe("transmitter bell", 22, new Vector2(0.6f, 0f), new Vector2(0.6f, 0.3f), new Vector2(-0.2f, 0.72f), new Vector2(-0.85f, 1.32f), new Vector2(-1.2f, 1.94f), new Vector2(-1.15f, 2f), new Vector2(-0.9f, 1.45f), new Vector2(-0.3f, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(1.2f, 0.34f)), horn, Vector3.zero, Vector3.zero);
                MeshKit.Child(h, "Throat", Foundry.Lathe("transmitter throat", 14, new Vector2(0.52f, 0f), new Vector2(0.52f, 0.4f), new Vector2(0.58f, 0.4f), new Vector2(0.58f, 0f)), dark, Vector3.zero, Vector3.zero);
                MeshKit.Child(h, "Driver", Foundry.Lathe("transmitter driver", 16, new Vector2(1f, 0f), new Vector2(1f, 0.75f), new Vector2(1.25f, 0.95f), new Vector2(2f, 0.95f), new Vector2(2.2f, 0.7f), new Vector2(2.2f, 0f)), iron, Vector3.zero, Vector3.zero);
                for (int e = -1; e <= 1; e += 2) MeshKit.Child(h, "Stay", Foundry.Rod("transmitter stay" + e, 5, 0.09f, 0.09f, new Vector3(0f, e * 1.7f, -1f), new Vector3(0.2f, e * 1.3f, 0.8f), new Vector3(0.2f, e * 0.8f, 1.9f)), iron, Vector3.zero, Vector3.zero);
                MeshKit.Child(h, "Box", MeshKit.Box(new Vector3(0.8f, 1.1f, 0.7f)), iron, new Vector3(1.3f, 0f, 1.7f), Vector3.zero);
            }
            for (int e = -1; e <= 1; e += 2) GlassWheels.Chain(t, new Vector3(e * 8.2f, 12.4f, 1.9f), 34f, iron);
        }

        protected override void Build(Row r)
        {
            var h = (Hoop)r.Own;
            Copy("hoop", r.T, Hang);
            h.Lamps = new MeshRenderer[Horns];
            for (int k = 0; k < Horns; k++) h.Lamps[k] = Signals.Light(r.T, "Lamp", Look.HaloCard, Brine.At(k * Apart, Around, -0.35f), 3.4f);
            // The dead one: its lamp out and its front hanging open.
            Material burnt = Look.Lit(new Color(0.05f, 0.03f, 0.028f), 0.02f);
            for (int k = 0; k < 3; k++) MeshKit.Child(r.T, "Lead", Foundry.Rod("dead lead" + k, 5, 0.07f, 0.05f, new Vector3(0f, 0f, 0.4f), new Vector3(0.3f * k - 0.3f, -0.9f, -0.6f), new Vector3(0.5f * k - 0.5f, -1.7f - 0.3f * k, -0.9f)), burnt, Brine.At(h.Dead * Apart, Around), Vector3.zero);
            h.Pulse = Smith.Node(r.T, "Pulse");
            h.Wall = Signals.Light(h.Pulse, "Wall", SoundWall.Ripple(1, Half, 2.4f, Around - 1.2f, 5f, 0.8f));
            Pose(r, First, First / Mathf.Max(1f, Brine.Rail), 0f);
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            var h = (Hoop)r.Own;
            float from = Mathf.Max(z, z * Faster), seen = Mathf.Clamp01((185f - from) / 60f), past = z < 0f ? Mathf.Clamp01(1f + z / 12f) : 1f;
            Brine.OnRail(guide, from, 4f);
            h.Pulse.SetPositionAndRotation(guide.position, guide.rotation * Quaternion.Euler(0f, 0f, h.Dead * Apart * Mathf.Rad2Deg));
            float beat = 0.86f + 0.14f * Mathf.Sin(Clock * 31f);
            h.Wall.enabled = seen > 0.01f;
            Signals.Tint(h.Wall, Voice * (0.95f * seen * past * beat));
            // Its horns are lit as the pulse comes on, and speak as it goes through them.
            float near = Mathf.Exp(-Mathf.Abs(from - z) * 0.06f);
            for (int k = 0; k < Horns; k++)
            {
                h.Lamps[k].enabled = k != h.Dead;
                if (k != h.Dead) Signals.Tint(h.Lamps[k], Voice * (0.45f + 0.9f * near * beat));
            }
            if (!h.Struck && z < 1f) { h.Struck = true; AudioHub.I.Play(Sfx.Boom, 0.6f, 0.55f + 0.05f * (r.N % 4)); }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            // Whatever is drawn is what is there: the wall stops short of the horns.
            hull = Clear(hull);
            float d = p.magnitude;
            return d > 2.4f - hull && d < Around + hull && Mathf.Abs(Tunnel.Delta(((Hoop)r.Own).Dead * Apart, Mathf.Atan2(p.y, p.x))) > Half - hull / Mathf.Max(1f, d);
        }

        protected override float Lane(Row r, float t, float from) => Tunnel.Wrap(((Hoop)r.Own).Dead * Apart);

        /// <summary>Only the horns stop a shot; it goes through sound.</summary>
        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game) => p.magnitude > Around - 1.9f;
    }

    /// <summary>
    /// The moment of stage 59: hoop after hoop with every transmitter alive, each flickering to its own noise; and then less so, and then all of them
    /// together, for two seconds, in the shape of somebody speaking.
    /// </summary>
    public sealed class InStep : StageScene
    {
        const int Hoops = 12;
        const float Start = 160f, Apart = 24f, Falls = 5.2f, Speaks = 6.6f, Ends = 9f;
        readonly Transform[] hoops = new Transform[Hoops];
        readonly MeshRenderer[] lamps = new MeshRenderer[Hoops * SoundHoops.Horns], breath = new MeshRenderer[Hoops];
        static readonly Color Noise = new Color(1f, 0.66f, 0.4f), Clean = new Color(1f, 0.95f, 0.86f);
        float gone;
        bool ducked;

        public static void Create(Game g) { InStep s = Begin<InStep>(g, "In Step"); s.Build(); }

        void Build()
        {
            Transform first = Smith.Node(transform, "Iron");
            SoundHoops.Hang(first);
            Kitbash.Join(first);
            Mesh ring = SoundWall.Ripple(1, 0f, 10.4f, 12.4f, 0.5f, 0.2f);
            for (int i = 0; i < Hoops; i++)
            {
                Transform t = hoops[i] = Smith.Node(transform, "Hoop");
                Instantiate(first, t, false);
                for (int k = 0; k < SoundHoops.Horns; k++) lamps[i * SoundHoops.Horns + k] = Signals.Light(t, "Lamp", Look.HaloCard, Brine.At(k * SoundHoops.Apart, SoundHoops.Around, -0.35f), 3.6f);
                breath[i] = Signals.Light(t, "Breath", ring);
            }
            first.gameObject.SetActive(false);      // kept to the end: it owns the mesh they all share
            Step(0f);
        }

        /// <summary>The loudness of a voice: four words, two short, one long, one short, with breath between.</summary>
        static float Said(float t)
        {
            float s = 0f;
            float[] at = { 0.1f, 0.42f, 0.86f, 1.02f, 1.36f, 1.86f }, wide = { 0.1f, 0.13f, 0.09f, 0.08f, 0.17f, 0.12f };
            for (int i = 0; i < at.Length; i++) { float u = (t - at[i]) / wide[i]; s = Mathf.Max(s, Mathf.Exp(-u * u)); }
            return s;
        }

        protected override void Step(float dt)
        {
            gone += Rail * dt;
            float step = Tunnel.EaseInOut(Mathf.InverseLerp(Falls, Speaks, Age)) * (1f - Tunnel.EaseInOut(Mathf.InverseLerp(Ends, Ends + 0.8f, Age)));
            bool quiet = Age > Speaks - 0.3f && Age < Ends;
            if (quiet != ducked) { ducked = quiet; AudioHub.I.DuckMusic(quiet); }
            bool any = false;
            for (int i = 0; i < Hoops; i++)
            {
                if (hoops[i] == null) continue;
                float z = Start + i * Apart - gone;
                if (z < -18f) { Destroy(hoops[i].gameObject); hoops[i] = null; continue; }
                any = true;
                hoops[i].gameObject.SetActive(z < 190f);
                Brine.OnRail(hoops[i], z, 4f);
                // The voice still travels: what is further off says it a very little sooner.
                float said = 0.12f + 1.7f * Said(Age - Speaks + z * 0.0012f), seen = Mathf.Clamp01((185f - z) / 50f);
                for (int k = 0; k < SoundHoops.Horns; k++)
                {
                    float own = Mathf.Pow(Mathf.PerlinNoise(Age * 9f + i * 7.3f, k * 3.7f), 2f) * 1.7f;
                    Signals.Tint(lamps[i * SoundHoops.Horns + k], Color.Lerp(Noise, Clean, step) * (Mathf.Lerp(own, said, step) * seen));
                }
                Signals.Tint(breath[i], Clean * (0.5f * step * said * seen));
            }
            if (!any) Destroy(gameObject);
        }

        protected override void OnDestroy()
        {
            if (ducked) AudioHub.I.DuckMusic(false);
            Brine.Release(gameObject);
        }
    }
}
