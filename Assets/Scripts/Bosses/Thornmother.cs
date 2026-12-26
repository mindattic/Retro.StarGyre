using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>
    /// Stage 48, VERDANCE: a brood beast crouched in the canopy (RSG-T72, rebuilt in RSG-T234). Six limbs, each as long as the way to
    /// the ring, end in jaws; one gapes, picks your lane and lunges the whole length of the tunnel to snap shut on it. Their throats are
    /// the only soft part of them. With all six cut off, the thorned plates over her heart have to open now and then for her to breathe.
    /// </summary>
    public sealed partial class Thornmother : KitBoss
    {
        static readonly Color Ember = new Color(1f, 0.34f, 0.04f), Deep = new Color(0.42f, 0.07f, 0.02f), Thorn = new Color(1f, 0.62f, 0.3f), Dust = new Color(0.2f, 0.19f, 0.1f);
        const int Limbs = 6, Plates = 6, Sacs = 9, Young = 6;
        const float Bone = 7.7f, WindUp = 1.2f, Snap = 0.16f, Clenched = 0.45f, Swings = 1.3f, SacLong = 1.35f, Size = 1.15f, Withdraw = 0.5f;
        static readonly Vector3 HeartAt = new Vector3(0f, -0.95f, -1.75f);
        // Where each limb grows, in degrees, and how big its jaws are: no two the same, the right side's from the top and then the left's.
        static readonly float[] LimbAt = { 64f, 12f, -40f, 122f, 170f, 214f }, JawSize = { 1.08f, 1.2f, 0.96f, 1.16f, 1f, 1.1f };
        static readonly float[] SacWide = { 2.5f, 3.3f, 3.9f, 4f, 3.6f, 2.9f, 2.1f, 1.4f, 0.8f };

        /// <summary>A throat can be hurt while its jaws are apart.</summary>
        sealed class Gaping : Lock
        {
            readonly Func<Part, bool> wide;
            public Gaping(Func<Part, bool> wide) { this.wide = wide; }
            public override bool Open(Part p) => wide(p);
        }

        /// <summary>The lane a pair of jaws is about to shut on: its warning, and something for the autopilot to steer clear of. What kills there is
        /// the jaws just as they are drawn (Solid), so this kills nothing.</summary>
        sealed class Bite : Standing
        {
            const float Half = 0.09f, Clear = 0.3f;     // half the jaws, and with half the ship's wings and a little room, round the ring
            public float Lane;
            bool off;
            MeshRenderer mark;

            public static Bite Create(Transform parent, float lane)
            {
                Bite b = New<Bite>(parent, "Bite", WindUp + Snap, Clenched + Withdraw, true);
                b.Lane = lane;
                b.mark = Mark(b.transform, lane, Half);
                return b;
            }

            /// <summary>The limb was cut before it could finish.</summary>
            public void Cut() => off = true;

            protected override bool Covers(Vector2 p, float hull, float at) => false;
            public override bool Threatens(float angle, float within) => !off && Age < LiveTo && WarnTime - Age < within && Mathf.Abs(Tunnel.Delta(Lane, angle)) < Clear;

            protected override void Draw(float dt)
            {
                if (off) { Remove(); return; }
                mark.transform.localRotation = Quaternion.Euler(0f, 0f, Lane * Mathf.Rad2Deg);
                mark.enabled = Age < WarnTime && Blink;
            }
        }

        /// <summary>The young outlive her by a few seconds, on a node of their own.</summary>
        sealed class Nest : MonoBehaviour { void OnDestroy() => MeshKit.ReleaseOwned(gameObject); }

        sealed class Limb
        {
            public Part Part;
            public Bite Bite;
            public float Rest, Seed, Lane, Swing, Gape;
            public Vector3 Out;
            public bool Busy, Hunting;
            public Skeleton.Limb Arm;
            public Skeleton.Hinge Upper, Lower;
            public Transform Head, Throat, Tip, Stump;
            public Quaternion Held = Quaternion.identity;
            public readonly Skeleton.Beat Blow = new Skeleton.Beat(WindUp, Snap, Clenched, 0.9f);
        }

        sealed class Shell
        {
            public Transform T;
            public Skeleton.Hinge Sway, Lid;
            public readonly Skeleton.Hinge[] Legs = new Skeleton.Hinge[2];
            public Vector3 Go;
            public bool Lost;
        }

        readonly Limb[] limbs = new Limb[Limbs];
        readonly Skeleton.Hinge[] plates = new Skeleton.Hinge[Plates], palps = new Skeleton.Hinge[4];
        readonly Shell[] young = new Shell[Young];
        readonly Skeleton.Beat heave = new Skeleton.Beat(0.8f, 0.16f, 0.5f, 0.9f);
        readonly List<(Material M, Color Base, Color Glow)> skins = new List<(Material, Color, Color)>();
        Skeleton.Float keel;
        Skeleton.Hinge neck, nod;
        Skeleton.Chain brood;
        Transform trunk, organ, horn;
        Material hide, shell, thorn, flesh, dark;
        float clock, look, lookRate, dip, dipRate, rattle, rot, fold, loose = -1f;
        bool breathing;

        // Made by its class alone, as the older stages do, it is still this stage's.
        void Awake() => Stage = 48;

        protected override float Uptime => 0.42f;
        protected override bool HullTurns => false;
        protected override Surface Made => Surface.Hide;

        static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);

        bool JawsLeft { get { foreach (Limb l in limbs) if (l.Part.Alive) return true; return false; } }
        int Lost { get { int n = 0; foreach (Limb l in limbs) if (!l.Part.Alive) n++; return n; } }
        bool Biting { get { foreach (Limb l in limbs) if (l.Part.Alive && l.Busy) return true; return false; } }

        // ---------------------------------------------------------------- the body

        /// <summary>A skin of its own, since it rots when she dies.</summary>
        Material Skin(Surface s, Color c, float tile, float glow)
        {
            var m = new Material(Skins.Of(s, c, tile, glow));
            skins.Add((m, m.GetColor("_BaseColor"), m.GetColor("_EmissionColor")));
            return m;
        }

        protected override void Build()
        {
            Body.Radius = 2.8f * Size;
            hide = Skin(Surface.Hide, new Color(0.25f, 0.27f, 0.17f), 1.5f, 0.09f);
            shell = Skin(Surface.Hide, new Color(0.38f, 0.3f, 0.19f), 1.1f, 0.09f);
            thorn = Skin(Surface.Rock, new Color(0.6f, 0.53f, 0.39f), 1.5f, 0.07f);
            flesh = Skin(Surface.Hide, new Color(0.46f, 0.12f, 0.09f), 0.9f, 0.1f);
            dark = Skin(Surface.Hide, new Color(0.13f, 0.115f, 0.09f), 1.2f, 0.05f);
            trunk = NewNode("Trunk");
            trunk.localScale = Vector3.one * Size;
            BuildTrunk();
            BuildPlates();
            BuildHead();
            BuildBrood();
            for (int i = 0; i < Limbs; i++) BuildLimb(i);
            for (int i = 0; i < Young; i++) BuildYoung(i);
            keel = Bones.Hang(trunk, 0.55f, 0.55f);
            keel.Breath = 0.22f; keel.Roll = 1.8f;
            BuildHeart();
            BuildSinews();
            BuildSecond();
        }

        void BuildTrunk()
        {
            Transform b = Joint(trunk, "Thorax", Vector3.zero);
            // High and hunched over the shoulders, drawn in to a waist behind; hollow under the face, where the heart hangs.
            Bit(b, "Chest", Foundry.Hull("thorn chest", Rib(-1.2f, 2.9f, 2.4f, 0.8f, -0.55f), Rib(-0.5f, 4.7f, 3.5f, 1.15f, -0.15f), Rib(1f, 5.7f, 4.2f, 1.4f, 0.15f), Rib(2.9f, 4.7f, 3.8f, 1.25f, 0.55f), Rib(4.6f, 2.8f, 2.6f, 0.85f, 0.95f), Rib(5.6f, 2f, 1.9f, 0.6f, 1.1f)), hide);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("CraizanStar_Armor2", shell).Fill(2.7f, 0.9f, 3.2f).Mirror(s < 0).Put(b, P(s * 1.75f, 1.75f, 0.3f), P(-24f, 180f, s * 36f));
                Of("CraizanStar_Armor1", shell).Fill(2.1f, 0.7f, 2.9f).Mirror(s < 0).Put(b, P(s * 2.7f, 0.15f, 1.3f), P(-10f, 180f, s * 84f));
                Of("SpaceExcalibur_Armor_01", shell).Fill(0.6f, 1.7f, 3.8f).Mirror(s < 0).Put(b, P(s * 2.2f, -1.35f, 1.4f), P(0f, 180f, s * -36f));
                // Ribs come round from under the shoulders and end beside the heart.
                for (int k = 0; k < 4; k++)
                {
                    float y = 0.05f - k * 0.62f;
                    Bit(b, "Rib", Foundry.Rod("thorn rib" + k + s, 7, 0.28f, 0.1f, P(s * 2.45f, y + 0.3f, 0f), P(s * 2.15f, y + 0.12f, -0.9f), P(s * 1.6f, y, -1.45f), P(s * 1.15f, y - 0.12f, -1.5f)), thorn);
                }
                // Thorns down each flank, raked back, no two alike.
                for (int k = 0; k < 6; k++)
                {
                    float length = 0.8f + 0.75f * Mathf.Abs(Mathf.Sin(k * 2.3f + s));
                    Bit(b, "Flank thorn", Foundry.Rod("thorn flank" + k + s, 6, 0.24f, 0f, Vector3.zero, P(s * length * 0.55f, 0.1f, length * 0.25f), P(s * length, 0.35f * length, length * 0.95f)), thorn, P(s * (2.75f - 0.2f * Mathf.Abs(k - 1.6f)), 0.75f - (k % 3) * 0.75f, 0.1f + k * 0.6f));
                }
            }
            // A ridge of lapped scutes along the hump, each with a thorn, leaning a little to one side.
            for (int k = 0; k < 7; k++)
            {
                float z = -0.6f + k * 0.88f, y = 1.85f + 0.55f * Mathf.Sin(k * 0.5f), tall = 1.1f + 0.9f * Mathf.Sin(k * 0.62f + 0.4f);
                Of("MeteorMantis_Shell", shell).Fill(2.3f - k * 0.17f, 0.75f, 1.6f).Put(b, P(0f, y, z), P(-14f, 180f, 0f));
                Bit(b, "Ridge thorn", Foundry.Rod("thorn ridge" + k, 7, 0.32f, 0f, P(0f, -0.2f, 0f), P(0.08f, tall * 0.5f, 0.15f), P(0.24f + 0.05f * k, tall, 0.75f)), thorn, P(0.06f * k, y + 0.2f, z));
            }
            Bit(b, "Belly", Foundry.Hull("thorn belly", Rib(-1.15f, 1.2f, 0.4f, 0.14f, 0.4f), Rib(-0.3f, 2.7f, 0.9f, 0.3f), Rib(1.8f, 3f, 1f, 0.34f, 0f), Rib(3.8f, 1.6f, 0.7f, 0.22f, 0.7f)), flesh, P(0f, -2.05f, 0f));
            // The hood: a shield of shell over the face, its edge torn and pointed.
            Bit(b, "Hood", Foundry.Sheet("thorn hood", 18, 5, (u, v) =>
            {
                float a = Mathf.Lerp(0.12f, Mathf.PI - 0.12f, u), jag = (1f - v) * (0.55f * Mathf.Abs(Mathf.Sin(u * 15f + 0.6f)) + 0.6f * Mathf.Sin(u * Mathf.PI));
                return P(Mathf.Cos(a) * (2.25f - 0.35f * (1f - v)), 1.05f + Mathf.Sin(a) * (1.2f + 0.25f * (1f - v)), -0.15f - (1f - v) * 1.55f - jag);
            }, (u, v) => 0.1f + 0.14f * v), shell);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Lerp(0.35f, Mathf.PI - 0.35f, k / 4f);
                Bit(b, "Hood keel", Foundry.Rod("thorn hood keel" + k, 6, 0.17f, 0.03f, P(Mathf.Cos(a) * 2.3f, 1.1f + Mathf.Sin(a) * 1.3f, 0f), P(Mathf.Cos(a) * 2.2f, 1.15f + Mathf.Sin(a) * 1.5f, -1f), P(Mathf.Cos(a) * 1.95f, 1.1f + Mathf.Sin(a) * 1.5f, -2f - 0.4f * Mathf.Sin(a))), thorn);
            }
            // The hollow the heart hangs in: dark muscle, ringed.
            Bit(b, "Hollow", Foundry.Lathe("thorn hollow", 16, new Vector2(1.5f, 0.1f), new Vector2(1.2f, 0.6f), new Vector2(0.7f, 0.72f), new Vector2(0.4f, 0.98f), new Vector2(0.1f, 0.92f), new Vector2(-0.15f, 1.18f), new Vector2(-0.02f, 1.36f), new Vector2(0.5f, 1.42f)), flesh, HeartAt);
            Kitbash.Join(b);
            horn = Horn(1f, 1.25f);
            Horn(-1f, 0.8f);
        }

        /// <summary>One of the two great horns that sweep up and forward off the shoulders.</summary>
        Transform Horn(float s, float size)
        {
            Transform h = Joint(trunk, "Horn", P(s * 1.35f, 2.05f, 0.2f));
            h.localScale = Vector3.one * size;
            Bit(h, "Horn", Foundry.Rod("thorn horn" + s, 8, 0.48f, 0f, P(0f, -0.3f, 0.1f), P(s * 0.45f, 0.9f, 0.35f), P(s * 1.15f, 2.1f, 0.1f), P(s * 1.35f, 3.3f, -0.9f), P(s * 0.95f, 4f, -2.1f)), thorn);
            for (int k = 0; k < 3; k++) Bit(h, "Collar", Foundry.Lathe("thorn collar" + k, 9, new Vector2(-0.14f, 0.36f - 0.04f * k), new Vector2(0.04f, 0.6f - 0.07f * k), new Vector2(0.16f, 0.38f - 0.04f * k)), shell, P(s * (0.12f + 0.2f * k), 0.2f + 0.42f * k, 0.2f + 0.06f * k), P(-90f, 0f, s * -20f));
            for (int k = 0; k < 3; k++) Bit(h, "Spur", Foundry.Rod("thorn spur" + s, 6, 0.15f, 0f, Vector3.zero, P(s * 0.4f, 0.12f, 0.1f), P(s * 0.75f, 0.5f, 0.05f)), thorn, P(s * (0.75f + 0.3f * k), 1.15f + 0.6f * k, 0.25f - 0.2f * k)).localScale = Vector3.one * (1f - 0.2f * k);
            Kitbash.Join(h);
            return h;
        }

        /// <summary>Six thorned plates shut over the heart, three a side, each hinged on the end of a rib and lapping the next.</summary>
        void BuildPlates()
        {
            for (int i = 0; i < Plates; i++)
            {
                float s = i < 3 ? -1f : 1f; int row = i % 3;
                // One side's lap over the other's, so that they meet in a slant and not in a line down the middle.
                float w = 1.75f - row * 0.16f + (s < 0f ? 0.12f : -0.1f);
                Transform p = Joint(trunk, "Breastplate", P(s * (1.62f - row * 0.1f), -0.2f - row * 0.72f, -1.6f), P(0f, 0f, s * (row - 1) * 9f));
                Bit(p, "Shell", Foundry.Sheet("thorn plate" + row + s, 9, 5, (u, v) => P(-s * w * u, Mathf.Lerp(-0.62f + 0.34f * u, 0.5f - 0.2f * u, v), -0.95f * Mathf.Sin(u * 1.4f) - 0.14f * (1f - v) - 0.07f * Mathf.Abs(Mathf.Sin(v * 9f))), (u, v) => 0.15f), shell);
                Bit(p, "Lining", Foundry.Sheet("thorn lining" + row + s, 7, 3, (u, v) => P(-s * w * 0.9f * u, Mathf.Lerp(-0.46f + 0.24f * u, 0.36f - 0.12f * u, v), -0.86f * Mathf.Sin(u * 1.4f) + 0.16f), (u, v) => 0.1f), flesh);
                Bit(p, "Keel", Foundry.Rod("thorn plate keel" + row + s, 6, 0.16f, 0.04f, P(0f, 0f, -0.08f), P(-s * w * 0.5f, -0.04f, -0.76f), P(-s * w * 1.02f, -0.12f, -1f)), thorn);
                for (int k = 0; k < 4; k++)
                {
                    float u = 0.18f + 0.22f * k;
                    Bit(p, "Thorn", Foundry.Rod("thorn plate thorn" + s, 6, 0.13f, 0f, Vector3.zero, P(s * 0.06f, 0.04f, -0.45f), P(s * 0.4f, 0.12f, -0.95f)), thorn, P(-s * w * u, 0.02f, -0.92f * Mathf.Sin(u * 1.4f))).localScale = Vector3.one * (0.75f - 0.1f * k + 0.2f * Mathf.Sin(i * 2f + k));
                }
                Bit(p, "Knuckle", Foundry.Lathe("thorn plate knuckle", 9, new Vector2(-0.5f, 0.12f), new Vector2(-0.34f, 0.24f), new Vector2(0.34f, 0.24f), new Vector2(0.5f, 0.12f)), thorn, default, P(90f, 0f, 0f));
                Kitbash.Join(p);
                plates[i] = Bones.Bend(p, Vector3.up * -s, -4f, 122f, 1.7f, 0.5f);
            }
        }

        /// <summary>
        /// A lit organ, not a lamp: dim lobes clutched round a bright middle, vessels that run from it back into the hollow, and
        /// strands of muscle across the front of it.
        /// </summary>
        void BuildHeart()
        {
            Heart("Heart", 48, Ember, 0.3f, HeartAt.z);
            organ = Joint(trunk, "Heart Seat", HeartAt);
            Ride(Core, organ);
            Mesh lobe = Foundry.Lathe("thorn lobe", 9, new Vector2(-0.42f, 0.02f), new Vector2(-0.33f, 0.17f), new Vector2(-0.08f, 0.27f), new Vector2(0.24f, 0.23f), new Vector2(0.48f, 0.04f));
            for (int k = 0; k < 7; k++)
            {
                float a = k * Tunnel.TwoPi / 7f + 0.2f * Mathf.Sin(k * 3f), r = 0.42f + 0.07f * Mathf.Sin(k * 2.1f);
                Bit(Core.T, "Lobe", lobe, Look.Glow(Color.Lerp(Deep, Ember, 0.12f * (k % 3)), 0.7f), Forge.Polar(a, r, 0.12f + 0.05f * (k % 2)), P(Mathf.Sin(a) * -28f, Mathf.Cos(a) * 28f, 0f)).localScale = Vector3.one * (0.9f + 0.28f * Mathf.Sin(k * 1.7f));
                Bit(Core.T, "Vessel", Foundry.Rod("thorn vessel" + k, 5, 0.1f, 0.05f, Forge.Polar(a + 0.4f, 0.4f, 0.15f), Forge.Polar(a + 0.6f, 0.75f, 0.1f), Forge.Polar(a + 0.45f, 1.05f, 0.45f)), Look.Glow(Deep, 0.55f));
                if (k % 2 == 0) Lamp(Core.T, Foundry.Rod("thorn vein" + k, 5, 0.075f, 0.015f, Forge.Polar(a, 0.12f, -0.28f), Forge.Polar(a + 0.15f, 0.42f, -0.24f), Forge.Polar(a + 0.05f, 0.72f, 0f)), Vector3.zero);
            }
            for (int k = 0; k < 4; k++)
            {
                float a = 0.5f + k * 1.45f;
                Bit(organ, "Strand", Foundry.Rod("thorn strand" + k, 6, 0.13f, 0.05f, Forge.Polar(a, 1.2f, 0f), Forge.Polar(a + 0.3f, 0.75f, -0.38f), Forge.Polar(a + 0.9f, 0.55f, -0.42f), Forge.Polar(a + 1.5f, 1.05f, -0.1f)), dark);
            }
            Kitbash.Join(organ);
        }

        /// <summary>What draws the plates back and holds the jaws: strands from one bone to the next. They are aimed last of all.</summary>
        void BuildSinews()
        {
            for (int i = 0; i < Plates; i++)
            {
                float s = i < 3 ? -1f : 1f; int row = i % 3;
                Sinew(Joint(trunk, "Sinew", P(s * 2.25f, -0.15f - row * 0.72f, -0.85f)), Joint(plates[i].T, "Sinew", P(-s * 0.55f, 0f, -0.42f)), 0.85f, 0.15f);
            }
            foreach (Limb l in limbs)
                for (int s = -1; s <= 1; s += 2)
                    Sinew(Joint(l.Upper.T, "Sinew", P(s * 0.46f, 0.1f, 0.85f)), Joint(l.Lower.T, "Sinew", P(s * 0.42f, -0.08f, 0.8f)), 0.78f, 0.13f);
        }

        void Sinew(Transform a, Transform b, float length, float thick)
        {
            Mesh strand = Foundry.Rod("thorn sinew" + length, 6, thick, thick * 0.55f, Vector3.zero, P(0f, thick * 0.5f, length * 0.5f), P(0f, 0f, length));
            Bit(a, "Strand", strand, flesh);
            Bit(b, "Strand", strand, flesh);
            Bones.Push(a, b);
        }

        /// <summary>The face under the hood: a long eyeless wedge, looking along +z, with four mouthparts that never stop working.</summary>
        void BuildHead()
        {
            Transform turn = Joint(trunk, "Neck", P(0f, 1.05f, -0.9f), P(9f, 180f, 0f)), head = Joint(turn, "Head", Vector3.zero), h = Joint(head, "Skull", Vector3.zero);
            Bit(h, "Nape", Foundry.Rod("thorn nape", 9, 0.75f, 0.62f, P(0f, 0f, -0.9f), P(0f, 0.08f, -0.2f), P(0f, 0f, 0.4f)), flesh);
            Bit(h, "Skull", Foundry.Hull("thorn skull", Rib(-0.35f, 1.5f, 0.9f, 0.3f, 0.05f), Rib(0.35f, 1.75f, 1.1f, 0.38f, 0.08f), Rib(1.1f, 1.15f, 0.85f, 0.28f, 0.03f), Rib(1.9f, 0.66f, 0.55f, 0.19f, -0.08f), Rib(2.45f, 0.24f, 0.24f, 0.08f, -0.24f)), hide);
            Of("AstroEagle_Cockpit_Base_1", shell).Fill(0.9f, 0.36f, 2.3f).Put(h, P(0f, 0.55f, 0.75f), P(10f, 0f, 0f));
            Bit(h, "Nose thorn", Foundry.Rod("thorn nose", 7, 0.24f, 0f, P(0f, 0.4f, 1.2f), P(0f, 0.75f, 1.75f), P(0.05f, 1.5f, 2.1f)), thorn);
            for (int s = -1; s <= 1; s += 2)
            {
                Of("MeteorMantis_Shell", shell).Fill(0.95f, 0.34f, 1.7f).Mirror(s < 0).Put(h, P(s * 0.68f, 0.3f, 0.45f), P(0f, s * -8f, s * -48f));
                Bit(h, "Cheek thorn", Foundry.Rod("thorn cheek" + s, 7, 0.2f, 0f, P(s * 0.75f, 0f, 0.1f), P(s * 1.2f, 0.02f, 0.15f), P(s * 1.65f, 0.25f, -0.35f)), thorn);
                // Rows of pits where eyes would be; it smells you.
                for (int k = 0; k < 3; k++) Bit(h, "Pit", Foundry.Lathe("thorn pit", 7, new Vector2(0.1f, 0.02f), new Vector2(-0.02f, 0.05f), new Vector2(-0.06f, 0.1f), new Vector2(0.06f, 0.13f)), dark, P(s * (0.62f - 0.13f * k), 0.12f - 0.03f * k, 1f + 0.32f * k), P(0f, 180f + s * 64f, 0f)).localScale = Vector3.one * (1f - 0.18f * k);
            }
            Kitbash.Join(h);
            for (int i = 0; i < palps.Length; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f; int k = i / 2;
                Transform q = Joint(head, "Mouthpart", P(s * (0.5f - 0.2f * k), -0.28f, 0.75f + 0.5f * k), P(22f, 0f, 0f));
                Bit(q, "Hook", Foundry.Rod("thorn hook" + k + s, 7, 0.2f - 0.05f * k, 0f, P(0f, 0f, -0.15f), P(s * 0.2f, -0.08f, 0.45f), P(s * 0.05f, -0.2f, 1f), P(-s * 0.22f, -0.3f, 1.35f)), thorn);
                Bit(q, "Root", Foundry.Lathe("thorn hook root", 8, new Vector2(-0.25f, 0.12f), new Vector2(0f, 0.27f), new Vector2(0.3f, 0.15f)), flesh);
                Kitbash.Join(q);
                palps[i] = Bones.Bend(q, Vector3.up * s, -10f, 40f, 2.6f, 0.6f);
            }
            neck = Bones.Bend(turn, Vector3.up, -24f, 24f, 1.4f, 0.9f);
            nod = Bones.Bend(head, Vector3.right, -16f, 20f, 1.5f, 0.9f);
        }

        /// <summary>The brood sac: nine segments that swell and then taper, reared up behind her and leaning over to one side.</summary>
        void BuildBrood()
        {
            var links = new Transform[Sacs];
            Transform on = trunk;
            for (int k = 0; k < Sacs; k++)
            {
                Transform l = links[k] = Joint(on, "Sac", k == 0 ? P(0f, 1.1f, 4.9f) : P(0f, 0f, SacLong), P(k < 4 ? 5f : -13f, 7f, 0f));
                if (k == 0) l.localRotation = Quaternion.LookRotation(P(0.18f, 0.72f, 0.65f), Vector3.back);
                float w = SacWide[k], next = k + 1 < Sacs ? SacWide[k + 1] : 0.35f;
                Bit(l, "Segment", Foundry.Hull("thorn sac" + k, Rib(-0.2f, w * 0.82f, w * 0.76f, w * 0.25f), Rib(0.45f, w, w * 0.92f, w * 0.3f), Rib(1.05f, Mathf.Lerp(w, next, 0.5f), Mathf.Lerp(w, next, 0.5f) * 0.9f, w * 0.26f), Rib(SacLong + 0.15f, next * 0.8f, next * 0.74f, next * 0.24f)), k % 2 == 0 ? hide : dark);
                // Scutes down the back of it, lapped like slates, and a thorn on each.
                for (int q = -1; q <= 1; q++)
                {
                    float a = (90f + q * 50f) * Mathf.Deg2Rad;
                    Of("MeteorMantis_Shell", shell).Fill(w * 0.62f, w * 0.16f + 0.1f, 1.75f).Put(l, P(Mathf.Cos(a) * w * 0.47f, Mathf.Sin(a) * w * 0.43f, 0.6f), P(8f, 180f, q * 50f));
                    Bit(l, "Thorn", Foundry.Rod("thorn sac thorn", 6, 0.2f, 0f, Vector3.zero, P(0f, 0.55f, 0.2f), P(0f, 1f, 0.85f)), thorn, P(Mathf.Cos(a) * w * 0.48f, Mathf.Sin(a) * w * 0.44f, 0.5f), P(0f, 0f, q * 50f)).localScale = Vector3.one * (0.45f + 0.24f * w * (0.7f + 0.5f * Mathf.Abs(Mathf.Sin(k * 1.9f + q))));
                }
                if (k == Sacs - 1) Bit(l, "Sting", Foundry.Rod("thorn sting", 7, 0.26f, 0f, P(0f, 0f, 1.1f), P(0f, 0.15f, 2f), P(0f, 0.9f, 3.1f)), thorn);
                Kitbash.Join(l);
                on = l;
            }
            brood = Bones.String(links, 1f, 0.75f, 0.12f);
            brood.Swim = P(1.6f, 2.4f, 0f); brood.Beats = 0.2f; brood.Waves = 0.5f;
        }

        // ---------------------------------------------------------------- limbs

        /// <summary>
        /// One limb: a ball of muscle in the shoulder, a thigh and a shin each half as long as the way to the ring, a wrist that turns any
        /// way, and on it a skull that is all jaw. Everything runs along +z; +y is the outer side.
        /// </summary>
        void BuildLimb(int i)
        {
            float a = LimbAt[i] * Mathf.Deg2Rad;
            Limb l = limbs[i] = new Limb { Rest = Tunnel.Wrap(a), Lane = Tunnel.Wrap(a), Seed = i * 1.7f, Out = Forge.Polar(a, 1f) };
            Vector3 seat = P(l.Out.x * 2.6f, l.Out.y * 1.75f + 0.1f, 0.5f);
            Transform cup = Joint(trunk, "Socket", seat);
            cup.localRotation = Quaternion.LookRotation(l.Out + P(0f, 0f, 0.25f), Vector3.back);
            Bit(cup, "Cup", Foundry.Lathe("thorn cup", 12, new Vector2(-0.9f, 0.7f), new Vector2(-0.2f, 1.12f), new Vector2(0.2f, 1.08f), new Vector2(0.32f, 0.86f), new Vector2(0f, 0.7f)), shell);
            for (int k = 0; k < 5; k++)
            {
                float round = k * Tunnel.TwoPi / 5f + i;
                Bit(cup, "Cup thorn", Foundry.Rod("thorn cup thorn", 5, 0.15f, 0f, Vector3.zero, P(0f, 0.3f, 0.25f), P(0f, 0.45f, 0.75f)), thorn, Forge.Polar(round, 1f), P(0f, 0f, round * Mathf.Rad2Deg - 90f));
            }
            Kitbash.Join(cup);

            Transform upper = Joint(trunk, "Thigh", seat), lower = Joint(upper, "Shin", P(0f, 0f, Bone)), hand = Joint(lower, "Wrist", P(0f, 0f, Bone));
            Bit(upper, "Shoulder", Foundry.Lathe("thorn shoulder", 10, new Vector2(-0.75f, 0.2f), new Vector2(-0.4f, 0.74f), new Vector2(0.2f, 0.84f), new Vector2(0.8f, 0.6f)), flesh);
            Bit(upper, "Thigh", Foundry.Hull("thorn thigh", Rib(0.3f, 0.7f, 0.8f, 0.24f), Rib(1.4f, 1.05f, 1.35f, 0.36f, 0.05f), Rib(3.2f, 1f, 1.25f, 0.34f, 0.08f), Rib(5.6f, 0.72f, 0.85f, 0.25f, 0.02f), Rib(7.5f, 0.62f, 0.66f, 0.2f)), hide);
            Of("MeteorMantis_Arm", dark).Fill(0.7f, 0.7f, 4.6f).Put(upper, P(0f, -0.5f, 3.2f));
            Of("CraizanStar_Armor1", shell).Fill(1.35f, 0.5f, 3.2f).Put(upper, P(0f, 0.62f, 2.1f), P(2f, 180f, 0f));
            Of("SpaceExcalibur_Armor_02", shell).Fill(0.4f, 1f, 3f).Put(upper, P(0f, 0.4f, 5.3f), P(3f, 180f, 90f));
            for (int k = 0; k < 6; k++)
                Bit(upper, "Thorn", Foundry.Rod("thorn limb thorn", 6, 0.2f, 0f, Vector3.zero, P(0f, 0.5f, 0.12f), P(0f, 0.95f, 0.6f)), thorn, P(0.14f * Mathf.Sin(k * 2.4f), 0.68f - 0.045f * k, 1.1f + k * 1.08f), P(0f, 0f, 16f * Mathf.Sin(k * 2.4f))).localScale = Vector3.one * (0.75f + 0.5f * Mathf.Abs(Mathf.Sin(k * 1.9f + i)));
            Bit(lower, "Knee", Foundry.Lathe("thorn knee", 11, new Vector2(-0.62f, 0.28f), new Vector2(-0.42f, 0.6f), new Vector2(-0.12f, 0.5f), new Vector2(0.12f, 0.5f), new Vector2(0.42f, 0.6f), new Vector2(0.62f, 0.28f)), thorn, default, P(0f, 90f, 0f));
            Bit(lower, "Knee thorn", Foundry.Rod("thorn knee thorn", 7, 0.34f, 0f, P(0f, 0.2f, 0f), P(0f, 0.85f, -0.4f), P(0f, 1.2f, -1.4f)), thorn);
            Bit(lower, "Shin", Foundry.Hull("thorn shin", Rib(0.2f, 0.62f, 0.66f, 0.2f), Rib(1.3f, 0.9f, 1.12f, 0.32f, -0.05f), Rib(3.4f, 0.72f, 0.86f, 0.25f), Rib(6.2f, 0.46f, 0.52f, 0.16f), Rib(7.5f, 0.54f, 0.54f, 0.17f)), hide);
            Of("SpaceSphinx_ShieldPlate", shell).Fill(1.05f, 0.4f, 2.7f).Put(lower, P(0f, 0.46f, 1.9f), P(4f, 180f, 0f));
            Of("StriderOx_Arm", dark).Fill(0.5f, 0.6f, 3.4f).Put(lower, P(0f, -0.34f, 2.9f));
            for (int s = -1; s <= 1; s += 2) Bit(lower, "Tendon", Foundry.Rod("thorn tendon" + s, 6, 0.17f, 0.12f, P(s * 0.4f, -0.2f, 1.2f), P(s * 0.36f, -0.12f, 4.2f), P(s * 0.3f, 0f, 7.6f)), flesh);
            for (int k = 0; k < 5; k++)
                Bit(lower, "Thorn", Foundry.Rod("thorn shin thorn", 6, 0.16f, 0f, Vector3.zero, P(0f, 0.36f, -0.1f), P(0f, 0.75f, -0.5f)), thorn, P(0.1f * Mathf.Sin(k * 2f), 0.45f - 0.05f * k, 2.9f + k * 0.92f)).localScale = Vector3.one * (1.1f - 0.13f * k);
            Bit(lower, "Cuff", Foundry.Lathe("thorn cuff", 10, new Vector2(6.7f, 0.3f), new Vector2(7f, 0.52f), new Vector2(7.5f, 0.58f), new Vector2(7.62f, 0.4f)), shell);

            l.Stump = hand;
            BuildJaws(l, hand, JawSize[i]);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            l.Arm = Bones.Arm(upper, lower, hand, 3f, 0.85f);
            l.Arm.Elbow = l.Out + P(0f, 0f, 0.8f);

            l.Part = WeakPoint("Jaws " + (i + 1), a, 0.34f, 16, Ember, 0.85f, -4f, 1.1f);
            l.Part.Form = 1;
            Ride(l.Part, l.Throat);
            Guard(new Gaping(_ => l.Upper.Angle > 22f), l.Part);
            l.Part.T.localScale = Vector3.one * (JawSize[i] * Size);
            // The throat: a fold of wet muscle with the light well down inside it.
            Lamp(l.Part.T, Foundry.Lathe("thorn gullet", 9, new Vector2(-0.3f, 0.02f), new Vector2(-0.18f, 0.2f), new Vector2(0.1f, 0.3f), new Vector2(0.4f, 0.12f)), P(0f, 0f, 0.05f));
            for (int k = 0; k < 4; k++)
            {
                float x = k % 2 * 2 - 1, y = k / 2 * 2 - 1;
                Lamp(l.Part.T, Foundry.Rod("thorn gullet vein" + k, 5, 0.08f, 0.015f, P(0.2f * x, 0.16f * y, 0f), P(0.3f * x, 0.3f * y, 0.5f), P(0.2f * x, 0.5f * y, 1.05f)), Vector3.zero);
            }
            for (int k = 0; k < 3; k++) Bit(l.Part.T, "Fold", Foundry.Lathe("thorn gullet fold" + k, 10, new Vector2(-0.1f, 0.44f - 0.05f * k), new Vector2(0.02f, 0.32f - 0.05f * k), new Vector2(0.14f, 0.44f - 0.05f * k)), flesh, P(0f, 0f, 0.35f - 0.28f * k));
        }

        /// <summary>The skull on a limb's end: a short keeled cranium, and two long uneven jaws that hinge on knuckles you can see.</summary>
        void BuildJaws(Limb l, Transform hand, float size)
        {
            Transform head = l.Head = Joint(hand, "Jaws", Vector3.zero);
            head.localScale = Vector3.one * size;
            Transform b = Joint(head, "Cranium", Vector3.zero);
            Bit(b, "Cranium", Foundry.Hull("thorn cranium", Rib(-0.35f, 0.5f, 0.52f, 0.17f), Rib(0.25f, 0.95f, 1f, 0.32f, 0.04f), Rib(0.8f, 1.12f, 1.12f, 0.36f, 0.03f), Rib(1.15f, 0.9f, 0.62f, 0.2f)), hide);
            Of("CraizanStar_Armor2", shell).Fill(1.1f, 0.4f, 1.7f).Put(b, P(0f, 0.55f, 0.35f), P(-12f, 180f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(b, "Knuckle", Foundry.Lathe("thorn jaw knuckle", 9, new Vector2(-0.18f, 0.2f), new Vector2(0f, 0.34f), new Vector2(0.18f, 0.2f)), thorn, P(s * 0.55f, 0f, 0.95f), P(0f, 90f, 0f));
                Bit(b, "Back thorn", Foundry.Rod("thorn back" + s, 7, 0.19f, 0f, P(s * 0.3f, 0.35f, 0.2f), P(s * 0.62f, 0.75f, -0.2f), P(s * 0.75f, 0.95f, -1.1f)), thorn);
            }
            Kitbash.Join(b);

            Transform u = Joint(head, "Upper jaw", P(0f, 0.12f, 0.95f)), d = Joint(head, "Lower jaw", P(0f, -0.16f, 0.95f));
            Bit(u, "Jaw", Foundry.Hull("thorn upper jaw", Rib(-0.35f, 0.8f, 0.5f, 0.17f, 0.12f), Rib(0.4f, 1.02f, 0.72f, 0.24f, 0.22f), Rib(1.4f, 0.76f, 0.56f, 0.19f, 0.26f), Rib(2.4f, 0.46f, 0.4f, 0.14f, 0.14f), Rib(3.05f, 0.2f, 0.2f, 0.07f, -0.08f)), shell);
            Bit(u, "Beak", Foundry.Rod("thorn beak", 7, 0.17f, 0f, P(0f, 0.02f, 2.8f), P(0f, -0.06f, 3.2f), P(0f, -0.5f, 3.4f)), thorn);
            Bit(u, "Keel", Foundry.Rod("thorn jaw keel", 6, 0.16f, 0.04f, P(0f, 0.5f, 0f), P(0f, 0.62f, 1f), P(0f, 0.38f, 2.4f)), thorn);
            Bit(u, "Palate", Foundry.Hull("thorn palate", Rib(-0.2f, 0.6f, 0.2f, 0.07f), Rib(1.2f, 0.52f, 0.2f, 0.07f, 0.04f), Rib(2.4f, 0.24f, 0.14f, 0.05f)), flesh, P(0f, -0.08f, 0f));
            Bit(d, "Jaw", Foundry.Hull("thorn lower jaw", Rib(-0.35f, 0.7f, 0.44f, 0.15f, -0.1f), Rib(0.5f, 0.88f, 0.54f, 0.18f, -0.18f), Rib(1.6f, 0.56f, 0.4f, 0.14f, -0.14f), Rib(2.6f, 0.26f, 0.24f, 0.09f, 0.02f)), hide);
            Bit(d, "Hook", Foundry.Rod("thorn chin hook", 7, 0.14f, 0f, P(0f, 0f, 2.4f), P(0f, 0.06f, 2.75f), P(0f, 0.45f, 2.95f)), thorn);
            Bit(d, "Floor", Foundry.Hull("thorn jaw floor", Rib(-0.2f, 0.52f, 0.2f, 0.07f), Rib(1f, 0.44f, 0.2f, 0.07f), Rib(2.1f, 0.18f, 0.12f, 0.04f)), flesh, P(0f, 0.06f, 0f));
            for (int k = 0; k < 3; k++) Bit(d, "Chin thorn", Foundry.Rod("thorn chin", 6, 0.13f, 0f, Vector3.zero, P(0f, -0.3f, 0f), P(0f, -0.55f, -0.4f)), thorn, P(0f, -0.36f + 0.03f * k, 0.5f + k * 0.6f)).localScale = Vector3.one * (1.1f - 0.2f * k);
            Mesh tooth = Foundry.Rod("thorn tooth", 5, 0.085f, 0f, P(0f, 0.08f, 0f), P(0f, -0.2f, 0.04f), P(0f, -0.46f, -0.1f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 7; k++) Bit(u, "Tooth", tooth, thorn, P(s * (0.43f - 0.05f * k), -0.02f, 0.5f + k * 0.37f), P(0f, 0f, s * 8f)).localScale = Vector3.one * (0.6f + 0.7f * Mathf.Abs(Mathf.Sin(k * 2.2f + 0.8f)));
                for (int k = 0; k < 6; k++) Bit(d, "Tooth", tooth, thorn, P(s * (0.34f - 0.045f * k), 0f, 0.66f + k * 0.35f), P(180f, 0f, s * -8f)).localScale = Vector3.one * (0.5f + 0.6f * Mathf.Abs(Mathf.Sin(k * 1.9f + 0.3f)));
            }
            Kitbash.Join(u);
            Kitbash.Join(d);
            l.Upper = Bones.Bend(u, Vector3.left, -2f, 50f, 3.4f, 0.75f);
            l.Lower = Bones.Bend(d, Vector3.right, -2f, 40f, 3.1f, 0.75f);
            l.Throat = Joint(head, "Throat", P(0f, -0.02f, 1f));
            l.Tip = Joint(head, "Tip", P(0f, 0f, 3.4f));
        }

        /// <summary>Her young: shut shells the size of a ship, clustered under her belly on their stalks.</summary>
        void BuildYoung(int i)
        {
            float x = (i - 2.5f) * 0.72f, size = 0.62f + 0.2f * Mathf.Abs(Mathf.Sin(i * 2.6f + 1f));
            Shell y = young[i] = new Shell();
            Transform t = y.T = Joint(trunk, "Young", P(x, -2.35f + 0.09f * x * x, 0.1f + 0.75f * (i % 2)), P(8f, 180f + x * 14f, x * 9f)), b = Joint(t, "Under shell", P(0f, -0.95f, 0f)), lid = Joint(b, "Lid", P(0f, 0f, -0.75f));
            t.localScale = Vector3.one * size;
            Bit(t, "Stalk", Foundry.Rod("thorn stalk", 6, 0.2f, 0.12f, P(0f, 0.5f, 0f), P(0.08f, 0f, -0.1f), P(0f, -0.6f, 0f)), flesh);
            Bit(b, "Belly", Foundry.Hull("thorn young belly", Rib(-0.85f, 0.7f, 0.3f, 0.1f), Rib(0f, 1.25f, 0.5f, 0.17f, -0.08f), Rib(0.8f, 0.7f, 0.32f, 0.11f), Rib(1.15f, 0.2f, 0.12f, 0.04f, 0.06f)), dark);
            Bit(lid, "Back", Foundry.Hull("thorn young back", Rib(-0.1f, 0.85f, 0.4f, 0.14f), Rib(0.65f, 1.4f, 0.78f, 0.26f, 0.1f), Rib(1.4f, 0.95f, 0.55f, 0.18f, 0.05f), Rib(1.95f, 0.16f, 0.12f, 0.04f, -0.06f)), shell, P(0f, 0.24f, 0f));
            for (int k = 0; k < 4; k++) Bit(lid, "Thorn", Foundry.Rod("thorn young thorn", 5, 0.1f, 0f, Vector3.zero, P(0f, 0.25f, -0.05f), P(0f, 0.45f, -0.35f)), thorn, P(0.1f * (k % 2 * 2 - 1), 0.66f - 0.05f * Mathf.Abs(k - 1), 0.15f + 0.42f * k));
            Kitbash.Join(lid);
            for (int s = 0; s < 2; s++)
            {
                float side = s * 2 - 1;
                Transform g = Joint(b, "Legs", P(side * 0.5f, -0.1f, 0f));
                for (int k = -1; k <= 1; k++) Bit(g, "Leg", Foundry.Rod("thorn young leg" + k + s, 5, 0.1f, 0f, Vector3.zero, P(side * 0.55f, 0.35f, 0.3f * k), P(side * 1.15f, -0.5f, 0.6f * k)), thorn, P(0f, 0f, k * 0.38f));
                Kitbash.Join(g);
                y.Legs[s] = Bones.Bend(g, Vector3.forward * -side, -30f, 130f, 2.6f, 0.55f);
                y.Legs[s].Snap(118f);       // folded away under it
            }
            Kitbash.Join(b, lid, y.Legs[0].T, y.Legs[1].T);
            y.Sway = Bones.Bend(t, Vector3.forward, -24f, 24f, 1.3f, 0.3f);
            y.Lid = Bones.Bend(lid, Vector3.left, -1f, 46f, 2.8f, 0.4f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            clock += dt;
            heave.Tick(dt);
            bool dying = State != St.Fight && State != St.Intro;
            if (Form == 1 || dying) CoreOpen = !dying && breathing && !JawsLeft;
            rattle = Mathf.MoveTowards(rattle, 0f, dt * 0.7f);
            for (int i = 0; i < palps.Length; i++) palps[i].Aim = 8f + 12f * Mathf.Sin(clock * 3.1f - i * 1.1f) + heave.Mix(0f, 18f, -10f);
            Core.T.localScale = Vector3.one * Size * (1f + 0.13f * Mathf.Pow(Mathf.Abs(Mathf.Sin(clock * (CoreOpen ? 3.2f : 1.7f))), 6f));
            if (dying) { PoseDeath(dt); return; }
            if (Form == 2) return;
            for (int i = 0; i < Plates; i++)
            {
                int row = i % 3;
                plates[i].Aim = CoreOpen ? 98f - row * 11f + 7f * Mathf.Sin(clock * 3.2f - row * 0.5f + (i < 3 ? 0f : 0.3f)) : 3f + 4f * Mathf.Sin(clock * 1.7f - row * 0.7f) + heave.Mix(0f, -4f, 34f);
            }
            for (int i = 0; i < Young; i++)
            {
                young[i].Sway.Aim = 7f * Mathf.Sin(clock * 1.2f + i * 1.3f) + rattle * 13f * Mathf.Sin(clock * 21f + i * 2f);
                young[i].Lid.Aim = rattle * (14f + 10f * Mathf.Sin(clock * 17f + i));
            }
            PoseBody(dt);
        }

        void PoseBody(float dt)
        {
            float step = Mathf.Max(dt, 0.0001f);
            Vector3 lunge = Vector3.zero;
            foreach (Limb l in limbs)
            {
                l.Blow.Tick(dt);
                if (l.Part.Alive) lunge += Forge.Polar(l.Lane, 1f) * l.Blow.Mix(0f, -0.35f, 0.7f) + Vector3.back * l.Blow.Mix(0f, -0.7f, 1.5f);
            }
            lunge = Vector3.ClampMagnitude(lunge, 2.2f);
            // She rocks from limb to limb as a thing does that hangs by them, and goes with every blow.
            float sway = Mathf.Sin(clock * 0.62f);
            keel.Shift = P(0.45f * sway, 0.2f * Mathf.Sin(clock * 1.24f + 0.5f) + heave.Mix(0f, 0.6f, -0.4f), heave.Mix(0f, 1f, -1f)) + lunge;
            keel.Lean = P(heave.Mix(0f, 13f, -11f) + lunge.y * 5f, lunge.x * -5f, -4f * sway);

            Vector3 mark = PlayerReady ? G.Player.Position : Vector3.zero, to = trunk.InverseTransformPoint(mark) - neck.T.localPosition;
            look = Mathf.SmoothDamp(look, Mathf.Clamp(-Mathf.Atan2(to.x, -to.z) * Mathf.Rad2Deg, -22f, 22f), ref lookRate, 0.35f, 70f, step);
            dip = Mathf.SmoothDamp(dip, Mathf.Clamp(-Mathf.Atan2(to.y, -to.z) * Mathf.Rad2Deg, -12f, 14f), ref dipRate, 0.4f, 60f, step);
            neck.Aim = look;
            nod.Aim = dip + heave.Mix(0f, -10f, 12f);
            brood.Bend = P(heave.Mix(0f, 24f, -46f) + 7f * Mathf.Sin(clock * 0.45f) - 6f * rattle * Mathf.Sin(clock * 9f), 12f * Mathf.Sin(clock * 0.33f), 0f);
            foreach (Limb l in limbs) PoseLimb(l, dt);
        }

        /// <summary>
        /// At rest the knees stand high and the jaws hang before her, weaving. To strike, the limb swings round over your lane, draws right
        /// back, and goes out straight.
        /// </summary>
        void PoseLimb(Limb l, float dt)
        {
            float wave = clock * 0.95f - l.Seed;
            if (!l.Part.Alive)
            {
                // The stump is drawn up against her and twitches.
                l.Arm.Reach = l.Out * (4.2f + 0.2f * Mathf.Sin(wave)) + P(0f, 0f, 0.6f + 0.5f * Mathf.Max(0f, Mathf.Sin(clock * 7f + l.Seed)) * Mathf.Max(0f, Mathf.Sin(wave * 1.3f)));
                return;
            }
            l.Swing = Mathf.MoveTowards(l.Swing, l.Hunting ? 1f : 0f, dt * (l.Hunting ? 2.2f : 1.3f));
            float a = l.Rest + Tunnel.Delta(l.Rest, l.Lane) * Tunnel.EaseInOut(l.Swing);
            Vector3 way = Forge.Polar(a, 1f), round = P(-way.y, way.x, 0f);
            Vector3 rest = way * (5.9f + 0.35f * Mathf.Sin(wave)) + round * (0.55f * Mathf.Sin(wave * 0.7f + 1f)) + Vector3.back * (4.7f + 0.4f * Mathf.Sin(wave * 1.3f + 0.6f));
            Vector3 drawn = way * 5f + Vector3.back * 2.4f, struck = trunk.InverseTransformPoint(Tunnel.Ring(l.Lane) + Vector3.forward * 3.4f);
            l.Arm.Reach = l.Blow.Mix(rest, drawn, struck);
            float open = l.Gape + (l.Gape > 0.9f ? 0.05f * Mathf.Sin(clock * 15f) : 0f);
            l.Upper.Aim = Mathf.Lerp(4f + 4f * Mathf.Sin(wave * 2.1f), 48f, open);
            l.Lower.Aim = Mathf.Lerp(2f + 3f * Mathf.Sin(wave * 2.1f + 0.4f), 38f, open);

            // The wrist holds the jaws on you, steady, but never turns them further off the shin than a wrist goes.
            Vector3 up = trunk.TransformDirection(way), shin = l.Head.parent.forward;
            Vector3 mark = l.Hunting ? Tunnel.Ring(l.Lane) + Vector3.back * 1.5f : PlayerReady ? Vector3.Lerp(Tunnel.Ring(a), G.Player.Position, 0.5f) : Tunnel.Ring(a);
            Quaternion straight = Quaternion.LookRotation(shin, up), at = Quaternion.RotateTowards(straight, Quaternion.LookRotation(mark - l.Head.position, up), 62f);
            l.Held = l.Held == Quaternion.identity ? at : Quaternion.Slerp(l.Held, at, 1f - Mathf.Exp(-(5f + 14f * l.Blow.Blow) * dt));
            l.Held = Quaternion.RotateTowards(straight, l.Held, 70f);
            l.Head.rotation = l.Held;
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int i = 0; i < Young; i++) if (p == pods[i]) { LosePod(i); return; }
            foreach (Limb l in limbs)
            {
                if (l.Part != p) continue;
                // The jaws come off at the wrist, still gaping, and fall away from you: they are as solid as ever. The limb snatches itself back.
                l.Hunting = false;
                if (l.Bite != null) l.Bite.Cut();
                Ride(p, l.Stump);
                Bit(l.Stump, "Wound", Foundry.Lathe("thorn wound", 9, new Vector2(-0.25f, 0.42f), new Vector2(0.05f, 0.46f), new Vector2(0.12f, 0.26f), new Vector2(-0.1f, 0.04f)), flesh);
                Effects.I.Burst(l.Head.position, Deep, 2.2f, 20, false);
                Bones.Shed(l.Head, trunk.TransformDirection(l.Out) * 4f + Vector3.up * 2.5f + Vector3.forward * 9f, 2.6f);
                l.Arm.Hz = 1.5f; l.Arm.Damp = 0.4f;
                l.Arm.Kick(l.Out * 9f + Vector3.forward * 9f);
                keel.Kick(-l.Out * 2f + Vector3.forward * 2f, P(0f, l.Out.x * -40f, l.Out.x * 45f));
            }
            Bones.Jolt(1.1f);
            if (JawsLeft) return;
            breathing = true;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
            Juice.I.Shake(0.6f);
            foreach (Skeleton.Hinge h in plates) h.Kick(380f);
        }

        /// <summary>Half gone: the great horn is torn off at the shoulder, and the brood sac thrashes from then on.</summary>
        protected override void OnHalved()
        {
            Effects.I.Burst(horn.position, Deep, 2.2f, 18, false);
            Bones.Shed(horn, P(5f, 6f, -2f));
            brood.Beats = 0.45f;
            brood.Swim = P(3f, 6f, 0f);
            Bones.Jolt(1.5f);
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>The nearest a limb can come to this angle.</summary>
        static float LaneFor(Limb l, float angle) => Tunnel.Wrap(l.Rest + Mathf.Clamp(Tunnel.Delta(l.Rest, angle), -Swings, Swings));

        /// <summary>The limb nearest to you that isn't at something and can reach you: cut enough of them on one side and that side is out of reach.</summary>
        Limb Hunter()
        {
            if (!PlayerReady) return null;
            Limb best = null;
            float near = Swings + 0.25f;
            foreach (Limb l in limbs)
            {
                float d = Mathf.Abs(Tunnel.Delta(l.Rest, G.Player.Angle));
                if (l.Part.Alive && !l.Busy && d < near) { best = l; near = d; }
            }
            return best;
        }

        /// <summary>
        /// Her own trick. The jaws gape and swing over your lane, then stop following: from there they go out the whole length of the
        /// tunnel and shut on it. All the time they gape they can be shot, and they hang open, winded, when they come back.
        /// </summary>
        IEnumerator Strike(Limb l)
        {
            const float Follows = 0.65f, Rate = 5f;
            l.Busy = l.Hunting = true;
            l.Gape = 1f;
            l.Lane = LaneFor(l, G.Player.Angle);
            l.Blow.Go();
            l.Bite = Bite.Create(G.HazardRoot, l.Lane);
            G.AddHazard(l.Bite);
            for (float t = 0f; t < WindUp + Snap; t += Time.deltaTime)
            {
                if (!l.Part.Alive) yield break;
                if (t < Follows && PlayerReady) l.Bite.Lane = l.Lane = LaneFor(l, l.Lane + Mathf.Clamp(Tunnel.Delta(l.Lane, G.Player.Angle), -Rate * Time.deltaTime, Rate * Time.deltaTime));
                yield return null;
            }
            l.Gape = 0f;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.5f);
            Juice.I.Shake(0.25f);
            Effects.I.Sparks(l.Tip.position, Thorn, 6);
            // Straight back out of the lane; only when it is clear of the ring does it swing home.
            yield return Wait(Clenched + Withdraw);
            l.Hunting = false;
            l.Gape = 0.8f;
            yield return Wait(1f);
            l.Gape = 0f;
            l.Busy = false;
        }

        /// <summary>Every idle pair of jaws gapes and spits seed down its own side and at you; open, they can be shot.</summary>
        IEnumerator Spit(int volleys)
        {
            var with = new List<Limb>();
            foreach (Limb l in limbs) if (l.Part.Alive && !l.Busy) { l.Busy = true; l.Gape = 1f; with.Add(l); }
            if (with.Count == 0) yield break;
            AudioHub.I.Play(Sfx.Warning, 0.4f, 1.1f);
            yield return Wait(0.7f);
            for (int v = 0; v < volleys; v++)
            {
                for (int i = 0; i < with.Count; i++)
                {
                    Limb l = with[i];
                    if (!l.Part.Alive || !PlayerReady || (i + v) % 2 != 0) continue;
                    G.Shots.FireEnemy(l.Tip.position, v % 2 == 0 ? G.Player.Angle + Random.Range(-0.1f, 0.1f) : l.Rest, 13f, 1f);
                    l.Arm.Kick(l.Out * 1.5f + Vector3.forward * 4f);
                }
                yield return Wait(0.45f);
            }
            yield return Wait(0.6f);
            foreach (Limb l in with) { l.Gape = 0f; l.Busy = false; }
        }

        /// <summary>She heaves, the plates start apart, and a crown of thorns flies off them with one way through.</summary>
        IEnumerator Crown()
        {
            heave.Go();
            float gap = PlayerReady ? G.Player.Angle + Random.Range(0.5f, 1.3f) * (Random.value < 0.5f ? 1f : -1f) : Random.value * Tunnel.TwoPi;
            Wave(Thorn, Halved ? 0.8f : 0.95f, 0.96f, 0.42f, gap);
            yield return Wait(0.96f);
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.5f);
            Juice.I.Shake(0.3f);
            yield return Wait(1.3f);
        }

        /// <summary>The shells under her rattle, and wasps come out from among them.</summary>
        IEnumerator Swarm(int count)
        {
            rattle = 1.6f;
            AudioHub.I.Play(Sfx.Warning, 0.35f, 0.7f);
            yield return Wait(0.8f);
            yield return Brood(EnemyKind.Wasp, count, 0.45f, 0.9f);
        }

        protected override IEnumerator Round()
        {
            if (JawsLeft) yield return JawRound();
            else yield return HeartRound();
        }

        IEnumerator JawRound()
        {
            // The more she has lost, the closer her bites come on each other's heels.
            int lost = Lost, bites = 2 + lost / 2;
            for (int i = 0; i < bites && JawsLeft; i++)
            {
                Limb l = Hunter();
                if (l == null) { yield return Wait(0.4f); continue; }
                if (lost >= 2 && i < bites - 1) { StartCoroutine(Strike(l)); yield return Wait(0.95f); }
                else yield return Strike(l);
                yield return Wait(0.3f);
            }
            while (Biting) yield return null;
            if (!JawsLeft) yield break;
            yield return Spit(3 + lost / 2);
            if (!JawsLeft) yield break;
            yield return Wait(0.4f);
            if (Random.value < 0.5f) yield return Crown(); else yield return Swarm(3 + lost / 2);
            yield return Wait(0.5f);
        }

        /// <summary>The plates stand open while she draws breath, then shut, and she fights behind them.</summary>
        IEnumerator HeartRound()
        {
            breathing = true;
            yield return Wait(0.6f);
            yield return SpiralStream(18, 0.36f, 0.08f, 14f, () => organ.position);
            yield return Wait(0.5f);
            yield return RingVolley(14, 62f, 12f);
            yield return AimedBurst(() => organ.position, 4, 0.16f, 17f);
            yield return Wait(1f);
            breathing = false;
            AudioHub.I.Play(Sfx.Hit, 0.8f, 0.4f);
            yield return Wait(0.4f);
            yield return Crown();
            yield return Swarm(4);
            yield return Wait(0.3f);
        }

        /// <summary>She rears and screams for her young; the thorns fly twice.</summary>
        protected override IEnumerator HalfTime()
        {
            rattle = 1.6f;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.45f);
            yield return Crown();
            yield return Crown();
        }

        // ---------------------------------------------------------------- how it ends

        /// <summary>
        /// She folds up round her own heart as a dead spider does, rots to a husk in seconds, and falls to dust; the six shells
        /// that hung under her put out their legs.
        /// </summary>
        protected override IEnumerator Die()
        {
            heave.Go();
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.45f);
            Juice.I.Shake(0.5f);
            foreach (Limb l in limbs) { l.Arm.Hz = 1.1f; l.Arm.Damp = 0.6f; }
            Bones.Jolt(1.4f);
            float shed = 0.9f;
            int next = 0;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                fold = Tunnel.EaseInOut(t / 1.5f);
                rot = Tunnel.EaseInOut((t - 0.5f) / 2f);
                Wither();
                shed -= Time.deltaTime;
                if (shed <= 0f && next < Plates)
                {
                    // The plates drop off her one after another, from the lowest.
                    shed = 0.24f;
                    Transform p = plates[(next % 2) * 3 + 2 - next / 2].T;
                    next++;
                    Effects.I.Burst(p.position, Dust, 1.5f, 12, false);
                    Bones.Shed(p, P(Mathf.Sign(p.localPosition.x) * 2.2f, -1f, -2f), 2.4f);
                    AudioHub.I.Play(Sfx.Hit, 0.5f, 0.4f + 0.05f * next);
                }
                if (Random.value < Time.deltaTime * 22f * rot) Effects.I.Burst(trunk.position + Random.insideUnitSphere * 4f, Dust, Random.Range(1f, 2.2f), 9, false);
                if (loose < 0f && t > 2.1f) Loosen();
                yield return null;
            }
            Core.T.gameObject.SetActive(false);
            for (int i = 0; i < 9; i++) Effects.I.Burst(trunk.position + Random.insideUnitSphere * 3f, Dust, 3f, 16, false);
            AudioHub.I.Play(Sfx.Boom, 0.9f, 0.4f);
            Juice.I.Shake(0.5f);
        }

        /// <summary>Every surface of her goes the colour of old leaves, and the light goes out of them.</summary>
        void Wither()
        {
            foreach ((Material m, Color c, Color glow) in skins)
            {
                m.SetColor("_BaseColor", Color.Lerp(c, new Color(0.05f, 0.045f, 0.03f), rot * 0.92f));
                m.SetColor("_EmissionColor", Color.Lerp(glow, Color.black, rot));
            }
        }

        /// <summary>The young let go of her: from here they are no part of the wreck.</summary>
        void Loosen()
        {
            loose = 0f;
            Transform nest = new GameObject("Young").transform;
            nest.SetParent(transform.parent, false);
            nest.gameObject.AddComponent<Nest>();
            foreach (Shell y in young)
            {
                if (y.T == null || y.Lost) continue;
                y.T.SetParent(nest, true);
                y.Sway.Rest = y.T.localRotation * Quaternion.AngleAxis(-y.Sway.Angle, Vector3.forward);
                y.Sway.Limp = true;
                y.Go = P(y.T.position.x * 0.9f + Random.Range(-0.5f, 0.5f), Random.Range(-0.9f, -0.3f), Random.Range(-1.6f, -0.6f));
            }
            Destroy(nest.gameObject, 3.6f);
        }

        void PoseDeath(float dt)
        {
            foreach (Limb l in limbs)
            {
                l.Arm.Elbow = l.Out + Vector3.back * (0.9f * fold);
                l.Arm.Reach = Vector3.Lerp(l.Out * 5f + Vector3.back * 2f, l.Out * 0.9f + P(0f, -0.6f, -2.6f), fold) + Random.insideUnitSphere * (0.35f * (1f - rot));
            }
            brood.Bend = P(-210f * fold, 0f, 0f);
            brood.Swim = Vector3.zero;
            neck.Aim = 0f; nod.Aim = 20f * fold;
            keel.Lean = P(-20f * fold, 0f, 7f * fold);
            keel.Shift = P(0f, 0.9f * fold - 2.2f * rot, 1.5f * rot);
            Core.T.localScale = Vector3.one * Size * Mathf.Max(0.02f, 1f - rot);
            for (int i = 0; i < Young; i++)
            {
                Shell y = young[i];
                if (y.T == null || y.Lost) continue;
                // They stir while she rots over them, then crack open, stand, and go.
                y.Lid.Aim = (rot > 0.3f ? 9f + 9f * Mathf.Sin(clock * 13f + i * 2f) : 0f) + (loose > 0.3f + 0.1f * i ? 12f : 0f);
                if (loose < 0f) { y.Sway.Aim = rot * 16f * Mathf.Sin(clock * 11f + i * 1.7f); continue; }
                float up = Mathf.Clamp01((loose - 0.12f * i) / 0.6f);
                for (int s = 0; s < 2; s++) y.Legs[s].Aim = Mathf.Lerp(118f, 10f, up) + up * 22f * Mathf.Sin(clock * 15f + i + s * Mathf.PI);
                y.T.position += y.Go * (up * dt) + Vector3.up * (0.4f * dt * Mathf.Sin(clock * 9f + i));
            }
            if (loose >= 0f) loose += dt;
        }
    }
}
