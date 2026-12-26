using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Level 2 boss (RSG-T20, rebuilt RSG-T205): a ring-jawed predator of the deep drift, head on. An armoured eel body
    /// coils away into the dark; round the muzzle six jointed mandibles hang from a collar of plates, and two hinged jaws
    /// close over a gullet lined with three grinding rings of teeth. The jaws open after it spits a spiral stream,
    /// exposing the glowing gullet (the core) for a few seconds; it also rears back, lunges and looses bat swarms.
    /// Breaking all the mandibles leaves the jaws open longer. When the gullet bursts it turns inside out: HollowMaw.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class HollowMaw : Boss
    {
        public override string Title => "HOLLOW MAW";
        public override string Subtitle => "Shoot down its throat when the jaw opens";
        protected override float Toughness => 1.8f;
        public override float Z => 19f;

        const int Links = 13, Mandibles = 6, Rows = 3, Folds = 8;

        Skeleton bones;
        Transform front, head, heart;
        Skeleton.Float skull;
        Skeleton.Chain body;
        readonly Skeleton.Hinge[] jaws = new Skeleton.Hinge[2], folds = new Skeleton.Hinge[Folds];
        readonly Skeleton.Hinge[] arms = new Skeleton.Hinge[Mandibles], blades = new Skeleton.Hinge[Mandibles];
        readonly Skeleton.Hinge[] fins = new Skeleton.Hinge[(Links - 1) * 2];
        readonly Transform[] rows = new Transform[Rows], plates = new Transform[9];
        readonly Skeleton.Beat lunge = new Skeleton.Beat(0.6f, 0.2f, 1.3f, 1f), spit = new Skeleton.Beat(0.3f, 0.1f, 0.1f, 0.5f);
        float reach, healthWas = 1f, joltIn, dying;
        bool spewing, halved;

        readonly Color glow = new Color(1f, 0.32f, 0.12f), venom = new Color(0.4f, 1f, 0.15f);
        Material hide, shell, gum, bone, horn;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            bones = new Skeleton(transform);
            hide = Skins.Of(Surface.Hide, new Color(0.24f, 0.28f, 0.22f), 0.9f);
            shell = Skins.Of(Surface.Sand, new Color(0.17f, 0.19f, 0.2f), 3.6f);
            gum = Skins.Of(Surface.Sand, new Color(0.34f, 0.11f, 0.1f), 1.5f, 0.05f);
            bone = Look.Lit(new Color(0.68f, 0.62f, 0.49f), 0.03f);
            horn = Look.Lit(new Color(0.3f, 0.26f, 0.21f), 0.02f);

            front = NewNode("Front");
            front.localScale = new Vector3(0.9f, 1.12f, 1.08f);
            head = Node(front, "Head", Vector3.zero);
            skull = bones.Hang(head, 2.4f, 0.8f);
            BuildCollar(R);
            BuildGullet(R);
            BuildJaw(0, R);
            BuildJaw(1, R);
            BuildTendons(R);
            BuildBody(R);
            for (int j = 0; j < 2; j++) Cheek(j, R);
            for (int i = 0; i < Mandibles; i++) BuildMandible(i);
            BuildBore(R);
            Kitbash.Join(head, Kept());
            SpinSpeed = 0.18f;
        }

        Transform[] Kept()
        {
            var keep = new System.Collections.Generic.List<Transform>(plates) { jaws[0].T, jaws[1].T, Core.T, crown };
            keep.AddRange(rows);
            foreach (Transform c in head) if (c.name == "Tendon") keep.Add(c);
            return keep.ToArray();
        }

        static Transform Node(Transform on, string name, Vector3 at, Vector3 degrees = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(degrees);
            return t;
        }

        /// <summary>A node turned about the body's axis: its +y points out at this angle (degrees, 0 to the right).</summary>
        static Transform Spoke(Transform on, string name, float degrees, float z = 0f) => Node(on, name, new Vector3(0f, 0f, z), new Vector3(0f, 0f, degrees - 90f));

        /// <summary>The muscle the jaws hang in: a hollow collar of folds, plated outside, with a crest of horns swept back.</summary>
        void BuildCollar(float R)
        {
            MeshKit.Child(head, "Muscle", Foundry.Lathe("hollowmaw collar", 26,
                new Vector2(3.4f, R * 0.2f), new Vector2(2.2f, R * 0.42f), new Vector2(1.6f, R * 0.4f), new Vector2(0.9f, R * 0.52f), new Vector2(0.4f, R * 0.5f),
                new Vector2(-0.35f, R * 0.6f), new Vector2(-0.6f, R * 0.66f), new Vector2(-0.35f, R * 0.73f), new Vector2(0.3f, R * 0.72f), new Vector2(0.7f, R * 0.79f),
                new Vector2(1.5f, R * 0.78f), new Vector2(2f, R * 0.7f), new Vector2(2.8f, R * 0.69f), new Vector2(3.8f, R * 0.54f)), hide, Vector3.zero, Vector3.zero);
            MeshKit.Child(head, "Lip", Foundry.Lathe("hollowmaw lip", 26,
                new Vector2(0.5f, R * 0.5f), new Vector2(-0.5f, R * 0.56f), new Vector2(-0.8f, R * 0.61f), new Vector2(-0.6f, R * 0.66f), new Vector2(-0.3f, R * 0.67f)), gum, Vector3.zero, Vector3.zero);

            for (int i = 0; i < plates.Length; i++)
            {
                Transform s = plates[i] = Spoke(head, "Plate" + i, i * 360f / plates.Length + 10f, 1.7f);
                Kitbash.Of("CraizanStar_Armor2").Fill(R * (0.42f + 0.2f * Mathf.Abs(Mathf.Sin(i * 1.7f))), 0.7f, 3f + 1.6f * Mathf.Abs(Mathf.Sin(i * 2.9f))).Coat(shell).Put(s, new Vector3(0f, R * 0.79f, 0f), new Vector3(-14f, 180f, 0f));
                MeshKit.Child(s, "Keel", Foundry.Rod("hollowmaw keel", 6, 0.34f, 0.12f, new Vector3(0f, 0f, -1.6f), new Vector3(0f, 0.3f, 0f), new Vector3(0f, 0.2f, 1.8f)), horn, new Vector3(0f, R * 0.81f, 0f), Vector3.zero);
                Kitbash.Join(s);
            }
            // Horns between the plates, swept back, no two alike.
            for (int i = 0; i < 18; i++)
            {
                Transform s = Spoke(head, "Horn" + i, i * 20f, 2.2f);
                float k = 0.55f + 0.5f * Mathf.Abs(Mathf.Sin(i * 2.4f)) + (i >= 3 && i <= 6 ? 0.9f : 0f);      // a tall crest over the brow
                MeshKit.Child(s, "Spine", Foundry.Rod("hollowmaw horn", 6, 0.3f, 0f, Vector3.zero, new Vector3(0f, 0.9f, 0.5f), new Vector3(0f, 1.5f, 1.5f), new Vector3(0f, 1.6f, 2.8f)), horn, new Vector3(0f, R * 0.68f, 0f), Vector3.zero).transform.localScale = Vector3.one * k;
            }
        }

        /// <summary>Three rings of teeth that grind against each other, and at the back the glowing gullet behind its folds.</summary>
        void BuildGullet(float R)
        {
            Mesh tooth = Foundry.Rod("hollowmaw grinder", 5, 0.2f, 0f, new Vector3(0f, 0.15f, 0f), new Vector3(0f, -0.5f, -0.3f), new Vector3(0f, -1.05f, -0.3f));
            for (int r = 0; r < Rows; r++)
            {
                rows[r] = Node(head, "Row" + r, new Vector3(0f, 0f, 0.1f + r * 0.85f));
                float at = R * (0.52f - r * 0.05f);
                int n = 20 - r * 3;
                MeshKit.Child(rows[r], "Gum", Foundry.Lathe("hollowmaw gum" + r, 22, new Vector2(0.4f, at * 1.02f), new Vector2(0.15f, at * 0.93f), new Vector2(-0.15f, at * 0.93f), new Vector2(-0.4f, at * 1.02f)), gum, Vector3.zero, Vector3.zero);
                for (int i = 0; i < n; i++)
                    MeshKit.Child(Spoke(rows[r], "Socket" + i, i * 360f / n), "Tooth", tooth, bone, new Vector3(0f, at * 0.96f, 0f), Vector3.zero).transform.localScale = Vector3.one * (1f - 0.12f * r) * (i % 2 == 0 ? 1f : 0.72f);
                Kitbash.Join(rows[r]);
            }

            Transform maw = Node(head, "Maw", new Vector3(0f, 0f, 2.4f));
            heart = Flesh.Organ("hollowmaw organ", maw, R * 0.35f, glow, gum);
            for (int i = 0; i < Folds; i++)
            {
                Transform f = Node(Spoke(maw, "Fold" + i, i * 360f / Folds), "Leaf", new Vector3(0f, R * 0.36f, -0.3f));
                MeshKit.Child(f, "Flesh", Foundry.Sheet("hollowmaw fold", 4, 5,
                    (u, v) => new Vector3((u - 0.5f) * Mathf.Lerp(R * 0.3f, R * 0.04f, v), -v * R * 0.26f, -0.35f * Mathf.Sin(v * Mathf.PI) + 0.5f * Mathf.Abs(u - 0.5f)),
                    (u, v) => 0.16f), gum, Vector3.zero, Vector3.zero);
                f.localScale = new Vector3(1f, 0.55f + 0.3f * Mathf.Abs(Mathf.Sin(i * 2.1f)), 1f);
                folds[i] = bones.Bend(f, Vector3.right, -20f, 80f, 2.4f, 0.4f);
            }
            Core = new Part { Name = "Maw", T = maw, Hp = 84, Max = 84, Color = glow, Size = 2f };
        }

        /// <summary>Half the muzzle: a domed jaw under bone plates, its fangs along the edge it bites with. 0 is the upper one, with the eyes.</summary>
        void BuildJaw(int which, float R)
        {
            bool top = which == 0;
            float wide = R * 0.64f, up = top ? 1f : -1f;
            float deep = top ? 4.1f : 3.4f;
            string key = top ? "hollowmaw jaw top" : "hollowmaw jaw low";
            Transform jaw = Node(head, top ? "Jaw Top" : "Jaw Bottom", new Vector3(0f, up * wide * 0.95f, -0.45f));
            Vector3 hub = jaw.localPosition;

            // a runs round the lip from one corner of the mouth to the other, d in from the lip to the bite.
            Vector3 Dome(float a, float d, float lift)
            {
                float x = Mathf.Cos(a) * wide, y = Mathf.Sin(a) * wide * (1f - d);
                float round = Mathf.Sqrt(Mathf.Max(0f, 1f - (x * x + y * y) / (wide * wide * 1.02f)));
                float ridge = 0.22f * Mathf.Cos(a * 8f) * round;
                return new Vector3(x, y * up, -0.5f - deep * round - ridge - lift) - hub;
            }
            MeshKit.Child(jaw, "Flesh", Foundry.Sheet(key, 20, 8, (u, v) => Dome(Mathf.PI * Mathf.Lerp(0.02f, 0.98f, u), v, 0f), (u, v) => 0.4f), hide, Vector3.zero, Vector3.zero);

            // Bone plates over it, each lapping the next, broad down the middle of the snout.
            for (int i = 0; i < 5; i++)
            {
                float mid = Mathf.PI * (0.5f + (i - 2) * 0.165f), half = i == 2 ? 0.3f : 0.23f;
                float lift = i == 2 ? 0.34f : 0.2f;
                MeshKit.Child(jaw, "Plate" + i, Foundry.Sheet(key + " plate" + i, 5, 6, (u, v) => Dome(mid + (u - 0.5f) * 2f * half * (1f - 0.35f * v), 0.05f + v * 0.72f, lift + 0.16f * Mathf.Sin(v * Mathf.PI * 3f)), (u, v) => 0.22f), shell, Vector3.zero, Vector3.zero);
            }
            MeshKit.Child(jaw, "Gum", Foundry.Sheet(key + " gum", 20, 2, (u, v) => Dome(Mathf.PI * Mathf.Lerp(0.03f, 0.97f, u), 0.88f + v * 0.12f, 0.16f), (u, v) => 0.55f), gum, Vector3.zero, Vector3.zero);

            // Fangs: long at the front, small at the corners; the lower set stands between the upper.
            Mesh fang = Foundry.Rod("hollowmaw fang", 6, 0.27f, 0f, new Vector3(0f, 0.25f, 0.1f), new Vector3(0f, -0.5f, -0.3f), new Vector3(0f, -1.15f, -0.25f), new Vector3(0f, -1.8f, 0.15f));
            int teeth = top ? 11 : 10;
            for (int i = 0; i < teeth; i++)
            {
                float a = Mathf.PI * (i + 1f) / (teeth + 1f);
                float size = (0.45f + 0.65f * Mathf.Sin(a)) * (i % 3 == 1 ? 1.15f : 0.88f);
                GameObject t = MeshKit.Child(jaw, "Fang" + i, fang, bone, Dome(a, 0.96f, 0.1f), new Vector3(0f, 0f, top ? 0f : 180f));
                t.transform.localScale = new Vector3(size, size, size);
            }

            if (top)
            {
                for (int side = -1; side <= 1; side += 2)
                    for (int e = 0; e < 3; e++)
                    {
                        // Three small eyes a side, deep in bone sockets under a brow.
                        float a = Mathf.PI * 0.5f - side * (0.42f + e * 0.2f);
                        Transform socket = Node(jaw, "Socket", Dome(a, 0.36f + e * 0.05f, 0.4f), new Vector3(0f, -side * (14f + e * 12f), 0f));
                        socket.localScale = Vector3.one * (0.95f - e * 0.2f);
                        MeshKit.Child(socket, "Rim", Foundry.Lathe("hollowmaw socket", 10, new Vector2(0.3f, 0.2f), new Vector2(-0.12f, 0.27f), new Vector2(-0.2f, 0.36f), new Vector2(-0.05f, 0.48f), new Vector2(0.4f, 0.56f)), horn, Vector3.zero, Vector3.zero);
                        MeshKit.Child(socket, "Eye", MeshKit.Octa(0.1f, 0.24f, 0.12f), Look.Glow(new Color(0.75f, 0.85f, 0.9f), 1.1f), new Vector3(0f, 0f, 0.02f), Vector3.zero);
                        MeshKit.Child(socket, "Brow", Foundry.Rod("hollowmaw brow", 5, 0.2f, 0.04f, new Vector3(-0.5f, 0.2f, -0.1f), new Vector3(0f, 0.5f, -0.35f), new Vector3(0.6f, 0.75f, 0.1f)), horn, Vector3.zero, new Vector3(0f, 0f, side > 0 ? 0f : 40f));
                    }
            }
            else
            {
                // Barbels under the chin.
                for (int i = -2; i <= 2; i++)
                    MeshKit.Child(jaw, "Barbel", Foundry.Rod("hollowmaw barbel", 5, 0.17f, 0f, Vector3.zero, new Vector3(0f, -0.7f, -0.5f), new Vector3(0f, -1.6f, -0.3f), new Vector3(0f, -2.3f, 0.5f)), horn, Dome(Mathf.PI * (0.5f + i * 0.13f), 0.4f, 0.2f), new Vector3(0f, 0f, -i * 14f));
            }
            Kitbash.Join(jaw);
            jaws[which] = bones.Bend(jaw, Vector3.right * up, -4f, 86f, 3f, 0.7f);
        }

        /// <summary>The skin from the collar to a jaw, so it opens as a mouth does and never stands clear of the head.</summary>
        void Cheek(int j, float R)
        {
            var seam = new Vector3[17];
            for (int i = 0; i < seam.Length; i++)
            {
                float a = Mathf.PI * i / (seam.Length - 1f);
                seam[i] = new Vector3(Mathf.Cos(a) * R * 0.64f, Mathf.Sin(a) * R * 0.64f * (j == 0 ? 1f : -1f), -0.75f);
            }
            cheeks[j] = Membrane.Stretch(front, head, jaws[j].T, gum, 0.12f, seam).transform;
        }

        /// <summary>What works the jaws: a pair of tendons each side of either one, from the collar to the jaw's shoulder.</summary>
        void BuildTendons(float R)
        {
            Mesh strand = Foundry.Rod("hollowmaw tendon", 7, 0.3f, 0.13f, Vector3.zero, new Vector3(0f, 0f, 0.8f), new Vector3(0f, 0f, 1.9f));
            for (int j = 0; j < 2; j++)
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 2; k++)
                    {
                        float a = (j == 0 ? 1f : -1f) * (0.24f + k * 0.2f) * Mathf.PI;
                        var at = new Vector3(Mathf.Cos(a) * side * R * 0.75f, Mathf.Sin(a) * R * 0.75f, -0.1f);
                        Transform root = Node(head, "Tendon", at), end = Node(jaws[j].T, "Sinew", Vector3.Scale(at, new Vector3(0.76f, 0.76f, 0f)) + new Vector3(0f, 0f, -1.9f) - jaws[j].T.localPosition);
                        MeshKit.Child(root, "Strand", strand, gum, Vector3.zero, Vector3.zero);
                        MeshKit.Child(end, "Strand", strand, gum, Vector3.zero, Vector3.zero);
                        bones.Push(root, end);
                    }
        }

        /// <summary>Behind the head an eel's body, link on link: a waist of hide, lapped back plates, a ridge of spines, a paddle each side.</summary>
        void BuildBody(float R)
        {
            var links = new Transform[Links];
            Transform on = front;
            const float len = 3.7f;
            for (int i = 0; i < Links; i++)
            {
                float w = R * Mathf.Lerp(0.7f, 0.12f, Mathf.Pow(i / (Links - 1f), 1.3f)), next = R * Mathf.Lerp(0.7f, 0.12f, Mathf.Pow((i + 1f) / (Links - 1f), 1.3f));
                // It turns aside straight behind the head, so its length is seen past it.
                Transform link = links[i] = Node(on, "Link" + i, new Vector3(0f, 0f, i == 0 ? 2.8f : len), new Vector3(i > 0 && i < 6 ? -4f : 2f, i > 0 && i < 6 ? 11f : -3f, 0f));
                Transform flesh = Node(link, "Flesh", Vector3.zero);
                MeshKit.Child(flesh, "Waist", Foundry.Lathe("hollowmaw link" + i, 16, new Vector2(-0.5f, w * 0.6f), new Vector2(0f, w * 0.88f), new Vector2(0.9f, w), new Vector2(2.2f, w * 0.96f), new Vector2(3.1f, next * 0.9f), new Vector2(len + 0.4f, next * 0.8f)), hide, Vector3.zero, Vector3.zero);
                for (int p = 0; p < 6; p++)
                {
                    Transform s = Spoke(flesh, "Plate" + p, p * 60f + i * 30f, 1.5f);
                    Kitbash.Of("CraizanStar_Armor2").Fill(w * 0.95f, 0.5f, len * 0.95f).Coat(shell).Put(s, new Vector3(0f, w * 1.02f, 0f), new Vector3(-9f, 180f, 0f));
                    if (p % 2 == 0)
                        MeshKit.Child(s, "Spine", Foundry.Rod("hollowmaw spine", 5, 0.24f, 0f, Vector3.zero, new Vector3(0f, 0.8f, 0.5f), new Vector3(0f, 1.3f, 1.7f)), horn, new Vector3(0f, w, 0.3f), Vector3.zero).transform.localScale = Vector3.one * (0.5f + w * 0.2f);
                }
                Kitbash.Join(flesh);
                if (i > 0)
                    for (int side = 0; side < 2; side++)
                    {
                        Transform fin = Node(Spoke(link, "Shoulder", side * 180f, 1.6f), "Fin", new Vector3(0f, w * 0.95f, 0f), new Vector3(0f, side == 0 ? 50f : -50f, 0f));
                        float size = 1.1f + w * 0.75f;
                        MeshKit.Child(fin, "Web", Foundry.Sheet("hollowmaw web", 7, 4,
                            (u, v) => new Vector3(0.1f * Mathf.Sin(u * 22f), v * (1f - 0.55f * u), (u * 1.3f - 0.2f) + v * 0.75f), (u, v) => 0.05f), gum, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1f, size, size);
                        for (int q = 0; q < 4; q++)
                            MeshKit.Child(fin, "Ray" + q, Foundry.Rod("hollowmaw ray", 4, 0.06f, 0.01f, Vector3.zero, new Vector3(0f, 0.6f, 0.4f), new Vector3(0f, 1.1f, 0.9f)), horn, new Vector3(0f, 0f, (q * 0.38f - 0.2f) * size), Vector3.zero).transform.localScale = Vector3.one * size * (1f - q * 0.13f);
                        Kitbash.Join(fin);
                        fins[(i - 1) * 2 + side] = bones.Bend(fin, Vector3.forward, -50f, 50f, 1.6f, 0.4f);
                    }
                on = link;
            }
            body = bones.String(links, 1.6f, 0.8f, 0.08f);
        }

        /// <summary>
        /// A mandible of the ring, and a weak point: a short arm out of the collar, and on its elbow, over the venom gland that
        /// is its lamp, a serrated blade that hooks in over the mouth. The node's +y points at the middle.
        /// </summary>
        void BuildMandible(int i)
        {
            Transform root = NewNode("Mandible" + i);
            Transform arm = Node(root, "Arm", new Vector3(0f, 1.9f, 2.2f));
            var elbow = new Vector3(0f, -2f, -1.9f);
            MeshKit.Child(arm, "Bone", Foundry.Rod("hollowmaw arm", 8, 0.62f, 0.44f, new Vector3(0f, 0.4f, 0.3f), new Vector3(0f, -1.1f, -0.3f), elbow), hide, Vector3.zero, Vector3.zero);
            Kitbash.Of("SpaceSphinx_ShieldPlate").Fill(1.7f, 0.5f, 2.6f).Coat(shell).Put(arm, new Vector3(0f, -1.45f, -0.6f), new Vector3(-140f, 0f, 0f));
            for (int side = -1; side <= 1; side += 2)
                MeshKit.Child(arm, "Sinew", Foundry.Rod("hollowmaw arm sinew", 6, 0.2f, 0.12f, new Vector3(0f, 0.5f, 0f), new Vector3(0f, -0.6f, -1f), new Vector3(0f, -1.8f, -1.9f)), gum, new Vector3(side * 0.5f, 0f, 0f), Vector3.zero);

            Transform blade = Node(arm, "Blade", elbow);
            Kitbash.Of("MeteorMantis_Joint").Fill(1.5f, 1.1f, 1.1f).Coat(horn).Put(blade, Vector3.zero, new Vector3(0f, 0f, 90f));
            MeshKit.Child(blade, "Edge", Foundry.Rod("hollowmaw blade", 7, 0.5f, 0f, new Vector3(0f, 0f, 0.2f), new Vector3(0f, -0.25f, -1.1f), new Vector3(0f, 0.25f, -2.3f), new Vector3(0f, 1.2f, -3.1f), new Vector3(0f, 2.4f, -3.4f)), bone, Vector3.zero, Vector3.zero);
            for (int k = 0; k < 5; k++)
            {
                float t = k / 4f;
                MeshKit.Child(blade, "Barb" + k, MeshKit.Pyramid(4, 0.16f, 0.55f - 0.2f * t), bone, new Vector3(0f, Mathf.Lerp(0.2f, 1.25f, t * t), Mathf.Lerp(-0.9f, -2.75f, t)), new Vector3(Mathf.Lerp(-5f, 25f, t), 0f, 0f));
            }
            Kitbash.Of("MeteorMantis_Shell").Fill(1.15f, 0.4f, 2.1f).Coat(shell).Put(blade, new Vector3(0f, -0.55f, -0.8f), new Vector3(180f, 0f, 0f));
            MeshKit.Child(blade, "Gland", Foundry.Lathe("hollowmaw gland", 8, new Vector2(-0.55f, 0.02f), new Vector2(-0.42f, 0.3f), new Vector2(0f, 0.46f), new Vector2(0.4f, 0.4f)), Look.Glow(venom, 0.9f), new Vector3(0f, 0.3f, -0.45f), new Vector3(-20f, 0f, 0f));
            Kitbash.Join(blade);
            Kitbash.Join(arm, blade);
            arms[i] = bones.Bend(arm, Vector3.right, -26f, 22f, 2.4f, 0.7f);
            blades[i] = bones.Bend(blade, Vector3.right, -45f, 40f, 3f, 0.65f);
            Part fang1 = AddPart("Fang" + i, root, i * Tunnel.TwoPi / Mandibles + Mathf.PI / 6f, 0.3f, 11, venom, 1f, 1f);
            fang1.ZOffset = -0.6f;
            fang1.Form = 1;
        }

        // ---------------------------------------------------------------- how it moves

        /// <summary>The mandibles go with the head when it lunges.</summary>
        protected override Vector3 PartPos(Part p) => p.Form == 2 ? RootPos(p) : base.PartPos(p) + new Vector3(0f, 0f, -reach);

        /// <summary>Shots stop where the muzzle is, lunging or not.</summary>
        public override bool SweepShot(float angle, float prevZ, float z, int damage)
        {
            if (State == St.Done) return false;
            if (Form == 2) return SweepBore(angle, prevZ, z, damage);
            float rest = CurrentZ - 1.5f, plane = Mathf.Min(rest, rest - reach);
            return prevZ < rest && z >= plane && TakeShot(angle, damage, Tunnel.Point(angle, plane));
        }

        protected override void Animate(float dt)
        {
            float t = Time.time;
            lunge.Tick(dt);
            spit.Tick(dt);
            if (State == St.Dying) Slacken(dt);
            else if (Form == 2) PoseBore(dt);
            else
            {
                float ready = lunge.Draw, blow = lunge.Blow, cough = spit.Blow - spit.Draw * 0.5f;
                reach = lunge.Mix(0f, -2.2f, 9f);
                skull.Shift = new Vector3(Mathf.Sin(t * 0.9f) * 0.3f, Mathf.Sin(t * 1.3f + 1f) * 0.22f, 0.5f * spit.Draw - 0.7f * spit.Blow);
                skull.Lean = new Vector3(Mathf.Sin(t * 0.7f) * 5f - 9f * ready + 4f * cough, Mathf.Cos(t * 0.55f) * 6f, 0f);

                // The jaws: shut but breathing, parted to spew, wide when the gullet is bare, thrown open for the lunge and snapped at the end of it.
                float gape = CoreOpen ? 68f + 4f * Mathf.Sin(t * 5f) : spewing ? 30f + 7f * Mathf.Sin(t * 19f) : 3f + 3f * Mathf.Sin(t * 1.7f);
                gape = Mathf.Lerp(gape, 62f, ready) + 10f * cough;
                gape = Mathf.Lerp(gape, 5f, Mathf.Clamp01(blow));
                jaws[0].Aim = gape;
                jaws[1].Aim = gape * 0.94f + (halved ? 7f : 0f);

                for (int i = 0; i < Mandibles; i++)
                {
                    // Feeding ripple round the ring; flared for the strike, then clapped in.
                    float wave = Mathf.Sin(t * 1.9f - i * Tunnel.TwoPi / Mandibles);
                    float flare = Mathf.Max(ready, CoreOpen ? 0.55f : 0f);
                    arms[i].Aim = wave * 5f - 20f * flare + 14f * blow;
                    blades[i].Aim = Mathf.Sin(t * 1.9f - i * Tunnel.TwoPi / Mandibles - 0.7f) * 9f - 32f * flare + 30f * blow + 8f * cough;
                }
                for (int i = 0; i < Folds; i++)
                    folds[i].Aim = (CoreOpen ? 48f : spewing ? 30f : 4f) + 9f * Mathf.Sin(t * 4.5f - i * 0.5f);

                body.Bend = new Vector3(14f * Mathf.Sin(t * 0.31f), 20f + 14f * Mathf.Sin(t * 0.23f), 0f) * (1f - 0.4f * Mathf.Clamp01(blow));
                body.Swim = new Vector3(1.5f, 5f + 5f * ready, 0f);
            }
            for (int i = 0; i < fins.Length; i++) fins[i].Aim = (i % 2 == 0 ? 1f : -1f) * 26f * Mathf.Sin(t * 3f - (i / 2) * 0.6f);
            heart.localScale = Vector3.one * (1f + 0.09f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.6f)), 6f) + (CoreOpen ? 0.06f : 0f));
            float grind = State == St.Dying ? 0f : Form == 2 ? 90f : CoreOpen || spewing ? 60f : 14f;
            for (int r = 0; r < Rows; r++) rows[r].Rotate(0f, 0f, grind * dt * (r % 2 == 0 ? 1f : -1f), Space.Self);

            front.localPosition = new Vector3(0f, 0f, -reach);
            front.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            Flinch(dt);
            bones.Tick(dt);
            planeWas = Plane;
        }

        /// <summary>Every joint jolts at a hit, and the worse it is hurt the slower and less surely they answer.</summary>
        void Flinch(float dt)
        {
            float health = Health01;
            joltIn -= dt;
            if (health < healthWas && joltIn <= 0f)
            {
                joltIn = 0.09f;
                bones.Jolt(Mathf.Clamp((healthWas - health) * 14f, 0.14f, 1.2f));
                healthWas = health;
            }
            bones.Harm = 1f - health;
            if (Form == 2 || halved || health > 0.5f || State != St.Fight) return;
            // Half gone: plates tear off the collar and the lower jaw hangs crooked from then on.
            halved = true;
            bones.Jolt(1.5f);
            for (int i = 1; i < plates.Length; i += 3) Tear(plates[i]);
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.6f);
        }

        void Tear(Transform plate)
        {
            Vector3 away = plate.up * 6f + new Vector3(0f, 0f, 3f);
            Vfx.I.Fireball(plate.position + plate.up * 4f, 1f, glow);
            bones.Shed(plate, away);
        }

        /// <summary>Dying it thrashes once, gags, and goes slack from the tail to the jaws while it breaks up.</summary>
        void Slacken(float dt)
        {
            if (dying == 0f)
            {
                spewing = false;
                body.Crack(new Vector3(120f, -260f, 0f));
                skull.Kick(new Vector3(0f, 3f, -6f), new Vector3(-90f, 60f, 40f));
                AudioHub.I.Play(Sfx.Roll, 1f, 0.35f);
            }
            dying += dt;
            if (Form == 2) { SlackenBore(dt); return; }
            reach = Mathf.MoveTowards(reach, 0f, dt * 6f);
            float gag = Mathf.Max(0f, 1f - dying / 1.4f);
            jaws[0].Aim = 40f + 40f * Mathf.Sin(dying * 9f) * gag;
            jaws[1].Aim = 60f - 30f * Mathf.Sin(dying * 9f + 0.5f) * gag;
            skull.Lean = new Vector3(14f * dying, 0f, 10f * dying);
            skull.Shift = new Vector3(0f, -0.6f * dying, 0.8f * dying);
            if (dying > 0.5f) body.Limp = true;
            for (int i = 0; i < Mandibles; i++) if (dying > 0.6f + i * 0.2f) arms[i].Limp = blades[i].Limp = true;
            if (dying > 1.5f) { jaws[1].Droop = 70f; jaws[1].Limp = true; }
        }

        // ---------------------------------------------------------------- the fight

        protected override void OnPartDestroyed(Part p)
        {
            Juice.I.Shake(0.3f);
            bones.Jolt(1.2f);
            if (Form == 2) { RootGone(p); return; }
            if (!AnyPartAlive) SpinSpeed = 0.35f;
        }

        Vector3 Mouth => CentrePos + new Vector3(0f, 0f, -reach);

        IEnumerator Lunge()
        {
            lunge.Go();
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f);
            while (!lunge.Landed) yield return null;
            Juice.I.Shake(0.25f);
            int bats = AnyPartAlive ? 5 : 8;
            for (int i = 0; i < bats; i++)
            {
                float a = (PlayerReady ? G.Player.Angle : 0f) + Random.Range(-1.2f, 1.2f);
                G.SpawnBat(Tunnel.Point(a, CurrentZ - 9f, 0.4f), a);
                yield return Wait(0.12f);
            }
            while (lunge.Busy) yield return null;
        }

        IEnumerator Volley(int count, float gapDegrees, float speed)
        {
            spit.Go();
            while (!spit.Landed) yield return null;
            yield return RingVolley(count, gapDegrees, speed);
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                spewing = true;
                yield return Wait(0.25f);
                yield return SpiralStream(AnyPartAlive ? 16 : 22, 0.4f, 0.08f, 14f, () => Mouth);
                spewing = false;
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.35f, 0.7f);
                yield return Wait(AnyPartAlive ? 2.6f : 4f);
                yield return Volley(AnyPartAlive ? 9 : 12, 70f, 12f);
                yield return Wait(0.7f);
                CoreOpen = false;
                yield return Wait(0.6f);
                yield return Lunge();
                Part fang = RandomLivePart();
                if (fang != null) yield return AimedBurst(() => PartPos(fang), 3, 0.2f, 17f, () => !fang.Alive);
                yield return Wait(0.9f);
            }
        }
    }
}
