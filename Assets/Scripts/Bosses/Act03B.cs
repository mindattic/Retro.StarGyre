using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of campaign stages 24 to 26 (RSG-T129). They are put in the catalogue by Flow/Act03B.cs.

    // ================================================================ shared shapes and joints

    /// <summary>A joint that follows what it is asked to do with weight: late, a little too far, and then still.</summary>
    struct Heft
    {
        public float At, Rate;
        public float To(float want, float dt, float stiff = 60f, float drag = 9f)
        {
            dt = Mathf.Min(dt, 0.04f);
            Rate += ((want - At) * stiff - Rate * drag) * dt;
            return At += Rate * dt;
        }
        public void Kick(float by) => Rate += by;
    }

    static class Joints
    {
        static Vector3 Through(IList<Vector3> k, float u, out int i, out float f)
        {
            float x = Mathf.Clamp01(u) * (k.Count - 1);
            i = Mathf.Min((int)x, k.Count - 2); f = x - i;
            Vector3 a = k[Mathf.Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Mathf.Min(k.Count - 1, i + 2)];
            return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
        }

        /// <summary>A bone, pipe or horn: a tube that bends smoothly through the points and swells and narrows between the widths.</summary>
        public static Sculpt Limb(this Sculpt s, Vector3[] at, float[] wide, int sides = 9, int steps = 5, float flat = 1f)
        {
            int n = (at.Length - 1) * steps;
            var p = new Vector3[n + 1]; var r = new float[n + 1];
            for (int j = 0; j <= n; j++) { p[j] = Through(at, j / (float)n, out int i, out float f); r[j] = Mathf.Lerp(wide[i], wide[i + 1], f * f * (3f - 2f * f)); }
            return s.Tube(p, r, sides, flat);
        }

        /// <summary>A long bone with its two heads, the far one double as at a knee.</summary>
        public static Sculpt Shank(this Sculpt s, Vector3 a, Vector3 b, Vector3 bow, float thick)
        {
            Vector3 m = (a + b) * 0.5f + bow, along = (b - a).normalized, over = Vector3.Cross(along, bow.sqrMagnitude > 0.001f ? bow.normalized : Vector3.forward).normalized;
            s.Limb(new[] { a - along * thick * 0.5f, a + along * thick * 0.6f, Vector3.Lerp(a, m, 0.55f), m, Vector3.Lerp(b, m, 0.55f), b - along * thick * 0.6f, b + along * thick * 0.4f }, new[] { thick * 0.7f, thick * 1.1f, thick * 0.62f, thick * 0.52f, thick * 0.6f, thick * 1.05f, thick * 0.6f }, 10, 3);
            for (int e = -1; e <= 1; e += 2) s.Lump(b + over * (e * thick * 0.55f), Vector3.one * thick * 0.75f, Quaternion.identity, 0.03f, 9, 6);
            return s.Lump(a, Vector3.one * thick * 1.12f, Quaternion.identity, 0.04f, 10, 7);
        }

        public static Sculpt Rivets(this Sculpt s, Vector3 a, Vector3 b, int n, float size)
        {
            for (int i = 0; i < n; i++) s.Box(Vector3.Lerp(a, b, n < 2 ? 0.5f : i / (n - 1f)), new Vector3(size, size, size * 0.6f), Forge.Turn(45f));
            return s;
        }

        /// <summary>A walkway's handrail.</summary>
        public static Sculpt Handrail(this Sculpt s, Vector3 a, Vector3 b, Vector3 up, int posts)
        {
            for (int i = 0; i < posts; i++) { Vector3 p = Vector3.Lerp(a, b, i / (posts - 1f)); s.Beam(p, p + up, 0.06f); }
            return s.Beam(a + up, b + up, 0.06f).Beam(a + up * 0.5f, b + up * 0.5f, 0.045f);
        }

        /// <summary>A toothed wheel, its axle along z.</summary>
        public static Sculpt Cog(this Sculpt s, float radius, int teeth, float deep)
        {
            float w = Mathf.PI * radius / teeth;
            for (int i = 0; i < teeth; i++)
            {
                float a = i * Tunnel.TwoPi / teeth, b = (i + 1) * Tunnel.TwoPi / teeth;
                s.Beam(Yard.At(a, radius * 0.86f), Yard.At(b, radius * 0.86f), deep).Box(Yard.At(a, radius), new Vector3(radius * 0.22f, w * 0.8f, deep * 0.9f), Forge.Turn(a * Mathf.Rad2Deg));
            }
            for (int i = 0; i < 6; i++) { float a = i * Tunnel.TwoPi / 6f; s.Wedge(Yard.At(a, radius * 0.2f), Yard.At(a, radius * 0.82f), radius * 0.24f, radius * 0.14f, deep * 0.7f, deep * 0.5f); }
            return s.Lathe(new[] { new Vector2(0f, deep * 0.9f), new Vector2(radius * 0.24f, deep * 0.8f), new Vector2(radius * 0.3f, 0f), new Vector2(radius * 0.24f, -deep * 0.8f), new Vector2(0f, -deep * 0.9f) }, 14, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
        }

        /// <summary>A hydraulic ram between two joints: the barrel stays on the first, the rod on the second, and each points at the other.</summary>
        public static void Ram(Transform barrel, Transform rod, Vector3 from, Vector3 to)
        {
            if ((to - from).sqrMagnitude < 0.001f) return;
            barrel.position = from; barrel.rotation = Quaternion.LookRotation(to - from);
            rod.position = to; rod.rotation = Quaternion.LookRotation(from - to);
        }
    }

    // ================================================================ 24

    /// <summary>
    /// THE CROSSING. A lock gate standing on end in the lane, rust-red: two machinery towers and a head-house round a holding bay,
    /// with a door in three hinged leaves along its sill like a jaw and two round signals over it. The signal that turns red says
    /// which side it floods. Then the brakes come off, the door drops, a ram in the bay shoves out a load of crushed hulls, and they
    /// tumble round the ring. While the bay stands empty it is lit.
    /// </summary>
    public sealed class LockGate : KitBoss
    {
        static readonly Color Red = new Color(0.185f, 0.062f, 0.042f), Iron = new Color(0.2f, 0.19f, 0.19f), Pale = new Color(0.33f, 0.3f, 0.26f), Bay = new Color(1f, 0.62f, 0.2f), Jet = new Color(0.16f, 0.42f, 0.52f);
        const float Wide = 4.3f, Sill = -4.4f, Hinge = -2.2f, Leaf = 3.15f;
        const int Links = 13;
        readonly Transform[] cogs = new Transform[6], leaves = new Transform[3], cells = new Transform[5], barrels = new Transform[2], rods = new Transform[2], turrets = new Transform[2], visors = new Transform[2], grabs = new Transform[2], fingers = new Transform[4];
        readonly Transform[,] links = new Transform[2, Links];
        readonly MeshRenderer[] signals = new MeshRenderer[2], glares = new MeshRenderer[2];
        readonly bool[] stop = new bool[2];
        readonly Heft[] leafs = new Heft[3], heads = new Heft[2], lids = new Heft[2];
        Transform gate, plate, ram, backlight;
        Timed open;
        Heft lean, sink, shove;
        float drop, wantDrop, wantShove, shiver;
        int health = -1;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.275f;
        protected override bool HullTurns => false;
        protected override float BodyDepth => 2.2f;

        /// <summary>One course of a tower: eight-sided, its corners cut.</summary>
        static Vector3[] Course(float x, float y, float w, float d, float z)
        {
            float a = w * 0.5f, b = d * 0.5f, c = 0.42f;
            return new[] { new Vector3(x + a, y, z + b - c), new Vector3(x + a - c, y, z + b), new Vector3(x - a + c, y, z + b), new Vector3(x - a, y, z + b - c), new Vector3(x - a, y, z - b + c), new Vector3(x - a + c, y, z - b), new Vector3(x + a - c, y, z - b), new Vector3(x + a, y, z - b + c) };
        }

        protected override void Build()
        {
            Body.Radius = R * 0.92f;
            gate = Smith.Node(Hull, "Gate");
            backlight = Around.Backlight(Hull, new Color(0.2f, 0.42f, 0.46f), 0.4f, R * 4.8f);
            Sculpt red = new Sculpt(), iron = new Sculpt(), pale = new Sculpt(), dark = new Sculpt(), lit = new Sculpt(), stripe = new Sculpt();
            for (int e = -1; e <= 1; e += 2) Tower(e, red, iron, pale, dark, lit);
            HeadHouse(red, iron, pale, lit, stripe);
            Forms.Put(gate, "Red Plate", red, Yard.Armour(Red, 4.2f));
            Forms.Put(gate, "Iron", iron, Yard.Armour(Iron, 1.1f));
            Forms.Put(gate, "Bare Plate", pale, Yard.Armour(Pale, 1.2f));
            Forms.Put(gate, "Recesses", dark, Look.Lit(new Color(0.03f, 0.03f, 0.032f)));
            Forms.Put(gate, "Ports", lit, Look.Glow(Bay * 0.8f, 1f));
            Forms.Put(gate, "Stripes", stripe, Skins.Of(Surface.Hazard, new Color(0.45f, 0.34f, 0.11f), 1.8f, 0.1f));

            plate = Smith.Node(gate, "Tower Armour");
            var armour = new Sculpt();
            for (int k = 0; k < 4; k++)
            {
                float y = -5.4f + 2.5f * k;
                armour.Box(new Vector3(-Wide - 2f, y, -2.12f - 0.05f * (k % 2)), new Vector3(2.5f - 0.12f * k, 2.36f, 0.26f), Quaternion.Euler(4f, 0f, 0f));
                armour.Rivets(new Vector3(-Wide - 3f, y + 0.95f, -2.32f), new Vector3(-Wide - 1f, y + 0.95f, -2.32f), 6, 0.13f);
            }
            Forms.Put(plate, "Plates", armour, Yard.Armour(Red * 1.35f, 3.4f));

            for (int s = 0; s < 2; s++) Machinery(s, s == 0 ? -1f : 1f);
            Door();

            // The bay: a ram that shoves the load out, and what is waiting in front of it.
            ram = Smith.Node(gate, "Shover");
            var shover = new Sculpt();
            for (int k = 0; k < 3; k++) shover.Box(new Vector3(0f, -2.9f + 1.5f * k, 1.7f), new Vector3(7.4f, 0.4f, 0.5f));
            for (int k = -2; k <= 2; k++) shover.Beam(new Vector3(k * 1.6f, -3.4f, 1.6f), new Vector3(k * 1.6f, 0.6f, 1.6f), 0.36f);
            for (int e = -1; e <= 1; e += 2) shover.Rod(new Vector3(e * 2f, -1.4f, 1.9f), new Vector3(e * 2f, -1.4f, 5.5f), 0.36f, 9);
            Forms.Put(ram, "Plate", shover, Yard.Armour(Iron * 1.5f, 1f));
            for (int i = 0; i < cells.Length; i++) { cells[i] = Smith.Node(gate, "Held Hull", new Vector3((i % 3 - 1) * 2.5f + (i > 2 ? 1.2f : 0f), i < 3 ? -2.9f : -0.9f, 0.2f)); HullSpill.Crushed(cells[i], i); }

            Transform bay = NewNode("Holding Bay");
            for (int k = 0; k < 6; k++) Lamp(bay, MeshKit.Box(new Vector3(5.6f, 0.13f, 0.16f)), new Vector3(0f, -2.7f + 1.3f * k, 2.55f));
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 4; k++) Lamp(bay, MeshKit.Box(new Vector3(0.16f, 6.4f, 0.16f)), new Vector3(e * 3.75f, 0.5f, 2.5f - 1f * k));
            Core = new Part { Name = "Holding Bay", T = bay, Hp = 100, Max = 100, Color = Bay, Size = 2.6f };
            Guard(open = new Timed(4f), Core);
        }

        static void Tower(float e, Sculpt red, Sculpt iron, Sculpt pale, Sculpt dark, Sculpt lit)
        {
            float x = e * (Wide + 2f);
            // Battered courses, each stepped in from the one below and bound with a belt.
            float[] y = { -9.6f, -8.2f, -8.1f, -5.2f, -5f, -1.6f, -1.4f, 2.4f, 2.6f, 5.6f, 5.8f, 7.2f, 7.9f }, w = { 4.6f, 4.3f, 3.7f, 3.55f, 3.4f, 3.3f, 3.15f, 3.05f, 2.9f, 2.8f, 3.3f, 3.2f, 2.2f }, d = { 5f, 4.8f, 4.3f, 4.2f, 4f, 3.9f, 3.8f, 3.7f, 3.5f, 3.4f, 4f, 3.8f, 2.6f };
            var rings = new List<Vector3[]>();
            for (int i = 0; i < y.Length; i++) rings.Add(Course(x, y[i], w[i], d[i], 0.2f));
            Forms.Loft(red, rings);
            foreach (float b in new[] { -5.1f, -1.5f, 2.5f, 5.7f })
            {
                float k = Mathf.InverseLerp(-9.6f, 7.9f, b), bw = Mathf.Lerp(4.4f, 2.9f, k), bd = Mathf.Lerp(4.9f, 3.6f, k);
                Vector3[] low = Course(x, b, bw, bd, 0.2f);
                for (int i = 0; i < 8; i++) iron.Beam(low[i], low[(i + 1) % 8], 0.34f);
                iron.Rivets(new Vector3(x - bw * 0.36f, b, 0.2f - bd * 0.5f - 0.2f), new Vector3(x + bw * 0.36f, b, 0.2f - bd * 0.5f - 0.2f), 7, 0.13f);
            }
            // Flying buttresses out to its foundations, and the pipework that runs down between them.
            Shore(iron, pale, new Vector3(x + e * 1.4f, 4.2f, 0.4f), new Vector3(e * 11.6f, -9.4f, 1.6f), 1.5f, 8);
            Shore(iron, pale, new Vector3(x + e * 1.7f, -2.4f, 0.4f), new Vector3(e * 9.9f, -9.4f, 0.9f), 1.1f, 5);
            iron.Beam(new Vector3(x + e * 1.8f, -6.2f, 0.6f), new Vector3(e * 10.4f, -6.2f, 1.2f), 0.26f);
            iron.Box(new Vector3(e * 11.2f, -9.6f, 1.4f), new Vector3(3f, 0.7f, 3.2f)).Rivets(new Vector3(e * 10f, -9.5f, -0.3f), new Vector3(e * 12.4f, -9.5f, -0.3f), 5, 0.16f);
            for (int k = 0; k < 3; k++) iron.Limb(new[] { new Vector3(e * (Wide + 0.5f + 0.42f * k), 7.6f, 1.6f), new Vector3(e * (Wide + 0.6f + 0.5f * k), 9.4f - 0.3f * k, 1.4f), new Vector3(e * (8.3f + 0.3f * k), 8.6f - 0.3f * k, 1.4f), new Vector3(e * (8.4f + 0.36f * k), 4f, 1.2f), new Vector3(e * (8.9f + 0.4f * k), -9f, 1.4f) }, new[] { 0.17f, 0.19f, 0.19f, 0.17f, 0.17f }, 7, 5);
            // Rungs up the outer cheek, two galleries with their rails, and the keepers' windows.
            for (int k = 0; k < 22; k++) iron.Beam(new Vector3(x + e * 1.05f, -7.6f + 0.6f * k, -2.35f + 0.035f * k), new Vector3(x + e * 1.5f, -7.6f + 0.6f * k, -2.3f + 0.035f * k), 0.07f);
            foreach (float g in new[] { 2.75f, 5.95f })
            {
                iron.Box(new Vector3(x, g, -2.2f), new Vector3(3.4f, 0.12f, 1f));
                iron.Handrail(new Vector3(x - 1.65f, g, -2.65f), new Vector3(x + 1.65f, g, -2.65f), Vector3.up * 0.62f, 8);
                for (int k = -1; k <= 1; k++) { dark.Box(new Vector3(x + k * 0.8f, g + 0.95f, -1.75f), new Vector3(0.52f, 0.7f, 0.3f)); lit.Box(new Vector3(x + k * 0.8f, g + 0.95f, -1.92f), new Vector3(0.36f, 0.42f, 0.08f)); }
            }
            for (int k = 0; k < 4; k++) pale.Box(new Vector3(x + e * 0.2f, 8.15f + 0.22f * k, 0.4f), new Vector3(2f - 0.36f * k, 0.2f, 2.2f - 0.36f * k));
            // The rack its side of the door's gear runs on.
            for (int k = 0; k < 24; k++) iron.Box(new Vector3(e * (Wide + 0.35f), -4.9f + 0.4f * k, -2.02f), new Vector3(0.42f, 0.18f, 0.2f));
        }

        /// <summary>A raking shore: two legs and the lacing between them, with a shoe at each end.</summary>
        static void Shore(Sculpt iron, Sculpt pale, Vector3 a, Vector3 b, float deep, int bays)
        {
            Vector3 back = Vector3.forward * deep;
            iron.Beam(a, b, 0.34f).Beam(a + back, b + back, 0.34f);
            for (int i = 0; i < bays; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)bays), q = Vector3.Lerp(a, b, (i + 1f) / bays);
                iron.Beam(p, q + back, 0.15f).Beam(p + back, q, 0.15f).Beam(q, q + back, 0.2f);
                pale.Box(q, new Vector3(0.44f, 0.44f, 0.2f), Quaternion.LookRotation(Vector3.forward, b - a));
            }
            pale.Box(a, new Vector3(0.7f, 0.7f, 0.5f), Quaternion.LookRotation(Vector3.forward, b - a));
        }

        static void HeadHouse(Sculpt red, Sculpt iron, Sculpt pale, Sculpt lit, Sculpt stripe)
        {
            float Arch(float x) => 5.2f - 0.055f * x * x;
            // Over the bay, a deep arched girder with a control house on it; under it, the sill and its rollers.
            for (int i = 0; i < 10; i++)
            {
                float x = -Wide + 0.86f * i, y0 = Arch(x), y1 = Arch(x + 0.86f), m = Arch(x + 0.43f);
                red.Face(new Vector3(x, y0, -2.1f), new Vector3(x + 0.86f, y1, -2.1f), new Vector3(x + 0.86f, 6.9f, -2.1f), new Vector3(x, 6.9f, -2.1f), Vector3.back);
                red.Face(new Vector3(x, y0, -2.1f), new Vector3(x + 0.86f, y1, -2.1f), new Vector3(x + 0.86f, y1, 2.4f), new Vector3(x, y0, 2.4f), Vector3.down);
                iron.Beam(new Vector3(x, y0, -2.2f), new Vector3(x + 0.86f, y1, -2.2f), 0.3f).Beam(new Vector3(x + 0.43f, m, -2.2f), new Vector3(x + 0.43f, 6.8f, -2.2f), 0.16f);
                iron.Limb(new[] { new Vector3(x + 0.43f, m + 0.1f, -2f), new Vector3(x + 0.43f, m - 0.6f, -2.2f), new Vector3(x + 0.43f, m - 1.15f, -1.9f) }, new[] { 0.32f, 0.24f, 0f }, 6, 3);      // the upper teeth
            }
            iron.Beam(new Vector3(-Wide - 0.2f, 6.95f, -2.25f), new Vector3(Wide + 0.2f, 6.95f, -2.25f), 0.42f).Rivets(new Vector3(-Wide, 6.95f, -2.5f), new Vector3(Wide, 6.95f, -2.5f), 18, 0.12f);
            Forms.Loft(red, new[] { Course(0f, 6.9f, 9.2f, 4f, 0.2f), Course(0f, 7.5f, 9f, 3.8f, 0.2f), Course(0f, 7.6f, 6.6f, 3f, 0.5f), Course(0f, 9.7f, 6.1f, 2.7f, 0.5f), Course(0f, 10.3f, 4.6f, 1.8f, 0.5f) });
            for (int k = -3; k <= 3; k++) lit.Box(new Vector3(k * 0.36f, 9f, -0.98f), new Vector3(0.24f, 0.34f, 0.12f));
            pale.Limb(new[] { new Vector3(-1.4f, 10.2f, 0.6f), new Vector3(-1.5f, 12.4f, 0.8f) }, new[] { 0.09f, 0.03f }, 5, 3).Limb(new[] { new Vector3(1.6f, 10.2f, 0.6f), new Vector3(1.6f, 11.4f, 0.8f) }, new[] { 0.07f, 0.03f }, 5, 3);
            iron.Handrail(new Vector3(-4.3f, 7.55f, -1.9f), new Vector3(4.3f, 7.55f, -1.9f), Vector3.up * 0.55f, 14);
            Forms.Loft(red, new[] { Course(0f, -7.6f, 10f, 5.2f, 0.2f), Course(0f, -5.9f, 9.4f, 4.6f, 0.2f), Course(0f, -5.7f, 8.8f, 4.2f, 0.2f), Course(0f, Sill - 0.45f, 8.7f, 4f, 0.2f) });
            stripe.Box(new Vector3(0f, -5.2f, -1.98f), new Vector3(8f, 0.45f, 0.14f));
            for (int k = 0; k < 6; k++) { float x = -3.75f + 1.5f * k; iron.Lathe(new[] { new Vector2(0f, -0.5f), new Vector2(0.42f, -0.5f), new Vector2(0.42f, 0.5f), new Vector2(0f, 0.5f) }, 12, new Vector3(x, Sill, Hinge), Quaternion.Euler(0f, 0f, 90f)).Box(new Vector3(x + 0.75f, Sill - 0.2f, Hinge + 0.1f), new Vector3(0.36f, 0.9f, 0.8f)); }
            // The bay's frames and rails, going back to its far wall.
            for (int k = 0; k < 4; k++)
                for (int e = -1; e <= 1; e += 2) iron.Beam(new Vector3(e * (Wide - 0.1f), -4.4f, -1.2f + 1.2f * k), new Vector3(e * (Wide - 0.1f), 4.2f, -1.2f + 1.2f * k), 0.3f).Beam(new Vector3(e * (Wide - 0.1f), 4.2f, -1.2f + 1.2f * k), new Vector3(0f, 5f, -1.2f + 1.2f * k), 0.24f);
            for (int e = -1; e <= 1; e += 2) iron.Beam(new Vector3(e * 2f, -4.3f, -1.8f), new Vector3(e * 2f, -4.3f, 3f), 0.3f);
            for (int k = 0; k < 5; k++) pale.Box(new Vector3(0f, -3.3f + 1.9f * k, 2.95f), new Vector3(8.4f, 1.8f, 0.2f));
        }

        void Machinery(int s, float e)
        {
            Material iron = Yard.Armour(Iron * 1.35f, 0.9f), pale = Yard.Armour(Pale, 0.8f);
            // A train of three wheels that pays the door out, each in mesh with the next.
            float[] big = { 1.25f, 0.72f, 0.95f };
            Vector2[] at = { new Vector2(1.9f, 0f), new Vector2(1.15f, -1.75f), new Vector2(2.2f, -2.95f) };
            for (int k = 0; k < 3; k++)
            {
                Transform c = cogs[s * 3 + k] = Smith.Node(gate, "Gear", new Vector3(e * (Wide + at[k].x), at[k].y, -2.75f - 0.1f * k));
                Forms.Put(c, "Wheel", new Sculpt().Cog(big[k], Mathf.RoundToInt(big[k] * 14f), 0.34f), k == 1 ? pale : iron);
            }
            barrels[s] = Smith.Node(gate, "Ram Barrel");
            Forms.Put(barrels[s], "Barrel", new Sculpt().Lathe(new[] { new Vector2(0f, -0.3f), new Vector2(0.4f, -0.25f), new Vector2(0.4f, 0.1f), new Vector2(0.3f, 0.2f), new Vector2(0.3f, 3.3f), new Vector2(0.38f, 3.35f), new Vector2(0.38f, 3.7f), new Vector2(0.17f, 3.75f) }, 14, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)), iron);
            rods[s] = Smith.Node(gate, "Ram Rod");
            Forms.Put(rods[s], "Rod", new Sculpt().Rod(Vector3.zero, new Vector3(0f, 0f, 5.4f), 0.15f, 10).Lump(Vector3.zero, Vector3.one * 0.34f, Quaternion.identity, 0f, 9, 6), Look.Lit(new Color(0.55f, 0.56f, 0.58f), 0.1f));
            for (int i = 0; i < Links; i++)
            {
                Transform l = links[s, i] = Smith.Node(gate, "Chain Link");
                Act01A.Weld(l, "gate-link", iron, m => { for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f, b = (k + 1) * Mathf.PI / 4f; m.Beam(new Vector3(Mathf.Cos(a) * 0.2f, 0f, Mathf.Sin(a) * 0.34f), new Vector3(Mathf.Cos(b) * 0.2f, 0f, Mathf.Sin(b) * 0.34f), 0.11f); } });
            }
            // A gun house on the tower top that turns to follow you.
            turrets[s] = Smith.Node(gate, "Gun House", new Vector3(e * (Wide + 2f), 9.3f, 0f));
            var house = new Sculpt();
            Forms.Loft(house, new[] { new[] { new Vector3(-0.8f, -0.35f, 0.9f), new Vector3(0.8f, -0.35f, 0.9f), new Vector3(0.9f, -0.35f, -0.6f), new Vector3(0.45f, -0.35f, -1f), new Vector3(-0.45f, -0.35f, -1f), new Vector3(-0.9f, -0.35f, -0.6f) }, new[] { new Vector3(-0.7f, 0.42f, 0.8f), new Vector3(0.7f, 0.42f, 0.8f), new Vector3(0.7f, 0.42f, -0.4f), new Vector3(0.34f, 0.3f, -0.7f), new Vector3(-0.34f, 0.3f, -0.7f), new Vector3(-0.7f, 0.42f, -0.4f) } });
            house.Lathe(new[] { new Vector2(0f, -0.6f), new Vector2(0.95f, -0.6f), new Vector2(0.95f, -0.35f), new Vector2(0f, -0.3f) }, 16, Vector3.zero, Quaternion.identity);
            for (int k = -1; k <= 1; k += 2) house.Lathe(new[] { new Vector2(0.17f, 0.6f), new Vector2(0.17f, 1.1f), new Vector2(0.11f, 1.15f), new Vector2(0.1f, 2.3f), new Vector2(0.16f, 2.32f), new Vector2(0.16f, 2.65f), new Vector2(0.07f, 2.65f) }, 10, new Vector3(k * 0.28f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f));
            Forms.Put(turrets[s], "House", house, pale);

            // The signal: a deep hood, a lens, and a slatted lid that drops over it when it changes.
            Vector3 lamp = Vector3.zero;
            Transform post = Smith.Node(gate, "Signal Post", new Vector3(e * 9.7f, 6.3f, -1.5f));
            post.localScale = Vector3.one * 0.72f;
            var hood = new Sculpt().Lathe(new[] { new Vector2(0f, 0.9f), new Vector2(0.9f, 0.8f), new Vector2(1.25f, 0.4f), new Vector2(1.3f, -0.55f), new Vector2(1.16f, -0.6f), new Vector2(1.05f, 0.1f), new Vector2(0f, 0.16f) }, 20, lamp, Quaternion.Euler(90f, 0f, 0f));
            hood.Beam(new Vector3(-e * 0.9f, -0.6f, 0.6f), new Vector3(-e * 3.2f, -1.8f, 1.2f), 0.3f).Beam(new Vector3(-e * 1f, 0.5f, 0.6f), new Vector3(-e * 3f, 0.5f, 1.2f), 0.3f).Beam(new Vector3(-e * 2.9f, 0.5f, 1.1f), new Vector3(-e * 1.4f, -0.9f, 0.8f), 0.16f);
            for (int k = 0; k < 10; k++) hood.Box(lamp + Yard.At(k * 0.628f, 1.3f, 0.05f), new Vector3(0.18f, 0.18f, 0.7f), Forge.Turn(k * 36f));
            Forms.Put(post, "Signal Hood", hood, iron);
            signals[s] = Forms.Put(post, "Signal", new Sculpt().Lathe(new[] { new Vector2(0f, 0.34f), new Vector2(0.4f, 0.3f), new Vector2(0.75f, 0.18f), new Vector2(0.98f, 0f) }, 20, lamp, Quaternion.Euler(-90f, 0f, 0f)), Look.Glow(Tide.Go, 1.8f)).GetComponent<MeshRenderer>();
            glares[s] = MeshKit.Child(post, "Signal Glare", Look.HaloCard, Look.Halo(Tide.Go, 0.5f), lamp + new Vector3(0f, 0f, -1.2f), Vector3.zero, 3.6f).GetComponent<MeshRenderer>();
            visors[s] = Smith.Node(post, "Signal Lid", lamp + new Vector3(0f, 1.1f, -0.3f));
            var lid = new Sculpt();
            for (int k = 0; k < 5; k++) lid.Box(new Vector3(0f, -0.2f - 0.36f * k, -0.34f - 0.1f * Mathf.Sin(k * 0.8f)), new Vector3(2f - 0.12f * Mathf.Abs(k - 2), 0.34f, 0.1f), Quaternion.Euler(18f - 9f * k, 0f, 0f));
            Forms.Put(visors[s], "Slats", lid, pale);

            // A grab under the lintel each side: an arm and a pair of fingers, for hulls that stick.
            grabs[s] = Smith.Node(gate, "Grab", new Vector3(e * 2.7f, 4.5f, -0.9f));
            Forms.Put(grabs[s], "Arm", new Sculpt().Shank(Vector3.zero, new Vector3(0f, -1.7f, 0f), new Vector3(0.12f * e, 0f, 0f), 0.2f).Box(new Vector3(0f, -1.75f, 0f), new Vector3(0.6f, 0.3f, 0.5f)), iron);
            for (int k = 0; k < 2; k++)
            {
                float q = k == 0 ? -1f : 1f;
                Transform f = fingers[s * 2 + k] = Smith.Node(grabs[s], "Finger", new Vector3(q * 0.25f, -1.85f, 0f));
                Forms.Put(f, "Tine", new Sculpt().Limb(new[] { Vector3.zero, new Vector3(q * 0.42f, -0.35f, 0f), new Vector3(q * 0.4f, -0.85f, 0f), new Vector3(-q * 0.05f, -1.2f, 0f) }, new[] { 0.15f, 0.17f, 0.13f, 0.02f }, 7, 4), pale);
            }
        }

        /// <summary>The door: three leaves, each hinged on the one before, bowed out against the water they were built to hold.</summary>
        void Door()
        {
            float Bow(float x) => -0.55f + 0.028f * x * x;
            Transform on = gate;
            for (int k = 0; k < 3; k++)
            {
                Transform l = leaves[k] = Smith.Node(on, "Door Leaf", k == 0 ? new Vector3(0f, Sill, Hinge) : new Vector3(0f, Leaf, 0f));
                on = l;
                Sculpt skin = new Sculpt(), ribs = new Sculpt(), pale = new Sculpt();
                const float y0 = 0.16f, y1 = Leaf - 0.1f;
                for (int i = 0; i < 10; i++)
                {
                    float a = -4.2f + 0.84f * i, b = a + 0.84f;
                    skin.Face(new Vector3(a, y0, Bow(a)), new Vector3(b, y0, Bow(b)), new Vector3(b, y1, Bow(b)), new Vector3(a, y1, Bow(a)), Vector3.back);
                    skin.Face(new Vector3(a, y0, 0.3f), new Vector3(b, y0, 0.3f), new Vector3(b, y1, 0.3f), new Vector3(a, y1, 0.3f), Vector3.forward);
                    skin.Face(new Vector3(a, y1, Bow(a)), new Vector3(b, y1, Bow(b)), new Vector3(b, y1, 0.3f), new Vector3(a, y1, 0.3f), Vector3.up).Face(new Vector3(a, y0, Bow(a)), new Vector3(b, y0, Bow(b)), new Vector3(b, y0, 0.3f), new Vector3(a, y0, 0.3f), Vector3.down);
                    for (int r = 0; r < 3; r++) { float y = 0.4f + 1.12f * r; ribs.Beam(new Vector3(a, y, Bow(a) - 0.12f), new Vector3(b, y, Bow(b) - 0.12f), r == 1 ? 0.22f : 0.32f); }
                    if (i % 2 == 1) ribs.Beam(new Vector3(a, 0.3f, Bow(a) - 0.2f), new Vector3(a, Leaf - 0.2f, Bow(a) - 0.2f), 0.26f);
                    pale.Rivets(new Vector3(a + 0.3f, 0.62f, Bow(a) - 0.06f), new Vector3(a + 0.3f, Leaf - 0.4f, Bow(a) - 0.06f), 5, 0.1f);
                    ribs.Rod(new Vector3(a + 0.12f, 0f, 0f), new Vector3(b - 0.12f, 0f, 0f), i % 2 == 0 ? 0.27f : 0.2f, 9);
                    if (k == 2) ribs.Wedge(new Vector3(a + 0.42f, Leaf - 0.3f, Bow(a) + 0.12f), new Vector3(a + 0.42f, Leaf + 1f, Bow(a) + 0.2f), 0.7f, 0.12f, 0.46f, 0.1f);
                }
                for (int e = -1; e <= 1; e += 2) skin.Face(new Vector3(e * 4.2f, y0, Bow(4.2f)), new Vector3(e * 4.2f, y0, 0.3f), new Vector3(e * 4.2f, y1, 0.3f), new Vector3(e * 4.2f, y1, Bow(4.2f)), new Vector3(e, 0f, 0f));
                Forms.Put(l, "Skin", skin, Yard.Armour(Red * (0.95f - 0.09f * k), 3.8f));
                Forms.Put(l, "Girders", ribs, Yard.Armour(Iron * 1.25f, 1f));
                Forms.Put(l, "Bare Steel", pale, Yard.Armour(Pale, 0.8f));
                if (k == 2) Forms.Put(l, "Stripes", new Sculpt().Box(new Vector3(0f, Leaf - 0.42f, -0.74f), new Vector3(3.2f, 0.42f, 0.1f)), Skins.Of(Surface.Hazard, new Color(0.45f, 0.34f, 0.11f), 1.8f, 0.1f));
            }
        }

        Vector3 Muzzle(int s) => turrets[s].TransformPoint(new Vector3(0f, 0f, -2.8f));

        IEnumerator Fire(int s, int shots)
        {
            for (int i = 0; i < shots; i++)
            {
                if (!PlayerReady) yield break;
                G.Shots.FireEnemy(Muzzle(s), G.Player.Angle, 15f, 1.1f);
                Vfx.I.Wake(Muzzle(s), Bay, 2f);
                heads[s].Kick(9f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.55f);
                yield return Wait(0.2f);
            }
        }

        protected override IEnumerator Round()
        {
            // The side whose signal goes red is flooded.
            int side = Mathf.Cos(G.Player.Angle) > 0f ? 1 : 0;
            for (int i = 0; i < (Halved ? 3 : 2); i++, side = 1 - side)
            {
                Signal(side, true);
                lean.Kick(side == 1 ? -9f : 9f);        // it settles on to the side it is about to open
                AudioHub.I.Play(Sfx.Warning, 0.6f, 0.7f);
                yield return Until(Slices(1.15f, Jet, Halved ? 0.95f : 1.15f, 0.45f, side == 1 ? 0f : Mathf.PI));
                Signal(side, false);
                yield return Wait(0.15f);
            }
            int gun = Random.value < 0.5f ? 0 : 1;
            yield return Fire(gun, Halved ? 4 : 3);
            // The brakes come off with a jolt, the leaf shudders against them, and then it goes.
            Signal(0, true); Signal(1, true);
            Warn();
            shiver = 1f; wantShove = -0.35f;
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.4f);
            yield return Wait(0.55f);
            shiver = 0f; wantDrop = 1f;
            AudioHub.I.Play(Sfx.Boom, 0.9f, 0.45f);
            yield return Wait(0.6f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.6f);
            Juice.I.Shake(0.45f);
            sink.Kick(-7f);
            wantShove = 1f;
            yield return Wait(0.22f);
            foreach (Transform c in cells) c.gameObject.SetActive(false);
            var load = HullSpill.Create(G.HazardRoot, CentrePos + new Vector3(0f, -2.6f, -1.5f), Halved ? 6 : 5, Random.value < 0.5f ? -1f : 1f, Halved);
            G.AddHazard(load);
            yield return Wait(1.5f);
            wantShove = 0f;
            Signal(0, false); Signal(1, false);
            open.Show(4f);
            yield return Wait(2.3f);
            yield return Fire(1 - gun, 3);
            yield return Until(load);
            while (CoreOpen) yield return null;
            wantDrop = 0f;
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.5f);
            yield return Wait(1.3f);
            Juice.I.Shake(0.12f);
            foreach (Transform c in cells) c.gameObject.SetActive(true);
        }

        void Signal(int s, bool red)
        {
            stop[s] = red;
            lids[s].At = 1f;        // the lid claps down over the change
            bool dead = Halved && s == 0 && !red;
            Color c = red ? Tide.Stop : Tide.Go;
            signals[s].sharedMaterial = dead ? Look.Lit(new Color(0.05f, 0.05f, 0.05f)) : Look.Glow(c, 1.9f);
            glares[s].enabled = !dead;
            glares[s].sharedMaterial = Look.Halo(c, red ? 0.75f : 0.45f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.5f, 0.5f);

        protected override void OnHalved()
        {
            // A tower loses its armour, and from now on the whole gate stands crooked.
            Vector3 at = gate.TransformPoint(new Vector3(-Wide - 1.9f, 0f, -2f));
            Vfx.I.Fireball(at, 2.6f, Bay);
            Breakup.I.Wreck(plate, at, new Vector3(-3f, 1f, -3f), 1.5f, 1.8f, 0.4f, 24);
            plate.gameObject.SetActive(false);
            var inside = new Sculpt();
            for (int i = 0; i < 6; i++) inside.Beam(new Vector3(-Wide - 0.9f, -5f + 1.7f * i, -2f), new Vector3(-Wide - 2.9f, -4.2f + 1.7f * i, -2f), 0.16f);
            Forms.Put(gate, "Burning Frames", inside, Look.Glow(Yard.Hot, 1.6f));
            Signal(0, stop[0]);
            lean.Kick(26f); sink.Kick(-12f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.9f);
            Juice.I.Shake(0.6f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (State == St.Dying) return;
            CoreOpen = open.Open(Core);
            if (Core.Hp < health) { lean.Kick(Random.Range(-3f, 3f)); sink.Kick(-0.9f); }
            health = Core.Hp;
            float was = drop;
            drop = Mathf.MoveTowards(drop, wantDrop, dt * (wantDrop > drop ? 2.2f : 0.85f));
            // It leans on its foundations and rocks back; the damaged tower lets it down on that side.
            gate.localPosition = new Vector3(0f, 0.18f * Mathf.Sin(FightTime * 0.8f) + sink.To(0f, dt, 50f, 6f) * 0.25f, 0f);
            gate.localRotation = Quaternion.Euler(0.7f * Mathf.Sin(FightTime * 0.7f) + 3f * drop, 0f, lean.To(Halved ? 3.2f : 0f, dt, 34f, 5f) + 0.8f * Mathf.Sin(FightTime * 0.55f));
            Swing(dt);
            for (int i = 0; i < 6; i++) cogs[i].Rotate(0f, 0f, ((drop - was) * 620f + (shiver > 0f ? 40f * Mathf.Sin(FightTime * 60f) * dt : 0f)) / (i % 3 == 0 ? 1.25f : i % 3 == 1 ? 0.72f : 0.95f) * (i % 3 == 1 ? -1f : 1f) * (i < 3 ? -1f : 1f));
            ram.localPosition = new Vector3(0f, 0f, -2.2f * shove.To(wantShove, dt, 70f, 11f));
            for (int s = 0; s < 2; s++)
            {
                float e = s == 0 ? -1f : 1f, lag = Mathf.Sin(FightTime * 1.1f + s * 2f);
                turrets[s].rotation = Quaternion.Slerp(turrets[s].rotation, Quaternion.LookRotation(turrets[s].position - G.Player.Position, Vector3.up), 1f - Mathf.Exp(-dt * 5f));
                turrets[s].localPosition = new Vector3(e * (Wide + 2f), 9.3f, 0.3f * heads[s].To(0f, dt, 90f, 9f));
                visors[s].localRotation = Quaternion.Euler(-112f * (1f - Mathf.Clamp01(lids[s].To(0f, dt, 40f, 10f))), 0f, 0f);
                grabs[s].localRotation = Quaternion.Euler(-26f * Mathf.Max(0f, shove.At) + 5f * lag, 0f, e * (6f + 4f * lag - 20f * drop));
                for (int k = 0; k < 2; k++) fingers[s * 2 + k].localRotation = Quaternion.Euler(0f, 0f, (k == 0 ? -1f : 1f) * (8f + 34f * drop + 5f * lag));
            }
            if (Halved && Random.value < dt * 6f) Vfx.I.Burn(gate.TransformPoint(new Vector3(-Wide - 1.8f, Random.Range(-5f, 5f), -2.2f)), 1.5f, Random.Range(0.3f, 1f));
            if ((shiver > 0f || (drop > 0.05f && drop < 0.98f)) && Random.value < dt * 30f) Effects.I.Sparks(gate.TransformPoint(new Vector3(Random.Range(-Wide, Wide), Sill, Hinge)), Yard.Gold, 1);
        }

        /// <summary>The leaves from shut to flat out toward you, each a little behind the one it hangs from; the rams and chains go with them.</summary>
        void Swing(float dt)
        {
            float e = drop * drop * (3f - 2f * drop), whip = Mathf.Sin(drop * Mathf.PI) * (wantDrop > 0.5f ? -1f : 0.6f), shake = shiver * (2f + 1.6f * Mathf.Sin(FightTime * 55f));
            leaves[0].localRotation = Quaternion.Euler(-leafs[0].To(84f * e + shake, dt, 160f, 15f), 0f, 0f);
            leaves[1].localRotation = Quaternion.Euler(-leafs[1].To(12f * e + 26f * whip, dt, 120f, 12f), 0f, 0f);
            leaves[2].localRotation = Quaternion.Euler(-leafs[2].To(16f * e + 34f * whip, dt, 100f, 10f), 0f, 0f);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                Joints.Ram(barrels[s], rods[s], gate.TransformPoint(new Vector3(side * (Wide + 0.55f), Sill - 1.1f, -2.5f)), leaves[1].TransformPoint(new Vector3(side * 4.35f, 0.4f, -0.4f)));
                Hang(s, gate.TransformPoint(new Vector3(side * 3.7f, 5.4f, -2.5f)), leaves[2].TransformPoint(new Vector3(side * 3.7f, Leaf - 0.5f, -0.6f)));
            }
        }

        /// <summary>A chain between two points: it hangs, the more the nearer they are, and sways.</summary>
        void Hang(int s, Vector3 a, Vector3 b)
        {
            float span = (b - a).magnitude, slack = Mathf.Max(0.12f, 2.5f - 0.23f * span);
            Vector3 P(float u) => Vector3.Lerp(a, b, u) + new Vector3(0.16f * Mathf.Sin(FightTime * 2.3f + u * 4f + s), -slack, -0.5f * slack) * (4f * u * (1f - u));
            float size = Mathf.Clamp((span + slack) / Links / 0.52f, 0.7f, 1.9f);
            for (int i = 0; i < Links; i++)
            {
                float u = (i + 0.5f) / Links;
                links[s, i].position = P(u);
                links[s, i].rotation = Quaternion.LookRotation(P(u + 0.03f) - P(u - 0.03f)) * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 0f : 90f);
                links[s, i].localScale = new Vector3(1f, 1f, size);
            }
        }

        /// <summary>The door tears off its hinges and goes down past you, folding; the last hulls pour out after it, and the weight of
        /// them pulls the whole gate over and under.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Signal(0, true); Signal(1, true);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Juice.I.Shake(0.7f);
            for (int s = 0; s < 2; s++)
            {
                barrels[s].gameObject.SetActive(false); rods[s].gameObject.SetActive(false);
                for (int i = 0; i < Links; i++) links[s, i].gameObject.SetActive(false);
            }
            var load = new List<Transform>();
            for (int i = 0; i < 9; i++) { Transform t = NewNode("Last Load"); HullSpill.Crushed(t, i); t.localPosition = new Vector3((i % 3 - 1) * 2.4f, -2.6f + 1.6f * (i / 3), 0.2f); load.Add(t); }
            foreach (Transform c in cells) c.gameObject.SetActive(false);
            Quaternion hung = leaves[0].localRotation;
            Vector3 at = leaves[0].localPosition;
            float bang = 0f;
            for (float t = 0f; t < 4.6f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime, f = Mathf.Max(0f, t - 0.45f);
                // One hinge first, then the other; it swings on the last before it goes.
                leaves[0].localRotation = Quaternion.Slerp(hung, Quaternion.Euler(-96f, 0f, 20f), t / 0.5f) * Quaternion.Euler(-62f * f, 0f, 16f * f);
                leaves[0].localPosition = at + new Vector3(1.5f * f, -7f * f * f, -8f * f);
                leaves[1].localRotation = Quaternion.Euler(-30f * Mathf.Sin(t * 3f) - 40f * f, 0f, 0f);
                leaves[2].localRotation = Quaternion.Euler(-40f * Mathf.Sin(t * 3f - 0.6f) - 50f * f, 0f, 0f);
                if (f > 1.7f) leaves[0].gameObject.SetActive(false);
                for (int i = 0; i < load.Count; i++)
                {
                    float s = t - 0.5f - 0.17f * i;
                    if (s < 0f) continue;
                    load[i].localPosition += new Vector3((i % 3 - 1) * 1.2f, -13f * Mathf.Max(0f, s - 0.35f), -6.5f) * dt;
                    load[i].Rotate(150f * dt, 40f * dt, 90f * (i % 2 == 0 ? 1f : -1f) * dt);
                    if (load[i].position.y < -34f || load[i].position.z < Tunnel.CameraZ + 5f) load[i].gameObject.SetActive(false);
                }
                for (int i = 0; i < 6; i++) cogs[i].Rotate(0f, 0f, (i % 2 == 0 ? 500f : -640f) * Mathf.Clamp01(1.6f - t * 0.5f) * dt);
                bang -= dt;
                if (bang <= 0f && t < 3.9f)
                {
                    bang = 0.23f;
                    Vfx.I.Fireball(gate.TransformPoint(new Vector3(Random.Range(-7f, 7f), Random.Range(-6f, 7f), -2f)), Random.Range(1f, 2.1f), Bay);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.5f, 0.8f));
                    Juice.I.Shake(0.14f);
                }
                // It is dragged forward, checks, and goes.
                float g = Mathf.Max(0f, t - 1.7f), jerk = 5f * Mathf.Sin(Mathf.Clamp01((t - 0.9f) / 0.7f) * Mathf.PI);
                gate.localRotation = Quaternion.Euler(jerk + 13f * g + 7f * g * g, 0f, lean.At - 4f * g * g);
                gate.localPosition = new Vector3(0f, -3.6f * g * g, -1.2f * g);
                if (t > 1.3f && Random.value < dt * 5f) Signal(Random.Range(0, 2), Random.value < 0.5f);
                yield return null;
            }
        }
    }

    /// <summary>
    /// The Crossing's load: small ships crushed to blocks, down the door and out on to the ring at its foot, bouncing and tumbling
    /// round it one behind another before they fly off past you. Outrun them, roll over them, or shoot one out of the line.
    /// </summary>
    public sealed class HullSpill : Hazard
    {
        sealed class One { public Transform T; public float Late, Way; public int Hp = 14; public bool Gone; public Vector3 Turn; }
        const float Down = 1.25f, Rate = 2f, Round = 2.5f, Off = 0.7f, Big = 1.2f, Apart = 0.3f;
        readonly List<One> hulls = new List<One>();
        Vector3 from;
        float age, hurt;

        public static HullSpill Create(Transform parent, Vector3 from, int count, float way, bool both)
        {
            var go = new GameObject("Hull Spill");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<HullSpill>();
            h.from = from;
            for (int i = 0; i < count; i++)
            {
                var o = new One { T = Smith.Node(go.transform, "Crushed Hull"), Late = Apart * (both ? i / 2 : i), Way = both ? (i % 2 == 0 ? 1f : -1f) : way, Turn = new Vector3(Random.Range(120f, 220f), Random.Range(-60f, 60f), Random.Range(-120f, 120f)) };
                Crushed(o.T, i);
                h.hulls.Add(o);
            }
            h.Place();
            return h;
        }

        /// <summary>Ships pressed into a block, still painted: two real hulls folded together where the fleet is here, or plates
        /// and engine bells where it isn't; and the straps and hot tears that hold them.</summary>
        public static void Crushed(Transform on, int n)
        {
            int kind = n % 3;
            Transform a = Smith.Node(on, "Press");
            a.localScale = new Vector3(1.05f, 1.15f, 0.56f);
            a.localRotation = Quaternion.Euler(12f * kind, 0f, 25f * n);
            if (Fleet.Make(a, kind == 0 ? "StarSparrow" : kind == 1 ? "HyperFalcon" : "GalaxyRaptor", n * 3 + 1, kind == 1 ? Livery.Red : kind == 2 ? Livery.Blue : Livery.Grey, 3.1f, 0f) != null)
            {
                Transform b = Smith.Node(on, "Press");
                b.localScale = new Vector3(0.95f, 1.1f, 0.5f);
                b.localRotation = Quaternion.Euler(80f, 30f * n, 90f);
                Fleet.Make(b, kind == 0 ? "LightFox" : "ForceBadger", n + 2, Livery.Grey, 2.7f, 0f);
            }
            else
            {
                Color paint = kind == 0 ? new Color(0.3f, 0.31f, 0.34f) : kind == 1 ? new Color(0.36f, 0.2f, 0.12f) : new Color(0.17f, 0.23f, 0.31f);
                float J(int i, int k) => 1.2f * (Forms.Hash(i, k + kind) - 0.5f);
                Act01A.Weld(on, "crushed-body-" + kind, Yard.Armour(paint, 0.7f), s => { for (int i = 0; i < 12; i++) s.Wedge(new Vector3(J(i, 1) - 0.7f, J(i, 2), J(i, 3)), new Vector3(J(i, 4) + 0.7f, J(i, 5), J(i, 6)), 0.9f, 0.5f, 0.3f, 0.12f); });
                Act01A.Weld(on, "crushed-iron-" + kind, Yard.Armour(new Color(0.15f, 0.15f, 0.165f), 0.6f), s => s.Lathe(new[] { new Vector2(0.2f, 0f), new Vector2(0.34f, 0.2f), new Vector2(0.5f, 0.6f), new Vector2(0.4f, 0.55f), new Vector2(0f, 0.1f) }, 12, new Vector3(-0.7f, -0.2f, -0.3f), Quaternion.Euler(20f, 0f, 70f)));
            }
            Act01A.Weld(on, "crushed-straps", Yard.Armour(new Color(0.2f, 0.18f, 0.17f), 0.6f), s =>
            {
                for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 10; i++) { float p = i * Tunnel.TwoPi / 10f, q = (i + 1) * Tunnel.TwoPi / 10f; s.Beam(new Vector3(k * 0.5f, Mathf.Cos(p) * 0.98f, Mathf.Sin(p) * 0.98f), new Vector3(k * 0.5f, Mathf.Cos(q) * 0.98f, Mathf.Sin(q) * 0.98f), 0.12f); }
            });
            Act01A.Weld(on, "crushed-hot-" + kind, Look.Glow(Yard.Hot, 1.5f), s => { for (int i = 0; i < 5; i++) { float p = 1.3f * i + kind; s.Beam(Yard.At(p, 0.86f, -0.3f), Yard.At(p + 0.35f, 0.96f, 0.25f), 0.06f); } });
        }

        Vector3 At(One o, float t, out bool live)
        {
            t -= o.Late;
            live = t > Down - 0.12f && t < Down + Round + 0.1f;
            if (t < Down)
            {
                float k = Mathf.Clamp01(t / Down) * 2f;
                Vector3 lip = new Vector3(o.Way * 1.4f, -4f, 7f), foot = new Vector3(0f, -Tunnel.RingRadius, 0f);
                return k < 1f ? Vector3.Lerp(from, lip, k) : Vector3.Lerp(lip, foot, k - 1f) + new Vector3(0f, 1.6f * Mathf.Sin((k - 1f) * Mathf.PI), 0f);
            }
            float on = t - Down, a = -Mathf.PI * 0.5f + o.Way * Rate * on, r = Tunnel.RingRadius + 0.35f - 1.1f * Mathf.Abs(Mathf.Sin(on * 6.5f + o.Late * 3f)), past = Mathf.Clamp01((on - Round) / Off);
            return Yard.At(a, r + 9f * past * past, -22f * past * past);
        }

        void Place()
        {
            foreach (One o in hulls)
            {
                if (o.Gone) continue;
                o.T.position = At(o, age, out _);
                o.T.gameObject.SetActive(age >= o.Late);
            }
        }

        public override void Tick(float dt, Game game)
        {
            age += dt;
            hurt -= dt;
            Place();
            PlayerShip ship = game.Player;
            bool any = false;
            foreach (One o in hulls)
            {
                if (o.Gone) continue;
                o.T.Rotate(o.Turn * dt, Space.World);
                Vector3 p = At(o, age, out bool live);
                if (age > o.Late + Down + Round + Off) { o.Gone = true; Destroy(o.T.gameObject); continue; }
                any = true;
                if (live && Random.value < dt * 10f) Effects.I.Sparks(p * 1.1f, Yard.Gold, 2);
                if (live && hurt <= 0f && ship.Alive && Vector2.Distance(p, ship.Position) < Big + HullHalf * 0.8f) { hurt = 0.6f; game.PlayerCrash(); }
            }
            if (!any) Remove();
        }

        public override bool Threatens(float angle, float within)
        {
            Vector2 ship = Yard.At(angle, Tunnel.RingRadius);
            foreach (One o in hulls)
                if (!o.Gone)
                    for (float t = 0f; t <= within; t += 0.09f)
                        if (Vector2.Distance(At(o, age + t, out bool live), ship) < Big + HullHalf + 0.35f && live) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            foreach (One o in hulls)
            {
                if (o.Gone || age < o.Late + 0.3f) continue;
                Vector3 p = o.T.position;
                if (p.z < prevZ - 0.8f || p.z > z + 0.8f || p.z < 1.5f || Vector2.Distance(p, b) > Big + 0.2f) continue;
                Effects.I.Sparks(b, Yard.Gold, 2);
                if ((o.Hp -= damage) > 0) return true;
                o.Gone = true;
                Breakup.I.Wreck(o.T, p, Vector3.zero, 1.3f, 1.2f, 0.3f, 14);
                Vfx.I.Fireball(p, 1.2f, Yard.Hot);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 0.8f);
                game.AddScore(200, p);
                Destroy(o.T.gameObject);
                return true;
            }
            return false;
        }
    }

    // ================================================================ 25

    /// <summary>
    /// THE CARRION. Thousands of pale scavengers acting as one, that have dragged a leviathan's skull, neck and forelimbs round
    /// themselves and wear them. Both claws come down on the far side of the ring and slide round it to meet where you are; then
    /// the skull lifts to look for what it caught, and the heart of the swarm is bare behind it.
    /// </summary>
    public sealed class Carrion : KitBoss
    {
        internal static readonly Color Bone = new Color(0.43f, 0.4f, 0.33f), Old = new Color(0.22f, 0.205f, 0.175f), Swarm = new Color(0.3f, 0.85f, 1f);
        static readonly Color Heat = new Color(1f, 0.36f, 0.14f);
        const int Motes = 150, Neck = 9;
        readonly Transform[] motes = new Transform[Motes], upper = new Transform[2], fore = new Transform[2], neck = new Transform[Neck], halves = new Transform[2];
        readonly Paw[] paws = new Paw[2];
        readonly MeshRenderer[] eyes = new MeshRenderer[2];
        readonly Heft[] raise = new Heft[2], bend = new Heft[2], wrist = new Heft[2], neckX = new Heft[Neck], neckY = new Heft[Neck];
        Transform skull, jaw, backlight;
        Timed open;
        Heft lift, nod, turn, gape, flinch;
        float reach, wantReach, bite, look;
        int health = -1;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.22f;
        protected override bool HullTurns => false;

        internal static Material Plain(Color c, float tile) => Skins.Of(Surface.Rock, c * 0.9f, tile * 1.9f, 0.08f);

        /// <summary>A hand of five digits, three bones to each, that can be curled.</summary>
        internal sealed class Paw
        {
            public Transform T;
            readonly Transform[,] joints = new Transform[5, 3];
            readonly float side;
            /// <summary>Its fingers go away along -y and curl toward -z.</summary>
            public Paw(Transform on, Vector3 at, float side, float size, Color color)
            {
                this.side = side;
                T = Smith.Node(on, "Paw", at);
                T.localScale = Vector3.one * size;
                Material bone = Plain(color, 1.5f), nail = Plain(color * 0.55f, 1f);
                Act01A.Weld(T, "paw-wrist-" + side, bone, s =>
                {
                    for (int i = 0; i < 7; i++) s.Lump(new Vector3((i % 4 - 1.5f) * 0.34f, -0.12f - 0.34f * (i / 4), 0.05f * (i % 2)), new Vector3(0.24f, 0.21f, 0.24f), Quaternion.Euler(0f, 0f, 30f * i), 0.12f, 8, 5);
                    for (int k = 0; k < 4; k++) s.Shank(new Vector3((k - 1.5f) * 0.32f, -0.45f, 0f), new Vector3((k - 1.5f) * 0.52f, -1.35f, -0.06f), Vector3.back * 0.06f, 0.15f);
                });
                for (int d = 0; d < 5; d++)
                {
                    Transform j = T;
                    bool thumb = d == 4;
                    float len = thumb ? 0.62f : 0.92f - 0.1f * Mathf.Abs(d - 1.5f);
                    for (int k = 0; k < 3; k++)
                    {
                        j = joints[d, k] = Smith.Node(j, "Digit", k > 0 ? new Vector3(0f, -len * (k == 1 ? 1f : 0.8f), 0f) : thumb ? new Vector3(-side * 0.62f, -0.35f, -0.1f) : new Vector3((d - 1.5f) * 0.52f, -1.38f, -0.06f));
                        float l = len, w = thumb ? 0.13f : 0.15f;
                        if (k < 2) { bool far = k == 1; Act01A.Weld(j, $"paw-bone-{len:0.00}-{k}", bone, s => s.Shank(Vector3.zero, new Vector3(0f, -l * (far ? 0.8f : 1f), 0f), Vector3.back * 0.05f, w * (far ? 0.86f : 1f))); }
                        else Act01A.Weld(j, $"paw-nail-{len:0.00}", nail, s => s.Limb(new[] { new Vector3(0f, 0.08f, 0f), new Vector3(0f, -0.25f * l, -0.02f), new Vector3(0f, -0.8f * l, -0.22f), new Vector3(0f, -1.25f * l, -0.62f) }, new[] { w * 0.8f, w * 1.15f, w * 0.72f, 0f }, 8, 4));
                    }
                }
            }

            /// <summary>Curl from spread (0) to shut (1); each digit a little after the last, and each joint after the one above.</summary>
            public void Curl(float k, float time, float life = 1f)
            {
                for (int d = 0; d < 5; d++)
                    for (int j = 0; j < 3; j++)
                    {
                        float own = Mathf.Clamp01(k * 1.25f - 0.05f * d - 0.04f * j), idle = life * 7f * Mathf.Sin(time * 2.1f - 0.55f * d - 0.7f * j);
                        joints[d, j].localRotation = Quaternion.Euler(-(j == 0 ? Mathf.Lerp(-22f, 34f, own) : Mathf.Lerp(14f, j == 1 ? 62f : 48f, own)) - idle, 0f, j > 0 ? 0f : d == 4 ? side * Mathf.Lerp(-62f, -24f, own) : (d - 1.5f) * Mathf.Lerp(15f, 3f, own));
                    }
            }
        }

        // The skull's outline along its length, nose last: depth, half width, top and foot.
        static readonly float[] Az = { 1.9f, 1.2f, 0.2f, -1f, -2.2f, -3.2f, -4.2f, -5.4f, -6.7f, -7.8f, -8.7f }, Aw = { 0.9f, 2.1f, 2.9f, 3.2f, 3.05f, 2.5f, 1.95f, 1.6f, 1.42f, 1.2f, 0.06f }, At = { 0.9f, 2f, 2.75f, 3f, 2.75f, 2.1f, 1.45f, 1f, 0.62f, 0.2f, -0.9f }, Af = { -0.2f, -0.9f, -1.15f, -1.2f, -1.25f, -1.3f, -1.4f, -1.5f, -1.62f, -1.68f, -1.2f };

        static float Along(float[] of, float u)
        {
            float x = u * (of.Length - 1); int i = Mathf.Min((int)x, of.Length - 2); float f = x - i;
            float a = of[Mathf.Max(0, i - 1)], b = of[i], c = of[i + 1], d = of[Mathf.Min(of.Length - 1, i + 2)];
            return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
        }

        /// <summary>A place on the skull: the smooth form of it, with the sockets, the openings behind them and the nostrils pressed in.</summary>
        static Vector3 Face(float u, float a)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a), top = Along(At, u), foot = Along(Af, u), mid = (top + foot) * 0.5f, half = (top - foot) * 0.5f;
            var p = new Vector3(c * Along(Aw, u) * (1f - 0.12f * s), mid + half * (s > 0f ? Mathf.Pow(s, 0.85f) : s), Along(Az, u));
            float Pit(Vector3 at, float wide) => Mathf.Exp(-(new Vector3(Mathf.Abs(p.x), p.y, p.z) - at).sqrMagnitude / (wide * wide));
            float eye = Pit(new Vector3(2.35f, 0.85f, -3f), 0.92f), back = Pit(new Vector3(2.7f, 1f, -0.5f), 0.85f), nose = Pit(new Vector3(0.75f, 0.35f, -7.4f), 0.5f), ridge = Mathf.Exp(-p.x * p.x * 5f) * Mathf.Clamp01(s) * 0.28f;
            var inward = new Vector3(-Mathf.Sign(c) * 1f, -0.1f, 0.5f);
            return p + inward * (1.35f * eye + 0.8f * back + 0.42f * nose) + Vector3.up * ridge;
        }

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            backlight = Around.Backlight(Hull, new Color(0.13f, 0.42f, 0.52f), 0.5f, R * 4.6f);
            skull = Smith.Node(Hull, "Skull");
            Sculpt bone = new Sculpt(), old = new Sculpt(), teeth = new Sculpt(), pit = new Sculpt();
            const int Long = 34, Round = 30;
            for (int i = 0; i < Long; i++)
                for (int k = 0; k < Round; k++)
                {
                    float u = i / (float)Long, v = (i + 1f) / Long, a = k * Tunnel.TwoPi / Round, b = (k + 1) * Tunnel.TwoPi / Round, m = (a + b) * 0.5f;
                    bone.Face(Face(u, a), Face(u, b), Face(v, b), Face(v, a), new Vector3(Mathf.Cos(m), Mathf.Sin(m), i > Long - 4 ? -1f : 0f));
                }
            for (int e = -1; e <= 1; e += 2)
            {
                // Brow, cheek bar, the hinge of the jaw, and four horns swept back off the crown.
                bone.Limb(new[] { new Vector3(e * 0.9f, 1.75f, -4.6f), new Vector3(e * 2f, 2.05f, -3.9f), new Vector3(e * 3.05f, 1.75f, -2.7f), new Vector3(e * 3.35f, 0.9f, -1.7f), new Vector3(e * 3.2f, 0f, -1.2f) }, new[] { 0.16f, 0.4f, 0.46f, 0.34f, 0.2f }, 9, 4);
                bone.Limb(new[] { new Vector3(e * 1.7f, -0.75f, -4.9f), new Vector3(e * 2.65f, -0.45f, -3.6f), new Vector3(e * 3.35f, -0.35f, -2.1f), new Vector3(e * 3.45f, -0.45f, -0.6f), new Vector3(e * 2.7f, -0.6f, 0.7f) }, new[] { 0.2f, 0.34f, 0.3f, 0.36f, 0.3f }, 9, 4);
                bone.Lump(new Vector3(e * 2.75f, -0.85f, 0.3f), new Vector3(0.6f, 0.62f, 0.7f), Quaternion.identity, 0.06f, 10, 7);
                for (int k = 0; k < 4; k++) bone.Limb(new[] { new Vector3(e * (0.7f + 0.72f * k), 2.6f - 0.42f * k, 0.1f - 0.1f * k), new Vector3(e * (1.1f + 1.05f * k), 3.9f - 0.62f * k, 0.9f), new Vector3(e * (1.5f + 1.5f * k), 4.9f - 0.9f * k, 2.5f), new Vector3(e * (1.3f + 1.75f * k), 5.2f - 1.05f * k, 4.6f - 0.4f * k) }, new[] { 0.56f - 0.05f * k, 0.42f - 0.04f * k, 0.25f, 0f }, 9, 5);
                // Growth rings on the horns, seams over the crown, foramina along the muzzle.
                for (int k = 0; k < 4; k++) for (int j = 0; j < 3; j++) old.Lathe(new[] { new Vector2(0.4f - 0.05f * k, -0.05f), new Vector2(0.55f - 0.05f * k - 0.03f * j, 0f), new Vector2(0.4f - 0.05f * k, 0.05f) }, 10, new Vector3(e * (0.8f + 0.78f * k + 0.1f * j), 2.95f - 0.46f * k + 0.3f * j, 0.2f + 0.2f * j), Quaternion.Euler(25f, 0f, -e * (17f + 11f * k)));
                for (int k = 0; k < 6; k++) { float u = 0.62f + 0.05f * k; Vector3 p = Face(u, e > 0 ? -0.1f : Mathf.PI + 0.1f); pit.Lump(p, new Vector3(0.09f, 0.1f, 0.12f), Quaternion.identity, 0f, 6, 4); }
                for (int k = 0; k < 7; k++) old.Beam(Face(0.18f + 0.055f * k, Mathf.PI * 0.5f - e * (0.35f + 0.09f * (k % 2))) + Vector3.up * 0.02f, Face(0.18f + 0.055f * (k + 1), Mathf.PI * 0.5f - e * (0.35f + 0.09f * ((k + 1) % 2))) + Vector3.up * 0.02f, 0.08f);
                pit.Lump(new Vector3(e * 1.75f, 0.8f, -2.75f), new Vector3(0.75f, 0.72f, 0.7f), Quaternion.identity, 0.02f, 10, 7);
                // Back-curved teeth in their sockets, the fangs well forward.
                for (int k = 0; k < 11; k++)
                {
                    float u = 0.42f + 0.05f * k, len = k == 8 ? 1.75f : k == 7 || k == 9 ? 1.2f : 0.62f + 0.3f * Forms.Hash(k, 3), w = 0.12f + 0.07f * len;
                    var root = new Vector3(e * Along(Aw, u) * 0.86f, Along(Af, u) + 0.12f, Along(Az, u));
                    teeth.Limb(new[] { root + new Vector3(0f, 0.2f, 0f), root + new Vector3(e * 0.04f, -0.3f * len, -0.12f * len), root + new Vector3(0f, -0.75f * len, -0.06f * len), root + new Vector3(-e * 0.06f, -1.1f * len, 0.2f * len) }, new[] { w, w * 1.05f, w * 0.62f, 0f }, 8, 3);
                    bone.Lump(root + new Vector3(0f, 0.06f, 0f), new Vector3(w * 1.5f, 0.16f, w * 1.6f), Quaternion.identity, 0.08f, 8, 4);
                }
                eyes[(e + 1) / 2] = Forms.Put(skull, "Eye", new Sculpt().Lump(new Vector3(e * 1.95f, 0.8f, -3.35f), Vector3.one * 0.24f, Quaternion.identity, 0f, 9, 6).Lump(new Vector3(e * 2.15f, 0.98f, -3.3f), Vector3.one * 0.1f, Quaternion.identity, 0f, 6, 4).Lump(new Vector3(e * 1.9f, 0.55f, -3.4f), Vector3.one * 0.12f, Quaternion.identity, 0f, 6, 4), Look.Glow(Swarm, 1.6f)).GetComponent<MeshRenderer>();
            }
            Forms.Put(skull, "Bone", bone, Plain(Bone, 3.2f));
            Forms.Put(skull, "Seams", old, Plain(Old, 1.4f));
            Forms.Put(skull, "Teeth", teeth, Plain(Bone * 1.15f, 1.1f));
            Forms.Put(skull, "Sockets", pit, Look.Lit(new Color(0.02f, 0.03f, 0.035f)));

            // The lower jaw: two bones that meet at the chin, each with its own slight give.
            jaw = Smith.Node(skull, "Jaw", new Vector3(0f, -1.15f, 0.2f));
            for (int s = 0; s < 2; s++)
            {
                float e = s == 0 ? -1f : 1f;
                halves[s] = Smith.Node(jaw, "Jaw Bone", new Vector3(e * 2.7f, 0f, 0f));
                Sculpt low = new Sculpt(), fangs = new Sculpt();
                low.Limb(new[] { new Vector3(0f, 0.35f, 0.3f), new Vector3(e * 0.05f, -0.35f, -0.4f), new Vector3(-e * 0.3f, -0.75f, -2f), new Vector3(-e * 1.05f, -0.85f, -4.2f), new Vector3(-e * 1.6f, -0.9f, -6.2f), new Vector3(-e * 2.35f, -0.8f, -7.9f) }, new[] { 0.34f, 0.52f, 0.5f, 0.36f, 0.34f, 0.4f }, 10, 4);
                low.Limb(new[] { new Vector3(0f, -0.2f, -0.5f), new Vector3(e * 0.12f, 0.75f, -1.1f), new Vector3(e * 0.1f, 1.05f, -1.5f) }, new[] { 0.4f, 0.3f, 0.12f }, 8, 4, 0.5f);       // the blade the muscle held
                for (int k = 0; k < 10; k++)
                {
                    float f = k / 9f, z = Mathf.Lerp(-2f, -7.6f, f), x = -e * Mathf.Lerp(0.3f, 2.2f, f * f * 0.6f + f * 0.4f), len = k == 8 ? 1.35f : 0.5f + 0.35f * Forms.Hash(k, 8);
                    fangs.Limb(new[] { new Vector3(x, -0.6f, z), new Vector3(x + e * 0.05f, -0.45f + 0.5f * len, z - 0.05f), new Vector3(x, -0.4f + len, z + 0.18f * len) }, new[] { 0.17f, 0.14f, 0f }, 7, 3);
                }
                Forms.Put(halves[s], "Bone", low, Plain(Bone * 0.9f, 2.2f));
                Forms.Put(halves[s], "Teeth", fangs, Plain(Bone * 1.15f, 1.1f));
            }

            // Neck and back: a chain, each bone on the one before, with its fin, its wings and its ribs.
            Transform on = Hull;
            for (int i = 0; i < Neck; i++)
            {
                Transform v = neck[i] = Smith.Node(on, "Vertebra", i == 0 ? new Vector3(0f, 0.2f, 3f) : new Vector3(0f, 0f, 1.65f));
                on = v;
                float k = 0.62f + 0.075f * i;
                var b = new Sculpt().Lathe(new[] { new Vector2(0f, -0.62f), new Vector2(0.8f, -0.55f), new Vector2(0.62f, 0f), new Vector2(0.85f, 0.55f), new Vector2(0f, 0.62f) }, 14, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
                b.Limb(new[] { new Vector3(0f, 0.5f * k, 0f), new Vector3(0f, 1.7f * k, 0.3f), new Vector3(0f, 2.8f * k, 1f), new Vector3(0f, 3.3f * k, 1.6f) }, new[] { 0.44f, 0.36f, 0.3f, 0.05f }, 8, 3, 0.45f);
                for (int e = -1; e <= 1; e += 2)
                {
                    b.Limb(new[] { new Vector3(e * 0.5f, 0.1f, 0f), new Vector3(e * 1.3f * k, 0.35f, 0.1f), new Vector3(e * 2f * k, 0.1f, 0.5f) }, new[] { 0.34f, 0.24f, 0.08f }, 7, 3);
                    if (i > 2) b.Limb(new[] { new Vector3(e * 0.7f, -0.1f, 0f), new Vector3(e * 2.7f * k, 0.3f, 0.6f), new Vector3(e * 3.9f * k, -1.8f * k, 0.9f), new Vector3(e * 3.7f * k, -4.2f * k, 0.5f), new Vector3(e * 2f * k, -5.8f * k, -0.2f) }, new[] { 0.3f, 0.3f, 0.26f, 0.2f, 0.03f }, 8, 4);
                }
                Forms.Put(v, "Bone", b, Plain(Bone * (0.8f - 0.04f * i), 2f));
            }

            // The forelimbs: blade, upper bone, the pair below it, and the hand.
            for (int s = 0; s < 2; s++)
            {
                float e = s == 0 ? -1f : 1f;
                Forms.Put(Hull, "Shoulder Blade", new Sculpt().Limb(new[] { new Vector3(e * 3.3f, 0.6f, 2.9f), new Vector3(e * 2.8f, 2.3f, 3.6f), new Vector3(e * 2f, 3.6f, 5f) }, new[] { 0.6f, 1.1f, 0.4f }, 9, 4, 0.35f), Plain(Bone * 0.75f, 2.2f));
                upper[s] = Smith.Node(Hull, "Upper Limb", new Vector3(e * 3.3f, 0.5f, 2.8f));
                Forms.Put(upper[s], "Bone", new Sculpt().Shank(Vector3.zero, new Vector3(e * 4.4f, 0f, 0f), new Vector3(0f, 0.35f, 0f), 0.78f).Limb(new[] { new Vector3(e * 0.9f, 0.5f, 0f), new Vector3(e * 1.8f, 1.05f, -0.1f), new Vector3(e * 2.7f, 0.5f, 0f) }, new[] { 0.2f, 0.36f, 0.14f }, 8, 3, 0.5f), Plain(Bone * 0.94f, 2.2f));
                fore[s] = Smith.Node(upper[s], "Lower Limb", new Vector3(e * 4.4f, 0f, 0f));
                Forms.Put(fore[s], "Bones", new Sculpt().Shank(Vector3.zero, new Vector3(0f, -4.1f, 0f), new Vector3(e * 0.35f, 0f, 0f), 0.52f).Shank(new Vector3(e * 0.55f, 0.55f, 0.35f), new Vector3(e * 0.45f, -4f, 0.2f), new Vector3(e * 0.5f, 0f, 0f), 0.34f), Plain(Bone, 2f));
                paws[s] = new Paw(fore[s], new Vector3(e * 0.2f, -4.4f, 0f), e, 1.45f, Bone * 1.05f);
            }

            // The swarm: one small pale body with its tail and feelers, many times.
            Mesh mote = new Sculpt().Limb(new[] { new Vector3(0f, 0f, -0.24f), new Vector3(0f, 0.02f, -0.05f), new Vector3(0f, 0f, 0.2f), new Vector3(0f, -0.05f, 0.7f) }, new[] { 0.03f, 0.13f, 0.08f, 0f }, 6, 2).Rod(new Vector3(0.05f, 0f, -0.15f), new Vector3(0.24f, 0.05f, 0.12f), 0.025f, 4, 0f).Rod(new Vector3(-0.05f, 0f, -0.15f), new Vector3(-0.24f, 0.05f, 0.12f), 0.025f, 4, 0f).Done("Scavenger");
            for (int i = 0; i < Motes; i++) motes[i] = MeshKit.Child(Hull, "Scavenger", mote, Look.Glow(i % 3 == 0 ? new Color(0.72f, 0.92f, 1f) : Swarm, i % 3 == 0 ? 0.95f : 1.1f), Vector3.zero, Vector3.zero, 0.8f + 0.5f * Forms.Hash(i, 6)).transform;

            Transform heart = NewNode("Swarm Core");
            Lamp(heart, MeshKit.Ico(1.05f, 1, 0.3f, 3), Vector3.zero);
            for (int i = 0; i < 26; i++) { float a = i * 2.4f, h = 1f - 2f * (i + 0.5f) / 26f, q = Mathf.Sqrt(1f - h * h); Lamp(heart, MeshKit.Ico(0.3f, 1, 0.25f, i % 3), new Vector3(Mathf.Cos(a) * q, h, Mathf.Sin(a) * q) * (1.25f + 0.35f * Forms.Hash(i, 3))); }
            Core = new Part { Name = "Swarm Core", T = heart, Hp = 100, Max = 100, Color = Swarm, Size = 2.4f };
            Guard(open = new Timed(3.6f), Core);
        }

        protected override IEnumerator Round()
        {
            // The swarm lets some of itself out first.
            for (int i = 0; i < (Halved ? 3 : 2); i++) { Seek(Random.value * Tunnel.TwoPi, Swarm, 11f, 1.6f, 3); flinch.Kick(2.5f); yield return Wait(0.55f); }
            yield return Wait(0.5f);
            // It draws its head back, and then throws bones out of its own throat.
            look = -1f; bite = 0.35f;
            yield return Wait(0.5f);
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.5f);
            for (int i = 0; i < 2; i++) { look = 1f; bite = 1f; Hurl(G.Player.Angle, Bone * 1.5f, 1.1f, 13f, 0f, 0f, 8); yield return Wait(0.3f); look = 0f; bite = 0.3f; yield return Wait(0.3f); }
            bite = 0f;
            yield return Wait(0.4f);
            for (int i = 0; i < (Halved ? 2 : 1); i++)
            {
                wantReach = 1f;
                Warn();
                yield return Wait(0.45f);
                ClawMeet claws = ClawMeet.Create(G.HazardRoot, G.Player.Angle, Halved ? 2.9f : 2.5f);
                G.AddHazard(claws);
                yield return Until(claws);
                if (i == 0 && Halved) yield return Wait(0.8f);      // for the roll to come back
            }
            wantReach = 0f;
            open.Show(4.2f);
            yield return Wait(1.2f);
            if (PlayerReady) yield return AimedBurst(() => CentrePos + new Vector3(0f, -1f, -2f), Halved ? 5 : 3, 0.2f, 14f);
            while (CoreOpen) yield return null;
            yield return Wait(0.5f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.5f, lit ? 0.6f : 0.5f);

        protected override void OnHalved()
        {
            // Half the jaw comes away; it bites with what is left.
            Vector3 at = halves[0].TransformPoint(new Vector3(1f, -0.8f, -4f));
            Breakup.I.Wreck(halves[0], at, new Vector3(-2f, -4f, -4f), 1.2f, 1.9f, 0f, 20, 0f);
            halves[0].gameObject.SetActive(false);
            Effects.I.Debris(at, Bone * 1.6f, 12, 1.4f);
            foreach (MeshRenderer e in eyes) e.sharedMaterial = Look.Glow(Heat, 1.8f);
            nod.Kick(-160f); flinch.Kick(14f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.7f);
            Juice.I.Shake(0.5f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (State == St.Dying) return;
            CoreOpen = open.Open(Core);
            if (Core.Hp < health) { flinch.Kick(1.6f); turn.Kick(Random.Range(-30f, 30f)); nod.Kick(-14f); }
            health = Core.Hp;
            reach = Mathf.MoveTowards(reach, wantReach, dt * 2.4f);
            float up = lift.To(CoreOpen ? 1f : 0f, dt, 34f, 8f), w = Tunnel.EaseInOut(reach), t = FightTime, hurt = flinch.To(0f, dt, 70f, 7f), slow = Halved ? 1.35f : 1f;
            // The head leads, and it is always looking for you; when it is lifted it casts from side to side.
            Vector3 you = G.Player.Position;
            float yaw = turn.To(CoreOpen ? 24f * Mathf.Sin(t * 1.9f) : -you.x * 1.3f + 5f * Mathf.Sin(t * 0.8f * slow), dt, 26f, 7f), pitch = nod.To(Mathf.Lerp(3f - you.y * 0.8f, -56f, up) + 3f * Mathf.Sin(t * 1.1f) + 17f * look, dt, 44f, 8f);
            var headAt = new Vector3(0.3f * Mathf.Sin(t * 0.9f), 0.5f + 3.3f * up + 0.24f * Mathf.Sin(t * 1.3f * slow), 2f + 1.6f * up - 1.6f * look + 0.4f * hurt);
            skull.localPosition = headAt;
            skull.localRotation = Quaternion.Euler(pitch, yaw, 0.22f * yaw + (Halved ? 6f : 0f) + 2f * Mathf.Sin(t * 0.7f));
            jaw.localRotation = Quaternion.Euler(-gape.To(9f + 4f * Mathf.Sin(t * 2.3f) + 32f * bite + 15f * up + 6f * w, dt, 130f, 13f), 0f, Halved ? -4f : 0f);
            for (int s = 0; s < 2; s++) halves[s].localRotation = Quaternion.Euler(0f, (s == 0 ? -1f : 1f) * 0.12f * gape.At, 0f);
            // Down the neck each bone follows the one before it, a little later.
            neck[0].localPosition = headAt + new Vector3(0f, -0.25f, 1f);
            float bx = -0.35f * pitch - 4f, by = -0.45f * yaw;
            for (int i = 0; i < Neck; i++)
            {
                float k = i < 4 ? 1f : 0.25f;
                bx = neckX[i].To(bx * k + 6f * Mathf.Sin(t * 1.2f - i * 0.5f) - (i == 1 || i == 2 ? 8f * up : 0f), dt, 40f, 8f); by = neckY[i].To(by * k + 5f * Mathf.Sin(t * 0.9f - i * 0.6f), dt, 40f, 8f);
                neck[i].localRotation = Quaternion.Euler(-bx * 0.6f, by * 0.6f, 0f);
            }
            for (int s = 0; s < 2; s++)
            {
                // Resting, it stands on its knuckles; reaching, the shoulder goes first, the elbow after it and the fingers last.
                float e = s == 0 ? -1f : 1f, idle = Mathf.Sin(t * 1.25f * slow + s * 1.9f);
                float a = raise[s].To(Mathf.Lerp(-6f + 5f * idle, 40f, w) - 9f * hurt, dt, 46f, 8f), b = bend[s].To(Mathf.Lerp(-16f + 8f * Mathf.Sin(t * 1.25f * slow + s * 1.9f - 0.6f), 74f, w), dt, 34f, 6.5f), c = wrist[s].To(Mathf.Lerp(-12f - 9f * Mathf.Sin(t * 1.25f * slow + s * 1.9f - 1.2f), 30f, w), dt, 30f, 6f);
                upper[s].localRotation = Quaternion.Euler(0f, e * Mathf.Lerp(26f, -6f, w), e * a);
                fore[s].localRotation = Quaternion.Euler(Mathf.Lerp(18f, -12f, w), 0f, e * b);
                paws[s].T.localRotation = Quaternion.Euler(c, 0f, e * 0.3f * b);
                paws[s].Curl(Mathf.Lerp(0.42f + 0.1f * idle, 0.02f, w), t + s);
            }
            Core.T.localPosition = new Vector3(0f, 0.1f, 0.6f);
            Core.T.localRotation = Quaternion.Euler(t * 60f, t * 47f, 0f);
            Core.T.localScale = Vector3.one * (CoreOpen ? 1.15f + 0.08f * Mathf.Sin(t * 14f) + 0.1f * hurt : 0.75f);
            for (int i = 0; i < Motes; i++)
            {
                Vector3 now = Path(i, t), next = Path(i, t + 0.05f);
                motes[i].localPosition = now;
                motes[i].localRotation = Quaternion.LookRotation(now - next);
            }
        }

        /// <summary>Each scavenger's own way through the bones: some wound round a limb like sinew, some down the back, most round the skull.</summary>
        Vector3 Path(int i, float t)
        {
            float a = i * 2.39996f + t * (1.1f + 0.9f * Forms.Hash(i, 1)) * (i % 2 == 0 ? 1f : -1f), h = Forms.Hash(i, 2) * 2f - 1f;
            if (i % 5 < 2)
            {
                int s = i % 5;
                float u = Mathf.Repeat(Forms.Hash(i, 4) + t * 0.13f, 1f) * 2f, q = 0.75f + 0.25f * Mathf.Sin(t * 3f + i);
                Transform bone = u < 1f ? upper[s] : fore[s];
                Vector3 along = u < 1f ? new Vector3((s == 0 ? -1f : 1f) * 4.4f * u, 0f, 0f) + new Vector3(0f, Mathf.Cos(a * 2f), Mathf.Sin(a * 2f)) * q : new Vector3(0f, -4.4f * (u - 1f), 0f) + new Vector3(Mathf.Cos(a * 2f), 0f, Mathf.Sin(a * 2f)) * q;
                return Hull.InverseTransformPoint(bone.TransformPoint(along));
            }
            if (i % 5 == 2) { Transform v = neck[i / 5 % Neck]; return Hull.InverseTransformPoint(v.TransformPoint(new Vector3(Mathf.Cos(a) * 1.3f, Mathf.Sin(a) * 1.3f, h))); }
            float r = Mathf.Sqrt(1f - 0.8f * h * h), g = 3.2f + 1.4f * Forms.Hash(i, 3) + 0.5f * Mathf.Sin(t * 2.1f + i);
            return new Vector3(Mathf.Cos(a) * g * r * 1.1f, 0.6f + h * 3.1f, 0.8f + Mathf.Sin(a) * g * r * 1.1f);
        }

        /// <summary>The swarm lets go. The head drops first, then the limbs give at each joint; the bones, with nothing holding them,
        /// drift apart, and all through them the small lights go out, one after another from the outside in.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            AudioHub.I.Play(Sfx.Boom, 0.8f, 0.4f);
            Juice.I.Shake(0.4f);
            Core.T.gameObject.SetActive(false);
            var order = new List<int>();
            for (int i = 0; i < Motes; i++) order.Add(i);
            order.Sort((x, y) => motes[y].localPosition.sqrMagnitude.CompareTo(motes[x].localPosition.sqrMagnitude));
            Quaternion head = skull.localRotation;
            Quaternion[] arm = { upper[0].localRotation, upper[1].localRotation }, low = { fore[0].localRotation, fore[1].localRotation };
            Vector3 was = skull.localPosition;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float k = Tunnel.EaseInOut(t / 0.9f);
                skull.localRotation = Quaternion.Slerp(head, Quaternion.Euler(34f, 0f, 14f), k);
                skull.localPosition = was + new Vector3(0f, -1.6f * k * k, 0f);
                jaw.localRotation = Quaternion.Euler(-9f - 30f * k, 0f, 0f);
                for (int s = 0; s < 2; s++)
                {
                    float e = s == 0 ? -1f : 1f;
                    upper[s].localRotation = Quaternion.Slerp(arm[s], Quaternion.Euler(0f, e * 20f, -e * 34f), k);
                    fore[s].localRotation = Quaternion.Slerp(low[s], Quaternion.Euler(0f, 0f, e * 24f), Tunnel.EaseInOut((t - 0.15f) / 0.75f));
                    paws[s].Curl(0.42f * (1f - k), 0f, 0f);
                }
                yield return null;
            }
            foreach (MeshRenderer e in eyes) e.enabled = false;
            var bones = new List<Transform> { skull, jaw, upper[0], upper[1], fore[0], fore[1], paws[0].T, paws[1].T };
            bones.AddRange(neck);
            var away = new List<Vector3>(); var spin = new List<Vector3>();
            foreach (Transform b in bones)
            {
                b.SetParent(Hull, true);
                Vector3 p = b.localPosition;
                away.Add(new Vector3(p.x * 0.32f + Random.Range(-0.7f, 0.7f), p.y * 0.2f - 0.7f - 0.6f * Random.value, p.z > 3.5f ? 1.5f : -1.3f));
                spin.Add(new Vector3(Random.Range(-18f, 18f), Random.Range(-16f, 16f), Random.Range(-20f, 20f)));
            }
            Material dead = Look.Lit(new Color(0.12f, 0.15f, 0.16f));
            int gone = 0;
            float tick = 0f;
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime, slow = Mathf.Clamp01(t / 0.8f), sink = Mathf.Clamp01((t - 3f) / 3f);
                CurrentZ += 130f * sink * sink * dt;        // and at the end the dark takes them
                for (int i = 0; i < bones.Count; i++) { bones[i].localPosition += away[i] * (slow * dt); bones[i].Rotate(spin[i] * (slow * dt), Space.Self); }
                for (int i = 0; i < Motes; i++) motes[i].localPosition += (motes[i].localPosition.normalized * 0.9f + new Vector3(Mathf.Sin(i * 3.1f + t), Mathf.Cos(i * 1.7f + t), 0f) * 0.7f) * dt;
                int due = Mathf.Min(Motes, Mathf.FloorToInt(Motes * Mathf.Pow(Mathf.Clamp01((t - 0.4f) / 3.6f), 1.2f)));
                while (gone < due) motes[order[gone++]].GetComponent<MeshRenderer>().sharedMaterial = dead;
                tick -= dt;
                if (tick <= 0f && t > 0.4f && gone < Motes) { tick = 0.16f; AudioHub.I.Play(Sfx.Flick, 0.35f, Mathf.Lerp(1.5f, 0.6f, t / 4f)); }
                yield return null;
            }
            HideAll();      // nothing is left near enough to break
        }
    }

    /// <summary>The Carrion's claws on the ring: down together on the far side from you, then round it both ways to meet at the
    /// place where you were. A roll out through the middle, before they shut, lands you where they have already been.</summary>
    public sealed class ClawMeet : Standing
    {
        const float Half = 0.36f, Shut = 0.45f, Reach = Mathf.PI - Half * 0.7f;
        readonly Transform[] claws = new Transform[2], limbs = new Transform[2];
        readonly Carrion.Paw[] paws = new Carrion.Paw[2];
        float at, rate, spark;
        bool met;

        public static ClawMeet Create(Transform parent, float angle, float rate)
        {
            ClawMeet c = New<ClawMeet>(parent, "Claws", 1f, Reach / rate + Shut, true);
            c.at = angle; c.rate = rate;
            for (int s = 0; s < 2; s++)
            {
                float e = s == 0 ? -1f : 1f;
                Transform t = c.claws[s] = Smith.Node(c.transform, "Claw");
                // Built at angle 0, in from outside along -x, its palm turned the way it travels; the limb trails back from the wrist.
                Transform l = c.limbs[s] = Smith.Node(t, "Limb", new Vector3(13.4f, 0f, 0f));
                Act01A.Weld(l, "meet-limb-" + s, Carrion.Plain(Carrion.Bone * 1.05f, 2.2f), m => m.Shank(new Vector3(9.5f, -e * 1.4f, 5f), Vector3.zero, new Vector3(0.6f, -e * 1.1f, 0.4f), 0.95f).Shank(new Vector3(9.5f, -e * 3f, 5.6f), new Vector3(0.2f, -e * 1.1f, 0.3f), new Vector3(0.4f, -e * 1.4f, 0.6f), 0.55f).Shank(new Vector3(24f, -e * 7f, 17f), new Vector3(9.6f, -e * 2f, 5.2f), new Vector3(0f, -e * 1f, 1f), 1.4f));
                c.paws[s] = new Carrion.Paw(l, Vector3.zero, e, 1.75f, Carrion.Bone * 1.12f);
                c.paws[s].T.localRotation = Quaternion.LookRotation(new Vector3(0f, -e, 0f), new Vector3(1f, 0f, 0f));
                Act01A.Weld(l, "meet-swarm-" + s, Look.Glow(Carrion.Swarm, 1.2f), m => { for (int i = 0; i < 30; i++) { float u = i / 29f, a = i * 1.9f; m.Limb(new[] { new Vector3(9f * u - 2f, -e * (1.4f * u) + Mathf.Cos(a) * 1.1f, 5f * u + Mathf.Sin(a) * 1.1f), new Vector3(9f * u - 1.6f, -e * (1.4f * u) + Mathf.Cos(a + 0.5f) * 1.15f, 5f * u + Mathf.Sin(a + 0.5f) * 1.15f) }, new[] { 0.12f, 0f }, 5, 1); } });
            }
            c.Draw(0f);
            return c;
        }

        float Slid(float when) => Mathf.Clamp((when - WarnTime) * rate, 0f, Reach);

        protected override bool Covers(Vector2 p, float hull, float when)
        {
            float d = p.magnitude;
            if (d < 0.76f - hull) return false;
            float a = Mathf.Atan2(p.y, p.x), s = Slid(when), edge = hull / Mathf.Max(0.1f, d);
            return Mathf.Abs(Tunnel.Delta(a, at + Mathf.PI + s)) < Half * 0.6f + edge || Mathf.Abs(Tunnel.Delta(a, at + Mathf.PI - s)) < Half * 0.6f + edge;
        }

        protected override void Draw(float dt)
        {
            float s = Slid(Age), come = Tunnel.EaseOut(Warned01), gone = Left01, near = Mathf.InverseLerp(Reach - 1.1f, Reach, s);
            for (int i = 0; i < 2; i++)
            {
                // Open as it comes round; it closes over the last of the way, and shuts as the two meet.
                float e = i == 0 ? -1f : 1f, a = at + Mathf.PI + e * s, drag = s > 0f && s < Reach ? 9f : 0f;
                claws[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg);
                claws[i].localPosition = Yard.At(a, 15f * (1f - come) + 17f * gone * gone, 9f * (1f - come));
                limbs[i].localRotation = Quaternion.Slerp(limbs[i].localRotation, Forge.Turn(-e * drag + 4f * Mathf.Sin(Age * 9f + i)), 1f - Mathf.Exp(-dt * 8f));
                paws[i].Curl(Mathf.Lerp(0.12f, 0.62f, near), Age * 2f, 1f - near);
            }
            spark -= dt;
            if (Live && spark <= 0f) { spark = 0.05f; for (int e = -1; e <= 1; e += 2) Effects.I.Sparks(Tunnel.Ring(at + Mathf.PI + e * s), new Color(0.85f, 0.8f, 0.65f), 1); }
            if (met || s < Reach) return;
            met = true;
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.8f);
            Juice.I.Shake(0.45f);
            Effects.I.Debris(Tunnel.Ring(at), new Color(0.7f, 0.65f, 0.52f), 9, 1.1f);
        }

        protected override void OnStrike() => AudioHub.I.Play(Sfx.Roll, 0.9f, 0.55f);
        protected override void OnDestroy() { }     // all of it is shared
    }

    // ================================================================ 26

    /// <summary>
    /// THE CORMORANT, REARMED. The same hooked prow and offset bridge as at Wreckers' Gap, but the hold, the doors and half the
    /// plating are gone: an open frame, six braking vanes on its stern, a cutting arm at the bow and one white searchlight. It folds
    /// the vanes and dives on your slice; close beside its hull is a grapple. Past you, it has to spread them to stop, and they
    /// stand open round the engine with its back to you.
    /// </summary>
    public sealed class CormorantRearmed : KitBoss
    {
        static readonly Color Gun = new Color(0.22f, 0.235f, 0.26f), Rust = new Color(0.25f, 0.14f, 0.1f), Navy = new Color(0.115f, 0.145f, 0.19f), Bone = new Color(0.33f, 0.315f, 0.28f), Dark = new Color(0.13f, 0.13f, 0.155f), Amber = new Color(1f, 0.55f, 0.16f), Drive = new Color(0.35f, 0.7f, 1f), Torch = new Color(0.42f, 0.56f, 0.68f), Lost = new Color(0.15f, 1f, 0.85f);
        const float Quarter = 27f, Size = 1.5f, Dive = 0.95f, Line = 1f, Chosen = 0.3f, Reach = 0.62f;
        static readonly Vector3 Engine = new Vector3(0f, -0.02f, 0.98f);
        readonly Transform[] vanes = new Transform[6], tips = new Transform[6], props = new Transform[6], pistons = new Transform[6], petals = new Transform[8], tines = new Transform[6], turrets = new Transform[2];
        readonly Heft[] fold = new Heft[6], fan = new Heft[6], recoil = new Heft[2];
        Transform ship, shoulder, elbow, wrist, yoke, lamp, survey, dish, backlight;
        MeshRenderer beam, flare;
        Timed open;
        Heft arm, fore, hand, roll, pitch, sway;
        float wantSpread = 0.45f, yaw, wantYaw = Quarter, wantBank, smoke, cutting, grip = 0.4f, side = 1f;
        int health = -1;

        protected override float Grade => 0.5f;
        protected override float Uptime => 0.25f;
        protected override bool HullTurns => false;

        static Material Plated(Color c, float tile = 1.8f) => Skins.Of(Surface.Plate, c, tile * 4f, 0.06f);

        static Vector3[] Frame(float x, float z, float half, float deck, float keel, float cut = 0.3f)
        {
            float c = half * cut, v = (deck - keel) * cut * 0.8f;
            return new[] { new Vector3(x + half, keel + v, z), new Vector3(x + half, deck - v, z), new Vector3(x + half - c, deck, z), new Vector3(x - half + c, deck, z), new Vector3(x - half, deck - v, z), new Vector3(x - half, keel + v, z), new Vector3(x - half + c, keel, z), new Vector3(x + half - c, keel, z) };
        }

        protected override void Build()
        {
            Body.Radius = R * 0.72f;
            ship = Smith.Node(Hull, "Cormorant");
            ship.localScale = Vector3.one * (R * Size);
            backlight = Around.Backlight(Hull, new Color(0.24f, 0.5f, 0.54f), 0.42f, R * 4.4f);
            Sculpt gun = new Sculpt(), navy = new Sculpt(), rust = new Sculpt(), bone = new Sculpt(), dark = new Sculpt(), lit = new Sculpt();
            Prow(gun, navy, rust, bone, dark, lit);
            Works(gun, navy, rust, bone, dark, lit);
            Bridge(navy, rust, dark, lit);
            Forms.Put(ship, "Grey Plate", gun, Plated(Gun));
            Forms.Put(ship, "Navy Plate", navy, Plated(Navy));
            Forms.Put(ship, "Rusted Plate", rust, Plated(Rust, 1.3f));
            Forms.Put(ship, "Bone Plate", bone, Plated(Bone * 0.85f, 1.5f));
            Forms.Put(ship, "Frame", dark, Plated(Dark, 1f));
            Forms.Put(ship, "Lights", lit, Look.Glow(Amber, 1.2f));
            // Two small ships' drive sections, bolted on for the speed: real hulls where the fleet is here.
            for (int e = -1; e <= 1; e += 2)
            {
                Transform pod = Smith.Node(ship, "Bolted Drive", new Vector3(e * 0.4f, -0.3f, 0.42f));
                pod.localRotation = Quaternion.Euler(0f, 180f, e * 24f);
                if (Fleet.Make(pod, "StriderOx", 3, Livery.Grey, 0.72f, 0.9f) == null)
                    Forms.Put(pod, "Drive", new Sculpt().Lathe(new[] { new Vector2(0f, -0.34f), new Vector2(0.07f, -0.3f), new Vector2(0.11f, -0.1f), new Vector2(0.115f, 0.14f), new Vector2(0.085f, 0.2f), new Vector2(0.1f, 0.34f), new Vector2(0.06f, 0.3f), new Vector2(0f, 0.22f) }, 16, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)), Plated(Gun * 1.1f, 1f));
            }
            flare = MeshKit.Child(ship, "Drive Flare", Look.HaloCard, Look.Halo(Drive, 0.55f), Engine + new Vector3(0f, 0f, 0.12f), new Vector3(0f, 180f, 0f), 1.1f).GetComponent<MeshRenderer>();
            for (int i = 0; i < 6; i++) Vane(i);
            CuttingArm();
            for (int s = 0; s < 2; s++)
            {
                // Twin turrets under the chin, each in its own ring.
                turrets[s] = Smith.Node(ship, "Chin Gun", new Vector3((s == 0 ? -1f : 1f) * 0.19f, -0.06f, -0.52f));
                var g = new Sculpt().Lump(Vector3.zero, new Vector3(0.075f, 0.07f, 0.085f), Quaternion.identity, 0.02f, 10, 7);
                for (int k = -1; k <= 1; k += 2) g.Lathe(new[] { new Vector2(0.022f, 0.04f), new Vector2(0.024f, 0.16f), new Vector2(0.014f, 0.17f), new Vector2(0.014f, 0.36f), new Vector2(0.022f, 0.365f), new Vector2(0.022f, 0.42f), new Vector2(0.01f, 0.42f) }, 9, new Vector3(k * 0.03f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f));
                Forms.Put(turrets[s], "Guns", g, Plated(Dark * 1.5f, 0.6f));
            }

            // The searchlight in its yoke on the bridge side, and what it throws.
            yoke = Smith.Node(ship, "Yoke", new Vector3(0.45f, 0.3f, -0.2f));
            Forms.Put(yoke, "Fork", new Sculpt().Beam(new Vector3(-0.12f, -0.12f, 0.04f), new Vector3(-0.12f, 0.02f, 0f), 0.025f).Beam(new Vector3(0.12f, -0.12f, 0.04f), new Vector3(0.12f, 0.02f, 0f), 0.025f).Beam(new Vector3(-0.12f, -0.12f, 0.04f), new Vector3(0.12f, -0.12f, 0.04f), 0.03f).Rod(new Vector3(0f, -0.12f, 0.04f), new Vector3(-0.06f, -0.22f, 0.1f), 0.03f), Plated(Dark * 1.3f, 0.6f));
            lamp = Smith.Node(yoke, "Searchlight");
            var can = new Sculpt().Lathe(new[] { new Vector2(0f, 0.12f), new Vector2(0.06f, 0.11f), new Vector2(0.09f, 0.07f), new Vector2(0.095f, 0f), new Vector2(0.115f, -0.02f), new Vector2(0.115f, -0.11f), new Vector2(0.1f, -0.11f), new Vector2(0.085f, -0.03f), new Vector2(0f, -0.03f) }, 20, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            for (int k = 0; k < 8; k++) can.Box(Yard.At(k * Mathf.PI / 4f, 0.1f, 0.05f), new Vector3(0.012f, 0.012f, 0.09f), Forge.Turn(k * 45f));
            Forms.Put(lamp, "Can", can, Plated(Gun * 1.2f, 0.7f));
            Forms.Put(lamp, "Lens", new Sculpt().Lathe(new[] { new Vector2(0f, -0.075f), new Vector2(0.05f, -0.07f), new Vector2(0.085f, -0.055f) }, 20, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)), Look.Glow(new Color(0.95f, 0.98f, 1f), 1.7f));
            MeshKit.Child(lamp, "Lens Glare", Look.HaloCard, Look.Halo(new Color(0.85f, 0.93f, 1f), 0.5f), new Vector3(0f, 0f, -0.14f), Vector3.zero, 0.62f);
            beam = MeshKit.Child(transform, "Beam", Look.HaloCard, Look.Halo(new Color(0.75f, 0.88f, 1f), 0.16f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();

            Transform hot = NewNode("Engine");
            const float W = 6.6f * Size;
            Lamp(hot, MeshKit.Arc(W * 0.125f, W * 0.165f, 0f, Tunnel.TwoPi, 28, W * 0.05f), Vector3.zero);
            Lamp(hot, MeshKit.Arc(W * 0.06f, W * 0.09f, 0f, Tunnel.TwoPi, 20, W * 0.05f), new Vector3(0f, 0f, W * 0.02f));
            Lamp(hot, MeshKit.Prism(16, W * 0.035f, W * 0.07f), Vector3.zero);
            for (int k = 0; k < 12; k++) { Transform b = Lamp(hot, MeshKit.Box(new Vector3(W * 0.05f, W * 0.008f, W * 0.03f)), Yard.At(k * Mathf.PI / 6f, W * 0.107f)); b.localRotation = Quaternion.Euler(24f, 0f, k * 30f); }
            Core = new Part { Name = "Engine", T = hot, Hp = 100, Max = 100, Color = new Color(1f, 0.5f, 0.12f), Size = 2.2f };
            Guard(open = new Timed(4f), Core);
        }

        static void Prow(Sculpt gun, Sculpt navy, Sculpt rust, Sculpt bone, Sculpt dark, Sculpt lit)
        {
            // The prow and its hook are what they were, but you can see how it is put together now.
            Forms.Loft(gun, new[] { Frame(0f, 0.08f, 0.38f, 0.46f, 0.02f), Frame(0f, -0.2f, 0.355f, 0.455f, 0.02f), Frame(0f, -0.5f, 0.3f, 0.43f, 0.04f), Frame(0f, -0.74f, 0.235f, 0.38f, 0.055f), Frame(0f, -0.95f, 0.17f, 0.32f, 0.05f), Frame(0f, -1.12f, 0.115f, 0.24f, 0.02f), Frame(0f, -1.25f, 0.07f, 0.17f, -0.03f), Frame(0f, -1.36f, 0.02f, 0f, -0.12f) });
            bone.Limb(new[] { new Vector3(0f, 0.5f, 0.05f), new Vector3(0f, 0.47f, -0.5f), new Vector3(0f, 0.36f, -0.95f), new Vector3(0f, 0.13f, -1.32f), new Vector3(0f, -0.24f, -1.4f) }, new[] { 0.05f, 0.05f, 0.045f, 0.045f, 0f }, 8, 5);
            for (int i = 0; i < 4; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = -0.14f - i * 0.27f, w = 0.36f - 0.072f * i, y = 0.475f - 0.014f * i - 0.022f * i * i;
                    if (i == 1 && s > 0) { for (int k = 0; k < 4; k++) dark.Beam(new Vector3(0.04f + 0.075f * k, 0.465f - 0.02f * k, z - 0.13f), new Vector3(0.04f + 0.075f * k, 0.465f - 0.02f * k, z + 0.13f), 0.014f); continue; }     // a course of plate is missing
                    (i == 1 ? rust : i == 3 ? bone : navy).Box(new Vector3(s * w * 0.5f, y, z), new Vector3(w * 0.96f, 0.035f, 0.31f), Quaternion.Euler(-7f - 3f * i, 0f, -s * 15f));
                    dark.Rivets(new Vector3(s * w * 0.12f, y + 0.045f, z - 0.12f), new Vector3(s * w * 0.88f, y - 0.03f, z - 0.12f), 5, 0.014f);
                    (i == 2 ? rust : navy).Box(new Vector3(s * w * 0.97f, y - 0.17f, z + 0.02f), new Vector3(0.036f, 0.24f, 0.28f), Quaternion.Euler(0f, s * 15f, s * 9f));
                }
            for (int k = 0; k < 6; k++) lit.Box(new Vector3(-0.375f + 0.034f * k, 0.3f - 0.02f * k, -0.24f - 0.12f * k), new Vector3(0.014f, 0.022f, 0.06f), Quaternion.Euler(4f, -15f, 0f));
            // Conduits under the jaw and a boarding ladder down the cheek.
            for (int k = -1; k <= 1; k++) dark.Limb(new[] { new Vector3(0.05f * k, 0.02f, 0.05f), new Vector3(0.06f * k, -0.03f, -0.4f), new Vector3(0.04f * k, 0.01f, -0.9f), new Vector3(0f, -0.03f, -1.2f) }, new[] { 0.018f, 0.02f, 0.016f, 0.01f }, 7, 4);
        }

        static void Works(Sculpt gun, Sculpt navy, Sculpt rust, Sculpt bone, Sculpt dark, Sculpt lit)
        {
            // Behind the prow, no hull: a keel, seven frames and the stringers, with the works showing through.
            dark.Limb(new[] { new Vector3(0f, -0.38f, -0.24f), new Vector3(0f, -0.42f, 0.2f), new Vector3(0f, -0.3f, 0.86f) }, new[] { 0.05f, 0.06f, 0.045f }, 8, 5).Limb(new[] { new Vector3(0f, 0.38f, 0f), new Vector3(0f, 0.34f, 0.4f), new Vector3(0f, 0.25f, 0.86f) }, new[] { 0.045f, 0.04f, 0.035f }, 8, 4);
            Vector3[] last = null;
            for (int k = 0; k < 7; k++)
            {
                Vector3[] f = Frame(0f, -0.18f + 0.155f * k, 0.48f - 0.027f * k, 0.37f - 0.017f * k, -0.42f + 0.02f * k);
                for (int i = 0; i < 8; i++)
                {
                    if ((k == 2 || k == 3) && i == 1) continue;
                    dark.Beam(f[i], f[(i + 1) % 8], k % 2 == 0 ? 0.042f : 0.026f);
                    if (last != null && (i % 2 == 0 || k == 1)) dark.Beam(last[i], f[i], 0.02f);
                }
                last = f;
            }
            // Three tanks in their cradles, a turbine, and the pipes between them.
            Vector3[] tank = { new Vector3(-0.2f, -0.16f, 0.16f), new Vector3(0.21f, -0.2f, 0.24f), new Vector3(-0.02f, 0.14f, 0.3f) };
            for (int k = 0; k < 3; k++)
            {
                float r = 0.15f - 0.02f * k, l = 0.3f - 0.03f * k;
                gun.Lathe(new[] { new Vector2(0f, -l), new Vector2(r * 0.6f, -l * 0.94f), new Vector2(r, -l * 0.72f), new Vector2(r, l * 0.72f), new Vector2(r * 0.6f, l * 0.94f), new Vector2(0f, l) }, 16, tank[k], Quaternion.Euler(90f, 0f, 0f));
                for (int e = -1; e <= 1; e++) rust.Lathe(new[] { new Vector2(r * 1.01f, -0.016f), new Vector2(r * 1.09f, -0.014f), new Vector2(r * 1.09f, 0.014f), new Vector2(r * 1.01f, 0.016f) }, 16, tank[k] + new Vector3(0f, 0f, e * l * 0.55f), Quaternion.Euler(90f, 0f, 0f));
                rust.Limb(new[] { tank[k] + new Vector3(0f, 0f, -l), tank[k] + new Vector3(0.06f, 0.1f, -l - 0.1f), new Vector3(0.1f - 0.1f * k, 0.12f, -0.1f), new Vector3(0.08f * (k - 1), 0.02f, 0.75f) }, new[] { 0.022f, 0.024f, 0.022f, 0.022f }, 7, 5);
            }
            // The one side it kept plated, in lapping courses, and the other hung with chain and scrap.
            for (int k = 0; k < 3; k++) { navy.Box(new Vector3(-0.5f + 0.012f * k, 0.1f - 0.17f * (k % 2), -0.04f + 0.22f * k), new Vector3(0.032f, 0.3f, 0.26f), Quaternion.Euler(3f * (k - 1), 4f + 3f * k, -3f)); bone.Box(new Vector3(-0.51f + 0.012f * k, -0.2f + 0.05f * k, 0.02f + 0.2f * k), new Vector3(0.03f, 0.2f, 0.2f), Quaternion.Euler(4f * k, 5f, 4f)); }
            bone.Box(new Vector3(0.48f, -0.22f, -0.06f), new Vector3(0.032f, 0.24f, 0.3f), Quaternion.Euler(0f, -5f, 6f));
            for (int k = 0; k < 6; k++) lit.Box(new Vector3(0.44f, -0.36f + 0.02f * k, -0.1f + 0.15f * k), new Vector3(0.02f, 0.016f, 0.03f));
            // The stern frame round the collar: a gantry, a manoeuvring bell high and low, a pair each side, and the stays to the keel.
            foreach (float d in new[] { 90f, 270f, 24f, 156f, 204f, 336f })
            {
                float a = d * Mathf.Deg2Rad, r = d % 180f == 90f ? 0.5f : 0.54f, w = d % 180f == 90f ? 1.25f : 0.8f;
                Vector3 at = Yard.At(a, r, 0.72f);
                rust.Lathe(new[] { new Vector2(0f, -0.1f * w), new Vector2(0.06f * w, -0.09f * w), new Vector2(0.07f * w, 0f), new Vector2(0.045f * w, 0.04f * w), new Vector2(0.06f * w, 0.1f * w), new Vector2(0.092f * w, 0.18f * w), new Vector2(0.08f * w, 0.18f * w), new Vector2(0.04f * w, 0.06f * w), new Vector2(0f, 0.05f * w) }, 14, at, Quaternion.Euler(90f, 0f, 0f));
                dark.Rod(at, Yard.At(a, 0.3f, 0.62f), 0.034f, 8).Limb(new[] { at + new Vector3(0f, 0f, -0.08f), Yard.At(a + 0.12f, r + 0.02f, 0.4f), Yard.At(a, 0.34f, 0.1f) }, new[] { 0.02f, 0.022f, 0.02f }, 6, 5);
            }
            for (int k = 0; k < 8; k++) dark.Beam(Yard.At((k + 0.5f) * Mathf.PI / 4f, 0.5f, 0.6f), Yard.At((k + 1.5f) * Mathf.PI / 4f, 0.5f, 0.6f), 0.034f).Beam(Yard.At((k + 0.5f) * Mathf.PI / 4f, 0.5f, 0.6f), Yard.At((k + 0.5f) * Mathf.PI / 4f, 0.33f, 0.8f), 0.024f);
            // The collar the vanes stand on.
            gun.Lathe(new[] { new Vector2(0.25f, 0f), new Vector2(0.345f, 0.03f), new Vector2(0.36f, 0.08f), new Vector2(0.34f, 0.1f), new Vector2(0.38f, 0.13f), new Vector2(0.38f, 0.2f), new Vector2(0.3f, 0.25f), new Vector2(0.22f, 0.24f), new Vector2(0.18f, 0.12f), new Vector2(0.17f, 0.02f) }, 24, new Vector3(0f, -0.02f, 0.74f), Quaternion.Euler(90f, 0f, 0f));
            for (int k = 0; k < 12; k++) dark.Box(new Vector3(0f, -0.02f, 0.83f) + Yard.At(k * Mathf.PI / 6f + 0.26f, 0.385f), new Vector3(0.05f, 0.05f, 0.09f), Forge.Turn(k * 30f + 15f));
        }

        void Bridge(Sculpt navy, Sculpt rust, Sculpt dark, Sculpt lit)
        {
            // Tall and narrow and to one side, as before; its aerials are new.
            Forms.Loft(navy, new[] { Frame(0.2f, 0.44f, 0.11f, 0.66f, 0.3f), Frame(0.2f, 0.36f, 0.135f, 0.72f, 0.3f), Frame(0.2f, 0.1f, 0.14f, 0.8f, 0.3f), Frame(0.2f, 0.02f, 0.135f, 0.79f, 0.34f), Frame(0.2f, -0.03f, 0.11f, 0.74f, 0.4f) });
            rust.Box(new Vector3(0.2f, 0.84f, 0.14f), new Vector3(0.36f, 0.05f, 0.24f), Quaternion.Euler(6f, 0f, 0f)).Box(new Vector3(0.355f, 0.6f, 0.16f), new Vector3(0.03f, 0.3f, 0.26f));
            for (int k = 0; k < 5; k++) lit.Box(new Vector3(0.11f + 0.045f * k, 0.685f, -0.032f), new Vector3(0.04f, 0.018f, 0.03f));
            dark.Handrail(new Vector3(0.05f, 0.45f, -0.06f), new Vector3(0.36f, 0.45f, -0.06f), Vector3.up * 0.05f, 6);
            dark.Limb(new[] { new Vector3(0.28f, 0.84f, 0.2f), new Vector3(0.31f, 1.02f, 0.26f), new Vector3(0.37f, 1.24f, 0.36f) }, new[] { 0.016f, 0.012f, 0.004f }, 6, 3).Limb(new[] { new Vector3(0.12f, 0.84f, 0.2f), new Vector3(0.09f, 1.1f, 0.3f) }, new[] { 0.012f, 0.004f }, 6, 3);
            for (int k = 0; k < 3; k++) dark.Beam(new Vector3(0.24f, 0.93f + 0.07f * k, 0.24f + 0.03f * k), new Vector3(0.4f - 0.02f * k, 0.93f + 0.07f * k, 0.25f + 0.03f * k), 0.01f);
            dish = Smith.Node(ship, "Dish", new Vector3(0.11f, 0.94f, 0.12f));
            Forms.Put(dish, "Bowl", new Sculpt().Lathe(new[] { new Vector2(0f, 0.03f), new Vector2(0.05f, 0.022f), new Vector2(0.085f, -0.01f), new Vector2(0.08f, -0.012f), new Vector2(0.045f, 0.012f), new Vector2(0f, 0.018f) }, 16, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Rod(Vector3.zero, new Vector3(0f, 0f, -0.07f), 0.006f, 5).Rod(new Vector3(0f, 0f, 0.03f), new Vector3(0f, -0.1f, 0.05f), 0.014f, 6), Plated(Bone, 0.5f));
        }

        // Four long vanes in a cross, high and low, and a short one each side between them.
        static readonly float[] Stands = { 48f, 132f, 180f, 228f, 312f, 0f }, Long = { 0.6f, 0.6f, 0.34f, 0.52f, 0.52f, 0.34f };

        /// <summary>One braking vane: a root blade on a hinge round the collar, a second blade on the end of it, and the ram that
        /// drives them. Built lying straight astern along +z with its outer face +y.</summary>
        void Vane(int i)
        {
            float a = Stands[i] * Mathf.Deg2Rad, len = Long[i], broad = i % 3 == 2 ? 0.62f : 1f;
            Color paint = i == 1 ? Rust : i % 3 == 2 ? Gun * 0.85f : Navy * 1.35f;
            Transform root = Smith.Node(ship, "Vane Root", new Vector3(Mathf.Cos(a) * 0.37f, Mathf.Sin(a) * 0.37f - 0.02f, 0.88f));
            root.localRotation = Forge.Turn(a * Mathf.Rad2Deg - 90f);
            vanes[i] = Smith.Node(root, "Vane");
            tips[i] = Smith.Node(vanes[i], "Vane Tip", new Vector3(0f, 0.01f, len));
            Vector3[] Rib(float w, float z, float lift, float thick) { w *= broad; return new[] { new Vector3(-w, lift - thick, z), new Vector3(0f, lift - thick * 1.5f, z), new Vector3(w, lift - thick, z), new Vector3(w, lift + thick, z), new Vector3(0f, lift + thick * 1.7f, z), new Vector3(-w, lift + thick, z) }; }
            // Square-ended and wider the farther out: a slab to stand against the wind, slotted so that it doesn't tear off.
            Sculpt blade = new Sculpt(), tip = new Sculpt(), edge = new Sculpt();
            Forms.Loft(blade, new[] { Rib(0.07f, 0.02f, 0f, 0.014f), Rib(0.1f, len * 0.16f, 0.01f, 0.02f), Rib(0.165f, len * 0.3f, 0.016f, 0.02f), Rib(0.19f, len * 0.98f, 0.01f, 0.016f) });
            for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 3; k++) blade.Box(new Vector3(e * 0.09f * broad, 0.05f, len * (0.4f + 0.2f * k)), new Vector3(0.15f * broad, 0.014f, len * 0.17f), Quaternion.Euler(-5f, 0f, 0f));
            Forms.Put(vanes[i], "Blade", blade, Plated(paint, 1.2f));
            for (int e = -1; e <= 1; e++) Forms.Loft(tip, new[] { Shift(Rib(0.06f, 0.03f, 0f, 0.014f), e), Shift(Rib(0.064f, len * 0.5f, 0.002f, 0.014f), e), Shift(Rib(0.066f, len * (e == 0 ? 0.92f : 0.8f), -0.012f, 0.01f), e) });
            Vector3[] Shift(Vector3[] rib, int e) { for (int k = 0; k < rib.Length; k++) rib[k].x += e * (0.135f + 0.02f * rib[k].z / len) * broad; return rib; }
            for (int e = -1; e <= 1; e++) for (int k = 0; k < 2; k++) tip.Box(new Vector3(e * 0.14f * broad, 0.028f, len * (0.22f + 0.28f * k)), new Vector3(0.1f * broad, 0.012f, len * 0.22f), Quaternion.Euler(-5f, 0f, 0f));
            Forms.Put(tips[i], "Blade", tip, Plated(paint * 0.85f, 1.1f));
            for (int e = -1; e <= 1; e++) edge.Box(new Vector3(e * 0.153f * broad, -0.008f, len * (e == 0 ? 0.89f : 0.77f)), new Vector3(0.125f * broad, 0.032f, len * 0.05f));
            Forms.Put(tips[i], "Marks", edge, Skins.Of(Surface.Hazard, new Color(0.4f, 0.31f, 0.1f), 0.5f, 0.08f));
            var spar = new Sculpt().Limb(new[] { new Vector3(0f, -0.03f, 0f), new Vector3(0f, -0.045f, len * 0.5f), new Vector3(0f, -0.02f, len) }, new[] { 0.03f, 0.028f, 0.024f }, 7, 4).Rod(new Vector3(-0.1f, 0f, 0f), new Vector3(0.1f, 0f, 0f), 0.034f, 10).Rod(new Vector3(-0.19f * broad, 0.01f, len), new Vector3(0.19f * broad, 0.01f, len), 0.024f, 10);
            // Its inner face: two hinged stays, the drum the ram pulls on, and a rim to stiffen it.
            for (int e = -1; e <= 1; e += 2) spar.Limb(new[] { new Vector3(e * 0.05f * broad, -0.03f, len * 0.12f), new Vector3(e * 0.12f * broad, -0.05f, len * 0.5f), new Vector3(e * 0.16f * broad, -0.02f, len * 0.94f) }, new[] { 0.014f, 0.016f, 0.012f }, 6, 4).Beam(new Vector3(e * 0.186f * broad, -0.01f, len * 0.32f), new Vector3(e * 0.186f * broad, -0.01f, len * 0.97f), 0.02f);
            spar.Lathe(new[] { new Vector2(0f, 0.035f), new Vector2(0.05f, 0.03f), new Vector2(0.06f, 0f), new Vector2(0.05f, -0.03f), new Vector2(0f, -0.035f) }, 14, new Vector3(0f, -0.045f, len * 0.42f), Quaternion.identity);
            Forms.Put(vanes[i], "Spar", spar, Plated(Dark, 0.8f));
            var ribs = new Sculpt().Limb(new[] { new Vector3(0f, -0.018f, 0f), new Vector3(0f, -0.03f, len * 0.4f), new Vector3(0f, -0.03f, len * 0.9f) }, new[] { 0.022f, 0.018f, 0.005f }, 7, 4);
            { float z = len * 0.12f; ribs.Beam(new Vector3(-0.19f * broad, -0.014f, z), new Vector3(0.19f * broad, -0.014f, z), 0.016f); }
            Forms.Put(tips[i], "Ribs", ribs, Plated(Dark, 0.8f));
            props[i] = Smith.Node(root, "Vane Ram");
            pistons[i] = Smith.Node(root, "Vane Piston");
            Forms.Put(props[i], "Barrel", new Sculpt().Lathe(new[] { new Vector2(0f, -0.02f), new Vector2(0.026f, -0.015f), new Vector2(0.026f, 0.15f), new Vector2(0.032f, 0.155f), new Vector2(0.032f, 0.19f), new Vector2(0.012f, 0.19f) }, 10, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)), Plated(Rust * 1.2f, 0.6f));
            Forms.Put(pistons[i], "Rod", new Sculpt().Rod(Vector3.zero, new Vector3(0f, 0f, 0.26f), 0.012f, 8).Lump(Vector3.zero, Vector3.one * 0.024f, Quaternion.identity, 0f, 7, 5), Look.Lit(new Color(0.55f, 0.57f, 0.6f), 0.1f));
        }

        void CuttingArm()
        {
            // On the left of the bow: a turntable, two booms in lattice, a wrist, and at the end of it three jointed fingers round a torch.
            shoulder = Smith.Node(ship, "Cutting Arm", new Vector3(-0.38f, 0.08f, -0.3f));
            Forms.Put(ship, "Turntable", new Sculpt().Lathe(new[] { new Vector2(0f, -0.09f), new Vector2(0.12f, -0.09f), new Vector2(0.13f, -0.05f), new Vector2(0.1f, -0.03f), new Vector2(0f, -0.03f) }, 18, new Vector3(-0.38f, 0.08f, -0.3f), Quaternion.identity), Plated(Dark * 1.3f, 0.7f));
            Forms.Put(shoulder, "Boom", new Sculpt().Lump(Vector3.zero, Vector3.one * 0.085f, Quaternion.identity, 0.02f, 12, 8).Truss(new Vector2(-0.02f, 0f), new Vector2(-Reach, 0f), 0f, 0.11f, 0.1f, 0.022f, 7), Plated(Rust * 1.2f, 0.9f));
            Forms.Put(shoulder, "Boom Ram", new Sculpt().Rod(new Vector3(-0.05f, -0.1f, 0f), new Vector3(-0.34f, -0.085f, 0f), 0.03f, 10).Rod(new Vector3(-0.34f, -0.085f, 0f), new Vector3(-0.56f, -0.04f, 0f), 0.014f, 8).Limb(new[] { new Vector3(-0.03f, 0.07f, 0.03f), new Vector3(-0.3f, 0.12f, 0.05f), new Vector3(-0.6f, 0.06f, 0.03f) }, new[] { 0.012f, 0.012f, 0.012f }, 6, 5), Plated(Bone * 0.9f, 0.6f));
            elbow = Smith.Node(shoulder, "Elbow", new Vector3(-Reach, 0f, 0f));
            Forms.Put(elbow, "Forearm", new Sculpt().Lump(Vector3.zero, Vector3.one * 0.07f, Quaternion.identity, 0.02f, 12, 8).Lathe(new[] { new Vector2(0f, 0.02f), new Vector2(0.05f, 0.03f), new Vector2(0.055f, 0.16f), new Vector2(0.04f, 0.2f), new Vector2(0.036f, 0.4f), new Vector2(0.05f, 0.42f), new Vector2(0.05f, 0.47f), new Vector2(0f, 0.48f) }, 12, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f)).Limb(new[] { new Vector3(0.04f, 0.05f, 0f), new Vector3(0.06f, 0.09f, -0.2f), new Vector3(0.03f, 0.05f, -0.44f) }, new[] { 0.013f, 0.013f, 0.013f }, 6, 5), Plated(Gun * 1.2f, 0.8f));
            wrist = Smith.Node(elbow, "Wrist", new Vector3(0f, 0f, -0.5f));
            Forms.Put(wrist, "Palm", new Sculpt().Lump(Vector3.zero, Vector3.one * 0.05f, Quaternion.identity, 0f, 10, 7).Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0.03f), new Vector2(0.066f, 0.09f), new Vector2(0.05f, 0.12f), new Vector2(0f, 0.12f) }, 12, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f)), Plated(Dark * 1.5f, 0.6f));
            for (int k = 0; k < 3; k++)
            {
                Transform socket = Smith.Node(wrist, "Finger Socket");
                socket.localRotation = Forge.Turn(120f * k);
                Transform f = tines[k * 2] = Smith.Node(socket, "Finger", new Vector3(0f, 0.055f, -0.1f)), g = tines[k * 2 + 1] = Smith.Node(f, "Finger End", new Vector3(0f, 0f, -0.13f));
                Forms.Put(f, "Bone", new Sculpt().Shank(Vector3.zero, new Vector3(0f, 0f, -0.13f), new Vector3(0f, 0.012f, 0f), 0.022f), Plated(Bone, 0.5f));
                Forms.Put(g, "Hook", new Sculpt().Limb(new[] { Vector3.zero, new Vector3(0f, 0.012f, -0.07f), new Vector3(0f, -0.02f, -0.16f) }, new[] { 0.022f, 0.02f, 0f }, 7, 4), Plated(Bone * 1.2f, 0.5f));
            }
            Forms.Put(wrist, "Torch", new Sculpt().Rod(new Vector3(0f, 0f, -0.1f), new Vector3(0f, 0f, -0.2f), 0.02f, 8).Rod(new Vector3(0f, 0f, -0.2f), new Vector3(0f, 0f, -0.3f), 0.014f, 6, 0f), Look.Glow(Torch, 2f));
            survey = Smith.Node(wrist, "Survey Core", new Vector3(0f, 0f, -0.24f));
            var caged = new Sculpt().Lathe(new[] { new Vector2(0f, -0.1f), new Vector2(0.05f, -0.09f), new Vector2(0.07f, -0.03f), new Vector2(0.07f, 0.03f), new Vector2(0.05f, 0.09f), new Vector2(0f, 0.1f) }, 10, Vector3.zero, Quaternion.identity);
            Forms.Put(survey, "Core", caged, Look.Glow(Lost, 1.6f));
            Forms.Put(survey, "Cage", new Sculpt().Lathe(new[] { new Vector2(0f, 0.09f), new Vector2(0.075f, 0.08f), new Vector2(0.075f, 0.1f), new Vector2(0f, 0.12f) }, 10, Vector3.zero, Quaternion.identity).Lathe(new[] { new Vector2(0f, -0.09f), new Vector2(0.075f, -0.08f), new Vector2(0.075f, -0.1f), new Vector2(0f, -0.12f) }, 10, Vector3.zero, Quaternion.identity).Beam(new Vector3(0.078f, -0.09f, 0f), new Vector3(0.078f, 0.09f, 0f), 0.014f).Beam(new Vector3(-0.078f, -0.09f, 0f), new Vector3(-0.078f, 0.09f, 0f), 0.014f), Plated(Bone, 0.5f));
            MeshKit.Child(survey, "Glow", Look.HaloCard, Look.Halo(Lost, 0.6f), new Vector3(0f, 0f, -0.1f), Vector3.zero, 0.6f);
            survey.gameObject.SetActive(false);
            // The petals of the engine's throat.
            for (int k = 0; k < petals.Length; k++)
            {
                Transform socket = Smith.Node(ship, "Petal Socket", Engine + new Vector3(0f, 0f, -0.06f));
                socket.localRotation = Forge.Turn(k * 45f);
                petals[k] = Smith.Node(socket, "Petal", new Vector3(0f, 0.2f, 0f));
                Forms.Put(petals[k], "Leaf", new Sculpt().Limb(new[] { Vector3.zero, new Vector3(0f, 0.012f, 0.09f), new Vector3(0f, -0.012f, 0.2f) }, new[] { 0.075f, 0.07f, 0.045f }, 8, 3, 0.25f), Plated(Dark * 1.4f, 0.6f));
            }
        }

        Vector3 Muzzle(int s) => turrets[s].TransformPoint(new Vector3(0f, 0f, -0.44f));

        protected override IEnumerator Round()
        {
            // Guns, then the torch drawn round after you.
            for (int i = 0; i < (Halved ? 5 : 4); i++)
            {
                if (PlayerReady) G.Shots.FireEnemy(Muzzle(i % 2), G.Player.Angle, 16f, 1.1f);
                Vfx.I.Wake(Muzzle(i % 2), Amber, 2f);
                recoil[i % 2].Kick(1.6f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
                yield return Wait(0.2f);
            }
            cutting = 1f;
            float way = Random.value < 0.5f ? -1f : 1f;
            yield return Until(Cone(G.Player.Angle - way * 1.1f, 0.16f, way * (Halved ? 2.4f : 2f), 1.5f, Torch, 0.9f));
            cutting = 0f;
            for (int i = Halved ? 2 : 1; i > 0; i--) yield return Swoop(i == 1);
            open.Show(4.2f);
            yield return Fall(Z + 6f, 0.9f);
            yield return Wait(3.4f);
            // It comes about and faces you again.
            wantYaw = Quarter; wantSpread = 0.45f;
            AudioHub.I.Play(Sfx.Roll, 0.6f, 0.7f);
            yield return Fall(Z, 1f);
        }

        IEnumerator Fall(float to, float seconds)
        {
            float from = CurrentZ;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { CurrentZ = Mathf.Lerp(from, to, Tunnel.EaseInOut(t / seconds)); yield return null; }
            CurrentZ = to;
        }

        /// <summary>Vanes in, back off, and down your slice; then over you from astern to where it was, braking hard the last time.</summary>
        IEnumerator Swoop(bool last)
        {
            wantSpread = 0f; wantYaw = 0f;
            Warn();
            AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.5f);
            pitch.Kick(-90f);       // it rears before it goes
            float aim = G.Player.Angle, start = CurrentZ;
            bool sent = false;
            for (float t = 0f; t < Line; t += Time.deltaTime)
            {
                // It lines up on you while it draws back; then it has chosen.
                float k = Tunnel.EaseInOut(t / Line);
                if (!sent) aim = G.Player.Angle;
                if (!sent && t > Line - Chosen) { sent = true; G.AddHazard(DiveLane.Create(G.HazardRoot, aim, Dive, Chosen, Z + 9f)); }
                BodyAngle = aim; BodyOut = 0.75f * k;
                CurrentZ = Mathf.Lerp(start, Z + 9f, k);
                wantBank = Mathf.DeltaAngle(0f, aim * Mathf.Rad2Deg + 90f);
                yield return null;
            }
            AudioHub.I.Play(Sfx.WallPass, 1f, 0.55f);
            float z = CurrentZ;
            for (float t = 0f; CurrentZ > -38f; t += Time.deltaTime)      // its tail is a long way behind its bow
            {
                CurrentZ = z * (1f - t / Dive);
                BodyOut = Mathf.Lerp(0.75f, 1f, t / Dive * 2f);
                yield return null;
            }
            Juice.I.Shake(0.55f);
            Juice.I.Kick(3f);
            // Behind the camera it pulls up, and comes back over your head going away.
            ship.gameObject.SetActive(false);
            yield return Wait(0.1f);
            yaw = wantYaw = 180f; wantBank = 0f; roll = default;
            BodyAngle = Mathf.PI * 0.5f;
            CurrentZ = -17f; BodyOut = 2.1f;
            ship.gameObject.SetActive(true);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.75f);
            const float back = 1.9f;
            for (float t = 0f; t < back; t += Time.deltaTime)
            {
                float k = t / back;
                // High over you until the last of its vanes is past the ring; only then down into the lane, and braking.
                CurrentZ = Mathf.Lerp(-17f, Z + 15f, Tunnel.EaseOut(k * 1.25f));
                BodyOut = Mathf.Lerp(2.1f, 0f, Tunnel.EaseInOut((k - 0.5f) * 2f));
                if (last && k > 0.62f && wantSpread < 1f) { wantSpread = 1f; pitch.Kick(70f); }
                yield return null;
            }
            BodyOut = 0f;
            if (last) { Juice.I.Shake(0.25f); AudioHub.I.Play(Sfx.Boom, 0.7f, 0.6f); yield break; }
            wantYaw = Quarter;
            yield return Wait(0.8f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.5f, 0.6f);

        protected override void OnHalved()
        {
            Tear(4);
            sway.Kick(9f); roll.Kick(260f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.9f);
            Juice.I.Shake(0.6f);
        }

        void Tear(int i)
        {
            if (!vanes[i].gameObject.activeSelf) return;
            Vector3 at = tips[i].position;
            Vfx.I.Fireball(at, 1.9f, Amber);
            Breakup.I.Wreck(vanes[i], at, (at - ship.position).normalized * 5f + Vector3.back * 3f, 1.2f, 1.8f, 0.5f, 14);
            vanes[i].gameObject.SetActive(false);
            pistons[i].gameObject.SetActive(false);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            Fumes(dt);
            float t = FightTime, spread = 0f;
            for (int i = 0; i < 6; i++)
            {
                // Round the collar one after another, the tip blade following its root, and buffeted when they brake.
                float lag = 1f - 0.07f * i, buffet = CoreOpen ? 3f * Mathf.Sin(t * 31f + i * 1.7f) : 1.4f * Mathf.Sin(t * 2.2f - i), hang = Halved && i == 1 ? 16f : 0f;
                float r = fold[i].To(Mathf.Lerp(-7f, 50f, wantSpread) + buffet - hang, dt, 85f * lag, 11f), q = fan[i].To(Mathf.Lerp(2f, 34f, wantSpread) + buffet * 1.6f + hang, dt, 60f * lag, 8f);
                vanes[i].localRotation = Quaternion.Euler(-r, 0f, 0f);
                tips[i].localRotation = Quaternion.Euler(-q, 0f, 0f);
                Transform root = vanes[i].parent;
                Joints.Ram(props[i], pistons[i], root.TransformPoint(new Vector3(0f, 0.09f, -0.14f)), vanes[i].TransformPoint(new Vector3(0f, 0.05f, 0.14f)));
                spread += Mathf.InverseLerp(-7f, 50f, r) / 6f;
            }
            for (int k = 0; k < petals.Length; k++) petals[k].localRotation = Quaternion.Euler(-Mathf.Lerp(-16f, 34f, spread) - 2f * Mathf.Sin(t * 9f + k), 0f, 0f);
            Look.Fade(flare, Drive * (CoreOpen ? 0.1f : 0.3f + 0.55f * (1f - spread)), Color.black, 0.999f);
            dish.localRotation = Quaternion.Euler(-12f, 70f * Mathf.Sin(t * 0.7f), 0f);
            if (State == St.Dying) return;
            CoreOpen = open.Open(Core);
            if (Core.Hp < health) { sway.Kick(1.1f); pitch.Kick(Random.Range(-14f, 14f)); roll.Kick(Random.Range(-22f, 22f)); }
            health = Core.Hp;
            float was = yaw;
            yaw = Mathf.MoveTowards(yaw, wantYaw, dt * 230f);
            if (wantYaw == Quarter && BodyOut < 0.02f) wantBank = 0f;
            // At rest it lies across the lane, and swings slowly from one bow to the other.
            side = Mathf.MoveTowards(side, Mathf.Sin(t * 0.33f) >= 0f ? 1f : -1f, dt * 0.8f);
            float face = yaw <= Quarter ? yaw * Tunnel.EaseInOut(side * 0.5f + 0.5f) * 2f - yaw : yaw;
            // It banks into a turn and is late coming out of it; with a vane gone it won't sit level.
            float bank = roll.To(wantBank + (yaw - was) / Mathf.Max(dt, 0.001f) * 0.12f + (Halved ? 7f * Mathf.Sin(t * 2.3f) : 0f), dt, 60f, 10f), bob = Mathf.Sin(t * 1.3f);
            ship.localPosition = new Vector3(0.24f * Mathf.Sin(t * 0.7f), 0.22f * bob, 0.4f * sway.To(0f, dt, 60f, 7f));
            ship.localRotation = Quaternion.Euler(0f, 0f, bank) * Quaternion.Euler(pitch.To(2.4f * bob + (yaw <= Quarter ? 0.4f * yaw : 0f), dt, 40f, 7f), face, 2f * Mathf.Sin(t * 0.8f));
            Work(dt, t);
            Core.T.position = ship.TransformPoint(Engine);
            Core.T.rotation = ship.rotation * Quaternion.Euler(0f, 0f, t * (CoreOpen ? 500f : 120f));
            for (int s = 0; s < 2; s++)
            {
                Quaternion aim = yaw < 90f ? Quaternion.LookRotation(turrets[s].position - G.Player.Position) : ship.rotation;
                turrets[s].rotation = Quaternion.Slerp(turrets[s].rotation, aim, 1f - Mathf.Exp(-dt * 7f));
                turrets[s].localPosition = new Vector3((s == 0 ? -1f : 1f) * 0.19f, -0.06f, -0.52f + 0.4f * recoil[s].To(0f, dt, 160f, 13f));
            }
            Search();
        }

        /// <summary>The arm: folded across the bow with its fingers working, or up and out with the torch lit.</summary>
        void Work(float dt, float t)
        {
            float a = arm.To(cutting, dt, 40f, 8f), b = fore.To(cutting, dt, 28f, 6f), c = hand.To(cutting, dt, 24f, 5f);
            shoulder.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-34f, 6f, a) + 3f * Mathf.Sin(t * 0.9f), Mathf.Lerp(28f, -10f, a) + 3f * Mathf.Sin(t * 1.3f - 0.4f));
            elbow.localRotation = Quaternion.Euler(6f * Mathf.Sin(t * 1.3f - 0.9f), Mathf.Lerp(-58f, -18f, b), 0f);
            wrist.localRotation = Quaternion.Euler(Mathf.Lerp(24f, 0f, c) + 9f * Mathf.Sin(t * 1.3f - 1.5f), 0f, 40f * Mathf.Sin(t * 0.8f) * (1f - c));
            Close(Mathf.Lerp(grip + 0.16f * Mathf.Sin(t * 2.6f), 0f, c));
            if (a > 0.6f) Effects.I.Sparks(wrist.TransformPoint(new Vector3(0f, 0f, -0.3f)), Torch, 1);
        }

        void Close(float k)
        {
            for (int i = 0; i < 3; i++) { float own = Mathf.Clamp01(k * 1.15f - 0.05f * i); tines[i * 2].localRotation = Quaternion.Euler(Mathf.Lerp(52f, 14f, own), 0f, 0f); tines[i * 2 + 1].localRotation = Quaternion.Euler(-Mathf.Lerp(18f, 40f, own), 0f, 0f); }
        }

        void Search()
        {
            // One white beam from the lamp to you, whenever it is facing you.
            Vector3 from = lamp.position, to = G.Player.Position;
            beam.enabled = PlayerReady && yaw < 60f && ship.gameObject.activeSelf && CurrentZ > 5f && CurrentZ < Z + 20f;
            if (!beam.enabled) return;
            lamp.rotation = Quaternion.LookRotation(from - to);
            Vector3 along = to - from, eye = new Vector3(0f, 0f, Tunnel.CameraZ) - (from + to) * 0.5f;
            beam.transform.position = from + along * 0.52f;
            beam.transform.rotation = Quaternion.LookRotation(-eye, along);
            beam.transform.localScale = new Vector3(2.6f, along.magnitude * 1.25f, 1f);
        }

        void Fumes(float dt)
        {
            smoke -= dt;
            if (smoke > 0f || CurrentZ > Z + 30f || CurrentZ < 2f || !ship.gameObject.activeSelf) return;
            smoke = Halved ? 0.06f : 0.13f;
            Vfx.I.Burn(ship.TransformPoint(new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.2f, 0.25f), Random.Range(0.1f, 0.6f))), Halved ? 1.5f : 0.8f, Random.Range(Halved ? 0.2f : 0.7f, 1f));
        }

        /// <summary>Its vanes go, one after another. It comes about on what is left of the engine with your survey core in the claw of
        /// its arm, held up in its own light as it passes, and breaks away down the gorge, burning.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            beam.enabled = false;
            Core.T.gameObject.SetActive(false);
            ship.gameObject.SetActive(true);
            float z0 = CurrentZ, yaw0 = yaw, out0 = BodyOut, trail = 0f;
            int torn = 0;
            bool away = false;
            int[] order = { 0, 3, 5, 1, 2, 4 };
            for (float t = 0f; t < 6.2f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                if (torn < 6 && t > 0.15f + 0.24f * torn) { Tear(order[torn++]); roll.Kick(Random.Range(-120f, 120f)); AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.6f, 0.9f)); Juice.I.Shake(0.22f); }
                float show = Tunnel.EaseInOut((t - 1.1f) / 1f), run = Mathf.Clamp01((t - 3.7f) / 2.3f);
                if (t > 1.2f && !survey.gameObject.activeSelf) { survey.gameObject.SetActive(true); AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.8f); }
                // Round to face you with the arm held out, then about again and away.
                yaw = t < 3.3f ? Mathf.Lerp(yaw0, 24f, show) : Mathf.Lerp(24f, 180f, Tunnel.EaseInOut((t - 3.3f) / 0.8f));
                CurrentZ = Mathf.Lerp(z0, Z - 3f, show) + 120f * run * run;
                BodyOut = Mathf.Lerp(out0, 0f, show) + 0.7f * Tunnel.EaseInOut(run * 2f);
                BodyAngle = Mathf.PI * 0.32f;
                ship.localPosition = new Vector3(0f, 0.35f * Mathf.Sin(t * 5f) * (1f - run), 0f);
                ship.localRotation = Quaternion.Euler(4f * Mathf.Sin(t * 3f), yaw, roll.To(10f * Mathf.Sin(t * 1.9f) * (1f - run) + 24f * Mathf.Sin(Mathf.Clamp01((t - 3.3f) / 1.1f) * Mathf.PI), dt, 50f, 7f));
                shoulder.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-34f, 10f, show), Mathf.Lerp(28f, 18f, show) + 3f * Mathf.Sin(t * 4f));
                elbow.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-58f, -10f, Tunnel.EaseInOut((t - 1.3f) / 1f)), 0f);
                wrist.localRotation = Quaternion.Euler(-14f * show, 0f, 30f * Mathf.Sin(t * 1.4f));
                Close(Mathf.Lerp(0.2f, 0.62f, show));
                if (!away && t > 3.8f) { away = true; AudioHub.I.Play(Sfx.Roll, 1f, 0.5f); AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.2f); Juice.I.Kick(5f); Juice.I.Shake(0.35f); }
                Look.Fade(flare, (away ? Color.Lerp(Drive, Amber, 0.5f) : Amber * 0.5f) * Random.Range(0.8f, 1.2f), Color.black, 0.999f);
                trail -= dt;
                if (trail <= 0f) { trail = 0.035f; Vfx.I.Burn(ship.TransformPoint(new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.2f, 0.3f), Random.Range(0.2f, 0.95f))), Random.Range(1.4f, 2.6f), Random.Range(0.1f, 0.8f)); }
                yield return null;
            }
            // Gone, not blown up: nothing is left showing for the kit to break.
            HideAll();
        }
    }

    /// <summary>
    /// The Cormorant's dive down one slice. The hull and the grapples beside it kill; just outside them the grapples take
    /// hold of you instead, drag you half round the ring at the end of a cable and throw you clear.
    /// </summary>
    public sealed class DiveLane : Hazard
    {
        const float Hull = 0.8f, Reach = 0.98f, Haul = 0.95f, Before = 0.45f, After = 0.95f;      // how long its length takes to pass
        float at, due, dive, age, fromZ, held = -1f, way;
        Transform cable, hook;

        public static DiveLane Create(Transform parent, float angle, float dive, float wait, float fromZ)
        {
            var go = new GameObject("Dive");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<DiveLane>();
            d.at = angle; d.dive = dive; d.due = wait + dive; d.fromZ = fromZ;
            Material steel = Smith.Plate(new Color(0.24f, 0.23f, 0.22f), 0.7f);
            // The grapples run beside the hull on their cables.
            d.hook = Smith.Node(go.transform, "Grapple");
            Act01A.Weld(d.hook, "dive-hooks", steel, s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    Vector3 c = Yard.At(e * 0.6f, Tunnel.RingRadius);
                    s.Limb(new[] { Yard.At(e * 0.2f, Tunnel.RingRadius, 6f), Yard.At(e * 0.5f, Tunnel.RingRadius, 3f), c }, new[] { 0.08f, 0.08f, 0.1f }, 6, 4).Lathe(new[] { new Vector2(0f, -0.4f), new Vector2(0.22f, -0.35f), new Vector2(0.34f, 0f), new Vector2(0.2f, 0.4f), new Vector2(0f, 0.5f) }, 12, c, Quaternion.Euler(90f, 0f, 0f));
                    for (int k = 0; k < 4; k++) { Vector3 o = Forge.Turn(k * 90f + 45f) * Vector3.up; s.Limb(new[] { c + o * 0.2f, c + o * 0.62f + Vector3.back * 0.35f, c + o * 0.6f + Vector3.back * 0.9f, c + o * 0.2f + Vector3.back * 1.35f }, new[] { 0.13f, 0.14f, 0.1f, 0f }, 7, 4); }
                }
            });
            d.cable = Smith.Node(go.transform, "Cable");
            Act01A.Weld(d.cable, "dive-cable", steel, s => s.Rod(Vector3.zero, Vector3.forward, 0.08f, 7));
            d.cable.gameObject.SetActive(false);
            d.Tick(0f, Game.I);
            return d;
        }

        public override void Tick(float dt, Game game)
        {
            float was = age;
            age += dt;
            PlayerShip ship = game.Player;
            float z = fromZ * Mathf.Min(1f, (due - age) / dive), k = Tunnel.ConeRadius(Mathf.Max(0f, z)) / Tunnel.RingRadius;
            hook.gameObject.SetActive(z > -14f && held < 0f);
            hook.localPosition = new Vector3(0f, 0f, z);
            hook.localScale = new Vector3(k, k, 1f);
            hook.localRotation = Forge.Turn(at * Mathf.Rad2Deg);
            if (held < 0f && ship.Alive && age > due - 0.1f && was < due + 0.12f)
            {
                float off = Mathf.Abs(Tunnel.Delta(at, Tunnel.AngleOf(ship.Position)));
                bool level = ((Vector2)ship.Position).magnitude > Tunnel.RingRadius * 0.72f;
                if (level && off < Hull) game.PlayerCrash();
                else if (level && off < Reach && !ship.Invulnerable)
                {
                    held = 0f;
                    way = Tunnel.Delta(at, ship.Angle) >= 0f ? 1f : -1f;
                    AudioHub.I.Play(Sfx.Hit, 1f, 0.5f);
                    AudioHub.I.Play(Sfx.Roll, 0.9f, 0.7f);
                    Juice.I.Shake(0.6f);
                    Effects.I.Sparks(ship.Position, Yard.Gold, 14);
                }
            }
            if (held >= 0f)
            {
                held += dt;
                bool on = held < Haul && ship.Alive;
                cable.gameObject.SetActive(on);
                if (on)
                {
                    ship.Drift(way * Mathf.PI / Haul, dt);
                    Vector3 to = Yard.At(ship.Angle + way * 0.7f, 12f, -15f);
                    cable.position = Vector3.MoveTowards(ship.Position, to, 2.2f);      // made fast astern of it, clear of the hull
                    cable.rotation = Quaternion.LookRotation(to - ship.Position);
                    cable.localScale = new Vector3(1f, 1f, (to - cable.position).magnitude);
                    if (Random.value < dt * 25f) Effects.I.Sparks(ship.Position, Yard.Gold, 2);
                }
                else if (held - dt < Haul) { AudioHub.I.Play(Sfx.Flick, 0.9f, 0.6f); Juice.I.Shake(0.3f); }
            }
            if (age > due + After && (held < 0f || held > Haul + 0.1f)) Remove();
        }

        public override bool Threatens(float angle, float within) => age < due + After && due - Before - age < within && Mathf.Abs(Tunnel.Delta(at, angle)) < Reach + 0.2f;      // its arm hangs out on one side
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
