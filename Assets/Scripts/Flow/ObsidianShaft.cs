using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 47, THE OBSIDIAN SHAFT (RSG-T133): down a shaft of black glass with lava pouring over its ledges. The falls hang right across
    /// the way and are parted for you, some in the middle and some at the edges, never both; where one will part, the captain who came this
    /// way before has left a lamp.
    /// </summary>
    static class ObsidianShaft
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(47);
            // A letter to a fall: M parts in the middle, L and R left or right of it, E at both edges.
            HazardStep Falls(float delay, float every, string rows) => new HazardStep().Add(delay, g => LavaCurtains.Create(g, every, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "MMVMMVMMV", Streams = 3, SpinTurns = 1.5f, EnterTime = 2.6f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Lavafalls - they part under the amber lamps", 2.3f));
            l.Add(Falls(0.1f, 2.7f, "MEM"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "VMMVMMVMMVMM", Also = "Burrower Mortar", Streams = 3, SpinTurns = -1.6f, EnterTime = 2.5f, FormationSpin = 0.34f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "More of them, and not all in the middle", 2f));
            l.Add(new TogetherStep(
                Falls(0.4f, 2.35f, "LERMEL"),
                new WaveStep(new WaveSpec { Pattern = "VVMVVMVV", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = 0.3f, DiveEvery = 2.6f, FireEvery = 2.8f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: your reflection in the glass, a moment behind.
            l.Add(new SceneStep(g => GlassGallery.Create(g), 12.5f));
            StageKit.Breather(l, "Still air between the falls - free points", -1.7f);
            l.Add(new BannerStep("", "The whole shaft is running", 1.8f));
            l.Add(Falls(0.1f, 2.1f, "MELERMERL"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "MVMMVMMVMMVMMVMM", Also = "Splitter ShieldBearer", Streams = 4, SpinTurns = 1.8f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.42f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 47, "The embers are all blowing one way - down");
            return l;
        }
    }

    /// <summary>
    /// Falls of lava over ledges of black glass, right across the shaft. Under the ledge ride heavy glass prows: one in the middle that is
    /// driven out through the fall and splits it, or a pair at the ends that squeeze it in to the middle. An old survey lamp burns over the
    /// place where it will part, long before it does.
    /// </summary>
    public sealed class LavaCurtains : Works9
    {
        sealed class Fall { public bool Edges; public float At; public readonly Transform[] Ropes = new Transform[Count]; public readonly float[] Rest = new float[Count], Pace = new float[Count]; public Transform[] Prow; }

        const int Count = 19;
        const float Wide = 15.2f, Thick = 1.02f, Period = 9f, Long2 = 46f, Brow = 13.4f;      // half the fall; half a rope; its pattern and its length; the ledge's underside
        const float Parted = 3.7f, Squeezed = 4.1f;         // half the way through a fall split in the middle; half of what is left of one squeezed in from the edges
        static readonly Color Lamp = new Color(1f, 0.62f, 0.16f);
        protected override float Deep => 2.6f;
        protected override float Early => 1.1f;

        public static LavaCurtains Create(Game g, float every, string rows)
        {
            var c = Begin<LavaCurtains>(g, "Lava Curtains");
            c.Lay(every, rows.Length, i => new Fall { Edges = rows[i] == 'E', At = rows[i] == 'L' ? -3.6f : rows[i] == 'R' ? 3.6f : 0f });
            foreach (string s in new[] { "ledge0", "ledge1", "prow", "lamp" }) Destroy(c.Part(s, c.transform).gameObject);
            return c;
        }

        static float Hash(int a, int b) { float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return s - Mathf.Floor(s); }

        /// <summary>A length of falling melt, swollen and pinched along it in a pattern that repeats, so it can run for ever.</summary>
        static Mesh Rope(int kind) => MeshKit.Keep("lavafall rope" + kind, () =>
        {
            const int n = 46;
            var path = new Vector3[n + 1]; var thick = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float y = -i * Long2 / n, u = y / Period * Tunnel.TwoPi;
                path[i] = new Vector3(0.16f * Mathf.Sin(u + kind), y, 0.3f * Mathf.Sin(u * 2f + kind * 2f));
                thick[i] = Thick * (0.8f + 0.13f * Mathf.Sin(u * 2f + kind * 1.7f) + 0.07f * Mathf.Sin(u * 3f + kind));
            }
            return new Sculpt().Tube(path, thick, 7).Done("lavafall");
        });

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material glass = Skins.Of(Surface.Ice, new Color(0.055f, 0.045f, 0.065f), 9f, 0.12f), face = Skins.Of(Surface.Ice, new Color(0.12f, 0.085f, 0.1f), 6f, 0.15f), steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.29f, 0.3f), 1.4f, 0.04f);
            if (key.StartsWith("ledge"))
            {
                // Six-sided columns hung from the wall of the shaft, uneven at their ends, higher and thicker as they run into it either side.
                int kind = key[5] - '0';
                Mesh six = MeshKit.Prism(6, 1.5f, 1f);
                for (int row = 0; row < 3; row++)
                    for (int i = -9; i <= 9; i++)
                    {
                        float x = (i + row % 2 * 0.5f) * 2.62f, ax = Mathf.Abs(x), h = Hash(i + 31 + kind * 7, row), foot = Brow + 0.7f * h + 0.9f * row + (ax < 14f ? 0f : -1.35f * (ax - 14f));
                        float high = 15f - 2f * row;
                        Transform c = MeshKit.Child(t, "Column", six, h > 0.7f ? face : glass, new Vector3(x, foot + high * 0.5f, 1.6f + row * 2.2f), new Vector3(90f, 0f, 0f)).transform;
                        c.localScale = new Vector3(1f, 1f, high);
                    }
                // The lip the melt comes over: a trough worn in the glass.
                MeshKit.Child(t, "Trough", Foundry.Hull("lavafall trough", new Foundry.Rib(-Wide - 1.4f, 2.6f, 0.9f, 0.3f), new Foundry.Rib(-Wide + 1f, 3.2f, 1.5f, 0.4f), new Foundry.Rib(Wide - 1f, 3.2f, 1.5f, 0.4f), new Foundry.Rib(Wide + 1.4f, 2.6f, 0.9f, 0.3f)), face, new Vector3(0f, Brow + 1.3f, 0.6f), new Vector3(0f, 90f, 0f));
            }
            else if (key == "prow")
            {
                // A splitter of glass shod in steel, its edge toward you, on two rails.
                MeshKit.Child(t, "Blade", Foundry.Hull("lavafall prow", new Foundry.Rib(-3.1f, 0.12f, 1.5f, 0.05f, -0.1f), new Foundry.Rib(-1.4f, 1.9f, 2.3f, 0.4f), new Foundry.Rib(1.2f, 3f, 2.6f, 0.6f), new Foundry.Rib(3.2f, 2.2f, 2f, 0.5f)), face, Vector3.zero, Vector3.zero);
                MeshKit.Child(t, "Shoe", Foundry.Hull("lavafall shoe", new Foundry.Rib(-3.3f, 0.1f, 0.5f, 0.04f), new Foundry.Rib(-1.3f, 2.1f, 0.6f, 0.15f), new Foundry.Rib(1f, 3.1f, 0.6f, 0.15f)), steel, new Vector3(0f, -0.85f, 0f), Vector3.zero);
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(t, "Rail", Foundry.Rod("lavafall rail" + s, 6, 0.22f, 0.22f, new Vector3(s * 0.9f, 1.2f, -1f), new Vector3(s * 0.9f, 1.3f, 7f)), steel, Vector3.zero, Vector3.zero);
            }
            else
            {
                // A survey lamp: three legs, a battery box, a hooded light.
                for (int k = 0; k < 3; k++) MeshKit.Child(t, "Leg", Foundry.Rod("survey leg" + k, 5, 0.09f, 0.07f, Brine.At(k * 2.094f + 1.57f, 0.3f, 0f) + new Vector3(0f, 1.6f, 0f), new Vector3(Mathf.Cos(k * 2.094f + 0.5f) * 1.1f, 0f, Mathf.Sin(k * 2.094f + 0.5f) * 1.1f)), steel, Vector3.zero, Vector3.zero);
                Kitbash.Of("Bridge_TurretLock").Paint(Livery.Grey, new Color(0.5f, 0.46f, 0.4f), 0f).Fill(0.9f, 0.7f, 0.8f).Put(t, new Vector3(0f, 1.5f, 0f));
                MeshKit.Child(t, "Hood", Foundry.Lathe("survey hood", 10, new Vector2(-0.5f, 0.52f), new Vector2(-0.5f, 0.62f), new Vector2(0.3f, 0.45f), new Vector2(0.5f, 0f)), steel, new Vector3(0f, 2.3f, 0f), Vector3.zero);
            }
        });

        protected override void Build(Row r)
        {
            var f = (Fall)r.Own;
            Part("ledge" + r.N % 2, r.T).localScale = new Vector3(r.N % 4 < 2 ? 1f : -1f, 1f, 1f);
            Material[] melt =
            {
                Skins.Of(Surface.Molten, new Color(0.62f, 0.2f, 0.05f), 3.2f, 0.6f, new Color(1f, 0.46f, 0.1f) * 1.7f),
                Skins.Of(Surface.Molten, new Color(0.42f, 0.1f, 0.03f), 2.6f, 0.4f, new Color(1f, 0.3f, 0.05f) * 1.5f),
                Skins.Of(Surface.Molten, new Color(0.72f, 0.32f, 0.08f), 4f, 0.7f, new Color(1f, 0.62f, 0.2f) * 1.6f)
            };
            for (int i = 0; i < Count; i++)
            {
                f.Rest[i] = Mathf.Lerp(-Wide + Thick, Wide - Thick, i / (Count - 1f));
                f.Pace[i] = 15f + 5f * Hash(i, r.N);
                f.Ropes[i] = MeshKit.Child(r.T, "Lava", Rope(i % 3), melt[(i * 2 + r.N) % 3], Vector3.zero, Vector3.zero).transform;
            }
            f.Prow = new Transform[f.Edges ? 2 : 1];
            for (int s = 0; s < f.Prow.Length; s++)
            {
                f.Prow[s] = Part("prow", r.T);
                Transform lamp = Part("lamp", r.T);
                float x = f.Edges ? (s * 2 - 1) * 9.2f : f.At;
                lamp.localPosition = new Vector3(x, Brow + 1.9f, -1.6f);
                MeshKit.Child(lamp, "Light", MeshKit.Ico(0.36f, 1), Look.Glow(Lamp, 2.6f), new Vector3(0f, 2.3f, -0.55f), Vector3.zero);
                Lastlight.Glow(lamp, new Vector3(0f, 2.3f, -0.9f), Lamp, 8f, 0.9f);
            }
            Lastlight.Glow(r.T, new Vector3(0f, -3f, 3.5f), new Color(1f, 0.3f, 0.08f), 40f, 0.3f);
            Pose(r, First, 9f, 0f);
        }

        /// <summary>How far it is parted this long before you are level with it.</summary>
        static float Open(float t) => Tunnel.EaseInOut(Mathf.InverseLerp(2.1f, 0.95f, t));

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            var f = (Fall)r.Own;
            float k = Open(t);
            for (int i = 0; i < Count; i++)
            {
                float x = f.Rest[i], squeeze = 1f;
                if (f.Edges) { squeeze = Mathf.Lerp(1f, (Squeezed - Thick - 0.2f) / (Wide - Thick), k); x *= squeeze; }
                else
                {
                    // Everything between the prow and the end of the ledge closes up to make room.
                    float side = x >= f.At ? 1f : -1f, end = side * (Wide - Thick), near = f.At + side * (Parted * k + (Thick + 0.2f) * Mathf.Clamp01(k * 4f));
                    squeeze = (end - near) / (end - f.At);
                    x = near + (x - f.At) * squeeze;
                }
                // Pushed together they pile up one in front of another.
                f.Ropes[i].localPosition = new Vector3(x, Brow + 4f + Period - Mathf.Repeat(Clock * f.Pace[i] + i * 2.7f, Period), (i % 3 - 1) * 0.55f * (1f - Mathf.Clamp01(squeeze) * 0.6f));
            }
            for (int s = 0; s < f.Prow.Length; s++)
            {
                float side = s * 2 - 1;
                f.Prow[s].localPosition = f.Edges ? new Vector3(side * Mathf.Lerp(Wide + 1.5f, Squeezed + 2.4f, k), Brow + 0.6f, -0.4f) : new Vector3(f.At, Brow + 0.6f, Mathf.Lerp(4.4f, -0.8f, k));
                f.Prow[s].localRotation = f.Edges ? Quaternion.Euler(0f, side * 90f, 0f) : Quaternion.identity;
            }
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            var f = (Fall)r.Own;
            float k = Open(r.Rise - later);
            if (f.Edges) return Mathf.Abs(p.x) < Mathf.Lerp(Wide, Squeezed, k) + hull;
            return Mathf.Abs(p.x - f.At) > Parted * k - hull && Mathf.Abs(p.x) < Wide + hull;
        }

        protected override float Lane(Row r, float t, float from)
        {
            var f = (Fall)r.Own;
            if (f.Edges) return Mathf.Cos(from) >= 0f ? 0f : Mathf.PI;
            float a = Mathf.Acos(f.At / Tunnel.RingRadius);
            return Mathf.Sin(from) >= 0f ? a : -a;
        }
    }

    /// <summary>
    /// The moment of stage 47: a stretch where the walls close in, faces of glass so clean that you see yourself in them: your own ship,
    /// flying beside you, doing what you did a moment ago.
    /// </summary>
    public sealed class GlassGallery : StageScene
    {
        const int Faces = 12, Bays = 26, Kept = 90;
        const float Bay = 13f, Far = 13.6f, Behind = 0.5f;
        readonly Transform[] bays = new Transform[Bays];
        readonly Vector2[] past = new Vector2[Kept];         // where you were, and when
        readonly Quaternion[] turned = new Quaternion[Kept];
        int at;
        float gone, side = 1f;
        Transform mirror, ghost;
        MeshRenderer[] skins;

        public static void Create(Game g) { GlassGallery s = Begin<GlassGallery>(g, "Glass Gallery"); s.Build(); }

        void Build()
        {
            Material black = Look.Lit(new Color(0.012f, 0.011f, 0.018f)), edge = Skins.Of(Surface.Ice, new Color(0.1f, 0.075f, 0.09f), 5f, 0.12f);
            Material sheen = Look.Halo(new Color(1f, 0.38f, 0.14f), 0.26f), cold = Look.Halo(new Color(0.4f, 0.5f, 0.75f), 0.16f);
            float half = Far * Mathf.Tan(Mathf.PI / Faces);
            for (int i = 0; i < Bays; i++)
            {
                Transform b = bays[i] = Smith.Node(transform, "Bay");
                bool end = i == 0 || i == Bays - 1;
                for (int k = 0; k < Faces; k++)
                {
                    float a = k * Tunnel.TwoPi / Faces;
                    if (end && (k * 5 + i) % 3 != 0) continue;       // it begins and ends broken
                    Transform f = Smith.Node(b, "Face");
                    f.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    MeshKit.Child(f, "Pane", MeshKit.Box(new Vector3(0.5f, half * 2f - 0.5f, Bay - 0.4f)), black, new Vector3(Far + 0.3f, 0f, 0f), Vector3.zero);
                    MeshKit.Child(f, "Edge", Foundry.Rod("gallery edge", 5, 0.32f, 0.32f, new Vector3(0f, 0f, -Bay * 0.5f), new Vector3(0f, 0f, Bay * 0.5f)), edge, new Vector3(Far + 0.25f, half, 0f), Vector3.zero);
                    MeshKit.Child(f, "Joint", MeshKit.Box(new Vector3(0.7f, half * 2f, 0.4f)), edge, new Vector3(Far + 0.3f, 0f, Bay * 0.5f), Vector3.zero);
                }
                Kitbash.Join(b);
                // What else the glass has in it: long smears of the melt outside, and of a colder light.
                for (int k = 0; k < 3; k++)
                {
                    float a = (i * 5 + k * 4 + (k * i) % 3) % Faces * Tunnel.TwoPi / Faces;
                    Transform q = MeshKit.Child(b, "Sheen", Look.HaloCard, k == 2 ? cold : sheen, Brine.At(a, Far - 0.05f), Vector3.zero).transform;
                    q.localRotation = Quaternion.LookRotation(Brine.At(a, 1f), Vector3.forward);
                    q.localScale = new Vector3(2.2f + k, Bay * 1.7f, 1f);
                }
            }
            mirror = Smith.Node(transform, "Mirror");
            Transform image = Smith.Node(mirror, "Image");
            image.localScale = new Vector3(-1f, 1f, 1f);             // left for right, about the face of the glass
            ghost = ShipModel.Create(image).transform;
            skins = ghost.GetComponentsInChildren<MeshRenderer>();
            for (int s = 0; s < 2; s++) MeshKit.Child(ghost, "Engine", Look.HaloCard, Look.Halo(new Color(1f, 0.5f, 0.2f), 0.9f), new Vector3((s * 2 - 1) * 0.33f, -1.5f, 0f), Vector3.zero, 1.7f);
            foreach (MeshRenderer r in skins) Look.Fade(r, new Color(0.2f, 0.22f, 0.32f), new Color(0.015f, 0.02f, 0.035f), 0.999f);
            mirror.gameObject.SetActive(false);
            Place();
        }

        void Place()
        {
            for (int i = 0; i < Bays; i++)
            {
                if (bays[i] == null) continue;
                float z = 190f + (i + 0.5f) * Bay - gone;
                if (z < -30f) { Brine.Release(bays[i].gameObject); Destroy(bays[i].gameObject); bays[i] = null; continue; }
                bays[i].gameObject.SetActive(z < 200f);
                Brine.OnRail(bays[i], z, 4f);
            }
        }

        protected override void Step(float dt)
        {
            gone += Rail * dt;
            Place();
            ShipModel ship = G.Player.Fighter;
            Transform body = ship.transform;
            past[at] = new Vector2(G.Player.Angle, Age);
            turned[at] = Quaternion.Euler(0f, 0f, -G.Player.Angle * Mathf.Rad2Deg) * body.rotation;
            // The newest place that is old enough.
            int was = at;
            for (int k = 0; k < Kept; k++) { int j = (at - k + Kept) % Kept; if (past[j].y <= 0f) break; was = j; if (Age - past[j].y >= Behind) break; }
            at = (at + 1) % Kept;
            float inside = Mathf.Min(gone - 190f + 4f, 190f + Bays * Bay - gone - 24f);        // how deep in the glass we are, from either end
            bool on = inside > 0f && G.Player.Alive;
            if (mirror.gameObject.activeSelf != on) mirror.gameObject.SetActive(on);
            if (on)
            {
                // Beside you, on whichever hand has more room on the screen; it goes over slowly.
                float a = past[was].x, want = Mathf.Sin(a) * Mathf.Cos(a) >= 0f ? -1f : 1f;
                side = Mathf.MoveTowards(side, want, dt * 1.2f);
                float show = Mathf.Clamp01(inside / 22f);
                mirror.localPosition = new Vector3(0f, 0f, 9f);
                mirror.localRotation = Quaternion.Euler(0f, 0f, (a + 0.52f * side) * Mathf.Rad2Deg);
                Transform image = ghost.parent;
                image.localPosition = new Vector3(Far - 1.3f, 0f, 0f);
                image.localScale = new Vector3(-1.35f, 1.35f, 1.35f) * show;
                ghost.localPosition = Vector3.zero;
                ghost.localRotation = turned[was];
            }
            if (bays[Bays - 1] == null) Destroy(gameObject);
        }

        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
