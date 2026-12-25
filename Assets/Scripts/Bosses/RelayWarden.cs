using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What the old sectors' war machines are fitted out with (RSG-T204): an owned warship for the core, and the jointed works hung on it.</summary>
    static class Slipway
    {
        static readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();

        public static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        public static Vector3 Polar(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
        public static Transform Joint(Transform on, string name, Vector3 at = default, Vector3 degrees = default) { Transform t = Smith.Node(on, name, at); t.localRotation = Quaternion.Euler(degrees); return t; }
        public static Kitbash.Job Of(string name, Material m) => Kitbash.Of(name).Coat(m);
        public static Kitbash.Job Works(string name, float shade = 0.4f) => Kitbash.Of(name).Paint(Livery.Grey, new Color(shade, shade * 1.03f, shade * 1.1f), 0f);
        public static Transform Bit(Transform on, string name, Mesh mesh, Material m, Vector3 at = default, Vector3 degrees = default) => MeshKit.Child(on, name, mesh, m, at, degrees).transform;
        public static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);

        /// <summary>Turned round z: pairs of how far along and how far out.</summary>
        public static Mesh Turned(string key, int sides, params float[] zr)
        {
            var line = new Vector2[zr.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(zr[i * 2], zr[i * 2 + 1]);
            return Foundry.Lathe(key, sides, line);
        }

        /// <summary>
        /// A warship with its bow toward you, its paint lifted by tint so it stands out of the dark. Without the pack, a plated hull of the
        /// same width, height and length.
        /// </summary>
        public static Transform Warship(Transform on, string family, int pick, float length, Vector3 size, Color tint, Material hull, Material trim)
        {
            Transform berth = Joint(on, "Warship", Vector3.zero, P(0f, 180f, 0f)), s = Fleet.Make(berth, family, pick, Livery.Grey, length, 1.7f);
            if (s != null)
            {
                foreach (MeshRenderer r in s.GetComponentsInChildren<MeshRenderer>())
                {
                    string key = r.sharedMaterial.name + tint;
                    if (!paints.TryGetValue(key, out Material m) || m == null)
                    {
                        m = paints[key] = new Material(r.sharedMaterial) { name = "slipway " + key };
                        m.SetColor("_BaseColor", tint);
                    }
                    r.sharedMaterial = m;
                }
                return berth;
            }
            float w = size.x, h = size.y, d = size.z;
            string id = family + pick;
            Bit(berth, "Hull", Foundry.Hull("slip hull " + id, Rib(-d * 0.5f, w * 0.5f, h * 0.45f, h * 0.1f), Rib(-d * 0.3f, w * 0.72f, h * 0.7f, h * 0.16f), Rib(d * 0.3f, w * 0.6f, h * 0.62f, h * 0.16f), Rib(d * 0.5f, w * 0.44f, h * 0.4f, h * 0.12f)), hull);
            Bit(berth, "Tower", Foundry.Hull("slip tower " + id, Rib(-d * 0.3f, w * 0.2f, h * 0.24f, 0.2f), Rib(d * 0.1f, w * 0.26f, h * 0.3f, 0.3f), Rib(d * 0.2f, w * 0.18f, h * 0.16f, 0.2f)), trim, P(0f, h * 0.4f, 0f));
            for (int i = -1; i <= 1; i += 2)
            {
                Bit(berth, "Pod", Foundry.Hull("slip pod " + id, Rib(-d * 0.36f, w * 0.12f, h * 0.3f, 0.2f), Rib(0f, w * 0.17f, h * 0.44f, 0.3f), Rib(d * 0.4f, w * 0.12f, h * 0.3f, 0.2f)), trim, P(i * w * 0.41f, 0f, 0f));
                for (int k = 0; k < 4; k++) Of("SpaceExcalibur_Armor_02", k % 2 == 0 ? hull : trim).Fill(0.4f, h * 0.4f, d * 0.2f).Mirror(i < 0).Put(berth, P(i * w * 0.36f, h * 0.06f, d * (0.32f - 0.2f * k)));
            }
            Kitbash.Join(berth);
            return berth;
        }

        /// <summary>A hydraulic ram from a place on one body to a place on another. Make it after the joints it spans.</summary>
        public static void Ram(Skeleton bones, Transform a, Vector3 from, Transform b, Vector3 to, float thick, Material tube, Material rod) => Fitter.Ram(bones, a, from, b, to, thick, tube, rod);

        /// <summary>
        /// One leaf of a crown of armour that shuts over the middle. Its node sits on the rim with y pointing outward; the leaf runs in from
        /// there, domed toward you, and tips out about x.
        /// </summary>
        public static Transform Leaf(Transform on, string key, int of, float angle, float rim, float inner, float dome, float z, Material plate, Material trim, Material steel)
        {
            Transform t = Joint(on, "Leaf", Polar(angle, rim, z), P(0f, 0f, angle * Mathf.Rad2Deg - 90f));
            float half = Mathf.Tan(Mathf.PI / of);
            Vector3 At(float u, float v, float share, float lift)
            {
                float r = Mathf.Lerp(rim, inner, v);
                return P((u * 2f - 1f) * r * half * share, r - rim, -dome * Mathf.Sin(v * Mathf.PI * 0.5f) - lift);
            }
            Bit(t, "Plate", Foundry.Sheet("slip leaf " + key, 3, 5, (u, v) => At(u, v, 0.97f, 0f), (u, v) => 0.16f), plate);
            Bit(t, "Outer plate", Foundry.Sheet("slip leaf outer " + key, 2, 3, (u, v) => At(u, 0.08f + v * 0.5f, 0.74f, 0.12f), (u, v) => 0.12f), trim);
            Bit(t, "Spine", Foundry.Rod("slip leaf spine " + key, 6, 0.13f, 0.05f, At(0.5f, 0f, 1f, 0.12f), At(0.5f, 0.35f, 1f, 0.2f), At(0.5f, 0.7f, 1f, 0.12f), At(0.5f, 0.96f, 1f, 0.03f)), steel);
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(t, "Knuckle", Turned("slip knuckle " + key, 9, -0.18f, 0f, -0.18f, 0.17f, 0.18f, 0.17f, 0.18f, 0f), steel, P(s * rim * half * 0.55f, 0f, 0f), P(0f, 90f, 0f));
                for (int k = 0; k < 3; k++) Bit(t, "Bolt", Turned("slip bolt", 6, 0f, 0f, 0f, 0.07f, 0.07f, 0.06f, 0.07f, 0f), steel, At(0.5f + s * 0.3f, 0.12f + k * 0.17f, 0.97f, 0.14f), P(180f, 0f, 0f));
            }
            Kitbash.Join(t);
            return t;
        }

        /// <summary>A sleeve of light one metre round and one long, standing on y: stretch it between two places with <see cref="Span"/>.</summary>
        public static Mesh Sleeve => MeshKit.Keep("slip sleeve", () => Smith.Membrane(new[] { new Vector2(1f, 0f), new Vector2(1f, 0.5f), new Vector2(1f, 1f) }, 18, 1f, 1, 0f));
        public static Mesh Rod => Turned("slip rod", 10, 0f, 0f, 0f, 1f, 1f, 1f, 1f, 0f);

        public static void Span(Transform sleeve, Vector3 from, Vector3 to, float thick)
        {
            Vector3 d = to - from;
            sleeve.position = from;
            sleeve.rotation = Quaternion.FromToRotation(Vector3.up, d);
            sleeve.localScale = new Vector3(thick, d.magnitude, thick);
        }
    }

    /// <summary>
    /// Stage 1 (RSG-T19, rebuilt in RSG-T204): a hijacked defence platform, a two-decked carrier with a reactor built into the gap between
    /// her decks. Round the reactor turns a geared ring with four gun booms jointed to it. The pods snipe, the collar's ports light and
    /// throw a ring of shots with one gap where they stay dark, and the ring brakes and turns back. With the pods gone the six shutters
    /// over the reactor have to open.
    /// </summary>
    public sealed class RelayWarden : KitBoss
    {
        static readonly Color Orange = new Color(1f, 0.5f, 0.14f), Core1 = new Color(0.25f, 1f, 0.9f), Deck = new Color(1f, 0.78f, 0.42f);
        const int Pods = 4, Ports = 16, Leaves = 6;
        const float RingOut = 2.75f, PortOut = 3.35f;

        sealed class Pod
        {
            public Part Part;
            public Skeleton.Limb Boom;
            public Skeleton.Turret Gun;
            public Transform Cradle, Muzzle;
            public Skeleton.Spring Out;
            public float Firing;
            public bool Gone;
        }

        readonly Pod[] pods = new Pod[Pods];
        readonly MeshRenderer[] ports = new MeshRenderer[Ports];
        readonly Skeleton.Hinge[] leaves = new Skeleton.Hinge[Leaves];
        Skeleton.Float frame;
        Transform body, ring, reactor, backlight;
        Skeleton.Spring lag;
        Material hull, trim, steel, dark, portLit, portDark;
        float turn = 0.38f, spinWas, dish;
        Skeleton.Hinge mast;
        bool dying;

        protected override float Uptime => 0.62f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            hull = Skins.Of(Surface.Plate, new Color(0.3f, 0.33f, 0.38f), 1.8f, 0.04f);
            trim = Skins.Of(Surface.Plate, new Color(0.4f, 0.21f, 0.1f), 1.5f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.44f, 0.46f, 0.5f), 0.9f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.13f, 0.14f, 0.165f), 1.2f, 0.03f);
            portLit = Look.Glow(Orange, 2.4f); portDark = Look.Lit(new Color(0.05f, 0.05f, 0.06f));
            backlight = Around.Backlight(NewNode("Light"), new Color(0.3f, 0.5f, 0.85f), 0.42f, R * 4.4f);

            body = NewNode("Platform");
            // Her two hangar decks stand above and below the middle, to one side of her own centre line.
            Transform ship = Slipway.Warship(body, "VoidWhale", 13, 13f, new Vector3(13f, 7.5f, 10.8f), new Color(3.3f, 3.6f, 4.1f), hull, dark);
            ship.localPosition = new Vector3(-0.85f, 1.04f, 5.3f);
            BuildCollar();
            BuildReactor();
            frame = Bones.Hang(body, 0.5f, 0.6f);
            frame.Breath = 0.14f; frame.Roll = 0.6f;
            for (int i = 0; i < Leaves; i++) leaves[i] = Bones.Bend(Slipway.Leaf(body, "warden", Leaves, (i + 0.5f) * Tunnel.TwoPi / Leaves, 1.85f, 0.07f, 0.62f, -1.15f, hull, trim, steel), Vector3.right, -2f, 112f, 1.5f, 0.55f);
            for (int i = 0; i < Pods; i++) BuildPod(i);
            BuildMast();
            SpinSpeed = spinWas = turn;
        }

        /// <summary>The reactor's housing, clamped between the decks: a bezel with a port every few degrees, and the toothed ring that turns inside it.</summary>
        void BuildCollar()
        {
            Transform c = Slipway.Joint(body, "Collar");
            Slipway.Bit(c, "Bezel", Slipway.Turned("warden bezel", 32, 1.2f, 2.98f, -0.3f, 2.98f, -0.42f, 3.45f, -0.3f, 3.75f, 0.2f, 3.85f, 1.2f, 3.6f), hull);
            Slipway.Bit(c, "Lit decks", Slipway.Turned("warden decks", 32, -0.46f, 3.56f, -0.38f, 3.74f, -0.2f, 3.8f), Skins.Of(Surface.Windows, new Color(0.12f, 0.12f, 0.13f), 1.1f, 0.05f, Deck * 1.6f));
            Slipway.Bit(c, "Back", Slipway.Turned("warden back", 24, 0.5f, 0f, 0.5f, 1.9f, 0.7f, 3.1f, 1.3f, 3.1f), dark);
            for (int i = 0; i < 8; i++)
            {
                // Clamps reach over the bezel to the decks above and below, and the odd armour plate laps it.
                float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                Transform k = Slipway.Joint(c, "Clamp", Slipway.Polar(a, 3.62f, 0f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
                Slipway.Works("Bridge_TurretLock", 0.5f).Fill(1f, 0.7f, 0.7f).Put(k, new Vector3(0f, 0.1f, -0.22f), Fitter.Back);
                Slipway.Bit(k, "Jaw", Foundry.Hull("warden jaw", Slipway.Rib(-0.2f, 0.8f, 0.5f, 0.1f), Slipway.Rib(0.9f, 0.62f, 0.7f, 0.14f), Slipway.Rib(1.7f, 0.4f, 0.4f, 0.1f)), i % 2 == 0 ? trim : hull, new Vector3(0f, 0.3f, 0.2f), new Vector3(20f, 0f, 0f));
                Slipway.Works("SpaceSphinx_PipeSec", 0.42f).Fill(0.24f, 0.5f, 1.1f).Put(k, new Vector3(0.62f, 0.1f, 0.4f));
            }
            Kitbash.Join(c);
            for (int i = 0; i < Ports; i++)
            {
                float a = i * Tunnel.TwoPi / Ports;
                Transform t = Slipway.Joint(body, "Port", Slipway.Polar(a, PortOut, -0.4f), new Vector3(0f, 180f, a * Mathf.Rad2Deg));
                Slipway.Bit(t, "Shroud", Slipway.Turned("warden port", 8, -0.1f, 0.3f, 0.2f, 0.27f, 0.2f, 0.19f, 0f, 0.17f, 0f, 0f), steel);
                ports[i] = Slipway.Bit(t, "Port light", Slipway.Turned("warden port light", 8, 0.02f, 0f, 0.02f, 0.17f, 0.1f, 0.13f, 0.14f, 0f), portDark).GetComponent<MeshRenderer>();
            }
            ring = Slipway.Joint(body, "Slewing ring");
            Slipway.Bit(ring, "Race", Slipway.Turned("warden race", 32, 0.6f, 2.05f, -0.4f, 2.02f, -0.62f, 2.2f, -0.62f, 2.6f, -0.35f, 2.86f, 0.6f, 2.9f), dark);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Tunnel.TwoPi / 24f;
                Slipway.Bit(ring, "Tooth", Foundry.Hull("warden tooth", Slipway.Rib(-0.14f, 0.26f, 0.22f, 0.04f), Slipway.Rib(0.4f, 0.34f, 0.3f, 0.05f)), steel, Slipway.Polar(a, 2.84f, -0.3f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                Slipway.Works("SpaceSphinx_ShieldCell", i % 2 == 0 ? 0.5f : 0.34f).Fill(1.1f, 0.26f, 0.62f).Put(ring, Slipway.Polar(a, 2.42f, -0.66f), new Vector3(-90f, 0f, a * Mathf.Rad2Deg - 90f));
            }
        }

        void BuildReactor()
        {
            Transform w = Slipway.Joint(body, "Well");
            Slipway.Bit(w, "Throat", Slipway.Turned("warden throat", 24, 0.5f, 1.3f, -0.7f, 1.62f, -1.1f, 1.86f, -1.25f, 2f, -0.6f, 2.1f, 0.5f, 2.05f), steel);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tunnel.TwoPi / 8f;
                Slipway.Bit(w, "Coil", Foundry.Rod("warden coil" + i, 6, 0.12f, 0.07f, Slipway.Polar(a, 1.6f, -0.6f), Slipway.Polar(a, 1.3f, -0.75f), Slipway.Polar(a, 0.98f, -0.5f), Slipway.Polar(a, 0.8f, 0.2f)), i % 2 == 0 ? trim : dark);
            }
            Kitbash.Join(w);
            reactor = Slipway.Joint(body, "Reactor seat", new Vector3(0f, 0f, -0.15f));
            Heart("Core", 62, Core1, 0.6f);
            Ride(Core, reactor);
            for (int k = 0; k < 3; k++) Lamp(Core.T, Slipway.Turned("warden core ring", 18, -0.06f, 0.84f, 0f, 0.94f, 0.06f, 0.84f, 0f, 0.8f), new Vector3(0f, 0f, 0.12f - k * 0.22f));
        }

        /// <summary>A boom of two bones on the turning ring, with a ram at the elbow, and in its cradle a twin gun pod behind a big orange lens.</summary>
        void BuildPod(int i)
        {
            float a = i * Mathf.PI * 0.5f;
            Pod p = pods[i] = new Pod();
            p.Out.At = 5.6f;
            Transform foot = Slipway.Joint(ring, "Foot", Slipway.Polar(a, RingOut - 0.25f, -0.55f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            Slipway.Works("Bridge_TurretRotator", 0.5f).Fill(1.3f, 1f, 1.1f).Put(foot, new Vector3(0f, -0.1f, 0f), Fitter.Back);
            for (int s = -1; s <= 1; s += 2) Slipway.Bit(foot, "Cheek", Foundry.Hull("warden cheek", Slipway.Rib(-0.7f, 0.18f, 0.7f, 0.06f), Slipway.Rib(0.4f, 0.22f, 1f, 0.06f)), trim, new Vector3(s * 0.62f, 0.1f, 0f));
            Kitbash.Join(foot);
            Transform upper = Slipway.Joint(ring, "Boom", Slipway.Polar(a, RingOut, -0.75f)), lower = Slipway.Joint(upper, "Forearm", new Vector3(0f, 0f, 1.95f)), hand = Slipway.Joint(lower, "Wrist", new Vector3(0f, 0f, 1.95f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.85f, 1.05f, 0.85f).Put(upper);
            Slipway.Of("ProtonLegacy_Arm", hull).Fill(0.72f, 0.95f, 2f).Put(upper, new Vector3(0f, 0f, 0.95f));
            Slipway.Of("SpaceExcalibur_Armor_02", trim).Fill(0.24f, 0.75f, 1.3f).Put(upper, new Vector3(0.4f, 0.1f, 0.95f));
            Slipway.Of("SpaceExcalibur_Armor_02", trim).Fill(0.24f, 0.75f, 1.3f).Mirror().Put(upper, new Vector3(-0.4f, 0.1f, 0.95f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.72f, 0.9f, 0.72f).Put(lower);
            Slipway.Of("StriderOx_Arm", hull).Fill(0.52f, 0.7f, 1.9f).Put(lower, new Vector3(0f, 0f, 0.95f));
            Slipway.Works("VoidWhale_Parts_Pipe", 0.5f).Fill(0.14f, 1.5f, 0.14f).Put(lower, new Vector3(0.26f, 0.3f, 0.95f), new Vector3(90f, 0f, 0f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.55f, 0.7f, 0.55f).Put(hand);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            p.Boom = Bones.Arm(upper, lower, hand, 1.5f, 0.75f);
            p.Boom.Elbow = Vector3.back;
            Slipway.Ram(Bones, upper, new Vector3(0f, 0.45f, 0.5f), lower, new Vector3(0f, 0.36f, 0.7f), 0.1f, dark, steel);

            p.Cradle = Slipway.Joint(hand, "Cradle");
            Transform mount = Slipway.Joint(p.Cradle, "Mount"), guns = Slipway.Joint(mount, "Guns", new Vector3(0f, 0f, 0.35f));
            for (int s = -1; s <= 1; s += 2)
            {
                Slipway.Works("SpaceSphinx_Cannon", 0.46f).Fill(0.55f, 0.6f, 1.3f).Put(guns, new Vector3(s * 0.72f, 0f, 0f));
                Slipway.Bit(guns, "Barrel", Slipway.Turned("warden barrel", 10, 0f, 0f, 0f, 0.17f, 0.8f, 0.15f, 0.84f, 0.1f, 1.7f, 0.09f, 1.72f, 0.17f, 2.05f, 0.17f, 2.05f, 0.07f, 1.7f, 0f), steel, new Vector3(s * 0.72f, 0f, 0.3f));
            }
            Kitbash.Join(guns);
            p.Muzzle = Slipway.Joint(guns, "Muzzle", new Vector3(0f, 0f, 2.3f));
            p.Gun = Bones.Gun(mount, guns, 55f, 55f, 55f, 170f);

            p.Part = WeakPoint("Pod" + i, a, 0.36f, 18, Orange, 1f, -1.2f, 1.2f);
            Ride(p.Part, p.Cradle);
            Transform shell = Slipway.Joint(p.Part.T, "Pod shell");
            Slipway.Bit(shell, "Body", Foundry.Hull("warden pod", Slipway.Rib(-0.95f, 0.8f, 0.8f, 0.24f), Slipway.Rib(-0.3f, 1.25f, 1.25f, 0.36f), Slipway.Rib(0.45f, 1.2f, 1.2f, 0.36f), Slipway.Rib(0.72f, 0.95f, 0.95f, 0.3f)), hull);
            Slipway.Of("CraizanStar_Armor2", trim).Fill(1.5f, 0.4f, 1.5f).Put(shell, new Vector3(0f, 0.62f, -0.1f));
            Slipway.Of("CraizanStar_Armor2", trim).Fill(1.5f, 0.4f, 1.5f).Put(shell, new Vector3(0f, -0.62f, -0.1f), new Vector3(0f, 0f, 180f));
            Slipway.Works("HyperFalcon_Vents", 0.4f).Fill(0.7f, 0.2f, 0.6f).Put(shell, new Vector3(0f, 0.2f, -0.95f), new Vector3(90f, 0f, 0f));
            Slipway.Bit(shell, "Lens hood", Slipway.Turned("warden hood", 12, 0.6f, 0.44f, 0.6f, 0.6f, 1f, 0.52f, 1f, 0.42f, 0.7f, 0.4f), steel);
            Kitbash.Join(shell);
            Lamp(p.Part.T, Slipway.Turned("warden lens", 12, 0.6f, 0f, 0.6f, 0.4f, 0.82f, 0.32f, 0.92f, 0.14f, 0.94f, 0f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2) Lamp(p.Part.T, MeshKit.Box(new Vector3(0.08f, 0.5f, 0.1f)), new Vector3(s * 0.6f, 0f, 0.5f));
        }

        /// <summary>The hijackers' own mast, lashed to the upper deck.</summary>
        void BuildMast()
        {
            Transform m = Slipway.Joint(body, "Mast", new Vector3(-1.9f, 2.9f, 2.6f));
            Slipway.Works("Bridge_Truss", 0.5f).Fill(0.5f, 2f, 0.5f).Pivot(0f, -1f, 0f).Put(m);
            Slipway.Works("Bridge_Dish", 0.55f).Fit(1.5f).Put(m, new Vector3(0f, 2f, -0.3f), new Vector3(-20f, 180f, 0f));
            Kitbash.Join(m);
            mast = Bones.Bend(m, Vector3.up, -60f, 60f, 0.8f, 0.8f);
        }

        // ---------------------------------------------------------------- the fight

        protected override void OnPartDestroyed(Part p)
        {
            foreach (Pod d in pods)
            {
                if (d.Part != p) continue;
                d.Gone = true;
                Bones.Shed(d.Cradle, new Vector3(d.Cradle.position.x, d.Cradle.position.y, 0f).normalized * 3.5f + Vector3.back * 2f);
            }
            turn = Mathf.Sign(turn) * (Mathf.Abs(turn) + 0.08f);
            if (AnyPartAlive) return;
            AudioHub.I.Play(Sfx.Warning, 0.6f, 1.3f);
            Juice.I.Shake(0.5f);
        }

        Pod Any()
        {
            Part p = RandomLivePart();
            return p == null ? null : System.Array.Find(pods, d => d.Part == p);
        }

        /// <summary>One pod runs its boom out, lays its guns on you, and fires.</summary>
        IEnumerator Snipe(Pod p, int count, float every, float speed)
        {
            if (p == null) yield break;
            p.Firing = 0.45f + count * every + 0.2f;
            yield return Wait(0.45f);
            for (int i = 0; i < count && !p.Gone; i++)
            {
                if (PlayerReady) G.Shots.FireEnemy(p.Muzzle.position, G.Player.Angle, speed, 1.1f);
                p.Gun.Fire(0.35f);
                p.Boom.Kick(new Vector3(0f, 0f, 2.4f));
                Effects.I.Muzzle(p.Muzzle.position, Orange, 0.9f);
                AudioHub.I.Play(Sfx.Hit, 0.3f, 1.2f);
                yield return Wait(every);
            }
        }

        /// <summary>The ports light all round the collar but for the ones over the gap, then all fire together.</summary>
        IEnumerator Volley(int count, float gapDegrees, float speed)
        {
            float safe = Random.value * Tunnel.TwoPi, gap = gapDegrees * Mathf.Deg2Rad * 0.5f;
            for (int i = 0; i < Ports; i++) ports[i].sharedMaterial = Mathf.Abs(Tunnel.Delta(safe, i * Tunnel.TwoPi / Ports)) > gap ? portLit : portDark;
            AudioHub.I.Play(Sfx.Flick, 0.6f, 0.7f);
            yield return Wait(0.65f);
            for (int i = 0; i < count; i++)
            {
                float a = safe + gap + (Tunnel.TwoPi - gap * 2f) * (i + 0.5f) / count;
                G.Shots.FireEnemy(BodyPos + Polar(a, PortOut, -0.7f), a, speed, 1.2f);
            }
            for (int i = 0; i < Ports; i++)
            {
                if (ports[i].sharedMaterial == portLit) Effects.I.Muzzle(ports[i].transform.position, Orange, 0.6f);
                ports[i].sharedMaterial = portDark;
            }
            frame.Kick(new Vector3(0f, 0f, 2.6f), Vector3.zero);
            AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f);
            yield return Wait(0.2f);
        }

        static Vector3 Polar(float a, float r, float z) => Slipway.Polar(a, r, z);

        protected override IEnumerator Round()
        {
            if (AnyPartAlive)
            {
                yield return Snipe(Any(), 3, 0.2f, 17f);
                yield return Wait(0.4f);
                yield return Volley(10, 70f, 12f);
                yield return Wait(0.7f);
                if (Random.value < 0.5f) turn = -turn;
                yield return Snipe(Any(), Halved ? 5 : 4, 0.16f, 19f);
                yield return Wait(0.6f);
                yield break;
            }
            yield return Volley(14, 60f, 14f);
            yield return Wait(0.6f);
            yield return SpiralStream(18, 0.36f, 0.075f, 15f, () => reactor.position + Vector3.back);
            yield return Wait(0.6f);
            yield return AimedBurst(() => reactor.position + Vector3.back, 5, 0.14f, 21f);
            yield return Wait(0.7f);
            turn = -turn;
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            // The ring brakes, stops, and gathers way again: it weighs as much as the ship.
            if (!dying) SpinSpeed = Mathf.MoveTowards(SpinSpeed, turn, 1.5f * dt);
            float pull = dt > 0f ? (SpinSpeed - spinWas) / dt : 0f;
            spinWas = SpinSpeed;
            lag.Tick(-pull * 0.13f, 1.6f, 0.75f, dt);
            ring.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            bool shut = AnyPartAlive;
            for (int i = 0; i < Leaves; i++) leaves[i].Aim = shut ? 0f : 104f;
            CoreOpen = !shut && State == St.Fight && leaves[0].Angle > 60f;
            frame.Lean = new Vector3(shut ? 0f : -2f, 0f, -pull * 1.6f);
            foreach (Pod p in pods)
            {
                p.Firing -= dt;
                bool on = p.Firing > 0f && !p.Gone;
                p.Out.Tick(p.Gone ? 3.5f : on ? 6.15f : 5.6f, 1.6f, 0.8f, dt);
                float a = p.Part.Angle + lag.At;
                p.Boom.Reach = p.Gone ? Polar(a, 3.5f, -2.3f) : Polar(a, p.Out.At, on ? -2.5f : -1.6f);
                if (p.Gone) continue;
                Vector3 outward = ring.rotation * Polar(p.Part.Angle, 1f, 0f);
                p.Cradle.rotation = Quaternion.LookRotation(Vector3.back, outward);
                if (PlayerReady && State == St.Fight) p.Gun.Track(G.Player.Position); else p.Gun.Rest();
            }
            // The dish looks somewhere, waits, and looks somewhere else.
            dish -= dt;
            if (dish <= 0f) { dish = Random.Range(1.6f, 3.4f); mast.Aim = Random.Range(-50f, 50f); }
        }

        protected override IEnumerator Die()
        {
            dying = true;
            SpinSpeed = 0f;
            foreach (MeshRenderer m in ports) m.sharedMaterial = portDark;
            Bones.Jolt(1.6f);
            yield return Rupture(0.9f, 0.05f);
            yield return GoDark(2.2f);
        }
    }
}
