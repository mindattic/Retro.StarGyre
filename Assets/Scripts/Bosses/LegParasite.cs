using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The gut's boss (RSG-T60, rebuilt RSG-T233): a dark parasite as long as the gut is round, curled along the wall in
    /// overlapping chitin plates, its tail wound in behind and a blind armoured head raised on its neck in the middle. A dozen
    /// long legs brace their knees on the wall and hook in across the ring, two and two together, and you live between them.
    /// It crawls round in a two-group gait, half its feet standing while the rest lift clear and come down again, a light
    /// gathering where each will strike. Every so often it strains, tears all its feet loose and rolls its belly to you: the
    /// sacs along it are bare while its two tail stings lash at the ring. Burst every sac and the armour of its head splits;
    /// kill what is inside. Whatever of it is drawn kills, and nothing else of it does.
    /// </summary>
    public sealed class LegParasite : Boss
    {
        public override string Title => "GUT PARASITE";
        public override string Subtitle => "It has never seen light";
        public override float Z => 20f;

        const int Legs = 12, Plates = 20, SacCount = 6, Bones = 5, StingLinks = 11, NeckLinks = 3;
        const float Pitch = Tunnel.TwoPi / Legs;           // from one plate to the next round the wall
        const float Coil = 11f;                            // the plate at which it has been once round and winds on behind
        const float PairHalf = 0.055f;                      // two feet stand this far either side of their middle
        // Slow and short enough that a ship always has a clear way within its own gap when the next light shows.
        const float Stride = 0.16f, StepTime = 0.6f, StepWarn = 0.55f, CrawlSpeed = 0.15f;
        const float ClawLong = 3.7f, StingRest = 15f;
        static readonly float[] BoneLong = { 2.6f, 8.9f, 2f, 9.5f };       // coxa, thigh, knee, shin; then the claw
        const float Thigh = 9.8f, Shin = 10.6f;             // each to the middle of the knee

        static readonly Color Sick = new Color(0.62f, 1f, 0.16f), Bile = new Color(0.55f, 0.9f, 0.2f);

        sealed class Leg
        {
            public float Seat;                   // where its foot stands relative to the body (Spin)
            public float Foot, From, To, StepT = -1f;
            public int Group;
            public Transform Root, Mark;
            public readonly Transform[] Bone = new Transform[Bones];
            public Skeleton.Spring Curl;
            public float Warned, Next;           // how brightly the place it will come down at is lit, and where that is
            public bool Gone;
            public bool Stepping => StepT >= 0f;
        }

        sealed class Sting
        {
            public readonly Transform[] Link = new Transform[StingLinks];
            public Transform Point, Mark;
            public Skeleton.Spring3 Tip;
            public float Angle, Draw, Blow;
        }

        readonly Leg[] legs = new Leg[Legs];
        readonly Transform[] plates = new Transform[Plates], neck = new Transform[NeckLinks];
        readonly Skeleton.Spring[] roll = new Skeleton.Spring[Plates];
        readonly Part[] sacs = new Part[SacCount];
        readonly Transform[] bladders = new Transform[SacCount];
        readonly Vector3[] sacAt = new Vector3[SacCount];
        readonly Skeleton.Hinge[] flaps = new Skeleton.Hinge[SacCount * 2], grips = new Skeleton.Hinge[Plates * 2];
        readonly Skeleton.Hinge[] crown = new Skeleton.Hinge[2], jaws = new Skeleton.Hinge[2], fangs = new Skeleton.Hinge[2], palps = new Skeleton.Hinge[2];
        readonly Skeleton.Chain[] feelers = new Skeleton.Chain[2];
        readonly Sting[] stings = { new Sting(), new Sting() };
        Skeleton bones;
        Skeleton.Hinge lip;
        Transform head;
        Skeleton.Spring3 headAt, headLook;
        Skeleton.Spring trail, wince;
        Material flesh, shell, dark, rim, horn, claw;

        Footfalls guard;

        float lift = 1f, liftTarget = 1f;        // 0: every foot on the ring; 1: all raised
        float bare, strain, spit, spinWas, heard, listenIn, healthWas = 1f, joltIn, dying;
        float crawlDir = 1f;
        bool crawling, markersOn, bearing, halved, posed;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            bones = new Skeleton(transform);
            flesh = Skins.Of(Surface.Hide, new Color(0.31f, 0.16f, 0.14f), 0.9f, 0.05f);
            shell = Chitin(Surface.Rock, new Color(0.19f, 0.105f, 0.06f), 5f, 0.6f, 0.5f);
            dark = Chitin(Surface.Sand, new Color(0.085f, 0.055f, 0.045f), 0.8f, 0.35f, 0.4f);
            rim = Look.Lit(new Color(0.5f, 0.37f, 0.22f), 0.04f);
            horn = Look.Lit(new Color(0.27f, 0.185f, 0.12f), 0.02f);
            claw = Look.Lit(new Color(0.62f, 0.53f, 0.38f), 0.03f);

            for (int j = 0; j < Plates; j++) BuildPlate(j);
            for (int i = 0; i < NeckLinks; i++)
            {
                neck[i] = Object.Instantiate(plates[2].Find("Body"), transform);
                neck[i].name = "Neck" + i;
                neck[i].localScale = new Vector3(0.62f - 0.05f * i, 0.72f - 0.05f * i, 0.56f);
            }
            for (int j = 0; j < Legs; j++) BuildLeg(j);
            for (int k = 0; k < SacCount; k++) BuildSac(k);
            BuildHead();
            foreach (Sting s in stings) BuildSting(s);

            SpinSpeed = 0f;
            Spin = spinWas = Random.value * Tunnel.TwoPi;
        }

        /// <summary>A skin of its own, smoother and with more of a sheen than the surface comes with.</summary>
        static Material Chitin(Surface s, Color c, float tile, float relief, float gloss)
        {
            string key = $"{s} {c}";
            if (chitin.TryGetValue(key, out Material m) && m != null) return m;
            m = new Material(Skins.Of(s, c, tile, 0.04f)) { name = "chitin-" + s };
            m.SetFloat("_Relief", relief);
            m.SetFloat("_Gloss", gloss);
            return chitin[key] = m;
        }
        static readonly Dictionary<string, Material> chitin = new Dictionary<string, Material>();

        static Transform Node(Transform on, string name, Vector3 at, Vector3 degrees = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(degrees);
            return t;
        }

        /// <summary>A plate bent over the back from angle a to b (degrees from the top). It widens to its hind edge, which stands off the one
        /// behind and is drawn out to a point in the middle. From near 1 it is only the lip along that edge.</summary>
        static Mesh Lap(string key, float a, float b, float wide, float tall, float front, float back, float flare, float point, float thick, float from = 0f)
            => Foundry.Sheet("gutparasite " + key, 14, from > 0f ? 2 : 7, (u, v) =>
            {
                if (from > 0f) v = Mathf.Lerp(from, 1.03f, v);
                float at = Mathf.Lerp(a, b, u) * Mathf.Deg2Rad, r = 1f + flare * v + 0.03f * Mathf.Cos(at * 9f), mid = 1f - Mathf.Abs(u * 2f - 1f);
                return new Vector3(Mathf.Sin(at) * wide * r, Mathf.Cos(at) * tall * r, Mathf.Lerp(front, back, v) - point * v * v * mid);
            }, (u, v) => thick * (0.6f + 0.8f * v));

        /// <summary>How broad it is at plate j: a heavy forebody, a waist, a swollen belly, and a long tail going to nothing.</summary>
        static float Girth(float j)
        {
            if (j > Coil) return Mathf.Lerp(0.98f, 0.46f, (j - Coil) / (Plates - 1f - Coil));
            return 0.94f + 0.3f * Mathf.Exp(-(j - 2.4f) * (j - 2.4f) / 3.5f) - 0.12f * Mathf.Exp(-(j - 5.5f) * (j - 5.5f) / 2f) + 0.24f * Mathf.Exp(-(j - 8.7f) * (j - 8.7f) / 3f);
        }

        /// <summary>
        /// One ring of the body, +z toward the head and +y its back: flesh, a broad back plate over two flank plates, a boss and spines
        /// along the ridge, belly plates, and a hooked grip each side that holds it to the wall. Those over a sac have two doors in the belly.
        /// </summary>
        void BuildPlate(int j)
        {
            Transform p = plates[j] = NewNode("Plate" + j);
            bool sac = j < Legs && j % 2 == 1;
            // Every other one is the same again and shares its meshes, but for the first odd one past the sacs.
            if (j >= 2 && j != Legs + 1) Object.Instantiate(plates[j - 2].Find("Body"), p).name = "Body";
            else
            {
                Transform body = Node(p, "Body", Vector3.zero);
                MeshKit.Child(body, "Flesh", Foundry.Lathe("gutparasite ring", 16, new Vector2(-2f, 0.74f), new Vector2(-1.3f, 0.93f), new Vector2(-0.9f, 0.9f), new Vector2(-0.3f, 1f), new Vector2(0.4f, 0.96f), new Vector2(0.9f, 1f), new Vector2(1.5f, 0.88f), new Vector2(2f, 0.7f)), flesh, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1.5f, 0.82f, 1f);
                // Each plate and, showing under its edge, a dark one that slides on the next.
                MeshKit.Child(body, "Under", Lap("under", -104f, 104f, 1.62f, 0.96f, 0.4f, -2.75f, 0.2f, 0.35f, 0.08f), dark, Vector3.zero, Vector3.zero);
                MeshKit.Child(body, "Flank L", Lap("flank l", -116f, -44f, 1.7f, 0.98f, 1.7f, -2.1f, 0.26f, 0.7f, 0.13f), shell, Vector3.zero, Vector3.zero);
                MeshKit.Child(body, "Flank L lip", Lap("flank l lip", -116f, -44f, 1.69f, 0.97f, 1.7f, -2.1f, 0.26f, 0.7f, 0.17f, 0.93f), rim, Vector3.zero, Vector3.zero);
                MeshKit.Child(body, "Flank R", Lap("flank r", 44f, 116f, 1.7f, 0.98f, 1.7f, -2.1f, 0.26f, 0.7f, 0.13f), shell, Vector3.zero, Vector3.zero);
                MeshKit.Child(body, "Flank R lip", Lap("flank r lip", 44f, 116f, 1.69f, 0.97f, 1.7f, -2.1f, 0.26f, 0.7f, 0.17f, 0.93f), rim, Vector3.zero, Vector3.zero);
                MeshKit.Child(body, "Back", Lap("back", -58f, 58f, 1.78f, 1.08f, 1.8f, -2.2f, 0.32f, 0.75f, 0.17f), shell, Vector3.zero, Vector3.zero);
                MeshKit.Child(body, "Back lip", Lap("back lip", -58f, 58f, 1.77f, 1.07f, 1.8f, -2.2f, 0.32f, 0.75f, 0.21f, 0.93f), rim, Vector3.zero, Vector3.zero);
                for (int i = -1; i <= 1; i++)
                    MeshKit.Child(body, "Keel", Foundry.Rod("gutparasite keel" + (i == 0), 6, i == 0 ? 0.17f : 0.11f, 0.06f, new Vector3(0f, 0.02f, 1.2f), new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.42f, -2f)), dark, new Vector3(i * 0.72f, i == 0 ? 1.12f : 0.98f, -0.1f), new Vector3(0f, i * 6f, -i * 24f));
                Mesh spine = Foundry.Rod("gutparasite spine", 6, 0.2f, 0f, new Vector3(0f, -0.15f, 0.2f), new Vector3(0f, 0.4f, -0.35f), new Vector3(0f, 0.62f, -1.2f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Kitbash.Of("MeteorMantis_Shell").Fill(0.8f, 0.3f, 2.2f).Coat(dark).Put(body, new Vector3(side * 1.72f, 0.5f, -0.5f), new Vector3(-8f, 180f, side * 52f));
                    MeshKit.Child(body, "Spine", spine, horn, new Vector3(side * 0.74f, 1.2f, -1.6f), new Vector3(0f, 0f, -side * 26f));
                    MeshKit.Child(body, "Spur", spine, horn, new Vector3(side * 2f, 0.15f, -1.5f), new Vector3(0f, 0f, -side * 80f)).transform.localScale = Vector3.one * 1.5f;
                    MeshKit.Child(body, "Hip", Foundry.Lathe("gutparasite hip", 9, new Vector2(-0.3f, 0.5f), new Vector2(0.2f, 0.62f), new Vector2(0.45f, 0.5f), new Vector2(0.3f, 0.34f)), dark, new Vector3(side * 0.75f, -0.62f, 0.6f), new Vector3(90f, 0f, 0f));
                }
                Kitbash.Of("SpaceSphinx_ShieldPlate").Fill(2f, 0.34f, 1.7f).Coat(shell).Put(body, new Vector3(0f, -0.78f, 0.95f), new Vector3(0f, 180f, 180f));
                if (!sac) Kitbash.Of("SpaceSphinx_ShieldPlate").Fill(1.8f, 0.3f, 1.8f).Coat(shell).Put(body, new Vector3(0f, -0.76f, -0.7f), new Vector3(0f, 180f, 180f));
                Kitbash.Join(body);
            }

            float girth = j <= Coil ? Girth(j) : 1f;
            p.Find("Body").localScale = new Vector3(girth, 0.5f + 0.5f * girth, 1f);

            Mesh grip = Foundry.Rod("gutparasite grip", 6, 0.2f, 0f, Vector3.zero, new Vector3(0.55f, -0.2f, 0.1f), new Vector3(0.9f, -0.85f, 0f), new Vector3(0.65f, -1.5f, -0.2f));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                Transform g = Node(p, "Grip", new Vector3(side * 1.35f * girth, -0.35f, -0.35f), new Vector3(0f, s == 0 ? 180f : 0f, 0f));
                MeshKit.Child(g, "Hook", grip, claw, Vector3.zero, Vector3.zero);
                grips[j * 2 + s] = bones.Bend(g, Vector3.forward, -30f, 60f, 3f, 0.45f);
                if (!sac) continue;
                Transform f = Node(p, "Door", new Vector3(side * 1.02f, -0.62f, -0.75f));
                MeshKit.Child(f, "Plate", Foundry.Sheet("gutparasite door" + s, 5, 4,
                    (u, v) => new Vector3(-side * u * 1.06f, -0.2f * Mathf.Sin(u * 2.2f) - 0.14f * v, Mathf.Lerp(1f, -1.1f, v)), (u, v) => 0.12f), shell, Vector3.zero, Vector3.zero);
                flaps[j / 2 * 2 + s] = bones.Bend(f, new Vector3(0f, 0f, side), 0f, 128f, 1.9f, 0.42f);
            }
            if (j > Coil) p.localScale = new Vector3(Girth(j), Girth(j), 0.45f + 0.55f * Girth(j));
        }

        /// <summary>
        /// A leg in five: coxa, thigh, knee, shin and the claw that hooks across the ring. Each bone runs along its +z with its outer
        /// side at +y, thick at the thigh and drawn thin toward the foot, bent hard at the knee.
        /// </summary>
        void BuildLeg(int j)
        {
            var l = new Leg { Seat = (5f - 2f * (j / 2)) * Pitch + (j % 2 == 0 ? PairHalf : -PairHalf), Group = j / 2 % 2 };
            l.Root = NewNode("Leg" + j);
            for (int b = 0; b < Bones; b++)
            {
                if (j > 0) { l.Bone[b] = Object.Instantiate(legs[0].Bone[b], l.Root); continue; }
                Transform t = l.Bone[b] = Node(l.Root, "Bone" + b, Vector3.zero);
                if (b == Bones - 1) BuildClaw(t);
                else BuildBone(t, b);
                Kitbash.Join(t);
            }
            l.Foot = l.Seat;
            l.Mark = MeshKit.Make("Mark", Look.HaloCard, Look.Halo(Look.Danger, 1.5f), transform).transform;
            l.Mark.gameObject.SetActive(false);
            legs[j] = l;
        }

        void BuildBone(Transform t, int b)
        {
            float len = BoneLong[b];
            // Radii along it, root to end: a bunched thigh with a narrow neck, a knob of a knee, a shin like a thorn.
            float[] w = b == 0 ? new[] { 0.5f, 0.78f, 0.7f, 0.52f, 0.6f } : b == 1 ? new[] { 0.4f, 0.96f, 0.84f, 0.4f, 0.5f } : b == 2 ? new[] { 0.36f, 0.6f, 0.66f, 0.5f, 0.3f } : new[] { 0.3f, 0.5f, 0.36f, 0.2f, 0.26f };
            MeshKit.Child(t, "Sinew", Foundry.Rod("gutparasite sinew" + b, 7, w[0] * 0.8f, w[4] * 0.75f, new Vector3(0f, 0f, -0.2f), new Vector3(0f, 0f, len * 0.5f), new Vector3(0f, 0f, len + 0.2f)), flesh, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Shell", Foundry.Lathe("gutparasite bone" + b, 11, new Vector2(0.12f, w[0]), new Vector2(len * 0.1f, w[1] * 0.86f), new Vector2(len * 0.24f, w[1]), new Vector2(len * 0.45f, w[2]), new Vector2(len * 0.8f, w[3]), new Vector2(len - 0.25f, w[4]), new Vector2(len - 0.05f, w[4] * 0.7f)), b == 2 ? dark : shell, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Pin", Foundry.Lathe("gutparasite pin" + b, 9, new Vector2(-w[0] * 1.5f, w[0] * 0.4f), new Vector2(-w[0] * 1.3f, w[0] * 0.8f), new Vector2(0f, w[0] * 1.05f), new Vector2(w[0] * 1.3f, w[0] * 0.8f), new Vector2(w[0] * 1.5f, w[0] * 0.4f)), horn, Vector3.zero, new Vector3(0f, 90f, 0f));
            Mesh spur = Foundry.Rod("gutparasite barb", 5, 0.15f, 0f, new Vector3(0f, -0.15f, -0.1f), new Vector3(0f, 0.5f, 0.25f), new Vector3(0f, 0.85f, 1f));
            if (b == 2)
            {
                // The knee carries a hooked guard over the bend.
                Kitbash.Of("MeteorMantis_Shell").Fill(1.3f, 0.5f, 1.9f).Coat(shell).Put(t, new Vector3(0f, 0.5f, 1f), Vector3.zero);
                MeshKit.Child(t, "Guard", spur, horn, new Vector3(0f, 0.55f, 0.9f), new Vector3(-25f, 0f, 0f)).transform.localScale = Vector3.one * 1.7f;
                return;
            }
            MeshKit.Child(t, "Lip", Foundry.Lathe("gutparasite bone lip" + b, 11, new Vector2(len - 0.5f, w[4] * 0.8f), new Vector2(len - 0.42f, w[4] * 1.12f), new Vector2(len - 0.2f, w[4] * 1.2f), new Vector2(len - 0.12f, w[4] * 0.8f)), rim, Vector3.zero, Vector3.zero);
            if (b == 0) return;
            MeshKit.Child(t, "Ridge", Foundry.Rod("gutparasite ridge" + b, 5, w[1] * 0.3f, w[3] * 0.4f, new Vector3(0f, w[1] * 0.8f, len * 0.12f), new Vector3(0f, w[1] * 1.02f, len * 0.3f), new Vector3(0f, w[2] * 0.95f, len * 0.55f), new Vector3(0f, w[3], len * 0.9f)), dark, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 7; i++)
            {
                float k = 0.2f + 0.115f * i, out1 = k < 0.45f ? Mathf.Lerp(w[1], w[2], (k - 0.24f) / 0.21f) : Mathf.Lerp(w[2], w[3], (k - 0.45f) / 0.35f);
                for (int side = -1; side <= 1; side += 2)
                    MeshKit.Child(t, "Barb", spur, horn, Quaternion.Euler(0f, 0f, side * (b == 3 ? 118f : 40f)) * new Vector3(0f, out1 * 0.9f, 0f) + new Vector3(0f, 0f, (k + (side > 0 ? 0.05f : 0f)) * len), new Vector3(0f, 0f, side * (b == 3 ? 118f : 40f))).transform.localScale = Vector3.one * (b == 3 ? 1.05f - 0.07f * i : 0.75f + 0.06f * i);
            }
            if (b == 3) for (int i = 0; i < 4; i++) MeshKit.Child(t, "Cuff", spur, horn, new Vector3(0f, 0f, len - 0.55f), new Vector3(0f, 0f, 45f + i * 90f)).transform.localScale = Vector3.one * 0.8f;
        }

        /// <summary>The part that reaches the ring, and so the wall you must not touch: a hook, barbed inside, with a lesser one beside it.</summary>
        void BuildClaw(Transform t)
        {
            MeshKit.Child(t, "Wrist", Foundry.Lathe("gutparasite wrist", 9, new Vector2(-0.4f, 0.16f), new Vector2(-0.15f, 0.36f), new Vector2(0.25f, 0.42f), new Vector2(0.6f, 0.28f)), horn, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Hook", Foundry.Rod("gutparasite hook", 8, 0.34f, 0.15f, new Vector3(0f, 0f, 0.1f), new Vector3(0f, 0.3f, 0.9f), new Vector3(0f, 0.38f, 1.9f), new Vector3(0f, 0.18f, 2.8f)), claw, Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Tip", Foundry.Rod("gutparasite hook tip", 8, 0.2f, 0f, new Vector3(0f, 0.27f, 2.45f), new Vector3(0f, 0.06f, 3.15f), new Vector3(0f, -0.35f, ClawLong)), horn, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 5; i++)
                for (int side = -1; side <= 1; side += 2)
                    MeshKit.Child(t, "Barb", MeshKit.Pyramid(4, 0.1f, 0.5f), horn, new Vector3(side * 0.12f, 0.12f, 0.6f + 0.42f * i), new Vector3(125f, 0f, side * 32f));
            MeshKit.Child(t, "Dewclaw", Foundry.Rod("gutparasite dewclaw", 6, 0.2f, 0f, Vector3.zero, new Vector3(0f, -0.5f, 0.6f), new Vector3(0f, -0.62f, 1.5f)), claw, Vector3.zero, Vector3.zero);
        }

        /// <summary>
        /// A swollen organ about its node, this far across: a clutch of dark wet lobes, each lit a little from within, over a heart whose
        /// light comes out between them, and veins drawn tight across the lot.
        /// </summary>
        void BuildOrgan(Transform on, Vector3 size, int lobes)
        {
            Color deep = Color.Lerp(Sick, Color.black, 0.8f), mid = Color.Lerp(Sick, new Color(0.2f, 0.12f, 0.02f), 0.6f);
            deep.a = mid.a = 1f;
            Mesh lobe = Foundry.Lathe("gutparasite lobe", 10, new Vector2(-0.4f, 0.1f), new Vector2(-0.22f, 0.36f), new Vector2(0.04f, 0.43f), new Vector2(0.24f, 0.33f), new Vector2(0.38f, 0.16f), new Vector2(0.43f, 0.02f));
            MeshKit.Child(on, "Heart", MeshKit.Ico(1f, 1, 0.12f, 3), Look.Glow(Color.Lerp(Sick, new Color(1f, 0.95f, 0.6f), 0.4f), 1.7f), Vector3.zero, Vector3.zero).transform.localScale = size * 0.7f;
            Mesh vein = Foundry.Rod("gutparasite organ vein", 5, 0.07f, 0.025f, new Vector3(0f, 0.05f, -0.45f), new Vector3(0.06f, 0f, 0f), new Vector3(-0.05f, 0.02f, 0.3f), new Vector3(0.08f, -0.02f, 0.75f));
            for (int i = 0; i < lobes; i++)
            {
                // Spread evenly over a ball by the golden angle.
                float y = 1f - 2f * (i + 0.5f) / lobes, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                var way = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 at = Vector3.Scale(way, size * 0.8f);
                float k = size.magnitude * (0.5f + 0.12f * Mathf.Sin(i * 2.9f));
                Transform l = MeshKit.Child(on, "Lobe", lobe, i % 3 == 0 ? Look.Lit(mid, 0.55f) : Look.Lit(deep, 0.4f), at, Vector3.zero).transform;
                l.localRotation = Quaternion.LookRotation(way, Vector3.right);
                l.localScale = Vector3.one * k;
                if (i % 2 == 0) MeshKit.Child(l, "Vein", vein, flesh, new Vector3(0f, 0.36f, 0.12f), new Vector3(20f, 25f * Mathf.Sin(i * 1.7f), 0f));
            }
        }

        /// <summary>A sac, and a weak point: an organ swollen out behind the belly doors.</summary>
        void BuildSac(int k)
        {
            Transform node = NewNode("Sac" + k), b = bladders[k] = Node(node, "Bladder", Vector3.zero);
            BuildOrgan(b, new Vector3(1.05f, 0.62f, 0.95f), 16);
            Kitbash.Join(b);
            Part p = sacs[k] = AddPart("Sac" + k, node, (5.5f - (1 + k * 2)) * Pitch, 0.24f, 22, Sick, 1.2f);
            p.Targetable = false;
        }

        /// <summary>
        /// The head, its nose along +z: a wedge of skull under a two-part crown that is hinged at the temples, sealed pits where eyes would
        /// be, jointed mandibles, a lip, palps and two long feelers. What the crown covers is the core.
        /// </summary>
        void BuildHead()
        {
            head = NewNode("Head");
            Transform skull = Node(head, "Skull", Vector3.zero);
            MeshKit.Child(skull, "Bone", Foundry.Hull("gutparasite skull", new Foundry.Rib(-1.9f, 1.5f, 1.2f, 0.4f, -0.1f), new Foundry.Rib(-1f, 2.7f, 1.7f, 0.6f, -0.1f), new Foundry.Rib(0.4f, 3f, 1.5f, 0.6f, -0.2f), new Foundry.Rib(1.6f, 2.2f, 1.1f, 0.45f, -0.35f), new Foundry.Rib(2.2f, 1.3f, 0.7f, 0.3f, -0.45f)), flesh, Vector3.zero, Vector3.zero);
            Kitbash.Of("CraizanStar_Armor1").Fill(2.3f, 0.5f, 1.5f).Coat(shell).Put(skull, new Vector3(0f, 0.34f, 1.6f), new Vector3(24f, 0f, 0f));
            Mesh crest = Foundry.Rod("gutparasite crest", 7, 0.3f, 0f, new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0.55f, -0.4f), new Vector3(0f, 0.8f, -1.5f), new Vector3(0f, 0.5f, -2.5f));
            for (int side = -1; side <= 1; side += 2)
            {
                Kitbash.Of("SpaceSphinx_ShieldPlate").Fill(1.5f, 0.45f, 2.7f).Coat(dark).Put(skull, new Vector3(side * 1.42f, -0.12f, 0.1f), new Vector3(0f, 0f, -side * 74f));
                // Pits where eyes were, grown over.
                for (int e = 0; e < 3; e++)
                    MeshKit.Child(skull, "Pit", Foundry.Lathe("gutparasite pit", 9, new Vector2(0.1f, 0.04f), new Vector2(0.12f, 0.2f), new Vector2(-0.12f, 0.27f), new Vector2(0f, 0.42f)), horn, new Vector3(side * (0.5f + 0.34f * e), 0.3f - 0.16f * e, 2.02f - 0.3f * e), new Vector3(-30f, 180f + side * (12f + 22f * e), 0f)).transform.localScale = Vector3.one * (1f - 0.2f * e);
                MeshKit.Child(skull, "Horn", crest, horn, new Vector3(side * 1.35f, 0.35f, -0.6f), new Vector3(0f, 0f, -side * 48f));

                int s = side < 0 ? 0 : 1;
                Transform half = Node(head, "Crown" + s, new Vector3(side * 1.36f, 0.16f, -0.2f));
                MeshKit.Child(half, "Plate", Foundry.Sheet("gutparasite crown" + s, 8, 7, (u, v) =>
                {
                    float at = Mathf.Lerp(96f, 1f, u) * Mathf.Deg2Rad, r = 1f + 0.26f * v + 0.03f * Mathf.Cos(at * 9f);
                    return new Vector3(side * (Mathf.Sin(at) * 1.42f * r - 1.36f), Mathf.Cos(at) * 1.12f * r - 0.16f, Mathf.Lerp(1.5f, -1.9f, v));
                }, (u, v) => 0.18f), shell, Vector3.zero, Vector3.zero);
                MeshKit.Child(half, "Lip", Foundry.Sheet("gutparasite crown lip" + s, 8, 2, (u, v) =>
                {
                    float k = Mathf.Lerp(0.94f, 1.03f, v), at = Mathf.Lerp(96f, 1f, u) * Mathf.Deg2Rad, r = 1f + 0.26f * k + 0.03f * Mathf.Cos(at * 9f);
                    return new Vector3(side * (Mathf.Sin(at) * 1.41f * r - 1.36f), Mathf.Cos(at) * 1.11f * r - 0.16f, Mathf.Lerp(1.5f, -1.9f, k));
                }, (u, v) => 0.23f), rim, Vector3.zero, Vector3.zero);
                MeshKit.Child(half, "Ridge", crest, horn, new Vector3(-side * 0.95f, 1.0f, 0.3f), new Vector3(0f, 0f, side * 6f));
                Kitbash.Of("CraizanStar_Armor2").Fill(1.1f, 0.34f, 2.1f).Coat(dark).Put(half, new Vector3(-side * 0.42f, 0.95f, -0.2f), new Vector3(-10f, 180f, -side * 38f));
                Kitbash.Join(half);
                crown[s] = bones.Bend(half, new Vector3(0f, 0f, -side), -3f, 105f, 2.2f, 0.4f);

                Transform jaw = Node(head, "Mandible" + s, new Vector3(side * 0.95f, -0.5f, 1.55f), new Vector3(0f, side * 24f, 0f));
                Kitbash.Of("MeteorMantis_Joint").Fill(0.9f, 0.8f, 0.8f).Coat(horn).Put(jaw);
                MeshKit.Child(jaw, "Arm", Foundry.Rod("gutparasite mandible", 8, 0.4f, 0.27f, Vector3.zero, new Vector3(0f, 0.1f, 0.7f), new Vector3(0f, 0f, 1.35f)), shell, Vector3.zero, Vector3.zero);
                Transform fang = Node(jaw, "Fang", new Vector3(0f, 0f, 1.3f));
                MeshKit.Child(fang, "Blade", Foundry.Rod("gutparasite fang" + s, 7, 0.32f, 0f, Vector3.zero, new Vector3(-side * 0.1f, 0f, 0.7f), new Vector3(-side * 0.5f, 0f, 1.35f), new Vector3(-side * 1.15f, 0f, 1.75f)), claw, Vector3.zero, Vector3.zero);
                for (int i = 0; i < 3; i++) MeshKit.Child(fang, "Tooth", MeshKit.Pyramid(4, 0.11f, 0.4f), horn, new Vector3(-side * (0.2f + 0.15f * i), 0f, 0.45f + 0.36f * i), new Vector3(0f, 0f, side * 90f));
                Kitbash.Join(fang);
                Kitbash.Join(jaw, fang);
                jaws[s] = bones.Bend(jaw, new Vector3(0f, side, 0f), -26f, 48f, 3.2f, 0.42f);
                fangs[s] = bones.Bend(fang, new Vector3(0f, side, 0f), -30f, 40f, 4f, 0.4f);

                Transform palp = Node(head, "Palp" + s, new Vector3(side * 0.45f, -0.8f, 1.7f), new Vector3(20f, side * 8f, 0f));
                MeshKit.Child(palp, "Limb", Foundry.Rod("gutparasite palp", 6, 0.17f, 0.05f, Vector3.zero, new Vector3(0f, -0.35f, 0.6f), new Vector3(0f, -0.1f, 1.2f), new Vector3(0f, -0.5f, 1.6f)), dark, Vector3.zero, Vector3.zero);
                palps[s] = bones.Bend(palp, Vector3.right, -30f, 40f, 3.4f, 0.4f);

                var links = new Transform[8];
                Transform on = Node(head, "Feeler" + s, new Vector3(side * 0.85f, 0.25f, 1.6f), new Vector3(-26f, side * 34f, 0f));
                for (int i = 0; i < links.Length; i++)
                {
                    on = links[i] = Node(on, "Link" + i, new Vector3(0f, 0f, i == 0 ? 0f : 0.68f));
                    MeshKit.Child(on, "Bead", Foundry.Lathe("gutparasite bead", 7, new Vector2(-0.06f, 0.1f), new Vector2(0.12f, 0.15f), new Vector2(0.58f, 0.19f), new Vector2(0.7f, 0.12f)), i % 2 == 0 ? claw : dark, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1f - 0.09f * i, 1f - 0.09f * i, 1f);
                }
                feelers[s] = bones.String(links, 1.8f, 0.55f, 0.15f);
            }
            Kitbash.Join(skull);

            Transform chin = Node(head, "Lip", new Vector3(0f, -0.75f, 0.9f));
            Kitbash.Of("MeteorMantis_Shell").Fill(1.5f, 0.34f, 1.7f).Coat(dark).Put(chin, new Vector3(0f, -0.12f, 0.6f), new Vector3(8f, 0f, 180f));
            for (int i = -2; i <= 2; i++) MeshKit.Child(chin, "Tooth", MeshKit.Pyramid(4, 0.1f, 0.42f), claw, new Vector3(i * 0.26f, 0f, 1.3f - 0.07f * i * i), Vector3.zero);
            Kitbash.Join(chin);
            lip = bones.Bend(chin, Vector3.right, -4f, 44f, 3f, 0.42f);

            Transform brain = Node(head, "Brain", new Vector3(0f, 0.6f, 0.2f));
            BuildOrgan(brain, new Vector3(0.9f, 0.62f, 1.15f), 18);
            Kitbash.Join(brain);
            Core = new Part { Name = "Head", T = brain, Hp = 80, Max = 80, Color = Sick, Size = 2f };
        }

        /// <summary>A tail sting: sleeves that slide out of one another as it strikes, a barbed point on the last.</summary>
        void BuildSting(Sting s)
        {
            Transform root = NewNode("Sting");
            for (int i = 0; i < StingLinks; i++)
            {
                Transform t = s.Link[i] = Node(root, "Sleeve" + i, Vector3.zero);
                MeshKit.Child(t, "Shell", Foundry.Lathe("gutparasite sleeve", 9, new Vector2(-1.7f, 0.34f), new Vector2(-0.4f, 0.42f), new Vector2(0.7f, 0.56f), new Vector2(0.95f, 0.66f), new Vector2(1.05f, 0.5f), new Vector2(0.6f, 0.36f)), i % 2 == 0 ? shell : dark, Vector3.zero, Vector3.zero);
                float thin = Mathf.Lerp(0.8f, 0.4f, i / (StingLinks - 1f));
                t.localScale = new Vector3(thin, thin, 1f);
            }
            s.Point = Node(root, "Point", Vector3.zero);
            MeshKit.Child(s.Point, "Bulb", Foundry.Lathe("gutparasite bulb", 9, new Vector2(-3.4f, 0.2f), new Vector2(-2.9f, 0.4f), new Vector2(-2.3f, 0.44f), new Vector2(-1.7f, 0.22f)), dark, Vector3.zero, Vector3.zero);
            MeshKit.Child(s.Point, "Spike", Foundry.Rod("gutparasite spike", 7, 0.26f, 0f, new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, -1f), Vector3.zero), claw, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++)
                MeshKit.Child(Node(s.Point, "Barb", new Vector3(0f, 0f, -0.9f - 0.3f * i), new Vector3(0f, 0f, i * 120f)), "Hook", MeshKit.Pyramid(4, 0.1f, 0.55f), horn, new Vector3(0f, 0.1f, 0f), new Vector3(-50f, 0f, 0f));
            Kitbash.Join(s.Point);
            s.Mark = MeshKit.Make("Mark", Look.HaloCard, Look.Halo(Look.Danger, 1.7f), transform).transform;
            s.Mark.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- one bent line of a set length

        static readonly Vector3[] line = new Vector3[17];
        static readonly float[] lineAt = new float[17];

        /// <summary>Lay a line from a to b, leaving along da and arriving against db, bowed out just far enough to be this long. Along reads it.</summary>
        static void Trace(Vector3 a, Vector3 da, Vector3 db, Vector3 b, float length)
        {
            float lo = 0f, hi = length;
            for (int i = 0; i < 9; i++)
            {
                float k = (lo + hi) * 0.5f;
                if (Lay(a, a + da * k, b + db * k, b) > length) hi = k; else lo = k;
            }
            Lay(a, a + da * lo, b + db * lo, b);
        }

        static float Lay(Vector3 a, Vector3 c, Vector3 d, Vector3 b)
        {
            line[0] = a;
            for (int i = 1; i < line.Length; i++)
            {
                float t = i / (line.Length - 1f), s = 1f - t;
                line[i] = a * (s * s * s) + c * (3f * s * s * t) + d * (3f * s * t * t) + b * (t * t * t);
                lineAt[i] = lineAt[i - 1] + Vector3.Distance(line[i - 1], line[i]);
            }
            return lineAt[line.Length - 1];
        }

        static Vector3 Along(float share)
        {
            float want = share * lineAt[line.Length - 1];
            int i = 1;
            while (i < line.Length - 1 && lineAt[i] < want) i++;
            return Vector3.LerpUnclamped(line[i - 1], line[i], (want - lineAt[i - 1]) / Mathf.Max(0.0001f, lineAt[i] - lineAt[i - 1]));
        }

        static Vector3 Out(float angle) => new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        static Vector3 At(float angle, float r, float z) => new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, z);

        // ---------------------------------------------------------------- how it moves

        protected override Vector3 PartPos(Part p)
        {
            int k = System.Array.IndexOf(sacs, p);
            return k >= 0 && posed ? sacAt[k] : base.PartPos(p);
        }

        /// <summary>Having lost its hold it slides down and away.</summary>
        Vector3 Fallen { get { float f = Mathf.Max(0f, dying - 1.3f); return new Vector3(0f, -2.2f * f * f, 3f * f * f); } }

        float BodyAngle(float j) => Spin + (5.5f - j) * Pitch - trail.At * 0.5f * Mathf.Clamp01((j - Coil) / 8f);

        /// <summary>The middle of its body at plate j, 0 nearest the head: round the wall once, then wound in behind.</summary>
        Vector3 Spine(float j)
        {
            float tail = Mathf.Max(0f, j - Coil), t = Time.time, walk = crawling ? 1f : 0.45f;
            // Once round from the raised neck, opening out as it goes, then on behind itself and in to the middle.
            float r = Mathf.Lerp(5.2f, 6.7f, Mathf.Clamp01(j / Coil)) - 0.052f * tail * tail + 0.22f * Mathf.Sin(t * 1.4f - j * 0.9f);
            float z = CurrentZ - 0.7f + 0.13f * Mathf.Min(j, Coil) + 0.62f * tail + 0.3f * walk * Mathf.Sin(t * 3.1f - j * 0.8f) + wince.At * (0.6f + 0.4f * Mathf.Sin(j * 2.1f));
            return At(BodyAngle(j), r, z) + Fallen;
        }

        protected override void Animate(float dt)
        {
            lift = Mathf.MoveTowards(lift, liftTarget, dt * (liftTarget > lift ? 1.7f : 4f));
            bare = Mathf.MoveTowards(bare, bearing ? 1f : 0f, dt * 1.35f);
            spit = Mathf.MoveTowards(spit, 0f, dt * 4.5f);
            if (State == St.Dying) Slacken(dt);
            if (dt > 0f)
            {
                trail.Tick(Mathf.Clamp(Tunnel.Delta(spinWas, Spin) / dt, -1.5f, 1.5f), 0.7f, 0.4f, dt);
                spinWas = Spin;
            }
            wince.Tick(0f, 1.8f, 0.3f, dt);
            Flinch(dt);
            if (State == St.Fight && (guard == null || guard.Dead)) guard = Footfalls.Over(this);
            if (State == St.Fight && crawling && lift <= 0.001f) Walk();
            PoseBody(dt);
            PoseHead(dt);
            for (int j = 0; j < Legs; j++) if (!legs[j].Gone) PoseLeg(j, dt);
            for (int s = 0; s < 2; s++) PoseSting(s, dt);
            bones.Tick(dt);
            posed = true;
        }

        /// <summary>The gait: a group steps when the body has crawled half a stride past its feet and the other group stands.</summary>
        void Walk()
        {
            for (int g = 0; g < 2; g++)
            {
                bool due = false, busy = false;
                foreach (Leg l in legs)
                {
                    if (l.Gone) continue;
                    if (l.Stepping) busy = true;
                    else if (l.Group == g && Lag(l) < -Stride * 0.5f) due = true;
                }
                if (busy || !due) continue;
                foreach (Leg l in legs)
                {
                    if (l.Group != g || l.Gone) continue;
                    l.From = l.Foot;
                    l.To = Landing(l);
                    l.StepT = 0f;
                }
            }
        }

        /// <summary>How far a foot stands ahead of its place under the body, the way it is going; less than nothing when left behind.</summary>
        float Lag(Leg l) => Tunnel.Delta(Spin + l.Seat, l.Foot) * crawlDir;

        /// <summary>Where its next step comes down: half a stride ahead of its place, as the body will be by then.</summary>
        float Landing(Leg l) => Tunnel.Wrap(Spin + l.Seat + crawlDir * (Stride * 0.5f + CrawlSpeed * StepTime + Mathf.Max(0f, Lag(l) + Stride * 0.5f)));

        void PoseBody(float dt)
        {
            float t = Time.time;
            for (int j = 0; j < Plates; j++)
            {
                // It rolls over from the neck down, each plate a little after the one before; its first and last stay as they were.
                float share = j == 0 ? 0.35f : j == 1 ? 0.75f : j <= Coil ? 1f : Mathf.Lerp(0.85f, 0.3f, (j - Coil) / 8f);
                roll[j].Tick(Mathf.Lerp(25f, 152f, Tunnel.EaseInOut(bare * 1.5f - 0.5f * j / Plates) * share), 1.7f, 0.5f, dt);
                float turn = (roll[j].At + 4f * Mathf.Sin(t * 1.7f - j * 0.7f)) * Mathf.Deg2Rad;
                Vector3 up = Vector3.back * Mathf.Cos(turn) - Out(BodyAngle(j)) * Mathf.Sin(turn);
                plates[j].SetPositionAndRotation(Spine(j), Quaternion.LookRotation(Spine(j - 0.5f) - Spine(j + 0.5f), up));
                for (int s = 0; s < 2; s++) grips[j * 2 + s].Aim = dying > 0f ? 55f : Mathf.Lerp(6f, -14f, bare) + (8f + 14f * bare) * Mathf.Sin(t * (crawling ? 5f : 2.4f) - j * 0.8f + s * 1.6f);
            }
            for (int k = 0; k < SacCount; k++)
            {
                int j = 1 + k * 2;
                float open = Mathf.Clamp01(bare * 1.6f - 0.6f - 0.04f * k);
                for (int s = 0; s < 2; s++) flaps[k * 2 + s].Aim = open * (118f + 6f * Mathf.Sin(t * 5f + k));
                Part p = sacs[k];
                sacAt[k] = plates[j].TransformPoint(0f, -0.62f, -0.8f);
                if (!p.Alive) continue;
                p.Targetable = bare > 0.62f && State == St.Fight;
                p.T.SetPositionAndRotation(sacAt[k], plates[j].rotation);
                bladders[k].localScale = Vector3.one * (Mathf.Lerp(0.72f, 1.25f, open) * (1f + (0.05f + 0.04f * strain) * Mathf.Sin(t * (3.4f + 3f * open) + k)));
            }
        }

        /// <summary>
        /// Blind, it listens: every second or so it hears where you are and swings its head round to face there, on its neck. It rears
        /// back when its belly is bare, and jerks forward with each thing it spits.
        /// </summary>
        void PoseHead(float dt)
        {
            float t = Time.time;
            listenIn -= dt;
            if (listenIn <= 0f)
            {
                listenIn = CoreOpen ? 0.5f : Random.Range(0.8f, 1.3f);
                if (PlayerReady) heard = G.Player.Angle;
            }
            float limp = Mathf.Clamp01((dying - 0.4f) / 1.2f), writhe = CoreOpen && dying == 0f ? 1f : 0f;
            Vector3 root = Spine(-0.35f), tangent = Spine(-0.5f) - Spine(0.5f);
            tangent.Normalize();
            Vector3 rest = At(BodyAngle(-1.4f), Mathf.Lerp(2.4f, 4.6f, limp), -2.7f + 1.1f * bare - 1.5f * spit + 1.5f * limp)
                + Out(heard) * (0.7f * (1f - limp)) + Fallen
                + new Vector3(Mathf.Sin(t * 2.3f), Mathf.Sin(t * 1.9f + 1f), 0f) * (0.18f + 0.45f * writhe);
            if (!posed) headAt.Set(rest);
            headAt.Tick(rest, 1.1f, 0.6f, dt);
            Vector3 at = headAt.At + new Vector3(0f, 0f, CurrentZ);
            Vector3 look = Vector3.Slerp((At(heard, 5.5f, 0f) - new Vector3(at.x, at.y, 17f)).normalized, (tangent + Vector3.back * 0.3f).normalized, limp);
            if (!posed) headLook.Set(look);
            headLook.Tick(look, 1.5f, 0.6f, dt);
            Quaternion turned = Quaternion.LookRotation(headLook.At, -tangent) * Quaternion.Euler(-10f * spit + 7f * bare, 0f, 9f * Mathf.Sin(t * 0.8f) + 6f * writhe * Mathf.Sin(t * 6f));
            head.SetPositionAndRotation(at, turned);

            // The neck runs out of the first plate and into the back of the skull, wherever those are.
            Vector3 nape = at - head.forward * 1.5f;
            float reach = Vector3.Distance(root, nape) * 0.4f;
            Lay(root, root + tangent * reach, nape - head.forward * reach, nape);
            for (int i = 0; i < NeckLinks; i++)
            {
                float f = (i + 0.6f) / (NeckLinks + 0.2f);
                neck[i].SetPositionAndRotation(Along(f), Quaternion.LookRotation(Along(Mathf.Min(1f, f + 0.12f)) - Along(f - 0.12f), Vector3.Slerp(plates[0].up, head.up, f)));
            }

            float gape = Mathf.Max(spit, writhe * (0.55f + 0.3f * Mathf.Sin(t * 7f)));
            for (int s = 0; s < 2; s++)
            {
                crown[s].Aim = CoreOpen ? 88f + 6f * Mathf.Sin(t * 5f + s) : 0f;
                jaws[s].Aim = limp > 0f ? 30f : 42f * gape + 5f * Mathf.Sin(t * 1.6f + s * 0.5f) + 10f * strain * Mathf.Sin(t * 23f + s);
                fangs[s].Aim = 26f * gape + 6f * Mathf.Sin(t * 1.6f - 0.7f + s * 0.5f);
                palps[s].Aim = 16f * Mathf.Sin(t * 4.3f + s * 2.2f);
                // The feelers go over the dark in front of it, one up as the other comes down.
                feelers[s].Bend = new Vector3(26f * Mathf.Sin(t * 0.9f + s * 2.4f) - 20f * gape, (s == 0 ? -1f : 1f) * (30f + 22f * Mathf.Sin(t * 0.7f + s)), 0f);
                feelers[s].Swim = new Vector3(5f, 3f, 0f);
            }
            lip.Aim = 36f * gape + 3f * Mathf.Sin(t * 1.6f);
        }

        /// <summary>
        /// Hip to knee to claw. Standing, the shin leans on the wall and the claw hooks in across the ring; raised, the claw is drawn back
        /// behind it. A step lifts straight off, swings while it is well clear, hangs, and stabs down.
        /// </summary>
        void PoseLeg(int j, float dt)
        {
            Leg l = legs[j];
            float up = Mathf.Clamp01(lift * 1.4f - 0.4f * (j % 4) / 3f), t = Time.time;
            if (l.Stepping)
            {
                l.StepT += dt / StepTime;
                float u = Mathf.Clamp01(l.StepT);
                l.Foot = Tunnel.Wrap(l.From + Tunnel.Delta(l.From, l.To) * Tunnel.EaseInOut((u - 0.22f) / 0.5f));
                float fall = Mathf.Clamp01((u - 0.76f) / 0.24f);
                up = Mathf.Max(up, u < 0.3f ? Tunnel.EaseOut(u / 0.3f) : 1f - fall * fall);
                if (l.StepT >= 1f)
                {
                    l.StepT = -1f;
                    l.Foot = l.To;
                    wince.Speed += 0.35f;
                    AudioHub.I.Play(Sfx.Hit, 0.14f, 0.35f);
                }
            }
            // Raised, and not about to land, its feet drift back over their places as the body turns.
            else if (!markersOn && liftTarget >= 1f) l.Foot = Tunnel.Wrap(l.Foot + Tunnel.Delta(l.Foot, Spin + l.Seat) * Mathf.Min(1f, dt * 3f));

            float side = j % 2 == 0 ? 1f : -1f, foot = l.Foot;
            float idle = up * (1f - l.Curl.At);
            foot += idle * (0.07f * Mathf.Sin(t * 2.1f + j * 1.3f) + 0.05f * side * bare);
            Vector3 way = Out(foot), across = new Vector3(-way.y, way.x, 0f), tremble = Random.insideUnitSphere * (0.05f * strain);
            float far = CurrentZ - Z;       // it is still coming down the way
            Vector3 stood = At(foot, 9.35f, 0.6f), raised = At(foot, 10.8f + 0.35f * Mathf.Sin(t * 1.7f + j), 6.2f + 0.5f * Mathf.Sin(t * 2.6f + j * 0.9f) + far);
            Vector3 ankle = Vector3.Lerp(stood, raised, up) + tremble, dir = Vector3.Slerp((-way * 3.55f + Vector3.back * 0.95f).normalized, (-way * 0.62f + Vector3.back * 0.78f).normalized, up);
            if (dying > 0f)
            {
                // Dead, a leg folds in on the belly.
                l.Curl.Tick(dying > 0.25f + j * 0.09f ? 1f : 0f, 0.7f, 0.45f, dt);
                Vector3 belly = At(BodyAngle(j), 3.4f, CurrentZ - 9f) + Fallen;
                ankle = Vector3.LerpUnclamped(ankle, belly, l.Curl.At);
                dir = Vector3.Slerp(dir, (-way + Vector3.forward * 0.8f).normalized, Mathf.Clamp01(l.Curl.At));
            }

            Transform p = plates[j];
            Vector3 hip = p.TransformPoint(0f, -0.75f, 0.6f);
            Vector3 seat = hip + (Out(BodyAngle(j)) * 0.8f + Vector3.back * 0.55f + across * (0.2f * side)).normalized * BoneLong[0];
            // The knee stands out from the line between, toward the wall and away from the other leg of the pair.
            Vector3 span = ankle - seat;
            float d = Mathf.Min(span.magnitude, Thigh + Shin - 0.02f), cut = (Thigh * Thigh - Shin * Shin + d * d) / (2f * d);
            span.Normalize();
            Vector3 bow = Vector3.ProjectOnPlane(way * 0.75f + across * (side * Mathf.Lerp(0.34f, 0.68f, up)) + (Vector3.back - way * 0.4f) * Mathf.Clamp01(l.Curl.At), span).normalized;
            Vector3 knee = seat + span * cut + bow * Mathf.Sqrt(Mathf.Max(0f, Thigh * Thigh - cut * cut));
            Vector3 above = knee + (seat - knee).normalized * (Thigh - BoneLong[1]), below = knee + (ankle - knee).normalized * (Shin - BoneLong[3]);
            Bone(l.Bone[0], hip, seat, bow);
            Bone(l.Bone[1], seat, above, bow);
            Bone(l.Bone[2], above, below, bow);
            Bone(l.Bone[3], below, ankle, bow);
            l.Bone[Bones - 1].SetPositionAndRotation(ankle, Quaternion.LookRotation(dir, Vector3.back));

            // A light gathers where it is about to come down, from before it leaves the ground.
            bool soon = State == St.Fight && (l.Stepping || markersOn || (crawling && lift <= 0.001f && Lag(l) < -Stride * 0.5f + CrawlSpeed * StepWarn));
            l.Warned = Mathf.MoveTowards(l.Warned, soon ? 1f : 0f, dt * (soon ? 3f : 7f));
            if (soon) l.Next = l.Stepping ? l.To : markersOn ? l.Foot : Landing(l);
            Mark(l.Mark, l.Next, l.Warned * 2f);
        }

        static void Bone(Transform t, Vector3 from, Vector3 to, Vector3 up) => t.SetPositionAndRotation(from, Quaternion.LookRotation(to - from, up));

        static void Mark(Transform m, float angle, float size)
        {
            bool on = size > 0.02f;
            if (m.gameObject.activeSelf != on) m.gameObject.SetActive(on);
            if (!on) return;
            m.position = Tunnel.Ring(angle) + new Vector3(0f, 0f, 0.4f);
            m.localScale = Vector3.one * (size * (1f + 0.12f * Mathf.Sin(Time.time * 17f + angle * 5f)));
        }

        /// <summary>The stings weave in front of its coils, draw back and coil to strike, and go out straight.</summary>
        void PoseSting(int i, float dt)
        {
            Sting s = stings[i];
            float t = Time.time, side = i == 0 ? 1f : -1f, limp = Mathf.Clamp01(dying / 1.2f);
            Vector3 root = Spine(Plates - 0.7f), back = (Spine(Plates - 0.5f) - Spine(Plates - 1.5f)).normalized;
            float round = BodyAngle(Plates - 1f) + side * (0.75f + 0.25f * Mathf.Sin(t * 0.9f + i * 2f));
            Vector3 rest = At(round, 3.1f + 0.5f * Mathf.Sin(t * 1.3f + i * 1.7f) + 2f * limp, CurrentZ - 3.6f - 3f * bare + 6f * limp + 0.7f * Mathf.Sin(t * 1.1f + i)) + Fallen;
            Vector3 mark = Tunnel.Ring(s.Angle) * 1.13f + new Vector3(0f, 0f, -0.8f);
            Vector3 want = Vector3.Lerp(rest, At(s.Angle, 1.6f, CurrentZ - 0.5f), s.Draw) - new Vector3(0f, 0f, CurrentZ);
            if (!posed) s.Tip.Set(want);
            s.Tip.Tick(want, 1.8f, 0.55f, dt);
            Vector3 tip = Vector3.Lerp(s.Tip.At + new Vector3(0f, 0f, CurrentZ), mark, s.Blow);
            Vector3 aim = (mark - tip).sqrMagnitude > 0.01f && s.Blow < 0.9f ? (mark - tip).normalized : (mark - root).normalized;
            Vector3 point = Vector3.Slerp(Vector3.Slerp((Out(round) * 0.5f + Vector3.back).normalized, Vector3.down, limp), aim, Mathf.Max(s.Draw, s.Blow));
            Trace(root, (back * 0.7f + Vector3.back * 0.7f).normalized, -point, tip, Mathf.Max(StingRest, Vector3.Distance(root, tip) * 1.02f));
            for (int k = 0; k < StingLinks; k++)
            {
                float f = (k + 0.5f) / (StingLinks + 0.8f);
                s.Link[k].SetPositionAndRotation(Along(f), Quaternion.LookRotation(Along(f + 0.03f) - Along(f - 0.03f), plates[Plates - 1].up));
            }
            s.Point.SetPositionAndRotation(tip, Quaternion.LookRotation(tip - Along(0.94f), plates[Plates - 1].up));
            Mark(s.Mark, s.Angle, Mathf.Max(0f, s.Draw - s.Blow) * 3f);
        }

        /// <summary>It jolts at a hit; half gone, two legs are torn from it and the ring has a wider way through.</summary>
        void Flinch(float dt)
        {
            float health = Health01;
            joltIn -= dt;
            if (health < healthWas && joltIn <= 0f)
            {
                joltIn = 0.09f;
                float blow = Mathf.Clamp((healthWas - health) * 14f, 0.14f, 1.2f);
                bones.Jolt(blow);
                wince.Speed += 5f * blow;
                headAt.Kick(new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f), 3f) * blow);
                healthWas = health;
            }
            bones.Harm = State == St.Dying ? 0f : 1f - health;
            if (halved || health > 0.5f || State != St.Fight) return;
            halved = true;
            for (int j = 4; j < 6; j++)
            {
                Leg l = legs[j];
                l.Gone = true;
                l.StepT = -1f;
                l.Mark.gameObject.SetActive(false);
                Vfx.I.Fireball(l.Bone[0].position, 1.1f, Bile);
                bones.Shed(l.Root, Out(l.Foot) * 5f + new Vector3(0f, 0f, 9f));
            }
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.6f);
            Juice.I.Shake(0.35f);
        }

        /// <summary>It loses its hold: the legs fold one after another, the head sinks, and it slides away down the gut.</summary>
        void Slacken(float dt)
        {
            if (dying == 0f)
            {
                bearing = false;
                strain = 0f;
                foreach (Sting s in stings) s.Draw = 0f;
                foreach (Leg l in legs) l.StepT = -1f;
                headAt.Kick(new Vector3(0f, 0f, -9f));
                wince.Speed += 7f;
                AudioHub.I.Play(Sfx.Roll, 1f, 0.35f);
            }
            dying += dt;
            liftTarget = 1f;
            foreach (Sting s in stings) s.Blow = Mathf.MoveTowards(s.Blow, 0f, dt * 2.2f);
            if (dying > 0.8f) foreach (Skeleton.Chain f in feelers) f.Limp = true;
            // The leviathan convulses round it.
            if (dying < 2.4f) Juice.I.Shake(0.03f + 0.05f * Mathf.Abs(Mathf.Sin(dying * 4f)));
        }

        protected override void OnPartDestroyed(Part p)
        {
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.7f);
            Effects.I.Burst(PartPos(p), Bile, 2.2f, 16);
            bones.Jolt(1f);
            wince.Speed += 6f;
            if (AnyPartLeft || CoreOpen) return;
            // Every sac burst: the head splits open (RSG-T60).
            CoreOpen = true;
            foreach (Skeleton.Hinge c in crown) c.Kick(420f);
            AudioHub.I.Play(Sfx.Warning, 0.7f, 0.8f);
            Juice.I.Shake(0.6f);
            Juice.I.Flash(Sick, 0.3f);
        }

        /// <summary>Would a ship at this angle be in a foot or a sting, or in the place where one is about to come down?</summary>
        bool Bars(float angle)
        {
            foreach (Leg l in legs)
            {
                if (l.Gone) continue;
                bool stands = lift < 0.9f && !l.Stepping;
                if (stands && Mathf.Abs(Tunnel.Delta(l.Foot, angle)) < Reach || l.Warned > 0f && Mathf.Abs(Tunnel.Delta(l.Next, angle)) < Reach) return true;
            }
            foreach (Sting s in stings) if (Mathf.Max(s.Draw, s.Blow) > 0.01f && Mathf.Abs(Tunnel.Delta(s.Angle, angle)) < Reach + 0.03f) return true;
            return false;
        }
        const float Reach = 0.2f;       // half the ship's wings and half a claw, round the ring

        /// <summary>Its feet and stings as something to steer clear of, for the autopilot. What they hit is what is drawn (Solid), so this kills nothing.</summary>
        sealed class Footfalls : Hazard
        {
            LegParasite of;
            internal static Footfalls Over(LegParasite boss)
            {
                var f = new GameObject("Footfalls").AddComponent<Footfalls>();
                f.transform.SetParent(boss.G.HazardRoot, false);
                f.of = boss;
                boss.G.AddHazard(f);
                return f;
            }
            public override void Tick(float dt, Game game) { if (of == null || of.State != St.Fight) Remove(); }
            public override bool Threatens(float angle, float within) => of != null && of.Bars(angle);
            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        }

        // ---------------------------------------------------------------- the fight

        int SacsBurst { get { int n = 0; foreach (Part p in sacs) if (!p.Alive) n++; return n; } }
        bool AnyPartLeft => SacsBurst < SacCount;
        bool AnyStepping { get { foreach (Leg l in legs) if (l.Stepping) return true; return false; } }

        /// <summary>Where it spits from; asked for once a shot, and it jerks forward with each.</summary>
        Vector3 Spit()
        {
            spit = 1f;
            heard = G.Player.Angle;
            return head.position + head.forward * 2.4f;
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.3f);
            yield return PlantLegs();
            while (true)
            {
                if (CoreOpen)
                {
                    // Head open: it stays off the ring and stabs and spits until the head dies.
                    liftTarget = 1f;
                    bearing = true;
                    crawling = false;
                    SpinSpeed = 0.35f * crawlDir;
                    yield return Stab(2, 0.6f);
                    yield return Wait(0.4f);
                    yield return AimedBurst(Spit, 5, 0.13f, 19f);
                    yield return Wait(0.4f);
                    spit = 1f;
                    yield return RingVolley(14, 60f, 14f);
                    yield return Wait(0.6f);
                    continue;
                }

                // Crawl: the gaps drift and you go with them; it spits at you now and then.
                int burst = SacsBurst;
                crawling = true;
                SpinSpeed = CrawlSpeed * crawlDir;
                float crawlFor = Mathf.Max(4f, 7f - 0.45f * burst);
                float t = 0f, spitIn = 1.8f;
                while (t < crawlFor)
                {
                    t += Time.deltaTime;
                    spitIn -= Time.deltaTime;
                    if (spitIn <= 0f && PlayerReady)
                    {
                        spitIn = Mathf.Max(1.2f, 2.6f - 0.2f * burst);
                        StartCoroutine(AimedBurst(Spit, 2 + burst / 3, 0.2f, 15f));
                    }
                    yield return null;
                }
                // Let any step in progress land before it lets go.
                crawling = false;
                while (AnyStepping) yield return null;
                SpinSpeed = 0f;

                // It strains against the wall till the whole of it shakes, then tears its feet loose and turns its belly out.
                AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
                Juice.I.Shake(0.15f);
                for (float s = 0f; s < 1.1f; s += Time.deltaTime) { strain = s / 1.1f; yield return null; }
                strain = 0f;
                liftTarget = 1f;
                bearing = true;
                wince.Speed -= 4f;
                AudioHub.I.Play(Sfx.Roll, 0.6f, 0.5f);
                yield return Wait(0.7f);

                int stabs = 2 + burst / 2;
                for (int s = 0; s < stabs; s++)
                {
                    yield return Stab(burst >= 4 && s == stabs - 1 ? 2 : 1, Mathf.Max(0.5f, 0.75f - 0.04f * burst));
                    yield return Wait(0.3f);
                }
                yield return Wait(1.2f);
                if (CoreOpen) continue;

                if (Random.value < 0.5f) crawlDir = -crawlDir;
                bearing = false;
                yield return PlantLegs();
            }
        }

        /// <summary>
        /// Bring every foot down, one group half a stride ahead of the other, with the player in the middle of a gap: the body slides
        /// round while they are up so that they land either side of the ship, never on it, and shows where first.
        /// </summary>
        IEnumerator PlantLegs()
        {
            liftTarget = 1f;
            float player = PlayerReady ? G.Player.Angle : -Mathf.PI * 0.5f, best = float.MaxValue, shift = 0f;
            for (int j = 1; j < Legs; j += 2)
            {
                float a = Planned(j, Spin), b = Planned((j + 1) % Legs, Spin);
                float d = Tunnel.Delta(a + Tunnel.Delta(a, b) * 0.5f, player);
                if (Mathf.Abs(d) < best) { best = Mathf.Abs(d); shift = d; }
            }
            float start = Spin;
            const float show = 1.15f;
            markersOn = true;
            for (float t = 0f; t < show;)
            {
                t += Time.deltaTime;
                Spin = Tunnel.Wrap(start + shift * Tunnel.EaseInOut(t / 0.8f));
                for (int j = 0; j < Legs; j++) legs[j].Foot = Tunnel.Wrap(legs[j].Foot + Tunnel.Delta(legs[j].Foot, Planned(j, Spin)) * Mathf.Clamp01(t / 0.8f));
                yield return null;
            }
            liftTarget = 0f;
            yield return Wait(0.28f);
            markersOn = false;
            wince.Speed += 4f;
            AudioHub.I.Play(Sfx.Boom, 0.5f, 0.55f);
            Juice.I.Shake(0.3f);
        }

        /// <summary>Group 0 half a stride ahead the way it will crawl, group 1 level with its place.</summary>
        float Planned(int j, float spin) => Tunnel.Wrap(spin + legs[j].Seat + (legs[j].Group == 0 ? Stride * 0.5f * crawlDir : 0f));

        /// <summary>One sting or both: it coils back while a light gathers at your angle, then strikes there and sticks a moment.</summary>
        IEnumerator Stab(int count, float warn)
        {
            stings[0].Angle = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
            stings[1].Angle = Tunnel.Wrap(stings[0].Angle + (Random.value < 0.5f ? 0.55f : -0.55f));
            AudioHub.I.Play(Sfx.Warning, 0.35f, 1.5f);
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                for (int s = 0; s < count; s++) stings[s].Draw = Tunnel.EaseOut(t / (warn * 0.7f));
                yield return null;
            }
            for (float t = 0f; t < 0.1f;)
            {
                t += Time.deltaTime;
                for (int s = 0; s < count; s++) stings[s].Blow = Mathf.Clamp01(t / 0.1f);
                yield return null;
            }
            for (int s = 0; s < count; s++)
            {
                stings[s].Draw = 0f;
                Effects.I.Sparks(Tunnel.Ring(stings[s].Angle), Sick, 5);
            }
            wince.Speed -= 3f;
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f);
            Juice.I.Shake(0.25f);
            yield return Wait(0.25f);
            for (float t = 0f; t < 0.4f;)
            {
                t += Time.deltaTime;
                for (int s = 0; s < count; s++) stings[s].Blow = 1f - Tunnel.EaseInOut(t / 0.4f);
                yield return null;
            }
        }
    }
}
