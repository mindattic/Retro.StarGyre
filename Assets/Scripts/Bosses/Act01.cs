using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of act 1, THE RIM, built on the kit (RSG-T115). docs/BOSS_KIT.md walks through the first of them.

    /// <summary>Welded parts for this act's machines and set pieces: many plates and beams in one mesh, in one colour.</summary>
    static class Forge
    {
        /// <summary>One mesh of its own on this node; glow above 0 makes it light instead of metal.</summary>
        public static Transform Weld(Transform on, string name, Color color, float glow, Action<Sculpt> cut)
        {
            var s = new Sculpt();
            cut(s);
            return MeshKit.Child(on, name, s.Done(name), glow > 0f ? Look.Glow(color, glow) : Skins.Of(Surface.Plate, color * 1.15f, 3f, 0.08f), Vector3.zero, Vector3.zero).transform;
        }

        public static Quaternion Turn(float degrees) => Quaternion.Euler(0f, 0f, degrees);
        public static Vector3 Polar(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        /// <summary>A round, many-sided bar from a to b.</summary>
        public static Sculpt Rod(this Sculpt s, Vector3 a, Vector3 b, float radius, int sides = 7, float end = -1f) => s.Tube(new[] { a, b }, new[] { radius, end < 0f ? radius : end }, sides);

        /// <summary>A square girder of four rails and zigzag bracing from a to b, wide across the view and deep along it.</summary>
        public static Sculpt Truss(this Sculpt s, Vector2 a, Vector2 b, float z, float wide, float deep, float thick, int bays)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x) * (wide * 0.5f);
            Vector3 P(float u, int side, int back) { Vector2 p = Vector2.Lerp(a, b, u) + n * side; return new Vector3(p.x, p.y, z + back * deep * 0.5f); }
            for (int e = -1; e <= 1; e += 2)
            {
                for (int k = -1; k <= 1; k += 2) s.Beam(P(0f, e, k), P(1f, e, k), thick);
                for (int i = 0; i < bays; i++) s.Beam(P(i / (float)bays, i % 2 == 0 ? e : -e, -1), P((i + 1f) / bays, i % 2 == 0 ? -e : e, -1), thick * 0.7f);
            }
            return s;
        }
    }

    /// <summary>What the warships of this act are put together with: joints, armour plate, rams, anchor chain and engine flame.</summary>
    static class Drydock
    {
        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Transform Node(Transform on, string name, Vector3 at, Vector3 degrees = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(degrees);
            return t;
        }

        public static Kitbash.Job Part(string name, Color tint, float lights = 0f) => Kitbash.Of(name).Paint(Livery.Grey, tint, lights);

        /// <summary>Flat paint for plate made to measure: a hull skin over this many small pieces is all noise.</summary>
        public static Material Paint(Color c, float own = 0.08f) => Look.Lit(c, own);

        public static Transform Hull(Transform on, string name, Material m, Vector3 at, Vector3 degrees, params Foundry.Rib[] ribs)
        {
            var key = new System.Text.StringBuilder("yard");
            foreach (Foundry.Rib r in ribs) key.Append($" {r.Z},{r.W},{r.H},{r.Cut},{r.Y}");
            return MeshKit.Child(on, name, Foundry.Hull(key.ToString(), ribs), m, at, degrees).transform;
        }

        public static Foundry.Rib Rib(float z, float w, float h, float cut, float y = 0f) => new Foundry.Rib(z, w, h, cut, y);

        /// <summary>A plate of armour, w by h, looking along its -z: bevelled, with a sunk course, a raised one, and bolts at its corners.</summary>
        public static Transform Armour(Transform on, float w, float h, float thick, Vector3 at, Vector3 degrees, Material face, Material trim, Material bolts)
        {
            Transform t = Node(on, "Armour", at, degrees);
            float c = Mathf.Min(w, h) * 0.22f;
            Hull(t, "Face", face, Vector3.zero, Vector3.zero, Rib(-thick, w - thick * 0.9f, h - thick * 0.9f, c), Rib(-thick * 0.45f, w, h, c), Rib(thick * 0.3f, w * 0.96f, h * 0.96f, c));
            Hull(t, "Course", trim, V(0f, -h * 0.16f, -thick), Vector3.zero, Rib(-0.05f, w * 0.6f, h * 0.34f, c * 0.4f), Rib(0.05f, w * 0.66f, h * 0.4f, c * 0.4f));
            Hull(t, "Band", bolts, V(0f, h * 0.27f, -thick), Vector3.zero, Rib(-0.04f, w * 0.74f, h * 0.09f, 0.02f), Rib(0.05f, w * 0.78f, h * 0.13f, 0.02f));
            for (int i = 0; i < 4; i++) MeshKit.Child(t, "Bolt", MeshKit.Ico(0.07f, 0), bolts, V((i % 2 * 2 - 1) * w * 0.38f, (i / 2 * 2 - 1) * h * 0.38f, -thick), Vector3.zero);
            return t;
        }

        public static Mesh Tube(float r, float length) => Foundry.Lathe($"yard ram {r} {length}", 10, new Vector2(-0.15f, 0f), new Vector2(-0.15f, r * 1.35f), new Vector2(0.18f, r * 1.35f), new Vector2(0.18f, r), new Vector2(length - 0.2f, r), new Vector2(length - 0.2f, r * 1.22f), new Vector2(length, r * 1.22f), new Vector2(length, 0f));

        /// <summary>A hydraulic ram between two bodies. Fit it after the joints it spans are made.</summary>
        public static void Ram(Skeleton bones, Transform a, Vector3 from, Transform b, Vector3 to, float thick, Material tube, Material rod)
        {
            Transform barrel = Node(a, "Ram", from), end = Node(b, "Ram end", to);
            float length = (end.position - barrel.position).magnitude;
            MeshKit.Child(barrel, "Tube", Tube(thick, length * 0.6f), tube, Vector3.zero, Vector3.zero);
            MeshKit.Child(end, "Rod", Tube(thick * 0.55f, length * 0.72f), rod, Vector3.zero, Vector3.zero);
            bones.Push(barrel, end);
        }

        /// <summary>One stud link of anchor chain, along z: it takes up pitch of the chain and laps into its neighbours.</summary>
        public static Mesh LinkMesh(float pitch, float thick)
        {
            float w = pitch * 0.42f, e = pitch * 0.5f + thick;
            return Foundry.Merge($"yard link {pitch} {thick}",
                (Foundry.Rod($"yard link a {pitch} {thick}", 6, thick, thick, V(w, 0f, 0f), V(w, 0f, e - w * 0.8f), V(w * 0.55f, 0f, e), V(-w * 0.55f, 0f, e), V(-w, 0f, e - w * 0.8f), V(-w, 0f, 0f)), Matrix4x4.identity),
                (Foundry.Rod($"yard link b {pitch} {thick}", 6, thick, thick, V(-w, 0f, 0f), V(-w, 0f, w * 0.8f - e), V(-w * 0.55f, 0f, -e), V(w * 0.55f, 0f, -e), V(w, 0f, w * 0.8f - e), V(w, 0f, 0f)), Matrix4x4.identity),
                (MeshKit.Box(V(w * 1.8f, thick * 1.5f, thick * 1.5f)), Matrix4x4.identity));
        }

        /// <summary>Links hung one on the next along +z, each turned a quarter from the last.</summary>
        public static Transform[] ChainOf(Transform on, int count, float pitch, float thick, Material iron, Vector3 at, Vector3 degrees)
        {
            Mesh link = LinkMesh(pitch, thick);
            var links = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                links[i] = i == 0 ? Node(on, "Link", at, degrees) : Node(links[i - 1], "Link", V(0f, 0f, pitch), V(0f, 0f, 90f));
                MeshKit.Child(links[i], "Iron", link, iron, V(0f, 0f, pitch * 0.5f), Vector3.zero);
            }
            return links;
        }

        /// <summary>An engine's flame, blowing along -z from its nozzle.</summary>
        public static Transform Flame(Transform on, float r, float length, Color c, Vector3 at, Vector3 degrees = default)
        {
            Transform t = Node(on, "Flame", at, degrees);
            Mesh Cone(float k) => Foundry.Lathe($"yard flame {r * k} {length * k}", 12, new Vector2(-length * k, 0f), new Vector2(-length * k * 0.45f, r * k * 0.55f), new Vector2(-length * k * 0.12f, r * k), new Vector2(0f, r * k * 0.86f));
            MeshKit.Child(t, "Fire", Cone(1f), Look.Glow(c, 0.8f), Vector3.zero, Vector3.zero);
            MeshKit.Child(t, "Heart", Cone(0.6f), Look.Glow(Color.Lerp(c, Color.white, 0.55f), 1.7f), V(0f, 0f, -0.02f), Vector3.zero);
            return t;
        }
    }

    /// <summary>
    /// Stage 2, BULKHEAD: a blockade ship moored on end across the gorge, bow up and engines lit to hold it there. Four gun booms
    /// ride a slewing ring round its waist, folded at the elbow like a mantis's arms. They swing down the tunnel, run their barrels out to
    /// the ring and ratchet round it in quarter turns, always clockwise, drawing back a little before each lock-strike. After a full turn
    /// they fold and vent, the signal lamp on the command tower goes green and four armour shutters slide off the reactor.
    /// </summary>
    public sealed class Turnstile : KitBoss
    {
        static readonly Color Slate = new Color(0.5f, 0.6f, 0.76f), Iron = new Color(0.36f, 0.38f, 0.44f), Ochre = new Color(0.95f, 0.6f, 0.24f), Amber = new Color(1f, 0.4f, 0.08f), Go = new Color(0.05f, 0.9f, 0.2f), Drive = new Color(0.16f, 0.42f, 1f);
        const float Quarter = Mathf.PI * 0.5f, Shoulder = 2.7f, Face = -2f, Upper = 7f, Run = 4.1f;

        /// <summary>One gun boom, in the plane of its own angle and the tunnel's axis: shoulder, elbow, and a barrel that runs out.</summary>
        sealed class Boom
        {
            public Transform Root, Top, Low, Barrel;
            public Skeleton.Spring Flex;
            public bool Gone;
        }

        readonly Boom[] booms = new Boom[4];
        readonly Transform[] flames = new Transform[5], shutters = new Transform[4];
        readonly Skeleton.Spring[] slides = new Skeleton.Spring[4];
        readonly Skeleton.Hinge[] pawls = new Skeleton.Hinge[8];
        readonly Skeleton.Turret[] guns = new Skeleton.Turret[2];
        readonly List<MeshRenderer> muzzles = new List<MeshRenderer>();
        readonly List<Transform> loose = new List<Transform>();
        Skeleton.Float ship;
        Transform deck, gear, stop, wounds, backlight;
        Skeleton.Spring vent, brace;
        Material pale, mid, dark, hazard;
        Timed plate;
        RatchetArms turning;
        float at = Quarter * 0.5f, folded, bite, thrust = 1f, turned;
        int struck, gun;

        protected override float Uptime => 0.3f;

        // ---------------------------------------------------------------- the body

        static Kitbash.Job Pale(string part) => Drydock.Part(part, Slate);
        static Kitbash.Job Steel(string part) => Drydock.Part(part, Iron);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected override void Build()
        {
            pale = Drydock.Paint(new Color(0.36f, 0.43f, 0.54f));
            mid = Drydock.Paint(new Color(0.17f, 0.19f, 0.23f), 0.05f);
            dark = Drydock.Paint(new Color(0.075f, 0.08f, 0.095f), 0.04f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.5f, 0.34f, 0.08f), 1.3f, 0.08f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.35f, 0.5f, 0.9f), 0.3f, R * 4.2f);

            Transform root = NewNode("Blockade Ship");
            root.localPosition = V(0f, 0f, 1.2f);
            // Built lying down like any ship, nose at +z and deck up, then stood on its engines with its deck to you.
            deck = Drydock.Node(root, "Hull", Vector3.zero, V(-90f, 0f, 0f));
            BuildHull();
            BuildTower();
            Kitbash.Join(deck, Kept());
            ship = Bones.Hang(root, 0.5f, 0.7f);
            ship.Breath = 0.1f; ship.Roll = 0.5f;

            BuildRing();
            for (int i = 0; i < 4; i++) BuildBoom(i);
            BuildReactor();
            for (int i = 0; i < 2; i++) BuildAnchor(i * 2 - 1);
        }

        /// <summary>What on the hull moves or goes out by itself, and so isn't welded to it.</summary>
        Transform[] Kept()
        {
            var keep = new List<Transform>(flames) { stop, wounds };
            keep.AddRange(loose);
            foreach (Skeleton.Turret g in guns) keep.Add(g.T.parent);
            return keep.ToArray();
        }

        void BuildHull()
        {
            Pale("VoidWhale_Main_Body").Fill(7.2f, 3.2f, 9f).Put(deck, V(0f, 0f, -3.6f));
            Pale("GalacticLeopard_Main_Forepart").Fill(5.8f, 2.7f, 8.8f).Put(deck, V(0f, 0f, 4.2f));
            Steel("VoidWhale_Main_Link").Fill(6.4f, 2.6f, 2.6f).Put(deck, V(0f, -0.1f, 1.3f));
            for (int k = -1; k <= 1; k += 2)
            {
                bool left = k < 0;
                Steel("VoidWhale_Main_Side").Fill(1.9f, 2.1f, 10.4f).Mirror(left).Put(deck, V(k * 3.6f, -0.1f, -1.8f), V(0f, 0f, k * -8f));
                Pale("SpaceExcalibur_Armor_01").Fill(0.8f, 2.4f, 5.6f).Mirror(left).Put(deck, V(k * 2.75f, 0.35f, 4.4f), V(0f, k * -9f, 0f));
                Pale("StriderOx_Engine").Fill(1.9f, 2.7f, 5.4f).Mirror(left).Put(deck, V(k * 4.9f, -0.2f, -5.4f), V(0f, 0f, k * -14f));
                Steel("HyperFalcon_Tracks").Fill(0.9f, 0.7f, 2.2f).Mirror(left).Put(deck, V(k * 4.4f, 1.1f, -3.4f));
                Steel("CraizanStar_Wing3").Fill(0.5f, 2.6f, 6.4f).Mirror(left).Put(deck, V(k * 6.4f, -0.4f, -4.9f), V(0f, 0f, k * -78f));
                Steel("GalacticLeopard_Parts_Silo").Fill(1.2f, 0.7f, 2.5f).Put(deck, V(k * 2.5f, 1.65f, -3.9f));
                Steel("VoidWhale_Parts_Buffer").Fill(1.3f, 0.9f, 2.1f).Put(deck, V(k * 2.45f, 1.55f, -6.5f), V(0f, 180f, 0f));
                Steel("VoidWhale_Parts_Pipe").Fill(0.34f, 3.4f, 0.34f).Put(deck, V(k * 1.4f, 1.72f, -6.1f), V(90f, 0f, 0f));
                Steel("Hangars_Rectangle").Fill(0.9f, 2.6f, 0.8f).Put(deck, V(k * 1.75f, 1.35f, 2.7f), V(90f, 0f, k * 16f));
                // Bollards, and the hawse the anchor chain comes out of.
                Steel("Bridge_TurretNeck").Fill(0.95f, 0.7f, 0.95f).Put(deck, V(k * 5.05f, 0.75f, -0.4f));
                Steel("Cylinderical_Joint").Fill(1.3f, 1f, 1.5f).Mirror(left).Put(deck, V(k * 4.6f, 0.35f, -0.4f));
                MeshKit.Child(deck, "Stripes", MeshKit.Box(V(1.5f, 0.08f, 0.42f)), hazard, V(k * 1.55f, 1.68f, -2.75f), Vector3.zero);
            }
            // Three drives in line and one in each side engine: what holds it up.
            for (int i = 0; i < 3; i++)
            {
                Steel("GalacticLeopard_Parts_Thruster").Fill(2.2f, 2.2f, 2.7f).Put(deck, V((i - 1) * 2.35f, 0f, -8.2f));
                flames[i] = Drydock.Flame(deck, 0.72f, 3.4f, Drive, V((i - 1) * 2.35f, 0f, -9.4f));
            }
            for (int k = 0; k < 2; k++) flames[3 + k] = Drydock.Flame(deck, 0.55f, 2.4f, Drive, V((k * 2 - 1) * 5f, -0.2f, -8f));
            // Armour hung over the hull: half of it goes when it has taken enough, and what is under it burns.
            for (int i = 0; i < 8; i++)
            {
                int k = i % 2 * 2 - 1, row = i / 2;
                Vector3 spot = row < 2 ? V(k * (3.5f - 0.1f * row), 1.3f, -4.9f - 2f * row) : V(k * (1.75f - 0.32f * (row - 2)), 1.3f - 0.18f * (row - 2), 3.9f + 1.7f * (row - 2));
                Transform a = Drydock.Armour(deck, 1.5f - 0.14f * row, 1.75f, 0.3f, spot, Vector3.zero, i % 3 == 0 ? mid : pale, mid, dark);
                a.localRotation = Quaternion.LookRotation(V(-k * 0.22f, -1f, 0.06f), Vector3.forward);
                if (i % 3 == 1) loose.Add(a);
            }
            wounds = Drydock.Node(deck, "Wounds", Vector3.zero);
            foreach (Transform a in loose)
                for (int k = 0; k < 4; k++)
                {
                    MeshKit.Child(wounds, "Frame", MeshKit.Box(V(1.25f, 0.18f, 0.12f)), dark, a.localPosition + V(0f, -0.08f, (k - 1.5f) * 0.42f), V(0f, k * 7f - 9f, 0f));
                    MeshKit.Child(wounds, "Embers", MeshKit.Box(V(0.7f - 0.12f * k, 0.1f, 0.16f)), Look.Glow(Look.Danger, 1.6f), a.localPosition + V((k % 2 - 0.5f) * 0.3f, -0.12f, (k - 1.1f) * 0.42f), V(0f, k * 23f, 0f));
                }
            wounds.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++) BuildTurret(i);
        }

        /// <summary>A twin turret, on the deck but looking off it: at you.</summary>
        void BuildTurret(int i)
        {
            Transform mount = Drydock.Node(deck, "Turret", V(0f, 1.6f, i == 0 ? -4.6f : -6.9f));
            mount.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            Steel("Bridge_TurretHexagonal").Fill(2.4f, 0.5f, 2.4f).Put(mount, V(0f, 0f, 0.1f), V(90f, 0f, 0f));
            Transform swivel = Drydock.Node(mount, "Swivel", V(0f, 0f, 0.75f)), barrel = Drydock.Node(swivel, "House", Vector3.zero);
            Pale("StriderOx_Thruster").Fill(1.7f, 1.35f, 1.9f).Put(barrel, V(0f, 0f, 0.1f));
            Steel("Cylinderical_Joint").Fill(0.8f, 2.1f, 0.8f).Put(swivel, V(0f, 0f, -0.2f), V(0f, 0f, 90f));
            for (int k = -1; k <= 1; k += 2)
            {
                Steel("CosmicShark_Weapon").Fill(0.4f, 0.4f, 2.7f).Pivot(0f, 0f, -0.9f).Put(barrel, V(k * 0.42f, 0.05f, 0.7f));
                Drydock.Hull(barrel, "Cheek", mid, V(k * 0.92f, 0f, 0.2f), Vector3.zero, Drydock.Rib(-0.7f, 0.2f, 0.9f, 0.08f), Drydock.Rib(0.5f, 0.24f, 1.2f, 0.1f), Drydock.Rib(0.9f, 0.1f, 0.6f, 0.04f));
            }
            Kitbash.Join(barrel);
            guns[i] = Bones.Gun(swivel, barrel, 55f, 50f, 50f, 150f);
        }

        /// <summary>The bridge, low and armoured, one slit across it; and over it the mast with the signal lamp.</summary>
        void BuildTower()
        {
            Pale("VoidWhale_Parts_Bridge").Fill(4f, 1.6f, 2.9f).Put(deck, V(0f, 1.7f, 4.7f));
            Steel("GalacticLeopard_Parts_ControlRoom").Fill(2.7f, 0.9f, 1.9f).Put(deck, V(0f, 2.75f, 4.6f));
            Transform cab = Drydock.Node(deck, "Conning Tower", V(0f, 3.1f, 4.9f));
            cab.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);        // its -z looks where the deck does
            Drydock.Hull(cab, "House", pale, Vector3.zero, Vector3.zero, Drydock.Rib(-0.7f, 1.5f, 0.75f, 0.2f), Drydock.Rib(-0.25f, 2.1f, 1.3f, 0.3f), Drydock.Rib(0.5f, 2.3f, 1.5f, 0.3f));
            Drydock.Hull(cab, "Visor", mid, V(0f, 0.32f, -0.55f), Vector3.zero, Drydock.Rib(-0.3f, 1.55f, 0.16f, 0.05f), Drydock.Rib(0.3f, 1.9f, 0.3f, 0.08f));
            Drydock.Hull(cab, "Sill", mid, V(0f, -0.12f, -0.55f), Vector3.zero, Drydock.Rib(-0.26f, 1.5f, 0.14f, 0.05f), Drydock.Rib(0.3f, 1.8f, 0.26f, 0.08f));
            for (int i = 0; i < 3; i++) MeshKit.Child(cab, "Slit", MeshKit.Box(V(0.44f, 0.08f, 0.05f)), Look.Glow(Amber, 1.4f), V((i - 1) * 0.5f, 0.11f, -0.73f), Vector3.zero);
            for (int k = -1; k <= 1; k += 2)
            {
                Steel("Bridge_AntennaBase").Fill(0.6f, 2.6f, 0.7f).Put(deck, V(k * 0.62f, 1.75f, 7.3f), V(90f, 0f, 0f));
                Steel("Storage_AntennaShort").Fill(0.3f, 2.4f, 0.3f).Pivot(0f, -1f, 0f).Put(deck, V(k * 1.25f, 2f, 6.4f), V(90f, 0f, k * -9f));
                Steel("Bridge_Dish").Fit(1.1f).Put(deck, V(k * 1.75f, 2.7f, 5.6f), V(-70f, k * 25f, 0f));
            }
            Steel("Hangars_Rectangle").Fill(0.7f, 2.9f, 0.7f).Put(deck, V(0f, 1.9f, 7.4f), V(90f, 0f, 0f));
            Pale("StarSparrow_Thruster").Fill(1.9f, 1.9f, 0.9f).Put(deck, V(0f, 2.3f, 8.7f), V(-90f, 0f, 0f));
            Drydock.Hull(deck, "Lamp Hood", mid, V(0f, 2.6f, 9.6f), V(-90f, 0f, 0f), Drydock.Rib(-0.6f, 1.5f, 0.14f, 0.05f), Drydock.Rib(0.6f, 2.1f, 0.34f, 0.1f));
            stop = MeshKit.Child(deck, "Stop Light", MeshKit.Prism(10, 0.5f, 0.2f), Look.Glow(new Color(1f, 0.07f, 0.04f), 2f), V(0f, 2.8f, 8.7f), V(90f, 0f, 0f)).transform;
        }

        /// <summary>The slewing ring at its waist: a toothed wheel the booms ride, in eight pawls that hold it between strokes.</summary>
        void BuildRing()
        {
            gear = NewNode("Slewing Ring");
            Steel("Cylinderical_CoreWide").Fill(8.2f, 8.2f, 1.5f).Put(gear, V(0f, 0f, -0.5f), V(0f, 180f, 0f));
            Pale("Cylinderical_WarpRing").Fill(9.4f, 9.4f, 1.1f).Put(gear, V(0f, 0f, -0.55f));
            MeshKit.Child(gear, "Race", Foundry.Lathe("bulkhead race", 40, new Vector2(-1.1f, 3.5f), new Vector2(-1.1f, 3.8f), new Vector2(-0.8f, 4.05f), new Vector2(-0.1f, 4.05f), new Vector2(-0.1f, 3.5f)), mid, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 32; i++)
            {
                float a = i * Tunnel.TwoPi / 32f;
                MeshKit.Child(gear, "Cog", Foundry.Hull("bulkhead cog", Drydock.Rib(-0.35f, 0.34f, 0.3f, 0.06f), Drydock.Rib(0.35f, 0.46f, 0.42f, 0.06f)), dark, Forge.Polar(a, 4.8f, -0.55f), V(0f, 0f, a * Mathf.Rad2Deg));
            }
            for (int i = 0; i < 8; i++)
            {
                // On the ship, not the wheel; each drops between two cogs.
                float a = (i + 0.5f) * Tunnel.TwoPi / 8f;
                Transform pawl = Drydock.Node(ship.T, "Pawl", Forge.Polar(a, 5.5f, -1.6f), V(0f, 0f, a * Mathf.Rad2Deg));
                Steel("Bridge_TurretLock").Fill(0.9f, 0.7f, 0.8f).Put(pawl, V(0.25f, 0f, 0.2f), V(0f, 0f, -90f));
                Transform dog = Drydock.Node(pawl, "Dog", V(0.1f, 0f, -0.35f));
                MeshKit.Child(dog, "Tooth", Foundry.Hull("bulkhead dog", Drydock.Rib(-0.05f, 0.36f, 0.4f, 0.08f), Drydock.Rib(0.6f, 0.3f, 0.34f, 0.08f), Drydock.Rib(1f, 0.16f, 0.12f, 0.03f)), pale, Vector3.zero, V(0f, -90f, 0f));
                pawls[i] = Bones.Bend(dog, Vector3.up, -6f, 50f, 6f, 0.55f);
            }
        }

        /// <summary>A boom is built along its bones' +z, on a root whose +x points out from the middle.</summary>
        void BuildBoom(int i)
        {
            var b = booms[i] = new Boom { Root = Drydock.Node(gear, "Boom", Vector3.zero, V(0f, 0f, 90f * i)) };
            var outward = Quaternion.LookRotation(Vector3.right, Vector3.back).eulerAngles;
            Pale("GalacticLeopard_Parts_Turret").Fill(2.5f, 1.5f, 3f).Put(b.Root, V(2.9f, 0f, -1.35f), outward);
            Steel("Cylinderical_Joint").Fill(1.15f, 2.4f, 1.15f).Put(b.Root, V(Shoulder, 0f, Face));
            Kitbash.Join(b.Root);
            b.Top = Drydock.Node(b.Root, "Upper Boom", V(Shoulder, 0f, Face));
            Steel("VoidWhale_Parts_Arm").Fill(1f, 1.3f, 7.4f).Pivot(0f, 0f, -0.94f).Put(b.Top);
            Pale("GalacticLeopard_Parts_Fender").Fill(1.25f, 0.9f, 3.9f).Pivot(0f, 0f, -1f).Put(b.Top, V(0f, 0.42f, 1.1f));
            for (int k = -1; k <= 1; k += 2)
            {
                Drydock.Armour(b.Top, 1f, 2.1f, 0.18f, V(k * 0.56f, 0f, 3.1f), Quaternion.LookRotation(V(-k, 0f, 0f), Vector3.forward).eulerAngles, pale, mid, dark);
                Steel("SpaceExcalibur_Thrusters_Big").Fill(0.3f, 0.3f, 3f).Put(b.Top, V(k * 0.34f, -0.62f, 4f));
            }
            b.Low = Drydock.Node(b.Top, "Forearm", V(0f, 0f, Upper));
            Kitbash.Join(b.Top, b.Low);
            Steel("Cylinderical_Joint").Fill(1.2f, 1.45f, 1.2f).Put(b.Low, Vector3.zero, V(0f, 0f, 90f));
            Pale("Storage_EnergyUnit").Fill(1.15f, 1.05f, 5.4f).Pivot(0f, 0f, -0.96f).Put(b.Low);
            Steel("StriderOx_Cover").Fill(1.2f, 0.5f, 1.5f).Put(b.Low, V(0f, 0.6f, 1.2f));
            Steel("GalacticLeopard_Parts_Box").Fill(0.4f, 0.4f, 3.4f).Put(b.Low, V(0f, 0.62f, 3.4f));
            MeshKit.Child(b.Low, "Collar", Foundry.Hull("bulkhead collar", Drydock.Rib(-0.3f, 1.25f, 1.15f, 0.25f), Drydock.Rib(0.3f, 1.12f, 1f, 0.25f)), hazard, V(0f, 0f, 5.1f), Vector3.zero);
            // What runs out: two barrels in a sleeve, and the breaching head on the end of them. This is what the ring meets.
            b.Barrel = Drydock.Node(b.Low, "Barrels", Vector3.zero);
            for (int k = -1; k <= 1; k += 2) MeshKit.Child(b.Barrel, "Barrel", Drydock.Tube(0.19f, 5.3f), mid, V(k * 0.27f, 0f, 0.6f), Vector3.zero);
            MeshKit.Child(b.Barrel, "Spine", Foundry.Hull("bulkhead spine", Drydock.Rib(0f, 0.3f, 0.55f, 0.08f), Drydock.Rib(5f, 0.3f, 0.55f, 0.08f)), dark, V(0f, 0f, 0.6f), Vector3.zero);
            Steel("SpaceExcalibur_Missile_Launcher").Fill(1.1f, 0.85f, 1.5f).Put(b.Barrel, V(0f, 0f, 5.6f));
            for (int k = -1; k <= 1; k += 2) Drydock.Hull(b.Barrel, "Jaw", pale, V(0f, k * 0.45f, 5.7f), Vector3.zero, Drydock.Rib(-0.8f, 0.8f, 0.2f, 0.06f), Drydock.Rib(0.3f, 0.95f, 0.26f, 0.08f), Drydock.Rib(0.9f, 0.5f, 0.12f, 0.04f));
            Kitbash.Join(b.Barrel);
            for (int k = -1; k <= 1; k += 2) muzzles.Add(MeshKit.Child(b.Barrel, "Hot Bore", MeshKit.Prism(10, 0.2f, 0.08f), Look.Glow(Amber, 1.9f), V(k * 0.27f, 0f, 6.35f), Vector3.zero).GetComponent<MeshRenderer>());
            muzzles.Add(MeshKit.Child(b.Barrel, "Hot Edge", MeshKit.Box(V(1.16f, 0.07f, 0.1f)), Look.Glow(Amber, 1.9f), V(0f, 0.36f, 4.95f), Vector3.zero).GetComponent<MeshRenderer>());
            Kitbash.Join(b.Low, b.Barrel);
            Drydock.Ram(Bones, b.Root, V(4.6f, 0f, -1.1f), b.Top, V(0f, -0.35f, 3.4f), 0.2f, dark, pale);
            Drydock.Ram(Bones, b.Top, V(0f, 0.75f, 4.4f), b.Low, V(0f, 0.75f, 1.6f), 0.17f, dark, pale);
        }

        void BuildReactor()
        {
            MeshKit.Child(gear, "Well", Foundry.Lathe("bulkhead well", 24, new Vector2(-1.2f, 1.55f), new Vector2(-2.3f, 1.65f), new Vector2(-2.3f, 2f), new Vector2(-1.8f, 2.3f), new Vector2(-1f, 2.45f)), mid, Vector3.zero, Vector3.zero);
            Heart("Reactor", 100, Go, 1f, -1.9f);
            for (int i = 0; i < 6; i++)
            {
                Transform cell = Lamp(Core.T, MeshKit.Box(V(0.16f, 0.5f, 0.2f)), Forge.Polar(i * Mathf.PI / 3f, 1.32f, 0.1f));
                cell.localRotation = Quaternion.Euler(0f, 0f, i * 60f - 90f);
            }
            for (int i = 0; i < 3; i++) MeshKit.Child(gear, "Cage", Foundry.Rod("bulkhead cage", 6, 0.09f, 0.09f, V(0f, -1.6f, -2.2f), V(0f, -0.8f, -2.95f), V(0f, 0.8f, -2.95f), V(0f, 1.6f, -2.2f)), dark, Vector3.zero, V(0f, 0f, i * 60f + 15f));
            Lamp(Core.T, MeshKit.Prism(10, 0.52f, 0.22f), V(0f, 8.7f, 0.25f));        // the signal on the tower
            // Four shutters, each a quarter of a shallow dome, that run out on rails between the booms.
            for (int i = 0; i < 4; i++)
            {
                Transform s = shutters[i] = Drydock.Node(NewNode("Shutter"), "Leaf", Vector3.zero);
                s.parent.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                Vector3 At(float u, float v, float lift)
                {
                    float a = Mathf.Lerp(-0.76f, 0.76f, u), r = 2.15f * v;
                    return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -3.35f + 0.55f * v * v - lift);
                }
                MeshKit.Child(s, "Dome", Foundry.Sheet("bulkhead shutter", 6, 5, (u, v) => At(u, v, 0f), (u, v) => 0.3f), pale, Vector3.zero, Vector3.zero);
                MeshKit.Child(s, "Course", Foundry.Sheet("bulkhead shutter course", 6, 1, (u, v) => At(Mathf.Lerp(0.1f, 0.9f, u), Mathf.Lerp(0.52f, 0.72f, v), 0.09f), (u, v) => 0.12f), mid, Vector3.zero, Vector3.zero);
                MeshKit.Child(s, "Rim", Foundry.Sheet("bulkhead shutter rim", 6, 1, (u, v) => At(u, Mathf.Lerp(0.9f, 1.03f, v), 0.12f), (u, v) => 0.4f), hazard, Vector3.zero, Vector3.zero);
                MeshKit.Child(s, "Keel", Foundry.Hull("bulkhead shutter keel", Drydock.Rib(0.3f, 0.12f, 0.2f, 0.04f), Drydock.Rib(1.1f, 0.3f, 0.34f, 0.08f), Drydock.Rib(2.3f, 0.36f, 0.3f, 0.08f)), dark, V(0f, 0f, -3.3f), V(0f, 90f, 0f));
                for (int k = -1; k <= 1; k += 2) MeshKit.Child(s, "Rail", Drydock.Tube(0.09f, 2.3f), dark, V(1f, k * 0.55f, -2.65f), V(0f, 90f, 0f));
                Kitbash.Join(s);
            }
            Guard(plate = new Timed(4f), Core);
        }

        void BuildAnchor(int k)
        {
            Transform[] links = Drydock.ChainOf(deck, 7, 0.62f, 0.09f, dark, V(k * 5.05f, 1.15f, -0.4f), V(0f, 180f, 0f));
            Transform a = Drydock.Node(links[6], "Anchor", V(0f, 0f, 0.62f), V(0f, 0f, 0f));
            Drydock.Hull(a, "Shank", mid, Vector3.zero, Vector3.zero, Drydock.Rib(0f, 0.26f, 0.26f, 0.06f), Drydock.Rib(1.7f, 0.42f, 0.36f, 0.08f));
            Drydock.Hull(a, "Crown", mid, V(0f, 0f, 1.75f), Vector3.zero, Drydock.Rib(-0.25f, 0.8f, 0.6f, 0.15f), Drydock.Rib(0.25f, 0.5f, 0.5f, 0.12f));
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Child(a, "Arm", Foundry.Rod("bulkhead anchor arm" + s, 6, 0.2f, 0.13f, V(0f, 0f, 1.75f), V(s * 0.55f, 0f, 1.6f), V(s * 0.95f, 0f, 1.05f)), mid, Vector3.zero, Vector3.zero);
                Drydock.Hull(a, "Fluke", dark, V(s * 0.95f, 0f, 1.05f), V(0f, s * 24f + 180f, 0f), Drydock.Rib(-0.35f, 0.2f, 0.75f, 0.08f), Drydock.Rib(0.1f, 0.16f, 0.6f, 0.06f), Drydock.Rib(0.75f, 0.05f, 0.08f, 0.02f));
            }
            Kitbash.Join(a);
            Bones.String(links, 1.3f, 0.8f, 0.2f);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            // Halved, the clicks come in pairs: half way round without stopping.
            float[] clicks = Halved ? new[] { 0.95f, 1.5f, 3.05f, 3.6f } : new[] { 0.95f, 2.4f, 3.85f, 5.3f };
            Warn();
            turning = RatchetArms.Create(G.HazardRoot, at, clicks, 1.3f, Amber);
            struck = 0;
            G.AddHazard(turning);
            yield return Until(turning);
            at = turning.First;     // a full turn brings them back where they were
            turning = null;
            plate.Show(4.2f);
            yield return Wait(0.7f);
            // The deck guns cover it while it reloads.
            for (int i = 0; i < (Halved ? 3 : 2); i++)
            {
                gun = Halved ? 0 : 1 - gun;
                for (int k = 0; k < (Halved ? 4 : 3); k++)
                {
                    guns[gun].Fire(0.4f);
                    yield return AimedBurst(() => guns[gun].T.GetChild(0).TransformPoint(V(k % 2 == 0 ? -0.42f : 0.42f, 0.05f, 3f)), 1, 0.14f, 15f);
                }
                yield return Wait(0.55f);
            }
            yield return Wait(Halved ? 1f : 1.8f);
        }

        protected override void OnLit(Part p, bool open)
        {
            AudioHub.I.Play(open ? Sfx.PowerUp : Sfx.Hit, 0.5f, open ? 0.7f : 0.5f);
            stop.gameObject.SetActive(!open);
        }

        protected override void OnHalved()
        {
            foreach (MeshRenderer m in muzzles) m.sharedMaterial = Look.Glow(Look.Danger, 2f);
            foreach (Transform p in loose)
            {
                Vfx.I.Fireball(p.position, 1f, Amber);
                Bones.Shed(p, V(Mathf.Sign(p.position.x) * 3f, 2f, -5f));
            }
            wounds.gameObject.SetActive(true);
            guns[1].Limp = true;
            Vfx.I.Fireball(guns[1].T.position, 1.5f, Amber);
            flames[2].gameObject.SetActive(false);
            Bones.Jolt(1.5f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.9f);
        }

        // ---------------------------------------------------------------- how it moves

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            Engines(dt);
            if (State == St.Dying) return;
            CoreOpen = plate.Open(Core);        // so the health bar says "core exposed" only while it is
            float reach = turning != null ? turning.Reach : 0f;
            // Shoulders and elbows come home slower than the barrels are drawn in.
            folded = Mathf.Max(reach, Mathf.MoveTowards(folded, 0f, dt * 1.15f));
            vent.Tick(CoreOpen ? 1f : 0f, 0.9f, 0.85f, dt);
            brace.Tick(turning != null ? 1f : 0f, 0.8f, 0.8f, dt);
            gear.localRotation = Quaternion.Euler(0f, 0f, (turning != null ? turning.Angle : at) * Mathf.Rad2Deg);

            if (turning != null && turning.Clicked > struck)
            {
                // The stroke: pawls out, everything the booms weigh thrown against the hull, sparks off the wheel.
                struck = turning.Clicked;
                bite = 0.42f;
                ship.Kick(V(0f, 0f, 0.9f), V(0f, 0f, 26f));
                foreach (Boom b in booms) b.Flex.Speed += 60f;
                for (int i = 0; i < 4; i++) Effects.I.Sparks(CentrePos + Forge.Polar(at + i * Quarter + 0.8f, 5f, -1.4f), Amber, 4);
            }
            if (bite > 0f && (bite -= dt) <= 0f)
            {
                ship.Kick(V(0f, 0f, 0.4f), V(0f, 0f, -14f));
                foreach (Boom b in booms) b.Flex.Speed -= 45f;
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.45f);
            }
            for (int i = 0; i < 8; i++) pawls[i].Aim = bite > 0f ? 44f : 0f;
            for (int i = 0; i < 4; i++) PoseBoom(booms[i], folded, Tunnel.EaseInOut((reach - 0.5f) * 2f), dt);

            // Braced for the turn it stands dead still but for the strokes; hurt, it hangs over to the side of its dead engine.
            ship.Breath = 0.1f * (1f - brace.At); ship.Roll = 0.5f * (1f - brace.At);
            ship.Shift = V(0f, 0f, 0.5f * brace.At);
            ship.Lean = V(-2.5f * brace.At, 0f, Halved ? -5f : 0f);
            for (int i = 0; i < 4; i++)
            {
                slides[i].Tick(CoreOpen && vent.At > (i % 2 == 0 ? 0.02f : 0.12f) ? 1f : 0f, 2f, 0.62f, dt);
                shutters[i].localPosition = V(1.9f * Mathf.Max(0f, slides[i].At), 0f, 0f);
            }
            for (int i = 0; i < 2; i++) guns[i].Track(Tunnel.Ring(G.Player.Angle));
            if (Halved && Random.value < dt * 12f)
            {
                Transform w = wounds.GetChild(Random.Range(0, wounds.childCount));
                Vfx.I.Burn(w.position, 1f, Random.Range(0.2f, 0.9f));
            }
        }

        /// <summary>Folded, the forearm lies back over the upper boom; reaching, the shoulder leads, the elbow opens after it, and only when both
        /// are nearly there does the barrel run out. Degrees are down the tunnel from straight outward.</summary>
        void PoseBoom(Boom b, float reach, float run, float dt)
        {
            if (b.Gone) return;
            float shoulder = Tunnel.EaseInOut(reach / 0.62f), elbow = Tunnel.EaseInOut((reach - 0.1f) / 0.72f);
            b.Flex.Tick(0f, 3.4f, 0.4f, dt);
            float rest = Mathf.Lerp(15f, 29f, vent.At), fold = Mathf.Lerp(157f, 116f, vent.At);
            Aim(b, Mathf.Lerp(rest, 62f, shoulder), Mathf.Lerp(fold, 77f, elbow), run);
            b.Low.localRotation *= Quaternion.AngleAxis(Mathf.Clamp(b.Flex.At, -1.6f, 1.6f), Vector3.up);
        }

        static void Aim(Boom b, float upper, float fore, float run)
        {
            b.Top.localRotation = Along(upper);
            b.Low.localRotation = Quaternion.Inverse(b.Top.localRotation) * Along(fore);
            b.Barrel.localPosition = V(0f, 0f, Run * run);
        }

        static Quaternion Along(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return Quaternion.LookRotation(V(Mathf.Cos(a), 0f, -Mathf.Sin(a)), V(-Mathf.Sin(a), 0f, -Mathf.Cos(a)));
        }

        void Engines(float dt)
        {
            for (int i = 0; i < flames.Length; i++)
            {
                float k = thrust * (Halved && i == 0 ? 1.25f : 1f) * (0.9f + 0.2f * Mathf.PerlinNoise(Time.time * 9f, i * 7f));
                flames[i].localScale = V(Mathf.Lerp(0.6f, 1f, k), Mathf.Lerp(0.6f, 1f, k), Mathf.Max(0.01f, k));
            }
            thrust = Mathf.MoveTowards(thrust, State == St.Dying ? 0f : 1f + 0.45f * brace.At, dt * 1.2f);
        }

        /// <summary>The booms spin free, faster and faster, thrown out by their own weight, and tear loose one by one. The hull stands
        /// bare and burning; then its engines go out.</summary>
        protected override IEnumerator Die()
        {
            turned = (turning != null ? turning.Angle : at) * Mathf.Rad2Deg;
            float click = 0f, from = folded, burst = 0f;
            foreach (Skeleton.Hinge p in pawls) { p.Limp = true; p.Droop = 50f; }
            guns[0].Limp = true;
            ship.Breath = 0.4f; ship.Roll = 3f;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime, rate = Mathf.Lerp(90f, 1150f, t * t / 6f), k = Tunnel.EaseInOut(t / 1.4f);
                turned -= rate * dt;
                gear.localRotation = Quaternion.Euler(0f, 0f, turned);
                if ((click += rate * dt) > 90f && t < 2.6f) { click = 0f; AudioHub.I.Play(Sfx.Flick, 0.6f, 0.7f + t * 0.4f); }
                for (int i = 0; i < 4; i++)
                {
                    Boom b = booms[i];
                    if (b.Gone) continue;
                    // Folded or reaching, they are flung out straight.
                    Aim(b, Mathf.Lerp(Mathf.Lerp(20f, 62f, from), 12f, k), Mathf.Lerp(Mathf.Lerp(130f, 77f, from), 26f, k), Mathf.Lerp(from, 0.7f, k));
                    if (t < 1.6f + i * 0.4f) continue;
                    b.Gone = true;
                    Vector3 r = b.Root.right, at = b.Top.position;
                    Bones.Shed(b.Top, V(r.y, -r.x, 0f) * 15f + r * 5f + Vector3.back * (3f + 5f * i));
                    Vfx.I.Fireball(at, 1.8f, Amber);
                    Effects.I.Burst(at, Amber, 1.8f, 14);
                    AudioHub.I.Play(Sfx.Boom, 0.8f, 1.1f);
                    Juice.I.Shake(0.35f);
                    ship.Kick(-r * 5f, V(0f, 0f, (i % 2 == 0 ? 1f : -1f) * 40f));
                }
                yield return null;
            }
            // Bare, and burning from end to end.
            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                ship.Lean = V(9f * t, 0f, -11f * t);
                ship.Shift = V(0f, -2.4f * t * t, 1.5f * t);
                if ((burst -= Time.deltaTime) <= 0f)
                {
                    burst = 0.14f;
                    Vfx.I.Fireball(deck.TransformPoint(V(Random.Range(-3f, 3f), 1.6f, Random.Range(-7f, 8f))), Random.Range(0.7f, 1.4f), Amber);
                    AudioHub.I.Play(Sfx.Boom, 0.5f, Random.Range(0.5f, 0.8f));
                }
                yield return null;
            }
            Blast(5f);
        }
    }

    /// <summary>
    /// The blockade ship's gun booms on the ring: solid, a quarter turn apart, stepping clockwise on each click. They cock back
    /// before a click, which is the time to get ready; keep in your quarter and go round with it.
    /// </summary>
    public sealed class RatchetArms : Standing
    {
        const float Half = 0.07f, TurnTime = 0.5f, Cock = 0.4f, Quarter = Mathf.PI * 0.5f;
        float[] clicks;
        MeshRenderer[] marks;
        int clicked;

        /// <summary>The angle of the first arm when they came down.</summary>
        public float First { get; private set; }
        public float Angle => AngleAt(Age);
        /// <summary>How many strokes have begun.</summary>
        public int Clicked => clicked;
        /// <summary>0 folded at the hull, 1 down on the ring.</summary>
        public float Reach => Tunnel.EaseInOut(Warned01) * (1f - Left01);

        public static RatchetArms Create(Transform parent, float first, float[] clicks, float warn, Color color)
        {
            RatchetArms a = New<RatchetArms>(parent, "Ratchet Arms", warn, clicks[clicks.Length - 1] + TurnTime + 0.35f, true);
            a.First = first; a.clicks = clicks;
            a.marks = new MeshRenderer[4];
            for (int i = 0; i < 4; i++) a.marks[i] = Mark(a.transform, first + i * Quarter, Half);
            return a;
        }

        float AngleAt(float at)
        {
            float a = First, t = at - WarnTime;
            foreach (float c in clicks)
            {
                if (t >= c) a -= Quarter * Mathf.Clamp01((t - c) / TurnTime);
                else if (t > c - Cock) a += 0.09f * Mathf.Sin((t - c + Cock) / Cock * Mathf.PI);
            }
            return a;
        }

        /// <summary>How far past an arm, 0 to a quarter, going anticlockwise.</summary>
        float Past(float angle, float at) => Mathf.Repeat(angle - AngleAt(at), Quarter);

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, past = Past(Mathf.Atan2(p.y, p.x), at);
            return r > 0.8f - hull && Mathf.Min(past, Quarter - past) < Half + Mathf.Atan(hull / Mathf.Max(0.1f, r));
        }

        // Every place on the ring is swept at each click, so there is no angle to wait at: the answer is a lane that moves.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.25f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float now = Mathf.Max(Age, WarnTime);
            return angle - Past(angle, now) + Quarter * 0.5f + AngleAt(now + 0.15f) - AngleAt(now);
        }

        protected override void Draw(float dt)
        {
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
            if (clicked >= clicks.Length || Age < WarnTime + clicks[clicked]) return;
            clicked++;
            AudioHub.I.Play(Sfx.Hit, 1f, 0.7f);
            AudioHub.I.Play(Sfx.Flick, 1f, 0.6f);
            Juice.I.Shake(0.22f);
        }

        protected override void OnStrike() => AudioHub.I.Play(Sfx.Boom, 0.5f, 0.6f);
    }

    /// <summary>
    /// Stage 4, SPANLAYER: a six-legged construction machine. It walls off the ring with girders, chord after chord, until all that is left
    /// is a slot from one side of the tunnel to the other; then it lays one across your end of the slot, and only a
    /// roll gets you to the other. Its hopper swings open each time it reaches for a beam; under it is the heart.
    /// </summary>
    public sealed class Spanlayer : KitBoss
    {
        static readonly Color Steel = new Color(0.66f, 0.68f, 0.74f), Plate = new Color(0.6f, 0.42f, 0.17f), Dark = new Color(0.2f, 0.2f, 0.25f), Beam = new Color(0.85f, 0.5f, 0.14f), Work = new Color(0.7f, 0.86f, 1f), Hot = new Color(1f, 0.16f, 0.06f);
        const float Side = Mathf.PI * 0.5f;

        readonly Transform[] thighs = new Transform[6], shins = new Transform[6];
        readonly List<Transform> loose = new List<Transform>();
        Transform lid, beam, workLamp, body, cover, wounds;
        Timed hopper;
        Part box;
        float walk, open, carry, beamTurn, pace;

        protected override float Uptime => 0.4f;

        protected override void Build()
        {
            Body.Radius = R * 0.55f;
            // The last span it laid, which it stands on, torn off at both ends.
            Forge.Weld(Hull, "Span", Plate, 0f, s =>
            {
                s.Truss(new Vector2(-R * 1.3f, -R * 1.02f), new Vector2(R * 1.3f, -R * 1.02f), 0.9f, 1.3f, 1.8f, 0.3f, 12);
                for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 3; i++) s.Beam(new Vector3(k * R * 1.28f, -R * (0.94f + 0.08f * i), 0.4f), new Vector3(k * R * (1.42f + 0.05f * i), -R * (0.9f + 0.17f * i), 0.2f), 0.18f);
            });
            Forge.Weld(Hull, "Fresh Welds", Hot, 1.5f, s => { for (int i = 0; i < 5; i++) s.Box(new Vector3((i - 2) * R * 0.44f, -R * 0.925f, -0.16f), new Vector3(0.5f, 0.07f, 0.08f)); });
            body = new GameObject("Carapace").transform;
            body.SetParent(Hull, false);
            Forge.Weld(body, "Frame", Dark, 0f, s =>
            {
                s.Box(new Vector3(0f, 0f, 0.2f), new Vector3(R * 1.02f, R * 0.26f, 2.4f)).Box(new Vector3(0f, -R * 0.17f, 0f), new Vector3(R * 0.66f, R * 0.16f, 2.2f));
                for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 3; i++) s.Rod(new Vector3(k * R * 0.2f, R * (0.05f - 0.07f * i), -1.2f), new Vector3(k * R * 0.5f, R * (0.1f - 0.09f * i), -0.9f), 0.13f);
            });
            // A low carapace, each plate lapping the next, swept back to a point at either side.
            for (int k = -1; k <= 1; k += 2)
                for (int i = 0; i < 3; i++)
                {
                    Transform p = Forge.Weld(body, "Plating", i % 2 == 0 ? Steel : Plate, 0f, s => s.Box(Vector3.zero, new Vector3(R * 0.25f, R * (0.36f - 0.07f * i), 0.5f), Quaternion.Euler(8f, k * (14f + 12f * i), -k * (5f + 8f * i))));
                    p.localPosition = new Vector3(k * R * (0.27f + 0.17f * i), R * (0.05f - 0.03f * i), -1.35f + 0.3f * i);
                    if (i == 1) loose.Add(p);
                }
            Forge.Weld(body, "Brow", Steel, 0f, s => s.Box(new Vector3(0f, R * 0.18f, -1.3f), new Vector3(R * 0.42f, R * 0.12f, 0.8f), Quaternion.Euler(25f, 0f, 0f)).Box(new Vector3(0f, -R * 0.33f, -1.1f), new Vector3(R * 0.4f, R * 0.08f, 0.9f), Quaternion.Euler(-20f, 0f, 0f)));
            wounds = Forge.Weld(body, "Wounds", Look.Danger, 1.8f, s => { for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 4; i++) s.Box(new Vector3(k * R * (0.36f + 0.05f * i), R * (0.07f - 0.05f * (i % 3)), -1.02f), new Vector3(R * 0.09f, 0.08f, 0.1f), Forge.Turn(i * 47f)); });
            wounds.gameObject.SetActive(false);
            workLamp = Forge.Weld(body, "Work Light", Work, 2.6f, s => s.Box(new Vector3(0f, -R * 0.25f, -1.5f), new Vector3(R * 0.34f, R * 0.07f, 0.3f)));
            Band(body, R * 0.17f, R * 0.22f, 0.9f, Steel, 0f, -1.6f);
            cover = Drum(body, 8, R * 0.18f, 0.4f, Plate, -2.4f);        // over the core, till the hopper goes
            Forge.Weld(cover, "Bolts", Dark, 0f, s => { s.Box(new Vector3(0f, 0f, -0.25f), new Vector3(R * 0.3f, R * 0.05f, 0.2f)).Box(new Vector3(0f, 0f, -0.25f), new Vector3(R * 0.05f, R * 0.3f, 0.2f)); });
            for (int i = 0; i < 6; i++)
            {
                thighs[i] = Leg(body, R * 0.62f, 1.05f, false);
                shins[i] = Leg(thighs[i], R * 0.98f, 0.8f, true);
                shins[i].localPosition = new Vector3(R * 0.62f, 0f, 0f);
            }
            beam = new GameObject("Beam").transform;
            beam.SetParent(NewNode("Carried").transform, false);
            Forge.Weld(beam, "Girder", Steel, 0f, s => s.Truss(new Vector2(0f, -R * 0.85f), new Vector2(0f, R * 0.85f), 0f, 0.7f, 0.6f, 0.18f, 9));
            Forge.Weld(beam, "Hot Edge", Beam, 1.6f, s => { for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * 0.4f, 0f, -0.35f), new Vector3(0.08f, R * 1.7f, 0.08f)); });

            // A weak point's own node is turned to face the centre: its +Y is inward, so the hopper is built downward.
            box = WeakPoint("Hopper", Side, 0.75f, 60, Hot, 0.5f, -0.4f);
            for (int s = -1; s <= 1; s += 2) Slab(box.T, new Vector3(0.35f, R * 0.44f, 2.2f), new Vector3(R * 0.3f * s, 0f, 0f), Steel, 9f * s);
            Slab(box.T, new Vector3(R * 0.56f, R * 0.4f, 0.3f), new Vector3(0f, 0f, 1f), Plate);
            Forge.Weld(box.T, "Stock", Steel, 0f, s => { for (int i = 0; i < 4; i++) { Vector2 at = new Vector2((i - 1.5f) * R * 0.13f, R * 0.2f), to = at + new Vector2((i - 1.5f) * 0.4f, -R * (0.62f + 0.07f * (i % 2))); s.Truss(at, to, 0.5f, 0.5f, 0.4f, 0.13f, 6); } });
            Lamp(box.T, MeshKit.Box(new Vector3(R * 0.46f, R * 0.3f, 0.5f)), new Vector3(0f, R * 0.03f, -0.3f));
            Forge.Weld(box.T, "Grate", Dark, 0f, s =>
            {
                for (int i = 0; i < 5; i++) s.Box(new Vector3((i - 2f) * R * 0.1f, R * 0.03f, -0.62f), new Vector3(0.2f, R * 0.32f, 0.16f));
                for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(0f, R * (0.03f + 0.16f * k), -0.6f), new Vector3(R * 0.52f, 0.3f, 0.3f));
            });
            lid = new GameObject("Lid").transform;
            lid.SetParent(box.T, false);
            lid.localPosition = new Vector3(0f, R * 0.2f, -1f);
            Forge.Weld(lid, "Hatch", Plate, 0f, s =>
            {
                s.Box(new Vector3(0f, -R * 0.2f, 0f), new Vector3(R * 0.58f, R * 0.4f, 0.25f));
                for (int i = 0; i < 3; i++) s.Box(new Vector3(0f, -R * (0.08f + 0.11f * i), -0.2f), new Vector3(R * (0.52f - 0.06f * i), R * 0.05f, 0.2f));
            });
            Forge.Weld(lid, "Hot Edge", Beam, 1.5f, s => { for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(k * R * 0.2f, -R * 0.36f, -0.16f), new Vector3(R * 0.1f, 0.13f, 0.1f), Forge.Turn(35f)); });

            Heart("Power Core", 55, Hot, R * 0.16f, -1.7f);
            Guard(hopper = new Timed(1f), box, Core);
        }

        /// <summary>One joint of a leg: a girder with an armoured sleeve and a ram beside it; a shin ends in a spike.</summary>
        static Transform Leg(Transform on, float length, float width, bool shin)
        {
            Transform t = new GameObject("Leg").transform;
            t.SetParent(on, false);
            Forge.Weld(t, "Girder", Dark, 0f, s =>
            {
                s.Truss(Vector2.zero, new Vector2(length * (shin ? 0.86f : 1f), 0f), 0f, width * 0.8f, width * 0.7f, width * 0.24f, 5);
                s.Rod(new Vector3(length * 0.1f, width * 0.6f, 0f), new Vector3(length * 0.7f, width * 0.35f, 0f), width * 0.13f, 6);
            });
            Forge.Weld(t, "Sleeve", shin ? Plate : Steel, 0f, s =>
            {
                s.Box(new Vector3(length * (shin ? 0.3f : 0.55f), 0f, -width * 0.25f), new Vector3(length * 0.46f, width, width * 0.7f), Forge.Turn(shin ? -3f : 3f));
                s.Rod(new Vector3(0f, 0f, -width * 0.7f), new Vector3(0f, 0f, width * 0.6f), width * 0.72f, 8);
                if (shin) s.Rod(new Vector3(length * 0.8f, 0f, 0f), new Vector3(length * 1.02f, 0f, 0f), width * 0.55f, 5, 0f);
            });
            Forge.Weld(t, "Joint Light", Work, 1.3f, s => s.Box(new Vector3(0f, 0f, -width * 0.75f), new Vector3(width * 0.5f, width * 0.12f, 0.06f)));
            return t;
        }

        protected override IEnumerator Round()
        {
            float slot = G.Player.Angle, side = slot + Side, step = Halved ? 0.7f : 0.85f, beat = RollGap + 0.55f;
            int caps = Halved ? 3 : 2;
            yield return FaceTo(slot, 1f);
            // Two girders a side cover all the ring but the two ends of the slot. You are standing in one already.
            float lifted = FightTime + step * 4f + beat * caps + 0.6f;
            foreach (float d in new[] { 0.9f, -0.9f, 0.64f, -0.64f })
            {
                yield return Reach(step, side);
                LayChord(d > 0f ? side : side + Mathf.PI, Mathf.Abs(d), Beam, 1.2f, lifted - FightTime - 1.2f);
            }
            for (int i = 0; i < caps; i++)
            {
                float end = Mathf.Cos(Tunnel.Delta(slot, G.Player.Angle)) > 0f ? slot : slot + Mathf.PI;
                yield return FaceTo(end, 0.6f);
                yield return Reach(0.9f, end);
                // Off again in time to roll back before the next.
                LayChord(end, 0.9f, Hot, 1.3f, 1.5f);
                yield return Wait(beat - 1.5f);
            }
            // The wall is up: it reloads, and throws the wreckage at you.
            yield return FaceTo(G.Player.Angle, 0.7f);
            hopper.Show(3.4f);
            for (int i = 0; i < (Halved ? 3 : 2); i++) { Hurl(G.Player.Angle, Beam, 0.9f, 11f); yield return Wait(1f); }
            yield return Wait(Halved ? 0.4f : 1.2f);
        }

        /// <summary>Walk round on its six feet until its back, and the hopper, is over this angle.</summary>
        IEnumerator FaceTo(float angle, float seconds)
        {
            float from = Spin, turn = Tunnel.Delta(Spin, angle - Side);
            pace = Mathf.Abs(turn) > 0.1f ? 1f : 0.3f;
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / seconds;
                Spin = Tunnel.Wrap(from + turn * Tunnel.EaseInOut(t));
                yield return null;
            }
            pace = 0f;
        }

        /// <summary>The hopper swings open, a beam comes out and is swung round the way it will lie.</summary>
        IEnumerator Reach(float seconds, float lie)
        {
            hopper.Show(seconds + 0.35f);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / seconds;
                carry = t;
                beamTurn = Mathf.LerpAngle(Spin * Mathf.Rad2Deg + 90f, lie * Mathf.Rad2Deg, Tunnel.EaseInOut(t));
                yield return null;
            }
            carry = 0f;
            AudioHub.I.Play(Sfx.WallPass, 0.5f, 0.7f);
        }

        protected override void OnPartDestroyed(Part p) { CoreOpen = true; cover.gameObject.SetActive(false); Effects.I.Debris(PartPos(p), Beam, 14, 1.6f); }     // the core is bare now
        protected override void OnLit(Part p, bool lit) { if (lit) AudioHub.I.Play(Sfx.Flick, 0.5f, 0.5f); }
        protected override void OnHalved()
        {
            workLamp.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Look.Danger, 2.6f);
            foreach (Transform p in loose) { Effects.I.Debris(p.position, Steel, 6, 1.4f); p.gameObject.SetActive(false); }
            wounds.gameObject.SetActive(true);
        }

        protected override void Pose(float dt)
        {
            walk += dt * (pace > 0f ? 13f * pace : 1.6f);
            float lift = pace > 0f ? 13f : 2f;
            for (int i = 0; i < 6; i++)
            {
                int pair = i % 3;
                bool right = i < 3;
                float s = Mathf.Sin(walk + i * Mathf.PI), up = 38f - pair * 26f + s * lift;      // knees up, feet down on the span
                thighs[i].localPosition = new Vector3(R * (right ? 0.42f : -0.42f), 0f, 0.9f - pair * 0.9f);
                thighs[i].localRotation = Quaternion.Euler(0f, 0f, right ? up : 180f - up);
                shins[i].localRotation = Quaternion.Euler(0f, 0f, right ? -98f - s * lift : 98f + s * lift);
            }
            body.localPosition = new Vector3(0f, Mathf.Sin(walk * 2f) * (pace > 0f ? 0.18f : 0.07f), 0f);
            open = Mathf.MoveTowards(open, State == St.Fight && hopper.Open(box) ? 1f : 0f, dt * 5f);
            lid.localRotation = Quaternion.Euler(118f * open, 0f, 0f);
            beam.gameObject.SetActive(carry > 0.05f);
            beam.localPosition = new Vector3(0f, 0f, Mathf.Lerp(-0.6f, -4.5f, carry));
            beam.localRotation = Quaternion.Euler(0f, 0f, beamTurn);
        }

        /// <summary>It steps back off the span, loses its footing, and goes down with its bridge.</summary>
        protected override IEnumerator Die()
        {
            pace = 0.6f;
            yield return Glide(1.3f, BodyAngle, 0f, Z + 7f);
            pace = 0f;
            yield return Wait(0.45f);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.4f);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 16f) * 7f * t - 5f * t);
                pace = 1.6f;
                yield return null;
            }
            yield return FallAway(2.4f);
        }
    }

    /// <summary>
    /// The lane-clearing engine (RSG-T112, rebuilt in RSG-T196, and the worked example in docs/BOSS_KIT.md). A yellow works engine:
    /// a V of scarred steel on hydraulic rams at its nose, cab and lamps over it, three exhaust stacks and crawler tracks behind,
    /// two arms that pick rocks up and throw them. On a slewing ring behind the V ride fourteen long blades. They are carried folded
    /// in a stack on each side; to clear the lane they sweep round the ring, run out to full length and lock into one wall that fills it, but for
    /// one torn gap, somewhere new every pass, with the furnace's fire door behind it.
    /// </summary>
    public sealed class Plough : KitBoss
    {
        static readonly Color Paint = new Color(1.15f, 0.62f, 0.16f), Dark = new Color(0.5f, 0.5f, 0.54f), Fire = new Color(1f, 0.3f, 0.04f), Worn = new Color(1f, 0.46f, 0.14f), Beam = new Color(1f, 0.86f, 0.55f), Rock = new Color(0.55f, 0.3f, 0.2f);
        const int Blades = 14;
        const float NotchHalf = 0.4f, Reach = 10.6f, Root = 3.2f, Folded = 3.9f;       // Folded: how much of a blade is run in when it is carried
        const float Arc = (Tunnel.TwoPi - NotchHalf * 2f) / Blades;

        /// <summary>Lit while the fire is up; it feels only what comes in through the notch.</summary>
        sealed class ThroughNotch : Lock
        {
            public bool Hot;
            public override bool Open(Part p) => Hot;
            public override bool Accepts(Part p, float angle, KitBoss boss) => Hot && Mathf.Abs(Tunnel.Delta(boss is Plough b ? b.Spin : 0f, angle)) < NotchHalf;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Hot && boss is Plough b ? b.Spin : float.NaN;
        }

        /// <summary>One blade of the wall: an inner board hinged on the slewing ring and an outer one that runs out along it.</summary>
        sealed class Leaf
        {
            public Transform Pivot, Outer;
            public Skeleton.Hinge Tilt;
            public Skeleton.Spring Turn, Run;
            public float Slot, Late;        // where it goes in the wall, against the notch; how long after the first it starts
            public float Bent;
            public Transform[] Torn;        // the glowing ragged edges, shown only beside the notch
        }

        readonly Leaf[] leaves = new Leaf[Blades];
        readonly Skeleton.Hinge[] boards = new Skeleton.Hinge[2], stacks = new Skeleton.Hinge[3], flaps = new Skeleton.Hinge[3];
        readonly Skeleton.Hinge[,] teeth = new Skeleton.Hinge[2, 4], claws = new Skeleton.Hinge[2, 3];
        readonly Skeleton.Limb[] arms = new Skeleton.Limb[2];
        readonly Skeleton.Turret[] lamps = new Skeleton.Turret[2];
        readonly Transform[] rocks = new Transform[2], shoes = new Transform[28], lenses = new Transform[2];
        readonly Skeleton.Beat[] throws = { new Skeleton.Beat(0.55f, 0.13f, 0.2f, 0.6f), new Skeleton.Beat(0.55f, 0.13f, 0.2f, 0.6f) };
        readonly Skeleton.Beat lunge = new Skeleton.Beat(1f, 0.22f, 1.6f, 0.9f);
        Skeleton.Float frame, prow, cab;
        Transform engine, head, door;
        Skeleton.Spring doorTurn, doorOut;
        ThroughNotch fire;
        float level, smoke, spreadFor, belt;        // level: seconds until the wall is level with the ring
        bool spread, locked;
        int puff, hand;
        Material steel, scar, paint, hazard, iron;

        protected override float Uptime => 0.2f;
        protected override float BodyDepth => 1.9f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = R * 0.95f;
            steel = Skins.Of(Surface.Plate, new Color(0.3f, 0.31f, 0.35f), 2.4f, 0.03f);
            scar = Skins.Of(Surface.Plate, new Color(0.27f, 0.265f, 0.26f), 3.4f, 0.03f);
            paint = Skins.Of(Surface.Plate, new Color(0.62f, 0.33f, 0.07f), 2.2f, 0.05f);
            iron = Skins.Of(Surface.Plate, new Color(0.13f, 0.125f, 0.135f), 1.4f, 0.03f);
            hazard = Skins.Of(Surface.Hazard, new Color(0.62f, 0.44f, 0.1f), 1.5f, 0.08f);

            engine = NewNode("Engine");
            BuildEngine();
            BuildWall();
            BuildProw();
            for (int s = 0; s < 2; s++) BuildArm(s, s == 0 ? -1f : 1f);

            frame = Bones.Hang(engine, 0.7f, 0.42f);
            frame.Breath = 0.22f; frame.Roll = 1.5f;
            // Rams last, so they are aimed after everything they join has moved.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++) RamBetween(engine, new Vector3(s * 1.7f, k == 0 ? -2.2f : 0.9f, 1.4f), prow.T, new Vector3(s * 1.5f, k == 0 ? -1.9f : 0.6f, 0.5f), 0.34f);

            Heart("Furnace", 100, Fire, 1f, 1.6f);
            door = Core.T;
            Lamp(door, MeshKit.Arc(2.4f, 6.9f, -NotchHalf - 0.06f, NotchHalf * 2f + 0.12f, 8, 0.25f), new Vector3(0f, 0f, -0.35f));
            // Fire bars across it, in a heavy frame, all of it inside the ring: the way through the gap goes over the top of them (RSG-T212).
            for (int i = 0; i < 4; i++) MeshKit.Child(door, "Frame", MeshKit.Arc(3.2f + i * 1.15f, 3.55f + i * 1.15f, -NotchHalf - 0.1f, NotchHalf * 2f + 0.2f, 6, 0.4f), iron, new Vector3(0f, 0f, -0.6f), Vector3.zero);
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-NotchHalf - 0.06f, NotchHalf + 0.06f, i / 6f);
                MeshKit.Child(door, "Bar", Foundry.Lathe("plough fire bar", 6, new Vector2(3f, 0f), new Vector2(3f, 0.13f), new Vector2(6.9f, 0.2f), new Vector2(6.9f, 0f)), iron, new Vector3(0f, 0f, -0.68f), Quaternion.LookRotation(Spot(a, 1f), Vector3.back).eulerAngles);
            }
            Guard(fire = new ThroughNotch(), Core);
        }

        /// <summary>Everything that stands still on the engine is welded together at the end; the joints hang on it.</summary>
        void BuildEngine()
        {
            var back = new Vector3(0f, 180f, 0f);       // parts have their noses at +z, and you are at -z
            Transform body = new GameObject("Body").transform;
            body.SetParent(engine, false);
            Kitbash.Job Yellow(string part) => Kitbash.Of(part).Paint(Livery.Grey, Paint, 0f);
            Kitbash.Job Grey(string part) => Kitbash.Of(part).Paint(Livery.Grey, Dark, 0f);

            Yellow("VoidWhale_Main_End").Fill(8.2f, 4.2f, 5f).Put(body, new Vector3(0f, -0.7f, 4.2f), back);
            Grey("Cylinderical_CoreMain").Fill(4.6f, 4.6f, 9f).Put(body, new Vector3(0f, 1.5f, 6.6f), back);         // the boiler
            Grey("Cylinderical_CoreShort").Fill(5.6f, 5.6f, 1.6f).Put(body, new Vector3(0f, 0f, 1.5f), back);         // what the slewing ring turns on
            for (int s = -1; s <= 1; s += 2)
            {
                Yellow("StriderOx_Engine").Fit(6f).Mirror(s < 0).Put(body, new Vector3(s * 3.5f, 1.9f, 4.4f), back);
                Grey("HyperFalcon_Engine").Fit(3.6f).Mirror(s < 0).Put(body, new Vector3(s * 4.3f, -0.5f, 3.4f), back);
                Grey("SpaceSphinx_MainPipe").Fit(3f).Mirror(s < 0).Put(body, new Vector3(s * 2.1f, 3.3f, 5.2f), new Vector3(-90f, 0f, 0f));
                Yellow("GalacticLeopard_Parts_Fender").Fill(2.6f, 1.5f, 6.4f).Mirror(s < 0).Put(body, new Vector3(s * 2.9f, -3.1f, 3.6f), back);
                BuildTrack(s);
            }

            // The cab rides on its own springs, high enough to see over the V.
            Transform house = Joint(engine, "Cab", new Vector3(0f, 3.3f, 2.2f));
            Yellow("Bridge_Cockpit").Fill(5f, 2.5f, 3f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, Paint, 0f).Put(house, Vector3.zero, back);
            // Armoured shutters over the part's own small ports, raked back, with one narrow slit left to see through.
            Transform glass = Joint(house, "Windows", new Vector3(0f, 1.3f, -1.5f));
            glass.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            MeshKit.Child(glass, "Frame", Foundry.Hull("plough windows", new Foundry.Rib(-0.12f, 4.3f, 1.05f, 0.22f), new Foundry.Rib(0.4f, 4.7f, 1.3f, 0.25f)), iron, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 3; i++) MeshKit.Child(glass, "Louvre", Foundry.Hull("plough louvre", new Foundry.Rib(-0.2f, 3.8f, 0.12f, 0.04f), new Foundry.Rib(0.12f, 4.1f, 0.34f, 0.08f)), i == 1 ? scar : paint, new Vector3(0f, i == 0 ? 0.42f : -0.02f - 0.32f * (i - 1), -0.14f), new Vector3(i == 0 ? 14f : -14f, 0f, 0f));
            for (int i = 0; i < 5; i++) MeshKit.Child(glass, "Slit", MeshKit.Box(new Vector3(i == 3 ? 0.3f : 0.6f, 0.085f, 0.06f)), Look.Glow(Beam, 1.15f), new Vector3((i - 2) * 0.74f, 0.2f, -0.16f), Vector3.zero);
            for (int i = 0; i < 4; i++) MeshKit.Child(glass, "Post", MeshKit.Box(new Vector3(0.12f, 0.9f, 0.16f)), iron, new Vector3((i - 1.5f) * 0.74f, 0f, -0.3f), Vector3.zero);
            MeshKit.Child(house, "Visor", Foundry.Hull("plough visor", new Foundry.Rib(-0.7f, 4.4f, 0.16f, 0.05f), new Foundry.Rib(0.6f, 5f, 0.3f, 0.1f)), hazard, new Vector3(0f, 2.14f, -1.75f), new Vector3(10f, 0f, 0f));
            Grey("Bridge_Dish").Fit(1.1f).Pivot(0f, 0f, -1f).Put(house, new Vector3(1.6f, 2.9f, 0.4f), new Vector3(-30f, 160f, 0f));
            Grey("Storage_AntennaShort").Tall(1.8f).Pivot(0f, -1f, 0f).Put(house, new Vector3(-1.7f, 2.4f, 0.6f));
            cab = Bones.Hang(house, 1.3f, 0.3f);
            cab.Breath = 0.05f; cab.Roll = 1.2f;
            for (int s = 0; s < 2; s++)
            {
                Transform mount = Joint(house, "Lamp mount", new Vector3(s == 0 ? -1.25f : 1.25f, 2.35f, -0.7f));
                mount.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Transform swivel = Joint(mount, "Swivel", Vector3.zero), barrel = Joint(swivel, "Head", new Vector3(0f, 0.5f, 0f));
                Grey("Bridge_TurretNeck").Tall(0.5f).Pivot(0f, -1f, 0f).Put(swivel);
                Kitbash.Of("StarSparrow_Thruster").Fill(0.95f, 0.95f, 0.8f).Paint(Livery.Grey, Paint, 0f).Put(barrel);
                lenses[s] = MeshKit.Child(barrel, "Lens", MeshKit.Prism(12, 0.4f, 0.1f), Look.Glow(Beam, 3f), new Vector3(0f, 0f, 0.4f), Vector3.zero).transform;
                lamps[s] = Bones.Gun(swivel, barrel, 60f, 30f, 50f, 160f);
            }

            for (int i = 0; i < 3; i++)
            {
                float tall = i == 1 ? 6.2f : 5f;
                Transform stack = Joint(engine, "Stack", new Vector3((i - 1) * 2.75f, 2.6f, i == 1 ? 7.4f : 5.4f));
                stack.localRotation = Quaternion.Euler(6f, 0f, (1 - i) * 5f);
                Grey("VoidWhale_Parts_TurretLink").Fill(1.9f, 0.9f, 1.9f).Put(stack, new Vector3(0f, 0.3f, 0f));
                Grey("VoidWhale_Parts_Pipe").Fill(1.15f, tall, 1.15f).Pivot(0f, -1f, 0f).Put(stack);
                Yellow("StarSparrow_Thruster").Fill(1.55f, 1.55f, 0.9f).Put(stack, new Vector3(0f, tall * 0.62f, 0f), new Vector3(-90f, 0f, 0f));
                MeshKit.Child(stack, "Mouth", Foundry.Lathe("plough mouth", 14, new Vector2(-0.6f, 0.62f), new Vector2(0.1f, 0.86f), new Vector2(0.5f, 0.95f), new Vector2(0.5f, 0.72f), new Vector2(-0.3f, 0.5f), new Vector2(-0.3f, 0f)), scar, new Vector3(0f, tall, 0f), new Vector3(-90f, 0f, 0f));
                MeshKit.Child(stack, "Embers", MeshKit.Prism(12, 0.66f, 0.05f), Look.Glow(Fire, 1.8f), new Vector3(0f, tall + 0.12f, 0f), new Vector3(90f, 0f, 0f));
                // A rain flap that each puff knocks open.
                Transform flap = Joint(stack, "Flap", new Vector3(0f, tall + 0.55f, 0.85f));
                MeshKit.Child(flap, "Lid", MeshKit.Prism(12, 0.9f, 0.14f), iron, new Vector3(0f, 0f, -0.85f), new Vector3(90f, 0f, 0f));
                flaps[i] = Bones.Bend(flap, Vector3.right, -4f, 100f, 3.2f, 0.22f);
                stacks[i] = Bones.Bend(stack, new Vector3(0.35f, 0f, 1f), -75f, 75f, 1.7f, 0.18f);
            }
            Kitbash.Join(body);
        }

        void BuildTrack(int side)
        {
            Transform pod = Joint(engine, "Track", new Vector3(side * 2.9f, -4.3f, 3.6f));
            Kitbash.Of("VoidWhale_Main_Side").Fill(1.3f, 1.3f, 5.2f).Paint(Livery.Grey, Dark, 0f).Put(pod);
            for (int i = -1; i <= 1; i++) MeshKit.Child(pod, "Wheel", Foundry.Lathe("plough wheel", 12, new Vector2(-0.85f, 0f), new Vector2(-0.85f, 0.45f), new Vector2(-0.6f, 0.72f), new Vector2(0.6f, 0.72f), new Vector2(0.85f, 0.45f), new Vector2(0.85f, 0f)), scar, new Vector3(0f, 0f, i * 2.1f), new Vector3(0f, 90f, 0f));
            Mesh shoe = Foundry.Merge("plough shoe", (MeshKit.Box(new Vector3(1.9f, 0.16f, 0.78f)), Matrix4x4.identity), (MeshKit.Box(new Vector3(1.9f, 0.3f, 0.16f)), Foundry.At(0f, 0.2f, 0f)), (MeshKit.Box(new Vector3(0.24f, 0.36f, 0.6f)), Foundry.At(0f, -0.2f, 0f)));
            for (int i = 0; i < 14; i++) shoes[(side < 0 ? 0 : 14) + i] = MeshKit.Child(pod, "Shoe", shoe, iron, Vector3.zero, Vector3.zero).transform;
        }

        /// <summary>The V. Each board is bent plate: curled forward top and bottom as a plough's is, highest at its outer end, with a course
        /// of warning stripes, bolted ribs, and four cutting teeth that chatter on their own hinges.</summary>
        void BuildProw()
        {
            Transform nose = Joint(engine, "Prow", new Vector3(0f, -1f, -1.2f));
            prow = Bones.Hang(nose, 1.5f, 0.35f);
            prow.Breath = 0.05f; prow.Roll = 0.6f;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Transform board = Joint(nose, "Board", new Vector3(0f, 0f, -3.2f));
                Vector3 At(float u, float v)
                {
                    float x = 4.3f * u, foot = -3f - 0.2f * u, top = 1.35f + 1.5f * u * u, y = Mathf.Lerp(foot, top, v), c = 2f * v - 1f;
                    return new Vector3(s * x, y, 0.74f * x - 0.85f * c * c - 0.35f * c * c * c * c);
                }
                Vector3 Ahead(Vector3 p, float by) => p + new Vector3(-s * 0.55f, 0f, -0.83f) * by;
                MeshKit.Child(board, "Mouldboard", Foundry.Sheet("plough board" + i, 8, 10, At, (u, v) => 0.3f), steel, Vector3.zero, Vector3.zero);
                MeshKit.Child(board, "Stripes", Foundry.Sheet("plough stripes" + i, 8, 2, (u, v) => Ahead(At(Mathf.Lerp(0.05f, 0.98f, u), Mathf.Lerp(0.78f, 0.95f, v)), 0.09f), (u, v) => 0.1f), hazard, Vector3.zero, Vector3.zero);
                MeshKit.Child(board, "Edge", Foundry.Sheet("plough edge" + i, 8, 2, (u, v) => Ahead(At(u, Mathf.Lerp(-0.03f, 0.12f, v)), 0.12f), (u, v) => 0.42f), scar, Vector3.zero, Vector3.zero);
                MeshKit.Child(board, "Lip", Foundry.Sheet("plough lip" + i, 8, 1, (u, v) => Ahead(At(u, Mathf.Lerp(0.965f, 1.01f, v)), 0.14f), (u, v) => 0.46f), paint, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 4; k++)
                {
                    // Ribs with bolts down them, and the scores of old impacts between.
                    float u = 0.2f + k * 0.25f;
                    MeshKit.Child(board, "Rib", Foundry.Sheet($"plough rib{i}{k}", 1, 8, (a, v) => Ahead(At(u + (a - 0.5f) * 0.035f, Mathf.Lerp(0.14f, 0.76f, v)), 0.1f), (a, v) => 0.12f), paint, Vector3.zero, Vector3.zero);
                    for (int b = 0; b < 5; b++) MeshKit.Child(board, "Bolt", MeshKit.Ico(0.1f, 0), scar, Ahead(At(u, 0.2f + b * 0.13f), 0.13f), Vector3.zero);
                    float from = 0.24f + 0.09f * ((k * 3 + i) % 5);
                    MeshKit.Child(board, "Score", Foundry.Sheet($"plough score{i}{k}", 3, 1, (a, v) => Ahead(At(u - 0.18f + a * 0.13f, from + a * 0.14f + v * 0.035f * Mathf.Sin(a * 3f + 0.1f)), 0.03f), (a, v) => 0.03f), scar, Vector3.zero, Vector3.zero);
                    Vector3 root = Ahead(At(0.13f + k * 0.25f, 0.02f), 0.16f);
                    Transform tooth = Joint(board, "Tooth", root);
                    tooth.localRotation = Quaternion.LookRotation(new Vector3(s * 0.42f, -0.5f, -0.75f), Vector3.up);
                    MeshKit.Child(tooth, "Blade", Foundry.Hull("plough tooth", new Foundry.Rib(-0.3f, 0.72f, 0.5f, 0.1f), new Foundry.Rib(0.35f, 0.6f, 0.4f, 0.1f), new Foundry.Rib(1.25f, 0.2f, 0.1f, 0.03f)), scar, Vector3.zero, Vector3.zero);
                    teeth[i, k] = Bones.Bend(tooth, Vector3.right, -22f, 26f, 5f, 0.25f);
                }
                Kitbash.Of("StriderOx_Support").Fit(2.6f).Paint(Livery.Grey, Dark, 0f).Put(board, new Vector3(s * 1.9f, -0.5f, 3f), new Vector3(0f, s * -36f, 0f));
                Kitbash.Join(board, teeth[i, 0].T, teeth[i, 1].T, teeth[i, 2].T, teeth[i, 3].T);
                boards[i] = Bones.Bend(board, Vector3.up * -s, -16f, 20f, 1.6f, 0.4f);
            }
            // The cutwater both boards are hinged on.
            MeshKit.Child(nose, "Cutwater", Foundry.Sheet("plough cutwater", 2, 10, (u, v) =>
            {
                float x = (u - 0.5f) * 1.5f, c = 2f * v - 1f;
                return new Vector3(x, Mathf.Lerp(-3.15f, 1.5f, v), -3.62f + 0.74f * Mathf.Abs(x) - 0.85f * c * c - 0.35f * c * c * c * c);
            }, (u, v) => 0.4f), paint, Vector3.zero, Vector3.zero);
            MeshKit.Child(nose, "Horn", Foundry.Hull("plough horn", new Foundry.Rib(-6.2f, 0.1f, 0.16f, 0.02f, -3.5f), new Foundry.Rib(-5.2f, 0.6f, 0.7f, 0.15f, -3.2f), new Foundry.Rib(-4f, 1.2f, 1f, 0.25f, -2.9f)), scar, Vector3.zero, Vector3.zero);
        }

        void BuildWall()
        {
            head = Joint(engine, "Head", new Vector3(0f, 0f, 0.4f));
            MeshKit.Child(head, "Slew", Foundry.Lathe("plough slew", 36, new Vector2(-0.35f, 2.2f), new Vector2(-0.35f, 3.05f), new Vector2(-0.1f, 3.3f), new Vector2(0.4f, 3.3f), new Vector2(0.4f, 2.2f)), scar, Vector3.zero, Vector3.zero);
            for (int i = 0; i < 24; i++) MeshKit.Child(head, "Cog", MeshKit.Box(new Vector3(0.34f, 0.3f, 0.34f)), iron, Spot(i * Tunnel.TwoPi / 24f, 3.36f, 0.24f), new Vector3(0f, 0f, i * 15f));
            Kitbash.Join(head);
            // A blade: scooped across, curled forward at the tip, one edge riding over its neighbour's.
            Vector3 Face(float r, float v, float lift) => new Vector3(r - Root, (v - 0.5f) * 2f * r * Mathf.Tan(Arc * 0.5f) * 1.05f, -0.09f * (r - Root) - 0.5f * (1f - v) + 0.75f * Mathf.Sin(v * Mathf.PI) - lift - 0.9f * Mathf.Pow(Mathf.InverseLerp(8.6f, Reach, r), 2f));
            const float In = 6.9f, Out = 6.3f;
            for (int i = 0; i < Blades; i++)
            {
                var l = leaves[i] = new Leaf { Pivot = Joint(head, "Leaf", Vector3.zero) };
                Transform hinge = Joint(l.Pivot, "Hinge", new Vector3(Root, 0f, 0f));
                MeshKit.Child(hinge, "Board", Foundry.Sheet("plough inner", 6, 4, (u, v) => Face(Mathf.Lerp(Root, In, u), v, 0f), (u, v) => 0.22f), steel, Vector3.zero, Vector3.zero);
                MeshKit.Child(hinge, "Knuckle", Foundry.Lathe("plough knuckle", 10, new Vector2(-0.55f, 0f), new Vector2(-0.55f, 0.26f), new Vector2(0.55f, 0.26f), new Vector2(0.55f, 0f)), paint, new Vector3(0.1f, 0f, -0.1f), new Vector3(90f, 0f, 0f));
                l.Outer = Joint(hinge, "Outer", Vector3.zero);
                MeshKit.Child(l.Outer, "Board", Foundry.Sheet("plough outer", 8, 4, (u, v) => Face(Mathf.Lerp(Out, Reach - 0.55f, u), v, 0.26f), (u, v) => 0.22f), i % 2 == 0 ? paint : steel, Vector3.zero, Vector3.zero);
                MeshKit.Child(l.Outer, "Stripes", Foundry.Sheet("plough blade stripes", 2, 4, (u, v) => Face(Mathf.Lerp(8.55f, 9.45f, u), Mathf.Lerp(0.04f, 0.96f, v), 0.34f), (u, v) => 0.08f), hazard, Vector3.zero, Vector3.zero);
                MeshKit.Child(l.Outer, "Edge", Foundry.Sheet("plough blade edge", 2, 4, (u, v) => Face(Mathf.Lerp(9.75f, Reach - 0.2f, u), v, 0.36f), (u, v) => 0.4f), scar, Vector3.zero, Vector3.zero);
                for (int k = 0; k < 4; k++)
                    MeshKit.Child(l.Outer, "Tooth", Foundry.Hull("plough blade tooth", new Foundry.Rib(-0.2f, 0.7f, 0.5f, 0.1f), new Foundry.Rib(0.7f, 0.3f, 0.12f, 0.04f)), scar, Face(Reach - 0.35f, 0.14f + k * 0.24f, 0.2f), new Vector3(0f, 90f, 0f));
                for (int k = 0; k < 2; k++) MeshKit.Child(l.Outer, "Rib", Foundry.Sheet("plough blade rib" + k, 6, 1, (u, v) => Face(Mathf.Lerp(Out + 0.1f, 8.4f, u), 0.3f + k * 0.4f + (v - 0.5f) * 0.07f, 0.36f), (u, v) => 0.12f), iron, Vector3.zero, Vector3.zero);
                // Stiffeners behind, seen when a blade tips up or comes away.
                for (int k = 0; k < 3; k++) MeshKit.Child(l.Outer, "Stiffener", MeshKit.Box(new Vector3(3.5f, 0.14f, 0.34f)), iron, new Vector3(8.1f - Root, (k - 1) * 0.95f, k == 1 ? 0.35f : 0.05f), new Vector3(0f, 5f, 0f));
                for (int k = 0; k < 2; k++) MeshKit.Child(l.Outer, "Stiffener", MeshKit.Box(new Vector3(0.16f, 2.6f, 0.3f)), iron, new Vector3(7.2f + k * 1.7f - Root, 0f, 0.3f), Vector3.zero);
                Kitbash.Join(l.Outer);
                l.Torn = new Transform[2];
                for (int e = 0; e < 2; e++)
                {
                    int side = e;
                    l.Torn[e] = MeshKit.Child(l.Outer, "Torn", Foundry.Sheet("plough torn" + e, 14, 1, (u, v) =>
                    {
                        float bite = v * (0.035f + 0.05f * Mathf.Abs(Mathf.Sin(u * 41f + side)));
                        return Face(Mathf.Lerp(Out, Reach - 0.3f, u), side == 0 ? bite : 1f - bite, 0.42f);
                    }, (u, v) => 0.16f), Look.Glow(Worn, 1.7f), Vector3.zero, Vector3.zero).transform;
                    l.Torn[e].gameObject.SetActive(false);
                }
                // The ram that runs it out.
                Transform cylinder = Joint(hinge, "Cylinder", new Vector3(0.5f, 0f, -0.75f)), rod = Joint(l.Outer, "Rod", new Vector3(8f - Root, 0f, -1f));
                MeshKit.Child(cylinder, "Tube", RamTube(0.2f, 2.2f), iron, Vector3.zero, Vector3.zero);
                MeshKit.Child(rod, "Rod", RamTube(0.11f, 4f), scar, Vector3.zero, Vector3.zero);
                l.Tilt = Bones.Bend(hinge, Vector3.up, -100f, 60f, 1.6f, 0.4f);
                Bones.Push(cylinder, rod);
                l.Turn.At = Stowed(i);
                l.Run.At = 0f;
                l.Slot = NotchHalf + (i + 0.5f) * Arc;
            }
        }

        /// <summary>A clearing arm: shoulder, forearm, and a wrist with three hooked claws that close on a rock.</summary>
        void BuildArm(int i, float s)
        {
            Transform upper = Joint(engine, "Arm", new Vector3(s * 2.5f, 2.3f, -0.9f)), lower = Joint(upper, "Forearm", new Vector3(0f, 0f, 3.1f)), wrist = Joint(lower, "Wrist", new Vector3(0f, 0f, 2.9f));
            Kitbash.Job Yellow(string part) => Kitbash.Of(part).Paint(Livery.Grey, Paint, 0f).Mirror(s < 0f);
            Kitbash.Of("MeteorMantis_Joint").Fit(1.5f).Paint(Livery.Grey, Dark, 0f).Put(upper);
            Yellow("StriderOx_Arm").Fill(0.95f, 1.2f, 3.5f).Pivot(0f, 0f, -0.94f).Put(upper);
            Kitbash.Of("Cylinderical_Joint").Fill(1f, 0.95f, 0.95f).Paint(Livery.Grey, Dark, 0f).Put(lower);
            Yellow("ProtonLegacy_Arm").Fill(0.85f, 0.95f, 3.1f).Pivot(0f, 0f, -0.94f).Put(lower);
            Kitbash.Of("Bridge_TurretNeck").Fill(0.95f, 0.7f, 0.95f).Paint(Livery.Grey, Dark, 0f).Put(wrist, Vector3.zero, new Vector3(90f, 0f, 0f));
            RamBetween(upper, new Vector3(0f, 0.75f, 0.9f), lower, new Vector3(0f, 0.7f, 0.9f), 0.17f);
            for (int k = 0; k < 3; k++)
            {
                Transform claw = Joint(wrist, "Claw", Quaternion.Euler(0f, 0f, k * 120f) * new Vector3(0f, 0.42f, 0.25f));
                claw.localRotation = Quaternion.Euler(0f, 0f, k * 120f);
                MeshKit.Child(claw, "Hook", Foundry.Rod("plough claw", 5, 0.24f, 0f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.42f, 0.4f), new Vector3(0f, 0.5f, 0.95f), new Vector3(0f, 0.22f, 1.45f), new Vector3(0f, -0.15f, 1.65f)), scar, Vector3.zero, Vector3.zero);
                claws[i, k] = Bones.Bend(claw, Vector3.right, -45f, 30f, 3f, 0.4f);
            }
            rocks[i] = MeshKit.Child(wrist, "Rock", MeshKit.Ico(0.8f, 1, 0.22f, 5 + i), Skins.Of(Surface.Rock, Rock * 0.8f, 1.6f), new Vector3(0f, 0f, 1.05f), Vector3.zero).transform;
            rocks[i].localScale = Vector3.zero;
            arms[i] = Bones.Arm(upper, lower, wrist, 1.7f, 0.5f);
            arms[i].Elbow = new Vector3(s, 0.7f, 0f);
        }

        static Vector3 Spot(float angle, float r, float z = 0f) => new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, z);

        static Transform Joint(Transform on, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        static Mesh RamTube(float r, float length) => Foundry.Lathe($"ram {r} {length}", 10, new Vector2(-0.15f, 0f), new Vector2(-0.15f, r * 1.3f), new Vector2(0.15f, r * 1.3f), new Vector2(0.15f, r), new Vector2(length - 0.2f, r), new Vector2(length - 0.2f, r * 1.2f), new Vector2(length, r * 1.2f), new Vector2(length, 0f));

        void RamBetween(Transform a, Vector3 from, Transform b, Vector3 to, float thick)
        {
            Transform barrel = Joint(a, "Ram", from), rod = Joint(b, "Ram end", to);
            float length = (rod.position - barrel.position).magnitude;
            MeshKit.Child(barrel, "Tube", RamTube(thick, length * 0.62f), iron, Vector3.zero, Vector3.zero);
            MeshKit.Child(rod, "Rod", RamTube(thick * 0.55f, length * 0.7f), scar, Vector3.zero, Vector3.zero);
            Bones.Push(barrel, rod);
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Round()
        {
            // The first pass of each set is a cold one, quick and with nothing to shoot; then it stokes up.
            yield return Pass(false);
            for (int i = 0; i < 2; i++)
            {
                for (int k = 0; k < (Halved ? 3 : 2); k++) { yield return Throw(); yield return Wait(0.12f); }
                yield return Wait(0.35f);
                yield return Pass(true);
            }
        }

        /// <summary>An arm draws back with a rock in its claws and flings it at where you are. After half health only the right one still can.</summary>
        IEnumerator Throw()
        {
            hand = Halved ? 1 : 1 - hand;
            Skeleton.Beat b = throws[hand];
            b.Go();
            while (b.Draw > 0f || !b.Landed) yield return null;
            Hurl(G.Player.Angle, Rock, 1f, 12f);
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.5f);
            frame.Kick(new Vector3(0f, 0f, 1.5f), new Vector3(-14f, hand == 0 ? 22f : -22f, 0f));
        }

        IEnumerator Pass(bool hot)
        {
            // The gap comes round well away from the ship.
            Spin = Tunnel.Wrap(G.Player.Angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(1.3f, 2.6f));
            float warn = hot ? 1.5f : 1.25f, run = hot ? 2.1f : 1.35f;
            Spread();
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.4f);
            yield return Wait(0.45f);
            fire.Hot = hot;
            level = warn + run;
            lunge.Go();
            if (Halved) SpinSpeed = Random.value < 0.5f ? -0.55f : 0.55f;      // now the notch wanders as it comes
            StartCoroutine(AfterPass(level, run * 0.5f));
            yield return Charge(Spin, 0f, warn, run);
        }

        /// <summary>Each blade is given the nearest place in the wall, so none has to cross another, and those with furthest to go start first.</summary>
        void Spread()
        {
            // Both the blades and the places, in order clockwise from straight up.
            float FromTop(float a) => Mathf.Repeat(Mathf.PI * 0.5f - a, Tunnel.TwoPi);
            var places = new float[Blades];
            for (int i = 0; i < Blades; i++) places[i] = NotchHalf + (i + 0.5f) * Arc;
            System.Array.Sort(places, (a, b) => FromTop(Spin + a).CompareTo(FromTop(Spin + b)));
            System.Array.Sort(leaves, (a, b) => FromTop(a.Turn.At).CompareTo(FromTop(b.Turn.At)));
            for (int i = 0; i < Blades; i++)
            {
                Leaf l = leaves[i];
                l.Slot = places[i];
                l.Late = 0.3f * (1f - Mathf.Clamp01(Mathf.Abs(Tunnel.Delta(l.Turn.At, Spin + l.Slot)) / 1.6f));
                l.Torn[0].gameObject.SetActive(l.Slot < NotchHalf + Arc);
                l.Torn[1].gameObject.SetActive(l.Slot > Tunnel.TwoPi - NotchHalf - Arc);
            }
            spread = true; locked = false; spreadFor = 0f;
        }

        IEnumerator AfterPass(float until, float gone)
        {
            yield return Wait(until + 0.15f);
            SpinSpeed = 0f;
            fire.Hot = false;
            yield return Wait(gone);        // behind the camera by now: fold the blades for the way back
            spread = false;
        }

        /// <summary>Solid from the middle to past the ring, but for the notch: where it will be when it gets here.</summary>
        protected internal override bool Touches(Vector2 at, float hull)
        {
            float r = at.magnitude;
            if (r > Reach + hull) return false;
            float notch = Spin + SpinSpeed * Mathf.Max(0f, level);
            return Mathf.Abs(Tunnel.Delta(notch, Mathf.Atan2(at.y, at.x))) > NotchHalf - Mathf.Atan(hull / Mathf.Max(0.1f, r));
        }

        // ---------------------------------------------------------------- how it moves

        /// <summary>Where a blade is carried: seven a side, fanned one behind another. i counts clockwise from the top.</summary>
        static float Stowed(int i)
        {
            int k = i % (Blades / 2);
            float fan = 0.5f - k * 0.17f;
            return i < Blades / 2 ? fan : Mathf.PI - (0.5f - (Blades / 2 - 1 - k) * 0.17f);
        }

        protected override void Pose(float dt)
        {
            level -= dt;
            CoreOpen = fire.Hot && State == St.Fight;
            lunge.Tick(dt);
            bool dying = State == St.Dying;
            float t = FightTime;

            // The whole engine rears back before it charges, noses down as it goes, and shivers with its own running.
            if (!dying)
            {
                frame.Shift = lunge.Mix(Vector3.zero, new Vector3(0f, 0.5f, 1.6f), new Vector3(0f, -0.3f, -0.8f));
                frame.Lean = new Vector3(lunge.Mix(0f, 9f, -5f), 0f, Halved && !spread ? 6f : 0f);
                frame.Roll = spread ? 0.3f : 1.5f;      // the gap must be where it looks to be
                frame.Shift.y += Mathf.Sin(t * 41f) * 0.03f;
                prow.Shift = new Vector3(0f, lunge.Mix(0f, 0.5f, -0.2f), lunge.Mix(0f, 0.9f, -0.8f) + Mathf.Sin(t * 2.2f) * 0.1f);
                prow.Lean = new Vector3(lunge.Mix(0f, -8f, 3f), 0f, 0f);
                cab.Shift = new Vector3(0f, spread ? -0.5f : 0f, spread ? 0.5f : 0f);       // it ducks behind the wall
            }
            for (int i = 0; i < 2; i++)
            {
                boards[i].Aim = dying ? boards[i].Aim : lunge.Mix(Mathf.Sin(t * 1.7f + i * 2f) * 2f, 12f, -9f);
                for (int k = 0; k < 4; k++) teeth[i, k].Aim = dying ? 0f : Mathf.Sin(t * 2.6f - k * 0.9f + i * 1.6f) * 9f - 14f * lunge.Draw;
                if (!dying) PoseArm(i, dt, t);
                if (dying || (Halved && i == 0)) lamps[i].Limp = true; else lamps[i].Track(Tunnel.Ring(G.Player.Angle));
            }
            PoseWall(dt, dying);

            // Track shoes round their loop, quicker as it charges.
            belt = Mathf.Repeat(belt + dt * (dying ? 0.1f : 0.5f + 2.5f * lunge.Blow), 14f);
            for (int i = 0; i < shoes.Length; i++) PlaceShoe(shoes[i], (i % 14 + belt) % 14f / 14f);
            if (!dying && (smoke -= dt) <= 0f && CurrentZ > 4f) Puff();
        }

        void PoseArm(int i, float dt, float t)
        {
            float s = i == 0 ? -1f : 1f;
            Skeleton.Beat b = throws[i];
            b.Tick(dt);
            Skeleton.Limb a = arms[i];
            // At rest they hang ready like a mantis's; running, they are tucked in over the V.
            var ready = new Vector3(s * (4.9f + Mathf.Sin(t * 1.3f + i) * 0.35f), 2.6f + Mathf.Sin(t * 1.9f + i * 2.4f) * 0.4f, -4.1f);
            ready = Vector3.Lerp(ready, new Vector3(s * 2f, 2.9f, -4.2f), spread ? 1f : 0f);
            a.Reach = b.Mix(ready, new Vector3(s * 6.2f, 5.6f, -0.4f), new Vector3(s * 2.4f, 1.6f, -6.4f));
            a.Wrist = new Vector3(b.Mix(18f, -50f, 30f), 0f, Mathf.Sin(t * 0.9f + i) * 25f);
            float hold = b.Draw > 0f || (b.Busy && !b.Landed && b.Blow < 1f) ? 1f : 0f;
            rocks[i].localScale = Vector3.one * (b.Busy && b.Blow <= 0f || b.Draw > 0.02f ? Mathf.Clamp01(rocks[i].localScale.x + dt * 5f) : 0f);
            for (int k = 0; k < 3; k++) claws[i, k].Aim = hold > 0f ? -6f : b.Landed ? -42f : -14f + 14f * Mathf.Sin(t * 2.3f + k * 0.7f + i);
            if (Halved && i == 0) { a.Limp = true; for (int k = 0; k < 3; k++) claws[i, k].Aim = 20f; }
        }

        void PoseWall(float dt, bool dying)
        {
            spreadFor += dt;
            int home = 0;
            for (int i = 0; i < Blades; i++)
            {
                Leaf l = leaves[i];
                bool go = spread && spreadFor > l.Late;
                float to = go ? Spin + l.Slot : Stowed(i);
                // They travel the way they were sorted: never the long way round.
                l.Turn.Tick(l.Turn.At + Tunnel.Delta(l.Turn.At, to), go ? 1.15f : 0.9f, 0.68f, dt);
                l.Run.Tick(spread && spreadFor > l.Late + 0.3f ? 1f : 0f, 1.5f, spread ? 0.72f : 1f, dt);
                // A wave runs through the folded blades; the shut wall leans into the wind of its going.
                if (!dying) l.Tilt.Aim = spread ? 0f : -15f + 5f * Mathf.Sin(FightTime * 1.6f - (i % 7) * 0.55f) + l.Bent;
                l.Pivot.localRotation = Quaternion.Euler(0f, 0f, l.Turn.At * Mathf.Rad2Deg);
                l.Pivot.localPosition = new Vector3(0f, 0f, (i % (Blades / 2)) * 0.2f * (1f - Mathf.Clamp01(l.Run.At)));      // one behind another while they are stacked
                l.Outer.localPosition = new Vector3(-Folded * (1f - Mathf.Min(l.Run.At, 1.04f)), 0f, 0f);
                if (l.Run.At > 0.95f) home++;
            }
            if (spread && !locked && home == Blades)
            {
                locked = true;
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
                Juice.I.Shake(0.25f);
                foreach (Leaf l in leaves) { l.Tilt.Kick(Random.Range(-40f, 40f)); Effects.I.Sparks(l.Outer.TransformPoint(new Vector3(Reach - Root, 0f, 0f)), Worn, 2); }
                frame.Kick(new Vector3(0f, 0f, 1.2f), Vector3.zero);
            }
            doorTurn.Tick(doorTurn.At + Tunnel.Delta(doorTurn.At, spread ? Spin : -Mathf.PI * 0.5f), 1.6f, 0.75f, dt);
            doorOut.Tick(dying ? 0.3f : spread ? 1f : 0.62f, 1.6f, 0.7f, dt);
            door.localRotation = Quaternion.Euler(0f, 0f, doorTurn.At * Mathf.Rad2Deg);
            door.localScale = new Vector3(doorOut.At, doorOut.At, 1f);
            if (CoreOpen && CurrentZ > 2f && Random.value < dt * 14f)
            {
                float a = Spin + Random.Range(-0.3f, 0.3f);
                Effects.I.Burst(BodyPos + Spot(a, Random.Range(5f, 8f), 0.4f), Fire, 0.6f, 3, false);
            }
        }

        /// <summary>u, 0 to 1, round a loop with straight runs and round ends.</summary>
        static void PlaceShoe(Transform shoe, float u)
        {
            const float Run = 4.4f, Bend = 0.98f, Turn = Mathf.PI * Bend, Whole = (Run + Turn) * 2f;
            float d = u * Whole;
            if (d < Run) Set(-Run * 0.5f + d, 0f);
            else if (d < Run + Turn) Round_(Run * 0.5f, (d - Run) / Bend);
            else if (d < Run * 2f + Turn) Set(Run * 0.5f - (d - Run - Turn), Mathf.PI);
            else Round_(-Run * 0.5f, Mathf.PI + (d - Run * 2f - Turn) / Bend);
            void Set(float z, float a) => shoe.SetLocalPositionAndRotation(new Vector3(0f, Mathf.Cos(a) * Bend, z), Quaternion.Euler(a * Mathf.Rad2Deg, 0f, 0f));
            void Round_(float z, float a) => shoe.SetLocalPositionAndRotation(new Vector3(0f, Mathf.Cos(a) * Bend, z + Mathf.Sin(a) * Bend), Quaternion.Euler(a * Mathf.Rad2Deg, 0f, 0f));
        }

        /// <summary>The stacks fire one after another, harder with the furnace up; each knocks its flap open and shakes its pipe.</summary>
        void Puff()
        {
            smoke = fire.Hot ? 0.1f : Halved ? Random.Range(0.12f, 0.42f) : 0.26f;       // it misfires once it is hurt
            puff = (puff + 1) % 3;
            flaps[puff].Kick(fire.Hot ? 520f : 330f);
            stacks[puff].Kick(Random.Range(-14f, 14f));
            Vector3 at = flaps[puff].T.position - flaps[puff].T.forward * 0.6f;
            Effects.I.Burst(at, fire.Hot ? Fire : new Color(0.3f, 0.26f, 0.25f), 0.7f, 3, false);
            if (Halved && Random.value < 0.4f) Vfx.I.Burn(arms[0].T.position, 1f, 0.4f);
        }

        // ---------------------------------------------------------------- hurt, and the end

        /// <summary>The left arm is shot through and hangs, a stack goes over, a lamp goes out and some blades no longer lie flat.</summary>
        protected override void OnHalved()
        {
            Vfx.I.Fireball(arms[0].T.position, 1.6f, Fire);
            Vfx.I.Fireball(stacks[2].T.position + Vector3.up * 3f, 1.3f, Fire);
            stacks[2].Limp = true; stacks[2].Droop = -38f;
            lenses[0].GetComponent<MeshRenderer>().sharedMaterial = Look.Lit(new Color(0.1f, 0.1f, 0.1f));
            for (int i = 0; i < Blades; i += 3) leaves[i].Bent = i % 2 == 0 ? -20f : 16f;
            foreach (Leaf l in leaves) foreach (Transform e in l.Torn) e.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Look.Danger, 2.4f);
            Bones.Jolt(1.6f);
        }

        /// <summary>The blades buckle one after another and fold round its own furnace; the stacks go over; then it noses down and
        /// drives itself into the canyon wall.</summary>
        protected override IEnumerator Die()
        {
            StartCoroutine(Glide(0.9f, -Mathf.PI * 0.5f, 0f, Z));
            Bones.Jolt(2.5f);
            // It tries to throw the wall open one last time, and the blades fail.
            Spread();
            frame.Lean = new Vector3(14f, 0f, 8f); frame.Shift = new Vector3(0f, 0.8f, 1.5f);
            int gone = 0;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                while (gone < Blades && t > 0.45f + gone * 0.09f)
                {
                    Leaf l = leaves[gone * 5 % Blades];
                    l.Tilt.Limp = true; l.Tilt.Droop = -84f;
                    l.Tilt.Kick(-160f);
                    Vector3 at = l.Outer.position;
                    Effects.I.Sparks(at, Worn, 6);
                    Vfx.I.Fireball(at, 0.8f, Fire);
                    AudioHub.I.Play(Sfx.Hit, 0.7f, Random.Range(0.35f, 0.6f));
                    frame.Kick(Vector3.zero, new Vector3(Random.Range(-10f, 10f), Random.Range(-16f, 16f), Random.Range(-16f, 16f)));
                    Juice.I.Shake(0.15f);
                    if (gone == 4) { stacks[0].Limp = true; stacks[0].Droop = 58f; }
                    if (gone == 7) arms[1].Limp = true;
                    if (gone == 9) { stacks[1].Limp = true; stacks[1].Droop = -30f; boards[0].Limp = true; boards[0].Droop = -30f; }
                    gone++;
                }
                yield return null;
            }
            for (int i = 0; i < Blades; i += 4) Bones.Shed(leaves[i].Outer, Spot(leaves[i].Turn.At, 11f, 9f) + Vector3.up * 3f);
            Bones.Shed(stacks[2].T, new Vector3(6f, 7f, 1f));
            frame.Lean = new Vector3(-34f, 0f, -12f);
            float dig = 0f;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                BodyAngle = -Mathf.PI * 0.5f;
                BodyOut = 1.7f * t * t / 3.6f;
                if ((dig -= Time.deltaTime) <= 0f)
                {
                    dig = 0.09f;
                    Vector3 at = CentrePos + new Vector3(Random.Range(-1f, 1f) * R * 0.7f, -R * 0.5f, -2f);
                    Effects.I.Debris(at, new Color(0.55f, 0.29f, 0.2f), 5, 1.5f);
                    Effects.I.Burst(at, Fire, 0.9f, 6, false);
                    Juice.I.Shake(0.15f);
                    Bones.Jolt(0.6f);
                }
                yield return null;
            }
            Blast(6f);
        }
    }
}
