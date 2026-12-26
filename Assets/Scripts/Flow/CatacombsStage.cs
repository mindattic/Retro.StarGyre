using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 58, THE CATACOMBS (RSG-T135): a corkscrew down through the walls where the Called lay out the dead of every ship that fell, crew by crew.
    /// Gates of bone in iron stand across it and turn like the tumblers of a lock, each opening a third of the way round from the last. Further down
    /// hang the name plates of the ships.
    /// </summary>
    static class CatacombsStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(58);
            // How many gates, where the first one opens in twelfths of the way round, and which way the rest go from there.
            HazardStep Gates(float delay, float every, int count, int first, int way) => new HazardStep().Add(delay, g => BoneGates.Create(g, every, count, first, way));

            l.Add(new WaveStep(new WaveSpec { Pattern = "9NN9NN9NN", Streams = 3, SpinTurns = 1.4f, EnterTime = 2.7f, DiveEvery = 2.2f, FireEvery = 2.6f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "Bone gates - each opens a third further on than the last", 2.3f));
            l.Add(Gates(0.1f, 1.7f, 4, 9, 1));
            l.Add(new WaveStep(new WaveSpec { Pattern = "N9NN9NN9NN9N", Also = "Ambusher RepairTender", Streams = 3, SpinTurns = -1.5f, EnterTime = 2.6f, FormationSpin = 0.32f, DiveEvery = 2f, FireEvery = 2.5f, ShotSpeed = 17f, TimeLimit = 16f }));
            l.Add(new BannerStep("", "The other way round now", 2f));
            l.Add(new TogetherStep(
                Gates(0.4f, 1.5f, 7, 3, -1),
                new WaveStep(new WaveSpec { Pattern = "99N99N99", Streams = 2, SpinTurns = 1.4f, EnterTime = 2.7f, FormationSpin = -0.3f, DiveEvery = 2.6f, FireEvery = 2.9f, ShotSpeed = 17f, TimeLimit = 15f })));
            // The moment: the names.
            l.Add(new SceneStep(g => NamePlates.Create(g), 15f));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("LRB", 2.7f));      // RSG-T301
            StageKit.Breather(l, "Quiet, and a lamp for each of them - free points", -1.5f);
            l.Add(new BannerStep("", "The whole lock is turning", 1.8f));
            l.Add(Gates(0.1f, 1.25f, 10, 6, 1));
            l.Add(new WaveStep(new WaveSpec { Pattern = "N96N9N96N9N96N9N", Also = "Homer Phalanx", Streams = 4, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.6f, FormationSpin = 0.4f, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 17.5f, TimeLimit = 20f }));
            StageKit.BossFight(l, 58, "A funeral ship, all gilt - and every gun port is manned");
            return l;
        }
    }

    /// <summary>
    /// Gates of long bones bound into iron, one opening in each. Each stands turned away from where it will open and comes round to it a notch at a time,
    /// as the tumblers of a lock are set, and is home a second before you reach it. The next is always a third of the way further round.
    /// </summary>
    public sealed class BoneGates : Works9
    {
        sealed class Gate { public float Opening; public int Way, Notches, Last = -1; public Transform Wheel; public Skeleton.Spring Turn; }

        const float Half = 0.66f, Rim = 14.4f, Notch = 0.34f, Home = 1f, Step = Mathf.PI / 6f;
        protected override float Deep => 1.2f;
        protected override float Early => 1.1f;

        public static BoneGates Create(Game g, float every, int count, int first, int way)
        {
            var b = Begin<BoneGates>(g, "Bone Gates");
            b.Lay(every, count, i => new Gate { Opening = first * Step + way * i * Tunnel.TwoPi / 3f, Way = way, Notches = 4 + i % 3 });
            Destroy(b.Part("gate", b.transform).gameObject);
            Destroy(b.Part("frame", b.transform).gameObject);
            return b;
        }

        /// <summary>A long bone up x, a metre from end to end.</summary>
        static Mesh Bone => MeshKit.Keep("gate bone", () =>
        {
            var p = new Vector3[9]; var r = new float[9];
            for (int i = 0; i < 9; i++) { float u = i / 8f; p[i] = new Vector3(u, 0.012f * Mathf.Sin(u * Mathf.PI), 0f); r[i] = 0.042f + 0.05f * Mathf.Pow(Mathf.Abs(u * 2f - 1f), 5f); }
            var s = new Sculpt().Tube(p, r, 7);
            for (int e = 0; e < 2; e++) for (int k = -1; k <= 1; k += 2) s.Lump(new Vector3(e, k * 0.055f, 0f), new Vector3(0.13f, 0.14f, 0.13f), Quaternion.identity, 0.05f, 7, 4);
            return s.Done("bone");
        });

        static Vector3 Along(float a) => Quaternion.LookRotation(Brine.At(a, 1f), Vector3.back).eulerAngles;

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material iron = Skins.Of(Surface.Plate, new Color(0.13f, 0.115f, 0.1f), 2.4f, 0.05f), pale = Skins.Of(Surface.Rock, new Color(0.46f, 0.42f, 0.33f), 3f, 0.07f), old = Skins.Of(Surface.Rock, new Color(0.34f, 0.29f, 0.21f), 3f, 0.05f), brass = Skins.Of(Surface.Plate, new Color(0.42f, 0.28f, 0.12f), 2f, 0.08f);
            if (key == "frame")
            {
                // The ring it turns in, notched, footed into the shaft on four sides.
                MeshKit.Child(t, "Race", Foundry.Lathe("bone race", 60, new Vector2(-1.1f, Rim + 0.3f), new Vector2(-1.1f, Rim + 2.4f), new Vector2(1.1f, Rim + 2.4f), new Vector2(1.1f, Rim + 0.3f), new Vector2(-1.1f, Rim + 0.3f)), iron, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 12; k++) MeshKit.Child(t, "Notch", Foundry.Hull("bone notch", new Foundry.Rib(-1.35f, 0.9f, 0.7f, 0.15f), new Foundry.Rib(1.35f, 0.9f, 0.7f, 0.15f)), brass, Brine.At(k * Step, Rim + 1.4f), new Vector3(0f, 0f, k * 30f));
                for (int k = 0; k < 4; k++) MeshKit.Child(t, "Foot", Foundry.Hull("bone foot", new Foundry.Rib(0f, 4.4f, 1.8f, 0.4f), new Foundry.Rib(6f, 5f, 2.4f, 0.5f), new Foundry.Rib(20f, 9f, 5f, 0.8f)), iron, Brine.At((k + 0.5f) * Mathf.PI * 0.5f, Rim + 2f), Along((k + 0.5f) * Mathf.PI * 0.5f));
                return;
            }
            // Opening at angle 0. Two iron posts, a boss, five hoops, and the bones bound between.
            for (int e = -1; e <= 1; e += 2)
            {
                MeshKit.Child(t, "Post", Foundry.Hull("bone post", new Foundry.Rib(1.2f, 0.9f, 0.9f, 0.2f), new Foundry.Rib(Rim, 1.3f, 1.2f, 0.25f)), iron, Vector3.zero, Along(Half * e));
                for (int k = 0; k < 4; k++) MeshKit.Child(t, "Collar", Foundry.Lathe("bone collar", 10, new Vector2(-0.2f, 0.4f), new Vector2(-0.2f, 0.95f), new Vector2(0.2f, 0.95f), new Vector2(0.2f, 0.4f)), brass, Brine.At(Half * e, 3.4f + 3.2f * k), Along(Half * e));
            }
            MeshKit.Child(t, "Boss", Foundry.Lathe("bone boss", 20, new Vector2(-1.2f, 0f), new Vector2(-1.1f, 0.9f), new Vector2(-0.7f, 1.6f), new Vector2(-0.6f, 2.5f), new Vector2(0.6f, 2.5f), new Vector2(1f, 0f)), iron, Vector3.zero, Vector3.zero);
            float[] hoops = { 2.6f, 5.4f, 8.4f, 11.5f, Rim };
            float sweep = Tunnel.TwoPi - Half * 2f;
            var bands = new Sculpt();
            foreach (float r in hoops) for (int k = 0; k < 40; k++) bands.Beam(Brine.At(Half + sweep * k / 40f, r), Brine.At(Half + sweep * (k + 1) / 40f, r), r == Rim ? 0.6f : 0.34f);
            MeshKit.Child(t, "Hoops", bands.Done("bone hoops"), iron, Vector3.zero, Vector3.zero);
            for (int h = 0; h + 1 < hoops.Length; h++)
            {
                float lo = hoops[h], hi = hoops[h + 1], mid = (lo + hi) * 0.5f;
                int n = Mathf.RoundToInt(sweep * mid / 0.86f);
                for (int k = 0; k < n; k++)
                {
                    // Laid like a course of timber: one leans one way, the next the other.
                    float a = Half + sweep * (k + 0.5f) / n, lean = (k % 2 == 0 ? 0.055f : -0.055f) * 6f / mid;
                    Vector3 p = Brine.At(a - lean, lo + 0.1f, k % 2 * 0.36f - 0.18f), q = Brine.At(a + lean, hi - 0.1f, 0.18f - k % 2 * 0.36f);
                    Transform b = MeshKit.Child(t, "Bone", Bone, (k * 7 + h * 3) % 5 < 2 ? old : pale, p, Vector3.zero).transform;
                    b.localRotation = Quaternion.FromToRotation(Vector3.right, q - p);
                    float thick = 5.6f + (k * 13 + h) % 4 * 0.35f;
                    b.localScale = new Vector3((q - p).magnitude, thick, thick);
                }
            }
        });

        protected override void Build(Row r)
        {
            var g = (Gate)r.Own;
            Part("frame", r.T);
            g.Wheel = Part("gate", r.T);
            // A votive lamp hung either side of the way through.
            for (int e = -1; e <= 1; e += 2)
            {
                Vector3 at = Brine.At(Half * e, 9.9f, -1.1f);
                MeshKit.Child(g.Wheel, "Lamp", MeshKit.Ico(0.24f, 1), Look.Glow(new Color(1f, 0.62f, 0.26f), 2.4f), at, Vector3.zero);
                Lastlight.Glow(g.Wheel, at + new Vector3(0f, 0f, -0.3f), new Color(1f, 0.55f, 0.22f), 5.5f, 0.8f);
            }
            g.Turn.At = Aim(g, 99f);
            Pose(r, First, First / Mathf.Max(1f, Brine.Rail), 0f);
        }

        /// <summary>How many notches it still has to go, so long before you are level with it.</summary>
        static int Left(Gate g, float t) => Mathf.Clamp(Mathf.CeilToInt((t - Home) / Notch), 0, g.Notches);
        static float Aim(Gate g, float t) => g.Opening - g.Way * Left(g, t) * Step;

        protected override void Pose(Row r, float z, float t, float dt)
        {
            r.Rise = t;
            var g = (Gate)r.Own;
            g.Turn.Tick(Aim(g, t), 3.4f, 0.62f, dt);
            g.Wheel.localRotation = Quaternion.Euler(0f, 0f, g.Turn.At * Mathf.Rad2Deg);
            int left = Left(g, t);
            if (left == g.Last) return;
            if (g.Last >= 0)
            {
                AudioHub.I.Play(Sfx.Flick, 0.55f, left == 0 ? 0.34f : 0.5f);
                if (left == 0) AudioHub.I.Play(Sfx.Hit, 0.5f, 0.4f);
            }
            g.Last = left;
        }

        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            hull = Clear(hull);
            var g = (Gate)r.Own;
            float d = p.magnitude, at = later <= 0f ? g.Turn.At : Aim(g, r.Rise - later);
            return d < Rim + 2.4f + hull && Mathf.Abs(Tunnel.Delta(at, Mathf.Atan2(p.y, p.x))) > Half - (hull + 0.45f) / Mathf.Max(1f, d);
        }

        protected override float Lane(Row r, float t, float from) => Tunnel.Wrap(((Gate)r.Own).Opening);
    }

    /// <summary>
    /// The moment of stage 58: the plates off the lost ships, set up one after another on brackets either side of the lane, a lamp over each. You fly
    /// between them for as long as it takes to read them out, and the last of them has no name on it yet.
    /// </summary>
    public sealed class NamePlates : StageScene
    {
        static readonly string[] Names =
        {
            "RESOLUTE", "HALCYON", "NORTHERN CROSS", "VIGILANT", "HARBINGER", "ARDENT", "SECOND LIGHT", "CASTELLAN", "OPEN HAND", "EVENTIDE", "PERSEVERANCE", "TERN", "LONG WATCH", "UNBROKEN", ""
        };
        const float Start = 160f, Apart = 19f, Wide = 13.5f, Tall = 8.4f;
        readonly Transform[] plates = new Transform[Names.Length];
        float gone;

        public static void Create(Game g) { NamePlates s = Begin<NamePlates>(g, "Name Plates"); s.Build(); }

        void Build()
        {
            Material bronze = Skins.Of(Surface.Plate, new Color(0.27f, 0.17f, 0.08f), 5f, 0.07f), rim = Skins.Of(Surface.Plate, new Color(0.44f, 0.31f, 0.14f), 2f, 0.1f), stone = Skins.Of(Surface.Rock, new Color(0.29f, 0.26f, 0.2f), 6f, 0.05f);
            Material letters = Look.Glow(new Color(1f, 0.84f, 0.55f), 1.5f), small = Look.Lit(new Color(0.5f, 0.4f, 0.24f), 0.35f);
            for (int i = 0; i < plates.Length; i++)
            {
                Transform t = plates[i] = Smith.Node(transform, "Bay"), p = Smith.Node(t, "Plate");
                float side = i % 2 == 0 ? 1f : -1f;
                // Turned a little toward you, and clear of the ring.
                p.localPosition = new Vector3(side * 17.5f, 1.5f * Mathf.Sin(i * 2.1f), 0f);
                p.localRotation = Quaternion.Euler(0f, side * 14f, 0f);
                MeshKit.Child(p, "Plate", Foundry.Hull("name plate", new Foundry.Rib(-0.22f, Wide, Tall, 0.7f), new Foundry.Rib(0.22f, Wide, Tall, 0.7f)), bronze, Vector3.zero, Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    MeshKit.Child(p, "Rim", Foundry.Rod("name rim h", 6, 0.24f, 0.24f, new Vector3(-Wide * 0.5f, 0f, 0f), new Vector3(Wide * 0.5f, 0f, 0f)), rim, new Vector3(0f, e * Tall * 0.5f, -0.2f), Vector3.zero);
                    MeshKit.Child(p, "Rim", Foundry.Rod("name rim v", 6, 0.24f, 0.24f, new Vector3(0f, -Tall * 0.5f, 0f), new Vector3(0f, Tall * 0.5f, 0f)), rim, new Vector3(e * Wide * 0.5f, 0f, -0.2f), Vector3.zero);
                    MeshKit.Child(p, "Bracket", Foundry.Rod("name bracket" + side + e, 7, 0.4f, 0.6f, new Vector3(side * Wide * 0.3f, e * 2.6f, 0.4f), new Vector3(side * (Wide * 0.5f + 2f), e * 3.2f, 2f), new Vector3(side * 26f, e * 5f, 8f)), stone, Vector3.zero, Vector3.zero);
                }
                // The crew under the name: lines of small letters, too many to read.
                for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                    {
                        float len = 2.4f + 1.1f * Mathf.Abs(Mathf.Sin(i * 3.1f + row * 2.3f + col * 4.7f));
                        MeshKit.Child(p, "Line", MeshKit.Box(new Vector3(1f, 0.16f, 0.06f)), small, new Vector3((col - 1) * 4.1f, -0.75f - row * 0.62f, -0.26f), Vector3.zero).transform.localScale = new Vector3(len, 1f, 1f);
                    }
                Kitbash.Join(p);
                bool named = Names[i].Length > 0;
                if (named)
                {
                    float cells = Names[i].Length * 6f - 1f, pitch = Mathf.Min(0.3f, (Wide - 1.6f) / cells);
                    MeshKit.Child(p, "Name", Lastlight.Words(Names[i], pitch), letters, new Vector3(-cells * pitch * 0.5f, 1.9f, -0.32f), Vector3.zero);
                }
                var lamp = new Vector3(0f, Tall * 0.5f + 0.9f, -1.2f);
                MeshKit.Child(p, "Lamp", MeshKit.Ico(0.26f, 1), Look.Glow(new Color(1f, 0.62f, 0.26f), named ? 2.2f : 0.5f), lamp, Vector3.zero);
                if (named) Lastlight.Glow(p, lamp + new Vector3(0f, -1f, 0f), new Color(1f, 0.6f, 0.28f), 9f, 0.5f);
            }
            Place();
        }

        void Place()
        {
            bool any = false;
            for (int i = 0; i < plates.Length; i++)
            {
                if (plates[i] == null) continue;
                float z = Start + i * Apart - gone;
                if (z < -20f) { Brine.Release(plates[i].gameObject); Destroy(plates[i].gameObject); plates[i] = null; continue; }
                any = true;
                plates[i].gameObject.SetActive(z < 185f);
                Brine.OnRail(plates[i], z, 4f);
            }
            if (!any) Destroy(gameObject);
        }

        protected override void Step(float dt) { gone += Rail * dt; Place(); }
        protected override void OnDestroy() => Brine.Release(gameObject);
    }
}
