using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 41, FROSTFALL: an ice-armoured crustacean as wide as a harbour (RSG-T70, rebuilt in RSG-T240). Six plated claws are folded
    /// round its frozen heart, and each breaks at its wrist. Now and then it glazes over white, shrugs off everything, and breathes out
    /// a ring of frost whose one gap is where it has lifted a claw aside. With the claws gone the heart is bare, until its plates freeze shut.
    /// </summary>
    public sealed partial class Rimeclaw : KitBoss
    {
        static readonly Color Cold = new Color(0.08f, 0.75f, 1f), Frost = new Color(0.6f, 0.9f, 1f), Steam = new Color(0.62f, 0.74f, 0.82f), Bright = new Color(0.5f, 0.95f, 1f);
        const int Claws = 6, Legs = 4, Plates = 6, Crests = 7, TailLinks = 6, FeelerLinks = 8, Palps = 4;
        const float UpperLong = 3.2f, LowerLong = 2.7f, Big = 1.3f;
        static readonly Vector3 HeartAt = new Vector3(0f, -0.45f, -2.15f);
        // The right side's claws from the top, in degrees; the left's are the same turned over.
        static readonly float[] ClawAt = { 43f, -4f, -51f }, ClawSize = { 1.12f, 1f, 0.86f };
        // At rest the top pair is held up either side of the head and the middle pair stands wide, clear of the face; only the lowest
        // pair is folded across the heart. For the right side: where the wrist is, which way the claw points, which way the elbow goes.
        static readonly float[] RestOut = { 5f, 5.2f, 4f }, RestDeep = { 2f, 1.9f, 3f };
        static readonly Vector3[] RestWay = { new Vector3(-0.2f, 1f, -0.5f), new Vector3(0.65f, -0.3f, -0.6f), new Vector3(-0.8f, 0.5f, -0.35f) };
        static readonly Vector3[] RestElbow = { new Vector3(1f, -0.6f, 0.2f), new Vector3(0.3f, 0.3f, 1f), new Vector3(1f, -0.2f, 0.4f) };

        /// <summary>Nothing hurts a claw while the glaze is on it.</summary>
        sealed class Glazed : Lock
        {
            public bool On;
            public override bool Open(Part p) => !On;
        }

        sealed class Claw
        {
            public Part Part;
            public float Side, Seed, Lift;
            public Vector3 Out, Along, Way;      // away from the middle, round toward the head, and where it points at rest
            public float Far, Deep;
            public bool Aside;
            public Skeleton.Limb Arm;
            public Skeleton.Hinge Finger;
            public Transform Palm, Tip;
            public Quaternion Held = Quaternion.identity;
            public readonly Skeleton.Beat Blow = new Skeleton.Beat(0.75f, 0.14f, 0.45f, 0.8f);
        }

        readonly Claw[] claws = new Claw[Claws];
        readonly Skeleton.Limb[] legs = new Skeleton.Limb[Legs];
        readonly Skeleton.Hinge[] plates = new Skeleton.Hinge[Plates], crests = new Skeleton.Hinge[Crests], palps = new Skeleton.Hinge[Palps], jaws = new Skeleton.Hinge[2], stalks = new Skeleton.Hinge[2];
        readonly Skeleton.Chain[] feelers = new Skeleton.Chain[2];
        readonly Skeleton.Beat breath = new Skeleton.Beat(0.8f, 0.16f, 0.5f, 0.9f);
        readonly Glazed ice = new Glazed();
        readonly List<(Material M, Color Base, Color Glow)> skins = new List<(Material, Color, Color)>();
        Skeleton.Float keel;
        Skeleton.Hinge neck, nod;
        Skeleton.Chain tail;
        Transform trunk, throat;
        Material shell, plate, pale, clear, dark, horn, gem, gemPale, gemOut;
        float glaze, glazeWas = -1f, gape, gapeTo, look, lookRate, dip, dipRate, sweep = float.NaN;
        bool frozen = true;

        protected override float Uptime => 0.48f;
        protected override bool HullTurns => false;
        protected override Surface Made => Surface.Ice;

        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);

        bool ClawsLeft { get { foreach (Claw c in claws) if (c.Part.Alive) return true; return false; } }

        // ---------------------------------------------------------------- the body

        /// <summary>A skin of its own, since it turns white when the boss glazes over.</summary>
        Material Skin(Surface s, Color c, float tile, float glow, Color? light = null)
        {
            var m = new Material(Skins.Of(s, c, tile, glow, light));
            skins.Add((m, m.GetColor("_BaseColor"), m.GetColor("_EmissionColor")));
            return m;
        }

        protected override void Build()
        {
            Body.Radius = 3.4f;
            // The body is dark and the claws are pale, so that the one is always seen against the other.
            shell = Skin(Surface.Hide, new Color(0.07f, 0.12f, 0.18f), 2.8f, 0.04f, new Color(0.012f, 0.07f, 0.11f));
            plate = Skin(Surface.Ice, new Color(0.1f, 0.17f, 0.24f), 3.4f, 0.04f);
            pale = Skin(Surface.Rock, new Color(0.24f, 0.29f, 0.32f), 3.2f, 0.02f);
            clear = Skin(Surface.Ice, new Color(0.24f, 0.43f, 0.56f), 1.8f, 0.16f);
            horn = Skin(Surface.Ice, new Color(0.42f, 0.54f, 0.6f), 3.6f, 0.05f);
            dark = Skins.Of(Surface.Hide, new Color(0.045f, 0.07f, 0.1f), 1.8f, 0.03f);
            gem = Skins.Of(Surface.Ice, new Color(0.02f, 0.3f, 0.5f), 0.9f, 0.45f, new Color(0f, 0.3f, 0.5f));
            gemPale = Skins.Of(Surface.Ice, new Color(0.12f, 0.55f, 0.72f), 0.9f, 0.5f, new Color(0.05f, 0.4f, 0.55f));
            gemOut = Skins.Of(Surface.Ice, new Color(0.03f, 0.08f, 0.12f), 0.9f, 0.05f);
            trunk = NewNode("Trunk");
            trunk.localScale = Vector3.one * Big;
            BuildTrunk();
            BuildPlates();
            BuildHead();
            BuildCrest();
            BuildTail();
            for (int i = 0; i < Legs; i++) BuildLeg(i);
            for (int i = 0; i < Claws; i++) BuildClaw(i);
            BuildSecond();
            keel = Bones.Hang(trunk, 0.5f, 0.5f);
            keel.Breath = 0.2f; keel.Roll = 1.6f;

            Heart("Heart", 56, Cold, 0.3f, HeartAt.z);
            Ride(Core, Joint(trunk, "Heart Seat", HeartAt));
            // A geode: long crystals standing out round a bright middle, deep ones outside and paler ones close in.
            Bit(Core.T, DeepGem, MeshKit.Ico(0.6f, 0), gemOut, P(0f, 0f, 0.5f));
            var deep = new List<(Mesh, Matrix4x4)>(); var near = new List<(Mesh, Matrix4x4)>();
            for (int k = 0; k < 9; k++) deep.Add(Crystal(Forge.Polar(k * Tunnel.TwoPi / 9f, 0.42f, 0.25f), Forge.Polar(k * Tunnel.TwoPi / 9f + 0.12f, 1f, k % 2 == 0 ? -0.35f : 0.1f), k % 3 == 0 ? 1.35f : 1.05f));
            for (int k = 0; k < 6; k++) near.Add(Crystal(Forge.Polar(k * Tunnel.TwoPi / 6f + 0.3f, 0.34f, 0.1f), Forge.Polar(k * Tunnel.TwoPi / 6f + 0.3f, 0.75f, -0.8f), 0.7f));
            Bit(Core.T, DeepGem, Foundry.Merge("rime heart deep", deep.ToArray()), gemOut);
            Bit(Core.T, PaleGem, Foundry.Merge("rime heart pale", near.ToArray()), gemOut);
        }

        const string DeepGem = "Deep crystal", PaleGem = "Pale crystal";

        /// <summary>A five-sided crystal with a cut point, to be welded with its neighbours.</summary>
        static (Mesh, Matrix4x4) Crystal(Vector3 at, Vector3 way, float size)
            => (Foundry.Lathe("rime crystal", 5, new Vector2(-0.15f, 0f), new Vector2(-0.1f, 0.13f), new Vector2(0.45f, 0.19f), new Vector2(0.62f, 0.13f), new Vector2(0.85f, 0f)), Matrix4x4.TRS(at, Quaternion.LookRotation(way, Vector3.right), Vector3.one * size));

        /// <summary>The kit lights a weak point's lamps in one flat colour; here the middle burns near white and the crystal round it glows by depth.</summary>
        protected override void OnLit(Part p, bool open)
        {
            for (int i = 0; i < p.R.Length; i++)
            {
                if (p.R[i] == null) continue;
                string n = p.R[i].name;
                if (n == DeepGem) p.M[i] = open ? (Form == 2 ? hotGem : gem) : gemOut;
                else if (n == PaleGem) p.M[i] = open ? (Form == 2 ? hotPale : gemPale) : gemOut;
                else if (open) p.M[i] = Look.Glow(Form == 2 ? WhiteHot : Bright, 1.9f);
                if (p.Flash <= 0f) p.R[i].sharedMaterial = p.M[i];
            }
        }

        void BuildTrunk()
        {
            Transform b = Joint(trunk, "Carapace", Vector3.zero);
            // Broad and low, deepest across the shoulders, with a hollow under the face where the heart sits.
            Bit(b, "Thorax", Foundry.Hull("rime thorax", Rib(-1.35f, 2.7f, 2.5f, 0.75f, -0.35f), Rib(-0.6f, 4.3f, 3.3f, 1.05f, -0.1f), Rib(1.1f, 5.3f, 3.6f, 1.2f), Rib(3.2f, 4.7f, 3.2f, 1.05f, 0.05f), Rib(5f, 3.1f, 2.4f, 0.8f, 0.1f)), shell);
            // Five lapped bands of shell over the back, each with a ragged lip of ice.
            for (int k = 0; k < 5; k++)
            {
                float w = 5.9f - Mathf.Abs(k - 1.4f) * 0.55f, h = 1.95f - Mathf.Abs(k - 1.2f) * 0.13f, z = -1.05f + k * 1.25f;
                int seed = k;
                // Two halves that meet along the back, each on a hinge low on its own side: it is there that the shell gives (RSG-T313).
                for (int s = -1; s <= 1; s += 2)
                {
                    int half = s > 0 ? 0 : 1;
                    Vector3 pin = P(s * w * 0.5f, -0.15f, 0f);
                    Transform c = Joint(trunk, "Band half", pin);
                    Bit(c, "Band", Foundry.Sheet("rime band" + k + s, 8, 3, (u0, v) =>
                    {
                        float u = (u0 + half) * 0.5f, a = Mathf.Lerp(-0.18f, Mathf.PI + 0.18f, u), lip = (1f - v) * 0.28f;
                        return P(Mathf.Cos(a) * (w * 0.5f + lip), 0.12f + Mathf.Sin(a) * (h + lip), z + v * 1.5f - (1f - v) * 0.22f * Mathf.Abs(Mathf.Sin(u * 13f + seed))) - pin;
                    }, (u, v) => 0.12f), k % 2 == 0 ? plate : shell);
                    bands[k * 2 + half] = Bones.Bend(c, P(0f, 0f, -s), -1f, 128f, 1.6f, 0.4f);
                }
                for (int s = -1; s <= 1; s += 2)
                    Bit(b, "Side spine", Foundry.Rod("rime side spine" + k + s, 6, 0.3f, 0f, P(s * (w * 0.5f - 0.1f), 0.35f, z + 0.5f), P(s * (w * 0.5f + 0.6f), 0.55f, z + 0.65f), P(s * (w * 0.5f + 1.35f - k * 0.12f), 1.05f, z + 1.1f)), clear);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Of("CraizanStar_Armor2", plate).Fill(2.2f, 0.7f, 2.4f).Mirror(s < 0).Put(b, P(s * 1.95f, 1.35f, -0.55f), P(-20f, 180f, s * 34f));
                Of("SpaceExcalibur_Armor_01", shell).Fill(0.5f, 1.5f, 3.6f).Mirror(s < 0).Put(b, P(s * 2.45f, -1.05f, 1.4f), P(0f, 180f, s * -34f));
                // The breast: ribs that come round from under the shoulders and end beside the heart.
                for (int k = 0; k < 4; k++)
                {
                    float y = 0.55f - k * 0.62f;
                    Bit(b, "Rib", Foundry.Rod("rime rib" + k + s, 7, 0.27f, 0.12f, P(s * 2.35f, y - 0.1f, -0.2f), P(s * 1.95f, y, -1.1f), P(s * 1.35f, y + 0.02f, -1.62f), P(s * 0.95f, y - 0.06f, -1.7f)), pale);
                }
                Of("ProtonLegacy_Fin", plate).Fill(0.5f, 0.8f, 1.6f).Mirror(s < 0).Put(b, P(s * 1.1f, -1.75f, -0.75f), P(0f, 180f, s * 140f));
            }
            Bit(b, "Socket", Foundry.Lathe("rime socket", 12, new Vector2(0.5f, 0.55f), new Vector2(0f, 0.72f), new Vector2(-0.3f, 0.98f), new Vector2(-0.12f, 1.14f), new Vector2(0.4f, 1.2f)), dark, HeartAt + P(0f, 0f, 0.55f));
            Bit(b, "Sternum", Foundry.Hull("rime sternum", Rib(-1.75f, 0.9f, 0.3f, 0.1f, 0.35f), Rib(-1.1f, 1.9f, 0.7f, 0.25f, 0.1f), Rib(2.6f, 2.3f, 0.6f, 0.22f)), pale, P(0f, -1.95f, 0f));
            Kitbash.Join(b);
        }

        /// <summary>Six plates over the heart, three a side, that swing out like shutters and freeze shut again.</summary>
        void BuildPlates()
        {
            for (int i = 0; i < Plates; i++)
            {
                float s = i < 3 ? -1f : 1f; int row = i % 3;
                Transform p = Joint(trunk, "Mouth plate", P(s * 1.42f, 0.2f - row * 0.66f, -2.1f - row * 0.05f));
                float w = 1.52f - row * 0.08f;
                Bit(p, "Leaf", Foundry.Sheet("rime leaf" + row + s, 8, 5, (u, v) => P(-s * w * u, Mathf.Lerp(-0.42f + 0.12f * u, 0.4f - 0.1f * u, v), -0.95f * Mathf.Sin(u * 1.5f) - 0.1f * Mathf.Sin(v * Mathf.PI)), (u, v) => 0.14f), plate);
                Bit(p, "Ridge", Foundry.Rod("rime leaf ridge" + row + s, 6, 0.15f, 0.05f, P(0f, 0f, -0.1f), P(-s * w * 0.5f, 0.02f, -0.85f), P(-s * w * 0.95f, -0.04f, -1.12f)), clear);
                for (int k = 0; k < 4; k++) Bit(p, "Bristle", Foundry.Rod("rime bristle", 5, 0.06f, 0f, Vector3.zero, P(0f, -0.1f, -0.16f), P(0f, -0.3f, -0.2f)), pale, P(-s * w * (0.25f + 0.2f * k), -0.3f, -0.95f * Mathf.Sin((0.25f + 0.2f * k) * 1.5f)));
                Kitbash.Join(p);
                plates[i] = Bones.Bend(p, Vector3.up * -s, -4f, 118f, 1.9f, 0.4f);
            }
        }

        /// <summary>The face, looking along +z on a short thick neck: a horned beak, eyes on stalks, two sideways jaws and the feelers.</summary>
        void BuildHead()
        {
            Transform turn = Joint(trunk, "Neck", P(0f, 1.15f, -0.9f), P(6f, 180f, 0f)), head = Joint(turn, "Head", Vector3.zero), h = Joint(head, "Skull", Vector3.zero);
            Bit(h, "Cheeks", Foundry.Hull("rime skull", Rib(-0.6f, 2f, 1.1f, 0.35f), Rib(0.1f, 2.5f, 1.35f, 0.42f, 0.05f), Rib(0.9f, 1.9f, 1.05f, 0.34f, 0.08f), Rib(1.4f, 1f, 0.55f, 0.18f, 0.16f)), shell);
            Of("AstroEagle_Cockpit_Base_1", plate).Fill(1.5f, 0.42f, 2.3f).Put(h, P(0f, 0.66f, 0.45f), P(8f, 0f, 0f));
            Bit(h, "Beak", Foundry.Rod("rime beak", 7, 0.36f, 0f, P(0f, 0.62f, 0.5f), P(0f, 0.68f, 1.5f), P(0f, 0.98f, 2.5f), P(0f, 1.42f, 3.1f)), pale);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(h, "Brow", Foundry.Rod("rime brow" + s, 7, 0.26f, 0f, P(s * 0.5f, 0.55f, 0.75f), P(s * 0.98f, 0.72f, 0.95f), P(s * 1.4f, 1.12f, 0.85f), P(s * 1.6f, 1.62f, 0.5f)), clear);
                Bit(h, "Cheek horn", Foundry.Rod("rime cheek" + s, 7, 0.22f, 0f, P(s * 1.05f, -0.05f, 0.3f), P(s * 1.5f, -0.02f, 0.75f), P(s * 1.72f, 0.2f, 1.35f)), pale);
                Of("MeteorMantis_Shell", plate).Fill(1f, 0.32f, 1.3f).Mirror(s < 0).Put(h, P(s * 1.02f, 0.3f, 0.05f), P(0f, 0f, s * -52f));
                for (int k = 0; k < 3; k++) Bit(h, "Beak tooth", Foundry.Rod("rime beak tooth", 5, 0.1f, 0f, Vector3.zero, P(0f, 0.22f, 0.1f), P(0f, 0.4f, 0.28f)), pale, P(s * 0.17f, 0.8f + 0.06f * k, 0.9f + 0.4f * k), P(0f, 0f, s * -24f));
            }
            Kitbash.Join(h);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Transform e = Joint(head, "Eye stalk", P(s * 0.66f, 0.42f, 1f), P(-34f, s * 34f, 0f));
                Bit(e, "Stalk", Foundry.Lathe("rime stalk", 8, new Vector2(-0.2f, 0.2f), new Vector2(0.15f, 0.15f), new Vector2(0.3f, 0.19f), new Vector2(0.5f, 0.14f), new Vector2(0.62f, 0.24f), new Vector2(0.8f, 0.27f), new Vector2(0.96f, 0.15f), new Vector2(1f, 0f)), dark);
                Bit(e, "Hood", Foundry.Rod("rime hood", 6, 0.1f, 0.03f, P(0f, 0.2f, 0.5f), P(0f, 0.34f, 0.78f), P(0f, 0.3f, 1.12f)), pale);
                // An armoured slit, not a round eye.
                Bit(e, "Slit", MeshKit.Octa(0.29f, 0.055f, 0.12f), Look.Glow(Cold, 2.4f), P(0f, 0.02f, 0.86f));
                stalks[i] = Bones.Bend(e, Vector3.right, -26f, 26f, 2.2f, 0.6f);

                Transform j = Joint(head, "Jaw", P(s * 0.72f, -0.5f, 0.55f));
                Bit(j, "Mandible", Foundry.Rod("rime mandible" + s, 7, 0.34f, 0.06f, P(0f, 0f, -0.2f), P(s * 0.12f, -0.08f, 0.45f), P(-s * 0.18f, -0.14f, 0.95f), P(-s * 0.62f, -0.16f, 1.15f)), pale);
                Of("MeteorMantis_Shell", plate).Fill(0.6f, 0.26f, 0.9f).Mirror(s < 0).Put(j, P(s * 0.22f, 0.08f, 0.3f), P(0f, 0f, s * -60f));
                for (int k = 0; k < 4; k++) Bit(j, "Tooth", Foundry.Rod("rime tooth" + s, 5, 0.08f, 0f, Vector3.zero, P(-s * 0.16f, 0f, 0.03f), P(-s * 0.34f, 0f, -0.04f)), pale, P(s * (0.02f - k * 0.08f), -0.1f, 0.4f + k * 0.18f));
                Kitbash.Join(j);
                jaws[i] = Bones.Bend(j, Vector3.up * s, -3f, 48f, 3f, 0.45f);

                for (int k = 0; k < Palps / 2; k++)
                {
                    Transform q = Joint(head, "Palp", P(s * (0.24f + k * 0.26f), -0.62f, 0.75f - k * 0.1f), P(34f, s * 8f, 0f));
                    Bit(q, "Palp", Foundry.Rod("rime palp", 6, 0.13f, 0.03f, Vector3.zero, P(0f, 0.08f, 0.45f), P(0f, -0.14f, 0.9f)), dark);
                    palps[i * 2 + k] = Bones.Bend(q, Vector3.right, -22f, 28f, 3.4f, 0.4f);
                }

                var links = new Transform[FeelerLinks];
                Transform on = head;
                for (int k = 0; k < FeelerLinks; k++)
                {
                    Transform l = links[k] = Joint(on, "Feeler", k == 0 ? P(s * 0.42f, 0.3f, 1.2f) : P(0f, 0f, 0.85f), k == 0 ? P(-42f, s * 34f, 0f) : P(-5f, s * 7f, 0f));
                    float r = 0.13f * (1f - k / (FeelerLinks + 0.5f)), end = 0.13f * (1f - (k + 1f) / (FeelerLinks + 0.5f));
                    Bit(l, "Reed", Foundry.Rod("rime feeler" + k, 6, r, k == FeelerLinks - 1 ? 0f : end, Vector3.zero, P(0f, 0f, 0.86f)), k % 2 == 0 ? pale : shell);
                    Bit(l, "Knot", MeshKit.Ico(r * 1.5f, 0), pale);
                    Kitbash.Join(l);
                    on = l;
                }
                feelers[i] = Bones.String(links, 1.5f, 0.6f, 0.16f);
                feelers[i].Swim = P(4f, 5f, 0f); feelers[i].Beats = 0.27f + 0.05f * i; feelers[i].Waves = 0.7f;
            }
            throat = Bit(head, "Throat", MeshKit.Ico(0.4f, 1), Look.Glow(Frost, 1.8f), P(0f, -0.52f, 0.85f));
            // Heavy and well damped: it turns with the weight of the shell behind it and never nods loose.
            neck = Bones.Bend(turn, Vector3.up, -26f, 26f, 0.9f, 0.95f);
            nod = Bones.Bend(head, Vector3.right, -20f, 20f, 1f, 0.95f);
        }

        /// <summary>A fan of clear ice standing on the back behind the head; it bristles before anything happens.</summary>
        void BuildCrest()
        {
            for (int k = 0; k < Crests; k++)
            {
                float off = k - (Crests - 1) * 0.5f, a = Mathf.PI * 0.5f - off * 0.27f, len = 3.5f - Mathf.Abs(off) * 0.42f + (k % 2) * 0.35f;
                Transform t = Joint(trunk, "Crest", P(Mathf.Cos(a) * 2.5f, Mathf.Sin(a) * 1.75f, 0.35f + Mathf.Abs(off) * 0.22f));
                t.localRotation = Quaternion.LookRotation(Forge.Polar(a, 1f, 0.42f), Vector3.back);
                Bit(t, "Blade", Foundry.Hull("rime blade" + k, Rib(-0.3f, 0.75f, 0.5f, 0.2f), Rib(len * 0.3f, 0.62f, 0.44f, 0.18f, 0.06f), Rib(len * 0.72f, 0.36f, 0.26f, 0.11f, 0.04f), Rib(len, 0.03f, 0.03f, 0.01f, -0.1f)), clear);
                for (int s = -1; s <= 1; s += 2) Bit(t, "Splinter", MeshKit.Octa(0.13f, 0.11f, 0.75f), clear, P(s * 0.36f, 0.05f, 0.6f + 0.1f * k % 0.3f), P(0f, s * 15f, 0f));
                Bit(t, "Root", Foundry.Lathe("rime root", 9, new Vector2(-0.35f, 0.62f), new Vector2(0.05f, 0.56f), new Vector2(0.22f, 0.36f)), pale);
                Kitbash.Join(t);
                crests[k] = Bones.Bend(t, Vector3.right, -26f, 34f, 1.5f, 0.35f);
            }
        }

        /// <summary>Six segments of tail that leave the back of the shell, curl under it and end in a fan.</summary>
        void BuildTail()
        {
            var links = new Transform[TailLinks];
            Transform on = trunk;
            for (int k = 0; k < TailLinks; k++)
            {
                Transform l = links[k] = Joint(on, "Tail", k == 0 ? P(0f, -0.35f, 4.5f) : P(0f, 0f, 1.25f), P(k == 0 ? 40f : 27f, 0f, 0f));
                float w = 2.8f - k * 0.27f;
                Bit(l, "Segment", Foundry.Hull("rime tail" + k, Rib(-0.2f, w * 0.88f, w * 0.52f, w * 0.17f), Rib(0.5f, w, w * 0.6f, w * 0.19f), Rib(1.35f, w * 0.84f, w * 0.5f, w * 0.16f)), shell);
                Of("MeteorMantis_Shell", plate).Fill(w * 1.12f, w * 0.34f, 1.55f).Put(l, P(0f, w * 0.27f, 0.5f), P(8f, 180f, 0f));
                for (int s = -1; s <= 1; s += 2) Bit(l, "Barb", Foundry.Rod("rime tail barb" + s, 6, 0.17f, 0f, Vector3.zero, P(s * 0.45f, -0.06f, 0.2f), P(s * 0.8f, -0.02f, 0.7f)), clear, P(s * w * 0.46f, 0f, 0.5f));
                if (k == TailLinks - 1)
                    for (int f = -2; f <= 2; f++)
                    {
                        Transform fan = Joint(l, "Fan", P(f * 0.26f, 0f, 1.2f), P(0f, f * 25f, 0f));
                        Bit(fan, "Leaf", Foundry.Hull("rime fan", Rib(-0.1f, 0.4f, 0.24f, 0.1f), Rib(1f, 0.95f, 0.17f, 0.07f), Rib(1.75f, 0.85f, 0.11f, 0.05f), Rib(2.1f, 0.35f, 0.07f, 0.03f)), f % 2 == 0 ? plate : clear);
                        Bit(fan, "Spine", Foundry.Rod("rime fan spine", 5, 0.1f, 0.02f, P(0f, 0.1f, 0f), P(0f, 0.13f, 1f), P(0f, 0.06f, 2.2f)), pale);
                    }
                Kitbash.Join(l);
                on = l;
            }
            tail = Bones.String(links, 0.8f, 0.6f, 0.2f);
            tail.Swim = P(4f, 3f, 0f); tail.Beats = 0.22f; tail.Waves = 0.6f;
        }

        // ---------------------------------------------------------------- limbs

        /// <summary>The thin walking legs, set behind the claws; they tread the ice as it backs away before you.</summary>
        void BuildLeg(int i)
        {
            float s = i < 2 ? -1f : 1f; int k = i % 2;
            Transform thigh = Joint(trunk, "Leg", P(s * 2.1f, -0.9f, 2f + k * 1.6f)), shin = Joint(thigh, "Shin", P(0f, 0f, 3f)), foot = Joint(shin, "Foot", P(0f, 0f, 3.4f));
            Of("StriderOx_Arm", shell).Fill(0.6f, 0.85f, 3.3f).Put(thigh, P(0f, 0f, 1.45f));
            Bit(thigh, "Guard", Foundry.Hull("rime thigh", Rib(0f, 0.7f, 0.2f, 0.07f), Rib(1.6f, 0.62f, 0.26f, 0.09f, 0.1f), Rib(3.2f, 0.4f, 0.2f, 0.07f)), plate, P(0f, 0.42f, 0f));
            Bit(shin, "Bone", Foundry.Rod("rime shin", 7, 0.32f, 0.12f, P(0f, 0f, -0.1f), P(0f, 0.22f, 1.2f), P(0f, 0f, 3.4f)), shell);
            Bit(shin, "Knee", MeshKit.Ico(0.44f, 1), pale);
            Bit(shin, "Spur", Foundry.Rod("rime spur", 6, 0.17f, 0f, Vector3.zero, P(0f, 0.4f, -0.2f), P(0f, 0.75f, -0.75f)), clear, P(0f, 0.2f, 0.1f));
            Bit(foot, "Spike", Foundry.Rod("rime foot", 6, 0.17f, 0f, P(0f, 0f, -0.1f), P(0f, 0.08f, 0.5f), P(0f, -0.1f, 1.3f)), clear);
            Kitbash.Join(foot);
            Kitbash.Join(shin, foot);
            Kitbash.Join(thigh, shin);
            legs[i] = Bones.Arm(thigh, shin, foot, 1.6f, 0.6f);
            legs[i].Elbow = P(s * 0.7f, 1f, 0f);
        }

        /// <summary>
        /// One claw: a shoulder, an upper arm, a spined forearm, a wrist that turns any way, and a palm with one fixed finger and one
        /// that opens. The soft ice in the wrist is where it breaks.
        /// </summary>
        void BuildClaw(int i)
        {
            float side = i < 3 ? 1f : -1f, size = ClawSize[i % 3], a = ClawAt[i % 3] * Mathf.Deg2Rad;
            if (side < 0f) a = Mathf.PI - a;
            Claw c = claws[i] = new Claw { Side = side, Seed = i * 1.9f, Out = Forge.Polar(a, 1f), Along = Forge.Polar(a + side * Mathf.PI * 0.5f, 1f), Far = RestOut[i % 3], Deep = RestDeep[i % 3] };
            c.Way = Vector3.Scale(RestWay[i % 3], P(side, 1f, 1f)).normalized;
            Transform upper = Joint(trunk, "Upper arm", P(c.Out.x * 2.3f, c.Out.y * 1.6f - 0.15f, -0.25f)), lower = Joint(upper, "Forearm", P(0f, 0f, UpperLong)), hand = Joint(lower, "Wrist", P(0f, 0f, LowerLong));
            Bit(upper, "Shoulder", Foundry.Lathe("rime shoulder", 10, new Vector2(-0.55f, 0.3f), new Vector2(-0.3f, 0.78f), new Vector2(0.15f, 0.84f), new Vector2(0.45f, 0.52f)), pale);
            Bit(upper, "Arm", Foundry.Hull("rime arm", Rib(0f, 0.75f, 0.85f, 0.26f), Rib(1.1f, 0.95f, 1.1f, 0.32f), Rib(2.6f, 0.85f, 0.95f, 0.28f), Rib(3.1f, 0.6f, 0.66f, 0.2f)), shell);
            Of("CraizanStar_Armor1", plate).Fill(1.35f, 0.5f, 2.3f).Put(upper, P(0f, 0.52f, 1.5f));
            Of("MeteorMantis_Arm", dark).Fill(0.6f, 0.6f, 2.4f).Put(upper, P(0f, -0.4f, 1.5f));
            Bit(lower, "Elbow", Foundry.Lathe("rime elbow", 10, new Vector2(-0.62f, 0.34f), new Vector2(-0.42f, 0.6f), new Vector2(0.42f, 0.6f), new Vector2(0.62f, 0.34f)), pale, default, P(0f, 90f, 0f));
            Bit(lower, "Arm", Foundry.Hull("rime forearm", Rib(-0.1f, 0.62f, 0.68f, 0.2f), Rib(0.7f, 1.12f, 1.2f, 0.36f, 0.05f), Rib(1.8f, 1.32f, 1.36f, 0.4f, 0.05f), Rib(2.4f, 0.95f, 0.95f, 0.3f)), shell);
            Of("SpaceSphinx_ShieldPlate", horn).Fill(1.35f, 0.42f, 1.7f).Put(lower, P(0f, 0.66f, 1.25f), P(-5f, 180f, 0f));
            for (int k = 0; k < 3; k++) Bit(lower, "Spine", Foundry.Rod("rime arm spine", 6, 0.2f, 0f, Vector3.zero, P(0f, 0.42f, 0.1f), P(0f, 0.95f, 0.5f)), clear, P((k - 1) * 0.36f, 0.6f, 0.75f + k * 0.5f), P(0f, 0f, (1 - k) * 24f));
            Bit(lower, "Cuff", Foundry.Lathe("rime cuff", 11, new Vector2(1.95f, 0.5f), new Vector2(2.15f, 0.78f), new Vector2(2.45f, 0.84f), new Vector2(2.5f, 0.6f), new Vector2(2.2f, 0.42f)), pale);

            Transform palm = c.Palm = Joint(hand, "Palm", Vector3.zero), finger = Joint(palm, "Finger", P(0f, 0.42f, 1.5f));
            palm.localScale = Vector3.one * size;
            Bit(palm, "Palm", Foundry.Hull("rime palm", Rib(0.3f, 0.7f, 0.85f, 0.26f), Rib(0.75f, 1.1f, 1.65f, 0.38f), Rib(1.5f, 1.2f, 2f, 0.42f, -0.08f), Rib(2f, 0.95f, 1.35f, 0.34f, -0.36f)), shell);
            Bit(palm, "Fixed finger", Foundry.Hull("rime fixed finger", Rib(1.8f, 0.92f, 1.05f, 0.32f, -0.5f), Rib(2.7f, 0.72f, 0.72f, 0.24f, -0.66f), Rib(3.6f, 0.46f, 0.46f, 0.16f, -0.52f), Rib(4.35f, 0.05f, 0.05f, 0.01f, -0.08f)), horn);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("CraizanStar_Armor2", horn).Fill(1.5f, 0.3f, 1.35f).Mirror(s < 0).Put(palm, P(s * 0.56f, -0.05f, 1.15f), P(0f, 180f, s * -90f));
                Bit(palm, "Knuckle", MeshKit.Ico(0.3f, 1), pale, P(s * 0.46f, 0.44f, 1.5f));
            }
            for (int k = 0; k < 4; k++) Bit(palm, "Comb", MeshKit.Octa(0.15f, 0.42f, 0.2f), clear, P(0f, -0.98f - 0.02f * k, 0.95f + k * 0.45f), P(-14f, 0f, 0f));
            for (int k = 0; k < 6; k++) Bit(palm, "Tooth", MeshKit.Octa(0.11f, 0.2f, 0.13f), pale, P(0f, -0.14f - 0.05f * Mathf.Sin(k * 0.7f), 2.15f + k * 0.32f));
            Bit(finger, "Finger", Foundry.Hull("rime finger", Rib(-0.3f, 0.7f, 0.6f, 0.2f), Rib(0.35f, 0.82f, 0.82f, 0.27f, 0.12f), Rib(1.3f, 0.6f, 0.64f, 0.21f, 0.22f), Rib(2.2f, 0.38f, 0.4f, 0.14f, 0.02f), Rib(2.85f, 0.04f, 0.04f, 0.01f, -0.36f)), horn);
            Bit(finger, "Ridge", Foundry.Rod("rime finger ridge", 6, 0.16f, 0.03f, P(0f, 0.46f, 0f), P(0f, 0.62f, 1.1f), P(0f, 0.24f, 2.3f)), clear);
            for (int k = 0; k < 5; k++) Bit(finger, "Tooth", MeshKit.Octa(0.1f, 0.19f, 0.12f), pale, P(0f, -0.16f - 0.02f * k, 0.7f + k * 0.36f));
            c.Tip = Joint(palm, "Tip", P(0f, 0f, 3.4f));
            Kitbash.Join(finger);
            Kitbash.Join(palm, finger);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            c.Finger = Bones.Bend(finger, Vector3.left, -3f, 64f, 2.6f, 0.4f);
            c.Arm = Bones.Arm(upper, lower, hand, 1.15f, 0.55f);
            c.Arm.Elbow = Vector3.Scale(RestElbow[i % 3], P(side, 1f, 1f));

            c.Part = WeakPoint("Claw " + (i + 1), a, 0.36f, 10, Cold, 0.65f, -3f, 1.1f);
            Ride(c.Part, palm);
            Guard(ice, c.Part);
            c.Part.T.localScale = Vector3.one * (size * Big);
            // The joint has split all the way round: crystal stands out of the wound in two rows with the light down between them.
            Lamp(c.Part.T, Foundry.Lathe("rime soft ice", 10, new Vector2(-0.12f, 0.4f), new Vector2(-0.05f, 0.56f), new Vector2(0.12f, 0.56f), new Vector2(0.2f, 0.4f)), Vector3.zero);
            var deep = new List<(Mesh, Matrix4x4)>(); var near = new List<(Mesh, Matrix4x4)>();
            for (int k = 0; k < 8; k++)
            {
                float at = k * Tunnel.TwoPi / 8f;
                deep.Add(Crystal(Forge.Polar(at, 0.5f, -0.2f), Forge.Polar(at + 0.15f, 1f, -0.55f), k % 2 == 0 ? 0.95f : 0.7f));
                (k % 2 == 0 ? near : deep).Add(Crystal(Forge.Polar(at + 0.39f, 0.5f, 0.24f), Forge.Polar(at + 0.3f, 1f, 0.6f), k % 2 == 0 ? 0.65f : 0.85f));
            }
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++) (k == 1 ? near : deep).Add(Crystal(P(s * 0.5f, 0.35f - k * 0.3f, 0.75f + 0.1f * k), P(s, 0.3f - 0.3f * k, 0.8f), 0.6f - 0.08f * k));
            Bit(c.Part.T, DeepGem, Foundry.Merge("rime wound deep", deep.ToArray()), gemOut);
            Bit(c.Part.T, PaleGem, Foundry.Merge("rime wound pale", near.ToArray()), gemOut);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            breath.Tick(dt);
            bool dying = State != St.Fight && State != St.Intro;
            if (Form == 1) CoreOpen = !dying && !frozen && !ClawsLeft;
            glaze = Mathf.MoveTowards(glaze, ice.On && !dying ? 1f : 0f, dt * 2.4f);
            if (glaze != glazeWas) Whiten();
            gape = Mathf.MoveTowards(gape, gapeTo, dt * 4f);
            for (int i = 0; i < 2; i++) jaws[i].Aim = gape * 42f + 4f + 4f * Mathf.Sin(FightTime * 2.3f + i * 0.4f);
            for (int i = 0; i < Palps; i++) palps[i].Aim = 15f * Mathf.Sin(FightTime * 4.2f - i * 0.9f) - gape * 16f;
            throat.localScale = Vector3.one * (0.02f + gape);
            for (int i = 0; i < Plates; i++)
                plates[i].Aim = CoreOpen || dying || bare ? 102f - (i % 3) * 8f + 4f * Mathf.Sin(FightTime * 5f + i) : (2f + 3f * Mathf.Sin(FightTime * 1.5f - (i % 3) * 0.6f)) * (1f - glaze);
            Core.T.localScale = Vector3.one * Big * (1f + 0.1f * Mathf.Pow(Mathf.Abs(Mathf.Sin(FightTime * (CoreOpen ? 3.4f : 1.5f))), 5f));
            if (!dying && Form == 1) PoseBody(dt);
        }

        /// <summary>Frost runs over every plate of it, or melts off again: paler, but each part still keeps its own tone.</summary>
        void Whiten()
        {
            glazeWas = glaze;
            foreach ((Material m, Color c, Color glow) in skins)
            {
                m.SetColor("_BaseColor", Color.Lerp(c, new Color(0.36f, 0.42f, 0.46f), glaze * 0.6f));
                m.SetColor("_EmissionColor", Color.Lerp(glow, new Color(0.03f, 0.045f, 0.055f), glaze));
            }
        }

        void PoseBody(float dt)
        {
            float t = FightTime, walk = t * (Halved ? 2.1f : 1.7f), blow = 0f;
            foreach (Claw c in claws) { c.Blow.Tick(dt); if (c.Part.Alive) blow += c.Blow.Mix(0f, -1f, 1f) * c.Side; }
            keel.Lean = P(breath.Mix(0f, 13f, -12f) + 2f * Mathf.Sin(walk * 2f), blow * 7f, 2.5f * Mathf.Sin(walk));
            keel.Shift = P(0.3f * Mathf.Sin(walk), 0.12f * Mathf.Sin(walk * 2f + 0.6f) + breath.Mix(0f, 0.5f, -0.35f), breath.Mix(0f, 1.3f, -0.9f));

            // The head follows you as far as its short neck lets it, and no quicker than its weight allows.
            Vector3 mark = !float.IsNaN(sweep) ? Tunnel.Ring(sweep) : PlayerReady ? G.Player.Position : Vector3.zero;
            Vector3 to = trunk.InverseTransformPoint(mark) - neck.T.localPosition;
            float step = Mathf.Max(dt, 0.0001f);
            look = Mathf.SmoothDamp(look, Mathf.Clamp(-Mathf.Atan2(to.x, -to.z) * Mathf.Rad2Deg, -24f, 24f), ref lookRate, 0.35f, 70f, step);
            dip = Mathf.SmoothDamp(dip, Mathf.Clamp(-Mathf.Atan2(to.y, -to.z) * Mathf.Rad2Deg, -16f, 16f), ref dipRate, 0.4f, 60f, step);
            neck.Aim = look;
            nod.Aim = dip + breath.Mix(0f, -14f, 9f) + 1.5f * Mathf.Sin(t * 1.3f);
            for (int i = 0; i < 2; i++)
            {
                stalks[i].Aim = dip * 0.6f + 7f * Mathf.Sin(t * 0.9f + i * 2.1f) + glaze * 14f;
                feelers[i].Bend = P(breath.Mix(0f, -45f, 30f) - glaze * 24f + 8f * Mathf.Sin(t * 0.7f + i), look * -0.8f, 0f);
            }
            for (int k = 0; k < Crests; k++)
                if (!crests[k].Limp) crests[k].Aim = 3f * Mathf.Sin(t * 1.4f - k * 0.5f) + breath.Mix(0f, -20f, 24f) - glaze * 8f + 1.2f * glaze * Mathf.Sin(t * 31f + k);
            tail.Bend = P(breath.Mix(0f, -26f, 34f) + 6f * Mathf.Sin(walk), 10f * Mathf.Sin(walk * 0.5f), 0f);

            // The feet stay down while the body rides over them, then lift and reach back.
            for (int i = 0; i < Legs; i++)
            {
                float s = i < 2 ? -1f : 1f, u = Mathf.Repeat(walk / Tunnel.TwoPi + (i == 0 || i == 3 ? 0f : 0.5f), 1f), lift = u < 0.7f ? 0f : Mathf.Sin((u - 0.7f) / 0.3f * Mathf.PI), along = u < 0.7f ? Mathf.Lerp(1f, -1f, u / 0.7f) : Mathf.Lerp(-1f, 1f, Tunnel.EaseInOut((u - 0.7f) / 0.3f));
                Vector3 at = P(s * (5.3f + (i % 2) * 0.7f), -4.7f + lift * 1.1f, 2.4f + (i % 2) * 2.2f + along * 1.1f);
                legs[i].Reach = Quaternion.Inverse(trunk.localRotation) * (at - trunk.localPosition / Big);
            }
            foreach (Claw c in claws) PoseClaw(c, mark, dt);
        }

        /// <summary>Standing guard, folded over the heart, held aside for the gap, or drawn back and thrown at you.</summary>
        void PoseClaw(Claw c, Vector3 mark, float dt)
        {
            Vector3 dead = c.Palm.parent.forward;
            if (!c.Part.Alive) { Turn(c, dead, 3f, dt); return; }
            float t = FightTime, wave = t * 1.15f - c.Seed;
            c.Lift = Mathf.MoveTowards(c.Lift, c.Aside ? 1f : 0f, dt * 1.9f);
            float lift = Tunnel.EaseInOut(c.Lift), fold = Tunnel.EaseInOut(glaze) * (1f - lift);
            Vector3 rest = c.Out * (c.Far + 0.22f * Mathf.Sin(wave)) + c.Along * (0.3f * Mathf.Sin(wave * 0.8f + 1f)) + Vector3.back * (c.Deep + 0.25f * Mathf.Sin(wave + 0.7f));
            rest = Vector3.Lerp(rest, c.Out * 4.1f + Vector3.back * 2.9f, fold);
            rest = Vector3.Lerp(rest, c.Out * 6.1f + Vector3.back * 0.6f, lift);
            c.Arm.Reach = c.Blow.Mix(rest, c.Out * 5.4f + Vector3.back * 0.5f, c.Out * 4.4f + Vector3.back * 4.2f);
            c.Finger.Aim = c.Blow.Mix(Mathf.Lerp(12f + 9f * Mathf.Sin(wave * 1.7f), 0f, fold) + lift * 34f, 62f, 0f);
            float struck = Mathf.Clamp01(Mathf.Max(c.Blow.Draw, c.Blow.Blow));
            Vector3 way = Vector3.Slerp(Vector3.Slerp(c.Way, (-c.Out + Vector3.back * 0.3f).normalized, fold), (c.Out + Vector3.back * 0.6f).normalized, lift);
            way = Vector3.Slerp(trunk.TransformDirection(way), (mark - c.Palm.position).normalized, struck);
            Turn(c, way, 4f + 9f * c.Blow.Blow, dt);
        }

        /// <summary>The wrist turns the claw to point there, but never further off its forearm than a wrist goes.</summary>
        void Turn(Claw c, Vector3 way, float quick, float dt)
        {
            Vector3 up = trunk.TransformDirection(c.Along), arm = c.Palm.parent.forward;
            Quaternion straight = Quaternion.LookRotation(arm, up), to = Quaternion.RotateTowards(straight, Quaternion.LookRotation(way, up), 82f);
            c.Held = c.Held == Quaternion.identity ? to : Quaternion.Slerp(c.Held, to, 1f - Mathf.Exp(-quick * dt));
            c.Palm.rotation = c.Held;
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int i = 0; i < Claws; i++) if (p == joints[i]) { LoseScythe(i); return; }
            foreach (Claw c in claws)
            {
                if (c.Part != p) continue;
                // The moving finger is torn off, and the arm hangs from its shoulder.
                Effects.I.Burst(c.Palm.position, Frost, 2.2f, 22, false);
                Bones.Shed(c.Finger.T, trunk.TransformDirection(c.Out) * 7f + Vector3.up * 3f + Vector3.back * 2f, 2.4f);
                c.Arm.Kick(c.Out * 9f + Vector3.forward * 5f);
                c.Arm.Limp = true;
                keel.Kick(Vector3.zero, P(0f, c.Side * -60f, c.Side * 50f));
            }
            Bones.Jolt(1.1f);
            if (ClawsLeft) return;
            frozen = false;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1.5f);
            Juice.I.Flash(Cold, 0.3f);
            foreach (Skeleton.Hinge h in plates) h.Kick(420f);
        }

        /// <summary>Half gone: two blades of its crest are snapped off, one feeler drags, and it treads faster.</summary>
        protected override void OnHalved()
        {
            Bones.Shed(crests[1].T, P(-5f, 5f, 3f));
            crests[4].Limp = true; crests[4].Droop = 32f;
            feelers[1].Limp = true;
            Effects.I.Burst(crests[4].T.position, Frost, 2f, 18, false);
            Bones.Jolt(1.5f);
        }

        // ---------------------------------------------------------------- what it does

        Claw Nearest(float angle, Claw not = null)
        {
            Claw best = null;
            float near = float.MaxValue;
            foreach (Claw c in claws)
            {
                float d = Mathf.Abs(Tunnel.Delta(c.Part.Angle, angle));
                if (c.Part.Alive && c != not && d < near) { best = c; near = d; }
            }
            return best;
        }

        /// <summary>A claw draws back open, is thrown at you, and the ice on it flies on when it snaps shut.</summary>
        IEnumerator Throw(Claw c, int icicles)
        {
            if (c == null) yield break;
            c.Blow.Go();
            AudioHub.I.Play(Sfx.Ping, 0.5f, 0.6f);
            yield return Wait(0.9f);
            if (!c.Part.Alive) yield break;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.5f);
            Juice.I.Shake(0.18f);
            Effects.I.Sparks(c.Tip.position, Frost, 6);
            yield return AimedBurst(() => c.Tip.position, icicles, 0.13f, 17f, () => !c.Part.Alive);
        }

        /// <summary>
        /// Its own trick: it folds up, glazes white and can't be hurt, draws a breath, and lets go a ring of frost. The way through is
        /// where it holds a claw aside; with none left, it is where the ring is broken.
        /// </summary>
        IEnumerator Breathe(int rings)
        {
            ice.On = true;
            AudioHub.I.Play(Sfx.Ping, 0.7f, 0.5f);
            yield return Wait(0.7f);
            Claw was = null;
            for (int i = 0; i < rings; i++)
            {
                float gap = PlayerReady ? G.Player.Angle + Random.Range(0.6f, 1.5f) * (Random.value < 0.5f ? 1f : -1f) : Random.value * Tunnel.TwoPi;
                Claw c = Nearest(gap, was);
                if (c != null) { gap = c.Part.Angle; c.Aside = true; }
                was = c;
                yield return Wait(0.35f);
                breath.Go();
                gapeTo = 1f;
                Wave(Frost, Halved ? 0.8f : 0.95f, 0.96f, 0.42f, gap);
                yield return Wait(0.96f);
                AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f);
                Juice.I.Shake(0.35f);
                Vector3 mouth = throat.position;
                for (int k = 0; k < 4; k++) Effects.I.Burst(mouth + Vector3.back * (0.6f * k), Frost, 1f + 0.4f * k, 8, false);
                yield return Wait(0.5f);
                gapeTo = 0f;
                yield return Wait(0.55f);
                if (c != null) c.Aside = false;
            }
            ice.On = false;
            yield return Wait(0.4f);
        }

        /// <summary>Every claw left is thrown at its own side of the ring, one just after another round the shell.</summary>
        IEnumerator Flail()
        {
            foreach (Claw c in claws)
            {
                if (!c.Part.Alive) continue;
                StartCoroutine(Flick(c));
                yield return Wait(0.14f);
            }
            yield return Wait(1.3f);
        }

        IEnumerator Flick(Claw c)
        {
            c.Blow.Go();
            yield return Wait(0.9f);
            for (int k = -1; k <= 1 && c.Part.Alive; k++)
            {
                if (PlayerReady) G.Shots.FireEnemy(c.Tip.position, c.Part.Angle + k * 0.16f, 13f, 1f);
                yield return Wait(0.08f);
            }
        }

        /// <summary>Its breath turned on you as one broad cone and carried round the ring; the head goes with it.</summary>
        IEnumerator Blizzard()
        {
            const float Warned = 1.1f, Lasts = 2.6f;
            float way = Random.value < 0.5f ? 1f : -1f, from = PlayerReady ? G.Player.Angle + Mathf.PI : Random.value * Tunnel.TwoPi, rate = way * (Halved ? 1.25f : 1f);
            sweep = from;
            gapeTo = 1f;
            Warn();
            Cone(from, 0.34f, rate, Lasts, Frost, Warned);
            yield return Wait(Warned);
            for (float t = 0f; t < Lasts; t += Time.deltaTime)
            {
                sweep = from + rate * t;
                if (Random.value < Time.deltaTime * 24f) Effects.I.Sparks(throat.position, Frost, 2);
                yield return null;
            }
            gapeTo = 0f;
            sweep = float.NaN;
        }

        protected override IEnumerator Round()
        {
            if (ClawsLeft) yield return ClawRound();
            else yield return HeartRound();
        }

        IEnumerator ClawRound()
        {
            for (int i = 0; i < 3 && ClawsLeft; i++)
            {
                Claw c = Nearest(PlayerReady ? G.Player.Angle : 0f);
                yield return Throw(c, Halved ? 5 : 4);
                yield return Wait(0.55f);
            }
            if (!ClawsLeft) yield break;
            yield return Breathe(Halved ? 2 : 1);
            if (!ClawsLeft) yield break;
            yield return Flail();
            yield return Wait(0.6f);
        }

        /// <summary>The heart is bare for a while, then the plates freeze shut over it and it breathes.</summary>
        IEnumerator HeartRound()
        {
            frozen = false;
            yield return Wait(0.5f);
            yield return SpiralStream(16, 0.38f, 0.08f, 14f, () => Core.T.position);
            yield return AimedBurst(() => Core.T.position, 4, 0.16f, 18f);
            yield return Wait(1.1f);
            frozen = true;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f);
            ice.On = true;
            yield return Wait(0.5f);
            yield return Blizzard();
            yield return Wait(0.4f);
            yield return Breathe(2);
        }

        /// <summary>It rears, bristles and screams the blizzard up; only the wind comes of it.</summary>
        protected override IEnumerator HalfTime()
        {
            breath.Go();
            gapeTo = 1f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.45f);
            yield return Wait(0.96f);
            Juice.I.Shake(0.5f);
            Drag(Random.value < 0.5f ? 1.3f : -1.3f, 2.6f, Frost);
            yield return Wait(1.2f);
            gapeTo = 0f;
            yield return Wait(0.6f);
        }

        /// <summary>The claws fall one by one, then the ice under it boils and it goes down into the water.</summary>
        protected override IEnumerator Die()
        {
            ice.On = false;
            sweep = float.NaN;
            gapeTo = 1f;
            keel.Lean = P(16f, 0f, 0f);
            neck.Aim = 0f; nod.Aim = -18f;
            tail.Limp = true;
            foreach (Skeleton.Chain f in feelers) f.Limp = true;
            for (int i = 0; i < Claws; i++)
            {
                // From one side and then the other, top to bottom.
                Claw c = claws[i / 2 + (i % 2) * 3];
                Effects.I.Burst(c.Arm.T.position, Frost, 1.8f, 16, false);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.9f - 0.07f * i);
                Juice.I.Shake(0.25f);
                Bones.Shed(c.Arm.T, P(c.Side * Random.Range(2.5f, 4.5f), Random.Range(-1f, 2f), Random.Range(-3f, 2f)), 3f);
                keel.Kick(P(c.Side * -1.5f, 0f, 0f), P(0f, 0f, c.Side * 45f));
                Boil(3);
                yield return Wait(0.3f);
            }
            Core.T.gameObject.SetActive(false);
            throat.gameObject.SetActive(false);
            Juice.I.Flash(Frost, 0.35f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.5f);
            foreach (Skeleton.Limb l in legs) l.Limp = true;
            foreach (Skeleton.Hinge h in crests) { h.Limp = true; h.Droop = 25f; }
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                float down = t / 1.9f;
                keel.Lean = P(16f - 48f * down, 0f, 17f * down);
                keel.Shift = P(0.25f * Mathf.Sin(t * 30f) * (1f - down), -6.5f * down * down, 3f * down);
                if (Random.value < Time.deltaTime * 26f) Boil(1);
                yield return null;
            }
            Blast(5f);
        }

        /// <summary>Steam and spray thrown up out of the ice below.</summary>
        void Boil(int count)
        {
            for (int i = 0; i < count; i++) Effects.I.Burst(trunk.position + P(Random.Range(-5.5f, 5.5f), Random.Range(-5.5f, -3.5f), Random.Range(-3f, 3f)), Steam, Random.Range(1.2f, 2.4f), 10, false);
        }
    }
}
