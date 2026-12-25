using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Tidefall's boss (RSG-T58, rebuilt RSG-T232): a leviathan, head on, wider than the lane. Two jaws, each in two hinged
    /// segments, close over a gullet lined with rows of inward fangs, all in a ring of muscle under barnacled plates; the body
    /// and its great fins trail behind. Four gill sacs under ribbed covers along its head are its weak spots; when the jaws gape, its glowing
    /// gullet (the core) is open to fire. It inhales (a sweeping undertow of debris shots), spits ring volleys with one gap,
    /// and lunges with a snapping bite. Beaten, it doesn't explode: it surges forward and its jaws close over the view - you
    /// are swallowed (sector 6 starts inside).
    /// </summary>
    public sealed class GiantMouth : Boss
    {
        public override string Title => "THE GREAT MOUTH";
        public override string Subtitle => "Burst its gills, then fire down its throat";
        protected override float Toughness => 2.7f;
        public override float Z => 20f;

        const int Gills = 4, Covers = 4, Folds = 9, Rows = 3, Trunk = 7;

        Skeleton bones;
        Transform front, head, heart;
        Skeleton.Float skull;
        Skeleton.Chain tongue, trunk;
        readonly Skeleton.Hinge[] jaws = new Skeleton.Hinge[2], lips = new Skeleton.Hinge[2], lids = new Skeleton.Hinge[2], folds = new Skeleton.Hinge[Folds];
        readonly Skeleton.Hinge[] covers = new Skeleton.Hinge[Gills * Covers], fins = new Skeleton.Hinge[4];
        readonly Transform[] sacs = new Transform[Gills], rows = new Transform[Rows];
        readonly Skeleton.Beat bite = new Skeleton.Beat(0.6f, 0.18f, 0.75f, 1f);
        float reach, healthWas = 1f, joltIn, dieT;
        bool inhaling, spewing, swallowStarted;

        readonly Color gill = new Color(0.1f, 1f, 0.75f), craw = new Color(1f, 0.25f, 0.4f);
        Material hide, belly, gum, bone, shell;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            float R = Tunnel.ConeRadius(Z);
            bones = new Skeleton(transform);
            hide = Skins.Of(Surface.Hide, new Color(0.18f, 0.2f, 0.25f), 0.9f);
            belly = Skins.Of(Surface.Sand, new Color(0.3f, 0.3f, 0.32f), 3f);
            gum = Skins.Of(Surface.Sand, new Color(0.3f, 0.12f, 0.14f), 1.6f, 0.05f);
            bone = Look.Lit(new Color(0.66f, 0.62f, 0.52f), 0.03f);
            shell = Skins.Of(Surface.Sand, new Color(0.15f, 0.17f, 0.21f), 4f);

            front = NewNode("Front");
            front.localScale = new Vector3(1.24f, 0.8f, 1.2f);        // broad and low
            head = Node(front, "Head", Vector3.zero);
            skull = bones.Hang(head, 2.2f, 0.8f);
            BuildRing(R);
            BuildGullet(R);
            BuildJaw(0, R);
            BuildJaw(1, R);
            BuildEyes(R);
            var keep = new System.Collections.Generic.List<Transform>(rows) { jaws[0].T, jaws[1].T, Core.T };
            foreach (Transform c in head) if (c.name == "Eye" || c.name == "Tongue") keep.Add(c);
            Kitbash.Join(head, keep.ToArray());
            BuildSinews(R);
            BuildTrunk(R);
            for (int i = 0; i < Gills; i++) BuildGill(i);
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

        /// <summary>The ring of muscle: two great folds, strands wrapped round them, and barnacled plates over the brow and chin.</summary>
        void BuildRing(float R)
        {
            MeshKit.Child(head, "Muscle", Foundry.Lathe("greatmouth ring", 30,
                new Vector2(4.6f, R * 0.26f), new Vector2(3f, R * 0.5f), new Vector2(1.6f, R * 0.6f), new Vector2(0.4f, R * 0.68f), new Vector2(-0.5f, R * 0.76f),
                new Vector2(-0.9f, R * 0.84f), new Vector2(-0.6f, R * 0.94f), new Vector2(0.2f, R * 0.97f), new Vector2(0.7f, R * 0.92f), new Vector2(1.3f, R * 1.0f),
                new Vector2(2.4f, R * 1.01f), new Vector2(3.4f, R * 0.92f), new Vector2(4.4f, R * 0.9f), new Vector2(6f, R * 0.7f)), hide, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 40; i++)
            {
                // Strands over the front fold, bunched and slack by turns.
                Transform s = Spoke(head, "Strand" + i, i * 9f);
                MeshKit.Child(s, "Strand", Foundry.Rod("greatmouth strand", 6, 0.2f, 0.14f, new Vector3(0f, R * 0.68f, -0.1f), new Vector3(0.1f, R * 0.78f, -0.95f), new Vector3(0.2f, R * 0.9f, -0.95f), new Vector3(0.25f, R * 1.0f, 0.2f)),
                    i % 4 == 0 ? gum : hide, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1f + 0.5f * Mathf.Abs(Mathf.Sin(i * 1.9f)), 1f, 1f);
            }
            for (int i = 0; i < 14; i++)
            {
                // Plates over the crown and under the chin, none where the gills are.
                bool crown = i < 8;
                float at = crown ? 62f + i * 8f : 246f + (i - 8) * 9.6f;
                Transform s = Spoke(head, "Plate" + i, at, 1.6f + 0.5f * (i % 2));
                Kitbash.Of(i % 2 == 0 ? "CraizanStar_Armor2" : "CraizanStar_Armor1").Fill(R * 0.26f, 0.9f, crown ? 5.4f : 4f).Coat(shell).Put(s, new Vector3(0f, R * (0.99f + 0.03f * (i % 2)), 0f), new Vector3(-10f, 180f, 0f));
                MeshKit.Child(s, "Crest", Foundry.Rod("greatmouth crest", 6, 0.36f, 0f, new Vector3(0f, 0f, -1.6f), new Vector3(0f, 0.8f, 0f), new Vector3(0f, 1.5f, 2f), new Vector3(0f, 1.4f, 3.6f)), bone, new Vector3(0f, R * 1.0f, 0f), Vector3.zero).transform.localScale = Vector3.one * (crown ? 0.7f + 0.4f * Mathf.Sin(Mathf.PI * i / 7f) : 0.5f);
                for (int b = 0; b < 3; b++)
                    MeshKit.Child(s, "Barnacle", Foundry.Lathe("greatmouth barnacle", 7, new Vector2(0.15f, 0.04f), new Vector2(0.36f, 0.12f), new Vector2(0.4f, 0.2f), new Vector2(0f, 0.36f)),
                        belly, new Vector3(Mathf.Sin(i * 5.1f + b * 2.3f) * 0.6f, R * 1.04f, -1.4f + b * 1.1f), new Vector3(90f, 0f, 0f)).transform.localScale = new Vector3(1f, 1f, -1f) * (0.6f + 0.25f * b);
            }
        }

        /// <summary>Rows of fangs that lean down the throat, the folds that shut it, the glow beyond, and a tongue.</summary>
        void BuildGullet(float R)
        {
            Mesh fang = Foundry.Rod("greatmouth inner fang", 6, 0.3f, 0f, new Vector3(0f, 0.3f, -0.1f), new Vector3(0f, -0.6f, -0.15f), new Vector3(0f, -1.35f, 0.5f));
            for (int r = 0; r < Rows; r++)
            {
                float at = R * (0.68f - 0.07f * r);
                int n = 18 - 2 * r;
                rows[r] = Node(head, "Row" + r, new Vector3(0f, 0f, 0.2f + 1.05f * r));
                MeshKit.Child(rows[r], "Gum", Foundry.Lathe("greatmouth gum" + r, 24, new Vector2(0.5f, at * 1.03f), new Vector2(0.2f, at * 0.93f), new Vector2(-0.2f, at * 0.93f), new Vector2(-0.5f, at * 1.03f)), gum, Vector3.zero, Vector3.zero);
                for (int i = 0; i < n; i++)
                    MeshKit.Child(Spoke(rows[r], "Socket" + i, (i + 0.5f * (r % 2)) * 360f / n), "Fang", fang, bone, new Vector3(0f, at * 0.95f, 0f), Vector3.zero).transform.localScale = Vector3.one * (1f - 0.14f * r) * (i % 2 == 0 ? 1f : 0.7f);
                Kitbash.Join(rows[r]);
            }

            Transform throat = Node(head, "Throat", new Vector3(0f, 0f, 3.2f));
            heart = Flesh.Organ("greatmouth organ", throat, R * 0.42f, craw, gum);
            for (int i = 0; i < Folds; i++)
            {
                Transform f = Node(Spoke(throat, "Fold" + i, i * 360f / Folds), "Leaf", new Vector3(0f, R * 0.44f, -0.3f));
                MeshKit.Child(f, "Flesh", Foundry.Sheet("greatmouth fold", 4, 5,
                    (u, v) => new Vector3((u - 0.5f) * Mathf.Lerp(R * 0.33f, R * 0.05f, v), -v * R * 0.31f, -0.45f * Mathf.Sin(v * Mathf.PI) + 0.6f * Mathf.Abs(u - 0.5f)),
                    (u, v) => 0.2f), gum, Vector3.zero, Vector3.zero);
                f.localScale = new Vector3(1f, 0.5f + 0.3f * Mathf.Abs(Mathf.Sin(i * 1.9f)), 1f);
                folds[i] = bones.Bend(f, Vector3.right, -20f, 80f, 1.8f, 0.4f);
            }
            Core = new Part { Name = "Throat", T = throat, Hp = 130, Max = 130, Color = craw, Size = 2.2f };

            // The tongue lies along the floor of the mouth, its links running out toward you.
            var links = new Transform[7];
            Transform on = Node(head, "Tongue", new Vector3(0f, -R * 0.4f, 3f), new Vector3(0f, 180f, 0f));
            for (int i = 0; i < links.Length; i++)
            {
                float w = Mathf.Lerp(1f, 0.28f, i / (links.Length - 1f)), next = Mathf.Lerp(1f, 0.28f, Mathf.Min(1f, (i + 1f) / (links.Length - 1f)));
                links[i] = Node(on, "Link" + i, new Vector3(0f, 0f, i == 0 ? 0f : 0.72f));
                MeshKit.Child(links[i], "Flesh", Foundry.Lathe("greatmouth tongue" + i, 9, new Vector2(-0.2f, w * 0.6f), new Vector2(0.1f, w), new Vector2(0.6f, next), new Vector2(0.9f, next * 0.5f)), gum, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1.3f, 0.5f, 1f);
                on = links[i];
            }
            tongue = bones.String(links, 2f, 0.6f, 0.2f);
        }

        /// <summary>One jaw in two segments: the broad one hinged in the ring, and on its edge the lip that carries the teeth. 0 is the upper.</summary>
        void BuildJaw(int which, float R)
        {
            bool top = which == 0;
            float wide = R * 0.8f, up = top ? 1f : -1f, deep = top ? 4.6f : 3.8f, split = 0.52f;
            string key = top ? "greatmouth jaw top" : "greatmouth jaw low";
            Transform jaw = Node(head, top ? "Jaw Top" : "Jaw Bottom", new Vector3(0f, up * wide * 0.96f, -0.5f));
            float Bulge(float x, float y) => Mathf.Sqrt(Mathf.Max(0f, 1f - (x * x + y * y) / (wide * wide * 1.02f)));
            var knee = new Vector3(0f, up * wide * (1f - split), -0.6f - deep * Bulge(0f, wide * (1f - split)));
            Transform lip = Node(jaw, "Lip", knee - jaw.localPosition);

            // a runs along the lip from corner to corner, d from the ring to the bite; measured from the head's middle.
            Vector3 Dome(float a, float d, float lift)
            {
                float x = Mathf.Cos(a) * wide, y = Mathf.Sin(a) * wide * (1f - d);
                float round = Bulge(x, y), side = Mathf.Cos(a);
                // The bite is no straight line: it falls away to the corners and hooks down at the snout.
                float bite = -d * wide * (0.2f * side * side + 0.1f * Mathf.Exp(-side * side * 14f));
                return new Vector3(x, y * up + bite, -0.6f - deep * round - 0.14f * Mathf.Cos(a * 14f) * round - lift);
            }
            Vector3 fromJaw = jaw.localPosition;
            MeshKit.Child(jaw, "Flesh", Foundry.Sheet(key, 24, 5, (u, v) => Dome(Mathf.PI * Mathf.Lerp(0.02f, 0.98f, u), v * (split + 0.05f), 0f) - fromJaw, (u, v) => 0.5f), top ? hide : belly, Vector3.zero, Vector3.zero);
            MeshKit.Child(lip, "Flesh", Foundry.Sheet(key + " lip", 24, 4, (u, v) => Dome(Mathf.PI * Mathf.Lerp(0.03f, 0.97f, u), Mathf.Lerp(split, 1f, v), 0.14f) - knee, (u, v) => 0.45f), top ? hide : belly, Vector3.zero, Vector3.zero);
            MeshKit.Child(lip, "Gum", Foundry.Sheet(key + " gum", 24, 2, (u, v) => Dome(Mathf.PI * Mathf.Lerp(0.04f, 0.96f, u), Mathf.Lerp(0.93f, 1f, v), 0.2f) - knee, (u, v) => 0.7f), gum, Vector3.zero, Vector3.zero);

            for (int i = 0; i < 7; i++)
            {
                float mid = Mathf.PI * (0.5f + (i - 3) * 0.125f), half = 0.17f;
                MeshKit.Child(jaw, "Plate" + i, Foundry.Sheet(key + " plate" + i, 4, 5, (u, v) => Dome(mid + (u - 0.5f) * 2f * half, 0.03f + v * (split - 0.08f), 0.25f + 0.12f * (i % 2) + 0.12f * Mathf.Sin(v * Mathf.PI * 2f)) - fromJaw, (u, v) => 0.24f), shell, Vector3.zero, Vector3.zero);
                if (i > 0 && i < 6)
                    MeshKit.Child(lip, "Plate" + i, Foundry.Sheet(key + " lip plate" + i, 4, 3, (u, v) => Dome(mid + (u - 0.5f) * 2f * half * (1f - 0.3f * v), Mathf.Lerp(split + 0.04f, 0.8f, v), 0.36f + 0.1f * (i % 2)) - knee, (u, v) => 0.2f), shell, Vector3.zero, Vector3.zero);
            }

            // Fangs of every length, some leaning, none in step: the upper ones hang outside, the lower stand behind them.
            Mesh fang = Foundry.Rod("greatmouth fang", 7, 0.42f, 0f, new Vector3(0f, 0.3f, 0.1f), new Vector3(0f, -0.6f, -0.25f), new Vector3(0f, -1.5f, -0.2f), new Vector3(0f, -2.3f, 0.25f));
            int teeth = top ? 15 : 13;
            for (int i = 0; i < teeth; i++)
            {
                float jitter = Mathf.Sin(i * 12.9f + which * 4f), a = Mathf.PI * (i + 1f + 0.3f * jitter) / (teeth + 1f);
                float length = (0.35f + 0.65f * Mathf.Pow(Mathf.Abs(Mathf.Sin(i * 2.3f + which)), 1.5f)) * (top ? 1f : 0.75f) * (0.6f + 0.4f * Mathf.Sin(a));
                MeshKit.Child(lip, "Fang" + i, fang, bone, Dome(a, 0.95f, top ? 0.15f : -0.35f) - knee, new Vector3(9f * Mathf.Sin(i * 5.3f), 0f, (top ? 0f : 180f) + 15f * Mathf.Sin(i * 3.7f)))
                    .transform.localScale = new Vector3(0.35f + 0.4f * length, length, 0.35f + 0.4f * length);
            }
            if (top)
            {
                // The snout: three keels running down it from the brow, and a pair of breathing pits.
                for (int k = -1; k <= 1; k++)
                {
                    float a = Mathf.PI * (0.5f + 0.15f * k);
                    MeshKit.Child(jaw, "Keel" + k, Foundry.Rod("greatmouth keel" + k, 7, k == 0 ? 0.75f : 0.5f, 0.2f, Dome(a, -0.04f, 0.1f) - fromJaw, Dome(a, 0.16f, 0.4f) - fromJaw, Dome(a, 0.34f, 0.35f) - fromJaw, Dome(a, 0.5f, 0.15f) - fromJaw), shell, Vector3.zero, Vector3.zero);
                }
                for (int s = -1; s <= 1; s += 2)
                    MeshKit.Child(lip, "Pit", Foundry.Lathe("greatmouth pit", 10, new Vector2(0.5f, 0.03f), new Vector2(0.1f, 0.2f), new Vector2(-0.16f, 0.32f), new Vector2(-0.05f, 0.5f), new Vector2(0.4f, 0.62f)), shell, Dome(Mathf.PI * (0.5f + 0.09f * s), split + 0.14f, 0.35f) - knee, new Vector3(-12f, 14f * s, 0f)).transform.localScale = new Vector3(0.7f, 1f, 1f);
            }
            Kitbash.Join(lip);
            Kitbash.Join(jaw, lip);
            // Skin from the ring to the jaw, and from the jaw to its lip, so nothing stands clear of the head when it gapes.
            Vector3[] Seam(float d, float lift) { var s = new Vector3[25]; for (int i = 0; i < s.Length; i++) s[i] = Dome(Mathf.PI * Mathf.Lerp(0.02f, 0.98f, i / 24f), d, lift); return s; }
            Transform[] skins = { Membrane.Stretch(head, head, jaw, gum, 0.12f, Seam(0f, 0f)).transform, Membrane.Stretch(head, jaw, lip, gum, 0.1f, Seam(split, 0.05f)).transform };
            foreach (Transform s in skins) s.SetParent(front, false);     // clear of the weld
            jaws[which] = bones.Bend(jaw, Vector3.right * up, -4f, 86f, 2.4f, 0.7f);
            lips[which] = bones.Bend(lip, Vector3.right * up, -30f, 45f, 3f, 0.7f);
        }

        /// <summary>Small dark eyes sunk under a heavy brow, half lidded; below each, the great knuckle the jaws turn on and the muscle over it.</summary>
        void BuildEyes(float R)
        {
            for (int side = 0; side < 2; side++)
            {
                float hand = side == 0 ? 1f : -1f;
                Transform eye = Node(head, "Eye", new Vector3(hand * R * 0.86f, R * 0.36f, -0.75f), new Vector3(0f, -22f * hand, 0f));
                eye.localScale = new Vector3(0.52f, 0.72f, 0.6f);
                MeshKit.Child(eye, "Rim", Foundry.Lathe("greatmouth socket", 14, new Vector2(0.5f, 0.4f), new Vector2(0f, 0.55f), new Vector2(-0.2f, 0.75f), new Vector2(0f, 1f), new Vector2(0.9f, 1.15f)), hide, Vector3.zero, Vector3.zero);
                MeshKit.Child(eye, "Lens", Foundry.Lathe("greatmouth lens", 14, new Vector2(0.05f, 0.02f), new Vector2(0.12f, 0.3f), new Vector2(0.35f, 0.52f)), Look.Lit(new Color(0.05f, 0.06f, 0.08f)), Vector3.zero, Vector3.zero);
                Transform lid = Node(eye, "Lid", new Vector3(0f, 0.55f, -0.02f));
                MeshKit.Child(lid, "Skin", Foundry.Sheet("greatmouth lid", 8, 4, (u, v) => new Vector3((u - 0.5f) * 1.25f * Mathf.Sqrt(1f - 0.8f * v * v), -v * 1.05f, -0.22f * Mathf.Sin(Mathf.PI * (0.15f + 0.7f * v)) * Mathf.Sin(Mathf.PI * u)), (u, v) => 0.06f), hide, Vector3.zero, Vector3.zero);
                lids[side] = bones.Bend(lid, Vector3.right, 0f, 95f, 4f, 0.8f);

                MeshKit.Child(head, "Brow", Foundry.Rod("greatmouth brow" + side, 8, 0.95f, 0.35f, new Vector3(hand * R * 0.34f, R * 0.78f, -1.1f), new Vector3(hand * R * 0.66f, R * 0.62f, -1.5f), new Vector3(hand * R * 0.9f, R * 0.46f, -1.3f), new Vector3(hand * R * 1.03f, R * 0.24f, -0.3f)), shell, Vector3.zero, Vector3.zero);
                Kitbash.Of("MeteorMantis_Joint").Fill(1.6f, 3f, 2.8f).Coat(shell).Put(head, new Vector3(hand * R * 0.89f, -R * 0.08f, -0.7f));
                for (int k = 0; k < 6; k++)
                {
                    float a = Mathf.Lerp(-70f, 40f, k / 5f) * Mathf.Deg2Rad;
                    var far = new Vector3(hand * Mathf.Cos(a) * R * 0.98f, Mathf.Sin(a) * R * 0.98f, 0.9f);
                    var near = new Vector3(hand * R * 0.86f, -R * 0.08f, -1.7f);
                    MeshKit.Child(head, "Masseter", Foundry.Rod("greatmouth masseter" + side + k, 7, 0.3f, 0.5f, near, Vector3.Lerp(near, far, 0.5f) + new Vector3(hand * 0.5f, 0f, -0.5f), far), gum, Vector3.zero, Vector3.zero);
                }
            }
        }

        /// <summary>What works the jaws: cords from the ring to each jaw's shoulder that always point at each other.</summary>
        void BuildSinews(float R)
        {
            Mesh cord = Foundry.Rod("greatmouth cord", 7, 0.36f, 0.16f, Vector3.zero, new Vector3(0f, 0f, 0.9f), new Vector3(0f, 0f, 2.1f));
            for (int j = 0; j < 2; j++)
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (0.16f + 0.12f * k) * Mathf.PI, up = j == 0 ? 1f : -1f;
                        var at = new Vector3(Mathf.Cos(a) * side * R * 0.88f, Mathf.Sin(a) * up * R * 0.88f, -0.6f);
                        Transform root = Node(head, "Cord", at);
                        Transform end = Node(jaws[j].T, "Sinew", new Vector3(at.x * 0.72f, at.y * 0.72f, -2.2f) - jaws[j].T.localPosition);
                        MeshKit.Child(root, "Strand", cord, gum, Vector3.zero, Vector3.zero);
                        MeshKit.Child(end, "Strand", cord, gum, Vector3.zero, Vector3.zero);
                        bones.Push(root, end);
                    }
        }

        /// <summary>The rest of it, going away into the dark: plated links, and four long fins that beat.</summary>
        void BuildTrunk(float R)
        {
            var links = new Transform[Trunk];
            Transform on = front;
            const float len = 5.4f;
            for (int i = 0; i < Trunk; i++)
            {
                float w = R * Mathf.Lerp(0.92f, 0.2f, i / (Trunk - 1f)), next = R * Mathf.Lerp(0.92f, 0.2f, Mathf.Min(1f, (i + 1f) / (Trunk - 1f)));
                Transform link = links[i] = Node(on, "Link" + i, new Vector3(0f, 0f, i == 0 ? 4.6f : len)), flesh = Node(link, "Flesh", Vector3.zero);
                MeshKit.Child(flesh, "Barrel", Foundry.Lathe("greatmouth trunk" + i, 20, new Vector2(-0.6f, w * 0.6f), new Vector2(0.2f, w * 0.9f), new Vector2(1.6f, w), new Vector2(3.4f, w * 0.96f), new Vector2(4.8f, next * 0.9f), new Vector2(len + 0.6f, next * 0.75f)), hide, Vector3.zero, Vector3.zero);
                for (int p = 0; p < 7; p++)
                {
                    Transform s = Spoke(flesh, "Plate" + p, 30f + p * 20f, 2.4f);
                    Kitbash.Of("CraizanStar_Armor2").Fill(w * 0.42f, 0.8f, len * 0.95f).Coat(shell).Put(s, new Vector3(0f, w * 1.01f, 0f), new Vector3(-8f, 180f, 0f));
                    if (p == 3) MeshKit.Child(s, "Ridge", Foundry.Rod("greatmouth ridge", 6, 0.5f, 0f, new Vector3(0f, 0f, -1.4f), new Vector3(0f, 1.6f, 0.4f), new Vector3(0f, 2.6f, 2.8f)), bone, new Vector3(0f, w, 0f), Vector3.zero).transform.localScale = Vector3.one * (0.4f + 0.1f * w);
                }
                Kitbash.Join(flesh);
                if (i == 1 || i == 3)
                    for (int side = 0; side < 2; side++)
                    {
                        Transform fin = Node(Spoke(link, "Shoulder", side == 0 ? -12f : 192f, 2f), "Fin", new Vector3(0f, w * 0.92f, 0f), new Vector3(0f, side == 0 ? 58f : -58f, 0f));
                        float size = w * (i == 1 ? 1.5f : 1.1f);
                        MeshKit.Child(fin, "Web", Foundry.Sheet("greatmouth fin", 8, 6, (u, v) => new Vector3(0.05f * Mathf.Sin(u * 20f) * v, v * (1f - 0.35f * u), u * Mathf.Lerp(0.55f, 0.18f, v) + v * v * 0.7f), (u, v) => 0.03f), gum, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(2f, size, size);
                        for (int q = 0; q < 5; q++)
                            MeshKit.Child(fin, "Ray", Foundry.Rod("greatmouth fin ray", 5, 0.05f, 0.008f, Vector3.zero, new Vector3(0f, 0.5f, 0.17f), new Vector3(0f, 1f, 0.7f)), bone, new Vector3(0f, 0f, q * 0.12f * size), Vector3.zero).transform.localScale = Vector3.one * size * (1f - 0.08f * q);
                        Kitbash.Join(fin);
                        fins[(i / 2) * 2 + side] = bones.Bend(fin, Vector3.forward, -45f, 45f, 0.9f, 0.4f);
                    }
                on = link;
            }
            trunk = bones.String(links, 1.4f, 0.8f, 0.08f);
        }

        /// <summary>
        /// A gill, and a weak spot: a lit bed of filaments under four long ribbed covers that lie along the head, one lapping the
        /// next, and lift in turn as it breathes. The node's +y points at the middle; the slits run across it, round the head.
        /// </summary>
        void BuildGill(int i)
        {
            Transform root = NewNode("Gill" + i), sac = sacs[i] = Node(root, "Bed", Vector3.zero);
            // Bowed to the head's own curve.
            float Bow(float x) => 0.09f * x * x;
            MeshKit.Child(sac, "Glow", Foundry.Sheet("greatmouth gill glow", 8, 6, (u, v) => { float x = (u - 0.5f) * 3.7f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - Mathf.Pow(2f * v - 1f, 2f) * 0.6f)); return new Vector3(x, -1.15f + 2.3f * v + Bow(x), -0.1f + 0.1f * x * x); }, (u, v) => 0.2f), Look.Glow(Color.Lerp(gill, Color.black, 0.45f), 0.8f), Vector3.zero, Vector3.zero);
            for (int k = 0; k < 13; k++)
            {
                float x = (k - 6) * 0.26f;
                MeshKit.Child(sac, "Filament", Foundry.Rod("greatmouth filament", 4, 0.07f, 0.03f, new Vector3(0f, -0.95f, 0f), new Vector3(0.05f, 0f, -0.16f), new Vector3(0f, 0.95f, 0f)), Look.Glow(gill, 1.3f), new Vector3(x, Bow(x), -0.14f + 0.1f * x * x), Vector3.zero);
            }
            Kitbash.Join(sac);
            MeshKit.Child(root, "Rim", Foundry.Lathe("greatmouth gill rim", 18, new Vector2(0.4f, 1.05f), new Vector2(-0.2f, 1.18f), new Vector2(-0.32f, 1.34f), new Vector2(0.1f, 1.6f), new Vector2(1.8f, 1.7f)), hide, new Vector3(0f, 0.12f, 0.1f), Vector3.zero).transform.localScale = new Vector3(1.75f, 1.02f, 1f);
            for (int k = 0; k < Covers; k++)
            {
                float broad = k == 0 || k == Covers - 1 ? 3.1f : 3.8f;
                Transform cover = Node(root, "Cover" + k, new Vector3(0f, -1.25f + 0.6f * k, -0.32f));
                MeshKit.Child(cover, "Flap", Foundry.Sheet("greatmouth gill cover" + (broad > 3.5f), 12, 4, (u, v) =>
                {
                    float x = (u - 0.5f) * broad * (1f - 0.12f * v);
                    return new Vector3(x, v * 0.62f * Mathf.Sqrt(Mathf.Max(0.04f, 1f - Mathf.Pow(2f * u - 1f, 4f))) + Bow(x), -0.16f * Mathf.Sin(Mathf.PI * v) - 0.05f * Mathf.Cos(u * 44f) * v + 0.1f * x * x);
                }, (u, v) => 0.09f), shell, Vector3.zero, Vector3.zero);
                covers[i * Covers + k] = bones.Bend(cover, Vector3.left, -4f, 50f, 2.4f, 0.7f);
            }
            AddPart("Gill" + i, root, i * Mathf.PI * 0.5f + Mathf.PI * 0.25f, 0.32f, 18, gill, 1.3f, 0.97f).ZOffset = -0.8f;
        }

        // ---------------------------------------------------------------- how it moves

        /// <summary>The gills go with the head when it lunges.</summary>
        protected override Vector3 PartPos(Part p) => base.PartPos(p) + new Vector3(0f, 0f, -reach);

        /// <summary>Shots stop where the head is, lunging or not.</summary>
        public override bool SweepShot(float angle, float prevZ, float z, int damage)
        {
            if (State == St.Done) return false;
            float rest = CurrentZ - 1.5f, plane = Mathf.Min(rest, rest - reach);
            return prevZ < rest && z >= plane && TakeShot(angle, damage, Tunnel.Point(angle, plane));
        }

        protected override void Animate(float dt)
        {
            float t = Time.time;
            bite.Tick(dt);
            if (State == St.Dying) Swallow(dt);
            else
            {
                float ready = bite.Draw, blow = bite.Blow, hurt = 1f - Health01;
                reach = bite.Mix(0f, -2.5f, 9f);
                // It rolls one way, then the other; harder when its gills are gone.
                SpinSpeed = State == St.Fight ? (AnyPartAlive ? 0.16f : 0.3f) * Mathf.Cos(FightTime * 0.42f) : 0f;
                skull.Shift = new Vector3(Mathf.Sin(t * 0.6f) * 0.25f, Mathf.Sin(t * 0.85f) * 0.3f, inhaling ? -0.7f : 0f);
                skull.Lean = new Vector3(Mathf.Sin(t * 0.5f) * 3f - 7f * ready + 4f * blow, Mathf.Cos(t * 0.4f) * 3.5f, 0f);

                float gape = CoreOpen ? 66f + 3f * Mathf.Sin(t * 3.4f) : spewing ? 34f + 6f * Mathf.Sin(t * 16f) : 4f + 3f * Mathf.Sin(t * 1.1f);
                gape = Mathf.Lerp(gape, 68f, ready);
                gape = Mathf.Lerp(gape, 0f, Mathf.Clamp01(blow));
                jaws[0].Aim = gape;
                jaws[1].Aim = gape * 0.95f + 6f * hurt;
                // The lips lead the jaws open and curl in as they shut.
                lips[0].Aim = Mathf.Lerp(3f * Mathf.Sin(t * 1.1f - 0.6f), 18f, gape / 66f) - 14f * blow;
                lips[1].Aim = Mathf.Lerp(3f * Mathf.Sin(t * 1.1f - 0.9f), 16f, gape / 66f) - 14f * blow;

                tongue.Bend = new Vector3(inhaling ? 40f : CoreOpen ? 25f : -10f, 0f, 0f);
                tongue.Swim = new Vector3(5f, CoreOpen ? 13f : 4f, 0f);
                for (int i = 0; i < Folds; i++) folds[i].Aim = (CoreOpen ? 54f : spewing ? 32f : 4f) + 8f * Mathf.Sin(t * 3.6f - i * 0.6f);
                for (int i = 0; i < lids.Length; i++) lids[i].Aim = blow > 0.3f || Mathf.Repeat(t + i * 0.09f, 4.7f) < 0.14f ? 0f : 50f - 15f * hurt;
                trunk.Bend = new Vector3(10f * Mathf.Sin(t * 0.21f) - 14f, 22f * Mathf.Sin(t * 0.17f), 0f);
                trunk.Swim = new Vector3(4f, 2f, 0f);
            }
            for (int i = 0; i < fins.Length; i++) fins[i].Aim = (i % 2 == 0 ? 1f : -1f) * 30f * Mathf.Sin(t * 1.5f - (i / 2) * 0.8f);
            heart.localScale = Vector3.one * (1f + 0.1f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 1.7f)), 6f) + (inhaling ? 0.08f : 0f));
            for (int r = 0; r < Rows; r++) rows[r].localScale = Vector3.one * (1f - (spewing || inhaling ? 0.05f : 0.02f) * (1f + Mathf.Sin(t * (spewing ? 12f : 2.6f) - r * 1.1f)));

            // The gills breathe: the covers lift one after another and the sac swells behind them, wide as it draws the sea in.
            for (int i = 0; i < Gills; i++)
            {
                float breath = Mathf.Sin(t * (inhaling ? 6f : 2.6f) + i * 0.5f);
                sacs[i].localScale = Vector3.one * (1f + 0.04f * breath);
                for (int k = 0; k < Covers; k++) covers[i * Covers + k].Aim = (inhaling ? 30f : 17f) + 10f * Mathf.Sin(t * (inhaling ? 6f : 2.6f) + i * 0.5f - 0.5f - k * 0.35f);
            }

            front.localPosition = new Vector3(0f, 0f, -reach);
            front.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            Flinch(dt);
            bones.Tick(dt);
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
            bones.Harm = State == St.Dying ? 0f : 1f - health;
        }

        /// <summary>
        /// The end (RSG-T58): instead of blowing apart, it gapes, surges at the camera and shuts its jaws over the
        /// view, holding the screen dark - the ride goes on inside it. Runs from Animate while the base class plays
        /// its own death sequence, which ends the fight once the jaws are shut.
        /// </summary>
        void Swallow(float dt)
        {
            if (!swallowStarted)
            {
                swallowStarted = true;
                SpinSpeed = 0f;
                foreach (Part p in Parts) if (p.T != null) p.T.gameObject.SetActive(false);
                AudioHub.I.Play(Sfx.Roll, 1f, 0.35f);
            }
            dieT += dt;
            // Gape wide first, then shut fast as it reaches the camera.
            float gape = dieT < 0.6f ? Tunnel.EaseOut(dieT / 0.6f) : dieT < 1.6f ? 1f : 1f - Tunnel.EaseInOut((dieT - 1.6f) / 0.45f);
            foreach (Skeleton.Hinge j in jaws) j.Snap(80f * gape);
            foreach (Skeleton.Hinge l in lips) l.Snap(22f * gape);
            foreach (Skeleton.Hinge f in folds) f.Aim = 70f;
            skull.Shift = skull.Lean = Vector3.zero;
            tongue.Bend = new Vector3(50f, 0f, 0f);
            // Surge: slow, then lunging until its jaws are round the camera (36 units in front of it).
            float u = Mathf.Clamp01((dieT - 0.25f) / 1.7f);
            reach = u * u * u * 33f;
            if (dieT > 0.3f && dieT < 2f) Juice.I.Shake(0.05f);
            if (dieT >= 1.95f)
            {
                if (dieT - dt < 1.95f)
                {
                    AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.45f);
                    Juice.I.Shake(0.8f);
                    front.gameObject.SetActive(false);      // shut round you: its body never passes the view
                }
                Juice.I.Flash(Color.black, 1f);   // swallowed: dark until the next sector begins
            }
        }

        /// <summary>No explosion: the swallow plays out in Animate, then it's done (RSG-T58).</summary>
        protected override IEnumerator DeathSequence()
        {
            MarkDying();
            G.Shots.ClearEnemyShots();
            yield return new WaitForSeconds(2.35f);
            Finish();
        }

        // ---------------------------------------------------------------- the fight

        protected override void OnPartDestroyed(Part p)
        {
            Juice.I.Shake(0.3f);
            bones.Jolt(1.3f);
            AudioHub.I.Play(Sfx.Warning, 0.3f, 0.6f);
        }

        /// <summary>The undertow: it breathes in, and a current of debris sweeps around the ring from one side.</summary>
        IEnumerator Inhale()
        {
            AudioHub.I.Play(Sfx.Warning, 0.4f, 0.5f);
            CoreOpen = inhaling = true;          // the jaws part to breathe in
            float pull = (Random.value < 0.5f ? -1f : 1f) * 1.1f;   // the undertow drags you round one way
            float t = 0f, nextDebris = 0f;
            while (t < 1.1f)
            {
                t += Time.deltaTime;
                if (PlayerReady) G.Player.Drift(pull * Mathf.Sin(Mathf.Clamp01(t / 1.1f) * Mathf.PI), Time.deltaTime);
                nextDebris -= Time.deltaTime;
                if (nextDebris <= 0f)
                {
                    // Debris drawn in toward the throat.
                    nextDebris = 0.06f;
                    float a = Random.value * Tunnel.TwoPi;
                    Effects.I.Sparks(Tunnel.Point(a, CurrentZ - 6f, 1.1f), new Color(0.6f, 0.85f, 1f), 2);
                }
                yield return null;
            }
            CoreOpen = inhaling = false;
            spewing = true;
            yield return SpiralStream(AnyPartAlive ? 14 : 20, 0.36f, 0.07f, 13f, () => CentrePos + new Vector3(0f, 0f, -reach - 1f));
            spewing = false;
        }

        IEnumerator Bite()
        {
            bite.Go();
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.45f);
            while (!bite.Landed) yield return null;
            // Snap: a fast close-range volley from the teeth.
            Juice.I.Shake(0.3f);
            yield return RingVolley(AnyPartAlive ? 10 : 14, 60f, 16f, PlayerReady ? G.Player.Angle + Random.Range(-0.6f, 0.6f) : (float?)null);
            while (bite.Busy) yield return null;
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.6f);
            while (true)
            {
                yield return Inhale();
                yield return Wait(0.5f);
                yield return RingVolley(AnyPartAlive ? 11 : 14, 70f, 12f);
                yield return Wait(0.8f);
                // Gaping: the throat is open to fire.
                CoreOpen = true;
                AudioHub.I.Play(Sfx.Warning, 0.35f, 0.8f);
                yield return Wait(AnyPartAlive ? 2.6f : 4f);
                if (!AnyPartAlive) yield return RingVolley(12, 70f, 13f);
                CoreOpen = false;
                yield return Wait(0.5f);
                yield return Bite();
                Part sac = RandomLivePart();
                if (sac != null) yield return AimedBurst(() => PartPos(sac), 3, 0.22f, 16f, () => !sac.Alive);
                yield return Wait(0.8f);
            }
        }
    }
}
