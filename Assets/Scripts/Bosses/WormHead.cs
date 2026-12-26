using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The nebula's boss (RSG-T66, rebuilt in RSG-T235): the head of the endless worm, a long armoured skull with an insect's mouth, on a
    /// body of plated rings that winds back through the fog and is never seen to end. It draws off to one side and shoots across the
    /// view, backs away to the edge of the haze, then pokes its head in near the ring at a new angle, spits, and drives its beak out like a
    /// telescope down one lane (a light gathers on the ring first, and the beak swings round to point at it). Its four compound eyes are
    /// shuttered in plate: the lids part only while the head is poked in, and only then can they be shot. Blind, it comes down the middle
    /// and its mouthparts spread: the organ at the back of the throat (the core) is what keeps it alive.
    /// The head stands where the fight puts it and the body is laid behind it, along a curve that always leaves the back of the skull, so
    /// the one is never off the other. Each eye's Part takes its angle from where the eye is, so a shot along that angle hits what you see.
    /// Its second form is what was in the skin: WormHead.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class WormHead : Boss
    {
        public override string Title => "THE ENDLESS WORM";
        public override string Subtitle => "Shoot its eyes when it pokes in";
        public override float Z => 16f;

        const int Rings = 38, Legged = 18, Samples = 120, Sleeves = 6, FeelerLinks = 11, PalpLinks = 5;
        const float HeadSize = 1.75f, RingLong = 2.2f, SleeveLong = 3.3f;
        const float HeadLight = 0.32f, NeckTurn = 48f;            // how far the head can turn on its neck
        const float LidWide = 80f;
        static readonly Vector3 Nape = new Vector3(0f, 0.05f, -1.9f), MouthAt = new Vector3(0f, -0.1f, 1.7f), BeakAt = new Vector3(0f, -0.72f, 1.35f);
        static readonly Vector3[] EyeAt = { P(-1.36f, 0.5f, 0.55f), P(1.36f, 0.5f, 0.55f), P(-0.66f, 1.13f, 0.72f), P(0.66f, 1.13f, 0.72f) };
        static readonly Vector3[] EyeFacing = { P(-0.72f, 0.2f, 0.8f), P(0.72f, 0.2f, 0.8f), P(-0.32f, 0.45f, 0.85f), P(0.32f, 0.45f, 0.85f) };
        static readonly float[] EyeSize = { 0.92f, 0.92f, 0.56f, 0.5f };

        static readonly Color Ember = new Color(1f, 0.32f, 0.08f), Ichor = new Color(0.65f, 1f, 0.3f);

        enum Mode { Intro, Across, Away, Poke, Blind, Dying }

        Skeleton bones;
        Transform head, skull, heart, lance;
        readonly Transform[] rings = new Transform[Rings], sleeves = new Transform[Sleeves], seats = new Transform[4];
        readonly float[] ringAt = new float[Rings];
        readonly Skeleton.Hinge[] legs = new Skeleton.Hinge[Legged * 2], lids = new Skeleton.Hinge[8];
        readonly Skeleton.Hinge[] jaws = new Skeleton.Hinge[2], fangs = new Skeleton.Hinge[2], maxillae = new Skeleton.Hinge[2];
        readonly Skeleton.Chain[] feelers = new Skeleton.Chain[2], palps = new Skeleton.Chain[2];
        readonly Skeleton.Beat strike = new Skeleton.Beat(0.24f, 0.11f, 0.24f, 0.45f);
        Skeleton.Hinge labrum, labium;
        readonly Part[] eyes = new Part[4];
        Transform laneMark;
        Material flesh, shell, dark, horn, claw;

        // The curve the body lies on, from the nape back.
        readonly Vector3[] pts = new Vector3[Samples + 1];
        readonly float[] len = new float[Samples + 1];
        readonly Skeleton.Spring3[] knots = new Skeleton.Spring3[3];
        readonly Vector3[] knot = new Vector3[3];

        Mode mode = Mode.Intro;
        Skeleton.Spring3 headAt;
        Quaternion gaze = Quaternion.identity;
        Vector3 headTarget, headWas;
        float headAngle = -Mathf.PI * 0.5f, side = 1f, stabLane, aim, spit, gape, healthWas = 1f, dieT;
        bool laneShown, eyesOpen, posed;

        // ---------------------------------------------------------------- the body

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 L(float along, float outward) => new Vector2(along, outward);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Mesh Rod(string key, int sides, float start, float end, params Vector3[] path) => Foundry.Rod("endless " + key, sides, start, end, path);

        static Transform Node(Transform on, string name, Vector3 at, Vector3 degrees = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(degrees);
            return t;
        }

        /// <summary>A plate bent round the body from angle a to b (degrees from the top), flaring at its hind edge to lap over the next.</summary>
        static Mesh Lap(string key, float a, float b, float wide, float tall, float front, float back, float flare, float thick)
            => Foundry.Sheet("endless " + key, 12, 6, (u, v) =>
            {
                float at = Mathf.Lerp(a, b, u) * Mathf.Deg2Rad, r = 1f + flare * v * v + 0.03f * v;
                // The hind edge runs out to a point in the middle.
                return P(Mathf.Sin(at) * wide * r, Mathf.Cos(at) * tall * r, Mathf.Lerp(front, back - 0.45f * Mathf.Sin(u * Mathf.PI), v));
            }, (u, v) => thick * (0.6f + 0.8f * v));

        protected override void Build()
        {
            Paint();

            float along = 1.1f;
            for (int i = 0; i < Rings; i++)
            {
                float girth = Mathf.Lerp(1.55f, 2.6f, Tunnel.EaseInOut(i / 13f)) * (1f + 0.06f * Mathf.Sin(i * 2.3f));
                if (i < 2) Coat(i == 0 ? HeadLight : 0.05f);
                BuildRing(i, girth);
                ringAt[i] = along + RingLong * girth * 0.5f;
                along += RingLong * girth;
            }
            Coat(HeadLight);
            BuildHead();
            BuildLance();
            BuildMoult();

            laneMark = MeshKit.Make("Lane", Look.HaloCard, Look.Halo(Look.Danger, 1.5f), transform).transform;
            laneMark.gameObject.SetActive(false);
            SpinSpeed = 0f;
        }

        void Paint()
        {
            bones = new Skeleton(transform);
            // Ridged like growth lines and pitted, never tiled: hide only as fine grain on what is soft.
            horn = Skins.Of(Surface.Sand, new Color(0.42f, 0.36f, 0.33f), 0.8f, 0.04f);
            claw = Skins.Of(Surface.Rock, new Color(0.58f, 0.5f, 0.4f), 3f, 0.05f);
            flesh = Skins.Of(Surface.Hide, new Color(0.38f, 0.13f, 0.18f), 0.8f, 0.07f);
        }

        /// <summary>The armour's two coats, with this much light of their own: the head and its collar have more, to stand out of the dark.</summary>
        void Coat(float light)
        {
            shell = Skins.Of(Surface.Sand, new Color(0.31f, 0.25f, 0.37f), 1.5f, light);
            dark = Skins.Of(Surface.Rock, new Color(0.17f, 0.13f, 0.21f), 5f, light);
        }

        /// <summary>
        /// One ring, +z toward the head and +y its back: pleated flesh between a lapped back plate, two flank plates and a belly plate, a
        /// keel, breathing holes and spines. There are three kinds, so that the outline is never even; the first is the collar.
        /// </summary>
        void BuildRing(int i, float girth)
        {
            Transform p = rings[i] = NewNode("Ring" + i);
            p.localScale = Vector3.one * girth;
            int kind = i == 0 ? 0 : 1 + (i * 5 + i / 4) % 3;
            Transform same = null;
            for (int k = 1; k < i && same == null; k++) if (1 + (k * 5 + k / 4) % 3 == kind) same = rings[k].Find("Body");
            if (i > 0 && same != null) Object.Instantiate(same, p).name = "Body";
            else if (i == 0) BuildCollar(Node(p, "Body", Vector3.zero));
            else BuildPlates(Node(p, "Body", Vector3.zero), kind);
            if (i == 0 || i > Legged) return;

            // Hooks down both flanks, which row it along the way a millipede's feet do.
            for (int s = 0; s < 2; s++)
            {
                float d = s == 0 ? -1f : 1f;
                Transform leg = Node(p, "Leg", P(d * 1.12f, -0.42f, 0.1f));
                Bit(leg, "Coxa", Foundry.Lathe("endless coxa", 9, L(-0.22f, 0.1f), L(-0.15f, 0.28f), L(0.12f, 0.31f), L(0.34f, 0.2f)), dark, Vector3.zero, P(0f, d * 90f, 0f));
                Bit(leg, "Thigh", Rod("thigh" + s, 7, 0.21f, 0.13f, Vector3.zero, P(d * 0.45f, 0.12f, 0.05f), P(d * 0.85f, -0.05f, 0f)), shell);
                Bit(leg, "Shin", Rod("shin" + s, 6, 0.17f, 0f, P(d * 0.8f, 0f, 0f), P(d * 1.12f, -0.4f, -0.08f), P(d * 1.05f, -0.95f, -0.3f)), claw);
                Kitbash.Join(leg);
                legs[(i - 1) * 2 + s] = bones.Bend(leg, P(0f, d, d * 0.5f), -48f, 48f, 3f, 0.45f);
            }
        }

        /// <summary>
        /// The same creature for the dives before the fight (RSG-T255): Head, three rings with their legs (Ring1 to Ring3), and Pod, a ring
        /// whose back is in two halves, Left and Right, hinged at the flanks over what it hides. Made once and kept out of sight, to be copied.
        /// </summary>
        internal static Transform Likeness()
        {
            if (likeness != null) return likeness;
            var go = new GameObject("Worm Likeness");
            go.SetActive(false);
            Object.DontDestroyOnLoad(go);
            var w = go.AddComponent<WormHead>();
            w.Paint();
            w.Coat(0.12f);
            for (int i = 1; i <= 3; i++) w.BuildRing(i, 1f);
            Transform pod = w.NewNode("Pod");
            w.BuildPlates(Node(pod, "Body", Vector3.zero), 0);
            for (int s = -1; s <= 1; s += 2)
            {
                Transform half = Node(pod, s < 0 ? "Left" : "Right", P(s * 1.12f, 0.62f, 0f));
                Bit(half, "Plate", Lap("half back" + s, s < 0 ? -62f : 0f, s < 0 ? 0f : 62f, 1.27f, 1.13f, 1.15f, -1.4f, 0.2f, 0.11f), w.shell, P(-s * 1.12f, -0.62f, 0f));
                Bit(half, "Rib", Rod("half rib" + s, 6, 0.1f, 0.05f, P(-s * 0.2f, 0.18f, 0.9f), P(-s * 0.62f, 0.5f, 0f), P(-s * 1f, 0.78f, -1.3f)), w.horn);
                Kitbash.Join(half);
            }
            w.Coat(HeadLight);
            w.BuildHead();
            w.enabled = false;
            return likeness = go.transform;
        }
        static Transform likeness;

        void BuildPlates(Transform b, int kind)
        {
            Bit(b, "Flesh", Foundry.Lathe("endless flesh", 16, L(-1.5f, 0.7f), L(-1.2f, 0.95f), L(-1f, 0.86f), L(-0.75f, 1f), L(-0.2f, 1.03f), L(0.4f, 1.02f), L(0.7f, 0.92f), L(0.9f, 0.99f), L(1.15f, 0.85f), L(1.5f, 0.68f)), flesh).localScale = P(1.12f, 0.96f, 1f);
            Material back = kind == 2 ? dark : shell, flank = kind == 2 ? shell : dark;
            if (kind > 0) Bit(b, "Back", Lap("back", -58f, 58f, 1.24f, 1.1f, 1.15f, -1.4f, 0.2f, 0.09f), back);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(b, "Flank", Lap("flank" + s, s * 50f, s * 112f, 1.18f, 1.04f, 1.05f, -1.15f, 0.16f, 0.08f), flank);
                Bit(b, "Flank rib", Rod("flank rib" + s, 6, 0.1f, 0.05f, P(s * 1.02f, 0.72f, 0.75f), P(s * 1.3f, 0.3f, 0.1f), P(s * 1.42f, -0.15f, -0.7f)), horn);
                if (kind > 0) Kitbash.Of("MeteorMantis_Shell").Fill(0.62f, 0.2f, 1.5f).Coat(back).Put(b, P(s * 0.82f, 0.86f, -0.25f), P(-7f, 180f, -s * 42f));
                // A breathing hole in the soft place under the flank plate.
                Bit(b, "Spiracle", Foundry.Lathe("endless spiracle", 9, L(-0.05f, 0.2f), L(0.09f, 0.17f), L(0.1f, 0.11f), L(-0.03f, 0.07f)), horn, P(s * 1.16f, -0.14f, 0.55f), P(0f, s * 90f, 0f));
            }
            Bit(b, "Belly", Lap("belly", 130f, 230f, 1.12f, 1f, 1f, -1.1f, 0.12f, 0.08f), dark);
            if (kind > 0) Kitbash.Of("CraizanStar_Armor2").Fill(0.9f, 0.26f, 1.9f).Coat(flank).Put(b, P(0f, 1.13f, -0.1f), P(-8f, 180f, 0f));
            Mesh spine = Rod("spine", 6, 0.15f, 0f, P(0f, -0.1f, 0.25f), P(0f, 0.3f, -0.1f), P(0f, 0.5f, -0.75f)), tall = Rod("tall spine", 7, 0.22f, 0f, P(0f, -0.1f, 0.4f), P(0f, 0.55f, 0f), P(0f, 1f, -0.7f), P(0f, 1.1f, -1.6f));
            if (kind == 1)
            {
                Bit(b, "Spine", tall, horn, P(0f, 1.2f, -0.2f));
                for (int s = -1; s <= 1; s += 2) Bit(b, "Spur", spine, horn, P(s * 1.3f, 0.25f, -0.5f), P(0f, 0f, -s * 80f));
            }
            else if (kind == 2)
                for (int s = -1; s <= 1; s += 2) Bit(b, "Spine", spine, horn, P(s * 0.55f, 1.13f, -0.55f), P(0f, 0f, -s * 26f));
            else if (kind == 3)
            {
                Bit(b, "Spine", spine, horn, P(0f, 1.24f, -0.6f));
                for (int s = -1; s <= 1; s += 2) Bit(b, "Spur", tall, horn, P(s * 1.25f, 0.35f, -0.3f), P(0f, 0f, -s * 72f)).localScale = Vector3.one * 0.72f;
            }
            Kitbash.Join(b);
        }

        /// <summary>The first ring is a shield over the neck, wider than the head, its horns swept back; one of them has been broken off.</summary>
        void BuildCollar(Transform b)
        {
            Bit(b, "Flesh", Foundry.Lathe("endless neck", 16, L(-1.6f, 0.75f), L(-1.1f, 0.95f), L(-0.7f, 0.86f), L(-0.3f, 0.95f), L(0.1f, 0.84f), L(0.5f, 0.9f), L(0.9f, 0.78f), L(1.4f, 0.8f)), flesh).localScale = P(1.1f, 0.95f, 1f);
            Bit(b, "Shield", Foundry.Sheet("endless shield", 18, 8, (u, v) =>
            {
                float at = Mathf.Lerp(-98f, 98f, u) * Mathf.Deg2Rad, r = 1.18f + 0.55f * v * v;
                float scallop = 0.16f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f));
                return P(Mathf.Sin(at) * 1.22f * r, Mathf.Cos(at) * 1.02f * r, Mathf.Lerp(1.1f, -1.5f - 0.7f * Mathf.Cos(at) - scallop, v));
            }, (u, v) => 0.08f + 0.1f * v), shell);
            Bit(b, "Keel", Rod("shield keel", 7, 0.13f, 0.24f, P(0f, 1.24f, 1f), P(0f, 1.45f, -0.3f), P(0f, 1.8f, -1.9f)), horn);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(b, "Rib", Rod("shield rib" + s, 6, 0.1f, 0.17f, P(s * 0.82f, 0.98f, 0.95f), P(s * 1f, 1.12f, -0.2f), P(s * 1.32f, 1.28f, -1.7f)), horn);
                Kitbash.Of("CraizanStar_Armor1").Fill(1f, 0.24f, 1.7f).Coat(dark).Put(b, P(s * 1.36f, 0.62f, -0.35f), P(-12f, 180f, -s * 58f));
                Bit(b, "Boss", Foundry.Lathe("endless horn boss", 9, L(-0.3f, 0.5f), L(0.1f, 0.42f), L(0.3f, 0.3f)), dark, P(s * 1.6f, 0.15f, -0.7f), P(0f, s * 120f, 0f));
                Bit(b, "Horn", s < 0 ? Rod("shield horn", 8, 0.36f, 0f, P(-1.45f, 0.15f, -0.6f), P(-2.2f, 0.35f, -0.9f), P(-2.9f, 0.8f, -1.8f), P(-3.1f, 1.3f, -3f))
                    : Rod("shield stump", 8, 0.36f, 0.19f, P(1.45f, 0.15f, -0.6f), P(2.1f, 0.32f, -0.85f), P(2.4f, 0.5f, -1.15f)), horn);
                if (s > 0) Bit(b, "Splinter", Rod("shield splinter", 4, 0.13f, 0f, P(2.36f, 0.5f, -1.1f), P(2.62f, 0.7f, -1.4f)), claw);
            }
            Kitbash.Join(b);
        }

        /// <summary>
        /// The head, its nose along +z: a long skull, open at the front round a throat, armoured above, a crest and two horns laid back
        /// along the neck. Everything it eats with is hinged on the rim of that opening.
        /// </summary>
        void BuildHead()
        {
            head = NewNode("Head");
            head.localScale = Vector3.one * HeadSize;
            skull = Node(head, "Skull", Vector3.zero);
            Bit(skull, "Case", Foundry.Lathe("endless skull", 18, L(-2.3f, 0.7f), L(-1.9f, 0.88f), L(-1.2f, 1.14f), L(-0.4f, 1.34f), L(0.4f, 1.36f), L(1f, 1.18f), L(1.4f, 1.06f), L(1.55f, 0.98f), L(1.45f, 0.86f), L(1.1f, 0.84f)), dark).localScale = P(1.12f, 0.92f, 1f);
            Bit(skull, "Brow", Foundry.Sheet("endless brow", 14, 8, (u, v) =>
            {
                // A roof over the eyes that runs back to a point behind the neck.
                float at = Mathf.Lerp(-64f, 64f, u) * Mathf.Deg2Rad, r = 1.44f - 0.36f * v * v + 0.06f * Mathf.Cos(at * 6f);
                return P(Mathf.Sin(at) * 1.16f * r, Mathf.Cos(at) * 0.96f * r + 0.5f * v * v, Mathf.Lerp(0.72f + 0.4f * Mathf.Cos(at * 1.4f), -1.5f - 1.7f * Mathf.Cos(at), v));
            }, (u, v) => 0.12f), shell);
            for (int k = 0; k < 4; k++) Kitbash.Of("MeteorMantis_Shell").Fill(1.05f - k * 0.13f, 0.3f, 1.05f).Coat(k % 2 == 0 ? dark : shell).Put(skull, P(0f, 1.4f + k * 0.07f, 0.55f - k * 0.82f), P(-10f, 180f, 0f));
            Bit(skull, "Snout", Rod("snout", 7, 0.26f, 0.13f, P(0f, 1.36f, 0.6f), P(0f, 1.22f, 1.15f), P(0f, 0.92f, 1.6f)), horn);
            for (int s = -1; s <= 1; s += 2)
            {
                Kitbash.Of("SpaceSphinx_ShieldPlate").Fill(1.05f, 0.26f, 1.9f).Coat(shell).Put(skull, P(s * 1.34f, -0.42f, -0.35f), P(0f, s * 8f, -s * 104f));
                Kitbash.Of("CraizanStar_Armor2").Fill(0.8f, 0.24f, 1.5f).Coat(dark).Put(skull, P(s * 1.02f, -0.98f, -0.3f), P(0f, 0f, -s * 142f));
                Bit(skull, "Horn", Rod("head horn" + s, 8, 0.27f, 0f, P(s * 0.85f, 1.0f, -0.7f), P(s * 1.35f, 1.4f, -1.5f), P(s * 1.7f, 1.55f, -2.7f), P(s * 1.65f, 2f, s < 0 ? -4.1f : -3.7f)), horn);
                Bit(skull, "Cheek", Rod("cheek" + s, 7, 0.2f, 0.24f, P(s * 1.3f, 0.05f, 0.35f), P(s * 1.38f, -0.2f, 0.85f), P(s * 1.12f, -0.38f, 1.3f)), horn);
                for (int k = 0; k < 3; k++) Bit(skull, "Barb", Rod("cheek barb", 5, 0.09f, 0f, Vector3.zero, P(0f, 0.18f, -0.2f), P(0f, 0.24f, -0.6f)), horn, P(s * (1.5f - 0.04f * k), -0.1f - 0.28f * k, -0.1f - 0.35f * k), P(0f, 0f, -s * (84f + 14f * k)));
            }
            for (int i = 0; i < 4; i++) BuildEye(i);
            Kitbash.Join(skull);

            Transform throat = Node(head, "Throat", P(0f, 0f, 1.25f), P(0f, 180f, 0f));
            throat.localScale = P(1f, 0.88f, 0.75f);
            // Dim ichor in the veins and outer lobes, dark folds standing between them, and light only at the bottom, about the heart.
            heart = Flesh.Organ("endless", throat, 0.86f, Color.Lerp(Color.black, Ichor, 0.22f), flesh);
            Material fold = Skins.Of(Surface.Hide, new Color(0.17f, 0.05f, 0.08f), 0.6f, 0.05f);
            for (int k = 0; k < 9; k++)
                Bit(throat, "Fold", Rod("throat fold", 6, 0.13f, 0.09f, P(0f, 0.8f, -0.1f), P(0.05f, 0.58f, 0.5f), P(-0.06f, 0.43f, 1.2f), P(0.02f, 0.33f, 1.9f), P(0f, 0.2f, 2.6f)), fold, Vector3.zero, P(0f, 0f, k * 40f + 7f * Mathf.Sin(k * 1.9f)));
            Mesh bud = Foundry.Lathe("endless bud", 8, L(-0.12f, 0.01f), L(-0.08f, 0.05f), L(0f, 0.075f), L(0.12f, 0.02f));
            for (int k = 0; k < 5; k++) Bit(heart, "Bud", bud, Look.Glow(Color.Lerp(Color.black, Ichor, 0.5f), 0.9f), Forge.Polar(k * Tunnel.TwoPi / 5f + 0.3f, 0.12f, -0.1f));
            Core = new Part { Name = "Mouth", T = heart, Hp = 120, Max = 120, Color = Ichor, Size = 2.4f };
            for (int s = 0; s < 2; s++) { BuildJaw(s); BuildFeeler(s); }
            BuildLips();
        }

        /// <summary>
        /// A compound eye sunk in a ring of plate: a black globe set with dark lenses, a coal burning between them, and two lids hinged
        /// through its middle that shut over it like a visor.
        /// </summary>
        void BuildEye(int i)
        {
            Transform seat = seats[i] = Node(head, "Eye Seat" + i, EyeAt[i]);
            seat.localRotation = Quaternion.LookRotation(EyeFacing[i], Vector3.up);
            seat.localScale = Vector3.one * EyeSize[i];
            Transform rim = Node(skull, "Socket", EyeAt[i]);
            rim.localRotation = seat.localRotation;
            rim.localScale = seat.localScale;
            Bit(rim, "Ring", Foundry.Lathe("endless socket", 14, L(-0.6f, 0.78f), L(-0.1f, 0.94f), L(0.12f, 0.9f), L(0.1f, 0.78f), L(-0.4f, 0.72f)), shell);
            for (int k = 0; k < 5; k++) Bit(rim, "Lash", Rod("lash", 5, 0.09f, 0f, P(0f, 0.82f, -0.1f), P(0f, 1.04f, 0.02f), P(0f, 1.2f, -0.18f)), horn, Vector3.zero, P(0f, 0f, (k - 2) * 27f + (i % 2 == 0 ? 18f : -18f)));

            for (int d = 0; d < 2; d++)
            {
                float up = d == 0 ? 1f : -1f;
                Transform lid = Node(seat, "Lid", Vector3.zero);
                Bit(lid, "Plate", Foundry.Sheet("endless lid" + d, 12, 6, (u, v) =>
                {
                    float az = Mathf.Lerp(-92f, 92f, u) * Mathf.Deg2Rad, el = Mathf.Lerp(-3f, 88f, v) * Mathf.Deg2Rad;
                    return P(Mathf.Sin(az) * Mathf.Cos(el), up * Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el)) * 0.72f;
                }, (u, v) => 0.05f), d == 0 ? shell : dark);
                Bit(lid, "Edge", Rod("lid edge", 5, 0.055f, 0.055f, P(-0.75f, 0f, 0f), P(-0.53f, 0f, 0.55f), P(0f, 0f, 0.78f), P(0.53f, 0f, 0.55f), P(0.75f, 0f, 0f)), horn, P(0f, up * 0.03f, 0f));
                Kitbash.Join(lid);
                lids[i * 2 + d] = bones.Bend(lid, P(-up, 0f, 0f), -2f, LidWide + 6f, 4f, 0.5f);
            }

            Transform n = NewNode("Eye" + i);
            n.localScale = Vector3.one * (HeadSize * EyeSize[i]);
            Bit(n, "Globe", MeshKit.Ico(0.56f, 1), Look.Lit(new Color(0.05f, 0.02f, 0.03f), 0f));
            var lenses = new (Mesh, Matrix4x4)[26];
            var coals = new (Mesh, Matrix4x4)[9];
            Mesh lens = Foundry.Lathe("endless lens", 6, L(0f, 0.105f), L(0.05f, 0.085f), L(0.08f, 0.001f));
            for (int k = 0; k < lenses.Length; k++) lenses[k] = (lens, OnGlobe(k, lenses.Length, 0.55f));
            for (int k = 0; k < coals.Length; k++) coals[k] = (lens, OnGlobe(k, lenses.Length, 0.585f) * Matrix4x4.Scale(P(0.62f, 0.62f, 1f)));
            Bit(n, "Lenses", Foundry.Merge("endless lenses", lenses), Look.Glow(Color.Lerp(Ember, Color.black, 0.55f), 0.8f));
            Bit(n, "Coals", Foundry.Merge("endless coals", coals), Look.Glow(Ember, 2f));
            eyes[i] = AddPart(i < 2 ? "Eye" : "Ocellus", n, 0f, 0.15f, i < 2 ? 24 : 14, Ember, i < 2 ? 1.4f : 0.9f);
            eyes[i].Targetable = false;
            eyes[i].Form = 1;
        }

        /// <summary>The kth of n places spread evenly over the front of a globe, from its middle out.</summary>
        static Matrix4x4 OnGlobe(int k, int n, float r)
        {
            float z = 1f - k / (float)n * 0.85f, a = k * 2.39996f, w = Mathf.Sqrt(1f - z * z);
            Vector3 way = P(Mathf.Cos(a) * w, Mathf.Sin(a) * w, z);
            return Matrix4x4.TRS(way * r, Quaternion.LookRotation(way, Vector3.up), Vector3.one);
        }

        /// <summary>One side of the mouth: a mandible in two joints, the skin that joins it to the cheek, a toothed maxilla under it and a palp.</summary>
        void BuildJaw(int s)
        {
            float d = s == 0 ? -1f : 1f;
            Transform jaw = Node(head, "Mandible", P(d * 1.08f, -0.2f, 1.2f));
            Kitbash.Of("MeteorMantis_Joint").Fill(0.62f, 0.72f, 0.62f).Coat(dark).Put(jaw);
            Bit(jaw, "Arm", Rod("jaw arm" + s, 8, 0.36f, 0.27f, P(0f, 0f, -0.15f), P(d * 0.42f, 0.03f, 0.4f), P(d * 0.42f, 0f, 1.15f)), shell).localScale = P(1f, 1.25f, 1f);
            Kitbash.Of("CraizanStar_Armor2").Fill(0.5f, 0.2f, 1.15f).Coat(dark).Put(jaw, P(d * 0.72f, 0.05f, 0.55f), P(0f, d * 6f, -d * 86f));
            Bit(jaw, "Tendon", Rod("jaw tendon" + s, 6, 0.09f, 0.06f, P(-d * 0.12f, 0.24f, -0.2f), P(d * 0.12f, 0.3f, 0.4f), P(d * 0.26f, 0.16f, 0.95f)), flesh);

            Transform fang = Node(jaw, "Fang", P(d * 0.42f, 0f, 1.1f));
            float far = s == 0 ? 1.12f : 0.96f;        // the left one laps over the right
            Bit(fang, "Knuckle", Foundry.Lathe("endless knuckle", 9, L(-0.36f, 0.16f), L(-0.26f, 0.3f), L(0.26f, 0.3f), L(0.36f, 0.16f)), dark, Vector3.zero, P(90f, 0f, 0f));
            Bit(fang, "Blade", Rod("fang blade" + s, 8, 0.27f, 0f, P(0f, 0f, 0f), P(d * 0.08f, 0f, 0.55f), P(-d * 0.22f, -0.02f, 1.1f * far), P(-d * 0.85f, -0.06f, 1.5f * far), P(-d * 1.45f * far, -0.12f, 1.52f * far)), claw).localScale = P(1f, 1.5f, 1f);
            Bit(fang, "Back", Rod("fang back" + s, 6, 0.17f, 0.04f, P(d * 0.14f, 0.02f, 0f), P(d * 0.26f, 0.04f, 0.55f), P(-d * 0.02f, 0.03f, 1.16f * far), P(-d * 0.6f, 0f, 1.56f * far)), dark).localScale = P(1f, 1.9f, 1f);
            for (int k = 0; k < 4; k++)
            {
                if (s == 1 && k == 2) continue;     // one it has lost
                Bit(fang, "Tooth", Rod("fang tooth" + s, 5, 0.1f, 0f, Vector3.zero, P(-d * 0.16f, 0f, 0.02f), P(-d * 0.36f, 0f, -0.1f)), claw, P(-d * (0.02f + 0.13f * k * k * 0.5f), 0f, 0.4f + 0.3f * k), P(0f, d * k * 12f, 0f)).localScale = Vector3.one * (1f + 0.25f * (k % 2));
            }
            Kitbash.Join(fang);
            Kitbash.Join(jaw, fang);
            jaws[s] = bones.Bend(jaw, P(0f, d, 0f), -8f, 62f, 3f, 0.5f);
            fangs[s] = bones.Bend(fang, P(0f, d, 0f), -26f, 40f, 3.6f, 0.45f);
            Membrane.Stretch(head, skull, jaw, flesh, 0.25f, P(d * 0.92f, 0.32f, 1.36f), P(d * 1.22f, 0.24f, 1.16f), P(d * 1.36f, 0f, 1.05f), P(d * 1.34f, -0.3f, 1.02f), P(d * 1.12f, -0.56f, 1.14f), P(d * 0.86f, -0.66f, 1.32f));

            Transform maxilla = Node(head, "Maxilla", P(d * 0.7f, -0.62f, 1.3f), P(6f, 0f, 0f));
            Bit(maxilla, "Arm", Rod("maxilla" + s, 7, 0.2f, 0.12f, P(0f, 0f, -0.15f), P(d * 0.2f, -0.12f, 0.35f), P(d * 0.02f, -0.06f, 0.85f)), dark);
            Bit(maxilla, "Hook", Rod("maxilla hook" + s, 6, 0.13f, 0f, P(d * 0.03f, -0.06f, 0.8f), P(-d * 0.16f, 0f, 1.15f), P(-d * 0.46f, 0.08f, 1.25f)), claw);
            for (int k = 0; k < 4; k++) Bit(maxilla, "Comb", MeshKit.Pyramid(4, 0.045f, 0.24f), claw, P(d * (0.08f - 0.02f * k), 0.02f, 0.38f + 0.13f * k), P(0f, 0f, d * 74f));
            Kitbash.Join(maxilla);
            maxillae[s] = bones.Bend(maxilla, P(0.35f, d, 0f), -20f, 52f, 3.4f, 0.45f);

            palps[s] = Feel("Palp" + s, P(d * 0.98f, -0.8f, 0.95f), P(48f, d * 24f, 0f), PalpLinks, 0.36f, 0.12f, P(-13f, 0f, 0f), 2.4f);
            palps[s].Swim = P(7f, 4f, 0f); palps[s].Beats = 0.7f; palps[s].Waves = 0.4f;
        }

        /// <summary>A jointed feeler: links that taper from a collared root, each with a barb.</summary>
        Skeleton.Chain Feel(string name, Vector3 at, Vector3 way, int count, float link, float thick, Vector3 curl, float hz)
        {
            var links = new Transform[count];
            Transform on = head;
            for (int k = 0; k < count; k++)
            {
                Transform l = links[k] = Node(on, k == 0 ? name : "Link", k == 0 ? at : P(0f, 0f, link), k == 0 ? way : curl);
                float w = Mathf.Lerp(1f, 0.3f, k / (count - 1f));
                Bit(l, "Bead", Foundry.Lathe("endless feeler" + link, 7, L(-0.04f, thick * 0.55f), L(link * 0.18f, thick), L(link * 0.7f, thick * 0.72f), L(link * 0.92f, thick * 0.98f), L(link * 1.05f, thick * 0.6f)), k % 3 == 2 ? horn : dark).localScale = P(w, w, 1f);
                Bit(l, "Barb", Rod("feeler barb", 4, 0.045f, 0f, Vector3.zero, P(0f, 0.12f, 0.06f), P(0f, 0.2f, 0.22f)), horn, P(0f, thick * w * 0.7f, link * 0.8f)).localScale = Vector3.one * (0.7f + w);
                Kitbash.Join(l);
                on = l;
            }
            return bones.String(links, hz, 0.8f, 0.08f);
        }

        void BuildFeeler(int s)
        {
            float d = s == 0 ? -1f : 1f;
            Bit(head, "Feeler socket", Foundry.Lathe("endless feeler socket", 9, L(-0.2f, 0.3f), L(0.12f, 0.27f), L(0.16f, 0.17f)), horn, P(d * 0.98f, 0.93f, 0.95f), P(-34f, d * 42f, 0f));
            feelers[s] = Feel("Feeler" + s, P(d * 0.98f, 0.93f, 1f), P(-34f, d * 42f, 0f), FeelerLinks, 0.55f, 0.13f, P(-7f, d * 5f, 0f), 2.4f);
            feelers[s].Swim = P(3f, 3f, 0f); feelers[s].Beats = 0.35f; feelers[s].Waves = 0.5f;
        }

        /// <summary>The upper lip, a hinged plate, and the lower, a trough the beak lies in; skin joins each to the rim of the mouth.</summary>
        void BuildLips()
        {
            Transform up = Node(head, "Labrum", P(0f, 0.78f, 1.35f));
            Bit(up, "Plate", Foundry.Sheet("endless labrum", 9, 6, (u, v) => P((u - 0.5f) * (1.3f - 0.55f * v), -0.72f * v * v - 0.1f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f), 0.12f + 0.78f * Mathf.Sin(v * 1.5f)), (u, v) => 0.12f), shell);
            Bit(up, "Ridge", Rod("labrum ridge", 6, 0.14f, 0.06f, P(0f, 0.1f, 0f), P(0f, 0.04f, 0.6f), P(0f, -0.6f, 0.98f)), horn);
            Bit(up, "Hinge", Foundry.Lathe("endless lip hinge", 8, L(-0.62f, 0.08f), L(-0.55f, 0.17f), L(0.55f, 0.17f), L(0.62f, 0.08f)), dark, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(up);
            labrum = bones.Bend(up, Vector3.left, -6f, 74f, 2.8f, 0.5f);

            Transform low = Node(head, "Labium", P(0f, -0.86f, 1.2f));
            Bit(low, "Trough", Foundry.Sheet("endless labium", 9, 6, (u, v) => P((u - 0.5f) * (1.2f - 0.5f * v), 0.42f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f) + 0.2f * v - 0.12f, -0.05f + 1.25f * v), (u, v) => 0.1f), dark);
            for (int s = -1; s <= 1; s += 2) Bit(low, "Rail", Rod("labium rail" + s, 6, 0.1f, 0.03f, P(s * 0.6f, 0.3f, -0.05f), P(s * 0.5f, 0.42f, 0.6f), P(s * 0.34f, 0.5f, 1.3f)), horn);
            Bit(low, "Hinge", Foundry.Lathe("endless lip hinge", 8, L(-0.62f, 0.08f), L(-0.55f, 0.17f), L(0.55f, 0.17f), L(0.62f, 0.08f)), shell, Vector3.zero, P(0f, 90f, 0f));
            Kitbash.Join(low);
            labium = bones.Bend(low, Vector3.right, -4f, 58f, 2.6f, 0.5f);
            Membrane.Stretch(head, skull, low, flesh, 0.2f, P(-0.78f, -0.62f, 1.32f), P(-0.5f, -0.78f, 1.36f), P(0f, -0.88f, 1.36f), P(0.5f, -0.78f, 1.36f), P(0.78f, -0.62f, 1.32f));
        }

        /// <summary>The beak: six sleeves of horn that lie one in the next, the last a barbed needle. It is posed in metres, whatever size the head is.</summary>
        void BuildLance()
        {
            lance = NewNode("Beak");
            Bit(lance, "Root", Foundry.Lathe("endless beak root", 10, L(-0.6f, 0.2f), L(-0.45f, 0.52f), L(0.1f, 0.58f), L(0.35f, 0.44f)), flesh);
            for (int i = 0; i < Sleeves; i++)
            {
                Transform n = sleeves[i] = Node(lance, "Sleeve", Vector3.zero);
                float r = 0.42f - 0.055f * i;
                if (i < Sleeves - 1)
                {
                    Bit(n, "Tube", Foundry.Lathe("endless sleeve" + i, 9, L(0f, r * 0.85f), L(SleeveLong * 0.9f, r * 0.78f), L(SleeveLong * 0.93f, r), L(SleeveLong, r * 0.94f), L(SleeveLong, r * 0.6f)), i % 2 == 0 ? shell : horn);
                    for (int s = -1; s <= 1; s += 2) Bit(n, "Stylet", Rod("sleeve rail" + i + s, 5, r * 0.22f, r * 0.2f, P(s * r * 0.8f, 0f, 0.1f), P(s * r * 0.86f, 0f, 1.5f), P(s * r * 0.8f, 0f, SleeveLong * 0.92f)), dark);
                }
                else
                {
                    Bit(n, "Needle", Rod("needle", 7, 0.15f, 0f, P(0f, 0f, 0f), P(0f, 0f, SleeveLong * 0.6f), P(0f, 0f, SleeveLong)), claw);
                    for (int k = 0; k < 6; k++) Bit(n, "Barb", Rod("needle barb", 4, 0.05f, 0f, Vector3.zero, P(0f, 0.16f, -0.12f), P(0f, 0.24f, -0.42f)), claw, P(0f, 0f, SleeveLong * (0.5f + 0.07f * k)), P(0f, 0f, k * 137f)).localScale = Vector3.one * (1f - 0.1f * k);
                }
                Kitbash.Join(n);
            }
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

        /// <summary>Take the head from where it is to a place, easing.</summary>
        IEnumerator Go(Vector3 to, float seconds)
        {
            Vector3 from = headTarget;
            for (float t = 0f; t < seconds;)
            {
                t += Time.deltaTime;
                headTarget = Vector3.Lerp(from, to, Tunnel.EaseInOut(t / seconds));
                yield return null;
            }
        }

        /// <summary>It coils off to one side, then shoots across the view at mid-depth, its head never out of sight, spitting as it goes.</summary>
        IEnumerator Across()
        {
            side = Random.value < 0.5f ? -1f : 1f;
            float y = Random.Range(-6f, 6f);
            mode = Mode.Across;
            yield return Go(P(-side * 23f, y, 34f), 0.9f);
            Vector3 from = headTarget, to = P(side * 23f, -y * 0.5f, 28f);
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.4f);
            float dur = Mathf.Lerp(1.8f, 1.2f, Hurt), t = 0f, spitIn = 0.3f;
            while (t < dur)
            {
                t += Time.deltaTime;
                headTarget = Vector3.Lerp(from, to, Tunnel.EaseInOut(t / dur));
                spitIn -= Time.deltaTime;
                if (spitIn <= 0f && PlayerReady) { spitIn = 0.35f; Spit(G.Player.Angle); }
                yield return null;
            }
        }

        void Spit(float angle)
        {
            spit = 1f;
            G.Shots.FireEnemy(MouthPos, angle, 15f, 1.1f);
        }

        /// <summary>It backs off into the edge of the haze, no further than you can still make out its face.</summary>
        IEnumerator Away(float dur)
        {
            mode = Mode.Away;
            float a = Random.value * Tunnel.TwoPi;
            yield return Go(P(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 11f, 56f), dur);
        }

        /// <summary>It pokes its head in by the ring, spits, and stabs a lane; its eyes are open to fire meanwhile.</summary>
        IEnumerator Poke()
        {
            mode = Mode.Poke;
            float player = PlayerReady ? G.Player.Angle : -Mathf.PI * 0.5f;
            side = Random.value < 0.5f ? -1f : 1f;       // its body comes round on the side away from you, so it needn't fold its neck to look
            headAngle = Tunnel.Wrap(player + side * Random.Range(0.5f, 1.2f));
            AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
            yield return Go(Tunnel.Point(headAngle, CurrentZ, 0.78f), 0.9f);
            eyesOpen = true;
            yield return Wait(0.15f);
            for (int i = Hurt > 0.5f ? 4 : 3; i > 0; i--)
            {
                if (PlayerReady) Spit(G.Player.Angle);
                yield return Wait(0.22f);
            }
            int stabs = Hurt > 0.6f ? 2 : 1;
            for (int i = 0; i < stabs; i++)
            {
                float lane = PlayerReady ? G.Player.Angle : Random.value * Tunnel.TwoPi;
                yield return Stab(lane, Mathf.Lerp(0.85f, 0.6f, Hurt));
            }
            yield return Wait(Mathf.Lerp(0.9f, 0.5f, Hurt));
            eyesOpen = false;
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.5f);
        }

        /// <summary>Blinded: it comes down the middle, everything round its mouth spread, stabbing and spitting.</summary>
        IEnumerator Blind()
        {
            mode = Mode.Blind;
            eyesOpen = false;
            G.ShowBanner("", "Blind and furious - shoot its mouth", 2f);
            yield return Go(P(0f, 0f, CurrentZ), 1f);
            CoreOpen = true;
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

        /// <summary>A light gathers on the ring and the beak swings round to it, draws in, and drives out to the ring and back. What the
        /// beak touches it kills, as all the rest of the body does (<see cref="Solid"/>).</summary>
        IEnumerator Stab(float lane, float telegraph)
        {
            stabLane = lane;
            laneShown = true;
            AudioHub.I.Play(Sfx.Warning, 0.45f, 1.5f);
            yield return Wait(telegraph - 0.24f);
            strike.Go();
            while (strike.Busy && !strike.Landed) yield return null;
            Juice.I.Shake(0.25f);
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f);
            Effects.I.Sparks(Tunnel.Ring(stabLane), Ichor, 4);
            while (strike.Landed) yield return null;
            laneShown = false;
            yield return Wait(0.45f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            if (p.Form == 2) { GlandGone(p); return; }
            int i = System.Array.IndexOf(eyes, p);
            if (i < 0) return;
            // It flings its head from the wound, and on that side the feeler hangs dead.
            bones.Jolt(1.2f);
            headAt.Kick((head.position - seats[i].position).normalized * 14f + Vector3.forward * 6f);
            lids[i * 2].Limp = lids[i * 2 + 1].Limp = true;
            lids[i * 2].Droop = 58f; lids[i * 2 + 1].Droop = 70f;
            if (i < 2) feelers[i].Limp = true;
            Effects.I.Burst(seats[i].position, Ichor, 2f, 16, false);
        }

        Vector3 MouthPos => head != null ? head.TransformPoint(MouthAt) : CentrePos;

        protected override Vector3 PartPos(Part p)
        {
            if (p.Form == 2) return GlandPos(p);
            int i = System.Array.IndexOf(eyes, p);
            return i < 0 ? base.PartPos(p) : seats[i].position;
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Animate(float dt)
        {
            if (Form == 2) { AnimateBare(dt); return; }
            if (State == St.Intro) headTarget = P(Mathf.Sin(bones.Clock * 1.3f) * 6f, Mathf.Cos(bones.Clock) * 3f, CurrentZ + 8f);
            if (State == St.Dying) Die(dt);
            strike.Tick(dt);
            spit = Mathf.MoveTowards(spit, 0f, dt * 4.5f);
            bones.Harm = Hurt;
            if (healthWas - Health01 > 0.0001f) bones.Jolt(0.12f);
            healthWas = Health01;

            PoseHead(dt);
            PoseMouth(dt);
            bones.Tick(dt);
            PlaceEyes();
            PlaceBody(dt);
            PlaceLance(dt);
            if (laneMark.gameObject.activeSelf != laneShown) laneMark.gameObject.SetActive(laneShown);
            if (laneShown)
            {
                laneMark.position = Tunnel.Ring(stabLane);
                laneMark.localScale = Vector3.one * (2.6f + 0.7f * Mathf.Sin(Time.time * 26f));
            }
            posed = true;
        }

        /// <summary>The head goes where the fight sends it, eyes on you, but only as far round as its neck lets it, and steadily.</summary>
        void PoseHead(float dt)
        {
            Vector3 to = headTarget;
            if (posed) to += gaze * Vector3.forward * (strike.Mix(0f, -1.1f, 1.2f) - 0.35f * spit);
            if (!posed) headAt.Set(to);
            headAt.Tick(to, 2f, 0.9f, dt);
            Vector3 at = headAt.At, went = at - headWas;
            headWas = at;

            // Three places the body passes on its way back into the fog. It comes round from the far side of the view, so that you see the
            // length of it; each follows a little later than the one before.
            Vector3 outward = P(Mathf.Cos(headAngle), Mathf.Sin(headAngle), 0f), across = P(-outward.y, outward.x, 0f) * side;
            Vector3 a, b, c;
            if (mode == Mode.Poke) { a = at + outward * 5.5f + across * 5f + Vector3.forward * 15f; b = across * 19f - outward * 5f + Vector3.forward * 55f; c = across * 20f - outward * 62f; }
            else if (mode == Mode.Blind) { a = P(side * 6.5f, 7f, at.z + 15f); b = P(side * 21f, -3f, 56f); c = P(-side * 48f, 30f, 0f); }
            else if (mode == Mode.Across) { a = P(at.x - side * 15f, at.y * 1.4f + 3f, at.z + 10f); b = P(at.x - side * 42f, -at.y - 5f, at.z + 26f); c = P(-side * 95f, 25f, 0f); }
            else { a = P(at.x * 1.3f + 4f, at.y + 5f, at.z + 16f); b = P(-at.x * 0.8f - 9f, at.y - 7f, at.z + 42f); c = P(side * 45f, 30f, 0f); }
            c.z = 180f;
            Follow(0, a, 1.3f, at.z + 10f, dt);
            Follow(1, b, 0.8f, knot[0].z + 11f, dt);
            Follow(2, c, 0.45f, knot[1].z + 20f, dt);

            Vector3 mark = PlayerReady ? G.Player.Position : P(0f, 0f, 0f);
            if (mode == Mode.Blind) mark = P(mark.x * 0.3f, mark.y * 0.3f, -6f);        // it can't see you; it faces down the ring
            Vector3 up = Vector3.Slerp(Vector3.up, outward * (outward.y < 0f ? -1f : 1f), mode == Mode.Poke ? 0.6f : 0f);
            Vector3 way = at - knot[0], look = mark - at;
            if (mode == Mode.Across && went.sqrMagnitude > 0.0001f) look = Vector3.Slerp(look.normalized, went.normalized, 0.45f);
            if (State == St.Dying) look = way + Vector3.down * way.magnitude * 0.6f;
            Quaternion held = Quaternion.LookRotation(way, up), wanted = Quaternion.LookRotation(look, up);
            wanted *= Quaternion.Euler(1.4f * Mathf.Sin(bones.Clock * 1.1f) + strike.Mix(0f, -7f, 5f), 1.2f * Mathf.Sin(bones.Clock * 0.8f), 3f * Mathf.Sin(bones.Clock * 0.6f));
            if (!posed) gaze = held;
            gaze = Quaternion.Slerp(gaze, Quaternion.RotateTowards(held, wanted, NeckTurn), 1f - Mathf.Exp(-6f * dt));
            gaze = Quaternion.RotateTowards(held, gaze, NeckTurn + 8f);
            head.SetPositionAndRotation(at, gaze);
        }

        /// <summary>A knot goes to its place on a spring, but is always further off than what hangs in front of it: the body never doubles back.</summary>
        void Follow(int i, Vector3 to, float hz, float nearest, float dt)
        {
            if (!posed) knots[i].Set(to);
            knots[i].Tick(to, hz, 0.85f, dt);
            knot[i] = knots[i].At;
            knot[i].z = Mathf.Max(knot[i].z, nearest);
        }

        /// <summary>
        /// Shut, the mandibles lie crossed over the lips and work against each other, the maxillae a beat behind them. They part for
        /// each thing it spits and for the beak, and blind they stay spread, straining, with the throat bare behind them.
        /// </summary>
        void PoseMouth(float dt)
        {
            float t = bones.Clock, spread = mode == Mode.Blind && State == St.Fight ? 1f : 0f;
            gape = Mathf.MoveTowards(gape, Mathf.Max(spread, spit * 0.7f, laneShown ? 0.55f : 0f), dt * 5f);
            float chew = (1f - gape) * Mathf.Max(0f, Mathf.Sin(t * 2.1f)) * (0.55f + 0.45f * Mathf.Sin(t * 0.43f));
            for (int s = 0; s < 2; s++)
            {
                float late = s * 0.35f, d = s == 0 ? -1f : 1f;
                jaws[s].Aim = 2f + 44f * gape + 15f * chew + 5f * spread * Mathf.Sin(t * 5.2f + late) - strike.Mix(0f, 0f, 6f);
                fangs[s].Aim = -4f + 22f * gape - 12f * chew + 6f * spread * Mathf.Sin(t * 5.2f + late - 0.8f);
                maxillae[s].Aim = 34f * gape + (1f - 0.6f * gape) * (7f + 9f * Mathf.Sin(t * 4.2f + s * Mathf.PI));
                palps[s].Bend = P(26f * Mathf.Sin(t * 1.6f + s * 1.9f) - 20f * gape, d * (10f + 24f * gape), 0f);
                feelers[s].Bend = P(24f * Mathf.Sin(t * 0.8f + s * 2.2f) - 34f * spread + strike.Mix(0f, 20f, -30f), d * (12f + 16f * Mathf.Sin(t * 0.63f + s)), 0f);
            }
            labrum.Aim = 66f * spread + 24f * (gape - spread * gape) + 3f * Mathf.Sin(t * 2.1f - 0.4f);
            labium.Aim = 46f * spread + 14f * (gape - spread * gape) + 2f * Mathf.Sin(t * 2.1f - 0.9f);
            heart.localScale = Vector3.one * (1f + 0.13f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * (CoreOpen ? 3.4f : 1.8f))), 5f));
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 2; k++)
                    lids[i * 2 + k].Aim = eyesOpen ? LidWide - 4f * k + 2f * Mathf.Sin(t * 3f + i) : 0f;
        }

        /// <summary>Each eye is on the face, and takes its angle, and how wide it is to a shot, from where that puts it.</summary>
        void PlaceEyes()
        {
            for (int i = 0; i < 4; i++)
            {
                Part p = eyes[i];
                if (!p.Alive) continue;
                p.Targetable = eyesOpen && State == St.Fight && lids[i * 2].Angle > LidWide * 0.5f;
                Vector3 at = seats[i].position;
                p.T.SetPositionAndRotation(at, seats[i].rotation);
                p.Angle = Tunnel.Wrap(Mathf.Atan2(at.y, at.x) - Spin);
                p.Half = Mathf.Clamp(HeadSize * EyeSize[i] * 0.85f / Mathf.Max(1f, new Vector2(at.x, at.y).magnitude), 0.13f, 0.32f);
            }
        }

        /// <summary>The beak lies in the lower lip; it is swung round to its lane while the light gathers, and only its length changes after that.</summary>
        void PlaceLance(float dt)
        {
            aim = Mathf.MoveTowards(aim, laneShown || strike.Busy ? 1f : 0f, dt * 3.6f);
            Vector3 from = head.TransformPoint(BeakAt), reach = Tunnel.Ring(stabLane) - from;
            Vector3 rest = head.TransformDirection(P(0.04f * Mathf.Sin(bones.Clock * 1.3f), 0.02f, 1f)).normalized;
            lance.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.Slerp(rest, reach.normalized, Tunnel.EaseInOut(aim)), head.up));
            float shut = SleeveLong + 0.55f, open = Mathf.Min(reach.magnitude + 0.5f, SleeveLong * Sleeves - 0.6f), wide = Mathf.Max(shut - 0.5f, strike.Mix(shut, shut - 0.5f, open));
            for (int i = 0; i < Sleeves; i++) sleeves[i].localPosition = P(0f, 0f, i * Mathf.Min(SleeveLong * 0.97f, (wide - SleeveLong) / (Sleeves - 1f)));
        }

        // ---------------------------------------------------------------- the body behind it

        /// <summary>One curve from the nape through the three knots, with a slow wave travelling down it, and the rings set along that.</summary>
        void PlaceBody(float dt)
        {
            Vector3 nape = head.TransformPoint(Nape), t0 = -head.forward;
            Vector3 t1 = (knot[1] - nape).normalized, t2 = (knot[2] - knot[0]).normalized, t3 = (knot[2] - knot[1]).normalized;
            float t = bones.Clock, acc = 0f;
            for (int i = 0; i <= Samples; i++)
            {
                float f = i * 3f / Samples;
                int k = Mathf.Min(2, (int)f);
                Vector3 p = k == 0 ? Bow(nape, t0, knot[0], t1, f) : k == 1 ? Bow(knot[0], t1, knot[1], t2, f - 1f) : Bow(knot[1], t2, knot[2], t3, f - 2f);
                float loose = Mathf.Clamp01(f * 1.3f - 0.25f) * 1.5f;
                pts[i] = p + P(Mathf.Sin(f * 7.5f - t * 1.9f), Mathf.Cos(f * 6.2f - t * 1.5f), 0f) * loose;
                if (i > 0) acc += Vector3.Distance(pts[i - 1], pts[i]);
                len[i] = acc;
            }
            Vector3 up = head.up;
            for (int i = 0; i < Rings; i++)
            {
                float half = RingLong * rings[i].localScale.x * 0.55f;
                Vector3 front = At(ringAt[i] - half), back = At(ringAt[i] + half), along = front - back;
                if (along.sqrMagnitude < 0.0001f) along = Vector3.back;       // the last of it, out of sight past the end
                up = Vector3.ProjectOnPlane(up, along).normalized;
                rings[i].SetPositionAndRotation((front + back) * 0.5f, Quaternion.LookRotation(along, up) * Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(t * 1.3f - i * 0.45f)));
                if (i == 0 || i > Legged) continue;
                for (int s = 0; s < 2; s++)
                    legs[(i - 1) * 2 + s].Aim = State == St.Dying ? 40f : (mode == Mode.Across ? 30f : 20f) * Mathf.Sin(t * (mode == Mode.Across ? 9f : 3.2f) - i * 0.6f + s * 0.5f);
            }
        }

        static Vector3 Bow(Vector3 a, Vector3 wayA, Vector3 b, Vector3 wayB, float u)
        {
            float far = Vector3.Distance(a, b), uu = u * u, uuu = uu * u;
            return (2f * uuu - 3f * uu + 1f) * a + (uuu - 2f * uu + u) * far * wayA + (3f * uu - 2f * uuu) * b + (uuu - uu) * far * wayB;
        }

        Vector3 At(float s)
        {
            int lo = 0, hi = Samples;
            while (hi - lo > 1)
            {
                int m = (lo + hi) >> 1;
                if (len[m] < s) lo = m; else hi = m;
            }
            return Vector3.Lerp(pts[lo], pts[hi], (s - len[lo]) / Mathf.Max(0.0001f, len[hi] - len[lo]));
        }

        // ---------------------------------------------------------------- the end

        /// <summary>It shudders as it bursts from the inside, ring after ring back along the body, then the skull goes and the rest sinks into the fog.</summary>
        protected override IEnumerator DeathSequence()
        {
            MarkDying();
            if (Form == 2) { yield return DieBare(); yield break; }
            mode = Mode.Dying;
            CoreOpen = eyesOpen = laneShown = false;
            G.Shots.ClearEnemyShots();
            foreach (Skeleton.Hinge h in jaws) { h.Limp = true; h.Droop = 34f; }
            foreach (Skeleton.Hinge h in fangs) h.Limp = true;
            foreach (Skeleton.Chain c in feelers) c.Limp = true;
            foreach (Skeleton.Chain c in palps) c.Limp = true;
            labium.Limp = true; labium.Droop = 50f;
            bones.Jolt(3f);
            for (int i = 16; i > 0; i--)
            {
                Vfx.I.Fireball(rings[i].position, 2.2f, Ichor);
                Effects.I.Burst(rings[i].position, Random.value < 0.6f ? Ichor : WormKit.Flesh, 2.4f, 12, false);
                if (i % 2 == 0) Breakup.I.Wreck(rings[i], rings[i].position, Vector3.zero, 1.4f, 1.8f, 0.3f, 14);
                bones.Jolt(0.8f);
                AudioHub.I.Play(Sfx.Boom, 0.6f, Mathf.Lerp(0.9f, 0.5f, i / 16f));
                Juice.I.Shake(0.2f);
                yield return new WaitForSeconds(Mathf.Lerp(0.09f, 0.19f, i / 16f));
            }
            Vfx.I.Fireball(head.position, 4f, Ichor);
            Effects.I.Burst(head.position, Ichor, 5f, 30, false);
            Breakup.I.Wreck(rings[0], rings[0].position, Vector3.zero, 1.6f, 1.9f, 0.4f, 20);
            Breakup.I.Wreck(lance, head.position, Vector3.zero, 1.7f, 1.9f, 0.4f, 12);
            Breakup.I.Wreck(head, head.position, Vector3.zero, 1.7f, 1.9f, 0.4f, 60);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.55f);
            Juice.I.Flash(Ichor, 0.5f);
            Juice.I.Shake(0.8f);
            yield return new WaitForSeconds(1.6f);
            Finish();
        }

        void Die(float dt)
        {
            dieT += dt;
            float sag = Tunnel.EaseInOut(Mathf.Clamp01((dieT - 0.4f) / 3.4f));
            headTarget = Vector3.Lerp(headTarget, P(headTarget.x * 0.6f, -16f, CurrentZ + 22f), sag * dt * 1.6f);
        }
    }
}
